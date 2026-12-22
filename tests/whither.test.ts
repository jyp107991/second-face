import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS, QUESTS } from '../src/content';
import { names, whither } from '../tools/port/whither';

/* eslint-disable @typescript-eslint/no-explicit-any */
const quest = (objectives: any[]) => ({ q: { id: 'q', stages: { s: { objectives } } } }) as any;
const world = {
  npcs: { n1: { id: 'n1', name: 'Mags Orrel', dialogue: 'd1' }, n2: { id: 'n2', name: 'Factor Pike', dialogue: 'd2' } },
  maps: { town: { id: 'town', name: 'Shale', npcs: [{ def: 'n1' }] }, road: { id: 'road', name: 'The Fourways', npcs: [{ def: 'n2' }], containers: { box: { items: [['k_key', 1]] } } } },
  dialogues: { d1: { nodes: { a: { options: [{ effects: [{ set: 'told' }, { learn: 'both' }] }] } } }, d2: { nodes: { a: { effects: [{ learn: 'both' }] } } } },
};
const at = (o: any) => whither({ ...world, quests: quest([{ id: 'o', ...o }]) } as any).get('q/s/o');

describe('where an objective is met', () => {
  it('is where the one who settles it stands, named only when its words name them', () => {
    expect(at({ text: 'Tell Mags', done: { flag: 'told' } })).toEqual({ map: 'town', npc: 'n1' });
    expect(at({ text: 'Tell someone who cares', done: { flag: 'told' } })).toEqual({ map: 'town' });
    expect(at({ text: 'Find the key', done: { item: 'k_key' } })).toEqual({ map: 'road' });
    expect(at({ text: 'Reach Shale', done: { flag: 'visited_town' } })).toEqual({ map: 'town' });
  });
  it('is not said where several places could settle it, unless its words say which', () => {
    expect(at({ text: 'Learn it', done: { knows: 'both' } })).toBeUndefined();
    expect(at({ text: 'Learn it at the Fourways', done: { knows: 'both' } })).toEqual({ map: 'road' });
    expect(at({ text: 'Learn it', done: { knows: 'nobody_teaches_this' } })).toBeUndefined();
  });
  it('is the content\'s own word where it is given', () => {
    expect(at({ text: 'Learn it', done: { knows: 'both' }, at: { map: 'town' } })).toEqual({ map: 'town' });
  });
  it('knows a name from a title', () => {
    expect(names('Speak with the factor', NPCS.npc_sh_04 ?? { name: 'Factor Pike' })).toBe(false);
    expect(names('Speak with Pike', { name: 'Factor Pike' })).toBe(true);
    expect(names('See the Pikemen', { name: 'Factor Pike' })).toBe(false);
  });
  it('is known for most of the game, on maps and people it has', () => {
    const w = whither({ quests: QUESTS, dialogues: DIALOGUES, npcs: NPCS, maps: MAPS } as any);
    const all = Object.values(QUESTS).flatMap((q) => Object.values(q.stages).flatMap((s) => s.objectives ?? [])).length;
    expect(w.size / all).toBeGreaterThan(0.65);
    for (const [k, v] of w) {
      expect((MAPS as any)[v.map], k).toBeDefined();
      if (v.npc) expect((MAPS as any)[v.map].npcs.some((n: any) => n.def === v.npc), k).toBe(true);
    }
  });
});
