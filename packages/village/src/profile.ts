import { RoomError } from '@party/engine';
import { VILLAGE_CROPS, villageCrop, type VillageCropId } from './crops';
import { type Store, storeSize, updateFarm, type Village, type VillageFarm } from './rules';

/** What a farmer has done so far. Anything missing has not happened yet. */
export interface FarmRecord {
  /** Crates sold at the markets, by crop. */
  sold?: Store;
  guessed?: number;
  watered?: number;
  /** Crates for the village and its festivals. */
  helped?: number;
  traded?: number;
  /** Promises of secret deals. */
  kept?: number;
  broken?: number;
  spied?: number;
  /** Harvests of the shared field. */
  fields?: number;
  rosettes?: number;
}

export const HATS = [
  { id: 'straw', name: 'Straw hat' },
  { id: 'flowers', name: 'Flower crown' },
  { id: 'cap', name: 'Red cap' },
  { id: 'chef', name: 'Chef hat' },
  { id: 'wizard', name: 'Wizard hat' },
  { id: 'top', name: 'Top hat' },
  { id: 'crown', name: 'Golden crown' },
] as const;
export type HatId = (typeof HATS)[number]['id'];

interface BadgeDef {
  id: string;
  name: (farm: VillageFarm) => string;
  how: string;
  needs: number;
  done: (farm: VillageFarm) => number;
  /** What it lets a farmer wear. */
  hat?: HatId;
}

const FIRST_HAT: HatId = 'straw';

/** Each one is a title too. */
const BADGES: readonly BadgeDef[] = [
  { id: 'master', name: (farm) => `${villageCrop(favouriteOf(farm)).name} Champion`, how: 'Sell 100 crates of one crop at the market', needs: 100, done: (farm) => soldOf(farm)[favouriteOf(farm)] ?? 0, hat: 'chef' },
  { id: 'word', name: () => 'Never Breaks a Promise', how: 'Keep 5 promises and break none', needs: 5, done: ({ record }) => (record?.broken ? 0 : (record?.kept ?? 0)), hat: 'top' },
  { id: 'seer', name: () => 'Fortune Teller', how: 'Guess the crowded crop 5 times', needs: 5, done: ({ record }) => record?.guessed ?? 0, hat: 'wizard' },
  { id: 'rain', name: () => 'Rain Maker', how: 'Water neighbours 10 times', needs: 10, done: ({ record }) => record?.watered ?? 0, hat: 'cap' },
  { id: 'helper', name: () => 'Village Helper', how: 'Bring the village 50 crates', needs: 50, done: ({ record }) => record?.helped ?? 0 },
  { id: 'trader', name: () => 'Trader', how: 'Trade with neighbours 10 times', needs: 10, done: ({ record }) => record?.traded ?? 0 },
  { id: 'field', name: () => 'Field Friend', how: 'Share 5 harvests of the village field', needs: 5, done: ({ record }) => record?.fields ?? 0 },
  { id: 'nosy', name: () => 'Nosy Neighbour', how: 'Look at 5 carts in secret', needs: 5, done: ({ record }) => record?.spied ?? 0 },
  { id: 'all', name: () => 'Grows Everything', how: 'Sell every kind of crop', needs: VILLAGE_CROPS.length, done: (farm) => Object.keys(soldOf(farm)).length },
  { id: 'rosette', name: () => 'Best Farm', how: 'Win the vote at a festival', needs: 1, done: ({ record }) => record?.rosettes ?? 0, hat: 'flowers' },
  { id: 'week', name: () => 'Market Winner', how: 'Win a week', needs: 1, done: ({ trophies = 0 }) => trophies },
  { id: 'season', name: () => 'Season Champion', how: 'Win a season', needs: 1, done: ({ crowns = 0 }) => crowns, hat: 'crown' },
];

/** Adds to what a farmer has done. */
export function count(farm: VillageFarm, what: Exclude<keyof FarmRecord, 'sold'>, times = 1): VillageFarm {
  return { ...farm, record: { ...farm.record, [what]: (farm.record?.[what] ?? 0) + times } };
}

export function countSold(farm: VillageFarm, cart: Store): VillageFarm {
  if (storeSize(cart) === 0) return farm;
  const sold = { ...soldOf(farm) };
  for (const [crop, crates] of Object.entries(cart) as [VillageCropId, number][]) sold[crop] = (sold[crop] ?? 0) + crates;
  return { ...farm, record: { ...farm.record, sold } };
}

/** All badges, and how far the farmer is with each. */
export const badgesOf = (farm: VillageFarm) =>
  BADGES.map(({ id, name, how, needs, done, hat = null }) => ({ id, name: name(farm), how, needs, done: Math.min(needs, done(farm)), hat }));

const earned = (farm: VillageFarm) => badgesOf(farm).filter(({ done, needs }) => done >= needs);

export const badgeNames = (farm: VillageFarm): string[] => earned(farm).map(({ name }) => name);

export const hatsOf = (farm: VillageFarm): HatId[] => [FIRST_HAT, ...earned(farm).flatMap(({ hat }) => hat ?? [])];

/** What the farmer wears. A badge that was lost again, such as after a broken promise, is not shown. */
export const titleOf = (farm: VillageFarm): string | null => earned(farm).find(({ id }) => id === farm.title)?.name ?? null;
export const hatOf = (farm: VillageFarm): HatId | null => hatsOf(farm).find((hat) => hat === farm.hat) ?? null;

/** Chooses a title and a hat. Null is none. */
export function wear(village: Village, farmId: string, title: unknown, hat: unknown): Village {
  return updateFarm(village, farmId, ({ title: _, hat: __, ...farm }) => {
    const badge = earned(farm).find(({ id }) => id === title);
    const chosen = hatsOf(farm).find((id) => id === hat);
    if ((title != null && !badge) || (hat != null && !chosen)) throw new RoomError('bad_move', 'You have not earned that yet');
    return { ...farm, ...(badge && { title: badge.id }), ...(chosen && { hat: chosen }) };
  });
}

const soldOf = (farm: VillageFarm): Store => farm.record?.sold ?? {};

function favouriteOf(farm: VillageFarm): VillageCropId {
  const sold = soldOf(farm);
  return VILLAGE_CROPS.reduce((top, { id }) => ((sold[id] ?? 0) > (sold[top] ?? 0) ? id : top), VILLAGE_CROPS[0].id);
}
