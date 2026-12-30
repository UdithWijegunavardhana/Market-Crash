import { cleanName, RoomError } from '@party/engine';
import { landPrice, MAX_PLOTS, START_MONEY, START_PLOTS } from '@party/farming';
import { CHEAPEST_SEED, CRATES, cratesOf, isVillageCrop, VILLAGE_CROPS, villageCrop, type VillageCropDef, type VillageCropId } from './crops';
import type { ContestResult } from './contest';
import type { Deal, DealsDone } from './deals';
import { type Estate, estateOf, storeRoom } from './estate';
import type { Festival, FestivalResult } from './festival';
import type { Field } from './field';
import type { Goal } from './goal';
import type { Haggle } from './haggle';
import type { Jobs } from './jobs';
import { levelOf, xpFor } from './level';
import type { Market } from './market';
import type { MarketDay } from './marketDay';
import { GIANT_CRATES, type MerchantVisit } from './merchant';
import type { Offer } from './offers';
import { firstOrders, type Order } from './orders';
import type { FarmRecord, HatId } from './profile';
import type { MarketWeek } from './ranking';
import type { MarketStory } from './story';
import { growMsOf, type SeasonTally } from './season';
import type { Hint } from './spy';
import type { Message } from './talk';
import { MINUTE_MS } from './time';
import type { TownOrder } from './townOrder';
import { ripeAt } from './weather';

export const MAX_FARMS = 8;
const STARTER_SEEDS = 20;
/** Level of a neighbour from which newcomers get starter seeds. */
const AHEAD_LEVEL = 3;

/** A growing or ripe crop. Times and crates are fixed when planting, so later balance changes never move them. */
export interface Planting {
  crop: VillageCropId;
  /** When it was planted, or last harvested. */
  plantedAt: number;
  readyAt: number;
  /** Crates it gives each time. Missing on crops planted before there were crates. */
  crates?: number;
  /** How often it has been harvested already. */
  picked?: number;
  /** Grown from a seed of the merchant. */
  giant?: boolean;
}

export type Store = Partial<Record<VillageCropId, number>>;

/** Fields with a question mark are missing on farms saved before they existed. Read them with the functions below. */
export interface VillageFarm {
  id: string;
  name: string;
  coins: number;
  /** One entry per owned plot, null when nothing is planted. */
  plots: (Planting | null)[];
  estate?: Estate;
  xp?: number;
  /** Crates in the barn, waiting to be sold. */
  store?: Store;
  /** Crates on the cart for the next market day. */
  cart?: Store;
  /** Which crop the farmer thinks most crates will come of. */
  guess?: VillageCropId;
  /** What each plot grew last. */
  soil?: (VillageCropId | null)[];
  orders?: Order[];
  /** Weeks in which this farm earned most at the markets. */
  trophies?: number;
  /** Seasons in which this farm earned most at the markets. */
  crowns?: number;
  /** Neighbours whose plants this farmer watered since the last market. */
  watered?: { day: number; farms: string[] };
  /** Seeds that still cost half, for who comes to a village that is well ahead. */
  starterSeeds?: number;
  /** Crates that wait for a later market, for rent. */
  cold?: Store;
  /** Seeds of the merchant, by crop. */
  giantSeeds?: Store;
  /** What this farmer found out about carts, and how often somebody looked at this one. */
  spied?: { day: number; hints: Hint[] };
  spiedOn?: { day: number; times: number };
  /** The talk with the shopkeeper before a market. */
  haggle?: Haggle;
  record?: FarmRecord;
  /** Badge and hat that the farmer chose to show. */
  title?: string;
  hat?: HatId;
}

export interface Village {
  id: string;
  code: string;
  createdAt: number;
  farms: VillageFarm[];
  /** Set for a village made to play with friends. Its crops are only sold on market days and to customers. */
  friends?: boolean;
  /** What lies unsold on the market. Missing until the first sale. */
  market?: Market;
  /** Missing until somebody looks at the village. */
  marketDay?: MarketDay;
  /** Of the last market days, newest first. */
  stories?: MarketStory[];
  /** Missing until somebody looks at the village, like the goal. */
  week?: MarketWeek;
  goal?: Goal;
  season?: SeasonTally;
  townOrder?: TownOrder;
  /** The last week against another village. */
  contest?: ContestResult;
  /** What was said last, oldest first. */
  messages?: Message[];
  offers?: Offer[];
  /** For the next market. */
  deals?: Deal[];
  dealsDone?: DealsDone;
  /** Missing while nothing grows there. */
  field?: Field;
  jobs?: Jobs;
  /** Missing between festivals. */
  festival?: Festival;
  lastFestival?: FestivalResult;
  merchant?: MerchantVisit;
  /** Id of the newest message or offer. */
  lastId?: number;
}

