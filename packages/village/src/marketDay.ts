import { RoomError } from '@party/engine';
import { hash } from './chance';
import { VILLAGE_CROPS, villageCrop, type VillageCropId } from './crops';
import { estateOf, salePrice } from './estate';
import { crowdedCrops, GUESS_PRIZE } from './guess';
import { cartOf, knownToAll, type Store, storeOf, storeSize, takeCrates, updateFarm, type Village, type VillageFarm } from './rules';
import { MINUTE_MS } from './time';
import type { Rumour } from './rumour';
import { tellStory } from './story';

/** Village time from one market day to the next. A multiple of MARKET_SLOT_MS, so the news of it goes out on time. */
export const MARKET_DAY_MS = 4 * 60 * MINUTE_MS;
export const CART_ROOM = 24;

const DEMAND = 4;
const DEMAND_PER_CART = 8;
const WANTED_DEMAND = 2;
const LOWEST_FACTOR = 0.4;
const HIGHEST_FACTOR = 1.8;

/** The market day that everyone is loading for. */
export interface MarketDay {
  /** Counts up through time. */
  day: number;
  /** The town buys twice as much of this. Everybody knows, so everybody may bring it. */
  wanted: VillageCropId;
  /** What people say about the carts, once the market is near. */
  rumour?: Rumour;
  last?: MarketDayReport;
}

/** What came to the market. The carts are no longer secret then. */
export interface MarketDayReport {
  day: number;
  wanted: VillageCropId;
  /** Only crops that somebody brought. Prices are for a crate, without the bonus of a house. */
  crops: { crop: VillageCropId; crates: number; price: number; usualPrice: number }[];
  farms: { id: string; name: string; cart: Store; earned: number; guessed?: { crop: VillageCropId; right: boolean } }[];
  /** The carts in the order they came, and the price board after each one. The best sale comes last. Missing on old reports. */
  arrivals?: { farm: string; prices: Store }[];
}

export const marketDayAt = (now: number, speed = 1): number => Math.floor((now * speed) / MARKET_DAY_MS);

/** When the market of this day opens, and all carts are sold. */
export const opensAt = (day: number, speed = 1): number => Math.ceil(((day + 1) * MARKET_DAY_MS) / speed);

/** Crates of an ordinary crop that sell at the usual price. More carts bring more buyers. */
export const demandOf = (village: Village): number => DEMAND + DEMAND_PER_CART * Math.max(1, cartsOf(village));

const cartsOf = (village: Village): number => packedFarms(village).length;

const packedFarms = (village: Village): VillageFarm[] => village.farms.filter((farm) => storeSize(cartOf(farm)) > 0);

/** Puts crates from the store on the cart. They stay there until the market opens. */
export function loadCart(village: Village, farmId: string, crop: unknown, crates: unknown): Village {
  return updateFarm(village, farmId, (farm) => {
    const taken = takeCrates(farm, crop, crates);
    const cart = cartOf(farm);
    if (storeSize(cart) + taken.crates > CART_ROOM) throw new RoomError('bad_move', `Your cart only has room for ${CART_ROOM} crates`);
    return { ...farm, store: taken.left, cart: { ...cart, [taken.crop]: (cart[taken.crop] ?? 0) + taken.crates } };
  });
}

/** Sells all carts if their market has opened, and announces the next one. Returns the same village if there is no news. */
export function settleMarketDay(village: Village, now: number, speed = 1): Village {
  const day = marketDayAt(now, speed);
  const { marketDay } = village;
  if (marketDay?.day === day) return village;
  const sold = marketDay && cartsOf(village) > 0 ? sellCarts(village, marketDay) : village;
  const last = sold.marketDay?.last;
  return { ...sold, marketDay: { day, wanted: drawWanted(sold, day), ...(last && { last }) } };
}

function sellCarts(village: Village, { day, wanted, rumour }: MarketDay): Village {
  const demand = demandOf(village);
  const factors = priceFactors(village.farms, demand, wanted);
  const crowded = crowdedCrops(village.farms.map(cartOf));
  const earned = (farm: VillageFarm) =>
    entriesOf(cartOf(farm)).reduce((sum, [crop, crates]) => sum + Math.round(salePrice(estateOf(farm), villageCrop(crop).price) * factors.get(crop)!.factor * crates), 0);
  const isRight = (farm: VillageFarm) => farm.guess !== undefined && crowded.includes(farm.guess);
  const arriving = packedFarms(village).sort((a, b) => earned(a) - earned(b));
  const last: MarketDayReport = {
    day,
    wanted,
    crops: [...factors].map(([crop, { crates, factor }]) => ({ crop, crates, price: priceAt(crop, factor), usualPrice: villageCrop(crop).price })),
    farms: village.farms.map((farm) => ({
      id: farm.id,
      name: farm.name,
      cart: cartOf(farm),
      earned: earned(farm),
      ...(farm.guess && { guessed: { crop: farm.guess, right: isRight(farm) } }),
    })),
    arrivals: arriving.map(({ id }, i) => ({
      farm: id,
      prices: Object.fromEntries([...priceFactors(arriving.slice(0, i + 1), demand, wanted)].map(([crop, { factor }]) => [crop, priceAt(crop, factor)])),
    })),
  };
  return {
    ...village,
    marketDay: { day, wanted, last },
    stories: tellStory(village, last, rumour),
    farms: village.farms.map(({ guess: _, ...farm }, i) => ({ ...farm, coins: farm.coins + earned(village.farms[i]) + (isRight(village.farms[i]) ? GUESS_PRIZE : 0), cart: {} })),
  };
}

const priceAt = (crop: VillageCropId, factor: number): number => Math.round(villageCrop(crop).price * factor);

/** The heart of the game: what everybody brings gets cheap, and what nobody thought of gets dear. */
function priceFactors(farms: VillageFarm[], demand: number, wanted: VillageCropId): Map<VillageCropId, { crates: number; factor: number }> {
  const brought = VILLAGE_CROPS.map(({ id }) => ({ id, crates: farms.reduce((sum, farm) => sum + (cartOf(farm)[id] ?? 0), 0) }));
  return new Map(
    brought
      .filter(({ crates }) => crates > 0)
      .map(({ id, crates }) => [id, { crates, factor: Math.min(HIGHEST_FACTOR, Math.max(LOWEST_FACTOR, (demand * (id === wanted ? WANTED_DEMAND : 1)) / crates)) }]),
  );
}

/** Something that every farmer in the village can grow. */
function drawWanted(village: Village, day: number): VillageCropId {
  const known = knownToAll(village);
  return known[hash(`${village.id}:wanted:${day}`) % known.length].id;
}

const entriesOf = (cart: Store) => Object.entries(cart) as [VillageCropId, number][];
