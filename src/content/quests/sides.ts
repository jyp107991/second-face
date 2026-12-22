import { THREE_VOICES } from '../dialogue/side_home';
import type { QuestDef } from '../../engine/quest/quest';
import type { Cond } from '../../engine/world/logic';

/**
 * Side quests of the road's second half: the Northern Wet, the Rail Corridor, the Drowned Shore, the Teeth and the Ashlands
 * (Act 2 late), and the Sallow once Act 3 has opened. Every end is the player's choice, each costs something, and each is
 * seen or heard again somewhere else. Their words are in ../dialogue/side_*.ts. Story notes: story/P13_SIDES_SECRET.md.
 */

const F = (flag: string, eq?: string): Cond => (eq === undefined ? { flag } : { flag, eq });
const K = (knows: string): Cond => ({ knows });
const ANY = (...any: Cond[]): Cond => ({ any });
const ALL = (...all: Cond[]): Cond => ({ all });
const NOT = (c: Cond): Cond => ({ not: c });
const ends = (flag: string, ...v: string[]) => v.map((x) => ({ if: F(flag, x), stage: x }));

// ---------------------------------------------------------------- the Northern Wet

export const q_nw_houses: QuestDef = {
  id: 'q_nw_houses', title: 'Warm Houses', act: 'a2', start: 'sick', xp: 240,
  routes: [
    { id: 'told', kind: 'knowledge', label: 'Ring the mill bell and tell all of Sawtown' },
    { id: 'owned', kind: 'talk', label: 'Get the man who did it to say so himself, door by door', requires: { skill: 'speech', gte: 40 } },
    { id: 'quiet_paid', kind: 'barter', label: 'Buy good wood and change it over in the night' },
    { id: 'quiet', kind: 'stealth', label: 'Take good wood from the mill\'s own shed in the night' },
  ],
  stages: {
    sick: {
      journal: 'Marthe Rosvold, Sawtown\'s bonesetter, has a drawing of the town with forty-one splinters stuck in it, one for everybody whose feet have gone numb. Eleven houses have it and nineteen do not. No fever, and nobody has caught it from anybody. She has asked me to go round and find the one thing the well houses do that the sick ones don\'t.',
      objectives: [
        { id: 'row', text: 'Knock on the doors of the Row', done: ANY(K('sq_row_boards'), K('sq_ash_known')) },
        { id: 'well', text: 'Ask who drinks what, who eats what, and who is well: Dorit, Berit, the Ridge', done: ANY(K('sq_same_water'), K('sq_same_table'), K('sq_ridge_wood')) },
        { id: 'tell', text: 'Tell Marthe what the one thing is', done: K('sq_source_known') },
      ],
      next: [...ends('nw_houses', 'told', 'owned', 'quiet'), { if: K('sq_source_known'), stage: 'fires' }],
    },
    fires: {
      journal: 'It is the firewood. The Row burns old green boards that Halvard Nygaard, the head sawyer, gives away for nothing because the mill stopped giving its hands the dry wood it owes them. It is the kindest thing anybody in Sawtown does. Marthe\'s own stove was full of it.',
      objectives: [
        { id: 'halvard', text: 'Ask Halvard Nygaard about his boards, at the mill', done: F('sq_halvard_faced') },
        { id: 'end', text: 'Decide what the Row is told', done: F('nw_houses') },
      ],
      next: ends('nw_houses', 'told', 'owned', 'quiet'),
    },
    told: { journal: 'I rang the mill bell and told them. They buried the boards in the old cut and slept on the cookhouse floor. Nobody touched Halvard Nygaard and nobody spoke to him either.', end: 'done' },
    owned: { journal: 'Halvard went down the Row himself, eleven doors, and said it at each one. They kept him by six spoons to five. Then he took the mill\'s dry wood, which was owed them, and stacked it at their steps in daylight.', end: 'done' },
    quiet: { journal: 'We changed the Row\'s wood over in the night in our socks. They think it was the well. The old boards went down the river, to somebody else\'s stove.', end: 'done' },
  },
};

