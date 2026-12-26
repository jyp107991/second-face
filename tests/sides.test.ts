import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS, QUESTS } from '../src/content';
import { GLASS_LAYS, GLASS_SIDE_DIALOGUES } from '../src/content/dialogue/side_glass';
import { HOME_LAYS, HOME_SIDE_DIALOGUES } from '../src/content/dialogue/side_home';
import { LINE_LAYS, LINE_SIDE_DIALOGUES } from '../src/content/dialogue/side_line';
import { PLANK_LAYS, PLANK_SIDE_DIALOGUES } from '../src/content/dialogue/side_plank';
import { POST_LAYS, POST_SIDE_DIALOGUES } from '../src/content/dialogue/side_post';
import { SALLOW_LAYS, SALLOW_SIDE_DIALOGUES } from '../src/content/dialogue/side_sallow';
import { SHORE_LAYS, SHORE_SIDE_DIALOGUES } from '../src/content/dialogue/side_shore';
import { TEETH_LAYS, TEETH_SIDE_DIALOGUES } from '../src/content/dialogue/side_teeth';
import { WET_LAYS, WET_SIDE_DIALOGUES } from '../src/content/dialogue/side_wet';
import { SIDE_QUESTS } from '../src/content/quests/sides';
import { newGameState } from '../src/engine/core/state';
import { DialogueRunner } from '../src/engine/dialogue/dialogue';
import { QuestEngine } from '../src/engine/quest/quest';
import { apply, test as cond, type Effect } from '../src/engine/world/logic';

/**
 * The side quests of the road's second half, each walked to every one of its ends as a player walks it: from the person who
 * asks, by what is said to people who are standing there to be spoken to, to a journal that closes. The last test holds the
 * list complete: an end nobody walks to here fails it.
 */

type G = ReturnType<typeof newGameState>;
interface Play { g: G; q: QuestEngine }
const reached = new Set<string>();

function start(opts: { skill?: number; tolls?: number; flags?: Record<string, string | boolean>; party?: string[] } = {}): Play {
  const g = newGameState('c9', 0, 0);
  g.minutes = 200 * 1440 + 600;
  Object.assign(g.flags, { ch1_done: true }, opts.flags ?? {});
  g.pc.inventory.tolls = opts.tolls ?? 900;
  const s = opts.skill ?? 100;
  g.pc.sheet.skillBought = Object.fromEntries(['speech', 'barter', 'medicine', 'mechanics', 'science', 'survival', 'stealth', 'security', 'firearms', 'melee', 'explosives'].map((k) => [k, s])) as never;
  const q = new QuestEngine(QUESTS, g);
  for (const p of opts.party ?? []) apply([{ join: p } as Effect], g);
  return { g, q };
}

/** Speak to whoever or whatever holds this tree on this map, which has to be there now, and say these things in order. */
function say(p: Play, map: string, tree: string, ...picks: string[]): DialogueRunner {
  p.g.locationId = map;
  const m = MAPS[map];
  const here = Object.values(m.talk ?? {}).some((t) => t.dialogue === tree)
    || (m.npcs ?? []).some((n) => (n.dialogue ?? NPCS[n.def].dialogue) === tree && (!n.if || cond(n.if, p.g)));
  if (!here) throw new Error(`${tree} is nobody to speak to at ${map}`);
  return words(p, tree, ...picks);
}
function words(p: Play, tree: string, ...picks: string[]): DialogueRunner {
  const r = new DialogueRunner(DIALOGUES[tree], p.g, p.q);
  r.view();
  p.q.update();
  for (const pick of picks) {
    const v = r.view();
    if (!v) throw new Error(`${tree}: ended before "${pick}"`);
    const o = v.options.find((x) => x.text.includes(pick) && !x.locked);
    if (!o) throw new Error(`${tree}/${r.node}: no option "${pick}" in [${v.options.map((x) => x.text + (x.locked ? ' (locked)' : '')).join(' | ')}]`);
    r.choose(o.id);
    r.view();
    p.q.update();
  }
  return r;
}
function ends(p: Play, quest: string, stage: string) {
  expect(p.g.world.quests[quest]?.status, `${quest} closes`).toBe('done');
  expect(p.g.world.quests[quest]?.stage).toBe(stage);
  reached.add(`${quest}/${stage}`);
}
const sees = (map: string, tree: string, p: Play) => say(p, map, tree).view()!.text;

