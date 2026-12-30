import type { Socket } from 'socket.io';

/**
 * Where a device connects from. Behind a proxy that adds the real address, set TRUST_PROXY=1, or all players would count
 * as one. Without such a proxy it must stay off, because then anyone could write any address there.
 */
export function addressOf({ handshake }: Socket): string {
  const forwarded = process.env.TRUST_PROXY === '1' ? handshake.headers['x-forwarded-for'] : undefined;
  return String(forwarded ?? '').split(',').at(-1)!.trim() || handshake.address;
}