export const q_nw_inquest: QuestDef = {
  id: 'q_nw_inquest', title: 'Penhallow\'s Last Tow', act: 'a2', start: 'asked', xp: 240,
  routes: [
    { id: 'drink', kind: 'talk', label: 'Say it was drink, and the plank' },
    { id: 'hawser', kind: 'tech', label: 'Lay the guild\'s rotten hawser on the table', requires: { any: [{ skill: 'speech', gte: 35 }, { skill: 'mechanics', gte: 45 }] } },
    { id: 'truth', kind: 'knowledge', label: 'Find out where he went on Thursdays, and tell it' },
  ],
  stages: {
    asked: {
      journal: 'Low Landing has no warden. When somebody drowns and nobody saw, the river asks a stranger, and whatever the stranger says is what happened: it goes on the stone. Jory Penhallow, captain of the guild\'s tug, was found on Friday against the hulk\'s chain. His daughter Keren has asked me. She says she doesn\'t mind if it\'s bad, she only wants it to be so.',
      objectives: [
        { id: 'him', text: 'Look at Jory Penhallow, on the quay', done: F('sq_body_read') },
        { id: 'bao', text: 'Ask Bao Tran how he found him', done: K('sq_bao_said'), optional: true },
        { id: 'magda', text: 'Ask Magda Kowal, who couldn\'t stand him', done: K('sq_magda_rope'), optional: true },
        { id: 'hall', text: 'Look behind the machines in the campus hall', done: K('sq_route_known'), optional: true, hidden: true },
        { id: 'say', text: 'Tell Factor Pryce I am ready, and say how he died', at: { map: 'nw_landing', npc: 'npc_nw_13' }, done: F('nw_inquest') },
      ],
      next: [
        { if: ALL(F('nw_inquest', 'drink'), K('sq_route_known')), stage: 'drink' }, { if: F('nw_inquest', 'drink'), stage: 'drink_blind' },
        { if: F('nw_inquest', 'hawser'), stage: 'hawser' }, { if: F('nw_inquest', 'truth'), stage: 'truth' },
      ],
    },
    drink: { journal: 'He was running men off the guild\'s paper in the tug\'s coal bunker, thirty-one of them, and he drowned cutting the thirty-second out of a rope. I told the river he was drunk. The Thursdays go on.', end: 'done' },
    drink_blind: { journal: 'I told the river that Jory Penhallow was drunk and fell off the plank. The guild paid me forty Tolls. His boots were side by side on the deck.', end: 'done' },
    hawser: { journal: 'I put a yard of the guild\'s rotten hawser on Pryce\'s clean page, and he paid Keren three hundred and forty Tolls in front of the whole quay. I left out who cut the other end.', end: 'done' },
    truth: { journal: 'I told them all of it: the bunker, the bread, the thirty-one, and what he shouted. It is on his stone. The road he ran is shut, and Bao Tran with it.', end: 'done' },
  },
};

// ---------------------------------------------------------------- the Rail Corridor

const TWO = (...c: Cond[]): Cond => ANY(...c.flatMap((a, i) => c.slice(i + 1).map((b) => ALL(a, b))));

export const q_rc_shares: QuestDef = {
  id: 'q_rc_shares', title: 'Winter Shares', act: 'a2', start: 'thief', xp: 230,
  routes: [
    { id: 'shared', kind: 'talk', label: 'Wind it up in the open, the same loss for everybody' },
    { id: 'filled', kind: 'barter', label: 'Put your own money in the tin', requires: { item: 'tolls', count: 660 } },
    { id: 'guild', kind: 'barter', label: 'Sell the book to the guild, which pays in full' },
    { id: 'run', kind: 'knowledge', label: 'Chalk what is in the tin on the yard board' },
    { id: 'left', kind: 'talk', label: 'Tell her nobody is robbing her, and no more' },
  ],
  stages: {
    thief: {
      journal: 'Perrine Vauclair holds the Winter Shares at Yard Nine: a Toll a week from two hundred and six people on the Line, given back at midwinter with a quarter on top. She says somebody is robbing the tin, a little more every week, through two padlocks and her arm. She has told nobody but me, because if the yard hears, the halts will be last in the queue.',
      objectives: [
        { id: 'tin', text: 'Count the tin with her', at: { map: 'rc_yard' }, done: K('sq_sh_tin'), optional: true },
        { id: 'who', text: 'Read her book, or ask the big savers: Jide at the still, Nuno at Four Ways, Gerrit at East Halt', at: { map: 'rc_yard' }, done: ANY(K('sq_sh_book'), TWO(K('sq_sh_jide'), K('sq_sh_nuno'), K('sq_sh_halt'))) },
        { id: 'say', text: 'Tell Perrine who is robbing her', done: K('sq_sh_sum') },
      ],
      next: [...ends('rc_shares', 'shared', 'filled', 'guild', 'run', 'left'), { if: K('sq_sh_sum'), stage: 'short' }],
    },
    short: {
      journal: 'There is no thief. The quarter on top used to come out of the halts\' length money, and the length money stopped two springs ago. She went on paying it, out of the tin, and then out of new people\'s savings. She owes 1,140 and has 480, and until I told her she had no idea.',
      objectives: [
        { id: 'big', text: 'Ask Jide, at the yard\'s still, and Nuno, at Four Ways, who have the most in, to stand at the back of the line', done: ALL(K('sq_sh_jide_waits'), K('sq_sh_nuno_waits')), optional: true },
        { id: 'end', text: 'Decide with Perrine what becomes of the tin', done: F('rc_shares') },
      ],
      next: ends('rc_shares', 'shared', 'filled', 'guild', 'run', 'left'),
    },
    shared: { journal: 'She stood on her chair and told them. The ones with most in went to the back of the line, and everybody took the same loss, to the Toll. It took all of Friday. They took a collection for my trouble, out of what they had left.', end: 'done' },
    filled: { journal: 'I put 660 Tolls in the tin. It has four locks now and no quarter on top.', end: 'done' },
    guild: { journal: 'The guild paid the Winter Shares in full and sent all two hundred and six of them a slip for the difference, at the guild\'s rate. That was what it was buying.', end: 'done' },
    run: { journal: 'I chalked it on the board. The yard had its money by ten past eleven, and then the tin was empty. Nobody from the halts had even heard yet. She went down to them with it anyway.', end: 'done' },
    left: { journal: 'I told Perrine that nobody was robbing her, which is true. She is opening a second table.', end: 'done' },
  },
};

