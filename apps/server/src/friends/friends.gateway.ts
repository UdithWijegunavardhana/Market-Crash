import { ConnectedSocket, MessageBody, SubscribeMessage, WebSocketGateway } from '@nestjs/websockets';
import type { Ack } from '@party/engine';
import { type FarmKey, FriendEvents } from '@party/village';
import type { Socket } from 'socket.io';
import { answer } from '../answer';
import { FriendsService } from './friends.service';

type Body = Record<string, unknown> | undefined;

/** Socket.IO layer for friends and invites. */
@WebSocketGateway({ cors: { origin: '*' } })
export class FriendsGateway {
  constructor(private readonly friends: FriendsService) {}

  @SubscribeMessage(FriendEvents.Ask)
  ask(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.friends.ask(s, b?.login), null));
  }

  @SubscribeMessage(FriendEvents.Answer)
  answerRequest(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.friends.answer(s, b?.login, b?.accept), null));
  }

  @SubscribeMessage(FriendEvents.Remove)
  remove(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.friends.remove(s, b?.login), null));
  }

  @SubscribeMessage(FriendEvents.Block)
  block(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.friends.block(s, b?.login), null));
  }

  @SubscribeMessage(FriendEvents.Unblock)
  unblock(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.friends.unblock(s, b?.login), null));
  }

  @SubscribeMessage(FriendEvents.Invite)
  invite(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.friends.invite(s, b?.login), null));
  }

  @SubscribeMessage(FriendEvents.AnswerInvite)
  answerInvite(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack<FarmKey | null> {
    return answer(() => this.friends.answerInvite(s, b?.code, b?.accept, b?.name));
  }
}
