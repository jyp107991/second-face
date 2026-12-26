// Where a quest's objective is met, worked out from the content: whoever or whatever settles its condition (the conversation that
// sets the flag, the thing that holds the item, the person who dies), and the map they are on. The compass and the map point
// there. What is shown never says more than the objective does: a person or a thing is marked only when its words name them, or send the
// player to speak with one whom they describe ("the widow"), otherwise only the place; and nothing is marked where several places could settle it (then it is the player's to find out).
import type { QuestDef } from '../../src/engine/quest/quest';

/* eslint-disable @typescript-eslint/no-explicit-any */
/** `thing`: one of the map's things to look at (`talk`) or to open (`containers`), by its key. `among`: several of the map's people, any of
 * whom may settle it, when its words send the player to each of them, by name or by the place they keep (the nearest is pointed at). */
export interface Whither { map: string; npc?: string; thing?: string; among?: string[] }
interface Content { quests: Record<string, QuestDef>; dialogues: Record<string, any>; npcs: Record<string, any>; maps: Record<string, any> }
interface Writer { map: string; npc?: string; thing?: string }

const key = (kind: string, id: unknown) => `${kind}:${String(id)}`;

/** What a list of effects writes, as keys. */
function writes(effects: unknown, out: Set<string>): void {
  const walk = (v: any): void => {
    if (!v || typeof v !== 'object') return;
    if (Array.isArray(v)) { v.forEach(walk); return; }
    if (typeof v.set === 'string' && v.value !== false) out.add(key('flag', v.set));
    if (typeof v.learn === 'string') out.add(key('knows', v.learn));
    if (typeof v.lead === 'string') out.add(key('lead', v.lead));
    if (typeof v.give === 'string') out.add(key('item', v.give));
    if (typeof v.recruit === 'string') out.add(key('inParty', v.recruit));
    if (typeof v.join === 'string') out.add(key('inParty', v.join));
    for (const k of ['effects', 'pass', 'fail', 'else', 'then']) if (v[k] && typeof v[k] === 'object') walk(v[k]);
    if (v.after && typeof v.after === 'object') walk(v.after.effects);
  };
  walk(effects);
}

/** Everything a conversation can write, whoever's node or answer does it. */
function treeWrites(tree: any): Set<string> {
  const out = new Set<string>();
  const walk = (v: any): void => {
    if (!v || typeof v !== 'object') return;
    if (Array.isArray(v)) { v.forEach(walk); return; }
    if (Array.isArray(v.effects)) writes(v.effects, out);
    for (const [k, e] of Object.entries(v)) if (k !== 'effects' && k !== 'if' && k !== 'check' && e && typeof e === 'object') walk(e);
  };
  walk(tree.nodes);
  return out;
}

export function writersOf(c: Content): Map<string, Writer[]> {
  const by = new Map<string, Writer[]>();
  const put = (k: string, w: Writer) => {
    const l = by.get(k) ?? [];
    if (!l.some((x) => x.map === w.map && x.npc === w.npc && x.thing === w.thing)) l.push(w);
    by.set(k, l);
  };
  const trees = new Map<string, Writer[]>();
  const speaks = (tree: unknown, w: Writer) => { if (typeof tree === 'string') trees.set(tree, [...(trees.get(tree) ?? []), w]); };
  for (const [map, m] of Object.entries(c.maps)) {
    for (const p of m.npcs ?? []) {
      const def = c.npcs[p.def];
      speaks(p.dialogue ?? def?.dialogue, { map, npc: p.def });
      for (const id of [p.def, p.id]) if (id) { put(key('dead', id), { map, npc: p.def }); put(key('out', id), { map, npc: p.def }); put(key('inParty', id), { map, npc: p.def }); }
      const own = new Set<string>();
      writes(def?.beaten, own);
      for (const [i] of def?.inventory ?? []) own.add(key('item', i));
      for (const i of def?.equip ?? []) own.add(key('item', i));
      for (const k of own) put(k, { map, npc: p.def });
    }
    for (const [thing, t] of Object.entries(m.talk ?? {}) as any[]) speaks(t.dialogue, { map, thing });
    for (const t of m.triggers ?? []) {
      const own = new Set<string>();
      writes(t.effects, own);
      for (const k of own) put(k, { map });
      for (const e of t.effects ?? []) if (e.event === 'talk') { const p = (m.npcs ?? []).find((n: any) => n.def === e.data?.npc || n.id === e.data?.npc); if (p) speaks(e.data?.dialogue ?? p.dialogue ?? c.npcs[p.def]?.dialogue, { map, npc: p.def }); }
    }
    for (const [thing, b] of Object.entries(m.containers ?? {}) as any[]) {
      const own = new Set<string>();
      writes(b.effects, own);
      for (const [i] of b.items ?? []) own.add(key('item', i));
      for (const k of own) put(k, { map, thing });
    }
  }
  for (const [id, tree] of Object.entries(c.dialogues)) {
    const who = trees.get(id);
    if (!who) continue;
    for (const k of treeWrites(tree)) for (const w of who) put(k, w);
  }
  return by;
}

