import { RoomError } from '@party/engine';
import { chance, hash } from './chance';
import { isVillageCrop, villageCrop, type VillageCropId } from './crops';
import { estateOf, salePrice } from './estate';
import { cartOf, updateFarm, type Village, type VillageFarm } from './rules';

/** The shopkeeper buys no more than this from one farmer, so the rest of the cart still takes its chances. */
export const HAGGLE_CRATES = 12;
const LOWEST_LIMIT = 0.7;
const LIMIT_RANGE = 0.35;
const FIRST_OFFER = 0.6;
const FEWEST_TRIES = 2;
const TRIES_RANGE = 3;
/** Who asks for this many times what the shopkeeper would pay tires him twice as fast. */
const RUDE = 1.5;

/** A farmer and the shopkeeper before a market. */
export interface Haggle {
  day: number;
  crop: VillageCropId;
  crates: number;
  /** For all crates together. */
  offer: number;
  /** How often the farmer asked for more. */
  asked: number;
  /** gone: the shopkeeper lost his patience. */
  state: 'open' | 'agreed' | 'gone';
}

/** The talk before the next market, if there was one. */
export const haggleOf = (village: Village, farm: VillageFarm): Haggle | null => (farm.haggle && farm.haggle.day === village.marketDay?.day ? farm.haggle : null);

/** What the shopkeeper has promised to buy, whatever the market does. */
export function fixedOf(village: Village, farm: VillageFarm): Haggle | null {
  const haggle = haggleOf(village, farm);
  return haggle?.state === 'agreed' ? haggle : null;
}

/** Offers a crop from the cart to the shopkeeper, who names a first price. Only once before each market. */
export function startHaggle(village: Village, farmId: string, crop: unknown): Village {
  return updateFarm(village, farmId, (farm) => {
    if (haggleOf(village, farm)) throw new RoomError('bad_state', 'The shopkeeper talks to you once before each market');
    if (!isVillageCrop(crop) || !cartOf(farm)[crop]) throw new RoomError('bad_move', 'Load it on your cart first');
    const crates = Math.min(HAGGLE_CRATES, cartOf(farm)[crop]!);
    const started: Haggle = { day: village.marketDay!.day, crop, crates, offer: 0, asked: 0, state: 'open' };
    return { ...farm, haggle: { ...started, offer: Math.max(1, Math.round(limitOf(village, farm, started) * FIRST_OFFER)) } };
  });
}

/**
 * Asks for a price for all the crates. The shopkeeper takes it when it is not above his secret limit. Otherwise he comes
 * closer, until his patience is over and he leaves without a deal.
 */
export function askPrice(village: Village, farmId: string, price: unknown): Village {
  return updateFarm(village, farmId, (farm) => {
    const haggle = haggleOf(village, farm);
    if (haggle?.state !== 'open') throw new RoomError('bad_state', 'The shopkeeper is not here');
    if (typeof price !== 'number' || !Number.isInteger(price) || price < 1) throw new RoomError('bad_request', 'Name a price');
    const limit = limitOf(village, farm, haggle);
    if (price <= Math.max(limit, haggle.offer)) return { ...farm, haggle: { ...haggle, offer: Math.max(price, haggle.offer), state: 'agreed' } };
    const asked = haggle.asked + (price > limit * RUDE ? 2 : 1);
    const isGone = asked >= FEWEST_TRIES + (hash(`${drawOf(village, farm, haggle)}:patience`) % TRIES_RANGE);
    return { ...farm, haggle: { ...haggle, asked, offer: isGone ? haggle.offer : Math.ceil((haggle.offer + limit) / 2), state: isGone ? 'gone' : 'open' } };
  });
}

/** What the crates bring on an ordinary day. */
export const usualWorth = (farm: VillageFarm, { crop, crates }: Pick<Haggle, 'crop' | 'crates'>): number => Math.round(salePrice(estateOf(farm), villageCrop(crop).price) * crates);

const limitOf = (village: Village, farm: VillageFarm, haggle: Haggle): number =>
  Math.round(usualWorth(farm, haggle) * (LOWEST_LIMIT + LIMIT_RANGE * chance(`${drawOf(village, farm, haggle)}:limit`)));

const drawOf = ({ id }: Village, farm: VillageFarm, { day }: Haggle): string => `${id}:haggle:${day}:${farm.id}`;
