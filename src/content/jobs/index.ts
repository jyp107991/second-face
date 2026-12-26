import type { JobsDef } from '../../engine/world/jobs';
import { ARMS, BANDS, BOARDS, MAPS } from './boards';
import { BOUNTY } from './bounty';
import { CARRY } from './carry';
import { DEBT } from './debt';
import { LOST } from './lost';
import { MEND } from './mend';
import { SALVAGE } from './salvage';
import { WATCH } from './watch';

/** Paid work for strangers (docs/DESIGN.md §2e.7). */
export const JOBS: JobsDef = { papers: 3, refillDays: 3, thins: 0.97, bands: BANDS, boards: BOARDS, maps: MAPS, arms: ARMS, templates: [CARRY, BOUNTY, LOST, SALVAGE, MEND, DEBT, WATCH] };
