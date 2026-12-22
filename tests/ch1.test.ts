import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, QUESTS, WORLD_EVENTS } from '../src/content';
import { REFERENCE_BUILDS } from '../src/content/rules/builds';
import { newGameState } from '../src/engine/core/state';
import { checkCoverage, projectBuild } from '../src/engine/data/coverage';
import { DialogueRunner } from '../src/engine/dialogue/dialogue';
import { QuestEngine, type QuestDef } from '../src/engine/quest/quest';
import { countItem } from '../src/engine/inventory/inventory';
import { runWorldEvents } from '../src/engine/world/frontier';
import { test } from '../src/engine/world/logic';

/* eslint-disable @typescript-eslint/no-explicit-any */

/** Play a conversation by choosing options whose text starts with the given prefixes, in order. */
function talk(id: string, g: ReturnType<typeof newGameState>, q: QuestEngine, picks: string[]): void {
  const r = new DialogueRunner(DIALOGUES[id], g, q);
  for (const p of picks) {
    const v = r.view();
    if (!v) throw new Error(`${id}: ended before "${p}"`);
    const o = v.options.find((x) => x.text.startsWith(p));
    if (!o) throw new Error(`${id}: no option "${p}" in [${v.options.map((x) => x.text).join(' | ')}]`);
    r.choose(o.id);
    q.update();
  }
}

describe('Chapter One opening', () => {
  it('a character with no useful skills can still get out (critical path never gated)', () => {
    const g = newGameState('c9', 0, 0);
    for (const k of Object.keys(g.pc.sheet.baseAttrs) as (keyof typeof g.pc.sheet.baseAttrs)[]) g.pc.sheet.baseAttrs[k] = 1;
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_door');
    talk('d_c9_pell', g, q, ['Who was he', 'Did he carry', '(Look at', 'I need to see']);
    expect(countItem(g.pc.inventory, 'k_photo')).toBe(1);
    talk('d_c9_ines', g, q, ['I\'ll go.', 'I\'ll make do']);
    expect(g.world.quests.q_ch1_door.stage).toBe('door');
    talk('d_c9_bram', g, q, ['(Hand him', 'Open it', '(Step into']);
    expect(g.world.quests.q_ch1_door.stage).toBe('leave');
    g.flags.c9_left = true;
    q.update();
    expect(g.world.quests.q_ch1_door.status).toBe('done');
  });

  it('origins change lines and open routes', () => {
    const g = newGameState('c9', 0, 0);
    g.origin = 'door_watch';
    g.flags.c9_examined = true;
    const r = new DialogueRunner(DIALOGUES.d_c9_ines, g);
    expect(r.view()!.text).toContain('You were on the door');
    expect(r.view()!.options.some((o) => o.text.includes('Larkspur'))).toBe(true);
  });

  it('the pump-run hatch is a quiet way out for a Pump Hand', () => {
    const g = newGameState('c9', 0, 0);
    g.origin = 'pump_hand';
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_door');
    g.flags.c9_examined = true; g.flags.c9_council_done = true;
    q.update();
    expect(g.world.quests.q_ch1_door.stage).toBe('door');
    talk('d_c9_shaft', g, q, ['You\'ve cycled this hatch', '(Leave it open.)']);
    expect(g.flags.c9_shaft_open).toBe(true);
    expect(g.world.quests.q_ch1_door.stage).toBe('leave');
    expect(g.world.decisions.map((d) => d.id)).toContain('c9_shaft');
  });

  it('MOTHER yields leads to a clerk, and the leads conclude', () => {
    const g = newGameState('c9', 0, 0);
    g.origin = 'archive_clerk';
    g.pc.sheet.baseAttrs.wits = 9;
    g.world.knowledge.stranger_mark = true;
    const q = new QuestEngine(QUESTS, g);
    talk('d_c9_mother', g, q, ['I have questions', '(Read the log display.)', 'Another question', 'Did he come from the city?', 'Another question']);
    expect(g.world.leads.l_mother_sealed).toBe(true);
    expect(g.world.leads.l_mother_city).toBe(true);
  });

  it('refusing sends Tamsin alone, with a recorded decision', () => {
    const g = newGameState('c9', 0, 0);
    g.flags.c9_examined = true;
    const q = new QuestEngine(QUESTS, g);
    talk('d_c9_ines', g, q, ['I won\'t go', 'Send her', '…Give me the order', 'I\'ll make do']);
    expect(g.flags.c9_tamsin_sent_alone).toBe(true);
    expect(g.world.decisions.map((d) => d.id)).toContain('c9_tamsin_alone');
    expect(g.world.approval.npc_c9_03).toBeLessThan(0);
  });
});

