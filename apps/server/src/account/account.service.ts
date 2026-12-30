import { Injectable } from '@nestjs/common';
import { RoomError } from '@party/engine';
import { type AccountInfo, type FarmKey, parseCredentials } from '@party/village';
import type { Socket } from 'socket.io';
import { VillageService } from '../village/village.service';
import { VillageStore } from '../village/village.store';
import { Attempts } from './attempts';
import { hashPassword, isPassword } from './password';

const TRIES_PER_LOGIN = 5;
const TRIES_PER_ADDRESS = 30;

/** Lets players reach their farm from any device with a login and password. */
@Injectable()
export class AccountService {
  private readonly perLogin = new Attempts(TRIES_PER_LOGIN);
  private readonly perAddress = new Attempts(TRIES_PER_ADDRESS);

  constructor(
    private readonly store: VillageStore,
    private readonly villages: VillageService,
  ) {}

  /** Changing the password signs out every other device, in case someone else knew the old one. */
  async protect(socket: Socket, login: unknown, password: unknown): Promise<AccountInfo> {
    const wanted = parseCredentials(login, password);
    const { farmId } = this.villages.viewing(socket);
    this.perAddress.count(socket.handshake.address);
    const passwordHash = await hashPassword(wanted.password);
    const { villageId, keyHash } = this.villages.viewing(socket, farmId);

    const current = this.store.loginOf(farmId);
    if (current && current !== wanted.login) throw new RoomError('bad_request', `This farm already has the login ${current}`);
    if (!current && this.store.account(wanted.login)) throw new RoomError('bad_request', 'Someone else has this login');
    this.store.saveAccount({ login: wanted.login, passwordHash, villageId, farmId }, keyHash);
    if (current) this.villages.closeOthers(socket);
    return { login: wanted.login };
  }

  async signIn(socket: Socket, login: unknown, password: unknown): Promise<FarmKey & AccountInfo> {
    const typed = parseCredentials(login, password);
    const { address } = socket.handshake;
    const tries = `${address} ${typed.login}`;
    this.perAddress.count(address);
    this.perLogin.count(tries);
    const account = this.store.account(typed.login);
    if (!(await isPassword(typed.password, account?.passwordHash)) || !account) throw new RoomError('not_allowed', 'Wrong login or password');
    this.perLogin.forgive(tries);
    return { ...this.villages.admit(socket, account), login: typed.login };
  }

  signOut(socket: Socket) {
    const { farmId, keyHash } = this.villages.viewing(socket);
    if (!this.store.loginOf(farmId)) throw new RoomError('bad_state', 'Set a login first, or you would lose this farm');
    this.villages.close(socket);
    this.store.removeKey(keyHash);
  }
}
