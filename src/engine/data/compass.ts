import type { WorldMap } from '../world/travel';
import type { DialogueDef } from '../dialogue/dialogue';
import type { MapDef } from './types';

/**
 * Directions people give, held to the world map (north up: x grows east, y grows south). A player who steers by what they
 * are told must get there. Only what can be told for certain is checked: a sentence that sets one mapped place in a direction
 * from another ("Dry Wells, a day east of Shale"), and a direction to a mapped place from where the words are said or from a
 * place just named ("Shale's north", "south toward Openfield"), and a road said to run where no road goes. A direction inside a place, a road that "runs on", or a place
 * the map does not know is left alone; where the words cannot be checked, prefer words without a compass.
 */

export interface CompassSources {
  maps: Record<string, MapDef>;
  dialogues: Record<string, DialogueDef>;
  /** Everything else that is read rather than said (quests, leads, letters, items ...), by a name for the report. */
  read: Record<string, unknown>;
}

interface Spot { id: string; x: number; y: number; names: string[]; /** Where its roads go. */ roads: { x: number; y: number }[] }

/** What people call a place besides the name on the map. */
const CALLED: Record<string, string[]> = {
  cistern9: ['Knock', 'the salt cut'],
  rustdogs: ['Exit Fourteen', 'the overpass'],
  tollhouse: ['Tollhouse 9', 'the Tollhouse'],
  meridian: ['Meridian', 'the city'],
  lm_sallow_01: ['the salt-pan wreck'],
  lm_sallow_02: ['the windpump graveyard'],
  lm_flats_01: ['the stilted freeway'],
  hamlet_shore: ['Gull Stilts', 'the Stilts'],
  rigs: ['the Rigs'],
  sump: ['the Sump'],
  skirts: ['the Skirts'],
  orchard: ['the Burnt Orchard'],
};

/** Maps that are part of a place: its own map, and those that share its prefix (the city's districts, the Skirts' pits). */
const PART: [RegExp, string][] = [
  [/^md_/, 'meridian'], [/^dk_/, 'meridian'], [/^hs_/, 'skirts'], [/^hc_/, 'halcyon'], [/^tm_/, 'mine_teeth'], [/^ds_rig/, 'rigs'], [/^c9_/, 'cistern9'], [/^cistern4$/, 'sump'],
];

/** Further off than this from the way the words point, and the words are wrong (north-west still passes for west). */
const SLACK = 75;
/** A road's own direction is said more closely than a far place's. */
const ROAD_SLACK = 50;
const ANGLE: Record<string, number> = { north: 0, east: 90, south: 180, west: 270, 'north-east': 45, 'south-east': 135, 'south-west': 225, 'north-west': 315 };

const DIR = '(?<d>(?:north|south)[- ]?(?:east|west)|north|south|east|west)(?:ern|wards?)?';
const escape = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

export function compassPlaces(world: WorldMap): Spot[] {
  return Object.values(world.locations)
    // a place that moves has no direction
    .filter((l) => !(l as { moves?: unknown }).moves)
    .map((l) => ({
      id: l.id, x: l.x, y: l.y, names: CALLED[l.id] ?? [l.name],
      roads: world.routes.filter((r) => r.a === l.id || r.b === l.id).map((r) => world.locations[r.a === l.id ? r.b : r.a]).filter(Boolean),
    }));
}

/** How far off (degrees) `dir` is as the way from `a` to `b`. */
function off(a: { x: number; y: number }, b: { x: number; y: number }, dir: string): number {
  const bearing = (Math.atan2(b.x - a.x, a.y - b.y) * 180) / Math.PI;
  const d = Math.abs((((bearing - ANGLE[dir]) % 360) + 540) % 360 - 180);
  return 180 - Math.abs(180 - d);
}
const norm = (d: string) => { const s = d.toLowerCase().replace(' ', '-'); return s in ANGLE ? s : s.replace(/^(north|south)(east|west)$/, '$1-$2'); };

