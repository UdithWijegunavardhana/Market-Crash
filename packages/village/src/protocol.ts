import { landPrice, MAX_PLOTS } from '@party/farming';
import { CRATES, VILLAGE_CROPS, type VillageCropDef, type VillageCropId } from './crops';
import { type AnimalDef, type AnimalKind, ANIMALS, type Estate, estateOf, growTime, refundOf, salePrice, storeRoom, type UpgradeDef, type UpgradeId, UPGRADES } from './estate';
import { xpFor } from './level';
import { cratePrices } from './market';
import { CART_ROOM, demandOf, type MarketDayReport, opensAt, settleMarketDay } from './marketDay';
import type { Order } from './orders';
import { cartOf, farmIn, farmLevel, MINUTE_MS, ordersOf, type Planting, seedCost, type Store, storeOf, storeSize, type Village, type VillageFarm, xpOf } from './rules';
import { forecast, growthOf, ripeAt, type WeatherKind, type WeatherSpell } from './weather';

/** Client to server unless noted. Every client message is answered with an Ack, like the room events. */
export const VillageEvents = {
  Found: 'village:found',
  Join: 'village:join',
  Open: 'village:open',
  Close: 'village:close',
  Plant: 'village:plant',
  Harvest: 'village:harvest',
  BuyLand: 'village:buyLand',
  Upgrade: 'village:upgrade',
  BuyAnimal: 'village:buyAnimal',
  SellAnimal: 'village:sellAnimal',
  Collect: 'village:collect',
  Sell: 'village:sell',
  LoadCart: 'village:loadCart',
  Deliver: 'village:deliver',
  Decline: 'village:decline',
  /** Server to client: a VillageSnapshot after every change. */
  State: 'village:state',
} as const;

/** Answer to found and join. Without an account the key is the only way back to the farm, so the client must keep it. */
export interface FarmKey {
  code: string;
  farmId: string;
  /** Null for a signed-in player, whose account leads back to the farm. */
  key: string | null;
}

export interface VillageSnapshot {
  serverTime: number;
  code: string;
  /** Farm id of the receiver. */
  you: string;
  maxPlots: number;
  /** Whether crops are only sold on market days and to customers, as in a village made to play with friends. */
  marketOnly: boolean;
  /** The weather now and in the next hours. The first spell is the current one. */
  weather: WeatherSpell[];
  crops: {
    id: VillageCropId;
    name: string;
    /** Farmer level that may plant it. */
    level: number;
    /** For you, now: the cheapest seed never costs more than you have. */
    seedCost: number;
    /** What you get for the next crate, with the bonus of your house. */
    price: number;
    /** The same on an ordinary day with nothing unsold. */
    usualPrice: number;
    /** What you get for all crates in your store, sold at once. */
    storeWorth: number;
    /** Crates per harvest on fresh soil. */
    crates: number;
    /** How often one planting can be harvested, and the time between harvests in ordinary weather. */
    pickings: number;
    regrowMinutes: number;
    /** From seed to harvest in ordinary weather, with your tools. */
    growMinutes: number;
    /** The same for a seed planted now, in the weather to come. */
    growMinutesNow: number;
    /** Growing speed in each weather, 1 is ordinary. */
    growth: Record<WeatherKind, number>;
  }[];
  /** Everything that can be built or bought, the same for everyone. */
  shop: {
    upgrades: (UpgradeDef & { id: UpgradeId })[];
    animals: (AnimalDef & { kind: AnimalKind; refund: number })[];
  };
  marketDay: {
    /** When all carts are sold. */
    opensAt: number;
    /** The town buys twice as much of this. */
    wanted: VillageCropId;
    /** Crates of any other crop that sell at the usual price, all carts together. Grows with every farm that comes. */
    demand: number;
    cartRoom: number;
    /** The last one that anybody came to. */
    last: MarketDayReport | null;
  };
  /** What only you may know about your farm. */
  own: {
    coins: number;
    xp: number;
    /** Experience at which your level began, and at which the next one does. */
    levelXp: number;
    nextLevelXp: number;
    /** Crates by crop, and how many fit in all. */
    store: Store;
    storeRoom: number;
    /** Crates on the cart for the next market day. */
    cart: Store;
    /** What each plot grew last. */
    soil: (VillageCropId | null)[];
    /** Some may only start later. */
    orders: Order[];
  };
  farms: {
    id: string;
    name: string;
    online: boolean;
    level: number;
    /** Whether there is anything on the cart. What it is stays secret until the market. */
    coming: boolean;
    /** Null where nothing is planted. A neighbour's crops are secret, so theirs only say that there is something. */
    plots: (Planting | typeof COVERED | null)[];
    /** Price of the next plot, or null when the farm is full size. */
    landPrice: number | null;
    estate: Estate;
  }[];
}

