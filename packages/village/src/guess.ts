import { RoomError } from '@party/engine';
import { isVillageCrop, type VillageCropId } from './crops';
import { type Store, updateFarm, type Village } from './rules';

export const GUESS_PRIZE = 30;

/** Guesses which crop most crates will come of. It stays secret, and can be changed until the market opens. */
export function guessMarket(village: Village, farmId: string, crop: unknown): Village {
  if (village.farms.length < 2) throw new RoomError('bad_state', 'Guessing needs a neighbour');
  if (!isVillageCrop(crop)) throw new RoomError('bad_request', 'Unknown crop');
  return updateFarm(village, farmId, (farm) => ({ ...farm, guess: crop }));
}

/** @returns the crops that most crates came of. None if fewer than two carts came, because then there was nothing to guess. */
export function crowdedCrops(carts: Store[]): VillageCropId[] {
  const packed = carts.map((cart) => Object.entries(cart) as [VillageCropId, number][]).filter((load) => load.length > 0);
  if (packed.length < 2) return [];
  const crates = new Map<VillageCropId, number>();
  for (const [crop, count] of packed.flat()) crates.set(crop, (crates.get(crop) ?? 0) + count);
  const most = Math.max(...crates.values());
  return [...crates].filter(([, count]) => count === most).map(([crop]) => crop);
}