export const q_rc_ballast: QuestDef = {
  id: 'q_rc_ballast', title: 'Number Two Road', act: 'a2', start: 'lifted', xp: 260,
  routes: [
    { id: 'named', kind: 'talk', label: 'Read out all the names, the dead and the ones who shot them' },
    { id: 'quiet', kind: 'survival', label: 'Bury them properly by night, and tell nobody' },
    { id: 'guild', kind: 'knowledge', label: 'Let the halt blame the guild alone' },
  ],
  stages: {
    lifted: {
      journal: 'Eamon Fahy lifted four sleepers on the old siding at West Halt, Number Two Road, which his grandfather made him promise never to touch. There are people under it. He has put a sheet over them and told nobody. He wants somebody who isn\'t from here to find out who they are.',
      objectives: [
        { id: 'look', text: 'Look under the tarpaulin on Number Two Road, south of the Line at West Halt', done: { item: 'k_sq_tags' } },
        { id: 'who', text: 'Find out who the numbers belong to: Halina Wrona keeps the registers at Four Ways', done: K('sq_gang_names') },
        { id: 'how', text: 'Find somebody who was alive then, and ask', done: ANY(K('sq_gerrit_saw'), K('sq_casimir_told')) },
        { id: 'nuno', text: 'No. 24 was a Batista. Tell Nuno, at Four Ways', done: K('sq_nuno_told'), optional: true, hidden: true },
        { id: 'end', text: 'Tell Eamon, and decide what is done', done: F('rc_ballast') },
      ],
      next: ends('rc_ballast', 'named', 'quiet', 'guild'),
    },
    named: { journal: 'Eleven of Gang Number One, who built the Line back and sat down on it when they were not paid. Nine men of West Halt, who shot them with the guild\'s carbines and ate the bread off the next train. I read out all twenty names on the platform, and the Line stood still.', end: 'done' },
    quiet: { journal: 'Eamon and I buried Gang Number One properly, in one night, and put the road back over them. Two of us know now. He is sleeping in the kitchen, like his grandfather.', end: 'done' },
    guild: { journal: 'I showed West Halt the guild\'s round and stopped there. They have put up a stone. Every word on it is so. Halina Wrona sent a line down the wire: NOT WHAT THE REGISTER SAYS.', end: 'done' },
  },
};

// ---------------------------------------------------------------- the Drowned Shore

export const q_ds_bell: QuestDef = {
  id: 'q_ds_bell', title: 'Port Ellery\'s Bell', act: 'a2', start: 'down', xp: 240,
  routes: [
    { id: 'tide', kind: 'survival', label: 'Rope every boat on the Stilts to it at low water, and let the moon lift it' },
    { id: 'drums', kind: 'tech', label: 'Blow it up on forty of Hum\'s drums, with Hum\'s own air' },
    { id: 'barge', kind: 'barter', label: 'Hire the salvage barge', requires: { item: 'tolls', count: 180 } },
  ],
  stages: {
    down: {
      journal: 'Mele Tui, who runs the tide boat, wants the bell of drowned Port Ellery raised and hung on the Jesty, where the swell would ring it. It is three tons, sitting upright in the mud of the high street. She says it is for the fog. She was very particular that I should say it was for the fog.',
      objectives: [
        { id: 'seen', text: 'Ask somebody who has been down to it: Ade, at the dive stage', done: K('sq_bell_seen') },
        { id: 'way', text: 'Find something that will lift three tons: the Stilts\' boats (Oona), Hum\'s air (Leila, on the Rigs), or 180 Tolls', done: ANY(K('sq_bell_boats'), K('sq_bell_drums'), F('sq_bell_up')) },
        { id: 'lift', text: 'Tell Mele', at: { map: 'ds_stilts', npc: 'npc_ds_08' }, done: F('sq_bell_up') },
      ],
      next: [...ends('ds_bell', 'kept', 'two', 'book'), { if: F('sq_bell_up'), stage: 'up' }],
    },
    up: {
      journal: 'The bell is on the Jesty. Mele took the boat out in the fog and threaded it home between the posts by ear, without touching one. Then she stood up under four good lamps and missed the jetty by a foot.',
      objectives: [
        { id: 'girl', text: 'Ask Corrie how long she has been calling the marks', done: K('sq_corrie_told'), optional: true },
        { id: 'end', text: 'Decide what is said about Mele\'s eyes, and to whom', at: { map: 'ds_stilts', npc: 'npc_ds_08' }, done: F('ds_bell') },
      ],
      next: ends('ds_bell', 'kept', 'two', 'book'),
    },
    kept: { journal: 'I said nothing to anyone. She has promised to tell the Book the day she hits something.', end: 'done' },
    two: { journal: 'Corrie steers in clear weather and Mele in fog. It turned out each of them had known for two years, and neither had said. Oona changed page seven by a word.', end: 'done' },
    book: { journal: 'I told Oona. It was page seven, and it was fair, and Mele said so herself. She has a cushion on the boat for life. She does not say much to me.', end: 'done' },
  },
};

