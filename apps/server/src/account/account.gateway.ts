import { ConnectedSocket, MessageBody, SubscribeMessage, WebSocketGateway } from '@nestjs/websockets';
import type { Ack } from '@party/engine';
import { AccountEvents, type AccountInfo, type FarmKey } from '@party/village';
import type { Socket } from 'socket.io';
import { answer, answerLater } from '../answer';
import { AccountService } from './account.service';

type Body = Record<string, unknown> | undefined;

/** Socket.IO layer for logins. */
@WebSocketGateway({ cors: { origin: '*' } })
export class AccountGateway {
  constructor(private readonly accounts: AccountService) {}

  @SubscribeMessage(AccountEvents.Protect)
  protect(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack<AccountInfo>> {
    return answerLater(() => this.accounts.protect(s, b?.login, b?.password));
  }

  @SubscribeMessage(AccountEvents.SignIn)
  signIn(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack<FarmKey & AccountInfo>> {
    return answerLater(() => this.accounts.signIn(s, b?.login, b?.password));
  }

  @SubscribeMessage(AccountEvents.SignOut)
  signOut(@ConnectedSocket() s: Socket): Ack {
    return answer(() => (this.accounts.signOut(s), null));
  }
}
