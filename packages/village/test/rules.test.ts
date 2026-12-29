import { CROP_IDS, cropById } from '@party/farming';
import { describe, expect, it } from 'vitest';
import { addFarm, buyLand, GROW_MINUTES, harvest, MAX_FARMS, newVillage, plant, snapshotFor, type Village, weatherAt } from '../src';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
/** The start of two hours of ordinary weather, so growth times are the plain ones. */
const NOW = Array.from({ length: 1000 }, (_, i) => i * HOUR).find((t) => [t, t + HOUR].every((h) => weatherAt('v1', h) === 'cloudy'))!;
const start = () => addFarm(newVillage('v1', 'ABCDE', NOW), 'f1', '  Udith ');
const farmOf = (village: Village) => village.farms[0];
const withCoins = (village: Village, coins: number): Village => ({ ...village, farms: [{ ...farmOf(village), coins }] });

describe('village farms', () => {
  it('starts with coins and bare plots', () => {
    expect(farmOf(start())).toEqual({ id: 'f1', name: 'Udith', coins: 100, plots: [null, null, null] });
  });

  it('takes at most 8 farms', () => {
    let village = newVillage('v1', 'ABCDE', NOW);
    for (let i = 0; i < MAX_FARMS; i++) village = addFarm(village, `f${i}`, `Farmer ${i}`);
    expect(() => addFarm(village, 'late', 'Late')).toThrow(/no free farms/);
  });

  it('grows a crop in real time and sells it once ripe', () => {
    const planted = plant(start(), 'f1', 1, 'beans', NOW);
    expect(farmOf(planted).coins).toBe(92);
    expect(farmOf(planted).plots[1]).toEqual({ crop: 'beans', plantedAt: NOW, readyAt: NOW + 5 * MINUTE });
    expect(() => harvest(planted, 'f1', [1], NOW + 5 * MINUTE - 1)).toThrow(/not ripe/);
    const sold = harvest(planted, 'f1', [1], NOW + 5 * MINUTE);
    expect(farmOf(sold).coins).toBe(110);
    expect(farmOf(sold).plots[1]).toBeNull();
    expect(() => harvest(sold, 'f1', [1], NOW + 6 * MINUTE)).toThrow(/Nothing is planted/);
  });

  it('pays once when a plot is listed twice, and sells nothing if any plot is unripe', () => {
    let village = plant(start(), 'f1', 0, 'beans', NOW);
    village = plant(village, 'f1', 1, 'rice', NOW);
    const later = NOW + 10 * MINUTE;
    expect(farmOf(harvest(village, 'f1', [0, 0], later)).coins).toBe(100 - 8 - 15 + 18);
    expect(() => harvest(village, 'f1', [0, 1], later)).toThrow(/Rice is not ripe/);
  });

  it('refuses bad plantings', () => {
    const village = plant(start(), 'f1', 0, 'beans', NOW);
    expect(() => plant(village, 'f1', 0, 'rice', NOW)).toThrow(/already growing/);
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

  it('makes every crop profitable, and slower crops worth more per harvest', () => {
    const profits = CROP_IDS.map((id) => cropById(id).basePrice - cropById(id).seedCost);
    expect(profits.every((profit) => profit > 0)).toBe(true);
    expect([...profits].sort((a, b) => a - b)).toEqual(profits);
    const minutes = CROP_IDS.map((id) => GROW_MINUTES[id]);
    expect([...minutes].sort((a, b) => a - b)).toEqual(minutes);
  });

  it('never changes the village it was given', () => {
    const village = start();
    const before = JSON.parse(JSON.stringify(village));
    plant(village, 'f1', 0, 'beans', NOW);
    buyLand(village, 'f1');
    expect(village).toEqual(before);
  });
});
