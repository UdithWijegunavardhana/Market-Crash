import { chance, hash } from './chance';
import { VILLAGE_CROPS, type VillageCropId } from './crops';
import { opensAt } from './marketDay';
import { cartOf, type Village } from './rules';
import { MINUTE_MS } from './time';

/** Village time before the market opens. A multiple of MARKET_SLOT_MS, so the news of it goes out on time. */
export const RUMOUR_MS = 30 * MINUTE_MS;

/** Crates on one cart that people talk about. */
export const A_LOT = 8;
const WRONG_CHANCE = 0.2;

/** What people say about the carts. lots and some: somebody brings the crop. quiet: nobody has packed yet. */
export type Rumour = { kind: 'lots' | 'some'; crop: VillageCropId } | { kind: 'quiet' };

/**
 * Lets one rumour go round shortly before the market opens. It is about the carts as they are then and never changes
 * after, so late loads stay secret. Now and then it is wrong. Somebody alone in a village hears none.
 */
export function spreadRumour(village: Village, now: number, speed = 1): Village {
  const { marketDay } = village;
  if (!marketDay || marketDay.rumour || village.farms.length < 2 || now < opensAt(marketDay.day, speed) - RUMOUR_MS / speed) return village;
  return { ...village, marketDay: { ...marketDay, rumour: hear(village, marketDay.day) } };
}

function hear(village: Village, day: number): Rumour {
  const draw = `${village.id}:rumour:${day}`;
  const loads = village.farms.flatMap((farm) => Object.entries(cartOf(farm)) as [VillageCropId, number][]);
  if (loads.length === 0) return { kind: 'quiet' };
  const [crop, crates] = loads[hash(draw) % loads.length];
  const kind = crates >= A_LOT ? 'lots' : 'some';
  if (chance(`${draw}:wrong`) >= WRONG_CHANCE) return { kind, crop };
  const others = VILLAGE_CROPS.filter(({ id }) => id !== crop);
  return { kind, crop: others[hash(`${draw}:other`) % others.length].id };
}
