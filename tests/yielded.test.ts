import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS } from '../src/content/index';
import { newGameState } from '../src/engine/core/state';
import { DialogueRunner } from '../src/engine/dialogue/dialogue';
import { test, type Cond } from '../src/engine/world/logic';

/* eslint-disable @typescript-eslint/no-explicit-any */

/**
 * Somebody who gave up, was let go or got away is not fighting any more, and does not answer as if they were: whoever has a first
 * line for the fight has another for after it.
 */
const NOT_ASKED: Record<string, string> = {
  d_a3_hands: 'the street\'s own scene goes on the moment they are out of it, and they are gone with it',
};

/** The flags (and values) under which `c` holds, for the plain conditions people turn on. */
function flagsOf(c: any, out: Record<string, any> = {}): Record<string, any> {
  if (c?.all) for (const x of c.all) flagsOf(x, out);
  else if (c?.any) flagsOf(c.any[0], out);
  else if (c?.flag) out[c.flag] = c.eq ?? true;
  return out;
}
const names = (c: unknown): string[] => [...JSON.stringify(c ?? {}).matchAll(/"flag":"([^"]+)"/g)].map((m) => m[1]);
const written = new Set([...JSON.stringify([DIALOGUES, MAPS, NPCS]).matchAll(/"set":"([^"]+)"/g)].map((m) => m[1]));

describe('after the fight', () => {
  it('nobody who is out of it answers with the line they had in it', () => {
    const same: string[] = []; let asked = 0;
    for (const m of Object.values(MAPS)) for (const p of m.npcs ?? []) {
      const def = NPCS[p.def], tree = DIALOGUES[(p.dialogue ?? def.dialogue) as string], turns = def.hostileIf as Cond | undefined;
      if (!tree || !turns || def.noQuarter || NOT_ASKED[tree.id]) continue;
      const flags = { ...flagsOf(p.if), ...flagsOf(turns) };
      // a line for the fight: an opening that asks for what turns them; and something in the game does turn them
      const lines = tree.start.filter((s) => names(s.if).some((f) => f in flagsOf(turns)));
      if (!lines.length || !Object.keys(flagsOf(turns)).every((f) => written.has(f))) continue;
      const g = newGameState('yielded', 0, 0);
      Object.assign(g.flags, flags); g.locationId = m.id;
      if (!test(turns, g)) continue; // where they stand now they are nobody's enemy
      const during = new DialogueRunner(tree, g).node;
      if (!lines.some((s) => s.node === during)) continue;
      for (const id of [p.def, p.id ?? p.def, `${m.id}/${p.id ?? p.def}`]) g.npcs[id] = { yielded: true } as any; // as Deaths.Yielded has it
      asked++;
      const after = new DialogueRunner(tree, g).node;
      if (after === during) same.push(`${m.id}/${p.id ?? p.def} (${tree.id}): still "${during}"`);
    }
    expect(same).toEqual([]);
    expect(asked).toBeGreaterThan(25);
  });

  it('what they are asked after it never brings back the talk they had before it', () => {
    // from `yielded`, no way leads to a node that offers what only somebody who never fought them could be offered: the opening ones
    const back: string[] = [];
    for (const t of Object.values(DIALOGUES)) {
      if (!t.nodes.yielded) continue;
      const seen = new Set<string>(), todo = ['yielded'];
      while (todo.length) {
        const n = todo.pop()!; if (seen.has(n)) continue; seen.add(n);
        if (n === 'intro' || n === 'menu') back.push(`${t.id}: ${n}`);
        for (const o of t.nodes[n].options) for (const x of [o.next, o.fail]) if (x) todo.push(x);
      }
    }
    expect(back).toEqual([]);
  });
});
