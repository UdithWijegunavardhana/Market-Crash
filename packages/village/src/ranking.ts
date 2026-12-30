import type { MarketDayReport } from './marketDay';
import { opensAt } from './marketDay';
import type { Village } from './rules';

const DAY_MS = 24 * 60 * 60_000;
const WEEK_MS = 7 * DAY_MS;
/** Time began on a Thursday, and weeks begin on Monday. */
const MONDAY_MS = 3 * DAY_MS;

/** What everyone earned on the market days of a week. */
export interface MarketWeek {
  /** Counts up through time. */
  week: number;
  /** Coins by farm. */
  earned: Record<string, number>;
  /** Who earned most in the last week that anybody sold something. */
  champion?: { farm: string; earned: number };
}

export const weekAt = (now: number, speed = 1): number => Math.floor((now * speed + MONDAY_MS) / WEEK_MS);

export const weekEndsAt = (week: number, speed = 1): number => Math.ceil(((week + 1) * WEEK_MS - MONDAY_MS) / speed);

export const earnedOf = (village: Village, farmId: string): number => village.week?.earned[farmId] ?? 0;

/** Adds a market day to the week that it ended in. */
export function countEarnings(village: Village, report: MarketDayReport, speed = 1): Village {
  const counted = turnWeek(village, weekAt(opensAt(report.day, speed) - 1, speed));
  const earned = Object.fromEntries(report.farms.map((farm) => [farm.id, earnedOf(counted, farm.id) + farm.earned]));
  return { ...counted, week: { ...counted.week!, earned: { ...counted.week!.earned, ...earned } } };
}

/** Begins a new week when it is time, and gives the best farm of the last one a trophy. Winning needs a rival. */
export function turnWeek(village: Village, week: number): Village {
  const last = village.week;
  if (last && last.week >= week) return village;
  const best = village.farms.length > 1 ? village.farms.reduce((top, farm) => (earnedOf(village, farm.id) > earnedOf(village, top.id) ? farm : top)) : undefined;
  const earned = best ? earnedOf(village, best.id) : 0;
  if (!best || earned === 0) return { ...village, week: { ...last, week, earned: {} } };
  return {
    ...village,
    week: { week, earned: {}, champion: { farm: best.id, earned } },
    farms: village.farms.map((farm) => (farm === best ? { ...farm, trophies: (farm.trophies ?? 0) + 1 } : farm)),
  };
}
