import { Injectable, OnModuleDestroy } from '@nestjs/common';
import { RoomError } from '@party/engine';
import { AccountEvents, type PlayerSnapshot } from '@party/village';
import type { Socket } from 'socket.io';
import { FriendsStore } from '../friends/friends.store';
import { VillageStore } from '../village/village.store';
import { type Player, PlayerStore } from './player.store';

/** A player on one device, and the token it signed in with. */
export interface SignedIn extends Player {
  tokenHash: string;
}

/** Knows which sockets belong to which player, and keeps them up to date about farms, friends and invites. */
@Injectable()
export class Players implements OnModuleDestroy {
  private readonly sockets = new Map<string, Set<Socket>>();

  constructor(
    private readonly store: PlayerStore,
    private readonly friends: FriendsStore,
    private readonly villages: VillageStore,
  ) {}

  /** The database closes too, so players dropped by the shutdown must not trigger more news. */
  onModuleDestroy() {
    this.sockets.clear();
  }

  find(socket: Socket): SignedIn | undefined {
    return socket.data.player as SignedIn | undefined;
  }

  get(socket: Socket): SignedIn {
    const player = this.find(socket);
    if (!player) throw new RoomError('not_allowed', 'Sign in first');
    return player;
  }

  attach(socket: Socket, player: SignedIn) {
    this.detach(socket);
    socket.data.player = player;
    const known = this.sockets.get(player.id);
    this.sockets.set(player.id, (known ?? new Set()).add(socket));
    this.tell(player.id);
    if (!known) this.tellFriends(player.id);
  }

  detach(socket: Socket) {
    const player = this.find(socket);
    if (!player) return;
    socket.data.player = undefined;
    const sockets = this.sockets.get(player.id);
    sockets?.delete(socket);
    if (sockets?.size !== 0) return;
    this.sockets.delete(player.id);
    this.tellFriends(player.id);
  }

  /** Detaches a device and tells it that it was signed out. */
  dismiss(socket: Socket) {
    this.detach(socket);
    socket.emit(AccountEvents.State, null);
  }

  /** The player's sockets on other devices. */
  othersOf(socket: Socket): Socket[] {
    return this.socketsOf(this.get(socket).id).filter((other) => other !== socket);
  }

  /** The player's sockets on all devices. */
  socketsOf(playerId: string): Socket[] {
    return [...(this.sockets.get(playerId) ?? [])];
  }

  /** Sends fresh snapshots to those of the players who are online. */
  tell(...playerIds: string[]) {
    for (const id of new Set(playerIds)) for (const socket of this.sockets.get(id) ?? []) socket.emit(AccountEvents.State, this.snapshotOf(this.get(socket)));
  }

  private tellFriends(playerId: string) {
    if (this.sockets.size > 0) this.tell(...this.friends.friendsOf(playerId).map(({ id }) => id));
  }

  private snapshotOf({ id, login }: Player): PlayerSnapshot {
    return {
      login,
      farms: this.store.farmsOf(id).map(({ farmId, villageId }) => {
        const { code, friends = false, farmers } = this.summaryOf(villageId);
        return { farmId, code, friends, farmers };
      }),
      friends: this.friends.friendsOf(id).map((friend) => ({
        login: friend.login,
        online: friend.status === 'friend' && this.sockets.has(friend.id),
        status: friend.status,
      })),
      invites: this.friends.invitesOf(id).map(({ villageId, from }) => {
        const { code, farmers } = this.summaryOf(villageId);
        return { code, from, farmers };
      }),
      blocked: this.friends.blockedBy(id),
      hasRecoveryCode: this.store.hasRecovery(id),
    };
  }

  private summaryOf(villageId: string) {
    const { code, friends, farms } = this.villages.byId(villageId)!;
    return { code, friends, farmers: farms.map((farm) => farm.name) };
  }
}
