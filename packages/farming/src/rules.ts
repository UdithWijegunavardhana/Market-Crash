import type { PlayerId, PlayerInfo, Rng } from '@party/engine';

// ------------------------------------------------------------------ data

export type CropId = 'carrot' | 'beans' | 'rice' | 'tomato' | 'chili' | 'pumpkin';

export interface CropDef {
  id: CropId;
  name: string;
  emoji: string;
  /** Cost to plant one plot. */
  seedCost: number;
  /** Sale price per plot's harvest when supply matches expectation. */
  basePrice: number;
}

export const CROPS: readonly CropDef[] = [
  { id: 'beans', name: 'Beans', emoji: '🫘', seedCost: 8, basePrice: 18 },
  { id: 'carrot', name: 'Carrot', emoji: '🥕', seedCost: 10, basePrice: 24 },
  { id: 'rice', name: 'Rice', emoji: '🌾', seedCost: 15, basePrice: 34 },
  { id: 'tomato', name: 'Tomato', emoji: '🍅', seedCost: 20, basePrice: 46 },
  { id: 'chili', name: 'Chili', emoji: '🌶️', seedCost: 25, basePrice: 60 },
  { id: 'pumpkin', name: 'Pumpkin', emoji: '🎃', seedCost: 32, basePrice: 80 },
];

export const CROP_IDS = CROPS.map((c) => c.id);
export const cropById = (id: CropId) => CROPS.find((c) => c.id === id)!;

/** Price multiplier never leaves this band, so a crash hurts but never zeroes out. */
export const MIN_PRICE_FACTOR = 0.25;
export const MAX_PRICE_FACTOR = 2.2;
export const START_MONEY = 100;
export const START_PLOTS = 3;
export const MAX_PLOTS = 12;
/** Money guaranteed at the start of each season so nobody is knocked out. */
export const SEED_GRANT_FLOOR = 25;
/** Counted towards final net worth for each plot owned. */
export const LAND_VALUE = 20;

export const landPrice = (plots: number) => 40 + 10 * plots;

// ------------------------------------------------------------------ events

export type EventKind = 'festival' | 'export' | 'drought' | 'pests' | 'bumper' | 'calm' | 'storm';

export interface MarketEvent {
  kind: EventKind;
  crop?: CropId;
  title: string;
  description: string;
  /** Multiplies the crop's price (or every crop when crop is undefined). */
  priceFactor?: number;
  /** Multiplies the harvest per plot. */
  yieldFactor?: number;
}

function makeEvent(kind: EventKind, crop?: CropId): MarketEvent {
  const c = crop ? cropById(crop) : undefined;
  switch (kind) {
    case 'festival':
      return { kind, crop, title: `${c!.emoji} ${c!.name} festival`, description: `Demand for ${c!.name} is up 50%.`, priceFactor: 1.5 };
    case 'export':
      return { kind, crop, title: `🚢 Export order`, description: `A buyer from abroad wants ${c!.name}. Price up 80%.`, priceFactor: 1.8 };
    case 'drought':
      return { kind, crop, title: `☀️ Drought`, description: `${c!.name} fields dry out. Harvest halved.`, yieldFactor: 0.5 };
    case 'pests':
      return { kind, crop, title: `🐛 Pests`, description: `Bugs eat 40% of the ${c!.name} harvest.`, yieldFactor: 0.6 };
    case 'storm':
      return { kind, crop, title: `⛈️ Surprise storm`, description: `A storm flattened ${c!.name}. Harvest down 70%.`, yieldFactor: 0.3 };
    case 'bumper':
      return { kind, title: `🌈 Perfect weather`, description: `Every crop yields 20% more.`, yieldFactor: 1.2 };
    case 'calm':
      return { kind, title: `🌤️ Quiet season`, description: `Nothing unusual. Pure mind games.` };
  }
}