describe('build coverage', () => {
  it('projects builds into specialists', () => {
    const s = projectBuild(REFERENCE_BUILDS.find((b) => b.id === 'technician')!, 16);
    expect(s.skillBought.science).toBeGreaterThan(40);
    expect(s.skillBought.melee).toBe(0);
  });
  it('flags critical quests that some build cannot pass', () => {
    const gated: QuestDef = { id: 'q_gated', title: 'Gated', act: 'ch1', critical: true, start: 's', stages: { s: { journal: '', end: 'done' } },
      routes: [{ id: 'x', kind: 'tech', label: 'science only', requires: { skill: 'science', gte: 60 } }] };
    const errs = checkCoverage({ q_gated: gated }, REFERENCE_BUILDS, { ch1: 2 });
    expect(errs.length).toBeGreaterThan(5);
    expect(errs.some((e) => e.includes('bruiser'))).toBe(true);
  });
});

describe('Shale: tracing the stranger', () => {
  it('starts when the Cistern quest ends and advances on the sheriff\'s word', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_door');
    g.flags.c9_examined = true; g.flags.c9_council_done = true; g.flags.c9_door_open = true; g.flags.c9_left = true;
    q.update();
    expect(g.world.quests.q_ch1_door.status).toBe('done');
    expect(g.world.quests.q_ch1_shale?.stage).toBe('road');
    g.flags.visited_shale = true;
    talk('d_sh_ada', g, q, ['The salt cut.', 'Did he say his name?', 'Thanks.', 'Understood.']);
    expect(g.world.quests.q_ch1_shale.stage).toBe('overpass');
    g.flags.visited_overpass = true;
    q.update();
    expect(g.world.quests.q_ch1_shale.status).toBe('done');
  });

  it('the rumour can be bought from Pike, and Mags takes a promise instead of coin', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_shale');
    g.flags.visited_shale = true;
    g.pc.inventory.tolls = 20;
    talk('d_sh_pike', g, q, ['An old man came through', '(Pay. 15 Tolls)', 'That\'s all I wanted.']);
    expect(g.pc.inventory.tolls).toBe(5);
    expect(g.world.knowledge.kessler_has_map).toBe(true);
    expect(g.world.quests.q_ch1_shale.stage).toBe('overpass');
    const g2 = newGameState('c9', 0, 0);
    const q2 = new QuestEngine(QUESTS, g2);
    q2.questStart('q_ch1_shale');
    g2.world.knowledge.teo_prisoner = true;
    talk('d_sh_mags', g2, q2, ['What have you got', 'A tall old man, hurt', 'Tell me, and I\'ll ask after Teo', 'Thank you.']);
    expect(g2.world.decisions.map((d) => d.id)).toContain('promised_mags_teo');
    expect(g2.world.knowledge.mags_saw_stranger).toBe(true);
  });
});

describe('The Paper (overpass)', () => {
  it('Kessler sells the map, and the quest ends', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_map');
    g.pc.inventory.tolls = 100;
    talk('d_rd_kessler', g, q, ['Both. I\'m from the salt cut', 'Fair. Tell me about the paper.', 'Name a price.', '(Pay. 80 Tolls)', '(Put it away.)']);
    expect(countItem(g.pc.inventory, 'k_map')).toBe(1);
    expect(g.pc.inventory.tolls).toBe(20);
    expect(g.world.quests.q_ch1_map.status).toBe('done');
  });

  it('fear works with Pike\'s report and enough Speech; terms free Teo', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_map'); q.questStart('q_sh_prisoner');
    g.world.knowledge.pike_reported = true; g.world.knowledge.kessler_has_map = true; g.world.knowledge.teo_prisoner = true; g.world.knowledge.tribute_due = true;
    g.pc.sheet.skillBought.speech = 60;
    talk('d_rd_kessler', g, q, ['Manners.', 'You\'re holding Teo Marsh.', 'A better offer', 'I will.', 'The map he carried', 'The Tollmen know you have it', 'Fair.', '(Put it away.)']);
    expect(g.flags.teo_freed).toBe(true);
    expect(g.flags.have_map).toBe(true);
    expect(g.world.quests.q_sh_prisoner.stage).toBe('home');
    g.flags.sh_mags_met = true;
    talk('d_sh_mags', g, q, ['Teo\'s out.', 'I won\'t.', 'Later.']);
    expect(g.world.quests.q_sh_prisoner.status).toBe('done');
  });

  it('Wren steals it at night and joins', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_map');
    g.world.knowledge.kessler_has_map = true;
    talk('d_rd_wren', g, q, ['What did he say?', 'More.', 'The paper. I want it.', 'Deal.', '(Nod.)']);
    expect(g.flags.wren_deal).toBe(true);
    g.minutes = 23 * 60;
    talk('d_rd_wren', g, q, ['Let\'s go.']);
    expect(g.flags.have_map).toBe(true);
    expect(g.world.party).toContain('npc_rd_03');
  });
});

