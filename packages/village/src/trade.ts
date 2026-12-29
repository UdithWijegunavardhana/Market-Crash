import { RoomError } from '@party/engine';
import { isVillageCrop, type VillageCropId, villageCrop } from './crops';
import { estateOf } from './estate';
import { cratePrices, withSupply } from './market';
import { newOrder, NEXT_ORDER_MINUTES, type Order } from './orders';
import { farmIn, farmLevel, MINUTE_MS, ordersOf, type Store, storeOf, updateFarm, type Village, type VillageFarm, xpOf } from './rules';

/** Sells crates from the store at today's price, which falls with every crate. */
export function sell(village: Village, farmId: string, crop: unknown, crates: unknown, now: number, speed = 1): Village {
  const farm = farmIn(village, farmId);
  if (!isVillageCrop(crop)) throw new RoomError('bad_request', 'Unknown crop');
  if (typeof crates !== 'number' || !Number.isInteger(crates) || crates < 1) throw new RoomError('bad_request', 'Choose how many crates to sell');
  if ((storeOf(farm)[crop] ?? 0) < crates) throw new RoomError('bad_move', `You have fewer than ${crates} crates of ${villageCrop(crop).name.toLowerCase()}`);
  const earned = cratePrices(village, estateOf(farm), crop, crates, now, speed).reduce((sum, price) => sum + price, 0);
  const sold = updateFarm(village, farmId, () => ({ ...farm, coins: farm.coins + earned, store: without(storeOf(farm), crop, crates) }));
  return withSupply(sold, crop, crates, now, speed);
}

/** Hands over everything a customer asked for. Another one comes by a little later. */
export function deliver(village: Village, farmId: string, rawId: unknown, now: number, speed = 1): Village {
  return updateFarm(village, farmId, (farm) => {
    const order = waiting(farm, rawId, now);
    const store = order.wants.reduce<Store>((left, { crop, crates }) => {
      if ((left[crop] ?? 0) < crates) throw new RoomError('bad_move', `${order.customer} wants ${crates} crates of ${villageCrop(crop).name.toLowerCase()}`);
      return without(left, crop, crates);
    }, storeOf(farm));
    return replaceOrder({ ...farm, coins: farm.coins + order.pays, xp: xpOf(farm) + order.xp, store }, order, now, speed);
  });
}

/** Sends a customer away. */
export function declineOrder(village: Village, farmId: string, rawId: unknown, now: number, speed = 1): Village {
  return updateFarm(village, farmId, (farm) => replaceOrder(farm, waiting(farm, rawId, now), now, speed));
}

function waiting(farm: VillageFarm, id: unknown, now: number): Order {
  const order = ordersOf(farm).find((candidate) => candidate.id === id);
  if (!order || order.from > now) throw new RoomError('not_found', 'That order is gone');
  return order;
}

function replaceOrder(farm: VillageFarm, done: Order, now: number, speed: number): VillageFarm {
  const orders = ordersOf(farm);
  const nextId = Math.max(...orders.map((order) => order.id)) + 1;
  const next = newOrder(farm.id, nextId, farmLevel(farm), now + Math.round((NEXT_ORDER_MINUTES * MINUTE_MS) / speed));
  return { ...farm, orders: orders.map((order) => (order.id === done.id ? next : order)) };
}

function without(store: Store, crop: VillageCropId, crates: number): Store {
  const { [crop]: have = 0, ...others } = store;
  return have > crates ? { ...store, [crop]: have - crates } : others;
}
