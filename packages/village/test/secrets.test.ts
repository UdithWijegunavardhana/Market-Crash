import { describe, expect, it } from 'vitest';
import {
  addFarm, answerDeal, askPrice, bringFood, buyGiantSeeds, chooseWanted, COLD_ROOM, coldOf, DEAL_CRATES, FEAST_PRIZE, FESTIVAL_MS, FESTIVAL_STAGES, FIELD_ROWS, forecast, HAGGLE_CRATES, harvestField, loadCart,
  MARKET_DAY_MS, MARKET_SLOT_MS, MAX_DEALS, merchantAt, moveCold, newVillage, NOTICE, plant, plantRow, proposeDeal, removeFarm, ROSETTE_PRIZE, ROWS_EACH, seasonEndsAt, SMALL_CART, snapshotFor,
  specialOn, SPY_PRICE, spyOn, startHaggle, type Store, storeOf, takeBackDeal, upToDate, type Village, VILLAGE_CROPS, type Vow, voteFor, waterField, wear,
} from '../src';

const START = seasonEndsAt(724);
const OPEN = START + MARKET_DAY_MS;
const DAY_MS = 6 * MARKET_DAY_MS;

function villageWith(...stores: Store[]): Village {
  const village = stores.reduce((state, _, i) => addFarm(state, `f${i}`, ['Ann', 'Bob', 'Cara', 'Dan'][i]), newVillage('v1', 'ABCDE', START, true));
  return upToDate({ ...village, farms: village.farms.map((farm, i) => ({ ...farm, coins: 1000, store: stores[i] })) }, START);
}
const load = (village: Village, i: number, cart: Store) => Object.entries(cart).reduce((state, [crop, crates]) => loadCart(state, `f${i}`, crop, crates), village);
const seenBy = (village: Village, i: number, now = START) => snapshotFor(village, `f${i}`, new Set(), now);
const bring = (crop: Vow['crop']): Vow => ({ kind: 'bring', crop });
const avoid = (crop: Vow['crop']): Vow => ({ kind: 'avoid', crop });

/** Moves a village to a market of a special kind, or an ordinary one, without anything happening on the way. */
function atMarket(village: Village, kind: string | undefined): Village {
  for (let day = village.marketDay!.day; ; day++) {
    if (specialOn(village.id, day)?.kind === kind) return { ...village, marketDay: { ...village.marketDay!, day, wanted: 'pumpkin' } };
  }
}
const sell = (village: Village) => upToDate(village, (village.marketDay!.day + 1) * MARKET_DAY_MS);

describe('secret deals', () => {
  const agreed = () => {
    const asked = proposeDeal(villageWith({ carrot: 24 }, { beans: 24, potato: 9 }, {}), 'f0', 'f1', bring('carrot'), avoid('potato'));
    return answerDeal(asked, 'f1', asked.deals![0].id, true);
  };

  it('are between two farmers, and the market shows who kept their word', () => {
    const village = agreed();
    expect(seenBy(village, 1).own.deals).toHaveLength(1);
    expect(JSON.stringify(seenBy(village, 2))).not.toContain('"gives"');
    const sold = upToDate(load(load(village, 0, { carrot: DEAL_CRATES }), 1, { potato: 1 }), OPEN);
    expect(seenBy(sold, 2, OPEN).dealsDone!.vows.map(({ farm, kept }) => [farm, kept])).toEqual([['f0', true], ['f1', false]]);
    expect(seenBy(sold, 2, OPEN).farms.map(({ kept, broken }) => [kept, broken])).toEqual([[1, 0], [0, 1], [0, 0]]);
    expect(sold.stories![0].lines).toContain('Bob promised Ann to bring no potatoes, and broke the promise.');
    expect(sold.deals).toEqual([]);
  });

  it('need enough crates, and an answer', () => {
    expect(upToDate(load(agreed(), 0, { carrot: DEAL_CRATES - 1 }), OPEN).dealsDone!.vows.map(({ kept }) => kept)).toEqual([false, true]);
    const open = proposeDeal(villageWith({}, {}), 'f0', 'f1', bring('carrot'), avoid('potato'));
    expect(upToDate(open, OPEN)).toMatchObject({ deals: [] });
    expect(upToDate(open, OPEN).dealsDone).toBeUndefined();
  });

  it('can be refused or taken back, but not once agreed', () => {
    const open = proposeDeal(villageWith({}, {}), 'f0', 'f1', bring('carrot'), avoid('potato'));
    const { id } = open.deals![0];
    expect(answerDeal(open, 'f1', id, false).deals).toEqual([]);
    expect(takeBackDeal(open, 'f0', id).deals).toEqual([]);
    expect(() => answerDeal(open, 'f0', id, true)).toThrow(/gone/);
    expect(() => takeBackDeal(agreed(), 'f0', id)).toThrow(/gone/);
  });

  it('refuse nonsense and too many', () => {
    const village = villageWith({}, {}, {}, {});
    for (const vow of [null, {}, { kind: 'burn', crop: 'rice' }, { kind: 'bring', crop: '__proto__' }]) expect(() => proposeDeal(village, 'f0', 'f1', vow, bring('rice'))).toThrow(/promise/);
    expect(() => proposeDeal(village, 'f0', 'f0', bring('rice'), bring('rice'))).toThrow(/neighbour/);
    const full = ['f1', 'f2', 'f3'].reduce((state, to) => proposeDeal(state, 'f0', to, bring('rice'), avoid('rice')), village);
    expect(full.deals).toHaveLength(MAX_DEALS);
    expect(() => proposeDeal(full, 'f1', 'f0', bring('rice'), bring('rice'))).toThrow(/already/);
  });
});

