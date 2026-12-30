import { RoomError } from '@party/engine';
import { hash } from './chance';
import { villageCrop, type VillageCropId } from './crops';
import { count } from './profile';
import { knownToAll, type Store, storeSize, takeCrates, updateFarm, type Village, xpOf } from './rules';

const PROJECTS = [
  { project: 'bridge', name: 'Bridge over the pond' },
  { project: 'fountain', name: 'Fountain' },
  { project: 'garden', name: 'Flower garden' },
  { project: 'statue', name: 'Golden pumpkin' },
] as const;
const FEAST = { project: 'feast', name: 'Harvest feast' } as const;

const FEWEST_CRATES = 8;
const CRATES_PER_PROJECT = 4;
const MOST_CRATES = 28;
const BONUS = 1.5;

/** What the village builds or celebrates together. */
export interface Goal {
  /** How many were reached before. */
  number: number;
  /** Farms there were when it was drawn. */
  farms: number;
  wants: { crop: VillageCropId; crates: number }[];
  /** Crates brought so far, by crop and by farm. */
  got: Store;
  helpers: Record<string, number>;
  /** For every farm in the village. */
  pays: number;
  xp: number;
}

/** Projects come first. After the last one, there is always another feast. */
export const projectOf = (number: number) => PROJECTS[number] ?? FEAST;

/** Sets the next goal. While nobody has helped yet, it grows with every farm that joins. */
export function drawGoal(village: Village): Village {
  const { goal, farms } = village;
  if (farms.length === 0 || (goal && (goal.farms === farms.length || storeSize(goal.got) > 0))) return village;
  return { ...village, goal: newGoal(village, goal?.number ?? 0) };
}

/** Brings crates from the store. When the last one arrives, every farm gets the reward. */
export function helpVillage(village: Village, farmId: string, crop: unknown, crates: unknown): Village {
  const { goal } = village;
  const missing = goal ? missingOf(goal, crop) : 0;
  if (!goal || missing === 0) throw new RoomError('bad_move', 'The village does not need that now');
  let brought = 0;
  const helped = updateFarm(village, farmId, (farm) => {
    const taken = takeCrates(farm, crop, typeof crates === 'number' ? Math.min(crates, missing) : crates);
    brought = taken.crates;
    return count({ ...farm, store: taken.left }, 'helped', brought);
  });
  const id = crop as VillageCropId;
  const next: Goal = {
    ...goal,
    got: { ...goal.got, [id]: (goal.got[id] ?? 0) + brought },
    helpers: { ...goal.helpers, [farmId]: (goal.helpers[farmId] ?? 0) + brought },
  };
  if (next.wants.some((want) => missingOf(next, want.crop) > 0)) return { ...helped, goal: next };
  const paid = { ...helped, farms: helped.farms.map((farm) => ({ ...farm, coins: farm.coins + goal.pays, xp: xpOf(farm) + goal.xp })) };
  return { ...paid, goal: newGoal(paid, goal.number + 1) };
}

function missingOf(goal: Goal, crop: unknown): number {
  const want = goal.wants.find((wanted) => wanted.crop === crop);
  return want ? want.crates - (goal.got[want.crop] ?? 0) : 0;
}

function newGoal(village: Village, number: number): Goal {
  const known = knownToAll(village);
  const first = hash(`${village.id}:goal:${number}`) % known.length;
  const second = (first + 1 + (hash(`${village.id}:goal:${number}:second`) % (known.length - 1))) % known.length;
  const each = Math.min(MOST_CRATES, FEWEST_CRATES + number * CRATES_PER_PROJECT) / 2;
  const crops = [known[first], known[second]];
  const worth = crops.reduce((sum, { id }) => sum + villageCrop(id).price * each, 0);
  return {
    number,
    farms: village.farms.length,
    wants: crops.map(({ id }) => ({ crop: id, crates: each * village.farms.length })),
    got: {},
    helpers: {},
    pays: Math.round(worth * BONUS),
    xp: Math.round(worth / 2),
  };
}