export const q_ds_ear: QuestDef = {
  id: 'q_ds_ear', title: 'Goodnight, Tray Nine', act: 'a2', start: 'asked', xp: 250,
  routes: [
    { id: 'dark', kind: 'medicine', label: 'Have both halves of the ear cut, and let her hear only what is near her' },
    { id: 'turned', kind: 'tech', label: 'Cut the half that talks, and leave her listening' },
    { id: 'returned', kind: 'barter', label: 'Send the ear back to the Concern for its price' },
  ],
  stages: {
    asked: {
      journal: 'Ondine Weir, who is twelve and lives in the lamp room on the Rigs, has a thing behind her ear that lets her hear. Twice a day it also reads her a list: a hundred and sixty-four names, on trays, fit and unfit. She says goodnight to them. Nineteen days ago one of them, Finch, A., tray nine, eleven years old, was not between Fenn and Flood. She wants to know where he has gone.',
      objectives: [
        { id: 'where', text: 'Find where the names are read out. Leila, at the turbines, knows what the ear is', done: ANY(K('sq_ear_sends'), K('sq_ear_skirts')), optional: true },
        { id: 'finch', text: 'Ask about Finch of tray nine at Two-Twelve, in the Skirts: everybody drinks at the Lampblack', done: K('sq_finch_found') },
        { id: 'tell', text: 'Tell Ondine', done: F('sq_finch_told') },
      ],
      next: [...ends('ds_ear', 'dark', 'turned', 'returned'), { if: F('ds_hamid', 'left'), stage: 'gone' }, { if: F('sq_finch_told'), stage: 'halves' }],
    },
    halves: {
      journal: 'Arlo Finch turned twelve. He is on the men\'s list now, at four in the morning, with a lamp. He sent her a fern in a piece of coal. But the ear has two halves, and the other one tells the Concern where it is. They have written to ask for it back.',
      objectives: [
        { id: 'sends', text: 'Ask Leila about the ear\'s two halves', done: K('sq_ear_sends') },
        { id: 'end', text: 'Tell Ondine, and decide with her what is done', done: F('ds_ear') },
      ],
      next: [...ends('ds_ear', 'dark', 'turned', 'returned'), { if: F('ds_hamid', 'left'), stage: 'gone' }],
    },
    gone: { journal: 'Hum\'s people went off the Rigs in the launch, with a bag each, and Lamp went with them. She left the slate on its nail. Somebody has written on it: WE TOOK HER WITH US. — L.', end: 'failed' },
    dark: { journal: 'Leila cut both wires, after ten to six. Ondine hears the gulls now. At Two-Twelve a boy says goodnight to nobody at the same time every evening.', end: 'done' },
    turned: { journal: 'I cut the half that talks. She has both lists now, and the Skirts have her slates. For the first time somebody is reading the pay office\'s own book back to it.', end: 'done' },
    returned: { journal: 'She let me take it off her. She wrote that it was all right. She knows them all by heart.', end: 'done' },
  },
};

// ---------------------------------------------------------------- the Ashlands