/** The writers of a condition: any of several, or all of them where all must hold (null: something in it nobody on a map writes). */
function settle(cond: any, by: Map<string, Writer[]>, maps: Record<string, any>): Writer[] | null {
  if (!cond) return null;
  if (Array.isArray(cond.any)) { const l = cond.any.map((x: any) => settle(x, by, maps)); return l.some((x: any) => !x) ? null : l.flat(); }
  if (Array.isArray(cond.all)) { const l = cond.all.filter((x: any) => !x.not).map((x: any) => settle(x, by, maps)); return l.length === 0 || l.some((x: any) => !x) ? null : l.flat(); }
  // (being there is the place's own to settle, whoever else may note that the player has been)
  const seen = typeof cond.flag === 'string' && cond.flag.startsWith('visited_') ? cond.flag.slice(8) : cond.at;
  if (typeof seen === 'string') return maps[seen] ? [{ map: seen }] : null;
  for (const k of ['flag', 'knows', 'lead', 'item', 'dead', 'out', 'inParty']) if (typeof cond[k] === 'string') return by.get(key(k, cond[k])) ?? null;
  return null;
}

/** Whether someone is one of those who can settle a condition. */
const settles = (cond: any, npc: string, by: Map<string, Writer[]>, maps: Record<string, any>): boolean => (settle(cond, by, maps) ?? []).some((x) => x.npc === npc);