describe('looking at a cart', () => {
  it('tells one true thing once, and the neighbour only learns that somebody did', () => {
    for (let i = 0; i < 40; i++) {
      const village = load({ ...villageWith({}, { potato: 9 }, {}), id: `v${i}` }, 1, { potato: 9 });
      const spied = spyOn(village, 'f0', 'f1');
      const [hint] = seenBy(spied, 0).own.hints;
      if (hint.kind === 'empty') throw new Error('it is not empty');
      expect(hint.crop === 'potato').toBe(hint.kind === 'some');
      expect(spied.farms[0].coins).toBe(1000 - SPY_PRICE);
      expect(seenBy(spied, 1).own).toMatchObject({ spiedOn: 1, hints: [] });
      expect(() => spyOn(spied, 'f0', 'f1')).toThrow(/already/);
      expect(seenBy(upToDate(spied, OPEN), 0, OPEN).own.hints).toEqual([]);
    }
  });

  it('sees an empty cart, but not the own one', () => {
    const village = villageWith({}, {});
    expect(seenBy(spyOn(village, 'f0', 'f1'), 0).own.hints).toEqual([{ farm: 'f1', kind: 'empty' }]);
    for (const to of ['f0', null]) expect(() => spyOn(village, 'f0', to)).toThrow(/neighbour/);
  });
});

describe('the shopkeeper', () => {
  const talking = () => startHaggle(load(villageWith({ potato: 24 }, { potato: 24 }), 0, { potato: 24 }), 'f0', 'potato');

  it('pays the agreed price, whatever the market does', () => {
    const village = talking();
    const { offer, crates } = village.farms[0].haggle!;
    expect(crates).toBe(HAGGLE_CRATES);
    const agreed = atMarket(askPrice(village, 'f0', offer), undefined);
    const fixed = { ...agreed, farms: agreed.farms.map((farm) => ({ ...farm, ...(farm.haggle && { haggle: { ...farm.haggle, day: agreed.marketDay!.day } }) })) };
    const sold = sell(load(fixed, 1, { potato: 24 }));
    const { price, usualPrice } = sold.marketDay!.last!.crops[0];
    expect(price).toBeLessThan(usualPrice / 2);
    const [mine, theirs] = sold.marketDay!.last!.farms;
    expect(mine).toMatchObject({ fixed: { crop: 'potato', crates: HAGGLE_CRATES, pays: offer } });
    expect(Math.abs(mine.earned - offer - theirs.earned / 2)).toBeLessThan(1);
    expect(sold.farms[0].haggle).toBeUndefined();
  });

  it('comes closer with every try until his patience is over', () => {
    let village = talking();
    const offers = [village.farms[0].haggle!.offer];
    while (village.farms[0].haggle!.state === 'open') {
      village = askPrice(village, 'f0', 102);
      offers.push(village.farms[0].haggle!.offer);
    }
    expect(offers.length).toBeGreaterThan(1);
    expect(offers).toEqual([...offers].sort((a, b) => a - b));
    expect(village.farms[0].haggle!.state).toBe('gone');
    expect(() => askPrice(village, 'f0', 1)).toThrow(/not here/);
    expect(() => startHaggle(village, 'f0', 'potato')).toThrow(/once/);
  });

  it('keeps his limit to himself, and only looks at loaded crates', () => {
    const village = talking();
    expect(Object.keys(seenBy(village, 0).own.haggle!).sort()).toEqual(['asked', 'crates', 'crop', 'offer', 'state', 'usual']);
    expect(seenBy(village, 1).own.haggle).toBeNull();
    expect(() => startHaggle(village, 'f1', 'potato')).toThrow(/cart/);
    for (const price of [0, 1.5, '9', NaN]) expect(() => askPrice(village, 'f0', price)).toThrow(/Name a price/);
  });
});

