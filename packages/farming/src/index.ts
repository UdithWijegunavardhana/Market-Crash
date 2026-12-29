import type { GameModule, PhaseSpec, PlayerId } from '@party/engine';
import {
  botBluff,
  botPlan,
  CROPS,
  DEFAULT_CONFIG,
  type CropDef,
  type FarmingConfig,
  type FarmingState,
  type HarvestReport,
  type MarketEvent,
  type PlantMove,
  landPrice,
  LAND_VALUE,
  MAX_PLOTS,
  netWorth,
  nextSeason,
  resolveHarvest,
  setupFarm,
  validatePlant,
} from './rules';

export * from './rules';

/** What a single player sees. Other players' plans for the current season are never included. */
export interface FarmingView {
  season: number;
  seasons: number;
  stage: FarmingState['stage'];
  crops: readonly CropDef[];
  forecast: MarketEvent;
  standings: { playerId: PlayerId; name: string; money: number; plots: number; netWorth: number }[];
  /** Most recent harvest first. Everyone's plantings are public once harvested: that is how bluffs get caught. */
  history: HarvestReport[];
  me: { money: number; plots: number; landPrice: number; maxPlots: number; landValue: number } | null;
}

const clampInt = (v: unknown, lo: number, hi: number, fallback: number) =>
  typeof v === 'number' && Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v))) : fallback;

export const farmingGame: GameModule<FarmingState, PlantMove, FarmingConfig> = {
  id: 'farming',
  title: 'Market Crash',
  minPlayers: 2,
  maxPlayers: 8,
  defaultConfig: DEFAULT_CONFIG,

  sanitizeConfig(current, patch) {
    const p = (patch ?? {}) as Partial<Record<keyof FarmingConfig, unknown>>;
    return {
      seasons: clampInt(p.seasons, 3, 20, current.seasons),
      talkSeconds: clampInt(p.talkSeconds, 0, 120, current.talkSeconds),
      plantSeconds: clampInt(p.plantSeconds, 10, 180, current.plantSeconds),
      harvestSeconds: clampInt(p.harvestSeconds, 5, 60, current.harvestSeconds),
    };
  },

  setup: ({ players, config, rng }) => setupFarm(players, config, rng),

  phase(state): PhaseSpec {
    const s = state.season;
    const n = state.config.seasons;
    switch (state.stage) {
      case 'talk':
        return { kind: 'timed', id: 'talk', label: `Season ${s}/${n}: market talk`, durationMs: state.config.talkSeconds * 1000, chat: true };
      case 'plant':
        return { kind: 'secret', id: 'plant', label: `Season ${s}/${n}: plant in secret`, durationMs: state.config.plantSeconds * 1000, chat: true };
      case 'harvest':
        return { kind: 'timed', id: 'harvest', label: `Season ${s}/${n}: harvest`, durationMs: state.config.harvestSeconds * 1000, chat: true };
      case 'end':
        return { kind: 'end', id: 'end', label: 'Final results', chat: true };
    }
  },

  parseMove(state, playerId, raw) {
    const farmer = state.farmers.find((f) => f.id === playerId);
    if (!farmer) return { ok: false, error: 'You are not farming in this game' };
    return validatePlant(farmer, raw);
  },

  resolve(state, input, rng) {
    switch (state.stage) {
      case 'talk':
        return { ...state, stage: 'plant' };
      case 'plant':
        return resolveHarvest(state, input.moves, rng);
      case 'harvest':
        return nextSeason(state, rng);
      default:
        return state;
    }
  },

  view(state, viewer): FarmingView {
    const me = viewer ? state.farmers.find((f) => f.id === viewer) : undefined;
    return {
      season: state.season,
      seasons: state.config.seasons,
      stage: state.stage,
      crops: CROPS,
      forecast: state.forecast,
      standings: state.farmers
        .map((f) => ({ playerId: f.id, name: f.name, money: f.money, plots: f.plots, netWorth: netWorth(f) }))
        .sort((a, b) => b.netWorth - a.netWorth),
      history: [...state.history].reverse(),
      me: me
        ? { money: me.money, plots: me.plots, landPrice: landPrice(me.plots), maxPlots: MAX_PLOTS, landValue: LAND_VALUE }
        : null,
    };
  },

  result(state) {
    if (state.stage !== 'end') return null;
    const ranking = state.farmers
      .map((f) => ({ playerId: f.id, score: netWorth(f) }))
      .sort((a, b) => b.score - a.score);
    const best = ranking[0]?.score;
    return {
      ranking,
      winners: ranking.filter((r) => r.score === best).map((r) => r.playerId),
      summary: 'Net worth = cash + land',
    };
  },

  botMove: (state, playerId, rng) => botPlan(state, playerId, rng),
  botChat: (state, _playerId, rng) => (state.stage === 'harvest' && rng.next() < 0.5 ? undefined : botBluff(rng)),
  // A player who runs out of time leaves their fields fallow.
  timeoutMove: () => undefined,
};

export default farmingGame;
