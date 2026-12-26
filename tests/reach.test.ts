import { existsSync, readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { CHROME, CONCLUSIONS, DIALOGUES, FACTIONS, ITEMS, LEADS, LETTERS, MAPS, NPCS, ORIGINS, PERKS, QUESTS, REGIONS, ROAD_ENCOUNTERS, SETTLEMENTS, TRAITS, WORLD_EVENTS, WORLD_MAP } from '../src/content';
import { JOBS } from '../src/content/jobs';
import { RUINS } from '../src/content/ruins';
import { SITES } from '../src/content/world/sites';

/* eslint-disable @typescript-eslint/no-explicit-any */

/**
 * What is written can be come to. Every conversation is opened by something, every node of it is reached from one of its first
 * lines, and whatever a condition reads (a flag and its value, a thing known, a lead, a memory, an answer given, a stage of a
 * quest) is written by something. A line that waits for a flag nobody sets is a line nobody hears, and no other test sees it.
 */
const REST: Record<string, unknown> = {
  maps: MAPS, npcs: NPCS, quests: QUESTS, items: ITEMS, perks: PERKS, traits: TRAITS, origins: ORIGINS, chrome: CHROME, leads: LEADS, conclusions: CONCLUSIONS,
  settlements: SETTLEMENTS, regions: REGIONS, world_map: WORLD_MAP, world_events: WORLD_EVENTS, road_encounters: ROAD_ENCOUNTERS, factions: FACTIONS, letters: LETTERS,
  sites: SITES, jobs: JOBS, ruins: RUINS,
};

const CORE = 'unity/Assets/SecondFace/Core/World/';
/** Flags the game writes and the content does not, each with the line of the game that writes it (looked for there). */
const WRITTEN_BY_THE_GAME: { flag: (f: string) => boolean; why: string; file: string; line: string }[] = [
  { flag: (f) => f === 'at_camp', why: 'the party is by the fire: set for the time of a talk there', file: `${CORE}Camp.cs`, line: 'Flag = "at_camp"' },
  { flag: (f) => f.startsWith('visited_') && f.slice(8) in MAPS, why: 'the first time the player stands on a map', file: `${CORE}Discoveries.cs`, line: 'g.Flags["visited_" + id] = true' },
  { flag: (f) => f === 'wheel_near', why: 'where the people who move are this week', file: `${CORE}Elapsed.cs`, line: 'g.Flags[kv.Key + "_near"]' },
  { flag: (f) => /^unlocked:/.test(f) && lockOf(f), why: 'a lock the player opened', file: `${CORE}Containers.cs`, line: '"unlocked:' },
];
/** Flags nothing writes, on purpose. */
const NEVER_WRITTEN: Record<string, string> = {
  never: 'the developers\' guide shows an answer that stays locked',
};
/** Conversations the game opens by a name it builds: background people\'s, by place and trade (Core `Extras.Talk`). */
const opensByTrade = (id: string): boolean => {
  if (!id.startsWith('d_x_')) return false;
  const groups = Object.values(MAPS).flatMap((m) => (m.extras ?? []).map((x) => ({ map: m.id, roles: (x.roles ?? ['settler', 'labourer']) as string[], own: !!x.talk })));
  return groups.some((g) => !g.own && (new RegExp(`^d_x_${g.map}_(any|${g.roles.join('|')})_\\d+$`).test(id) || g.roles.some((r) => id === `d_x_${r}`)));
};

function lockOf(flag: string): boolean {
  const [map, box] = flag.slice('unlocked:'.length).split('/');
  return !!(MAPS[map] as any)?.containers?.[box]?.lock;
}

type Visit = (x: any, path: (string | number)[]) => void;
function walk(x: any, fn: Visit, path: (string | number)[] = []): void {
  fn(x, path);
  if (Array.isArray(x)) x.forEach((v, i) => walk(v, fn, [...path, i]));
  else if (x && typeof x === 'object') for (const [k, v] of Object.entries(x)) walk(v, fn, [...path, k]);
}

/** The nodes of a tree that one of its first lines leads to. */
function reached(tree: (typeof DIALOGUES)[string]): Set<string> {
  const seen = new Set<string>(), todo = tree.start.map((s) => s.node);
  while (todo.length) {
    const n = todo.pop()!; if (seen.has(n) || !tree.nodes[n]) continue; seen.add(n);
    for (const o of tree.nodes[n].options) for (const x of [o.next, o.fail]) if (x) todo.push(x);
  }
  return seen;
}

describe('what is written can be come to', () => {
  it('every conversation is opened by something', () => {
    // (somebody\'s own talk counts once they stand somewhere: a definition nobody places opens nothing)
    const placed = new Set<string>();
    for (const [name, v] of Object.entries(REST)) if (name !== 'npcs') walk(v, (x) => { if (typeof x === 'string' && NPCS[x]) placed.add(x); });
    walk(DIALOGUES, (x, p) => { if (typeof x === 'string' && NPCS[x] && p[p.length - 1] !== 'owner') placed.add(x); });
    const open = new Set<string>(), todo: string[] = [];
    const add = (x: unknown): void => { if (typeof x === 'string' && x in DIALOGUES && !open.has(x)) { open.add(x); todo.push(x); } };
    for (const [name, v] of Object.entries(REST)) if (name !== 'npcs') walk(v, add);
    for (const [id, n] of Object.entries(NPCS)) if (placed.has(id)) walk(n, add);
    for (const id of Object.keys(DIALOGUES)) if (opensByTrade(id)) add(id);
    // (and from there: what one conversation opens, another may only be opened by)
    while (todo.length) { const t = DIALOGUES[todo.pop()!]; for (const n of Object.values(t.nodes)) walk(n, add); }
    expect(Object.keys(DIALOGUES).filter((id) => !open.has(id))).toEqual([]);
    expect(open.size).toBeGreaterThan(1300);
  });

  it('every node is reached from one of its conversation\'s first lines', () => {
    const lost: string[] = [], missing: string[] = [];
    for (const t of Object.values(DIALOGUES)) {
      const seen = reached(t);
      for (const n of Object.keys(t.nodes)) if (!seen.has(n)) lost.push(`${t.id}/${n}`);
      for (const s of t.start) if (!t.nodes[s.node]) missing.push(`${t.id}: ${s.node}`);
    }
    expect(lost).toEqual([]);
    expect(missing).toEqual([]);
  });

  it('what a condition reads, something writes', () => {
    const flags = new Map<string, Set<string>>(), learned = new Set<string>(), leads = new Set<string>(), memories = new Set<string>(), answers = new Set<string>(), decided = new Set<string>();
    const reads: { kind: string; what: string; eq?: string; at: string }[] = [];
    const EFFECTS = new Set(['effects', 'failEffects', 'onEnter', 'win', 'lose']);
    const all = { ...REST, dialogues: DIALOGUES };
    for (const [name, v] of Object.entries(all)) walk(v, (x, p) => {
      if (!x || typeof x !== 'object' || Array.isArray(x)) return;
      const at = [name, ...p.slice(0, 5)].join('/');
      const write = (flag: string, value: unknown): void => { (flags.get(flag) ?? flags.set(flag, new Set()).get(flag)!).add(JSON.stringify(value)); };
      if (typeof x.set === 'string') write(x.set, x.value ?? true);
      if (typeof x.inc === 'string') write(x.inc, 'a number');
      if (typeof x.learn === 'string') learned.add(x.learn);
      if (x.memory?.tag) memories.add(`${x.memory.npc}/${x.memory.tag}`);
      if (typeof x.decision?.id === 'string') decided.add(x.decision.id);
      if (typeof x.flag === 'string') reads.push({ kind: 'flag', what: x.flag, ...('eq' in x ? { eq: JSON.stringify(x.eq) } : {}), at });
      if (typeof x.knows === 'string') reads.push({ kind: 'knows', what: x.knows, at });
      if (typeof x.seen === 'string') reads.push({ kind: 'seen', what: x.seen, at });
      if (typeof x.decided === 'string') reads.push({ kind: 'decided', what: x.decided, at });
      if (typeof x.remembers?.tag === 'string') reads.push({ kind: 'remembers', what: `${x.remembers.npc}/${x.remembers.tag}`, at });
      if (typeof x.lead === 'string' && LEADS[x.lead as keyof typeof LEADS]) { if (p.some((k) => EFFECTS.has(String(k)))) leads.add(x.lead); else reads.push({ kind: 'lead', what: x.lead, at }); }
      if (typeof x.quest === 'string' && x.stage !== undefined && QUESTS[x.quest]) for (const s of [x.stage].flat()) if (!QUESTS[x.quest].stages[s]) reads.push({ kind: 'stage', what: `${x.quest}/${s}`, at });
    });
    for (const t of Object.values(DIALOGUES)) for (const [k, n] of Object.entries(t.nodes)) n.options.forEach((o, i) => answers.add(o.id ?? `${t.id}.${k}.${i}`));

    const unwritten = new Set<string>(), used = new Set<string>();
    for (const r of reads) {
      let ok = false;
      if (r.kind === 'flag') {
        const by = WRITTEN_BY_THE_GAME.find((w) => w.flag(r.what));
        if (NEVER_WRITTEN[r.what]) { ok = true; used.add(r.what); }
        else if (by) ok = true;
        else { const vs = flags.get(r.what); ok = !!vs && (r.eq === undefined || vs.has(r.eq) || vs.has('"a number"')); }
      } else if (r.kind === 'knows') ok = learned.has(r.what);
      else if (r.kind === 'lead') ok = leads.has(r.what);
      else if (r.kind === 'remembers') ok = memories.has(r.what);
      else if (r.kind === 'seen') ok = answers.has(r.what);
      else if (r.kind === 'decided') ok = decided.has(r.what);
      if (!ok) unwritten.add(`${r.kind} ${r.what}${r.eq ? ` = ${r.eq}` : ''} (${r.at})`);
    }
    expect([...unwritten].sort()).toEqual([]);
    expect(reads.length).toBeGreaterThan(5000);
    // an exception that nothing reads any more is taken off the list
    expect(Object.keys(NEVER_WRITTEN).filter((f) => !used.has(f))).toEqual([]);
  });

  it('a question that can be put at two moments opens the same things after either', () => {
    // (asked at the first meeting it is one answer, asked later its twin: a line that waits for the first alone is shut to whoever waited)
    const twins = new Map<string, string[]>(), hides = (c: any, id: string): boolean => { let h = false; walk(c, (x) => { if (x?.not?.seen === id) h = true; }); return h; };
    for (const t of Object.values(DIALOGUES)) {
      const all = Object.values(t.nodes).flatMap((n) => n.options).filter((o) => o.id && o.next);
      for (const a of all) for (const b of all) if (a.id !== b.id && a.next === b.next && a.fail === b.fail && hides(b.if, a.id!)) twins.set(a.id!, [...(twins.get(a.id!) ?? []), b.id!]);
    }
    const shut: string[] = [];
    const read = (c: any, at: string, self: string | undefined, beside: string[]): void => {
      if (Array.isArray(c)) { for (const x of c) read(x, at, self, beside); return; }
      if (!c || typeof c !== 'object') return;
      if (typeof c.seen === 'string') for (const b of twins.get(c.seen) ?? []) if (b !== self && !beside.includes(b)) shut.push(`${at}: ${c.seen}, but not ${b}`);
      if (c.all) read(c.all, at, self, beside);
      if (c.any) read(c.any, at, self, [...beside, ...c.any.map((x: any) => x?.seen).filter(Boolean)]);
    };
    for (const t of Object.values(DIALOGUES)) {
      for (const s of t.start) read(s.if, `${t.id} > ${s.node}`, undefined, []);
      for (const [k, n] of Object.entries(t.nodes)) for (const o of n.options) read(o.if, `${t.id}/${k}/${o.id ?? o.text}`, o.id, []);
    }
    expect(twins.size).toBeGreaterThan(100);
    expect(shut).toEqual([]);
  });

  /**
   * People asleep or away are out of sight (Core `Routine.Hidden`): a line that waits for an hour is only ever heard if whoever says it
   * is up at that hour, in the place where it is said.
   */
  it('what waits for an hour is said by somebody who is up then', () => {
    const elsewhere: Record<string, string> = {
      'd_rd_vasha/vasha.bw.night @overpass': 'said at the booth in Bridgeward only',
      'd_rd_vasha/vasha.after.night @overpass': 'said at the booth in Bridgeward only',
    };
    const DAY = [...Array(24).keys()];
    const within = (h: number, e: { from?: number; to?: number }): boolean => { const a = e.from ?? 0, b = e.to ?? 24; return a <= b ? h >= a && h < b : h >= a || h < b; };
    /** The hours at which a condition can hold, whatever else it asks. */
    const hours = (c: any, no = false): number[] => {
      if (!c || typeof c !== 'object') return DAY;
      if (c.not) return hours(c.not, !no);
      if (c.hour) return DAY.filter((h) => within(h, c.hour) !== no);
      const parts = c.all ?? c.any; if (!parts) return DAY;
      const each = parts.map((x: any) => hours(x, no)) as number[][];
      return !!c.all !== no ? DAY.filter((h) => each.every((x) => x.includes(h))) : DAY.filter((h) => each.some((x) => x.includes(h)));
    };
    const up = (p: any): number[] => DAY.filter((h) => { const e = (p.schedule ?? NPCS[p.def].schedule ?? []).find((x: any) => within(h, x)); return !e || (e.activity !== 'sleep' && e.activity !== 'away'); });
    const things = new Set<string>();
    walk([MAPS, DIALOGUES], (x) => { if (x && typeof x === 'object') { const t = x.data?.tree ?? (x.x === undefined && !x.def ? x.dialogue : undefined); if (typeof t === 'string') things.add(t); } });
    const posts = new Map<string, Map<string, Set<number>>>();
    for (const m of Object.values(MAPS)) for (const p of (m.npcs ?? []) as any[]) {
      const tree = p.dialogue ?? NPCS[p.def]?.dialogue; if (!tree || !DIALOGUES[tree] || things.has(tree)) continue;
      const at = posts.get(tree) ?? new Map<string, Set<number>>(); posts.set(tree, at);
      const here = at.get(m.id) ?? new Set<number>(); at.set(m.id, here);
      const may = hours(p.if); for (const h of up(p)) if (may.includes(h)) here.add(h);
    }
    const unheard: string[] = [], met = new Set<string>(); let looked = 0;
    for (const [id, at] of posts) {
      const t = DIALOGUES[id], lines = [...t.start.map((x) => ({ what: `> ${x.node}`, if: x.if })), ...Object.values(t.nodes).flatMap((n) => n.options.map((o) => ({ what: `/${o.id ?? o.text}`, if: o.if })))];
      for (const l of lines) {
        const h = hours(l.if); if (h.length === 24) continue; looked++;
        for (const [map, seen] of at) if (!h.some((x) => seen.has(x))) { const key = `${id}${l.what} @${map}`; if (key in elsewhere) met.add(key); else unheard.push(key); }
      }
    }
    expect(looked).toBeGreaterThan(20);
    expect(unheard).toEqual([]);
    expect([...met].sort(), 'an exception nothing needs any more').toEqual(Object.keys(elsewhere).sort());
  });

  it('what the content leaves to the game, the game does write', () => {
    for (const w of WRITTEN_BY_THE_GAME) if (existsSync(w.file)) expect(readFileSync(w.file, 'utf8').includes(w.line), `${w.file}: ${w.line} (${w.why})`).toBe(true);
    // (the fire\'s flag is a name in the game; it has to be raised, too, by whoever starts the talk)
    // (what is known by putting leads together is written by whoever puts them together, and the notebook is where the player does)
    const book = 'unity/Assets/SecondFace/Game/UI/NotebookScreen.cs';
    if (existsSync(book)) expect(readFileSync(book, 'utf8')).toMatch(/Frontier\.PutTogether\(/);
    const play = 'unity/Assets/SecondFace/Game/Play/Walkabout.cs';
    if (existsSync(play)) expect(readFileSync(play, 'utf8')).toMatch(/Camp\.Fireside\([^)]*true\)/);
  });
});
