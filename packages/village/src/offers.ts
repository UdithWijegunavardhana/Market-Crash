import { RoomError } from '@party/engine';
import type { VillageCropId } from './crops';
import { estateOf, storeRoom } from './estate';
import { count } from './profile';
import { farmIn, nextId, spend, stored, storeOf, takeCrates, updateFarm, type Village, type VillageFarm } from './rules';

export const MAX_OFFERS = 5;
/** For all crates of an offer together. */
export const MAX_OFFER_PRICE = 2000;

/** Crates that one farmer offers another. They wait outside the store until there is an answer. */
export interface Offer {
  id: number;
  from: string;
  to: string;
  crop: VillageCropId;
  crates: number;
  /** For all of them. 0 is a gift. */
  price: number;
}

export const offersOf = (village: Village): Offer[] => village.offers ?? [];

export function makeOffer(village: Village, farmId: string, to: unknown, crop: unknown, crates: unknown, price: unknown): Village {
  if (typeof to !== 'string' || to === farmId) throw new RoomError('bad_request', 'Choose a neighbour');
  farmIn(village, to);
  if (typeof price !== 'number' || !Number.isInteger(price) || price < 0 || price > MAX_OFFER_PRICE) throw new RoomError('bad_request', `The price can be 0 to ${MAX_OFFER_PRICE} coins`);
  const offers = offersOf(village);
  if (offers.filter(({ from }) => from === farmId).length >= MAX_OFFERS) throw new RoomError('bad_state', `You can have ${MAX_OFFERS} open offers`);
  const taken = takeCrates(farmIn(village, farmId), crop, crates);
  const { id, village: counted } = nextId(updateFarm(village, farmId, (farm) => ({ ...farm, store: taken.left })));
  return { ...counted, offers: [...offers, { id, from: farmId, to, crop: taken.crop, crates: taken.crates, price }] };
}

/** The other farmer buys the crates, or sends them back. */
export function answerOffer(village: Village, farmId: string, id: unknown, accept: unknown): Village {
  const offer = offersOf(village).find((open) => open.id === id && open.to === farmId);
  if (!offer) throw gone();
  if (accept !== true) return close(village, offer, offer.from);
  const buyer = farmIn(village, farmId);
  if (storeRoom(estateOf(buyer)) - stored(buyer) < offer.crates) throw new RoomError('bad_move', 'Your store has no room for that');
  const paid = updateFarm(village, farmId, (farm) => count(offer.price === 0 ? farm : spend(farm, offer.price, 'the crates'), 'traded'));
  return close(updateFarm(paid, offer.from, (farm) => count({ ...farm, coins: farm.coins + offer.price }, 'traded')), offer, farmId);
}

export function takeBackOffer(village: Village, farmId: string, id: unknown): Village {
  const offer = offersOf(village).find((open) => open.id === id && open.from === farmId);
  if (!offer) throw gone();
  return close(village, offer, farmId);
}

/** The crates go to one of the two. Coming back they always fit, even into a full store. */
function close(village: Village, offer: Offer, to: string): Village {
  const add = (farm: VillageFarm) => ({ ...farm, store: { ...storeOf(farm), [offer.crop]: (storeOf(farm)[offer.crop] ?? 0) + offer.crates } });
  return { ...updateFarm(village, to, add), offers: offersOf(village).filter((open) => open !== offer) };
}

const gone = () => new RoomError('not_found', 'That offer is gone');
