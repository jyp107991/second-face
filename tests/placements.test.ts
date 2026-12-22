import { describe, expect, it } from 'vitest';
import type { NpcPlacement } from '../src/engine/npc/defs';
import type { Cond } from '../src/engine/world/logic';
import { MAPS, NPCS } from '../src/content';

/**
 * Nobody stands twice in one place: the conditions of two placements of the same person on the same map can never hold
 * together at an hour when both would be seen (asleep and away are out of sight). Every flag, item and death the two
 * conditions name is tried both ways, so a pair the story keeps apart has to say so in its conditions.
 */
type Any = Record<string, unknown>;
type Vals = Map<string, unknown>;
const list = (c: Any, k: string): Any[] => c[k] as Any[];
const inHours = (h: number, r: { from: number; to: number }): boolean => (r.from < r.to ? h >= r.from && h < r.to : h >= r.from || h < r.to);
const key = (c: Any): string => (c.flag !== undefined ? `flag:${c.flag}` : JSON.stringify(c));

/** What a condition may name, each with the values worth trying. */
function atoms(c: Any | undefined, out: Map<string, Set<unknown>>): void {
  if (!c || c.hour) return;
  if (c.all || c.any) { for (const x of list(c, c.all ? 'all' : 'any')) atoms(x, out); return; }
  if (c.not) { atoms(c.not as Any, out); return; }
  const s = out.get(key(c)) ?? new Set<unknown>([undefined, true]);
  if (c.flag !== undefined) for (const k of ['eq', 'gte', 'lte']) if (c[k] !== undefined) { s.add(c[k]); if (k !== 'eq') { s.add((c[k] as number) + 1); s.add((c[k] as number) - 1); } }
  out.set(key(c), s);
}

/** True, false, or undefined while what decides it is not chosen yet. */
function test(c: Any | undefined, v: Vals, h: number): boolean | undefined {
  if (!c) return true;
  if (c.hour) return inHours(h, c.hour as { from: number; to: number });
  if (c.all) { const r = list(c, 'all').map((x) => test(x, v, h)); return r.includes(false) ? false : r.includes(undefined) ? undefined : true; }
  if (c.any) { const r = list(c, 'any').map((x) => test(x, v, h)); return r.includes(true) ? true : r.includes(undefined) ? undefined : false; }
  if (c.not) { const r = test(c.not as Any, v, h); return r === undefined ? undefined : !r; }
  if (!v.has(key(c))) return undefined;
  const x = v.get(key(c));
  if (c.eq !== undefined) return x === c.eq;
  if (c.gte !== undefined) return typeof x === 'number' && x >= (c.gte as number);
  if (c.lte !== undefined) return x === undefined || (typeof x === 'number' && x <= (c.lte as number));
  return x !== undefined && x !== false;
}

/** Values under which both hold, if there are any. */
function together(a: Cond | undefined, b: Cond | undefined, h: number): Vals | undefined {
  const names = new Map<string, Set<unknown>>();
  atoms(a as Any, names); atoms(b as Any, names);
  const keys = [...names.keys()], v: Vals = new Map();
  const go = (i: number): boolean => {
    const x = test(a as Any, v, h), y = test(b as Any, v, h);
    if (x === false || y === false) return false;
    if ((x && y) || i === keys.length) return !!x && !!y;
    for (const val of names.get(keys[i])!) { v.set(keys[i], val); if (go(i + 1)) return true; }
    v.delete(keys[i]);
    return false;
  };
  return go(0) ? v : undefined;
}

const unseen = (p: NpcPlacement, h: number): boolean => {
  const e = (p.schedule ?? NPCS[p.def]?.schedule ?? []).find((x) => inHours(h, x));
  return e?.activity === 'away' || e?.activity === 'sleep';
};

describe('placements', () => {
  it('nobody stands twice in one place at the same hour', () => {
    const twice: string[] = [];
    let pairs = 0;
    for (const m of Object.values(MAPS)) {
      const ps = m.npcs ?? [];
      ps.forEach((a, i) => ps.slice(i + 1).filter((b) => b.def === a.def).forEach((b) => {
        pairs++;
        for (let h = 0; h < 24; h++) {
          if (unseen(a, h) || unseen(b, h)) continue;
          const v = together(a.if, b.if, h);
          if (!v) continue;
          twice.push(`${m.id}: ${a.id ?? a.def} and ${b.id ?? b.def} at ${h}:00 with ${[...v].filter(([, x]) => x !== undefined).map(([k, x]) => `${k}=${x}`).join(', ')}`);
          break;
        }
      }));
    }
    expect(twice).toEqual([]);
    expect(pairs).toBeGreaterThan(40);
  });
});
