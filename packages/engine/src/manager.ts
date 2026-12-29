import type { Clock } from './clock';
import { RoomError } from './errors';
import { Room, type RoomOptions, type RoomPlayer } from './room';
import type { AnyGameModule } from './types';

// No I, O, 0 or 1 so codes are easy to read out loud.
const CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ';

export interface RoomManagerOptions {
  clock: Clock;
  codeLength?: number;
  /** Rooms with no connected humans are closed after this long. */
  idleMs?: number;
  roomOptions?: Partial<Omit<RoomOptions, 'clock'>>;
}

export class GameRegistry {
  private games = new Map<string, AnyGameModule>();

  register(game: AnyGameModule): this {
    if (this.games.has(game.id)) throw new Error(`Game ${game.id} is already registered`);
    this.games.set(game.id, game);
    return this;
  }

  get(id: string): AnyGameModule | undefined {
    return this.games.get(id);
  }

  list(): { id: string; title: string; minPlayers: number; maxPlayers: number }[] {
    return [...this.games.values()].map(({ id, title, minPlayers, maxPlayers }) => ({ id, title, minPlayers, maxPlayers }));
  }
}

/** Owns all rooms in this process: creation by join code, lookup and idle cleanup. */
export class RoomManager {
  private rooms = new Map<string, Room>();
  private readonly clock: Clock;
  private readonly codeLength: number;
  private readonly idleMs: number;

  constructor(readonly registry: GameRegistry, private readonly opts: RoomManagerOptions) {
    this.clock = opts.clock;
    this.codeLength = opts.codeLength ?? 4;
    this.idleMs = opts.idleMs ?? 10 * 60_000;
  }

  create(gameId: unknown, hostName: unknown): { room: Room; player: RoomPlayer } {
    const game = typeof gameId === 'string' ? this.registry.get(gameId) : undefined;
    if (!game) throw new RoomError('not_found', 'Unknown game');
    const code = this.newCode();
    const room = new Room(code, game, { ...this.opts.roomOptions, clock: this.clock });
    this.rooms.set(code, room);
    try {
      const player = room.join(hostName);
      return { room, player };
    } catch (e) {
      this.rooms.delete(code);
      room.dispose();
      throw e;
    }
  }

  get(code: unknown): Room {
    const room = typeof code === 'string' ? this.rooms.get(code.trim().toUpperCase()) : undefined;
    if (!room) throw new RoomError('not_found', 'No room with that code');
    return room;
  }

  join(code: unknown, name: unknown): { room: Room; player: RoomPlayer } {
    const room = this.get(code);
    return { room, player: room.join(name) };
  }

  resume(code: unknown, token: unknown): { room: Room; player: RoomPlayer } {
    if (typeof token !== 'string' || !token) throw new RoomError('bad_request', 'Missing token');
    const room = this.get(code);
    return { room, player: room.resume(token) };
  }

  /** Close idle rooms. Call on an interval. Returns closed codes. */
  sweep(): string[] {
    const now = this.clock.now();
    const closed: string[] = [];
    for (const [code, room] of this.rooms) {
      const anyoneHere = room.connectedHumans().length > 0;
      if (!anyoneHere && now - room.lastActivity > this.idleMs) {
        room.dispose();
        this.rooms.delete(code);
        closed.push(code);
      }
    }
    return closed;
  }

  get size() {
    return this.rooms.size;
  }

  private newCode(): string {
    for (let attempt = 0; attempt < 1000; attempt++) {
      let code = '';
      for (let i = 0; i < this.codeLength; i++) code += CODE_ALPHABET[Math.floor(Math.random() * CODE_ALPHABET.length)];
      if (!this.rooms.has(code)) return code;
    }
    throw new Error('Could not allocate a room code');
  }
}
