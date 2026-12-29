import { describe, expect, it } from 'vitest';
import {
  addFarm, declineOrder, deliver, estateOf, cratePrices, farmLevel, harvest, MARKET_SLOT_MS, MINUTE_MS, msToNextSlot, newOrder, newVillage,
  NEXT_ORDER_MINUTES, type Order, ORDER_PLACES, ordersOf, plant, sell, snapshotFor, storeOf, type Village, VILLAGE_CROPS, type VillageCropId, type VillageFarm, villageCrop, xpFor,
} from '../src';

const NOW = 3_000_000 * MARKET_SLOT_MS;
const HOUR = 60 * MINUTE_MS;
const farmOf = (village: Village) => village.farms[0];
const having = (some: Partial<VillageFarm>, village = addFarm(newVillage('v1', 'ABCDE', NOW), 'f1', 'Udith')): Village => ({
  ...village,
  farms: [{ ...farmOf(village), ...some }, ...village.farms.slice(1)],
});
const priceOf = (village: Village, crop: VillageCropId, now = NOW) => snapshotFor(village, 'f1', new Set(), now).crops.find(({ id }) => id === crop)!.price;

describe('market', () => {
  it('pays exactly what it showed, and less for every further crate', () => {
    const village = having({ store: { corn: 40 } });
    const { storeWorth, price } = snapshotFor(village, 'f1', new Set(), NOW).crops.find(({ id }) => id === 'corn')!;
    const sold = sell(village, 'f1', 'corn', 40, NOW);
    expect(farmOf(sold).coins - farmOf(village).coins).toBe(storeWorth);
    expect(storeWorth).toBeLessThan(price * 40);
    expect(storeOf(farmOf(sold))).toEqual({});
  });

  it('pays the same for a lot at once as for the same crates one by one', () => {
    let village = having({ store: { corn: 12 } });
    const atOnce = farmOf(sell(village, 'f1', 'corn', 12, NOW)).coins;
    for (let i = 0; i < 12; i++) village = sell(village, 'f1', 'corn', 1, NOW);
    expect(farmOf(village).coins).toBe(atOnce);
  });

  it('crashes for the whole village and recovers within a day', () => {
    const village = addFarm(having({ store: { pumpkin: 80, corn: 5 } }), 'f2', 'Kamala');
    const crashed = sell(village, 'f1', 'pumpkin', 80, NOW);
    const seenBy = (state: Village, id: string, now: number) => snapshotFor(state, id, new Set(), now).crops.find((crop) => crop.id === 'pumpkin')!.price;
    expect(seenBy(crashed, 'f2', NOW)).toBeLessThan(seenBy(village, 'f2', NOW) * 0.55);
    expect(priceOf(crashed, 'corn')).toBe(priceOf(village, 'corn'));
    const later = NOW + 4 * HOUR;
    expect(seenBy(crashed, 'f2', later)).toBeGreaterThan(seenBy(crashed, 'f2', NOW));
    expect(seenBy(crashed, 'f2', later)).toBeLessThan(seenBy(village, 'f2', later));
    expect(seenBy(crashed, 'f2', NOW + 24 * HOUR)).toBe(seenBy(village, 'f2', NOW + 24 * HOUR));
  });

  it('keeps prices still within a slot and in reason over weeks', () => {
    const village = having({});
    expect(priceOf(village, 'rice', NOW + MARKET_SLOT_MS - 1)).toBe(priceOf(village, 'rice', NOW));
    expect(msToNextSlot(NOW + 60_000)).toBe(MARKET_SLOT_MS - 60_000);
    const prices = Array.from({ length: 3000 }, (_, i) => priceOf(village, 'pumpkin', NOW + i * MARKET_SLOT_MS));
    expect(Math.min(...prices)).toBeGreaterThanOrEqual(32);
    expect(Math.max(...prices)).toBeLessThanOrEqual(54);
    expect(new Set(prices).size).toBeGreaterThan(10);
    expect(prices.reduce((sum, price) => sum + price, 0) / prices.length).toBeGreaterThan(40);
  });

  it('never pays nothing', () => {
    const village = having({});
    expect(Math.min(...cratePrices(village, estateOf(farmOf(village)), 'beans', 5000, NOW))).toBeGreaterThanOrEqual(1);
  });

  it('refuses to sell what is not there', () => {
    const village = having({ store: { rice: 2 } });
    for (const crates of [0, -1, 1.5, '1', null, undefined, NaN, Infinity]) expect(() => sell(village, 'f1', 'rice', crates, NOW)).toThrow(/how many/);
    for (const crop of ['gold', '__proto__', 'toString', null, 7]) expect(() => sell(village, 'f1', crop, 1, NOW)).toThrow(/Unknown crop/);
    expect(() => sell(village, 'f1', 'rice', 3, NOW)).toThrow(/fewer than 3/);
    expect(() => sell(village, 'f1', 'corn', 1, NOW)).toThrow(/fewer than 1/);
    expect(() => sell(village, 'stranger', 'rice', 1, NOW)).toThrow(/Farm not found/);
  });
});

