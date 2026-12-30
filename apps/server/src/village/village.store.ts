import { Injectable } from '@nestjs/common';
import type { Village } from '@party/village';
import { GameDatabase } from '../database';

export interface FarmOwner {
  villageId: string;
  farmId: string;
}

/** Keeps villages, and the keys to farms of players without an account. */
@Injectable()
export class VillageStore {
  private readonly selectById;
  private readonly selectByCode;
  private readonly upsertVillage;
  private readonly insertKey;
  private readonly selectOwner;
  private readonly deleteKeys;
  private readonly deleteOwner;

  constructor(private readonly db: GameDatabase) {
    this.selectById = db.prepare('SELECT state FROM villages WHERE id = ?');
    this.selectByCode = db.prepare('SELECT state FROM villages WHERE code = ?');
    this.upsertVillage = db.prepare('INSERT INTO villages (id, code, state) VALUES (?, ?, ?) ON CONFLICT (id) DO UPDATE SET code = excluded.code, state = excluded.state');
    this.insertKey = db.prepare('INSERT INTO farm_keys (key_hash, village_id, farm_id) VALUES (?, ?, ?)');
    this.selectOwner = db.prepare('SELECT village_id, farm_id FROM farm_keys WHERE key_hash = ?');
    this.deleteKeys = db.prepare('DELETE FROM farm_keys WHERE farm_id = ?');
    this.deleteOwner = db.prepare('DELETE FROM player_farms WHERE farm_id = ?');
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

  /** Saves a village together with who owns its newest farm, or neither. */
  saveNewFarm(village: Village, own: () => void) {
    this.db.together(() => {
      this.save(village);
      own();
    });
  }

  /** Saves a village without a farm it had, and forgets whose it was. */
  saveWithoutFarm(village: Village, farmId: string) {
    this.db.together(() => {
      this.save(village);
      this.deleteKeys.run(farmId);
      this.deleteOwner.run(farmId);
    });
  }

  addKey(keyHash: string, { villageId, farmId }: FarmOwner) {
    this.insertKey.run(keyHash, villageId, farmId);
  }

  removeKeys(farmId: string) {
    this.deleteKeys.run(farmId);
  }

  ownerOf(keyHash: string): FarmOwner | undefined {
    const row = this.selectOwner.get(keyHash) as { village_id: string; farm_id: string } | undefined;
    return row && { villageId: row.village_id, farmId: row.farm_id };
  }
}

function parse(row: unknown): Village | undefined {
  return row ? (JSON.parse((row as { state: string }).state) as Village) : undefined;
}
