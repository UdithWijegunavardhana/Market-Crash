import { RoomError } from '@party/engine';
import { marketDayAt } from './marketDay';
import { count } from './profile';
import { farmIn, farmLevel, updateFarm, type Village, xpOf } from './rules';
import { tell } from './talk';

/** Of the time that the plant still needs. */
const TIME_SAVED = 0.2;
const XP_PER_LEVEL = 5;

/**
 * Waters the plant of a neighbour that needs longest, so it ripens sooner. Everyone can do that once for each neighbour
 * between two markets, and gets experience for it.
 */
export function waterFor(village: Village, farmId: string, to: unknown, now: number, speed = 1): Village {
  if (typeof to !== 'string' || to === farmId) throw new RoomError('bad_request', 'Choose a neighbour');
  const day = marketDayAt(now, speed);
  const watered = wateredBy(village, farmId, day);
  if (watered.includes(to)) throw new RoomError('bad_state', 'You watered there already. Come back after the market.');
  const { plots } = farmIn(village, to);
  const slowest = plots.reduce((top, planting, i) => ((planting?.readyAt ?? now) > (plots[top]?.readyAt ?? now) ? i : top), 0);
  const plant = plots[slowest];
  if (!plant || plant.readyAt <= now) throw new RoomError('bad_move', 'Nothing needs water there now');
  const readyAt = Math.round(plant.readyAt - (plant.readyAt - now) * TIME_SAVED);
  const grown = updateFarm(village, to, (farm) => ({ ...farm, plots: farm.plots.map((old, i) => (i === slowest ? { ...plant, readyAt } : old)) }));
  const thanked = updateFarm(grown, farmId, (farm) => ({ ...count(farm, 'watered'), xp: xpOf(farm) + farmLevel(farm) * XP_PER_LEVEL, watered: { day, farms: [...watered, to] } }));
  return tell(thanked, { farm: farmId, line: 'watered', to, at: now });
}

/** Farms that somebody watered since the last market. */
export function wateredBy(village: Village, farmId: string, day: number): string[] {
  const { watered } = farmIn(village, farmId);
  return watered?.day === day ? watered.farms : [];
}
