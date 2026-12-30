import { describe, expect, it } from 'vitest';
import {
  addFarm, averageIn, canCompete, CONTEST_PRIZE, finishContest, GUESS_PRIZE, guessMarket, helpVillage, loadCart, makeOffer, MARKET_DAY_MS, MARKET_SLOT_MS, newVillage, plant, removeFarm,
  say, SEASON_PRIZE, seasonAt, seasonEndsAt, snapshotFor, type Store, storeOf, supplyTown, TOWN_ORDER_MS, upToDate, type Village, VILLAGE_CROPS, villageName, waterFor, weekAt, weekEndsAt, xpFor,
} from '../src';

const WEEK_MS = 42 * MARKET_DAY_MS;
const START = seasonEndsAt(724);
const OPEN = START + MARKET_DAY_MS;

function villageWith(...stores: Store[]): Village {
  const village = stores.reduce((state, _, i) => addFarm(state, `f${i}`, ['Ann', 'Bob', 'Cara', 'Dan'][i]), newVillage('v1', 'ABCDE', START, true));
  return upToDate({ ...village, farms: village.farms.map((farm, i) => ({ ...farm, store: stores[i] })) }, START);
}
function packed(...carts: Store[]): Village {
  const village = villageWith(...carts);
  const loaded = carts.reduce<Village>((state, cart, i) => Object.entries(cart).reduce((s, [crop, crates]) => loadCart(s, `f${i}`, crop, crates), state), village);
  return { ...loaded, marketDay: { ...loaded.marketDay!, wanted: 'pumpkin' } };
}
const seenBy = (village: Village, i: number, now = START) => snapshotFor(village, `f${i}`, new Set(), now);
const coinsOf = (village: Village) => village.farms.map(({ coins }) => coins);

describe('the market reveal', () => {
  it('lets the carts come one by one, the best sale last, until the final prices stand', () => {
    const { last } = upToDate(packed({ potato: 24 }, { potato: 22, carrot: 2 }, {}, { potato: 4 }), OPEN).marketDay!;
    expect(last!.arrivals!.map(({ farm }) => farm)).toEqual(['f3', 'f0', 'f1']);
    const potato = last!.arrivals!.map(({ prices }) => prices.potato!);
    expect(potato).toEqual([...potato].sort((a, b) => b - a));
    expect(last!.arrivals!.at(-1)!.prices).toEqual(Object.fromEntries(last!.crops.map(({ crop, price }) => [crop, price])));
  });
});

describe('market stories', () => {
  const linesOf = (village: Village, now = OPEN) => upToDate(village, now).stories![0].lines;

  it('say what moved the prices, who won and what was missing', () => {
    expect(linesOf(packed({ potato: 24 }, { potato: 24 }, { potato: 20 }))).toEqual([
      'Three farmers brought potatoes, so the price fell by 87%.',
      expect.stringMatching(/^Ann and Bob earned the most: \d+ coins\.$/),
      'The town wanted pumpkins, but nobody brought any.',
    ]);
    expect(linesOf(packed({ carrot: 2 }, {}))[0]).toBe('Only Ann brought carrots, and the price rose by 150%.');
  });

  it('lead with a crash rather than with a smaller surprise upwards', () => {
    expect(linesOf(packed({ potato: 24 }, { potato: 24 }, { potato: 24 }, { carrot: 4 }))[0]).toBe('Three farmers brought potatoes, so the price fell by 87%.');
  });

  it('share a first place, and tell whether the rumour was true', () => {
    const village = packed({ potato: 5 }, { potato: 5 });
    const lines = (crop: 'potato' | 'rice') => linesOf({ ...village, marketDay: { ...village.marketDay!, rumour: { kind: 'some', crop } } });
    expect(lines('potato')).toContain('The rumour about potatoes was true.');
    expect(lines('rice')).toContain('The rumour about rice was wrong.');
    expect(lines('rice')[1]).toMatch(/^Ann and Bob earned the most/);
  });

  it('are kept for a while, newest first', () => {
    let village = packed({ potato: 24 }, {});
    for (let i = 1; i <= 9; i++) {
      village = upToDate(village, START + i * MARKET_DAY_MS);
      village = loadCart({ ...village, farms: village.farms.map((farm) => ({ ...farm, store: { potato: 5 } })) }, 'f0', 'potato', 5);
    }
    const { stories } = seenBy(village, 1, START + 9 * MARKET_DAY_MS);
    expect(stories.map(({ at }) => at)).toEqual([9, 8, 7, 6, 5, 4].map((i) => START + i * MARKET_DAY_MS));
  });
});

