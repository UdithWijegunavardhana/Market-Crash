import { Injectable, OnModuleDestroy, OnModuleInit } from '@nestjs/common';
import { RoomError } from '@party/engine';
import {
  addFarm,
  answerDeal,
  answerOffer,
  askPrice,
  bringFood,
  buyAnimal,
  buyGiantSeeds,
  buyLand,
  chooseWanted,
  collect,
  declineOrder,
  deliver,
  type FarmKey,
  guessMarket,
  harvest,
  harvestField,
  helpVillage,
  loadCart,
  makeOffer,
  moveCold,
  msToNextSlot,
  newVillage,
  plant,
  plantRow,
  proposeDeal,
  removeFarm,
  say,
  sell,
  sellAnimal,
  snapshotFor,
  spyOn,
  startHaggle,
  supplyTown,
  takeBackDeal,
  takeBackOffer,
  upgrade,
  upToDate,
  type Village,
  VillageEvents,
  voteFor,
  waterField,
  waterFor,
  wear,
} from '@party/village';
import { randomInt, randomUUID } from 'node:crypto';
import type { Socket } from 'socket.io';
import { PlayerStore } from '../account/player.store';
import { Players } from '../account/players';
import { FriendsStore } from '../friends/friends.store';
import { hashSecret, newSecret } from '../secret';
import { Contests } from './contests';
import { type FarmOwner, VillageStore } from './village.store';

// No I, O, 0 or 1 so codes are easy to read out loud. One letter longer than room codes, so clients can tell them apart.
const CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
const CODE_LENGTH = 5;
/** Timers may fire a moment early, so the new prices and weather are surely in force. */
const NEWS_MARGIN_MS = 50;

/** More than any device has. */
const MAX_CLAIMS = 50;

/** Applies the village rules, saves every change at once and shows it to everyone looking at that village. */
@Injectable()
export class VillageService implements OnModuleInit, OnModuleDestroy {
  /** Time in the village runs this many times faster. For testing. */
  private readonly speed = Math.max(1, Number(process.env.VILLAGE_SPEED) || 1);
  private readonly viewers = new Map<string, Set<Socket>>();
  private newsTimer?: NodeJS.Timeout;