describe('the cold store', () => {
  it('keeps crates for rent by the day', () => {
    const cooled = moveCold(villageWith({ potato: 30 }), 'f0', 'potato', 20, false);
    expect(seenBy(cooled, 0).own).toMatchObject({ store: { potato: 10 }, cold: { potato: 20 } });
    expect(upToDate(cooled, START + DAY_MS).farms[0].coins).toBe(980);
    expect(upToDate(cooled, START + 30 * DAY_MS).farms[0].coins).toBe(1000 - 7 * 20);
    const back = moveCold(cooled, 'f0', 'potato', 20, true);
    expect(storeOf(back.farms[0])).toEqual({ potato: 30 });
    expect(coldOf(back.farms[0])).toEqual({});
    expect(() => moveCold(cooled, 'f0', 'potato', 5, false)).toThrow(new RegExp(`${COLD_ROOM} crates`));
    expect(() => moveCold({ ...cooled, farms: [{ ...cooled.farms[0], store: { rice: 40 } }] }, 'f0', 'potato', 1, true)).toThrow(/no room/);
  });

  it('never takes more than there is', () => {
    const cooled = moveCold(villageWith({ potato: 20 }), 'f0', 'potato', 20, false);
    expect(upToDate({ ...cooled, farms: [{ ...cooled.farms[0], coins: 3 }] }, START + DAY_MS).farms[0].coins).toBe(0);
  });
});

describe('special markets', () => {
  it('are announced a day ahead, and not earlier', () => {
    const village = villageWith({}, {});
    const first = village.marketDay!.day;
    for (let day = first; day < first + 60; day++) {
      const now = day * MARKET_DAY_MS;
      const { special, nextSpecial } = seenBy(upToDate(village, now), 0, now).marketDay;
      expect(special).toEqual(specialOn('v1', day));
      const ahead = Array.from({ length: NOTICE }, (_, i) => specialOn('v1', day + 1 + i)).find((found) => found);
      expect(nextSpecial?.kind).toBe(ahead?.kind);
    }
  });

  it('change the prices, the crowd or the carts', () => {
    const crops: Store = { potato: 12, carrot: 6, beans: 3, rice: 2 };
    const priceOf = (kind: string | undefined, crop: string) => sell(load(atMarket(villageWith(crops, {}), kind), 0, crops)).marketDay!.last!.crops.find((sale) => sale.crop === crop)!.price;
    expect(priceOf('rare', 'potato')).toBeLessThan(priceOf(undefined, 'potato'));
    expect(priceOf('rare', 'carrot')).toBeGreaterThan(priceOf(undefined, 'carrot'));
    const crowd = atMarket(villageWith({}, {}), 'crowd');
    expect(seenBy(crowd, 0, crowd.marketDay!.day * MARKET_DAY_MS).marketDay.demand).toBe(26);
    expect(() => load(atMarket(villageWith({ potato: 24 }), 'small'), 0, { potato: SMALL_CART + 1 })).toThrow(/room for 12/);
  });
});

describe('jobs', () => {
  it('go round, and the mayor picks what the town wants next', () => {
    const village = villageWith({}, {}, {});
    const { mayor, watcher } = village.jobs!;
    expect(mayor).not.toBe(watcher);
    const other = village.farms.find(({ id }) => id !== mayor)!.id;
    const crop = VILLAGE_CROPS.find(({ id, level }) => level === 1 && id !== village.marketDay!.wanted)!.id;
    const chosen = chooseWanted(village, mayor, crop);
    expect(JSON.stringify(snapshotFor(chosen, other, new Set(), START).own.nextWanted)).toBe('null');
    expect(upToDate(chosen, OPEN).marketDay!.wanted).toBe(crop);
    expect(() => chooseWanted(village, other, crop)).toThrow(/Only the mayor/);
    expect(() => chooseWanted(village, mayor, 'pumpkin')).toThrow(/everybody can grow/);
    expect(() => chooseWanted(village, mayor, village.marketDay!.wanted)).toThrow(/already/);
    expect(upToDate(village, START + 7 * DAY_MS).jobs!.mayor).not.toBe(mayor);
  });

  it('let the watcher see twice as far', () => {
    const village = villageWith({}, {});
    const end = (farm: string) => snapshotFor(village, farm, new Set(), START).weather.at(-1)!.until;
    const { watcher, mayor } = village.jobs!;
    expect(end(watcher)).toBe(forecast('v1', START, 1, 24).at(-1)!.until);
    expect(end(watcher)).toBeGreaterThan(end(mayor));
    expect(villageWith({}).jobs).toBeUndefined();
  });
});

