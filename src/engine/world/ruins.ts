import type { ContainerDef, FloorKind, MapDef, PropKind, PropPlacement, RoofKind, TileDef, WallKind } from '../data/types';
import type { JobNode, JobOption, JobPersonDef } from './jobs';
import type { Cond, Effect } from './logic';

/**
 * Ruins (docs/DESIGN.md §2e, §5.2; P12): the empty places between the named ones. A ruin's building is put together
 * from authored rooms by its plan and a seed (`buildRuin`, run when the content is exported, so every one is a
 * finished map the tests walk and the place builder makes); who is in it, what is left in it and the one thing it has
 * to say are rolled per game (Core `World/Ruins.cs`). Nothing in them waits on the clock: a ruin fills again, thinner,
 * only when the player has been and gone.
 */
export type RoomEdge = 'open' | 'shut' | 'bay';
/** A thing in a room. Places count from the room's west and north walls; below nought, from the east and south ones. */
export interface RoomProp { kind: PropKind; x: number; y: number; rot?: number; /** A container: what it is called, and which salvage table fills it. */ hold?: string; name?: string; lock?: boolean }
export interface RoomDef { id: string; /** Least width and depth inside, tiles. */ w: number; d: number; /** How much wider it may be. */ grow?: number; floor?: FloorKind; door?: RoomEdge; props: RoomProp[] }

export interface RuinStyle { wall: WallKind; height: number; roof: RoofKind; floor: FloorKind; ground: FloorKind; yard: FloorKind }
export interface RuinPlan {
  id: string;
  /** Rows of rooms, the front first; a room may be one of several. */
  rows: string[][][];
  /** Outside, counted from the building's front corner (the yard is in front of it, down the map). */
  yard: RoomProp[]; yardDeep?: number;
  /** Which of its rooms the thing it has to say stands in, and what that thing is. */
  sign: { room: string; kind: PropKind };
}

/** What a kind of container holds: item, relative chance, how many, and the least tier of region it is found in. */
export type SalvageRow = [item: string, weight: number, min: number, max: number, tier?: number];
export interface RuinBand { tier: number; /** What everything in a ruin is worth together, tolls. */ worth: [number, number]; lock: [number, number]; level: number; dc: number; /** What `earn: 1` is. */ xp: number }

/** What a ruin's talk can do besides the usual effects: end the matter, start the fight, teach (a share of the region's
 * XP), hand over tolls (a share of the region's band), or open every lock in the building. */
export type RuinEffect = Effect | { outcome: string } | { fight: true } | { earn: number } | { share: number } | { unlock: true };
export interface RuinOption extends Omit<JobOption, 'effects' | 'failEffects'> { effects?: RuinEffect[]; failEffects?: RuinEffect[] }
export interface RuinNode extends Omit<JobNode, 'options' | 'effects' | 'passives'> {
  effects?: RuinEffect[]; options: RuinOption[];
  passives?: (Omit<NonNullable<JobNode['passives']>[number], 'effects'> & { effects?: RuinEffect[] })[];
}
/**
 * Somebody who has got there first. When it is settled one way or another they either have a line left to say or are
 * gone. {ruin} is what the place is called, {place} and {far} the ends of its road, {job} a flag of its own.
 */
export interface TenantDef {
  id: string; weight?: number; regions?: string[]; plans?: string[];
  people: Record<string, JobPersonDef>; words?: Record<string, string[]>;
  start: { if?: Cond; node: string }[]; nodes: Record<string, RuinNode>;
  outcomes: Record<string, { after: string } | { gone: true }>;
  /** The outcome when a fight is won, and when it is lost. */
  won?: string; lost?: string;
  /** The share of the salvage they have had already (0..1). */
  had?: number;
}
/** The one thing the place itself has to say, by the kind of place. Its people are only names. */
export interface FindDef { id: string; plans: string[]; name: string; people?: Record<string, JobPersonDef>; words?: Record<string, string[]>; start: { if?: Cond; node: string }[]; nodes: Record<string, RuinNode> }

export interface RuinSiteDef { id: string; region: string; name: string; plan: string; style: string; road: string; along: number }
export interface RuinMap extends MapDef { plan: string; holds: Record<string, { table: string; locked: boolean }>; sign: string }
export interface RuinsDef {
  bands: Record<string, RuinBand>; tables: Record<string, SalvageRow[]>;
  /** The chance that there is nobody there; days before a place is worth another look; how much thinner each time. */
  empty: number; refillDays: number; thins: number;
  sites: RuinSiteDef[]; maps: Record<string, RuinMap>; tenants: TenantDef[]; finds: FindDef[];
}