/** Farms from before there was experience start at the level their land shows, so nobody forgets a crop. */
export const xpOf = (farm: VillageFarm): number => farm.xp ?? xpFor(Math.max(1, farm.plots.length - START_PLOTS + 1));
export const farmLevel = (farm: VillageFarm): number => levelOf(xpOf(farm));
export const storeOf = (farm: VillageFarm): Store => farm.store ?? {};
export const ordersOf = (farm: VillageFarm): Order[] => farm.orders ?? firstOrders(farm.id);
export const cartOf = (farm: VillageFarm): Store => farm.cart ?? {};
export const storeSize = (store: Store): number => Object.values(store).reduce((sum, crates) => sum + crates, 0);
export const stored = (farm: VillageFarm): number => storeSize(storeOf(farm));

/** Crops that every farmer in the village can grow. */
export function knownToAll(village: Village): VillageCropDef[] {
  const lowest = Math.min(...village.farms.map(farmLevel));
  return VILLAGE_CROPS.filter((crop) => crop.level <= lowest);
}

/** An id for a message or an offer. Ids are never used twice, so a late answer cannot hit the wrong one. */
export function nextId(village: Village): { id: number; village: Village } {
  const id = (village.lastId ?? 0) + 1;
  return { id, village: { ...village, lastId: id } };
}

/** @param friends Whether it is made to play with friends. */
export function newVillage(id: string, code: string, now: number, friends = false): Village {
  return { id, code, createdAt: now, farms: [], ...(friends && { friends }) };
}

export function addFarm(village: Village, farmId: string, rawName: unknown): Village {
  if (village.farms.length >= MAX_FARMS) throw new RoomError('full', 'This village has no free farms left');
  const farm: VillageFarm = {
    id: farmId,
    name: cleanName(rawName),
    coins: START_MONEY,
    plots: Array.from({ length: START_PLOTS }, () => null),
    xp: 0,
    ...(village.farms.some((other) => farmLevel(other) >= AHEAD_LEVEL) && { starterSeeds: STARTER_SEEDS }),
  };
  return { ...village, farms: [...village.farms, farm] };
}

/**
 * @param speed Time in the village, weather included, runs this many times faster. For testing.
 * @param giant True to use a seed of the merchant.
 */
export function plant(village: Village, farmId: string, plot: unknown, crop: unknown, now: number, speed = 1, giant: unknown = false): Village {
  return updateFarm(village, farmId, (farm) => {
    const index = ownedPlot(farm, plot);
    if (!isVillageCrop(crop)) throw new RoomError('bad_request', 'Unknown crop');
    const seed = villageCrop(crop);
    if (farmLevel(farm) < seed.level) throw new RoomError('bad_move', `${seed.name} needs level ${seed.level}`);
    if (farm.plots[index]) throw new RoomError('bad_move', 'Something is already growing there');
    const fromMerchant = giant === true;
    if (fromMerchant && !farm.giantSeeds?.[crop]) throw new RoomError('bad_move', `You have no giant ${seed.many}`);
    const cost = fromMerchant ? 0 : seedCost(farm, seed);
    if (farm.coins < cost) throw new RoomError('bad_move', `Not enough coins for ${seed.name}`);
    const planting: Planting = {
      crop,
      plantedAt: now,
      readyAt: ripeAt(village.id, crop, growMsOf(estateOf(farm), crop, seed.growMinutes, now, speed), now, speed),
      crates: cratesOf(crop, farm.soil?.[index]) * (fromMerchant ? GIANT_CRATES : 1),
      ...(fromMerchant && { giant: true }),
    };
    const plots = farm.plots.map((old, i) => (i === index ? planting : old));
    if (fromMerchant) return { ...farm, plots, giantSeeds: without(farm.giantSeeds!, crop, 1) };
    return { ...farm, coins: farm.coins - cost, plots, ...(farm.starterSeeds && { starterSeeds: farm.starterSeeds - 1 }) };
  });
}

/**
 * Brings the crops of the given plots into the store. All of them must be ripe. When not everything fits, the first
 * ones do. Plants that bear again keep growing.
 */