describe('the shared field', () => {
  const planted = () => plantRow(plantRow(plantRow(villageWith({}, {}, {}), 'f0', 'potato', START), 'f0', 'potato', START), 'f1', 'potato', START);

  it('splits the harvest by who helped', () => {
    const village = waterField(planted(), 'f2', START);
    const { readyAt } = village.field!;
    expect(readyAt).toBeLessThan(planted().field!.readyAt);
    expect(() => harvestField(village, 'f2', readyAt - 1)).toThrow(/not ripe/);
    const done = harvestField(village, 'f2', readyAt);
    expect(done.farms.map((farm) => storeOf(farm).potato)).toEqual([9, 4, 2]);
    expect(done.field).toBeUndefined();
    expect(() => harvestField(done, 'f2', readyAt)).toThrow(/Nothing/);
  });

  it('leaves room for the others, and takes one crop at a time', () => {
    const village = planted();
    expect(() => plantRow(village, 'f1', 'carrot', START)).toThrow(/grows potatoes/);
    const mine = Array.from({ length: ROWS_EACH - 1 }).reduce<Village>((state) => plantRow(state, 'f2', 'potato', START), village);
    const full = plantRow(plantRow(mine, 'f2', 'potato', START), 'f1', 'potato', START);
    expect(full.field!.rows).toHaveLength(FIELD_ROWS);
    expect(() => plantRow(full, 'f1', 'potato', START)).toThrow(/All rows/);
    expect(() => plantRow(plantRow(mine, 'f2', 'potato', START), 'f2', 'potato', START)).toThrow(/for the others/);
    expect(() => plantRow(village, 'f1', 'potato', village.field!.readyAt - 1)).toThrow(/too late/);
    expect(() => waterField(waterField(village, 'f1', START), 'f1', START)).toThrow(/already/);
    expect(() => plantRow(villageWith({}), 'f0', 'potato', START)).toThrow(/neighbour/);
    expect(() => plantRow(villageWith({}, {}), 'f0', 'pumpkin', START)).toThrow(/everybody can grow/);
  });
});

describe('the festival', () => {
  const END = seasonEndsAt(725);
  const during = END - FESTIVAL_MS;
  const open = () => {
    const village = upToDate(villageWith({}, {}, {}), during);
    return { ...village, farms: village.farms.map((farm) => ({ ...farm, store: { potato: 30 } })) };
  };

  it('comes in the last days of a season, when news is sent anyway', () => {
    expect(FESTIVAL_MS % MARKET_SLOT_MS).toBe(0);
    expect(upToDate(villageWith({}, {}), during - 1).festival).toBeUndefined();
    expect(seenBy(open(), 0, during).festival).toMatchObject({ isOn: true, startsAt: during, endsAt: END, wants: 24, stage: 0 });
    expect(upToDate(villageWith({}), during).festival).toBeUndefined();
  });

  it('rewards the best farm, and everyone for a full table', () => {
    let village = voteFor(voteFor(voteFor(open(), 'f0', 'f1'), 'f2', 'f0'), 'f2', 'f1');
    expect(seenBy(village, 1, during).festival!.vote).toBeNull();
    village = bringFood(bringFood(village, 'f0', 'potato', 8), 'f1', 'potato', 30);
    expect(storeOf(village.farms[1]).potato).toBe(14);
    expect(seenBy(village, 0, during).festival!.stage).toBe(FESTIVAL_STAGES);
    expect(() => bringFood(village, 'f0', 'potato', 1)).toThrow(/enough food/);
    const over = upToDate(village, END);
    expect(over.farms.map(({ coins }, i) => coins - village.farms[i].coins)).toEqual([FEAST_PRIZE, FEAST_PRIZE + ROSETTE_PRIZE, FEAST_PRIZE]);
    expect(over.lastFestival).toMatchObject({ winners: ['f1'], votes: 2 });
    expect(seenBy(over, 0, END).farms[1].badges).toEqual(['Best Farm']);
    expect(() => voteFor(over, 'f0', 'f1')).toThrow(/no festival/);
    expect(() => voteFor(village, 'f0', 'f0')).toThrow(/neighbour/);
  });
});

