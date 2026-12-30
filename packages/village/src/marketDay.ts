import { RoomError } from '@party/engine';
import { hash } from './chance';
import { VILLAGE_CROPS, villageCrop, type VillageCropId } from './crops';
import { estateOf, salePrice } from './estate';
import { chargeRent } from './coldStore';
import { settleDeals } from './deals';
import { crowdedCrops, GUESS_PRIZE } from './guess';
import { fixedOf, type Haggle } from './haggle';
import { cartOf, knownToAll, type Store, storeOf, storeSize, takeCrates, updateFarm, type Village, type VillageFarm } from './rules';
import { count, countSold } from './profile';
import { BIG_CROWD, rarityFactor, SMALL_CART, specialOn } from './special';
import { MINUTE_MS } from './time';
import type { Rumour } from './rumour';
import { tellStory } from './story';

/** Village time from one market day to the next. A multiple of MARKET_SLOT_MS, so the news of it goes out on time. */
export const MARKET_DAY_MS = 4 * 60 * MINUTE_MS;
export const MARKETS_PER_DAY = (24 * 60 * MINUTE_MS) / MARKET_DAY_MS;
export const CART_ROOM = 24;

const DEMAND = 8;
const DEMAND_PER_CART = 5;
const WANTED_DEMAND = 2;
/** Prices fall and rise with the square of it, so a crowded crop brings less than its seed cost. */
const STEEPNESS = 2;
const LOWEST_FACTOR = 0.15;
const HIGHEST_FACTOR = 2.5;

/** The market day that everyone is loading for. */
export interface MarketDay {
  /** Counts up through time. */
  day: number;
  /** The town buys twice as much of this. Everybody knows, so everybody may bring it. */
  wanted: VillageCropId;
  /** What the mayor picked for the day after. Missing until then. */
  nextWanted?: VillageCropId;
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
  farms: { id: string; name: string; cart: Store; earned: number; guessed?: { crop: VillageCropId; right: boolean }; fixed?: { crop: VillageCropId; crates: number; pays: number } }[];
  /** The carts in the order they came, and the price board after each one. The best sale comes last. Missing on old reports. */
  arrivals?: { farm: string; prices: Store }[];
}

export const marketDayAt = (now: number, speed = 1): number => Math.floor((now * speed) / MARKET_DAY_MS);

/** When the market of this day opens, and all carts are sold. */
export const opensAt = (day: number, speed = 1): number => Math.ceil(((day + 1) * MARKET_DAY_MS) / speed);

/** Crates of an ordinary crop that sell at the usual price. More carts bring more buyers. */
export const demandOf = (village: Village): number => (DEMAND + DEMAND_PER_CART * Math.max(1, cartsOf(village))) * (isSpecial(village, 'crowd') ? BIG_CROWD : 1);

/** Crates that a cart can carry to the next market. */
export const cartRoomOf = (village: Village): number => (isSpecial(village, 'small') ? SMALL_CART : CART_ROOM);

const isSpecial = (village: Village, kind: 'rare' | 'crowd' | 'small'): boolean => village.marketDay !== undefined && specialOn(village.id, village.marketDay.day)?.kind === kind;

const cartsOf = (village: Village): number => packedFarms(village).length;

const packedFarms = (village: Village): VillageFarm[] => village.farms.filter((farm) => storeSize(cartOf(farm)) > 0);

/** Puts crates from the store on the cart. They stay there until the market opens. */
export function loadCart(village: Village, farmId: string, crop: unknown, crates: unknown): Village {
  const room = cartRoomOf(village);
  return updateFarm(village, farmId, (farm) => {
    const taken = takeCrates(farm, crop, crates);
    const cart = cartOf(farm);
    if (storeSize(cart) + taken.crates > room) throw new RoomError('bad_move', `Your cart only has room for ${room} crates`);
    return { ...farm, store: taken.left, cart: { ...cart, [taken.crop]: (cart[taken.crop] ?? 0) + taken.crates } };
  });
}