/** Announced at the start of a season, so everyone can react (and herd). */
export function rollForecast(rng: Rng, season: number): MarketEvent {
  if (season === 1) return makeEvent('calm');
  const roll = rng.next();
  if (roll < 0.25) return makeEvent('calm');
  if (roll < 0.45) return makeEvent('festival', rng.pick(CROP_IDS));
  if (roll < 0.6) return makeEvent('export', rng.pick(CROP_IDS));
  if (roll < 0.75) return makeEvent('drought', rng.pick(CROP_IDS));
  if (roll < 0.88) return makeEvent('pests', rng.pick(CROP_IDS));
  return makeEvent('bumper');
}

/** Only revealed at harvest. Rare, to keep a little chaos. */
export function rollSurprise(rng: Rng): MarketEvent | null {
  return rng.next() < 0.15 ? makeEvent('storm', rng.pick(CROP_IDS)) : null;
}

// ------------------------------------------------------------------ state

export interface FarmingConfig {
  seasons: number;
  /** Open discussion before planting. 0 skips it. */
  talkSeconds: number;
  plantSeconds: number;
  harvestSeconds: number;
}

export const DEFAULT_CONFIG: FarmingConfig = {
  seasons: 10,
  talkSeconds: 20,
  plantSeconds: 40,
  harvestSeconds: 15,
};

export type Allocation = Partial<Record<CropId, number>>;

export interface PlantMove {
  /** Plots per crop. */
  plant: Allocation;
  /** Extra plots to buy this season. They are ready next season. */
  buyLand: number;
}

export interface Farmer {
  id: PlayerId;
  name: string;
  isBot: boolean;
  money: number;
  plots: number;
  /** Bot personality, also used for autopilot. */
  style: BotStyle;
}

export type BotStyle = 'chaser' | 'contrarian' | 'safe' | 'gambler';

export interface FarmerHarvest {
  playerId: PlayerId;
  plant: Allocation;
  landBought: number;
  seedCost: number;
  landCost: number;
  revenue: number;
  profit: number;
  grant: number;
}

export interface HarvestReport {
  season: number;
  /** Final sale price per plot of each crop. */
  prices: Record<CropId, number>;
  /** Plots planted per crop across the whole village. */
  supply: Record<CropId, number>;
  forecast: MarketEvent;
  surprise: MarketEvent | null;
  farmers: FarmerHarvest[];
}

export type Stage = 'talk' | 'plant' | 'harvest' | 'end';

export interface FarmingState {
  config: FarmingConfig;
  season: number;
  stage: Stage;
  farmers: Farmer[];
  forecast: MarketEvent;
  history: HarvestReport[];
}

// ------------------------------------------------------------------ rules

export function setupFarm(players: PlayerInfo[], config: FarmingConfig, rng: Rng): FarmingState {
  const styles: BotStyle[] = ['chaser', 'contrarian', 'safe', 'gambler'];
  return {
    config,
    season: 1,
    stage: config.talkSeconds > 0 ? 'talk' : 'plant',
    farmers: players.map((p) => ({
      id: p.id,
      name: p.name,
      isBot: p.isBot,
      money: START_MONEY,
      plots: START_PLOTS,
      style: rng.pick(styles),
    })),
    forecast: rollForecast(rng, 1),
    history: [],
  };
}

export function plotsUsed(plant: Allocation): number {
  return CROP_IDS.reduce((sum, id) => sum + (plant[id] ?? 0), 0);
}

export function seedCostOf(plant: Allocation): number {
  return CROP_IDS.reduce((sum, id) => sum + (plant[id] ?? 0) * cropById(id).seedCost, 0);
}

export function landCostOf(currentPlots: number, buy: number): number {
  let total = 0;
  for (let i = 0; i < buy; i++) total += landPrice(currentPlots + i);
  return total;
}