/** Which props a person walks round. */
const FLAT = new Set<PropKind>(['debris', 'blanket', 'sign']);
/** What may lie in a way through. (A heap of rubble is half a metre high and two across: people walk round it.) */
const UNDERFOOT = new Set<PropKind>(['blanket', 'sign']);

function seedOf(s: string): number { let h = 2166136261; for (const c of s) h = Math.imul(h ^ c.charCodeAt(0), 16777619); return h >>> 0; }

function rngOf(seed: number): () => number {
  let a = seed >>> 0;
  return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}

interface Placed { def: RoomDef; row: number; x: number; y: number; w: number; d: number; broken: boolean }

/** Puts one together. Every container and the sign can be walked to from the way in, whatever fell where. */
export function buildRuin(site: RuinSiteDef, plan: RuinPlan, style: RuinStyle, rooms: Record<string, RoomDef>, band: RuinBand): RuinMap {
  const seed = seedOf(site.id);
  for (let go = 0; go < 60; go++) { const m = attempt(site, plan, style, rooms, band, seed + go * 7919); if (m) return m; }
  throw new Error(`${site.id} (${plan.id}): nothing that can be walked came of sixty tries`);
}

function attempt(site: RuinSiteDef, plan: RuinPlan, style: RuinStyle, rooms: Record<string, RoomDef>, band: RuinBand, seed: number): RuinMap | null {
  const next = rngOf(seed);
  const int = (a: number, b: number): number => a + Math.floor(next() * (b - a + 1));
  const pick = <T>(l: readonly T[]): T => l[Math.floor(next() * l.length)];
  // --- the building: rows of rooms, each row as wide as the widest
  const rows = plan.rows.map((r) => r.map((c) => rooms[pick(c)]));
  const widths = rows.map((r) => r.map((d) => d.w + int(0, d.grow ?? 0)));
  const inner = Math.max(...widths.map((w) => w.reduce((a, b) => a + b, 0) + w.length - 1));
  widths.forEach((w) => { let left = inner - (w.reduce((a, b) => a + b, 0) + w.length - 1); while (left-- > 0) w[int(0, w.length - 1)]++; });
  const margin = 5, deep = plan.yardDeep ?? 9;
  const depths = rows.map((r) => Math.max(...r.map((d) => d.d)));
  const height = depths.reduce((a, b) => a + b, 0) + rows.length + 1;
  const W = inner + 2 + margin * 2, H = height + margin + deep;
  const grid = Array.from({ length: H }, () => Array<string>(W).fill('.'));
  const placed: Placed[] = [];
  // the front row stands to the south, on the yard
  let y = margin;
  for (let r = rows.length - 1; r >= 0; r--) {
    let x = margin + 1;
    for (let i = 0; i < rows[r].length; i++) { placed.push({ def: rows[r][i], row: r, x, y: y + 1, w: widths[r][i], d: depths[r], broken: false }); x += widths[r][i] + 1; }
    y += depths[r] + 1;
  }
  const x0 = margin, x1 = margin + inner + 1, y0 = margin, y1 = y;
  for (let j = y0; j <= y1; j++) for (let i = x0; i <= x1; i++) grid[j][i] = 'W';
  const floors: Record<string, FloorKind> = {};
  const letters = 'abcdefghij';
  placed.forEach((p, k) => { floors[letters[k]] = p.def.floor ?? style.floor; for (let j = p.y; j < p.y + p.d; j++) for (let i = p.x; i < p.x + p.w; i++) grid[j][i] = letters[k]; });
  // --- ways through: a tree over the rooms first, then one more here and there
  const keep = new Set<string>();   // tiles nothing may stand on
  const free = (i: number, j: number): void => { for (const [a, b] of [[0, 0], [1, 0], [-1, 0], [0, 1], [0, -1]]) keep.add(`${i + a},${j + b}`); };
  const group = placed.map((_, k) => k);
  const root = (k: number): number => (group[k] === k ? k : root(group[k]));
  const links: { a: number; b: number; at: [number, number][] }[] = [];
  for (let a = 0; a < placed.length; a++) for (let b = a + 1; b < placed.length; b++) {
    const p = placed[a], q = placed[b];
    const at: [number, number][] = [];
    if (p.row === q.row && p.x + p.w + 1 === q.x) for (let j = p.y + 1; j < p.y + p.d - 1; j++) at.push([p.x + p.w, j]);
    if (Math.abs(p.row - q.row) === 1) { const [n0, s0] = p.y < q.y ? [p, q] : [q, p]; for (let i = Math.max(p.x, q.x) + 1; i < Math.min(p.x + p.w, q.x + q.w) - 1; i++) at.push([i, n0.y + n0.d]); void s0; }
    if (at.length) links.push({ a, b, at });
  }
  for (let i = links.length - 1; i > 0; i--) { const j = int(0, i); [links[i], links[j]] = [links[j], links[i]]; }
  const doors: [number, number, number][] = [];
  for (const l of links) {
    const joined = root(l.a) === root(l.b);
    if (joined && next() > 0.25) continue;
    group[root(l.a)] = root(l.b);
    const [i, j] = pick(l.at);
    if (doors.some(([a, b]) => Math.abs(a - i) + Math.abs(b - j) < 2)) continue;
    grid[j][i] = letters[l.a]; doors.push([i, j, l.a]); free(i, j);
  }
  if (new Set(placed.map((_, k) => root(k))).size > 1) return null;
  // --- the ways in: the front, wide for a bay, and as often as not one at the back
  const front = placed.filter((p) => p.row === 0);
  const shut = front.filter((p) => p.def.door !== 'shut');
  const main = shut.length ? pick(shut.filter((p) => p.def.door === 'bay').concat(shut)) : front[0];
  const open = (p: Placed, j: number, wide: number): number => {
    const i = p.x + Math.max(1, Math.floor((p.w - wide) / 2));
    for (let k = 0; k < wide; k++) { grid[j][i + k] = letters[placed.indexOf(p)]; free(i + k, j); }
    return i + (wide >> 1);
  };
  const doorX = open(main, y1, main.def.door === 'bay' ? 3 : 1);
  for (let j = y1; j < H; j++) for (const i of [doorX - 1, doorX, doorX + 1]) keep.add(`${i},${j}`);
  const back = placed.filter((p) => p.row === rows.length - 1);
  if (next() < 0.5) open(pick(back), y0, 1);
  // --- what has fallen: a room at an end with its side gone, open to the sky, its floor rubble
  const ends = placed.filter((p) => p !== main && (p.x === x0 + 1 || p.x + p.w === x1) && p.d >= 4 && p.def.id !== plan.sign.room);
  if (ends.length && next() < 0.6) {
    const p = pick(ends), k = letters[placed.indexOf(p)];
    p.broken = true; floors[k] = 'rubble';
    const side = p.x === x0 + 1 ? x0 : x1;
    for (let j = p.y; j < p.y + p.d; j++) grid[j][side] = 's';
  }
  // --- things
  const props: PropPlacement[] = [], holds: RuinMap['holds'] = {}, containers: Record<string, ContainerDef> = {};
  const taken = new Set<string>();
  let sign = '';
  const put = (q: RoomProp, ox: number, oy: number, w: number, d: number, inside: string | null, id?: string): boolean => {
    let i = q.x < 0 ? ox + w + q.x : ox + q.x, j = q.y < 0 ? oy + d + q.y : oy + q.y;
    i = Math.min(Math.max(i, ox), ox + w - 1); j = Math.min(Math.max(j, oy), oy + d - 1);
    if (i < 1 || j < 1 || i >= W - 1 || j >= H - 1) return false;
    if (inside ? grid[j][i] !== inside : grid[j][i] === 'W') return false;
    const at = `${i},${j}`;
    if (taken.has(at) || (keep.has(at) && !UNDERFOOT.has(q.kind))) return false;
    taken.add(at);
    props.push({ kind: q.kind, x: i, y: j, ...(q.rot !== undefined ? { rot: q.rot } : {}), ...(id ? { id } : {}) });
    return true;
  };
  let c = 0;
  for (const p of placed) {
    const k = letters[placed.indexOf(p)];
    for (const q of p.def.props) {
      const id = q.hold ? `hold_${c}` : !sign && p.def.id === plan.sign.room && q.kind === plan.sign.kind ? 'sign' : undefined;
      if (!id && next() < 0.2) continue;                           // somebody has had it, or burned it
      if (!put(q, p.x, p.y, p.w, p.d, k, id)) {
        if (!id) continue;
        // a doorway is where it stood: along another wall, then
        const walls: [number, number][] = [];
        for (let j = 0; j < p.d; j++) for (let i = 0; i < p.w; i++) if (!i || !j || i === p.w - 1 || j === p.d - 1) walls.push([i, j]);
        let done = false;
        for (let k2 = walls.length; k2 > 0 && !done; k2--) { const [i, j] = walls.splice(int(0, k2 - 1), 1)[0]; done = put({ ...q, x: i, y: j }, p.x, p.y, p.w, p.d, k, id); }
        if (!done) return null;
      }
      if (q.hold) { holds[`hold_${c}`] = { table: q.hold, locked: !!q.lock }; containers[`hold_${c}`] = { name: q.name ?? 'Crate', items: [], ...(q.lock ? { lock: int(band.lock[0], band.lock[1]) } : {}) }; c++; }
      if (id === 'sign') sign = id;
    }
    for (let k2 = p.broken ? 5 : int(0, 2); k2 > 0; k2--) put({ kind: 'debris', x: int(0, p.w - 1), y: int(0, p.d - 1), rot: int(0, 3) }, p.x, p.y, p.w, p.d, k);
  }
  if (!sign) return null;
  const f0 = y1 + 1;
  for (const q of plan.yard) put(q, x0, f0, x1 - x0 + 1, H - f0 - 1, null);
  for (let k = int(3, 6); k > 0; k--) put({ kind: pick(['rock_small', 'dead_tree', 'debris', 'rock'] as const), x: int(1, W - 2), y: int(1, H - 2), rot: int(0, 3) }, 0, 0, W, H, null);
  // ground worn bare in front of the door, and along the way in
  for (let j = f0; j < H; j++) for (let i = 0; i < W; i++) if (grid[j][i] === '.' && (Math.abs(i - doorX) <= 1 + int(0, 1) || (j < f0 + 5 && i >= x0 && i <= x1))) grid[j][i] = ',';
  // --- can it be walked?
  const solid = new Set(props.filter((p) => !FLAT.has(p.kind)).map((p) => `${p.x},${p.y}`));
  const start: [number, number] = [doorX, H - 2];
  const seen = new Set<string>([start.join()]); const todo = [start];
  while (todo.length) {
    const [i, j] = todo.pop()!;
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const u = i + a, v = j + b, at = `${u},${v}`;
      if (u < 0 || v < 0 || u >= W || v >= H || seen.has(at) || grid[v][u] === 'W' || solid.has(at)) continue;
      seen.add(at); todo.push([u, v]);
    }
  }
  const beside = (p: PropPlacement): boolean => [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => seen.has(`${p.x + a},${p.y + b}`)) || seen.has(`${p.x},${p.y}`);
  if (props.some((p) => p.id && !beside(p))) return null;
  if (doors.some(([i, j]) => !seen.has(`${i},${j}`))) return null;
  // where people stand: just inside, further in, in the yard
  const heaps = new Set(props.filter((p) => p.kind === 'debris').map((p) => `${p.x},${p.y}`));
  const clear = (i: number, j: number): boolean => seen.has(`${i},${j}`) && !solid.has(`${i},${j}`) && !heaps.has(`${i},${j}`);
  const near = (cx: number, cy: number, not: Set<string>): { x: number; y: number } | null => {
    for (let r = 0; r < 12; r++) for (let b = -r; b <= r; b++) for (let a = -r; a <= r; a++) {
      if (Math.max(Math.abs(a), Math.abs(b)) !== r) continue;
      const at = `${cx + a},${cy + b}`;
      if (clear(cx + a, cy + b) && !not.has(at) && !doors.some(([i, j]) => i === cx + a && j === cy + b)) { not.add(at); return { x: cx + a, y: cy + b }; }
    }
    return null;
  };
  const used = new Set<string>([start.join()]);
  const mid = (p: Placed): [number, number] => [p.x + Math.floor(p.w / 2), p.y + Math.floor(p.d / 2)];
  const far = placed.filter((p) => p !== main).sort((a, b) => Math.hypot(mid(b)[0] - doorX, mid(b)[1] - y1) - Math.hypot(mid(a)[0] - doorX, mid(a)[1] - y1))[0] ?? main;
  const spots: Record<string, { x: number; y: number }> = {};
  for (const [id, at] of [['here', [doorX, f0 + 3]], ['ahead', mid(main)], ['ahead2', [mid(main)[0] + 1, mid(main)[1]]], ['side', [doorX + 3, f0 + 1]], ['side2', [doorX - 3, f0 + 2]], ['far', mid(far)], ['fire', [mid(far)[0] + 1, mid(far)[1]]]] as [string, [number, number]][]) {
    const s = near(at[0], at[1], used); if (!s) return null; spots[id] = s;
  }
  const T = (floor: FloorKind): TileDef => ({ floor });
  const legend: Record<string, TileDef> = { '.': T(style.ground), ',': T(style.yard), s: T('rubble'), W: { wall: style.wall, floor: style.floor, wallHeight: style.height, roof: style.roof } };
  for (const [k, f] of Object.entries(floors)) legend[k] = T(f);
  return {
    id: site.id, name: site.name, seed: seed % 100000, plan: plan.id,
    layout: grid.map((r) => r.join('')), legend, props, lights: [],
    spawns: [{ id: 'start', x: start[0], y: start[1], facing: 0 }],
    exits: [{ x: 0, y: H - 1, w: W, h: 1, to: { worldMap: true }, label: 'Back to the road' }], spots, holds, sign,
    containers,
    ambience: { indoor: false, fogColor: 0xc8b89c, fogDensity: 0.015, dust: 0.5, grade: 0.6, mood: 'haze', sound: 'wind' },
  };
}