/** Stands for a neighbour's crop, whatever it is. */
export const COVERED = { crop: 'covered', plantedAt: 0, readyAt: 0 } as const;

const SHOP: VillageSnapshot['shop'] = {
  upgrades: (Object.keys(UPGRADES) as UpgradeId[]).map((id) => ({ id, ...UPGRADES[id] })),
  animals: (Object.keys(ANIMALS) as AnimalKind[]).map((kind) => ({ kind, ...ANIMALS[kind], refund: refundOf(kind) })),
};

export function snapshotFor(village: Village, farmId: string, online: ReadonlySet<string>, now: number, speed = 1): VillageSnapshot {
  const mine = farmIn(village, farmId);
  return {
    serverTime: now,
    code: village.code,
    you: farmId,
    maxPlots: MAX_PLOTS,
    marketOnly: village.friends ?? false,
    weather: forecast(village.id, now, speed),
    crops: VILLAGE_CROPS.map((crop) => cropFor(village, mine, crop, now, speed)),
    shop: SHOP,
    marketDay: marketDaySide(village, now, speed),
    own: ownSide(mine),
    farms: village.farms.map((farm) => ({
      id: farm.id,
      name: farm.name,
      online: online.has(farm.id),
      level: farmLevel(farm),
      coming: storeSize(cartOf(farm)) > 0,
      plots: farm === mine ? farm.plots : farm.plots.map((planting) => planting && COVERED),
      landPrice: farm.plots.length < MAX_PLOTS ? landPrice(farm.plots.length) : null,
      estate: estateOf(farm),
    })),
  };
}

function cropFor(village: Village, farm: VillageFarm, crop: VillageCropDef, now: number, speed: number): VillageSnapshot['crops'][number] {
  const { id, name, level, pickings } = crop;
  const estate = estateOf(farm);
  const growMs = growTime(estate, crop.growMinutes * MINUTE_MS);
  const have = storeOf(farm)[id] ?? 0;
  const prices = cratePrices(village, estate, id, Math.max(1, have), now, speed);
  return {
    id,
    name,
    level,
    seedCost: seedCost(farm, crop),
    price: prices[0],
    usualPrice: Math.round(salePrice(estate, crop.price)),
    storeWorth: have === 0 ? 0 : prices.reduce((sum, price) => sum + price, 0),
    crates: CRATES,
    pickings,
    regrowMinutes: Math.ceil(growTime(estate, crop.regrowMinutes)),
    growMinutes: Math.ceil(growMs / MINUTE_MS),
    growMinutesNow: Math.ceil(((ripeAt(village.id, id, growMs, now, speed) - now) * speed) / MINUTE_MS),
    growth: growthOf(id),
  };
}

function marketDaySide(village: Village, now: number, speed: number): VillageSnapshot['marketDay'] {
  const { day, wanted, last = null } = settleMarketDay(village, now, speed).marketDay!;
  return { opensAt: opensAt(day, speed), wanted, demand: demandOf(village), cartRoom: CART_ROOM, last };
}

function ownSide(farm: VillageFarm): VillageSnapshot['own'] {
  const level = farmLevel(farm);
  return {
    coins: farm.coins,
    xp: xpOf(farm),
    levelXp: xpFor(level),
    nextLevelXp: xpFor(level + 1),
    store: storeOf(farm),
    storeRoom: storeRoom(estateOf(farm)),
    cart: cartOf(farm),
    soil: farm.plots.map((_, i) => farm.soil?.[i] ?? null),
    orders: ordersOf(farm),
  };
}
