import { hash } from './chance';
import type { Village } from './rules';

/** For every farm of the village that wins a week. */
export const CONTEST_PRIZE = 100;
const FIRST = ['Willow', 'Sunny', 'Clover', 'River', 'Maple', 'Honey', 'Windy', 'Golden', 'Misty', 'Apple', 'Stone', 'Meadow'];
const SECOND = ['Hill', 'Brook', 'Valley', 'Bridge', 'Field', 'Hollow', 'Corner', 'Ridge', 'Grove', 'Pond', 'Gate', 'End'];

/** How a village did against another one. Coins are the average of its farms, so its size does not matter. */
export interface ContestResult {
  week: number;
  rival: string;
  ours: number;
  theirs: number;
}

/** A name to show to other villages. The code would let them in, and names of players are none of their business. */
export const villageName = ({ id }: Pick<Village, 'id'>): string => `${FIRST[hash(`${id}:first`) % FIRST.length]} ${SECOND[hash(`${id}:second`) % SECOND.length]}`;

export const canCompete = (village: Village): boolean => village.friends === true && village.farms.length > 1;

/** What the farms earned at the markets of a week on average, now or later. */
export function averageIn(village: Village, week: number): number {
  if (village.week?.week === week) return averageOf(village, village.week.earned);
  return village.week?.past?.find((past) => past.week === week)?.average ?? 0;
}

export function averageOf(village: Village, earned: Record<string, number>): number {
  return Math.round(Object.values(earned).reduce((sum, coins) => sum + coins, 0) / Math.max(1, village.farms.length));
}

/** Ends a week against another village. */
export function finishContest(village: Village, rival: Village, week: number): Village {
  const result: ContestResult = { week, rival: villageName(rival), ours: averageIn(village, week), theirs: averageIn(rival, week) };
  const farms = result.ours > result.theirs ? village.farms.map((farm) => ({ ...farm, coins: farm.coins + CONTEST_PRIZE })) : village.farms;
  return { ...village, farms, contest: result };
}
