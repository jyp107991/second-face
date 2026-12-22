import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { A3_OPEN } from '../world/a3_conds';
import { A, ASH, ILYA, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, F, go, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';

/**
 * A side quest of Shale's caravan post, once the road has turned home (Act 3): By Hand (a carrier's satchel, two years in a
 * ditch, and four letters in it that have lost their covers).
 */

const POST = 'q_a3_letters';
const E = (v: string) => F('a3_letters', v);
const open = (tree: string, name: string): Effect => ({ event: 'dialogue', data: { tree, name } });
const READ: Cond = ALL(KN('sq_let_two'), KN('sq_let_salt'), KN('sq_let_mare'), KN('sq_let_last'));
const GIVEN = (k: string) => KN(`sq_gave_${k}`);
const ON: Cond = Q(POST);

const postEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'a3_letters', value: v }, TEL('a3_letters', text), ...more];

const d_sq_satchel: DialogueDef = {
  id: 'd_sq_satchel', owner: 'narrator',
  start: [{ node: 'bag' }],
  nodes: {
    bag: {
      text: [
        { if: READ, text: `Four letters, drying on the step with a stone on each. Not one of them has a name on it. One is about two days, and one is about a sack of salt; one's about a mare. The last is in pencil.` },
        { text: `You sit down on the step of the caravan post with it across your knees. The leather has gone like bark. Inside, the covers have turned to a grey porridge, and it takes you a quarter of an hour with the blade of a knife; and there at the middle, as dry as the day that they went in, are four sheets of paper folded small. He'd wrapped them in his shirt.` },
      ],
      again: `Four letters, folded small.`,
      options: [
        { id: 'bag.two', text: `(Unfold the first.)`, if: NOT(KN('sq_let_two')), next: 'two' },
        { id: 'bag.salt', text: `(Unfold the second.)`, if: ALL(KN('sq_let_two'), NOT(KN('sq_let_salt'))), next: 'salt' },
        { id: 'bag.mare', text: `(Unfold the third.)`, if: ALL(KN('sq_let_salt'), NOT(KN('sq_let_mare'))), next: 'mare' },
        { id: 'bag.last', text: `(Unfold the last.)`, if: ALL(KN('sq_let_mare'), NOT(KN('sq_let_last'))), next: 'last' },
        { id: 'bag.two.r', text: `(Read the one about the two days again.)`, if: ALL(READ, NOT(GIVEN('two'))), next: 'two', repeat: true },
        { id: 'bag.salt.r', text: `(Read the one about the salt again.)`, if: ALL(READ, NOT(GIVEN('salt'))), next: 'salt', repeat: true },
        { id: 'bag.mare.r', text: `(Read the one about the mare again.)`, if: ALL(READ, NOT(GIVEN('mare'))), next: 'mare', repeat: true },
        { text: '(Fold them up.)', exit: true },
      ],
    },
    two: {
      text: `It's a round, careful, schoolroom hand. 'We never told them what you were called, so I will just put, to the girl with the fever. We said two days. You were too hot to hold, and she had a tent, and such clean hands. And the driver would not wait. And then there was the bridge, and they only let you over it the one way. I have said two days every day since. Your dad has stopped telling me how many it is. It's Tannery Steps, it's the fourth door, he's painted it blue so you would see it. Your place is laid. He says that I'm being foolish. It's him that lays it.'`,
      again: `'We said two days.'`,
      effects: [{ learn: 'sq_let_two' }],
      interject: [{ companion: TAMSIN, text: `Tamsin has read it over your arm. "He painted it blue," she says. "In case she was just going past." She goes and looks very hard at the horses.`, effects: [A(TAMSIN, 4)] }],
      options: [back('bag', '(Put a stone on it.)')],
    },
    salt: {
      text: `This is a quick black slope, somebody who has kept books. 'I told you that you'd a face for walls. You'd no such thing. You had your mother's face. But you were twelve and you had grown four inches since the harvest, and they'd had the tall lads out on the toll road that winter, and two of them came home over a horse. I could only think of the one sort of people who would never put a gun in your hand. And I sent the salt with you so they'd think I was getting rid. You don't pay someone to take a thing you want. It was all we had. I'd have sent two.' It isn't signed. There is the print of a dog's paw on it, in ink, as if one had walked across.`,
      again: `'You don't pay someone to take a thing you want.'`,
      effects: [{ learn: 'sq_let_salt' }],
      interject: [{ companion: ODILE, text: `"That took her eight or nine goes," says Odile, who is looking at the hand and not the words. "One doesn't get it so short at the first." She gives it back to you. "I should have liked to have had a letter like that," Odile says.`, effects: [A(ODILE, 6)] }],
      options: [back('bag', '(Put a stone on it.)')],
    },
    mare: {
      text: `Somebody has written it leaning on a gate. 'To her that said, "Not behind her." You'll remember that you gave me a dead horse. You wouldn't take a Toll for her. You said she would not see the month out, only let her lie on some grass. Well, we've got grass. She has lain on it. She has eaten it. She ate the wife's washing. And on Tuesday she had a filly, which was not expected by anyone, and least of all by her. It is brown and it bites. It's got your way of looking at a person. The wife says that it's yours by rights. We are the last farm before the water. Come when it's weaned, and bring a rope.'`,
      again: `'It is brown and it bites.'`,
      effects: [{ learn: 'sq_let_mare' }],
      options: [back('bag', '(Put a stone on it.)')],
    },
    last: {
      text: `The last was never in a cover. It's in pencil, on the back of a way-sheet, and it goes downhill. 'Ruth. This one's not for posting, so you needn't frank it. I've gone and put my foot down a hole like a townsman. You're just over the rise, I can see your lamp. I've shouted. The wind's wrong. I have got all of them dry, they're under me. It seems a daft thing to put on paper when I was going to be there for my breakfast, but I have been going to say it for six years, and every time I get in at that door I find I've only told you what the roads were like. The roads have been very good. I always come round by Shale, you know. It isn't on the way to anywhere. You could put that in with my wages. The lamp's' And that is all.`,
      again: `'It isn't on the way to anywhere.'`,
      effects: [{ learn: 'sq_let_last' }],
      interject: [
        { companion: ILYA, text: `Ilya cannot have read it. He has seen you read it. "Whose," he says. You tell him. He looks across at the woman behind the counter, who is counting feed sacks. "There was one I couldn't read," says Ilya. "Eleven years I had it." He takes his hat off, and puts it on. "Tell her," he says.`, effects: [A(ILYA, 6)] },
        { companion: ASH, text: `"He'd have been cold," Ash says. "And he spent it on that." He holds the pencilled sheet for a minute, flat, on his palm. "Ezekiel Tarn."`, effects: [A(ASH, 6)] },
        { companion: KES, text: `"Six years," says Kes. Her voice has gone up. "He told her about the roads. For six years! Obviously he — oh, I hate everyone." She wipes her nose on her wrist. "I'm never going to do that. I'm going to say it straight away. I'll be unbearable."`, effects: [A(KES, 7)] },
      ],
      options: [back('bag', '(Put a stone on it.)')],
    },
  },
};

