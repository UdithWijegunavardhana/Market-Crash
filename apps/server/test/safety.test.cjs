// Forgotten passwords, blocking, sending a farmer away, and backups, over real sockets.
const test = require('node:test');
const assert = require('node:assert');
const { mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } = require('node:fs');
const { tmpdir } = require('node:os');
const { join } = require('node:path');
const { DatabaseSync } = require('node:sqlite');
const { PASSWORD, device, restart, signedUp, start, stop } = require('./devices.cjs');

const NEW_PASSWORD = 'a better password';

test.beforeEach(() => start());
test.afterEach(stop);

test('a recovery code opens an account once, and signs out everyone else', async () => {
  const ann = await signedUp('ann');
  const { recoveryCode, token } = ann.session;
  assert.match(recoveryCode, /^([A-Z2-9]{4}-){3}[A-Z2-9]{4}$/);
  assert.ok(ann.me.hasRecoveryCode);
  const saved = readFileSync(process.env.VILLAGE_DB, 'latin1') + readFileSync(`${process.env.VILLAGE_DB}-wal`, 'latin1');
  assert.ok(!saved.includes(recoveryCode), 'the code is never saved');
  const phone = device();
  await assert.rejects(phone('account:recover', { login: 'ann', code: 'AAAA-AAAA-AAAA-AAAA', password: NEW_PASSWORD }), /Wrong login or recovery code/);
  await assert.rejects(phone('account:recover', { login: 'nobody', code: recoveryCode, password: NEW_PASSWORD }), /Wrong login or recovery code/);
  const session = await phone('account:recover', { login: 'Ann', code: ` ${recoveryCode.toLowerCase().replaceAll('-', ' ')}`, password: NEW_PASSWORD });
  await ann.until(() => ann.me === null);
  await assert.rejects(ann('account:resume', { token }), /signed out/);
  await assert.rejects(phone('account:recover', { login: 'ann', code: recoveryCode, password: PASSWORD }), /Wrong login or recovery code/);
  await device()('account:signIn', { login: 'ann', password: NEW_PASSWORD });
  await assert.rejects(phone('account:newCode', { password: PASSWORD }), /Wrong login or password/);
  const newest = await phone('account:newCode', { password: NEW_PASSWORD });
  assert.notEqual(newest, session.recoveryCode);
  await device()('account:recover', { login: 'ann', code: newest, password: PASSWORD });
});

test('guessing recovery codes is stopped', async () => {
  const ann = await signedUp('ann');
  const thief = device();
  for (let i = 0; i < 5; i++) await assert.rejects(thief('account:recover', { login: 'ann', code: `guess ${i}`, password: PASSWORD }), /Wrong login/);
  await assert.rejects(thief('account:recover', { login: 'ann', code: ann.session.recoveryCode, password: PASSWORD }), /Too many tries/);
});

test('an account without a code cannot be recovered with an empty one', async () => {
  await signedUp('ann');
  const db = new DatabaseSync(process.env.VILLAGE_DB);
  db.exec('ALTER TABLE players DROP COLUMN recovery_hash');
  db.close();
  await restart();
  const phone = device();
  for (const code of ['', undefined, null]) await assert.rejects(phone('account:recover', { login: 'ann', code, password: NEW_PASSWORD }), /Wrong login/);
  await phone('account:signIn', { login: 'ann', password: PASSWORD });
  await phone.until(() => phone.me);
  assert.equal(phone.me.hasRecoveryCode, false);
});

test('a blocked player can neither ask nor invite', async () => {
  const [ann, bob] = [await signedUp('ann'), await signedUp('bob')];
  await ann('friends:ask', { login: 'bob' });
  await bob('friends:answer', { login: 'ann', accept: true });
  await bob('village:found', { name: 'Bob', friends: true });
  await bob('friends:invite', { login: 'ann' });
  await ann.until(() => ann.me.invites.length === 1);
  await ann('friends:block', { login: 'bob' });
  await ann.until(() => ann.me.blocked.length === 1);
  await bob.until(() => bob.me.friends.length === 0);
  assert.deepEqual([ann.me.friends, ann.me.invites, bob.me.friends, bob.me.blocked], [[], [], [], []]);
  await assert.rejects(bob('friends:ask', { login: 'ann' }), /takes no requests/);
  await assert.rejects(bob('friends:invite', { login: 'ann' }), /not your friend/);
  await assert.rejects(ann('friends:ask', { login: 'bob' }), /You blocked bob/);
  await assert.rejects(ann('friends:block', { login: 'ann' }), /That is you/);
  await ann('friends:unblock', { login: 'bob' });
  await bob('friends:ask', { login: 'ann' });
});

test('the founder can send a farmer away for good', async () => {
  const [ann, bob] = [await signedUp('ann'), await signedUp('bob')];
  const cara = device();
  const { code } = await ann('village:found', { name: 'Ann', friends: true });
  const farm = await bob('village:join', { code, name: 'Bob' });
  const guest = await cara('village:join', { code, name: 'Cara' });
  await assert.rejects(bob('village:remove', { farm: guest.farmId }), /Only the founder/);
  await ann('village:remove', { farm: farm.farmId });
  await bob.until(() => bob.village === null && bob.me.farms.length === 0);
  await assert.rejects(bob('village:plant', { plot: 0, crop: 'beans' }), /Open your farm first/);
  await assert.rejects(bob('village:open', { farmId: farm.farmId }), /does not know/);
  await assert.rejects(bob('village:join', { code, name: 'Bob' }), /No village/);
  await cara.until(() => cara.village.farms.length === 2);
  assert.notEqual(cara.village.code, code);
  await restart();
  const back = device();
  await back('village:open', { key: guest.key });
  await device()('village:join', { code: cara.village.code, name: 'Dan' });
});

test('the database is copied every day, and old copies go', async () => {
  const folder = mkdtempSync(join(tmpdir(), 'backups-'));
  for (let day = 1; day <= 9; day++) writeFileSync(join(folder, `village-2020-01-0${day}.db`), '');
  writeFileSync(join(folder, 'my notes.txt'), '');
  await signedUp('ann');
  process.env.BACKUP_DIR = folder;
  await restart();
  delete process.env.BACKUP_DIR;
  const names = readdirSync(folder).sort();
  assert.equal(names.length, 8);
  assert.ok(names.includes('my notes.txt'));
  const copy = new DatabaseSync(join(folder, names.at(-1)), { readOnly: true });
  assert.equal(copy.prepare('SELECT login FROM players').get().login, 'ann');
  copy.close();
  rmSync(folder, { recursive: true });
});
