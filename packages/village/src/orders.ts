import { chance } from './chance';
import { VILLAGE_CROPS, type VillageCropDef, type VillageCropId, villageCrop } from './crops';

export interface Order {
  /** Counts up for each farm. */
  id: number;
  customer: string;
  wants: { crop: VillageCropId; crates: number }[];
  pays: number;
  xp: number;
  /** When the customer comes by. The order cannot be filled before. */
  from: number;
}

export const ORDER_PLACES = 3;
export const NEXT_ORDER_MINUTES = 20;

const CUSTOMERS = ['The baker', 'The inn', 'The school', 'The miller', 'The harbour', 'The castle'];
/** Customers want what a farmer has learned lately. */
const NEWEST_CROPS = 5;
const FEWEST_CRATES = 4;
const CRATES_PER_LEVEL = 0.8;
const BONUS = 1.4;
const TWO_CROPS_CHANCE = 0.45;

/** Orders are drawn from the farm and their number alone. */
export function newOrder(farmId: string, id: number, level: number, from: number): Order {
  const draw = (what: string) => chance(`${farmId}:order:${id}:${what}`);
  const known = VILLAGE_CROPS.filter((crop) => crop.level <= level).slice(-NEWEST_CROPS);
  const first = pick(known, draw('first'));
  const others = known.filter((crop) => crop !== first);
  const crops = draw('two') < TWO_CROPS_CHANCE ? [first, pick(others, draw('second'))] : [first];
  const wants = crops.map(({ id: crop }) => ({
    crop,
    crates: Math.round((FEWEST_CRATES + draw(crop) * (FEWEST_CRATES + level * CRATES_PER_LEVEL)) / crops.length),
  }));
  const value = wants.reduce((sum, { crop, crates }) => sum + villageCrop(crop).price * crates, 0);
  return { id, customer: pick(CUSTOMERS, draw('customer')), wants, pays: Math.round(value * BONUS), xp: Math.round(value / 2), from };
}

export const firstOrders = (farmId: string): Order[] => Array.from({ length: ORDER_PLACES }, (_, id) => newOrder(farmId, id, 1, 0));

function pick<T extends string | VillageCropDef>(from: readonly T[], share: number): T {
  return from[Math.floor(share * from.length)];
}
