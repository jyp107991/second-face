import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Effect } from '../../engine/world/logic';
import { A, ASH, bye, ILYA, IN, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, cost, F, go, has, KN, type Lay, NOT, pay, Q, TEL } from './side_lib';

/**
 * Two side quests of the Rail Corridor: Winter Shares (Yard Nine: the halts' savings tin and the woman who says somebody is
 * robbing it) and Number Two Road (West Halt: what was under the siding that a line-keeper's grandfather made him promise
 * never to lift).
 */

const SH = 'q_rc_shares', RD = 'q_rc_ballast';
const S = (v: string) => F('rc_shares', v);
const R = (v: string) => F('rc_ballast', v);

// ---------------------------------------------------------------- Yard Nine: Winter Shares

const shEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'rc_shares', value: v }, TEL('rc_shares', text), ...more];
const RUN = shEnd('run', 'You chalked what was in the Winter Shares on Yard Nine\'s board for everyone to read, and whoever was nearest got paid.',
  { news: { tag: 'rc_shares', text: 'the Winter Shares were short, and the yard had its money out by noon, and the halts had theirs by nobody', valence: -14, size: 2, at: 'yard_nine' } });
const SHARED = shEnd('shared', 'The Winter Shares were wound up in the open, and everybody on the Line took the same loss.',
  { news: { tag: 'rc_shares', text: 'the Winter Shares were short and everyone took the same cut, the driver and the ganger alike', valence: 14, size: 2, at: 'yard_nine' } }, { memory: { npc: 'npc_sq_05', tag: 'sat_beside_me', valence: 35, strength: 80 } });
const GUILD = shEnd('guild', 'You sold the Winter Shares\' book to the guild, which paid everyone in full and kept the book.',
  { news: { tag: 'rc_shares', text: 'the guild has made good the Winter Shares, every Toll, and holds the book of who owes what', valence: 2, size: 2, at: 'yard_nine' } }, { rep: { faction: 'tollmen', respect: 5 } });
const FILLED = shEnd('filled', 'You put your own money into the Winter Shares, and two more keys on the tin.',
  { news: { tag: 'rc_shares', text: 'somebody put six hundred in the Shares\' tin and had two more locks fitted to it', valence: 18, size: 2, at: 'yard_nine' } }, { memory: { npc: 'npc_sq_05', tag: 'filled_the_tin', valence: 45, strength: 90 } });
const LEFT = shEnd('left', 'You told Perrine Vauclair that nobody was robbing her, and nothing else.',
  { memory: { npc: 'npc_sq_05', tag: 'said_nothing', valence: 5, strength: 40 } });

const COUNTED = ANY(KN('sq_sh_book'), ALL(KN('sq_sh_jide'), KN('sq_sh_nuno')), ALL(KN('sq_sh_jide'), KN('sq_sh_halt')), ALL(KN('sq_sh_nuno'), KN('sq_sh_halt')));

