// Accounts over real sockets: one player, all their farms, several devices.
const test = require('node:test');
const assert = require('node:assert');
const { readFileSync } = require('node:fs');
const { DatabaseSync } = require('node:sqlite');
const { PASSWORD, device, restart, signedUp, start, stop } = require('./devices.cjs');

test.afterEach(stop);

test('an account takes over the farms of the device and opens them anywhere', async () => {
  await start();
  const phone = device();
  const own = await phone('village:found', { name: 'Ann' });
  const shared = await phone('village:found', { name: 'Ann', friends: true });
  await assert.rejects(phone('account:signUp', { login: 'a!', password: PASSWORD }), /3 to 20/);
  await assert.rejects(phone('account:signUp', { login: 'ann', password: 'short' }), /at least 8/);
  const session = await phone('account:signUp', { login: ' Ann ', password: PASSWORD, keys: [own.key, shared.key, 'nonsense', 7] });
  assert.equal(session.login, 'ann');
  assert.deepEqual(session.claimed, [own.key, shared.key]);
  await assert.rejects(phone('village:open', { key: own.key }), /does not know/);

  const tablet = device();
  await tablet('account:signIn', { login: 'ANN', password: PASSWORD });
  await tablet.until(() => tablet.me);
  assert.deepEqual(tablet.me.farms, [
    { farmId: own.farmId, code: own.code, friends: false, farmers: ['Ann'] },
    { farmId: shared.farmId, code: shared.code, friends: true, farmers: ['Ann'] },
  ]);
  await tablet('village:open', { farmId: shared.farmId });
  await tablet('village:plant', { plot: 0, crop: 'beans' });
  assert.equal(tablet.village.code, shared.code);
  const saved = readFileSync(process.env.VILLAGE_DB, 'latin1') + readFileSync(`${process.env.VILLAGE_DB}-wal`, 'latin1');
  for (const secret of [PASSWORD, session.token]) assert.ok(!saved.includes(secret), 'secrets are never saved');
});

test('a device stays signed in, also after a restart of the server, until it signs out', async () => {
  await start();
  const { session } = await signedUp('ann');
  await restart();
  const phone = device();
  await phone('account:resume', { token: session.token });
  const farm = await phone('village:found', { name: 'Ann' });
  assert.equal(farm.key, null);
  await assert.rejects(phone('village:found', { name: 'Ann' }), /already have your own farm/);
  await phone('account:signOut');
  assert.equal(phone.me, null);
  await assert.rejects(phone('village:plant', { plot: 0, crop: 'beans' }), /Open your farm first/);
  await assert.rejects(phone('village:open', { farmId: farm.farmId }), /does not know/);
  await assert.rejects(phone('account:resume', { token: session.token }), /signed out/);
});

test('an account has one own farm, and never takes a farm of someone else', async () => {
  await start();
  const ann = await signedUp('ann');
  const { farmId } = await ann('village:found', { name: 'Ann' });
  const bob = await signedUp('bob');
  await assert.rejects(bob('village:open', { farmId }), /does not know/);
  await assert.rejects(device()('account:signUp', { login: 'Bob', password: PASSWORD }), /Someone else/);
  const guest = device();
  const other = await guest('village:found', { name: 'Guest' });
  const { claimed } = await guest('account:signIn', { login: 'ann', password: PASSWORD, keys: [other.key] });
  assert.deepEqual(claimed, []);
  await guest('village:open', { key: other.key });
});

test('joining a village twice leads back to the same farm', async () => {
  await start();
  const ann = await signedUp('ann');
  const bob = await signedUp('bob');
  const { code } = await ann('village:found', { name: 'Ann', friends: true });
  const first = await bob('village:join', { code, name: 'Bob' });
  assert.deepEqual(await bob('village:join', { code, name: 'Bob' }), first);
  await ann.until(() => ann.me.farms[0].farmers.length === 2);
});

test('a new password signs out the other devices', async () => {
  await start();
  const phone = await signedUp('ann');
  const farm = await phone('village:found', { name: 'Ann' });
  const lost = device();
  const { token } = await lost('account:signIn', { login: 'ann', password: PASSWORD });
  await lost('village:open', { farmId: farm.farmId });
  await assert.rejects(phone('account:password', { old: 'not this one', password: 'a better password' }), /Wrong login or password/);
  await phone('account:password', { old: PASSWORD, password: 'a better password' });
  await lost.until(() => lost.me === null);
  await assert.rejects(lost('village:plant', { plot: 0, crop: 'beans' }), /Open your farm first/);
  await assert.rejects(lost('account:resume', { token }), /signed out/);
  await assert.rejects(lost('account:signIn', { login: 'ann', password: PASSWORD }), /Wrong login or password/);
  await phone('village:plant', { plot: 0, crop: 'beans' });
});

test('guessing passwords is stopped', async () => {
  await start();
  await signedUp('ann');
  const thief = device();
  await assert.rejects(thief('account:signIn', { login: 'nobody', password: PASSWORD }), /Wrong login or password/);
  const guesses = await Promise.allSettled(Array.from({ length: 8 }, (_, i) => thief('account:signIn', { login: 'ann', password: `guess number ${i}` })));
  assert.equal(guesses.filter((guess) => /Wrong login/.test(guess.reason)).length, 5);
  assert.equal(guesses.filter((guess) => /Too many tries/.test(guess.reason)).length, 3);
  await assert.rejects(thief('account:signIn', { login: 'ann', password: PASSWORD }), /Too many tries/);
});

test('logins from before there were players keep their farm', async () => {
  await start();
  const ann = await signedUp('ann');
  const { farmId } = await ann('village:found', { name: 'Ann' });
  const db = new DatabaseSync(process.env.VILLAGE_DB);
  db.exec(`
    CREATE TABLE accounts (login TEXT PRIMARY KEY, password_hash TEXT NOT NULL, village_id TEXT NOT NULL, farm_id TEXT NOT NULL UNIQUE);
    INSERT INTO accounts SELECT login, password_hash, village_id, farm_id FROM players JOIN player_farms ON player_id = id;
    DELETE FROM player_farms; DELETE FROM player_tokens; DELETE FROM players;`);
  db.close();
  await restart();
  const phone = device();
  await phone('account:signIn', { login: 'ann', password: PASSWORD });
  await phone('village:open', { farmId });
  await restart();
  await device()('account:signIn', { login: 'ann', password: PASSWORD });
});