/** Validate an untrusted move. Returns an error message or the cleaned move. */
export function validatePlant(farmer: Farmer, raw: unknown): { ok: true; move: PlantMove } | { ok: false; error: string } {
  if (!raw || typeof raw !== 'object') return { ok: false, error: 'Move must be an object' };
  const r = raw as { plant?: unknown; buyLand?: unknown };
  const plant: Allocation = {};
  if (r.plant !== undefined) {
    if (!r.plant || typeof r.plant !== 'object') return { ok: false, error: 'Bad planting plan' };
    for (const [key, value] of Object.entries(r.plant as Record<string, unknown>)) {
      if (!CROP_IDS.includes(key as CropId)) return { ok: false, error: `Unknown crop ${key}` };
      if (typeof value !== 'number' || !Number.isInteger(value) || value < 0) {
        return { ok: false, error: 'Plot counts must be whole numbers' };
      }
      if (value > 0) plant[key as CropId] = value;
    }
  }
  const buyLand = r.buyLand ?? 0;
  if (typeof buyLand !== 'number' || !Number.isInteger(buyLand) || buyLand < 0) {
    return { ok: false, error: 'Land purchase must be a whole number' };
  }
  if (plotsUsed(plant) > farmer.plots) return { ok: false, error: `You only have ${farmer.plots} plots` };
  if (farmer.plots + buyLand > MAX_PLOTS) return { ok: false, error: `A farm can have at most ${MAX_PLOTS} plots` };
  const cost = seedCostOf(plant) + landCostOf(farmer.plots, buyLand);
  if (cost > farmer.money) return { ok: false, error: `That costs ${cost} but you have ${farmer.money}` };
  return { ok: true, move: { plant, buyLand } };
}

/**
 * The heart of the game. Price per plot = base × expected supply ÷ actual supply,
 * clamped, then adjusted by events. Expected supply assumes plots spread evenly over all crops.
 */
export function computePrices(
  supply: Record<CropId, number>,
  totalPlots: number,
  events: (MarketEvent | null)[],
): Record<CropId, number> {
  const expected = Math.max(1, totalPlots / CROPS.length);
  const prices = {} as Record<CropId, number>;
  for (const crop of CROPS) {
    const actual = supply[crop.id];
    let factor = actual === 0 ? MAX_PRICE_FACTOR : expected / actual;
    factor = Math.min(MAX_PRICE_FACTOR, Math.max(MIN_PRICE_FACTOR, factor));
    for (const ev of events) {
      if (ev?.priceFactor && (!ev.crop || ev.crop === crop.id)) factor *= ev.priceFactor;
    }
    prices[crop.id] = Math.round(crop.basePrice * factor);
  }
  return prices;
}

export function yieldFactor(crop: CropId, events: (MarketEvent | null)[]): number {
  let f = 1;
  for (const ev of events) if (ev?.yieldFactor && (!ev.crop || ev.crop === crop)) f *= ev.yieldFactor;
  return f;
}

export function resolveHarvest(state: FarmingState, moves: Record<PlayerId, PlantMove>, rng: Rng): FarmingState {
  const supply = Object.fromEntries(CROP_IDS.map((id) => [id, 0])) as Record<CropId, number>;
  const cleanMoves = new Map<PlayerId, PlantMove>();
  for (const farmer of state.farmers) {
    const raw = moves[farmer.id];
    // Re-validate: money may not cover a move if rules change mid-phase. Invalid means fallow.
    const checked = raw ? validatePlant(farmer, raw) : null;
    const move = checked?.ok ? checked.move : { plant: {}, buyLand: 0 };
    cleanMoves.set(farmer.id, move);
    for (const id of CROP_IDS) supply[id] += move.plant[id] ?? 0;
  }
  const totalPlots = state.farmers.reduce((s, f) => s + f.plots, 0);
  const surprise = rollSurprise(rng);
  const events = [state.forecast, surprise];
  const prices = computePrices(supply, totalPlots, events);

  const reports: FarmerHarvest[] = [];
  const farmers = state.farmers.map((f) => {
    const move = cleanMoves.get(f.id)!;
    const seedCost = seedCostOf(move.plant);
    const landCost = landCostOf(f.plots, move.buyLand);
    let revenue = 0;
    for (const id of CROP_IDS) {
      const n = move.plant[id] ?? 0;
      if (n) revenue += Math.round(n * prices[id] * yieldFactor(id, events));
    }
    let money = f.money - seedCost - landCost + revenue;
    const isLast = state.season >= state.config.seasons;
    const grant = !isLast && money < SEED_GRANT_FLOOR ? SEED_GRANT_FLOOR - money : 0;
    money += grant;
    reports.push({
      playerId: f.id,
      plant: move.plant,
      landBought: move.buyLand,
      seedCost,
      landCost,
      revenue,
      profit: revenue - seedCost,
      grant,
    });
    return { ...f, money, plots: f.plots + move.buyLand };
  });

  const report: HarvestReport = { season: state.season, prices, supply, forecast: state.forecast, surprise, farmers: reports };
  return { ...state, farmers, stage: 'harvest', history: [...state.history, report] };
}

