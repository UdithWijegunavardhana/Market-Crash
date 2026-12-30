import { describe, expect, it } from 'vitest';
import {
  addFarm, CART_ROOM, cartOf, GUESS_PRIZE, loadCart, MARKET_DAY_MS, MARKET_SLOT_MS, marketDayAt, newVillage, opensAt, sell, settleMarketDay, snapshotFor, type Store, storeOf, type Village,
  VILLAGE_CROPS, villageCrop,
} from '../src';

const DAY = 60_000;
const NOW = DAY * MARKET_DAY_MS;
const LATER = NOW + MARKET_DAY_MS;

function villageWith(...stores: Store[]): Village {
  const village = stores.reduce((state, _, i) => addFarm(state, `f${i}`, `Farmer ${i}`), newVillage('v1', 'ABCDE', NOW));
  const wealthy = { ...village, farms: village.farms.map((farm, i) => ({ ...farm, store: stores[i] })) };
  return { ...settleMarketDay(wealthy, NOW), marketDay: { day: DAY, wanted: 'pumpkin' } };
}
const load = (village: Village, i: number, cart: Store) =>
  Object.entries(cart).reduce((state, [crop, crates]) => loadCart(state, `f${i}`, crop, crates), village);
const packed = (...carts: Store[]) => carts.reduce((village, cart, i) => load(village, i, cart), villageWith(...carts));
const reportOf = (village: Village) => settleMarketDay(village, LATER).marketDay!.last!;
const priceOf = (village: Village, crop: string) => reportOf(village).crops.find((sold) => sold.crop === crop)!.price;

describe('market day', () => {
  it('comes with fresh prices, so its news is sent on time', () => {
    expect(MARKET_DAY_MS % MARKET_SLOT_MS).toBe(0);
    for (const speed of [1, 3, 200]) {
      const day = marketDayAt(NOW, speed);
      expect(marketDayAt(opensAt(day, speed), speed)).toBe(day + 1);
      expect(marketDayAt(opensAt(day, speed) - 1, speed)).toBe(day);
    }
  });

  it('crashes what everyone brings and pays well for what few thought of', () => {
    const village = packed({ potato: 24 }, { potato: 24 }, { potato: 24 }, { carrot: 24 });
    expect(priceOf(village, 'potato')).toBe(Math.round(villageCrop('potato').price * (28 / 72) ** 2));
    expect(priceOf(village, 'carrot')).toBe(Math.round(villageCrop('carrot').price * (28 / 24) ** 2));
  });

  it('stays within bounds, however much or little comes', () => {
    const herd = packed(...Array.from({ length: 8 }, () => ({ potato: 24 })));
    expect(priceOf(herd, 'potato')).toBe(Math.round(8 * 0.15));
    expect(priceOf(packed({ corn: 1 }), 'corn')).toBe(Math.round(17 * 2.5));
  });

  it('buys twice as much of the wanted crop', () => {
    const village = packed({ carrot: 24 }, { carrot: 24 });
    const wanted = { ...village, marketDay: { day: DAY, wanted: 'carrot' as const } };
    expect(priceOf(wanted, 'carrot')).toBeGreaterThan(priceOf(village, 'carrot') * 1.5);
  });

  it('pays every farmer, empties the carts and says who brought what', () => {
    const village = packed({ potato: 12 }, {});
    const after = settleMarketDay(village, LATER);
    expect(after.farms[0].coins - village.farms[0].coins).toBe(113);
    expect(after.farms[1].coins).toBe(village.farms[1].coins);
    expect(after.farms.map(cartOf)).toEqual([{}, {}]);
    expect(after.marketDay!.last!.farms).toEqual([
      { id: 'f0', name: 'Farmer 0', cart: { potato: 12 }, earned: 113 },
      { id: 'f1', name: 'Farmer 1', cart: {}, earned: 0 },
    ]);
    expect(settleMarketDay(after, LATER + 1)).toBe(after);
  });

  it('pays once, also when nobody looked for a week', () => {
    const village = packed({ potato: 12 });
    const after = settleMarketDay(village, NOW + 21 * MARKET_DAY_MS);
    expect(after.farms[0].coins - village.farms[0].coins).toBe(113);
    const quiet = settleMarketDay(after, NOW + 22 * MARKET_DAY_MS);
    expect(quiet.farms).toEqual(after.farms);
    expect(quiet.marketDay!.last).toEqual(after.marketDay!.last);
  });

  it('wants only what everyone can grow, and not always the same', () => {
    const wanted = Array.from({ length: 60 }, (_, i) => settleMarketDay(villageWith({}, {}), NOW + (i + 1) * MARKET_DAY_MS).marketDay!.wanted);
    expect(new Set(wanted)).toEqual(new Set(VILLAGE_CROPS.filter(({ level }) => level === 1).map(({ id }) => id)));
  });

  it('keeps the load secret until the market opens', () => {
    const village = packed({ potato: 12 }, {});
    const seen = snapshotFor(village, 'f1', new Set(), NOW);
    expect(seen.farms.map(({ coming }) => coming)).toEqual([true, false]);
    expect(JSON.stringify([seen.farms, seen.own.cart, seen.marketDay])).not.toContain('potato');
    expect(snapshotFor(village, 'f0', new Set(), NOW).own.cart).toEqual({ potato: 12 });
    expect(seen.marketDay).toMatchObject({ opensAt: LATER, wanted: 'pumpkin', demand: 13, cartRoom: CART_ROOM, rumour: null, last: null, guessPrize: GUESS_PRIZE });
  });

  it('only takes crates that are there and that fit', () => {
    const village = villageWith({ potato: 30, rice: 2 });
    for (const crates of [0, -1, 1.5, '1', null, NaN]) expect(() => loadCart(village, 'f0', 'potato', crates)).toThrow(/how many/);
    for (const crop of ['gold', '__proto__', null]) expect(() => loadCart(village, 'f0', crop, 1)).toThrow(/Unknown crop/);
    expect(() => loadCart(village, 'f0', 'rice', 3)).toThrow(/fewer than 3/);
    const full = loadCart(village, 'f0', 'potato', CART_ROOM);
    expect(storeOf(full.farms[0])).toEqual({ potato: 6, rice: 2 });
    expect(() => loadCart(full, 'f0', 'rice', 1)).toThrow(/room for 24/);
  });

  it('is the only place to sell crops in a village made for friends', () => {
    const friends = { ...villageWith({ potato: 8 }), friends: true };
    expect(() => sell(friends, 'f0', 'potato', 4, NOW)).toThrow(/market opens/);
    expect(snapshotFor(friends, 'f0', new Set(), NOW).marketOnly).toBe(true);
    const sold = settleMarketDay(load(friends, 0, { potato: 8 }), LATER);
    expect(sold.farms[0].coins).toBeGreaterThan(friends.farms[0].coins);
    expect(sold.friends).toBe(true);
    expect(snapshotFor(villageWith({}), 'f0', new Set(), NOW).marketOnly).toBe(false);
  });
});
