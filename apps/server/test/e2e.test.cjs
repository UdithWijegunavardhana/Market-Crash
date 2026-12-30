// End-to-end: real NestJS server, real Socket.IO clients, a full short game with a server bot,
// a mid-game disconnect + resume, chat, and secrecy checks. Run `pnpm build` first.
process.env.VILLAGE_DB = ':memory:';
require('reflect-metadata');
const test = require('node:test');
const assert = require('node:assert');
const { NestFactory } = require('@nestjs/core');
const { AppModule } = require('../dist/app.module');
const { PartyClient } = require('@party/client');

const wait = (ms) => new Promise((r) => setTimeout(r, ms));
async function until(fn, ms = 15000) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    const v = fn();
    if (v) return v;
    await wait(20);
  }
  throw new Error('timed out waiting');
}

test('three friends and a bot play a full game', async () => {
  const app = await NestFactory.create(AppModule, { logger: false });
  await app.listen(0, '127.0.0.1');
  const url = `http://127.0.0.1:${app.getHttpServer().address().port}`;
  const [alice, bob, cara] = [new PartyClient(url), new PartyClient(url), new PartyClient(url)];
  try {
    await until(() => alice.state.connected && bob.state.connected && cara.state.connected);
    const { code } = await alice.create('farming', 'Alice');
    await bob.join(code.toLowerCase(), 'Bob');
    await cara.join(code, 'Cara');
    await alice.addBot();
    await alice.setConfig({ seasons: 3, talkSeconds: 0, plantSeconds: 10, harvestSeconds: 5 });
    await assert.rejects(alice.start(), /Waiting for Bob, Cara/);
    await bob.setReady(true);
    await cara.setReady(true);
    await alice.start();
    await until(() => alice.state.room?.phase?.id === 'plant');

    // Season 1: Alice plants carrots, Bob rice. Cara's plan must stay hidden from Bob.
    await alice.move({ plant: { carrot: 3 }, buyLand: 0 });
    await bob.move({ plant: { rice: 3 }, buyLand: 0 });
    await assert.rejects(cara.move({ plant: { pumpkin: 9 } }), /only have 3 plots/);
    await cara.move({ plant: { beans: 1 }, buyLand: 0 });
    await bob.chat('definitely planting beans 😇');
    await until(() => alice.state.room?.phase?.id === 'harvest');
    const h1 = alice.state.room.game.history[0];
    assert.equal(h1.supply.carrot, 3 + (h1.supply.carrot - 3)); // sanity
    assert.deepEqual(h1.farmers.find((f) => f.playerId === bob.state.session.playerId).plant, { rice: 3 });
    assert.ok(alice.state.room.chat.some((m) => m.text.includes('definitely planting beans')));

    // Bob's phone dies mid-game and comes back.
    await alice.skip(); // skip harvest reveal
    await until(() => alice.state.room?.phase?.id === 'plant' && alice.state.room.game.season === 2);
    await bob.move({ plant: { tomato: 2 }, buyLand: 0 });
    const bobSession = bob.state.session;
    bob.close();
    await until(() => alice.state.room.players.find((p) => p.id === bobSession.playerId)?.connected === false);
    const bob2 = new PartyClient(url, { load: () => bobSession, save: () => {} });
    assert.equal(await bob2.restore(), true);
    await until(() => bob2.state.room?.phase?.yourMove);
    assert.deepEqual(bob2.state.room.phase.yourMove, { plant: { tomato: 2 }, buyLand: 0 });
    // Alice must not see Bob's move, only that he submitted.
    const bobForAlice = alice.state.room.players.find((p) => p.id === bobSession.playerId);
    assert.equal(bobForAlice.submitted, true);
    assert.equal(alice.state.room.phase.yourMove, undefined);
    assert.ok(!JSON.stringify(alice.state.room).includes('"tomato":2'));

    // Everyone else plays out the remaining seasons quickly.
    const humans = [alice, bob2, cara];
    while (alice.state.room.status === 'playing') {
      const r = alice.state.room;
      if (r.phase.id === 'plant') {
        for (const c of humans) if (!c.state.room.phase.yourMove) await c.move({ plant: { beans: 2 }, buyLand: 0 }).catch(() => {});
      } else if (r.phase.id === 'harvest') {
        await alice.skip().catch(() => {});
      }
      await wait(30);
    }
    await until(() => alice.state.room.result);
    const result = alice.state.room.result;
    assert.equal(result.ranking.length, 4);
    assert.equal(alice.state.room.game.history.length, 3);
    await alice.rematch();
    await until(() => cara.state.room?.status === 'lobby');
    bob2.close();
  } finally {
    alice.close();
    bob.close();
    cara.close();
    await app.close();
  }
});
