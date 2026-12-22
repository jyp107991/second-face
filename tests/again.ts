import type { DialogueDef, OptionDef } from '../src/engine/dialogue/dialogue';
import type { QuestDef } from '../src/engine/quest/quest';
import type { FactionDef } from '../src/engine/world/factions';
import type { Cond, Effect } from '../src/engine/world/logic';

/**
 * What a conversation hands out, and whether it does so again: each tree walked without a game. A path assumes what its
 * conditions ask, and knows what its effects have made true; after a gain, the same gain is looked for once more, in the same
 * talk and in a new one, with nothing else in the world changed and without paying for it a second time.
 */

type Value = string | number | boolean;
/** The same words for the same condition, whatever order it was written in. */
const sorted = (c: unknown): string => JSON.stringify(c, (_, v) => (v && typeof v === 'object' && !Array.isArray(v) ? Object.fromEntries(Object.entries(v).sort(([a], [b]) => (a < b ? -1 : 1))) : v));
const spoken = new WeakMap<object, string>();
const say = (c: object): string => { let w = spoken.get(c); if (w === undefined) spoken.set(c, (w = sorted(c))); return w; };
export interface World { quests: Record<string, QuestDef>; factions: Record<string, FactionDef> }

class Known {
  flags = new Map<string, Value>(); quests = new Map<string, { status?: string; stage?: string }>(); atoms = new Map<string, boolean>(); ranks = new Map<string, number>();
  constructor(readonly world: World) {}
  copy(): Known { const k = new Known(this.world); k.flags = new Map(this.flags); k.quests = new Map(this.quests); k.atoms = new Map(this.atoms); k.ranks = new Map(this.ranks); return k; }
  rank(faction: string, id: string): number { return this.world.factions[faction]?.ranks.findIndex((r) => r.id === id) ?? -1; }
  /** Forget whatever was only known about this name. */
  forget(...names: string[]) { for (const key of [...this.atoms.keys()]) if (names.every((n) => key.includes(n))) this.atoms.delete(key); }

  is(c: Cond | undefined): boolean | undefined {
    if (!c) return true;
    let v: boolean | undefined;
    if ('all' in c) { const r = c.all.map((x) => this.is(x)); v = r.includes(false) ? false : r.every((x) => x === true) ? true : undefined; }
    else if ('any' in c) { const r = c.any.map((x) => this.is(x)); v = r.includes(true) ? true : r.every((x) => x === false) ? false : undefined; }
    else if ('not' in c) { const r = this.is(c.not); v = r === undefined ? undefined : !r; }
    else if ('flag' in c && this.flags.has(c.flag)) {
      const x = this.flags.get(c.flag)!;
      if (c.eq !== undefined) v = x === c.eq;
      else if (c.gte !== undefined || c.lte !== undefined) v = typeof x === 'number' && (c.gte === undefined || x >= c.gte) && (c.lte === undefined || x <= c.lte);
      else v = !!x;
    } else if ('quest' in c && this.quests.has(c.quest)) {
      const q = this.quests.get(c.quest)!, stages = c.stage === undefined ? undefined : Array.isArray(c.stage) ? c.stage : [c.stage];
      if (c.status === 'none') v = q.status === 'none' ? true : q.status === undefined && q.stage === undefined ? undefined : false;
      else if (q.status === 'none') v = false;
      else {
        const status = c.status ?? (stages ? undefined : 'active');
        const a = status === undefined ? true : q.status === undefined ? undefined : q.status === status;
        const b = stages === undefined ? true : q.stage === undefined ? undefined : stages.includes(q.stage);
        v = a === false || b === false ? false : a && b ? true : undefined;
      }
    }
    else if ('member' in c && this.ranks.has(c.member)) v = c.status && c.status !== 'member' ? false : !c.rank || this.ranks.get(c.member)! >= this.rank(c.member, c.rank);
    return v ?? this.atoms.get(say(c));
  }

