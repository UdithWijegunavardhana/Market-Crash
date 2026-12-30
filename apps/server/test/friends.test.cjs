// Friends and invites over real sockets.
const test = require('node:test');
const assert = require('node:assert');
const { device, signedUp, start, stop } = require('./devices.cjs');

test.beforeEach(() => start());
test.afterEach(stop);

const friendOf = (player, login) => player.me.friends.find((friend) => friend.login === login);

async function friends(...logins) {
  const [first, ...others] = await Promise.all(logins.map(signedUp));
  for (const other of others) {
    await first('friends:ask', { login: other.session.login });
    await other('friends:answer', { login: first.session.login, accept: true });
  }
  return [first, ...others];
}

test('a request becomes a friendship only when the other one agrees', async () => {
  const ann = await signedUp('ann');
  const bob = await signedUp('bob');
  await assert.rejects(device()('friends:ask', { login: 'ann' }), /Sign in first/);
  await assert.rejects(ann('friends:ask', { login: 'Ann' }), /That is you/);
  await assert.rejects(ann('friends:ask', { login: 'nobody' }), /Nobody has that login/);
  await ann('friends:ask', { login: ' BOB ' });
  await bob.until(() => friendOf(bob, 'ann'));
  assert.deepEqual(friendOf(bob, 'ann'), { login: 'ann', online: false, status: 'asks' });
  assert.deepEqual(friendOf(ann, 'bob'), { login: 'bob', online: false, status: 'asked' });
  await assert.rejects(ann('friends:ask', { login: 'bob' }), /asked bob already/);
  await assert.rejects(ann('friends:answer', { login: 'bob', accept: true }), /request is gone/);
  await bob('friends:answer', { login: 'ann', accept: true });
  await ann.until(() => friendOf(ann, 'bob').status === 'friend');
  assert.ok(friendOf(ann, 'bob').online);
  bob.close();
  await ann.until(() => !friendOf(ann, 'bob').online);
});

test('asking each other, saying no and parting', async () => {
  const ann = await signedUp('ann');
  const bob = await signedUp('bob');
  await ann('friends:ask', { login: 'bob' });
  await bob('friends:answer', { login: 'ann', accept: false });
  await ann.until(() => ann.me.friends.length === 0);
  await ann('friends:ask', { login: 'bob' });
  await bob('friends:ask', { login: 'ann' });
  await ann.until(() => friendOf(ann, 'bob')?.status === 'friend');
  await ann('friends:remove', { login: 'bob' });
  await bob.until(() => bob.me.friends.length === 0);
});

test('a friend joins a village through an invite', async () => {
  const [ann, bob, cara] = await friends('ann', 'bob', 'cara');
  await ann('village:found', { name: 'Ann' });
  await assert.rejects(ann('friends:invite', { login: 'bob' }), /village for friends/);
  const { code } = await ann('village:found', { name: 'Ann', friends: true });
  await ann('friends:invite', { login: 'bob' });
  await ann('friends:invite', { login: 'bob' });
  await ann('friends:invite', { login: 'cara' });
  await bob.until(() => bob.me.invites.length > 0);
  assert.deepEqual(bob.me.invites, [{ code, from: 'ann', farmers: ['Ann'] }]);

  const farm = await bob('friends:answerInvite', { code, accept: true, name: 'Bob' });
  await bob.until(() => bob.me.invites.length === 0 && bob.village?.farms.length === 2);
  assert.equal(bob.me.farms[0].farmId, farm.farmId);
  await assert.rejects(ann('friends:invite', { login: 'bob' }), /lives here already/);
  await assert.rejects(bob('friends:invite', { login: 'cara' }), /not your friend/);
  await cara('friends:answerInvite', { code, accept: false });
  await cara.until(() => cara.me.invites.length === 0);
  await assert.rejects(cara('friends:answerInvite', { code, accept: true, name: 'Cara' }), /invite is gone/);
});

test('invites end with the friendship, and with joining by code', async () => {
  const [ann, bob, cara] = await friends('ann', 'bob', 'cara');
  const { code } = await ann('village:found', { name: 'Ann', friends: true });
  for (const login of ['bob', 'cara']) await ann('friends:invite', { login });
  await ann('friends:remove', { login: 'bob' });
  await bob.until(() => bob.me.invites.length === 0);
  await cara('village:join', { code, name: 'Cara' });
  await cara.until(() => cara.me.invites.length === 0 && cara.me.farms.length === 1);
});
