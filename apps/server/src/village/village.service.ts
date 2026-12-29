import { Injectable } from '@nestjs/common';
import { RoomError } from '@party/engine';
import {
  addFarm,
  buyLand,
  type FarmKey,
  harvest,
  newVillage,
  plant,
  snapshotFor,
  type Village,
  VillageEvents,
} from '@party/village';
import { createHash, randomBytes, randomInt, randomUUID } from 'node:crypto';
import type { Socket } from 'socket.io';
import { type FarmOwner, VillageStore } from './village.store';

// No I, O, 0 or 1 so codes are easy to read out loud. One letter longer than room codes, so clients can tell them apart.
const CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
const CODE_LENGTH = 5;

const hash = (key: string) => createHash('sha256').update(key).digest('hex');

/** Applies the village rules, saves every change at once and shows it to everyone looking at that village. */
@Injectable()
export class VillageService {
  /** Crops grow this many times faster. For testing. */
  private readonly speed = Math.max(1, Number(process.env.VILLAGE_SPEED) || 1);
  private readonly viewers = new Map<string, Set<Socket>>();

  constructor(private readonly store: VillageStore) {}

  found(socket: Socket, name: unknown): FarmKey {
    return this.settle(socket, newVillage(randomUUID(), this.newCode(), Date.now()), name);
  }

  join(socket: Socket, code: unknown, name: unknown): FarmKey {
    const village = typeof code === 'string' ? this.store.byCode(code.trim().toUpperCase()) : undefined;
    if (!village) throw new RoomError('not_found', 'No village with that code');
    return this.settle(socket, village, name);
  }

  open(socket: Socket, key: unknown) {
    const owner = typeof key === 'string' ? this.store.ownerOf(hash(key)) : undefined;
    if (!owner) throw new RoomError('not_found', 'This server does not know your farm');
    this.show(socket, owner);
  }

  close(socket: Socket) {
    const owner = ownerOf(socket);
    if (!owner) return;
    socket.data.farm = undefined;
    const viewers = this.viewers.get(owner.villageId);
    viewers?.delete(socket);
    if (viewers?.size === 0) this.viewers.delete(owner.villageId);
    this.broadcast(owner.villageId);
  }

  plant(socket: Socket, plot: unknown, crop: unknown) {
    this.change(socket, (village, farmId, now) => plant(village, farmId, plot, crop, now, this.speed));
  }

  harvest(socket: Socket, plots: unknown) {
    this.change(socket, (village, farmId, now) => harvest(village, farmId, plots, now));
  }

  buyLand(socket: Socket) {
    this.change(socket, buyLand);
  }

  private settle(socket: Socket, village: Village, name: unknown): FarmKey {
    const farmId = randomUUID();
    const key = randomBytes(32).toString('base64url');
    this.store.saveWithOwner(addFarm(village, farmId, name), farmId, hash(key));
    this.show(socket, { villageId: village.id, farmId });
    return { code: village.code, farmId, key };
  }

  private show(socket: Socket, owner: FarmOwner) {
    this.close(socket);
    socket.data.farm = owner;
    const viewers = this.viewers.get(owner.villageId) ?? new Set();
    this.viewers.set(owner.villageId, viewers.add(socket));
    this.broadcast(owner.villageId);
  }

  private change(socket: Socket, apply: (village: Village, farmId: string, now: number) => Village) {
    const owner = ownerOf(socket);
    if (!owner) throw new RoomError('bad_state', 'Open your farm first');
    this.store.save(apply(this.load(owner.villageId), owner.farmId, Date.now()));
    this.broadcast(owner.villageId);
  }

  private broadcast(villageId: string) {
    const viewers = [...(this.viewers.get(villageId) ?? [])];
    if (viewers.length === 0) return;
    const village = this.load(villageId);
    const online = new Set(viewers.flatMap((viewer) => ownerOf(viewer)?.farmId ?? []));
    for (const viewer of viewers) {
      const owner = ownerOf(viewer);
      if (owner) viewer.emit(VillageEvents.State, snapshotFor(village, owner.farmId, online, Date.now()));
    }
  }

  private load(id: string): Village {
    const village = this.store.byId(id);
    if (!village) throw new RoomError('not_found', 'Village not found');
    return village;
  }

  private newCode(): string {
    for (;;) {
      const code = Array.from({ length: CODE_LENGTH }, () => CODE_ALPHABET[randomInt(CODE_ALPHABET.length)]).join('');
      if (!this.store.byCode(code)) return code;
    }
  }
}

function ownerOf(socket: Socket): FarmOwner | undefined {
  return socket.data.farm as FarmOwner | undefined;
}
