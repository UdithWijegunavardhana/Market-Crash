import { Module } from '@nestjs/common';
import { AccountGateway } from './account/account.gateway';
import { AccountService } from './account/account.service';
import { PlayerStore } from './account/player.store';
import { Players } from './account/players';
import { AppController } from './app.controller';
import { GameDatabase } from './database';
import { FriendsGateway } from './friends/friends.gateway';
import { FriendsService } from './friends/friends.service';
import { FriendsStore } from './friends/friends.store';
import { RoomsGateway } from './rooms/rooms.gateway';
import { RoomsService } from './rooms/rooms.service';
import { VillageGateway } from './village/village.gateway';
import { VillageService } from './village/village.service';
import { VillageStore } from './village/village.store';

@Module({
  controllers: [AppController],
  providers: [
    RoomsService,
    RoomsGateway,
    GameDatabase,
    VillageStore,
    VillageService,
    VillageGateway,
    PlayerStore,
    Players,
    AccountService,
    AccountGateway,
    FriendsStore,
    FriendsService,
    FriendsGateway,
  ],
})
export class AppModule {}
