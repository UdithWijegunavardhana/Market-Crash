import { describe, expect, it } from 'vitest';
import {
  addFarm, ANIMALS, buyAnimal, collect, cratePrices, estateOf, MINUTE_MS, newVillage, plant, sellAnimal, snapshotFor, upgrade, UPGRADES,
  type UpgradeId, type Village, WEATHER_SPELL_MS, weatherAt,
} from '../src';

const NOW = Array.from({ length: 1000 }, (_, i) => i * WEATHER_SPELL_MS).find((t) => weatherAt('v1', t) === 'cloudy')!;
const farmOf = (village: Village) => village.farms[0];
const rich = (coins = 100_000): Village => {
  const village = addFarm(newVillage('v1', 'ABCDE', NOW), 'f1', 'Udith');
  return { ...village, farms: [{ ...farmOf(village), coins }] };
};
const upgraded = (id: UpgradeId, times: number, village = rich()) => Array.from({ length: times }).reduce<Village>((v) => upgrade(v, 'f1', id), village);

describe('wealth', () => {
  it('starts in a cottage with nothing else, also for farms saved before there was wealth', () => {
    expect(estateOf(farmOf(rich()))).toEqual({ house: 1, tools: 0, barn: 0, animals: [] });
    expect(snapshotFor(rich(), 'f1', new Set(), NOW).farms[0].estate.house).toBe(1);
  });

  it('sells upgrades one level at a time until the last', () => {
    for (const id of Object.keys(UPGRADES) as UpgradeId[]) {
      const { levels } = UPGRADES[id];
      const start = estateOf(farmOf(rich()))[id];
      const full = upgraded(id, levels.length - start);
      expect(estateOf(farmOf(full))[id]).toBe(levels.length);
      expect(farmOf(full).coins).toBe(100_000 - levels.slice(start).reduce((sum, level) => sum + level.price, 0));
      expect(() => upgrade(full, 'f1', id)).toThrow(/cannot get any better/);
    }
  });

  it('always leaves enough for a seed', () => {
    expect(() => upgrade(rich(157), 'f1', 'tools')).toThrow(/need 158 coins: 150 for the wheelbarrow and 8 for seed/);
    expect(farmOf(upgrade(rich(158), 'f1', 'tools')).coins).toBe(8);
  });

  it('refuses things the shop does not have', () => {
    for (const what of ['gold', 'toString', '__proto__', 3, null, undefined]) {
      expect(() => upgrade(rich(), 'f1', what)).toThrow(/does not sell/);
      expect(() => buyAnimal(upgraded('barn', 1), 'f1', what, NOW)).toThrow(/does not sell/);
      expect(() => sellAnimal(rich(), 'f1', what)).toThrow(/does not sell/);
    }
  });

  it('gives better prices with a better house, as shown', () => {
    const village = upgraded('house', 2);
    const pumpkin = (of: Village) => snapshotFor(of, 'f1', new Set(), NOW).crops.find((crop) => crop.id === 'pumpkin')!;
    expect([pumpkin(rich()).usualPrice, pumpkin(village).usualPrice]).toEqual([40, 44]);
    expect(pumpkin(village).price).toBe(cratePrices(village, estateOf(farmOf(village)), 'pumpkin', 1, NOW)[0]);
    expect(pumpkin(village).price).toBeGreaterThan(pumpkin(rich()).price);
  });

  it('grows crops faster with better tools', () => {
    const planted = plant(upgraded('tools', 2), 'f1', 0, 'carrot', NOW);
    expect(farmOf(planted).plots[0]!.readyAt - NOW).toBe((15 * MINUTE_MS) / 1.2);
    expect(farmOf(planted).plots[0]!.readyAt - NOW).toBeLessThan(15 * MINUTE_MS);
  });

  it('keeps animals only in a barn with room', () => {
    expect(() => buyAnimal(rich(), 'f1', 'hen', NOW)).toThrow(/need a barn/);
    let village = upgraded('barn', 1);
    village = buyAnimal(buyAnimal(village, 'f1', 'hen', NOW), 'f1', 'cow', NOW);
    expect(() => buyAnimal(village, 'f1', 'hen', NOW)).toThrow(/full/);
    expect(estateOf(farmOf(buyAnimal(upgrade(village, 'f1', 'barn'), 'f1', 'sheep', NOW))).animals).toHaveLength(3);
  });

  it('pays for each product once, then starts over', () => {
    const village = buyAnimal(buyAnimal(upgraded('barn', 1), 'f1', 'hen', NOW), 'f1', 'cow', NOW);
    const eggs = NOW + ANIMALS.hen.minutes * MINUTE_MS;
    expect(() => collect(village, 'f1', eggs - 1)).toThrow(/nothing ready/);
    const paid = collect(village, 'f1', eggs + 5);
    expect(farmOf(paid).coins - farmOf(village).coins).toBe(12);
    expect(estateOf(farmOf(paid)).animals.map((animal) => animal.since)).toEqual([eggs + 5, NOW]);
    expect(() => collect(paid, 'f1', eggs + 6)).toThrow(/nothing ready/);
  });

  it('buys back an animal for half, the one with the least done', () => {
    const village = buyAnimal(buyAnimal(upgraded('barn', 1), 'f1', 'hen', NOW), 'f1', 'hen', NOW + 50);
    const sold = sellAnimal(village, 'f1', 'hen');
    expect(farmOf(sold).coins - farmOf(village).coins).toBe(40);
    expect(estateOf(farmOf(sold)).animals.map((animal) => animal.since)).toEqual([NOW]);
    expect(() => sellAnimal(sold, 'f1', 'cow')).toThrow(/no cow/);
  });
});
