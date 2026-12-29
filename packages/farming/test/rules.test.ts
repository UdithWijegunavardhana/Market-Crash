import { createRng, FakeClock, Room } from '@party/engine';
import { describe, expect, it } from 'vitest';
import farmingGame, {
  computePrices,
  CROP_IDS,
  type CropId,
  type FarmingState,
  type FarmingView,
  MIN_PRICE_FACTOR,
  resolveHarvest,
  setupFarm,
  START_MONEY,
  validatePlant,
  DEFAULT_CONFIG,
} from '../src';

const zeroSupply = () => Object.fromEntries(CROP_IDS.map((c) => [c, 0])) as Record<CropId, number>;

describe('prices', () => {
  it('pays base price when supply matches expectation', () => {
    const supply = Object.fromEntries(CROP_IDS.map((c) => [c, 2])) as Record<CropId, number>;
    const prices = computePrices(supply, 12, [null]);
    expect(prices.carrot).toBe(24);
    expect(prices.pumpkin).toBe(80);
  });

  it('crashes a crowded crop and rewards a rare one', () => {
    const supply = { ...zeroSupply(), carrot: 10, rice: 1 };
    const prices = computePrices(supply, 12, [null]);
    expect(prices.carrot).toBe(Math.round(24 * MIN_PRICE_FACTOR));
    expect(prices.rice).toBe(Math.round(34 * 2));
  });

  it('applies event price factors to the named crop only', () => {
    const supply = Object.fromEntries(CROP_IDS.map((c) => [c, 2])) as Record<CropId, number>;
    const prices = computePrices(supply, 12, [{ kind: 'festival', crop: 'rice', title: '', description: '', priceFactor: 1.5 }]);
    expect(prices.rice).toBe(51);
    expect(prices.beans).toBe(18);
  });
});

describe('moves', () => {
  const farmer = { id: 'a', name: 'A', isBot: false, money: 100, plots: 3, style: 'safe' as const };

  it('accepts a valid split', () => {
    expect(validatePlant(farmer, { plant: { carrot: 2, rice: 1 }, buyLand: 0 })).toEqual({
      ok: true,
      move: { plant: { carrot: 2, rice: 1 }, buyLand: 0 },
    });
  });

  it('rejects too many plots, unknown crops, overspending and junk', () => {
    expect(validatePlant(farmer, { plant: { carrot: 4 } }).ok).toBe(false);
    expect(validatePlant(farmer, { plant: { mango: 1 } }).ok).toBe(false);
    expect(validatePlant(farmer, { plant: { pumpkin: 3 }, buyLand: 1 }).ok).toBe(false);
    expect(validatePlant(farmer, { plant: { carrot: 1.5 } }).ok).toBe(false);
    expect(validatePlant(farmer, 'carrot').ok).toBe(false);
  });
});

describe('harvest', () => {
  it('pays out, buys land and records public history', () => {
    const rng = createRng(1);
    let s: FarmingState = setupFarm(
      [
        { id: 'a', name: 'A', isBot: false },
        { id: 'b', name: 'B', isBot: false },
      ],
      { ...DEFAULT_CONFIG, talkSeconds: 0 },
      rng,
    );
    expect(s.stage).toBe('plant');
    s = resolveHarvest(s, { a: { plant: { rice: 2 }, buyLand: 1 }, b: { plant: { carrot: 3 }, buyLand: 0 } }, createRng(2));
    const a = s.farmers.find((f) => f.id === 'a')!;
    const report = s.history[0];
    expect(a.plots).toBe(4);
    const ra = report.farmers.find((f) => f.playerId === 'a')!;
    expect(ra.seedCost).toBe(30);
    expect(ra.landCost).toBe(70);
    expect(a.money).toBe(Math.max(25, START_MONEY - 30 - 70 + ra.revenue));
    expect(report.supply.rice).toBe(2);
  });
});

describe('full game through the engine', () => {
  it('plays 10 seasons with bots and hides other players\' moves', async () => {
    const clock = new FakeClock();
    const room = new Room('TEST', farmingGame, { clock, seed: 42, botDelayMs: [100, 500] });
    const host = room.join('Host');
    const friend = room.join('Friend');
    room.addBot(host.id);
    room.addBot(host.id);
    room.setReady(friend.id, true);
    room.start(host.id);

    let seasons = 0;
    while (room.status === 'playing') {
      const snap = room.snapshot(host.id);
      const view = snap.game as FarmingView;
      if (snap.phase?.id === 'plant' && !snap.phase.yourMove) {
        room.submitMove(host.id, { plant: { beans: Math.min(view.me!.plots, Math.floor(view.me!.money / 8)) }, buyLand: 0 });
        // Friend's view must not reveal the host's plan.
        const friendSnap = room.snapshot(friend.id);
        expect(friendSnap.phase?.yourMove).toBeUndefined();
        expect(JSON.stringify(friendSnap.game)).not.toContain(`"season":${view.season},"prices"`);
        expect(friendSnap.players.find((p) => p.id === host.id)?.submitted).toBe(true);
        seasons++;
      }
      clock.advance(1000);
    }
    expect(seasons).toBe(10);
    const final = room.snapshot(friend.id);
    expect(final.status).toBe('finished');
    expect(final.result?.ranking).toHaveLength(4);
    expect((final.game as FarmingView).history).toHaveLength(10);
    // Friend timed out every season: fields left fallow, but the grant floor kept them in the game.
    const friendRow = (final.game as FarmingView).history[0].farmers.find((f) => f.playerId === friend.id)!;
    expect(friendRow.seedCost).toBe(0);
  });
});
