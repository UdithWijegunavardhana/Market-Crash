// Two villages compete for a week. Weeks pass by moving the saved villages back in time.
const test = require('node:test');
const assert = require('node:assert');
const { DatabaseSync } = require('node:sqlite');
const { device, restart, start, stop } = require('./devices.cjs');

test.beforeEach(() => start());
test.afterEach(stop);

async function village(...names) {
  const players = names.map(() => device());
  const farms = [await players[0]('village:found', { name: names[0], friends: true })];
  for (let i = 1; i < names.length; i++) farms.push(await players[i]('village:join', { code: farms[0].code, name: names[i] }));
  await players[0].until(() => players[0].village?.farms.length === names.length);
  return { players, farms };
}

test('villages meet, see each other and are paid once', async () => {
  const one = await village('Ann', 'Bob');
  assert.deepEqual([one.players[0].village.contest.rival, one.players[0].village.contest.last], [null, null]);
  const alone = await village('Eve');
  assert.equal(alone.players[0].village.contest, null);
  const two = await village('Cara', 'Dan');
  const three = await village('Fay', 'Gus');
  assert.equal(two.players[0].village.contest.rival, one.players[0].village.name);
  assert.equal(three.players[0].village.contest.rival, null);
  assert.ok(!JSON.stringify(two.players[0].village).includes(one.farms[0].code));

  const db = new DatabaseSync(process.env.VILLAGE_DB);
  db.exec('UPDATE contests SET week = week - 1');
  for (const { id, state } of db.prepare('SELECT id, state FROM villages').all()) {
    const saved = JSON.parse(state);
    const earned = { [saved.farms[0].id]: saved.code === one.farms[0].code ? 100 : 40 };
    saved.week = { ...saved.week, week: saved.week.week - 1, earned };
    db.prepare('UPDATE villages SET state = ? WHERE id = ?').run(JSON.stringify(saved), id);
  }
  db.close();

  for (let visit = 0; visit < 2; visit++) {
    await restart();
    const [cara, bob] = [device(), device()];
    await cara('village:open', { key: two.farms[0].key });
    await bob('village:open', { key: one.farms[1].key });
    await cara.until(() => cara.village?.contest?.last);
    await bob.until(() => bob.village?.contest?.last);
    assert.deepEqual(bob.village.contest.last, { rival: cara.village.name, ours: 50, theirs: 20 });
    assert.deepEqual(cara.village.contest.last, { rival: bob.village.name, ours: 20, theirs: 50 });
    assert.deepEqual([cara.village.own.coins, bob.village.own.coins], [100, 200]);
  }
});
