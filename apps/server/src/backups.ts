import { Injectable, Logger, OnModuleDestroy, OnModuleInit } from '@nestjs/common';
import { existsSync, mkdirSync, readdirSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { GameDatabase } from './database';

const CHECK_MS = 60 * 60_000;
const KEPT = 7;
const FILE = /^village-\d{4}-\d{2}-\d{2}\.db$/;

/** Copies the database once a day into the folder BACKUP_DIR, and keeps the copies of the last days. Off without it. */
@Injectable()
export class Backups implements OnModuleInit, OnModuleDestroy {
  private readonly folder = process.env.BACKUP_DIR;
  private readonly log = new Logger(Backups.name);
  private timer?: NodeJS.Timeout;

  constructor(private readonly db: GameDatabase) {}

  onModuleInit() {
    if (!this.folder) return;
    this.copy(this.folder);
    this.timer = setInterval(() => this.copy(this.folder!), CHECK_MS);
  }

  onModuleDestroy() {
    clearInterval(this.timer);
  }

  /** The game goes on when this fails, for example because the disk is full. */
  private copy(folder: string) {
    const path = join(folder, `village-${new Date().toISOString().slice(0, 10)}.db`);
    try {
      mkdirSync(folder, { recursive: true });
      if (existsSync(path)) return;
      this.db.copyTo(path);
      const old = readdirSync(folder).filter((name) => FILE.test(name)).sort().slice(0, -KEPT);
      for (const name of old) rmSync(join(folder, name));
    } catch (e) {
      this.log.error(`No backup today: ${e instanceof Error ? e.message : e}`);
    }
  }
}
