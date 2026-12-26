import type { CheckDef } from '../dialogue/dialogue';
import type { Cond, Effect } from './logic';
import type { Terrain } from './travel';

/**
 * Paid work for strangers (docs/DESIGN.md §2e.7, P12): boards, what a region pays, and the kinds of work, each with
 * the things that can be wrong with it. The Unity game rolls papers from these and builds their quests, scenes and
 * people (Core `Quest/Jobs.cs`); the frozen web game does not play them.
 *
 * Words in braces are filled in when a paper is rolled: the job's people ({client}, {target}, and {target.they},
 * {target.them}, {target.their}, {target.person}, {target.age}…), its words ({cargo}), {home}, {place}, {board}, {pay},
 * {far} (the id of the settlement where it is settled) and {job}, a name for flags of its own. The people are always he or she, so verbs are singular.
 */
export type JobEffect = Effect | { outcome: string } | { fight: true };

export interface JobOption {
  text: string; if?: Cond; showLocked?: boolean; check?: CheckDef; effects?: JobEffect[]; next?: string; fail?: string;
  failEffects?: JobEffect[]; exit?: boolean; once?: boolean; repeat?: boolean;
}
export interface JobNode {
  speaker?: string; text: string; again?: string; effects?: JobEffect[];
  passives?: { skill?: CheckDef['skill']; attr?: CheckDef['attr']; dc?: number; if?: Cond; label?: string; text: string; effects?: JobEffect[] }[];
  options: JobOption[];
}
export interface JobPersonDef {
  role: string; sex?: 'm' | 'f'; ages?: [number, number]; level?: number; equip?: string[]; inventory?: [string, number][];
  courage?: number; fights?: boolean; spot?: string; barks?: string[];
}
export interface JobTellDef { text: string; if?: Cond; check?: CheckDef; result: string; fail?: string }
export interface JobOutcomeDef { journal: string; asked?: string; tells?: JobTellDef[]; result?: string }
export interface JobResultDef {
  said?: string; journal: string; pay?: number; xp: number; standing?: number; news?: string; respect?: number; effects?: Effect[]; end?: 'done' | 'failed';
}
export interface JobTwistDef {
  id: string; weight?: number; regions?: string[]; terrain?: Terrain[]; people: Record<string, JobPersonDef>; words?: Record<string, string[]>;
  start: { if?: Cond; node: string }[]; nodes: Record<string, JobNode>;
  outcomes: Record<string, JobOutcomeDef>; results: Record<string, JobResultDef>;
  won?: string; lost?: string; dead?: string;
}
export interface JobTemplateDef {
  id: string; weight?: number; regions?: string[]; settledThere?: boolean; titles: string[]; briefs: string[]; goal: string;
  words: Record<string, string[]>; client: JobPersonDef; twists: JobTwistDef[];
}
export interface JobBand { tolls: [number, number]; xp: [number, number]; level: number; dc: number }
export interface JobBoardDef { settlement: string; look: string; called: string; faction?: string }
export interface JobsDef {
  papers: number; refillDays: number; thins: number;
  bands: Record<string, JobBand>; boards: Record<string, JobBoardDef>; maps: Record<string, string>;
  arms: { upTo: number; kits: [string, string | null, number, string | null][] }[];
  templates: JobTemplateDef[];
}

