/**
 * A number that looks random but is always the same for the same text (FNV-1a with a final mix, so similar texts give
 * unrelated numbers). What is drawn this way needs no saving.
 */
export function hash(text: string): number {
  let h = 0x811c9dc5;
  for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 0x01000193);
  h = Math.imul(h ^ (h >>> 16), 0x85ebca6b);
  h = Math.imul(h ^ (h >>> 13), 0xc2b2ae35);
  return (h ^ (h >>> 16)) >>> 0;
}

/** The same as a share from 0 up to 1. */
export const chance = (text: string): number => hash(text) / 2 ** 32;
