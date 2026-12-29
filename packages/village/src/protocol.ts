import { type CropId, CROPS, landPrice, MAX_PLOTS } from '@party/farming';
import { type AnimalDef, type AnimalKind, ANIMALS, type Estate, estateOf, growTime, refundOf, salePrice, type UpgradeDef, type UpgradeId, UPGRADES } from './estate';
import { GROW_MINUTES, MINUTE_MS, type Planting, type Village } from './rules';
import { forecast, growthOf, ripeAt, type WeatherKind, type WeatherSpell } from './weather';

/** Client to server unless noted. Every client message is answered with an Ack, like the room events. */
export const VillageEvents = {
  Found: 'village:found',
  Join: 'village:join',
  Open: 'village:open',
  Close: 'village:close',
  Plant: 'village:plant',
  Harvest: 'village:harvest',
  BuyLand: 'village:buyLand',
  Upgrade: 'village:upgrade',
  BuyAnimal: 'village:buyAnimal',
  SellAnimal: 'village:sellAnimal',
  Collect: 'village:collect',
  /** Server to client: a VillageSnapshot after every change. */
  State: 'village:state',
} as const;

/** Answer to found and join. The key is the only way back to the farm, so the client must keep it. */
export interface FarmKey {
  code: string;
  farmId: string;
  key: string;
}

export interface VillageSnapshot {
  serverTime: number;
  code: string;
  /** Farm id of the receiver. */
  you: string;
  maxPlots: number;
  /** The weather now and in the next hours. The first spell is the current one. */
  weather: WeatherSpell[];
  crops: {
    id: string;
    name: string;
    seedCost: number;
    /** What you get for it, with the bonus of your house. */
    price: number;
    /** From seed to harvest in ordinary weather, with your tools. */
    growMinutes: number;
    /** The same for a seed planted now, in the weather to come. */
    growMinutesNow: number;
    /** Growing speed in each weather, 1 is ordinary. */
    growth: Record<WeatherKind, number>;
  }[];
  /** Everything that can be built or bought, the same for everyone. */
  shop: {
    upgrades: (UpgradeDef & { id: UpgradeId })[];
    animals: (AnimalDef & { kind: AnimalKind; refund: number })[];
  };
  farms: {
    id: string;
    name: string;
    online: boolean;
    coins: number;
    plots: (Planting | null)[];
    /** Price of the next plot, or null when the farm is full size. */
    landPrice: number | null;
    estate: Estate;
  }[];
}

const SHOP: VillageSnapshot['shop'] = {
  upgrades: (Object.keys(UPGRADES) as UpgradeId[]).map((id) => ({ id, ...UPGRADES[id] })),
  animals: (Object.keys(ANIMALS) as AnimalKind[]).map((kind) => ({ kind, ...ANIMALS[kind], refund: refundOf(kind) })),
};

export function snapshotFor(village: Village, farmId: string, online: ReadonlySet<string>, now: number, speed = 1): VillageSnapshot {
  const mine = estateOf(village.farms.find((farm) => farm.id === farmId) ?? {});
  const growMs = (crop: CropId) => growTime(mine, GROW_MINUTES[crop] * MINUTE_MS);
  return {
    serverTime: now,
    code: village.code,
    you: farmId,
    maxPlots: MAX_PLOTS,
    weather: forecast(village.id, now, speed),
    crops: CROPS.map(({ id, name, seedCost, basePrice }) => ({
      id,
      name,
      seedCost,
      price: salePrice(mine, basePrice),
      growMinutes: Math.ceil(growMs(id) / MINUTE_MS),
      growMinutesNow: Math.ceil(((ripeAt(village.id, id, growMs(id), now, speed) - now) * speed) / MINUTE_MS),
      growth: growthOf(id),
    })),
    shop: SHOP,
    farms: village.farms.map((farm) => ({
      ...farm,
      online: online.has(farm.id),
      landPrice: farm.plots.length < MAX_PLOTS ? landPrice(farm.plots.length) : null,
      estate: estateOf(farm),
    })),
  };
}
