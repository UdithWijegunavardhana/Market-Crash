import { RoomError } from '@party/engine';
import { isVillageCrop } from './crops';
import { knownToAll, type Village } from './rules';

/** Two jobs that go round the village, week by week. */
export interface Jobs {
  week: number;
  /** Picks what the town wants at the market after the next one. */
  mayor: string;
  /** Sees the weather further ahead than the others. */
  watcher: string;
}

/** Hands out the jobs of a new week, and again when somebody with a job has left. */
export function drawJobs(village: Village, week: number): Village {
  const { farms, jobs } = village;
  const isHere = (farmId: string) => farms.some(({ id }) => id === farmId);
  if (farms.length < 2) return jobs ? { ...village, jobs: undefined } : village;
  if (jobs?.week === week && isHere(jobs.mayor) && isHere(jobs.watcher)) return village;
  return { ...village, jobs: { week, mayor: farms[week % farms.length].id, watcher: farms[(week + 1) % farms.length].id } };
}

/** Nobody else learns of it before the next market has closed, so the mayor has a head start. */
export function chooseWanted(village: Village, farmId: string, crop: unknown): Village {
  if (village.jobs?.mayor !== farmId) throw new RoomError('not_allowed', 'Only the mayor can do that');
  if (!isVillageCrop(crop) || !knownToAll(village).some(({ id }) => id === crop)) throw new RoomError('bad_request', 'Choose a crop that everybody can grow');
  const marketDay = village.marketDay!;
  if (marketDay.wanted === crop) throw new RoomError('bad_move', 'The town wants that already. Choose something else.');
  return { ...village, marketDay: { ...marketDay, nextWanted: crop } };
}
