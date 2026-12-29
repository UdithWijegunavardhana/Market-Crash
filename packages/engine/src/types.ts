/**
 * Core contracts shared by the room engine, every game module, the server and the app.
 * Nothing in here knows about sockets, NestJS or the Unity client.
 */

export type PlayerId = string;

export interface PlayerInfo {
  id: PlayerId;
  name: string;
  isBot: boolean;
}

/** Deterministic random source. Games must use this instead of Math.random so tests can replay. */
export interface Rng {
  /** Float in [0, 1). */
  next(): number;
  /** Integer in [0, maxExclusive). */
  int(maxExclusive: number): number;
  pick<T>(items: readonly T[]): T;
  shuffle<T>(items: readonly T[]): T[];
}

interface PhaseBase {
  /** Stable id the client uses to choose a screen, e.g. "plant" or "harvest". */
  id: string;
  /** Human readable label, e.g. "Season 3: planting". */
  label: string;
  /** Whether players may chat during this phase. */
  chat?: boolean;
}

/** Players secretly submit a move. Nobody sees other moves until the game reveals them. */
export interface SecretPhase extends PhaseBase {
  kind: 'secret';
  durationMs: number;
  /** Who must act. Defaults to every player. */
  actors?: PlayerId[];
}

/** Players vote for one option. Tallies are hidden until the phase resolves. */
export interface VotePhase extends PhaseBase {
  kind: 'vote';
  durationMs: number;
  options: string[];
  voters?: PlayerId[];
}

/** A timed screen with no input, e.g. a reveal or a discussion. */
export interface TimedPhase extends PhaseBase {
  kind: 'timed';
  durationMs: number;
}

/** Game over. */
export interface EndPhase extends PhaseBase {
  kind: 'end';
}

export type PhaseSpec = SecretPhase | VotePhase | TimedPhase | EndPhase;

export interface PhaseInput<M> {
  /** Secret moves submitted this phase (including bot and timeout defaults). */
  moves: Record<PlayerId, M>;
  /** Votes cast this phase. */
  votes: Record<PlayerId, string>;
}

export interface GameResult {
  /** Best first. */
  ranking: { playerId: PlayerId; score: number }[];
  winners: PlayerId[];
  summary?: string;
}

export type ParseResult<M> = { ok: true; move: M } | { ok: false; error: string };

export interface SetupContext<C> {
  players: PlayerInfo[];
  config: C;
  rng: Rng;
}

/**
 * A game plugs into the engine by implementing this interface.
 * The engine owns time, players, secrecy and networking; the module owns the rules.
 * All functions must be pure apart from the supplied rng, and must not mutate their input state.
 */
export interface GameModule<S = unknown, M = unknown, C = Record<string, unknown>> {
  id: string;
  title: string;
  minPlayers: number;
  maxPlayers: number;
  defaultConfig: C;
  /** Merge an untrusted config patch from the host into a valid config. */
  sanitizeConfig?(current: C, patch: unknown): C;

  setup(ctx: SetupContext<C>): S;
  /** Describe the phase the game is in. */
  phase(state: S): PhaseSpec;
  /** Validate an untrusted move from a player during a secret phase. */
  parseMove(state: S, playerId: PlayerId, raw: unknown): ParseResult<M>;
  /** Close the current phase and return the state for the next one. */
  resolve(state: S, input: PhaseInput<M>, rng: Rng): S;
  /** What one player may see. `viewer` is null for spectators. Never leak other players' secrets here. */
  view(state: S, viewer: PlayerId | null): unknown;
  /** Non-null once the game has ended. */
  result(state: S): GameResult | null;

  /** Move for a bot, or for a player who left mid-game. */
  botMove?(state: S, playerId: PlayerId, rng: Rng): M;
  botVote?(state: S, playerId: PlayerId, options: string[], rng: Rng): string;
  /** Optional bluff line a bot says at the start of a phase. */
  botChat?(state: S, playerId: PlayerId, rng: Rng): string | undefined;
  /** Move used when a human runs out of time. Return undefined to record no move. */
  timeoutMove?(state: S, playerId: PlayerId, rng: Rng): M | undefined;
}

export type AnyGameModule = GameModule<any, any, any>;
