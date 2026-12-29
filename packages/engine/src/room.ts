import type { Clock } from './clock';
import { RoomError } from './errors';
import type { ChatMessage, PhaseSummary, PlayerSummary, RoomSnapshot } from './protocol';
import { createRng, randomSeed } from './rng';
import type { AnyGameModule, PhaseSpec, PlayerId, PlayerInfo, Rng } from './types';

export interface RoomPlayer {
  id: PlayerId;
  name: string;
  token: string;
  isBot: boolean;
  ready: boolean;
  connected: boolean;
  autopilot: boolean;
  joinedAt: number;
  lastSeen: number;
}

export interface RoomOptions {
  clock: Clock;
  seed?: number;
  /** Delay range for bot actions so they feel human. */
  botDelayMs?: [number, number];
  /** Hook for unique ids (player ids and tokens). */
  makeId?: (kind: 'player' | 'token') => string;
}

const MAX_CHAT = 100;
const MAX_CHAT_LEN = 200;
const MAX_NAME_LEN = 16;
const BOT_NAMES = ['Farmer Ann', 'Old Joe', 'Kamala', 'Ravi', 'Mia', 'Big Tom', 'Nimal', 'Sunny', 'Lena', 'Pradeep'];

let idCounter = 0;
function defaultId(kind: 'player' | 'token') {
  idCounter += 1;
  const rand = Math.random().toString(36).slice(2, 10);
  return kind === 'player' ? `p${idCounter.toString(36)}${rand.slice(0, 4)}` : `${rand}${Math.random().toString(36).slice(2, 10)}`;
}

export function cleanName(raw: unknown): string {
  if (typeof raw !== 'string') throw new RoomError('bad_request', 'Name is required');
  const name = raw.replace(/\s+/g, ' ').trim().slice(0, MAX_NAME_LEN);
  if (!name) throw new RoomError('bad_request', 'Name is required');
  return name;
}

/**
 * One game room. Owns the lobby, the phase timer, secret moves, votes and chat,
 * and delegates every rule decision to the game module.
 */
export class Room {
  readonly createdAt: number;
  status: 'lobby' | 'playing' | 'finished' = 'lobby';
  hostId: PlayerId | null = null;
  config: unknown;

  private players: RoomPlayer[] = [];
  private state: unknown = null;
  private phaseSpec: PhaseSpec | null = null;
  private phaseSeq = 0;
  private phaseStartedAt = 0;
  private phaseDeadline: number | null = null;
  private moves = new Map<PlayerId, unknown>();
  private votes = new Map<PlayerId, string>();
  private chat: ChatMessage[] = [];
  private chatSeq = 0;
  private timers: unknown[] = [];
  private phaseTimer: unknown = null;
  private listeners = new Set<(room: Room) => void>();
  private notifyQueued = false;
  private rng: Rng;
  private readonly clock: Clock;
  private readonly botDelay: [number, number];
  private readonly makeId: (kind: 'player' | 'token') => string;
  lastActivity: number;

  constructor(readonly code: string, readonly game: AnyGameModule, opts: RoomOptions) {
    this.clock = opts.clock;
    this.rng = createRng(opts.seed ?? randomSeed());
    this.botDelay = opts.botDelayMs ?? [800, 3500];
    this.makeId = opts.makeId ?? defaultId;
    this.config = JSON.parse(JSON.stringify(game.defaultConfig));
    this.createdAt = this.clock.now();
    this.lastActivity = this.createdAt;
  }

  // ---------------------------------------------------------------- listeners

  /** Called (batched) after any change. The server uses it to push snapshots. */
  onChange(fn: (room: Room) => void): () => void {
    this.listeners.add(fn);
    return () => this.listeners.delete(fn);
  }

  private changed() {
    this.lastActivity = this.clock.now();
    if (this.notifyQueued) return;
    this.notifyQueued = true;
    queueMicrotask(() => {
      this.notifyQueued = false;
      for (const fn of this.listeners) fn(this);
    });
  }

  // ---------------------------------------------------------------- players

  get playerList(): readonly RoomPlayer[] {
    return this.players;
  }

