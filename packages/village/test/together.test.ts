import { describe, expect, it } from 'vitest';
import {
  addFarm, answerOffer, helpVillage, loadCart, makeOffer, MARKET_DAY_MS, MARKET_SLOT_MS, MAX_OFFERS, newVillage, RUMOUR_MS, say, snapshotFor, type Store, storeOf, takeBackOffer,
  upToDate, type Village, weekAt, weekEndsAt,
} from '../src';

const WEEK_MS = 42 * MARKET_DAY_MS;
const MONDAY = weekEndsAt(2900);
const HOUR = 60 * 60_000;

function villageWith(...stores: Store[]): Village {
  const village = stores.reduce((state, _, i) => addFarm(state, `f${i}`, `Farmer ${i}`), newVillage('v1', 'ABCDE', MONDAY));
  return upToDate({ ...village, farms: village.farms.map((farm, i) => ({ ...farm, store: stores[i] })) }, MONDAY);
}
const NEAR = MONDAY + MARKET_DAY_MS - RUMOUR_MS;
const seenBy = (village: Village, i: number, now = MONDAY) => snapshotFor(village, `f${i}`, new Set(), now);

describe('rumours', () => {
  it('go round half an hour before the market, when news is sent anyway', () => {
    expect(RUMOUR_MS % MARKET_SLOT_MS).toBe(0);
    const village = loadCart(villageWith({ potato: 12 }, {}), 'f0', 'potato', 12);
    expect(upToDate(village, NEAR - 1).marketDay!.rumour).toBeUndefined();
    expect(upToDate(village, NEAR).marketDay!.rumour).toMatchObject({ kind: 'lots' });
  });

  it('never change after, so late loads stay secret', () => {
    const heard = upToDate(villageWith({ potato: 12 }, {}), NEAR);
    expect(heard.marketDay!.rumour).toEqual({ kind: 'quiet' });
    expect(upToDate(loadCart(heard, 'f0', 'potato', 12), NEAR + 1).marketDay!.rumour).toEqual({ kind: 'quiet' });
  });

  it('are mostly true, name nobody and start anew every market day', () => {
    let right = 0;
    for (let i = 0; i < 200; i++) {
      const village = loadCart({ ...villageWith({ potato: 4 }, {}), id: `v${i}` }, 'f0', 'potato', 4);
      const { rumour } = seenBy(upToDate(village, NEAR), 1, NEAR).marketDay;
      expect(JSON.stringify(rumour)).not.toMatch(/f0|Farmer/);
      if (rumour!.kind === 'some' && rumour!.crop === 'potato') right++;
    }
    expect(right).toBeGreaterThan(140);
    expect(right).toBeLessThan(180);
    expect(upToDate(upToDate(villageWith({}, {}), NEAR), MONDAY + MARKET_DAY_MS).marketDay!.rumour).toBeUndefined();
  });

  it('are not for somebody alone', () => {
    expect(upToDate(villageWith({}), NEAR).marketDay!.rumour).toBeUndefined();
  });
});

describe('talk', () => {
  it('says ready lines, true or not', () => {
    const village = say(villageWith({}, {}), 'f0', 'bringing', 'carrot', MONDAY);
    expect(seenBy(village, 1).messages).toEqual([{ id: 1, farm: 'f0', text: "I'm bringing carrots!", at: MONDAY }]);
  });

  it('refuses anything else, and shouting', () => {
    const village = say(villageWith({}, {}), 'f0', 'hello', undefined, MONDAY);
    expect(() => say(village, 'f1', 'rude words', undefined, MONDAY)).toThrow(/Unknown message/);
    expect(() => say(village, 'f1', 'bringing', 'rude words', MONDAY)).toThrow(/Unknown crop/);
    expect(() => say(village, 'f0', 'hello', undefined, MONDAY + 2000)).toThrow(/Wait/);
    expect(say(village, 'f0', 'hello', undefined, MONDAY + 3000).messages).toHaveLength(2);
  });

  it('forgets old messages', () => {
    const village = Array.from({ length: 50 }).reduce<Village>((state, _, i) => say(state, 'f0', 'hello', 'junk', MONDAY + i * 5000), villageWith({}, {}));
    expect(village.messages).toHaveLength(20);
    expect(village.messages!.at(-1)).toEqual({ id: 50, farm: 'f0', line: 'hello', at: MONDAY + 49 * 5000 });
  });
});

