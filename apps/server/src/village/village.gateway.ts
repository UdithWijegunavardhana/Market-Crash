import {
  ConnectedSocket,
  MessageBody,
  OnGatewayDisconnect,
  SubscribeMessage,
  WebSocketGateway,
} from '@nestjs/websockets';
import type { Ack } from '@party/engine';
import { type FarmKey, VillageEvents } from '@party/village';
import type { Socket } from 'socket.io';
import { answer } from '../answer';
import { VillageService } from './village.service';

type Body = Record<string, unknown> | undefined;

/** Socket.IO layer for the long-term village. State arrives separately as `village:state` snapshots. */
@WebSocketGateway({ cors: { origin: '*' } })
export class VillageGateway implements OnGatewayDisconnect {
  constructor(private readonly villages: VillageService) {}

  handleDisconnect(socket: Socket) {
    this.villages.close(socket);
  }

  @SubscribeMessage(VillageEvents.Found)
  found(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack<FarmKey> {
    return answer(() => this.villages.found(s, b?.name, b?.friends));
  }

  @SubscribeMessage(VillageEvents.Join)
  join(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack<FarmKey> {
    return answer(() => this.villages.join(s, b?.code, b?.name));
  }

  @SubscribeMessage(VillageEvents.Open)
  open(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.open(s, b?.key, b?.farmId), null));
  }

  @SubscribeMessage(VillageEvents.Close)
  close(@ConnectedSocket() s: Socket): Ack {
    return answer(() => (this.villages.close(s), null));
  }

  @SubscribeMessage(VillageEvents.Plant)
  plant(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.plant(s, b?.plot, b?.crop), null));
  }

  @SubscribeMessage(VillageEvents.Harvest)
  harvest(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.harvest(s, b?.plots), null));
  }

  @SubscribeMessage(VillageEvents.BuyLand)
  buyLand(@ConnectedSocket() s: Socket): Ack {
    return answer(() => (this.villages.buyLand(s), null));
  }

  @SubscribeMessage(VillageEvents.Upgrade)
  upgrade(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.upgrade(s, b?.what), null));
  }

  @SubscribeMessage(VillageEvents.BuyAnimal)
  buyAnimal(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.buyAnimal(s, b?.kind), null));
  }

  @SubscribeMessage(VillageEvents.SellAnimal)
  sellAnimal(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.sellAnimal(s, b?.kind), null));
  }

  @SubscribeMessage(VillageEvents.Collect)
  collect(@ConnectedSocket() s: Socket): Ack {
    return answer(() => (this.villages.collect(s), null));
  }

  @SubscribeMessage(VillageEvents.Sell)
  sell(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.sell(s, b?.crop, b?.crates), null));
  }

  @SubscribeMessage(VillageEvents.LoadCart)
  loadCart(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.loadCart(s, b?.crop, b?.crates), null));
  }

  @SubscribeMessage(VillageEvents.Deliver)
  deliver(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.deliver(s, b?.order), null));
  }

  @SubscribeMessage(VillageEvents.Decline)
  decline(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.decline(s, b?.order), null));
  }

  @SubscribeMessage(VillageEvents.Say)
  say(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.say(s, b?.line, b?.crop), null));
  }

  @SubscribeMessage(VillageEvents.Help)
  help(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.help(s, b?.crop, b?.crates), null));
  }

  @SubscribeMessage(VillageEvents.Offer)
  offer(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.offer(s, b?.to, b?.crop, b?.crates, b?.price), null));
  }

  @SubscribeMessage(VillageEvents.AnswerOffer)
  answerOffer(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.answerOffer(s, b?.offer, b?.accept), null));
  }

  @SubscribeMessage(VillageEvents.TakeBackOffer)
  takeBackOffer(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.takeBackOffer(s, b?.offer), null));
  }

  @SubscribeMessage(VillageEvents.Guess)
  guess(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.guess(s, b?.crop), null));
  }

  @SubscribeMessage(VillageEvents.Water)
  water(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.water(s, b?.farm), null));
  }

  @SubscribeMessage(VillageEvents.Supply)
  supply(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.supply(s, b?.crates), null));
  }

  @SubscribeMessage(VillageEvents.Remove)
  remove(@ConnectedSocket() s: Socket, @MessageBody() b: Body): Ack {
    return answer(() => (this.villages.remove(s, b?.farm), null));
  }
}
