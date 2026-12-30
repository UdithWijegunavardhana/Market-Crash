import { Injectable, OnModuleDestroy } from '@nestjs/common';
import type { Village } from '@party/village';
import { mkdirSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { DatabaseSync } from 'node:sqlite';

const DEFAULT_PATH = resolve(__dirname, '../../data/village.db');

export interface FarmOwner {
  villageId: string;
  farmId: string;
}

export interface Account extends FarmOwner {
  login: string;
  passwordHash: string;
}

/** Keeps villages in one SQLite file. Set VILLAGE_DB to move it, or to ":memory:" to keep nothing. */
@Injectable()
export class VillageStore implements OnModuleDestroy {
  private readonly db = open(process.env.VILLAGE_DB ?? DEFAULT_PATH);
  private readonly selectById = this.db.prepare('SELECT state FROM villages WHERE id = ?');
  private readonly selectByCode = this.db.prepare('SELECT state FROM villages WHERE code = ?');
  private readonly upsertVillage = this.db.prepare(
    'INSERT INTO villages (id, code, state) VALUES (?, ?, ?) ON CONFLICT (id) DO UPDATE SET state = excluded.state',
  );
  private readonly insertOwner = this.db.prepare('INSERT INTO farm_keys (key_hash, village_id, farm_id) VALUES (?, ?, ?)');
  private readonly selectOwner = this.db.prepare('SELECT village_id, farm_id FROM farm_keys WHERE key_hash = ?');

  private readonly deleteKey = this.db.prepare('DELETE FROM farm_keys WHERE key_hash = ?');
  private readonly deleteOtherKeys = this.db.prepare('DELETE FROM farm_keys WHERE farm_id = ? AND key_hash <> ?');
  private readonly selectAccount = this.db.prepare('SELECT password_hash, village_id, farm_id FROM accounts WHERE login = ?');
  private readonly selectLogin = this.db.prepare('SELECT login FROM accounts WHERE farm_id = ?');
  private readonly upsertAccount = this.db.prepare(
    'INSERT INTO accounts (login, password_hash, village_id, farm_id) VALUES (?, ?, ?, ?) ON CONFLICT (login) DO UPDATE SET password_hash = excluded.password_hash',
  );

  onModuleDestroy() {
    this.db.close();
  }

  byId(id: string): Village | undefined {
    return parse(this.selectById.get(id));
  }

  byCode(code: string): Village | undefined {
    return parse(this.selectByCode.get(code));
  }

  save(village: Village) {
    this.upsertVillage.run(village.id, village.code, JSON.stringify(village));
  }

  /** Saves a village together with the key of its newest farm, or neither. */
  saveWithOwner(village: Village, farmId: string, keyHash: string) {
    this.together(() => {
      this.save(village);
      this.addKey(keyHash, { villageId: village.id, farmId });
    });
  }

  addKey(keyHash: string, { villageId, farmId }: FarmOwner) {
    this.insertOwner.run(keyHash, villageId, farmId);
  }

  removeKey(keyHash: string) {
    this.deleteKey.run(keyHash);
  }

  account(login: string): Account | undefined {
    const row = this.selectAccount.get(login) as { password_hash: string; village_id: string; farm_id: string } | undefined;
    return row && { login, passwordHash: row.password_hash, villageId: row.village_id, farmId: row.farm_id };
  }

  loginOf(farmId: string): string | undefined {
    return (this.selectLogin.get(farmId) as { login: string } | undefined)?.login;
  }

  /** Saves a new account or password. Of all keys to the farm, only this one stays good. */
  saveAccount({ login, passwordHash, villageId, farmId }: Account, keyHash: string) {
    this.together(() => {
      this.upsertAccount.run(login, passwordHash, villageId, farmId);
      this.deleteOtherKeys.run(farmId, keyHash);
    });
  }

  /** Does all of it or, if anything fails, none. */
  private together(change: () => void) {
    this.db.exec('BEGIN');
    try {
      change();
      this.db.exec('COMMIT');
    } catch (e) {
      this.db.exec('ROLLBACK');
      throw e;
    }
  }

  ownerOf(keyHash: string): FarmOwner | undefined {
    const row = this.selectOwner.get(keyHash) as { village_id: string; farm_id: string } | undefined;
    return row && { villageId: row.village_id, farmId: row.farm_id };
  }
}

function open(path: string): DatabaseSync {
  if (path !== ':memory:') mkdirSync(dirname(path), { recursive: true });
  const db = new DatabaseSync(path);
  db.exec(`
    PRAGMA journal_mode = WAL;
    PRAGMA foreign_keys = ON;
    CREATE TABLE IF NOT EXISTS villages (id TEXT PRIMARY KEY, code TEXT NOT NULL UNIQUE, state TEXT NOT NULL);
    CREATE TABLE IF NOT EXISTS farm_keys (
      key_hash TEXT PRIMARY KEY,
      village_id TEXT NOT NULL REFERENCES villages (id),
      farm_id TEXT NOT NULL
    );
    CREATE TABLE IF NOT EXISTS accounts (
      login TEXT PRIMARY KEY,
      password_hash TEXT NOT NULL,
      village_id TEXT NOT NULL REFERENCES villages (id),
      farm_id TEXT NOT NULL UNIQUE
    );
  `);
  return db;
}

function parse(row: unknown): Village | undefined {
  return row ? (JSON.parse((row as { state: string }).state) as Village) : undefined;
}