/** Everything wrong with the job tables, in words. */
export function validateJobs(j: JobsDef, c: {
  settlements: Record<string, { region?: string }>; items: Record<string, unknown>; maps: Record<string, { spots?: Record<string, unknown> }>;
  factions: Record<string, unknown>; regions: Record<string, unknown>; worldMap: { locations: Record<string, { settlement?: string }> };
  /** The roles there are clothes for. */
  roles: Record<string, unknown>;
}): string[] {
  const errs: string[] = [];
  for (const [id, b] of Object.entries(j.bands)) {
    if (!c.regions[id]) errs.push(`jobs: band for unknown region ${id}`);
    for (const r of [b.tolls, b.xp]) if (r[0] <= 0 || r[1] <= r[0]) errs.push(`jobs: band ${id} is not a range`);
  }
  for (const [id, b] of Object.entries(j.boards)) {
    if (b.settlement !== id) errs.push(`jobs: board ${id} names settlement ${b.settlement}`);
    const s = c.settlements[id];
    if (!s) { errs.push(`jobs: board in unknown settlement ${id}`); continue; }
    if (!s.region || !j.bands[s.region]) errs.push(`jobs: board ${id} has no pay band for its region`);
    if (!Object.values(c.worldMap.locations).some((l) => l.settlement === id)) errs.push(`jobs: board ${id} is not on the world map`);
    if (b.faction && !c.factions[b.faction]) errs.push(`jobs: board ${id} unknown faction ${b.faction}`);
  }
  for (const m of Object.values(j.maps)) if (!c.maps[m]) errs.push(`jobs: unknown roadside map ${m}`);
  for (const a of j.arms) for (const k of a.kits) for (const i of [k[0], k[1], k[3]]) if (i && !c.items[i]) errs.push(`jobs: unknown item ${i} in a kit`);
  const ids = new Set<string>();
  for (const t of j.templates) {
    if (ids.has(t.id)) errs.push(`jobs: two templates called ${t.id}`);
    ids.add(t.id);
    if (!t.twists.length) errs.push(`jobs ${t.id}: nothing can be wrong with it`);
    const twists = new Set<string>();
    for (const x of t.twists) {
      const at = `jobs ${t.id}/${x.id}`;
      if (twists.has(x.id)) errs.push(`${at}: twice`);
      twists.add(x.id);
      const people = new Set(['client', ...Object.keys(x.people)]);
      const words = new Set([...Object.keys(t.words), ...Object.keys(x.words ?? {}), 'place', 'home', 'far', 'board', 'pay', 'job']);
      const player = new Set(['name', 'they', 'them', 'their', 'theirs', 'themself']);
      const forms = new Set(['they', 'them', 'their', 'theirs', 'themself', 'person', 'child', 'sibling', 'spouse', 'parent', 'youth', 'age']);
      for (const m of JSON.stringify([t.titles, t.briefs, t.goal, t.words, x]).matchAll(/\{(\w+)(?:\.(\w+))?\}/g)) {
        if (m[2] ? !people.has(m[1]) || !forms.has(m[2].toLowerCase()) : !people.has(m[1]) && !words.has(m[1]) && !player.has(m[1].toLowerCase())) errs.push(`${at}: {${m[0].slice(1, -1)}} is nobody and nothing`);
      }
      for (const p of [t.client, ...Object.values(x.people)]) {
        if (!c.roles[p.role]) errs.push(`${at}: nothing to dress a ${p.role} in`);
        for (const i of [...(p.equip ?? []), ...(p.inventory ?? []).map((e) => e[0])]) if (!c.items[i]) errs.push(`${at}: unknown item ${i}`);
        if (p.spot) for (const m of new Set(Object.values(j.maps))) if (!c.maps[m]?.spots?.[p.spot]) errs.push(`${at}: no spot "${p.spot}" on ${m}`);
      }
      for (const s of x.start) if (!x.nodes[s.node]) errs.push(`${at}: starts at a node that is not there (${s.node})`);
      if (x.start.length && x.start[x.start.length - 1].if) errs.push(`${at}: may have nowhere to start`);
      const used = new Set<string>([x.won, x.lost, x.dead].filter((o): o is string => !!o));
      const fx = (es?: JobEffect[]): void => {
        for (const e of es ?? []) {
          if ('outcome' in e) used.add(e.outcome);
          if ('fight' in e && !Object.values(x.people).some((p) => p.fights)) errs.push(`${at}: a fight with nobody in it`);
          for (const k of ['give', 'take'] as const) if (k in e && !c.items[(e as Record<string, string>)[k]]) errs.push(`${at}: unknown item in ${JSON.stringify(e)}`);
        }
      };
      const reached = new Set(x.start.map((s) => s.node));
      for (const [id, n] of Object.entries(x.nodes)) {
        fx(n.effects); n.passives?.forEach((p) => fx(p.effects));
        if (!n.options.length) errs.push(`${at}.${id}: no way on`);
        for (const o of n.options) {
          fx(o.effects); fx(o.failEffects);
          for (const to of [o.next, o.fail]) if (to) { reached.add(to); if (!x.nodes[to]) errs.push(`${at}.${id}: leads to ${to}, which is not there`); }
          if (o.check && !o.fail && !o.failEffects) errs.push(`${at}.${id}: failing "${o.text}" does nothing`);
          if (!o.next && !o.exit) errs.push(`${at}.${id}: "${o.text}" neither leads on nor ends`);
        }
      }
      for (const id of Object.keys(x.nodes)) if (!reached.has(id)) errs.push(`${at}: nothing leads to ${id}`);
      // a node the talk can come back to says something new when it does
      for (const id of Object.keys(x.nodes)) {
        const seen = new Set<string>(); const todo = [id];
        while (todo.length) for (const o of x.nodes[todo.pop()!]?.options ?? []) for (const to of [o.next, o.fail]) if (to && !seen.has(to)) { seen.add(to); todo.push(to); }
        if (seen.has(id) && !x.nodes[id].again) errs.push(`${at}.${id}: can be come back to and has no "again"`);
      }
      for (const o of used) if (!x.outcomes[o]) errs.push(`${at}: unknown outcome ${o}`);
      if (Object.keys(x.outcomes).length < 2) errs.push(`${at}: only one way it can go`);
      const results = new Set<string>();
      for (const [id, o] of Object.entries(x.outcomes)) {
        if (!used.has(id)) errs.push(`${at}: nothing brings about ${id}`);
        if (!!o.result === !!o.tells) errs.push(`${at}: outcome ${id} needs either a result or something to tell`);
        if (o.tells && !o.asked) errs.push(`${at}: outcome ${id}: nobody asks`);
        if (o.tells && !o.tells.some((s) => !s.check && !s.if)) errs.push(`${at}: outcome ${id}: nothing the player can always say`);
        for (const r of [o.result, ...(o.tells ?? []).flatMap((s) => [s.result, s.fail])]) if (r) { results.add(r); if (!x.results[r]) errs.push(`${at}: unknown result ${r}`); }
        for (const s of o.tells ?? []) if (s.check && !s.fail) errs.push(`${at}: outcome ${id}: failing "${s.text}" does nothing`);
      }
      for (const [id, r] of Object.entries(x.results)) {
        if (!results.has(id)) errs.push(`${at}: result ${id} never comes about`);
        if (r.pay !== undefined && (r.pay <= 0 || r.pay > 1.2)) errs.push(`${at}: result ${id} pays ${r.pay}`);
      }
      if (Object.values(x.people).some((p) => p.fights) && (!x.won || !x.lost)) errs.push(`${at}: a fight needs an outcome won and lost`);
      if (Object.values(x.people).some((p) => p.spot && !p.fights) && !x.dead) errs.push(`${at}: people can die and nothing says what then`);
    }
  }
  return errs;
}