  getPlayer(id: PlayerId): RoomPlayer | undefined {
    return this.players.find((p) => p.id === id);
  }

  private require(id: PlayerId): RoomPlayer {
    const p = this.getPlayer(id);
    if (!p) throw new RoomError('not_found', 'You are not in this room');
    return p;
  }

  private requireHost(id: PlayerId) {
    this.require(id);
    if (this.hostId !== id) throw new RoomError('not_host', 'Only the host can do that');
  }

  humans(): RoomPlayer[] {
    return this.players.filter((p) => !p.isBot);
  }

  connectedHumans(): RoomPlayer[] {
    return this.players.filter((p) => !p.isBot && p.connected);
  }

  join(rawName: unknown): RoomPlayer {
    if (this.status !== 'lobby') throw new RoomError('bad_state', 'This game has already started');
    if (this.players.length >= this.game.maxPlayers) throw new RoomError('full', 'This room is full');
    const name = this.uniqueName(cleanName(rawName));
    const now = this.clock.now();
    const player: RoomPlayer = {
      id: this.makeId('player'),
      name,
      token: this.makeId('token'),
      isBot: false,
      ready: false,
      connected: true,
      autopilot: false,
      joinedAt: now,
      lastSeen: now,
    };
    this.players.push(player);
    if (!this.hostId) this.hostId = player.id;
    this.system(`${name} joined`);
    this.changed();
    return player;
  }

  resume(token: string): RoomPlayer {
    const p = this.players.find((x) => !x.isBot && x.token === token);
    if (!p) throw new RoomError('not_found', 'Could not rejoin that room');
    p.connected = true;
    p.lastSeen = this.clock.now();
    if (p.autopilot) {
      p.autopilot = false;
      this.system(`${p.name} is back`);
    }
    this.changed();
    return p;
  }

  setConnected(id: PlayerId, connected: boolean) {
    const p = this.getPlayer(id);
    if (!p || p.isBot || p.connected === connected) return;
    p.connected = connected;
    p.lastSeen = this.clock.now();
    if (!connected && this.hostId === id) this.migrateHost();
    this.changed();
  }

  /** Leave for good. In the lobby the seat is freed; mid-game a bot takes over. */
  leave(id: PlayerId) {
    const p = this.getPlayer(id);
    if (!p) return;
    if (this.status === 'lobby') {
      this.players = this.players.filter((x) => x.id !== id);
      this.system(`${p.name} left`);
    } else {
      p.connected = false;
      p.autopilot = true;
      this.system(`${p.name} left. A bot is playing for them.`);
      this.scheduleBotAction(p);
    }
    if (this.hostId === id) this.migrateHost();
    this.changed();
  }

  private migrateHost() {
    const next = this.players.find((p) => !p.isBot && p.connected && !p.autopilot);
    if (next && next.id !== this.hostId) {
      this.hostId = next.id;
      this.system(`${next.name} is now the host`);
    } else if (!next && this.status === 'lobby' && !this.players.some((p) => !p.isBot)) {
      this.hostId = null;
    }
  }

  setReady(id: PlayerId, ready: boolean) {
    const p = this.require(id);
    if (this.status !== 'lobby') throw new RoomError('bad_state', 'The game has already started');
    p.ready = !!ready;
    this.changed();
  }

  addBot(requester: PlayerId): RoomPlayer {
    this.requireHost(requester);
    if (this.status !== 'lobby') throw new RoomError('bad_state', 'Bots can only join in the lobby');
    if (this.players.length >= this.game.maxPlayers) throw new RoomError('full', 'This room is full');
    const used = new Set(this.players.map((p) => p.name));
    const name = BOT_NAMES.find((n) => !used.has(`${n} 🤖`)) ?? `Bot ${this.players.length + 1}`;
    const now = this.clock.now();
    const bot: RoomPlayer = {
      id: this.makeId('player'),
      name: this.uniqueName(`${name} 🤖`),
      token: '',
      isBot: true,
      ready: true,
      connected: true,
      autopilot: false,
      joinedAt: now,
      lastSeen: now,
    };
    this.players.push(bot);
    this.changed();
    return bot;
  }

