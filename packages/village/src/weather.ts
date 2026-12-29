import type { CropId } from '@party/farming';

export type WeatherKind = 'sunny' | 'cloudy' | 'rain' | 'storm' | 'heat';

/** One stretch of the same weather, in ms since epoch. */
export interface WeatherSpell {
  kind: WeatherKind;
  from: number;
  until: number;
}

export const WEATHER_SPELL_MS = 60 * 60_000;
export const FORECAST_SPELLS = 12;

/** How often each kind comes up, out of 100. */
const CHANCES: [WeatherKind, number][] = [
  ['sunny', 34],
  ['cloudy', 24],
  ['rain', 22],
  ['heat', 12],
  ['storm', 8],
];

/** How fast crops grow in each weather, where 1 is the time in GROW_MINUTES. */
const USUAL_GROWTH: Record<WeatherKind, number> = { sunny: 1, cloudy: 1, rain: 1.25, storm: 1.25, heat: 0.75 };

const SPECIAL_GROWTH: Partial<Record<CropId, Partial<Record<WeatherKind, number>>>> = {
  carrot: { rain: 1.5, storm: 1 },
  rice: { rain: 2, storm: 2, heat: 0.5 },
  tomato: { sunny: 1.25, rain: 1, storm: 0.75, heat: 1 },
  chili: { rain: 0.75, storm: 0.75, heat: 2 },
};

export function growthOf(crop: CropId): Record<WeatherKind, number> {
  return { ...USUAL_GROWTH, ...SPECIAL_GROWTH[crop] };
}

/**
 * Weather is a fixed function of the village and the time, so it carries on while the server is off and
 * nothing has to be saved.
 */
export function weatherAt(villageId: string, now: number, speed = 1): WeatherKind {
  return kindOf(villageId, spellIndex(now, speed));
}

/** The weather now and next, with equal neighbouring spells joined into one. */
export function forecast(villageId: string, now: number, speed = 1): WeatherSpell[] {
  const first = spellIndex(now, speed);
  const spells: WeatherSpell[] = [];
  for (let index = first; index < first + FORECAST_SPELLS; index++) {
    const kind = kindOf(villageId, index);
    const until = spellStart(index + 1, speed);
    const last = spells[spells.length - 1];
    if (last?.kind === kind) last.until = until;
    else spells.push({ kind, from: spellStart(index, speed), until });
  }
  return spells;
}

/** When a crop planted now will be ripe, given all the weather until then. */
export function ripeAt(villageId: string, crop: CropId, growMs: number, now: number, speed = 1): number {
  const growth = growthOf(crop);
  let left = growMs / speed;
  let time = now;
  for (let index = spellIndex(now, speed); ; index++) {
    const rate = growth[kindOf(villageId, index)];
    const end = spellStart(index + 1, speed);
    const grown = (end - time) * rate;
    if (grown >= left) return Math.round(time + left / rate);
    left -= grown;
    time = end;
  }
}

function spellIndex(now: number, speed: number): number {
  return Math.floor((now * speed) / WEATHER_SPELL_MS);
}

function spellStart(index: number, speed: number): number {
  return Math.ceil((index * WEATHER_SPELL_MS) / speed);
}

/** @returns ms until the weather may next change. */
export function msToNextSpell(now: number, speed = 1): number {
  return spellStart(spellIndex(now, speed) + 1, speed) - now;
}

function kindOf(villageId: string, index: number): WeatherKind {
  let roll = hash(`${villageId}:${index}`) % 100;
  for (const [kind, chance] of CHANCES) {
    if (roll < chance) return kind;
    roll -= chance;
  }
  return 'sunny';
}

/** FNV-1a with a final mix, so consecutive spells are unrelated. */
function hash(text: string): number {
  let h = 0x811c9dc5;
  for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 0x01000193);
  h = Math.imul(h ^ (h >>> 16), 0x85ebca6b);
  h = Math.imul(h ^ (h >>> 13), 0xc2b2ae35);
  return (h ^ (h >>> 16)) >>> 0;
}
