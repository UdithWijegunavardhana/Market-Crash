import { RoomError } from '@party/engine';
import { type Animal, ANIMALS, type AnimalKind, barnRoom, type Estate, estateOf, refundOf, UPGRADES, type UpgradeId } from './estate';
import { spend, updateFarm, type Village, type VillageFarm } from './rules';
import { MINUTE_MS } from './time';

/** Buys the next level of the house, the tools or the barn. */
export function upgrade(village: Village, farmId: string, what: unknown): Village {
  return updateFarm(village, farmId, (farm) => {
    const id = known<UpgradeId>(UPGRADES, what);
    const estate = estateOf(farm);
    const next = UPGRADES[id].levels[estate[id]];
    if (!next) throw new RoomError('bad_move', `Your ${UPGRADES[id].name.toLowerCase()} cannot get any better`);
    return withEstate(spend(farm, next.price, `the ${next.name.toLowerCase()}`), { ...estate, [id]: estate[id] + 1 });
  });
}

export function buyAnimal(village: Village, farmId: string, rawKind: unknown, now: number, speed = 1): Village {
  return updateFarm(village, farmId, (farm) => {
    const kind = known<AnimalKind>(ANIMALS, rawKind);
    const estate = estateOf(farm);
    if (estate.barn === 0) throw new RoomError('bad_move', 'Animals need a barn first');
    if (estate.animals.length >= barnRoom(estate)) throw new RoomError('bad_move', 'Your barn is full');
    const { name, price } = ANIMALS[kind];
    return withEstate(spend(farm, price, `a ${name.toLowerCase()}`), { ...estate, animals: [...estate.animals, atWork(kind, now, speed)] });
  });
}

/** Sells the animal of this kind that is furthest from its next product. */
export function sellAnimal(village: Village, farmId: string, rawKind: unknown): Village {
  return updateFarm(village, farmId, (farm) => {
    const kind = known<AnimalKind>(ANIMALS, rawKind);
    const estate = estateOf(farm);
    const sold = estate.animals
      .filter((animal) => animal.kind === kind)
      .reduce<Animal | undefined>((latest, animal) => (latest && latest.readyAt >= animal.readyAt ? latest : animal), undefined);
    if (!sold) throw new RoomError('bad_move', `You have no ${ANIMALS[kind].name.toLowerCase()} to sell`);
    return withEstate({ ...farm, coins: farm.coins + refundOf(kind) }, { ...estate, animals: estate.animals.filter((animal) => animal !== sold) });
  });
}

/** Sells what the animals have ready, and sets them to work again. */
export function collect(village: Village, farmId: string, now: number, speed = 1): Village {
  return updateFarm(village, farmId, (farm) => {
    const estate = estateOf(farm);
    const ready = estate.animals.filter((animal) => animal.readyAt <= now);
    if (ready.length === 0) throw new RoomError('bad_move', 'Your animals have nothing ready yet');
    const earned = ready.reduce((sum, animal) => sum + ANIMALS[animal.kind].productPrice, 0);
    const animals = estate.animals.map((animal) => (animal.readyAt <= now ? atWork(animal.kind, now, speed) : animal));
    return withEstate({ ...farm, coins: farm.coins + earned }, { ...estate, animals });
  });
}

function atWork(kind: AnimalKind, now: number, speed: number): Animal {
  return { kind, since: now, readyAt: now + Math.round((ANIMALS[kind].minutes * MINUTE_MS) / speed) };
}

function withEstate(farm: VillageFarm, estate: Estate): VillageFarm {
  return { ...farm, estate };
}

function known<T extends string>(shop: Record<T, unknown>, id: unknown): T {
  if (typeof id !== 'string' || !Object.keys(shop).includes(id)) throw new RoomError('bad_request', 'The shop does not sell that');
  return id as T;
}
