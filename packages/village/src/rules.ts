import { cleanName, RoomError } from '@party/engine';
import { cropById, CROPS, type CropId, landPrice, MAX_PLOTS, START_MONEY, START_PLOTS } from '@party/farming';
import { type Estate, estateOf, growTime, salePrice } from './estate';
import { ripeAt } from './weather';

export const MAX_FARMS = 8;
export const MINUTE_MS = 60_000;

/** How long each crop takes from seed to harvest in ordinary weather. Slow crops earn more per visit, quick ones more per hour. */
export const GROW_MINUTES: Record<CropId, number> = {
  beans: 5,
  carrot: 15,
  rice: 60,
  tomato: 120,
  chili: 240,
  pumpkin: 480,
};

/** A growing or ripe crop. Times are fixed when planting, so later balance changes never move them. */
export interface Planting {
  crop: CropId;
  plantedAt: number;
  readyAt: number;
}

export interface VillageFarm {
  id: string;
  name: string;
  coins: number;
  /** One entry per owned plot, null when nothing is planted. */
  plots: (Planting | null)[];
  /** Missing on farms saved before there was anything to build. Read it with estateOf. */
  estate?: Estate;
}

export interface Village {
  id: string;
  code: string;
  createdAt: number;
  farms: VillageFarm[];
}

const CHEAPEST_SEED = Math.min(...CROPS.map((crop) => crop.seedCost));

export function newVillage(id: string, code: string, now: number): Village {
  return { id, code, createdAt: now, farms: [] };
}

export function addFarm(village: Village, farmId: string, rawName: unknown): Village {
  if (village.farms.length >= MAX_FARMS) throw new RoomError('full', 'This village has no free farms left');
  const farm: VillageFarm = {
    id: farmId,
    name: cleanName(rawName),
    coins: START_MONEY,
    plots: Array.from({ length: START_PLOTS }, () => null),
  };
  return { ...village, farms: [...village.farms, farm] };
}

/** @param speed Time in the village, weather included, runs this many times faster. For testing. */
export function plant(village: Village, farmId: string, plot: unknown, crop: unknown, now: number, speed = 1): Village {
  return updateFarm(village, farmId, (farm) => {
    const index = ownedPlot(farm, plot);
    const seed = CROPS.find((c) => c.id === crop);
    if (!seed) throw new RoomError('bad_request', 'Unknown crop');
    if (farm.plots[index]) throw new RoomError('bad_move', 'Something is already growing there');
    if (farm.coins < seed.seedCost) throw new RoomError('bad_move', `Not enough coins for ${seed.name}`);
    const readyAt = ripeAt(village.id, seed.id, growTime(estateOf(farm), GROW_MINUTES[seed.id] * MINUTE_MS), now, speed);
    return {
      ...farm,
      coins: farm.coins - seed.seedCost,
      plots: farm.plots.map((planting, i) => (i === index ? { crop: seed.id, plantedAt: now, readyAt } : planting)),
    };
  });
}

/** Sells every crop in the given plots. All of them must be ripe. */
export function harvest(village: Village, farmId: string, rawPlots: unknown, now: number): Village {
  return updateFarm(village, farmId, (farm) => {
    if (!Array.isArray(rawPlots) || rawPlots.length === 0) throw new RoomError('bad_request', 'Choose a plot to harvest');
    const picked = new Set(rawPlots.map((plot) => ownedPlot(farm, plot)));
    let coins = farm.coins;
    for (const index of picked) {
      const planting = farm.plots[index];
      if (!planting) throw new RoomError('bad_move', 'Nothing is planted there');
      if (planting.readyAt > now) throw new RoomError('bad_move', `${cropById(planting.crop).name} is not ripe yet`);
      coins += salePrice(estateOf(farm), cropById(planting.crop).basePrice);
    }
    return { ...farm, coins, plots: farm.plots.map((planting, index) => (picked.has(index) ? null : planting)) };
  });
}

/** Buys the next plot. */
export function buyLand(village: Village, farmId: string): Village {
  return updateFarm(village, farmId, (farm) => {
    if (farm.plots.length >= MAX_PLOTS) throw new RoomError('bad_move', `A farm can have at most ${MAX_PLOTS} plots`);
    return { ...spend(farm, landPrice(farm.plots.length), 'land'), plots: [...farm.plots, null] };
  });
}

/** Pays for something. It always leaves enough for one seed, so nobody can get stuck without coins. */
export function spend(farm: VillageFarm, price: number, what: string): VillageFarm {
  if (farm.coins < price + CHEAPEST_SEED) {
    throw new RoomError('bad_move', `You need ${price + CHEAPEST_SEED} coins: ${price} for ${what} and ${CHEAPEST_SEED} for seed`);
  }
  return { ...farm, coins: farm.coins - price };
}

export function updateFarm(village: Village, farmId: string, change: (farm: VillageFarm) => VillageFarm): Village {
  if (!village.farms.some((farm) => farm.id === farmId)) throw new RoomError('not_found', 'Farm not found');
  return { ...village, farms: village.farms.map((farm) => (farm.id === farmId ? change(farm) : farm)) };
}

function ownedPlot(farm: VillageFarm, plot: unknown): number {
  if (typeof plot !== 'number' || !Number.isInteger(plot) || plot < 0 || plot >= farm.plots.length) {
    throw new RoomError('bad_request', 'You do not own that plot');
  }
  return plot;
}