export function nextSeason(state: FarmingState, rng: Rng): FarmingState {
  if (state.season >= state.config.seasons) return { ...state, stage: 'end' };
  const season = state.season + 1;
  return {
    ...state,
    season,
    stage: state.config.talkSeconds > 0 ? 'talk' : 'plant',
    forecast: rollForecast(rng, season),
  };
}

export const netWorth = (f: Farmer) => f.money + f.plots * LAND_VALUE;

// ------------------------------------------------------------------ bots

/** Simple personalities so a village of bots shows the boom-and-bust cycle. */
export function botPlan(state: FarmingState, farmerId: PlayerId, rng: Rng): PlantMove {
  const f = state.farmers.find((x) => x.id === farmerId);
  if (!f) return { plant: {}, buyLand: 0 };
  const last = state.history[state.history.length - 1];
  const fc = state.forecast;
  const score = (id: CropId) => {
    const crop = cropById(id);
    let s = last ? last.prices[id] / crop.basePrice : 1;
    if (fc.crop === id && fc.priceFactor) s *= fc.priceFactor;
    if (fc.crop === id && fc.yieldFactor) s *= fc.yieldFactor;
    return s;
  };
  const ranked = [...CROP_IDS].sort((a, b) => score(b) - score(a));
  let picks: CropId[];
  switch (f.style) {
    case 'chaser':
      picks = [ranked[0]];
      break;
    case 'contrarian':
      picks = [ranked[ranked.length - 1], ranked[ranked.length - 2]];
      break;
    case 'safe':
      picks = rng.shuffle(CROP_IDS).slice(0, 3);
      break;
    case 'gambler':
      picks = [rng.pick(['pumpkin', 'chili', 'tomato'] as CropId[])];
      break;
  }
  if (rng.next() < 0.2) picks = [rng.pick(CROP_IDS)];

  const plant: Allocation = {};
  let money = f.money;
  // Keep some land money if rich.
  let buyLand = 0;
  if (f.plots < MAX_PLOTS && money > landPrice(f.plots) * 2.5 && state.season < state.config.seasons - 2) {
    buyLand = 1;
    money -= landPrice(f.plots);
  }
  for (let i = 0; i < f.plots; i++) {
    const options = [picks[i % picks.length], 'beans' as CropId];
    const crop = options.find((id) => cropById(id).seedCost <= money);
    if (!crop) break;
    plant[crop] = (plant[crop] ?? 0) + 1;
    money -= cropById(crop).seedCost;
  }
  return { plant, buyLand };
}

const BLUFFS = [
  (c: string) => `Going all in on ${c} this season 😏`,
  (c: string) => `${c} is the only smart pick, trust me`,
  (c: string) => `Nobody plant ${c}, it's mine`,
  (c: string) => `I'd stay away from ${c} if I were you...`,
  (c: string) => `Heard ${c} is about to crash`,
  () => `You all copied me last time 🙄`,
  () => `Who planted the same as me?? 😤`,
];

export function botBluff(rng: Rng): string {
  const crop = rng.pick(CROPS);
  return rng.pick(BLUFFS)(`${crop.emoji} ${crop.name}`);
}