/** The names an objective's words may use for a person. */
const TITLES = new Set(['the', 'old', 'sheriff', 'deputy', 'captain', 'factor', 'warden', 'doctor', 'doc', 'mother', 'father', 'brother', 'sister', 'elder', 'sergeant', 'outrider', 'guild', 'grand', 'mrs', 'mr', 'miss', 'judge']);
export function names(text: string, npc: any): boolean {
  if (!npc?.name) return false;
  const words = String(npc.name).split(/[\s"“”()]+/).filter((w: string) => w.length > 2 && !TITLES.has(w.toLowerCase()));
  return words.some((w: string) => new RegExp(`(^|[^\\p{L}])${w.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}($|[^\\p{L}])`, 'u').test(text));
}

/** The words of a thing's name that say which thing it is (not how, whose way or what kind). */
const PLAIN = new Set(['the', 'long', 'night', 'old', 'and', 'for', 'with', 'your', 'box', 'crate', 'locker', 'shelf', 'chest', 'case', 'knock']);
/** How many of a thing's own words an objective uses ("the hatch" for the drop-hatch, "the windpump"). */
export function saysThing(text: string, name: unknown): number {
  if (typeof name !== 'string') return 0;
  const said = new Set(text.toLowerCase().split(/[^\p{L}]+/u));
  return new Set(name.toLowerCase().split(/[^\p{L}]+/u).filter((w) => w.length > 2 && !PLAIN.has(w) && said.has(w))).size;
}
const thingName = (m: any, thing: string): unknown => m?.talk?.[thing]?.name ?? m?.containers?.[thing]?.name;

/** Whether an objective's words send the player to speak with one person, by what they are if not by name ("Talk to the widow", "Ask the
 * corporal"). Not where finding out who is the task ("whoever speaks for them"), nor where it is asked of many. */
export const addresses = (text: string): boolean =>
  /^(talk|speak) (to|with) (?!whoever|someone|somebody|anyone|anybody|people|everybody|everyone)/i.test(text) || /^(ask|tell) (the|him|her|it|them)\b/i.test(text);

/** A place's name in an objective's words, whole. */
function saysPlace(text: string, place: unknown): boolean {
  return typeof place === 'string' && place.length > 2 && new RegExp(`(^|[^\\p{L}])${place.replace(/^the /i, '').replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}($|[^\\p{L}])`, 'iu').test(text);
}

/** The quests with every objective's place written in (the content's own `at` is kept). */
export function withPlaces(c: Content): Record<string, QuestDef> {
  const at = whither(c);
  return Object.fromEntries(Object.entries(c.quests).map(([id, q]) => [id, {
    ...q,
    stages: Object.fromEntries(Object.entries(q.stages).map(([sid, s]) => [sid, !s.objectives ? s : {
      ...s, objectives: s.objectives.map((o) => { const w = at.get(`${q.id}/${sid}/${o.id}`); return w ? { ...o, at: w } : o; }),
    }])),
  }]));
}

export function whither(c: Content): Map<string, Whither> {
  const by = writersOf(c);
  const out = new Map<string, Whither>();
  for (const q of Object.values(c.quests)) for (const [sid, s] of Object.entries(q.stages)) for (const o of s.objectives ?? []) {
    const at = `${q.id}/${sid}/${o.id}`;
    const own = (o as any).at as Whither | undefined;
    const w = settle(o.done, by, c.maps);
    if (own) {
      // (a town given by hand, and words that send the player to speak with one person of it)
      const there = own.npc || own.thing || own.among || !addresses(o.text) ? [] : [...new Set((w ?? []).filter((x) => x.map === own.map && x.npc).map((x) => x.npc!))];
      out.set(at, there.length === 1 ? { map: own.map, npc: there[0] } : own);
      continue;
    }
    // somebody its words name comes before the place (they may be met in several: where they are is found in the game)
    const named = Object.values(c.npcs).filter((n: any) => names(o.text, n) && (w ?? []).some((x) => x.npc === n.id));
    if (named.length === 1) { const id = (named[0] as any).id; out.set(at, { map: w!.find((x) => x.npc === id)!.map, npc: id }); continue; }
    // several of one place, each by name: any of them
    if (named.length > 1) {
      const ids = named.map((n: any) => n.id as string);
      const both = [...new Set(w!.map((x) => x.map))].filter((m) => ids.every((id) => w!.some((x) => x.map === m && x.npc === id)));
      if (both.length > 0) { out.set(at, { map: both[0], among: ids }); continue; }
    }
    if (!w) continue;
    // sent to speak with one person, whom its words describe: whoever alone can settle it (a needle in the town, never a name)
    if (addresses(o.text)) {
      const people = [...new Set(w.filter((x) => x.npc).map((x) => x.npc!))];
      const things = [...new Set(w.filter((x) => x.thing).map((x) => `${x.map}/${x.thing}`))];
      if (people.length === 1) { out.set(at, { map: w.find((x) => x.npc === people[0])!.map, npc: people[0] }); continue; }
      if (people.length === 0 && things.length === 1) { const x = w.find((y) => y.thing)!; out.set(at, { map: x.map, thing: x.thing }); continue; }
    }
    const maps = [...new Set(w.map((x) => x.map))];
    if (maps.length === 1) {
      const m = c.maps[maps[0]];
      const things = [...new Set(w.filter((x) => x.thing).map((x) => x.thing!))].map((t) => ({ t, n: saysThing(o.text, thingName(m, t)) })).filter((x) => x.n > 0).sort((a, b) => b.n - a.n);
      const one = things.length > 0 && (things.length === 1 || things[0].n > things[1].n) ? things[0].t : null;
      out.set(at, one ? { map: maps[0], thing: one } : { map: maps[0] });
      continue;
    }
    // several could settle it, and its words name one of them
    const said = maps.filter((m) => saysPlace(o.text, c.maps[m]?.name));
    if (said.length === 1) out.set(at, { map: said[0] });
  }
  return out;
}

/** Main-story objectives that are met nowhere in particular, each with its reason. */
export const NOWHERE: Record<string, string> = {
  'q_a3_order/post/read': 'the order is carried in the pack and read wherever the player is; its words say so',
};

/** What a required objective of the main story owes the player: a place to go, or a reason on the list why there is none. And a
 * place given by hand is one the game has, with nobody marked whom the words do not name. */
export function validatePlaces(c: Content, nowhere: Record<string, string> = NOWHERE): string[] {
  const at = whither(c);
  const by = writersOf(c);
  const out: string[] = [];
  const met = new Set<string>();
  for (const q of Object.values(c.quests)) for (const [sid, s] of Object.entries(q.stages)) for (const o of s.objectives ?? []) {
    const id = `${q.id}/${sid}/${o.id}`;
    if (o.at) {
      const m = c.maps[o.at.map];
      if (!m) out.push(`objective ${id}: no map "${o.at.map}"`);
      else if (o.at.npc && !(m.npcs ?? []).some((n: any) => n.def === o.at!.npc)) out.push(`objective ${id}: "${o.at.npc}" is not on ${o.at.map}`);
      if (m && o.at.thing && !m.talk?.[o.at.thing] && !m.containers?.[o.at.thing]) out.push(`objective ${id}: no thing "${o.at.thing}" on ${o.at.map}`);
      for (const n of o.at.among ?? []) {
        if (m && !(m.npcs ?? []).some((x: any) => x.def === n)) out.push(`objective ${id}: "${n}" is not on ${o.at.map}`);
        else if (!settles(o.done, n, by, c.maps)) out.push(`objective ${id}: "${n}" is one of those it is asked of, and cannot settle it`);
      }
      if (o.at.npc && c.npcs[o.at.npc] && !names(o.text, c.npcs[o.at.npc])) out.push(`objective ${id}: marks ${o.at.npc}, whom its words do not name`);
    }
    if (!q.critical || o.optional || o.hidden) continue;
    if (nowhere[id] !== undefined) { met.add(id); if (at.has(id)) out.push(`objective ${id}: has a place, and is still listed as having none`); continue; }
    if (!at.has(id)) out.push(`objective ${id}: "${o.text}" is asked by the main story and says no place (give it \`at\`, or list it in NOWHERE with the reason)`);
  }
  for (const id of Object.keys(nowhere)) if (!met.has(id)) out.push(`objective ${id}: listed as having no place, and is no objective the main story requires`);
  return out;
}
