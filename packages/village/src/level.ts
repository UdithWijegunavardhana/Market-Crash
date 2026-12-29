const XP_STEP = 20;
export const MAX_LEVEL = 20;

/** Experience needed in all to reach a level. The first levels come quickly, the last crops take weeks. */
export const xpFor = (level: number): number => XP_STEP * (level - 1) * level * (level + 1);

/** @param xp Experience in all. */
export function levelOf(xp: number): number {
  let level = 1;
  while (level < MAX_LEVEL && xp >= xpFor(level + 1)) level++;
  return level;
}