/** Everything wrong with the ruins, in words. */
export function validateRuins(r: RuinsDef, c: {
  items: Record<string, unknown>; roles: Record<string, unknown>; regions: Record<string, unknown>; maps: Record<string, unknown>; worldMap: { locations: Record<string, { name: string; region?: string }>; routes: { a: string; b: string }[] };
}): string[] {
  const errs: string[] = [];
  const names = new Set(Object.values(c.worldMap.locations).map((l) => l.name));
  const roads = new Set(c.worldMap.routes.map((x) => `${x.a}-${x.b}`));
  for (const id of Object.keys(c.regions)) if (!r.bands[id]) errs.push(`ruins: no band for ${id}`);
  for (const s of r.sites) {
    if (!c.regions[s.region]) errs.push(`${s.id}: unknown region ${s.region}`);
    if (names.has(s.name)) errs.push(`${s.id}: ${s.name} is already the name of a place`);
    names.add(s.name);
    if (/^the /i.test(s.name)) errs.push(`${s.id}: "${s.name}" is a noun, not a name`);
    if (!roads.has(s.road)) errs.push(`${s.id}: no road ${s.road}`);
    if (s.along <= 0 || s.along >= 1) errs.push(`${s.id}: ${s.along} is not on the road`);
    if (c.maps[s.id]) errs.push(`${s.id}: also a map of the content's own`);
    if (!r.finds.some((f) => f.plans.includes(r.maps[s.id].plan))) errs.push(`${s.id}: a ${r.maps[s.id].plan} has nothing to say`);
  }
  for (const [id, t] of Object.entries(r.tables)) {
    for (const [item, w, lo, hi] of t) if (!c.items[item] || w <= 0 || lo < 1 || hi < lo) errs.push(`ruins: salvage ${id}: ${item}`);
    if (!t.some((x) => !x[4] || x[4] <= 1)) errs.push(`ruins: salvage ${id} is empty in the first region`);
  }
  const talk = (at: string, d: { people?: Record<string, JobPersonDef>; words?: Record<string, string[]>; start: { if?: Cond; node: string }[]; nodes: Record<string, RuinNode> }, outcomes?: Record<string, unknown>): Set<string> => {
    const used = new Set<string>();
    const people = new Set(Object.keys(d.people ?? {})), words = new Set([...Object.keys(d.words ?? {}), 'ruin', 'place', 'far', 'job', 'name', 'they', 'them', 'their', 'theirs', 'themself']);
    for (const m of JSON.stringify(d).matchAll(/\{(\w+)(?:\.(\w+))?\}/g)) if (m[2] ? !people.has(m[1]) || !FORMS.has(m[2].toLowerCase()) : !people.has(m[1]) && !words.has(m[1])) errs.push(`${at}: ${m[0]} is nobody and nothing`);
    for (const p of Object.values(d.people ?? {})) if (!c.roles[p.role]) errs.push(`${at}: nothing to dress a ${p.role} in`);
    for (const p of Object.values(d.people ?? {})) for (const i of [...(p.equip ?? []), ...(p.inventory ?? []).map((e) => e[0])]) if (!c.items[i]) errs.push(`${at}: unknown item ${i}`);
    const fx = (es?: RuinEffect[]): void => {
      for (const e of es ?? []) {
        if ('outcome' in e) { used.add(e.outcome); if (!outcomes?.[e.outcome]) errs.push(`${at}: unknown outcome ${e.outcome}`); }
        if ('fight' in e && !Object.values(d.people ?? {}).some((p) => p.fights)) errs.push(`${at}: a fight with nobody in it`);
        for (const k of ['give', 'take'] as const) if (k in e && !c.items[(e as Record<string, string>)[k]]) errs.push(`${at}: unknown item in ${JSON.stringify(e)}`);
        for (const k of ['earn', 'share'] as const) if (k in e && !((e as Record<string, number>)[k] > 0 && (e as Record<string, number>)[k] <= 1.2)) errs.push(`${at}: ${JSON.stringify(e)}`);
      }
    };
    const reached = new Set(d.start.map((s) => s.node));
    if (!d.start.length || d.start[d.start.length - 1].if) errs.push(`${at}: may have nowhere to start`);
    for (const [id, n] of Object.entries(d.nodes)) {
      fx(n.effects); n.passives?.forEach((p) => fx(p.effects));
      if (!n.options.length) errs.push(`${at}.${id}: no way on`);
      if (!n.options.some((o) => !o.if && !o.check)) errs.push(`${at}.${id}: may have no way on`);
      for (const o of n.options) {
        fx(o.effects); fx(o.failEffects);
        for (const to of [o.next, o.fail]) if (to) { reached.add(to); if (!d.nodes[to]) errs.push(`${at}.${id}: leads to ${to}, which is not there`); }
        if (o.check && !o.fail && !o.failEffects) errs.push(`${at}.${id}: failing "${o.text}" does nothing`);
        if (!o.next && !o.exit) errs.push(`${at}.${id}: "${o.text}" neither leads on nor ends`);
      }
      const seen = new Set<string>(); const todo = [id];
      while (todo.length) for (const o of d.nodes[todo.pop()!]?.options ?? []) for (const to of [o.next, o.fail]) if (to && !seen.has(to)) { seen.add(to); todo.push(to); }
      if ((seen.has(id) || d.start.some((s) => s.node === id)) && !n.again) errs.push(`${at}.${id}: can be come back to and has no "again"`);
    }
    for (const s of reached) if (!d.nodes[s]) errs.push(`${at}: starts at a node that is not there (${s})`);
    for (const id of Object.keys(d.nodes)) if (!reached.has(id)) errs.push(`${at}: nothing leads to ${id}`);
    return used;
  };
  const ids = new Set<string>();
  for (const t of r.tenants) {
    const at = `ruins tenant ${t.id}`;
    if (ids.has(t.id)) errs.push(`${at}: twice`);
    ids.add(t.id);
    const used = talk(at, t, t.outcomes);
    if (Object.values(t.people).some((p) => p.fights)) { if (!t.won || !t.lost) errs.push(`${at}: a fight needs an outcome won and lost`); }
    for (const o of [t.won, t.lost]) if (o) { used.add(o); if (!t.outcomes[o]) errs.push(`${at}: unknown outcome ${o}`); }
    if (Object.keys(t.outcomes).length < 2) errs.push(`${at}: only one way it can go`);
    for (const o of Object.keys(t.outcomes)) if (!used.has(o)) errs.push(`${at}: nothing brings about ${o}`);
    if (!Object.values(t.people).some((p) => p.spot)) errs.push(`${at}: nobody is there`);
    for (const p of Object.values(t.people)) if (p.spot && Object.values(r.maps).some((m) => !m.spots?.[p.spot!])) errs.push(`${at}: no spot ${p.spot}`);
  }
  for (const f of r.finds) { if (ids.has(f.id)) errs.push(`ruins find ${f.id}: twice`); ids.add(f.id); talk(`ruins find ${f.id}`, f); }
  return errs;
}
const FORMS = new Set(['they', 'them', 'their', 'theirs', 'themself', 'person', 'child', 'sibling', 'spouse', 'parent', 'youth', 'age']);
