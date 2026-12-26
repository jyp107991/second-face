import { CHROME, FACTIONS, FAMILIES, LETTERS, REGIONS, WORLD_MAP, CONCLUSIONS, DIALOGUES, ITEMS, LEADS, MAPS, NPCS, PERKS, QUESTS, ROAD_ENCOUNTERS, SETTLEMENTS, TRAITS, WORLD_EVENTS } from '../src/content';
import { validateContent } from '../src/engine/data/validate';
import { checkCoverage } from '../src/engine/data/coverage';
import { validateCompass } from '../src/engine/data/compass';
import { ACT_LEVEL, REFERENCE_BUILDS } from '../src/content/rules/builds';
import { JOBS } from '../src/content/jobs';
import { validateJobs } from '../src/engine/world/jobs';
import { ROLES } from '../src/engine/data/outfits';
import { PLACE_LEVEL } from '../src/content/npcs/threat';
import { RUINS } from '../src/content/ruins';
import { validateRuins } from '../src/engine/world/ruins';
import { validatePlaces } from '../tools/port/whither';
import { readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';

/** Empty .meta files under the Unity project (a write cut short by a full disk): Unity ignores the asset beside each one, so
 * a garment or texture silently drops out of the game (P4.15b pitfall). */
function emptyMetas(dir: string): string[] {
  if (!existsSync(dir)) return [];
  const out: string[] = [];
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    const st = statSync(p);
    if (st.isDirectory()) out.push(...emptyMetas(p));
    else if (name.endsWith('.meta') && st.size === 0) out.push(`empty Unity meta file (asset ignored): ${p}`);
  }
  return out;
}

/** Every place where people can turn on the player says how dangerous it is, and nobody there holds an empty gun. */
function threats(): string[] {
  const out: string[] = [];
  for (const m of Object.values(MAPS)) for (const p of m.npcs ?? []) {
    const d = NPCS[p.def]; if (!d?.hostileIf || /^(dev|bench|ruin|wild)_/.test(m.id)) continue;
    if (PLACE_LEVEL[m.id] === undefined) out.push(`threat: ${m.id} has people who can turn (${p.def}) and no level in PLACE_LEVEL`);
    for (const i of d.equip ?? []) { const a = ITEMS[i]?.weapon?.ammo; if (a && !(d.inventory ?? []).some(([x]) => ITEMS[x]?.ammo?.type === a)) out.push(`threat: ${d.id} carries ${i} and no rounds for it`); }
  }
  return [...new Set(out)];
}

const errs = [
  ...threats(),
  ...validateContent({ maps: MAPS, items: ITEMS, perks: PERKS, traits: TRAITS, npcs: NPCS, dialogues: DIALOGUES, quests: QUESTS, leads: LEADS, conclusions: CONCLUSIONS, settlements: SETTLEMENTS, chrome: CHROME, regions: REGIONS, worldMap: WORLD_MAP, factions: FACTIONS, letters: LETTERS, families: FAMILIES }),
  ...validateCompass(WORLD_MAP, { maps: MAPS, dialogues: DIALOGUES, read: { quests: QUESTS, leads: LEADS, conclusions: CONCLUSIONS, letters: LETTERS, items: ITEMS, events: WORLD_EVENTS, roads: ROAD_ENCOUNTERS, settlements: SETTLEMENTS } }),
  ...validatePlaces({ quests: QUESTS, dialogues: DIALOGUES, npcs: NPCS, maps: MAPS }),
  ...checkCoverage(QUESTS, REFERENCE_BUILDS, ACT_LEVEL),
  ...validateJobs(JOBS, { settlements: SETTLEMENTS, items: ITEMS, maps: MAPS, factions: FACTIONS, regions: REGIONS, worldMap: WORLD_MAP, roles: ROLES }),
  ...validateRuins(RUINS, { items: ITEMS, roles: ROLES, regions: REGIONS, maps: MAPS, worldMap: WORLD_MAP }),
  ...emptyMetas('unity/Assets'),
];
if (errs.length) {
  console.error(`Content validation failed (${errs.length}):`);
  for (const e of errs) console.error('  - ' + e);
  process.exit(1);
}
console.log(`Content OK: ${Object.keys(MAPS).length} maps, ${Object.keys(ITEMS).length} items, ${Object.keys(TRAITS).length} traits, ${Object.keys(PERKS).length} perks, ${Object.keys(DIALOGUES).length} dialogues, ${Object.keys(QUESTS).length} quests`);
