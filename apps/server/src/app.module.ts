import { Module } from '@nestjs/common';
import { AppController } from './app.controller';
import { RoomsGateway } from './rooms/rooms.gateway';
import { RoomsService } from './rooms/rooms.service';

@Module({
  controllers: [AppController],
  providers: [RoomsService, RoomsGateway],
})
export class AppModule {}
