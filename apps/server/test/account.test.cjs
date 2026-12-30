// Logins over real sockets: the same farm on several devices, and nobody else's.
require('reflect-metadata');
const test = require('node:test');
const assert = require('node:assert');
const { mkdtempSync, readFileSync, rmSync } = require('node:fs');
const { tmpdir } = require('node:os');
const { join } = require('node:path');
const { NestFactory } = require('@nestjs/core');
const { io } = require('socket.io-client');
const { AppModule } = require('../dist/app.module');

const TIMEOUT_MS = 5000;
const PASSWORD = 'rain on the barn';
const sockets = [];
let app;
let folder;

test.beforeEach(async () => {
  folder = mkdtempSync(join(tmpdir(), 'account-'));
  process.env.VILLAGE_DB = join(folder, 'village.db');
  app = await NestFactory.create(AppModule, { logger: false });
  await app.listen(0);
});

test.afterEach(async () => {
  sockets.splice(0).forEach((socket) => socket.close());
  await app.close();
  delete process.env.VILLAGE_DB;
  rmSync(folder, { recursive: true, force: true });
});

function device() {
  const socket = io(`http://127.0.0.1:${app.getHttpServer().address().port}`, { transports: ['websocket'], forceNew: true });
  sockets.push(socket);
  return async (event, body = {}) => {
    const ack = await socket.timeout(TIMEOUT_MS).emitWithAck(event, body);
    if (!ack.ok) throw new Error(ack.error);
    return ack.data;
  };
}

test('a login opens the same farm on another device', async () => {
  const phone = device();
  const tablet = device();
  await assert.rejects(phone('account:protect', { login: 'ann', password: PASSWORD }), /Open your farm first/);
  const farm = await phone('village:found', { name: 'Ann' });
  assert.deepEqual(await phone('village:open', { key: farm.key }), { login: null });
  await assert.rejects(phone('account:signOut'), /Set a login first/);
  await assert.rejects(phone('account:protect', { login: 'a!', password: PASSWORD }), /3 to 20/);
  await assert.rejects(phone('account:protect', { login: 'ann', password: 'short' }), /at least 8/);
  assert.deepEqual(await phone('account:protect', { login: ' Ann ', password: PASSWORD }), { login: 'ann' });

  const second = await tablet('account:signIn', { login: 'ANN', password: PASSWORD });
  assert.equal(second.farmId, farm.farmId);
  assert.equal(second.login, 'ann');
  assert.notEqual(second.key, farm.key);
  await tablet('village:plant', { plot: 0, crop: 'beans' });
  assert.deepEqual(await phone('village:open', { key: farm.key }), { login: 'ann' });

  await tablet('account:signOut');
  await assert.rejects(tablet('village:plant', { plot: 1, crop: 'beans' }), /Open your farm first/);
  await assert.rejects(tablet('village:open', { key: second.key }), /does not know/);
  const saved = readFileSync(process.env.VILLAGE_DB, 'latin1') + readFileSync(`${process.env.VILLAGE_DB}-wal`, 'latin1');
  assert.ok(!saved.includes(PASSWORD), 'the password is never saved');
});

test('a login belongs to one farm', async () => {
  const ann = device();
  const bob = device();
  await ann('village:found', { name: 'Ann' });
  await bob('village:found', { name: 'Bob' });
  await ann('account:protect', { login: 'farmer', password: PASSWORD });
  await assert.rejects(bob('account:protect', { login: 'Farmer', password: PASSWORD }), /Someone else/);
  await assert.rejects(ann('account:protect', { login: 'other', password: PASSWORD }), /already has the login farmer/);
});

test('a new password signs out the other devices', async () => {
  const phone = device();
  const lost = device();
  const farm = await phone('village:found', { name: 'Ann' });
  await phone('account:protect', { login: 'ann', password: PASSWORD });
  const { key } = await lost('account:signIn', { login: 'ann', password: PASSWORD });
  await phone('account:protect', { login: 'ann', password: 'a better password' });
  await assert.rejects(lost('village:plant', { plot: 0, crop: 'beans' }), /Open your farm first/);
  await assert.rejects(lost('village:open', { key }), /does not know/);
  await assert.rejects(lost('account:signIn', { login: 'ann', password: PASSWORD }), /Wrong login or password/);
  await phone('village:open', { key: farm.key });
});

test('guessing passwords is stopped', async () => {
  const ann = device();
  const thief = device();
  await ann('village:found', { name: 'Ann' });
  await ann('account:protect', { login: 'ann', password: PASSWORD });
  await assert.rejects(thief('account:signIn', { login: 'nobody', password: PASSWORD }), /Wrong login or password/);
  const guesses = await Promise.allSettled(Array.from({ length: 8 }, (_, i) => thief('account:signIn', { login: 'ann', password: `guess number ${i}` })));
  assert.equal(guesses.filter((guess) => /Wrong login/.test(guess.reason)).length, 5);
  assert.equal(guesses.filter((guess) => /Too many tries/.test(guess.reason)).length, 3);
  await assert.rejects(thief('account:signIn', { login: 'ann', password: PASSWORD }), /Too many tries/);
});