describe('the Northern Wet', () => {
  const round = (p: Play) => {
    say(p, 'nw_sawtown', 'd_sq_marthe', 'What are the sticks', 'What have they got', 'Something else', "I'll ask round", '(Go round');
    say(p, 'nw_sawtown', 'd_sq_row', 'Knock at the end house', '(Out', 'ash heap', '(Put the board end');
    say(p, 'nw_sawtown', 'd_nw_berit', 'Does the Row drink');
    say(p, 'nw_sawtown', 'd_sq_marthe', "It's what they burn", '(Stand the last one', '(Go and find him');
    expect(p.g.world.quests.q_nw_houses.stage).toBe('fires');
  };
  it('Warm Houses: told, owned, and the two quiet ways', () => {
    let p = start(); round(p);
    say(p, 'nw_sawtown', 'd_sq_halvard', 'What happens if you', 'And round', 'So what are we', 'Ring the mill bell', '(Wait and see', '(Leave the mill');
    ends(p, 'q_nw_houses', 'told');
    expect(sees('nw_sawtown', 'd_sq_halvard', p)).toMatch(/dark and cold/);

    p = start(); round(p);
    say(p, 'nw_sawtown', 'd_sq_halvard', 'How long have you known', 'You tested', '(Show him the stamp', '(Give him', 'So what are we', 'Not me. You', '(Wait for him', '(Take the tin');
    ends(p, 'q_nw_houses', 'owned');

    p = start({ skill: 0 }); round(p);
    // (nobody is talked into it by somebody who cannot talk; the way on stays open)
    say(p, 'nw_sawtown', 'd_sq_halvard', 'So what are we', 'Not me. You', '(Think of something else', "I'll buy the Row dry wood", '(Ask him about', '(Watch the lamp');
    ends(p, 'q_nw_houses', 'quiet');
    expect(p.g.pc.inventory.tolls).toBe(780);
    expect(sees('nw_landing', 'd_nw_bao', p)).toBeTruthy();
    say(p, 'nw_landing', 'd_nw_bao', 'Those board ends');
    expect(cond({ knows: 'sq_bao_told' }, p.g)).toBe(true);

    p = start({ tolls: 0 }); round(p);
    say(p, 'nw_sawtown', 'd_sq_halvard', 'So what are we', "The west shed isn't guarded", '(Ask him about', '(Watch the lamp');
    ends(p, 'q_nw_houses', 'quiet');
  });

  const asked = (p: Play) => say(p, 'nw_landing', 'd_sq_keren', 'Waiting for what', 'Something else', "I'll ask your questions", '(Start with him');
  const body = (p: Play) => say(p, 'nw_landing', 'd_sq_body', '(His feet', '(Go on', '(His hands', '(Go on', '(The rope', '(Keep a yard', '(His pockets', '(Go on', '(Cover him');
  const dube = (p: Play) => {
    say(p, 'nw_landing', 'd_nw_bao', 'You found Jory', 'Something else', 'bread, for six');
    say(p, 'nw_landing', 'd_sq_lindani', '(Put your own bread', 'Tell me about Thursday', 'But not this', 'What did he shout', 'I have to say how', "don't be here when I say it", '(Let him go');
  };
  const verdict = (p: Play, ...picks: string[]) => { say(p, 'nw_landing', 'd_nw_pryce', "I'm ready to say"); return words(p, 'd_sq_verdict', ...picks); };
  it("Penhallow's Last Tow: drink (knowing, and not), the hawser, and the whole of it", () => {
    let p = start(); asked(p); body(p);
    verdict(p, "He'd been drinking", '(Leave the barge');
    ends(p, 'q_nw_inquest', 'drink_blind');
    expect(() => say(p, 'nw_landing', 'd_sq_keren')).toThrow();

    p = start(); asked(p); body(p); dube(p);
    say(p, 'nw_landing', 'd_sq_keren', 'tell her where he went', '(Leave her');
    verdict(p, "He'd been drinking", '(Go out', '(Take the rope');
    ends(p, 'q_nw_inquest', 'drink');
    expect(sees('nw_landing', 'd_sq_keren', p)).toMatch(/Six loaves/);

    p = start(); asked(p); body(p);
    verdict(p, "The guild's rope killed him", '(Go out');
    ends(p, 'q_nw_inquest', 'hawser');

    p = start({ skill: 0 }); asked(p); body(p); dube(p);
    verdict(p, "The guild's rope killed him", '(Take the rope back', 'He went in after a man', '(See what', '(Leave them');
    ends(p, 'q_nw_inquest', 'truth');
    expect(sees('nw_landing', 'd_nw_bao', p)).toBeTruthy();
  });
});

