import { RoomError } from '@party/engine';
import { CRATES, isVillageCrop, villageCrop, type VillageCropId } from './crops';
import { newEstate } from './estate';
import { marketDayAt } from './marketDay';
import { count } from './profile';
import { farmIn, knownToAll, seedCost, storeOf, updateFarm, type Village, xpOf } from './rules';
import { growMsOf } from './season';
import { ripeAt } from './weather';

export const FIELD_ROWS = 8;
export const ROWS_EACH = 4;
/** A big field needs longer than a plot. */
const SLOWER = 1.5;
const ROW_WORK = 2;
const WATER_WORK = 1;
const TIME_SAVED = 0.1;
/** More crates for each row when it was not the work of one farmer alone. */
const TOGETHER_CRATES = 1;

/** One crop that the whole village grows together. */
export interface Field {
  crop: VillageCropId;
  /** Who planted each row. */
  rows: string[];
  plantedAt: number;
  readyAt: number;
  /** By farm. The harvest is split by it. */
  work: Record<string, number>;
  watered?: { day: number; farms: string[] };
}

/** Rows can be added while the crop is young. */
export const sowingEndsAt = ({ plantedAt, readyAt }: Field): number => plantedAt + (readyAt - plantedAt) / 2;

/** Plants the next row. Who plants the first one chooses the crop. */
export function plantRow(village: Village, farmId: string, crop: unknown, now: number, speed = 1): Village {
  if (village.farms.length < 2) throw new RoomError('bad_state', 'The field needs a neighbour');
  const field = village.field ?? newField(village, crop, now, speed);
  if (field.crop !== crop) throw new RoomError('bad_move', `The field grows ${villageCrop(field.crop).many} now`);
  if (field.rows.length >= FIELD_ROWS) throw new RoomError('bad_move', 'All rows are planted');
  if (now > sowingEndsAt(field)) throw new RoomError('bad_move', 'It is too late to plant more. You can still water.');
  if (field.rows.filter((id) => id === farmId).length >= ROWS_EACH) throw new RoomError('bad_move', 'Leave some rows for the others');
  const seed = villageCrop(field.crop);
  const paid = updateFarm(village, farmId, (farm) => {
    const cost = seedCost(farm, seed);
    if (farm.coins < cost) throw new RoomError('bad_move', `Not enough coins for ${seed.name}`);
    return { ...farm, coins: farm.coins - cost };
  });
  return { ...paid, field: { ...worked(field, farmId, ROW_WORK), rows: [...field.rows, farmId] } };
}

/** Everyone can do it once between two markets, also who planted nothing. */
export function waterField(village: Village, farmId: string, now: number, speed = 1): Village {
  farmIn(village, farmId);
  const { field } = village;
  if (!field || field.readyAt <= now) throw new RoomError('bad_move', 'The field needs no water now');
  const day = marketDayAt(now, speed);
  const farms = wateredFieldOn(field, day);
  if (farms.includes(farmId)) throw new RoomError('bad_state', 'You watered the field already. Come back after the market.');
  return { ...village, field: { ...worked(field, farmId, WATER_WORK), readyAt: Math.round(field.readyAt - (field.readyAt - now) * TIME_SAVED), watered: { day, farms: [...farms, farmId] } } };
}

export const wateredFieldOn = ({ watered }: Field, day: number): string[] => (watered?.day === day ? watered.farms : []);

/** Brings everything in and splits it. The crates always fit, even into a full store. */
export function harvestField(village: Village, farmId: string, now: number): Village {
  farmIn(village, farmId);
  const { field } = village;
  if (!field) throw new RoomError('bad_move', 'Nothing is planted there');
  if (field.readyAt > now) throw new RoomError('bad_move', `${villageCrop(field.crop).name} is not ripe yet`);
  const shares = sharesOf(field);
  const farms = village.farms.map((farm) => {
    const crates = shares[farm.id];
    if (!crates) return farm;
    const store = storeOf(farm);
    return count({ ...farm, store: { ...store, [field.crop]: (store[field.crop] ?? 0) + crates }, xp: xpOf(farm) + villageCrop(field.crop).price * crates }, 'fields');
  });
  return { ...village, farms, field: undefined };
}

/** Crates by farm. What does not divide evenly goes to who is closest to one more. */
export function sharesOf({ rows, work }: Field): Record<string, number> {
  const helpers = Object.entries(work);
  const total = rows.length * (CRATES + (helpers.length > 1 ? TOGETHER_CRATES : 0));
  const all = helpers.reduce((sum, [, done]) => sum + done, 0);
  const exact = helpers.map(([id, done]) => ({ id, share: (total * done) / all }));
  const left = total - exact.reduce((sum, { share }) => sum + Math.floor(share), 0);
  const lucky = new Set([...exact].sort((a, b) => (b.share % 1) - (a.share % 1)).slice(0, left).map(({ id }) => id));
  return Object.fromEntries(exact.map(({ id, share }) => [id, Math.floor(share) + (lucky.has(id) ? 1 : 0)]));
}

/** Forgets a farm that has left. Its rows stay, and the others share them. */
export function withoutHelper(field: Field, farmId: string): Field | undefined {
  const { [farmId]: _, ...work } = field.work;
  return Object.keys(work).length === 0 ? undefined : { ...field, work };
}

function newField(village: Village, crop: unknown, now: number, speed: number): Field {
  if (!isVillageCrop(crop) || !knownToAll(village).some(({ id }) => id === crop)) throw new RoomError('bad_request', 'Choose a crop that everybody can grow');
  const growMs = growMsOf(newEstate(), crop, villageCrop(crop).growMinutes, now, speed) * SLOWER;
  return { crop, rows: [], plantedAt: now, readyAt: ripeAt(village.id, crop, growMs, now, speed), work: {} };
}

const worked = (field: Field, farmId: string, work: number): Field => ({ ...field, work: { ...field.work, [farmId]: (field.work[farmId] ?? 0) + work } });
