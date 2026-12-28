// A thing's page (a desk, a chair, a door) is its owner's words while they stand by it: their name and their face go beside them (Game/Play/Walkabout.cs `LookAt`,
// V178). So a line nobody says must be given to the narrator, or a description of a locked door is put in the mouth of whoever stands near.
import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS } from '../src/content';

/** Lines of somebody's that hold no quoted word: a voice through a grille writes without quotes, and a man in a chair is told of as he waits. */
const THEIRS = ['d_a3_grille.riddle_close', 'd_a3_grille.inside', 'd_hc_lawal.decide', 'd_hc_lawal.kes_lost'];
const texts = (t: unknown): string[] => (t === undefined ? [] : typeof t === 'string' ? [t] : (t as { text: string }[]).map((v) => v.text));

describe('the pages of things', () => {
  it('give their owner, who stands on the map, only lines with their words in them', () => {
    const said = new Set<string>(), told = new Set<string>();
    for (const m of Object.values(MAPS)) for (const t of Object.values(m.talk ?? {})) {
      const d = DIALOGUES[t.dialogue];
      if (!d || !(m.npcs ?? []).some((p) => p.def === d.owner)) continue;
      for (const [k, n] of Object.entries(d.nodes)) if (!n.speaker) (texts(n.text).some((x) => x.includes('"')) ? said : told).add(`${d.id}.${k}`);
    }
    expect(said.size).toBeGreaterThan(80);
    expect([...told].sort()).toEqual([...THEIRS].sort());
  });
});
