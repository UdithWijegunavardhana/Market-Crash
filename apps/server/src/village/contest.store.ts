import { Injectable } from '@nestjs/common';
import { GameDatabase } from '../database';

export interface Contest {
  week: number;
  villageId: string;
  /** Null while no other village has come along. */
  rivalId: string | null;
}

/** Keeps which villages compete in which week. Each pair is saved twice, once from either side. */
@Injectable()
export class ContestStore {
  private readonly selectOne;
  private readonly selectUnfinished;
  private readonly selectWaiting;
  private readonly upsert;
  private readonly finishOne;

  constructor(private readonly db: GameDatabase) {
    const columns = 'week, village_id AS villageId, rival_id AS rivalId';
    this.selectOne = db.prepare(`SELECT ${columns} FROM contests WHERE week = ? AND village_id = ?`);
    this.selectUnfinished = db.prepare(`SELECT ${columns} FROM contests WHERE village_id = ? AND week < ? AND finished = 0 AND rival_id IS NOT NULL ORDER BY week`);
    this.selectWaiting = db.prepare(`SELECT ${columns} FROM contests WHERE week = ? AND rival_id IS NULL AND village_id <> ? ORDER BY rowid LIMIT 1`);
    this.upsert = db.prepare('INSERT INTO contests (week, village_id, rival_id) VALUES (?, ?, ?) ON CONFLICT DO UPDATE SET rival_id = excluded.rival_id');
    this.finishOne = db.prepare('UPDATE contests SET finished = 1 WHERE week = ? AND village_id IN (?, ?)');
  }

  /** Finds the contest of a village. If it has none yet, it meets the village that waits longest, or waits itself. */
  enter(week: number, villageId: string): Contest {
    const known = this.selectOne.get(week, villageId) as unknown as Contest | undefined;
    if (known) return known;
    const waiting = this.selectWaiting.get(week, villageId) as unknown as Contest | undefined;
    const rivalId = waiting?.villageId ?? null;
    this.db.together(() => {
      this.upsert.run(week, villageId, rivalId);
      if (rivalId) this.upsert.run(week, rivalId, villageId);
    });
    return { week, villageId, rivalId };
  }

  /** Contests from before this week that nobody has settled. */
  unfinished(villageId: string, week: number): Contest[] {
    return this.selectUnfinished.all(villageId, week) as unknown as Contest[];
  }

  /** For both villages, together with what it brings them. */
  finish({ week, villageId, rivalId }: Contest, pay: () => void) {
    this.db.together(() => {
      pay();
      this.finishOne.run(week, villageId, rivalId);
    });
  }
}
