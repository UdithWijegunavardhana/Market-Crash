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
  /** Sets a new password with the recovery code instead of the old one. Answered with a Session. */
  Recover: 'account:recover',
  /** Makes a new recovery code, for who knows the password. Answered with the code. */
  NewCode: 'account:newCode',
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
  /** Opens the account when the password is forgotten. Only sent when it is new, so the player must write it down. */
  recoveryCode?: string;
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
  /** Logins of players who cannot ask or invite this one. They are not told. */
  blocked: string[];
  /** False for accounts from before there were recovery codes. */
  hasRecoveryCode: boolean;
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
