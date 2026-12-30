import { landPrice, MAX_PLOTS } from '@party/farming';
import { CRATES, VILLAGE_CROPS, type VillageCropDef, type VillageCropId } from './crops';
import { type AnimalDef, type AnimalKind, ANIMALS, type Estate, estateOf, refundOf, salePrice, storeRoom, type UpgradeDef, type UpgradeId, UPGRADES } from './estate';
import { xpFor } from './level';
import { cratePrices } from './market';
import { averageIn, canCompete, CONTEST_PRIZE, type ContestResult, villageName } from './contest';
import { projectOf } from './goal';
import { founderOf } from './leaving';
import { GUESS_PRIZE } from './guess';
import { CART_ROOM, demandOf, type MarketDayReport, opensAt } from './marketDay';
import { type Offer, offersOf } from './offers';
import type { Order } from './orders';
import { earnedOf, weekEndsAt } from './ranking';
import { cartOf, farmIn, farmLevel, ordersOf, type Planting, seedCost, type Store, storeOf, storeSize, type Village, type VillageFarm, xpOf } from './rules';
import { MINUTE_MS } from './time';
import type { Rumour } from './rumour';
import { growMsOf, SEASON_PRIZE, seasonEndsAt, themeOf } from './season';
import { LINES, messagesOf, wordsOf } from './talk';
import { broughtTo, townOrderEndsAt } from './townOrder';
import { upToDate } from './upToDate';
import { wateredBy } from './watering';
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
  Guess: 'village:guess',
  Deliver: 'village:deliver',
  Decline: 'village:decline',
  Say: 'village:say',
  Help: 'village:help',
  Offer: 'village:offer',
  AnswerOffer: 'village:answerOffer',
  TakeBackOffer: 'village:takeBackOffer',
  /** Waters a plant of a neighbour. */
  Water: 'village:water',
  /** Brings crates to the order of the town. */
  Supply: 'village:supply',
  /** Sends a neighbour away for good. Only for the founder. */
  Remove: 'village:remove',
  /** Server to client: a VillageSnapshot after every change, or null when the receiver has to leave. */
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
  /** What other villages know it by. */
  name: string;
  /** Farm id of who made the village, and may send others away. */
  founder: string;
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
    /** Coins for guessing which crop most crates come of. */
    guessPrize: number;
  };
  /** What happened on the last market days, newest first. Each story is a few sentences. */
  stories: { at: number; lines: string[] }[];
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
    /** Your guess for the next market day. Nobody else sees it. */
    guess: VillageCropId | null;
    /** What each plot grew last. */
    soil: (VillageCropId | null)[];
    /** Some may only start later. */
    orders: Order[];
    /** Offers to you and from you. Nobody else sees them. */
    offers: Offer[];
    /** Seeds that still cost you half. */
    starterSeeds: number;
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
  season: {
    /** spring, summer, autumn or winter. */
    id: string;
    name: string;
    endsAt: number;
    /** These grow faster now. */
    crops: readonly VillageCropId[];
    /** Coins for the best farm of the season. */
    prize: number;
    /** Who won the last season, or null. */
    champion: { farm: string; earned: number } | null;
  };
  /** This week against another village, in average coins of a farm. Null for a village that cannot take part. */
  contest: {
    /** Null while there is no other village yet. */
    rival: string | null;
    ours: number;
    theirs: number;
    /** For every farm of the village that wins. */
    prize: number;
    /** How the last one ended, or null. */
    last: Omit<ContestResult, 'week'> | null;
  } | null;
  /** One crop that the town needs a lot of. */
  townOrder: {
    crop: VillageCropId;
    crates: number;
    got: number;
    /** What you brought. How much the others did is secret. */
    mine: number;
    /** For each crate at once, and more for each if all of them come in time. */
    pays: number;
    bonus: number;
    endsAt: number;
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
    /** Coins from the market days of this season, and seasons won. */
    seasonEarned: number;
    crowns: number;
    /** Whether you watered there since the last market. */
    watered: boolean;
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

/** The other village of this week's contest, as far as it may be known. */
export interface Standing {
  name: string;
  average: number;
}

export function snapshotFor(saved: Village, farmId: string, online: ReadonlySet<string>, now: number, speed = 1, rival: Standing | null = null): VillageSnapshot {
  const village = upToDate(saved, now, speed);
  const mine = farmIn(village, farmId);
  const watered = wateredBy(village, farmId, village.marketDay!.day);
  return {
    serverTime: now,
    code: village.code,
    name: villageName(village),
    founder: founderOf(village),
    you: farmId,
    maxPlots: MAX_PLOTS,
    marketOnly: village.friends ?? false,
    weather: forecast(village.id, now, speed),
    crops: VILLAGE_CROPS.map((crop) => cropFor(village, mine, crop, now, speed)),
    shop: SHOP,
    marketDay: marketDaySide(village, speed),
    stories: (village.stories ?? []).map(({ day, lines }) => ({ at: opensAt(day, speed), lines })),
    own: ownSide(village, mine),
    lines: LINES.map(({ id, text }) => ({ id, text })),
    messages: messagesOf(village).map((message) => ({ id: message.id, farm: message.farm, text: wordsOf(village, message), at: message.at })),
    ranking: { endsAt: weekEndsAt(village.week!.week, speed), champion: village.week!.champion ?? null },
    season: seasonSide(village, speed),
    contest: canCompete(village) ? contestSide(village, rival) : null,
    townOrder: townOrderSide(village, farmId, speed),
    goal: goalSide(village),
    farms: village.farms.map((farm) => ({
      id: farm.id,
      name: farm.name,
      online: online.has(farm.id),
      level: farmLevel(farm),
      coming: storeSize(cartOf(farm)) > 0,
      weekEarned: earnedOf(village, farm.id),
      trophies: farm.trophies ?? 0,
      seasonEarned: village.season!.earned[farm.id] ?? 0,
      crowns: farm.crowns ?? 0,
      watered: watered.includes(farm.id),
      plots: farm === mine ? farm.plots : farm.plots.map((planting) => planting && COVERED),
      landPrice: farm.plots.length < MAX_PLOTS ? landPrice(farm.plots.length) : null,
      estate: estateOf(farm),
    })),
  };
}

function cropFor(village: Village, farm: VillageFarm, crop: VillageCropDef, now: number, speed: number): VillageSnapshot['crops'][number] {
  const { id, name, many, level, pickings } = crop;
  const estate = estateOf(farm);
  const growMs = growMsOf(estate, id, crop.growMinutes, now, speed);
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
    regrowMinutes: Math.ceil(growMsOf(estate, id, crop.regrowMinutes, now, speed) / MINUTE_MS),
    growMinutes: Math.ceil(growMs / MINUTE_MS),
    growMinutesNow: Math.ceil(((ripeAt(village.id, id, growMs, now, speed) - now) * speed) / MINUTE_MS),
    growth: growthOf(id),
  };
}