  kick(requester: PlayerId, target: PlayerId) {
    this.requireHost(requester);
    if (requester === target) throw new RoomError('bad_request', 'You cannot remove yourself');
    if (this.status !== 'lobby') throw new RoomError('bad_state', 'Players can only be removed in the lobby');
    const p = this.require(target);
    this.players = this.players.filter((x) => x.id !== target);
    this.system(`${p.name} was removed`);
    this.changed();
  }

  updateConfig(requester: PlayerId, patch: unknown) {
    this.requireHost(requester);
    if (this.status !== 'lobby') throw new RoomError('bad_state', 'Settings are locked once the game starts');
    this.config = this.game.sanitizeConfig ? this.game.sanitizeConfig(this.config, patch) : this.config;
    this.changed();
  }

  private uniqueName(name: string): string {
    const taken = new Set(this.players.map((p) => p.name.toLowerCase()));
    if (!taken.has(name.toLowerCase())) return name;
    for (let i = 2; ; i++) {
      const candidate = `${name.slice(0, MAX_NAME_LEN - 2)} ${i}`;
      if (!taken.has(candidate.toLowerCase())) return candidate;
    }
  }

  // ---------------------------------------------------------------- game flow

  start(requester: PlayerId) {
    this.requireHost(requester);
    if (this.status === 'playing') throw new RoomError('bad_state', 'The game is already running');
    if (this.players.length < this.game.minPlayers) {
      throw new RoomError('not_ready', `Need at least ${this.game.minPlayers} players (add bots to fill seats)`);
    }
    const waiting = this.players.filter((p) => !p.isBot && p.id !== this.hostId && !p.ready && p.connected);
    if (waiting.length > 0) {
      throw new RoomError('not_ready', `Waiting for ${waiting.map((p) => p.name).join(', ')} to be ready`);
    }
    const infos: PlayerInfo[] = this.players.map((p) => ({ id: p.id, name: p.name, isBot: p.isBot }));
    this.state = this.game.setup({ players: infos, config: this.config, rng: this.rng });
    this.status = 'playing';
    this.system('Game started. Good luck!');
    this.enterPhase();
  }

  /** Back to the lobby with the same players after a finished game. */
  rematch(requester: PlayerId) {
    this.requireHost(requester);
    if (this.status !== 'finished') throw new RoomError('bad_state', 'The game has not finished');
    this.clearTimers();
    // Players who left mid-game free their seat.
    this.players = this.players.filter((p) => !p.autopilot);
    for (const p of this.players) p.ready = p.isBot;
    this.status = 'lobby';
    this.state = null;
    this.phaseSpec = null;
    this.phaseDeadline = null;
    this.moves.clear();
    this.votes.clear();
    this.system('Back in the lobby for a rematch');
    this.changed();
  }

  /** Host shortcut to end the current phase early (handy for testing or impatient tables). */
  skipPhase(requester: PlayerId) {
    this.requireHost(requester);
    if (this.status !== 'playing' || !this.phaseSpec || this.phaseSpec.kind === 'end') {
      throw new RoomError('bad_state', 'Nothing to skip');
    }
    this.endPhase();
  }

  submitMove(playerId: PlayerId, raw: unknown) {
    const p = this.require(playerId);
    const spec = this.phaseSpec;
    if (this.status !== 'playing' || !spec || spec.kind !== 'secret') {
      throw new RoomError('bad_state', 'You cannot move right now');
    }
    if (!this.actorsOf(spec).includes(p.id)) throw new RoomError('not_allowed', 'It is not your turn');
    const parsed = this.game.parseMove(this.state, p.id, raw);
    if (!parsed.ok) throw new RoomError('bad_move', parsed.error);
    this.moves.set(p.id, parsed.move);
    this.changed();
    this.maybeEndEarly();
  }