describe('weekly ranking', () => {
  const sale = () => loadCart(loadCart(villageWith({ potato: 12 }, { carrot: 4 }), 'f0', 'potato', 12), 'f1', 'carrot', 4);

  it('begins on Monday', () => {
    expect(new Date(MONDAY).getUTCDay()).toBe(1);
    expect(weekAt(MONDAY) - weekAt(MONDAY - 1)).toBe(1);
  });

  it('counts market days and crowns the best farm when the week ends', () => {
    const sold = upToDate(sale(), MONDAY + MARKET_DAY_MS);
    const [best, other] = seenBy(sold, 0, MONDAY + MARKET_DAY_MS).farms;
    expect(best.weekEarned).toBeGreaterThan(other.weekEarned);
    expect(other.weekEarned).toBeGreaterThan(0);
    const after = seenBy(sold, 0, MONDAY + WEEK_MS);
    expect(after.farms.map(({ trophies, weekEarned }) => [trophies, weekEarned])).toEqual([[1, 0], [0, 0]]);
    expect(after.ranking).toEqual({ endsAt: MONDAY + 2 * WEEK_MS, champion: { farm: 'f0', earned: best.weekEarned } });
  });

  it('gives the last market of a week to that week, however late somebody looks', () => {
    const village = sale();
    const lastDay = village.marketDay!.day + 41;
    const after = upToDate({ ...village, marketDay: { ...village.marketDay!, day: lastDay } }, MONDAY + 3 * WEEK_MS + HOUR);
    expect(after.week).toMatchObject({ week: weekAt(MONDAY) + 3, earned: {}, champion: { farm: 'f0' } });
    expect(after.farms[0].trophies).toBe(1);
  });

  it('gives no trophy for nothing, or for winning alone', () => {
    expect(upToDate(villageWith({}, {}), MONDAY + WEEK_MS).farms[0].trophies).toBeUndefined();
    const alone = loadCart(villageWith({ potato: 12 }), 'f0', 'potato', 12);
    expect(upToDate(upToDate(alone, MONDAY + MARKET_DAY_MS), MONDAY + WEEK_MS).farms[0].trophies).toBeUndefined();
  });
});

describe('village goals', () => {
  it('ask for crops that everyone can grow, more with every farm', () => {
    const [one, three] = [villageWith({}), villageWith({}, {}, {})].map((village) => village.goal!);
    expect(new Set(one.wants.map(({ crop }) => crop)).size).toBe(2);
    expect(three.wants.map(({ crates }) => crates)).toEqual(one.wants.map(({ crates }) => crates * 3));
    expect(three.pays).toBe(one.pays);
  });

  it('pay everyone when the last crate arrives, and lead to the next', () => {
    const [first, second] = villageWith({}, {}).goal!.wants;
    const village = villageWith({ [first.crop]: 99 }, { [second.crop]: 99 });
    const half = helpVillage(village, 'f0', first.crop, 99);
    expect(storeOf(half.farms[0])[first.crop]).toBe(99 - first.crates);
    expect(half.goal!.helpers).toEqual({ f0: first.crates });
    expect(() => helpVillage(half, 'f0', first.crop, 1)).toThrow(/does not need/);
    const done = helpVillage(half, 'f1', second.crop, second.crates);
    expect(done.farms.map(({ coins }) => coins)).toEqual(village.farms.map(({ coins }) => coins + village.goal!.pays));
    expect(done.goal).toMatchObject({ number: 1, got: {}, helpers: {} });
    expect(seenBy(done, 0).goal).toMatchObject({ project: 'fountain', number: 1 });
  });

  it('stay as they are once somebody has helped', () => {
    const { crop } = villageWith({}).goal!.wants[0];
    const helped = helpVillage(villageWith({ [crop]: 2 }), 'f0', crop, 2);
    expect(upToDate(addFarm(helped, 'f9', 'Late'), MONDAY).goal).toEqual(helped.goal);
    expect(upToDate(addFarm(villageWith({}), 'f9', 'Late'), MONDAY).goal!.farms).toBe(2);
  });

  it('take no nonsense', () => {
    const village = villageWith({ beans: 9, carrot: 9, potato: 9 });
    const { crop } = village.goal!.wants[0];
    for (const crates of [0, -4, 1.5, '4', NaN]) expect(() => helpVillage(village, 'f0', crop, crates)).toThrow(/how many/);
    expect(() => helpVillage(village, 'f0', '__proto__', 1)).toThrow(/does not need/);
  });
});

