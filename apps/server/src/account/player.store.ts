import { Injectable } from '@nestjs/common';
import { GameDatabase } from '../database';
import type { FarmOwner } from '../village/village.store';

export interface Player {
  id: string;
  login: string;
}

type PlayerRow = Player & { passwordHash: string; recoveryHash: string | null };

/** Keeps players, the devices they are signed in on, and which farms are theirs. */
@Injectable()
export class PlayerStore {
  private readonly insertPlayer;
  private readonly selectByLogin;
  private readonly selectByToken;
  private readonly updatePassword;
  private readonly updateRecovery;
  private readonly selectRecovery;
  private readonly insertToken;
  private readonly deleteToken;
  private readonly deleteOtherTokens;
  private readonly insertFarm;
  private readonly selectFarms;
  private readonly selectOwner;
  private readonly selectPlayersIn;

  constructor(private readonly db: GameDatabase) {
    this.insertPlayer = db.prepare('INSERT INTO players (id, login, password_hash, recovery_hash) VALUES (?, ?, ?, ?)');
    this.selectByLogin = db.prepare('SELECT id, login, password_hash AS passwordHash, recovery_hash AS recoveryHash FROM players WHERE login = ?');
    this.selectByToken = db.prepare('SELECT id, login FROM players JOIN player_tokens ON player_id = id WHERE token_hash = ?');
    this.updatePassword = db.prepare('UPDATE players SET password_hash = ? WHERE id = ?');
    this.updateRecovery = db.prepare('UPDATE players SET recovery_hash = ? WHERE id = ?');
    this.selectRecovery = db.prepare('SELECT 1 FROM players WHERE id = ? AND recovery_hash IS NOT NULL');
    this.insertToken = db.prepare('INSERT INTO player_tokens (token_hash, player_id) VALUES (?, ?)');
    this.deleteToken = db.prepare('DELETE FROM player_tokens WHERE token_hash = ?');
    this.deleteOtherTokens = db.prepare('DELETE FROM player_tokens WHERE player_id = ? AND token_hash <> ?');
    this.insertFarm = db.prepare('INSERT INTO player_farms (farm_id, player_id, village_id) VALUES (?, ?, ?)');
    this.selectFarms = db.prepare('SELECT farm_id AS farmId, village_id AS villageId FROM player_farms WHERE player_id = ? ORDER BY rowid');
    this.selectOwner = db.prepare('SELECT player_id AS id FROM player_farms WHERE farm_id = ?');
    this.selectPlayersIn = db.prepare('SELECT player_id AS id FROM player_farms WHERE village_id = ?');
  }

  add({ id, login }: Player, passwordHash: string, recoveryHash: string) {
    this.insertPlayer.run(id, login, passwordHash, recoveryHash);
  }

  setRecovery(playerId: string, recoveryHash: string) {
    this.updateRecovery.run(recoveryHash, playerId);
  }

  hasRecovery(playerId: string): boolean {
    return this.selectRecovery.get(playerId) !== undefined;
  }

  byLogin(login: string): PlayerRow | undefined {
    return this.selectByLogin.get(login) as PlayerRow | undefined;
  }

  byToken(tokenHash: string): Player | undefined {
    return this.selectByToken.get(tokenHash) as Player | undefined;
  }

  addToken(playerId: string, tokenHash: string) {
    this.insertToken.run(tokenHash, playerId);
  }

  removeToken(tokenHash: string) {
    this.deleteToken.run(tokenHash);
  }

  /** Of all devices, only the one with this token stays signed in. With an empty token, none does. */
  changePassword(playerId: string, passwordHash: string, tokenHash: string) {
    this.db.together(() => {
      this.updatePassword.run(passwordHash, playerId);
      this.deleteOtherTokens.run(playerId, tokenHash);
    });
  }

  addFarm(playerId: string, { farmId, villageId }: FarmOwner) {
    this.insertFarm.run(farmId, playerId, villageId);
  }

  /** In the order the player got them. */
  farmsOf(playerId: string): FarmOwner[] {
    return this.selectFarms.all(playerId) as unknown as FarmOwner[];
  }

  ownerOf(farmId: string): string | undefined {
    return (this.selectOwner.get(farmId) as { id: string } | undefined)?.id;
  }

  playersIn(villageId: string): string[] {
    return (this.selectPlayersIn.all(villageId) as { id: string }[]).map(({ id }) => id);
  }
}