/** Sells all carts if their market has opened, and announces the next one. Returns the same village if there is no news. */
export function settleMarketDay(village: Village, now: number, speed = 1): Village {
  const day = marketDayAt(now, speed);
  const { marketDay } = village;
  if (marketDay?.day === day) return village;
  const agreed = marketDay ? settleDeals(chargeRent(village, marketDay.day, day), marketDay.day) : village;
  const sold = marketDay && cartsOf(agreed) > 0 ? sellCarts(agreed, marketDay) : agreed;
  const last = sold.marketDay?.last;
  return { ...sold, marketDay: { day, wanted: (marketDay?.day === day - 1 && marketDay.nextWanted) || drawWanted(sold, day), ...(last && { last }) } };
}

function sellCarts(village: Village, { day, wanted, rumour }: MarketDay): Village {
  const demand = demandOf(village);
  const isRare = isSpecial(village, 'rare');
  const factors = priceFactors(village.farms, demand, wanted, isRare);
  const crowded = crowdedCrops(village.farms.map(cartOf));
  const earned = (farm: VillageFarm) => {
    const fixed = fixedOf(village, farm);
    return entriesOf(cartOf(farm)).reduce((sum, [crop, crates]) => {
      const open = crates - (fixed?.crop === crop ? fixed.crates : 0);
      return sum + Math.round(salePrice(estateOf(farm), villageCrop(crop).price) * factors.get(crop)!.factor * open);
    }, fixed?.offer ?? 0);
  };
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
      ...fixedSide(fixedOf(village, farm)),
      earned: earned(farm),
      ...(farm.guess && { guessed: { crop: farm.guess, right: isRight(farm) } }),
    })),
    arrivals: arriving.map(({ id }, i) => ({
      farm: id,
      prices: Object.fromEntries([...priceFactors(arriving.slice(0, i + 1), demand, wanted, isRare)].map(([crop, { factor }]) => [crop, priceAt(crop, factor)])),
    })),
  };
  return {
    ...village,
    marketDay: { day, wanted, last },
    stories: tellStory(village, last, rumour),
    farms: village.farms.map((sold) => {
      const { guess: _, haggle: __, ...farm } = countSold(isRight(sold) ? count(sold, 'guessed') : sold, cartOf(sold));
      return { ...farm, coins: farm.coins + earned(sold) + (isRight(sold) ? GUESS_PRIZE : 0), cart: {} };
    }),
  };
}

const fixedSide = (haggle: Haggle | null) => haggle && { fixed: { crop: haggle.crop, crates: haggle.crates, pays: haggle.offer } };

const priceAt = (crop: VillageCropId, factor: number): number => Math.round(villageCrop(crop).price * factor);

/** The heart of the game: what everybody brings gets cheap, and what nobody thought of gets dear. */
function priceFactors(farms: VillageFarm[], demand: number, wanted: VillageCropId, isRare: boolean): Map<VillageCropId, { crates: number; factor: number }> {
  const brought = VILLAGE_CROPS.map(({ id }) => ({ id, crates: farms.reduce((sum, farm) => sum + (cartOf(farm)[id] ?? 0), 0) }));
  const sold = brought.filter(({ crates }) => crates > 0);
  return new Map(
    sold.map(({ id, crates }) => {
      const factor = Math.min(HIGHEST_FACTOR, Math.max(LOWEST_FACTOR, ((demand * (id === wanted ? WANTED_DEMAND : 1)) / crates) ** STEEPNESS));
      return [id, { crates, factor: isRare ? factor * rarityFactor(id, sold) : factor }];
    }),
  );
}

/** Something that every farmer in the village can grow. */
function drawWanted(village: Village, day: number): VillageCropId {
  const known = knownToAll(village);
  return known[hash(`${village.id}:wanted:${day}`) % known.length].id;
}

const entriesOf = (cart: Store) => Object.entries(cart) as [VillageCropId, number][];
