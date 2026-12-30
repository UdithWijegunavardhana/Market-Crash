import { Module } from '@nestjs/common';
import { AccountGateway } from './account/account.gateway';
import { AccountService } from './account/account.service';
import { AppController } from './app.controller';
import { RoomsGateway } from './rooms/rooms.gateway';
import { RoomsService } from './rooms/rooms.service';
import { VillageGateway } from './village/village.gateway';
import { VillageService } from './village/village.service';
import { VillageStore } from './village/village.store';

@Module({
  controllers: [AppController],
  providers: [RoomsService, RoomsGateway, VillageStore, VillageService, VillageGateway, AccountService, AccountGateway],
})
export class AppModule {}
