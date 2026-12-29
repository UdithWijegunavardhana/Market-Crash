import { Injectable, Logger, OnModuleDestroy } from '@nestjs/common';
import { createRegistry } from '../games';
import { Events, type PlayerId, type Room, RoomManager, systemClock } from '@party/engine';
import type { Socket } from 'socket.io';

interface Seat {
  code: string;
  playerId: PlayerId;
}

/**
 * Bridges the transport-agnostic RoomManager to Socket.IO connections:
 * remembers which socket sits in which seat and pushes a filtered snapshot to each one on change.
 */
@Injectable()
export class RoomsService implements OnModuleDestroy {
  private readonly log = new Logger('Rooms');
  readonly manager = new RoomManager(createRegistry(), {
    clock: systemClock,
    idleMs: Number(process.env.ROOM_IDLE_MS ?? 15 * 60_000),
  });
  private sockets = new Map<string, Set<Socket>>();
  private subscribed = new Set<string>();
  private sweeper = setInterval(() => {
    for (const code of this.manager.sweep()) {
      this.sockets.delete(code);
      this.subscribed.delete(code);
      this.log.log(`closed idle room ${code}`);
    }
  }, 30_000);

  onModuleDestroy() {
    clearInterval(this.sweeper);
  }

  seatOf(socket: Socket): Seat | undefined {
    return socket.data.seat as Seat | undefined;
  }

  /** Put a socket in a seat, leaving any previous one. */
  attach(socket: Socket, room: Room, playerId: PlayerId) {
    this.detach(socket, false);
    socket.data.seat = { code: room.code, playerId } satisfies Seat;
    let set = this.sockets.get(room.code);
    if (!set) this.sockets.set(room.code, (set = new Set()));
    set.add(socket);
    if (!this.subscribed.has(room.code)) {
      this.subscribed.add(room.code);
      room.onChange((r) => this.broadcast(r));
    }
    room.setConnected(playerId, true);
    socket.emit(Events.State, room.snapshot(playerId));
  }

  /** Socket went away. Mark the player offline unless they have another live socket. */
  detach(socket: Socket, markOffline = true) {
    const seat = this.seatOf(socket);
    if (!seat) return;
    socket.data.seat = undefined;
    const set = this.sockets.get(seat.code);
    set?.delete(socket);
    if (!markOffline) return;
    const stillHere = [...(set ?? [])].some((s) => this.seatOf(s)?.playerId === seat.playerId);
    if (!stillHere) {
      try {
        this.manager.get(seat.code).setConnected(seat.playerId, false);
      } catch {
        /* room already closed */
      }
    }
  }

  private broadcast(room: Room) {
    for (const socket of this.sockets.get(room.code) ?? []) {
      const seat = this.seatOf(socket);
      if (seat) socket.emit(Events.State, room.snapshot(seat.playerId));
    }
  }
}
