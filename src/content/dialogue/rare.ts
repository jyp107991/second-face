import type { DialogueDef } from '../../engine/dialogue/dialogue';
import { A, ASH, ILYA, KES, NINE, ODILE, TAMSIN, TOLLS, WREN, on } from './nw_river';

/**
 * Rare encounters (B7): authored, met once if at all, each bound to a region. Every one is a small whole story with a
 * choice in it, playable by somebody with no skill and no money, and most of them leave something behind on the road
 * (the passing encounters `re_rare_*_after` in world/rare.ts, or a letter).
 */

const rep = (settlement: string, tag: string, text: string, valence: number) => ({ news: { tag, text, valence, size: 2, at: settlement } });

// ------------------------------------------------------------------ the Sallow

const d_rr_bell: DialogueDef = {
  id: 'd_rr_bell', owner: 'npc_rr_01',
  start: [{ node: 'sledge' }],
  nodes: {
    sledge: {
      text: 'A sledge on the salt with a bell on it: iron, waist high, a school\'s name cast round its lip. The woman beside it has a rope burn across both palms and one runner of the sledge in her hand. "Bettina Marl," she says. "Don\'t ask me what it\'s for. Everybody asks me what it\'s for."',
      again: 'Bettina, the bell, and the sledge down on one side.',
      passives: [{ skill: 'mechanics', dc: 25, text: 'The runner did not break. The two pegs that held it sheared, one after the other, which is what happens when a load is twice what the pegs were cut for.' }],
      options: [
        { id: 'rr.bell.what', text: 'What\'s it for?', next: 'what' },
        { id: 'rr.bell.mend', text: '(Cut new pegs and seat the runner.)', check: { skill: 'mechanics', dc: 30 }, effects: [{ set: 'rr_bell', value: 'mended' }, { xp: 30 }, { time: 45 }], next: 'mended', fail: 'split' },
        { id: 'rr.bell.pull', text: '(Take the other rope and drag it as it is.)', effects: [{ set: 'rr_bell', value: 'mended' }, { xp: 20 }, { time: 150 }], next: 'pulled' },
        { id: 'rr.bell.leave', text: 'Leave it. It\'s a bell.', next: 'leave' },
      ],
    },
    what: {
      text: '"There\'s nineteen children where I live and no school. I said that at meeting. They said, Bettina, we\'ve no teacher, no book, no room to put one in. So I said what do we need first, and nobody knew, so I walked eleven days and got the thing I could think of." She puts her hand flat on the iron. "You can\'t pretend you\'ve not heard a bell."',
      again: '"You can\'t pretend you\'ve not heard a bell."',
      interject: [{ companion: TAMSIN, text: '"We had a tone," Tamsin says. "Eight o\'clock, every day. I hated it so much." She touches the bell with one finger. "I\'d give a lot to be late for it."' }],
      options: [
        { text: '(See to the sledge.)', next: 'sledge' },
        { id: 'rr.bell.first', text: 'You\'ll want somebody who can read, before a bell.', next: 'read' },
      ],
    },
    read: { text: '"I can read," says Bettina Marl. She looks at you for a while. It is plain that nobody at the meeting asked, and that she has only now noticed she did not say so. "Well, that\'s that, then," she says, more quietly, and picks up the rope.', again: '"I can read."', effects: [{ xp: 10 }], options: [{ text: '(See to the sledge.)', next: 'sledge' }] },
    split: { text: 'The first peg splits, and so does the second, and by the third you have run out of anything on the sledge that is not holding up the bell. "It was kind of you to start," Bettina says. She winds the rope round her hand.', again: 'The split pegs.', options: [
      { id: 'rr.bell.pull2', text: '(Take the other rope and drag it as it is.)', effects: [{ set: 'rr_bell', value: 'mended' }, { xp: 20 }, { time: 150 }], next: 'pulled' },
      { text: '(Wish her luck.)', exit: true }] },
    mended: { text: 'It sits level. She leans on the rope to try it and the whole thing comes after her across the salt with a hiss, so easily that she nearly falls. She stops, and thinks, and then takes the clapper out of her coat and hangs it, and rings the bell, once, out there where there is nobody. It goes on for a very long time.', again: 'The bell, gone quiet.', options: [on] },
    pulled: { text: 'It takes two and a half hours to reach the end of the bad salt, and you leave a groove behind you that will be there next year. Where the ground hardens she gives you the end of a loaf and her hand. "They\'ll say who helped you," she says, "and I\'ll have to say, I never asked."', again: 'The groove across the salt.', effects: [{ give: 'c_jerky' }], options: [on] },
    leave: { text: '"It is a bell," she agrees. She sits down against it with the runner across her knees and gets out a small bad knife.', again: 'Bettina, whittling.', options: [{ text: '(See to the sledge after all.)', next: 'sledge' }, on] },
  },
};

const d_rr_shade: DialogueDef = {
  id: 'd_rr_shade', owner: 'npc_rr_02',
  start: [{ node: 'shade' }],
  nodes: {
    shade: {
      text: 'There is no tree, rock or wall for five miles either way, and in the middle of it a man sits on a box under a striped umbrella as wide as a cart, with a second box beside him, empty. "Shade," he says. "One Toll the hour. Otis Penhale. I don\'t do half hours, people take advantage."',
      again: 'Otis Penhale, in his shade.',
      passives: [{ attr: 'wits', dc: 5, text: 'He has set up exactly where you begin to think about shade. He must have walked it, both ways, to find the place.' }],
      options: [
        { id: 'rr.shade.pay', text: 'An hour, then. (1 Toll)', if: { all: [TOLLS(1), { not: { flag: 'rr_shade_sat' } }] }, effects: [{ take: 'tolls', count: 1 }, { set: 'rr_shade_sat' }, { time: 60 }, { xp: 10 }], next: 'hour' },
        { id: 'rr.shade.haggle', text: 'I\'ll give you news for it.', if: { not: { flag: 'rr_shade_sat' } }, check: { skill: 'barter', dc: 25 }, effects: [{ set: 'rr_shade_sat' }, { time: 60 }, { xp: 20 }], next: 'hour', fail: 'news_no' },
        { id: 'rr.shade.trade', text: 'Is there a living in it?', next: 'living' },
        { id: 'rr.shade.none', text: 'I haven\'t got a Toll.', if: { all: [{ not: TOLLS(1) }, { not: { flag: 'rr_shade_sat' } }] }, next: 'none' },
        { text: '(Walk on in the sun.)', exit: true },
      ],
    },
    none: { text: 'He considers you, and then the horizon, and then his own knees, which have been in one position since breakfast. "You mind it, then," says Otis Penhale, getting up. "I\'ll have a walk round. If anybody comes it\'s one Toll, and don\'t let them have half hours." He goes off with his hands behind him, into the sun, like a man in a park.', again: 'Otis, having a walk round.', options: [{ id: 'rr.shade.mind', text: '(Mind the shade.)', if: { not: { flag: 'rr_shade_sat' } }, effects: [{ set: 'rr_shade', value: 'minded' }, { set: 'rr_shade_sat' }, { time: 60 }, { xp: 20 }], next: 'hour' }, on] },
    news_no: { text: '"Everybody\'s got news," says Otis. "Nobody\'s got shade."', again: '"Nobody\'s got shade."', options: [{ text: '(Consider the box.)', next: 'shade' }] },
    living: {
      text: '"Four customers yesterday. One the day before, but he fell asleep and I charged him the three hours." He looks out at the white. "I was a roofer. You put a roof up, they pay you once. I thought about that."',
      again: '"They pay you once. I thought about that."',
      options: [
        { id: 'rr.shade.second', text: 'You\'ve got people coming both ways. You want one at each end.', check: { skill: 'barter', dc: 30 }, effects: [{ set: 'rr_shade', value: 'two' }, { xp: 25 }], next: 'two', fail: 'two_no' },
        { id: 'rr.shade.water', text: 'Sell them water too.', next: 'water' },
        { text: '(Consider the box.)', next: 'shade' },
      ],
    },
    water: { text: '"Then I\'d be a man selling water," says Otis, with some distaste, "and I\'d get robbed."', again: '"I\'d get robbed."', options: [{ text: '(Consider the box.)', next: 'shade' }] },
    two: { text: 'Otis Penhale is silent for so long that you wonder about the heat. "And they\'d be tired of walking," he says slowly, "when they got to the second one." He holds out his hand, very formally, and when you shake it there is a Toll in it. "Consultancy," he says. "My father said that was a job, once."', again: 'Otis, doing sums.', effects: [{ give: 'tolls', count: 1 }], options: [on] },
    two_no: { text: '"I\'ve one umbrella," Otis says, in the voice of a man who has been given advice before.', again: '"I\'ve one umbrella."', options: [{ text: '(Consider the box.)', next: 'shade' }] },
    hour: {
      text: 'It is ten degrees cooler under there, and he does not talk. After a while you notice the stripes were once red and yellow and that there is a word printed on every one of them, and the word is a kind of ice cream. The hour goes. You would have paid two.',
      again: 'The stripes, and the word on them.',
      interject: [{ companion: ODILE, text: '"One Toll," murmurs Odile, with her eyes shut. "He could have had five from me before I sat down. Do not tell him."' }],
      options: [{ id: 'rr.shade.after', text: 'Is there a living in it?', next: 'living' }, on],
    },
  },
};

// ------------------------------------------------------------------ the Glass Flats

