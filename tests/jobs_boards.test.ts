import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, WORLD_MAP } from '../src/content';
import { JOBS } from '../src/content/jobs';

/** The boards and the caravan's posts stand in the towns they are for (tools/maps/boards.py), and can be read there. */
const talks = Object.values(MAPS).flatMap((m) => Object.entries(m.talk ?? {}).map(([prop, t]) => ({ map: m, prop, t })));

describe('the boards of the towns', () => {
  it('every settlement with work to give has one board, and every board has a settlement', () => {
    const boards = talks.filter((x) => x.t.dialogue.startsWith('d_jobs_')).map((x) => x.t.dialogue.slice('d_jobs_'.length)).sort();
    expect(boards).toEqual(Object.keys(JOBS.boards).sort());
  });

  it('every stop of the caravan has its post', () => {
    const posts = talks.filter((x) => x.t.dialogue.startsWith('d_caravan_')).map((x) => x.t.dialogue.slice('d_caravan_'.length)).sort();
    expect(posts).toEqual([...WORLD_MAP.networks.net_caravan.stops].sort());
  });

  it('whatever can be read is written, and stands in the map', () => {
    const wrong = talks.filter(({ map, prop, t }) => !(map.props?.some((p) => p.id === prop) || map.doors?.some((d) => d.id === prop)) || !(t.dialogue in DIALOGUES || t.dialogue.startsWith('d_jobs_')));
    expect(wrong.map((x) => `${x.map.id}.${x.prop}: ${x.t.dialogue}`)).toEqual([]);
  });
});