export function harvest(village: Village, farmId: string, rawPlots: unknown, now: number, speed = 1): Village {
  return updateFarm(village, farmId, (farm) => {
    if (!Array.isArray(rawPlots) || rawPlots.length === 0) throw new RoomError('bad_request', 'Choose a plot to harvest');
    const picked = [...new Set(rawPlots.map((plot) => ownedPlot(farm, plot)))].map((index) => ({ index, planting: ripe(farm.plots[index], now) }));
    const estate = estateOf(farm);
    const plots = [...farm.plots];
    const soil = farm.plots.map((_, i) => farm.soil?.[i] ?? null);
    const store = { ...storeOf(farm) };
    let room = storeRoom(estate) - stored(farm);
    let xp = xpOf(farm);
    let gathered = 0;
    for (const { index, planting } of picked) {
      const { crop, crates = CRATES } = planting;
      if (crates > room) continue;
      room -= crates;
      gathered += crates;
      store[crop] = (store[crop] ?? 0) + crates;
      xp += villageCrop(crop).price * crates;
      plots[index] = nextPicking(planting, (minutes) => ripeAt(village.id, crop, growMsOf(estate, crop, minutes, now, speed), now, speed), now);
      soil[index] = crop;
    }
    if (gathered === 0) throw new RoomError('bad_move', 'Your store is full. Sell something first.');
    return { ...farm, plots, soil, store, xp };
  });
}

/** Buys the next plot. */
export function buyLand(village: Village, farmId: string): Village {
  return updateFarm(village, farmId, (farm) => {
    if (farm.plots.length >= MAX_PLOTS) throw new RoomError('bad_move', `A farm can have at most ${MAX_PLOTS} plots`);
    return { ...spend(farm, landPrice(farm.plots.length), 'land'), plots: [...farm.plots, null] };
  });
}

/** Pays for something. It always leaves enough for one seed. */
export function spend(farm: VillageFarm, price: number, what: string): VillageFarm {
  if (farm.coins < price + CHEAPEST_SEED) {
    throw new RoomError('bad_move', `You need ${price + CHEAPEST_SEED} coins: ${price} for ${what} and ${CHEAPEST_SEED} for seed`);
  }
  return { ...farm, coins: farm.coins - price };
}

export function farmIn(village: Village, farmId: string): VillageFarm {
  const farm = village.farms.find(({ id }) => id === farmId);
  if (!farm) throw new RoomError('not_found', 'Farm not found');
  return farm;
}

export function updateFarm(village: Village, farmId: string, change: (farm: VillageFarm) => VillageFarm): Village {
  const changed = change(farmIn(village, farmId));
  return { ...village, farms: village.farms.map((farm) => (farm.id === farmId ? changed : farm)) };
}

/** Checks what a player wants to take out of the store. */
export function takeCrates(farm: VillageFarm, crop: unknown, crates: unknown): { crop: VillageCropId; crates: number; left: Store } {
  if (!isVillageCrop(crop)) throw new RoomError('bad_request', 'Unknown crop');
  if (typeof crates !== 'number' || !Number.isInteger(crates) || crates < 1) throw new RoomError('bad_request', 'Choose how many crates');
  const store = storeOf(farm);
  if ((store[crop] ?? 0) < crates) throw new RoomError('bad_move', `You have fewer than ${crates} crates of ${villageCrop(crop).name.toLowerCase()}`);
  return { crop, crates, left: without(store, crop, crates) };
}

export function without(store: Store, crop: VillageCropId, crates: number): Store {
  const { [crop]: have = 0, ...others } = store;
  return have > crates ? { ...store, [crop]: have - crates } : others;
}

/** The cheapest seed never costs more than a farmer has, so a crash cannot end a farm. */
export function seedCost(farm: VillageFarm, seed: VillageCropDef): number {
  const price = farm.starterSeeds ? Math.ceil(seed.seedCost / 2) : seed.seedCost;
  return seed.seedCost === CHEAPEST_SEED ? Math.min(price, farm.coins) : price;
}

function ripe(planting: Planting | null, now: number): Planting {
  if (!planting) throw new RoomError('bad_move', 'Nothing is planted there');
  if (planting.readyAt > now) throw new RoomError('bad_move', `${villageCrop(planting.crop).name} is not ripe yet`);
  return planting;
}

function nextPicking(planting: Planting, ripeAfter: (minutes: number) => number, now: number): Planting | null {
  const { pickings, regrowMinutes } = villageCrop(planting.crop);
  const picked = (planting.picked ?? 0) + 1;
  return picked < pickings ? { ...planting, plantedAt: now, readyAt: ripeAfter(regrowMinutes), picked } : null;
}

function ownedPlot(farm: VillageFarm, plot: unknown): number {
  if (typeof plot !== 'number' || !Number.isInteger(plot) || plot < 0 || plot >= farm.plots.length) {
    throw new RoomError('bad_request', 'You do not own that plot');
  }
  return plot;
}
