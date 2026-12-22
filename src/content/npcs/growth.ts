import type { GrowthDef, NpcDef } from '../../engine/npc/defs';

/**
 * How the people who travel with the player grow (Core `Npc/Growth.cs`): they keep the player's level, their skill points
 * go where their own hands do (the shares), and their perks are taken in this order as each comes within reach. Only
 * perks that work on the one who has them: the talkers', traders' and leaders' ones are read off the player.
 */
const GROWTH: Record<string, GrowthDef> = {
  npc_c9_03: {
    skills: { melee: 4, firearms: 2, stealth: 2, medicine: 1, survival: 1 },
    perks: ['toughness', 'quick_draw', 'cleave', 'lifegiver', 'pack_mule', 'bonebreaker', 'double_tap', 'last_stand', 'shadow_strike', 'gunslinger', 'suppressing_fire'],
  },
  npc_hs_01: {
    skills: { arc: 4, science: 2, security: 2, mechanics: 2, stealth: 1 },
    perks: ['quick_draw', 'marksman', 'arc_tuner', 'educated', 'night_walker', 'lifegiver', 'overwatch', 'toughness', 'mechanics_eye', 'last_stand', 'shadow_strike'],
  },
  npc_md_nine: {
    skills: { arc: 4, science: 2, security: 2, medicine: 2, speech: 1 },
    perks: ['marksman', 'arc_tuner', 'field_medic', 'hold_the_line', 'tough_as_nails', 'toughness', 'sniper_eye', 'lifegiver', 'adrenaline', 'last_stand', 'educated', 'quick_draw'],
  },
  npc_nb_03: {
    skills: { firearms: 4, medicine: 2, speech: 2, survival: 2, barter: 1 },
    perks: ['quick_draw', 'double_tap', 'marksman', 'field_medic', 'gunslinger', 'toughness', 'lifegiver', 'night_walker', 'last_stand', 'educated', 'suppressing_fire'],
  },
  npc_of_03: {
    skills: { firearms: 3, melee: 3, medicine: 2, survival: 1 },
    perks: ['tough_as_nails', 'toughness', 'hold_the_line', 'brute', 'cleave', 'field_medic', 'charge', 'lifegiver', 'adrenaline', 'last_stand', 'double_tap', 'bonebreaker'],
  },
  npc_rd_03: {
    skills: { firearms: 4, stealth: 3, security: 2, survival: 1 },
    perks: ['quick_draw', 'marksman', 'night_walker', 'double_tap', 'shadow_strike', 'gunslinger', 'sniper_eye', 'overwatch', 'trick_shot', 'lifegiver', 'toughness', 'last_stand', 'educated'],
  },
  npc_sh_17: {
    skills: { firearms: 3, stealth: 3, melee: 2, survival: 1, medicine: 1 },
    perks: ['marksman', 'sniper_eye', 'double_tap', 'overwatch', 'trick_shot', 'night_walker', 'hold_the_line', 'quick_draw', 'lifegiver', 'toughness', 'adrenaline', 'last_stand'],
  },
};

/** The definitions with the growth of those who have one. */
export function grown(npcs: Record<string, NpcDef>): Record<string, NpcDef> {
  for (const [id, grows] of Object.entries(GROWTH)) {
    if (!npcs[id]) throw new Error(`growth: unknown person ${id}`);
    npcs[id] = { ...npcs[id], grows };
  }
  return npcs;
}