  /** Take it that this holds (or does not). */
  take(c: Cond | undefined, yes = true): void {
    if (!c || this.is(c) !== undefined) return;
    if ('not' in c) return this.take(c.not, !yes);
    if ('all' in c && yes) { c.all.forEach((x) => this.take(x)); return; }
    if ('any' in c && !yes) { c.any.forEach((x) => this.take(x, false)); return; }
    if ('flag' in c && c.eq !== undefined && yes) { this.flags.set(c.flag, c.eq); return; }
    if ('flag' in c && c.eq === undefined && c.gte === undefined && c.lte === undefined && !yes) { this.flags.set(c.flag, false); return; }
    if ('quest' in c && yes) {
      const q = { ...this.quests.get(c.quest) }; if (c.status) q.status = c.status; else if (!c.stage) q.status = 'active';
      const open = Object.entries(this.world.quests[c.quest]?.stages ?? {}).filter(([, x]) => !x.end).map(([id]) => id);
      if (typeof c.stage === 'string') { q.stage = c.stage; if (open.includes(c.stage)) q.status ??= 'active'; }
      else if (q.status === 'active' && !q.stage && open.length === 1) q.stage = open[0];
      if (q.status || q.stage) this.quests.set(c.quest, q);
    }
    if ('any' in c && yes) { const left = c.any.filter((x) => this.is(x) !== false); if (left.length === 1) return this.take(left[0]); }
    if ('all' in c && !yes) { const left = c.all.filter((x) => this.is(x) !== true); if (left.length === 1) return this.take(left[0], false); }
    this.atoms.set(say(c), yes);
  }

  do(effects: Effect[] | undefined) { this.effects(effects); this.update(); }

  /** The quests whose stage is known go on as they do in the game. */
  private update() {
    for (let guard = 0; guard < 12; guard++) {
      let moved = false;
      for (const [id, q] of [...this.quests]) {
        if (q.status !== 'active' || !q.stage) continue;
        const to = this.world.quests[id]?.stages[q.stage]?.next?.find((n) => this.is(n.if) === true); if (!to) continue;
        const s = this.world.quests[id].stages[to.stage];
        this.forget(`"quest":"${id}"`); this.quests.set(id, { stage: to.stage, status: s.end ?? 'active' }); this.effects(s.onEnter); moved = true;
      }
      if (!moved) return;
    }
  }

  private effects(effects: Effect[] | undefined) {
    for (const e of effects ?? []) {
      if ('set' in e) { this.forget(`"flag":"${e.set}"`); this.flags.set(e.set, e.value ?? true); }
      else if ('inc' in e) {
        this.forget(`"flag":"${e.inc}"`); const x = this.flags.get(e.inc); this.flags.delete(e.inc);
        if (x === false || typeof x === 'number') this.flags.set(e.inc, (typeof x === 'number' ? x : 0) + (e.by ?? 1));
      } else if ('learn' in e) this.sure({ knows: e.learn });
      else if ('memory' in e) this.sure({ remembers: { npc: e.memory.npc, tag: e.memory.tag } });
      else if ('lead' in e) this.sure({ lead: e.lead });
      else if ('trust' in e) this.forget('"trust"', `"${e.trust.npc}"`);
      else if ('affection' in e) this.forget('"affection"', `"${e.affection.npc}"`);
      else if ('approval' in e) this.forget('"approval"', `"${e.approval.companion}"`);
      else if ('rep' in e) this.forget('"rep"', `"${e.rep.faction}"`);
      else if ('give' in e) this.sure({ item: e.give });
      else if ('take' in e) { this.forget(`"item":"${e.take}"`); if (e.take.startsWith('k_')) this.atoms.set(say({ item: e.take }), false); }   // (papers and keys: there is one)
      else if ('join' in e) this.sure({ inParty: e.join });
      else if ('leave' in e) { this.forget(`"inParty":"${e.leave}"`); this.atoms.set(say({ inParty: e.leave }), false); }
      else if ('time' in e || 'until' in e) this.forget('"hour"');
      else if ('quest' in e) {
        this.forget(`"quest":"${e.quest}"`); const q = { ...this.quests.get(e.quest) };
        if (e.done) q.status = 'done'; else if (e.fail) q.status = 'failed'; else { q.status = q.status === 'done' || q.status === 'failed' ? q.status : 'active'; q.stage = e.stage ?? (e.start ? q.stage ?? this.world.quests[e.quest]?.start : undefined); }
        const end = q.stage ? this.world.quests[e.quest]?.stages[q.stage]?.end : undefined; if (end) q.status = end;
        this.quests.set(e.quest, q);
      } else if ('enlist' in e) { this.forget('"member"'); this.ranks.set(e.enlist, e.rank ? this.rank(e.enlist, e.rank) : 0); }
      else if ('promote' in e) { this.forget('"member"', `"${e.promote.faction}"`); this.ranks.set(e.promote.faction, this.rank(e.promote.faction, e.promote.rank)); }
      else if ('expel' in e) { this.forget('"member"', `"${e.expel}"`); this.ranks.delete(e.expel); }
    }
  }
  sure(c: Cond) { const k = say(c); this.forget(k); this.atoms.set(k, true); }
}