describe('guesses', () => {
  it('pay for the most crowded crop, and are secret until then', () => {
    const guessed = guessMarket(guessMarket(packed({ potato: 9 }, { carrot: 5 }, {}), 'f1', 'potato'), 'f2', 'rice');
    expect(seenBy(guessed, 1).own.guess).toBe('potato');
    expect(JSON.stringify(seenBy(guessed, 0).farms)).not.toContain('potato');
    const sold = upToDate(guessed, OPEN);
    expect(sold.farms[1].coins - guessed.farms[1].coins).toBe(sold.marketDay!.last!.farms[1].earned + GUESS_PRIZE);
    expect(sold.farms[2].coins).toBe(guessed.farms[2].coins);
    expect(sold.marketDay!.last!.farms.map(({ guessed: guess }) => guess?.right)).toEqual([undefined, true, false]);
    expect(seenBy(sold, 1, OPEN).own.guess).toBeNull();
    expect(sold.stories![0].lines).toContain('Bob guessed the crowded crop.');
  });

  it('pay nothing when only one cart comes, and need a neighbour and a real crop', () => {
    const guessed = guessMarket(packed({ potato: 9 }, {}), 'f1', 'potato');
    expect(upToDate(guessed, OPEN).farms[1].coins).toBe(guessed.farms[1].coins);
    expect(() => guessMarket(villageWith({}), 'f0', 'potato')).toThrow(/neighbour/);
    expect(() => guessMarket(guessed, 'f1', '__proto__')).toThrow(/Unknown crop/);
  });
});

describe('watering', () => {
  const planted = () => plant(plant(villageWith({}, {}), 'f1', 0, 'beans', START), 'f1', 1, 'potato', START);

  it('helps the slowest plant of a neighbour, once between two markets', () => {
    const village = planted();
    const helped = waterFor(village, 'f0', 'f1', START);
    const left = (state: Village, plot: number) => state.farms[1].plots[plot]!.readyAt - START;
    expect(left(helped, 0)).toBe(left(village, 0));
    expect(left(helped, 1)).toBe(Math.round(left(village, 1) * 0.8));
    expect(helped.farms[0].xp).toBe(5);
    expect(seenBy(helped, 1).messages.at(-1)!.text).toBe('I watered your plants, Bob!');
    expect(seenBy(helped, 0).farms.map(({ watered }) => watered)).toEqual([false, true]);
    expect(() => waterFor(helped, 'f0', 'f1', START + 1)).toThrow(/already/);
    expect(waterFor(plant(upToDate(helped, OPEN), 'f1', 2, 'potato', OPEN), 'f0', 'f1', OPEN)).toBeTruthy();
    expect(say(helped, 'f0', 'hello', undefined, START)).toBeTruthy();
  });

  it('needs a neighbour with something growing, and is not a line to say', () => {
    expect(() => waterFor(villageWith({}, {}), 'f0', 'f1', START)).toThrow(/Nothing needs water/);
    for (const to of ['f0', null, 7]) expect(() => waterFor(planted(), 'f0', to, START)).toThrow(/neighbour/);
    expect(() => say(planted(), 'f0', 'watered', undefined, START)).toThrow(/Unknown message/);
  });
});

describe('orders of the town', () => {
  const crop = villageWith({}, {}).townOrder!.crop;
  const full = () => villageWith({ [crop]: 30 }, { [crop]: 30 });

  it('pay at once, and more for everyone who helped when all of it came', () => {
    const village = full();
    const { crates, pays, bonus } = village.townOrder!;
    expect(crates).toBe(32);
    const half = supplyTown(village, 'f0', 20);
    expect(half.farms[0].coins - village.farms[0].coins).toBe(20 * pays);
    expect(seenBy(half, 1).townOrder).toMatchObject({ got: 20, mine: 0 });
    const done = supplyTown(half, 'f1', 30);
    expect(storeOf(done.farms[1])).toEqual({ [crop]: 18 });
    expect(coinsOf(done).map((coins, i) => coins - village.farms[i].coins)).toEqual([20 * (pays + bonus), 12 * (pays + bonus)]);
    expect(() => supplyTown(done, 'f1', 1)).toThrow(/everything/);
  });

  it('end in time, when news is sent anyway', () => {
    expect(TOWN_ORDER_MS % MARKET_SLOT_MS).toBe(0);
    const village = supplyTown(full(), 'f0', 20);
    const { endsAt } = seenBy(village, 0).townOrder;
    expect(upToDate(village, endsAt - 1).townOrder!.brought).toEqual({ f0: 20 });
    expect(upToDate(village, endsAt).townOrder).toMatchObject({ brought: {}, number: village.townOrder!.number + 1 });
    for (const crates of [0, -1, 1.5, '3', NaN]) expect(() => supplyTown(full(), 'f0', crates)).toThrow(/how many/);
  });
});

