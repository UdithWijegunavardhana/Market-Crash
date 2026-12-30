import { Injectable } from '@nestjs/common';
import { RoomError } from '@party/engine';
import { type FarmKey, MAX_FARMS, parseLogin } from '@party/village';
import type { Socket } from 'socket.io';
import { Attempts } from '../account/attempts';
import { PlayerStore } from '../account/player.store';
import { Players } from '../account/players';
import { VillageService } from '../village/village.service';
import { VillageStore } from '../village/village.store';
import { type Friend, FriendsStore } from './friends.store';

const MAX_FRIENDS = 100;
const MAX_BLOCKED = 500;
const REQUESTS_PER_PLAYER = 30;

/** Friend requests, and invites from one friend to another. */
@Injectable()
export class FriendsService {
  private readonly requests = new Attempts(REQUESTS_PER_PLAYER);

  constructor(
    private readonly store: FriendsStore,
    private readonly playerStore: PlayerStore,
    private readonly players: Players,
    private readonly villages: VillageService,
    private readonly villageStore: VillageStore,
  ) {}

  /** When the other one has asked already, this makes them friends. */
  ask(socket: Socket, rawLogin: unknown) {
    const me = this.players.get(socket);
    const login = parseLogin(rawLogin);
    if (login === me.login) throw new RoomError('bad_request', 'That is you');
    this.requests.count(me.id);
    const known = this.knownTo(me.id, login);
    if (known?.status === 'asks') return this.answer(socket, login, true);
    if (known) throw new RoomError('bad_state', known.status === 'friend' ? `${login} is your friend already` : `You asked ${login} already`);
    const other = this.player(login);
    if (this.store.blockedBy(me.id).includes(login)) throw new RoomError('bad_state', `You blocked ${login}`);
    if (this.store.blockedBy(other.id).includes(me.login)) throw new RoomError('not_allowed', `${login} takes no requests now`);
    for (const id of [me.id, other.id]) if (this.store.friendsOf(id).length >= MAX_FRIENDS) throw new RoomError('full', 'That is too many friends');
    this.store.ask(me.id, other.id);
    this.players.tell(me.id, other.id);
  }

  answer(socket: Socket, rawLogin: unknown, accept: unknown) {
    const me = this.players.get(socket);
    const other = this.friend(me.id, rawLogin, 'asks');
    if (accept === true) this.store.accept(other.id, me.id);
    else this.store.part(other.id, me.id);
    this.players.tell(me.id, other.id);
  }

  remove(socket: Socket, rawLogin: unknown) {
    const me = this.players.get(socket);
    const other = this.friend(me.id, rawLogin);
    this.store.part(me.id, other.id);
    this.players.tell(me.id, other.id);
  }

  /** The other one is not told. */
  block(socket: Socket, rawLogin: unknown) {
    const me = this.players.get(socket);
    const login = parseLogin(rawLogin);
    if (login === me.login) throw new RoomError('bad_request', 'That is you');
    if (this.store.blockedBy(me.id).length >= MAX_BLOCKED) throw new RoomError('full', 'You blocked too many players');
    this.requests.count(me.id);
    const other = this.player(login);
    this.store.block(me.id, other.id);
    this.players.tell(me.id, other.id);
  }

  unblock(socket: Socket, rawLogin: unknown) {
    const me = this.players.get(socket);
    this.store.unblock(me.id, this.player(parseLogin(rawLogin)).id);
    this.players.tell(me.id);
  }

  /** Invites a friend to the village that is open on this device. */
  invite(socket: Socket, rawLogin: unknown) {
    const me = this.players.get(socket);
    const { villageId } = this.villages.viewing(socket);
    const other = this.friend(me.id, rawLogin, 'friend');
    const village = this.villageStore.byId(villageId);
    if (!village?.friends) throw new RoomError('bad_state', 'Open a village for friends first');
    if (village.farms.length >= MAX_FARMS) throw new RoomError('full', 'This village has no free farms left');
    if (this.playerStore.playersIn(villageId).includes(other.id)) throw new RoomError('bad_state', `${other.login} lives here already`);
    this.store.invite(other.id, villageId, me.id);
    this.players.tell(other.id);
  }

  /** @returns the new farm, or null after turning the invite down. */
  answerInvite(socket: Socket, code: unknown, accept: unknown, name: unknown): FarmKey | null {
    const me = this.players.get(socket);
    const village = typeof code === 'string' ? this.villageStore.byCode(code) : undefined;
    if (!village || !this.store.invitesOf(me.id).some(({ villageId }) => villageId === village.id)) throw new RoomError('not_found', 'That invite is gone');
    if (accept === true) return this.villages.join(socket, village.code, name);
    this.store.removeInvite(me.id, village.id);
    this.players.tell(me.id);
    return null;
  }

  private player(login: string) {
    const player = this.playerStore.byLogin(login);
    if (!player) throw new RoomError('not_found', 'Nobody has that login');
    return player;
  }

  private knownTo(playerId: string, login: string): Friend | undefined {
    return this.store.friendsOf(playerId).find((friend) => friend.login === login);
  }

  private friend(playerId: string, rawLogin: unknown, status?: Friend['status']): Friend {
    const login = parseLogin(rawLogin);
    const known = this.knownTo(playerId, login);
    if (!known || (status && known.status !== status)) throw new RoomError('not_found', status === 'asks' ? 'That request is gone' : `${login} is not your friend`);
    return known;
  }
}
