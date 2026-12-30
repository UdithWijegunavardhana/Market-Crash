// Real devices for tests of accounts and friends: a server with its own database for every test.
require('reflect-metadata');
const { mkdtempSync, rmSync } = require('node:fs');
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

async function start(prepare = () => {}) {
  folder = mkdtempSync(join(tmpdir(), 'account-'));
  process.env.VILLAGE_DB = join(folder, 'village.db');
  prepare(process.env.VILLAGE_DB);
  await listen();
}

async function listen() {
  app = await NestFactory.create(AppModule, { logger: false });
  await app.listen(0, '127.0.0.1');
}

async function restart() {
  sockets.splice(0).forEach((socket) => socket.close());
  await app.close();
  await listen();
}

async function stop() {
  sockets.splice(0).forEach((socket) => socket.close());
  await app.close();
  delete process.env.VILLAGE_DB;
  rmSync(folder, { recursive: true, force: true });
}

/** Sends events, and keeps the newest snapshots in `me` and `village`. */
function device() {
  const socket = io(`http://127.0.0.1:${app.getHttpServer().address().port}`, { transports: ['websocket'], forceNew: true });
  sockets.push(socket);
  const send = async (event, body = {}) => {
    const ack = await socket.timeout(TIMEOUT_MS).emitWithAck(event, body);
    if (!ack.ok) throw new Error(ack.error);
    return ack.data;
  };
  send.me = undefined;
  socket.on('account:state', (state) => (send.me = state));
  socket.on('village:state', (state) => (send.village = state));
  send.close = () => socket.close();
  send.until = async (check) => {
    const end = Date.now() + TIMEOUT_MS;
    while (!check()) {
      if (Date.now() > end) throw new Error(`timed out waiting for ${check}`);
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
  };
  return send;
}

async function signedUp(login) {
  const player = device();
  player.session = await player('account:signUp', { login, password: PASSWORD });
  return player;
}

module.exports = { PASSWORD, device, restart, signedUp, start, stop };