  submitVote(playerId: PlayerId, option: unknown) {
    const p = this.require(playerId);
    const spec = this.phaseSpec;
    if (this.status !== 'playing' || !spec || spec.kind !== 'vote') {
      throw new RoomError('bad_state', 'There is no vote right now');
    }
    if (!this.votersOf(spec).includes(p.id)) throw new RoomError('not_allowed', 'You cannot vote in this one');
    if (typeof option !== 'string' || !spec.options.includes(option)) {
      throw new RoomError('bad_move', 'Not a valid option');
    }
    this.votes.set(p.id, option);
    this.changed();
    this.maybeEndEarly();
  }

  sendChat(playerId: PlayerId, rawText: unknown) {
    const p = this.require(playerId);
    if (this.status === 'playing' && this.phaseSpec && !this.phaseSpec.chat) {
      throw new RoomError('not_allowed', 'Chat is closed during this phase');
    }
    if (typeof rawText !== 'string') throw new RoomError('bad_request', 'Message is empty');
    const text = rawText.trim().slice(0, MAX_CHAT_LEN);
    if (!text) throw new RoomError('bad_request', 'Message is empty');
    this.pushChat({ playerId: p.id, name: p.name, text });
  }

  private system(text: string) {
    this.pushChat({ playerId: null, name: '', text, system: true });
  }

  private pushChat(msg: Omit<ChatMessage, 'id' | 'at'>) {
    this.chat.push({ ...msg, id: ++this.chatSeq, at: this.clock.now() });
    if (this.chat.length > MAX_CHAT) this.chat.splice(0, this.chat.length - MAX_CHAT);
    this.changed();
  }

  private actorsOf(spec: PhaseSpec): PlayerId[] {
    if (spec.kind === 'secret') return spec.actors ?? this.players.map((p) => p.id);
    return [];
  }

  private votersOf(spec: PhaseSpec): PlayerId[] {
    if (spec.kind === 'vote') return spec.voters ?? this.players.map((p) => p.id);
    return [];
  }

  private enterPhase() {
    this.clearTimers();
    const spec = this.game.phase(this.state);
    this.phaseSpec = spec;
    this.phaseSeq += 1;
    this.phaseStartedAt = this.clock.now();
    this.moves.clear();
    this.votes.clear();

    if (spec.kind === 'end') {
      this.phaseDeadline = null;
      this.status = 'finished';
      const result = this.game.result(this.state);
      if (result?.winners.length) {
        const names = result.winners.map((id) => this.getPlayer(id)?.name ?? '?').join(' & ');
        this.system(`🏆 ${names} won!`);
      }
      this.changed();
      return;
    }

    this.phaseDeadline = this.phaseStartedAt + spec.durationMs;
    const seq = this.phaseSeq;
    this.phaseTimer = this.clock.setTimeout(() => {
      if (seq === this.phaseSeq) this.endPhase();
    }, spec.durationMs);

    for (const p of this.players) {
      if (p.isBot || p.autopilot) this.scheduleBotAction(p);
    }
    this.changed();
  }

  private scheduleBotAction(p: RoomPlayer) {
    const spec = this.phaseSpec;
    if (!spec || this.status !== 'playing') return;
    const seq = this.phaseSeq;
    const [lo, hi] = this.botDelay;
    const delay = lo + this.rng.int(Math.max(1, hi - lo));
    const handle = this.clock.setTimeout(() => {
      if (seq !== this.phaseSeq || this.status !== 'playing') return;
      if (!(p.isBot || p.autopilot)) return;
      try {
        this.botAct(p, spec);
      } catch {
        // A broken bot must never stall a room.
      }
    }, delay);
    this.timers.push(handle);
  }

  private botAct(p: RoomPlayer, spec: PhaseSpec) {
    if (p.isBot && spec.chat && this.game.botChat && this.rng.next() < 0.35) {
      const line = this.game.botChat(this.state, p.id, this.rng);
      if (line) this.pushChat({ playerId: p.id, name: p.name, text: line });
    }
    if (spec.kind === 'secret' && this.game.botMove && this.actorsOf(spec).includes(p.id) && !this.moves.has(p.id)) {
      this.moves.set(p.id, this.game.botMove(this.state, p.id, this.rng));
      this.changed();
      this.maybeEndEarly();
    } else if (spec.kind === 'vote' && this.votersOf(spec).includes(p.id) && !this.votes.has(p.id)) {
      const choice = this.game.botVote ? this.game.botVote(this.state, p.id, spec.options, this.rng) : this.rng.pick(spec.options);
      this.votes.set(p.id, choice);
      this.changed();
      this.maybeEndEarly();
    }
  }