describe('the merchant', () => {
  const village = villageWith({}, {}, {});
  const slots = Array.from({ length: 144 }, (_, i) => START + i * MARKET_SLOT_MS);
  const here = slots.filter((now) => merchantAt(village, now));

  it('comes once a day for two hours, without a warning', () => {
    expect(here).toHaveLength(12);
    expect(seenBy(village, 0, here[0] - 1).merchant).toBeNull();
    expect(() => buyGiantSeeds(village, 'f0', here[0] - 1)).toThrow(/moved on/);
  });

  it('serves the first few, and giant seeds give twice as much', () => {
    const now = here[0];
    const bought = buyGiantSeeds(buyGiantSeeds(village, 'f0', now), 'f1', now);
    expect(() => buyGiantSeeds(bought, 'f2', now)).toThrow(/gone/);
    expect(() => buyGiantSeeds(buyGiantSeeds(village, 'f0', now), 'f0', now)).toThrow(/One packet/);
    const { crop } = merchantAt(village, now)!;
    expect(seenBy(bought, 0, now).merchant).toMatchObject({ bought: true, left: 0 });
    const planted = plant(bought, 'f0', 0, crop, now, 1, true);
    expect(planted.farms[0]).toMatchObject({ coins: bought.farms[0].coins, giantSeeds: { [crop]: 2 } });
    expect(planted.farms[0].plots[0]).toMatchObject({ giant: true, crates: 8 });
    expect(() => plant(bought, 'f2', 0, crop, now, 1, true)).toThrow(/no giant/);
  });
});

describe('profiles', () => {
  it('show a title and a hat once they are earned', () => {
    const village = villageWith({}, {});
    const skilled = { ...village, farms: village.farms.map((farm) => ({ ...farm, record: { kept: 5, sold: { potato: 100 } } })) };
    expect(seenBy(skilled, 1).farms[0]).toMatchObject({ title: null, hat: null, badges: ['Potato Champion', 'Never Breaks a Promise'], kept: 5 });
    const dressed = wear(skilled, 'f0', 'word', 'top');
    expect(seenBy(dressed, 1).farms[0]).toMatchObject({ title: 'Never Breaks a Promise', hat: 'top' });
    const broken = { ...dressed, farms: dressed.farms.map((farm) => ({ ...farm, record: { ...farm.record, broken: 1 } })) };
    expect(seenBy(broken, 1).farms[0]).toMatchObject({ title: null, hat: null });
    expect(seenBy(wear(dressed, 'f0', null, 'straw'), 1).farms[0]).toMatchObject({ title: null, hat: 'straw' });
    for (const [title, hat] of [['season', null], [null, 'crown'], ['__proto__', null]]) expect(() => wear(village, 'f0', title, hat)).toThrow(/not earned/);
  });

  it('count what is sold', () => {
    const sold = upToDate(load(villageWith({ potato: 9 }, {}), 0, { potato: 9 }), OPEN);
    expect(seenBy(sold, 0, OPEN).own.badges.find(({ id }) => id === 'master')).toMatchObject({ name: 'Potato Champion', done: 9, needs: 100 });
  });
});

describe('sending somebody away', () => {
  it('leaves no trace in what the others share', () => {
    let village = load(villageWith({}, { potato: 9 }, {}), 1, { potato: 9 });
    village = proposeDeal(spyOn(plantRow(plantRow(village, 'f1', 'potato', START), 'f0', 'potato', START), 'f0', 'f1'), 'f1', 'f2', bring('rice'), avoid('rice'));
    village = voteFor({ ...village, festival: { season: 725, food: { f1: 2 }, votes: {} }, lastFestival: { season: 724, winners: ['f1'], votes: 1 } }, 'f1', 'f0');
    const left = upToDate(removeFarm(village, 'f0', 'f1'), START);
    expect(JSON.stringify([seenBy(left, 0), seenBy(left, 2)])).not.toContain('"f1"');
    expect(Object.keys(left.field!.work)).toEqual(['f0']);
  });
});

describe('old villages', () => {
  it('still open, with every new thing at its start', () => {
    const { jobs: _, ...old } = villageWith({ potato: 5 }, {});
    const seen = seenBy(old as Village, 0);
    expect(seen).toMatchObject({ dealsDone: null, field: { crop: null, yours: ROWS_EACH }, own: { cold: {}, giantSeeds: {}, deals: [], hints: [], haggle: null, title: null, hats: ['straw'] } });
    expect(seen.jobs).not.toBeNull();
  });
});
