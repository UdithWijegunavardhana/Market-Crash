import { RoomError } from '@party/engine';

/** Client to server. Answered with an Ack, like the village events. */
export const AccountEvents = {
  /** Gives the open farm a login and password, or changes the password it has. */
  Protect: 'account:protect',
  /** Opens a farm on a new device. Answered with a FarmKey. */
  SignIn: 'account:signIn',
  /** Makes this device's key useless. */
  SignOut: 'account:signOut',
} as const;

/** Answer to open, protect and sign in. */
export interface AccountInfo {
  /** Null while the farm only lives on its own devices. */
  login: string | null;
}

export interface Credentials {
  login: string;
  password: string;
}

const LOGIN = /^[a-z0-9_]{3,20}$/;
export const MIN_PASSWORD = 8;
const MAX_PASSWORD = 72;

/** Checks what a player typed. Logins ignore case and spaces around them. */
export function parseCredentials(login: unknown, password: unknown): Credentials {
  const name = typeof login === 'string' ? login.trim().toLowerCase() : '';
  if (!LOGIN.test(name)) throw new RoomError('bad_request', 'A login has 3 to 20 letters, numbers or _');
  if (typeof password !== 'string' || password.length < MIN_PASSWORD) throw new RoomError('bad_request', `The password needs at least ${MIN_PASSWORD} characters`);
  if (password.length > MAX_PASSWORD) throw new RoomError('bad_request', `The password can have at most ${MAX_PASSWORD} characters`);
  return { login: name, password };
}
