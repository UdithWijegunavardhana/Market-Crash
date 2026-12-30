import { chance } from './chance';
import { type VillageCropId, villageCrop } from './crops';
import { type Estate, salePrice } from './estate';
import type { Village } from './rules';

/** Prices only move at the start of a slot or with a sale, so the price a player sees is the price they get. */
export const MARKET_SLOT_MS = 10 * 60_000;

const SLOTS_PER_MOOD = 36;
const LOWEST_MOOD = 0.8;
const HIGHEST_MOOD = 1.35;
const SLOTS_TO_HALVE = 12;
const LOWEST_SHARE = 0.4;
const APPETITE = 30;
const APPETITE_PER_FARM = 15;

/** Crates of one crop that the village has not eaten yet, as counted in a slot. */
export interface Glut {
  crates: number;
  slot: number;
}

export type Market = Partial<Record<VillageCropId, Glut>>;

export const marketSlot = (now: number, speed = 1): number => Math.floor((now * speed) / MARKET_SLOT_MS);

/** @returns ms until prices may next move by themselves. */
export const msToNextSlot = (now: number, speed = 1): number => Math.ceil(((marketSlot(now, speed) + 1) * MARKET_SLOT_MS) / speed) - now;

/** What the farmer gets for each of the next crates, best first: every crate sold lowers the price of the one after it. */
export function cratePrices(village: Village, estate: Estate, crop: VillageCropId, crates: number, now: number, speed = 1): number[] {
  const slot = marketSlot(now, speed);
  const unsold = glutAt(village, crop, slot);
  const mood = moodOf(village.id, crop, slot);
  const appetite = APPETITE + APPETITE_PER_FARM * village.farms.length;
  return Array.from({ length: crates }, (_, i) => {
    const share = Math.max(LOWEST_SHARE, 1 / (1 + (unsold + i) / appetite));
    return Math.max(1, Math.round(salePrice(estate, villageCrop(crop).price) * mood * share));
  });
}

/** Puts crates on the market. They weigh on the price until the village has eaten them. */
export function withSupply(village: Village, crop: VillageCropId, crates: number, now: number, speed = 1): Village {
  const slot = marketSlot(now, speed);
  return { ...village, market: { ...village.market, [crop]: { crates: glutAt(village, crop, slot) + crates, slot } } };
}

function glutAt(village: Village, crop: VillageCropId, slot: number): number {
  const glut = village.market?.[crop];
  return glut ? glut.crates * 0.5 ** (Math.max(0, slot - glut.slot) / SLOTS_TO_HALVE) : 0;
}

/** What people fancy drifts slowly from one mood to the next. */
function moodOf(villageId: string, crop: VillageCropId, slot: number): number {
  const index = Math.floor(slot / SLOTS_PER_MOOD);
  const mood = (i: number) => LOWEST_MOOD + (HIGHEST_MOOD - LOWEST_MOOD) * chance(`${villageId}:mood:${crop}:${i}`);
  return mood(index) + (mood(index + 1) - mood(index)) * ((slot % SLOTS_PER_MOOD) / SLOTS_PER_MOOD);
}