const d_rr_string: DialogueDef = {
  id: 'd_rr_string', owner: 'npc_rr_03',
  start: [{ node: 'string' }],
  nodes: {
    string: {
      speaker: 'npc_rr_03',
      text: 'A string comes over the glass at knee height, pegged every forty paces, dead straight, from as far back as you can see. It ends in the hand of a thin man on a doorstep. In the doorway stands a woman with a skillet. "I only need to go through," he is saying. "In at the front and out at the back. I won\'t touch anything." "You\'ll go round," she says, "like a person."',
      again: 'The string, the step, and the skillet.',
      options: [
        { id: 'rr.string.why', text: '(To him.) What\'s the string for?', next: 'why' },
        { id: 'rr.string.her', text: '(To her.) What\'s the harm in it?', next: 'her' },
        { text: '(Step over the string and go on.)', exit: true },
      ],
    },
    why: {
      speaker: 'npc_rr_03',
      text: '"To see if it\'s true." He says it as if you had asked what his feet were for. "Sefton Crake. Every map there is was copied off another one. I thought, somebody ought to go in a straight line and count. I started at the sea. If I go round the house I\'ll never know what I\'m out by." He looks at the wall in front of him. "I went through a chapel in Ferry. They were very nice about it."',
      again: '"I\'ll never know what I\'m out by."',
      passives: [{ skill: 'science', dc: 35, text: 'He could turn a right angle, count the paces along the wall, and turn back. He has the pegs for it. He knows. You can see that he knows, and that it would not be the same.' }],
      options: [
        { id: 'rr.string.angle', text: 'Three right angles. Count your paces. You\'d be back on the line to an inch.', check: { skill: 'science', dc: 35 }, effects: [{ set: 'rr_string', value: 'round' }, { xp: 35 }], next: 'round', fail: 'round_no' },
        { id: 'rr.string.roof', text: 'Over, then. I\'ll take the string across the roof for you.', check: { attr: 'reflex', dc: 6 }, effects: [{ set: 'rr_string', value: 'over' }, { xp: 35 }], next: 'over', fail: 'over_no' },
        { text: '(Talk to her.)', next: 'her' },
      ],
    },
    her: {
      speaker: 'npc_rr_04',
      text: '"Harm? It\'s my front room." Adaeze Brill, she says, and that she has had the Concern through here, and the guild, and a man counting windows for the city, and each of them only wanted a minute. "I\'m sixty next year and nobody\'s ever yet come to that door that didn\'t want to go through me to somewhere else."',
      again: '"Nobody\'s ever yet come to that door that didn\'t want to go through me."',
      options: [
        { id: 'rr.string.ask', text: 'Then ask him in. Not through. In.', check: { skill: 'speech', dc: 35 }, effects: [{ set: 'rr_string', value: 'in' }, { xp: 40 }, A(ASH, 2)], next: 'in', fail: 'ask_no' },
        { id: 'rr.string.pay', text: 'What would a minute cost him? (Pay her 5 Tolls.)', if: TOLLS(5), effects: [{ take: 'tolls', count: 5 }, { set: 'rr_string', value: 'paid' }, { xp: 20 }], next: 'paid' },
        { text: '(Talk to him.)', next: 'why' },
        { id: 'rr.string.go', text: '(Leave them to it.)', next: 'left' },
      ],
    },
    round: { speaker: 'npc_rr_03', text: 'He does it, unhappily, with a peg in his teeth, down one wall and along and back up the other, counting under his breath. On the far side he pulls the string tight and sights along it, and his whole face changes. "It\'s straight," he says. "It bends three times, and it\'s straight."', again: 'The string, round the house and on.', options: [on] },
    round_no: { speaker: 'npc_rr_03', text: '"And if the wall isn\'t square?" says Sefton Crake. You look at the wall. It is not at all square.', again: 'The wall, not square.', options: [{ text: '(Talk to her.)', next: 'her' }, { id: 'rr.string.go2', text: '(Leave them to it.)', next: 'left' }] },
    over: { speaker: 'npc_rr_04', text: 'You go up the drainpipe with the ball of string in your shirt and over the ridge and down the other side, and nobody goes through anybody\'s front room. From below you hear her say, "Well, he could have asked for that," and him say, "I didn\'t know anyone could do it."', again: 'The string, over the ridge of the roof.', options: [on] },
    over_no: { speaker: 'npc_rr_04', text: 'The pipe comes away from the wall with you on it, slowly, like a gate opening. It is not far. "That\'s my pipe," says Adaeze Brill from the step. The skillet has not moved.', again: 'The pipe, in the yard.', options: [{ id: 'rr.string.sorry', text: '(Put the pipe back up.)', effects: [{ time: 30 }], next: 'her' }, { id: 'rr.string.go3', text: '(Leave them to it.)', next: 'left' }] },
    in: { speaker: 'npc_rr_04', text: 'She thinks about it with the skillet on her shoulder. Then she goes in, and there is the sound of a second plate. Sefton Crake wipes his feet for a long time. When you look through the window, he is at her table with the string run out of the back door behind him, telling her about the sea, and she is asking him what colour it was.', again: 'The two of them at the table, with the string going through.', options: [on] },
    ask_no: { speaker: 'npc_rr_04', text: '"In," she repeats, and looks him up and down. "I\'ve seen his boots."', again: '"I\'ve seen his boots."', options: [{ text: '(Talk to him.)', next: 'why' }, { id: 'rr.string.go4', text: '(Leave them to it.)', next: 'left' }] },
    paid: { speaker: 'npc_rr_04', text: 'She takes it. She counts it. She stands aside, and he goes through her front room on his toes, like a man in a church, and out at the back. Afterwards she stays in the doorway with your money in her hand and does not shut the door. "That was the wrong thing to have charged for," she says, not really to you.', again: 'The money in her hand.', options: [on] },
    left: { speaker: 'npc_rr_03', text: 'You are half a mile on before the voices stop. When you look back he is sitting on her step, with his back to the wall and the string in his lap, and she has shut the door. He looks as if he can wait. So does the door.', again: 'The house, a long way back.', effects: [{ set: 'rr_string', value: 'left' }], options: [on] },
  },
};

const d_rr_wedding: DialogueDef = {
  id: 'd_rr_wedding', owner: 'npc_rr_07',
  start: [{ node: 'carts' }],
  nodes: {
    carts: {
      speaker: 'npc_rr_07',
      text: 'Two carts nose to nose across the road with ribbon on both of them, and three people in their best, not looking at one another. The oldest gets to you first. "You\'re a stranger," she says, with great relief. "Winifred Amery. That\'s my son, that\'s his intended, she\'s from the other end of this road and we\'re from this one, and we\'ve stopped here because it\'s half way and that\'s fair. And there\'s nobody to say it. We thought there\'d be somebody."',
      again: 'Two carts, and nobody to say it.',
      options: [
        { id: 'rr.wed.say', text: 'What do I have to say?', next: 'say' },
        { id: 'rr.wed.you', text: 'Why not you?', next: 'you' },
        { id: 'rr.wed.no', text: 'I\'m not who you want for this.', next: 'no' },
      ],
    },
    you: { speaker: 'npc_rr_07', text: '"Because then it\'s our side that did it," says Winifred, "and her people would have that to say for forty years. It wants to be somebody nobody knows. No offence."', again: '"It wants to be somebody nobody knows."', options: [{ text: 'What do I have to say?', next: 'say' }, { id: 'rr.wed.no2', text: 'I\'m not who you want for this.', next: 'no' }] },
    say: {
      speaker: 'npc_rr_05',
      text: 'The bride\'s name is Perpetua Lunn. She has walked the last of it in good shoes and it shows. "Anything," she says. "My mother had the captain of a barge, and he said the river regulations, because it was all he had by heart." Beside her Idris Amery is holding his hat as though it might go off. "Only say something," he says.',
      again: 'Perpetua and Idris, waiting.',
      passives: [{ attr: 'senses', dc: 5, text: 'Their hands are not touching, but only just. They have both noticed.' }],
      interject: [{ companion: ASH, text: '"I know the words for this," Ash says quietly. "I don\'t think they want mine. I think they want yours."' }],
      options: [
        { id: 'rr.wed.plain', text: '"It\'s a long road and it\'s bad at both ends. Don\'t either of you walk it alone."', effects: [{ set: 'rr_wedding', value: 'road' }], next: 'said' },
        { id: 'rr.wed.funny', text: '"No spitting, no loose animals, and mind the lock gates."', effects: [{ set: 'rr_wedding', value: 'river' }, A(KES, 1)], next: 'said' },
        { id: 'rr.wed.true', text: '"I don\'t know either of you. But you stopped half way, both of you. I\'d start with that."', effects: [{ set: 'rr_wedding', value: 'half' }], next: 'said' },
        { id: 'rr.wed.quiet', text: '(Take her hand and his, put one in the other, and say nothing.)', effects: [{ set: 'rr_wedding', value: 'quiet' }, A(WREN, 2)], next: 'said' },
      ],
    },
    said: {
      speaker: 'npc_rr_06',
      text: 'It is quiet afterwards, and nobody knows if that was all. Then Idris Amery puts his hat on, takes it off again, and laughs, and Perpetua sits straight down on the road and takes her shoes off, and his mother cries like a kettle. There is a cake. It has come thirty miles in a cart and it is mostly in one piece. They will not hear of you going without some.',
      again: 'Cake, in the road.',
      effects: [{ give: 'c_fruit', count: 2 }, { xp: 40 }, { time: 60 }, { learn: 'rr_wed' },
        { after: { minutes: 1440 * 30, id: 'rr_wed_letter', effects: [{ post: { from: 'Perpetua Amery', text: 'We did not know where to send this so we gave it to a carter and said, somebody who marries people. We have built at the half way. It is a daft place for a house, there is no water, we carry it from both ends. Both mothers come. We tell everybody what you said, and it has got longer. If you are ever on that road there is a chair that is yours, Idris made it, it is not a very good chair.' } }] } }],
      options: [on],
    },
    no: { speaker: 'npc_rr_07', text: '"No," she says, looking at you. "I don\'t suppose anybody is." She goes and stands between the carts again, shading her eyes up the road, and the three of them wait for the next one.', again: 'Winifred, looking up the road.', options: [{ text: 'All right. What do I have to say?', next: 'say' }, on] },
  },
};

