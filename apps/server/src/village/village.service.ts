import { Injectable, OnModuleDestroy, OnModuleInit } from '@nestjs/common';
import { RoomError } from '@party/engine';
import {
  type AccountInfo,
  addFarm,
  buyAnimal,
  buyLand,
  collect,
  declineOrder,
  deliver,
  type FarmKey,
  harvest,
  loadCart,
  msToNextSlot,
  newVillage,
  plant,
  sell,
  sellAnimal,
  settleMarketDay,
  snapshotFor,
  upgrade,
  type Village,
  VillageEvents,
} from '@party/village';
import { createHash, randomBytes, randomInt, randomUUID } from 'node:crypto';
import type { Socket } from 'socket.io';
import { type FarmOwner, VillageStore } from './village.store';

// No I, O, 0 or 1 so codes are easy to read out loud. One letter longer than room codes, so clients can tell them apart.
const CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
const CODE_LENGTH = 5;
/** Timers may fire a moment early, so the new prices and weather are surely in force. */
const NEWS_MARGIN_MS = 50;

/** Whose farm a socket looks at, and the key it came with. */
interface Viewing extends FarmOwner {
  keyHash: string;
}

const hash = (key: string) => createHash('sha256').update(key).digest('hex');

/** Applies the village rules, saves every change at once and shows it to everyone looking at that village. */
@Injectable()
export class VillageService implements OnModuleInit, OnModuleDestroy {
  /** Time in the village runs this many times faster. For testing. */
  private readonly speed = Math.max(1, Number(process.env.VILLAGE_SPEED) || 1);
  private readonly viewers = new Map<string, Set<Socket>>();
  private newsTimer?: NodeJS.Timeout;

  constructor(private readonly store: VillageStore) {}

  onModuleInit() {
    this.awaitNews();
  }

  /** The store closes too, so players dropped by the shutdown must not trigger another broadcast. */
  onModuleDestroy() {
    clearTimeout(this.newsTimer);
    this.viewers.clear();
  }

  /** @param friends True for a village to play with friends in. */
  found(socket: Socket, name: unknown, friends: unknown): FarmKey {
    return this.settle(socket, newVillage(randomUUID(), this.newCode(), Date.now(), friends === true), name);
  }

  join(socket: Socket, code: unknown, name: unknown): FarmKey {
    const village = typeof code === 'string' ? this.store.byCode(code.trim().toUpperCase()) : undefined;
    if (!village) throw new RoomError('not_found', 'No village with that code');
    return this.settle(socket, this.load(village.id), name);
  }

  open(socket: Socket, key: unknown): AccountInfo {
    const keyHash = hash(typeof key === 'string' ? key : '');
    const owner = this.store.ownerOf(keyHash);
    if (!owner) throw new RoomError('not_found', 'This server does not know your farm');
    this.show(socket, { ...owner, keyHash });
    return { login: this.store.loginOf(owner.farmId) ?? null };
  }

  /** Gives one more device its own key to a farm. */
  admit(socket: Socket, { villageId, farmId }: FarmOwner): FarmKey {
    const key = newKey();
    const { code } = this.load(villageId);
    this.store.addKey(hash(key), { villageId, farmId });
    this.show(socket, { villageId, farmId, keyHash: hash(key) });
    return { code, farmId, key };
  }

  /** @param farmId Set it to make sure that the socket still looks at the same farm. */
  viewing(socket: Socket, farmId?: string): Viewing {
    const viewing = ownerOf(socket);
    if (!viewing || (farmId && viewing.farmId !== farmId)) throw new RoomError('bad_state', 'Open your farm first');
    return viewing;
  }

  /** Closes the farm of this socket on all other devices. */
  closeOthers(socket: Socket) {
    const { villageId, farmId } = this.viewing(socket);
    for (const viewer of [...(this.viewers.get(villageId) ?? [])]) if (viewer !== socket && ownerOf(viewer)?.farmId === farmId) this.close(viewer);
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
    this.change(socket, (village, farmId, now) => harvest(village, farmId, plots, now, this.speed));
  }

  buyLand(socket: Socket) {
    this.change(socket, buyLand);
  }

  upgrade(socket: Socket, what: unknown) {
    this.change(socket, (village, farmId) => upgrade(village, farmId, what));
  }

  buyAnimal(socket: Socket, kind: unknown) {
    this.change(socket, (village, farmId, now) => buyAnimal(village, farmId, kind, now, this.speed));
  }

  sellAnimal(socket: Socket, kind: unknown) {
    this.change(socket, (village, farmId) => sellAnimal(village, farmId, kind));
  }

  collect(socket: Socket) {
    this.change(socket, (village, farmId, now) => collect(village, farmId, now, this.speed));
  }

  sell(socket: Socket, crop: unknown, crates: unknown) {
    this.change(socket, (village, farmId, now) => sell(village, farmId, crop, crates, now, this.speed));
  }

  loadCart(socket: Socket, crop: unknown, crates: unknown) {
    this.change(socket, (village, farmId) => loadCart(village, farmId, crop, crates));
  }

  deliver(socket: Socket, order: unknown) {
    this.change(socket, (village, farmId, now) => deliver(village, farmId, order, now, this.speed));
  }

  decline(socket: Socket, order: unknown) {
    this.change(socket, (village, farmId, now) => declineOrder(village, farmId, order, now, this.speed));
  }

  /** Sends everyone fresh prices and the forecast whenever they may change. The weather only turns when prices may move too. */
  private awaitNews() {
    this.newsTimer = setTimeout(() => {
      for (const villageId of this.viewers.keys()) this.broadcast(villageId);
      this.awaitNews();
    }, msToNextSlot(Date.now(), this.speed) + NEWS_MARGIN_MS);
  }

  private settle(socket: Socket, village: Village, name: unknown): FarmKey {
    const farmId = randomUUID();
    const key = newKey();
    this.store.saveWithOwner(addFarm(village, farmId, name), farmId, hash(key));
    this.show(socket, { villageId: village.id, farmId, keyHash: hash(key) });
    return { code: village.code, farmId, key };
  }

  private show(socket: Socket, owner: Viewing) {
    this.close(socket);
    socket.data.farm = owner;
    const viewers = this.viewers.get(owner.villageId) ?? new Set();
    this.viewers.set(owner.villageId, viewers.add(socket));
    this.broadcast(owner.villageId);
  }

  private change(socket: Socket, apply: (village: Village, farmId: string, now: number) => Village) {
    const owner = this.viewing(socket);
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
      if (owner) viewer.emit(VillageEvents.State, snapshotFor(village, owner.farmId, online, Date.now(), this.speed));
    }
  }

  /** Also holds the market day if one has come since the last look. */
  private load(id: string): Village {
    const village = this.store.byId(id);
    if (!village) throw new RoomError('not_found', 'Village not found');
    const settled = settleMarketDay(village, Date.now(), this.speed);
    if (settled !== village) this.store.save(settled);
    return settled;
  }

  private newCode(): string {
    for (;;) {
      const code = Array.from({ length: CODE_LENGTH }, () => CODE_ALPHABET[randomInt(CODE_ALPHABET.length)]).join('');
      if (!this.store.byCode(code)) return code;
    }
  }
}

function newKey(): string {
  return randomBytes(32).toString('base64url');
}

function ownerOf(socket: Socket): Viewing | undefined {
  return socket.data.farm as Viewing | undefined;
}
