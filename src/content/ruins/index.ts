import { buildRuin, type RuinsDef } from '../../engine/world/ruins';
import { FINDS } from './finds';
import { BANDS, PLANS } from './plans';
import { ROOMS, STYLES, TABLES } from './rooms';
import { RUIN_SITES } from './sites';
import { TENANTS } from './tenants';

/** The ruins by the roads (P12): the buildings are put together here, once; who and what is in them, per game. */
export const RUINS: RuinsDef = {
  bands: BANDS, tables: TABLES, empty: 0.45, refillDays: 21, thins: 0.5,
  sites: RUIN_SITES,
  maps: Object.fromEntries(RUIN_SITES.map((s) => [s.id, buildRuin(s, PLANS.find((p) => p.id === s.plan)!, STYLES[s.style], ROOMS, BANDS[s.region])])),
  tenants: TENANTS, finds: FINDS,
};