const d_rr_post: DialogueDef = {
  id: 'd_rr_post', owner: 'npc_rr_09',
  start: [{ node: 'post' }],
  nodes: {
    post: {
      text: 'A man with a badge pinned to his chest is standing by a gatepost. There is no gate, and no house behind it, only a square of floor with the wind going over it. He has a leather bag, quite flat, and he is holding one letter. "Fourteen, Marlow Rise," he says. "You wouldn\'t be the occupier?"',
      again: 'Hollin Pask, and the letter.',
      options: [
        { id: 'rr.post.who', text: 'Who are you?', next: 'who' },
        { id: 'rr.post.yes', text: 'Yes. That\'s me.', check: { skill: 'speech', dc: 30 }, effects: [{ set: 'rr_post', value: 'occupier' }, { xp: 30 }], next: 'signed', fail: 'yes_no' },
        { id: 'rr.post.floor', text: 'Nobody\'s lived here for ninety years.', next: 'floor' },
      ],
    },
    who: {
      text: '"Hollin Pask. Post." He turns the badge so the light gets it. "My grandfather had the bag when it happened. There were two hundred and six in it and he said, well, they\'re stamped. He did a hundred and ninety. My mother did fifteen. She said the last one was mine." He looks at the floor where the house was. "It took me eight years to find the street."',
      again: '"He said, well, they\'re stamped."',
      options: [
        { id: 'rr.post.yes2', text: 'Then you\'ve found it. I\'m the occupier.', check: { skill: 'speech', dc: 30 }, effects: [{ set: 'rr_post', value: 'occupier' }, { xp: 30 }], next: 'signed', fail: 'yes_no' },
        { id: 'rr.post.floor2', text: 'And if there\'s nobody to take it?', next: 'floor' },
      ],
    },
    yes_no: { text: '"Name?" says Hollin Pask, and you are a moment too long about it. He nods. He does not seem angry. "People say it to be kind," he says. "It\'s an offence, actually."', again: '"It\'s an offence, actually."', options: [{ text: 'Then what will you do with it?', next: 'floor' }] },
    floor: {
      text: '"I know," he says. He has known since he saw the gatepost, and perhaps for some time before. "I could put it through the door, if there was a door. I can\'t open it, it isn\'t mine. I can\'t take it back, there\'s nowhere to take it to." He turns it over. "I\'ve been stood here since this morning. When I\'ve done this I\'m not a postman."',
      again: '"When I\'ve done this I\'m not a postman."',
      options: [
        { id: 'rr.post.hearth', text: 'Put it on the hearth, and a stone on it. That\'s delivered.', effects: [{ set: 'rr_post', value: 'hearth' }, { xp: 20 }], next: 'hearth' },
        { id: 'rr.post.round', text: 'There are places that would give a great deal for a man who\'ll walk eight years with a letter.', check: { skill: 'speech', dc: 35 }, effects: [{ set: 'rr_post', value: 'round' }, { xp: 40 }, { after: { minutes: 1440 * 20, id: 'rr_post_letter', effects: [{ post: { from: 'H. Pask, Post', text: 'This is to inform you that a service has been resumed between the places marked below. There are no places marked below as I have only the one bag, but I go where it says on the front and I do not lose them. This one is free of charge as you are the first. Kindly tell people. H. Pask.' } }] } }], next: 'round', fail: 'round_no' },
        { id: 'rr.post.open', text: 'Open it. You\'ve earned that much.', next: 'open' },
      ],
    },
    signed: { text: 'He looks at you for some time. He knows. But he has a stub of pencil and a book with one line left in it, and he holds them out, and you sign. He puts the letter into your hand, and touches his badge, and turns round and looks at the road as if somebody had just that moment made it longer. The letter is a final demand for eleven pounds forty.', again: 'A final demand.', options: [on] },
    hearth: { text: 'You find him the hearth, by its scorched bricks, and he lays the letter on it, square, and chooses the stone himself. Then he takes the badge off and stands there, and you see how much of him was the badge. "Two hundred and six," he says.', again: 'The letter, under its stone.', options: [on] },
    round: { text: '"There isn\'t any post," he says. "No," you say. "There\'s a postman." Hollin Pask puts the letter down on the floor of fourteen, Marlow Rise, with a stone on it, and does up his bag, and unbuckles it again, and looks inside, as if it were a different kind of empty from what it was before.', again: 'Hollin, and the empty bag.', options: [on] },
    round_no: { text: '"To carry what?" says Hollin Pask. It is a fair question and you have nothing ready.', again: '"To carry what?"', options: [
      { id: 'rr.post.hearth2', text: 'Put it on the hearth, and a stone on it. That\'s delivered.', effects: [{ set: 'rr_post', value: 'hearth' }, { xp: 20 }], next: 'hearth' },
      { text: '(Leave him to it.)', exit: true }] },
    open: { text: 'He draws himself up. You had not noticed until now that he was tall. "Eight years," he says, "and my mother fifteen, and him thirty, and not one of us ever." He puts the letter inside his coat, against the shirt. "I\'ll wait for the occupier, thank you."', again: '"I\'ll wait for the occupier."', options: [
      { id: 'rr.post.hearth3', text: 'I\'m sorry. Put it on the hearth, and a stone on it. That\'s delivered.', effects: [{ set: 'rr_post', value: 'hearth' }, { xp: 20 }], next: 'hearth' },
      { text: '(Leave him to it.)', exit: true }] },
  },
};

// ------------------------------------------------------------------ the Rail Corridor

const d_rr_handcar: DialogueDef = {
  id: 'd_rr_handcar', owner: 'npc_rr_10',
  start: [{ node: 'pump' }],
  nodes: {
    pump: {
      speaker: 'npc_rr_10',
      text: 'A handcar stands on the Line with a man at each end of the bar and a teapot between them. "Thank God," says the nearer. "Tell him the tea\'s ready." The other man is four feet away. "Tell him," the other man says to you, "I can see that."',
      again: 'Cormac, Ravi, and the teapot.',
      options: [
        { id: 'rr.hand.tell', text: '(To the far one.) The tea\'s ready.', next: 'tea' },
        { id: 'rr.hand.how', text: 'How long have you two not been speaking?', next: 'how' },
        { text: '(Walk round them.)', exit: true },
      ],
    },
    tea: { speaker: 'npc_rr_11', text: '"Tell him thank you," says the far one, stiffly. He is Ravi Sunder; the near one is Cormac Dray; they have walked this length of the Line together, four hands on one bar, for sixteen years. "And tell him he\'s let it stew."', again: '"Tell him he\'s let it stew."', options: [
      { id: 'rr.hand.stew', text: '(To Cormac.) He says you\'ve let it stew.', next: 'how' },
      { id: 'rr.hand.kind', text: '(To Cormac.) He says it\'s just how he likes it.', effects: [{ xp: 10 }], next: 'kind' }] },
    how: {
      speaker: 'npc_rr_10',
      text: '"Nine years," says Cormac Dray. "Ten in the spring," says Ravi Sunder, to the horizon. "Ask him what he said about my whistle." "Ask him what he did with my whistle." It is hard to pump a handcar with a man and not speak to him. You have to breathe out together. They have been doing it for nine years.',
      again: 'Nine years. Ten in the spring.',
      passives: [{ attr: 'senses', dc: 6, text: 'There are two cups by the pot. Ravi\'s has been set with its handle turned to his bad hand. Nobody has mentioned that either.' }],
      interject: [{ companion: ILYA, text: 'Ilya studies the two of them with his head on one side. "It is a very good marriage," he says at last. "I have seen worse with talking."' }],
      options: [
        { id: 'rr.hand.did', text: '(To Ravi.) What did you do with the whistle?', next: 'whistle' },
        { id: 'rr.hand.lie', text: '(To each of them.) He says he\'s sorry.', check: { skill: 'speech', dc: 40 }, effects: [{ set: 'rr_handcar', value: 'sorry' }, { xp: 40 }], next: 'sorry', fail: 'sorry_no' },
        { id: 'rr.hand.stay', text: 'Do you want to be speaking?', next: 'want' },
      ],
    },
    kind: { speaker: 'npc_rr_10', text: 'Cormac Dray goes very still. "He never said that," he says. He pours the tea with enormous care. "He never did. But you didn\'t have to say it, so I\'ll have it as if he had."', again: '"I\'ll have it as if he had."', options: [{ id: 'rr.hand.how2', text: 'How long has it been?', next: 'how' }, on] },
    whistle: { speaker: 'npc_rr_11', text: '"I dropped it down the cutting," says Ravi. "By accident. I told him I threw it, because he said I\'d thrown it, before he asked." He considers. "It was a good whistle. His father had it. I went down for it. I went down every night for a month." He puts his hand in his coat, and you understand that he found it, and that he has had it on him for nine years, and has not been able to think of the sentence.', again: 'The hand, still in the coat.', effects: [{ learn: 'rr_whistle' }], options: [
      { id: 'rr.hand.give', text: 'You don\'t need a sentence. Blow it.', effects: [{ set: 'rr_handcar', value: 'whistle' }, { xp: 50 }], next: 'blown' },
      { id: 'rr.hand.tellhim', text: '(To Cormac.) He\'s got your whistle.', effects: [{ set: 'rr_handcar', value: 'told' }, { xp: 20 }], next: 'told' },
      { id: 'rr.hand.keep', text: '(Say nothing. It\'s his to say.)', effects: [{ set: 'rr_handcar', value: 'kept' }, { xp: 10 }, A(WREN, 1)], next: 'kept' }] },
    want: { speaker: 'npc_rr_10', text: 'They both look at you as if you had asked whether they wanted the Line to be straight. "It\'s gone on too long to just stop," says Cormac. "You\'d have to say something," says Ravi, "and it\'d have to be good." It is the nearest they have come to addressing each other all day.', again: '"It\'d have to be good."', options: [{ id: 'rr.hand.did2', text: '(To Ravi.) What did you do with the whistle?', next: 'whistle' }, on] },
    sorry: { speaker: 'npc_rr_11', text: 'You say it to one and then to the other, with the same face. Neither believes you. Both of them turn it over anyway, like men who have been handed something hot and cannot see where to put it down. "Tell him," says Ravi, and stops. "Tell him yourself," you say. It takes a while. It is about the tea.', again: 'The two of them, talking about tea.', options: [on] },
    sorry_no: { speaker: 'npc_rr_10', text: '"No he doesn\'t," say both of them, at once, and glare at each other for the coincidence.', again: '"No he doesn\'t."', options: [{ id: 'rr.hand.did3', text: '(To Ravi.) What did you do with the whistle?', next: 'whistle' }, on] },
    blown: { speaker: 'npc_rr_10', text: 'It is a small brass sound, two notes, and it goes down the cutting and comes back. Cormac Dray does not turn round. His shoulders do something. "That\'s flat," he says at last, thickly. "You\'ve let it get damp." "I know," says Ravi Sunder. "I know I have." You leave them to it. A mile on you hear it again, better.', again: 'Two notes, down the cutting.', options: [on] },
    told: { speaker: 'npc_rr_10', text: '"Has he," says Cormac. He holds his hand out behind him without looking, and after a moment the whistle is put in it. They take hold of the bar. "Tell him," Cormac begins, and then shakes his head and starts to pump, and the car goes off down the Line with the teapot rattling, and neither of them saying anything, but louder.', again: 'The car, going away.', options: [on] },
    kept: { speaker: 'npc_rr_11', text: 'He sees you decide it. He takes his hand out of his coat, empty, and nods to you, once, and reaches for his cup with the handle turned to his bad hand. "Tell him," he says, "it\'s good tea."', again: '"Tell him it\'s good tea."', options: [{ id: 'rr.hand.last', text: '(To Cormac.) It\'s good tea.', exit: true }] },
  },
};

