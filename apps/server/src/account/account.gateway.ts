import { ConnectedSocket, MessageBody, OnGatewayDisconnect, SubscribeMessage, WebSocketGateway } from '@nestjs/websockets';
import type { Ack } from '@party/engine';
import { AccountEvents, type Session } from '@party/village';
import type { Socket } from 'socket.io';
import { answer, answerLater } from '../answer';
import { AccountService } from './account.service';
import { Players } from './players';

type Body = Record<string, unknown> | undefined;

/** Socket.IO layer for accounts. Farms, friends and invites arrive separately as `account:state` snapshots. */
@WebSocketGateway({ cors: { origin: '*' } })
export class AccountGateway implements OnGatewayDisconnect {
  constructor(
    private readonly accounts: AccountService,
    private readonly players: Players,
  ) {}

  handleDisconnect(socket: Socket) {
    this.players.detach(socket);
  }

  @SubscribeMessage(AccountEvents.SignUp)
  signUp(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack<Session>> {
    return answerLater(() => this.accounts.signUp(s, b?.login, b?.password, b?.keys));
  }

  @SubscribeMessage(AccountEvents.SignIn)
  signIn(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack<Session>> {
    return answerLater(() => this.accounts.signIn(s, b?.login, b?.password, b?.keys));
  }

  @SubscribeMessage(AccountEvents.Resume)
  resume(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.accounts.resume(s, b?.token), null));
  }

  @SubscribeMessage(AccountEvents.Password)
  password(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack> {
    return answerLater(async () => (await this.accounts.changePassword(s, b?.old, b?.password), null));
  }

  @SubscribeMessage(AccountEvents.Recover)
  recover(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack<Session>> {
    return answerLater(() => this.accounts.recover(s, b?.login, b?.code, b?.password, b?.keys));
  }

  @SubscribeMessage(AccountEvents.NewCode)
  newCode(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Promise<Ack<string>> {
    return answerLater(() => this.accounts.renewCode(s, b?.password));
  }

  @SubscribeMessage(AccountEvents.SignOut)
  signOut(@ConnectedSocket() s: Socket): Ack {
    return answer(() => (this.accounts.signOut(s), null));
  }
}