describe('Tribute Day', () => {
  const atShale = () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    g.minutes = 4 * 1440 + 12 * 60;
    g.locationId = 'shale';
    g.flags.visited_shale = true;
    q.questStart('q_ch1_tribute');
    return { g, q };
  };

  it('waits for the player: the Dogs come at ten on a morning in Shale, once you have heard of it and seen their camp', () => {
    const { g, q } = atShale();
    g.world.knowledge.tribute_due = true;
    // Heard, but the overpass not seen: however many mornings pass in Shale, nobody comes.
    for (const day of [5, 6, 30]) { g.minutes = day * 1440 + 11 * 60; expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual([]); }
    // Seen at noon: not that day, and not while the player is elsewhere.
    g.flags.visited_overpass = true;
    g.minutes = 31 * 1440 + 12 * 60;
    expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual([]);
    g.minutes = 32 * 1440 + 9 * 60;
    expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual([]);
    g.minutes = 40 * 1440 + 15 * 60;
    g.locationId = 'overpass';
    expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual([]);
    g.locationId = 'shale';
    expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual(['tribute_day']);
    expect(g.flags.tribute_day).toBe(true);
    expect(g.world.quests.q_ch1_tribute?.stage).toBe('day');
  });

  it('they stay until the player answers them: no evening settles it, and nor does leaving Shale', () => {
    const { g, q } = atShale();
    Object.assign(g.flags, { visited_overpass: true, tribute_day: true });
    g.world.events.tribute_day = 'happened';
    q.update();
    for (const [day, where] of [[5, 'shale'], [6, 'shale'], [9, 'overpass'], [40, 'cistern9'], [41, 'shale']] as const) {
      g.locationId = where; g.minutes = day * 1440 + 19 * 60;
      expect(runWorldEvents(g, WORLD_EVENTS, q), `${day} ${where}`).toEqual([]);
      q.update();
      expect(g.world.quests.q_ch1_tribute.stage).toBe('day');
    }
    // Vasha is at the wells and not at the overpass meanwhile; the player may step back from her and return.
    const there = (map: string, id: string) => (MAPS as any)[map].npcs.filter((n: any) => n.def === id && test(n.if, g)).length;
    expect([there('shale', 'npc_rd_02'), there('overpass', 'npc_rd_02')]).toEqual([1, 0]);
    talk('d_tribute', g, q, ['(Listen.)', '(Listen.)', '(Answer.)', 'Not yet.', '(Leave her there.)']);
    expect(g.flags.tribute_resolved).toBeUndefined();
    // Kessler's terms can still be had at the camp and carried back to the wells.
    Object.assign(g.flags, { rd_kessler_met: true }); g.world.knowledge.kessler_has_map = true; g.world.knowledge.shale_tribute = true;
    g.pc.sheet.skillBought.speech = 80;
    talk('d_rd_kessler', g, q, ['A few things.', 'The map he carried', 'Vasha is sitting on Shale', 'She\'ll hear it.', '(Put it away.)']);
    talk('d_tribute', g, q, ['Kessler\'s terms were half, in water', '(Watch them go.)']);
    q.update();
    expect(g.world.quests.q_ch1_tribute.stage).toBe('negotiated');
    expect([there('shale', 'npc_rd_02'), there('overpass', 'npc_rd_02')]).toEqual([0, 1]);
  });

  it('it is settled without the player only by the story: Chapter One closed, and the Tollhouse behind them', () => {
    const { g, q } = atShale();
    Object.assign(g.flags, { visited_overpass: true, tribute_day: true });
    g.world.events.tribute_day = 'happened';
    q.update();
    const evening = (day: number) => { g.minutes = day * 1440 + 18 * 60 + 5; return runWorldEvents(g, WORLD_EVENTS, q).filter((e) => e.startsWith('tribute')); };
    g.flags.ch1_done = true;
    expect(evening(6)).toEqual([]);
    g.flags.th_passed = true;
    expect(evening(7), 'never under the player\'s nose').toEqual([]);
    g.locationId = 'signalhill';
    evening(8);
    expect(evening(9)).toEqual(['tribute_settled']);
    q.update();
    expect(g.flags.tribute_outcome).toBe('default');
    expect(g.world.quests.q_ch1_tribute).toMatchObject({ stage: 'settled', status: 'done' });
  });

  it('with Vasha dead before the day nobody comes, and the quest has an end of its own', () => {
    const { g, q } = atShale();
    g.flags.visited_overpass = true;
    g.npcs['overpass/npc_rd_02'] = { dead: true } as any;
    expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual([]);
    g.minutes = 5 * 1440 + 10 * 60;
    expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual(['tribute_uncollected']);
    q.update();
    expect(g.world.quests.q_ch1_tribute).toMatchObject({ stage: 'uncollected', status: 'done' });
    expect(g.flags.jonah_beaten).toBeUndefined();
    expect(g.world.news.map((n) => n.tag)).toContain('tribute_uncollected');
    Object.assign(g.flags, { ch1_done: true, th_passed: true }); g.locationId = 'signalhill';
    for (const day of [9, 10, 11]) { g.minutes = day * 1440 + 19 * 60; expect(runWorldEvents(g, WORLD_EVENTS, q)).toEqual([]); }
  });

  it('a town that paid nothing says so afterwards, each once', () => {
    const { g, q } = atShale();
    Object.assign(g.flags, { tribute_day: true, sh_ada_met: true, sh_mags_met: true, truck_sabotaged: true });
    q.update();
    g.pc.sheet.skillBought.speech = 95;
    talk('d_tribute', g, q, ['(Listen.)', '(Listen.)', '(Answer.)', 'Shale pays nothing', '(Watch them go.)']);
    q.update();
    expect(g.world.quests.q_ch1_tribute.stage).toBe('zero');
    for (const [id, line] of [['d_sh_ada', 'none'], ['d_sh_mags', 'precedent'], ['d_sh_jonah', 'counted them anyway'], ['d_sh_issa', 'this finger']]) {
      const first = new DialogueRunner(DIALOGUES[id], g, q); expect(first.view()!.text, id).toContain(line);
      const then = new DialogueRunner(DIALOGUES[id], g, q); expect(then.view()!.text, id).not.toContain(line);
    }
  });

  it('Kessler\'s terms, accepted by the sheriff, halve the tithe', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_tribute');
    g.flags.rd_terms_carried = true; g.flags.sh_ada_met = true; g.world.knowledge.kessler_no_lives = true;
    g.pc.sheet.skillBought.speech = 30;
    talk('d_sh_ada', g, q, ['Kessler\'s terms', 'Because he keeps a list', 'I\'ll be standing there.']);
    expect(g.flags.ada_terms_accepted).toBe(true);
    g.flags.tribute_day = true; q.update();
    talk('d_tribute', g, q, ['(Listen.)', '(Listen.)', '(Answer.)', 'Kessler\'s terms were half of last time, in water. The sheriff', '(Watch them go.)']);
    expect(g.flags.tribute_outcome).toBe('negotiated');
    expect(g.world.quests.q_ch1_tribute.stage).toBe('negotiated');
  });
});