const d_rr_crossing: DialogueDef = {
  id: 'd_rr_crossing', owner: 'npc_rr_12',
  start: [{ node: 'gate' }],
  nodes: {
    gate: {
      text: 'A gate stands shut across the road where it meets a rusted branch of the Line. It has been painted this year. There is no fence on either side of it, and a path goes round the end of it that has been worn by a great many feet. A small woman with a flag under her arm has her palm up. "The ten past four\'s due," she says. "You\'ll wait, please."',
      again: 'The gate, the flag, and the path round the end.',
      options: [
        { id: 'rr.cross.path', text: 'There\'s a path.', next: 'path' },
        { id: 'rr.cross.last', text: 'When did the last one come through?', next: 'last' },
        { id: 'rr.cross.wait', text: '(Wait for the ten past four.)', next: 'wait' },
        { id: 'rr.cross.round', text: '(Go round.)', effects: [{ set: 'rr_crossing', value: 'round' }], next: 'round' },
      ],
    },
    path: { text: '"There is," she says. Nettie Crossley; it is on her armband. "I can\'t stop them. I\'m only the gate. Everybody goes round. I say you\'ll wait, please, and they say there\'s a path." She does not sound bitter, only accurate. "I\'ve never had one wait."', again: '"I\'ve never had one wait."', options: [{ text: '(Think about it.)', next: 'gate' }] },
    last: {
      text: '"Before my time." She thinks. "Before my mother\'s. But it says in the book, the crossing keeper shall not open until the train has passed, and it hasn\'t, has it?" She shows you the book. It does say that. Somebody a long time ago has written the word *delayed* in the margin, and every day since, somebody has put a tick.',
      again: '*Delayed*, and the ticks.',
      passives: [{ skill: 'mechanics', dc: 35, text: 'The rail is rusted down the sides. Along the very top, no wider than a finger, it is bright.' }],
      options: [{ text: '(Think about it.)', next: 'gate' }],
    },
    round: { text: 'You go round. She does not say anything, and gives the road behind you the same patient look she gave you. You are on the far side of the hill when you hear it: iron on iron, not fast, coming on, and going by, and a bell. By the time you have run back to the top there is nothing on the branch but the rails, ringing a little. She has the gate open. She is standing beside it, perfectly straight, with nobody to see.', again: 'The open gate.', options: [on] },
    wait: {
      text: 'She finds you a crate to sit on. It is very quiet. At ten past four by her mother\'s watch nothing happens, and it goes on not happening for an hour and a half, and she does not once look at you to see if you mind.',
      again: 'The crate, and the quiet.',
      interject: [{ companion: NINE, text: '"I can wait in several ways at once," Nine says. "This is better with one."' }],
      options: [
        { id: 'rr.cross.stay', text: '(Go on waiting.)', effects: [{ time: 150 }, { set: 'rr_crossing', value: 'waited' }, { xp: 50 }, { learn: 'rr_ten_past' }], next: 'train' },
        { id: 'rr.cross.enough', text: '(Get up. Go round.)', effects: [{ time: 90 }, { set: 'rr_crossing', value: 'round' }], next: 'round' },
      ],
    },
    train: { text: 'The rail speaks first. Then it comes round the curve at the pace of a trotting horse: an inspection trolley no longer than a cart, yellow once, with no one on it, a lamp burning on its front and its bell going, on its way from somewhere that has not stopped sending it to somewhere that has not said to stop. Nettie Crossley holds her flag out at the full length of her arm, and it does not shake at all. It passes. The rails ring, and leave off. She looks in the book. She does not put a tick. She writes the time. Then she goes and opens the gate for you, wide, with both hands. "Thank you for waiting," she says.', again: 'The gate, open.', options: [on] },
  },
};

// ------------------------------------------------------------------ the Drowned Shore

const d_rr_rope: DialogueDef = {
  id: 'd_rr_rope', owner: 'npc_rr_13',
  start: [{ node: 'rope' }],
  nodes: {
    rope: {
      text: 'A man is standing to his chest in brown water off the end of a drowned street with a rope in his hands. It goes down from them, straight, into the dark. He does not turn his head. "She\'s on the other end," he says. "Twenty minutes, she said. There\'s a chemist\'s down there." His lips are blue. The tide mark on his shirt says it has been a good deal more than twenty minutes.',
      again: 'Fergus Tull, and the rope.',
      passives: [{ attr: 'senses', dc: 6, text: 'The rope is not tight. It moves with the water and not against it, the way a rope does with nothing on it.' }],
      interject: [{ companion: KES, text: '"Oh, no," Kes says under her breath. "Oh, you poor sod."' }],
      options: [
        { id: 'rr.rope.pull', text: 'We should pull her up.', next: 'pull' },
        { id: 'rr.rope.dive', text: '(Go down the rope.)', check: { attr: 'grit', dc: 6 }, effects: [{ time: 20 }, { xp: 30 }], next: 'down', fail: 'down_no' },
        { id: 'rr.rope.stand', text: '(Wade in and stand with him.)', effects: [{ time: 60 }], next: 'stand' },
      ],
    },
    pull: { text: '"She said, two pulls and you haul. She\'s not pulled." He says it as if you were a child. "If I haul and she\'s in a doorway I\'ll have her leg off." Then, in the same voice: "I know how long it is. You don\'t have to tell me how long it is."', again: '"She\'s not pulled."', options: [
      { id: 'rr.rope.haul', text: '(Put your hands on the rope with his, and haul.)', next: 'hauled' },
      { id: 'rr.rope.stand2', text: '(Stand with him.)', effects: [{ time: 60 }], next: 'stand' }] },
    down_no: { text: 'You get as far as a lamp post, and a shop sign, and then the cold takes your chest in its fist and you come up faster than you went down. He has not moved. "I tried that," he says.', again: '"I tried that."', effects: [{ time: 10 }], options: [
      { id: 'rr.rope.haul2', text: '(Put your hands on the rope with his, and haul.)', next: 'hauled' },
      { id: 'rr.rope.stand3', text: '(Stand with him.)', effects: [{ time: 60 }], next: 'stand' }] },
    down: { text: 'Hand under hand, past a lamp post, past a sign with a green cross. The rope goes in at the door. The end of it is looped over the handle, neatly, in a bow. There is nobody in the shop. The shelves on one side are bare. At the back a stair goes up to a window, and the window is open, and beyond it, faint and green, is the other side of the street, where the roofs come out of the water and a person could walk away.', again: 'A bow, on a door handle.', effects: [{ learn: 'rr_rope_bow' }], options: [{ id: 'rr.rope.up', text: '(Go up.)', next: 'know' }] },
    hauled: { text: 'It comes up light. It comes up so light that he makes a sound, and then he is pulling like a machine, and then there is the end of the rope in his hands with the water running out of it. It has not been cut. It has not frayed. It has the kink in it of a knot that somebody undid.', again: 'The end of the rope.', effects: [{ learn: 'rr_rope_bow' }], options: [{ id: 'rr.rope.see', text: '(Look at it with him.)', next: 'know' }] },
    stand: { text: 'It is cold enough to be a kind of noise. You stand there. After a while he tells you her name, which is Ishbel, and that she could hold her breath for four minutes, and that they had words this morning about nothing, about a pan. After a longer while he says, "She\'d have pulled," and you see that he is not talking about whether she is alive.', again: '"She\'d have pulled."', options: [
      { id: 'rr.rope.haul3', text: '(Put your hands on the rope with his, and haul.)', next: 'hauled' },
      { id: 'rr.rope.walk', text: 'Come out of the water, Fergus.', check: { skill: 'speech', dc: 40 }, effects: [{ set: 'rr_rope', value: 'out' }, { xp: 40 }], next: 'out', fail: 'out_no' }] },
    know: {
      text: '"Well?" says Fergus Tull.',
      again: '"Well?"',
      options: [
        { id: 'rr.rope.truth', text: 'She untied it. There\'s a way out the back. She\'s alive, Fergus.', effects: [{ set: 'rr_rope', value: 'truth' }, { xp: 30 }], next: 'truth' },
        { id: 'rr.rope.lie', text: 'It came off. She\'d have known nothing about it.', check: { skill: 'speech', dc: 40 }, effects: [{ set: 'rr_rope', value: 'lie' }, { xp: 30 }], next: 'lie', fail: 'lie_no' },
        { id: 'rr.rope.end', text: '(Put the end of the rope in his hand, and let him look at it.)', effects: [{ set: 'rr_rope', value: 'shown' }, { xp: 30 }, A(WREN, 1)], next: 'shown' },
      ],
    },
    truth: { text: 'He takes it in the face, like weather. "Alive," he says. And a long time after, "She could have just said." And then, when you have got him out and he is sitting on the dike in your coat with his teeth going, he starts to laugh. "It was a good pan," he says.', again: '"She could have just said."', options: [on] },
    lie: { text: 'He nods. He nods for some time. He thanks you, very properly, and lets you take his elbow, and on the dike he coils the rope, wet, over and over, the way she liked it done. He will tell people she drowned. He will say it was quick. You have given him that, and you have taken something, and he does not know there was anything to take.', again: 'The rope, coiled.', options: [on] },
    lie_no: { text: '"Came off," he says. He looks at the kink in it, and then at you, quite gently. "You\'re all right," he says. "You tried." He comes out of the water by himself.', again: '"You tried."', effects: [{ set: 'rr_rope', value: 'shown' }], options: [on] },
    shown: { text: 'He looks at the kink in it, and runs his thumb over it, twice. He taught her that knot. You can see him undo it in his head. "Right," he says. He lets the rope go, and it lies on the water a while before it sinks. Then he wades in to the dike, and picks up his boots, and hers.', again: 'Two pairs of boots.', options: [on] },
    out: { text: 'He comes, in the end, as if it were somebody else\'s idea. On the dike he will not sit. He has kept the rope in his hand the whole way in, paying it out behind him, so that the end of it is still down there. "In case," says Fergus Tull. He ties it to a post. You do not say anything about the knot.', again: 'The rope, tied to a post.', options: [on] },
    out_no: { text: '"In a minute," he says.', again: '"In a minute."', options: [
      { id: 'rr.rope.haul4', text: '(Put your hands on the rope with his, and haul.)', next: 'hauled' },
      { id: 'rr.rope.leave', text: '(Leave him.)', effects: [{ set: 'rr_rope', value: 'left' }], exit: true }] },
  },
};

