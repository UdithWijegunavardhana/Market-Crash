import { RoomError } from '@party/engine';

/** Client to server unless noted. Answered with an Ack, like the village events. */
export const AccountEvents = {
  /** Makes an account and moves the farms of this device into it. Answered with a Session. */
  SignUp: 'account:signUp',
  /** Answered with a Session. */
  SignIn: 'account:signIn',
  /** Signs in again with the token of a Session, after every connect. */
  Resume: 'account:resume',
  Password: 'account:password',
  /** Makes this device's token useless. */
  SignOut: 'account:signOut',
  /** Server to client: a PlayerSnapshot after every change, or null when this device was signed out. */
  State: 'account:state',
} as const;

export interface Session {
  login: string;
  /** Signs this device in again. The client must keep it. */
  token: string;
  /** Farm keys from this device whose farms now belong to the account. The others stay good. */
  claimed: string[];
}

/** friend: both agreed. asked: you asked them. asks: they asked you. */
export type FriendStatus = 'friend' | 'asked' | 'asks';

/** Everything around the farms of a signed-in player. */
export interface PlayerSnapshot {
  login: string;
  farms: {
    farmId: string;
    /** Code of its village. */
    code: string;
    /** Whether it is a village made to play with friends, and not the player's own farm. */
    friends: boolean;
    /** Names of everyone with a farm there. */
    farmers: string[];
  }[];
  friends: { login: string; online: boolean; status: FriendStatus }[];
  /** Villages that friends want this player to join. */
  invites: { code: string; from: string; farmers: string[] }[];
}

export interface Credentials {
  login: string;
  password: string;
}

const LOGIN = /^[a-z0-9_]{3,20}$/;
export const MIN_PASSWORD = 8;
const MAX_PASSWORD = 72;

/** Logins ignore case and spaces around them. */
export function parseLogin(login: unknown): string {
  const name = typeof login === 'string' ? login.trim().toLowerCase() : '';
  if (!LOGIN.test(name)) throw new RoomError('bad_request', 'A login has 3 to 20 letters, numbers or _');
  return name;
}

export function parsePassword(password: unknown): string {
  if (typeof password !== 'string' || password.length < MIN_PASSWORD) throw new RoomError('bad_request', `The password needs at least ${MIN_PASSWORD} characters`);
  if (password.length > MAX_PASSWORD) throw new RoomError('bad_request', `The password can have at most ${MAX_PASSWORD} characters`);
  return password;
}

/** Checks what a player typed. */
export const parseCredentials = (login: unknown, password: unknown): Credentials => ({ login: parseLogin(login), password: parsePassword(password) });