describe('orders', () => {
  const filled = (order: Order) => Object.fromEntries(order.wants.map(({ crop, crates }) => [crop, crates]));

  it('come in threes, the same each time they are looked at', () => {
    const farm = farmOf(having({}));
    expect(ordersOf(farm)).toHaveLength(ORDER_PLACES);
    expect(ordersOf(farm)).toEqual(ordersOf(farm));
  });

  it('only ask for crops the farmer can grow, and pay better than the market', () => {
    for (let level = 1; level <= 20; level++)
      for (let id = 0; id < 60; id++) {
        const order = newOrder('f1', id, level, NOW);
        const value = order.wants.reduce((sum, { crop, crates }) => sum + villageCrop(crop).price * crates, 0);
        expect(order.wants.every(({ crop, crates }) => villageCrop(crop).level <= level && crates >= 2 && crates <= 24)).toBe(true);
        expect(new Set(order.wants.map(({ crop }) => crop)).size).toBe(order.wants.length);
        expect(order.pays).toBeGreaterThan(value * 1.35);
      }
  });

  it('pay once, give experience, and make room for the next customer a little later', () => {
    const [order] = ordersOf(farmOf(having({})));
    const village = having({ store: { ...filled(order), pumpkin: 3 } });
    const done = deliver(village, 'f1', order.id, NOW);
    expect(farmOf(done)).toMatchObject({ coins: 100 + order.pays, xp: order.xp, store: { pumpkin: 3 } });
    expect(() => deliver(done, 'f1', order.id, NOW)).toThrow(/gone/);
    const next = ordersOf(farmOf(done))[0];
    expect(next).toMatchObject({ id: ORDER_PLACES, from: NOW + NEXT_ORDER_MINUTES * MINUTE_MS });
    expect(() => declineOrder(done, 'f1', next.id, NOW)).toThrow(/gone/);
    expect(ordersOf(farmOf(declineOrder(done, 'f1', next.id, next.from)))[0].id).toBe(ORDER_PLACES + 1);
  });

  it('take nothing when something is missing', () => {
    const [order] = ordersOf(farmOf(having({})));
    expect(() => deliver(having({}), 'f1', order.id, NOW)).toThrow(/wants/);
    for (const id of [99, '0', null, undefined]) expect(() => deliver(having({ store: { beans: 99 } }), 'f1', id, NOW)).toThrow(/gone/);
  });
});

describe('a farmer who looks in now and then', () => {
  /** Harvests, sells and replants the best crop they may, going through the crops in turn. */
  const play = (visitEveryMinutes: number, days: number) => {
    let village = having({});
    for (let now = NOW, visit = 0; now < NOW + days * 24 * HOUR; now += visitEveryMinutes * MINUTE_MS, visit++) {
      const ripe = farmOf(village).plots.flatMap((planting, i) => (planting && planting.readyAt <= now ? [i] : []));
      if (ripe.length > 0) village = harvest(village, 'f1', ripe, now);
      for (const [crop, crates] of Object.entries(storeOf(farmOf(village)))) village = sell(village, 'f1', crop, crates, now);
      const known = VILLAGE_CROPS.filter((crop) => crop.level <= farmLevel(farmOf(village))).slice(-3);
      farmOf(village).plots.forEach((planting, i) => {
        const { coins } = farmOf(village);
        const seed = [known[(visit + i) % known.length], VILLAGE_CROPS[0]].find((crop) => crop.seedCost <= coins);
        if (!planting && seed) village = plant(village, 'f1', i, seed.id, now);
      });
    }
    return farmOf(village);
  };

  it('gets steadily richer, and more so by visiting often', () => {
    const [daily, often] = [play(8 * 60, 7), play(60, 7)];
    expect(daily.coins).toBeGreaterThan(300);
    expect(often.coins).toBeGreaterThan(daily.coins);
    expect(farmLevel(daily)).toBeGreaterThan(3);
    expect(xpFor(farmLevel(often))).toBeLessThanOrEqual(often.xp!);
  });
});