const d_rr_crabs: DialogueDef = {
  id: 'd_rr_crabs', owner: 'npc_rr_14',
  start: [{ node: 'track' }],
  nodes: {
    track: {
      text: 'Somebody has laid out a racetrack on the dike in broken plate, a yard wide and four long, with a grandstand made of a fish box. A young woman squats at one end of it with a bucket. "Two Tolls, evens," says Yusra Dene. "Admiral or the Widow. The Admiral\'s the big one. I wouldn\'t want to influence you."',
      again: 'The Admiral, the Widow, and the plate.',
      passives: [{ attr: 'senses', dc: 6, text: 'The Admiral is a splendid crab. There is a dab of tar under one of his back feet, on the left, no bigger than a lentil.' }],
      options: [
        { id: 'rr.crab.admiral', text: 'Two on the Admiral.', if: TOLLS(2), effects: [{ take: 'tolls', count: 2 }], next: 'admiral' },
        { id: 'rr.crab.widow', text: 'Two on the Widow.', if: TOLLS(2), effects: [{ take: 'tolls', count: 2 }], next: 'widow' },
        { id: 'rr.crab.look', text: 'May I pick up the Admiral?', next: 'look' },
        { id: 'rr.crab.broke', text: 'I\'ve nothing to bet with.', if: { not: TOLLS(2) }, next: 'broke' },
        { text: '(Leave the turf.)', exit: true },
      ],
    },
    admiral: { text: 'The Admiral comes out of the bucket like a door coming off a barn, and leads by a foot, and then begins, with great dignity, to go in a circle. The Widow passes him on the second lap of it. "Oh, bad luck," says Yusra Dene. "He\'s a thinker."', again: '"He\'s a thinker."', effects: [{ xp: 5 }], options: [{ text: 'May I pick up the Admiral?', next: 'look' }, on] },
    widow: { text: 'The Widow does not hurry. She does not need to. The Admiral has begun to go in a circle. When she drops off the end of the plate Yusra Dene counts four Tolls into your hand one at a time, with her eyes on your face. "Lucky," she says.', again: '"Lucky."', effects: [{ give: 'tolls', count: 4 }, { xp: 15 }], options: [{ text: 'May I pick up the Admiral?', next: 'look' }, on] },
    broke: { text: '"You can call it, then," she says. "They run better with somebody calling it." So you call it: the Admiral away like a gun, the Widow biding, the Admiral, oh, the Admiral going wide, the Admiral going very wide. Two eelers stop to listen, and then two more, and there are Tolls on the plate. When it is done she puts one of them in your hand without looking at you. "You\'ve a voice for it," says Yusra Dene.', again: '"You\'ve a voice for it."', effects: [{ set: 'rr_crabs', value: 'called' }, { give: 'tolls', count: 1 }, { time: 30 }, { xp: 20 }], options: [{ text: 'May I pick up the Admiral?', next: 'look' }, on] },
    look: { text: '"He doesn\'t like to be handled," says Yusra Dene, faster than she has said anything so far.', again: '"He doesn\'t like to be handled."', options: [
      { id: 'rr.crab.tar', text: 'I\'d think he\'d go straighter without the tar.', if: { attr: 'senses', gte: 6 }, effects: [{ xp: 20 }], next: 'tar' },
      { id: 'rr.crab.teach', text: 'Tar one back foot on each of them, opposite sides. Then nobody can say which.', check: { skill: 'barter', dc: 35 }, effects: [{ xp: 30 }, { set: 'rr_crabs', value: 'fair' }], next: 'teach', fail: 'teach_no' },
      { text: '(Let it go.)', exit: true }] },
    tar: { text: '"It\'s medicine," says Yusra. You look at each other over the bucket. She has the grace to go red. "They always back the big one," she says. "I never tell them to. I just say he\'s big." She holds out two Tolls and a smoked eel, wrapped, for your silence. The Widow, in the bucket, clicks.', again: 'The Widow, clicking.', effects: [{ give: 'tolls', count: 2 }, { give: 'c_smoked_fish' }], options: [on] },
    teach: { text: 'You watch her see it: two crabs going in circles, opposite ways, in a yard of broken plate, and nobody on earth able to say what will happen. "That\'s just gambling," she says slowly. "I\'d have to take my chance like anybody." She looks into the bucket for a while. "They\'d come back, though," she says. "Wouldn\'t they. If it was fair."', again: '"They\'d come back, though."', effects: [{ give: 'c_smoked_fish' }], options: [on] },
    teach_no: { text: '"And how would *I* know who won?" asks Yusra Dene, and then hears what she has said.', again: 'A silence.', options: [{ text: '(Let it go.)', exit: true }] },
  },
};

// ------------------------------------------------------------------ Meridian's roads

const d_rr_queue: DialogueDef = {
  id: 'd_rr_queue', owner: 'npc_rr_15',
  start: [{ node: 'queue' }],
  nodes: {
    queue: {
      speaker: 'npc_rr_15',
      text: 'Two people are standing on the verge of the city road, one behind the other, with the look of having been there some time. There are marks in the dust behind them where others have stood. "Back of the line\'s here," says the woman at the end of it. She moves up her bag to make room. It does not occur to her that you might not be joining.',
      again: 'The queue.',
      options: [
        { id: 'rr.queue.what', text: 'What\'s it for?', next: 'what' },
        { id: 'rr.queue.join', text: '(Join it.)', effects: [{ time: 60 }], next: 'joined' },
        { id: 'rr.queue.front', text: '(Go and look at the front.)', next: 'front' },
      ],
    },
    what: { speaker: 'npc_rr_15', text: '"You don\'t ask that," Priya Lott says, lowering her voice. "You ask that and they say, well, what are you here for, and you\'ve to have an answer. In the city you see a line, you get in it. My sister got a stove." She thinks. "She didn\'t want a stove."', again: '"She didn\'t want a stove."', options: [
      { id: 'rr.queue.join2', text: '(Join it.)', effects: [{ time: 60 }], next: 'joined' },
      { id: 'rr.queue.front2', text: '(Go and look at the front.)', next: 'front' }] },
    joined: { speaker: 'npc_rr_15', text: 'You stand. It is peaceful. A cart passes, slows, and goes on; a man on foot passes, slows, and gets in behind you. Within the hour there are nine. Somebody asks you, humbly, whether this is the right one, and you hear yourself say that it is.', again: 'Nine people, waiting.', effects: [{ xp: 10 }], options: [
      { id: 'rr.queue.front3', text: '(Go and look at the front.)', next: 'front' },
      { id: 'rr.queue.sell', text: '(Sell your place.)', check: { skill: 'barter', dc: 40 }, effects: [{ give: 'tolls', count: 6 }, { set: 'rr_queue', value: 'sold' }, { xp: 20 }], next: 'sold', fail: 'sold_no' }] },
    sold: { speaker: 'npc_rr_15', text: 'Six Tolls, from a man with a clean collar, who thanks you. "You won\'t regret it," you tell him, and he says he never has. Walking away you find that you are, very slightly, worried about what you have missed.', again: 'The man with the clean collar, in your place.', options: [on] },
    sold_no: { speaker: 'npc_rr_15', text: '"You want to be careful," says Priya Lott. "If it was worth having you\'d not be selling." This is said loudly enough for eight people, all of whom shuffle forward half a step.', again: '"You\'d not be selling."', options: [{ id: 'rr.queue.front4', text: '(Go and look at the front.)', next: 'front' }] },
    front: {
      speaker: 'npc_rr_16',
      text: 'At the front is a man called Anselm Birk, and in front of him is the road. "I stopped to do my boot," he says out of the side of his mouth. "Tuesday. And I stood up, and there was somebody behind me." He is a little wild about the eyes. "I can\'t *go*. They\'d want to know what I got."',
      again: 'Anselm Birk, at the front of it.',
      interject: [{ companion: ODILE, text: 'Odile puts her knuckles against her mouth. "I have been in business twenty years," she says when she is able, "and he has done it with a bootlace."' }],
      options: [
        { id: 'rr.queue.truth', text: '(To the line.) There\'s nothing here. He stopped to tie his boot.', effects: [{ set: 'rr_queue', value: 'truth' }, { xp: 20 }], next: 'truth' },
        { id: 'rr.queue.stamp', text: '(To him, loudly.) That\'s all in order. Next, please.', check: { skill: 'speech', dc: 45 }, effects: [{ set: 'rr_queue', value: 'next' }, { xp: 40 }], next: 'next', fail: 'next_no' },
        { id: 'rr.queue.swap', text: 'Go. I\'ll be the front.', effects: [{ set: 'rr_queue', value: 'swap' }, { time: 30 }, { xp: 20 }], next: 'swap' },
      ],
    },
    truth: { speaker: 'npc_rr_15', text: 'They hear you out. There is a pause. "He would say that," says somebody. "Well, he would, if they\'d run out." Nobody moves, except to close up. Anselm Birk looks at you with a terrible patience. He has tried it.', again: '"He would say that."', options: [
      { id: 'rr.queue.swap2', text: '(To him.) Go. I\'ll be the front.', effects: [{ set: 'rr_queue', value: 'swap' }, { time: 30 }], next: 'swap' }, on] },
    next: { speaker: 'npc_rr_16', text: 'It is the tone that does it. Anselm Birk says "Thank you, Officer," in a cracked voice, and walks, and then runs. Priya Lott steps up. You ask her for her name, and write it on your hand, and tell her that is all in order, and she goes off down the road with her head up like someone who has got a stove. It takes you twenty minutes to do them all. Every one of them says thank you.', again: 'An empty verge.', options: [on] },
    next_no: { speaker: 'npc_rr_15', text: '"Where\'s your lanyard?" says someone. You have no lanyard. There is a murmur.', again: '"Where\'s your lanyard?"', options: [{ id: 'rr.queue.swap3', text: '(To him, quietly.) Go. I\'ll be the front.', effects: [{ set: 'rr_queue', value: 'swap' }, { time: 30 }], next: 'swap' }, on] },
    swap: { speaker: 'npc_rr_16', text: 'He does not wait to be told again. You stand at the front of the line and look at the road. It is, you find, an interesting position; people behind you are quieter than people beside you. After half an hour a fly lands on your boot, and you bend down to it, and when you straighten up you simply keep walking. You do not look back for a mile. They have closed up. There is a woman at the front now, looking at the road.', again: 'The front of the line.', options: [on] },
  },
};

