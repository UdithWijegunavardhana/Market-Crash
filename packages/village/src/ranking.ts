import type { MarketDayReport } from './marketDay';
import { opensAt } from './marketDay';
import { averageOf } from './contest';
import type { Village } from './rules';
import { championOf, seasonOfWeek, turnSeason } from './season';

const DAY_MS = 24 * 60 * 60_000;
const WEEK_MS = 7 * DAY_MS;
/** Time began on a Thursday, and weeks begin on Monday. */
const MONDAY_MS = 3 * DAY_MS;
const PAST_WEEKS = 4;

/** What everyone earned on the market days of a week. */
export interface MarketWeek {
  /** Counts up through time. */
  week: number;
  /** Coins by farm. */
  earned: Record<string, number>;
  /** Who earned most in the last week that anybody sold something. */
  champion?: { farm: string; earned: number };
  /** Average coins of a farm in the last weeks, newest first. */
  past?: { week: number; average: number }[];
}

export const weekAt = (now: number, speed = 1): number => Math.floor((now * speed + MONDAY_MS) / WEEK_MS);

export const weekEndsAt = (week: number, speed = 1): number => Math.ceil(((week + 1) * WEEK_MS - MONDAY_MS) / speed);

export const earnedOf = (village: Village, farmId: string): number => village.week?.earned[farmId] ?? 0;

/** Adds a market day to the week and the season that it ended in. */
export function countEarnings(village: Village, report: MarketDayReport, speed = 1): Village {
  const week = weekAt(opensAt(report.day, speed) - 1, speed);
  const counted = turnSeason(turnWeek(village, week), seasonOfWeek(week));
  const add = (earned: Record<string, number>) => ({ ...earned, ...Object.fromEntries(report.farms.map((farm) => [farm.id, (earned[farm.id] ?? 0) + farm.earned])) });
  return { ...counted, week: { ...counted.week!, earned: add(counted.week!.earned) }, season: { ...counted.season!, earned: add(counted.season!.earned) } };
}

/** Begins a new week when it is time, and gives the best farm of the last one a trophy. Winning needs a rival. */
export function turnWeek(village: Village, week: number): Village {
  const last = village.week;
  if (last && last.week >= week) return village;
  const champion = last && championOf(village, last.earned);
  const past = last && [{ week: last.week, average: averageOf(village, last.earned) }, ...(last.past ?? [])].slice(0, PAST_WEEKS);
  const next: MarketWeek = { ...last, week, earned: {}, ...(past && { past }), ...(champion && { champion }) };
  if (!champion) return { ...village, week: next };
  return { ...village, week: next, farms: village.farms.map((farm) => (farm.id === champion.farm ? { ...farm, trophies: (farm.trophies ?? 0) + 1 } : farm)) };
}
