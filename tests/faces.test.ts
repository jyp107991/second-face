// Whose face is whose (CLAUDE.md 2, owner 2026-12-29): the people who matter have a face nobody else has; of the rest at most five named people share one,
// never two in one town (in the megacity, 183 named people on fourteen maps: in one district). One head under two outfits or two hairdos of the library's is one face (RbCastData.One). A machine's shell is nobody's face.
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const text = (p: string) => readFileSync(new URL('../' + p, import.meta.url), 'utf8');
const [worn, same] = text('unity/Assets/SecondFace/Core/Npc/RbCastData.cs').split('One = new()');
const pairs = (s: string) => [...s.matchAll(/\["(\w+)"\] = "(\w+)"/g)].map((m) => [m[1], m[2]] as const);
const one = new Map(pairs(same));
const own: { id: string; whose: string | null; kept: string | null; head?: string; hair?: string }[] = JSON.parse(text('tools/unity/people/data/principals.json')).principals;
const content = 'unity/Assets/StreamingAssets/content/';
type Place = { settlement?: string; npcs?: { def?: string }[] };
const table = <T>(f: string): Record<string, T> => { const d = JSON.parse(text(content + f)); return (Array.isArray(d) ? Object.fromEntries(d.map((x: { id: string }) => [x.id, x])) : d) as Record<string, T>; };
const maps = table<Place>('maps.json');
const shells = new Set([...text('unity/Assets/SecondFace/Core/Npc/Machines.cs').matchAll(/\["(npc_\w+)"\] = new Make/g)].map((x) => x[1]));
const cast = pairs(worn).filter(([who]) => who.startsWith('npc_') && !shells.has(who)).map(([who, body]) => ({ who, face: one.get(body) ?? body, body }));

describe('faces of the cast', () => {
  it('the whole cast is dealt', () => expect(cast.length).toBeGreaterThan(450));
  it('whoever matters has a face of their own', () => {
    for (const r of own.filter((o) => o.whose && !shells.has(o.whose))) expect(cast.filter((c) => c.body === r.id).map((c) => c.who), r.id).toEqual([r.whose]);
  });
  it('and hair of their own: the head whole as photographed, and nobody else wears that head', () => {
    const whole = new Map([...text('tools/unity/people/hair/whole.txt').matchAll(/^(own_\w+) (\w+)$/gm)].map((m) => [m[1], m[2]] as const));
    for (const r of own.filter((o) => o.whose && !shells.has(o.whose))) {
      expect(r.hair, r.id + ': hair of another head').toBeUndefined();
      expect(whole.get(r.id), r.id).toBe(r.kept ? whole.get(r.id) : r.head);
      expect(whole.has(r.id), r.id + ' in whole.txt').toBe(true);
      if (r.head) expect(cast.filter((c) => c.face === (one.get(r.head!) ?? r.head)).map((c) => c.who), `${r.id}: others with the head of ${r.head}`).toEqual([]);
    }
  });
  it('nobody at all wears hair of another head', () => {
    const town = new Map([...text('tools/unity/people/hair/town.txt').matchAll(/^(own_\w+) (\w+) (\w+) (\w+)$/gm)].map((m) => [m[1], m[4]] as const));
    const whole = new Set([...text('tools/unity/people/hair/whole.txt').matchAll(/^(own_\w+) /gm)].map((m) => m[1]));
    for (const r of own) { expect(r.hair, r.id).toBeUndefined(); expect(town.has(r.id) || whole.has(r.id), r.id + ' in town.txt or whole.txt').toBe(true); }
  });
  it('at most five share one', () => {
    const by = new Map<string, string[]>();
    for (const c of cast) by.set(c.face, [...(by.get(c.face) ?? []), c.who]);
    expect([...by].filter(([, w]) => w.length > 5)).toEqual([]);
  });
  it('a child\'s body is a child\'s, and nobody else\'s', () => {      // (eleven people of 16 to 60 stood in one until 2026-12-29)
    const npcs = table<{ look?: { age?: number } }>('npcs.json');
    expect(cast.filter((c) => c.body.includes('_Child_') !== ((npcs[c.who]?.look?.age ?? 35) < 14)).map((c) => `${c.who}:${c.body}`)).toEqual([]);
  });
  it('glasses, goggles and masks are fitted to the head that wears them', () => {      // (the faces were dealt again on 2026-12-29 and a man in the first hour lost his mask: it was still made for his old head)
    const kinds = new Map([...text('unity/Assets/SecondFace/Core/Npc/EyewearOf.cs').matchAll(/(\w+) = "(\w+)"/g)].map((m) => [m[1], m[2]] as const));
    const wears = [...text('unity/Assets/SecondFace/Core/Npc/EyewearOf.cs').matchAll(/\["(npc_\w+)"\] = (\w+),/g)].map((m) => `${new Map(pairs(worn)).get(m[1])}:${kinds.get(m[2])}`);
    const made = [...text('tools/unity/people/eyewear.py').match(/^WHO=.*$/m)![0].matchAll(/\('(\w+)','(\w+)'\)/g)].map((m) => `${m[1]}:${m[2]}`);
    expect(wears.length).toBeGreaterThan(0);
    expect(wears.sort()).toEqual(made.sort());
  });
  it('never two in one town or on one map', () => {
    const at = new Map<string, Set<string>>(); const size = new Map<string, number>();
    for (const m of Object.values(maps)) if (m.settlement) size.set(m.settlement, (size.get(m.settlement) ?? 0) + 1);
    for (const [id, m] of Object.entries(maps)) for (const n of m.npcs ?? []) if (n.def) (at.get(n.def) ?? at.set(n.def, new Set()).get(n.def)!).add(id).add('town:' + (m.settlement && size.get(m.settlement)! < 10 ? m.settlement : id));
    const seen = new Map<string, string>(); const twice: string[] = [];
    for (const c of cast) for (const p of at.get(c.who) ?? []) { const k = p + ' ' + c.face; const o = seen.get(k); if (o && o !== c.who) twice.push(`${k}: ${o} ${c.who}`); else seen.set(k, c.who); }
    expect(twice).toEqual([]);
  });
});
