import { GameRegistry } from '@party/engine';
import { farmingGame } from '@party/farming';

/** Every game the server can host. A new game is one more register() call. */
export function createRegistry(): GameRegistry {
  return new GameRegistry().register(farmingGame);
}
