import type { GameResult, PlayerId } from './types';

/** Everything a client needs to render a room, already filtered for that viewer. */
export interface RoomSnapshot<G = unknown> {
  code: string;
  gameId: string;
  gameTitle: string;
  status: 'lobby' | 'playing' | 'finished';
  hostId: PlayerId | null;
  you: PlayerId | null;
  /** Server time when the snapshot was made, so clients can correct their clock for countdowns. */
  serverTime: number;
  minPlayers: number;
  maxPlayers: number;
  config: unknown;
  players: PlayerSummary[];
  phase: PhaseSummary | null;
  game: G | null;
  result: GameResult | null;
  chat: ChatMessage[];
}

export interface PlayerSummary {
  id: PlayerId;
  name: string;
  isBot: boolean;
  isHost: boolean;
  ready: boolean;
  connected: boolean;
  /** Left mid-game; a bot plays for them. */
  autopilot: boolean;
  /** Has submitted a move or vote this phase. Never reveals what. */
  submitted: boolean;
}

export interface PhaseSummary {
  seq: number;
  id: string;
  kind: 'secret' | 'vote' | 'timed' | 'end';
  label: string;
  startedAt: number;
  deadline: number | null;
  chat: boolean;
  options?: string[];
  /** Whether the viewer is expected to act in this phase. */
  canAct: boolean;
  yourMove?: unknown;
  yourVote?: string;
}

export interface ChatMessage {
  id: number;
  at: number;
  playerId: PlayerId | null;
  name: string;
  text: string;
  system?: boolean;
}

/** Socket event names shared by server and client. */
export const Events = {
  // client -> server (all use acknowledgements)
  Create: 'room:create',
  Join: 'room:join',
  Resume: 'room:resume',
  Leave: 'room:leave',
  Ready: 'room:ready',
  Config: 'room:config',
  AddBot: 'room:addBot',
  Kick: 'room:kick',
  Start: 'room:start',
  Skip: 'room:skip',
  Rematch: 'room:rematch',
  Move: 'game:move',
  Vote: 'game:vote',
  Chat: 'chat:send',
  // server -> client
  State: 'room:state',
} as const;

export interface CreateRequest { gameId: string; name: string }
export interface JoinRequest { code: string; name: string }
export interface ResumeRequest { code: string; token: string }
export interface JoinResponse { code: string; playerId: PlayerId; token: string }

export type Ack<T = unknown> = { ok: true; data: T } | { ok: false; error: string; code?: string };