const d_sq_aloud: DialogueDef = {
  id: 'd_sq_aloud', owner: 'narrator',
  start: [{ if: F('a3_letters'), node: 'done' }, { node: 'bar' }],
  nodes: {
    done: { text: `The long table at Mags's.`, again: `The long table at Mags's.`, options: [leave] },
    bar: {
      text: `Word gets about. By eight o'clock there is nobody in Shale who isn't at Mags Durrow's, and a good many who aren't from Shale. Somebody has gone up to the orchard, and there are two novices by the door, a girl with a braid and a big lad, sitting very straight. There's salt dust on the coats along the back wall: the Wheel's in. Nell has put a lamp on the end of the bar. "It's only that they've come late," Ruth Avel says to the room. She's got her good shirt on. "We can't tell who they're for. So you're to say, if it's you." She sits down. Everybody looks at you, and it goes so quiet that you can hear Old Pardo swallow.`,
      again: `"You're to say, if it's you."`,
      options: [
        { id: 'aloud.three', text: `(Read them three. The one in pencil stays in your pocket till she's by herself.)`, if: NOT(GIVEN('last')), next: 'three' },
        { id: 'aloud.four', text: `(Read them all four, the way they came.)`, if: NOT(GIVEN('last')), next: 'four' },
        { id: 'aloud.rest', text: `(Read them.)`, if: GIVEN('last'), next: 'three' },
      ],
    },
    three: {
      text: `You read out the one about the mare, first, to get your voice. There's laughing by the end of the second line; and three separate men stand up at once and say that it's theirs. "It is not," says a woman at the back, not loudly. Mirren Tarrow has got to her feet, and has nowhere to put her hands. "'Not behind her,'" she says. "That's me. I said that." You have to give her the paper, because she doesn't look as if she would believe it otherwise. Then you read the one about the salt. No one laughs. When you have done, nobody stands up. A big lad by the door is looking at the floor between his boots, and there is water running off the end of his nose; and beside him the girl with the braid has taken hold of his sleeve. She holds on to it all through the next one. She holds on to it until you get to the blue.`,
      again: `She holds on to it until you get to the blue.`,
      options: [go('claims', '(Stop reading.)')],
    },
    four: {
      text: `You read out the one about the mare, and there's laughing, and Mirren Tarrow has to stand up at the back in front of everybody and be happy. You read the one about the salt; a big lad by the door looks down at the floor, and doesn't look up. You read the one about the two days, and the girl beside him says, "Oh," as though she had been pinched. And then you unfold the one in pencil. "'Ruth,'" you read; and it's too late to stop. You read it all, to the place where it leaves off. Nobody breathes. Ruth Avel is sitting quite upright in her good shirt, in front of every soul she knows, with two red patches on her face. "Thank you," she says, to no one. She gets up, and goes out, and closes the door behind her very carefully, so as not to let the draught in.`,
      again: `"'Ruth,'" you read; and it's too late to stop.`,
      effects: [{ learn: 'sq_ruth_shamed' }, { memory: { npc: 'npc_sh_13', tag: 'read_hers_out', valence: -30, strength: 90 } }],
      interject: [
        { companion: TAMSIN, text: `"That was hers," says Tamsin. She has gone white. "That was just for her. He couldn't have meant —" She shoves her stool back, and goes out after Ruth, and you hear her feet running.`, effects: [A(TAMSIN, -9)] },
        { companion: ODILE, text: `"No," says Odile, close by you, under her breath. "Oh, my dear. No."`, effects: [A(ODILE, -7)] },
      ],
      options: [go('claims', '(Fold it up.)')],
    },
    claims: {
      text: `After that nobody wants to go home. People have started to talk to each other in low voices, and about odd things. Old Pardo is telling a militiaman about a woman whom he once wrote to for a year. Hesper Lockett has asked Nell if there's any paper. "I thought it was me," says a man you don't know, with a broken nose. "The salt one. I knew it wasn't. I was never any taller than this. But I thought it was, all the way down to the bottom." You look round the room. There are thirty people in it; and you would say, from their faces, that there had been about thirty letters.`,
      again: `There had been about thirty letters.`,
      effects: postEnd('aloud', 'I read a dead man\'s post out loud in the bar at Shale, and let whoever it fitted stand up.',
        { news: { tag: 'a3_letters', text: 'they read out some letters at Mags\'s in Shale that were two years in a ditch, and half the Sallow has gone home to write one', valence: 13, size: 4, at: 'shale' } }),
      interject: [
        { companion: NINE, text: `"I have never cared for the reading aloud of documents," Nine says. "It has generally been a list." It is looking at the thirty people, one after another, with the dark lens and the lit one. "I had not realised that it could be done in the other direction," says Nine.`, effects: [A(NINE, 10)] },
        { companion: WREN, text: `"He'd give the girl a biscuit," says Wren. "Tarn. On the west road. He'd look right at the bush she was in, and he'd put a biscuit down on a stone, and he'd say, 'Good evening, bush.'" She finishes somebody else's drink. "She never robbed him," says Wren. "She'd like that put down."`, effects: [A(WREN, 7)] },
      ],
      options: [go('claims_ii', '(Go and find Ruth.)')],
    },
    claims_ii: {
      text: [
        { if: KN('sq_ruth_shamed'), text: `She is out by the wagons, in the dark, putting a feed-bag on a horse that's got one on already. "You weren't to know," says Ruth Avel. It is a lie, and a kind one. "Well, you were. It'd got my name on. It's the only one that had." She holds out her hand for it, without turning round, and you put it into it. She counts seventy Tolls out of the post's tin by touch. "They all looked at me," Ruth says to the horse. "I'd have liked just to be the first one to know."` },
        { if: GIVEN('last'), text: `She is out by the wagons, in the dark, with her hand on a horse. "I could hear it from here," says Ruth Avel. "I heard them laugh at the mare. He'd have liked that; he'd carried it, he'd have wanted to know what was in it that weighed so much." She counts seventy Tolls out of the post's tin. "There was a man came out here and asked me what it costs to send a letter to a person who might be dead," she says. "I said that it was the same."` },
        { text: `She is out by the wagons, in the dark, with her hand on a horse. You give her the one in pencil. You hold the lantern, and you look the other way, at the stars, of which there are a great number. It takes her a long time; it's not a long letter. "'It isn't on the way to anywhere,'" says Ruth Avel. "No. It isn't. I used to say that to him! I'd say, 'What do you want to come all round here for?' And he'd say that the roads had been very good." She's laughing. She has got both hands over her face. "I wrote to twenty-six people," Ruth says, "and I told them that he was a thief." Before you go she makes you take seventy Tolls out of the post's tin.` },
      ],
      again: `Ruth Avel, by the wagons, in the dark.`,
      effects: [pay(70)],
      options: [{ text: '(Stay till the lamp needs oil.)', exit: true }],
    },
  },
};

