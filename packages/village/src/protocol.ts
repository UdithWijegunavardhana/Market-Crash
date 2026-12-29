import { CROPS, landPrice, MAX_PLOTS } from '@party/farming';
import { GROW_MINUTES, type Planting, type Village } from './rules';

/** Client to server unless noted. Every client message is answered with an Ack, like the room events. */
export const VillageEvents = {
  Found: 'village:found',
  Join: 'village:join',
  Open: 'village:open',
  Close: 'village:close',
  Plant: 'village:plant',
  Harvest: 'village:harvest',
  BuyLand: 'village:buyLand',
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
  crops: { id: string; name: string; seedCost: number; price: number; growMinutes: number }[];
  farms: {
    id: string;
    name: string;
    online: boolean;
    coins: number;
    plots: (Planting | null)[];
    /** Price of the next plot, or null when the farm is full size. */
    landPrice: number | null;
  }[];
}

export function snapshotFor(village: Village, farmId: string, online: ReadonlySet<string>, now: number): VillageSnapshot {
  return {
    serverTime: now,
    code: village.code,
    you: farmId,
    maxPlots: MAX_PLOTS,
    crops: CROPS.map(({ id, name, seedCost, basePrice }) => ({ id, name, seedCost, price: basePrice, growMinutes: GROW_MINUTES[id] })),
    farms: village.farms.map((farm) => ({
      ...farm,
      online: online.has(farm.id),
      landPrice: farm.plots.length < MAX_PLOTS ? landPrice(farm.plots.length) : null,
    })),
  };
}
