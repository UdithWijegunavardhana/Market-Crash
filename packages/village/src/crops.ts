import type { CropId } from '@party/farming';

/** The village grows everything of the quick match and more. */
export type VillageCropId = CropId | 'potato' | 'cabbage' | 'corn' | 'strawberry' | 'eggplant' | 'watermelon';

export interface VillageCropDef {
  id: VillageCropId;
  name: string;
  /** Farmer level that may plant it. */
  level: number;
  seedCost: number;
  /** For one crate on an ordinary day. */
  price: number;
  /** From seed to the first harvest in ordinary weather. */
  growMinutes: number;
  /** How often one planting can be harvested. */
  pickings: number;
  /** From one harvest to the next, when there are more. */
  regrowMinutes: number;
}

const once = { pickings: 1, regrowMinutes: 0 };

/** By level. Quick crops earn more per hour, slow ones more per visit. */
export const VILLAGE_CROPS: readonly VillageCropDef[] = [
  { id: 'beans', name: 'Beans', level: 1, seedCost: 8, price: 5, growMinutes: 5, ...once },
  { id: 'carrot', name: 'Carrot', level: 1, seedCost: 10, price: 6, growMinutes: 15, ...once },
  { id: 'potato', name: 'Potato', level: 1, seedCost: 12, price: 8, growMinutes: 30, ...once },
  { id: 'rice', name: 'Rice', level: 2, seedCost: 15, price: 9, growMinutes: 60, ...once },
  { id: 'cabbage', name: 'Cabbage', level: 3, seedCost: 18, price: 12, growMinutes: 90, ...once },
  { id: 'tomato', name: 'Tomato', level: 4, seedCost: 40, price: 10, growMinutes: 120, pickings: 3, regrowMinutes: 60 },
  { id: 'corn', name: 'Corn', level: 5, seedCost: 22, price: 17, growMinutes: 180, ...once },
  { id: 'strawberry', name: 'Strawberry', level: 6, seedCost: 44, price: 11, growMinutes: 150, pickings: 4, regrowMinutes: 60 },
  { id: 'chili', name: 'Chili', level: 7, seedCost: 48, price: 15, growMinutes: 240, pickings: 3, regrowMinutes: 120 },
  { id: 'eggplant', name: 'Eggplant', level: 8, seedCost: 54, price: 18, growMinutes: 300, pickings: 3, regrowMinutes: 150 },
  { id: 'watermelon', name: 'Watermelon', level: 9, seedCost: 34, price: 31, growMinutes: 360, ...once },
  { id: 'pumpkin', name: 'Pumpkin', level: 10, seedCost: 36, price: 40, growMinutes: 480, ...once },
];

export const CHEAPEST_SEED = Math.min(...VILLAGE_CROPS.map((crop) => crop.seedCost));

/** What a plot of fresh soil gives per harvest. */
export const CRATES = 4;

/** The plant that puts back what the others take out of the soil. */
const SOIL_FEEDER: VillageCropId = 'beans';

export const villageCrop = (id: VillageCropId): VillageCropDef => VILLAGE_CROPS.find((crop) => crop.id === id)!;

export const isVillageCrop = (id: unknown): id is VillageCropId => VILLAGE_CROPS.some((crop) => crop.id === id);

/**
 * Crates per harvest, given what grew in the plot before. The same crop again finds tired soil, and any other crop
 * does better after beans.
 */
export function cratesOf(crop: VillageCropId, before: VillageCropId | null | undefined): number {
  if (crop === SOIL_FEEDER) return CRATES;
  if (before === crop) return CRATES - 1;
  return before === SOIL_FEEDER ? CRATES + 1 : CRATES;
}
