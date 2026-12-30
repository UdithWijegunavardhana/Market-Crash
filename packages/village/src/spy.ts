import { RoomError } from '@party/engine';
import { chance, hash } from './chance';
import { VILLAGE_CROPS, type VillageCropId } from './crops';
import { count } from './profile';
import { cartOf, farmIn, farmLevel, spend, storeSize, updateFarm, type Village } from './rules';

export const SPY_PRICE = 15;
const SOME_CHANCE = 0.35;

/** One true thing about a cart, as it was when somebody looked. */
export type Hint = { farm: string } & ({ kind: 'some' | 'none'; crop: VillageCropId } | { kind: 'empty' });

/** Pays to look at the cart of a neighbour, once between two markets. The neighbour learns that somebody did, but not who. */
export function spyOn(village: Village, farmId: string, to: unknown): Village {
  if (typeof to !== 'string' || to === farmId) throw new RoomError('bad_request', 'Choose a neighbour');
  const { day } = village.marketDay!;
  farmIn(village, to);
  const hints = hintsOf(village, farmId);
  if (hints.some(({ farm }) => farm === to)) throw new RoomError('bad_state', 'You looked there already. Come back after the market.');
  const hint = look(village, farmId, to, day);
  const paid = updateFarm(village, farmId, (farm) => ({ ...count(spend(farm, SPY_PRICE, 'a look'), 'spied'), spied: { day, hints: [...hints, hint] } }));
  return updateFarm(paid, to, (farm) => ({ ...farm, spiedOn: { day, times: timesSpiedOn(village, to) + 1 } }));
}

/** What a farmer found out since the last market. */
export function hintsOf(village: Village, farmId: string): Hint[] {
  const { spied } = farmIn(village, farmId);
  return spied?.day === village.marketDay?.day ? (spied?.hints ?? []) : [];
}

export function timesSpiedOn(village: Village, farmId: string): number {
  const { spiedOn } = farmIn(village, farmId);
  return spiedOn?.day === village.marketDay?.day ? (spiedOn?.times ?? 0) : 0;
}

function look(village: Village, farmId: string, to: string, day: number): Hint {
  const farm = farmIn(village, to);
  const cart = cartOf(farm);
  if (storeSize(cart) === 0) return { farm: to, kind: 'empty' };
  const draw = `${village.id}:spy:${day}:${farmId}:${to}`;
  const known = VILLAGE_CROPS.filter(({ id, level }) => cart[id] || level <= farmLevel(farm)).map(({ id }) => id);
  const missing = known.filter((id) => !cart[id]);
  const kind = missing.length === 0 || chance(draw) < SOME_CHANCE ? 'some' : 'none';
  const crops = kind === 'some' ? known.filter((id) => cart[id]) : missing;
  return { farm: to, kind, crop: crops[hash(`${draw}:crop`) % crops.length] };
}