export const q_an_register: QuestDef = {
  id: 'q_an_register', title: 'Present', act: 'a2', start: 'gravy', xp: 240,
  routes: [
    { id: 'school', kind: 'talk', label: 'Tell the office what became of its pupils, and find it a head teacher' },
    { id: 'rose', kind: 'knowledge', label: 'Teach the camp to answer to thirty-one names' },
    { id: 'store', kind: 'survival', label: 'Open the store and share it out' },
  ],
  stages: {
    gravy: {
      journal: 'Sabela Quintero at Spindle has been minding five children till supper since the spring; their parents are the four names with no tick on Hester\'s board. The children have stopped being hungry, and one of them has gravy on his shirt. There is no gravy at Spindle. She is afraid they have got into the camp\'s winter, and has asked me to find out before Hester does.',
      objectives: [
        { id: 'tolly', text: 'Find out where Tolly goes at ten to twelve', done: K('sq_rose_known') },
        { id: 'wall', text: 'Stand on the line in the school\'s hall', done: K('sq_office_met') },
      ],
      next: [...ends('an_register', 'school', 'rose', 'store'), { if: K('sq_office_met'), stage: 'office' }],
    },
    office: {
      journal: 'Stallard Primary\'s office is still running, behind a painted-over shutter in the hall. It calls thirty-one names every school day, and keeps dinner. For ninety years nobody answered. Since November somebody small has been saying "Present, Miss" for Rose Abbott, and it has been giving Rose Abbott pie.',
      objectives: [
        { id: 'roll', text: 'Hear the register, and what the office is waiting for', done: ALL(K('sq_office_roll'), K('sq_mrs_pell')) },
        { id: 'dinners', text: 'Find out how much is in the store', done: K('sq_office_dinners'), optional: true },
        { id: 'rose', text: 'Ask it about Rose', done: K('sq_office_knows'), optional: true },
        { id: 'sabela', text: 'Tell Sabela where the gravy comes from', done: K('sq_sabela_told'), optional: true },
        { id: 'end', text: 'Decide what the office is told, and who eats', done: F('an_register') },
      ],
      next: [...ends('an_register', 'school', 'rose', 'store'), { if: K('sq_truth_told'), stage: 'head' }],
    },
    head: {
      journal: 'I told it. It closed the register, all thirty-one and the head teacher, and rang the playtime bell for each of them, and the whole camp came out and stood there. Now it has no pupils and no head, and there is a boy standing on the line with clean hands. It could begin again if somebody would take the school. Parveen Rao used to teach. Sabela can write her name.',
      objectives: [
        { id: 'who', text: 'Find somebody to be head teacher', done: ANY(K('sq_parveen_yes'), K('sq_sabela_yes')) },
        { id: 'end', text: 'Go back to the office', done: F('an_register') },
      ],
      next: ends('an_register', 'school', 'rose', 'store'),
    },
    school: { journal: 'There is a school at Spindle. Nine pupils, one head, one office. Tolly told it his own name, and it said that it had been looking forward to meeting him.', end: 'done' },
    rose: { journal: 'I taught forty glass-pickers to say "Present, Miss", and to wash their hands first. The office has marked them all in. It wrote LATE under reason for absence. It knows, and nobody says so.', end: 'done' },
    store: { journal: 'Four years of dinners in forty heaps in the yard. Nobody at Spindle goes short till next winter but one. The hall is very quiet.', end: 'done' },
  },
};

export const q_an_keep: QuestDef = {
  id: 'q_an_keep', title: 'Twenty-Eight Years\' Keep', act: 'a2', start: 'writ', xp: 240,
  routes: [
    { id: 'bill', kind: 'knowledge', label: 'Read page four, and hand the Concern a bill' },
    { id: 'walk', kind: 'talk', label: 'Let the hound settle whose she is' },
    { id: 'bought', kind: 'barter', label: 'Buy her' },
    { id: 'fight', kind: 'fight', label: 'Stop them on the road' },
  ],
  stages: {
    writ: {
      journal: 'The Concern has sent an assessor to Spindle with a writ for one border unit, strayed. It means Pidge. Ottoline Garnet is quite pleasant about it, and has two men with carbines. On Thursday they go in. She says there is no hurry about Thursday; it is whichever one she runs out of sandwiches on.',
      objectives: [
        { id: 'radu', text: 'Talk to Radu Ilie, in his yard', done: K('sq_keep_radu') },
        { id: 'why', text: 'Ask the assessor what the hill wants with an old hound', done: K('sq_garnet_why'), optional: true },
        { id: 'read', text: 'Read the writ, all four pages', done: K('sq_keep_clause'), optional: true },
        { id: 'feet', text: 'Ask Radu what he means, she knows feet', done: K('sq_pidge_feet'), optional: true, hidden: true },
        { id: 'book', text: 'Ask Hester what the hound has cost, in writing', done: K('sq_keep_book'), optional: true, hidden: true },
        { id: 'end', text: 'Settle it with Assessor Garnet', done: F('an_keep') },
      ],
      next: ends('an_keep', 'bill', 'walk', 'bought', 'fight'),
    },
    bill: { journal: 'Six thousand, three hundred and eleven Tolls, and eight, for twenty-eight years\' keep. The Concern has abandoned its hound to the keeper in settlement. The assessor asked if she might meet her.', end: 'done' },
    walk: { journal: 'She blew the recall and Pidge did not move. Radu could not call her either. So he turned his back and walked home, and the hound got up and went with him. Not ours, the assessor wrote.', end: 'done' },
    bought: { journal: 'I bought a border hound for four hundred Tolls, sold as seen, and gave Radu Ilie the receipt.', end: 'done' },
    fight: { journal: 'We fought the assessor and her two men on the road, over a white cloth. Radu still has his hound. They will put it down as a loss, and send more.', end: 'done' },
  },
};

// ---------------------------------------------------------------- the Teeth

