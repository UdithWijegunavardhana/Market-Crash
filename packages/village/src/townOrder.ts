import { RoomError } from '@party/engine';
import { hash } from './chance';
import type { VillageCropId } from './crops';
import { count } from './profile';
import { farmIn, knownToAll, takeCrates, updateFarm, type Village } from './rules';

/** Village time for each order. A multiple of MARKET_SLOT_MS, so the news of it goes out on time. */
export const TOWN_ORDER_MS = 2 * 24 * 60 * 60_000;

const CRATES_PER_FARM = 16;
const BONUS = 0.5;

/** One crop that the town needs a lot of. Too much for one farmer, and nobody sees who brought how much. */
export interface TownOrder {
  /** Counts up through time. */
  number: number;
  crop: VillageCropId;
  crates: number;
  /** For each crate, at once. */
  pays: number;
  /** More for each crate, if all of them come in time. */
  bonus: number;
  /** Crates by farm. */
  brought: Record<string, number>;
}

export const townOrderEndsAt = (number: number, speed = 1): number => Math.ceil(((number + 1) * TOWN_ORDER_MS) / speed);

export const broughtTo = ({ brought }: TownOrder): number => Object.values(brought).reduce((sum, crates) => sum + crates, 0);

/** Replaces the order when its time is over. While nobody has brought anything, it grows with every farm that joins. */
export function drawTownOrder(village: Village, now: number, speed = 1): Village {
  const number = Math.floor((now * speed) / TOWN_ORDER_MS);
  const crates = CRATES_PER_FARM * village.farms.length;
  const { townOrder: old } = village;
  if (crates === 0 || (old?.number === number && (old.crates === crates || broughtTo(old) > 0))) return village;
  const known = knownToAll(village);
  const { id: crop, price } = known[hash(`${village.id}:town:${number}`) % known.length];
  return { ...village, townOrder: { number, crop, crates, pays: price, bonus: Math.ceil(price * BONUS), brought: {} } };
}

/** Sells crates from the store to the town. The last one brings the bonus for everyone who took part. */
export function supplyTown(village: Village, farmId: string, crates: unknown): Village {
  const { townOrder: order } = village;
  const missing = order ? order.crates - broughtTo(order) : 0;
  if (!order || missing === 0) throw new RoomError('bad_move', 'The town has everything it asked for');
  const taken = takeCrates(farmIn(village, farmId), order.crop, typeof crates === 'number' ? Math.min(crates, missing) : crates);
  const brought = { ...order.brought, [farmId]: (order.brought[farmId] ?? 0) + taken.crates };
  const paid = updateFarm(village, farmId, (farm) => count({ ...farm, coins: farm.coins + taken.crates * order.pays, store: taken.left }, 'helped', taken.crates));
  const farms = taken.crates < missing ? paid.farms : paid.farms.map((farm) => ({ ...farm, coins: farm.coins + (brought[farm.id] ?? 0) * order.bonus }));
  return { ...paid, farms, townOrder: { ...order, brought } };
}

