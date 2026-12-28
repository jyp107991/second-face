// Whoever a talk turns against the player is still there when the fight begins. A choice that begins a fight often settles the quarrel in the same breath
// ("won"), and a placement that asks for a quarrel not yet settled took its people away before the first blow: of three hired men on a quay two were gone
// (2026-12-28, V179). The game keeps a place's people as they are while a fight is about to begin and one it turned would go (Game/Play/Walkabout.cs `Moved`).
// So whoever the same choice brings must not be needed for it: no fight takes away one it turns and brings another on the same map.
import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS } from '../src/content';
import { newGameState } from '../src/engine/core/state';
import { test as cond, type Cond, type Effect } from '../src/engine/world/logic';

type Any = Record<string, unknown>;
const list = <T,>(x: T | T[] | undefined): T[] => (x === undefined ? [] : Array.isArray(x) ? x : [x]);

/** Every flag a condition reads. */
function flags(c: unknown, out = new Set<string>()): Set<string> {
  if (Array.isArray(c)) c.forEach((x) => flags(x, out));
  else if (c && typeof c === 'object') for (const [k, v] of Object.entries(c as Any)) if (k === 'flag' && typeof v === 'string') out.add(v); else flags(v, out);
  return out;
}

/** A state made to satisfy a condition: every part of an "all", the first of an "any", no flag of a "not". */
function hold(c: Cond | undefined, g: ReturnType<typeof newGameState>): void {
  const o = c as unknown as Any | undefined;
  if (!o) return;
  if (o.all) list(o.all as Cond[]).forEach((x) => hold(x, g));
  else if (o.any) hold((o.any as Cond[])[0], g);
  else if (o.flag) g.flags[o.flag as string] = (o.eq ?? true) as never;
  else if (o.hour) g.minutes = ((o.hour as Any).from as number) * 60 + 30;
}

describe('a fight a talk begins', () => {
  it('never needs somebody new while it would send away somebody it turns', () => {
    const both: string[] = [];
    let sent = 0;
    for (const d of Object.values(DIALOGUES)) for (const [at, n] of Object.entries(d.nodes)) for (const o of n.options ?? []) {
      const all = [...list(o.effects as Effect[] | undefined), ...list((o as unknown as Any).failEffects as Effect[] | undefined)] as unknown as Any[];
      if (!all.some((e) => e.event === 'combat')) continue;
      const sets = all.filter((e) => typeof e.set === 'string');
      const turned = new Set(Object.values(NPCS).filter((x) => x.hostileIf && [...flags(x.hostileIf)].some((f) => sets.some((e) => e.set === f))).map((x) => x.id));
      for (const m of Object.values(MAPS)) for (const p of m.npcs ?? []) {
        if (!turned.has(p.def) || !p.if) continue;
        const g = newGameState('c9', 0, 0);
        hold(p.if, g);
        if (!cond(p.if, g)) continue;
        const absent = (m.npcs ?? []).filter((x) => turned.has(x.def) && x.if && !cond(x.if, g));
        for (const e of sets) g.flags[e.set as string] = (e.value ?? true) as never;
        if (cond(p.if, g)) continue;
        sent++;
        for (const x of absent) if (cond(x.if, g)) both.push(`${d.id} ${at} ${o.id ?? ''} on ${m.id}: sends ${p.id ?? p.def}, brings ${x.id ?? x.def}`);
      }
    }
    expect(sent, 'fights that would send away somebody they turn: the rule is needed').toBeGreaterThan(10);
    expect(both).toEqual([]);
  });
});
