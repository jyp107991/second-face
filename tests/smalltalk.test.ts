import { describe, expect, it } from 'vitest';
import type { DialogueDef } from '../src/engine/dialogue/dialogue';
import { DIALOGUES } from '../src/content/dialogue';
import { EXTRA_DIALOGUES } from '../src/content/dialogue/extras';
import { SMALLTALK_DIALOGUES } from '../src/content/dialogue/smalltalk';
import { MAPS } from '../src/content';
import people from './smalltalk_people.json';

/**
 * The ordinary people of every place have words of their own. Who they are (trade, sex, age, in the order the game makes them)
 * is in smalltalk_people.json, read out of the game's own Core/Npc/Extras.cs `Of`; when a map's `extras` or seed change, it is
 * out of date, the first test says so, and the order of the trees within a role wants looking at again (a child's words are a
 * child's).
 */
const PEOPLE = people as unknown as Record<string, [role: string, sex: string, age: number][]>;
const TEST_MAPS = new Set(['bench_crowd']);
const TO_WRITE = new Set(['md_bridgeward', 'md_crown', 'md_spire', 'md_spire_top', 'md_ring', 'hs_skirts', 'rc_fourways', 'rc_halt_w', 'rc_halt_e', 'rc_yard', 'ds_stilts', 'ds_rigs', 'md_docks', 'tm_pit', 'nw_sawtown', 'nw_landing', 'an_spindle', 'hc_terrace', 'hc_clinic', 'hc_board', 'hc_works']);
const ENOUGH = 12;   // beyond this a place may say the same twice
const places = Object.values(MAPS).filter((m) => m.extras?.length && !TEST_MAPS.has(m.id));
const own = new Map(SMALLTALK_DIALOGUES.map((d) => [d.id, d]));

const texts = (d: DialogueDef): string[] => Object.values(d.nodes).flatMap((n) => [n.text, n.again]).flatMap((t) =>
  (t === undefined ? [] : typeof t === 'string' ? [t] : t.map((v) => v.text)));

/** Extras.cs `Talk`: the first of the place's words for the trade, then for anyone, not yet given to a neighbour. */
function given(map: string): (string | undefined)[] {
  const taken = new Set<string>();
  return PEOPLE[map].map(([role]) => {
    for (const stem of [`d_x_${map}_${role}_`, `d_x_${map}_any_`])
      for (let n = 0; own.has(stem + n); n++) if (!taken.has(stem + n)) { taken.add(stem + n); return stem + n; }
    return undefined;
  });
}

describe('small talk', () => {
  it('knows the people of every place as the game makes them', () => {
    for (const m of places) {
      const count = m.extras!.reduce((s, e) => s + e.count, 0), roles = new Set(m.extras!.flatMap((e) => e.roles ?? ['settler', 'labourer', 'trader']));
      expect(PEOPLE[m.id]?.length, `${m.id}: its people have changed; read them out of the game again`).toBe(count);
      for (const [r] of PEOPLE[m.id]) expect(roles.has(r), `${m.id} has a ${r}`).toBe(true);
    }
  });

  it('gives every person of a place their own words, up to twelve', () => {
    const short: string[] = [];
    for (const m of places.filter((p) => !TO_WRITE.has(p.id))) {
      const has = given(m.id).filter(Boolean).length, wants = Math.min(PEOPLE[m.id].length, ENOUGH);
      if (has < wants) short.push(`${m.id} ${has}/${wants}`);
    }
    expect(short).toEqual([]);
  });

  it('numbers them without gaps, for places and trades that exist', () => {
    const stems = new Map<string, Set<number>>();
    for (const d of SMALLTALK_DIALOGUES) {
      const m = /^d_x_(.+)_([a-z]+)_(\d+)$/.exec(d.id)!;
      expect(m, d.id).toBeTruthy();
      expect(MAPS[m[1]], d.id).toBeTruthy();
      if (m[2] !== 'any') expect(PEOPLE[m[1]].some(([r]) => r === m[2]), `${d.id}: nobody there does that`).toBe(true);
      const k = `${m[1]}/${m[2]}`;
      stems.set(k, (stems.get(k) ?? new Set()).add(Number(m[3])));
      expect(DIALOGUES[d.id], `${d.id} is registered`).toBeTruthy();
    }
    for (const [k, ns] of stems) expect([...ns].sort((a, b) => a - b), k).toEqual([...Array(ns.size).keys()]);
    for (const k of stems.keys()) { const [map, role] = k.split('/'); if (role !== 'any') expect(stems.get(k)!.size, `${k}: words that nobody is there to say`).toBeLessThanOrEqual(PEOPLE[map].filter(([r]) => r === role).length); }
  });

  it('says nothing twice, anywhere', () => {
    const seen = new Map<string, string>(), twice: string[] = [];
    for (const d of [...SMALLTALK_DIALOGUES, ...EXTRA_DIALOGUES]) for (const t of new Set(texts(d))) {
      if (seen.has(t)) twice.push(`${seen.get(t)} and ${d.id}: ${t}`);
      seen.set(t, d.id);
    }
    expect(twice).toEqual([]);
  });

  it('keeps what is only Shale\'s in Shale, and never takes a neighbour for a stranger', () => {
    const shale = /\b([Ss]heriff|[Ss]aloon|Mags|Pike|Calla|Pardo)\b/;
    for (const d of [...SMALLTALK_DIALOGUES, ...EXTRA_DIALOGUES]) {
      const lines = [...texts(d), ...Object.values(d.nodes).flatMap((n) => n.options.map((o) => String(o.text)))];
      if (!d.id.startsWith('d_x_shale_')) for (const t of lines) if (shale.test(t)) expect(t, d.id).toContain('Shale');
      for (const t of lines) expect(t, d.id).not.toMatch(/not from (round )?here/i);
    }
  });

  it('has a way out of every node, and no question asked twice', () => {
    for (const d of SMALLTALK_DIALOGUES) for (const [k, n] of Object.entries(d.nodes)) {
      expect(n.options.some((o) => o.exit && !o.if), `${d.id} ${k}`).toBe(true);
      const said = n.options.map((o) => o.text);
      expect(new Set(said).size, `${d.id} ${k}`).toBe(said.length);
    }
  });

  it('is short enough for a phone', () => {
    const words = (t: string) => t.split(/\s+/).length;
    const long = SMALLTALK_DIALOGUES.flatMap((d) => texts(d).filter((t) => words(t) > 65).map((t) => `${d.id} (${words(t)}): ${t}`));
    expect(long).toEqual([]);
  });

  it('every group calls out three to six short things of its own', () => {
    const said = new Map<string, string>();
    for (const m of Object.values(MAPS)) {
      if (!m.settlement || m.id.startsWith('bench')) continue;
      for (const [i, x] of (m.extras ?? []).entries()) {
        const b = x.barks ?? [], at = `${m.id} ${i}`;
        expect(b.length, at).toBeGreaterThanOrEqual(3);
        expect(b.length, at).toBeLessThanOrEqual(6);
        for (const t of b) {
          expect(t.split(/\s+/).length, `${at}: ${t}`).toBeLessThan(8);
          expect(said.get(t), `"${t}" is called out in ${at} too`).toBeUndefined();
          said.set(t, at);
        }
      }
    }
  });
});