  private maybeEndEarly() {
    const spec = this.phaseSpec;
    if (!spec) return;
    if (spec.kind === 'secret' && this.actorsOf(spec).every((id) => this.moves.has(id))) {
      this.queueEnd();
    } else if (spec.kind === 'vote' && this.votersOf(spec).every((id) => this.votes.has(id))) {
      this.queueEnd();
    }
  }

  /** End on the next tick so the last mover still sees their "submitted" state briefly and acks resolve first. */
  private queueEnd() {
    const seq = this.phaseSeq;
    this.timers.push(
      this.clock.setTimeout(() => {
        if (seq === this.phaseSeq && this.status === 'playing') this.endPhase();
      }, 0),
    );
  }

  private endPhase() {
    const spec = this.phaseSpec;
    if (!spec || spec.kind === 'end') return;
    if (spec.kind === 'secret') {
      for (const id of this.actorsOf(spec)) {
        if (this.moves.has(id)) continue;
        const p = this.getPlayer(id);
        const fallback =
          p && (p.isBot || p.autopilot) && this.game.botMove
            ? this.game.botMove(this.state, id, this.rng)
            : this.game.timeoutMove?.(this.state, id, this.rng);
        if (fallback !== undefined) this.moves.set(id, fallback);
      }
    }
    const input = { moves: Object.fromEntries(this.moves), votes: Object.fromEntries(this.votes) };
    this.state = this.game.resolve(this.state, input, this.rng);
    this.enterPhase();
  }

  private clearTimers() {
    if (this.phaseTimer !== null) this.clock.clearTimeout(this.phaseTimer);
    this.phaseTimer = null;
    for (const t of this.timers) this.clock.clearTimeout(t);
    this.timers = [];
  }

  /** Stop all timers. Call before discarding the room. */
  dispose() {
    this.clearTimers();
    this.listeners.clear();
  }

  // ---------------------------------------------------------------- views

  snapshot(viewer: PlayerId | null): RoomSnapshot {
    const spec = this.phaseSpec;
    const players: PlayerSummary[] = this.players.map((p) => ({
      id: p.id,
      name: p.name,
      isBot: p.isBot,
      isHost: p.id === this.hostId,
      ready: p.ready,
      connected: p.connected,
      autopilot: p.autopilot,
      submitted: this.moves.has(p.id) || this.votes.has(p.id),
    }));
    let phase: PhaseSummary | null = null;
    if (spec && this.status !== 'lobby') {
      const canAct =
        viewer !== null &&
        ((spec.kind === 'secret' && this.actorsOf(spec).includes(viewer)) ||
          (spec.kind === 'vote' && this.votersOf(spec).includes(viewer)));
      phase = {
        seq: this.phaseSeq,
        id: spec.id,
        kind: spec.kind,
        label: spec.label,
        startedAt: this.phaseStartedAt,
        deadline: this.phaseDeadline,
        chat: !!spec.chat,
        options: spec.kind === 'vote' ? spec.options : undefined,
        canAct,
        yourMove: viewer !== null ? this.moves.get(viewer) : undefined,
        yourVote: viewer !== null ? this.votes.get(viewer) : undefined,
      };
    }
    return {
      code: this.code,
      gameId: this.game.id,
      gameTitle: this.game.title,
      status: this.status,
      hostId: this.hostId,
      you: viewer,
      serverTime: this.clock.now(),
      minPlayers: this.game.minPlayers,
      maxPlayers: this.game.maxPlayers,
      config: this.config,
      players,
      phase,
      game: this.state === null ? null : this.game.view(this.state, viewer),
      result: this.state === null ? null : this.game.result(this.state),
      chat: this.chat.slice(-50),
    };
  }
}