export const q_tm_rope: QuestDef = {
  id: 'q_tm_rope', title: 'Till Sunday', act: 'a2', start: 'count', xp: 240,
  routes: [
    { id: 'turned', kind: 'talk', label: 'Have the man who once said it would do till Sunday tell them so himself' },
    { id: 'swapped', kind: 'tech', label: 'Hang the bad rope on the bucket line' },
    { id: 'bought', kind: 'barter', label: 'Buy a new one' },
    { id: 'cut', kind: 'stealth', label: 'Cut it by night, with nobody in the cage' },
  ],
  stages: {
    count: {
      journal: 'Lubna Sarkis does the ropes at Number Four. She has stopped the cage five times since the thaw because the winding rope is going to break, and five times there has been nothing wrong with it. The face crew climb four hundred feet of ladder each time, and have had enough. I have said I will look at it with her.',
      objectives: [
        { id: 'count', text: 'Count wires with Lubna, from the headframe down', done: K('sq_rope_sound') },
        { id: 'where', text: 'Find the part of the rope that nobody has looked at', done: K('sq_rope_seen') },
      ],
      next: [...ends('tm_rope', 'turned', 'swapped', 'bought', 'cut'), { if: K('sq_rope_seen'), stage: 'load' }],
    },
    load: {
      journal: 'Eleven broken in a foot. It is the last forty, the part that sat on the drum for fifteen winters and that they only stand on when the cage goes to the lower level. She was right, and they have been riding it since the thaw.',
      objectives: [
        { id: 'why', text: 'Find out why it went so fast', done: K('sq_double'), optional: true },
        { id: 'gaspard', text: 'Tell Gaspard Okoro', done: K('sq_till_sunday'), optional: true },
        { id: 'book', text: 'Ask Lubna about the rope she passed', done: K('sq_lubna_log'), optional: true },
        { id: 'end', text: 'Put it right', done: F('tm_rope') },
      ],
      next: ends('tm_rope', 'turned', 'swapped', 'bought', 'cut'),
    },
    turned: { journal: 'Gaspard got up on her crate and told them about a white hat and a green light. Then sixty people walked the rope down the track and round the spoil heaps and put it on again the other way about. It took four days. Two in a foot.', end: 'done' },
    swapped: { journal: 'The cage has the bucket line\'s rope and the bucket line has the cage\'s. Not a shift lost. Lubna went down on foot to tell the people who live under it.', end: 'done' },
    bought: { journal: 'Four hundred and fifty Tolls. It runs quieter, they say. She burned the book.', end: 'done' },
    cut: { journal: 'It broke in the night with nobody in it. They could see that it had been cut, and they put her on the bucket line. She looked straight at me, and she did not say it.', end: 'done' },
  },
};

// ---------------------------------------------------------------- the Sallow, the road home

export const q_a3_pay: QuestDef = {
  id: 'q_a3_pay', title: 'Nine Weeks', act: 'a3', start: 'weeks', xp: 260,
  routes: [
    { id: 'theirs', kind: 'talk', label: 'Read them the letter, and let them decide what they are' },
    { id: 'order', kind: 'knowledge', label: 'Have the clerk write the letter that ought to have come' },
    { id: 'burnt', kind: 'stealth', label: 'Burn it, and leave them the guard' },
    { id: 'fight', kind: 'fight', label: 'Stand in the door of the booth at two in the morning' },
  ],
  stages: {
    weeks: {
      journal: 'Tollhouse 9 has not been paid for nine weeks. They take the toll in eggs now. There are four thousand Tolls in a sealed box under the clerk\'s desk, waiting for a wagon that has stopped coming, and they stand up all night on nothing to see that nobody steals it. Corporal Iskra Dane is owed sixty-three. I said I would ask the clerk why he won\'t open it.',
      objectives: [
        { id: 'clerk', text: 'Ask Emmett Sayle about the box', done: K('sq_clerk_box') },
        { id: 'wrote', text: 'Ask him what Ninebridge says', done: K('sq_clerk_wrote'), optional: true },
        { id: 'six', text: 'Ask Bettany Kamara what happened at Post 6', done: K('sq_post_six'), optional: true, hidden: true },
        { id: 'night', text: 'Ask the corporal what happens if there isn\'t a reason', done: K('sq_iskra_night'), optional: true },
        { id: 'end', text: 'Find out what the clerk is not saying', done: K('sq_letter_read') },
      ],
      next: [...ends('a3_pay', 'theirs', 'order', 'burnt', 'fight'), { if: K('sq_letter_read'), stage: 'letter' }],
    },
    letter: {
      journal: 'There was a reply. It came six weeks ago and he has had it in his shirt ever since. The post is discontinued. They have been released, with nothing for the arrears. He could not think how it would go after he had said it.',
      objectives: [{ id: 'end', text: 'Decide with the clerk what Tollhouse 9 is told', done: F('a3_pay') }],
      next: ends('a3_pay', 'theirs', 'order', 'burnt', 'fight'),
    },
    theirs: { journal: 'I read it to them in the yard. They paid themselves what they were owed and sent the rest back to the guild, with a receipt for one gate. It is a Toll a head now, and children free, and soup on Fridays.', end: 'done' },
    order: { journal: 'He wrote them the letter that ought to have come, in the hand of a man who never answered him. All arrears to be met from takings, with the guild\'s regret. They all knew. The sergeant said that it seemed to be in order.', end: 'done' },
    burnt: { journal: 'I put it in the brazier. They have gone back up on the wall to wait. They are very good at waiting.', end: 'done' },
    fight: { journal: 'Three of them came for the box at two in the morning in their socks, and I was standing in the door. The box is still sealed. Every cent of it is there.', end: 'done' },
  },
};

