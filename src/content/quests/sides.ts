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
        { id: 'say', text: 'Tell Factor Pryce you are ready, and say how he died', done: F('nw_inquest') },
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
        { id: 'tin', text: 'Count the tin with her', done: K('sq_sh_tin'), optional: true },
        { id: 'who', text: 'Read her book, or ask the big savers: Jide at the still, Nuno at Four Ways, Gerrit at East Halt', done: ANY(K('sq_sh_book'), TWO(K('sq_sh_jide'), K('sq_sh_nuno'), K('sq_sh_halt'))) },
        { id: 'say', text: 'Tell Perrine who is robbing her', done: K('sq_sh_sum') },
      ],
      next: [...ends('rc_shares', 'shared', 'filled', 'guild', 'run', 'left'), { if: K('sq_sh_sum'), stage: 'short' }],
    },
    short: {
      journal: 'There is no thief. The quarter on top used to come out of the halts\' length money, and the length money stopped two springs ago. She went on paying it, out of the tin, and then out of new people\'s savings. She owes 1,140 and has 480, and until I told her she had no idea.',
      objectives: [
        { id: 'big', text: 'Ask Jide and Nuno, who have the most in, to stand at the back of the line', done: ALL(K('sq_sh_jide_waits'), K('sq_sh_nuno_waits')), optional: true },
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

export const SIDE_QUESTS: QuestDef[] = [q_nw_houses, q_nw_inquest, q_rc_shares, q_rc_ballast];
void NOT;