/** What an effect list puts in the player's hands or to their name. */
export function gains(effects: Effect[] | undefined): string[] {
  const out: string[] = [];
  for (const e of effects ?? []) {
    if ('give' in e) out.push(`${e.count ?? 1} ${e.give}`);
    else if ('xp' in e) out.push(`${e.xp} xp`);
    else if ('trust' in e && e.trust.by > 0) out.push(`trust ${e.trust.npc} ${e.trust.by}`);
    else if ('affection' in e && e.affection.by > 0) out.push(`affection ${e.affection.npc} ${e.affection.by}`);
    else if ('approval' in e && e.approval.by > 0) out.push(`approval ${e.approval.companion} ${e.approval.by}`);
    else if ('rep' in e && ((e.rep.respect ?? 0) > 0 || (e.rep.fear ?? 0) > 0)) out.push(`standing ${e.rep.faction} ${e.rep.respect ?? 0}/${e.rep.fear ?? 0}`);
    else if ('news' in e && e.news.valence > 0) out.push(`news ${e.news.at} ${e.news.valence}`);
    else if ('after' in e) out.push(...gains(e.after.effects));
  }
  return out;
}
export const priced = (effects: Effect[] | undefined): boolean => (effects ?? []).some((e) => 'take' in e);

export interface Twice { tree: string; node: string; option: string; gains: string[]; paid: boolean; how: 'the same talk' | 'a new talk'; /** The lines it was come to by, and the way out of the talk. */ way: string }

const idOf = (tree: DialogueDef, node: string, i: number, o: OptionDef) => o.id ?? `${tree.id}.${node}.${i}`;

/** One way a tree is opened: while this holds (undefined: always), or once in the whole game. */
export interface Door { if?: Cond; once?: boolean }

