import type { Cond } from '../../engine/world/logic';

/**
 * Who a quest waits for can be gone for good: dead in a fight, or left and past asking back. A quest that only they could
 * finish ends then, as Ash's and Odile's did from the first; it would stand open in the notebook for the rest of the game
 * otherwise (tests/quests_end.test.ts). Left over a count of approval they can still be asked back, once.
 */
const ANY = (...c: Cond[]): Cond => ({ any: c });
const ALL = (...c: Cond[]): Cond => ({ all: c });
const F = (flag: string, eq?: string): Cond => (eq === undefined ? { flag } : { flag, eq });

export const WREN_GONE: Cond = ANY(
  { dead: 'npc_rd_03' },
  ...['away', 'block', 'concern', 'guild', 'longnight', 'sold'].map((why) => F('wren_left', why)),
  ALL(F('wren_left', 'floor'), { seen: 'wren.left.talk' }),
);
export const KES_GONE: Cond = ANY(
  ALL(F('kes_left'), { not: F('kes_left', 'floor') }),
  ALL(F('kes_left', 'floor'), { seen: 'kes.left.talk' }),
);
export const NINE_GONE: Cond = ANY(F('nine_gone'), F('nine_disposed'), F('a3_nine_struck'));
export const TAMSIN_GONE: Cond = ANY(F('a3_tamsin_dead'), F('tam_left', 'door'), F('tam_left', 'reserve'));
/** Petra Mason, who says the words at the burial ground. */
export const PETRA_SILENT: Cond = ANY(F('of_tobias_dead'), { dead: 'npc_of_02' });