const d_sq_ditch: DialogueDef = {
  id: 'd_sq_ditch', owner: 'narrator',
  start: [{ if: F('a3_letters'), node: 'done' }, { node: 'grave' }],
  nodes: {
    done: { text: `A heap of white stones by the west road, and a hook on a post.`, again: `A hook on a post.`, options: [leave] },
    grave: {
      text: `You go out there together with a spade, you and Ruth Avel, as it's getting light. It is three miles. There isn't much to bury, and what there is weighs nothing. The road comes over a rise just here; and when you straighten your back you find that you can see the caravan post, and its lamp, as plain as anything, close enough to hit with a stone. Ruth has seen it, too. She lays the satchel down on him with the flap done up. "What's late is late," she says. "They've all of them got over whatever it was." She has a white stone in her hand. She doesn't put it down.`,
      again: `"What's late is late."`,
      options: [
        { id: 'ditch.tell', text: `One of them's for you.`, if: NOT(GIVEN('last')), next: 'yours' },
        { id: 'ditch.cover', text: `(Say nothing. Put the first stone on.)`, next: 'cover' },
      ],
    },
    yours: {
      text: `"I know it is," says Ruth. You hadn't expected that. "It would be. He'd been three miles off, all night, and he'd a pencil." She is looking down at the bag, and her face is working. "If it's what the roads were like, then I know what they were like. And if it's not, then what am I to do with it? I've got to get up in the morning. I've four wagons." The sun comes over the edge of the pan, and gets in everyone's eyes. "Does he say it?" says Ruth Avel. "Don't tell me what. Only, does he?" Yes, you tell her. He does. She nods her head several times. And she stoops, and puts the white stone on the flap of the satchel, as gently as if it might wake. "That'll do me," says Ruth.`,
      again: `"Does he say it?"`,
      effects: [{ learn: 'sq_ruth_heard' }],
      interject: [
        { companion: ILYA, text: `Ilya has gone up the rise, and is standing with his back to the pair of you, between the ditch and the wind. When it is finished he comes down and does the heavy stones.`, effects: [A(ILYA, 6)] },
      ],
      options: [go('cover', '(Hand her the next one.)')],
    },
    cover: {
      text: `It takes about an hour. You use all of the white ones, so that it'll show at night. When it's done, Ruth Avel goes round behind the wagon and comes back with an iron hook, the kind that you hang a bag on, and a post; and she drives the post in at the head of it, and screws the hook in. "It was by my door for six years," she says. "I took it down. I threw it in the yard." She gives the post a shake, to see if it will bear weight. Then she looks along the road, both ways, from habit. "He'd have been in for breakfast," says Ruth. She has the wagons to see to, and she gives you a lift back as far as the wells, and sixty Tolls, and she talks, the whole of the way, about what the road's like.`,
      again: `"He'd have been in for breakfast."`,
      effects: postEnd('buried', 'I buried Ezekiel Tarn by the west road at Shale with the post under his arm, and three people are still waiting to hear.',
        { news: { tag: 'a3_letters', text: 'that carrier that robbed the post at Shale never robbed it; he was in the ditch three miles off, with the whole of it under him', valence: 5, size: 3, at: 'shale' } }, { memory: { npc: 'npc_sh_13', tag: 'helped_her_bury_him', valence: 25, strength: 85 } }, pay(60)),
      interject: [
        { companion: TAMSIN, text: `Tamsin hasn't helped with the stones. "There's a door somebody painted blue," she says. She sounds as if she couldn't get enough air. "They're still laying it. And we know, and she doesn't, and we've just — put a rock on it." She looks at you until you have to look away.`, effects: [A(TAMSIN, -14)] },
        { companion: ASH, text: `"The dead keep their own," Ash says, when he has said the name. "But I don't know that those were his, friend. He'd only got the carrying of them." He looks back at it several times along the road.`, effects: [A(ASH, -6)] },
        { companion: NINE, text: `"Three items, undelivered," Nine says. "I have marked them so. I do find that I would sooner have had another word."`, effects: [A(NINE, -5)] },
      ],
      options: [{ text: '(Ride back with her.)', exit: true }],
    },
  },
};

