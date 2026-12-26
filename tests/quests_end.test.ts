import { describe, expect, it } from 'vitest';
import * as CONTENT from '../src/content';
import { DIALOGUES, MAPS, NPCS, QUESTS } from '../src/content';
import { JOBS } from '../src/content/jobs';
import { RUINS } from '../src/content/ruins';
import { SITES } from '../src/content/world/sites';
import { newGameState } from '../src/engine/core/state';
import { QuestEngine } from '../src/engine/quest/quest';

/* eslint-disable @typescript-eslint/no-explicit-any */

/**
 * A quest does not stand open for ever because whoever could finish it is gone. For everybody who can come to a fight with the
 * player, for all who come to it together, and for every companion (who can leave): each stage of each quest still has a way on that
 * does not go through them, or the same answer that starts the fight writes the end. (An end only they can write counts as none.)
 */
type Who = Set<string>;
function walk(x: any, fn: (x: any) => void): void { fn(x); if (Array.isArray(x)) x.forEach((v) => walk(v, fn)); else if (x && typeof x === 'object') for (const v of Object.values(x)) walk(v, fn); }
const tree = (x: unknown): x is string => typeof x === 'string' && x in DIALOGUES;

const REST: any = { ...CONTENT, JOBS, RUINS, SITES }; for (const k of ['DIALOGUES', 'MAPS', 'NPCS']) delete REST[k];

/** Who opens each conversation: a person, or a thing or an event of the game ('*'). */
function holders(): Map<string, Who> {
  const by = new Map<string, Who>(), hold = (t: unknown, who: string) => { if (tree(t)) (by.get(t) ?? by.set(t, new Set()).get(t)!).add(who); };
  const def: Record<string, string> = {};
  for (const m of Object.values(MAPS) as any[]) for (const p of m.npcs ?? []) { def[p.id ?? p.def] = p.def; hold(p.dialogue ?? (NPCS as any)[p.def]?.dialogue, p.def); }
  for (const m of Object.values(MAPS) as any[]) walk({ ...m, npcs: [] }, (x) => { hold(x, '*'); if (x?.event === 'talk' && x.data?.npc) { const d = def[x.data.npc] ?? x.data.npc; hold((NPCS as any)[d]?.dialogue, d); } });
  walk(REST, (x) => hold(x, '*'));
  for (const [id, n] of Object.entries(NPCS)) walk(n, (x) => hold(x, id));
  // (what one conversation opens is opened by whoever opens that one)
  for (let more = true; more;) {
    more = false;
    for (const t of Object.values(DIALOGUES) as any[]) walk(t.nodes, (x) => { if (tree(x) && x !== t.id) for (const h of by.get(t.id) ?? []) if (!by.get(x)?.has(h)) { hold(x, h); more = true; } });
  }
  return by;
}

/** What is written, and through whom. */
function writers(by: Map<string, Who>): Map<string, Who> {
  const w = new Map<string, Who>(), add = (k: string, who: Iterable<string>) => { const s = w.get(k) ?? w.set(k, new Set()).get(k)!; for (const h of who) s.add(h); };
  const effect = (x: any, who: Iterable<string>) => {
    if (!x || typeof x !== 'object' || Array.isArray(x)) return;
    const h = [...who];
    if (typeof x.set === 'string') { add(`flag ${x.set}`, h); add(`flag ${x.set}=${JSON.stringify(x.value ?? true)}`, h); }
    if (typeof x.inc === 'string') add(`flag ${x.inc}`, h);
    if (typeof x.learn === 'string') add(`knows ${x.learn}`, h);
    if (x.memory?.tag) add(`mem ${x.memory.npc}/${x.memory.tag}`, h);
    if (typeof x.decision?.id === 'string') add(`decided ${x.decision.id}`, h);
    if (typeof x.lead === 'string') add(`lead ${x.lead}`, h);
    if (typeof x.give === 'string') add(`item ${x.give}`, h);
    if (typeof x.quest === 'string' && typeof x.stage === 'string') add(`stage ${x.quest}/${x.stage}`, h);
  };
  for (const t of Object.values(DIALOGUES) as any[]) {
    const h = by.get(t.id) ?? new Set(['*']);
    walk(t, (x) => effect(x, h));
    for (const [k, n] of Object.entries(t.nodes) as any) n.options.forEach((o: any, i: number) => add(`seen ${o.id ?? `${t.id}.${k}.${i}`}`, h));
  }
  walk([MAPS, REST], (x) => effect(x, ['*']));
  walk(MAPS, (x) => { if (typeof (x?.item ?? x?.id) === 'string') add(`item ${x.item ?? x.id}`, ['*']); });
  return w;
}

