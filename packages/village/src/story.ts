import { villageCrop } from './crops';
import { type DealsDone, vowText } from './deals';
import type { MarketDayReport } from './marketDay';
import { A_LOT, type Rumour } from './rumour';
import type { Village } from './rules';

const KEPT = 6;
const MOST_VOWS = 3;
const NUMBERS = ['No', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight'];

/** What is told about a market day afterwards. */
export interface MarketStory {
  day: number;
  /** Full sentences, the most important first. */
  lines: string[];
}

/** Adds the story of a market day, and forgets the oldest one. Newest first. */
export const tellStory = (village: Village, report: MarketDayReport, rumour?: Rumour): MarketStory[] =>
  [{ day: report.day, lines: [...storyOf(report, rumour), ...dealLines(village, report.day)] }, ...(village.stories ?? [])].slice(0, KEPT);

export function storyOf(report: MarketDayReport, rumour?: Rumour): string[] {
  return [priceLine(report), winnerLine(report), wantedLine(report), rumourLine(report, rumour), shopkeeperLine(report), guessLine(report)].filter((line) => line !== null);
}

/** How far a price is from the usual one, up or down. Half of it is as surprising as double. */
const surprise = ({ price, usualPrice }: MarketDayReport['crops'][number]): number => Math.abs(Math.log(Math.max(1, price) / usualPrice));

/** The crop with the most surprising price. */
function priceLine({ crops, farms }: MarketDayReport): string {
  const { crop, price, usualPrice } = crops.reduce((top, sale) => (surprise(sale) > surprise(top) ? sale : top));
  const percent = Math.round((100 * (price - usualPrice)) / usualPrice);
  if (percent === 0) return 'Every crop sold at about its usual price.';
  const sellers = farms.filter(({ cart }) => cart[crop]);
  const who = sellers.length === 1 ? (percent > 0 && farms.length > 1 ? `Only ${sellers[0].name}` : sellers[0].name) : `${NUMBERS[sellers.length]} farmers`;
  return `${who} brought ${villageCrop(crop).many}, ${percent > 0 ? 'and the price rose' : 'so the price fell'} by ${Math.abs(percent)}%.`;
}

function winnerLine({ farms }: MarketDayReport): string | null {
  const sellers = farms.filter(({ earned }) => earned > 0);
  if (sellers.length < 2) return null;
  const most = Math.max(...sellers.map(({ earned }) => earned));
  return `${namesOf(sellers.filter(({ earned }) => earned === most))} earned the most: ${most} coins.`;
}

function wantedLine({ crops, wanted }: MarketDayReport): string | null {
  return crops.some(({ crop }) => crop === wanted) ? null : `The town wanted ${villageCrop(wanted).many}, but nobody brought any.`;
}

function rumourLine({ farms }: MarketDayReport, rumour?: Rumour): string | null {
  if (!rumour || rumour.kind === 'quiet') return null;
  const biggest = Math.max(...farms.map(({ cart }) => cart[rumour.crop] ?? 0));
  const isTrue = biggest >= (rumour.kind === 'lots' ? A_LOT : 1);
  return `The rumour about ${villageCrop(rumour.crop).many} was ${isTrue ? 'true' : 'wrong'}.`;
}

function shopkeeperLine({ farms }: MarketDayReport): string | null {
  const clever = farms.filter(({ fixed }) => fixed);
  return clever.length === 0 ? null : `${namesOf(clever)} had a fixed price from the shopkeeper.`;
}

/** Broken promises first. */
function dealLines({ dealsDone, farms }: Village, day: number): string[] {
  if (dealsDone?.day !== day) return [];
  const nameOf = (id: string) => farms.find((farm) => farm.id === id)!.name;
  const line = (vow: DealsDone['vows'][number]) => `${nameOf(vow.farm)} promised ${nameOf(vow.to)} to ${vowText(vow)}, and ${vow.kept ? 'kept' : 'broke'} the promise.`;
  return [...dealsDone.vows].sort((a, b) => Number(a.kept) - Number(b.kept)).slice(0, MOST_VOWS).map(line);
}

function guessLine({ farms }: MarketDayReport): string | null {
  const right = farms.filter((farm) => farm.guessed?.right);
  return right.length === 0 ? null : `${namesOf(right)} guessed the crowded crop.`;
}

function namesOf(farms: { name: string }[]): string {
  const names = farms.map(({ name }) => name);
  return names.length === 1 ? names[0] : `${names.slice(0, -1).join(', ')} and ${names.at(-1)}`;
}