/** Every gain of a tree that can be had twice. `paid` ones cost something every time. An option of `''` is the node's own opening. */
export function twice(tree: DialogueDef, doors: Door[], world: World, most = 20000): { found: Twice[]; walked: boolean } {
  const found = new Map<string, Twice>(); let steps = 0;
  const arrivals = new Map<string, Effect[]>();
  /** What a node does as it is come to (a thing noticed there, only while it is there to be noticed). */
  const arrive = (node: string, k?: Known): Effect[] => {
    const n = tree.nodes[node], told = k && n?.passives?.some((p) => p.if && p.effects), all = told ? undefined : arrivals.get(node);
    const a = all ?? [...(n?.effects ?? []), ...(n?.passives ?? []).flatMap((p) => (told && k.is(p.if) === false ? [] : p.effects ?? []))];
    if (!told) arrivals.set(node, a); return a;
  };
  const says = (k: Known, node: string, o: OptionDef, i: number) => k.is(o.if) !== false && !(o.once && k.atoms.get(say({ seen: idOf(tree, node, i, o) })));
  /** Where a talk can come to from here, knowing this, without paying (or, if asked, paying). */
  const reach = (k: Known, from: string[], pay: boolean) => {
    const seen = new Set(from), todo = [...from];
    while (todo.length) {
      const at = todo.pop()!; const n = tree.nodes[at]; if (!n) continue;
      (n.options ?? []).forEach((o, i) => {
        if (!says(k, at, o, i) || o.exit) return;
        for (const [next, eff] of [[o.next, o.effects], [o.fail ?? (o.check ? o.next : undefined), o.failEffects]] as const)
          if (next && !seen.has(next) && (pay || !priced(eff) && !priced(tree.nodes[next]?.effects))) { seen.add(next); todo.push(next); }
      });
    }
    return seen;
  };
  const openings = (k: Known) => { const out: string[] = []; if (!doors.some((d) => !d.once && k.is(d.if) !== false)) return out; for (const s of tree.start) { const v = k.is(s.if); if (v === false) continue; out.push(s.node); if (v) break; } return out; };
  /** Whether some way out of the talk from here leaves things so. */
  const leaves = (from: Known, at: string | undefined, so: (k: Known) => boolean): string | undefined => {
    if (!at || !tree.nodes[at]) return so(from) ? 'out' : undefined;
    const todo: { at: string; k: Known; way: string }[] = [{ at, k: from, way: at }], been = new Map<string, number>();
    while (todo.length) {
      const { at: node, k, way } = todo.shift()!; const n = (been.get(node) ?? 0) + 1; been.set(node, n); if (n > 4) continue;
      const options = tree.nodes[node].options ?? []; if (!options.length && so(k)) return way;
      for (const [i, o] of options.entries()) {
        if (!says(k, node, o, i)) continue;
        for (const [next, eff] of (o.check ? [[o.next, o.effects], [o.fail ?? o.next, o.failEffects]] : [[o.next, o.effects]]) as [string | undefined, Effect[] | undefined][]) {
          const now = k.copy(); now.take(o.if); now.do(eff); now.sure({ seen: idOf(tree, node, i, o) });
          if (o.exit || !next || !tree.nodes[next]) { if (so(now)) return `${way} > out`; } else { if (!been.has(next)) now.do(arrive(next, now)); todo.push({ at: next, k: now, way: `${way} > ${next}` }); }
        }
      }
    }
    return undefined;
  };
  const note = (t: Omit<Twice, 'tree'>) => { const key = `${t.node}/${t.option}`; if (!found.has(key)) found.set(key, { tree: tree.id, ...t }); };

  const walk: { node: string; k: Known; path: string[] }[] = [];
  const open = (node: string, k: Known, path: string[]) => { k.do(arrive(node, k)); walk.push({ node, k, path }); };
  const some = Object.entries(tree.nodes).some(([id, n]) => gains(arrive(id)).length > 0 || (n.options ?? []).some((o) => gains(o.effects).length > 0 || gains(o.failEffects).length > 0));
  if (!some) return { found: [], walked: true };
  // (whatever the talk was opened by held as it began)
  const by = new Map(doors.map((d) => [d.if ? say(d.if) : '', d.if]));
  for (const door of by.size > 6 || by.has('') ? [undefined] : by.values()) {
    const past = new Known(world); past.take(door);
    for (const s of tree.start) {
      const v = past.is(s.if); if (v === false) continue;
      const k = past.copy(); k.take(s.if);
      const g = gains(arrive(s.node, k)), after = k.copy(); after.do(arrive(s.node, k));
      if (g.length && leaves(after, s.node, (k2) => openings(k2).includes(s.node) && gains(arrive(s.node, k2)).length > 0) !== undefined) note({ node: s.node, option: '', gains: g, paid: priced(arrive(s.node)), how: 'a new talk', way: s.node });
      open(s.node, k, [s.node]); if (v) break; past.take(s.if, false);
    }
  }
  const come = new Map<string, number>();   // (a line is looked at from the first dozen ways to it, the shortest first)
  while (walk.length && steps < most) {
    const { node, k, path } = walk.shift()!; steps++;
    const times = (come.get(node) ?? 0) + 1; come.set(node, times); if (times > 12) continue;
    (tree.nodes[node]?.options ?? []).forEach((o, i) => {
      if (!says(k, node, o, i)) return;
      const ways: [string | undefined, Effect[] | undefined][] = [[o.next, o.effects]];
      if (o.check) ways.push([o.fail ?? o.next, o.failEffects]);
      for (const [next, eff] of ways) {
        const now = k.copy(); now.take(o.if); now.do(eff); now.sure({ seen: idOf(tree, node, i, o) });
        const there = next && !o.exit ? arrive(next, now) : [];
        const own = gains(eff), beyond = path.includes(next ?? '') ? [] : gains(there);
        if (own.length || beyond.length) {
          const then = now.copy(); then.do(there); const paid = priced(eff) || priced(there);
          if (says(then, node, o, i) && !found.has(`${node}/${idOf(tree, node, i, o)}`)) for (const pay of [false, true]) {
            const same = own.length > 0 && !!next && !o.exit && reach(then, [next], pay).has(node);
            const out = same ? undefined : leaves(then, o.exit ? undefined : next, (k2) => says(k2, node, o, i) && reach(k2, openings(k2), pay).has(node));
            if (!same && !out) continue;
            note({ node, option: idOf(tree, node, i, o), gains: same ? own : [...own, ...beyond], paid: paid || pay, how: same ? 'the same talk' : 'a new talk', way: `${path.join(' > ')} | ${same ? next : out}` });
            break;
          }
        }
        if (next && !o.exit && !path.includes(next) && tree.nodes[next]) open(next, now.copy(), [...path, next]);
      }
    });
  }
  return { found: [...found.values()], walked: walk.length === 0 };
}

