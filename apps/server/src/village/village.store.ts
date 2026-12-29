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
    this.db.exec('BEGIN');
    try {
      this.save(village);
      this.insertOwner.run(keyHash, village.id, farmId);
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
  `);
  return db;
}

function parse(row: unknown): Village | undefined {
  return row ? (JSON.parse((row as { state: string }).state) as Village) : undefined;
}