function marketDaySide(village: Village, speed: number): VillageSnapshot['marketDay'] {
  const { day, wanted, rumour = null, last = null } = village.marketDay!;
  return { opensAt: opensAt(day, speed), wanted, demand: demandOf(village), cartRoom: CART_ROOM, rumour, last, guessPrize: GUESS_PRIZE };
}

function seasonSide(village: Village, speed: number): VillageSnapshot['season'] {
  const { season, champion = null } = village.season!;
  return { ...themeOf(season), endsAt: seasonEndsAt(season, speed), prize: SEASON_PRIZE, champion };
}

function contestSide(village: Village, rival: Standing | null): VillageSnapshot['contest'] {
  const { contest: last } = village;
  return {
    rival: rival?.name ?? null,
    ours: averageIn(village, village.week!.week),
    theirs: rival?.average ?? 0,
    prize: CONTEST_PRIZE,
    last: last ? { rival: last.rival, ours: last.ours, theirs: last.theirs } : null,
  };
}

function townOrderSide(village: Village, farmId: string, speed: number): VillageSnapshot['townOrder'] {
  const { number, crop, crates, pays, bonus, brought } = village.townOrder!;
  return { crop, crates, got: broughtTo(village.townOrder!), mine: brought[farmId] ?? 0, pays, bonus, endsAt: townOrderEndsAt(number, speed) };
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
    guess: farm.guess ?? null,
    soil: farm.plots.map((_, i) => farm.soil?.[i] ?? null),
    orders: ordersOf(farm),
    offers: offersOf(village).filter(({ from, to }) => from === farm.id || to === farm.id),
    starterSeeds: farm.starterSeeds ?? 0,
  };
}
