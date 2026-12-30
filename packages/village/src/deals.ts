import { RoomError } from '@party/engine';
import { isVillageCrop, villageCrop, type VillageCropId } from './crops';
import { count } from './profile';
import { cartOf, farmIn, nextId, type Village, type VillageFarm } from './rules';

/** Fewer crates than this do not count as bringing a crop. */
export const DEAL_CRATES = 4;
export const MAX_DEALS = 3;

/** What a farmer says to do at the next market. */
export interface Vow {
  kind: 'bring' | 'avoid';
  crop: VillageCropId;
}

/** Two farmers promise each other something. Only they know, until the market opens. */
export interface Deal {
  id: number;
  from: string;
  to: string;
  /** What the one who asked promises, and what they want for it. */
  gives: Vow;
  wants: Vow;
  agreed: boolean;
}

/** How the deals of a market day ended. Everybody sees it. */
export interface DealsDone {
  day: number;
  vows: (Vow & { farm: string; to: string; kept: boolean })[];
}

export const dealsOf = (village: Village): Deal[] => village.deals ?? [];

export function proposeDeal(village: Village, farmId: string, to: unknown, gives: unknown, wants: unknown): Village {
  if (typeof to !== 'string' || to === farmId) throw new RoomError('bad_request', 'Choose a neighbour');
  farmIn(village, farmId);
  farmIn(village, to);
  const deals = dealsOf(village);
  if (deals.some((deal) => isBetween(deal, farmId, to))) throw new RoomError('bad_state', 'You two have a deal for this market already');
  if (deals.filter(({ from }) => from === farmId).length >= MAX_DEALS) throw new RoomError('bad_state', `You can ask for ${MAX_DEALS} deals before each market`);
  const vows = { gives: parseVow(gives), wants: parseVow(wants) };
  const { id, village: counted } = nextId(village);
  return { ...counted, deals: [...deals, { id, from: farmId, to, ...vows, agreed: false }] };
}

export function answerDeal(village: Village, farmId: string, id: unknown, accept: unknown): Village {
  const deal = openDeal(village, id, ({ to }) => to === farmId);
  return { ...village, deals: dealsOf(village).flatMap((open) => (open !== deal ? open : accept === true ? { ...deal, agreed: true } : [])) };
}

/** Only works until the other one has agreed. */
export function takeBackDeal(village: Village, farmId: string, id: unknown): Village {
  const deal = openDeal(village, id, ({ from }) => from === farmId);
  return { ...village, deals: dealsOf(village).filter((open) => open !== deal) };
}

/** Looks at the carts and counts who kept their word. Deals without an answer are forgotten. */
export function settleDeals(village: Village, day: number): Village {
  if (dealsOf(village).length === 0) return village;
  const vows = dealsOf(village)
    .filter(({ agreed }) => agreed)
    .flatMap(({ from, to, gives, wants }) => [
      { ...gives, farm: from, to, kept: isKept(farmIn(village, from), gives) },
      { ...wants, farm: to, to: from, kept: isKept(farmIn(village, to), wants) },
    ]);
  if (vows.length === 0) return { ...village, deals: [] };
  const farms = village.farms.map((farm) => vows.filter((vow) => vow.farm === farm.id).reduce((counted, { kept }) => count(counted, kept ? 'kept' : 'broken'), farm));
  return { ...village, farms, deals: [], dealsDone: { day, vows } };
}

/** Forgets a farm that has left. */
export function withoutDealsOf(village: Village, farmId: string): Village {
  const { dealsDone } = village;
  return {
    ...village,
    deals: dealsOf(village).filter(({ from, to }) => from !== farmId && to !== farmId),
    ...(dealsDone && { dealsDone: { ...dealsDone, vows: dealsDone.vows.filter(({ farm, to }) => farm !== farmId && to !== farmId) } }),
  };
}

const isKept = (farm: VillageFarm, { kind, crop }: Vow): boolean => {
  const crates = cartOf(farm)[crop] ?? 0;
  return kind === 'bring' ? crates >= DEAL_CRATES : crates === 0;
};

const isBetween = ({ from, to }: Deal, one: string, other: string) => (from === one && to === other) || (from === other && to === one);

function openDeal(village: Village, id: unknown, mayAnswer: (deal: Deal) => boolean): Deal {
  const deal = dealsOf(village).find((open) => open.id === id && !open.agreed && mayAnswer(open));
  if (!deal) throw new RoomError('not_found', 'That deal is gone');
  return deal;
}

function parseVow(raw: unknown): Vow {
  const { kind, crop } = (raw ?? {}) as Partial<Vow>;
  if ((kind !== 'bring' && kind !== 'avoid') || !isVillageCrop(crop)) throw new RoomError('bad_request', 'Choose what to promise');
  return { kind, crop };
}

/** Such as "bring no potatoes". */
export const vowText = ({ kind, crop }: Vow): string => `bring ${kind === 'avoid' ? 'no ' : ''}${villageCrop(crop).many}`;
