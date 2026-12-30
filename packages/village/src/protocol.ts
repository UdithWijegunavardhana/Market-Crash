import { landPrice, MAX_PLOTS } from '@party/farming';
import { CRATES, VILLAGE_CROPS, type VillageCropDef, type VillageCropId } from './crops';
import { type AnimalDef, type AnimalKind, ANIMALS, type Estate, estateOf, growTime, refundOf, salePrice, storeRoom, type UpgradeDef, type UpgradeId, UPGRADES } from './estate';
import { xpFor } from './level';
import { cratePrices } from './market';
import { projectOf } from './goal';
import { CART_ROOM, demandOf, type MarketDayReport, opensAt } from './marketDay';
import { type Offer, offersOf } from './offers';
import type { Order } from './orders';
import { earnedOf, weekEndsAt } from './ranking';
import { cartOf, farmIn, farmLevel, MINUTE_MS, ordersOf, type Planting, seedCost, type Store, storeOf, storeSize, type Village, type VillageFarm, xpOf } from './rules';
import type { Rumour } from './rumour';
import { LINES, messagesOf, wordsOf } from './talk';
import { upToDate } from './upToDate';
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
  Say: 'village:say',
  Help: 'village:help',
  Offer: 'village:offer',
  AnswerOffer: 'village:answerOffer',
  TakeBackOffer: 'village:takeBackOffer',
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
    /** Such as "carrots", for the middle of a sentence. */
    many: string;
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
    /** From half an hour before the market opens. Sometimes wrong. */
    rumour: Rumour | null;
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
    /** Offers to you and from you. Nobody else sees them. */
    offers: Offer[];
  };
  /** What a farmer can say. The text has {crop} where one goes. */
  lines: { id: string; text: string }[];
  /** What was said last, oldest first. */
  messages: { id: number; farm: string; text: string; at: number }[];
  ranking: {
    endsAt: number;
    /** Who won the last week, or null. */
    champion: { farm: string; earned: number } | null;
  };
  /** What everybody works on together. */
  goal: {
    /** bridge, fountain, garden, statue or feast. The first ones are built in this order. */
    project: string;
    name: string;
    /** How many were reached before. */
    number: number;
    wants: { crop: VillageCropId; crates: number; got: number }[];
    /** Crates by farm. */
    helpers: Record<string, number>;
    /** What every farm gets in the end. */
    pays: number;
    xp: number;
  };
  farms: {
    id: string;
    name: string;
    online: boolean;
    level: number;
    /** Whether there is anything on the cart. What it is stays secret until the market. */
    coming: boolean;
    /** Coins from the market days of this week. */
    weekEarned: number;
    /** Weeks won. */
    trophies: number;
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

export function snapshotFor(saved: Village, farmId: string, online: ReadonlySet<string>, now: number, speed = 1): VillageSnapshot {
  const village = upToDate(saved, now, speed);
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
    marketDay: marketDaySide(village, speed),
    own: ownSide(village, mine),
    lines: LINES.map(({ id, text }) => ({ id, text })),
    messages: messagesOf(village).map((message) => ({ id: message.id, farm: message.farm, text: wordsOf(message), at: message.at })),
    ranking: { endsAt: weekEndsAt(village.week!.week, speed), champion: village.week!.champion ?? null },
    goal: goalSide(village),
    farms: village.farms.map((farm) => ({
      id: farm.id,
      name: farm.name,
      online: online.has(farm.id),
      level: farmLevel(farm),
      coming: storeSize(cartOf(farm)) > 0,
      weekEarned: earnedOf(village, farm.id),
      trophies: farm.trophies ?? 0,
      plots: farm === mine ? farm.plots : farm.plots.map((planting) => planting && COVERED),
      landPrice: farm.plots.length < MAX_PLOTS ? landPrice(farm.plots.length) : null,
      estate: estateOf(farm),
    })),
  };
}

function cropFor(village: Village, farm: VillageFarm, crop: VillageCropDef, now: number, speed: number): VillageSnapshot['crops'][number] {
  const { id, name, many, level, pickings } = crop;
  const estate = estateOf(farm);
  const growMs = growTime(estate, crop.growMinutes * MINUTE_MS);
  const have = storeOf(farm)[id] ?? 0;
  const prices = cratePrices(village, estate, id, Math.max(1, have), now, speed);
  return {
    id,
    name,
    many,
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

function marketDaySide(village: Village, speed: number): VillageSnapshot['marketDay'] {
  const { day, wanted, rumour = null, last = null } = village.marketDay!;
  return { opensAt: opensAt(day, speed), wanted, demand: demandOf(village), cartRoom: CART_ROOM, rumour, last };
}

function goalSide(village: Village): VillageSnapshot['goal'] {
  const { number, wants, got, helpers, pays, xp } = village.goal!;
  return { ...projectOf(number), number, wants: wants.map(({ crop, crates }) => ({ crop, crates, got: got[crop] ?? 0 })), helpers, pays, xp };
}

function ownSide(village: Village, farm: VillageFarm): VillageSnapshot['own'] {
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
    offers: offersOf(village).filter(({ from, to }) => from === farm.id || to === farm.id),
  };
}