export const q_a3_days: QuestDef = {
  id: 'q_a3_days', title: 'Four Days', act: 'a3', start: 'nine', xp: 260,
  routes: [
    { id: 'led', kind: 'survival', label: 'Put the old mare in front, and let nobody say why' },
    { id: 'passed', kind: 'talk', label: 'Tell her, and stand by her while she hands on the stick' },
    { id: 'cord', kind: 'knowledge', label: 'Tell her, and find who will keep the count for her' },
  ],
  stages: {
    nine: {
      journal: 'Anyone who stops longer than four days is a town: that is the whole law of the Wheel. It has been on this pan for nine. Everyone knows and nobody has said. Bisi thinks a guest might be stupid enough to. She said to ask Mirren about the mare, and then to go and sit by Sefa\'s fire and listen.',
      objectives: [
        { id: 'mirren', text: 'Ask Mirren Tarrow about the mare', done: K('sq_mirren_said') },
        { id: 'fire', text: 'Sit by Sefa Oduya\'s fire and be a guest', done: K('sq_sefa_heard') },
        { id: 'zuri', text: 'Talk to the child under the wagon', done: K('sq_zuri_knows'), optional: true },
        { id: 'way', text: 'Ask Mirren whether the horses know the way', done: K('sq_mare_knows'), optional: true, hidden: true },
        { id: 'day', text: 'Ask Sefa what day it is', done: K('sq_sefa_said'), optional: true, hidden: true },
        { id: 'end', text: 'Get the Wheel moving again', at: { map: 'wheel' }, done: F('a3_days') },
      ],
      next: ends('a3_days', 'led', 'passed', 'cord'),
    },
    led: { journal: 'We put the old mare in the lead shafts before it was light, and she took them north, and Sefa walked in front with her stick. Nine families looked at each other and said nothing. Mirren will have to teach the bay.', end: 'done' },
    passed: { journal: 'She stood up at the fire and told them that she was losing them. Then she asked who should have the stick. She walks at the back now, with a girl of nine, and says the names of the pans.', end: 'done' },
    cord: { journal: 'She told them, and she kept the stick. Zuri has the cord with the knots in it. Every morning a small voice tells Sefa Oduya what day it is, and she says thank you, and leads.', end: 'done' },
  },
};

export const q_a3_forty: QuestDef = {
  id: 'q_a3_forty', title: 'All Change', act: 'a3', start: 'row', xp: 280,
  routes: [
    { id: 'pump', kind: 'tech', label: 'Wake the third windpump, and let them stay where they have sat down' },
    { id: 'shale', kind: 'talk', label: 'Find three people in Shale who would have them' },
    { id: 'stops', kind: 'knowledge', label: 'Find out where each of them would get off' },
  ],
  stages: {
    row: {
      journal: 'A tram conductor called Lorna Greaves has walked forty people out from the city, because she did not like the look of the lorry she was told to set them down at. They have sat down at the windpumps. There are six poles in a row, and they think that it is a stop. She counts them every night, and she says that she is one short. She needs somewhere to put them off that has a name on it.',
      objectives: [
        { id: 'count', text: 'Walk down the row with her, counting', at: { map: 'windpumps' }, done: K('sq_count_done'), optional: true },
        { id: 'one', text: 'Find the one she is short of', at: { map: 'windpumps' }, done: K('sq_counted'), optional: true, hidden: true },
        { id: 'hollo', text: 'Talk to the old man holding on to the pole', at: { map: 'windpumps' }, done: ANY(K('sq_hollo_steps'), K('sq_hollo_off')), optional: true },
        { id: 'pump', text: 'Ask the boots under the third pump whether it is dead', done: K('sq_forty_well'), optional: true },
        { id: 'shale', text: 'Ask people in Shale whether they would have them', done: THREE_VOICES, optional: true },
        { id: 'cards', text: 'Ask Ruth Avel about the cards on her board', done: K('sq_cards'), optional: true, hidden: true },
        { id: 'end', text: 'Find them a stop', at: { map: 'windpumps' }, done: F('a3_forty') },
      ],
      next: ends('a3_forty', 'pump', 'shale', 'stops'),
    },
    pump: { journal: 'The third pump is going. They have a bit of blue enamel off the car nailed up on the pole: ALIGHT. So that is what it is called.', end: 'done' },
    shale: { journal: 'They walked up the street in Shale two by two. She called the stop, and nobody moved, and then somebody did. There were thirteen more windows lit that night than the night before.', end: 'done' },
    stops: { journal: 'She stood up on the back of a wagon and called out the names on Ruth\'s cards, and they got off, one after another, until there was nobody left but her. Ruth has given her the wagons to count.', end: 'done' },
  },
};

