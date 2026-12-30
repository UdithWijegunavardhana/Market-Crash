import { RoomError } from '@party/engine';
import { villageCrop } from './crops';
import { count } from './profile';
import { farmIn, takeCrates, updateFarm, type Village, xpOf } from './rules';
import { seasonAt, seasonEndsAt } from './season';

/** Village time at the end of each season. A multiple of MARKET_SLOT_MS, so the news of it goes out on time. */
export const FESTIVAL_MS = 3 * 24 * 60 * 60_000;
export const FESTIVAL_STAGES = 3;
/** For the best farm, and for everyone when the square is fully decorated. */
export const ROSETTE_PRIZE = 150;
export const FEAST_PRIZE = 60;
const CRATES_PER_FARM = 8;

/** The village decorates the square, brings food and votes for the best farm. */
export interface Festival {
  season: number;
  /** Crates of food by farm. */
  food: Record<string, number>;
  /** Who voted for whom. Secret until it is over. */
  votes: Record<string, string>;
}

export interface FestivalResult {
  season: number;
  /** More than one when they got equally many votes. */
  winners: string[];
  votes: number;
}

export const festivalStartsAt = (season: number, speed = 1): number => Math.ceil(seasonEndsAt(season, speed) - FESTIVAL_MS / speed);
export const foodIn = ({ food }: Festival): number => Object.values(food).reduce((sum, crates) => sum + crates, 0);
export const foodWanted = (village: Village): number => CRATES_PER_FARM * village.farms.length;

/** From 0, a bare square, to FESTIVAL_STAGES. */
export const stageOf = (village: Village, festival: Festival): number => Math.min(FESTIVAL_STAGES, Math.floor((FESTIVAL_STAGES * foodIn(festival)) / foodWanted(village)));

/** Opens the festival in the last days of a season, and hands out the prizes after it. Needs neighbours. */
export function holdFestival(village: Village, now: number, speed = 1): Village {
  const season = seasonAt(now, speed);
  const { festival } = village;
  const over = festival && festival.season !== season ? finish(village, festival) : village;
  if (over.festival || over.farms.length < 2 || now < festivalStartsAt(season, speed)) return over;
  return { ...over, festival: { season, food: {}, votes: {} } };
}

export function bringFood(village: Village, farmId: string, crop: unknown, crates: unknown): Village {
  const festival = open(village);
  const missing = foodWanted(village) - foodIn(festival);
  if (missing <= 0) throw new RoomError('bad_move', 'There is enough food for everyone');
  const taken = takeCrates(farmIn(village, farmId), crop, typeof crates === 'number' ? Math.min(crates, missing) : crates);
  const helped = updateFarm(village, farmId, (farm) => count({ ...farm, store: taken.left, xp: xpOf(farm) + villageCrop(taken.crop).price * taken.crates }, 'helped', taken.crates));
  return { ...helped, festival: { ...festival, food: { ...festival.food, [farmId]: (festival.food[farmId] ?? 0) + taken.crates } } };
}

/** Can be changed until the festival is over. */
export function voteFor(village: Village, farmId: string, to: unknown): Village {
  const festival = open(village);
  if (typeof to !== 'string' || to === farmId) throw new RoomError('bad_request', 'Choose a neighbour');
  farmIn(village, farmId);
  farmIn(village, to);
  return { ...village, festival: { ...festival, votes: { ...festival.votes, [farmId]: to } } };
}

/** Forgets a farm that has left. */
export function withoutGuest(festival: Festival, farmId: string): Festival {
  const { [farmId]: _, ...food } = festival.food;
  return { ...festival, food, votes: Object.fromEntries(Object.entries(festival.votes).filter(([from, to]) => from !== farmId && to !== farmId)) };
}

function finish(village: Village, festival: Festival): Village {
  const { festival: _, ...rest } = village;
  const votes = new Map<string, number>();
  for (const to of Object.values(festival.votes)) votes.set(to, (votes.get(to) ?? 0) + 1);
  const most = Math.max(0, ...votes.values());
  const winners = [...votes].filter(([, got]) => got === most).map(([id]) => id);
  const feast = stageOf(village, festival) === FESTIVAL_STAGES ? FEAST_PRIZE : 0;
  const farms = village.farms.map((farm) => {
    const fed = { ...farm, coins: farm.coins + feast };
    return winners.includes(farm.id) ? count({ ...fed, coins: fed.coins + ROSETTE_PRIZE }, 'rosettes') : fed;
  });
  return { ...rest, farms, ...(winners.length > 0 && { lastFestival: { season: festival.season, winners, votes: most } }) };
}

function open(village: Village): Festival {
  if (!village.festival) throw new RoomError('bad_state', 'There is no festival now');
  return village.festival;
}
