import { createHash, randomBytes } from 'node:crypto';

/** A random text that nobody can guess. Only its hash is saved. */
export const newSecret = (): string => randomBytes(32).toString('base64url');

export const hashSecret = (secret: unknown): string =>
  createHash('sha256')
    .update(typeof secret === 'string' ? secret : '')
    .digest('hex');
