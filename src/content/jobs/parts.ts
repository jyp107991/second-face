import type { CheckDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import type { JobOutcomeDef, JobResultDef, JobTellDef } from '../../engine/world/jobs';

/** Short forms for the job tables. */
export const check = (skill: NonNullable<CheckDef['skill']>, dc: number): CheckDef => ({ skill, dc });
export const tell = (text: string, result: string, by?: { check: CheckDef; fail: string }, cond?: Cond): JobTellDef => ({ text, result, ...(by ?? {}), ...(cond ? { if: cond } : {}) });
export const out = (journal: string, asked: string, ...tells: JobTellDef[]): JobOutcomeDef => ({ journal, asked, tells });
/** Settled where it happened. */
export const over = (journal: string, result: string): JobOutcomeDef => ({ journal, result });
export const res = (said: string, journal: string, r: { pay?: number; xp?: number; standing?: number; news?: string; respect?: number; effects?: Effect[]; end?: 'done' | 'failed' }): JobResultDef =>
  ({ said, journal, xp: 1, ...r });
/** Something that comes back days later, in a place. */
export const later = (id: string, days: number, effects: Effect[]): Effect => ({ after: { id, minutes: days * 1440, effects } });