const d_sq_perrine: DialogueDef = {
  id: 'd_sq_perrine', owner: 'npc_sq_05',
  start: [{ if: F('rc_shares'), node: 'after' }, { if: ALL(Q(SH), KN('sq_sh_sum')), node: 'table' }, { if: F('sq_perrine_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `An old woman in a guard's coat with the braid picked off sits behind a card table on Yard Nine's platform, and on the table is a biscuit tin with two padlocks. She has the air of a person who is about to be robbed and has decided to be civil about it. "Shares?" she says. "A Toll a week from harvest, and at midwinter you have it all back and a quarter on top. Eleven winters, never missed." Then she looks at you properly, boots upwards, and lowers her voice. "You're not Line. Sit down. Can you count?"`,
      again: `"Can you count?" says the old woman.`,
      effects: [{ set: 'sq_perrine_met' }],
      options: [ask('perrine.count', 'I can count.', 'thief'), ask('perrine.shares', 'What are the Shares?', 'shares')],
    },
    again: {
      text: [
        { if: Q(SH), text: `Perrine Vauclair with her forearms round the tin. "Well?" she whispers. "Is it one of the platelayers? I don't want him hanged. I only want him to stop."` },
        { text: `"Shares?" says Perrine Vauclair. "Or have you thought about the other thing?"` },
      ],
      options: [
        ask('perrine.shares2', 'What are the Shares, exactly?', 'shares', NOT({ seen: 'perrine.shares' })),
        ask('perrine.count2', 'I can count. What\'s the matter?', 'thief', NOT({ seen: 'perrine.count' })),
        { id: 'perrine.take', text: `I'll find out who's robbing you.`, if: ALL({ quest: SH, status: 'none' }, ANY({ seen: 'perrine.count' }, { seen: 'perrine.count2' })), effects: [{ quest: SH, start: true }], next: 'take' },
        ask('perrine.tin', '(Count the tin with her.)', 'tin', Q(SH)),
        {
          id: 'perrine.book', text: `Let me read the book. All of it, from the first winter.`, if: ALL(Q(SH), NOT(KN('sq_sh_book'))),
          check: { skill: 'barter', dc: 45, mods: [{ if: IN(ODILE), dc: -20, why: 'Odile, who can read a book of debts from across a room' }, { if: { skill: 'science', gte: 45 }, dc: -10, why: 'a head for figures' }, { if: KN('sq_sh_quarter'), dc: -10, why: 'you know to look for the quarter' }] },
          effects: [{ learn: 'sq_sh_book' }, { xp: 40 }], next: 'book', fail: 'book_no',
        },
        ask('perrine.winter', 'Why did you start it?', 'winter'),
        { id: 'perrine.sum', text: `Nobody is robbing you.`, if: ALL(Q(SH), COUNTED), next: 'sum' },
        bye,
      ],
    },
    shares: {
      text: `"It's so nobody has to be brave in January." She has said this many times and still likes it. "You get your wage at harvest, and you put a Toll a week where you can't get at it. I hold it. At midwinter I go down the Line on the seven o'clock with the tin on my knees, all the way to East Halt, and everybody has their own money given back to them like a present. And a quarter on top. Folk have had babies on that quarter." She pats the lid. "Two hundred and six in it this year. I know all their mothers."`,
      again: `"So nobody has to be brave in January."`,
      effects: [{ learn: 'sq_sh_shares' }],
      interject: [{ companion: ODILE, text: `"And a quarter on top," Odile repeats, in a very pleasant voice. She has stopped fiddling with her glasses. "On top of what, madame?" Perrine says, on top of what you put in, dear. "Yes," says Odile. "Quite." She says nothing more until you are out of hearing. "I should like you to find out where the quarter comes from, my dear. I should like it very much not to be what I think."`, effects: [{ learn: 'sq_sh_quarter' }] }],
      options: [back()],
    },
    thief: {
      text: `"Somebody's robbing the tin." It comes out in a rush; she has been carrying it by herself. "It's right when I count it. I count it Sundays. But when I add up what I'll have to give at midwinter, it isn't enough, and every Sunday it's less enough. So he must be coming in the week. And there's two locks, look, and I've both keys here." She pulls them out of her collar on a bootlace. "I sleep with my arm through the handle. Whoever he is, he's a marvel."`,
      again: `"Whoever he is, he's a marvel."`,
      options: [back('again', 'And who else knows?'), ask('perrine.nobody', 'Who have you told?', 'nobody')],
    },
    nobody: {
      text: `"You." She takes a pinch of nothing off the tablecloth. "If I tell the yard there's a thief at the Shares, they'll want their money out, and they'd be quite right to, and then where's the halts? The halts can't get here by dinner time." It is said without a trace of cunning, and it is the most exact account of a run on a bank that you have ever been given.`,
      again: `"The halts can't get here by dinner time."`,
      options: [back()],
    },
    take: {
      text: `"I'd thought of a dog," says Perrine. "But you're better, you can ask people things." She counts the likely ones off on her fingers, and they are everybody who has ever been kind to her. "Jide at the still, he's got ninety in and he's been very quiet. Nuno Batista at Four Ways, he lets me use his counter. Gerrit at East Halt had his out early two years running. Not Gerrit." She thinks. "I don't want it to be any of them. Could you look for somebody passing through?"`,
      again: `"Could it be somebody passing through?"`,
      options: [{ text: '(Go and ask.)', exit: true }],
    },
    tin: {
      text: `She unlocks both locks with her back to the platform. It takes the two of you half an hour, in piles of ten, under the edge of the tablecloth. There are four hundred and eighty Tolls in the tin. She turns to the back of the book and shows you last Sunday's count, in pencil: 480. And the Sunday before, with that week's Tolls taken off: right. You go back seven Sundays. There has never been a single Toll missing from that tin.`,
      again: `Four hundred and eighty, to the Toll.`,
      effects: [{ learn: 'sq_sh_tin' }],
      passives: [{ attr: 'wits', dc: 7, text: `So the thief is not in the tin. The thief is on some earlier page, where the promises are.`, effects: [{ learn: 'sq_sh_quarter' }] }],
      options: [back('again', 'Then nobody has been in it.')],
    },
    book: {
      text: `It is a beautiful book. For nine winters it balances to the Toll, and you can see how: every halt used to put in a tenth of its length money, for those who had no wage, and that tenth was the quarter on top. The halts were making themselves a present. Then the guild stopped paying length money, two springs ago. The tenth stops, in a line ruled very straight. The quarter does not. She paid it that midwinter all the same, out of the tin, and was two hundred and sixty short; and that spring she opened a window at Four Ways and signed up forty people she had never met, and paid last winter's shares with this year's savers. She owes one thousand one hundred and forty. She has four hundred and eighty.`,
      again: `Nine good winters, and two that aren't.`,
      effects: [{ learn: 'sq_sh_quarter' }],
      interject: [
        { companion: ODILE, text: `Odile reads it standing up, turning the pages by the corner. She takes off her glasses. "I sold eleven of these," she says. "Not one of the people who wrote them was in this state of innocence. She has invented it by herself, my dear, from first principles, out of not liking to disappoint anybody." She puts her good hand flat on the page. "It is the most honest fraud I ever saw."`, effects: [A(ODILE, 5)] },
        { companion: NINE, text: `"The arithmetic is correct on every page," Nine reports. "I have audited nine hundred municipal funds. The record suggests that this is not usual in a fund that has failed. It is as though someone had drowned in perfect order."`, effects: [A(NINE, 3)] },
      ],
      options: [back('again', '(Close the book.)')],
    },
    book_no: {
      text: `Two hundred and six names in a hand like knitting, and beside each a row of ticks, and at the foot of every page a sum. You can see that each sum is right. You can see that something, somewhere, is not. It is like looking for the draught in a warm room. "Is he in there?" whispers Perrine.`,
      again: `"Is he in there?"`,
      options: [back('again', '(Ask the people in it, instead.)')],
    },
    winter: {
      text: `"Year sixty-one." She stops being comfortable. "I was a guard's wife at West Halt. It was forty below, and the snow shut Kettle, and there were two halts with nothing in the house, and the guild had eleven thousand Tolls in the safe at Four Ways and a train standing in steam. They said it wasn't in the contract. They were ever so sorry about it. So was I. I'd two." She holds up the two fingers and looks at them, and folds them down. "Afterwards I thought, well, a tin. You can't be sorry at somebody out of a tin."`,
      again: `"I'd two," says Perrine Vauclair.`,
      effects: [{ learn: 'sq_sh_winter' }],
      interject: [
        { companion: ILYA, text: `Ilya, who never stands close to anyone, has come up and is standing next to her table. "Right," he says to the tin. After a time Perrine reaches over and tucks his scarf in, as if he had been standing there all her life.`, effects: [A(ILYA, 3)] },
        { companion: TAMSIN, text: `"Sixty-one," Tamsin says, working it out. "We were warm. That winter. We were sixty people at nineteen degrees with a library, forty kilometres off, and the fridge wrote 'external temperature: seasonal'." She sounds as if she would like to go back and hit something.`, effects: [A(TAMSIN, 2)] },
      ],
      options: [back()],
    },
    sum: {
      text: `She smiles at you encouragingly, the way you would at a child who has nearly got it. You go through it with her: what comes in and from whom, what goes out and to whom. You have to say it twice. The first time she corrects your arithmetic. The second time her pencil keeps moving down the column for a while after her face has stopped. "Oh," says Perrine Vauclair. She looks down at the tin, with her arm through its handle. "Oh, it's me. I'm him."`,
      again: `"I'm him," says Perrine.`,
      effects: [{ learn: 'sq_sh_sum' }, { xp: 60 }],
      interject: [{ companion: ODILE, text: `Odile sits down at the card table, in the draught, on an upturned crate, in her coat. "Madame Vauclair," she says, "I have done this for money, on purpose, to people I did not know. I tell you so that there will be somebody at the table worse than you are." She moves the tin a little to one side so as to see her. "Now. What did you say to them, exactly? Let us see what can be paid."`, effects: [A(ODILE, 8)] }],
      options: [go('table', '(Sit with her a minute.)')],
    },
    table: {
      text: `She has got out a clean sheet of paper and written 1,140 at the top of it, and under that 480, and has ruled the line. "Six hundred and sixty," says Perrine. "I think I knew. I think that's why I wanted a thief." She folds her hands. "The seven o'clock goes down on Friday. They'll be on the platforms. You tell me what to do, and I'll do it; I've not got a very good record."`,
      again: `1,140. 480. A ruled line.`,
      options: [
        { id: 'perrine.shared', text: `(Call everybody in, big and small, and pay all of them the same: forty-two in the hundred.)`, if: ALL(KN('sq_sh_jide_waits'), KN('sq_sh_nuno_waits')), effects: SHARED, next: 'shared' },
        {
          id: 'perrine.shared_try', text: `(Call everybody in, big and small, and talk them into the same loss.)`, if: NOT(ALL(KN('sq_sh_jide_waits'), KN('sq_sh_nuno_waits'))),
          check: { skill: 'speech', dc: 65, mods: [{ if: KN('sq_sh_jide_waits'), dc: -15, why: 'Jide has said he will stand at the back of the line' }, { if: KN('sq_sh_nuno_waits'), dc: -15, why: 'Nuno has said he will stand at the back of the line' }, { if: KN('sq_sh_winter'), dc: -10, why: 'you know what the tin is for' }, { if: IN(ODILE), dc: -15, why: 'Odile, who has faced a room like this' }] },
          effects: SHARED, next: 'shared', fail: 'shared_no',
        },
        { id: 'perrine.odile', text: `(Look at Odile.)`, if: ALL(IN(ODILE), NOT(F('sq_odile_in')), { approval: { companion: ODILE, gte: 10 } }), next: 'odile' },
        { id: 'perrine.fill', text: `(Put 660 Tolls in the tin.) It gets two more locks, and other people hold the keys.`, if: has(660), effects: [cost(660), ...FILLED], next: 'filled' },
        { id: 'perrine.guild', text: `Sell the book to the guild. They'll pay it in full, and they'll own it.`, effects: GUILD, next: 'guild' },
        { id: 'perrine.run', text: `(Go and chalk it on the yard board. They've a right to know today.)`, effects: RUN, next: 'run' },
        { id: 'perrine.left', text: `Nobody's robbing you, Perrine. That's all I came to say.`, effects: LEFT, next: 'left' },
        { text: `Let me think about it.`, exit: true },
      ],
    },
    odile: {
      text: `Odile has been looking at the six hundred and sixty for some time. "There was a night," she says, "on the eighth span, when I had enough on the table to keep a street. I have always wondered where it went." She unbuttons her coat, and from somewhere in the lining she takes a flat leather case, and counts two hundred Tolls out of it on to the paper with the Gyro hand, which does not tremble, while the other one does. "That is a cost," says Odile Marchetti. "Do you know, my dear, I believe it is the first one I ever actually bore."`,
      speaker: 'npc_nb_03',
      again: `Two hundred, on the paper.`,
      effects: [{ set: 'sq_odile_in' }, { learn: 'sq_sh_jide_waits' }, { learn: 'sq_sh_nuno_waits' }, A(ODILE, 10)],
      options: [back('table', '(Move the line on the paper. It is sixty in the hundred now.)')],
    },
    shared_no: {
      text: `You get as far as the words forty-two in the hundred, on the platform, to a dozen of them, and a fitter at the back says, "Then I'll have mine now, thanks, before the other fifty-eight goes," and they all look at the tin, and for a moment it could go any way at all. Perrine puts her arm through the handle. The fitter goes red and says he only meant. "Talk to the big ones first," she tells you, when they have gone. "If Jide and Nuno will wait, they'll all wait. It's always who goes first."`,
      again: `"It's always who goes first."`,
      options: [back('table', '(Not like that, then.)')],
    },
    shared: {
      speaker: 'narrator',
      text: [
        { if: F('sq_odile_in'), text: `It takes all of Friday. They come up on the seven o'clock from both ends, and Perrine stands on her own chair and tells them she has lost their money by being nice. Nobody shouts. Then Jide Olatunji, who has ninety in, walks past the whole line to the back of it and folds his arms, and Nuno Batista goes and stands behind Jide. After that it is only counting: sixty in the hundred, the same to the driver as to the widow, two hundred and six of them, each one ticked. Gerrit Haas looks at his for a while in the palm of his hand. "It's what I put in, less what I ate," he says. "Seems about right."` },
        { text: `It takes all of Friday. They come up on the seven o'clock from both ends, and Perrine stands on her own chair and tells them she has lost their money by being nice. There is a bad minute. Then Jide Olatunji, who has ninety in, walks past the whole line to the back of it and folds his arms, and Nuno Batista goes and stands behind Jide. After that it is only counting: forty-two in the hundred, the same to the driver as to the widow, two hundred and six of them, each one ticked. Gerrit Haas looks at his for a while in the palm of his hand. "It's what I put in, less what I ate," he says. "Seems about right."` },
      ],
      again: `Two hundred and six ticks.`,
      interject: [
        { companion: ODILE, text: `"I have seen this done by nine lawyers in four months," says Odile, "with a third of it gone in fees. That was a biscuit tin." She has ink on her nose. She has been doing the ticking. "I shall be unbearable about it for days."`, effects: [A(ODILE, 8)] },
        { companion: ASH, text: `"She stood on a chair and said it," Ash says. He seems to be turning the chair over in his mind.`, effects: [A(ASH, 3)] },
      ],
      options: [go('shared_after', '(Help her shut the tin.)')],
    },
    shared_after: {
      text: `"I thought they'd hate me," Perrine says. The platform is empty and the tin is empty and she is holding it in her lap like a cat. "Some do. That's all right. I'd have liked to go on being the one with the tin." The fitter who went red comes back along the platform with his cap in his hand, and something in the cap: they have had a whip-round, two hundred and six people who have just lost more than half of what they had. "For the counting," he says to you, angrily, and goes.`,
      again: `"I'd have liked to go on being the one with the tin."`,
      effects: [pay(130)],
      options: [{ text: '(Take the cap. Give the cap back.)', exit: true }],
    },
    filled: {
      text: `She counts it. You would have been disappointed if she had not. When she gets to the end she counts it again, and then takes off her glasses, and has nowhere to put them. "It's a Toll a week," says Perrine Vauclair. "It'll take you twelve years to have it back." You tell her what the locks are for: one key for Gerrit's halt and one for Socorro's, and no more quarter. "What'll I tell them, about the quarter?" Tell them it was a present, you say. Tell them you ran out of presents. She writes your name in the book, under V, for want of anywhere better, and gives you the tick.`,
      again: `Your name in the book, and a tick.`,
      interject: [
        { companion: ODILE, text: `"Six hundred and sixty," says Odile. "With no paper, no term and no security." She takes your arm. "I would not have lent you a hat, my dear, at our first meeting. I find that I should have been wrong."`, effects: [A(ODILE, 8)] },
        { companion: WREN, text: `"You just gave it to them," Wren says. She is looking at you the way she looks at a track she has not seen before.`, effects: [A(WREN, 5)] },
      ],
      options: [{ text: '(Leave her writing out receipts.)', exit: true }],
    },
    guild: {
      text: `Factor Kask comes up the Line himself for it, which tells you something. He turns the pages with a clean forefinger. He is not looking at the sums. He is looking at the names. "Two hundred and six households," he says, "with what each can spare in a week." He pays in full, in new notes, a quarter on top, and there is dancing at Yard Nine. The next day every one of them has a slip of green paper: the guild was pleased to advance the shortfall on the Winter Shares, and has divided it. Three Tolls and four a head. At the guild's rate. "They paid it all!" Perrine says to you, radiant. "Every Toll!" Then she reads her slip.`,
      again: `Three Tolls and four a head, at the guild's rate.`,
      effects: [pay(150)],
      interject: [
        { companion: ODILE, text: `Odile does not raise her voice. "He bought two hundred and six leashes for three Tolls each. I taught him that. Not him: the woman who taught him." She walks off down the platform. "I am going to look at a train," she says.`, effects: [A(ODILE, -10)] },
        { companion: WREN, text: `"That's how it starts," says Wren. "It's a little slip. The girl's was four Tolls." She does not look at you for the rest of the day.`, effects: [A(WREN, -12)] },
      ],
      options: [{ text: '(Take the factor\'s hundred and fifty.)', exit: true }],
    },
    run: {
      speaker: 'narrator',
      text: `You chalk it on the yard board under the day's paths: SHARES — OWED 1,140 — HELD 480. It is quite quiet for as long as it takes to read. Then somebody drops a spanner. The line at the card table goes round the fitting shop. Perrine pays them, in order, a quarter on top, as promised, with her hands shaking, because it does not occur to her not to; and at ten past eleven she turns the tin over and taps the bottom of it. There are sixty people still in the line. There is not one person from the halts. The seven o'clock has not even got to them yet.`,
      again: `HELD 480. And then, HELD 0.`,
      interject: [
        { companion: ODILE, text: `"It is always true, what is chalked on the board," Odile says. "That is what makes it such a very good weapon, my dear. I only observe that she told you herself, in the first five minutes, who could not get here by dinner time."`, effects: [A(ODILE, -6)] },
        { companion: TAMSIN, text: `"They had a right to know," Tamsin says uncertainly. She watches the ones at the back of the line. "They did. Only — somebody has to think about which order, don't they?"`, effects: [A(TAMSIN, 1)] },
      ],
      options: [go('run_after', '(Go over to her.)')],
    },
    run_after: {
      text: `She has shut the tin, and locked it, both locks. "I'll take it down on Friday," says Perrine. "To the halts. They'll be on the platforms." You say that there is nothing in it. "No," she agrees. "But they'll be on the platforms." She holds out her hand to you, and there is a Toll in it, and a quarter-Toll, cut with shears. "You were in the book. I put you in for luck, the day you came. I kept yours back."`,
      again: `A Toll, and a quarter on top.`,
      effects: [pay(1)],
      options: [{ text: '(Take it.)', exit: true }],
    },
    left: {
      text: `"Oh, thank goodness," says Perrine Vauclair, and you see her decide to believe it: you see it go down, like medicine. She puts the clean sheet of paper with the ruled line on it in her pocket. "Then I've just been adding up wrong. I'm sixty-three. One does." She slides a cup of tea across the card table. "They want me to open a window at the Docks, did I say? There's hundreds of them down there. And not one with anything put by for January."`,
      again: `"One does," says Perrine.`,
      interject: [{ companion: ODILE, text: `Odile waits until the platform's end. "It will stand," she says, "for as long as there are strangers. It might be years. I have known it be years." She buttons her glove. "Then it will not be six hundred and sixty. You did not lie to her, my dear. I noticed that. Nor did I, ever, to anybody, in thirty years."`, effects: [A(ODILE, -4)] }],
      options: [{ text: '(Drink the tea.)', exit: true }],
    },
    after: {
      text: [
        { if: S('left'), text: `There are two card tables now, and a girl at the second one. The board behind them says SHARES — ALL WELCOME. "Three hundred and forty!" says Perrine. She looks wonderfully well. She has a new coat on. Somebody gave it to her. She takes your arm and holds it a little too tight. "You did count it," she says. "You did say."` },
        { if: S('run'), text: `Perrine Vauclair is pegging out other people's sheets behind East Halt, with the biscuit tin at her feet for the pegs. "I got off," she says. "I'd nothing to give them, so I thought I'd better stop and do something. Gerrit found me the end house." She shakes out a shirt. "They don't speak to me, much. Kofi said good morning on Tuesday." She thinks about the good morning. "It's a start," says Perrine.` },
        { if: S('guild'), text: `A guild clerk sits at the card table, with a green cloth on it. Perrine has a stool beside him, because people come to her and not to him. "I just say hello to them," she tells you. "And then he gives them the slip. They like to see a face they know." She has stopped wearing the keys.` },
        { if: S('filled'), text: `"No quarter!" says a card pinned to the front of the table, in a hand like knitting. "WHAT YOU PUT IN IS WHAT YOU GET OUT. SEE GERRIT ABOUT THE KEY." Perrine moves the tin so that you can see all four locks. "A hundred and ninety," she says. "I lost sixteen, that only came for the quarter. I was sorry about it for a day." She slides you a cup of tea. "Then I slept."` },
        { text: `The tin is on the card table with its lid off and a geranium in it. "I'm at Four Ways Mondays and here Tuesdays," says Perrine Vauclair, "and I don't touch a Toll. I just tell people how much they'd have if they put one by. They hate it." She looks at the flower. "Jide's lot have started a tin at the still. There's three of them hold the keys, and they've had it out four times to count it, because they don't trust each other an inch. It's lovely."` },
      ],
      again: [{ if: S('run'), text: `Pegs, out of a biscuit tin.` }, { text: `The card table, on the platform.` }],
      options: [bye],
    },
  },
};

// ---------------------------------------------------------------- West Halt: Number Two Road

const rdEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'rc_ballast', value: v }, TEL('rc_ballast', text), ...more];
const NAMED = rdEnd('named', 'You stopped the Line for an hour at West Halt and read out who was under Number Two Road, and who put them there.',
  { news: { tag: 'rc_ballast', text: 'the Line stood still for an hour while they buried the gang that built it', valence: 14, size: 3, at: 'west_halt' } }, { memory: { npc: 'npc_rc_10', tag: 'read_his_too', valence: 20, strength: 90 } });
