import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS, QUESTS } from '../src/content';
import { names, NOWHERE, validatePlaces, whither } from '../tools/port/whither';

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
  it('is the one person who can settle it, when its words send the player to speak with somebody', () => {
    expect(at({ text: 'Talk to the widow', done: { flag: 'told' } })).toEqual({ map: 'town', npc: 'n1' });
    expect(at({ text: 'Ask the corporal why', done: { flag: 'told' } })).toEqual({ map: 'town', npc: 'n1' });
    // (who it is, is the task)
    expect(at({ text: 'Talk to whoever speaks for them', done: { flag: 'told' } })).toEqual({ map: 'town' });
    expect(at({ text: 'Find out who told', done: { flag: 'told' } })).toEqual({ map: 'town' });
    // (a town given by hand is kept, and the one person of it marked)
    expect(at({ text: 'Talk to the widow', done: { knows: 'both' }, at: { map: 'town' } })).toEqual({ map: 'town', npc: 'n1' });
    // (two could: nobody is picked for the player)
    expect(at({ text: 'Talk to the widow', done: { knows: 'both' } })).toBeUndefined();
  });
  it('is the thing that settles it, when its words name it and no other as well', () => {
    const m = { ...world, maps: { yard: { id: 'yard', name: 'The Yard', talk: { pump: { name: 'The windpump', dialogue: 'd3' }, old: { name: 'The old pump', dialogue: 'd3' } }, containers: { tin: { name: 'Blue Tin', items: [['k_tin', 1]] } } } }, dialogues: { ...world.dialogues, d3: { nodes: { a: { effects: [{ set: 'mended' }] } } } } };
    const on = (o: any) => whither({ ...m, quests: quest([{ id: 'o', ...o }]) } as any).get('q/s/o');
    expect(on({ text: 'Mend the windpump', done: { flag: 'mended' } })).toEqual({ map: 'yard', thing: 'pump' });
    expect(on({ text: 'Mend it', done: { flag: 'mended' } })).toEqual({ map: 'yard' });
    expect(on({ text: 'Find the blue tin', done: { item: 'k_tin' } })).toEqual({ map: 'yard', thing: 'tin' });
    expect(on({ text: 'Find what they hid', done: { item: 'k_tin' } })).toEqual({ map: 'yard' });
  });
  it('is not said where several places could settle it, unless its words say which', () => {
    expect(at({ text: 'Learn it', done: { knows: 'both' } })).toBeUndefined();
    expect(at({ text: 'Learn it at the Fourways', done: { knows: 'both' } })).toEqual({ map: 'road' });
    expect(at({ text: 'Learn it', done: { knows: 'nobody_teaches_this' } })).toBeUndefined();
  });
  it('is several people of one place, when its words name each of them', () => {
    const two = { ...world, maps: { ...world.maps, town: { ...world.maps.town, npcs: [{ def: 'n1' }, { def: 'n2' }] } } };
    const on = (o: any) => whither({ ...two, quests: quest([{ id: 'o', ...o }]) } as any).get('q/s/o');
    expect(on({ text: 'Ask Mags or Pike', done: { knows: 'both' } })).toEqual({ map: 'town', among: ['n1', 'n2'] });
    expect(on({ text: 'Ask Mags', done: { knows: 'both' } })).toEqual({ map: 'town', npc: 'n1' });
    const faults = (among: string[]) => validatePlaces({ ...two, quests: quest([{ id: 'o', text: 'Ask at the bar, and at the counter', done: { flag: 'told' }, at: { map: 'town', among } }]) } as any, {});
    expect(faults(['n1'])).toEqual([]);
    expect(faults(['n1', 'n2'])).toHaveLength(1);
    expect(faults(['n1', 'n3'])).toHaveLength(1);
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
      for (const n of v.among ?? []) expect((MAPS as any)[v.map].npcs.some((x: any) => x.def === n), k).toBe(true);
      if (v.thing) expect((MAPS as any)[v.map].talk?.[v.thing] ?? (MAPS as any)[v.map].containers?.[v.thing], k).toBeDefined();
    }
  });
  it('is owed by every objective the main story requires, or its reason is on the list', () => {
    expect(validatePlaces({ quests: QUESTS, dialogues: DIALOGUES, npcs: NPCS, maps: MAPS } as any)).toEqual([]);
    expect(Object.keys(NOWHERE).length).toBeLessThan(6);
    const faults = (o: any, critical = true, list = {}) => { const quests = quest([{ id: 'o', ...o }]); quests.q.critical = critical; return validatePlaces({ ...world, quests } as any, list); };
    const lost = { text: 'Learn it', done: { knows: 'both' } };
    expect(faults(lost)).toHaveLength(1);
    expect(faults({ ...lost, at: { map: 'town' } })).toEqual([]);
    expect(faults({ ...lost, optional: true })).toEqual([]);
    expect(faults(lost, false)).toEqual([]);
    expect(faults(lost, true, { 'q/s/o': 'read anywhere' })).toEqual([]);
    expect(faults({ text: 'Tell Mags', done: { flag: 'told' } }, true, { 'q/s/o': 'stale' })).toHaveLength(1);
    expect(faults({ ...lost, at: { map: 'town' } }, true, { 'q/s/gone': 'stale' })).toHaveLength(1);
  });
  it('given by hand is on the map, and marks nobody whom the words do not name', () => {
    const faults = (at: any, text = 'Tell Mags') => validatePlaces({ ...world, quests: quest([{ id: 'o', text, done: { knows: 'both' }, at }]) } as any, {});
    expect(faults({ map: 'town', npc: 'n1' })).toEqual([]);
    expect(faults({ map: 'moon' })).toHaveLength(1);
    expect(faults({ map: 'town', npc: 'n2' }, 'Tell Pike')).toHaveLength(1);
    expect(faults({ map: 'town', npc: 'n1' }, 'Tell the one who knows')).toHaveLength(1);
  });
});
