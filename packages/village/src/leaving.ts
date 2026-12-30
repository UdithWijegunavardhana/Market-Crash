import { RoomError } from '@party/engine';
import { offersOf, takeBackOffer } from './offers';
import { farmIn, type Village } from './rules';

/** Only the farmer who made the village may send others away. */
export const founderOf = (village: Village): string => village.farms[0].id;

/** Takes a farm out of the village with everything on it. Offers to it go back to who made them. */
export function removeFarm(village: Village, founderId: string, farmId: unknown): Village {
  if (founderOf(village) !== founderId) throw new RoomError('not_allowed', 'Only the founder of the village can do that');
  if (typeof farmId !== 'string' || farmId === founderId) throw new RoomError('bad_request', 'Choose a neighbour');
  farmIn(village, farmId);
  const cleared = offersOf(village).filter(({ to }) => to === farmId).reduce((state, { id, from }) => takeBackOffer(state, from, id), village);
  const { week, season, goal } = cleared;
  return {
    ...cleared,
    farms: cleared.farms.filter(({ id }) => id !== farmId),
    offers: offersOf(cleared).filter(({ from }) => from !== farmId),
    messages: cleared.messages?.filter(({ farm, to }) => farm !== farmId && to !== farmId),
    ...(week && { week: withoutFarm(week, farmId) }),
    ...(season && { season: withoutFarm(season, farmId) }),
    ...(goal && { goal: { ...goal, helpers: omit(goal.helpers, farmId) } }),
  };
}

function withoutFarm<T extends { earned: Record<string, number>; champion?: { farm: string } }>(tally: T, farmId: string): T {
  const { champion, ...rest } = tally;
  return { ...rest, earned: omit(tally.earned, farmId), ...(champion && champion.farm !== farmId && { champion }) } as T;
}

const omit = (counts: Record<string, number>, farmId: string) => Object.fromEntries(Object.entries(counts).filter(([id]) => id !== farmId));
