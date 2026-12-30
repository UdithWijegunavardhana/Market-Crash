import { drawGoal } from './goal';
import { settleMarketDay } from './marketDay';
import { countEarnings, turnWeek, weekAt } from './ranking';
import type { Village } from './rules';
import { spreadRumour } from './rumour';

/** Everything that happens by itself as time passes. Returns the same village if there is no news. */
export function upToDate(village: Village, now: number, speed = 1): Village {
  const sold = settleMarketDay(village, now, speed);
  const report = sold.marketDay?.last;
  const counted = report && report !== village.marketDay?.last ? countEarnings(sold, report, speed) : sold;
  return drawGoal(spreadRumour(turnWeek(counted, weekAt(now, speed)), now, speed));
}
