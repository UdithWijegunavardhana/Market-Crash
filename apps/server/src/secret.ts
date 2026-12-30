import { createHash, randomBytes, randomInt } from 'node:crypto';

/** A random text that nobody can guess. Only its hash is saved. */
export const newSecret = (): string => randomBytes(32).toString('base64url');

const CODE_LETTERS = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
const CODE_GROUPS = 4;
const GROUP_LENGTH = 4;

/** A secret to write down on paper, such as "K7WM-3XQA-9TBN-HR4E". It has no letters that look alike. */
export const newRecoveryCode = (): string =>
  Array.from({ length: CODE_GROUPS }, () => Array.from({ length: GROUP_LENGTH }, () => CODE_LETTERS[randomInt(CODE_LETTERS.length)]).join('')).join('-');

/** Ignores case, spaces and dashes, as people type codes in many ways. */
export const hashRecoveryCode = (code: unknown): string => hashSecret(typeof code === 'string' ? code.toUpperCase().replace(/[^A-Z0-9]/g, '') : '');

export const hashSecret = (secret: unknown): string =>
  createHash('sha256')
    .update(typeof secret === 'string' ? secret : '')
    .digest('hex');