const BURIED = rdEnd('quiet', 'You buried eleven people at West Halt by lamplight, and told nobody who they were.',
  { memory: { npc: 'npc_rc_10', tag: 'kept_it_quiet', valence: 25, strength: 70 } });
const BLAMED = rdEnd('guild', 'You let West Halt believe that the guild alone killed the gang under Number Two Road.',
  { news: { tag: 'rc_ballast', text: 'the guild shot eleven of its own platelayers and hid them under a siding; there is a stone', valence: -2, size: 2, at: 'west_halt' } }, { rep: { faction: 'tollmen', respect: -3 } });

const WHO = KN('sq_gang_names');
const HOW = ANY(KN('sq_gerrit_saw'), KN('sq_casimir_told'));

const d_sq_ballast: DialogueDef = {
  id: 'd_sq_ballast', owner: 'narrator',
  start: [{ if: F('rc_ballast'), node: 'after' }, { if: Q(RD), node: 'look' }, { node: 'shut' }],
  nodes: {
    shut: { text: `A siding south of the main line, grown over: two rails, dead straight, that no train has stood on for a generation. A tarpaulin has been pegged down over a piece of it, and the ballast heaped to one side, and a line-keeper's shovel left standing upright in the heap.`, again: `A tarpaulin over Number Two Road.`, options: [leave] },
    look: {
      text: `Under the tarpaulin four sleepers have been drawn, and where the ballast was there is a long shallow place, dug square and finished with care by somebody who knew how to dig, and in it, side by side with their boots all pointing north, there are eleven people. The stone has kept them very clean.`,
      again: `Eleven, side by side.`,
      options: [
        ask('ballast.boots', '(Look at their boots.)', 'boots'), ask('ballast.tags', '(Look at what is round their necks.)', 'tags'), ask('ballast.bones', '(Look at how they died.)', 'bones'),
        ask('ballast.ash', '(Ash has taken off his robe and folded it.)', 'ash', IN(ASH)),
        { text: '(Peg the tarpaulin down again.)', exit: true },
      ],
    },
    boots: {
      text: `Platelayers' boots, the toe-plates worn to a bright crescent by forty miles of kneeling. Every pair has been mended, over and over, with the same waxed twine, in the same stitch: one person did it for all of them. The last boot in the row is half-soled. The awl is still in it.`,
      again: `One person mended them all.`,
      effects: [{ learn: 'sq_gang_boots' }],
      options: [back('look', '(Go on.)')],
    },
    tags: {
      text: `A brass check on a cord, each of them, the sort you hang on a board to show who is out on the length. They have numbers: 7, 12, 15, 16, 19, 23, 24, 31, 38, 40, 44. No names. And stamped small round the rim, in letters you have not seen on anything of the guild's: LINE RESTORATION — GANG No. 1.`,
      again: `Gang No. 1. Eleven numbers.`,
      effects: [{ learn: 'sq_gang_tags' }, { give: 'k_sq_tags' }],
      interject: [{ companion: NINE, text: `"Forty-four checks were issued, if the numbering is continuous," says Nine. "Eleven are here. Wherever a number is given, a book is kept of whom it was given to. I have never known it otherwise. It is the one thing about your species on which I would stake my deed."`, effects: [A(NINE, 2)] }],
      options: [back('look', '(Take the cord of tags. Go on.)')],
    },
    bones: {
      text: `You do it one at a time, and it does not take long. Small holes, high up, from in front; two of them from behind. They were sitting down, most of them. In the ballast you find what did it, flattened, and it is a carbine round with the guild's old crescent on the base. But the angles are wrong for the road, where the guild's riders would have been. They are right for the platform.`,
      again: `They were sitting down.`,
      effects: [{ learn: 'sq_gang_shot' }],
      passives: [{ skill: 'firearms', dc: 45, text: `Two groups of shooters. One fired low and tight, as if it had been taught. The other fired high and wide and shut its eyes. You have seen farmers shoot like that.`, effects: [{ learn: 'sq_gang_farmers' }] }],
      interject: [{ companion: ILYA, text: `Ilya stands on the platform's edge and holds two fingers out at the length of his arm, and sights along them, and moves four steps left and does it again. "Here," he says. "Nine men here. Hands shaking." He puts the hand in his pocket. "Then two more shots, after. From close. Somebody walked over and finished it."`, effects: [{ learn: 'sq_gang_farmers' }] }],
      options: [back('look', '(Go on.)')],
    },
    ash: {
      speaker: 'npc_of_03',
      text: `"They were laid down by somebody who minded," says Ash. He is on his knees in the stone. "See the hands: folded. See how the big one's been turned, so he'd not lie on his bad side. You don't do that for the ones you hated." He brushes the grit out of an eye socket with his thumb, as you would for a child. "Nobody did that for mine. I went back and did it, after. It was four years after. There was less to turn." For a while there is only the sound of him working. "There's a weight to a thing like this. I'll tell you what I know about it, friend, it's the only thing I know: whoever buried these never slept again on that side of the house."`,
      again: `"Laid down by somebody who minded."`,
      effects: [A(ASH, 5), { learn: 'sq_gang_minded' }],
      options: [back('look', '(Help him with the stones.)')],
    },
    after: {
      text: [
        { if: R('named'), text: `Number Two Road. The rails have been lifted and stacked, and there is a long bed of clean ballast with a kerb of old sleepers, and at the head of it the watch board from the halt itself, cut in half: eleven brass checks on eleven pegs, and under every number, burned in with a hot wire, a name. On a twelfth peg, by itself, hangs a halt watchman's tag with FAHY on it. The seven o'clock whistles when it passes here. It never used to.` },
        { if: R('guild'), text: `Number Two Road, and a stone with fresh paint: ELEVEN MEN OF THE LINE — MURDERED BY THE GUILD. There are flowers. Somebody has very recently scratched out one letter of GUILD and then, you would say, thought better of it.` },
        { text: `Number Two Road. The sleepers are back, the ballast is raked, and the rails run dead straight into the grass. If you did not know, you would not know. There is a jam jar at the end of the last sleeper with a sprig of something in it. It is changed every few days.` },
      ],
      again: `Number Two Road.`,
      options: [leave],
    },
  },
};

