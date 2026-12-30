import { holdFestival } from './festival';
import { drawGoal } from './goal';
import { drawJobs } from './jobs';
import { settleMarketDay } from './marketDay';
import { countEarnings, turnWeek, weekAt } from './ranking';
import type { Village } from './rules';
import { seasonAt, turnSeason } from './season';
import { spreadRumour } from './rumour';
import { drawTownOrder } from './townOrder';

/** Everything that happens by itself as time passes. Returns the same village if there is no news. */
export function upToDate(village: Village, now: number, speed = 1): Village {
  const sold = settleMarketDay(village, now, speed);
  const report = sold.marketDay?.last;
  const counted = report && report !== village.marketDay?.last ? countEarnings(sold, report, speed) : sold;
  const week = weekAt(now, speed);
  const turned = drawJobs(turnSeason(turnWeek(counted, week), seasonAt(now, speed)), week);
  return drawTownOrder(drawGoal(spreadRumour(holdFestival(turned, now, speed), now, speed)), now, speed);
}
