import type { NpcDef, NpcPlacement } from '../../engine/npc/defs';
import { SKILL_INFO, type AttributeId, type SkillId } from '../../engine/stats/rules';
import { ITEMS } from '../items';

/**
 * How dangerous a place is (DESIGN §3.6): the level people first come to it at, measured by playing the whole story
 * (`npm run pacing`, the last table). Nobody's level follows the player's: a place is as hard as it is, whoever comes and
 * whenever, so going early is a risk one can take and coming back late is easier.
 */
export const PLACE_LEVEL: Record<string, number> = {
  cistern9: 1, c9_mouth: 1, shale: 3, orchard: 6, overpass: 6, tollhouse: 7, wheel: 7, signalhill: 8, drywells: 8, windpumps: 8, saltpan: 9,
  ninebridge: 9, openfield: 11, sump: 12, cistern4: 12,
  md_precinct: 13, md_bridgeward: 14, md_market: 14, md_ring: 14, md_lantern: 14, md_stacks: 14, md_stacks_9: 16, md_docks: 15, md_crown: 16, md_sink: 16, md_spire: 17, md_spire_top: 18, md_stacks_roof: 18,
  ds_stilts: 16, ds_rigs: 17, ds_rig_leg: 17, ds_wade: 17, ds_terminal: 18, rc_halt_e: 16, rc_yard: 16, rc_fourways: 17, rc_halt_w: 17, rc_kettle: 18,
  hs_skirts: 17, hs_six: 17, nw_sawtown: 17, nw_landing: 17, nw_bank: 17, nw_dam: 18, nw_gallery: 18, tm_trail: 17, tm_pit: 18, tm_level: 18,
  an_spindle: 19, an_glass: 19, an_pemberton: 20, an_hall: 20, an_kelso: 21, an_saddleback: 21, hc_terrace: 19, hc_clinic: 20, hc_board: 20, hc_works: 20,
  md_vault: 24,
};

/** Fights the story brings to a place later than one first sees it, by the flag that turns people. */
export const STORY_LEVEL: [prefix: string, level: number][] = [['a3_', 23], ['ln_', 18]];

/** Placements that come after a person's matter is settled: their strength is that of the place where it was not. */
const SETTLED = new Set(['npc_sq_10_counter']);

/** The level a definition is written at when it is neither a hand nor a master: written levels 2-8 are ranks round it. */
const RANK = 5;

const flagsIn = (c: unknown): string[] => [...JSON.stringify(c ?? null).matchAll(/"flag":"([^"]+)"/g)].map((m) => m[1]);

/** What fighters of a kind learn, in this order (one every few levels). */
const PERKS: Record<'melee' | 'ranged', string[]> = {
  ranged: ['marksman', 'double_tap', 'sniper_eye', 'last_stand', 'sniper_eye'],
  melee: ['charge', 'brute', 'lifegiver', 'last_stand', 'cleave', 'brute'],
};

/** What people who have lasted in hard places carry instead of what they began with: from this level, this for that. */
const REARMED: [level: number, from: string, to: string][] = [
  [12, 'w_zip38', 'w_pistol9'], [12, 'w_shiv', 'w_machete'], [15, 'w_revolver38', 'w_hand44'], [15, 'w_pipe', 'w_sledge'], [18, 'w_machete', 'w_filament'], [18, 'w_sledge', 'w_ram'],
];
/** What someone carries, with rounds for every gun they hold (two magazines where nothing was written). */
export function loaded(equip: string[], inventory: [string, number][]): [string, number][] {
  const l = [...inventory];
  for (const i of equip) {
    const w = ITEMS[i]?.weapon;
    if (w?.ammo && !l.some(([a]) => ITEMS[a]?.ammo?.type === w.ammo)) l.push([`a_${w.ammo}`, (w.magazine ?? 6) * 2]);
  }
  return l;
}

