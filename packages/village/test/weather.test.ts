import { CROP_IDS } from '@party/farming';
import { describe, expect, it } from 'vitest';
import { forecast, growthOf, msToNextSpell, ripeAt, WEATHER_SPELL_MS, weatherAt, type WeatherKind } from '../src';

const HOUR = WEATHER_SPELL_MS;
const START = 500_000 * HOUR;
const hours = Array.from({ length: 5000 }, (_, i) => START + i * HOUR);
const hourOf = (...kinds: WeatherKind[]) => hours.find((t) => kinds.every((kind, i) => weatherAt('v1', t + i * HOUR) === kind))!;

describe('village weather', () => {
  it('is the same for everyone in a village and different between villages', () => {
    const week = (id: string) => hours.slice(0, 168).map((t) => weatherAt(id, t)).join();
    expect(week('v1')).toBe(week('v1'));
    expect(week('v1')).not.toBe(week('v2'));
  });

  it('comes up about as often as planned', () => {
    const share = (kind: WeatherKind) => hours.filter((t) => weatherAt('v1', t) === kind).length / hours.length;
    expect(share('sunny')).toBeCloseTo(0.34, 1);
    expect(share('cloudy')).toBeCloseTo(0.24, 1);
    expect(share('rain')).toBeCloseTo(0.22, 1);
    expect(share('heat')).toBeCloseTo(0.12, 1);
    expect(share('storm')).toBeCloseTo(0.08, 1);
  });

  it('forecasts joined spells without gaps that match what then happens', () => {
    const now = START + 20 * 60_000;
    const spells = forecast('v1', now);
    expect(spells[0].from).toBe(START);
    expect(spells[spells.length - 1].until).toBe(START + 12 * HOUR);
    spells.forEach((spell, i) => {
      expect(weatherAt('v1', spell.from)).toBe(spell.kind);
      expect(weatherAt('v1', spell.until - 1)).toBe(spell.kind);
      if (i > 0) expect(spells[i - 1]).toMatchObject({ until: spell.from });
      if (i > 0) expect(spells[i - 1].kind).not.toBe(spell.kind);
    });
    expect(msToNextSpell(now)).toBe(40 * 60_000);
  });

  it('speeds growth up or slows it down', () => {
    expect(ripeAt('v1', 'rice', HOUR, hourOf('rain')) - hourOf('rain')).toBe(HOUR / 2);
    expect(ripeAt('v1', 'chili', HOUR / 2, hourOf('heat')) - hourOf('heat')).toBe(HOUR / 4);
    expect(ripeAt('v1', 'beans', HOUR / 2, hourOf('cloudy')) - hourOf('cloudy')).toBe(HOUR / 2);
  });

  it('adds up growth across changing weather', () => {
    const start = hourOf('heat', 'rain');
    expect(ripeAt('v1', 'rice', HOUR, start) - start).toBe(HOUR + HOUR / 4);
  });

  it('runs faster together with the crops when testing', () => {
    const start = hourOf('heat', 'rain');
    expect(weatherAt('v1', start / 100, 100)).toBe('heat');
    expect(ripeAt('v1', 'rice', HOUR, start / 100, 100) - start / 100).toBe((HOUR * 1.25) / 100);
  });

  it('gives every crop weather it can always grow in', () => {
    for (const crop of CROP_IDS) expect(Math.min(...Object.values(growthOf(crop)))).toBeGreaterThan(0);
  });
});
