import type { DialogueDef, NodeDef, OptionDef, Text } from '../../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../../engine/world/logic';

/**
 * The words of a place's ordinary people: one conversation each, given out by map and trade (`d_x_<map>_<role>_<n>`, then
 * `d_x_<map>_any_<n>`; Core/Npc/Extras.cs `Talk`). A person says who they are the first time; has another line when the talk
 * comes back to them after a question, and another the second time the player stops; and where the place has changed, a word
 * about that, once, and other words from then on where the old ones would be untrue (`when`). Nobody here has a quest, a check or a thing to give.
 *
 * Who gets which: a place's extras are drawn from its seed in the order of the map's `extras`, and each takes the first tree
 * of their role not yet taken, so within a role the trees go in the order the people are made (the oldest definition first;
 * children are a later definition of the same role). The people named beside each tree are the ones the game makes today: if
 * a map's extras change, look again at the ages.
 */

export const F = (flag: string, eq?: string | number | boolean): Cond => (eq === undefined ? { flag } : { flag, eq });
export const ALL = (...all: Cond[]): Cond => ({ all });
export const ANY = (...any: Cond[]): Cond => ({ any });
export const NOT = (c: Cond): Cond => ({ not: c });
export const WARM = (settlement: string, gte = 15): Cond => ({ standing: { settlement, gte } });
export const COLD = (settlement: string, lte = -15): Cond => ({ standing: { settlement, lte } });
export const DEAD = (npc: string): Cond => ({ dead: npc });

export interface Ask { q: string; a: string; if?: Cond }
export interface Person {
  /** The first thing they say to the player. */
  open: string;
  /** When the talk comes back to them after a question, and from the third time the player stops. */
  after: string;
  /** The second time the player stops. */
  back: string;
  /** What the player may ask: once each. */
  asks: (Ask | [q: string, a: string])[];
  /** The player's way out: at once, and after an answer. */
  bye: [string, string];
  /** Where the place has changed: `text`, once, in place of the rest, the first time it is so (the first that holds); and,
   * while it is still so, `then` for `back` and `after` for `after`, where the old ones would no longer be true. */
  when?: { if: Cond; text: string; then?: string; after?: string }[];
  /** The player's way back to the other questions. */
  more?: string;
}

const MORE = ['Something else.', 'One more thing.', 'Can I ask you something else?', 'And another thing.'];

function tree(id: string, p: Person): DialogueDef {
  const met = `${id}.met`, asked = (i: number) => `${id}.q${i}`;
  const asks = p.asks.map((a): Ask => (Array.isArray(a) ? { q: a[0], a: a[1] } : a));
  const open = (i: number): Cond => (asks[i].if ? ALL(asks[i].if, NOT(F(asked(i)))) : NOT(F(asked(i))));
  const leave = (text: string): OptionDef => ({ text, exit: true, effects: [{ set: met }] as Effect[] });
  const hub = (text: Text, again: Text, effects?: Effect[]): NodeDef => ({
    text, again, ...(effects ? { effects } : {}),
    options: [...asks.map((a, i): OptionDef => ({ text: a.q, if: open(i), effects: [{ set: asked(i) }], next: `a${i}` })), leave(p.bye[0])],
  });
  const when = p.when ?? [], since = when.map((w, i) => ALL(w.if, F(`${id}.w${i}`)));
  const changed = when.flatMap((w, i) => (w.after ? [{ if: since[i], text: w.after }] : []));
  const after: Text = changed.length ? [...changed, { text: p.after }] : p.after;
  const nodes: DialogueDef['nodes'] = {
    hello: hub(p.open, after),
    back: hub(p.back, after),
    ...Object.fromEntries(when.map((w, i) => [`w${i}`, hub(w.text, w.after ?? p.after, [{ set: `${id}.w${i}` }])])),
    ...Object.fromEntries(when.flatMap((w, i) => (w.then ? [[`v${i}`, hub(w.then, w.after ?? p.after)]] : []))),
  };
  if (asks.length > 1) nodes.more = { text: after, options: hub('', '').options };
  asks.forEach((a, i) => {
    const others = asks.flatMap((_, k) => (k === i ? [] : [open(k)]));
    nodes[`a${i}`] = {
      text: a.a,
      options: [
        ...(others.length ? [{ text: p.more ?? MORE[(id.length + i) % MORE.length], if: others.length > 1 ? ANY(...others) : others[0], next: 'more' }] : []),
        leave(p.bye[1]),
      ],
    };
  });
  return {
    id, owner: 'narrator', nodes,
    start: [
      ...when.map((w, i) => ({ if: ALL(w.if, NOT(F(`${id}.w${i}`))), node: `w${i}` })),
      ...when.flatMap((w, i) => (w.then ? [{ if: since[i], node: `v${i}` }] : [])),
      { if: F(met), node: 'back' }, { node: 'hello' },
    ],
  };
}

/** A place's people, by trade (`any` for whoever is left), in the order the place makes them. */
export function place(map: string, people: Record<string, Person[]>): DialogueDef[] {
  return Object.entries(people).flatMap(([role, l]) => l.map((p, n) => tree(`d_x_${map}_${role}_${n}`, p)));
}
