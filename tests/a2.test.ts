import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS, QUESTS } from '../src/content';
import { newGameState } from '../src/engine/core/state';
import { DialogueRunner } from '../src/engine/dialogue/dialogue';
import { addItem, countItem, equip, makeItem } from '../src/engine/inventory/inventory';
import { QuestEngine } from '../src/engine/quest/quest';
import { test as cond } from '../src/engine/world/logic';
import { regenerate } from './map_gen';

/** Play a conversation by choosing options whose text starts with the given prefixes, in order. */
function talk(id: string, g: ReturnType<typeof newGameState>, q: QuestEngine, picks: string[]): DialogueRunner {
  const r = new DialogueRunner(DIALOGUES[id], g, q);
  for (const p of picks) {
    const v = r.view();
    if (!v) throw new Error(`${id}: ended before "${p}"`);
    const o = v.options.find((x) => x.text.startsWith(p));
    if (!o) throw new Error(`${id}: no option "${p}" in [${v.options.map((x) => x.text).join(' | ')}]`);
    r.choose(o.id);
    q.update();
  }
  return r;
}

function atNinebridge(hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 20 * 1440 + hour * 60;
  g.locationId = 'ninebridge';
  g.flags.visited_ninebridge = true;
  g.flags.ch1_done = true;
  const q = new QuestEngine(QUESTS, g);
  q.questStart('q_a2_ninebridge');
  return { g, q };
}

describe('Act 2 opens from the water clock', () => {
  it('every Act 1 finale outcome starts the road to Ninebridge', () => {
    const dw = QUESTS.q_a1_drywells;
    const enders = Object.values(dw.stages).filter((s) => s.end === 'done');
    expect(enders.length).toBeGreaterThan(2);
    for (const s of enders) expect(s.onEnter?.some((e) => 'quest' in e && e.quest === 'q_a2_ninebridge' && e.start)).toBe(true);
    const { g } = atNinebridge();
    expect(g.world.quests.q_a2_ninebridge.stage).toBe('road');
    expect(g.world.knowledge.loc_ninebridge).toBe(true);
  });
});

