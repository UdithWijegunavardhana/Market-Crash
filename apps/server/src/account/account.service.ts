import { Injectable } from '@nestjs/common';
import { RoomError } from '@party/engine';
import { parseCredentials, parsePassword, type Session } from '@party/village';
import { randomUUID } from 'node:crypto';
import type { Socket } from 'socket.io';
import { hashSecret, newSecret } from '../secret';
import { VillageService } from '../village/village.service';
import { Attempts } from './attempts';
import { hashPassword, isPassword } from './password';
import { type Player, PlayerStore } from './player.store';
import { Players } from './players';

const TRIES_PER_LOGIN = 5;
const TRIES_PER_ADDRESS = 30;

/** Lets players reach all their farms from any device with a login and password. */
@Injectable()
export class AccountService {
  private readonly perLogin = new Attempts(TRIES_PER_LOGIN);
  private readonly perAddress = new Attempts(TRIES_PER_ADDRESS);

  constructor(
    private readonly store: PlayerStore,
    private readonly players: Players,
    private readonly villages: VillageService,
  ) {}

  async signUp(socket: Socket, login: unknown, password: unknown, keys: unknown): Promise<Session> {
    const wanted = parseCredentials(login, password);
    this.perAddress.count(socket.handshake.address);
    const passwordHash = await hashPassword(wanted.password);
    if (this.store.byLogin(wanted.login)) throw new RoomError('bad_request', 'Someone else has this login');
    const player = { id: randomUUID(), login: wanted.login };
    this.store.add(player, passwordHash);
    return this.start(socket, player, keys);
  }

  async signIn(socket: Socket, login: unknown, password: unknown, keys: unknown): Promise<Session> {
    const typed = parseCredentials(login, password);
    return this.start(socket, await this.check(socket, typed.login, typed.password), keys);
  }

  resume(socket: Socket, token: unknown) {
    const tokenHash = hashSecret(token);
    const player = this.store.byToken(tokenHash);
    if (!player) throw new RoomError('not_allowed', 'You were signed out. Sign in again.');
    this.players.attach(socket, { ...player, tokenHash });
  }

  /** Signs out every other device, in case someone else knew the old password. */
  async changePassword(socket: Socket, old: unknown, wanted: unknown) {
    const { login } = this.players.get(socket);
    const password = parsePassword(wanted);
    await this.check(socket, login, typeof old === 'string' ? old : '');
    const passwordHash = await hashPassword(password);
    const { id, tokenHash } = this.players.get(socket);
    this.store.changePassword(id, passwordHash, tokenHash);
    for (const other of this.players.othersOf(socket)) this.leave(other);
  }

  signOut(socket: Socket) {
    this.store.removeToken(this.players.get(socket).tokenHash);
    this.leave(socket);
  }

  private leave(socket: Socket) {
    this.villages.close(socket);
    this.players.dismiss(socket);
  }

  private start(socket: Socket, { id, login }: Player, keys: unknown): Session {
    const claimed = this.villages.claim(id, keys);
    const token = newSecret();
    this.store.addToken(id, hashSecret(token));
    this.players.attach(socket, { id, login, tokenHash: hashSecret(token) });
    return { login, token, claimed };
  }

  private async check(socket: Socket, login: string, password: string): Promise<Player> {
    const { address } = socket.handshake;
    const tries = `${address} ${login}`;
    this.perAddress.count(address);
    this.perLogin.count(tries);
    const player = this.store.byLogin(login);
    if (!(await isPassword(password, player?.passwordHash)) || !player) throw new RoomError('not_allowed', 'Wrong login or password');
    this.perLogin.forgive(tries);
    return player;
  }
}
