import { describe, expect, it } from 'vitest';
import { FakeClock, GameRegistry, type GameModule, Room, RoomError, RoomManager } from '../src';

/** Tiny test game: one secret number round, then a vote on who bluffed, then end. */
interface S { stage: 'pick' | 'vote' | 'end'; picks: Record<string, number>; votes: Record<string, string>; players: string[] }
const toyGame: GameModule<S, number, { rounds: number }> = {
  id: 'toy',
  title: 'Toy',
  minPlayers: 2,
  maxPlayers: 4,
  defaultConfig: { rounds: 1 },
  sanitizeConfig: (c, p) => ({ rounds: typeof (p as any)?.rounds === 'number' ? (p as any).rounds : c.rounds }),
  setup: ({ players }) => ({ stage: 'pick', picks: {}, votes: {}, players: players.map((p) => p.id) }),
  phase: (s) =>
    s.stage === 'pick'
      ? { kind: 'secret', id: 'pick', label: 'Pick', durationMs: 10_000, chat: false }
      : s.stage === 'vote'
        ? { kind: 'vote', id: 'vote', label: 'Vote', durationMs: 10_000, options: s.players, chat: true }
        : { kind: 'end', id: 'end', label: 'End' },
  parseMove: (_s, _p, raw) => (typeof raw === 'number' && raw >= 0 && raw <= 9 ? { ok: true, move: raw } : { ok: false, error: '0-9 only' }),
  resolve: (s, input) => (s.stage === 'pick' ? { ...s, stage: 'vote', picks: input.moves } : { ...s, stage: 'end', votes: input.votes }),
  view: (s, viewer) => ({ stage: s.stage, myPick: viewer ? s.picks[viewer] : undefined, revealed: s.stage !== 'pick' ? s.picks : {} }),
  result: (s) => (s.stage === 'end' ? { ranking: s.players.map((id) => ({ playerId: id, score: s.picks[id] ?? 0 })), winners: [] } : null),
  botMove: () => 5,
  timeoutMove: () => 0,
};

const flush = () => new Promise<void>((r) => queueMicrotask(() => r()));

function makeRoom() {
  const clock = new FakeClock();
  const room = new Room('ABCD', toyGame, { clock, seed: 1, botDelayMs: [100, 200] });
  return { clock, room };
}

describe('lobby', () => {
  it('first joiner hosts, names are unique, full rooms reject', () => {
    const { room } = makeRoom();
    const a = room.join('Sam');
    const b = room.join('sam');
    expect(room.hostId).toBe(a.id);
    expect(b.name).toBe('sam 2');
    room.join('C');
    room.join('D');
    expect(() => room.join('E')).toThrow(RoomError);
  });

  it('requires min players and everyone ready', () => {
    const { room } = makeRoom();
    const a = room.join('A');
    expect(() => room.start(a.id)).toThrow(/at least 2/);
    const b = room.join('B');
    expect(() => room.start(b.id)).toThrow(/host/);
    expect(() => room.start(a.id)).toThrow(/Waiting for B/);
    room.setReady(b.id, true);
    room.start(a.id);
    expect(room.status).toBe('playing');
  });

  it('only the host changes config, adds bots and kicks', () => {
    const { room } = makeRoom();
    const a = room.join('A');
    const b = room.join('B');
    expect(() => room.updateConfig(b.id, { rounds: 3 })).toThrow(/host/);
    room.updateConfig(a.id, { rounds: 3 });
    expect(room.config).toEqual({ rounds: 3 });
    const bot = room.addBot(a.id);
    expect(bot.isBot).toBe(true);
    room.kick(a.id, bot.id);
    expect(room.playerList).toHaveLength(2);
  });

  it('passes host on when the host leaves', () => {
    const { room } = makeRoom();
    const a = room.join('A');
    const b = room.join('B');
    room.leave(a.id);
    expect(room.hostId).toBe(b.id);
  });
});