describe('offers', () => {
  const total = (village: Village, crop: 'potato') => village.farms.reduce((sum, farm) => sum + (storeOf(farm)[crop] ?? 0), 0);

  it('trade crates for coins', () => {
    const village = villageWith({ potato: 10 }, {});
    const open = makeOffer(village, 'f0', 'f1', 'potato', 6, 30);
    expect(storeOf(open.farms[0])).toEqual({ potato: 4 });
    const { id } = open.offers![0];
    const done = answerOffer(open, 'f1', id, true);
    expect(done.farms.map((farm) => [farm.coins, storeOf(farm).potato])).toEqual([[village.farms[0].coins + 30, 4], [village.farms[1].coins - 30, 6]]);
    expect(() => answerOffer(done, 'f1', id, true)).toThrow(/gone/);
  });

  it('bring everything back when nobody wants it', () => {
    const open = makeOffer(villageWith({ potato: 10 }, {}), 'f0', 'f1', 'potato', 6, 0);
    for (const closed of [answerOffer(open, 'f1', 1, false), takeBackOffer(open, 'f0', 1)]) {
      expect(total(closed, 'potato')).toBe(10);
      expect(storeOf(closed.farms[0])).toEqual({ potato: 10 });
      expect(closed.offers).toEqual([]);
    }
  });

  it('are only for the two', () => {
    const open = makeOffer(villageWith({ potato: 10 }, {}, {}), 'f0', 'f1', 'potato', 6, 5);
    expect([0, 1, 2].map((i) => seenBy(open, i).own.offers.length)).toEqual([1, 1, 0]);
    expect(() => answerOffer(open, 'f2', 1, true)).toThrow(/gone/);
    expect(() => answerOffer(open, 'f0', 1, true)).toThrow(/gone/);
    expect(() => takeBackOffer(open, 'f1', 1)).toThrow(/gone/);
  });

  it('need coins, room and a real neighbour', () => {
    const village = villageWith({ potato: 30 }, { rice: 38 });
    const offer = (crates: unknown, price: unknown, to: unknown = 'f1') => makeOffer(village, 'f0', to, 'potato', crates, price);
    expect(() => answerOffer(offer(1, 100), 'f1', 1, true)).toThrow(/You need/);
    expect(() => answerOffer(offer(3, 0), 'f1', 1, true)).toThrow(/no room/);
    for (const price of [-1, 0.5, '5', NaN, 1e9]) expect(() => offer(1, price)).toThrow(/price/);
    for (const to of ['f0', null, 7]) expect(() => offer(1, 0, to)).toThrow(/neighbour/);
    expect(() => offer(1, 0, 'f7')).toThrow(/not found/);
    expect(() => offer(31, 0)).toThrow(/fewer/);
    const many = Array.from({ length: MAX_OFFERS }).reduce<Village>((state) => makeOffer(state, 'f0', 'f1', 'potato', 1, 0), village);
    expect(() => makeOffer(many, 'f0', 'f1', 'potato', 1, 0)).toThrow(/open offers/);
  });
});