const d_rr_ear: DialogueDef = {
  id: 'd_rr_ear', owner: 'npc_rr_17',
  start: [{ node: 'case' }],
  nodes: {
    case: {
      speaker: 'npc_rr_17',
      text: 'A man in Concern grey is walking up the city road with a small padded case held out in front of him. Ten paces behind him comes a woman with a dressing over one ear, at the same speed. He stops; she stops. "Would you mind," he says to you, in great discomfort. "I\'m Dmitri Sallis, Recoveries. That\'s her hearing in here. The contract says she\'s entitled to have the receipt read to her aloud." He looks round at her. "She can\'t hear it."',
      again: 'Dmitri Sallis, Noor Basset, and the case.',
      interject: [{ companion: KES, text: 'Kes has stopped smiling. "It\'s clause nineteen," she says. "They read you nineteen. I\'ve been read nineteen."' }],
      options: [
        { id: 'rr.ear.then', text: 'So give it to her on paper.', next: 'paper' },
        { id: 'rr.ear.owe', text: 'What does she owe?', next: 'owe' },
        { id: 'rr.ear.her', text: '(Go to her.)', next: 'her' },
      ],
    },
    paper: { speaker: 'npc_rr_17', text: '"I asked. It says *aloud*. It\'s so they can\'t say they weren\'t told." He shifts the case to his other arm. "She\'s followed me nine miles. If I get to the desk and it hasn\'t been read, it isn\'t a recovery, it\'s a theft, and then it\'s me. She knows that. She\'s not said a word. She just keeps walking."', again: '"It says *aloud*."', effects: [{ learn: 'rr_clause' }], options: [
      { id: 'rr.ear.read', text: 'Then it hasn\'t been read. And it can\'t be, while you\'ve got her ear.', check: { skill: 'speech', dc: 45 }, effects: [{ set: 'rr_ear', value: 'clause' }, { xp: 60 }, A(KES, 3), rep('meridian', 'rr_ear', 'a Recoveries man gave a woman her hearing back on the road, on a point of law', 2)], next: 'clause', fail: 'clause_no' },
      { text: 'What does she owe?', next: 'owe' },
      { text: '(Go to her.)', next: 'her' }] },
    owe: { speaker: 'npc_rr_17', text: '"Thirty-one, with the walk." He means that he has been obliged to charge her for the walk.', again: '"Thirty-one, with the walk."', options: [
      { id: 'rr.ear.pay', text: '(Pay it. 31 Tolls)', if: TOLLS(31), effects: [{ take: 'tolls', count: 31 }, { set: 'rr_ear', value: 'paid' }, { xp: 40 }, A(KES, 2), rep('meridian', 'rr_ear', 'a stranger paid out a woman\'s hearing on the city road and would not give a name', 3)], next: 'paid' },
      { text: 'So give her the receipt on paper.', next: 'paper' },
      { text: '(Go to her.)', next: 'her' }] },
    her: {
      speaker: 'npc_rr_18',
      text: 'She watches your mouth. "You\'ll have to face me," says Noor Basset, too loudly, the way people talk with their ears full of water. "He\'s not a bad lad. He carried it like an egg. But I had a boy, and there\'s a recording of him, and it\'s on that. Not a copy. On that." She nods at the case. "So I thought I\'d go where it goes."',
      again: '"I thought I\'d go where it goes."',
      options: [
        { id: 'rr.ear.lift', text: '(Take the case out of his arms and run your thumb under the seal while you ask him the way.)', check: { skill: 'security', dc: 45 }, effects: [{ set: 'rr_ear', value: 'taken' }, { xp: 50 }, A(KES, 2)], next: 'taken', fail: 'taken_no' },
        { text: '(Go back to him.)', next: 'case' },
        { id: 'rr.ear.walk', text: '(Walk with her a while.)', effects: [{ time: 60 }, { set: 'rr_ear', value: 'walked' }, { xp: 15 }], next: 'walked' },
      ],
    },
    clause: { speaker: 'npc_rr_17', text: 'You see it go in, and go down, and touch the bottom. "It can\'t be read to her," says Dmitri Sallis slowly, "unless she can hear it. And if she can hear it, it hasn\'t been recovered." He looks at the case. He looks at the city, eight miles off, shining. Then he walks back the ten paces, and opens the lid, and holds it out to her with both hands. He reads her the receipt afterwards, every word, because she is entitled to it. She laughs until she has to hold his arm.', again: 'Clause nineteen, read aloud.', options: [on] },
    clause_no: { speaker: 'npc_rr_17', text: '"I thought of that," he says wretchedly. "There\'s a note. *Aloud* means so a reasonable person would have heard it." He looks at you. "Would you be the reasonable person?"', again: '"Would you be the reasonable person?"', options: [
      { id: 'rr.ear.no', text: 'No.', effects: [{ set: 'rr_ear', value: 'refused' }, { xp: 20 }], next: 'refused' },
      { text: 'What does she owe?', next: 'owe' },
      { text: '(Go to her.)', next: 'her' }] },
    refused: { speaker: 'npc_rr_17', text: '"No," says Dmitri. "Nobody will." He straightens the case and goes on, and she goes on, ten paces behind. As long as nobody will, it is not finished. You suppose that is something. They are both still walking when the road takes them out of sight.', again: 'The two of them, ten paces apart.', options: [on] },
    paid: { speaker: 'npc_rr_18', text: 'He writes it out in full. He is so glad to do it that the pencil goes through the paper. When it is back behind her ear she stands with her head on one side and her eyes shut, a long time, listening to somebody. Then she opens them. "He says goodnight," Noor Basset tells you. "That\'s all it is. He was four."', again: '"That\'s all it is."', options: [on] },
    taken: { speaker: 'npc_rr_17', text: 'He is still pointing out the turning when you put the case back in his arms. It weighs the same. It has a flat stone in it. Four hundred yards on, the woman behind him slows, and puts a hand up to the side of her head, and stops walking. He does not look round. You think, going over it later, that he took great care not to.', again: 'The case, with a stone in it.', options: [on] },
    taken_no: { speaker: 'npc_rr_17', text: 'The seal chirps. He gathers the case back against his chest, not roughly. "It does that," he says. "I\'d have been glad, you know. But it does that, and then they\'ve a record of who it was." He moves a little between you and the lens on his collar until it stops blinking.', again: '"I\'d have been glad, you know."', options: [{ text: '(Go back to the matter of the receipt.)', next: 'paper' }, on] },
    walked: { speaker: 'npc_rr_18', text: 'You do a mile of it beside her, not talking, since there would be no point. Where your road turns off she takes hold of your sleeve and says, too loudly, "What does it sound like? Out here?" You listen. You try to do it with your hands. She nods, and nods, and goes on after the case.', again: 'Noor, going on after the case.', options: [on] },
  },
};

// ------------------------------------------------------------------ the Northern Wet

const d_rr_coffin: DialogueDef = {
  id: 'd_rr_coffin', owner: 'npc_rr_19',
  start: [{ node: 'boat' }],
  nodes: {
    boat: {
      speaker: 'npc_rr_20',
      text: 'A warden of the river has a skiff by the painter and a woman in black by the elbow. In the skiff there is a coffin. "Takumi Reeve, Low Landing," he says, "and I only asked what he died of." "Lungs," says the woman. "You said heart." "It was all of him," says the woman, "by the end." Somebody in the coffin sneezes.',
      again: 'The skiff, the warden, the widow and the coffin.',
      passives: [{ attr: 'senses', dc: 5, text: 'There are nine holes bored in the lid, in a pattern, to look like a cross. The sawdust is fresh.' }],
      options: [
        { id: 'rr.coff.cough', text: '(Sneeze.)', check: { skill: 'speech', dc: 40 }, effects: [{ set: 'rr_coffin', value: 'sneezed' }, { xp: 40 }, A(KES, 2), A(ILYA, 2)], next: 'sneezed', fail: 'sneeze_no' },
        { id: 'rr.coff.law', text: '(To him.) What did he do?', next: 'law' },
        { id: 'rr.coff.tell', text: '(To him.) There\'s a man alive in that box.', effects: [{ set: 'rr_coffin', value: 'told' }], next: 'told' },
      ],
    },
    law: { speaker: 'npc_rr_20', text: '"If he\'s dead, nothing," says Reeve. "If he\'s Gil Fenner, he owes the winch four years, and there\'s a rate for bringing him." He is not much over thirty, and soaked, and has plainly been told to meet this boat. "I\'d as soon he was dead," he adds. "I\'d get home."', again: '"I\'d as soon he was dead."', options: [
      { id: 'rr.coff.dead', text: 'Then he\'s dead. It says so on the box. Go home.', check: { skill: 'speech', dc: 35 }, effects: [{ set: 'rr_coffin', value: 'home' }, { xp: 40 }], next: 'home', fail: 'home_no' },
      { id: 'rr.coff.fever', text: 'Lungs, heart, all of him. I\'d stand upwind. That\'s river fever.', check: { skill: 'medicine', dc: 35 }, effects: [{ set: 'rr_coffin', value: 'fever' }, { xp: 40 }], next: 'fever', fail: 'home_no' },
      { id: 'rr.coff.rate', text: 'What\'s the rate?', next: 'rate' }] },
    rate: { speaker: 'npc_rr_20', text: '"Fifteen." The woman in black has turned her head and is looking at you. She does not say anything at all.', again: '"Fifteen."', options: [
      { id: 'rr.coff.sell', text: 'Half of it\'s mine, then. Open the box.', effects: [{ set: 'rr_coffin', value: 'sold' }, { give: 'tolls', count: 7 }, A(WREN, -4), A(KES, -4), A(ASH, -2)], next: 'sold' },
      { id: 'rr.coff.dead2', text: 'You\'d walk him nine miles in the rain for fifteen? He\'s dead. Go home.', check: { skill: 'speech', dc: 35 }, effects: [{ set: 'rr_coffin', value: 'home' }, { xp: 40 }], next: 'home', fail: 'home_no' }] },
    sneezed: { speaker: 'npc_rr_19', text: 'You do it again, wetter. "It\'s the damp," you say. Takumi Reeve looks at you, and at the coffin, and at you. You can see him decide what kind of day he would like to have had. "Bless you," he says, to a point about half way between, and lets go of the painter. The widow does not breathe until the bend. Then she knocks on the lid, twice, and the lid knocks back.', again: 'Two knocks, and two back.', options: [on] },
    sneeze_no: { speaker: 'npc_rr_20', text: 'It is not a good sneeze. All three of you listen to it. "That one came from you," says Reeve. "I\'m asking about the other one."', again: '"I\'m asking about the other one."', options: [{ text: 'What did he do?', next: 'law' }] },
    home: { speaker: 'npc_rr_20', text: '"It does say so," he agrees. Somebody has painted it on the end: GIL FENNER, MISSED. He takes off his cap to it. As the skiff goes out he calls after her, not loudly, "Tell him it\'s the green buoy, after dark. They don\'t watch the green buoy." The widow raises one hand and does not look round.', again: 'GIL FENNER, MISSED.', options: [on] },
    fever: { speaker: 'npc_rr_20', text: 'He lets go of the painter, and of the widow, and of a certain amount of his dinner. "On you go," he calls from the top of the bank. "God rest him! On you go!" Out on the water, very faintly, a coffin has started to laugh, and a woman is hitting it.', again: 'A skiff, going away in good spirits.', options: [on] },
    home_no: { speaker: 'npc_rr_20', text: '"I\'ve a sergeant," says Reeve simply. He steps down into the skiff and it rocks, and he lifts the lid an inch, and he and Gil Fenner look at one another. Nobody speaks. It rains. Then he lowers the lid. "Heart," he says, climbing out. "You were right the first time, missus." He goes up the bank with his collar turned up. You did not manage that. He did.', again: 'The lid, down again.', effects: [{ set: 'rr_coffin', value: 'his' }, { xp: 20 }], options: [on] },
    told: { speaker: 'npc_rr_19', text: '"Yes," says Reeve heavily. "I was hoping nobody\'d say." He lifts the lid, since now he has to. A big man sits up in it with his hands already held out in front of him. The woman takes her black shawl off and puts it round him, because it is raining. She does not look at you, and neither does he, and in the end neither does the warden.', again: 'The empty box, in the rain.', effects: [A(KES, -2), A(WREN, -2)], options: [on] },
    sold: { speaker: 'npc_rr_19', text: 'He counts seven into your palm and keeps eight, that being the arrangement. They walk Gil Fenner up the bank. The woman stays in the skiff, sitting on the edge of the box. "I bored those holes with a spoon," she says, when you are nearly out of hearing. "It took me a week."', again: '"I bored those holes with a spoon."', options: [on] },
  },
};