describe('Ninebridge: the toll, the floor, the Grand Factor', () => {
  it('pays twelve at the sandbags', () => {
    const { g, q } = atNinebridge();
    g.pc.inventory.tolls = 60;
    talk('d_nb_toll', g, q, ['(Pay. 12 Tolls)', '(Cross.)']);
    expect(g.pc.inventory.tolls).toBe(48);
    expect(g.flags.nb_toll_paid).toBe(true);
  });

  it('a sealed packet opens the floor and the office, and the Grand Factor pays for it unopened', () => {
    const { g, q } = atNinebridge();
    addItem(g.pc.inventory, makeItem('k_packet'));
    talk('d_nb_floor_door', g, q, ['(Show the sealed packet.)', '(In.)']);
    expect(g.flags.nb_floor_ok).toBe(true);
    expect(g.flags.nb_office_ok).toBe(true);
    g.pc.inventory.tolls = 0;
    talk('d_nb_sarr', g, q, ['(Put the packet on the desk.) From Tollhouse 9. Sealed.', 'Water.', 'That\'s all.']);
    expect(countItem(g.pc.inventory, 'k_packet')).toBe(0);
    expect(g.pc.inventory.tolls).toBe(40);
    expect(g.flags.nb_packet_delivered).toBe(true);
    expect(cond({ member: 'tollmen' }, g)).toBe(true);
    expect(g.world.knowledge.packet_water).toBe(true);
  });

  it('an opened packet puts the bearer in the floor\'s debt', () => {
    const { g, q } = atNinebridge();
    addItem(g.pc.inventory, makeItem('k_packet'));
    talk('d_packet_read', g, q, ['(Break the seal.)', '(Fold it.)']);
    expect(g.flags.packet_opened).toBe(true);
    g.flags.nb_office_ok = true;
    talk('d_nb_sarr', g, q, ['(Put the packet on the desk.)', 'What service?', 'That\'s all.']);
    expect(g.flags.nb_packet_debt).toBe(true);
    expect(g.world.quests.q_nb_strike?.stage).toBe('camp');
  });

  it('buys the protection line from the Grand Factor and the beat ends', () => {
    const { g, q } = atNinebridge();
    g.flags.nb_office_ok = true;
    g.pc.inventory.tolls = 250;
    talk('d_nb_sarr', g, q, ['Who paid for the riders who shot a man at Tollhouse 9?', '(Pay. 200 Tolls)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(50);
    expect(countItem(g.pc.inventory, 'k_exchange_line')).toBe(1);
    expect(g.world.knowledge.nb_paid_truth).toBe(true);
    expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
    expect(g.world.quests.q_a2_ninebridge.stage).toBe('paid');
  });

  it('the night ledgers tell the same line (stealth)', () => {
    const { g, q } = atNinebridge(2);
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_nb_ledgers', g, q, ['(Ease the lower one out', '(Put it back.)']);
    expect(countItem(g.pc.inventory, 'k_exchange_line')).toBe(1);
    expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
  });

  it('whoever drew on the bridge, with no hand for a lock or a keyboard, reads the ledgers nobody minds', () => {
    for (const hour of [2, 11]) {
      const { g, q } = atNinebridge(hour);
      g.pc.inventory.tolls = 0;
      g.flags.nb_fight = true;
      talk('d_nb_ledgers', g, q, ['(Turn over the lower one.)', '(Put it back.)']);
      expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
    }
  });
});

describe('Ninebridge: Odile', () => {
  it('joins from the Span and reads two names by firelight', () => {
    const { g, q } = atNinebridge();
    addItem(g.pc.inventory, makeItem('k_map'));
    talk('d_nb_odile', g, q, ['Who are you?', 'What trade?', 'It\'s still there.', 'Come with me.', '(Go.)']);
    expect(g.world.party).toContain('npc_nb_03');
    expect(g.flags.odile_joined).toBe(true);
    expect(countItem(g.pc.inventory, 'k_odile_note')).toBe(1);
    g.flags.at_camp = true;
    talk('d_nb_odile', g, q, ['(Read two blocks with her.)', '(Fold it.)']);
    expect(g.world.knowledge.name2_decoded).toBe(true);
    expect(g.world.knowledge.name3_decoded).toBe(true);
    g.flags.at_camp = false;
    talk('d_nb_odile', g, q, ['Who paid for the riders at Tollhouse 9?', 'I\'ll take your word.']);
    expect(g.world.knowledge.nb_paid_truth).toBe(true);
    expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
  });
});

describe('Ninebridge: the block and the ramp', () => {
  it('buys lot four at the block and puts the paper in her hands', () => {
    const { g, q } = atNinebridge();
    g.pc.inventory.tolls = 120;
    talk('d_nb_fen', g, q, ['Lot four.', 'That\'s all.']);
    expect(g.world.quests.q_nb_auction?.stage).toBe('block');
    talk('d_nb_fen', g, q, ['(Bid.) Sixty.', 'Ninety.', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(30);
    expect(countItem(g.pc.inventory, 'k_sable_contract')).toBe(1);
    talk('d_nb_sable', g, q, ['(Give her the contract.)', '(Let her go.)']);
    expect(g.flags.nb_sable_outcome).toBe('freed');
    expect(g.world.quests.q_nb_auction.status).toBe('done');
    expect(g.world.quests.q_nb_auction.stage).toBe('freed');
  });

  it('the guild\'s own forecast, in the porters\' hands, wins the strike', () => {
    const { g, q } = atNinebridge();
    addItem(g.pc.inventory, makeItem('k_strike_sheet'));
    talk('d_nb_voss', g, q, ['(Give him the guild\'s sheet.)', '(Watch them sit.)', 'That\'s all.']);
    expect(g.flags.nb_strike_outcome).toBe('won');
    expect(g.world.quests.q_nb_strike.status).toBe('done');
    expect(g.flags.nb_toll_rate).toBe('fair');
    expect(countItem(g.pc.inventory, 'k_strike_sheet')).toBe(0);
  });

  it('breaking the strike for the guild pays eighty at the post', () => {
    const { g, q } = atNinebridge();
    g.pc.sheet.skillBought.speech = 90;
    talk('d_nb_voss', g, q, ['You\'ll lose.', '(Go and collect from the warden.)']);
    expect(g.flags.nb_strike_outcome).toBe('broken');
    g.pc.inventory.tolls = 0;
    talk('d_nb_toll_warden', g, q, ['That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(80);
    expect(g.flags.nb_toll_rate).toBe('high');
  });
});

function atOpenfield(hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 24 * 1440 + hour * 60;
  g.locationId = 'openfield';
  g.flags.visited_openfield = true;
  g.flags.ch1_done = true;
  const q = new QuestEngine(QUESTS, g);
  q.questStart('q_a2_openfield');
  return { g, q };
}

/** Nobody: every attribute at one, no skill, no Tolls. */
function nobody(g: ReturnType<typeof newGameState>): void {
  for (const k of Object.keys(g.pc.sheet.baseAttrs) as (keyof typeof g.pc.sheet.baseAttrs)[]) g.pc.sheet.baseAttrs[k] = 1;
  for (const k of Object.keys(g.pc.sheet.skillBought) as (keyof typeof g.pc.sheet.skillBought)[]) g.pc.sheet.skillBought[k] = 0;
  g.pc.inventory.tolls = 0;
}

describe('a way on for whoever passes no check and has no Tolls', () => {
  it('Ninebridge: the floor takes something else than coin, and the town it was about finds out', () => {
    const { g, q } = atNinebridge();
    nobody(g);
    talk('d_nb_floor_door', g, q, ['I haven\'t got fifteen.', '(Go with him.)', 'Shale.', 'The protection account.', '(Pocket it.)']);
    expect(countItem(g.pc.inventory, 'k_exchange_line')).toBe(1);
    expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
    expect(g.flags.nb_shale_sold).toBe(true);
    g.locationId = 'shale'; g.flags.sh_ada_met = true;
    const ada = talk('d_sh_ada', g, q, ['It was me.']);
    expect(ada.view()!.text).toContain('Did you get it?');
    expect(g.flags.ada_count_owned).toBe(true);
    ada.choose(ada.view()!.options[0].id);
    expect(new DialogueRunner(DIALOGUES.d_sh_ada, g, q).view()!.options.some((o) => o.text.startsWith('It was me.'))).toBe(false);
  });

  it('Ninebridge: a sheet torn across is no trade, and the way stays open, at the desk as at the door', () => {
    const { g, q } = atNinebridge();
    nobody(g);
    talk('d_nb_floor_door', g, q, ['I haven\'t got fifteen.', '(Go with him.)', 'Shale.', '(Take the sheet out', '(Get up.)']);
    expect(g.flags.nb_shale_sold).toBeFalsy();
    expect(g.world.quests.q_a2_ninebridge.status).toBe('active');
    g.flags.nb_rook_met = true; g.flags.nb_rook_reported = true;
    talk('d_nb_clerk', g, q, ['What does the floor take', 'Shale.', 'The protection account.', '(Pocket it.)']);
    expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
  });

  it('Openfield: whoever drinks what the sick drank is told by the man himself, by either road', () => {
    for (const [pick, on] of [['I can\'t keep water down', 'of_black_shared'], ['It\'s hers.', 'of_black_refused']]) {
      const { g, q } = atOpenfield();
      nobody(g);
      talk('d_of_mason', g, q, ['What\'s killing them?', 'I\'ll look at the well.']);
      const from = g.minutes;
      talk('d_of_well', g, q, ['(Drink from the north trough.', 'So now you can watch', pick, '(Lie there.)', 'Look at them.', '(Get up, when you can.)']);
      expect(g.flags[on]).toBe(true);
      expect(g.minutes - from).toBeGreaterThan(2 * 1440);
      expect(g.world.quests.q_a2_openfield.stage).toBe('found');
      talk('d_of_mason', g, q, ['Your son is dosing']);
      expect(g.flags.of_blight_outcome).toBe('exposed');
      expect(g.world.quests.q_a2_openfield.status).toBe('done');
    }
  });

  it('Openfield: a man who has thrown down his knife can still be told what happens to him', () => {
    const { g, q } = atOpenfield();
    nobody(g);
    talk('d_of_mason', g, q, ['What\'s killing them?', 'I\'ll look at the well.']);
    g.world.knowledge.of_poisoner_known = true; q.update();
    talk('d_of_tobias', g, q, ['(Draw.)']);
    g.npcs['openfield/npc_of_04'] = { ...(g.npcs['openfield/npc_of_04'] ?? {}), yielded: true } as (typeof g.npcs)[string];
    q.update();
    expect(g.world.quests.q_a2_openfield.stage).toBe('found');
    talk('d_of_tobias', g, q, ['(Pick up the shiv.)', '(Go.)']);
    expect(g.world.quests.q_a2_openfield.stage).toBe('mercy');
  });
});

describe('Openfield: every third row', () => {
  it('the Exchange beat ending starts the road to Openfield', () => {
    const { g, q } = atNinebridge();
    g.world.knowledge.nb_paid_truth = true;
    q.update();
    expect(g.world.quests.q_a2_ninebridge.status).toBe('done');
    expect(g.world.quests.q_a2_openfield?.stage).toBe('rows');
    expect(g.world.knowledge.loc_openfield).toBe(true);
  });

  it('the healer and the well both point at a dosed trough; the son confesses and the Elder is told', () => {
    const { g, q } = atOpenfield();
    talk('d_of_mason', g, q, ['What\'s killing them?', 'I\'ll look at the well.']);
    expect(g.flags.of_blight_told).toBe(true);
    g.pc.sheet.skillBought.medicine = 90;
    talk('d_of_imre', g, q, ['What is it, then?', '(Look at the child\'s hands and gums.)', 'That\'s all.']);
    expect(g.world.knowledge.of_well_dosed).toBe(true);
    g.pc.sheet.skillBought.speech = 90;
    talk('d_of_tobias', g, q, ['It\'s not blight. The north trough is dosed.', 'What now?', 'Your father hears it. From you, or from me.', '(Leave them to it.)']);
    expect(g.world.knowledge.of_poisoner_known).toBe(true);
    expect(countItem(g.pc.inventory, 'k_tobias_sheet')).toBe(1);
    expect(g.flags.of_blight_outcome).toBe('exposed');
    expect(g.world.quests.q_a2_openfield.status).toBe('done');
    expect(g.world.quests.q_a2_openfield.stage).toBe('exposed');
    expect(g.flags.of_well_clean).toBe(true);
  });

  it('the night stake-out at the well catches him; mercy keeps the secret', () => {
    const { g, q } = atOpenfield(2);
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_of_well', g, q, ['(Wait in the dark by the north trough.)', 'Why.', 'Stop. Give me the pouch and the paper.', '(Go.)']);
    expect(g.flags.of_blight_outcome).toBe('mercy');
    expect(g.world.quests.q_a2_openfield.stage).toBe('mercy');
    expect(countItem(g.pc.inventory, 'k_tobias_sheet')).toBe(1);
  });

  it('the tracks at the well read straight to the hut', () => {
    const { g, q } = atOpenfield();
    g.pc.sheet.skillBought.survival = 90;
    talk('d_of_well', g, q, ['(Read the ground round the north trough.)', '(The son.)']);
    expect(g.world.knowledge.of_poisoner_known).toBe(true);
    expect(g.world.quests.q_a2_openfield.stage).toBe('found');
  });

  it('the word opens the hatch and the cellar names the stranger', () => {
    const { g, q } = atOpenfield();
    g.world.knowledge.word_larkspur = true;
    addItem(g.pc.inventory, makeItem('k_photo'));
    talk('d_of_cellar', g, q, ['(Say it to the iron.) "Larkspur."', '(Go down.)', 'There\'s a photograph of me. Older. In a city.', 'Not a kind one, you said.', '(Go up.)']);
    expect(g.flags.unwritten_met).toBe(true);
    expect(g.world.knowledge.stranger_name).toBe(true);
    expect(cond({ lead: 'l_stranger_unwritten' }, g)).toBe(true);
    expect(g.world.knowledge.unwritten_kill).toBe(true);
  });

  it('the Sky Rite makes a sibling of the Open Sky, and the brother at the grave joins', () => {
    const { g, q } = atOpenfield();
    talk('d_of_petra', g, q, ['The Choir\'s door is a burial, your father says.', 'The man who died at my door.', '(Keep the stone.)']);
    expect(g.flags.sky_rite).toBe(true);
    expect(cond({ member: 'choir', rank: 'sibling' }, g)).toBe(true);
    expect(countItem(g.pc.inventory, 'k_sky_token')).toBe(1);
    expect(g.world.quests.q_of_rite.status).toBe('done');
    g.flags.a2_openfield_done = true;
    talk('d_of_ash', g, q, ['Whose grave?', 'That\'s all.']);
    talk('d_of_ash', g, q, ['Come with me.', '(Go.)']);
    expect(g.world.party).toContain('npc_of_03');
    expect(g.flags.ash_joined).toBe(true);
  });

  it('a crate a night: the guild\'s hand admits it and can be sent packing', () => {
    const { g, q } = atOpenfield();
    talk('d_of_doria', g, q, ['Who has keys?', 'That\'s all.']);
    expect(g.world.quests.q_of_seed?.stage).toBe('count');
    g.pc.sheet.skillBought.barter = 90;
    g.pc.sheet.skillBought.speech = 90;
    talk('d_of_corso', g, q, ['You\'re buying seed by night. A crate a time.', 'Pack the tent. Tonight.', 'That\'s all.']);
    expect(g.world.knowledge.of_seed_hollin).toBe(true);
    expect(g.flags.of_seed_outcome).toBe('corso_gone');
    expect(g.world.quests.q_of_seed.status).toBe('done');
  });

  it('dead seed, sold to the guild at a living price', () => {
    const { g, q } = atOpenfield();
    g.world.knowledge.of_seed_hollin = true;
    g.pc.sheet.skillBought.science = 90;
    talk('d_of_doria', g, q, ['Let them keep stealing. Give them dead seed.', '(Boil and dry a crate of last year\'s seed with her.)', 'I\'ll sell it to him myself.']);
    expect(countItem(g.pc.inventory, 'k_chaff')).toBe(1);
    g.pc.inventory.tolls = 0;
    talk('d_of_corso', g, q, ['I\'ve a crate for you. Choir seed, the good rows.', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(60);
    expect(g.world.quests.q_of_seed.stage).toBe('chaff');
  });
});

function atSump(hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 28 * 1440 + hour * 60;
  g.locationId = 'sump';
  g.flags.visited_sump = true;
  g.flags.ch1_done = true;
  const q = new QuestEngine(QUESTS, g);
  q.questStart('q_a2_cistern4');
  return { g, q };
}

describe('The Sump and Cistern 4: the fourth door', () => {
  it('every Openfield ending starts the road to the Sump', () => {
    const of = QUESTS.q_a2_openfield;
    const enders = Object.values(of.stages).filter((s) => s.end === 'done');
    expect(enders.length).toBe(4);
    for (const s of enders) expect(s.onEnter?.some((e) => 'quest' in e && e.quest === 'q_a2_cistern4' && e.start)).toBe(true);
  });

  it('the Marrs\' name is a leave from Grel, and the mouth opens to it', () => {
    const { g, q } = atSump();
    g.world.knowledge.dw_origin_known = true;
    talk('d_sp_grel', g, q, ['The Marrs.', 'That\'s all.']);
    expect(g.flags.sp_grel_leave).toBe(true);
    talk('d_sp_mouth', g, q, ['Grel says I go down.', '(Down.)']);
    expect(g.flags.sp_tunnel_open).toBe(true);
  });

  it('after dark the mouth can be slipped past', () => {
    const { g, q } = atSump(1);
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_sp_mouth', g, q, ['(Past them, along the wall', '(Down.)']);
    expect(g.flags.sp_tunnel_open).toBe(true);
    expect(g.flags.sp_sneaked).toBe(true);
  });

  it('the one-purse ledger unites the rims and throws the runner out', () => {
    const { g, q } = atSump();
    g.pc.sheet.skillBought.barter = 90;
    talk('d_sp_dace', g, q, ['Both rims. You were going to say both.', 'That\'s all.']);
    expect(g.world.quests.q_sp_feud?.stage).toBe('rims');
    expect(cond({ lead: 'l_sump_one_purse' }, g)).toBe(true);
    g.pc.sheet.skillBought.speech = 90;
    talk('d_sp_grel', g, q, ['The Tanners are paid from the same purse', '(Let them.)']);
    expect(g.flags.sp_feud_outcome).toBe('united');
    expect(g.world.quests.q_sp_feud.status).toBe('done');
    expect(g.flags.sp_runner_gone).toBe(true);
    talk('d_sp_mouth', g, q, ['(Down.)']);
    expect(g.flags.sp_tunnel_open).toBe(true);
  });

  it('the crank wakes the caretaker and the caretaker is proof enough', () => {
    const { g, q } = atSump();
    g.locationId = 'cistern4';
    g.pc.sheet.skillBought.science = 90;
    talk('d_c4_crank', g, q, ['(Clear the lead, seat the brushes, turn it.)', '(Go to the terminal.)']);
    expect(g.flags.c4_powered).toBe(true);
    talk('d_c4_four', g, q, ['What were you told?', 'Where are your people?', 'Cistern 9.', 'Be well, FOUR.']);
    expect(g.world.knowledge.c4_four_spoke).toBe(true);
    expect(g.world.knowledge.c4_mother_judged).toBe(true);
    expect(g.world.quests.q_a2_cistern4.status).toBe('done');
    expect(g.world.quests.q_a2_cistern4.stage).toBe('proof');
    expect(cond({ lead: 'l_c4_same_order' }, g)).toBe(true);
  });

  it('the diary is carried for the city, and reading it is proof too', () => {
    const { g, q } = atSump();
    g.locationId = 'cistern4';
    talk('d_c4_diary', g, q, ['(Take it.)', '(Go.)']);
    expect(countItem(g.pc.inventory, 'k_c4_diary')).toBe(1);
    expect(g.world.quests.q_c4_diary?.stage).toBe('carry');
    talk('d_c4_diary_read', g, q, ['(Close it.)']);
    expect(g.world.knowledge.c4_diary_read).toBe(true);
    expect(g.world.quests.q_a2_cistern4.status).toBe('done');
  });

  it('the order itself, read, is the knowledge route', () => {
    const { g, q } = atSump();
    addItem(g.pc.inventory, makeItem('k_c4_order'));
    q.update();
    expect(g.world.quests.q_a2_cistern4.status).toBe('done');
    talk('d_c4_order_read', g, q, ['(Fold it.)']);
    expect(g.world.knowledge.c4_order_read).toBe(true);
  });
});

function atPrecinct(hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 32 * 1440 + hour * 60;
  g.locationId = 'md_precinct';
  g.flags.visited_md_precinct = true;
  g.flags.ch1_done = true;
  const q = new QuestEngine(QUESTS, g);
  q.questStart('q_a2_precinct');
  return { g, q };
}

describe('Meridian: the face at the gate', () => {
  it('the fourth door\'s proof starts the road to the city', () => {
    const { g, q } = atSump();
    g.world.knowledge.c4_four_spoke = true;
    q.update();
    expect(g.world.quests.q_a2_cistern4.status).toBe('done');
    expect(g.world.quests.q_a2_precinct?.stage).toBe('wall');
    expect(g.world.knowledge.loc_meridian).toBe(true);
  });

  it('the lens knows the face; the file can admit on sight', () => {
    const { g, q } = atPrecinct();
    talk('d_md_gate', g, q, ['(Face the lens.)', 'What status?', 'Then admit me on sight.', '(Through.)']);
    expect(g.world.knowledge.md_magistrate_designate).toBe(true);
    expect(g.flags.md_status).toBe('flagged');
    expect(countItem(g.pc.inventory, 'k_md_papers')).toBe(1);
    expect(cond({ member: 'wardens', rank: 'citizen' }, g)).toBe(true);
    expect(g.world.quests.q_a2_precinct.status).toBe('done');
  });

  it('the hearing takes the dead doctor\'s letter as evidence and passes', () => {
    const { g, q } = atPrecinct();
    talk('d_md_gate', g, q, ['(Face the lens.)', 'What status?', 'I\'ll stand the hearing like anyone.', '(Through.)']);
    expect(g.flags.md_hearing_pending).toBe(true);
    expect(g.flags.md_inside).toBe(true);
    addItem(g.pc.inventory, makeItem('k_c4_diary'));
    g.pc.sheet.skillBought.speech = 40;
    talk('d_md_nine', g, q, ['Cistern 9, in the Sallow.', 'I came to see the city that writes people down.', '(Take the card.)']);
    expect(g.flags.md_status).toBe('citizen');
    expect(g.flags.md_hearing_passed).toBe(true);
    expect(g.world.quests.q_a2_precinct.stage).toBe('inside');
  });

  it('a failed hearing is a provisional pass, and the exam makes a citizen', () => {
    const { g, q } = atPrecinct();
    g.flags.md_hearing_pending = true; g.flags.md_inside = true;
    g.pc.sheet.skillBought.speech = 0;
    talk('d_md_nine', g, q, ['Cistern 9, in the Sallow.', 'I came to see the city that writes people down.', '(Take the pass.)']);
    expect(g.flags.md_status).toBe('provisional');
    expect(countItem(g.pc.inventory, 'k_md_pass')).toBe(1);
    talk('d_md_nine', g, q, ['The exam.', 'Begin.', 'The drains.', 'The Resumption', 'Shall not be voided.', 'Nine.', 'The Precinct, as per schedule.', '(Take the card.)']);
    expect(g.flags.md_exam_passed).toBe(true);
    expect(g.world.quests.q_md_exam.status).toBe('done');
    expect(cond({ member: 'wardens', rank: 'citizen' }, g)).toBe(true);
  });

  it('the drain under the Wall is a way in with no card', () => {
    const { g, q } = atPrecinct(1);
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_md_drain', g, q, ['(Wait for the warden to pass, and go under.)', '(Through.)']);
    expect(g.flags.md_status).toBe('smuggled');
    expect(g.world.quests.q_a2_precinct.status).toBe('done');
  });

  it('the cells: bail buys a pass; the file admits on sight', () => {
    const { g, q } = atPrecinct();
    g.flags.md_detained = true; g.flags.md_inside = true;
    q.update();
    expect(g.world.quests.q_a2_precinct.stage).toBe('cells');
    g.pc.inventory.tolls = 120;
    talk('d_md_cell', g, q, ['(Bail. 100 Tolls)', '(Out.)']);
    expect(g.pc.inventory.tolls).toBe(20);
    expect(g.flags.md_status).toBe('provisional');
    expect(g.world.quests.q_a2_precinct.stage).toBe('inside');
  });

  it('the diary is noted somewhere that is read, and the assessor comes along', () => {
    const { g, q } = atPrecinct();
    g.flags.md_status = 'citizen'; g.flags.md_inside = true;
    addItem(g.pc.inventory, makeItem('k_c4_diary'));
    q.questStart('q_c4_diary');
    talk('d_md_nine', g, q, ['(Put the Cistern 4 diary on the desk.)', 'What is the other one?', 'Come and see where they come from.', '(Go.)']);
    expect(g.flags.c4_diary_delivered).toBe(true);
    expect(g.world.quests.q_c4_diary.status).toBe('done');
    expect(g.world.party).toContain('npc_md_nine');
    expect(g.flags.nine_joined).toBe(true);
  });

  it('fined in advance: paid, or contested for the court', () => {
    const { g, q } = atPrecinct();
    g.flags.md_status = 'citizen'; g.flags.md_inside = true;
    g.pc.inventory.tolls = 50;
    talk('d_md_desk', g, q, ['(Pay. 45 Tolls)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(5);
    expect(g.world.quests.q_md_fines.status).toBe('done');
    expect(g.world.quests.q_md_fines.stage).toBe('paid');
  });
});

function atMarket(hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 33 * 1440 + hour * 60;
  g.locationId = 'md_market';
  g.flags.visited_md_market = true;
  g.flags.ch1_done = true;
  g.flags.md_inside = true; g.flags.md_market_open = true; g.flags.md_status = 'citizen';
  const q = new QuestEngine(QUESTS, g);
  return { g, q };
}

describe('Old Market: the hatch, the kiosk, the square', () => {
  it('the Loop sells a seat to the Precinct', () => {
    const { g, q } = atMarket();
    g.pc.inventory.tolls = 10;
    talk('d_mk_loop', g, q, ['The Precinct. (2 Tolls)']);
    expect(g.pc.inventory.tolls).toBe(8);
  });

  it('a sealed case off the board goes to the floor clerk, and the hatch pays sixty', () => {
    const { g, q } = atMarket();
    talk('d_mk_gigs', g, q, ['A SEALED CASE', '(That\'s enough.)']);
    expect(g.world.quests.q_gig_case?.stage).toBe('taken');
    expect(countItem(g.pc.inventory, 'k_gig_case')).toBe(1);
    g.locationId = 'ninebridge';
    talk('d_nb_clerk', g, q, ['(Put the sealed case on the desk.)', 'That\'s all.']);
    expect(g.flags.gig_case_delivered).toBe(true);
    expect(countItem(g.pc.inventory, 'k_gig_case')).toBe(0);
    g.locationId = 'md_market';
    g.pc.inventory.tolls = 0;
    talk('d_mk_broker', g, q, ['A job\'s done.', 'The case went to the Exchange clerk.', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(60);
    expect(g.world.quests.q_gig_case.status).toBe('done');
  });

  it('knit kits to the sick hall; the letter to the captain, who refuses it', () => {
    const { g, q } = atMarket();
    talk('d_mk_gigs', g, q, ['KNIT KITS', '(Another.)', 'A LETTER', '(That\'s enough.)']);
    expect(countItem(g.pc.inventory, 'c_knitkit')).toBe(2);
    expect(countItem(g.pc.inventory, 'k_gig_letter')).toBe(1);
    g.locationId = 'openfield';
    talk('d_of_imre', g, q, ['(Hand over two knit kits.)', 'That\'s all.']);
    expect(g.flags.gig_meds_delivered).toBe(true);
    expect(countItem(g.pc.inventory, 'c_knitkit')).toBe(0);
    talk('d_gig_letter_read', g, q, ['(Break the wax.)', '(Fold it.)']);
    expect(g.world.knowledge.gig_letter_bribe).toBe(true);
    g.locationId = 'md_precinct';
    talk('d_md_lowe', g, q, ['(Hand him the sealed letter.)', 'A month for a family is not much to ask.', 'That\'s all.']);
    expect(g.flags.gig_letter_done).toBe(true);
    expect(countItem(g.pc.inventory, 'k_gig_letter')).toBe(0);
    g.locationId = 'md_market';
    g.pc.inventory.tolls = 0;
    talk('d_mk_broker', g, q, ['A job\'s done.', 'The knit kits went to Openfield\'s healer.', 'That\'s all.']);
    talk('d_mk_broker', g, q, ['A job\'s done.', 'The captain has the letter.', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(70);
    expect(g.world.quests.q_gig_meds.status).toBe('done');
    expect(g.world.quests.q_gig_letter.status).toBe('done');
  });

  it('lot seven comes off the block for fifty with a word, and the hatch pays a hundred and twenty', () => {
    const { g, q } = atMarket();
    talk('d_mk_gigs', g, q, ['LOT SEVEN', '(That\'s enough.)']);
    g.locationId = 'ninebridge';
    g.pc.inventory.tolls = 100;
    g.pc.sheet.skillBought.barter = 90;
    talk('d_nb_fen', g, q, ['Lot seven. The mechanic.', 'Nobody\'s bidding. Fifty', '(Take the paper.)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(50);
    expect(countItem(g.pc.inventory, 'k_gig_lot7')).toBe(1);
    g.locationId = 'md_market';
    talk('d_mk_broker', g, q, ['A job\'s done.', '(Put lot seven\'s paper on the counter.)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(170);
    expect(countItem(g.pc.inventory, 'k_gig_lot7')).toBe(0);
    expect(g.world.quests.q_gig_lot7.status).toBe('done');
  });

  it('the Tanners\' box: Hesk opens the locker for the other half, and the hatch pays once', () => {
    const { g, q } = atMarket();
    talk('d_mk_gigs', g, q, ['A BOX', '(That\'s enough.)']);
    g.locationId = 'sump';
    g.pc.inventory.tolls = 60;
    talk('d_sp_hesk', g, q, ['The boxed piece in your locker.', '(Pay the other half.) 60 Tolls.', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(0);
    expect(g.flags['unlocked:sump/sp_tanner_locker']).toBe(true);
    addItem(g.pc.inventory, makeItem('ci_ch_eye_heat', 1));
    g.locationId = 'md_market';
    talk('d_mk_broker', g, q, ['A job\'s done.', '(Put the Tanners\' box on the counter.)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(80);
    expect(countItem(g.pc.inventory, 'ci_ch_eye_heat')).toBe(0);
    expect(g.world.quests.q_gig_box.status).toBe('done');
    addItem(g.pc.inventory, makeItem('ci_ch_eye_heat', 1));
    const r = talk('d_mk_broker', g, q, []);
    expect(r.view()?.options.some((o) => o.text.startsWith('A job'))).toBe(false);
  });

  it('the kiosk knows the name; the boy names the wire; the wire is cut', () => {
    const { g, q } = atMarket();
    g.pc.inventory.tolls = 10;
    talk('d_mk_kiosk', g, q, ['How do you know my name?', '(Step back.)']);
    expect(g.world.quests.q_md_kiosk?.stage).toBe('name');
    expect(g.world.knowledge.kiosk_lamp_feeds).toBe(true);
    g.pc.sheet.skillBought.speech = 90;
    talk('d_mk_lark', g, q, ['Who put the wire up the post?', 'That\'s all.']);
    expect(cond({ lead: 'l_kiosk_wire' }, g)).toBe(true);
    talk('d_mk_kiosk', g, q, ['(Cut the wire where it leaves the post.)', '(Leave it.)']);
    expect(g.flags.mk_kiosk_outcome).toBe('cut');
    expect(g.world.quests.q_md_kiosk.status).toBe('done');
    expect(g.world.quests.q_md_kiosk.stage).toBe('cut');
  });

  it('or the tap is sold to the hatch for sixty', () => {
    const { g, q } = atMarket();
    talk('d_mk_kiosk', g, q, ['How do you know my name?', '(Step back.)']);
    g.world.leads.l_kiosk_wire = true;
    g.pc.inventory.tolls = 0;
    g.pc.sheet.skillBought.barter = 90;
    talk('d_mk_broker', g, q, ['The kiosk on the east street', '(Take it.)']);
    expect(g.pc.inventory.tolls).toBe(60);
    expect(g.flags.mk_kiosk_outcome).toBe('sold');
    expect(g.world.quests.q_md_kiosk.stage).toBe('sold');
    expect(g.flags.broker_has_tap).toBe(true);
  });

  it('Haunted Kiosk, reported: the captain writes it down, and who kept it is asked', () => {
    for (const [answer, named] of [['A boy called Lark.', true], ['I saw a kiosk and a wire.', undefined]] as const) {
      const { g, q } = atMarket();
      talk('d_mk_kiosk', g, q, ['How do you know my name?', '(Step back.)']);
      g.locationId = 'md_precinct';
      expect(talk('d_md_lowe', g, q, []).view()!.options.some((o) => o.text.startsWith('A kiosk in Old Market'))).toBe(false);
      g.world.leads.l_kiosk_wire = true; q.update();
      expect(talk('d_md_lowe', g, q, ['A kiosk in Old Market', 'Let me think']).node).toBe('kiosk_wait');
      expect(g.flags.mk_kiosk_outcome).toBeUndefined();
      talk('d_md_lowe', g, q, ['A kiosk in Old Market', answer, 'That\'s all.']);
      expect([g.flags.mk_kiosk_outcome, g.flags.mk_lark_named, g.world.quests.q_md_kiosk.stage]).toEqual(['reported', named, 'reported']);
      g.locationId = 'md_market';
      expect(talk('d_mk_kiosk', g, q, []).node).toBe('gone');
      expect(talk('d_mk_lark', g, q, []).view()!.text.includes('Somebody told him')).toBe(!!named);
    }
  });

  it('the square: talked down into a petition', () => {
    const { g, q } = atMarket();
    q.questStart('q_md_riot');
    g.pc.sheet.skillBought.speech = 90;
    talk('d_mk_vell', g, q, ['Forty names on a sheet', 'That\'s all.']);
    expect(g.flags.mk_riot_outcome).toBe('talked');
    expect(g.world.quests.q_md_riot.status).toBe('done');
    expect(g.flags.mk_riot_over).toBe(true);
  });

  it('the square: the captain comes down and turns the dial himself', () => {
    const { g, q } = atMarket();
    q.questStart('q_md_riot');
    g.world.knowledge.lowe_seen = true;
    talk('d_mk_vell', g, q, ['Hold the queue.', 'That\'s all.']);
    expect(g.flags.mk_riot_lowe_pending).toBe(true);
    g.locationId = 'md_precinct';
    talk('d_md_lowe', g, q, ['The standpipe square.', '(Walk back with him.)']);
    expect(g.flags.mk_riot_outcome).toBe('lowe');
    expect(g.world.quests.q_md_riot.stage).toBe('lowe');
    expect(g.flags.mk_dial_fixed).toBe(true);
    talk('d_mk_vell', g, q, ['That\'s all.']);
  });

  it('Sato sells a dead citizen\'s card', () => {
    const { g, q } = atMarket();
    g.pc.inventory.tolls = 150;
    talk('d_mk_sato', g, q, ['I need papers.', '(Pay. 120 Tolls)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(30);
    expect(countItem(g.pc.inventory, 'k_md_papers_forged')).toBe(1);
    expect(g.flags.md_forged_papers).toBe(true);
  });
});

function atSink(hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 34 * 1440 + hour * 60;
  g.locationId = 'md_sink';
  g.flags.visited_md_sink = true;
  g.flags.ch1_done = true;
  g.flags.md_inside = true; g.flags.md_sink_open = true; g.flags.md_status = 'citizen';
  const q = new QuestEngine(QUESTS, g);
  return { g, q };
}

describe('The Sink: high water, the clinic, the Pale', () => {
  it('the board and the keeper both teach the spring schedule', () => {
    const { g, q } = atSink();
    q.questStart('q_sk_highwater');
    talk('d_sk_pump_board', g, q, ['(Copy the schedule, clause and all.)', '(Leave it.)']);
    expect(g.world.knowledge.sk_schedule_known).toBe(true);
    expect(countItem(g.pc.inventory, 'k_sk_schedule')).toBe(1);
    expect(cond({ lead: 'l_pumps_schedule' }, g)).toBe(true);
    talk('d_sk_dagny', g, q, ['The schedule. Spring.', 'That\'s all.']);
    expect(g.world.quests.q_sk_highwater.stage).toBe('rising');
  });

  it('the keeper\'s son on the wall buys her leave, and the dial is retimed', () => {
    const { g, q } = atSink();
    q.questStart('q_sk_highwater');
    talk('d_sk_tally', g, q, ['(Read the newest.)', '(Leave it.)']);
    expect(g.world.knowledge.sk_dagny_son).toBe(true);
    talk('d_sk_dagny', g, q, ['The schedule. Spring.', 'That\'s all.']);
    talk('d_sk_dagny', g, q, ['Roos, H. Spring before last.', 'Then let me at the dial.', 'That\'s all.']);
    expect(countItem(g.pc.inventory, 'k_sk_leave')).toBe(1);
    expect(g.flags.sk_pump_leave).toBe(true);
    g.pc.sheet.skillBought.mechanics = 90;
    talk('d_sk_dial', g, q, ['(Break the seal and retime pumps 2 and 3 to the Sink.)', '(Leave it running.)']);
    expect(g.flags.sk_pumps).toBe('retimed');
    expect(g.world.quests.q_sk_highwater.status).toBe('done');
    expect(g.world.quests.q_sk_highwater.stage).toBe('retimed');
    expect(g.flags.sk_saved).toBe(true);
  });

  it('without leave the wardens watch the dial room; the count is a window', () => {
    const { g, q } = atSink();
    q.questStart('q_sk_highwater');
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_sk_dial', g, q, ['(Wait for the count, when the door is empty, and come back.)', '(The dial.)', '(Leave it.)']);
    expect(g.flags.sk_dial_sneak).toBe(true);
    expect(g.world.knowledge.sk_dial_seen).toBe(true);
  });

  it('the assessor varies the schedule under clause 14, and the keeper moves the levers herself', () => {
    const { g, q } = atSink();
    q.questStart('q_sk_highwater');
    g.world.party.push('npc_md_nine');
    talk('d_sk_pump_board', g, q, ['Nine. Clause 14. The drains.', '(Take it to the keeper.)']);
    expect(countItem(g.pc.inventory, 'k_sk_variance')).toBe(1);
    expect(g.flags.sk_pumps).toBe('paid');
    expect(g.world.quests.q_sk_highwater.stage).toBe('paid');
    talk('d_sk_dagny', g, q, ['(Leave her to it.)']);
    expect(countItem(g.pc.inventory, 'k_sk_variance')).toBe(0);
    expect(g.flags.sk_variance_applied).toBe(true);
  });

  it('the captain signs the same variance for the schedule in hand', () => {
    const { g, q } = atSink();
    q.questStart('q_sk_highwater');
    talk('d_sk_pump_board', g, q, ['(Copy the schedule, clause and all.)', '(Leave it.)']);
    g.locationId = 'md_precinct';
    g.world.knowledge.lowe_rebalance = true;
    g.pc.sheet.skillBought.speech = 90;
    talk('d_md_lowe', g, q, ['(Put the relief schedule on the desk.)', 'Then sign a variance.', '(Take it.)']);
    expect(countItem(g.pc.inventory, 'k_sk_schedule')).toBe(0);
    expect(countItem(g.pc.inventory, 'k_sk_variance')).toBe(1);
    expect(g.flags.sk_pumps).toBe('paid');
    expect(g.flags.sk_variance_lowe).toBe(true);
  });

  it('the Pale take the pump house with you in front', () => {
    const { g, q } = atSink();
    q.questStart('q_sk_highwater');
    g.world.knowledge.sk_schedule_known = true;
    talk('d_sk_dray', g, q, ['The pumps. Spring. You want them.', 'With me in front. Now.', '(Go.)']);
    expect(g.flags.sk_fight_pumps).toBe(true);
    // the pump house's two wardens turn on the walk to the pumps, and only they: the Precinct's other wardens do not
    for (const w of ['npc_sk_w1', 'npc_sk_w2']) expect(cond(NPCS[w].hostileIf!, g), w).toBe(true);
    expect(NPCS.npc_md_01.hostileIf && cond(NPCS.npc_md_01.hostileIf, g)).toBeFalsy();
    g.npcs['md_sink/npc_sk_w1'] = { dead: true } as never;
    g.npcs['md_sink/npc_sk_w2'] = { dead: true } as never;
    talk('d_sk_dray', g, q, ['(Leave them to it.)']);
    expect(g.flags.sk_pumps).toBe('seized');
    expect(g.world.quests.q_sk_highwater.stage).toBe('seized');
    expect(g.flags.sk_pale_leave).toBe(true);
  });

  it('Organ Run: a heart from the cold box, the truth, the patient\'s word, a steady clamp and the Code', () => {
    const { g, q } = atSink();
    talk('d_sk_pell', g, q, ['The big man on the end cot.', 'That\'s all.']);
    expect(g.world.knowledge.ocho_tam).toBe(true);
    talk('d_sk_ocho', g, q, ['Baraka Mwangi. The heart.', 'Then let me bring one. You don\'t ask me where.', 'That\'s all.']);
    expect(g.world.quests.q_sk_organ?.stage).toBe('need');
    g.pc.inventory.tolls = 200;
    talk('d_sk_vash', g, q, ['A heart. For Ocho\'s patient.', '(Pay. 150 Tolls)', 'That\'s all.']);
    expect(countItem(g.pc.inventory, 'k_sk_heart')).toBe(1);
    expect(g.pc.inventory.tolls).toBe(50);
    g.pc.sheet.skillBought.medicine = 90;
    talk('d_sk_ocho', g, q, ['(Put the cooler on the table.)', 'Teng. He says the water.', '(The clamp.)', '(Hold it steady.)', '(Wash.)']);
    expect(g.flags.sk_organ_fitted).toBe(true);
    expect(countItem(g.pc.inventory, 'k_sk_heart')).toBe(0);
    expect(cond({ member: 'menders', rank: 'apprentice' }, g)).toBe(true);
    expect(g.world.quests.q_sk_organ.status).toBe('done');
    expect(g.world.quests.q_sk_organ.stage).toBe('fitted');
  });

  it('a Second Heart instead; a shaking clamp loses the words, and the next table wins them', () => {
    const { g, q } = atSink();
    g.world.knowledge.ocho_tam = true;
    talk('d_sk_ocho', g, q, ['Baraka Mwangi. The heart.', 'That\'s all.']);
    addItem(g.pc.inventory, makeItem('ci_ch_org_heart', 1));
    g.pc.sheet.skillBought.medicine = 0;
    talk('d_sk_ocho', g, q, ['(Put the boxed Second Heart on the table.)', '(The clamp.)', '(Hold it steady.)', '(Wash.)']);
    expect(g.flags.sk_organ_fitted).toBe(true);
    expect(g.flags.sk_organ_how).toBe('chrome');
    expect(g.world.quests.q_sk_organ.stage).toBe('fitted_chrome');
    expect(cond({ member: 'menders' }, g)).toBe(false);
    g.pc.sheet.skillBought.medicine = 90;
    talk('d_sk_ocho', g, q, ['Teach me.', '(Hold out your hands.) Try me on the next one.', '(Wash.)']);
    expect(cond({ member: 'menders' }, g)).toBe(true);
    expect(g.world.quests.q_sk_code.status).toBe('done');
    expect(g.world.quests.q_sk_code.stage).toBe('apprentice');
  });

  it('the Pale sell the cold store open; Ocho hears the truth and asks the patient', () => {
    const { g, q } = atSink();
    g.pc.sheet.skillBought.speech = 90;
    talk('d_sk_kye', g, q, ['Teng\'s cold box. Where does it fill from?', 'That\'s all.']);
    expect(cond({ lead: 'l_pale_harvest' }, g)).toBe(true);
    g.pc.inventory.tolls = 80;
    talk('d_sk_dray', g, q, ['There\'s a heart in your cold store with a number crossed out.', '(Pay. 80 Tolls)', 'That\'s all.']);
    expect(g.flags['unlocked:md_sink/sk_cold']).toBe(true);
    expect(g.flags.sk_pale_leave).toBe(true);
    addItem(g.pc.inventory, makeItem('k_sk_heart', 1));
    talk('d_sk_tam', g, q, ['If a heart came. From the Pale. Off somebody who owed them.', 'That\'s all.']);
    expect(g.flags.sk_tam_yes).toBe(true);
    talk('d_sk_ocho', g, q, ['Baraka Mwangi. The heart.', 'That\'s all.']);
    g.pc.sheet.skillBought.medicine = 90;
    talk('d_sk_ocho', g, q, ['(Put the cooler on the table.)', 'The Pale\'s cold store. Off a man who owed them. He\'s alive.', '(The clamp.)', '(Hold it steady.)', '(Wash.)']);
    expect(g.world.knowledge.sk_organ_pale_told).toBe(true);
    expect(g.world.quests.q_sk_organ.stage).toBe('fitted');
  });

  it('what is taken from the cold store is answered for on the walk: paid, given back, talked round, or fought for', () => {
    const trigger = (g: ReturnType<typeof newGameState>) => cond(MAPS.md_sink.triggers!.find((t) => t.id === 'pale_store')!.if!, g);
    const taken = () => {
      const s = atSink();
      s.q.questStart('q_sk_organ'); s.g.world.knowledge.sk_organ_needed = true;
      expect(trigger(s.g)).toBe(false);
      s.g.flags['unlocked:md_sink/sk_cold'] = true; addItem(s.g.pc.inventory, makeItem('k_sk_heart', 1));
      expect(trigger(s.g)).toBe(true);
      return s;
    };
    // paid for after the fact, dearer than asking
    const a = taken(); a.g.pc.inventory.tolls = 120;
    talk('d_sk_dray', a.g, a.q, ['(Pay for it. 120 Tolls)', 'That\'s all.']);
    expect(a.g.pc.inventory.tolls).toBe(0);
    expect([trigger(a.g), countItem(a.g.pc.inventory, 'k_sk_heart'), a.g.flags.sk_fight_pale]).toEqual([false, 1, undefined]);
    // given back, and asked for afterwards at her price
    const b = taken(); b.g.pc.inventory.tolls = 80;
    talk('d_sk_dray', b.g, b.q, ['(Give her the tin.)', 'That\'s all.']);
    expect([trigger(b.g), countItem(b.g.pc.inventory, 'k_sk_heart')]).toEqual([false, 0]);
    talk('d_sk_dray', b.g, b.q, ['The heart. I\'m asking', '(Pay. 80 Tolls)', 'That\'s all.']);
    expect([trigger(b.g), countItem(b.g.pc.inventory, 'k_sk_heart'), b.g.pc.inventory.tolls]).toEqual([false, 1, 0]);
    // believed; and not believed, with every other way still there
    const c = taken(); c.g.pc.sheet.skillBought.speech = 90;
    talk('d_sk_dray', c.g, c.q, ['There\'s a man in the clinic', 'That\'s all.']);
    expect([trigger(c.g), countItem(c.g.pc.inventory, 'k_sk_heart')]).toEqual([false, 1]);
    const d = taken(); d.g.pc.sheet.skillBought.speech = -60;
    expect(talk('d_sk_dray', d.g, d.q, ['There\'s a man in the clinic']).node).toBe('caught_no');
    talk('d_sk_dray', d.g, d.q, ['(Go through them.)']);
    // fought: the Pale turn, here and at their hatch; whoever gives up says so, and the pumps can still be settled two ways
    expect(d.g.flags.sk_fight_pale).toBe(true);
    for (const id of ['npc_sk_06', 'npc_sk_p1', 'npc_bw_07', 'npc_bw_p1']) expect(cond(NPCS[id].hostileIf!, d.g), id).toBe(true);
    expect(trigger(d.g)).toBe(false);
    d.g.npcs.npc_sk_06 = { yielded: true } as never; d.g.npcs.npc_bw_07 = { yielded: true } as never;
    expect(talk('d_sk_dray', d.g, d.q, []).node).toBe('yielded');
    expect(talk('d_bw_nell', d.g, d.q, []).node).toBe('yielded');
    expect(countItem(d.g.pc.inventory, 'k_sk_heart')).toBe(1);
  });

  it('the raft crosses for two, and the drowned\'s numbers reach Sato\'s cards', () => {
    const { g, q } = atSink();
    g.pc.inventory.tolls = 10;
    talk('d_sk_jory', g, q, ['Across to the clinic. (2 Tolls)']);
    expect(g.pc.inventory.tolls).toBe(8);
    g.world.knowledge.sk_tally_numbers = true;
    talk('d_sk_lusk', g, q, ['The numbers beside the names. The Precinct\'s kind.', 'Useful is better than filed.', 'That\'s all.']);
    expect(cond({ lead: 'l_sink_numbers' }, g)).toBe(true);
    g.locationId = 'md_market';
    talk('d_mk_sato', g, q, ['I need papers.', 'Not yet.']);
    expect(cond({ lead: 'l_sato_numbers' }, g)).toBe(true);
  });
});

function atLantern(hour = 21) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 35 * 1440 + hour * 60;
  g.locationId = 'md_lantern';
  g.flags.visited_md_lantern = true;
  g.flags.ch1_done = true;
  g.flags.md_inside = true; g.flags.md_market_open = true; g.flags.md_lantern_open = true; g.flags.md_status = 'citizen';
  const q = new QuestEngine(QUESTS, g);
  return { g, q };
}

describe('Lantern Row: the pit, the Lantern, the Row', () => {
  it('the Loop runs to Lantern Row from both boards, and back', () => {
    const { g, q } = atLantern();
    g.pc.inventory.tolls = 10;
    g.locationId = 'md_precinct';
    talk('d_md_loop', g, q, ['Lantern Row. (2 Tolls)']);
    g.locationId = 'md_market';
    talk('d_mk_loop', g, q, ['Lantern Row. (2 Tolls)']);
    g.locationId = 'md_lantern';
    talk('d_lr_loop', g, q, ['The Precinct. (2 Tolls)']);
    expect(g.pc.inventory.tolls).toBe(4);
  });

  it('the undercard is fixed and the small one wins at two to one', () => {
    const { g, q } = atLantern();
    g.pc.inventory.tolls = 50;
    talk('d_lr_mab', g, q, ['Twenty on the undercard.', 'Kariuki.', '(Collect. Forty.)', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(70);
    expect(g.flags.lr_under_paid).toBe(true);
    expect(g.world.knowledge.lr_doubt_fixed).toBe(true);
    expect(g.world.quests.q_lr_pits?.stage).toBe('card');
  });

  it('thirty to enter; a bout won collects ninety and the token', () => {
    const { g, q } = atLantern();
    g.pc.inventory.tolls = 100;
    talk('d_lr_mab', g, q, ['Thirty, and I\'m the comer.', '(Pay. 30 Tolls)', '(The ring.)']);
    expect(g.flags.lr_comer_paid).toBe(true);
    expect(g.pc.inventory.tolls).toBe(70);
    const r = talk('d_lr_anvil', g, q, []);
    expect(r.view()?.options.some((o) => o.text === '(Fight.)')).toBe(true);
    g.flags.lr_bout_won = true;
    talk('d_lr_mab', g, q, ['(Take it.)']);
    expect(g.pc.inventory.tolls).toBe(160);
    expect(countItem(g.pc.inventory, 'k_lr_token')).toBe(1);
    expect(g.world.quests.q_lr_pits.status).toBe('done');
    expect(g.world.quests.q_lr_pits.stage).toBe('standing');
    talk('d_lr_anvil', g, q, ['That\'s all.']);
    expect(g.world.knowledge.anvil_beaten).toBe(true);
  });

  it('a dive in the second pays the house\'s sixty', () => {
    const { g, q } = atLantern();
    g.pc.inventory.tolls = 40;
    talk('d_lr_mab', g, q, ['What would the house pay for the comer to fall in the second?', 'Done.', 'That\'s all.']);
    expect(g.flags.lr_dive_deal).toBe(true);
    talk('d_lr_mab', g, q, ['Thirty, and I\'m the comer.', '(Pay. 30 Tolls)', '(The ring.)']);
    g.flags.lr_bout_lost = true; g.flags.lr_comer_paid = false;
    talk('d_lr_mab', g, q, ['(Take the sixty.)']);
    expect(g.pc.inventory.tolls).toBe(70);
    expect(g.flags.lr_dive_done).toBe(true);
    expect(g.world.quests.q_lr_pits.stage).toBe('fallen');
  });

  it('the shelf: bought, jacked in, the day scrubbed for its leads', () => {
    const { g, q } = atLantern();
    g.pc.inventory.tolls = 250;
    talk('d_lr_ysolde', g, q, ['The evidence shelf.', '(Pay. 200 Tolls)', 'Later.']);
    expect(countItem(g.pc.inventory, 'k_lr_reel')).toBe(1);
    expect(g.world.quests.q_lr_reverie?.stage).toBe('shelf');
    g.pc.sheet.baseAttrs.wits = 10; g.pc.sheet.baseAttrs.senses = 10;
    talk('d_lr_reverie', g, q, ['(Listen. He is counting.)', '(Look down, at what the hand is pressing flat.)', '(Let the day run.)', '(The gate. Look at who is looking.)', '(Wake.)', '(Sit up.)']);
    expect(cond({ lead: 'l_rev_spire' }, g)).toBe(true);
    expect(cond({ lead: 'l_rev_bundle' }, g)).toBe(true);
    expect(cond({ lead: 'l_rev_gate' }, g)).toBe(true);
    expect(g.flags.lr_reel_seen).toBe(true);
    expect(g.world.quests.q_lr_reverie.status).toBe('done');
    expect(g.world.quests.q_lr_reverie.stage).toBe('seen');
  });

  it('the trade: a memory of the Cistern for his', () => {
    const { g, q } = atLantern();
    talk('d_lr_ysolde', g, q, ['The evidence shelf.', 'What would you take instead?', '(Give her the Cistern.)', 'Later.']);
    expect(countItem(g.pc.inventory, 'k_lr_reel')).toBe(1);
    expect(g.flags.lr_cistern_sold).toBe(true);
    expect(g.flags.lr_reel_how).toBe('traded');
  });

  it('a hand in your pocket on the bridge, caught or not', () => {
    const { g, q } = atLantern();
    g.pc.inventory.tolls = 20;
    g.pc.sheet.baseAttrs.senses = 10;
    talk('d_lr_kit', g, q, ['Hand it back.', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(20);
    const h = atLantern();
    h.g.pc.inventory.tolls = 20;
    h.g.pc.sheet.baseAttrs.senses = 1;
    const r = talk('d_lr_kit', h.g, h.q, []);
    expect(h.g.pc.inventory.tolls).toBe(15);
    expect(r.view()?.options.some((o) => o.text.startsWith('Hand it back'))).toBe(false);
  });

  it('a Crown boy\'s Masque chit is in the house cage, and the Gilt want trouble', () => {
    const { g, q } = atLantern();
    talk('d_lr_fenwick', g, q, ['A chit for what?', 'That\'s all.']);
    expect(g.world.knowledge.fenwick_chit).toBe(true);
    g.pc.inventory.tolls = 150;
    talk('d_lr_dolour', g, q, ['A Crown boy lost a chit here.', '(Pay. 100 Tolls)', 'That\'s all.']);
    expect(countItem(g.pc.inventory, 'k_masque_chit')).toBe(1);
    expect(g.pc.inventory.tolls).toBe(50);
    talk('d_lr_pip', g, q, ['Trouble. What kind do you pay for?', 'That\'s all.']);
    expect(g.flags.gilt_invite).toBe(true);
    talk('d_lr_madame', g, q, ['You dress the Crown\'s girls, they say.', 'That\'s all.']);
    expect(g.world.knowledge.masque_velvet).toBe(true);
  });
});

function atStacks(map = 'md_stacks_roof', hour = 12) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 36 * 1440 + hour * 60;
  g.locationId = map;
  g.flags.visited_md_stacks = true;
  g.flags.ch1_done = true;
  g.flags.md_inside = true; g.flags.md_market_open = true; g.flags.md_stacks_open = true; g.flags.md_status = 'citizen';
  const q = new QuestEngine(QUESTS, g);
  return { g, q };
}

describe('The Stacks: the flat and the roof', () => {
  it('the Loop runs to the Stacks from all three boards, and back', () => {
    const { g, q } = atStacks('md_precinct');
    g.pc.inventory.tolls = 20;
    talk('d_md_loop', g, q, ['The Stacks. (3 Tolls)']);
    g.locationId = 'md_market';
    talk('d_mk_loop', g, q, ['The Stacks. (3 Tolls)']);
    g.locationId = 'md_lantern';
    talk('d_lr_loop', g, q, ['The Stacks. (3 Tolls)']);
    g.locationId = 'md_stacks';
    talk('d_st_loop', g, q, ['The Precinct. (3 Tolls)']);
    expect(g.pc.inventory.tolls).toBe(8);
  });

  it('key money buys 9-14, and the bed is a home', () => {
    const { g, q } = atStacks('md_stacks');
    g.pc.inventory.tolls = 300;
    talk('d_st_hester', g, q, ['A flat.', '(Pay. 250 Tolls)', 'That\'s all.']);
    expect(g.flags.st_flat).toBe('paid');
    expect(countItem(g.pc.inventory, 'k_st_key')).toBe(1);
    expect(g.world.quests.q_st_flat.status).toBe('done');
    expect(g.world.quests.q_st_flat.stage).toBe('home');
    g.locationId = 'md_stacks_9';
    const r = talk('d_st_flat', g, q, []);
    expect(r.view()?.options.some((o) => o.text === '(Rest, mend, write.)')).toBe(true);
  });

  it('the keeper\'s log, Lio\'s hours, the committee\'s signature: shared, and the flat for the settling', () => {
    const { g, q } = atStacks();
    q.questStart('q_st_gardens');
    talk('d_st_oskar', g, q, ['The log. Who takes what, when.', 'That\'s all.']);
    expect(g.world.knowledge.st_tank_log).toBe(true);
    expect(countItem(g.pc.inventory, 'k_st_tank_log')).toBe(1);
    talk('d_st_oskar', g, q, ['A schedule. Would you keep it?', 'That\'s all.']);
    g.pc.sheet.skillBought.speech = 90;
    talk('d_st_lio', g, q, ['Five to two for the beds', 'That\'s all.']);
    expect(g.flags.st_lio_shared).toBe(true);
    g.locationId = 'md_stacks';
    talk('d_st_hester', g, q, ['A schedule. Nine has the tank', 'I\'ll take the key.', 'That\'s all.']);
    expect(g.flags.st_roof).toBe('shared');
    expect(g.world.quests.q_st_gardens.status).toBe('done');
    expect(g.world.quests.q_st_gardens.stage).toBe('shared');
    expect(g.flags.st_flat).toBe('earned');
  });

  it('the valve gives both sides their hours without anybody agreeing', () => {
    const { g, q } = atStacks();
    q.questStart('q_st_gardens');
    g.world.knowledge.st_tank_log = true;
    g.pc.sheet.skillBought.mechanics = 90;
    talk('d_st_valve', g, q, ['(Reset the stops', '(Leave it running.)']);
    expect(g.flags.st_roof).toBe('shared');
    expect(g.flags.st_valve_split).toBe(true);
  });

  it('the pump\'s fuse at night: the beds, and the committee pays in a key', () => {
    const { g, q } = atStacks('md_stacks_roof', 1);
    q.questStart('q_st_gardens');
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_st_pump_panel', g, q, ['(Pull the fuse and pocket it.)', '(Walk away.)']);
    expect(g.flags.st_roof).toBe('nines');
    expect(g.flags.st_pump_broken).toBe(true);
    expect(g.world.quests.q_st_gardens.stage).toBe('nines');
    g.locationId = 'md_stacks';
    talk('d_st_hester', g, q, ['The flat.', 'That\'s all.']);
    expect(g.flags.st_flat).toBe('earned');
    expect(countItem(g.pc.inventory, 'k_st_key')).toBe(1);
  });

  it('the Twelves\' case carried to the committee, and Latch\'s card', () => {
    const { g, q } = atStacks();
    q.questStart('q_st_gardens');
    talk('d_st_lio', g, q, ['What do you want from the committee?', 'That\'s all.']);
    expect(g.flags.st_lio_asked).toBe(true);
    g.pc.sheet.skillBought.speech = 90;
    g.locationId = 'md_stacks';
    talk('d_st_hester', g, q, ['The Twelves want the committee to let the trays', 'That\'s all.']);
    expect(g.flags.st_roof).toBe('twelves');
    g.locationId = 'md_stacks_roof';
    g.pc.inventory.tolls = 0;
    talk('d_st_lio', g, q, ['(Take the hundred and twenty, and the card.)']);
    expect(g.pc.inventory.tolls).toBe(120);
    expect(countItem(g.pc.inventory, 'k_latch_card')).toBe(1);
  });

  it('Kimani is talked down with Mama Deel\'s word; or the trays burn', () => {
    const { g, q } = atStacks();
    q.questStart('q_st_gardens');
    talk('d_st_ren', g, q, ['That\'s all.']);
    talk('d_st_deel', g, q, ['Kimani has a jerry-can.', 'That\'s all.']);
    expect(g.world.knowledge.st_deel_no_burn).toBe(true);
    g.pc.sheet.skillBought.speech = 90;
    talk('d_st_ren', g, q, ['Dirt remembers.', 'That\'s all.']);
    expect(g.flags.st_ren_talked_down).toBe(true);
    const h = atStacks();
    h.q.questStart('q_st_gardens');
    talk('d_st_ren', h.g, h.q, ['Then let\'s burn them. Tonight.', '(Two, then.)', '(Face them.)']);
    expect(h.g.flags.st_roof).toBe('burned');
    expect(h.g.flags.st_fight_twelves).toBe(true);
    expect(h.g.world.quests.q_st_gardens.stage).toBe('burned');
  });

  it('squatting: the seal, then the committee\'s price', () => {
    const { g, q } = atStacks('md_stacks_9');
    g.pc.sheet.skillBought.security = 90;
    talk('d_st_flat_door', g, q, ['(Break the seal and force the latch.)', '(Go in.)']);
    expect(g.flags.st_flat).toBe('squatted');
    expect(g.world.quests.q_st_flat.status).toBe('done');
    g.locationId = 'md_stacks';
    g.pc.inventory.tolls = 200;
    talk('d_st_hester', g, q, ['(Pay. 150 Tolls)', 'That\'s all.']);
    expect(g.flags.st_flat).toBe('paid');
    expect(g.pc.inventory.tolls).toBe(50);
  });

  it('the Stacks\' three maps are their generator\'s, byte for byte, and the street\'s barks name the committee by its own name', () => {
    const maps = regenerate('gen_md_stacks.py');
    expect(maps.map((m) => m.map)).toEqual(['md_stacks', 'md_stacks_9', 'md_stacks_roof']);
    for (const m of maps) expect(m.generated, m.map).toBe(m.committed);
    const barks = ['md_stacks', 'md_stacks_9'].flatMap((id) => (MAPS[id].extras ?? []).flatMap((e) => e.barks ?? []));
    const chair = NPCS.npc_st_01.name.split(' ')[0];
    expect(barks.filter((b) => /committee/i.test(b) && b.includes(chair))).toHaveLength(2);
  });
});

function atBridgeward(hour = 15) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 40 * 1440 + hour * 60;
  g.locationId = 'md_bridgeward';
  g.flags.visited_md_bridgeward = true;
  g.flags.ch1_done = true;
  g.flags.md_inside = true; g.flags.md_market_open = true; g.flags.md_lantern_open = true; g.flags.md_bridgeward_open = true; g.flags.md_status = 'citizen';
  const q = new QuestEngine(QUESTS, g);
  q.questStart('q_bw_turf');
  return { g, q };
}

describe('Bridgeward: the chain, the tower, the old haunt', () => {
  it('the Loop runs to Bridgeward from all four boards, and back', () => {
    const { g, q } = atBridgeward();
    g.pc.inventory.tolls = 20;
    g.locationId = 'md_precinct';
    talk('d_md_loop', g, q, ['Bridgeward. (3 Tolls)']);
    g.locationId = 'md_market';
    talk('d_mk_loop', g, q, ['Bridgeward. (3 Tolls)']);
    g.locationId = 'md_lantern';
    talk('d_lr_loop', g, q, ['Bridgeward. (3 Tolls)']);
    g.locationId = 'md_stacks';
    talk('d_st_loop', g, q, ['Bridgeward. (3 Tolls)']);
    g.locationId = 'md_bridgeward';
    talk('d_bw_loop', g, q, ['The Precinct. (3 Tolls)']);
    expect(g.pc.inventory.tolls).toBe(5);
    expect(g.world.knowledge.bw_loop_seen).toBe(true);
  });

  it('a haul for the tithe, the chain held with a word: the Rustmouths keep the bridge', () => {
    const { g, q } = atBridgeward();
    g.pc.sheet.skillBought.mechanics = 90; g.pc.sheet.skillBought.speech = 90;
    talk('d_bw_dagmar', g, q, ['How does one become a Rustmouth?', 'That\'s all.']);
    expect(g.world.knowledge.bw_tithe_heard).toBe(true);
    talk('d_bw_petrov', g, q, ['The Hand sent me. The wreck.', 'That\'s all.']);
    expect(countItem(g.pc.inventory, 'k_bw_haul')).toBe(1);
    talk('d_bw_corvo', g, q, ['(Hand over the haul ticket.)', 'That\'s all.']);
    expect(g.world.membership.rustmouths?.status).toBe('member');
    expect(countItem(g.pc.inventory, 'k_bw_haul')).toBe(0);
    talk('d_bw_dagmar', g, q, ['I\'ll hold the chain for you.', 'That\'s all.']);
    expect(g.flags.bw_hold_chain).toBe(true);
    talk('d_bw_jax', g, q, ['Pull back off the chain, Jax.', 'That\'s all.']);
    expect(g.flags.bw_turf).toBe('rustmouths');
    expect(g.world.membership.rustmouths?.rank).toBe('crew');
    expect(g.world.quests.q_bw_turf.status).toBe('done');
    expect(g.world.quests.q_bw_turf.stage).toBe('rustmouths');
    const r = talk('d_bw_chain', g, q, []);
    expect(r.view()?.text).toContain('rust-red');
  });

  it('the warden-stamped ledger buys the Gilt; the chain comes down with iron', () => {
    const { g, q } = atBridgeward();
    addItem(g.pc.inventory, makeItem('k_bw_toll_ledger'));
    g.locationId = 'md_lantern';
    talk('d_lr_pip', g, q, ['(Put the Rustmouths\' toll ledger on the bar.)', 'That\'s all.']);
    expect(g.world.membership.gilt?.status).toBe('member');
    expect(g.flags.gilt_runner).toBe(true);
    g.locationId = 'md_bridgeward';
    talk('d_bw_jax', g, q, ['The chain comes down. When?', 'Now.', '(Go.)']);
    expect(g.flags.bw_fight_rustmouths).toBe(true);
    g.npcs['md_bridgeward/npc_bw_r1'] = { dead: true } as never;
    g.npcs['md_bridgeward/npc_bw_r2'] = { dead: true } as never;
    talk('d_bw_jax', g, q, ['That\'s all.']);
    expect(g.flags.bw_turf).toBe('gilt');
    expect(g.world.membership.gilt?.rank).toBe('crew');
    expect(g.world.quests.q_bw_turf.stage).toBe('gilt');
    expect(g.world.news.some((n) => n.tag === 'bw_chain_down')).toBe(true);
  });

  it('the Pale\'s vow takes no chrome, and costs the Gilt', () => {
    const { g, q } = atBridgeward();
    addItem(g.pc.inventory, makeItem('k_bw_toll_ledger'));
    g.locationId = 'md_lantern';
    talk('d_lr_pip', g, q, ['(Put the Rustmouths\' toll ledger on the bar.)', 'That\'s all.']);
    g.locationId = 'md_bridgeward';
    talk('d_bw_nell', g, q, ['Swear me in.', 'No chrome. Ever.', 'That\'s all.']);
    expect(g.world.membership.pale?.status).toBe('member');
    expect(g.world.membership.gilt?.status).not.toBe('member');
    expect(g.world.decisions.some((d) => d.id === 'expelled_gilt_for_pale')).toBe(true);
    const r = talk('d_bw_hatch', g, q, []);
    expect(r.view()?.text).toContain('Yours to use now');
  });

  it('a sit-down under the mast: the chain split three ways', () => {
    const { g, q } = atBridgeward();
    g.pc.sheet.skillBought.speech = 90;
    talk('d_bw_immy', g, q, ['That\'s all.']);
    talk('d_bw_dagmar', g, q, ['The bridge goes nowhere. Why a toll?', 'That\'s all.']);
    expect(g.world.knowledge.bw_vane_toll).toBe(true);
    talk('d_bw_dagmar', g, q, ['A sit-down, at the tower.', 'That\'s all.']);
    expect(g.flags.bw_dagmar_sitdown).toBe(true);
    talk('d_bw_jax', g, q, ['A sit-down, at the tower. Solveig will come.', 'That\'s all.']);
    talk('d_bw_nell', g, q, ['A sit-down, at the tower. The three crews.', 'That\'s all.']);
    expect(g.flags.bw_jax_sitdown).toBe(true);
    expect(g.flags.bw_nell_sitdown).toBe(true);
    talk('d_bw_verity', g, q, ['The Crown takes the near end by the Long Night', 'That\'s all.']);
    expect(g.flags.bw_turf).toBe('peace');
    expect(g.world.quests.q_bw_turf.stage).toBe('peace');
    expect(g.flags.bw_three_crews).toBe(true);
    const r = talk('d_bw_chain', g, q, []);
    expect(r.view()?.text).toContain('SPLIT THREE WAYS');
  });

  it('the girl who hears, kept: sworn on the hiss', () => {
    const { g, q } = atBridgeward();
    g.pc.sheet.baseAttrs.senses = 10;
    talk('d_bw_immy', g, q, ['Say it again. The rest of it.', 'That\'s all.']);
    expect(g.world.knowledge.bw_immy_heard).toBe(true);
    expect(g.world.knowledge.immy_port).toBe(true);
    expect(g.world.quests.q_bw_static.stage).toBe('hiss');
    talk('d_bw_verity', g, q, ['Keep her here.', 'That\'s all.']);
    expect(g.flags.bw_static).toBe('kept');
    expect(g.world.quests.q_bw_static.status).toBe('done');
    expect(g.world.leads.l_static_forecast).toBe(true);
    const r = talk('d_bw_immy', g, q, []);
    expect(r.view()?.text).toContain('the one who swore');
  });

  it('the girl who hears, given away: the captain, the floor, or the Concern', () => {
    const a = atBridgeward();
    talk('d_bw_immy', a.g, a.q, ['That\'s all.']);
    a.g.locationId = 'md_precinct';
    talk('d_md_lowe', a.g, a.q, ['There\'s a girl in Bridgeward', 'The Saints\' tower. Under the mast.', 'That\'s all.']);
    expect(a.g.flags.bw_static).toBe('silenced');
    expect(a.g.world.quests.q_bw_static.stage).toBe('silenced');
    expect(a.g.world.news.some((n) => n.tag === 'bw_static_wardens')).toBe(true);

    const b = atBridgeward();
    talk('d_bw_immy', b.g, b.q, ['That\'s all.']);
    b.g.locationId = 'ninebridge'; b.g.flags.visited_ninebridge = true; b.g.pc.inventory.tolls = 0;
    addItem(b.g.pc.inventory, makeItem('k_packet'));
    talk('d_nb_floor_door', b.g, b.q, ['(Show the sealed packet.)', '(In.)']);
    talk('d_nb_sarr', b.g, b.q, ['I know where your forecasts leak.', 'The Saints\' tower in Bridgeward. Under the mast. (200 Tolls)', 'That\'s all.']);
    expect(b.g.flags.bw_static).toBe('sold');
    expect(b.g.pc.inventory.tolls).toBe(200);
    expect(b.g.world.quests.q_bw_static.stage).toBe('sold');

    const c = atBridgeward();
    talk('d_bw_immy', c.g, c.q, ['That\'s all.']);
    c.g.locationId = 'md_stacks'; c.g.world.knowledge.concern_offer = true; c.g.pc.inventory.tolls = 0;
    talk('d_st_latch', c.g, c.q, ['There\'s a girl in Bridgeward who hears the city\'s wire in words.', 'The Saints\' tower in Bridgeward. (150 Tolls)', 'That\'s all.']);
    expect(c.g.flags.bw_static).toBe('concern');
    expect(c.g.pc.inventory.tolls).toBe(150);
    expect(c.g.world.quests.q_bw_static.stage).toBe('concern');
    c.g.locationId = 'md_bridgeward';
    const r = talk('d_bw_verity', c.g, c.q, []);
    expect(r.view()?.text).toContain('clean coat');
  });

  it('the vigil in the small hours: a Listener, or hiss', () => {
    const { g, q } = atBridgeward(1);
    g.pc.sheet.baseAttrs.senses = 10;
    talk('d_bw_verity', g, q, ['I\'d sit with the radios.', 'That\'s all.']);
    expect(g.flags.bw_vigil_asked).toBe(true);
    expect(g.world.quests.q_bw_static.stage).toBe('hiss');
    talk('d_bw_shrine', g, q, ['(Sit with a radio until the hiss changes.)', 'That\'s all.']);
    expect(g.world.membership.saints?.status).toBe('member');
    expect(g.flags.bw_vigil_done).toBe(true);
    expect(g.world.leads.l_static_forecast).toBe(true);
    const day = atBridgeward(12);
    day.g.flags.bw_vigil_asked = true;
    const r = talk('d_bw_shrine', day.g, day.q, []);
    expect(r.view()?.options.some((o) => o.text.startsWith('(Sit with a radio until'))).toBe(false);
  });

  it('the old haunt: Kibet lifts the bench for Wren; the Crown\'s agent buys the ledger', () => {
    const { g, q } = atBridgeward();
    g.world.party.push('npc_rd_03'); g.flags.wren_joined = true;
    talk('d_rd_wren', g, q, ['Show me the garage.', 'Go on, then.']);
    expect(g.world.knowledge.bw_wren_haunt).toBe(true);
    expect(g.world.leads.l_bw_haunt).toBe(true);
    talk('d_bw_haunt_door', g, q, ['(Go in.)']);
    expect(g.world.quests.q_bw_haunt.stage).toBe('garage');
    talk('d_bw_fenn', g, q, ['The cache. Under the bench.', '(Let Wren take it.)', '(The locker.)']);
    expect(g.flags['unlocked:md_bridgeward/bw_haunt_cache']).toBe(true);
    expect(g.world.knowledge.bw_wren_mark).toBe(true);
    expect(g.world.quests.q_bw_haunt.status).toBe('done');
    expect(g.world.quests.q_bw_haunt.stage).toBe('cache');
    const h = atBridgeward();
    h.g.pc.sheet.skillBought.speech = 90;
    talk('d_bw_haunt_wall', h.g, h.q, ['(Leave it.)']);
    talk('d_bw_fenn', h.g, h.q, ['The cache. Under the bench.', 'Because the Dogs are coming back for the bridge', '(The locker.)']);
    expect(h.g.flags['unlocked:md_bridgeward/bw_haunt_cache']).toBe(true);
    h.g.pc.inventory.tolls = 0;
    addItem(h.g.pc.inventory, makeItem('k_bw_toll_ledger'));
    talk('d_bw_harrow', h.g, h.q, ['(Show her the toll box\'s ledger.)', 'That\'s all.']);
    expect(h.g.flags.bw_harrow_ledger).toBe(true);
    expect(h.g.pc.inventory.tolls).toBe(120);
    expect(countItem(h.g.pc.inventory, 'k_bw_toll_ledger')).toBe(0);
  });
});

function atCrown(hour = 20) {
  const g = newGameState('c9', 0, 0);
  g.minutes = 44 * 1440 + hour * 60;
  g.locationId = 'md_crown';
  g.flags.visited_md_crown = true;
  g.flags.ch1_done = true;
  g.flags.md_inside = true; g.flags.md_market_open = true; g.flags.md_lantern_open = true; g.flags.md_crown_open = true; g.flags.md_status = 'citizen';
  const q = new QuestEngine(QUESTS, g);
  q.questStart('q_cr_masque');
  return { g, q };
}

describe('The Crown: the lens, the Masque, the studio', () => {
  it('the invitation car goes up on a chit, a pass, a card, clothes, standing or a face', () => {
    const { g, q } = atCrown();
    g.locationId = 'md_precinct';
    const car = () => talk('d_md_loop', g, q, []).view()?.options.some((o) => o.text.startsWith('The Crown.')) ?? false;
    expect(car()).toBe(false);
    addItem(g.pc.inventory, makeItem('k_masque_chit'));
    expect(car()).toBe(true);
    g.pc.inventory.items = [];
    addItem(g.pc.inventory, makeItem('r_velvet'));
    expect(car()).toBe(false);
    equip(g.pc.inventory, 0);
    expect(g.pc.inventory.equipped.body?.def).toBe('r_velvet');
    expect(car()).toBe(true);
    const h = atCrown();
    h.g.locationId = 'md_precinct';
    h.g.world.knowledge.md_magistrate_designate = true;
    expect(talk('d_md_loop', h.g, h.q, []).view()?.options.some((o) => o.text.startsWith('The Crown.'))).toBe(true);
  });

  it('a chit at the lens, the hall door, and House Lorne\'s word', () => {
    const { g, q } = atCrown();
    addItem(g.pc.inventory, makeItem('k_masque_chit'));
    talk('d_cr_ambrose', g, q, ['(Show the chit.)', '(Through the gate.)']);
    expect(g.flags.cr_entry).toBe('chit');
    expect(g.world.quests.q_cr_masque.stage).toBe('terraces');
    talk('d_cr_dace', g, q, ['(The chit.)', '(In.)']);
    expect(g.flags.cr_hall_open).toBe(true);
    talk('d_cr_lorne', g, q, ['He\'s at the Row', 'That\'s all.']);
    expect(g.flags.cr_lorne_word).toBe(true);
    const r = talk('d_cr_ambrose', g, q, []);
    expect(r.view()?.text).toContain('You\'re in');
  });

  it('the Velvet dresses you, and bottle-green walks past the sergeant', () => {
    const { g, q } = atCrown();
    g.locationId = 'md_lantern';
    g.pc.inventory.tolls = 100;
    g.world.knowledge.masque_heard = true;
    talk('d_lr_madame', g, q, ['Dress me for the Masque. (60 Tolls)', 'That\'s all.']);
    expect(countItem(g.pc.inventory, 'r_velvet')).toBe(1);
    expect(g.pc.inventory.tolls).toBe(40);
    expect(g.world.knowledge.masque_velvet).toBe(true);
    g.locationId = 'md_crown';
    let r = talk('d_cr_ambrose', g, q, []);
    expect(r.view()?.options.some((o) => o.text.startsWith('(Walk past him'))).toBe(false);
    equip(g.pc.inventory, g.pc.inventory.items.findIndex((i) => i.def === 'r_velvet'));
    g.pc.sheet.skillBought.speech = 90;
    talk('d_cr_ambrose', g, q, ['(Walk past him like you belong.)', '(Through the gate.)']);
    expect(g.flags.cr_entry).toBe('disguise');
    talk('d_cr_dace', g, q, ['(Say nothing. Belong.)', '(In.)']);
    expect(g.flags.cr_hall_open).toBe(true);
    const h = atCrown();
    talk('d_cr_ambrose', h.g, h.q, ['(Go through them.)', '(Stand down.)']);
    expect(h.g.flags.cr_fight_wardens).toBe(false);
    expect(h.g.flags.cr_entry).toBeUndefined();
  });

  it('the kitchens: the pass, the back stair, and the daughter down the lift', () => {
    const { g, q } = atCrown();
    g.locationId = 'md_market';
    talk('d_mk_gigs', g, q, ['A DAUGHTER', '(That\'s enough.)']);
    expect(g.world.quests.q_cr_kidnap.stage).toBe('gig');
    expect(countItem(g.pc.inventory, 'k_cr_service_pass')).toBe(1);
    g.locationId = 'md_crown';
    talk('d_cr_ambrose', g, q, ['(Show the service pass.)', '(Round the back.)']);
    expect(g.flags.cr_entry).toBe('contract');
    talk('d_cr_brisk', g, q, ['(The service pass.)', '(Up the back stair.)']);
    expect(g.flags.cr_hall_open).toBe(true);
    talk('d_cr_tillie', g, q, ['The Broker sent me.', '(Take her down. The lift, now.)']);
    expect(g.flags.cr_tillie).toBe('row');
    expect(g.flags.cr_tillie_gone).toBe(true);
    expect(g.world.quests.q_cr_kidnap.status).toBe('done');
    expect(g.world.quests.q_cr_kidnap.stage).toBe('row');
    g.locationId = 'md_lantern';
    expect(talk('d_cr_tillie', g, q, []).view()?.text).toContain('Velvet');
    g.locationId = 'md_market';
    g.pc.inventory.tolls = 0;
    talk('d_mk_broker', g, q, ['A job\'s done.', 'The daughter is at the Velvet', 'That\'s all.']);
    expect(g.pc.inventory.tolls).toBe(200);
    expect(g.flags.q_cr_kidnap_paid).toBe(true);
  });

  it('the daughter sold back to the house, or the marriage called off and the reel for it', () => {
    const a = atCrown();
    a.q.questStart('q_cr_kidnap');
    a.g.pc.inventory.tolls = 0;
    talk('d_cr_tillie', a.g, a.q, ['That\'s all.']);
    talk('d_cr_honora', a.g, a.q, ['Your daughter paid a Broker', 'The hatch at Old Market.', 'That\'s all.']);
    expect(a.g.flags.cr_tillie).toBe('sold');
    expect(a.g.pc.inventory.tolls).toBe(300);
    expect(a.g.world.quests.q_cr_kidnap.stage).toBe('sold');
    const b = atCrown();
    b.q.questStart('q_cr_kidnap');
    b.g.pc.sheet.skillBought.speech = 90;
    talk('d_cr_tillie', b.g, b.q, ['The Broker sent me.', 'Tell her yourself.', 'That\'s all.']);
    expect(b.g.flags.cr_tillie_together).toBe(true);
    talk('d_cr_honora', b.g, b.q, ['Your daughter paid a Broker', 'Because she will go anyway', 'That\'s all.']);
    expect(b.g.flags.cr_tillie).toBe('stays');
    expect(b.g.flags.cr_honora_favour).toBe(true);
    expect(b.g.world.quests.q_cr_kidnap.stage).toBe('stays');
    talk('d_cr_osric', b.g, b.q, ['Your mother sold the Chair', 'That\'s all.']);
    expect(b.g.world.knowledge.cr_reel_where).toBe(true);
    expect(b.g.world.leads.l_cr_concern_chair).toBe(true);
    talk('d_cr_osric', b.g, b.q, ['The reel.', 'That\'s all.']);
    expect(countItem(b.g.pc.inventory, 'k_cr_reel')).toBe(1);
  });

  it('the lectern: a word for Vane, the floor for Ashby-Crane, or silence', () => {
    const a = atCrown();
    a.g.flags.cr_entry = 'chit'; a.g.pc.sheet.skillBought.speech = 90;
    talk('d_cr_lectern', a.g, a.q, ['Speak for House Vane.', '(Step back.)']);
    expect(a.g.flags.cr_chair).toBe('vane');
    expect(a.g.flags.cr_concern).toBe('kept');
    expect(a.g.world.quests.q_cr_masque.status).toBe('done');
    expect(a.g.world.quests.q_cr_masque.stage).toBe('vane');
    expect(a.g.flags.ks_vane).toBe('rises');
    expect(talk('d_cr_celestine', a.g, a.q, []).view()?.text).toContain('The Chair');
    const b = atCrown();
    b.g.flags.cr_entry = 'lens'; b.g.world.knowledge.cr_magistrate_known = true;
    talk('d_cr_honora', b.g, b.q, ['Who stands for the house tonight?', '(Take a blade from the wall.)']);
    expect(b.g.world.knowledge.cr_honora_champion).toBe(true);
    expect(countItem(b.g.pc.inventory, 'w_sabre')).toBe(1);
    expect(talk('d_cr_dace', b.g, b.q, []).view()?.options.some((o) => o.text.startsWith('I stand for House Ashby-Crane'))).toBe(true);
    b.g.flags.cr_duel = 'ashby'; b.g.flags.cr_duel_won = true;
    expect(talk('d_cr_dace', b.g, b.q, []).view()?.text).toContain('Well struck');
    talk('d_cr_lectern', b.g, b.q, ['The floor decided it. Ashby-Crane.', '(Step back.)']);
    expect(b.g.flags.cr_chair).toBe('ashby');
    expect(b.g.world.quests.q_cr_masque.stage).toBe('ashby');
    expect(b.g.flags.ks_vane).toBe('broken');
    const c = atCrown();
    c.g.flags.cr_entry = 'standing';
    talk('d_cr_lectern', c.g, c.q, ['(Say nothing. Let the houses vote.)', '(Step back.)']);
    expect(c.g.flags.cr_chair).toBe('vane');
    expect(c.g.flags.cr_vote_silent).toBe(true);
  });

  it('the reel: played to the room the Crown turns; sold to the house it buys a retainer', () => {
    const a = atCrown();
    a.g.flags.cr_entry = 'chit';
    addItem(a.g.pc.inventory, makeItem('k_cr_reel'));
    talk('d_cr_lectern', a.g, a.q, ['(Put the reel on the clerk', '(Step back.)']);
    expect(a.g.flags.cr_concern).toBe('exposed');
    expect(a.g.flags.cr_chair).toBe('ashby');
    expect(a.g.flags.cr_crown_hostile).toBe(true);
    expect(a.g.world.quests.q_cr_masque.stage).toBe('exposed');
    expect(a.g.world.leads.l_cr_concern_chair).toBe(true);
    expect(countItem(a.g.pc.inventory, 'k_cr_reel')).toBe(0);
    expect(talk('d_cr_celestine', a.g, a.q, []).view()?.text).toContain('turned its back');
    const b = atCrown();
    b.g.flags.cr_entry = 'chit'; b.g.pc.inventory.tolls = 0;
    addItem(b.g.pc.inventory, makeItem('k_cr_reel'));
    talk('d_cr_celestine', b.g, b.q, ['(Put the reel on the table.)', '(Slide it across.)', 'That\'s all.']);
    expect(b.g.flags.cr_reel_sold).toBe(true);
    expect(b.g.flags.cr_concern).toBe('kept');
    expect(b.g.pc.inventory.tolls).toBe(200);
    expect(b.g.world.membership.tenured?.rank).toBe('retainer');
    const c = atCrown();
    c.g.flags.cr_entry = 'contract'; c.g.pc.inventory.tolls = 0;
    addItem(c.g.pc.inventory, makeItem('k_cr_reel'));
    talk('d_cr_quill', c.g, c.q, ['(Show him the reel.)', '(Take the three hundred.)', 'That\'s all.']);
    expect(c.g.pc.inventory.tolls).toBe(300);
    expect(c.g.world.knowledge.concern_favour).toBe(true);
  });

  it('a cup at the toast: the hostess dies and the Chair goes the frightened way', () => {
    const { g, q } = atCrown();
    g.flags.cr_entry = 'contract';
    talk('d_cr_pell', g, q, ['What would the house pay for the Chair', '(Take the vial.)']);
    expect(countItem(g.pc.inventory, 'k_cr_vial')).toBe(1);
    g.pc.sheet.skillBought.stealth = 90;
    talk('d_cr_cup', g, q, ['(Tip the vial into the cup.)', '(Walk away from the table.)']);
    expect(g.flags.cr_celestine_dead).toBe(true);
    expect(g.flags.cr_chair).toBe('ashby');
    expect(g.world.quests.q_cr_masque.stage).toBe('mourning');
    expect(g.flags.ks_vane).toBe('broken');
    expect(g.world.news.some((n) => n.tag === 'cr_vane_dead')).toBe(true);
    expect(talk('d_cr_honora', g, q, []).view()?.text).toContain('I did not ask');
  });

  it('the studio: the renderer had you already; hung in the hall, the houses court a designate', () => {
    const a = atCrown();
    a.q.questStart('q_cr_studio');
    a.g.pc.inventory.tolls = 100;
    addItem(a.g.pc.inventory, makeItem('k_photo'));
    talk('d_cr_halden', a.g, a.q, ['Render me. (50 Tolls)', '(Hold it beside the photograph.)', '(Keep the print.)']);
    expect(countItem(a.g.pc.inventory, 'k_cr_render')).toBe(1);
    expect(a.g.pc.inventory.tolls).toBe(50);
    expect(a.g.world.leads.l_studio_render).toBe(true);
    expect(a.g.world.leads.l_photo_grain).toBe(true);
    expect(a.g.flags.cr_render).toBe('kept');
    expect(a.g.world.quests.q_cr_studio.status).toBe('done');
    expect(a.g.world.quests.q_cr_studio.stage).toBe('print');
    const b = atCrown();
    b.q.questStart('q_cr_studio');
    b.g.flags.cr_entry = 'chit'; b.g.pc.inventory.tolls = 60;
    talk('d_cr_halden', b.g, b.q, ['Render me. (50 Tolls)', 'Hang it.', 'That\'s all.']);
    expect(b.g.flags.cr_render).toBe('hung');
    expect(b.g.world.knowledge.cr_magistrate_known).toBe(true);
    talk('d_cr_celestine', b.g, b.q, ['Houses take clients. Take me.', 'That\'s all.']);
    expect(b.g.world.membership.tenured?.rank).toBe('client');
    expect(b.g.flags.cr_client).toBe('vane');
    const c = atCrown();
    c.q.questStart('q_cr_studio');
    addItem(c.g.pc.inventory, makeItem('k_photo'));
    talk('d_cr_halden', c.g, c.q, ['(Show him the photograph.)', 'That\'s all.']);
    expect(c.g.world.knowledge.cr_halden_photo).toBe(true);
    expect(c.g.world.quests.q_cr_studio.stage).toBe('shown');
  });
});