describe('phases', () => {
  it('keeps moves secret, ends early when all moved, then votes', () => {
    const { clock, room } = makeRoom();
    const a = room.join('A');
    const b = room.join('B');
    room.setReady(b.id, true);
    room.start(a.id);
    room.submitMove(a.id, 7);
    expect(room.snapshot(a.id).phase?.yourMove).toBe(7);
    expect(room.snapshot(b.id).phase?.yourMove).toBeUndefined();
    expect(room.snapshot(b.id).players.find((p) => p.id === a.id)?.submitted).toBe(true);
    expect(() => room.submitMove(b.id, 42)).toThrow(/0-9/);
    expect(() => room.sendChat(a.id, 'hi')).toThrow(/closed/);
    room.submitMove(b.id, 3);
    clock.advance(0);
    const snap = room.snapshot(b.id);
    expect(snap.phase?.kind).toBe('vote');
    expect((snap.game as any).revealed).toEqual({ [a.id]: 7, [b.id]: 3 });
    room.sendChat(a.id, 'it was you');
    expect(() => room.submitVote(a.id, 'nobody')).toThrow(/valid/);
    room.submitVote(a.id, b.id);
    room.submitVote(b.id, a.id);
    clock.advance(0);
    expect(room.status).toBe('finished');
    expect(room.snapshot(a.id).result?.ranking).toHaveLength(2);
  });

  it('uses timeout moves for humans and bot moves for bots when time runs out', () => {
    const { clock, room } = makeRoom();
    const a = room.join('A');
    room.addBot(a.id);
    room.start(a.id);
    clock.advance(10_000);
    const view = room.snapshot(a.id).game as any;
    expect(Object.values(view.revealed).sort()).toEqual([0, 5]);
  });

  it('hands a leaver to autopilot and lets them resume', () => {
    const { clock, room } = makeRoom();
    const a = room.join('A');
    const b = room.join('B');
    room.setReady(b.id, true);
    room.start(a.id);
    room.leave(b.id);
    expect(room.getPlayer(b.id)?.autopilot).toBe(true);
    room.submitMove(a.id, 1);
    clock.advance(500);
    expect((room.snapshot(a.id).game as any).revealed[b.id]).toBe(5);
    room.resume(b.token);
    expect(room.getPlayer(b.id)?.autopilot).toBe(false);
    expect(() => room.resume('nope')).toThrow(RoomError);
  });

  it('host can skip a phase and rematch afterwards', () => {
    const { room } = makeRoom();
    const a = room.join('A');
    room.addBot(a.id);
    room.start(a.id);
    room.skipPhase(a.id);
    room.skipPhase(a.id);
    expect(room.status).toBe('finished');
    room.rematch(a.id);
    expect(room.status).toBe('lobby');
    expect(room.playerList).toHaveLength(2);
  });

  it('batches change notifications', async () => {
    const { room } = makeRoom();
    let calls = 0;
    room.onChange(() => calls++);
    room.join('A');
    room.join('B');
    await flush();
    expect(calls).toBe(1);
  });
});

describe('manager', () => {
  it('creates rooms by code, joins case-insensitively, resumes and sweeps idle rooms', () => {
    const clock = new FakeClock();
    const mgr = new RoomManager(new GameRegistry().register(toyGame), { clock, idleMs: 1000 });
    const { room, player } = mgr.create('toy', 'Host');
    expect(room.code).toMatch(/^[A-Z]{4}$/);
    expect(() => mgr.create('nope', 'x')).toThrow(/Unknown game/);
    const { player: p2 } = mgr.join(room.code.toLowerCase(), 'Guest');
    expect(mgr.resume(room.code, p2.token).player.id).toBe(p2.id);
    room.setConnected(player.id, false);
    room.setConnected(p2.id, false);
    clock.advance(2000);
    expect(mgr.sweep()).toEqual([room.code]);
    expect(() => mgr.get(room.code)).toThrow(/No room/);
  });
});