const d_rr_table: DialogueDef = {
  id: 'd_rr_table', owner: 'npc_rr_26',
  start: [{ node: 'table' }],
  nodes: {
    table: {
      text: 'Under the pines by the river there is a table with a cloth on it, laid for eight, in the rain. A woman is going round it with a pan. "You\'re early," she says, and sees you, and stops. "No. You\'re not anybody, are you? Sit down anyway. It won\'t keep."',
      again: 'Philippa Snell, and eight places.',
      options: [
        { id: 'rr.table.sit', text: '(Sit.)', next: 'sit' },
        { id: 'rr.table.who', text: 'Who\'s coming?', next: 'who' },
        { id: 'rr.table.no', text: 'I won\'t take somebody\'s place.', next: 'place' },
      ],
    },
    who: { text: '"Nobody," she says. "Raft crew. Eight, with me. I had a tooth, so they went without me, the once." She puts mushrooms on a plate that already has a leaf on it. "Philippa Snell. It\'s today. I don\'t do it any other day, I\'m not cracked."', again: '"I\'m not cracked."', options: [{ id: 'rr.table.sit2', text: '(Sit.)', next: 'sit' }, { text: '(Leave her to it.)', exit: true }] },
    place: { text: '"It isn\'t being used," says Philippa Snell, reasonably.', again: '"It isn\'t being used."', options: [{ id: 'rr.table.sit3', text: '(Sit.)', next: 'sit' }, { text: '(Leave her to it.)', exit: true }] },
    sit: {
      text: 'It is the best thing you have eaten since you can remember: mushrooms, butter from somewhere, wild garlic, rain. "That\'s Anders\'s chair," she says. "He\'d have had yours off your plate by now." She looks down the table. She has the air of someone holding a door open.',
      again: 'Anders\'s chair.',
      effects: [{ time: 60 }, { xp: 15 }],
      interject: [
        { companion: TAMSIN, text: 'Tamsin has taken the place at the end without being asked. "Who sat here?" she says, with her mouth full, and Philippa Snell turns to her as if a lamp had been lit.' },
        { companion: WREN, text: 'Wren stands a moment behind an empty chair with her hand on its back, and then draws it out, and sits, very straight.' }],
      options: [
        { id: 'rr.table.tell', text: 'Tell me about them. Start at the end.', effects: [{ time: 90 }, { set: 'rr_table', value: 'heard' }, { xp: 25 }], next: 'heard' },
        { id: 'rr.table.eat', text: '(Reach across and take something off the next plate.)', effects: [{ set: 'rr_table', value: 'stole' }, { xp: 25 }], next: 'stole' },
        { id: 'rr.table.thank', text: 'Thank you for the food.', effects: [{ set: 'rr_table', value: 'ate' }], next: 'thanked' },
      ],
    },
    heard: { text: 'She does it one plate at a time. Who could not swim and would not say so. Who sang, and who asked him not to. It gets dark, and she lights a lamp, and the rain comes through it. At the last chair, her own, she stops. "And I had a tooth," she says. You wait. "Good tooth, too, it turned out," says Philippa Snell. "I\'ve still got it." And she eats something, finally, herself.', again: 'Eight chairs, and the lamp.', options: [on] },
    stole: { text: 'She stares at your fork. Then she makes a noise you take for crying until it gets away from her, and she has to hold on to the table. "He *would* have," she says. "He\'d have had your bloody hand." She slides the whole plate over to you. She tells you the rest of it with her sleeve across her eyes, and none of it is sad.', again: 'Anders\'s plate, empty.', options: [on] },
    thanked: { text: '"You\'ve manners," she says. "None of them had." She gives you what is left of the pan in a cloth, and begins to clear: eight plates, one of them eaten.', again: 'The table, being cleared.', effects: [{ give: 'c_fruit' }], options: [on] },
  },
};

// ------------------------------------------------------------------ the Teeth

const d_rr_horn: DialogueDef = {
  id: 'd_rr_horn', owner: 'npc_rr_21',
  start: [{ node: 'horn' }],
  nodes: {
    horn: {
      text: 'A man with a horn as long as his arm has his palm up to stop you and a finger on his lips. Above the path a whole white face of the mountain is leaning out over nothing. "It comes down today," he whispers. "It comes down when I say, or it comes down when it says. I\'d sooner it was me. Wystan Cole. Get behind the rock."',
      again: 'Wystan Cole, the horn, and the snow.',
      passives: [
        { attr: 'senses', dc: 6, text: 'There are tracks going up on to the face from the far side of the path. One person, not heavy. There are none coming back.' },
        { skill: 'survival', dc: 40, text: 'He is right about the snow. There is a blue line along the top of it that will not last the afternoon.' }],
      options: [
        { id: 'rr.horn.tracks', text: 'There are tracks going up.', if: { any: [{ attr: 'senses', gte: 6 }, { skill: 'survival', gte: 30 }] }, next: 'tracks' },
        { id: 'rr.horn.sure', text: 'Are you sure there\'s nobody up there?', next: 'sure' },
        { id: 'rr.horn.behind', text: '(Get behind the rock.)', next: 'blow' },
      ],
    },
    sure: { text: 'He starts to say yes. It is his job to say yes; he has walked the path, he has hung the red rag at both ends of it. But he has been looking at the snow all morning, not at what is on it, and now he looks. "Oh, Lord," breathes Wystan Cole.', again: '"Oh, Lord."', options: [{ text: '(Look where he\'s looking.)', next: 'tracks' }] },
    tracks: {
      text: 'You find it together: a grey speck by a stand of dead pine half way across, moving, stopping. Somebody is up there gathering sticks. "I can\'t shout," whispers Wystan. "If I shout it comes. If I wait it comes." The blue line along the top is a little wider than it was.',
      again: 'The speck by the pines.',
      options: [
        { id: 'rr.horn.go', text: '(Go up and fetch them.)', check: { skill: 'survival', dc: 40 }, effects: [{ set: 'rr_horn', value: 'fetched' }, { xp: 60 }, { time: 60 }, rep('number_four', 'rr_horn', 'a stranger walked out under the lean at the horn-blower\'s and brought a woman back off it', 3)], next: 'fetched', fail: 'fetched_hard' },
        { id: 'rr.horn.light', text: '(Flash the sun at them off a blade.)', check: { attr: 'wits', dc: 6 }, effects: [{ set: 'rr_horn', value: 'flashed' }, { xp: 60 }, { time: 30 }], next: 'flashed', fail: 'flash_no' },
        { id: 'rr.horn.wait', text: 'Give them time. Wait.', effects: [{ set: 'rr_horn', value: 'waited' }, { xp: 25 }, { time: 60 }], next: 'waited' },
      ],
    },
    fetched: { text: 'You go up in your socks, for the quiet, stepping where the ribs of the rock are under it. She is old and quite deaf and has a very good bundle of sticks, and she takes your arm as if you had come to dance. It takes forty minutes. You are ten yards behind the rock when Wystan puts the horn to his mouth, and he hardly has to blow. Afterwards there is no path, and no pines, and no sound at all, and then she says, "Did you hear something?"', again: '"Did you hear something?"', options: [on] },
    fetched_hard: { text: 'You are half way when it talks: one flat word, right through the soles of your feet. You do not remember the rest very well. You had her by the coat. Wystan had you both by the belt. When the noise is over you are all three behind the rock with snow in your teeth, and she is asking, rather crossly, for her sticks.', again: 'The three of you, behind the rock.', effects: [{ set: 'rr_horn', value: 'fetched' }, { xp: 40 }, { time: 60 }, rep('number_four', 'rr_horn', 'a stranger walked out under the lean at the horn-blower\'s and brought a woman back off it', 3)], options: [on] },
    flashed: { text: 'It takes a dozen tries to find her with it. Then the light lands on the snow by her feet, and she looks at it, and follows it with her head like a cat. You walk it slowly down the ribs of the rock to the path, and she comes after it, sticks and all, the whole way. "Well, I wanted to see where it went," she says. Wystan Cole looks at the knife, and at you, and at his horn. "Ninety years," he says, "and we\'ve been *shouting*."', again: 'A spot of light, on the snow.', options: [on] },
    flash_no: { text: 'The sun is wrong, or your hand is. The light goes everywhere but there.', again: 'The light, going everywhere.', options: [
      { id: 'rr.horn.go2', text: '(Go up and fetch them.)', check: { skill: 'survival', dc: 40 }, effects: [{ set: 'rr_horn', value: 'fetched' }, { xp: 60 }, { time: 60 }], next: 'fetched', fail: 'fetched_hard' },
      { id: 'rr.horn.wait2', text: 'Give them time. Wait.', effects: [{ set: 'rr_horn', value: 'waited' }, { xp: 25 }, { time: 60 }], next: 'waited' }] },
    waited: { text: 'It is the longest hour of the year. She ties the bundle. She unties it, and ties it better. She comes down at last by the way she went, and passes the two of you behind your rock with a nod, and is twenty yards on along the path when the face lets go by itself, without any horn, all of it. Wystan Cole sits down. He holds the horn on his knees and turns it round and round. "I\'d have blown it," he says. "If you\'d not come. I\'d have blown it an hour ago."', again: '"I\'d have blown it an hour ago."', options: [on] },
    blow: {
      text: 'You get behind the rock. He fills his chest. He has the horn at his lips when he stops, and lowers it, frowning, and looks along the face again, from one end to the other. "I always look twice," he whispers. "My brother looked once." And then: "Oh, Lord."',
      again: '"I always look twice."',
      options: [{ text: '(Look where he\'s looking.)', next: 'tracks' }],
    },
  },
};

const d_rr_door: DialogueDef = {
  id: 'd_rr_door', owner: 'npc_rr_23',
  start: [{ node: 'door' }],
  nodes: {
    door: {
      text: 'A door is coming up the mountain. It is a good one, panelled, green, with a brass letterbox, and under it there is a man bent double with a strap across his forehead. He sets it upright in the snow and leans on it, and for a moment it looks as if you could open it and go somewhere. "Ruslan Ferro," he pants. "There\'s a hut at the top."',
      again: 'Ruslan Ferro, and the green door.',
      options: [
        { id: 'rr.door.why', text: 'And it wants a door?', next: 'why' },
        { id: 'rr.door.carry', text: '(Take the other end.)', effects: [{ time: 180 }, { set: 'rr_door', value: 'carried' }, { xp: 40 }], next: 'carried' },
        { id: 'rr.door.sled', text: 'You\'re carrying it wrong. Lay it flat and pull it. It\'s a sledge.', check: { attr: 'wits', dc: 5 }, effects: [{ time: 60 }, { set: 'rr_door', value: 'carried' }, { xp: 45 }], next: 'sledge', fail: 'sledge_no' },
        { text: '(Wish him luck.)', exit: true },
      ],
    },
    why: { text: '"I found four people in it in the spring," says Ruslan. "Sat in a row, with their boots off, very comfortable. It\'s a good hut. It\'s got a stove. It\'s got wood." He gets the strap back on his forehead. "Somebody burned the door, one bad night, and saved his life I expect. And then there was a hut with no door. So."', again: '"And then there was a hut with no door."', options: [
      { id: 'rr.door.carry2', text: '(Take the other end.)', effects: [{ time: 180 }, { set: 'rr_door', value: 'carried' }, { xp: 40 }], next: 'carried' },
      { text: '(Think about the slope.)', next: 'door' }] },
    carried: { text: 'It weighs what a door weighs. By the second hour you hate the letterbox personally. But there is a hut, and there are hinges on it, waiting, bent a little; and when the pin goes in and Ruslan Ferro pushes it to, and it shuts, the wind stops. You both stand there inside, listening to it not being there. He gets out a pencil and writes on the back of the door, at eye height: DO NOT BURN ME.', again: 'DO NOT BURN ME.', interject: [{ companion: ILYA, text: 'Ilya opens the letterbox from the inside, looks out through it at the storm, and lets it fall shut. "Nothing for us," he reports.' }], options: [on] },
    sledge: { text: 'He looks at the door. He looks at four miles of footprints. "I carried it up from Four Ways," says Ruslan Ferro, faintly. It goes up the rest of the mountain like a dog that has seen its house, with the brass flap clacking, and it is on its hinges before dark. When it shuts, the wind stops. He writes on the back of it in pencil: DO NOT BURN ME. And lower down, smaller: *it slides*.', again: '*it slides*', options: [on] },
    sledge_no: { text: 'You lay it flat and give it a push to show him, and it goes, beautifully, the wrong way. It takes the two of you a while to catch it. "It is very fast," Ruslan admits, looking at the scratches. "I would like it to be less fast."', again: '"I would like it to be less fast."', effects: [{ time: 30 }], options: [
      { id: 'rr.door.carry3', text: '(Take the other end.)', effects: [{ time: 180 }, { set: 'rr_door', value: 'carried' }, { xp: 40 }], next: 'carried' },
      { text: '(Wish him luck.)', exit: true }] },
  },
};

