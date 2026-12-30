// What farmers in one village do together, over real sockets: talk, trade and help the village.
const test = require('node:test');
const assert = require('node:assert');
const { device, restart, start, stop } = require('./devices.cjs');

const SPEED = '3000';
const FIRST_CROPS = ['beans', 'carrot', 'potato'];

test.beforeEach(async () => {
  process.env.VILLAGE_SPEED = SPEED;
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
  return [ann, bob];
}

async function grow(player) {
  for (const [plot, crop] of FIRST_CROPS.entries()) await player('village:plant', { plot, crop });
  await player.until(() => player.village.farms.find(({ id }) => id === player.village.you).plots.every((plot) => plot));
  const { plots } = player.village.farms.find(({ id }) => id === player.village.you);
  await new Promise((resolve) => setTimeout(resolve, Math.max(...plots.map(({ readyAt }) => readyAt)) - Date.now() + 20));
  await player('village:harvest', { plots: [0, 1, 2] });
  await player.until(() => player.village.own.store.potato);
}

test('neighbours hear each other', async () => {
  const [ann, bob] = await neighbours();
  await ann('village:say', { line: 'bringing', crop: 'potato' });
  await bob.until(() => bob.village.messages.length === 1);
  assert.equal(bob.village.messages[0].text, "I'm bringing potatoes!");
  assert.equal(bob.village.messages[0].farm, ann.farm.farmId);
  await assert.rejects(ann('village:say', { line: 'something else' }), /Unknown message/);
});

test('crates change hands for coins, also after a restart', async () => {
  let [ann, bob] = await neighbours();
  await grow(ann);
  await ann('village:offer', { to: bob.farm.farmId, crop: 'potato', crates: 3, price: 20 });
  await restart();
  const { key } = bob.farm;
  bob = device();
  await bob('village:open', { key });
  await bob.until(() => bob.village?.own.offers.length === 1);
  await bob('village:answerOffer', { offer: bob.village.own.offers[0].id, accept: true });
  await bob.until(() => bob.village.own.store.potato === 3);
  assert.equal(bob.village.own.coins, 80);
  assert.deepEqual(bob.village.own.offers, []);
});

test('everyone is told when somebody helps the village', async () => {
  const [ann, bob] = await neighbours();
  await grow(ann);
  const { crop } = ann.village.goal.wants[0];
  await ann('village:help', { crop, crates: 2 });
  await bob.until(() => bob.village.goal.helpers[ann.farm.farmId] === 2);
  assert.equal(bob.village.goal.wants[0].got, 2);
});

test('neighbours water, guess and supply the town', async () => {
  const [ann, bob] = await neighbours();
  await bob('village:plant', { plot: 0, crop: 'potato' });
  await ann('village:water', { farm: bob.farm.farmId });
  await bob.until(() => bob.village.messages.length === 1);
  assert.equal(bob.village.messages[0].text, 'I watered your plants, Bob!');
  await assert.rejects(ann('village:water', { farm: ann.farm.farmId }), /Choose a neighbour/);
  await ann('village:guess', { crop: 'potato' });
  await assert.rejects(ann('village:guess', { crop: 'gold' }), /Unknown crop/);
  await grow(ann);
  await ann('village:supply', { crates: 1 });
  await bob.until(() => bob.village.townOrder.got === 1);
  assert.equal(bob.village.townOrder.mine, 0);
});
