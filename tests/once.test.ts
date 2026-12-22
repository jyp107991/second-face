import { describe, expect, it } from 'vitest';
import { DIALOGUES, FACTIONS, ITEMS, MAPS, NPCS, QUESTS, ROAD_ENCOUNTERS } from '../src/content/index';
import { doorsOf, twice } from './again';

/**
 * What a conversation gives once in a life, it gives once: papers and tools, experience, trust, approval, affection, standing
 * and news that speaks well of the player. Only a service may be asked for again: goods or money, for a price or for hours.
 */
const SERVICES: [RegExp, string][] = [
  [/^well\.fill$/, 'dirty water in, clean water out'],
  [/^well\.drink$/, 'a mended well, for whoever carries fewer than three waters'],
  [/^stall\.buy$/, 'a tin at its price'],
  [/^sprint\..*\.again$/, 'a race for the stake put down'],
  [/^nets\.go\./, 'a night with the nets'],
  [/^dive\..*\.3\.(hose|bag)$/, 'three hours of diving, on hired air or your own'],
  [/^dk\.callon\..*\.again$/, 'a shift on the docks'],
  [/^dk\.gr\.fish\.again$/, 'a rented line'],
  [/^face\..*\.wage$/, 'a shift at the face'],
  [/^traps\..*\.wage$/, 'a day round the traps'],
  [/^tailrace\.again$/, 'three hours at the eel traps'],
  [/^berit\.work$/, 'a day on the boom'],
  [/^drive\.ride$/, 'a ride down the drive'],
  [/^winch\.day$/, 'a day on the winch'],
  [/^run\..*\.wage$/, 'three hours picking the glass'],
];
const GOODS = /^\d+ (?!k_|xp$)\w+$/;

describe('what is given once', () => {
  it('nothing given once in a life can be had twice', { timeout: 300_000 }, () => {
    const doors = doorsOf(MAPS as never, NPCS as never, DIALOGUES, Object.values(ROAD_ENCOUNTERS) as never, ITEMS as never);
    const wrong: string[] = [], met = new Set<RegExp>();
    for (const t of Object.values(DIALOGUES)) {
      const { found, walked } = twice(t, doors.get(t.id) ?? [{}], { quests: QUESTS, factions: FACTIONS });
      if (!walked) wrong.push(`${t.id}: too large to walk to its end`);
      for (const f of found) {
        const service = SERVICES.find(([id]) => id.test(f.option))?.[0]; if (service) met.add(service);
        if (service && f.gains.every((g) => GOODS.test(g))) continue;
        wrong.push(`${f.tree} ${f.node} ${f.option || '(as it opens)'}: ${f.gains.join(', ')}, again in ${f.how}${f.paid ? ' at its price' : ''} (${f.way})`);
      }
    }
    expect(wrong).toEqual([]);
    expect(SERVICES.filter(([id]) => !met.has(id)).map(([, what]) => what), 'services nobody offers any more').toEqual([]);
  });
});
