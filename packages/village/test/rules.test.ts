import { describe, expect, it } from 'vitest';
import { addFarm, buyLand, estateOf, harvest, levelOf, MAX_FARMS, MAX_LEVEL, newVillage, plant, snapshotFor, stored, type Village, VILLAGE_CROPS, type VillageFarm, weatherAt, xpFor } from '../src';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
/** The start of two hours of ordinary weather, so growth times are the plain ones. */
const NOW = Array.from({ length: 1000 }, (_, i) => i * HOUR).find((t) => [t, t + HOUR].every((h) => weatherAt('v1', h) === 'cloudy'))!;
const start = () => addFarm(newVillage('v1', 'ABCDE', NOW), 'f1', '  Udith ');
const farmOf = (village: Village) => village.farms[0];
const having = (village: Village, some: Partial<VillageFarm>): Village => ({ ...village, farms: [{ ...farmOf(village), ...some }] });
const withCoins = (village: Village, coins: number) => having(village, { coins });
const EXPERT = { xp: xpFor(10), coins: 10_000 };
const growOnce = (village: Village, crop: string, plot = 0) => harvest(plant(village, 'f1', plot, crop, NOW), 'f1', [plot], NOW + 1e9);

describe('village farms', () => {
  it('starts with coins and bare plots', () => {
    expect(farmOf(start())).toEqual({ id: 'f1', name: 'Udith', coins: 100, plots: [null, null, null], xp: 0 });
  });

  it('takes at most 8 farms', () => {
    let village = newVillage('v1', 'ABCDE', NOW);
    for (let i = 0; i < MAX_FARMS; i++) village = addFarm(village, `f${i}`, `Farmer ${i}`);
    expect(() => addFarm(village, 'late', 'Late')).toThrow(/no free farms/);
  });

  it('grows a crop in real time, a quarter faster in its season, and stores it once ripe', () => {
    const planted = plant(start(), 'f1', 1, 'beans', NOW);
    expect(farmOf(planted).coins).toBe(92);
    expect(farmOf(planted).plots[1]).toEqual({ crop: 'beans', plantedAt: NOW, readyAt: NOW + 4 * MINUTE, crates: 4 });
    expect(() => harvest(planted, 'f1', [1], NOW + 4 * MINUTE - 1)).toThrow(/not ripe/);
    const gathered = harvest(planted, 'f1', [1], NOW + 4 * MINUTE);
    expect(farmOf(gathered)).toMatchObject({ coins: 92, store: { beans: 4 }, xp: 20, soil: [null, 'beans', null] });
    expect(farmOf(gathered).plots[1]).toBeNull();
    expect(() => harvest(gathered, 'f1', [1], NOW + 6 * MINUTE)).toThrow(/Nothing is planted/);
  });

  it('counts a plot once when it is listed twice, and takes nothing if any plot is unripe', () => {
    let village = plant(start(), 'f1', 0, 'beans', NOW);
    village = plant(village, 'f1', 1, 'potato', NOW);
    const later = NOW + 10 * MINUTE;
    expect(farmOf(harvest(village, 'f1', [0, 0], later)).store).toEqual({ beans: 4 });
    expect(() => harvest(village, 'f1', [0, 1], later)).toThrow(/Potato is not ripe/);
  });

  it('harvests what fits in the store, and says so when nothing does', () => {
    let village = having(start(), { store: { carrot: 35 } });
    for (const plot of [0, 1]) village = plant(village, 'f1', plot, 'beans', NOW);
    const full = harvest(village, 'f1', [0, 1], NOW + HOUR);
    expect(stored(farmOf(full))).toBe(39);
    expect(farmOf(full).plots.map((planting) => planting?.crop ?? null)).toEqual([null, 'beans', null]);
    expect(() => harvest(full, 'f1', [1], NOW + HOUR)).toThrow(/store is full/);
    expect(stored(farmOf(harvest(having(full, { estate: { ...estateOf(farmOf(full)), barn: 1 } }), 'f1', [1], NOW + HOUR)))).toBe(43);
  });

  it('lets some plants bear more than once', () => {
    let village = plant(having(start(), EXPERT), 'f1', 0, 'tomato', NOW);
    for (const picked of [1, 2]) {
      const { readyAt } = farmOf(village).plots[0]!;
      village = harvest(village, 'f1', [0], readyAt);
      expect(farmOf(village).plots[0]).toMatchObject({ crop: 'tomato', plantedAt: readyAt, picked });
      expect(farmOf(village).plots[0]!.readyAt).toBeGreaterThan(readyAt);
    }
    village = harvest(village, 'f1', [0], NOW + 1e9);
    expect(farmOf(village)).toMatchObject({ plots: [null, null, null], store: { tomato: 12 } });
  });

  it('rewards changing crops and lets beans feed the soil', () => {
    const cratesAfter = (before: string, crop: string) => farmOf(plant(growOnce(start(), before), 'f1', 0, crop, NOW)).plots[0]!.crates;
    expect(cratesAfter('carrot', 'carrot')).toBe(3);
    expect(cratesAfter('carrot', 'potato')).toBe(4);
    expect(cratesAfter('beans', 'carrot')).toBe(5);
    expect(cratesAfter('beans', 'beans')).toBe(4);
  });

  it('opens crops level by level', () => {
    expect(() => plant(start(), 'f1', 0, 'rice', NOW)).toThrow(/needs level 2/);
    expect(plant(having(start(), { xp: xpFor(2) }), 'f1', 0, 'rice', NOW)).toBeTruthy();
    expect([0, xpFor(2) - 1, xpFor(2), xpFor(10), 1e9].map(levelOf)).toEqual([1, 1, 2, 10, MAX_LEVEL]);
  });

  it('still understands farms saved before there were stores, soil and levels', () => {
    const old = having(start(), { xp: undefined, plots: [{ crop: 'pumpkin', plantedAt: NOW, readyAt: NOW }, null] });
    const gathered = farmOf(harvest(old, 'f1', [0], NOW));
    expect(gathered).toMatchObject({ store: { pumpkin: 4 }, xp: 160, plots: [null, null] });
    expect(snapshotFor(old, 'f1', new Set(), NOW).own).toMatchObject({ xp: 0, store: {}, soil: [null, null] });
  });

  it('lets farms from before there were levels grow what their land shows they can', () => {
    const old = having(start(), { xp: undefined, coins: 500, plots: Array(12).fill(null) });
    expect(farmOf(plant(old, 'f1', 0, 'pumpkin', NOW)).coins).toBe(464);
  });

  it('never leaves a farmer without a seed', () => {
    const broke = withCoins(start(), 3);
    expect(farmOf(plant(broke, 'f1', 0, 'beans', NOW)).coins).toBe(0);
    expect(snapshotFor(broke, 'f1', new Set(), NOW).crops[0].seedCost).toBe(3);
    expect(() => plant(broke, 'f1', 0, 'carrot', NOW)).toThrow(/Not enough coins/);
  });

  it('keeps the crops, coins and store of a farm from its neighbours', () => {
    const village = addFarm(plant(having(start(), { coins: 777, store: { rice: 9 } }), 'f1', 0, 'beans', NOW), 'f2', 'Kamala');
    const [mine] = snapshotFor(village, 'f1', new Set(), NOW).farms;
    expect(mine.plots[0]).toMatchObject({ crop: 'beans' });
    const seen = snapshotFor(village, 'f2', new Set(), NOW);
    expect(seen.farms[0].plots).toEqual([{ crop: 'covered', plantedAt: 0, readyAt: 0 }, null, null]);
    expect(Object.keys(seen.farms[0]).sort()).toEqual(['badges', 'broken', 'coming', 'crowns', 'estate', 'hat', 'id', 'kept', 'landPrice', 'level', 'name', 'online', 'plots', 'seasonEarned', 'title', 'trophies', 'watered', 'weekEarned']);
    expect(seen.own.coins).toBe(100);
  });

  it('refuses bad plantings', () => {
    const village = plant(start(), 'f1', 0, 'beans', NOW);
    expect(() => plant(village, 'f1', 0, 'potato', NOW)).toThrow(/already growing/);
    for (const plot of [3, -1, 0.5, '0', null, undefined]) expect(() => plant(village, 'f1', plot, 'beans', NOW)).toThrow(/do not own/);
    expect(() => plant(village, 'f1', 1, 'gold', NOW)).toThrow(/Unknown crop/);
    expect(() => plant(withCoins(village, 9), 'f1', 1, 'carrot', NOW)).toThrow(/Not enough coins/);
    expect(() => plant(village, 'stranger', 1, 'beans', NOW)).toThrow(/Farm not found/);
  });

  it('sells land up to 12 plots, always leaving a seed', () => {
    expect(farmOf(buyLand(start(), 'f1'))).toMatchObject({ coins: 30, plots: [null, null, null, null] });
    expect(() => buyLand(withCoins(start(), 77), 'f1')).toThrow(/need 78 coins/);
    let village = withCoins(start(), 10_000);
    for (let i = 0; i < 9; i++) village = buyLand(village, 'f1');
    expect(() => buyLand(village, 'f1')).toThrow(/at most 12/);
    expect(snapshotFor(village, 'f1', new Set(), NOW).farms[0].landPrice).toBeNull();
  });

  it('makes every crop worth planting: quick ones per hour, slow ones per visit', () => {
    const profits = VILLAGE_CROPS.map((crop) => crop.price * 4 * crop.pickings - crop.seedCost);
    const perHarvest = VILLAGE_CROPS.map((crop, i) => profits[i] / crop.pickings);
    const minutes = VILLAGE_CROPS.map((crop) => crop.growMinutes + (crop.pickings - 1) * crop.regrowMinutes);
    const perHour = profits.map((profit, i) => (profit / minutes[i]) * 60);
    expect(Math.min(...perHarvest)).toBeGreaterThan(10);
    expect(perHarvest[perHarvest.length - 1]).toBe(Math.max(...perHarvest));
    expect(perHour[0]).toBe(Math.max(...perHour));
    expect(Math.min(...perHour)).toBeGreaterThan(12);
    expect(VILLAGE_CROPS.map((crop) => crop.level)).toEqual([...VILLAGE_CROPS.map((crop) => crop.level)].sort((a, b) => a - b));
  });

  it('never changes the village it was given', () => {
    const village = start();
    const before = JSON.parse(JSON.stringify(village));
    plant(village, 'f1', 0, 'beans', NOW);
    buyLand(village, 'f1');
    expect(village).toEqual(before);
  });
});
