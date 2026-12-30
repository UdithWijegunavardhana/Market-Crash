import { Logger } from '@nestjs/common';
import { type Ack, RoomError } from '@party/engine';

const log = new Logger('Gateway');

/** Runs an action and wraps the result in an Ack. Only RoomError messages reach the player. */
export function answer<T>(action: () => T): Ack<T> {
  try {
    return { ok: true, data: action() };
  } catch (e) {
    return refusal(e);
  }
}

/** The same for actions that take a while. */
export async function answerLater<T>(action: () => Promise<T>): Promise<Ack<T>> {
  try {
    return { ok: true, data: await action() };
  } catch (e) {
    return refusal(e);
  }
}

function refusal(e: unknown): Ack<never> {
  if (e instanceof RoomError) return { ok: false, error: e.message, code: e.code };
  log.error(e);
  return { ok: false, error: 'Something went wrong' };
}
