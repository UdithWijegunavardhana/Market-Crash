// The long-term village over real sockets: a farm keeps growing while the player and the server are away.
require('reflect-metadata');
const test = require('node:test');
const assert = require('node:assert');
const { mkdtempSync, readFileSync, rmSync } = require('node:fs');
const { tmpdir } = require('node:os');
const { DatabaseSync } = require('node:sqlite');
const { join } = require('node:path');
const { NestFactory } = require('@nestjs/core');
const { io } = require('socket.io-client');
const { AppModule } = require('../dist/app.module');

const TIMEOUT_MS = 5000;
const sockets = [];

test.afterEach(() => sockets.splice(0).forEach((socket) => socket.close()));

async function startServer() {
  const app = await NestFactory.create(AppModule, { logger: false });
  await app.listen(0);
  return { app, url: `http://127.0.0.1:${app.getHttpServer().address().port}` };
}

function connect(url) {
  const socket = io(url, { transports: ['websocket'], forceNew: true });
  sockets.push(socket);
  const player = { socket, state: null };
  socket.on('village:state', (state) => (player.state = state));
  player.send = async (event, body = {}) => {
    const ack = await socket.timeout(TIMEOUT_MS).emitWithAck(event, body);
    if (!ack.ok) throw new Error(ack.error);
    return ack.data;
  };
  player.me = () => player.state.farms.find((farm) => farm.id === player.state.you);
  player.until = async (check) => {
    const end = Date.now() + TIMEOUT_MS;
    while (!(player.state && check())) {
      if (Date.now() > end) throw new Error('timed out waiting');
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
  };
  return player;
}

test('a friends village refuses to sell before the market, also after a restart', async () => {
  const folder = mkdtempSync(join(tmpdir(), 'village-'));
  process.env.VILLAGE_DB = join(folder, 'village.db');
  process.env.VILLAGE_SPEED = '8000';
  let server = await startServer();
  try {
    const { key } = await connect(server.url).send('village:found', { name: 'Alice', friends: true });
    await server.app.close();
    server = await startServer();
    const alice = connect(server.url);
    await alice.send('village:open', { key });
    await alice.until(() => alice.state.marketOnly);
    await assert.rejects(alice.send('village:sell', { crop: 'beans', crates: 1 }), /market opens/);
  } finally {
    sockets.forEach((socket) => socket.close());
    await server.app.close();
    rmSync(folder, { recursive: true, force: true });
  }
});

test('a market day sells the secret carts of everyone together', async () => {
  const folder = mkdtempSync(join(tmpdir(), 'village-'));
  process.env.VILLAGE_DB = join(folder, 'village.db');
  process.env.VILLAGE_SPEED = '4000';
  const server = await startServer();
  try {
    const alice = connect(server.url);
    const bob = connect(server.url);
    const { code } = await alice.send('village:found', { name: 'Alice' });
    await bob.send('village:join', { code, name: 'Bob' });
    await alice.until(() => alice.state.marketDay.opensAt - Date.now() > 1500);
    await alice.send('village:plant', { plot: 0, crop: 'beans' });
    await alice.until(() => Date.now() > alice.me().plots[0].readyAt);
    await alice.send('village:harvest', { plots: [0] });
    await assert.rejects(alice.send('village:loadCart', { crop: 'beans', crates: 5 }), /fewer than 5/);
    await alice.send('village:loadCart', { crop: 'beans', crates: 4 });
    const coins = alice.state.own.coins;
    assert.deepEqual(alice.state.own.cart, { beans: 4 });
    await bob.until(() => bob.state.farms[0].coming);
    assert.ok(!JSON.stringify([bob.state.own.cart, bob.state.farms, bob.state.marketDay.last]).includes('beans'), 'the load is secret until the market');
    await bob.until(() => bob.state.marketDay.last);
    const [sold] = bob.state.marketDay.last.farms;
    assert.deepEqual(sold.cart, { beans: 4 });
    await alice.until(() => alice.state.own.coins === coins + sold.earned);
    assert.ok(!alice.me().coming);
  } finally {
    sockets.forEach((socket) => socket.close());
    await server.app.close();
    rmSync(folder, { recursive: true, force: true });
  }
});

test('a saved farm keeps growing while everyone is away', async () => {
  const folder = mkdtempSync(join(tmpdir(), 'village-'));
  process.env.VILLAGE_DB = join(folder, 'village.db');
  process.env.VILLAGE_SPEED = '200';
  let server = await startServer();
  try {
    const alice = connect(server.url);
    const bob = connect(server.url);
    await assert.rejects(alice.send('village:plant', { plot: 0, crop: 'beans' }), /Open your farm first/);
    const { code, key } = await alice.send('village:found', { name: 'Alice' });
    assert.match(code, /^[A-Z]{5}$/);
    await assert.rejects(bob.send('village:join', { code: 'ZZZZZ', name: 'Bob' }), /No village/);
    const bobKey = await bob.send('village:join', { code: code.toLowerCase(), name: 'Bob' });
    assert.notEqual(bobKey.key, key);

    await alice.send('village:plant', { plot: 0, crop: 'beans' });
    await alice.send('village:plant', { plot: 2, crop: 'potato' });
    await assert.rejects(alice.send('village:plant', { plot: 1, crop: 'pumpkin' }), /needs level 10/);
    await assert.rejects(alice.send('village:harvest', { plots: [0] }), /not ripe/);
    await bob.until(() => bob.state.farms[0].plots[2] && bob.state.farms[0].online);
    assert.ok(!/"crop":"(beans|potato)"/.test(JSON.stringify(bob.state.farms)), 'crops are never shown to others');
    assert.ok(!JSON.stringify(bob.state).includes(key), 'keys are never shown to others');
    assert.equal(alice.state.own.coins, 100 - 8 - 12);
    assert.deepEqual(alice.state.weather.map((spell) => spell.kind), bob.state.weather.map((spell) => spell.kind), 'the village shares its weather');

    const ripeAt = alice.me().plots[0].readyAt;
    alice.socket.close();
    await bob.until(() => !bob.state.farms[0].online);
    bob.socket.close();
    await server.app.close();
    assert.ok(!readFileSync(process.env.VILLAGE_DB).includes(key), 'only a hash of the key is saved');

    await new Promise((resolve) => setTimeout(resolve, Math.max(0, ripeAt - Date.now())));
    server = await startServer();
    const back = connect(server.url);
    await assert.rejects(back.send('village:open', { key: 'wrong' }), /does not know your farm/);
    await back.send('village:open', { key });
    await back.until(() => true);
    assert.equal(back.state.farms.length, 2);
    assert.ok(back.me().plots[0].readyAt <= back.state.serverTime, 'beans ripened while the server was off');
    await back.send('village:harvest', { plots: [0] });
    await back.until(() => back.state.own.store.beans === 4);
    assert.equal(back.me().plots[0], null);
    assert.equal(back.me().plots[2].crop, 'potato');

    const { storeWorth } = back.state.crops.find((crop) => crop.id === 'beans');
    await back.send('village:sell', { crop: 'beans', crates: 4 });
    await back.until(() => !back.state.own.store.beans);
    assert.equal(back.state.own.coins, 80 + storeWorth, 'pays what it showed');
    await assert.rejects(back.send('village:sell', { crop: 'beans', crates: 1 }), /fewer than 1/);
    await back.send('village:buyLand');
    await back.until(() => back.me().plots.length === 4 && back.state.own.coins === 80 + storeWorth - 70);

    const [order] = back.state.own.orders;
    await assert.rejects(back.send('village:deliver', { order: order.id }), /wants/);
    await back.send('village:decline', { order: order.id });
    await back.until(() => back.state.own.orders[0].id !== order.id);
    back.socket.close();
  } finally {
    await server.app.close();
    delete process.env.VILLAGE_DB;
    delete process.env.VILLAGE_SPEED;
    rmSync(folder, { recursive: true, force: true });
  }
});

test('everyone is told when prices and weather move on, without doing anything', async () => {
  process.env.VILLAGE_DB = ':memory:';
  process.env.VILLAGE_SPEED = '7200';
  const server = await startServer();
  try {
    const alice = connect(server.url);
    await alice.send('village:found', { name: 'Alice' });
    await alice.until(() => true);
    const { from } = alice.state.weather[0];
    await alice.until(() => alice.state.weather[0].from > from);
    const [current] = alice.state.weather;
    assert.equal(new Set(alice.state.crops.map((crop) => crop.id)).size, 12);
    assert.ok(current.from <= alice.state.serverTime && alice.state.serverTime < current.until);
    alice.socket.close();
  } finally {
    await server.app.close();
    delete process.env.VILLAGE_DB;
    delete process.env.VILLAGE_SPEED;
  }
});

test('wealth is saved and shown to the neighbours', async () => {
  const folder = mkdtempSync(join(tmpdir(), 'village-'));
  process.env.VILLAGE_DB = join(folder, 'village.db');
  let server = await startServer();
  try {
    const alice = connect(server.url);
    const { code, key } = await alice.send('village:found', { name: 'Alice' });
    await assert.rejects(alice.send('village:upgrade', { what: 'house' }), /You need 308 coins/);
    await assert.rejects(alice.send('village:buyAnimal', { kind: 'hen' }), /need a barn/);
    await assert.rejects(alice.send('village:sellAnimal', { kind: 'hen' }), /no hen/);
    await assert.rejects(alice.send('village:collect'), /nothing ready/);
    alice.socket.close();
    await server.app.close();

    const db = new DatabaseSync(process.env.VILLAGE_DB);
    const { state } = db.prepare('SELECT state FROM villages WHERE code = ?').get(code);
    db.prepare('UPDATE villages SET state = ? WHERE code = ?').run(state.replace('"coins":100', '"coins":2000'), code);
    db.close();

    server = await startServer();
    const back = connect(server.url);
    const bob = connect(server.url);
    await back.send('village:open', { key });
    await back.send('village:upgrade', { what: 'house' });
    await back.send('village:upgrade', { what: 'barn' });
    await back.send('village:buyAnimal', { kind: 'cow' });
    await bob.send('village:join', { code, name: 'Bob' });
    await bob.until(() => true);
    const [estate] = bob.state.farms.map((farm) => farm.estate);
    assert.deepEqual([estate.house, estate.barn, estate.animals.map((animal) => animal.kind)], [2, 1, ['cow']]);
    assert.equal(back.state.own.coins, 2000 - 300 - 250 - 450);
    assert.equal(bob.state.farms[0].coins, undefined, 'coins are private');
  } finally {
    await server.app.close();
    delete process.env.VILLAGE_DB;
    rmSync(folder, { recursive: true, force: true });
  }
});
