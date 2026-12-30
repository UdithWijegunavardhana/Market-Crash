import { Injectable } from '@nestjs/common';
import type { FriendStatus } from '@party/village';
import type { Player } from '../account/player.store';
import { GameDatabase } from '../database';

export type Friend = Player & { status: FriendStatus };

export interface Invite {
  villageId: string;
  /** Login of the friend who sent it. */
  from: string;
}

/** Keeps who is friends with whom, and invites to villages. */
@Injectable()
export class FriendsStore {
  private readonly selectFriends;
  private readonly insertRequest;
  private readonly acceptRequest;
  private readonly deleteFriendship;
  private readonly insertInvite;
  private readonly deleteInvite;
  private readonly deleteInvitesBetween;
  private readonly selectInvites;
  private readonly insertBlock;
  private readonly deleteBlock;
  private readonly selectBlocked;

  constructor(private readonly db: GameDatabase) {
    this.selectFriends = db.prepare(`
      SELECT id, login, iif(accepted, 'friend', iif(asker_id = :me, 'asked', 'asks')) AS status
      FROM friendships JOIN players ON id = iif(asker_id = :me, asked_id, asker_id)
      WHERE asker_id = :me OR asked_id = :me ORDER BY login`);
    this.insertRequest = db.prepare('INSERT INTO friendships (asker_id, asked_id) VALUES (?, ?)');
    this.acceptRequest = db.prepare('UPDATE friendships SET accepted = 1 WHERE asker_id = ? AND asked_id = ?');
    this.deleteFriendship = db.prepare('DELETE FROM friendships WHERE (asker_id = :a AND asked_id = :b) OR (asker_id = :b AND asked_id = :a)');
    this.insertInvite = db.prepare('INSERT INTO invites (player_id, village_id, from_id) VALUES (?, ?, ?) ON CONFLICT DO NOTHING');
    this.deleteInvite = db.prepare('DELETE FROM invites WHERE player_id = ? AND village_id = ?');
    this.deleteInvitesBetween = db.prepare('DELETE FROM invites WHERE (player_id = :a AND from_id = :b) OR (player_id = :b AND from_id = :a)');
    this.selectInvites = db.prepare('SELECT village_id AS villageId, login AS "from" FROM invites JOIN players ON id = from_id WHERE player_id = ? ORDER BY invites.rowid');
    this.insertBlock = db.prepare('INSERT INTO blocks (player_id, blocked_id) VALUES (?, ?) ON CONFLICT DO NOTHING');
    this.deleteBlock = db.prepare('DELETE FROM blocks WHERE player_id = ? AND blocked_id = ?');
    this.selectBlocked = db.prepare('SELECT login FROM blocks JOIN players ON id = blocked_id WHERE player_id = ? ORDER BY login');
  }

  /** Logins, in alphabetical order. */
  blockedBy(playerId: string): string[] {
    return (this.selectBlocked.all(playerId) as { login: string }[]).map(({ login }) => login);
  }

  /** Also ends their friendship and takes back their invites to each other. */
  block(playerId: string, otherId: string) {
    this.db.together(() => {
      this.insertBlock.run(playerId, otherId);
      this.endFriendship(playerId, otherId);
    });
  }

  unblock(playerId: string, otherId: string) {
    this.deleteBlock.run(playerId, otherId);
  }

  friendsOf(playerId: string): Friend[] {
    return this.selectFriends.all({ me: playerId }) as unknown as Friend[];
  }

  ask(askerId: string, askedId: string) {
    this.insertRequest.run(askerId, askedId);
  }

  accept(askerId: string, askedId: string) {
    this.acceptRequest.run(askerId, askedId);
  }

  /** Also takes back their invites to each other. */
  part(a: string, b: string) {
    this.db.together(() => this.endFriendship(a, b));
  }

  invite(playerId: string, villageId: string, fromId: string) {
    this.insertInvite.run(playerId, villageId, fromId);
  }

  removeInvite(playerId: string, villageId: string) {
    this.deleteInvite.run(playerId, villageId);
  }

  invitesOf(playerId: string): Invite[] {
    return this.selectInvites.all(playerId) as unknown as Invite[];
  }

  private endFriendship(a: string, b: string) {
    this.deleteFriendship.run({ a, b });
    this.deleteInvitesBetween.run({ a, b });
  }
}