export const POST_SIDE_DIALOGUES: DialogueDef[] = [d_sq_satchel, d_sq_aloud, d_sq_ditch];

/** (a letter for somebody who has died since is as delivered as it will ever be) */
const DEAD = (map: string, npc: string): Cond => ANY({ dead: `${map}/${npc}` }, { dead: npc });
const THREE_GIVEN: Cond = ALL(ANY(GIVEN('two'), DEAD('orchard', 'npc_or_02')), ANY(GIVEN('salt'), DEAD('orchard', 'npc_or_03')), ANY(GIVEN('mare'), DEAD('wheel', 'npc_wh_03')), ANY(GIVEN('two'), GIVEN('salt'), GIVEN('mare')));

export const POST_LAYS: Lay[] = [
  {
    tree: 'd_sh_ruth', at: ['intro'],
    options: [
      offer('sq.ruth.bag', '(There\'s a satchel on the counter, stiff with mud.)', 'sq_bag', POST, A3_OPEN),
      { id: 'sq.ruth.sit', text: `(Sit down on the step with the satchel.)`, if: ON, effects: [open('d_sq_satchel', 'The satchel')], exit: true, repeat: true },
      ask('sq.ruth.tarn', 'What was he like?', 'sq_tarn', ON),
      ask('sq.ruth.late', 'Would they want them, two years late?', 'sq_late', ON),
      { id: 'sq.ruth.hers', text: `(Give her the one in pencil.)`, if: ALL(ON, KN('sq_let_last'), NOT(GIVEN('last'))), next: 'sq_hers' },
      { id: 'sq.ruth.posted', text: `That's all of them. Each to the one it was for.`, if: ALL(ON, THREE_GIVEN, GIVEN('last')), next: 'sq_posted' },
      { id: 'sq.ruth.aloud', text: `Read them out, at Mags's. All of them together. Whoever it fits can stand up.`, if: ALL(ON, READ, NOT(ANY(GIVEN('two'), GIVEN('salt'), GIVEN('mare')))), next: 'sq_aloud' },
      { id: 'sq.ruth.bury', text: `He kept them dry for two years. Let him keep them.`, if: ALL(ON, READ, NOT(ANY(GIVEN('two'), GIVEN('salt'), GIVEN('mare'), GIVEN('last')))), next: 'sq_bury' },
    ],
    nodes: {
      sq_bag: {
        text: `"A goat found it," says Ruth Avel. She has got it on a sack, so as not to mark the counter, and she's standing a yard away. "Three miles out, on the west side. There's a ditch. There's a — it's him, all right; it's his boots." She has to begin again. "Zeke Tarn. He had the west round. And two years ago, in the back-end, he never came in; and I gave it a month, and I thought, well, that's that. I wrote to everyone who'd posted. I wrote to twenty-six people. I said that the carrier had robbed the post, and the post was sorry." She looks at the satchel. "He'd got a hook by that door for it," she says. "I took it down."`,
        again: `"A goat found it," says Ruth Avel.`,
        options: [
          { id: 'sq.ruth.take', text: `Then let's see what he was carrying.`, if: { quest: POST, status: 'none' }, effects: [{ quest: POST, start: true }], next: 'sq_open' },
          back('intro', 'I\'m sorry.'),
        ],
      },
      sq_open: {
        text: `"That's what it is," says Ruth. "The covers have gone to porridge. You can't tell who any of them's for; not without you read what's in them. And I've been on this post for fourteen years. I have never opened a letter in my life that hadn't got my name on it." She holds out her hands in front of her, and turns them over. They're not quite clean. "I can't," Ruth Avel says. "I got as far as the buckle. You do it. You go and sit on the step. And you needn't tell me what they say; only who."`,
        again: `"Only who."`,
        interject: [{ companion: ODILE, text: `"I have opened hundreds," says Odile to her, with sympathy. "Professionally. One uses a kettle. It's nothing like so interesting as you'd suppose, they're nearly all about money." And then, a little way off, to you: "Nobody has ever minded it so much as that. I feel rather as if I'd been to a church."`, effects: [A(ODILE, 4)] }],
        options: [back('intro', '(Take it.)')],
      },
      sq_tarn: {
        text: `"Quiet. Long. He'd stoop for the door when he'd no need to." She has taken up a pen, and put it down again. "He'd hang his bag up. And he'd stand there, with his hat, and I'd say, 'Well?' And he'd tell me about the roads. He knew them like you'd know somebody's face. 'There's a new crack by the culvert, Ruth.'" She shakes her head at it. "I'd say to him, 'Zeke, what do you come all round by here for? You could cut across by the pumps and be home a day sooner.' He'd say he liked the hill." Ruth looks out of the window. It is a flat, white, and perfectly empty country, as far as you can see. "What hill?" says Ruth.`,
        again: `"What hill?" says Ruth.`,
        effects: [{ learn: 'sq_tarn_hill' }],
        options: [back('intro')],
      },
      sq_late: {
        text: `"I've thought of nothing else." She counts it off on the edge of the counter. "Say it's money owed; well, they've paid it or they've not. Say somebody's ill. Then they're better, or they aren't. It's all happened. I might only be going round knocking on people's doors to tell them what it was they'd missed." She straightens the scales, which are straight. "And I thought, if it was me. If there was somebody who'd had something to say to me two years ago." There is a silence. "I'd be livid," says Ruth Avel. "I'd want it that minute."`,
        again: `"I'd want it that minute."`,
        options: [back('intro')],
      },
      sq_hers: {
        text: `She knows the hand from across the counter. She wipes her fingers, one after another, on her shirt. "It's not got a cover," says Ruth. "No," you say. She reads it standing up, with her lips moving. You watch a wagon being loaded. When you look round she has gone back to the start. "'It isn't on the way to anywhere,'" says Ruth Avel. "It isn't. I used to tell him that!" She's laughing; she has got the back of her hand pressed against her mouth. "I could see the lamp from there, he says. I'd have been doing the feed bills. I'd have been sat here, doing the feed bills." She folds it up along its creases and puts it inside her shirt. It isn't a minute before she has it out again.`,
        again: `"It isn't. I used to tell him that!"`,
        effects: [{ learn: 'sq_gave_last' }, { memory: { npc: 'npc_sh_13', tag: 'gave_her_hers', valence: 40, strength: 95 } }],
        interject: [
          { companion: WREN, text: `"He'd put a biscuit down for the girl," says Wren, to the floor. "On the west road. He'd say, 'Good evening, bush.'" Ruth Avel stares at her. "So that's where they were going," says Ruth.`, effects: [A(WREN, 7)] },
        ],
        options: [back('intro', '(Give her a minute.)')],
      },
      sq_posted: {
        text: `"All of them?" You tell her who. She won't be told what. She writes it into the post book, in a clear hand, four lines, with the date that they were handed in and the date that they were handed over; and under 'By whom' she puts, each time, 'E. Tarn'. "It's the longest that anything's ever been on the road," says Ruth. "But it's not lost. I'll have to write to twenty-six people." By the door there is a new screw in the wall, and an iron hook on it, and on the hook an old satchel, oiled. It's the first thing you see as you come in. She gives you ninety Tolls. "That's his," says Ruth Avel. "It's what I owed him. He'd have only spent it on biscuits."`,
        again: `"It's not lost."`,
        effects: postEnd('posted', 'I put four letters into the hands that they were written to, two years late, by Ezekiel Tarn.',
          { news: { tag: 'a3_letters', text: 'the west post came in at Shale, two years late, and every letter in it got to where it was going', valence: 15, size: 4, at: 'shale' } }, pay(90)),
        interject: [
          { companion: ILYA, text: `"He got them in," says Ilya. He stands a good while in front of the hook. When you go he touches the brim of his hat to it, as one does to a man who's sitting down.`, effects: [A(ILYA, 7)] },
          { companion: NINE, text: `"Delivered," says Nine. It says the word again. "I have been keeping entries for a hundred and twenty years, and I could count on this hand the number that I have been able to close with that."`, effects: [A(NINE, 8)] },
        ],
        options: [{ text: '(Mind the hook, going out.)', exit: true }],
      },
      sq_aloud: {
        text: `"Out loud?" She is really shocked. "In front of people?" She thinks about it for the time that it takes to lace a boot. "Well, they're not anybody's, are they? They haven't got a name on. They're lost property," says Ruth slowly. "You put lost property out where folk can see it." She has begun to look for her good shirt. "There's one of them that you'd gone quiet over," says Ruth Avel. "I'll not ask."`,
        again: `"You put lost property out where folk can see it."`,
        options: [
          { id: 'sq.ruth.aloud.go', text: `Tonight, then. At eight.`, effects: [{ until: 20 }, open('d_sq_aloud', 'Mags\'s')], exit: true },
          back('intro', 'Let me think about it.'),
        ],
      },
      sq_bury: {
        text: `She doesn't answer for a while. "That'd be the easy one," says Ruth. "I'm not saying that it's wrong. It's been two years; there's nobody waiting by the door." She has taken hold of the buckle, and she's working the mud out of it with her thumbnail. "I should like him to have something to hang on to," she says. "I'll get a spade."`,
        again: `"I'll get a spade."`,
        options: [
          { id: 'sq.ruth.bury.go', text: `(Go with her. The letters go with him, and nobody else hears of them.)`, effects: [{ until: 6 }, open('d_sq_ditch', 'The west road')], exit: true },
          back('intro', 'Wait. Not yet.'),
        ],
      },
    },
    says: [
      { at: 'intro', if: E('posted'), text: `"Caravan post. Mind the hook." Ruth Avel has a stack of letters beside her as high as the scales. "Those are the answers," she says. "Twenty-six. They all wrote back. There's a man at Low Landing says that he never thought it was him; he says he'd once seen Zeke Tarn walk a mile to give back a pencil." She lines up the edges. "I'm reading him one a night," says Ruth.` },
      { at: 'intro', if: ALL(E('aloud'), KN('sq_ruth_shamed')), text: `"Caravan post." Ruth Avel is civil. She does not look up. "It's been very busy; they've all started writing." Somebody at the wells says something, as you stand there, about the hill, and somebody laughs, quite kindly; and the back of her neck goes red. "They mean it well," says Ruth. "What'll it be?"` },
      { at: 'intro', if: E('aloud'), text: `"Caravan post, and you'll have to wait your turn." There has been a queue since first light, nine or ten at a time, and all of them holding a piece of paper as if it were hot. "It's been like this since that night," says Ruth Avel. "I've run out of covers. Old Pardo's sent one to a woman at the Skirts that he hasn't seen for thirty-one years. He's told her what the roads are like."` },
      { at: 'intro', if: E('buried'), text: `"Caravan post." Ruth Avel has a letter in front of her. "It's from the bridge," she says. "Tannery Steps. It's a woman who writes to me each spring. Did I ever find what was in that bag that was robbed? She had one in it. She says it was nothing much." She has ink on her fingers, and she has got as far as 'Dear Madam'. "I don't open them," says Ruth. "So I couldn't tell her."` },
    ],
  },
  {
    tree: 'd_or_petra', at: ['intro'],
    options: [
      { id: 'sq.hanne.two', text: `(Give her the letter about the two days.)`, if: ALL(ON, KN('sq_let_two'), NOT(GIVEN('two'))), next: 'sq_two' },
      ask('sq.hanne.salt', '(Give her the letter about the salt.)', 'sq_salt', ALL(ON, KN('sq_let_salt'), NOT(GIVEN('salt')))),
    ],
    nodes: {
      sq_salt: { text: `Hanne reads as far as the salt, and takes her hands off it as if it were a stove. "That's not mine," she says. She has gone pink. "I shouldn't have — it's Dun's. There was a sack of salt came with him. They still tell it, in the kitchen; he always laughs." She folds it up along its creases, very small, and gives it back to you. "He doesn't really," says Hanne.`, again: `"It's Dun's," says Hanne.`, options: [back('intro')] },
      sq_two: {
        text: `She wipes the little knife, first, and sticks it upright in the bed. She reads in the way of someone who learned it late, with a finger. When she gets to the fever the finger stops. "I thought that I'd made them up," says Hanne Berg. "I had it so bad. I thought there'd been a woman saying 'two days', and holding my foot; and the Sister said that there wasn't anyone. She said I'd been left. She wasn't being unkind." The finger goes on; it goes very slowly over the door. "It's only the bridge," she says. "It's five days' walk. I've been five days' walk away from it for six years." She looks round at the green rows as if they belonged to somebody else. "What if it's been painted?" says Hanne.`,
        again: `"What if it's been painted?"`,
        effects: [{ learn: 'sq_gave_two' }, { xp: 40 }, { memory: { npc: 'npc_or_02', tag: 'brought_the_two_days', valence: 45, strength: 95 } }],
        interject: [
          { companion: TAMSIN, text: `"Then you scratch it," says Tamsin. "And you look what's underneath." She gives her the better one of her two screwdrivers. "It'll be blue," says Tamsin.`, effects: [A(TAMSIN, 9)] },
          { companion: ASH, text: `"You were always somebody's," Ash says. "That doesn't stop when it's not in the post."`, effects: [A(ASH, 6)] },
        ],
        options: [{ text: '(Leave her with it.)', exit: true }],
      },
    },
    says: [
      { at: 'intro', if: ANY(E('posted'), E('aloud')), text: `There is a bundle by the end of the seed bed, tied up, with a small knife stuck through the knot. Hanne is thinning the row next to it. "I've written," she says. "I thought that I'd better. I didn't want to just turn up, and be tall." She has an answer. She's got it in her sleeve. "He's written it. My dad. It just says, 'It's still blue.'" She does another plant. "I'll go when these are in," says Hanne. "It's only two days' work." She hears what she has said, and she puts her muddy hand over her mouth.` },
      { at: 'intro', if: E('buried'), text: `"You're not Choir," Hanne says. She is thinning seedlings. She seems glad of somebody to talk to. "They found that carrier. Did you hear? And I thought, isn't that stupid, I thought there might have been one for me." She laughs, and flicks a bit of green off the knife. "I don't know who I thought it'd be from," says Hanne.` },
    ],
  },
  {
    tree: 'd_or_dun', at: ['intro'],
    options: [
      { id: 'sq.dun.salt', text: `(Give him the letter about the salt.)`, if: ALL(ON, KN('sq_let_salt'), NOT(GIVEN('salt'))), next: 'sq_salt' },
      ask('sq.dun.two', '(Give him the letter about the two days.)', 'sq_two', ALL(ON, KN('sq_let_two'), NOT(GIVEN('two')))),
    ],
    nodes: {
      sq_two: { text: `He dries his hands before he'll touch it. He reads three lines, and looks over his shoulder at the seed beds, where there's a girl on her knees with dust in her braid. "Not me," says Dun. "Nobody'd say two days about me." He gives it back. He is holding it by its edges. "She came off the road with a fever," he says. "She used to shout it out. In the night. 'Two days.' We thought she was counting something."`, again: `"She used to shout it out."`, options: [back('intro')] },
      sq_salt: {
        text: `He gets as far as the wall, and he snorts; he knows that story. He goes on. The bucket is hanging from his other hand, dripping. You see it start to tilt. "'You'd your mother's face,'" says Dun, aloud. The bucket has tipped right out over his boots, and he hasn't noticed. "They laugh at it," he says. "In the kitchen. That she had to pay them. I laugh." He's twenty-four, and the size of a barn door. He sits down on the edge of the well. "It was all they had," Dun says. "It was the back-end. There'd have been the pig to do. They'd have had nothing to put it down with. They'd have had a whole winter —" He's got no voice left. He reads the thing again. It's not long; she had got it very short.`,
        again: `"It was all they had," Dun says.`,
        effects: [{ learn: 'sq_gave_salt' }, { xp: 40 }, { memory: { npc: 'npc_or_03', tag: 'brought_the_salt', valence: 45, strength: 95 } }],
        interject: [
          { companion: WREN, text: `"There wasn't any bacon," says Wren. "That winter. The girl remembers. Perpetua said that rats had got the salt." She looks at the big lad on the edge of the well, up and down, all of him. "You were in her bed, when you'd the croup," Wren tells him. "The dogs had to sleep outside."`, effects: [A(WREN, 9)] },
          { companion: ILYA, text: `"You'd have been good," says Ilya. "With a gun. The reach on you." He thinks. "You'd be dead," he says. "Good for her."`, effects: [A(ILYA, 4)] },
        ],
        options: [{ text: '(Leave him with it.)', exit: true }],
      },
    },
    says: [
      { at: 'intro', if: ANY(E('posted'), E('aloud')), text: `The bucket comes up, and it's full. "I put a foot of rope on it," says Dun. "I'd always meant to. I don't know what I was waiting for." He pours. "I went down there. To the overpass. I took her a sack of salt. She looked at me, and she looked at the sack; and she said, 'You've grown.'" He lets the bucket go down. "I'm twenty-four," Dun says, happily.` },
      { at: 'intro', if: E('buried'), text: `"Dun. I draw the water. The well's forty feet, and the bucket's thirty-nine." In the kitchen somebody's telling the one about the salt. You can hear it from here, and then the laugh. Dun laughs, too. He does it a bit early.` },
    ],
  },
  {
    tree: 'd_wh_mirren', at: ['intro'],
    options: [{ id: 'sq.mirren.mare', text: `(Give her the letter about the mare.)`, if: ALL(ON, KN('sq_let_mare'), NOT(GIVEN('mare'))), next: 'sq_letter' }],
    nodes: {
      sq_letter: {
        text: `"I can't read," says Mirren Tarrow, at once; so you do it for her, over the mare's back, in a low voice, since the mare doesn't like shouting. When you get to 'a dead horse' her hand stops moving. When you get to the washing, it is the first time that you have ever seen her show her teeth. "Biscuit," she says. "She was called Biscuit. I walked her down there myself. It took me four days. I couldn't do it here, with everyone watching. I took my hat off to that man, and I walked away, and I never once looked back, because if you look back, they come." You read her the end. She's silent, and she is counting something on the mare's ribs. "Two years," says the horse-master. "She'll be ready to break. She'll be just about ready. Brown, did he say?"`,
        again: `"Brown, did he say?"`,
        effects: [{ learn: 'sq_gave_mare' }, { xp: 40 }, { memory: { npc: 'npc_wh_03', tag: 'read_her_the_mare', valence: 45, strength: 95 } }],
        interject: [
          { companion: KES, text: `"It bites," says Kes with longing. "Can I come? When you go and get it? I wouldn't stand behind it."`, effects: [A(KES, 5)] },
        ],
        options: [{ text: '(Leave her counting.)', exit: true }],
      },
    },
    says: [
      { at: 'intro', if: ANY(E('posted'), E('aloud')), text: `"Not in front of her, either," says Mirren Tarrow. There's a fifth horse on the line. It is brown. It has its ears back, and somebody's hat in its mouth. "That's five," says Mirren. "I've not had a year when it went up. I don't know what you do. Is there something that you're supposed to do?" The filly looks you over, boots, hands and face, exactly as people do here. Then it bites you.` },
      { at: 'intro', if: E('buried'), text: `"Not behind her," says Mirren Tarrow. "Front, slow, hand out." She's got grey hairs all down one cheek from the mare. "I dreamed about one that I gave away," she says to you, or to it. "She was lying on grass. I expect she's been dead for two years." She scratches the grey neck. "I hope that they remembered to be quiet," says Mirren.` },
    ],
  },
  {
    tree: 'd_wh_tulla', at: ['intro'],
    options: [ask('sq.bisi.mare', 'Did the Wheel ever sell a dying mare to a farm by the water?', 'sq_mare', ALL(ON, KN('sq_let_mare'), NOT(GIVEN('mare'))))],
    nodes: { sq_mare: { text: `"Sell? We don't sell horses. We'd sell Dario first." Bisi Oduya thinks. "There was one went missing, though. Old thing, sweet as a nut. Mirren took it for a walk, one night, and came back in a week without it. She said that it had died on the road; and nobody asked her why she'd got grass on her boots." She taps the side of her nose. "I know the price of a dead horse. She never put it down in the book."`, again: `"She never put it down in the book."`, options: [back('intro')] } },
  },
  {
    tree: 'd_sh_tracks', says: [
      { at: 'look', if: E('buried'), text: `A board on a post: SHALE — WATER BY THE CUP — NO DOGS. One road goes down to the salt cut. The other runs west into hardpan, and three miles along it, where it comes over the rise, there's a heap of white stones with a hook on a pole. You can pick it out from here. You could have hit it with a stone.` },
    ],
  },
  {
    tree: 'd_rd_perpetua', says: [
      { at: 'intro', if: ANY(E('posted'), E('aloud')), text: `There is a sack beside the Dog-mother. She keeps an eye on it, as if it might get up. "It's salt," says Perpetua. "I don't need any. I've plenty. A great big fellow walked into my camp with it on his shoulder, and all the dogs got up." She is having trouble with her mouth. "He'd got her face," she says. "I told him he'd got her face. I'd thought that it was lost, that letter. And I thought, well, that's you served right."` },
    ],
  },
];
