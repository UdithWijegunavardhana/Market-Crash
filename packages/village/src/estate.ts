export type UpgradeId = 'house' | 'barn' | 'tools';
export type AnimalKind = 'hen' | 'sheep' | 'cow';

export interface Animal {
  kind: AnimalKind;
  /** When it last started on its product, and when that can be collected. */
  since: number;
  readyAt: number;
}

/** Everything a farmer has built or bought besides land. Levels count from 0, which is nothing built. */
export interface Estate extends Record<UpgradeId, number> {
  animals: Animal[];
}

export interface UpgradeDef {
  name: string;
  /** In the order they are bought. */
  levels: { name: string; price: number; perk: string }[];
}

export interface AnimalDef {
  name: string;
  price: number;
  product: string;
  productPrice: number;
  /** Time to make one product. */
  minutes: number;
}

const HOUSE_BONUS_PERCENT = 5;
const TOOLS_BONUS_PERCENT = 10;
const BARN_ROOM = 2;
const STORE_ROOM = 40;
const REFUND_SHARE = 0.5;

const housePerk = (level: number) => `Crops sell for ${(level - 1) * HOUSE_BONUS_PERCENT}% more`;
const toolsPerk = (level: number) => `Crops grow ${level * TOOLS_BONUS_PERCENT}% faster`;
const barnPerk = (level: number) => `Room for ${level * BARN_ROOM} animals and ${(level + 1) * STORE_ROOM} crates`;

export const UPGRADES: Record<UpgradeId, UpgradeDef> = {
  house: {
    name: 'House',
    levels: [
      { name: 'Cottage', price: 0, perk: 'Home' },
      { name: 'Family house', price: 300, perk: housePerk(2) },
      { name: 'Inn', price: 1000, perk: housePerk(3) },
      { name: 'Castle', price: 4000, perk: housePerk(4) },
    ],
  },
  tools: {
    name: 'Tools',
    levels: [
      { name: 'Wheelbarrow', price: 150, perk: toolsPerk(1) },
      { name: 'Well', price: 500, perk: toolsPerk(2) },
      { name: 'Windmill', price: 1500, perk: toolsPerk(3) },
    ],
  },
  barn: {
    name: 'Barn',
    levels: [
      { name: 'Shed', price: 250, perk: barnPerk(1) },
      { name: 'Barn', price: 800, perk: barnPerk(2) },
      { name: 'Great barn', price: 2000, perk: barnPerk(3) },
    ],
  },
};

export const ANIMALS: Record<AnimalKind, AnimalDef> = {
  hen: { name: 'Hen', price: 80, product: 'eggs', productPrice: 12, minutes: 120 },
  sheep: { name: 'Sheep', price: 200, product: 'wool', productPrice: 36, minutes: 240 },
  cow: { name: 'Cow', price: 450, product: 'milk', productPrice: 90, minutes: 480 },
};

export const newEstate = (): Estate => ({ house: 1, tools: 0, barn: 0, animals: [] });

/** Farms saved before there were estates have none yet. */
export const estateOf = (farm: { estate?: Estate }): Estate => farm.estate ?? newEstate();

/** Not rounded yet, as the market still has its say. */
export const salePrice = (estate: Estate, basePrice: number) => (basePrice * (100 + (estate.house - 1) * HOUSE_BONUS_PERCENT)) / 100;

/** Being 10% faster means 10% more growth in the same time. */
export const growTime = (estate: Estate, growMs: number) => (growMs * 100) / (100 + estate.tools * TOOLS_BONUS_PERCENT);

export const barnRoom = (estate: Estate) => estate.barn * BARN_ROOM;

/** Crates a farm can keep. There is a little room without a barn too. */
export const storeRoom = (estate: Estate) => (estate.barn + 1) * STORE_ROOM;

export const refundOf = (kind: AnimalKind) => ANIMALS[kind].price * REFUND_SHARE;