export const q_a3_table: QuestDef = {
  id: 'q_a3_table', title: 'Who Sits by Whom', act: 'a3', start: 'pegs', xp: 280,
  routes: [
    { id: 'told', kind: 'talk', label: 'Have him walk up to the line and say it to her himself' },
    { id: 'chair', kind: 'knowledge', label: 'Set a chair for the dead man, and let nobody say how' },
    { id: 'lie', kind: 'talk', label: 'Look her in the face, and tell her he won\'t be there' },
    { id: 'away', kind: 'stealth', label: 'Take the two of them out of it, to a stone halfway' },
  ],
  stages: {
    pegs: {
      journal: 'A Rust Dog called Tansy is marrying Lew Doran, who carries water in Shale. The Dog-mother wanted somebody who was neither to do the seating, and she has given me a bagful of washing pegs with names on. She kept one back. It is the bride\'s father, Hob. Wherever she puts him, she says, she has to move the woman.',
      objectives: [
        { id: 'tansy', text: 'Talk to Tansy, at Exit Fourteen', done: K('sq_tansy_dont') },
        { id: 'wenna', text: 'Ask Wenna Doran, in Shale, who she\'ll sit by', done: K('sq_wenna_asks') },
        { id: 'lew', text: 'Talk to Lew Doran', done: K('sq_lew_father'), optional: true },
        { id: 'cart', text: 'Find out what it is that nobody will say: somebody at one table or the other knows', done: ANY(K('sq_perp_cart'), K('sq_hob_cart'), K('sq_lew_knows')) },
        { id: 'hob', text: 'Talk to Hob, at his fire across the road', done: ANY(K('sq_hob_cart'), K('sq_hob_gun')), optional: true },
        { id: 'end', text: 'Lay out the pegs with Perpetua', at: { map: 'overpass', npc: 'npc_rd_05' }, done: F('a3_table') },
      ],
      next: [...ends('a3_table', 'told', 'chair', 'lie', 'away'), { if: ANY(F('rustdogs_hostile'), { dead: 'npc_rd_g4' }, { dead: 'npc_rd_05' }), stage: 'over' }],
    },
    over: { journal: 'There is a plank at Exit Fourteen with nobody to sit at it. I still have the pegs. I did that; it was not the seating.', end: 'failed' },
    told: { journal: 'He came out to the white line with nothing in his hands and told her. She asked him if Tobin had said anything. Then she had him sit across from her, where she could see him, and cut up her meat.', end: 'done' },
    chair: { journal: 'There was a chair for Tobin Doran with his coat on it, and a bowl. Everybody went by it but one. She sent him down the salt.', end: 'done' },
    lie: { journal: 'I told her that he would not be there. It was a lovely wedding. She sent him up her husband\'s coat, because he looked cold.', end: 'done' },
    away: { journal: 'They did it at the milestone at five in the morning, over the white line, with a bucket. I had to go and tell the other forty.', end: 'done' },
  },
};

export const q_a3_letters: QuestDef = {
  id: 'q_a3_letters', title: 'By Hand', act: 'a3', start: 'bag', xp: 260,
  routes: [
    { id: 'posted', kind: 'knowledge', label: 'Work out who each of them was for, and put it in their hands' },
    { id: 'aloud', kind: 'talk', label: 'Read them out in the bar, and let whoever it fits stand up' },
    { id: 'buried', kind: 'survival', label: 'Bury them with the man who kept them dry' },
  ],
  stages: {
    bag: {
      journal: 'A goat found the west carrier in a ditch, three miles from the caravan post at Shale. Ruth Avel had told everybody that he had robbed the mail. He has been lying on it for two years. The covers have gone to porridge, so that nobody can tell who any of it is for without reading it, and Ruth has never opened a letter that was not hers. I said that I would.',
      objectives: [
        { id: 'read', text: 'Sit down on the step with the satchel, and read what is in it', at: { map: 'shale' }, done: ALL(K('sq_let_two'), K('sq_let_salt'), K('sq_let_mare'), K('sq_let_last')) },
        { id: 'late', text: 'Ask Ruth whether anyone would want them, two years late', done: ANY(K('sq_tarn_hill'), F('a3_letters')), optional: true },
        { id: 'two', text: 'The two days: a girl who was left with a fever', done: K('sq_gave_two'), optional: true, hidden: true },
        { id: 'salt', text: 'The salt: a boy who was given away', done: K('sq_gave_salt'), optional: true, hidden: true },
        { id: 'mare', text: 'The mare: somebody who says "Not behind her"', done: K('sq_gave_mare'), optional: true, hidden: true },
        { id: 'last', text: 'The one in pencil', done: K('sq_gave_last'), optional: true, hidden: true },
        { id: 'end', text: 'Decide with Ruth what becomes of them', done: F('a3_letters') },
      ],
      next: ends('a3_letters', 'posted', 'aloud', 'buried'),
    },
    posted: { journal: 'All of it delivered. She has entered it in the book, with his name against it, and put his hook back up by the door.', end: 'done' },
    aloud: { journal: 'I read them out at Mags\'s. There were four letters, and about thirty people went home as if they had had one.', end: 'done' },
    buried: { journal: 'We put him under white stones by the west road with the bag on top of him, and a hook on a post. What\'s late is late, Ruth says.', end: 'done' },
  },
};

export const SIDE_QUESTS: QuestDef[] = [q_nw_houses, q_nw_inquest, q_rc_shares, q_rc_ballast, q_ds_bell, q_ds_ear, q_an_register, q_an_keep, q_tm_rope, q_a3_pay, q_a3_days, q_a3_forty, q_a3_table, q_a3_letters];
void NOT;
