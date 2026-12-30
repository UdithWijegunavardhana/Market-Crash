// Secret deals, the shopkeeper, the shared field and profiles, over real sockets.
const test = require('node:test');
const assert = require('node:assert');
const { device, start, stop } = require('./devices.cjs');

const QUIET_MS = 2000;

test.beforeEach(async () => {
  process.env.VILLAGE_SPEED = '3000';
  await start();
});
test.afterEach(async () => {
  await stop();
  delete process.env.VILLAGE_SPEED;
});

async function neighbours() {
  const [ann, bob] = [device(), device()];
  ann.farm = await ann('village:found', { name: 'Ann', friends: true });
  bob.farm = await bob('village:join', { code: ann.farm.code, name: 'Bob' });
  await ann.until(() => ann.village?.farms.length === 2);
  await bob.until(() => bob.village);
  await untilMarketIsFar(ann);
  return [ann, bob];
}

/** A market in the middle of a test would end deals and empty carts. */
async function untilMarketIsFar(player) {
  const { opensAt } = player.village.marketDay;
  if (opensAt - Date.now() < QUIET_MS) await player.until(() => player.village.marketDay.opensAt > opensAt);
}

const plotsOf = ({ village }) => village.farms.find(({ id }) => id === village.you).plots;

async function growPotato(player) {
  await player('village:plant', { plot: 0, crop: 'potato' });
  await player.until(() => plotsOf(player)[0]);
  await new Promise((resolve) => setTimeout(resolve, plotsOf(player)[0].readyAt - Date.now() + 20));
  await player('village:harvest', { plots: [0] });
  await player.until(() => player.village.own.store.potato >= 3);
}

test('a deal stays between two farmers until the market tells', async () => {
  const [ann, bob] = await neighbours();
  await ann('village:proposeDeal', { to: bob.farm.farmId, gives: { kind: 'avoid', crop: 'potato' }, wants: { kind: 'bring', crop: 'rice' } });
  await bob.until(() => bob.village.own.deals.length === 1);
  await assert.rejects(ann('village:proposeDeal', { to: bob.farm.farmId, gives: null, wants: 'rice' }), /already/);
  await bob('village:answerDeal', { deal: bob.village.own.deals[0].id, accept: true });
  await ann.until(() => ann.village.dealsDone);
  assert.deepEqual(ann.village.dealsDone.vows.map(({ kept }) => kept), [true, false]);
  assert.equal(ann.village.farms.find(({ id }) => id === bob.farm.farmId).broken, 1);
});

test('crates go to the cold store, the cart and the shopkeeper', async () => {
  const [ann, bob] = await neighbours();
  await growPotato(ann);
  await ann('village:cool', { crop: 'potato', crates: 1 });
  await ann.until(() => ann.village.own.cold.potato === 1);
  await ann('village:cool', { crop: 'potato', crates: 1, back: true });
  await ann('village:loadCart', { crop: 'potato', crates: 2 });
  await ann('village:haggle', { crop: 'potato' });
  await ann.until(() => ann.village.own.haggle?.state === 'open' || ann.village.marketDay.last);
  await bob('village:spy', { farm: ann.farm.farmId });
  await bob.until(() => bob.village.own.hints.length === 1 || bob.village.own.coins === 85);
  await assert.rejects(bob('village:askPrice', { price: 5 }), /not here/);
});

test('the field belongs to everybody', async () => {
  const [ann, bob] = await neighbours();
  await ann('village:plantRow', { crop: 'potato' });
  await bob.until(() => bob.village.field.rows === 1);
  await bob('village:waterField');
  await bob.until(() => bob.village.field.shares[bob.farm.farmId] > 0);
  await new Promise((resolve) => setTimeout(resolve, bob.village.field.readyAt - Date.now() + 20));
  await bob('village:harvestField');
  await ann.until(() => ann.village.own.store.potato >= 3);
  await assert.rejects(ann('village:wear', { title: 'field', hat: null }), /not earned/);
  await ann('village:wear', { title: null, hat: 'straw' });
  await bob.until(() => bob.village.farms[0].hat === 'straw');
});

test('nothing happens at the wrong time or for the wrong farmer', async () => {
  const [ann, bob] = await neighbours();
  const { mayor } = ann.village.jobs;
  const other = mayor === ann.farm.farmId ? bob : ann;
  await assert.rejects(other('village:chooseWanted', { crop: 'beans' }), /Only the mayor/);
  await assert.rejects(ann('village:harvestField'), /Nothing is planted/);
  for (const [event, body] of [['village:bringFood', { crop: 'potato', crates: 1 }], ['village:vote', { farm: bob.farm.farmId }]]) {
    if (!ann.village.festival.isOn) await assert.rejects(ann(event, body), /no festival/);
  }
});