type Any = Record<string, unknown>;
/** Every tree's doors: whoever stands somewhere with it, the things that open it, a step on the ground, and other talks. */
export function doorsOf(maps: Record<string, unknown>, npcs: Record<string, { dialogue?: string; hostileIf?: Cond }>, trees: Record<string, DialogueDef>, meetings: { dialogue?: string; once?: boolean }[], items: Record<string, { read?: string }>): Map<string, Door[]> {
  const out = new Map<string, Door[]>(); const add = (t: unknown, d: Door) => { if (typeof t === 'string') out.set(t, [...(out.get(t) ?? []), d]); };
  const opens = (v: unknown, d: Door) => {
    if (Array.isArray(v)) v.forEach((x) => opens(x, d));
    else if (v && typeof v === 'object') { const e = v as Any; if (e.event === 'dialogue') add(typeof e.data === 'string' ? e.data : (e.data as Any)?.tree, d); Object.values(e).forEach((x) => opens(x, d)); }
  };
  for (const m of Object.values(maps) as Any[]) {
    for (const p of (m.npcs ?? []) as Any[]) {
      const who = npcs[p.def as string], wild = [p.hostileIf as Cond, who?.hostileIf].filter((x): x is Cond => !!x), here = p.if as Cond | undefined;
      add(p.dialogue ?? who?.dialogue, { if: wild.length ? { all: [...(here ? [here] : []), ...wild.map((x): Cond => ({ not: x }))] } : here });   // (nobody talks with a gun out)
    }
    for (const t of Object.values((m.talk ?? {}) as Record<string, Any>)) add(t.dialogue, { if: t.if as Cond });
    for (const t of (m.triggers ?? []) as Any[]) opens(t.effects, { if: t.if as Cond, once: t.once === true });
  }
  for (const e of meetings) add(e.dialogue, { once: e.once });
  for (const [id, i] of Object.entries(items)) add(i.read, { if: { item: id } });
  for (const t of Object.values(trees)) for (const n of Object.values(t.nodes)) { opens(n.effects, {}); for (const o of n.options ?? []) { opens(o.effects, { if: o.if, once: o.once }); opens(o.failEffects, { if: o.if, once: o.once }); } }
  return out;
}