/**
 * The definitions with those who can turn on the player, or stand by them, brought to the level of the place they are met
 * in: health by the level, skill with what they carry, and what someone who has lived that long has learned. Written
 * levels keep their meaning as ranks (a hand, a hard man, a master), and skills written higher stay.
 */
export function threatened(npcs: Record<string, NpcDef>, maps: Record<string, { npcs?: NpcPlacement[] }>): Record<string, NpcDef> {
  const at: Record<string, number> = {};
  for (const [id, m] of Object.entries(maps)) for (const p of m.npcs ?? []) if (PLACE_LEVEL[id] !== undefined && !SETTLED.has(p.id ?? '')) at[p.def] = Math.min(at[p.def] ?? 99, PLACE_LEVEL[id]);
  for (const d of Object.values(npcs)) if (d.hostileIf || d.hostile || d.ally || d.grows) npcs[d.id] = { ...d, inventory: loaded(d.equip ?? [], d.inventory ?? []) };
  for (const d of Object.values(npcs)) {
    if ((!d.hostileIf && !d.ally) || d.grows || at[d.id] === undefined) continue;
    const turns = flagsIn(d.hostileIf ?? d.ally);
    const story = turns.length > 0 && turns.every((f) => STORY_LEVEL.some(([p]) => f.startsWith(p))) ? Math.max(...turns.map((f) => STORY_LEVEL.find(([p]) => f.startsWith(p))![1])) : 0;
    const place = Math.max(at[d.id], story);
    if (place <= 7) continue; // (the people of the first valley are as written)
    const level = Math.max(d.level, Math.round(place + (d.level - RANK) * 0.8));
    npcs[d.id] = { ...d, ...raised(d, level) };
  }
  return npcs;
}

function raised(d: NpcDef, level: number): Pick<NpcDef, 'level' | 'attrs' | 'skills' | 'perks' | 'equip' | 'inventory'> {
  const equip = (d.equip ?? []).map((i) => REARMED.find(([l, from]) => level >= l && from === i)?.[2] ?? i);
  const inventory = loaded(equip, d.inventory ?? []);
  const arms = equip.map((i) => ITEMS[i]?.weapon?.skill).filter((s): s is SkillId => !!s);
  const melee = arms.length === 0 || arms[0] === 'melee'; // (thrown knives and bottles are 'explosives')
  const attrs = { ...d.attrs }; const up = Math.floor(level / 8);
  for (const a of (melee ? ['brawn', 'reflex', 'grit'] : ['reflex', 'senses', 'grit']) as AttributeId[]) attrs[a] = Math.max(attrs[a] ?? 5, Math.min(9, (attrs[a] ?? 5) + up));
  const full = Object.fromEntries((['brawn', 'reflex', 'grit', 'wits', 'presence', 'senses', 'fortune'] as AttributeId[]).map((a) => [a, attrs[a] ?? 5])) as Record<AttributeId, number>;
  const skills = { ...d.skills }; const skilled = Math.min(100, 30 + 2.5 * level);
  for (const s of new Set<SkillId>([...arms, ...(arms.length ? [] : ['melee' as SkillId])])) skills[s] = Math.max(skills[s] ?? 0, Math.round(skilled - SKILL_INFO[s].base(full)));
  const perks: Record<string, number> = { ...d.perks };
  for (const p of PERKS[melee ? 'melee' : 'ranged'].slice(0, Math.floor((level - 2) / 3.5))) perks[p] = (perks[p] ?? 0) + 1;
  // (nobody without a plate on lasts in a hard place on their skin alone: scar, padding, chrome)
  const plate = Math.max(0, ...equip.map((i) => ITEMS[i]?.armor?.dt ?? 0));
  const hide = Math.min(plate >= 4 ? 0 : plate >= 2 ? 1 : 3, Math.floor((level - 5) / 5));
  if (hide > 0) perks.toughness = Math.max(perks.toughness ?? 0, hide);
  return { level, attrs, skills, perks, equip, inventory };
}
