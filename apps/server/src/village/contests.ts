import { Injectable } from '@nestjs/common';
import { averageIn, canCompete, finishContest, type Standing, upToDate, type Village, villageName } from '@party/village';
import { ContestStore } from './contest.store';
import { VillageStore } from './village.store';

/** Lets villages of friends compete, two by two, for a week. */
@Injectable()
export class Contests {
  constructor(
    private readonly store: ContestStore,
    private readonly villages: VillageStore,
  ) {}

  /**
   * Ends the contests of past weeks for both villages.
   * @param village As it is now, and saved.
   * @returns the village with its prizes. The same one if nothing has ended.
   */
  settle(village: Village, now: number, speed: number): Village {
    if (!village.friends) return village;
    return this.store.unfinished(village.id, village.week!.week).reduce((current, contest) => {
      const rival = upToDate(this.villages.byId(contest.rivalId!)!, now, speed);
      const [ours, theirs] = [finishContest(current, rival, contest.week), finishContest(rival, current, contest.week)];
      this.store.finish(contest, () => [ours, theirs].forEach((done) => this.villages.save(done)));
      return ours;
    }, village);
  }

  /** How the other village of this week does, or null while there is none. */
  rivalOf(village: Village, now: number, speed: number): Standing | null {
    if (!canCompete(village)) return null;
    const { week } = village.week!;
    const { rivalId } = this.store.enter(week, village.id);
    const rival = rivalId ? this.villages.byId(rivalId) : undefined;
    return rival ? { name: villageName(rival), average: averageIn(upToDate(rival, now, speed), week) } : null;
  }
}
