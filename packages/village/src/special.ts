import { hash } from './chance';
import type { VillageCropId } from './crops';

/** One special day comes in every so many markets, at a surprise place. */
const EVERY = 12;
/** Markets ahead that everybody hears of it. A day. */
export const NOTICE = 6;
const RARE_CROPS = 3;
const RARE_PRICE = 1.5;
const COMMON_PRICE = 0.6;
export const SMALL_CART = 12;
export const BIG_CROWD = 2;

const SPECIALS = [
  { kind: 'rare', name: 'Day of rare crops', text: 'The three crops with the fewest crates sell for half as much again. All others sell badly.' },
  { kind: 'crowd', name: 'Big crowd', text: 'Twice as many buyers come, so prices fall much later.' },
  { kind: 'small', name: 'Small carts only', text: `Every cart only has room for ${SMALL_CART} crates.` },
] as const;

export type Special = (typeof SPECIALS)[number];

/** Special days are a fixed function of the village and the day, so nothing has to be saved. */
export function specialOn(villageId: string, day: number): Special | null {
  const draw = `${villageId}:special:${Math.floor(day / EVERY)}`;
  return day % EVERY === hash(draw) % EVERY ? SPECIALS[hash(`${draw}:kind`) % SPECIALS.length] : null;
}

/** The next one after this day, if everybody may know about it. */
export function nextSpecial(villageId: string, day: number): { day: number; special: Special } | null {
  for (let next = day + 1; next <= day + NOTICE; next++) {
    const special = specialOn(villageId, next);
    if (special) return { day: next, special };
  }
  return null;
}

/** What a day of rare crops does to a price. Crops that share the third place are all rare. */
export function rarityFactor(crop: VillageCropId, brought: { id: VillageCropId; crates: number }[]): number {
  const amounts = brought.map(({ crates }) => crates).sort((a, b) => a - b);
  const most = amounts[Math.min(RARE_CROPS, amounts.length) - 1];
  return brought.find(({ id }) => id === crop)!.crates <= most ? RARE_PRICE : COMMON_PRICE;
}
