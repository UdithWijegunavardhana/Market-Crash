import { RoomError } from '@party/engine';

const WINDOW_MS = 15 * 60_000;
const MAX_KEYS = 10_000;

/** Counts wrong tries, and refuses more of them for a while. */
export class Attempts {
  private readonly tries = new Map<string, { count: number; until: number }>();

  constructor(private readonly most: number) {}

  /** Counts a try before it is checked, so many at once do not slip through. */
  count(key: string, now = Date.now()) {
    const known = this.tries.get(key);
    const current = known && known.until > now ? known : { count: 0, until: now + WINDOW_MS };
    if (current.count >= this.most) throw new RoomError('bad_state', 'Too many tries. Wait 15 minutes.');
    current.count++;
    this.tries.set(key, current);
    if (this.tries.size > MAX_KEYS) this.forgetOld(now);
  }

  forgive(key: string) {
    this.tries.delete(key);
  }

  private forgetOld(now: number) {
    for (const [key, { until }] of this.tries) if (until <= now) this.tries.delete(key);
  }
}
