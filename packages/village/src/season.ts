import type { VillageCropId } from './crops';
import { type Estate, growTime } from './estate';
import { weekAt, weekEndsAt } from './ranking';
import type { Village } from './rules';
import { MINUTE_MS } from './time';

const WEEKS = 4;
const FASTER = 1.25;
export const SEASON_PRIZE = 300;

/** What is in season grows faster. That is tempting for everyone, so it easily gets crowded at the market. */
const SEASONS: readonly { id: string; name: string; crops: readonly VillageCropId[] }[] = [
  { id: 'spring', name: 'Spring', crops: ['beans', 'cabbage', 'strawberry'] },
  { id: 'summer', name: 'Summer', crops: ['carrot', 'tomato', 'eggplant', 'watermelon'] },
  { id: 'autumn', name: 'Autumn', crops: ['potato', 'corn', 'pumpkin'] },
  { id: 'winter', name: 'Winter', crops: ['beans', 'rice', 'chili'] },
];

/** What everyone earned on the market days of a season. */
export interface SeasonTally {
  /** Counts up through time. */
  season: number;
  /** Coins by farm. */
  earned: Record<string, number>;
  /** Who earned most in the last season that anybody sold something. */
  champion?: { farm: string; earned: number };
}

export const seasonOfWeek = (week: number): number => Math.floor(week / WEEKS);
export const seasonAt = (now: number, speed = 1): number => seasonOfWeek(weekAt(now, speed));
export const seasonEndsAt = (season: number, speed = 1): number => weekEndsAt((season + 1) * WEEKS - 1, speed);
export const themeOf = (season: number) => SEASONS[season % SEASONS.length];

/** How long a crop needs with these tools, if it starts now, in ordinary weather. */
export function growMsOf(estate: Estate, crop: VillageCropId, minutes: number, now: number, speed = 1): number {
  const ms = growTime(estate, minutes * MINUTE_MS);
  return themeOf(seasonAt(now, speed)).crops.includes(crop) ? ms / FASTER : ms;
}

/** Begins a new season when it is time. The best farm of the last one gets a crown and coins. Farms stay as they are. */
export function turnSeason(village: Village, season: number): Village {
  const last = village.season;
  if (last && last.season >= season) return village;
  const champion = last && championOf(village, last.earned);
  const next: SeasonTally = { season, earned: {}, ...((champion ?? last?.champion) && { champion: champion ?? last?.champion }) };
  if (!champion) return { ...village, season: next };
  const farms = village.farms.map((farm) => (farm.id === champion.farm ? { ...farm, coins: farm.coins + SEASON_PRIZE, crowns: (farm.crowns ?? 0) + 1 } : farm));
  return { ...village, season: next, farms };
}

/** The farm that earned most. Winning needs a rival. */
export function championOf(village: Village, earned: Record<string, number>): { farm: string; earned: number } | undefined {
  if (village.farms.length < 2) return undefined;
  const best = village.farms.reduce((top, { id }) => ((earned[id] ?? 0) > (earned[top] ?? 0) ? id : top), village.farms[0].id);
  return earned[best] ? { farm: best, earned: earned[best] } : undefined;
}
