import type { DialogueDef, NodeDef, OptionDef, Text } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';

/**
 * The side quests of the road's second half (Act 2 late, Act 3): the words they share, and `laidOver`, which lays what a
 * quest adds to other people's conversations over the finished trees, so that a quest's whole text stays in its own file and
 * nobody's tree is edited for somebody else's trouble. What a quest leaves behind in a place it did not happen in is laid the
 * same way (`says`: a node's words once something is settled).
 */

export const F = (flag: string, eq?: string | number | boolean): Cond => (eq === undefined ? { flag } : { flag, eq });
export const ALL = (...all: Cond[]): Cond => ({ all });
export const ANY = (...any: Cond[]): Cond => ({ any });
export const NOT = (c: Cond): Cond => ({ not: c });
export const KN = (knows: string): Cond => ({ knows });
export const SEEN = (seen: string): Cond => ({ seen });
/** The quest is on, at this stage (or at any). */
export const Q = (quest: string, ...stage: string[]): Cond => (stage.length ? { quest, stage, status: 'active' } : { quest, status: 'active' });
export const NO_Q = (quest: string): Cond => ({ quest, status: 'none' });
export const DONE = (quest: string): Cond => ({ quest, status: 'done' });

/** A question asked once: it closes when it has been put. */
export const ask = (id: string, text: Text, next: string, when?: Cond, effects?: Effect[]): OptionDef => ({
  id, text, if: when ? ALL(when, NOT(SEEN(id))) : NOT(SEEN(id)), next, ...(effects ? { effects } : {}),
});
/** What leads to a quest: it stays to be asked again for as long as nobody has taken it up. */
export const offer = (id: string, text: Text, next: string, quest: string, when?: Cond): OptionDef => ({ id, text, if: when ? ALL(when, NO_Q(quest)) : NO_Q(quest), next });
/** On to the next page, or back to the hub. */
export const go = (next: string, text = 'Go on.'): OptionDef => ({ text, next });
export const back = (next = 'again', text = 'Something else.'): OptionDef => ({ text, next });
export const TEL = (id: string, text: string): Effect => ({ decision: { id, text } });
export const pay = (n: number): Effect => ({ give: 'tolls', count: n });
export const cost = (n: number): Effect => ({ take: 'tolls', count: n });
export const has = (n: number): Cond => ({ item: 'tolls', count: n });

export interface Lay {
  tree: string;
  /** The nodes the options go into, before each node's way out. */
  at?: string[];
  options?: OptionDef[];
  nodes?: Record<string, NodeDef>;
  /** What a node says once something is settled: said before its own words. */
  says?: { at: string; if: Cond; text: string }[];
}

export function laidOver(trees: Record<string, DialogueDef>, lays: Lay[]): Record<string, DialogueDef> {
  const out = { ...trees };
  for (const l of lays) {
    const t = out[l.tree];
    if (!t) throw new Error(`side quests: no tree ${l.tree}`);
    const nodes: Record<string, NodeDef> = { ...t.nodes };
    for (const [k, n] of Object.entries(l.nodes ?? {})) { if (nodes[k]) throw new Error(`side quests: ${l.tree} already has ${k}`); nodes[k] = n; }
    (l.at ?? []).forEach((k, i) => {
      const n = nodes[k];
      if (!n) throw new Error(`side quests: ${l.tree} has no node ${k}`);
      let end = n.options.length;
      while (end > 0 && n.options[end - 1].exit && !n.options[end - 1].if) end--;
      // (the same thing asked at two hubs is one question: the second goes by another name and closes with the first)
      // (only what is asked once closes: an offer, or a thing to decide, stays wherever it is met)
      const once = (o: OptionDef) => !!o.id && JSON.stringify(o.if ?? null).includes(`{"not":{"seen":"${o.id}"}}`);
      const own = (l.options ?? []).map((o) => (i === 0 || !o.id ? o : { ...o, id: `${o.id}~${i}`, ...(once(o) ? { if: ALL(o.if!, NOT(SEEN(o.id)), NOT(SEEN(`${o.id}~${i}`))) } : {}) }));
      const first = i === 0 && (l.at ?? []).length > 1 ? own.map((o) => (once(o) ? { ...o, if: { all: [...(o.if ? [o.if] : []), ...(l.at ?? []).slice(1).map((_, j): Cond => ({ not: { seen: `${o.id}~${j + 1}` } }))] } as Cond } : o)) : own;
      nodes[k] = { ...n, options: [...n.options.slice(0, end), ...first, ...n.options.slice(end)] };
    });
    // (in the order they are written: the first that holds is what is said)
    for (const s of [...(l.says ?? [])].reverse()) {
      const n = nodes[s.at];
      if (!n) throw new Error(`side quests: ${l.tree} has no node ${s.at}`);
      nodes[s.at] = { ...n, text: [{ if: s.if, text: s.text }, ...(typeof n.text === 'string' ? [{ text: n.text }] : n.text)] };
    }
    out[l.tree] = { ...t, nodes };
  }
  return out;
}