describe('seasons', () => {
  it('last four weeks, and every one has a crop for beginners', () => {
    expect(seasonEndsAt(725) - START).toBe(4 * WEEK_MS);
    for (let i = 0; i < 4; i++) {
      const { season, crops } = seenBy(villageWith({}), 0, START + i * 4 * WEEK_MS);
      expect(season.crops.some((id) => VILLAGE_CROPS.find((crop) => crop.id === id)!.level === 1)).toBe(true);
      const beans = crops.find(({ id }) => id === 'beans')!;
      expect(beans.growMinutes).toBe(season.crops.includes('beans') ? 4 : 5);
    }
  });

  it('crown the best farm and leave everything else', () => {
    const sold = upToDate(packed({ potato: 12 }, {}), OPEN);
    const after = upToDate(sold, seasonEndsAt(seasonAt(OPEN)));
    expect(after.farms[0]).toMatchObject({ crowns: 1, trophies: 1, coins: sold.farms[0].coins + SEASON_PRIZE });
    expect(after.season).toMatchObject({ earned: {}, champion: { farm: 'f0' } });
    expect(seenBy(sold, 1, OPEN).farms[0].seasonEarned).toBe(sold.season!.earned.f0);
  });
});

describe('villages against each other', () => {
  it('compare the average of their farms, also after the week is over', () => {
    const ours = upToDate(packed({ potato: 12 }, {}), OPEN);
    const theirs = upToDate({ ...packed({ potato: 12 }, {}, {}, {}), id: 'v2' }, OPEN);
    const week = weekAt(START);
    const later = START + WEEK_MS;
    expect(averageIn(ours, week)).toBeGreaterThan(averageIn(theirs, week));
    const [won, lost] = [finishContest(upToDate(ours, later), upToDate(theirs, later), week), finishContest(upToDate(theirs, later), upToDate(ours, later), week)];
    expect(won.contest).toMatchObject({ week, rival: villageName(theirs), ours: averageIn(ours, week), theirs: averageIn(theirs, week) });
    expect(won.farms[1].coins).toBe(ours.farms[1].coins + CONTEST_PRIZE);
    expect(coinsOf(lost)).toEqual(coinsOf(theirs));
  });

  it('show the other village by its made-up name only', () => {
    const { contest, name } = snapshotFor(villageWith({}, {}), 'f0', new Set(), START, 1, { name: 'Sunny Hill', average: 7 });
    expect(contest).toMatchObject({ rival: 'Sunny Hill', ours: 0, theirs: 7, last: null });
    expect(name).toMatch(/^[A-Z]\w+ [A-Z]\w+$/);
    expect(canCompete(villageWith({}))).toBe(false);
    expect(weekEndsAt(weekAt(START))).toBe(START + WEEK_MS);
  });
});

describe('coming late', () => {
  it('makes the first seeds cheap in a village that is ahead', () => {
    const ahead = { ...villageWith({}), farms: [{ ...villageWith({}).farms[0], xp: xpFor(3) }] };
    const joined = upToDate(addFarm(ahead, 'f1', 'Bob'), START);
    expect(seenBy(joined, 1).own.starterSeeds).toBe(20);
    expect(seenBy(joined, 1).crops.find(({ id }) => id === 'potato')!.seedCost).toBe(6);
    const planted = plant(joined, 'f1', 0, 'potato', START);
    expect(planted.farms[1]).toMatchObject({ coins: 94, starterSeeds: 19 });
    expect(seenBy(upToDate(addFarm(villageWith({}), 'f1', 'Bob'), START), 1).own.starterSeeds).toBe(0);
  });
});

describe('sending somebody away', () => {
  it('is for the founder, gives offered crates back and leaves nothing behind', () => {
    let village = upToDate(packed({ potato: 9 }, { potato: 20 }, {}), OPEN);
    village = { ...village, farms: village.farms.map((farm) => ({ ...farm, store: Object.fromEntries(VILLAGE_CROPS.map(({ id }) => [id, 3])) })) };
    village = makeOffer(makeOffer(village, 'f0', 'f1', 'potato', 2, 5), 'f1', 'f2', 'potato', 1, 5);
    village = say(waterFor(plant(village, 'f1', 0, 'beans', OPEN), 'f0', 'f1', OPEN), 'f1', 'hello', undefined, OPEN);
    village = helpVillage(village, 'f1', village.goal!.wants[0].crop, 1);
    expect(() => removeFarm(village, 'f1', 'f2')).toThrow(/Only the founder/);
    for (const farm of ['f0', null]) expect(() => removeFarm(village, 'f0', farm)).toThrow(/neighbour/);
    const left = removeFarm(village, 'f0', 'f1');
    expect(storeOf(left.farms[0]).potato).toBe(3);
    expect(left).toMatchObject({ offers: [], messages: [], goal: { helpers: {} } });
    expect(left.goal!.got).toEqual(village.goal!.got);
    expect(JSON.stringify([seenBy(left, 0, OPEN), left.week, left.season])).not.toMatch(/"f1":/);
    const muchLater = seenBy(upToDate(left, OPEN + 6 * WEEK_MS), 0, OPEN + 6 * WEEK_MS);
    expect(muchLater.farms).toHaveLength(2);
  });
});
