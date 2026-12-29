import { Logger } from '@nestjs/common';
import {
  ConnectedSocket,
  MessageBody,
  OnGatewayDisconnect,
  SubscribeMessage,
  WebSocketGateway,
} from '@nestjs/websockets';
import { type Ack, Events, type JoinResponse, type Room, RoomError } from '@party/engine';
import type { Socket } from 'socket.io';
import { RoomsService } from './rooms.service';

type Body = Record<string, unknown> | undefined;

/**
 * Thin Socket.IO layer. Every client message is answered with an Ack;
 * state itself arrives separately as `room:state` snapshots.
 */
@WebSocketGateway({ cors: { origin: '*' } })
export class RoomsGateway implements OnGatewayDisconnect {
  private readonly log = new Logger('Gateway');

  constructor(private readonly rooms: RoomsService) {}

  handleDisconnect(socket: Socket) {
    this.rooms.detach(socket);
  }

  @SubscribeMessage(Events.Create)
  create(@ConnectedSocket() socket: Socket, @MessageBody() body: Body): Ack<JoinResponse> {
    return this.run(() => {
      const { room, player } = this.rooms.manager.create(body?.gameId, body?.name);
      this.rooms.attach(socket, room, player.id);
      this.log.log(`room ${room.code} created (${room.game.id})`);
      return { code: room.code, playerId: player.id, token: player.token };
    });
  }

  @SubscribeMessage(Events.Join)
  join(@ConnectedSocket() socket: Socket, @MessageBody() body: Body): Ack<JoinResponse> {
    return this.run(() => {
      const { room, player } = this.rooms.manager.join(body?.code, body?.name);
      this.rooms.attach(socket, room, player.id);
      return { code: room.code, playerId: player.id, token: player.token };
    });
  }

  @SubscribeMessage(Events.Resume)
  resume(@ConnectedSocket() socket: Socket, @MessageBody() body: Body): Ack<JoinResponse> {
    return this.run(() => {
      const { room, player } = this.rooms.manager.resume(body?.code, body?.token);
      this.rooms.attach(socket, room, player.id);
      return { code: room.code, playerId: player.id, token: player.token };
    });
  }

  @SubscribeMessage(Events.Leave)
  leave(@ConnectedSocket() socket: Socket): Ack {
    return this.inRoom(socket, (room, me) => {
      this.rooms.detach(socket, false);
      room.leave(me);
    });
  }

  @SubscribeMessage(Events.Ready)
  ready(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return this.inRoom(s, (room, me) => room.setReady(me, !!b?.ready));
  }

  @SubscribeMessage(Events.Config)
  config(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return this.inRoom(s, (room, me) => room.updateConfig(me, b?.config));
  }

  @SubscribeMessage(Events.AddBot)
  addBot(@ConnectedSocket() s: Socket): Ack {
    return this.inRoom(s, (room, me) => void room.addBot(me));
  }

  @SubscribeMessage(Events.Kick)
  kick(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return this.inRoom(s, (room, me) => room.kick(me, String(b?.playerId ?? '')));
  }

  @SubscribeMessage(Events.Start)
  start(@ConnectedSocket() s: Socket): Ack {
    return this.inRoom(s, (room, me) => room.start(me));
  }

  @SubscribeMessage(Events.Skip)
  skip(@ConnectedSocket() s: Socket): Ack {
    return this.inRoom(s, (room, me) => room.skipPhase(me));
  }

  @SubscribeMessage(Events.Rematch)
  rematch(@ConnectedSocket() s: Socket): Ack {
    return this.inRoom(s, (room, me) => room.rematch(me));
  }

  @SubscribeMessage(Events.Move)
  move(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return this.inRoom(s, (room, me) => room.submitMove(me, b?.move));
  }

  @SubscribeMessage(Events.Vote)
  vote(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return this.inRoom(s, (room, me) => room.submitVote(me, b?.option));
  }

  @SubscribeMessage(Events.Chat)
  chat(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return this.inRoom(s, (room, me) => room.sendChat(me, b?.text));
  }

  private inRoom(socket: Socket, fn: (room: Room, playerId: string) => void): Ack {
    return this.run(() => {
      const seat = this.rooms.seatOf(socket);
      if (!seat) throw new RoomError('not_found', 'Join a room first');
      fn(this.rooms.manager.get(seat.code), seat.playerId);
      return null;
    });
  }

  private run<T>(fn: () => T): Ack<T> {
    try {
      return { ok: true, data: fn() };
    } catch (e) {
      if (e instanceof RoomError) return { ok: false, error: e.message, code: e.code };
      this.log.error(e);
      return { ok: false, error: 'Something went wrong' };
    }
  }
}
