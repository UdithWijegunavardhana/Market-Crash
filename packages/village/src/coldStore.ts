import { RoomError } from '@party/engine';
import { estateOf, storeRoom } from './estate';
import { MARKETS_PER_DAY } from './marketDay';
import { type Store, stored, storeOf, storeSize, takeCrates, updateFarm, type Village, type VillageFarm } from './rules';

/** As much as a full cart. */
export const COLD_ROOM = 24;
/** Coins for each crate and day. */
export const COLD_RENT = 1;
/** Who stays away for long pays no more than this. */
const MOST_DAYS = 7;

export const coldOf = (farm: VillageFarm): Store => farm.cold ?? {};

/** Brings crates from the store to the cold store, or back. */
export function moveCold(village: Village, farmId: string, crop: unknown, crates: unknown, back: unknown): Village {
  return updateFarm(village, farmId, (farm) => {
    const add = (store: Store, { crop: id, crates: more }: ReturnType<typeof takeCrates>): Store => ({ ...store, [id]: (store[id] ?? 0) + more });
    if (back === true) {
      const taken = takeCrates({ ...farm, store: coldOf(farm) }, crop, crates);
      if (stored(farm) + taken.crates > storeRoom(estateOf(farm))) throw new RoomError('bad_move', 'Your store has no room for that');
      return { ...farm, cold: taken.left, store: add(storeOf(farm), taken) };
    }
    const taken = takeCrates(farm, crop, crates);
    if (storeSize(coldOf(farm)) + taken.crates > COLD_ROOM) throw new RoomError('bad_move', `The cold store only has room for ${COLD_ROOM} crates`);
    return { ...farm, store: taken.left, cold: add(coldOf(farm), taken) };
  });
}

/** Takes the rent for the days between two market days, or what the farmer has. */
export function chargeRent(village: Village, from: number, to: number): Village {
  const dayOf = (market: number) => Math.floor(market / MARKETS_PER_DAY);
  const days = Math.min(MOST_DAYS, dayOf(to) - dayOf(from));
  if (days <= 0 || village.farms.every((farm) => storeSize(coldOf(farm)) === 0)) return village;
  return { ...village, farms: village.farms.map((farm) => ({ ...farm, coins: Math.max(0, farm.coins - days * COLD_RENT * storeSize(coldOf(farm))) })) };
}
