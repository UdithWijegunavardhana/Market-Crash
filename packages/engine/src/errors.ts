export type RoomErrorCode =
  | 'not_found'
  | 'full'
  | 'not_host'
  | 'bad_state'
  | 'bad_move'
  | 'not_allowed'
  | 'bad_request'
  | 'not_ready';

export class RoomError extends Error {
  constructor(public readonly code: RoomErrorCode, message: string) {
    super(message);
    this.name = 'RoomError';
  }
}