describe('the Rail Corridor', () => {
  const asked = (p: Play) => say(p, 'rc_yard', 'd_sq_perrine', 'I can count', 'And who else', "I'll find out", '(Go and ask');
  const found = (p: Play) => {
    asked(p);
    say(p, 'rc_yard', 'd_rc_jide', "You're in the Winter Shares");
    say(p, 'rc_halt_e', 'd_rc_gerrit', 'You had your Winter Shares out');
    say(p, 'rc_yard', 'd_sq_perrine', 'Nobody is robbing you');
    expect(p.g.world.quests.q_rc_shares.stage).toBe('short');
  };
  it('Winter Shares: shared, filled, sold, chalked up, left', () => {
    let p = start({ skill: 0 }); found(p);
    say(p, 'rc_yard', 'd_rc_jide', 'The Shares are short');
    say(p, 'rc_fourways', 'd_rc_nuno', 'Perrine Vauclair takes', 'Something else', 'The Shares are short');
    say(p, 'rc_yard', 'd_sq_perrine', 'forty-two in the hundred', '(Help her', '(Take the cap');
    ends(p, 'q_rc_shares', 'shared');
    expect(sees('rc_yard', 'd_rc_jide', p)).toMatch(/Tuesday's guard/);

    p = start({ skill: 0 }); found(p);
    say(p, 'rc_yard', 'd_sq_perrine', 'talk them into the same loss', '(Not like that', '(Put 660 Tolls', '(Leave her');
    ends(p, 'q_rc_shares', 'filled');
    expect(p.g.pc.inventory.tolls).toBe(240);

    p = start({ tolls: 0 }); asked(p);
    say(p, 'rc_yard', 'd_sq_perrine', 'Let me read the book', '(Close the book', 'Nobody is robbing you', '(Sit with her', 'Sell the book', "(Take the factor's");
    ends(p, 'q_rc_shares', 'guild');

    p = start(); found(p);
    say(p, 'rc_yard', 'd_sq_perrine', 'chalk it on the yard board', '(Go over', '(Take it');
    ends(p, 'q_rc_shares', 'run');
    expect(() => say(p, 'rc_yard', 'd_sq_perrine')).toThrow();
    expect(sees('rc_halt_e', 'd_sq_perrine', p)).toMatch(/clothes pegs/);

    p = start(); found(p);
    say(p, 'rc_yard', 'd_sq_perrine', "That's all I came to say", '(Drink the tea');
    ends(p, 'q_rc_shares', 'left');
  });

  const dug = (p: Play) => {
    say(p, 'rc_halt_w', 'd_rc_eamon', 'What does a line-keeper', 'Something else', "Something's wrong", 'And you lifted it', '(Go and look');
    say(p, 'rc_halt_w', 'd_sq_ballast', '(Look at their boots', '(Go on', 'round their necks', '(Take the cord', 'how they died', '(Go on', '(Peg the');
    say(p, 'rc_fourways', 'd_rc_halina', '(Show her the checks', 'And did you', '(Take the book');
    say(p, 'rc_halt_e', 'd_rc_gerrit', 'West Halt. Number Two', 'Who fired');
  };
  it('Number Two Road: named (well and badly), buried, blamed', () => {
    let p = start(); dug(p);
    say(p, 'rc_fourways', 'd_rc_nuno', 'No. 24', '(Leave the tag');
    say(p, 'rc_halt_w', 'd_rc_eamon', 'I know who they are', 'Call the halt out', '(Close the book', '(Leave him');
    ends(p, 'q_rc_ballast', 'named');
    expect(p.g.flags.sq_halt_split).toBeFalsy();
    expect(sees('rc_fourways', 'd_rc_nuno', p)).toMatch(/that's my father/);

    p = start({ skill: 0 }); dug(p);
    say(p, 'rc_halt_w', 'd_rc_eamon', 'I know who they are', 'Call the halt out', '(Close the book', '(Leave him');
    ends(p, 'q_rc_ballast', 'named');
    expect(p.g.flags.sq_halt_split).toBe(true);

    p = start(); dug(p);
    say(p, 'rc_halt_w', 'd_rc_eamon', 'I know who they are', 'Bury them properly', '(Walk back');
    ends(p, 'q_rc_ballast', 'quiet');

    p = start(); dug(p);
    say(p, 'rc_halt_w', 'd_rc_eamon', 'I know who they are', "The bullets have the guild's", '(Leave them');
    ends(p, 'q_rc_ballast', 'guild');
  });
});

describe('the Drowned Shore', () => {
  const asked = (p: Play) => {
    say(p, 'ds_stilts', 'd_ds_mele', 'What are you listening for', 'You want it up', '(Go and ask who');
    say(p, 'ds_stilts', 'd_ds_ade', "There's a bell down there", "I'll leave the Mayor");
  };
  const lift = (p: Play, way: string, ...scene: string[]) => {
    say(p, 'ds_stilts', 'd_ds_mele', "I've found a way", way);
    words(p, 'd_sq_lift', ...scene, '(Tow it to the Jesty', '(Mele has got hold', '(Hold on', '(Sit down on the jetty');
    expect(p.g.world.quests.q_ds_bell.stage).toBe('up');
  };
  it("Port Ellery's Bell: by tide, by drums, by barge; kept, shared, told", () => {
    let p = start(); asked(p);
    say(p, 'ds_stilts', 'd_ds_oona', 'Lend me every boat', 'For the fog', 'Something else');
    lift(p, 'The moon.', '(Wait for it');
    words(p, 'd_sq_lift', "I noticed you didn't touch", '(Leave them bickering');
    ends(p, 'q_ds_bell', 'kept');
    expect(sees('ds_stilts', 'd_ds_mele', p)).toMatch(/Boots/);

    p = start({ skill: 0 }); asked(p);
    say(p, 'ds_rigs', 'd_ds_leila', 'Could Hum lift');
    lift(p, 'The Rigs.', '(Watch the water');
    // (nobody is talked round who has not asked the girl)
    words(p, 'd_sq_lift', "That's one good pilot", '(Go and ask the girl');
    Object.assign(p.g.pc.sheet.skillBought, { speech: 30 });
    say(p, 'ds_stilts', 'd_sq_corrie', 'You work the boat', 'Something else', 'You keep telling her', 'Something else', 'Could you take the boat');
    say(p, 'ds_stilts', 'd_ds_mele', '(Sit down on the jetty with her again');
    words(p, 'd_sq_lift', "That's one good pilot", '(Go with them', '(Leave the ink');
    ends(p, 'q_ds_bell', 'two');
    expect(sees('ds_rigs', 'd_ds_leila', p)).toMatch(/gave' it me|gave it me/);

    p = start(); asked(p);
    lift(p, 'Money.');
    words(p, 'd_sq_lift', '(Sit there a bit', '(Say something', '(Tell Oona Brack', '(Somebody has to take', '(Go down');
    ends(p, 'q_ds_bell', 'book');
    expect(sees('ds_stilts', 'd_ds_ade', p)).toMatch(/hat shop/);
  });

  const names = (p: Play) => {
    say(p, 'ds_rigs', 'd_sq_ondine', 'What names', 'how do you hear her', 'Something else', 'You look worried', "I'll find out where", '(Keep the drawing');
    say(p, 'hs_skirts', 'd_hs_rosa', 'a boy called Finch', '(Tell him that somebody', 'Why do you want to know', '(Put it somewhere');
    say(p, 'ds_rigs', 'd_sq_ondine', 'He had his birthday', '(Let her have a minute');
    say(p, 'ds_rigs', 'd_ds_leila', 'The thing behind her ear');
    expect(p.g.world.quests.q_ds_ear.stage).toBe('halves');
  };
  it('Goodnight, Tray Nine: dark, turned, returned, and the Rigs emptied', () => {
    let p = start(); names(p);
    say(p, 'ds_rigs', 'd_sq_ondine', 'About those two halves', 'Leila can cut both', '(Leave them the quiet', '(Take it. Go down');
    ends(p, 'q_ds_ear', 'dark');
    expect(sees('hs_skirts', 'd_hs_rosa', p)).toMatch(/ten to six/);

    p = start({ skill: 0 }); names(p);
    say(p, 'ds_rigs', 'd_sq_ondine', 'About those two halves', '(Open it up yourself', '(Put the back on', 'Give it back to them', '(Do it.', '(Climb down');
    ends(p, 'q_ds_ear', 'returned');

    p = start({ skill: 60 }); names(p);
    say(p, 'ds_rigs', 'd_ds_leila', 'Show me which wire');
    say(p, 'ds_rigs', 'd_sq_ondine', 'About those two halves', '(Open it up yourself', "you'd better write it down", 'They can', '(Take it. Go down');
    ends(p, 'q_ds_ear', 'turned');

    p = start(); names(p);
    p.g.flags.ds_hamid = 'left'; p.q.update();
    expect(p.g.world.quests.q_ds_ear.stage).toBe('gone');
    expect(p.g.world.quests.q_ds_ear.status).toBe('failed');
    reached.add('q_ds_ear/gone');
  });
});

describe('the Ashlands', () => {
  const office = (p: Play) => {
    say(p, 'an_spindle', 'd_sq_sabela', 'Whose are they', 'Something else', "What's the matter", "I'll find out where", '(Go and find');
    say(p, 'an_spindle', 'd_sq_tolly', 'Early for what', 'Who\'s Rose', 'Do the others', '(Think');
    say(p, 'an_spindle', 'd_sq_office', "I'm a visitor", 'How disappointing', 'call the register', '(Thank her', 'in charge', 'waiting for them', '(Say nothing', 'How many dinners', 'Four years', 'about Rose Abbott', 'why do you serve', '(Think about it', 'take new children', '(Look at the box');
    expect(p.g.world.quests.q_an_register.stage).toBe('office');
  };
  const told = (p: Play) => {
    say(p, 'an_spindle', 'd_sq_office', '(Open the drawer', '(Shut', 'I can give you the reason', 'Not today', '(Leave it', 'I can give you the reason', 'They were on the road', '(Go out into');
    expect(p.g.world.quests.q_an_register.stage).toBe('head');
  };
  it('Present: a school under either teacher, thirty-one names, and the store broken or given', () => {
    let p = start(); office(p); told(p);
    say(p, 'an_spindle', 'd_an_parveen', 'The school wants a teacher', "Matei's two", '(Go in ahead');
    say(p, 'an_spindle', 'd_sq_office', 'called Parveen Rao', '(Watch the shutter', '(Leave them');
    ends(p, 'q_an_register', 'school');
    expect(sees('an_spindle', 'd_an_parveen', p)).toMatch(/strapped to her forearm/);
    expect(sees('drywells', 'd_dw_wick', p)).toMatch(/going to school/);

    p = start({ skill: 0 }); office(p); told(p);
    say(p, 'an_spindle', 'd_an_parveen', 'The school wants a teacher', "Matei's two", '(Go away, very');
    expect(cond({ knows: 'sq_parveen_yes' }, p.g)).toBe(true);

    p = start(); office(p); told(p);
    say(p, 'an_spindle', 'd_sq_sabela', "It's the wall that feeds", 'Something else', 'Could you teach them', 'Something else', "That's all");
    say(p, 'an_spindle', 'd_sq_office', 'called Sabela Quintero', '(Watch the shutter', '(Leave them');
    ends(p, 'q_an_register', 'school');
    expect(sees('an_spindle', 'd_sq_sabela', p)).toMatch(/comes after Z/);

    p = start(); office(p);
    say(p, 'an_spindle', 'd_sq_office', 'Suppose the others came back', '(Go and teach', '(Thirty-one dinners', '(Hand in');
    ends(p, 'q_an_register', 'rose');
    expect(sees('an_spindle', 'd_sq_sabela', p)).toMatch(/Edith Yarrow/);

    p = start(); office(p);
    say(p, 'an_spindle', 'd_an_hester', 'Understood', "what's behind that shutter", '(Leave her');
    say(p, 'an_spindle', 'd_sq_office', '(Fetch a bar', '(Break it open', '(Take your share', '(Pack up');
    ends(p, 'q_an_register', 'store');
    expect(sees('an_spindle', 'd_sq_office', p)).toMatch(/one runner/);

    p = start(); office(p); told(p);
    say(p, 'an_spindle', 'd_sq_office', "Open the store, Miss", '(Take your share', '(Pack up');
    ends(p, 'q_an_register', 'store');
    expect(sees('an_spindle', 'd_sq_office', p)).toMatch(/swept clean/);
  });

  const writ = (p: Play) => {
    say(p, 'an_spindle', 'd_sq_garnet', 'What document', "I'll go and talk", '(Go in to');
    say(p, 'an_spindle', 'd_an_radu', 'A tame hound', 'Something else', 'a writ for Pidge', 'Give me till');
  };
  it("Twenty-Eight Years' Keep: billed, walked, called and then walked, bought, fought", () => {
    let p = start(); writ(p);
    say(p, 'an_spindle', 'd_sq_garnet', 'Who are you', 'Something else', 'one old hound', 'Something else', '(Read the writ', 'Something else', "That's all");
    say(p, 'an_spindle', 'd_an_radu', 'What has she cost', 'Hester writes');
    say(p, 'an_spindle', 'd_an_hester', 'Understood', 'copy out everything', '(Rule the columns');
    say(p, 'an_spindle', 'd_sq_garnet', "twenty-eight years' keep", 'In full', '(Take her in', '(Leave them');
    ends(p, 'q_an_keep', 'bill');
    expect(sees('an_spindle', 'd_an_radu', p)).toMatch(/ABANDONED TO THE KEEPER/);
    say(p, 'hs_skirts', 'd_hs_mercy');
    p.g.flags.hs_mercy_met = true;
    expect(sees('hs_skirts', 'd_hs_mercy', p)).toMatch(/two years on my paper/);
    expect(() => say(p, 'an_spindle', 'd_sq_garnet')).toThrow(/nobody to speak to/);

    p = start(); writ(p);
    say(p, 'an_spindle', 'd_an_radu', 'She knows feet', '(Watch her');
    say(p, 'an_spindle', 'd_sq_garnet', 'Whose is she', 'Blow it', "Don't call her", '(See what', '(Go on in');
    ends(p, 'q_an_keep', 'walk');

    p = start(); writ(p);
    say(p, 'an_spindle', 'd_sq_garnet', 'Whose is she', 'Blow it', 'Call her, Radu', 'She knows feet', '(See what', '(Go on in');
    ends(p, 'q_an_keep', 'walk');

    p = start(); writ(p);
    say(p, 'an_spindle', 'd_sq_garnet', 'one old hound', 'Something else', 'What would you sell', '(Count out 400', '(Leave them');
    ends(p, 'q_an_keep', 'bought');
    expect(p.g.pc.inventory.tolls).toBe(510);

    p = start(); writ(p);
    say(p, 'an_spindle', 'd_sq_garnet', "You're not going in there");
    ends(p, 'q_an_keep', 'fight');
    expect(cond(NPCS.npc_sq_11.hostileIf!, p.g)).toBe(true);
  });
});

describe('the Teeth', () => {
  const found = (p: Play) => {
    say(p, 'tm_pit', 'd_sq_lubna', 'What are you counting', 'Something else', 'Why do you keep', "I'll look at it", 'find out', 'Is that all of it', '(Send the cage', '(Think about how');
    expect(p.g.world.quests.q_tm_rope.stage).toBe('load');
  };
  it('Till Sunday: said and turned (asked well, and not), swapped, bought, cut', () => {
    let p = start(); found(p);
    say(p, 'tm_pit', 'd_tm_cage', '(Look under the boards', '(Put the boards');
    say(p, 'tm_pit', 'd_sq_emrys', 'different since the thaw', 'Does Gaspard know', '(Leave him to find');
    say(p, 'tm_pit', 'd_sq_lubna', "You've seen one go", '(Give her back');
    say(p, 'tm_pit', 'd_tm_gaspard', 'eleven in a foot', '(Say nothing. Wait', '(Leave him');
    say(p, 'tm_pit', 'd_sq_lubna', 'Somebody asked you to pass it', 'Something else');
    say(p, 'tm_pit', 'd_tm_gaspard', "You've said that before", 'Go and say it', '(Take hold of', '(Go and find some');
    ends(p, 'q_tm_rope', 'turned');
    expect(sees('rc_halt_e', 'd_rc_kofi', p)).toMatch(/SUNDAY/);

    p = start({ skill: 0 }); found(p);
    say(p, 'tm_pit', 'd_sq_emrys', 'different since the thaw', '(Go and look');
    say(p, 'tm_pit', 'd_tm_cage', '(Look under the boards', '(Put the boards');
    say(p, 'tm_pit', 'd_sq_emrys', 'different since the thaw', 'Does Gaspard know');
    say(p, 'tm_pit', 'd_sq_lubna', "You've seen one go", '(Give her back');
    say(p, 'tm_pit', 'd_tm_gaspard', 'eleven in a foot', '(Go and find Lubna');
    say(p, 'tm_pit', 'd_tm_gaspard', "You've said that before", 'Go and say it', '(Get out of', '(Take hold of', '(Go and find some');
    ends(p, 'q_tm_rope', 'turned');

    p = start(); found(p);
    say(p, 'tm_pit', 'd_sq_lubna', 'What will it take', 'Swap them', '(Do it', '(Go and get warm');
    ends(p, 'q_tm_rope', 'swapped');
    p.g.minutes = 300 * 1440 + 600;
    expect(sees('tm_pit', 'd_tm_bucket', p)).toMatch(/IF YOU MUST/);
    expect(sees('rc_halt_e', 'd_rc_kofi', p)).toMatch(/moved his stall/);

    p = start(); found(p);
    say(p, 'tm_pit', 'd_sq_lubna', 'What will it take', '(Put four hundred', '(Push it across', '(Leave her with it');
    ends(p, 'q_tm_rope', 'bought');

    p = start(); found(p);
    say(p, 'tm_pit', 'd_sq_lubna', 'What will it take', '(Say nothing. Think', '(Do it tonight', '(Watch the bucket');
    ends(p, 'q_tm_rope', 'cut');
    expect(() => say(p, 'tm_pit', 'd_sq_lubna')).toThrow(/nobody to speak to/);
    expect(sees('rc_halt_e', 'd_rc_kofi', p)).toMatch(/Three in a foot/);
  });
});

describe('the Sallow, once the road has turned home', () => {
  const HOME = { a3_open: true };
  const nine = (p: Play) => {
    say(p, 'tollhouse', 'd_sq_iskra', "happened to the money", "ask the clerk", '(Go in');
    say(p, 'tollhouse', 'd_th_clerk', 'four thousand Tolls', 'Something else', 'written to Ninebridge', 'Something else');
  };
  const read = (p: Play) => {
    nine(p);
    say(p, 'tollhouse', 'd_th_caravan', 'Post 6', 'Something else');
    say(p, 'tollhouse', 'd_th_clerk', 'Somebody wrote back', "You've stopped writing", 'They\'d better hear');
    expect(p.g.world.quests.q_a3_pay.stage).toBe('letter');
  };
  it('Nine Weeks: theirs, an order, burnt, fought (and stood aside, and talked down)', () => {
    let p = start({ flags: HOME }); read(p);
    words(p, 'd_sq_muster', '(Read it out', '(Look at the clerk', 'So what are you', "Then it's yours", '(Help her', '(Walk out');
    ends(p, 'q_a3_pay', 'theirs');
    expect(sees('shale', 'd_sh_ruth', p)).toMatch(/ONE TOLL/);
    expect(sees('tollhouse', 'd_th_sergeant', p)).toMatch(/Sergeant Brecht|by what/);

    p = start({ flags: HOME }); read(p);
    words(p, 'd_sq_muster', '(Put it back');
    say(p, 'tollhouse', 'd_th_clerk', 'Call them all');
    words(p, 'd_sq_muster', '(Read it out', '(Look at the clerk', 'So what are you', "You've got the paper", '(Go and listen', '(Mind how');
    ends(p, 'q_a3_pay', 'order');
    expect(sees('tollhouse', 'd_th_clerk', p)).toMatch(/acknowledgement/);

    p = start({ flags: HOME }); read(p);
    words(p, 'd_sq_muster', '(Look at the brazier', '(No. Fold', '(Look at the brazier', '(Drop it in', '(Walk out');
    ends(p, 'q_a3_pay', 'burnt');
    expect(sees('tollhouse', 'd_sq_iskra', p)).toMatch(/Eleven weeks/);

    for (const how of ['aside', 'talk']) {
      p = start({ flags: HOME }); nine(p);
      say(p, 'tollhouse', 'd_sq_iskra', "there isn't a reason", 'in the doorway', how === 'aside' ? '(Get out of' : "He'll count it out", '(Let him count', '(Take the envelope');
      const r = words(p, 'd_sq_muster');
      expect(r.view()!.options.map((o) => o.text).join()).not.toMatch(/brazier/);
      words(p, 'd_sq_muster', '(Read it out', '(Look at the clerk', 'So what are you', "You've got the paper", '(Go and listen');
      expect(words(p, 'd_sq_muster').view()!.text).toBeTruthy();
      ends(p, 'q_a3_pay', 'order');
    }

    p = start({ flags: HOME, skill: 0 }); nine(p);
    say(p, 'tollhouse', 'd_sq_iskra', "there isn't a reason", 'in the doorway', "He'll count it out", "(Don't move out");
    ends(p, 'q_a3_pay', 'fight');
    expect(p.g.flags.a3_pay_fight).toBe(true);
    expect(sees('shale', 'd_sh_ruth', p)).toMatch(/Three of theirs/);
  });
  const days = (p: Play) => {
    say(p, 'wheel', 'd_wh_tulla', 'on this pan a while', 'say something stupid', '(Go and find');
    say(p, 'wheel', 'd_wh_mirren', "isn't close", 'Something else');
    say(p, 'wheel', 'd_sq_zuri', '(Leave her');
    say(p, 'wheel', 'd_wh_sefa', '(Sit down by', 'glad to be here');
  };
  const told = (p: Play) => { say(p, 'wheel', 'd_wh_sefa', 'How many days', 'anything you ask', 'They already know', '(Give her your arm'); };
  it('Four Days: led by the mare, handed on (to either), and kept with a cord', () => {
    let p = start({ flags: HOME }); days(p);
    say(p, 'wheel', 'd_wh_mirren', 'horses know the way', 'Something else', 'Put the old mare');
    words(p, 'd_sq_fire', '(Walk behind', '(Let them go');
    ends(p, 'q_a3_days', 'led');
    expect(sees('wheel', 'd_wh_mirren', p)).toMatch(/Teaching/);

    for (const [who, then] of [['Mirren.', /dread/], ['Bisi.', /Not behind her/]] as const) {
      p = start({ flags: HOME }); days(p); told(p);
      words(p, 'd_sq_fire', '(Look at the stick', who, '(Walk with');
      ends(p, 'q_a3_days', 'passed');
      expect(sees('wheel', 'd_wh_mirren', p)).toMatch(then);
      expect(sees('wheel', 'd_wh_sefa', p)).toMatch(/You coughed/);
    }

    p = start({ flags: HOME }); days(p); told(p);
    words(p, 'd_sq_fire', 'to hand it on', '(Wait for', '(Go on');
    ends(p, 'q_a3_days', 'cord');
    expect(sees('wheel', 'd_sq_zuri', p)).toMatch(/She said Zuri/);
  });

  const row = (p: Play) => {
    say(p, 'windpumps', 'd_sq_lorna', 'one short', 'through the buffers', 'ran out of rail', "find you one", '(Hold tight');
    expect(p.g.world.quests.q_a3_forty.status).toBe('active');
  };
  it('All Change: the pump (asked for, taken, and heaved), the town by three voices, and each to a stop', () => {
    let p = start({ flags: HOME }); row(p);
    say(p, 'windpumps', 'd_sq_hollo', 'How many of you', 'Something else', "didn't ring", 'Something else', 'Is it a stop', 'Something else', 'Where would you');
    say(p, 'windpumps', 'd_sq_lorna', '(Walk down', "haven't counted the conductor", '(Let them have');
    say(p, 'windpumps', 'd_sq_thessaly', 'Is it dead', "That's Shale");
    say(p, 'windpumps', 'd_wp_marit', 'got company', 'Something else', 'seized for sixty', 'A quarter');
    say(p, 'shale', 'd_sh_dov', 'forty people sitting', 'What do I tell them', 'Right.');
    say(p, 'windpumps', 'd_sq_thessaly', 'Dov Reese says', '(Get out');
    words(p, 'd_sq_change', '(Wait till it', '(Get off here');
    ends(p, 'q_a3_forty', 'pump');
    expect(sees('shale', 'd_sh_dov', p)).toMatch(/hand's breadth\. To the line/);
    expect(sees('windpumps', 'd_sq_lorna', p)).toMatch(/One and forty/);

    p = start({ flags: { ...HOME, wp_pumps_freed: true } }); row(p);
    say(p, 'windpumps', 'd_sq_thessaly', 'Is it dead', "That's Shale", 'Shale can find out', '(Get out');
    words(p, 'd_sq_change', '(Wait till it', '(Get off here');
    ends(p, 'q_a3_forty', 'pump');
    expect(sees('shale', 'd_sh_pardo', p)).toMatch(/Three a measure/);
    expect(sees('windpumps', 'd_sq_lorna', p)).toMatch(/Set/);

    p = start({ flags: HOME, skill: 0 }); row(p);
    say(p, 'windpumps', 'd_sq_thessaly', 'Is it dead', "That's Shale", 'Shale can find out', '(Give the four', '(Get out');
    words(p, 'd_sq_change', '(Wait till it');
    ends(p, 'q_a3_forty', 'pump');

    const voice = { d_sh_dov: ['forty people sitting', 'What do I tell them'], d_sh_yusra: ['forty people came in'], d_sh_hollis: ['ride the Clover', 'wearing the same cap'], d_sh_nell: ['How many rooms'], d_sh_pardo: ['forty more to sell', '(Wait'] } as const;
    for (const [three, after] of [[['d_sh_dov', 'd_sh_hollis', 'd_sh_pardo'], /Hollis Crane/], [['d_sh_nell', 'd_sh_yusra', 'd_sh_dov'], /Nell Durrow/]] as const) {
      p = start({ flags: HOME }); row(p);
      say(p, 'shale', three[0], ...voice[three[0]]); say(p, 'shale', three[1], ...voice[three[1]]);
      expect(say(p, 'windpumps', 'd_sq_lorna').view()!.options.map((o) => o.text).join()).not.toMatch(/Shale will have you/);
      say(p, 'shale', three[2], ...voice[three[2]]);
      say(p, 'windpumps', 'd_sq_lorna', 'Shale will have you', 'All aboard');
      expect(words(p, 'd_sq_change', '(Look at the conductor').view()!.text).toMatch(after);
      ends(p, 'q_a3_forty', 'shale');
      expect(sees('shale', 'd_sq_lorna', p)).toMatch(/people who are home/);
      expect(() => say(p, 'windpumps', 'd_sq_lorna')).toThrow(/nobody to speak to/);
    }

    p = start({ flags: HOME }); row(p);
    say(p, 'shale', 'd_sh_ruth', 'cards on the board', 'Something else');
    say(p, 'windpumps', 'd_sq_lorna', 'forty cards', 'let them choose');
    words(p, 'd_sq_change', '(Hand him up', '(Wait for', '(Watch it');
    ends(p, 'q_a3_forty', 'stops');
    expect(sees('rc_halt_e', 'd_rc_kofi', p)).toMatch(/This is my stop/);
    expect(sees('shale', 'd_sq_hollo', p)).toMatch(/Ten minutes/);
  });

  const pegs = (p: Play) => {
    say(p, 'overpass', 'd_rd_perpetua', 'long table for', "I'm neither", '(Take the rest');
    say(p, 'overpass', 'd_sq_tansy', '(Hold the other', 'your father say', 'Something else', 'live in Shale', 'Something else');
    say(p, 'shale', 'd_sq_wenna', 'Ask it', 'find out', 'his coat', 'Something else', 'Not yet');
  };
  const layOut = (p: Play, ...picks: string[]) => { say(p, 'overpass', 'd_rd_perpetua', '(Lay out'); return words(p, 'd_sq_table', ...picks); };
  it('Who Sits by Whom: said (well, and only after everything), a chair, a lie, and the milestone', () => {
    let p = start({ flags: HOME }); pegs(p);
    expect(say(p, 'overpass', 'd_sq_hob').view()!.options.map((o) => o.text).join()).not.toMatch(/water cart|say it to her/);
    say(p, 'overpass', 'd_rd_perpetua', 'if he\'ll be there', 'Something else', 'do for their dead');
    say(p, 'overpass', 'd_sq_hob', 'would like you', 'Something else', 'water cart', '(Put his good', 'say it to her', "(Tell him you'll");
    layOut(p, '(Put HOB down', '(Watch her', '(Sit down', '(Sit down, then');
    ends(p, 'q_a3_table', 'told');
    expect(sees('shale', 'd_sq_wenna', p)).toMatch(/ladder/);

    // nobody much of a talker, and all of it found out
    p = start({ flags: HOME, skill: 0 }); pegs(p);
    say(p, 'shale', 'd_sq_lew', 'mind her sleeve', 'Something else', 'your father', 'Something else', 'You saw who', '(Let him go');
    say(p, 'shale', 'd_sq_wenna', "He won't be there", '(Go and tell them');
    say(p, 'overpass', 'd_sq_hob', 'water cart', '(Put his good', 'say it to her', 'Something else', 'Lew knows', 'Something else');
    say(p, 'overpass', 'd_sq_hob', 'say it to her', "(Tell him you'll");
    layOut(p, '(Put HOB down', '(Watch her', '(Sit down');
    ends(p, 'q_a3_table', 'told');

    p = start({ flags: HOME }); pegs(p);
    say(p, 'overpass', 'd_rd_perpetua', 'do for their dead');
    layOut(p, '(Set an empty chair', "(Watch who can't", '(Sit down');
    ends(p, 'q_a3_table', 'chair');
    expect(sees('overpass', 'd_sq_hob', p)).toMatch(/the salt/);

    p = start({ flags: HOME }); pegs(p);
    say(p, 'shale', 'd_sq_wenna', "He won't be there", '(Leave her');
    layOut(p, '(Put HOB back', '(Take it up', '(Yes', '(Look up');
    ends(p, 'q_a3_table', 'lie');
    expect(sees('shale', 'd_sq_wenna', p)).toMatch(/on the watch/);

    p = start({ flags: HOME }); pegs(p);
    say(p, 'shale', 'd_sq_lew', 'your father', 'Something else', 'You saw who');
    say(p, 'overpass', 'd_sq_tansy', '(Tell her.)', '(Wait till', '(Go and find');
    layOut(p, '(Pick up TANSY', '(Fill the jug', '(Go by');
    ends(p, 'q_a3_table', 'away');
    expect(sees('shale', 'd_sh_nell', p)).toMatch(/done my hair/);
    expect(() => say(p, 'shale', 'd_sq_lew')).toThrow(/nobody to speak to/);

    // guns drawn on the Dogs: there is nobody left to marry into, and the notebook says so
    p = start({ flags: HOME }); pegs(p); p.g.flags.rustdogs_hostile = true; p.q.update();
    expect(p.g.world.quests.q_a3_table).toMatchObject({ status: 'failed', stage: 'over' }); reached.add('q_a3_table/over');
  });

  const bag = (p: Play) => {
    say(p, 'shale', 'd_sh_ruth', 'stiff with mud', "see what he was carrying", '(Take it', 'What was he like', 'Something else', 'two years late', 'Something else', '(Sit down on the step');
    words(p, 'd_sq_satchel', '(Unfold the first', '(Put a stone', '(Unfold the second', '(Put a stone', '(Unfold the third', '(Put a stone', '(Unfold the last', '(Put a stone', '(Read the one about the mare', '(Put a stone', '(Fold them');
  };
  it('By Hand: each to its own (after the wrong one), read out (hers kept back, or not), and buried', () => {
    let p = start({ flags: HOME }); bag(p);
    say(p, 'orchard', 'd_or_petra', 'about the salt', 'Something else', 'about the two days', '(Leave her');
    expect(say(p, 'shale', 'd_sh_ruth').view()!.options.map((o) => o.text).join()).not.toMatch(/Read them out|Let him keep/);
    say(p, 'orchard', 'd_or_dun', 'about the salt', '(Leave him');
    say(p, 'wheel', 'd_wh_tulla', 'dying mare', 'Something else');
    say(p, 'wheel', 'd_wh_mirren', 'about the mare', '(Leave her');
    say(p, 'shale', 'd_sh_ruth', '(Give her the one in pencil', '(Give her a minute', "That's all of them", '(Mind the hook');
    ends(p, 'q_a3_letters', 'posted');
    expect(sees('wheel', 'd_wh_mirren', p)).toMatch(/fifth horse/);
    expect(sees('overpass', 'd_rd_perpetua', p)).toMatch(/a sack beside/);

    for (const [how, after] of [['(Read them three', /Caravan post, and you/], ['(Read them all four', /Ruth Avel is civil/]] as const) {
      p = start({ flags: HOME }); bag(p);
      say(p, 'shale', 'd_sh_ruth', 'Read them out', 'At eight');
      words(p, 'd_sq_aloud', how, how === '(Read them three' ? '(Stop reading' : '(Fold it up', '(Go and find Ruth', '(Stay till');
      ends(p, 'q_a3_letters', 'aloud');
      expect(sees('shale', 'd_sh_ruth', p)).toMatch(after);
    }

    for (const how of [['One of them', '(Hand her'], ['(Say nothing']]) {
      p = start({ flags: HOME }); bag(p);
      say(p, 'shale', 'd_sh_ruth', 'Let him keep them', '(Go with her');
      words(p, 'd_sq_ditch', ...how, '(Ride back');
      ends(p, 'q_a3_letters', 'buried');
      expect(sees('orchard', 'd_or_petra', p)).toMatch(/one for me/);
    }
  });
});

/** The conversations the side quests are made of: their own, and those they are laid into. */
const TREES = [...new Set([
  ...[WET_SIDE_DIALOGUES, LINE_SIDE_DIALOGUES, SHORE_SIDE_DIALOGUES, GLASS_SIDE_DIALOGUES, TEETH_SIDE_DIALOGUES, SALLOW_SIDE_DIALOGUES, HOME_SIDE_DIALOGUES, PLANK_SIDE_DIALOGUES, POST_SIDE_DIALOGUES].flat().map((d) => d.id),
  ...[WET_LAYS, LINE_LAYS, SHORE_LAYS, GLASS_LAYS, TEETH_LAYS, SALLOW_LAYS, HOME_LAYS, PLANK_LAYS, POST_LAYS].flat().map((l) => l.tree),
])];

/** Somebody who says anything to anyone in any order: nothing they can say or put off saying may lose them a quest or shut its ends. */
describe('no side quest can be lost by what is said, or put off', () => {
  const where = Object.fromEntries(TREES.map((t) => [t, Object.values(MAPS).filter((m) => Object.values(m.talk ?? {}).some((x) => x.dialogue === t) || (m.npcs ?? []).some((n) => (n.dialogue ?? NPCS[n.def]?.dialogue) === t))]));
  it.each(SIDE_QUESTS.map((q) => [q.id]))('%s', (id) => {
    const words = JSON.stringify(QUESTS[id]);
    // (the people of its own region: those whose words turn on what this quest turns on)
    const keys = [...new Set([id, ...[...words.matchAll(/"(?:flag|knows)":"([^"]+)"/g)].map((m) => m[1])])];
    const trees = TREES.filter((t) => keys.some((k) => JSON.stringify(DIALOGUES[t]).includes(`"${k}"`)));
    const stuck: string[] = [];
    for (let seed = 1; seed <= 24; seed++) {
      let s = seed * 7919; const rnd = (n: number) => { s = (s * 1103515245 + 12345) & 0x7fffffff; return (s >> 8) % n; };
      const p = start({ skill: seed % 2 ? 0 : 100, tolls: seed % 3 ? 900 : 0, flags: QUESTS[id].act === 'a3' ? { a3_open: true } : {} });
      const over = () => { const w = p.g.world.quests[id]; return !!w && w.status !== 'active'; };
      const queue: string[] = [];
      p.q = new QuestEngine(QUESTS, p.g, { event: (e, d) => { if (e === 'dialogue') queue.push((d as { tree: string }).tree); } });
      for (let n = 0; n < 1500 && !over(); n++) {
        let tree = queue.shift();
        if (!tree) {
          tree = trees[rnd(trees.length)];
          const here = where[tree].filter((m) => Object.values(m.talk ?? {}).some((x) => x.dialogue === tree) || (m.npcs ?? []).some((x) => (x.dialogue ?? NPCS[x.def]?.dialogue) === tree && (!x.if || cond(x.if, p.g))));
          if (!here.length) continue;
          p.g.locationId = here[rnd(here.length)].id;
        }
        p.g.minutes += 60 * rnd(9);
        const r = new DialogueRunner(DIALOGUES[tree], p.g, p.q);
        for (let k = 0; k < 40; k++) {
          const v = r.view(); p.q.update();
          const open = v?.options.filter((o) => !o.locked) ?? [];
          if (!v || !open.length) break;
          r.choose(open[rnd(open.length)].id); p.q.update();
        }
      }
      if (!over()) stuck.push(`seed ${seed}: ${JSON.stringify(p.g.world.quests[id] ?? 'never asked')}`);
    }
    expect(stuck).toEqual([]);
  });
});

it('every end of every side quest has been walked to', () => {
  const all = SIDE_QUESTS.flatMap((q) => Object.entries(q.stages).filter(([, s]) => s.end).map(([k]) => `${q.id}/${k}`));
  expect(all.filter((e) => !reached.has(e))).toEqual([]);
});