/** The faults in one text, said at one of `from` (nowhere certain when empty). */
export function compassFaults(text: string, spots: Spot[], from: Spot[] = []): string[] {
  const out: string[] = [];
  const names = spots.flatMap((s) => s.names.map((n) => ({ n, s }))).sort((a, b) => b.n.length - a.n.length);
  const P = `(?<p>${names.map((x) => escape(x.n)).join('|')})(?![\\w])`;
  const find = (n: string) => names.find((x) => x.n.toLowerCase() === n.toLowerCase())!.s;
  const all = [...text.matchAll(new RegExp(`(?<![\\w])${P}`, 'gi'))].map((m) => ({ at: m.index!, end: m.index! + m[0].length, s: find(m.groups!.p) }));
  const say = (d: string, a: Spot[], b: Spot, how: string) => {
    const near = a.filter((x) => x.id !== b.id);
    // Said nowhere certain: a fault only when it is wrong from nearly every place there is.
    const froms = near.length ? near : spots.filter((x) => x.id !== b.id);
    const wrong = froms.filter((x) => off(x, b, d) > SLACK).length;
    if (near.length ? wrong === froms.length : wrong > froms.length * 0.9) out.push(`"${how.trim()}": ${b.names[0]} is not ${d} of ${near.length ? near.map((x) => x.names[0]).join(' or ') : 'the road'}`);
  };
  // the places a direction may be reckoned from: where it is said and what was named before it; read rather than said, only
  // what the same sentence named
  const before = (i: number, not: Spot) => {
    const start = from.length ? 0 : Math.max(...['.', '!', '?', ';', '"'].map((c) => text.lastIndexOf(c, i - 1))) + 1;
    return [...new Set([...from, ...all.filter((p) => p.end <= i && p.at >= start).map((p) => p.s)])].filter((s) => s.id !== not.id);
  };

  // "Dry Wells, a day east of Shale"
  for (const m of text.matchAll(new RegExp(`\\b${DIR} (?:of|from) ${P}`, 'gi'))) {
    const b = find(m.groups!.p); const i = m.index!;
    const a = all.filter((p) => p.end <= i && !/[.!?;:"]/.test(text.slice(p.end, i)) && text.slice(p.end, i).split(/\s+/).length <= 7 && !/\b(and|to|from)\b/.test(text.slice(p.end, i))).pop();
    if (a && a.s.id !== b.id && off(b, a.s, norm(m.groups!.d)) > SLACK) out.push(`"${text.slice(a.at, i + m[0].length)}": ${a.s.names[0]} is not ${norm(m.groups!.d)} of ${b.names[0]}`);
  }
  // "north to Shale", "south by the old track toward Openfield", "east, to a dead shelter and the city"
  for (const m of text.matchAll(new RegExp(`\\b${DIR},? (?:(?:up|down|along|by|over|through)(?: [\\w'-]+){1,4} )?(?:to|toward|towards|into|through|for)(?: [\\w'-]+){0,6}? ${P}`, 'gi'))) {
    const b = find(m.groups!.p); const i = m.index!;
    if (/^['’]s\b/.test(text.slice(i + m[0].length))) continue;
    if (/\b(?:of|from|and|or|north|south|east|west)\b/i.test(m[0].slice(m.groups!.d.length, -m.groups!.p.length)) && !/ and $/.test(m[0].slice(0, -m.groups!.p.length))) continue;
    say(norm(m.groups!.d), before(i, b), b, m[0]);
  }
  // "Shale's north. A day", "the city is west, over the glass"
  for (const m of text.matchAll(new RegExp(`(?<![\\w])${P}(?:['’]s| is|, is| lies)(?: (?:far|a day|a day's walk|somewhere|to the))? ${DIR}(?=[.,;!?"]|$| of here| from here| up | down | along )`, 'gi'))) {
    const b = find(m.groups!.p);
    say(norm(m.groups!.d), before(m.index!, b), b, m[0]);
  }
  // "The highway runs on east", said where no road leaves that way
  if (from.length) for (const m of text.matchAll(new RegExp(`\\b(?:road|highway) (?:runs|goes)(?: on)? ${DIR}\\b`, 'gi'))) {
    const d = norm(m.groups!.d);
    if (from.every((s) => s.roads.length && s.roads.every((r) => off(s, r, d) > ROAD_SLACK))) out.push(`"${m[0]}": no road leaves ${from.map((x) => x.names[0]).join(' or ')} to the ${d}`);
  }
  return out;
}

const strings = (o: unknown, path: string, out: [string, string][], seen: Set<unknown>): void => {
  if (typeof o === 'string') { if (o.includes(' ')) out.push([path, o]); return; }
  if (!o || typeof o !== 'object' || seen.has(o)) return;
  seen.add(o);
  for (const [k, v] of Object.entries(o)) strings(v, `${path}.${k}`, out, seen);
};

/** Every direction in the content that contradicts the map. */
export function validateCompass(world: WorldMap, src: CompassSources): string[] {
  const spots = compassPlaces(world); const byId = new Map(spots.map((s) => [s.id, s]));
  const place = new Map<string, Spot>();
  for (const l of Object.values(world.locations)) if ((l as { map?: string }).map && byId.has(l.id)) place.set((l as { map: string }).map, byId.get(l.id)!);
  const placeOf = (map: string): Spot | undefined => place.get(map) ?? byId.get(PART.find(([re]) => re.test(map))?.[1] ?? '');
  // where each conversation is had: where its owner stands, and where a prop or a trigger opens it
  const said = new Map<string, Set<Spot>>(); const owner = new Map<string, Set<Spot>>();
  const add = (m: Map<string, Set<Spot>>, k: string, s: Spot) => m.set(k, (m.get(k) ?? new Set()).add(s));
  for (const m of Object.values(src.maps)) {
    const s = placeOf(m.id); if (!s) continue;
    for (const n of m.npcs ?? []) { add(owner, n.def, s); if ((n as { dialogue?: string }).dialogue) add(said, (n as { dialogue: string }).dialogue, s); }
    for (const t of Object.values(m.talk ?? {})) add(said, t.dialogue, s);
  }
  const out: string[] = [];
  const check = (o: unknown, path: string, from: Spot[]) => {
    const list: [string, string][] = []; strings(o, path, list, new Set());
    for (const [p, t] of list) for (const f of compassFaults(t, spots, from)) out.push(`compass: ${p}: ${f}`);
  };
  for (const m of Object.values(src.maps)) { const s = placeOf(m.id); check({ exits: m.exits, triggers: m.triggers, extras: m.extras, talk: m.talk }, m.id, s ? [s] : []); }
  for (const [id, d] of Object.entries(src.dialogues)) check(d.nodes, id, [...(said.get(id) ?? []), ...(owner.get(d.owner) ?? [])]);
  for (const [k, v] of Object.entries(src.read)) check(v, k, []);
  return out;
}
