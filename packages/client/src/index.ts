import {
  type Ack,
  Events,
  type JoinResponse,
  type PlayerId,
  type RoomSnapshot,
} from '@party/engine';
import { io, type Socket } from 'socket.io-client';

export interface Session {
  code: string;
  playerId: PlayerId;
  token: string;
}

/** Optional persistence so a player can rejoin after the app restarts (e.g. AsyncStorage). */
export interface SessionStore {
  load(): Promise<Session | null> | Session | null;
  save(session: Session | null): Promise<void> | void;
}

export interface ClientState {
  connected: boolean;
  session: Session | null;
  room: RoomSnapshot | null;
  /** serverTime - localTime, for countdowns. */
  clockOffset: number;
}

export class ActionError extends Error {
  constructor(message: string, readonly code?: string) {
    super(message);
  }
}

/**
 * Talks to the party server. Framework-free so it works in Node (tests, bots) and the browser. The Unity client mirrors it in C#.
 */
export class PartyClient {
  private socket: Socket;
  private listeners = new Set<(s: ClientState) => void>();
  state: ClientState = { connected: false, session: null, room: null, clockOffset: 0 };

  constructor(readonly url: string, private readonly store?: SessionStore) {
    this.socket = io(url, { transports: ['websocket'], reconnection: true, reconnectionDelayMax: 3000 });
    this.socket.on('connect', () => {
      this.set({ connected: true });
      // Rejoin our seat after any reconnect (network blip, app resumed from background).
      if (this.state.session) this.resume().catch(() => this.forget());
    });
    this.socket.on('disconnect', () => this.set({ connected: false }));
    this.socket.on(Events.State, (room: RoomSnapshot) => {
      this.set({ room, clockOffset: room.serverTime - Date.now() });
    });
  }

  /** Load a saved session and try to rejoin it. Resolves true when back in a room. */
  async restore(): Promise<boolean> {
    const saved = await this.store?.load();
    if (!saved) return false;
    this.set({ session: saved });
    try {
      await this.resume();
      return true;
    } catch {
      await this.forget();
      return false;
    }
  }

  subscribe(fn: (s: ClientState) => void): () => void {
    this.listeners.add(fn);
    fn(this.state);
    return () => this.listeners.delete(fn);
  }

  /** Server-corrected now, for countdowns. */
  now() {
    return Date.now() + this.state.clockOffset;
  }

  async create(gameId: string, name: string) {
    return this.enter(await this.call<JoinResponse>(Events.Create, { gameId, name }));
  }
  async join(code: string, name: string) {
    return this.enter(await this.call<JoinResponse>(Events.Join, { code, name }));
  }
  async resume() {
    const s = this.state.session;
    if (!s) throw new ActionError('Nothing to resume');
    return this.enter(await this.call<JoinResponse>(Events.Resume, { code: s.code, token: s.token }));
  }
  async leave() {
    try {
      await this.call(Events.Leave, {});
    } finally {
      await this.forget();
    }
  }
  setReady = (ready: boolean) => this.call(Events.Ready, { ready });
  setConfig = (config: unknown) => this.call(Events.Config, { config });
  addBot = () => this.call(Events.AddBot, {});
  kick = (playerId: PlayerId) => this.call(Events.Kick, { playerId });
  start = () => this.call(Events.Start, {});
  skip = () => this.call(Events.Skip, {});
  rematch = () => this.call(Events.Rematch, {});
  move = (move: unknown) => this.call(Events.Move, { move });
  vote = (option: string) => this.call(Events.Vote, { option });
  chat = (text: string) => this.call(Events.Chat, { text });

  close() {
    this.socket.close();
  }

  private async enter(res: JoinResponse) {
    const session: Session = { code: res.code, playerId: res.playerId, token: res.token };
    this.set({ session });
    await this.store?.save(session);
    return session;
  }

  private async forget() {
    this.set({ session: null, room: null });
    await this.store?.save(null);
  }

  private call<T = unknown>(event: string, payload: unknown): Promise<T> {
    return new Promise((resolve, reject) => {
      this.socket
        .timeout(8000)
        .emit(event, payload, (err: Error | null, ack: Ack<T>) => {
          if (err) return reject(new ActionError('The server did not answer. Check your connection.'));
          if (ack.ok) resolve(ack.data);
          else reject(new ActionError(ack.error, ack.code));
        });
    });
  }

  private set(patch: Partial<ClientState>) {
    this.state = { ...this.state, ...patch };
    for (const fn of this.listeners) fn(this.state);
  }
}