  constructor(
    private readonly store: VillageStore,
    private readonly playerStore: PlayerStore,
    private readonly players: Players,
    private readonly friends: FriendsStore,
    private readonly contests: Contests,
  ) {}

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
    const player = this.players.find(socket);
    if (friends !== true && player && this.hasOwnFarm(player.id)) throw new RoomError('bad_state', 'You already have your own farm');
    return this.settle(socket, newVillage(randomUUID(), this.newCode(), Date.now(), friends === true), name);
  }

  /** Signed-in players who live there already just go back to their farm. */
  join(socket: Socket, code: unknown, name: unknown): FarmKey {
    const village = typeof code === 'string' ? this.store.byCode(code.trim().toUpperCase()) : undefined;
    if (!village) throw new RoomError('not_found', 'No village with that code');
    const player = this.players.find(socket);
    const home = player && this.playerStore.farmsOf(player.id).find(({ villageId }) => villageId === village.id);
    if (!home) return this.settle(socket, this.load(village.id), name);
    this.show(socket, home);
    return { code: village.code, farmId: home.farmId, key: null };
  }

  /** Opens a farm of the signed-in player, or else the one that a key belongs to. */
  open(socket: Socket, key: unknown, farmId: unknown) {
    const player = this.players.find(socket);
    const owner = farmId ? player && this.playerStore.farmsOf(player.id).find((farm) => farm.farmId === farmId) : this.store.ownerOf(hashSecret(key));
    if (!owner) throw new RoomError('not_found', 'This server does not know your farm');
    this.show(socket, owner);
  }

  /**
   * Moves farms from keys on a device to a player. A farm is left alone when it is someone else's, or when the player
   * has an own farm or one in that village already.
   * @returns the keys whose farms are the player's now. They are useless from here on.
   */
  claim(playerId: string, keys: unknown): string[] {
    const texts = Array.isArray(keys) ? keys.slice(0, MAX_CLAIMS).filter((key): key is string => typeof key === 'string') : [];
    return texts.filter((key) => {
      const farm = this.store.ownerOf(hashSecret(key));
      if (!farm) return false;
      const owner = this.playerStore.ownerOf(farm.farmId);
      if (owner ? owner !== playerId : !this.hasRoomFor(playerId, farm)) return false;
      if (!owner) this.playerStore.addFarm(playerId, farm);
      this.store.removeKeys(farm.farmId);
      return true;
    });
  }

  viewing(socket: Socket): FarmOwner {
    const viewing = ownerOf(socket);
    if (!viewing) throw new RoomError('bad_state', 'Open your farm first');
    return viewing;
  }

  close(socket: Socket) {
    const owner = this.stopViewing(socket);
    if (owner) this.broadcast(owner.villageId);
  }

  plant(socket: Socket, plot: unknown, crop: unknown, giant: unknown) {
    this.change(socket, (village, farmId, now) => plant(village, farmId, plot, crop, now, this.speed, giant));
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

  say(socket: Socket, line: unknown, crop: unknown) {
    this.change(socket, (village, farmId, now) => say(village, farmId, line, crop, now));
  }

  help(socket: Socket, crop: unknown, crates: unknown) {
    this.change(socket, (village, farmId) => helpVillage(village, farmId, crop, crates));
  }

  offer(socket: Socket, to: unknown, crop: unknown, crates: unknown, price: unknown) {
    this.change(socket, (village, farmId) => makeOffer(village, farmId, to, crop, crates, price));
  }

  answerOffer(socket: Socket, offer: unknown, accept: unknown) {
    this.change(socket, (village, farmId) => answerOffer(village, farmId, offer, accept));
  }

  takeBackOffer(socket: Socket, offer: unknown) {
    this.change(socket, (village, farmId) => takeBackOffer(village, farmId, offer));
  }

  guess(socket: Socket, crop: unknown) {
    this.change(socket, (village, farmId) => guessMarket(village, farmId, crop));
  }

  water(socket: Socket, farm: unknown) {
    this.change(socket, (village, farmId, now) => waterFor(village, farmId, farm, now, this.speed));
  }

  supply(socket: Socket, crates: unknown) {
    this.change(socket, (village, farmId) => supplyTown(village, farmId, crates));
  }

  proposeDeal(socket: Socket, to: unknown, gives: unknown, wants: unknown) {
    this.change(socket, (village, farmId) => proposeDeal(village, farmId, to, gives, wants));
  }

  answerDeal(socket: Socket, deal: unknown, accept: unknown) {
    this.change(socket, (village, farmId) => answerDeal(village, farmId, deal, accept));
  }

  takeBackDeal(socket: Socket, deal: unknown) {
    this.change(socket, (village, farmId) => takeBackDeal(village, farmId, deal));
  }

  spy(socket: Socket, farm: unknown) {
    this.change(socket, (village, farmId) => spyOn(village, farmId, farm));
  }

  haggle(socket: Socket, crop: unknown) {
    this.change(socket, (village, farmId) => startHaggle(village, farmId, crop));
  }

  askPrice(socket: Socket, price: unknown) {
    this.change(socket, (village, farmId) => askPrice(village, farmId, price));
  }

  cool(socket: Socket, crop: unknown, crates: unknown, back: unknown) {
    this.change(socket, (village, farmId) => moveCold(village, farmId, crop, crates, back));
  }

  chooseWanted(socket: Socket, crop: unknown) {
    this.change(socket, (village, farmId) => chooseWanted(village, farmId, crop));
  }

  plantRow(socket: Socket, crop: unknown) {
    this.change(socket, (village, farmId, now) => plantRow(village, farmId, crop, now, this.speed));
  }

  waterField(socket: Socket) {
    this.change(socket, (village, farmId, now) => waterField(village, farmId, now, this.speed));
  }

  harvestField(socket: Socket) {
    this.change(socket, (village, farmId, now) => harvestField(village, farmId, now));
  }

  bringFood(socket: Socket, crop: unknown, crates: unknown) {
    this.change(socket, (village, farmId) => bringFood(village, farmId, crop, crates));
  }

  vote(socket: Socket, farm: unknown) {
    this.change(socket, (village, farmId) => voteFor(village, farmId, farm));
  }

  buySeeds(socket: Socket) {
    this.change(socket, (village, farmId, now) => buyGiantSeeds(village, farmId, now, this.speed));
  }

  wear(socket: Socket, title: unknown, hat: unknown) {
    this.change(socket, (village, farmId) => wear(village, farmId, title, hat));
  }

  /** Takes a farm out of the village. The village gets a new code, so who had to leave cannot come back with the old one. */
  remove(socket: Socket, farm: unknown) {
    const { villageId, farmId: founderId } = this.viewing(socket);
    const farmId = String(farm);
    const left = removeFarm(this.load(villageId), founderId, farm);
    const playerId = this.playerStore.ownerOf(farmId);
    this.store.saveWithoutFarm({ ...left, code: this.newCode() }, farmId);
    for (const viewer of [...(this.viewers.get(villageId) ?? [])]) {
      if (ownerOf(viewer)?.farmId !== farmId) continue;
      this.stopViewing(viewer);
      viewer.emit(VillageEvents.State, null);
    }
    this.broadcast(villageId);
    this.players.tell(...this.playerStore.playersIn(villageId), ...(playerId ? [playerId] : []));
  }

  /** Sends everyone fresh prices and the forecast whenever they may change. The weather only turns when prices may move too. */
  private awaitNews() {
    this.newsTimer = setTimeout(() => {
      for (const villageId of this.viewers.keys()) this.broadcast(villageId);
      this.awaitNews();
    }, msToNextSlot(Date.now(), this.speed) + NEWS_MARGIN_MS);
  }

  private hasRoomFor(playerId: string, { villageId }: FarmOwner): boolean {
    if (this.playerStore.farmsOf(playerId).some((farm) => farm.villageId === villageId)) return false;
    return this.store.byId(villageId)?.friends || !this.hasOwnFarm(playerId);
  }

  private hasOwnFarm(playerId: string): boolean {
    return this.playerStore.farmsOf(playerId).some(({ villageId }) => !this.store.byId(villageId)?.friends);
  }

  private settle(socket: Socket, village: Village, name: unknown): FarmKey {
    const player = this.players.find(socket);
    const farm = { villageId: village.id, farmId: randomUUID() };
    const key = player ? null : newSecret();
    this.store.saveNewFarm(addFarm(village, farm.farmId, name), () => {
      if (key) this.store.addKey(hashSecret(key), farm);
      if (!player) return;
      this.playerStore.addFarm(player.id, farm);
      this.friends.removeInvite(player.id, village.id);
    });
    this.show(socket, farm);
    this.players.tell(...this.playerStore.playersIn(village.id));
    return { code: village.code, farmId: farm.farmId, key };
  }

  private show(socket: Socket, owner: FarmOwner) {
    this.close(socket);
    socket.data.farm = owner;
    const viewers = this.viewers.get(owner.villageId) ?? new Set();
    this.viewers.set(owner.villageId, viewers.add(socket));
    this.broadcast(owner.villageId);
  }

  private stopViewing(socket: Socket): FarmOwner | undefined {
    const owner = ownerOf(socket);
    if (!owner) return undefined;
    socket.data.farm = undefined;
    const viewers = this.viewers.get(owner.villageId);
    viewers?.delete(socket);
    if (viewers?.size === 0) this.viewers.delete(owner.villageId);
    return owner;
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
    const now = Date.now();
    const rival = this.contests.rivalOf(village, now, this.speed);
    for (const viewer of viewers) {
      const owner = ownerOf(viewer);
      if (owner) viewer.emit(VillageEvents.State, snapshotFor(village, owner.farmId, online, now, this.speed, rival));
    }
  }

  /** Also does everything that has come due since the last look, such as a market day. */
  private load(id: string): Village {
    const village = this.store.byId(id);
    if (!village) throw new RoomError('not_found', 'Village not found');
    const now = Date.now();
    const current = upToDate(village, now, this.speed);
    if (current !== village) this.store.save(current);
    return this.contests.settle(current, now, this.speed);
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
