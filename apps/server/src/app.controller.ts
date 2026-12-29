import { Controller, Get } from '@nestjs/common';
import { RoomsService } from './rooms/rooms.service';

@Controller()
export class AppController {
  constructor(private readonly rooms: RoomsService) {}

  @Get('health')
  health() {
    return { ok: true, rooms: this.rooms.manager.size };
  }

  @Get('games')
  games() {
    return this.rooms.manager.registry.list();
  }
}