describe('The First Name (Chapter One end)', () => {
  it('a technician works the cipher from the pack and the chapter ends', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_map');
    g.flags.have_map = true; q.update();
    expect(g.world.quests.q_ch1_name?.stage).toBe('cipher');
    g.pc.sheet.skillBought.science = 60;
    talk('d_map', g, q, ['(Work the cipher', 'Jonah Reese.', '(Fold the map.)']);
    expect(g.world.knowledge.name1_decoded).toBe(true);
    expect(g.world.quests.q_ch1_name.status).toBe('done');
    expect(g.flags.ch1_done).toBe(true);
    // No day limit: the month is a story beat, not a clock.
    expect(g.world.timers.some((t) => t.id === 'jonah_month')).toBe(false);
    expect(g.world.quests.q_a1_jonah?.stage).toBe('month');
  });

  it('the Tollmen sell the key; Hollis reads two names', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_name');
    g.pc.inventory.tolls = 50; g.flags.sh_pike_met = true;
    g.pc.inventory.items.push({ def: 'k_map', qty: 1 });
    talk('d_sh_pike', g, q, ['Do the Tollmen read this hand?', '(Buy the wheel. 40 Tolls)', 'The nearest town.']);
    expect(countItem(g.pc.inventory, 'k_cipher_key')).toBe(1);
    talk('d_map', g, q, ['(Set the Tollmen', 'Jonah Reese.', '(Fold the map.)']);
    expect(g.world.quests.q_ch1_name.status).toBe('done');
    const g2 = newGameState('c9', 0, 0);
    const q2 = new QuestEngine(QUESTS, g2);
    q2.questStart('q_ch1_name');
    g2.pc.inventory.items.push({ def: 'k_map', qty: 1 });
    g2.world.knowledge.hollis_likes_you = true;
    talk('d_sh_hollis', g2, q2, ['(Show him the map.)', '(Fold the map.)']);
    expect(g2.world.knowledge.name3_decoded).toBe(true);
    expect(g2.world.quests.q_ch1_name.status).toBe('done');
  });

  it('a map left with Hollis for a night is read out in the bar, and the people on it have heard', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_name');
    g.pc.inventory.tolls = 0;
    g.pc.inventory.items.push({ def: 'k_map', qty: 1 });
    g.flags.sh_ada_met = true;
    talk('d_sh_hollis', g, q, ['(Show him the map.)', '(Leave the map with him till morning.)', '(Take the map from under him.)']);
    expect(g.world.quests.q_ch1_name.status).toBe('done');
    expect(countItem(g.pc.inventory, 'k_map')).toBe(1);
    // each says it once
    for (const [tree, says] of [['d_sh_ada', 'goat'], ['d_sh_dov', 'forty yards']]) {
      expect(new DialogueRunner(DIALOGUES[tree], g, q).view()!.text).toContain(says);
      expect(new DialogueRunner(DIALOGUES[tree], g, q).view()!.text).not.toContain(says);
    }
    const jonah = new DialogueRunner(DIALOGUES.d_sh_jonah, g, q);
    expect(jonah.view()!.text).toContain('I heard.');
  });

  it('a deputy who fell at the wells does not fall off a tower as well', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_map');
    g.npcs['shale/npc_sh_02'] = { dead: true } as (typeof g.npcs)[string]; g.npcs.npc_sh_02 = { dead: true } as (typeof g.npcs)[string];
    g.flags.have_map = true; q.update();
    g.world.knowledge.name1_decoded = true; q.update();
    expect(g.world.quests.q_a1_jonah).toMatchObject({ stage: 'wells', status: 'done' });
    expect(g.flags.jonah_death).toBe('wells');
    g.flags.sh_ada_met = true; g.world.knowledge.jonah_climbs = true;
    const ada = new DialogueRunner(DIALOGUES.d_sh_ada, g, q);
    ada.choose('ada.jonah.dead');
    expect(ada.view()!.text).toContain('trough');
    expect(new DialogueRunner(DIALOGUES.d_sh_dov, g, q).view()!.text).toContain('chapter six');
    expect(new DialogueRunner(DIALOGUES.d_sh_dov, g, q).view()!.options.map((o) => o.text).join()).not.toMatch(/Jonah|son/);
  });

  it('Kessler dead before a word was said is no errand left over', () => {
    const g = newGameState('c9', 0, 0);
    const q = new QuestEngine(QUESTS, g);
    q.questStart('q_ch1_map');
    g.npcs.npc_rd_01 = { dead: true } as (typeof g.npcs)[string]; q.update();
    expect(test(QUESTS.q_ch1_map.stages.camp.objectives!.find((o) => o.id === 'kessler')!.done, g)).toBe(true);
  });
});
