import { Injectable, OnModuleDestroy } from '@nestjs/common';
import { mkdirSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { DatabaseSync } from 'node:sqlite';

const DEFAULT_PATH = resolve(__dirname, '../data/village.db');

/** The one SQLite file behind all stores. Set VILLAGE_DB to move it, or to ":memory:" to keep nothing. */
@Injectable()
export class GameDatabase implements OnModuleDestroy {
  private readonly db = open(process.env.VILLAGE_DB ?? DEFAULT_PATH);

  onModuleDestroy() {
    this.db.close();
  }

  prepare(sql: string) {
    return this.db.prepare(sql);
  }

  /** Writes a complete copy to a new file, also while players are playing. */
  copyTo(path: string) {
    this.db.prepare('VACUUM INTO ?').run(path);
  }

  /** Does all of it or, if anything fails, none. */
  together(change: () => void) {
    this.db.exec('BEGIN');
    try {
      change();
      this.db.exec('COMMIT');
    } catch (e) {
      this.db.exec('ROLLBACK');
      throw e;
    }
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
    CREATE TABLE IF NOT EXISTS players (id TEXT PRIMARY KEY, login TEXT NOT NULL UNIQUE, password_hash TEXT NOT NULL);
    CREATE TABLE IF NOT EXISTS player_tokens (token_hash TEXT PRIMARY KEY, player_id TEXT NOT NULL REFERENCES players (id));
    CREATE TABLE IF NOT EXISTS player_farms (
      farm_id TEXT PRIMARY KEY,
      player_id TEXT NOT NULL REFERENCES players (id),
      village_id TEXT NOT NULL REFERENCES villages (id),
      UNIQUE (player_id, village_id)
    );
    CREATE INDEX IF NOT EXISTS player_farms_by_village ON player_farms (village_id);
    CREATE TABLE IF NOT EXISTS friendships (
      asker_id TEXT NOT NULL REFERENCES players (id),
      asked_id TEXT NOT NULL REFERENCES players (id),
      accepted INTEGER NOT NULL DEFAULT 0,
      PRIMARY KEY (asker_id, asked_id)
    );
    CREATE INDEX IF NOT EXISTS friendships_by_asked ON friendships (asked_id);
    CREATE TABLE IF NOT EXISTS invites (
      player_id TEXT NOT NULL REFERENCES players (id),
      village_id TEXT NOT NULL REFERENCES villages (id),
      from_id TEXT NOT NULL REFERENCES players (id),
      PRIMARY KEY (player_id, village_id)
    );
    CREATE TABLE IF NOT EXISTS blocks (
      player_id TEXT NOT NULL REFERENCES players (id),
      blocked_id TEXT NOT NULL REFERENCES players (id),
      PRIMARY KEY (player_id, blocked_id)
    );
    CREATE TABLE IF NOT EXISTS contests (
      week INTEGER NOT NULL,
      village_id TEXT NOT NULL REFERENCES villages (id),
      rival_id TEXT REFERENCES villages (id),
      finished INTEGER NOT NULL DEFAULT 0,
      PRIMARY KEY (week, village_id)
    );
  `);
  if (!db.prepare("SELECT 1 FROM pragma_table_info('players') WHERE name = 'recovery_hash'").get()) db.exec('ALTER TABLE players ADD COLUMN recovery_hash TEXT');
  moveOldAccounts(db);
  return db;
}

/** Before there were players, an account was the login of one farm. */
function moveOldAccounts(db: DatabaseSync) {
  if (!db.prepare("SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = 'accounts'").get()) return;
  db.exec(`
    BEGIN;
    INSERT INTO players (id, login, password_hash) SELECT lower(hex(randomblob(16))), login, password_hash FROM accounts;
    INSERT INTO player_farms (farm_id, player_id, village_id)
      SELECT farm_id, players.id, village_id FROM accounts JOIN players USING (login);
    DROP TABLE accounts;
    COMMIT;
  `);
}
