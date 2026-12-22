import type { Cond, Effect } from '../../engine/world/logic';

/**
 * Implants used outside a fight: what an option asks for (the working ability, not the piece, so that a dead port or another make of the
 * same thing reads right) and the Drift a use puts on the body. The numbers are Core's (`Bionics` in Core/Stats/Bionics.cs) and an option says its
 * own ("Drift +5"); the test `EveryOptionThatUsesAnImplantPaysItsDrift` holds the three together.
 */
export const LINK: Cond = { ability: 'chrome_grid_link' };
export const ARM: Cond = { ability: 'chrome_breaker_arm' };
export const VOICE: Cond = { ability: 'chrome_mimic_voice' };
export const FACES: Cond = { ability: 'chrome_face_recall' };
export const LINK_USED: Effect = { drift: 5 };
export const ARM_USED: Effect = { drift: 4 };
export const VOICE_USED: Effect = { drift: 3 };