// ------------------------------------------------------------------ the Ashlands

const d_rr_glass: DialogueDef = {
  id: 'd_rr_glass', owner: 'npc_rr_24',
  start: [{ node: 'bottles' }],
  nodes: {
    bottles: {
      text: 'The wind on the glass has a note in it, and the note is coming from a field of bottles, hundreds, set neck up in the crust in rows. A woman with a jug is going along them, putting a little water in this one, tipping a little out of that. She holds up a hand to you without looking, and moves one bottle an inch, and the note goes from something that hurts to something that does not. "There," says Zenobia Cade. "You can come in now."',
      again: 'Zenobia Cade, among the bottles.',
      options: [
        { id: 'rr.glass.what', text: 'What is it?', next: 'what' },
        { id: 'rr.glass.waste', text: 'That\'s drinking water.', next: 'waste' },
        { id: 'rr.glass.listen', text: '(Sit down and listen.)', effects: [{ time: 60 }, { xp: 20 }, { set: 'rr_glass', value: 'heard' }], next: 'listen' },
      ],
    },
    what: {
      text: '"Two hundred and twelve bottles," she says. "It was a street. I found the street list, in a cellar in Pemberton, who lived at what number. That\'s Mr and Mrs Oakes." She touches two brown ones that stand close together. "I don\'t know what any of them sounded like. I give them what I think, off the name. If it\'s wrong nobody can say." She listens. "The wind does the rest. I only set the table."',
      again: '"I give them what I think, off the name."',
      options: [
        { id: 'rr.glass.empty', text: 'What about that one? It\'s empty.', next: 'empty' },
        { id: 'rr.glass.listen2', text: '(Sit down and listen.)', effects: [{ time: 60 }, { xp: 20 }, { set: 'rr_glass', value: 'heard' }], next: 'listen' },
      ],
    },
    waste: { text: '"It is," she agrees. "I drink half. They have half." You can see that it has been like that for a good while, from her wrists.', again: '"They have half."', options: [
      { id: 'rr.glass.give', text: '(Give her a water for herself.)', if: { item: 'c_water' }, effects: [{ take: 'c_water' }, { xp: 20 }, { set: 'rr_glass', value: 'gave' }, A(ASH, 2)], next: 'gave' },
      { text: 'What is it all for?', next: 'what' }] },
    gave: { text: 'She drinks it standing up, all of it, and looks guiltily along the rows as if they might have seen. Then she tilts the last mouthful into a small green one at the end. "He was six," she says. "It says on the list. He can have mine."', again: 'A small green one, at the end.', options: [{ text: 'What is it all for?', next: 'what' }, on] },
    empty: { text: '"Number forty. It just says *Occupier*." She frowns at it. "I\'ve not been able to do that one. You can\'t get anything off it." She holds the jug out to you, handle first.', again: 'Number forty.', options: [
      { id: 'rr.glass.high', text: '(Pour until it is nearly full: a thin high note, over the rest.)', effects: [{ set: 'rr_glass', value: 'high' }, { xp: 25 }], next: 'poured' },
      { id: 'rr.glass.low', text: '(Pour a finger, no more: something low, that holds the others up.)', effects: [{ set: 'rr_glass', value: 'low' }, { xp: 25 }], next: 'poured' },
      { id: 'rr.glass.none', text: 'Leave it empty. Somebody should be out.', effects: [{ set: 'rr_glass', value: 'out' }, { xp: 25 }], next: 'poured' }] },
    poured: { text: 'The wind comes over the rows from the west, and all two hundred and twelve of them speak, and yours among them; and you find that you can pick it out. "Oh," says Zenobia Cade. "*That\'s* who that was." She gives you a stopper, blue, with a chip in it. She says it is so that you will be able to say you were in the street.', again: 'The street, all talking.', effects: [{ give: 'j_glass' }], options: [on] },
    listen: { text: 'At first it is one sound. Then you begin to hear houses. Something low and steady across the way, two that quarrel, one that starts late and hurries. The sun goes a hand\'s breadth down the sky. Nothing on the whole of that burnt plain is trying to kill you. When you stand up your legs have gone to sleep.', again: 'Houses, in the wind.', interject: [{ companion: NINE, text: 'Nine\'s face has gone entirely still. "It is a very small network," Nine says. "Everyone in it is listening. I had forgotten that there were good ones."' }], options: [{ id: 'rr.glass.empty2', text: 'That one\'s empty.', next: 'empty' }, on] },
  },
};

const d_rr_vend: DialogueDef = {
  id: 'd_rr_vend', owner: 'npc_rr_25',
  start: [{ node: 'machine' }],
  nodes: {
    machine: {
      text: 'Something hums under the wreck of a service station: a cabinet as tall as you are, scoured white by the glass storms, with a little sun-plate on top and a light still on behind its window. On the other side of the window, on a steel spiral, is one tin. A man is sitting in front of it with his knees drawn up. "I\'ve got the coin," he says. "I\'ve had the coin three years."',
      again: 'Abel Stubbs, the coin, and the last tin.',
      passives: [{ skill: 'mechanics', dc: 50, text: 'The spiral is bent. When it turns, the tin will come forward an inch and a half and hang there. It will not fall. It has been about to not fall for ninety years.' }],
      options: [
        { id: 'rr.vend.why', text: 'Then why haven\'t you put it in?', next: 'why' },
        { id: 'rr.vend.force', text: '(Look at the lock.)', check: { skill: 'security', dc: 50 }, effects: [{ set: 'rr_vend', value: 'opened' }, { xp: 50 }], next: 'opened', fail: 'opened_no' },
        { text: '(Leave him with it.)', exit: true },
      ],
    },
    why: {
      text: '"It\'s peaches," says Abel Stubbs. You both look at the picture on the tin. "I had one when I was a boy. My dad found it. I\'ve not had anything since that was as good. So I found a coin, and I came here, and I sat down to enjoy it, and I thought, once I\'ve had it, that\'s it. That\'s the last nice thing." He turns the coin over his knuckles. "So I go away. And then I come back and see that it\'s there."',
      again: '"I come back and see that it\'s there."',
      options: [
        { id: 'rr.vend.share', text: 'You didn\'t eat the first one on your own, though.', check: { skill: 'speech', dc: 45 }, effects: [{ set: 'rr_vend', value: 'shared' }, { xp: 60 }, A(ASH, 2), A(TAMSIN, 2)], next: 'shared', fail: 'shared_no' },
        { id: 'rr.vend.spiral', text: 'The spiral\'s bent. It won\'t drop. You ought to know that before you put it in.', if: { skill: 'mechanics', gte: 40 }, effects: [{ set: 'rr_vend', value: 'told' }, { xp: 30 }], next: 'spiral' },
        { id: 'rr.vend.keep', text: 'Then don\'t. It\'s there. That\'s worth something.', effects: [{ set: 'rr_vend', value: 'kept' }, { xp: 20 }, A(WREN, 1)], next: 'kept' },
      ],
    },
    shared: { text: 'He is quiet. Then he gets up, all at once, before he can think, and puts the coin in. The cabinet wakes. Lights run round it. It plays four bars of a tune, a little flat; the spiral turns; the tin comes forward an inch and a half, and hangs there. Neither of you breathes. Then you both hit it, at the same moment, in the same place. *THANK YOU*, says the cabinet, in a girl\'s bright voice. *HAVE A PLEASANT DAY.* There are seven halves. You have three and he has four, because it was his coin.', again: '*HAVE A PLEASANT DAY.*', options: [on] },
    shared_no: { text: '"He\'s dead, my dad," says Abel Stubbs, not unkindly, and shows you by the way he turns to the window again that you are standing in the light.', again: 'The light, on the glass.', options: [{ id: 'rr.vend.keep2', text: 'It\'s there, anyway. That\'s worth something.', effects: [{ set: 'rr_vend', value: 'kept' }, { xp: 20 }], next: 'kept' }, { text: '(Leave him with it.)', exit: true }] },
    spiral: { text: 'He puts his forehead against the glass and looks at the spiral for a long time. "So I\'d have put it in," he says, "and it\'d have come that far." He measures an inch and a half between finger and thumb. And, to your surprise, he starts to grin. "It can\'t go, then," says Abel Stubbs. "It can\'t ever go. I could put it in every *day*."', again: '"It can\'t ever go."', options: [on] },
    kept: { text: '"That\'s what I think," he says, relieved, as if he had been waiting three years for a second opinion. He moves over to make room, and wipes the window with his sleeve. You look at the peaches together for a while. They are extremely yellow.', again: 'Extremely yellow.', effects: [{ time: 20 }], options: [on] },
    opened: { text: 'The side of it comes away with a sigh. There is the tin, and behind it a drawer with sixty-one coins in it, and a card that says who to telephone. Abel Stubbs looks at the open cabinet as though you had shown him the inside of a person. "You have it," he says. "I don\'t want it like that." After you have gone a little way you hear him putting the side back on.', again: 'The cabinet, open.', effects: [{ give: 'c_tin' }, A(TAMSIN, -1)], options: [on] },
    opened_no: { text: '*PLEASE DO NOT ROCK THE CABINET*, says a girl\'s bright voice, and Abel Stubbs is on his feet with a wrench in his hand and tears in his eyes. He puts the wrench down again almost at once. "Don\'t," he says. "Please."', again: '"Please."', options: [{ text: 'All right. Why haven\'t you put the coin in?', next: 'why' }, { text: '(Leave him with it.)', exit: true }] },
  },
};

export const RARE_DIALOGUES: DialogueDef[] = [
  d_rr_bell, d_rr_shade, d_rr_string, d_rr_wedding, d_rr_post, d_rr_handcar, d_rr_crossing, d_rr_rope, d_rr_crabs,
  d_rr_queue, d_rr_ear, d_rr_coffin, d_rr_table, d_rr_horn, d_rr_door, d_rr_glass, d_rr_vend,
];