export const LINE_SIDE_DIALOGUES: DialogueDef[] = [d_sq_perrine, d_sq_ballast];

export const LINE_LAYS: Lay[] = [
  // ---- Winter Shares, asked down the Line
  {
    tree: 'd_rc_jide', at: ['hi'],
    options: [
      ask('sq.jide', 'You\'re in the Winter Shares.', 'sq_shares', Q(SH)),
      ask('sq.jide.wait', 'The Shares are short. Badly. It\'s nobody\'s theft.', 'sq_wait', ALL(Q(SH), KN('sq_sh_sum'), KN('sq_sh_jide'))),
    ],
    nodes: {
      sq_shares: {
        text: `"Ninety, so far." He looks round before he says it. "I want a new coil. Twelve more weeks, and the quarter on top, and it's bought." He raps the tank. "I'll tell you what bothers me. I put a hundred pounds of grain in here and I get nine of spirit, and I have never in my life got a hundred and twenty-five of anything. So I said to her, Perrine, where does the quarter come from? And she said, 'from the Shares, dear.'" He wipes his neck. "And I left it in. Because everybody's always had it. I thought, somebody cleverer than me must know."`,
        again: `"Somebody cleverer than me must know."`,
        effects: [{ learn: 'sq_sh_jide' }, { learn: 'sq_sh_quarter' }],
        options: [back('hi')],
      },
      sq_wait: {
        text: `He turns off a tap, and the copper ticks as it cools. "How short?" You tell him. He does it in his head, and you see the coil go. "If I walk over there this minute," says Jide, "I'm first in line. I get ninety, and the quarter." He could; it is forty steps. "And old Gerrit gets the tin." He turns the tap on again. "Tell her I'll stand at the back. But I'm standing where they can all see me do it. I'm not doing it for nothing."`,
        again: `"I'll stand at the back."`,
        effects: [{ learn: 'sq_sh_jide_waits' }],
        interject: [{ companion: ODILE, text: `"That man," Odile says when you are outside, "has just done for nothing what I have seen a central bank fail to do for four per cent."`, effects: [A(ODILE, 3)] }],
        options: [back('hi')],
      },
    },
    says: [
      { at: 'hi', if: S('shared'), text: `Jide Olatunji among his copper, with a bent old coil on the bench and a patch brazed on it. "It'll do another year," he says. "It'll have to." On the shelf over the stove there is a biscuit tin with three padlocks, and a man asleep underneath it, sitting up. "That's Tuesday's guard," says Jide proudly.` },
      { at: 'hi', if: S('run'), text: `Jide Olatunji among his copper, and a new coil on the still, bright as a trumpet. He does not hit it to make it ring. "I was fourth in the line," he says. "I got the lot. I got the quarter." He looks at it. "It's a good coil."` },
    ],
  },
  {
    tree: 'd_rc_nuno', at: ['again', 'intro'],
    options: [
      ask('sq.nuno', 'Perrine Vauclair takes the Shares at your counter.', 'sq_shares', Q(SH)),
      ask('sq.nuno.wait', 'The Shares are short. If you go first, East Halt gets nothing.', 'sq_wait', ALL(Q(SH), KN('sq_sh_sum'), KN('sq_sh_nuno'))),
      ask('sq.nuno.tag', '(Put a brass check on the bar: No. 24.)', 'sq_father', ALL(Q(RD), WHO)),
    ],
    nodes: {
      sq_shares: {
        text: `"Mondays." He tops up a cup that is already full. "Since two springs ago. She sits there, and she has a bun, and they line up. Forty this year who'd never heard of her last year: porters, a couple of the guards. I've a hundred and twenty in myself." He polishes the counter where she sits. "She comes up on the coach with an empty tin and she goes away with a heavy one, straight on to the halts. I thought that was the wrong way round, for a bank. But I keep a bar."`,
        again: `"I thought that was the wrong way round."`,
        effects: [{ learn: 'sq_sh_nuno' }, { learn: 'sq_sh_quarter' }],
        options: [back()],
      },
      sq_wait: {
        text: `Nuno Batista puts down his cloth. "A hundred and twenty is my roof," he says. He looks up at it. You can both see the sky, in one place. "What does old Gerrit have in?" Eleven Tolls, you say. He breathes out through his moustache for a long time. "My mother ran this bar the winter of sixty-one," says Nuno. "The guild men sat in that window and told her how sorry they were. All right. 'All right.' Same as Gerrit, to the Toll. But she's to stop having the bun."`,
        again: `"She's to stop having the bun."`,
        effects: [{ learn: 'sq_sh_nuno_waits' }],
        options: [back()],
      },
      sq_father: {
        text: `He picks it up to see what coin it is. "Twenty-four," he reads. "What's this, a cloakroom?" You tell him what the pay-book has against twenty-four. BATISTA, J. — PLATELAYER — ALSO MENDS BOOTS. Nuno stands there with the little brass thing in the palm of his hand, a broad man of fifty-one behind a clean bar. "He walked off," he says. "I was five. She told me he walked off. She said he was a man who couldn't stay in one place." It is a time before he can manage the next thing. "He was here? He was forty miles down the track? All the time?"`,
        again: `"All the time?"`,
        effects: [{ learn: 'sq_nuno_told' }, { trust: { npc: 'npc_rc_07', by: 20 } }, { xp: 40 }],
        interject: [
          { companion: ASH, text: `"The last boot was half done," says Ash. "The awl was in it still. He was mending somebody else's when it came." Nuno looks at him. "I'd want that told me," Ash says, "if he'd been mine." And Nuno Batista comes round the end of the bar and takes hold of him by both arms, and holds on.`, effects: [A(ASH, 8)] },
          { companion: TAMSIN, text: `"She told him he left," Tamsin says, out on the platform. "Forty-six years. Because it was easier than saying she didn't know." She has her fists in her pockets. "People should have to write it down when they decide things for you. They should have to sign it."`, effects: [A(TAMSIN, 4)] },
        ],
        options: [back('again', '(Leave the tag with him.)')],
      },
    },
    says: [
      { at: 'again', if: ALL(R('named'), KN('sq_nuno_told')), text: `There is a boot on the shelf behind the bar, between the bitters and the good glasses, with an awl standing in it. "Nobody's to finish it," says Nuno Batista. He pours you one without being asked. "Half the Line's been in to look at him. I tell them, that's my father. He's stopping here now."` },
    ],
  },
  {
    tree: 'd_rc_gerrit', at: ['again', 'intro'],
    options: [
      ask('sq.gerrit', 'You had your Winter Shares out early, two years running.', 'sq_shares', Q(SH)),
      ask('sq.gerrit.road', 'West Halt. Number Two Road. You\'d have been twenty-one.', 'sq_road', ALL(Q(RD), F('sq_ballast_seen'))),
    ],
    nodes: {
      sq_shares: {
        text: `"Boots, one year. The other year I buried my brother." He is not offended. "It's kept this halt, that tin. The length money stopped two springs back and we were done, and at midwinter she got down off the seven o'clock with it on her knees, same as ever, and paid us out. A quarter on top." He drinks. "I was line-keeper fifty years. I know what a length costs. I sat on this step and I thought, that quarter used to be ours: we put it in, out of the length money. So who's putting it in now?" He looks at you over the mug. "I thought it. And I went and bought boots."`,
        again: `"And I went and bought boots."`,
        effects: [{ learn: 'sq_sh_halt' }, { learn: 'sq_sh_quarter' }],
        options: [back()],
      },
      sq_road: {
        text: `The mug stops. He puts it down on the step, and turns it so that the handle is square. "I was on this length," says Gerrit Haas. "I'd a lamp and a red flag. Eleven nights the gang sat down on the rails at West Halt, because the guild had said a house apiece when the Line was through, and it was through, and there was no house. Eleven nights, nothing moved. There was a grain train standing at Kettle, and children crying from here to the sea. You could hear them. I had my ear on that rail every night, wishing they'd get up." He wipes his beard. "The twelfth morning I heard it in the rail. It carries, you know. It comes up the steel. I'd wished for it, and it came."`,
        again: `"It comes up the steel."`,
        effects: [{ learn: 'sq_gerrit_saw' }],
        options: [go('sq_road2', 'Who fired?')],
      },
      sq_road2: {
        text: `"The guild sent the carbines, in a crate. It didn't send anybody to hold them." He says it as if the words were stones and he were setting them down in a row. "It was the halt. It was nine men with families on West Halt platform. Then the grain train came through and I showed it a white light, and I had bread by dinner time." He looks at you with his very pale eyes. "I ate it. I want you to know that. If you're writing it down, put that we ate it."`,
        again: `"Put that we ate it."`,
        effects: [{ learn: 'sq_gerrit_saw' }],
        options: [back('again', '(Say nothing for a while.)')],
      },
    },
    says: [
      { at: 'again', if: S('shared'), text: `"Eleven Tolls I had in," says Gerrit, "and I've had four and a bit back, and my supper off Kofi's stall, and nobody's sorry at me." He seems, for Gerrit, almost giddy. "I've a mind to start putting one by."` },
      { at: 'again', if: S('run'), text: `"She came down on the Friday," Gerrit says. "With the tin on her knees. We were all on the platform. She got down and opened it, to show us." He looks into his mug. "I've known hard things done on this Line. I never saw one done so politely."` },
      { at: 'again', if: S('filled'), text: `Gerrit Haas has a key round his neck on a new bootlace, outside his shirt, where it can be seen. "I'm a bank," he says.` },
      { at: 'again', if: S('guild'), text: `"Got a paper from the guild," says Gerrit. "Says I owe it three Tolls and four, for having been given eleven." He has folded it very small. "I kept this length fifty years, and it was the first time any of them wrote to me."` },
    ],
  },
  // ---- Number Two Road
  {
    tree: 'd_rc_eamon', at: ['again'],
    options: [
      { id: 'sq.eamon', text: `Something's wrong. What is it?`, if: { quest: RD, status: 'none' }, next: 'sq_promise' },
      { id: 'sq.eamon.names', text: `I know who they are. And I know who fired.`, if: ALL(Q(RD), WHO, HOW), next: 'sq_decide' },
    ],
    nodes: {
      sq_promise: {
        text: `"Me? No." Eamon Fahy looks at his own hands. There is grey stone dust in the creases that is not from this shed. "Do you know why I'm any good at this? My grandfather, Colm Fahy. He'd the watch here in his day, and no patience, and he taught me on Number Two Road, the old siding out there, with a spanner as long as I was. Every bolt by its first name. And he made me promise one thing. I was seven. 'Eamon,' he says, 'you're never to lift Number Two. Not one sleeper.' I thought it was the drainage."`,
        again: `"I thought it was the drainage."`,
        options: [go('sq_lifted', 'And you lifted it.')],
      },
      sq_lifted: {
        text: `"I needed four good sleepers for the main. They're sound, they've had nothing over them in forty years." His voice goes on being ordinary with great effort. "I'd the third one out, and there was a boot. I thought, somebody's lost a boot. Then I had the fourth one out." He wipes his face with his forearm and leaves a grey stripe on it. "I've put a sheet over. I've told nobody. You go all over; you've seen dead people. Will you go and look? Somebody ought to, that isn't me, and that isn't from here. I want to know who they are. And I don't want to know, either. You'll have to do that part as well."`,
        again: `"I'd the third one out, and there was a boot."`,
        effects: [{ quest: RD, start: true }, { set: 'sq_ballast_seen' }],
        options: [{ text: '(Go and look.)', exit: true }],
      },
      sq_decide: {
        text: `He gets up off his board and stands there with his arms hanging. You tell him. Gang Number One, forty-four of them, that walked up from the delta with their own tools and put back every rail he has ever tightened. The eleven nights. The crate of carbines. You tell him that there were nine men on the platform, and that Halina's register has the receipt they signed, and he says, before you can, "Colm Fahy had the watch." You nod. "Aye," says Eamon. "He would have." He looks toward the siding. "He never lost a night's sleep on that side of the house. He couldn't. He slept in the kitchen. All my life he slept in the kitchen, sitting up." He turns round. "Well, you've done the knowing. Now what?"`,
        again: `"He slept in the kitchen."`,
        effects: [{ xp: 60 }],
        interject: [{ companion: ASH, text: `"I'll tell you what he'd have wanted," says Ash. "I'm in a position to know. He'd have wanted somebody to find it while he was living, and shout it down the street, so that he could stop holding the door." He has never sounded less like a man of the Choir. "I had that done for me. It was the worst hour of my life, and I've slept since."`, effects: [A(ASH, 5), { learn: 'sq_ash_speaks' }] }],
        options: [
          {
            id: 'sq.eamon.named', text: `Call the halt out. Everybody hears all of it: the eleven, and the nine.`,
            check: { skill: 'speech', dc: 60, mods: [{ if: KN('sq_casimir_holds'), dc: -15, why: 'Brodsky will hold the Line for an hour' }, { if: KN('sq_nuno_told'), dc: -10, why: 'one of them has a son coming down on the seven o\'clock' }, { if: KN('sq_gerrit_saw'), dc: -5, why: 'Gerrit will say that he ate the bread' }, { if: KN('sq_ash_speaks'), dc: -15, why: 'Ash will stand beside Eamon' }] },
            effects: NAMED, next: 'sq_named', fail: 'sq_named_hard', failEffects: [...NAMED, { set: 'sq_halt_split' }],
          },
          { id: 'sq.eamon.quiet', text: `Bury them properly, tonight, the two of us. Nobody else needs it.`, effects: BURIED, next: 'sq_quiet' },
          { id: 'sq.eamon.guild', text: `The bullets have the guild's mark on them. That's true. Say that, and stop there.`, effects: BLAMED, next: 'sq_guild' },
          { text: `Give me a little longer.`, next: 'again' },
        ],
      },
      sq_named: {
        speaker: 'narrator',
        text: `They come out on the platform in their work clothes, all nineteen families, and you read from the pay-book, number and name and trade. AFOLABI, SIX FEET FOUR, CARRIES. DRAGAN, COOKS, BADLY. BATISTA, ALSO MENDS BOOTS. Somewhere up the Line a train that should be here is standing still in the grass with its steam shut off, for the first time in Casimir Brodsky's life, on purpose. Then you turn the page over, and read nine more. You watch them land. FAHY. QUISPE. ORTEGA. Nobody leaves. An old man in the front has taken off his hat, and is looking into it. "My dad said they'd gone home," somebody says. "He said they got their houses."`,
        again: `Number, and name, and trade.`,
        interject: [
          { companion: ASH, text: `Ash says each of the eleven after you, quietly, half a breath behind, and the halt begins to do it too. When you come to the nine he does not stop. After a moment, nor do they. "Aye," Ash says, when it is over. "Them as well."`, effects: [A(ASH, 10)] },
          { companion: WREN, text: `"I'd have run," says Wren. She means Eamon, who is standing out in front by himself where everybody can see him. "He could've just put the sleepers back." She watches him a bit longer. "Fair."`, effects: [A(WREN, 3)] },
        ],
        options: [go('sq_named_after', '(Close the book.)')],
      },
      sq_named_hard: {
        speaker: 'narrator',
        text: `They come out on the platform, most of them, and you read from the pay-book, number and name and trade, and that part they stand for. Then you turn the page over and read the nine. "That's my father," a woman says, very loudly. "That's a dead man you're talking about." Half of West Halt walks off the platform with her. The other half stay where they are and will not look at one another, and the seven o'clock comes through the middle of it, on time, and stops for the flag, and nobody gets on. Eamon Fahy is still standing out in front. "Go on," he says to you. "You'd got to Ortega."`,
        again: `"You'd got to Ortega."`,
        interject: [{ companion: ASH, text: `Ash finishes it, when your voice gives out. He reads the last three names to the backs of the people going. "It isn't for them that walk off," he tells Eamon, after. "It's for them that'll come back by themselves, at night, to see if it's still there."`, effects: [A(ASH, 8)] }],
        options: [go('sq_named_after', '(Close the book.)')],
      },
      sq_named_after: {
        text: `They bury them where they lay, because, as Eamon says, it was well dug. He saws the halt's own watch board in two to make the headboard. When the eleven checks are up he goes into the house and comes back with an old brass tag, WH 2, and hangs it on a peg at the end by itself. He steps back and looks at it. "He can stand his watch out here," says Eamon Fahy. "Let him sit up with them for a change." Then he gives you a purse the halt cannot afford, and will not hear a word about it, and goes to look at a bolt.`,
        again: `"Let him sit up with them for a change."`,
        effects: [pay(90), { trust: { npc: 'npc_rc_10', by: 20 } }],
        options: [{ text: '(Leave him to his bolts.)', exit: true }],
      },
      sq_quiet: {
        text: `You do it in one night, with the lamp hooded: a proper depth, and the feet to the north as they were. He has made a box for each pair of hands' tools. He does not ask you to say anything and you cannot think what you would say. By four the sleepers are back, and the ballast is raked, and he goes along the rail on his knees and tightens every bolt. "That's them," says Eamon. He looks lighter, and older. "My aunt's one of the nine's daughters. She makes the bread." He picks up the lamp. "If I'm ever asked, I'll say it. I don't suppose I'll be asked." At the shed door he stops. "I'll be sleeping in the kitchen tonight," he says, and tries to make it sound like a joke.`,
        again: `"I don't suppose I'll be asked."`,
        effects: [pay(60)],
        interject: [
          { companion: ASH, text: `Ash has dug as much as anyone. He puts his robe on again over the dirt. "It's better than it was," he says. "They're lying deeper. So is it." He walks ahead of you all the way back to the platform.`, effects: [A(ASH, -5)] },
          { companion: TAMSIN, text: `"So now there's two of us who know, and one of them's him," Tamsin says. "That isn't quiet. That's just him carrying it by himself."`, effects: [A(TAMSIN, -4)] },
        ],
        options: [{ text: '(Walk back in the dark.)', exit: true }],
      },
      sq_guild: {
        text: `"It's true," says Eamon slowly. "They sent the crate." He is a truthful man, and you watch him walk all round it, looking for the loose bolt. The halt hears it on the platform, from you, with the flattened round on your palm, and West Halt, which has been hungry and ashamed for two years, stands up straight. By the evening there is a stone. By the end of the week East Halt has sent flowers, and the stall has stopped selling to guild men. Halina Wrona sends one line down by the wire. NOT WHAT THE REGISTER SAYS. H.W. "She'd know," says Eamon. He folds it into his cap. "It's done them good. Look at them. I never saw them look like that." He has not looked at the stone himself, that you have noticed.`,
        again: `NOT WHAT THE REGISTER SAYS.`,
        effects: [pay(80), { set: 'sq_halts_angry' }],
        interject: [
          { companion: ASH, text: `"You gave them somebody else to hate," Ash says. "It's a warm thing, that. I lived on it eleven years." He does not say it as an accusation. "It'll not feed the ones under the stone."`, effects: [A(ASH, -8)] },
          { companion: ODILE, text: `"Every word of it was so," says Odile. "I should have been proud of that sentence, once. I should have framed it."`, effects: [A(ODILE, -2)] },
        ],
        options: [{ text: '(Leave them to their stone.)', exit: true }],
      },
    },
    says: [
      { at: 'again', if: R('named'), text: `Eamon rolls out from under the handcar. He looks as though he has slept, lying down, in a bed. "The seven o'clock blows for them now," he says. "I didn't ask Willem to. He just does it." He listens a moment, as if it might be along. "What can I do for you?"` },
      { at: 'again', if: { quest: RD, status: 'none' }, text: `The handcar is up on its blocks with a wheel off, and Eamon is not under it. He is sitting on his board with his back against the wall, looking at his hands. "What?" he says. It takes him a moment to find his grin, and it doesn't fit.` },
      { at: 'again', if: R('guild'), text: `Eamon wipes his hands. "They're sending a man from Four Ways to ask about the stone," he says. "The guild is. He'll want to know who had the watch that morning. It's written down, isn't it, somewhere? It's always written down." He rolls back under the handcar, and does not go on with the bolt.` },
    ],
  },
  {
    tree: 'd_rc_halina', at: ['again', 'intro'],
    options: [ask('sq.halina', '(Show her the checks.) Gang Number One. Who were they?', 'sq_gang', ALL(Q(RD), { item: 'k_sq_tags' }))],
    nodes: {
      sq_gang: {
        text: `She does not touch them. She reads the rims through a glass. Then she goes to the bottom of the cupboard, under the spare fuses, under a folded flag, and brings out a register so old that the guild's name is not in it. "The gang had its own book. Numbers and names and what each man could do, because the paymaster could not tell them apart and was too lazy to learn." She opens it flat. "I was seventeen. I had the lamp-boy's post. It was my first month." She finds the page without looking for it. "Occupation, permanent way, West Halt section. Eleven nights. And then, in the stationmaster's hand: SECTION CLEAR. Pasted in behind it is a receipt: CARBINES, NINE, ON LOAN. Nine signatures, some of them crosses. "I asked him where they had gone, and he said I would do well in signals if I wrote down what happened, and did not ask what it was."`,
        again: `SECTION CLEAR.`,
        effects: [{ learn: 'sq_gang_names' }, { give: 'k_sq_paybook' }],
        options: [go('sq_gang2', 'And did you?')],
      },
      sq_gang2: {
        text: `"Forty years." She closes it, and squares it on the desk, and then does something you would not have thought she could do: she pushes the Line's property across the table to a stranger. "I have never written a lie in a register. I have been very proud of that. It has taken me until this evening to see that a register can be true on every line and still be holding its tongue." She picks up her pen. "Read them out loud somewhere. Number 38 used to bring me an apple."`,
        again: `"Number 38 used to bring me an apple."`,
        effects: [{ learn: 'sq_gang_names' }],
        interject: [{ companion: NINE, text: `Nine has been standing extremely still. "A record may be true on every line," it repeats, "and still be holding its tongue. I should like leave to copy that. I have a file it belongs at the head of."`, effects: [A(NINE, 6)] }],
        options: [back('again', '(Take the book.)')],
      },
    },
  },
  {
    tree: 'd_rc_brodsky', at: ['again'],
    options: [ask('sq.brodsky', 'Number Two Road, at West Halt. You were born there.', 'sq_mother', ALL(Q(RD), F('sq_ballast_seen')))],
    nodes: {
      sq_mother: {
        text: `He closes the watch. "I was twelve." The clock outside his window is loud. "My mother kept the length. She had fed that gang for a fortnight: she carried them soup, on the track, with her own children hungry, and she told the guild's man what she thought of him. And on the twelfth morning, when it was finished, everybody went indoors. All of them. So she went out with a shovel. She said that a length was a length. She laid them out and she put the road back over them, and she was three days doing it, and I held the lamp." He looks at the hand with the missing finger-end. "I thought: if there had been a law, and a clock, and everybody afraid of the same thing. That is all I have ever thought. You see I have not had many ideas."`,
        again: `"And I held the lamp."`,
        effects: [{ learn: 'sq_casimir_told' }, { learn: 'sq_gang_minded' }],
        options: [ask('sq.brodsky.hold', 'If it\'s read out at West Halt, would you hold the trains?', 'sq_hold'), back('again', '(Leave him with the clock.)')],
      },
      sq_hold: {
        text: `"Hold the Line." He looks at you as if you had asked him to take off his skin. For quite some time he says nothing at all, and the wire chatters, and he lets it. Then he pulls the timetable toward him, the big one, the one that hangs in every halt, and takes a ruler, and rules a line across an hour of it, from edge to edge. In the space he writes, in his square capitals, PERMANENT WAY. "One hour," says Casimir Brodsky. His voice is not quite steady. "They will ask me why at Four Ways. I shall tell them the instrument is perfectly all right."`,
        again: `PERMANENT WAY. One hour.`,
        effects: [{ learn: 'sq_casimir_holds' }, { xp: 40 }],
        options: [back('again', '(Thank him. He does not look up.)')],
      },
    },
  },
  {
    tree: 'd_rc_tagboard', says: [
      { at: 'look', if: R('named'), text: `Half a watch board, sawn off clean: the brass tags on their pegs, WH 1 to WH 9, moved up close together to fit. The other half stands at the head of Number Two Road.` },
    ],
  },
  {
    tree: 'd_rc_willem', says: [
      { at: 'again', if: R('named'), text: `"I blow at West Halt now," says Willem Visser. "Coming in, and going out. Kask wants to know who authorised the steam." He tears the loaf and gives you the bigger half. "I told him Gang Number One."` },
    ],
  },
];