describe('quests end', () => {
  const by = holders(), w = writers(by);
  /** Whether a condition can still come to hold without these people (what it is not known to need, it does not need). */
  const can = (c: any, gone: Who): boolean => {
    if (!c) return true;
    const ok = (k: string) => { const s = w.get(k); return !s || [...s].some((h) => !gone.has(h)); };
    if (c.all) return c.all.every((x: any) => can(x, gone));
    if (c.any) return c.any.some((x: any) => can(x, gone));
    if (c.not) return true;
    if (c.flag) return ok(c.eq !== undefined && w.has(`flag ${c.flag}=${JSON.stringify(c.eq)}`) ? `flag ${c.flag}=${JSON.stringify(c.eq)}` : `flag ${c.flag}`);
    if (c.knows) return ok(`knows ${c.knows}`);
    if (c.lead) return ok(`lead ${c.lead}`);
    if (c.seen) return ok(`seen ${c.seen}`);
    if (c.decided) return ok(`decided ${c.decided}`);
    if (c.remembers) return ok(`mem ${c.remembers.npc}/${c.remembers.tag}`);
    if (c.item && c.item !== 'tolls') return ok(`item ${c.item}`);
    return true;
  };

  it('whoever is gone, by a fight or for good', () => {
    const groups = new Map<string, Who>();
    for (const [id, n] of Object.entries(NPCS) as any) if (n.hostileIf) { groups.set(id, new Set([id])); const k = JSON.stringify(n.hostileIf); (groups.get(k) ?? groups.set(k, new Set()).get(k)!).add(id); }
    walk([DIALOGUES, MAPS, REST], (x) => { if (typeof x?.join === 'string') groups.set(x.join, new Set([x.join])); });
    expect(groups.size).toBeGreaterThan(150);
    /** The answers that start a fight, with all they write. */
    const breaths: any[][] = []; walk(DIALOGUES, (x) => { for (const k of ['effects', 'failEffects']) if (Array.isArray(x?.[k])) breaths.push(x[k]); });
    const starts = (who: Who): string[] => { const f = new Set<string>(); for (const id of who) walk((NPCS as any)[id]?.hostileIf, (x) => { if (typeof x?.flag === 'string') f.add(x.flag); }); return [...f]; };
    const endedByIt = (next: any[], who: Who): boolean => {
      const flags = starts(who), its = breaths.filter((e) => e.some((x) => flags.includes(x.set)));
      return its.length > 0 && its.every((e) => next.some((n) => typeof n.if?.flag === 'string' && e.some((x) => x.set === n.if.flag && (n.if.eq === undefined || (x.value ?? true) === n.if.eq))));
    };
    const stuck: string[] = [];
    for (const q of Object.values(QUESTS)) for (const [id, s] of Object.entries(q.stages)) {
      if (s.end) continue;
      const next = s.next ?? [], told = [...w].filter(([k]) => k.startsWith(`stage ${q.id}/`) && k !== `stage ${q.id}/${id}`);
      if (!next.length && !told.length) { stuck.push(`${q.id}/${id}: no way on`); continue; }
      for (const [name, who] of groups) if (!next.some((n) => can(n.if, who)) && !told.some(([, h]) => [...h].some((x) => !who.has(x))) && !endedByIt(next, who)) stuck.push(`${q.id}/${id}: only through ${name}`);
    }
    expect(stuck).toEqual([]);
  });

  it('those that wait for one person end when they are gone', () => {
    const run = (quest: string, flags: Record<string, string | boolean>, more?: (g: ReturnType<typeof newGameState>) => void) => {
      const g = newGameState('c9', 0, 0), q = new QuestEngine(QUESTS, g);
      q.questStart(quest); q.update(); expect(g.world.quests[quest].status, quest).toBe('active');
      Object.assign(g.flags, flags); more?.(g); q.update();
      return g.world.quests[quest].status;
    };
    expect(run('q_comp_wren', { wren_left: 'guild' })).toBe('failed');
    expect(run('q_comp_wren', { wren_left: 'floor' }), 'she can still be asked back').toBe('active');
    expect(run('q_comp_wren', { wren_bridge: 'stood_down', wren_left: 'guild' }), 'finished before').toBe('done');
    expect(run('q_comp_kes', { kes_left: 'guild' })).toBe('failed');
    expect(run('q_comp_kes', { kes_left: 'floor' })).toBe('active');
    expect(run('q_hc_kes', { kes_left: 'leash' })).toBe('failed');
    expect(run('q_comp_nine', { nine_left: true })).toBe('active');
    expect(run('q_comp_nine', { nine_left: true, nine_gone: true })).toBe('failed');
    expect(run('q_comp_tamsin', { tam_left: true })).toBe('active');
    expect(run('q_comp_tamsin', { tam_left: 'door' })).toBe('failed');
    expect(run('q_md_exam', { nine_gone: true })).toBe('failed');
    expect(run('q_c4_diary', { nine_disposed: true })).toBe('failed');
    expect(run('q_of_rite', { of_tobias_dead: true })).toBe('failed');
  });
});
