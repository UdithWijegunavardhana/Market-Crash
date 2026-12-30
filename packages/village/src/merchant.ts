import { RoomError } from '@party/engine';
import { hash } from './chance';
import { villageCrop, type VillageCropId } from './crops';
import { MARKET_SLOT_MS } from './market';
import { knownToAll, spend, updateFarm, type Village } from './rules';

/** Seeds of a packet, and how many times more crates each gives. */
export const PACKET_SEEDS = 3;
export const GIANT_CRATES = 2;
const VISIT_EVERY_MS = 24 * 60 * 60_000;
const STAY_MS = 2 * 60 * 60_000;
const PRICE = 1.5;
const PACKETS_PER_FARM = 0.6;

/** Who bought something on the last visit. */
export interface MerchantVisit {
  visit: number;
  buyers: string[];
}

/** What the merchant has with him, for somebody who sees him. */
export interface MerchantStall {
  visit: number;
  leavesAt: number;
  crop: VillageCropId;
  /** For a packet of PACKET_SEEDS giant seeds. */
  price: number;
  left: number;
  buyers: string[];
}

/** The merchant comes once a day for two hours, and nobody knows when. Only asked for the present, never for later. */
export function merchantAt(village: Village, now: number, speed = 1): MerchantStall | null {
  const time = now * speed;
  const visit = Math.floor(time / VISIT_EVERY_MS);
  const draw = `${village.id}:merchant:${visit}`;
  const arrives = visit * VISIT_EVERY_MS + (hash(draw) % ((VISIT_EVERY_MS - STAY_MS) / MARKET_SLOT_MS)) * MARKET_SLOT_MS;
  if (time < arrives || time >= arrives + STAY_MS || village.farms.length === 0) return null;
  const known = knownToAll(village);
  const { id: crop, seedCost } = known[hash(`${draw}:crop`) % known.length];
  const buyers = village.merchant?.visit === visit ? village.merchant.buyers : [];
  const packets = Math.ceil(village.farms.length * PACKETS_PER_FARM);
  return { visit, leavesAt: Math.ceil((arrives + STAY_MS) / speed), crop, price: Math.round(seedCost * PACKET_SEEDS * PRICE), left: Math.max(0, packets - buyers.length), buyers };
}

/** One packet for each farmer, as long as there are any. */
export function buyGiantSeeds(village: Village, farmId: string, now: number, speed = 1): Village {
  const stall = merchantAt(village, now, speed);
  if (!stall) throw new RoomError('bad_state', 'The merchant has moved on');
  if (stall.buyers.includes(farmId)) throw new RoomError('bad_state', 'One packet for each farmer');
  if (stall.left === 0) throw new RoomError('bad_state', 'All packets are gone');
  const { crop, price, visit } = stall;
  const bought = updateFarm(village, farmId, (farm) => ({
    ...spend(farm, price, `giant ${villageCrop(crop).many}`),
    giantSeeds: { ...farm.giantSeeds, [crop]: (farm.giantSeeds?.[crop] ?? 0) + PACKET_SEEDS },
  }));
  return { ...bought, merchant: { visit, buyers: [...stall.buyers, farmId] } };
}
