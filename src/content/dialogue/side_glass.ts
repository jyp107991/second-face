import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Effect } from '../../engine/world/logic';
import { A, ASH, bye, ILYA, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, cost, F, go, has, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';
import { yielded } from './yielded';

/**
 * Two side quests of the Ashlands, both at Spindle: Present (the shutter in the old school's wall that has served one child
 * her dinner all winter) and Twenty-Eight Years' Keep (the Concern has sent for the hound-keeper's hound).
 */

const REG = 'q_an_register', KEEP = 'q_an_keep';
const R = (v: string) => F('an_register', v);
const K = (v: string) => F('an_keep', v);

// ---------------------------------------------------------------- Present

const regEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'an_register', value: v }, TEL('an_register', text), ...more];
const SCHOOL = regEnd('school', 'Stallard Primary has a teacher and nine pupils, for the first time in ninety years, and dinner is at twelve.',
  { news: { tag: 'an_register', text: 'there is a school at Spindle, on the glass, with a teacher and a hot dinner, and it takes anybody\'s children', valence: 20, size: 3, at: 'spindle' } }, { memory: { npc: 'npc_sq_08', tag: 'opened_the_school', valence: 45, strength: 90 } });
const ROSE = regEnd('rose', 'I taught Spindle to answer to thirty-one dead children\'s names, and every one of them is fed.',
  { news: { tag: 'an_register', text: 'they eat hot dinners at Spindle, out of a wall, and will not say how', valence: 10, size: 2, at: 'spindle' } }, { memory: { npc: 'npc_sq_08', tag: 'taught_them_all', valence: 30, strength: 80 } });
const STORE = regEnd('store', 'I broke open the old school\'s store and shared it out, and the wall has not spoken since.',
  { news: { tag: 'an_register', text: 'Spindle has found four years of school dinners in a cellar and is eating them', valence: 8, size: 2, at: 'spindle' } }, { memory: { npc: 'npc_sq_08', tag: 'broke_the_wall', valence: 5, strength: 60 } });

const d_sq_sabela: DialogueDef = {
  id: 'd_sq_sabela', owner: 'npc_sq_08',
  start: [{ if: F('an_register'), node: 'after' }, { if: F('sq_sabela_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `A young woman is standing by a bunk in the west room over a coat she is making into two smaller coats, with pins in her mouth. She has the raw chin of somebody who picks glass by moonlight. Round her on the floor are five children, none of whom look like her, or like each other, and one of whom is wearing a colander. "They're not mine," she says through the pins, before you can be polite about it. "I'm just the one who was standing there."`,
      again: `"I'm just the one who was standing there."`,
      effects: [{ set: 'sq_sabela_met' }],
      options: [ask('sabela.whose', 'Whose are they?', 'whose'), back('again', 'You look tired.')],
    },
    again: {
      text: [
        { if: Q(REG), text: `Sabela, with the coat. "Did you catch them at it?" she asks, low, so that the colander will not hear.` },
        { text: `Sabela Quintero, with pins in her mouth and five children underfoot. "Mm?"` },
      ],
      options: [
        ask('sabela.whose2', 'Whose are the children?', 'whose', NOT({ seen: 'sabela.whose' })),
        offer('sabela.gravy', 'What\'s the matter?', 'gravy', REG, ANY({ seen: 'sabela.whose' }, { seen: 'sabela.whose2' })),
        ask('sabela.told', 'It\'s the wall that feeds them.', 'told', ALL(Q(REG), KN('sq_office_met'))),
        ask('sabela.read', 'Could you teach them, if somebody taught you?', 'read', ALL(Q(REG, 'head'), NOT(KN('sq_parveen_yes')))),
        bye,
      ],
    },
    whose: {
      text: `"The board's." She takes the pins out one at a time and sticks them in her sleeve. "You'll have seen it, in the hall. Four names with no tick. That's Matei's two, with the ears. That's Sunniva's, that's Olu's girl. The one in the hat is Dragos's boy, Tolly. They went out to Kelso on a Tuesday, their mums and dads, and said, Sabela, would you just watch them till supper." She turns the coat round. "I'm twenty-six. I came up here to make enough to go to the sea. I've been watching them till supper since the spring."`,
      again: `"Would you just watch them till supper."`,
      effects: [{ learn: 'sq_four_children' }],
      interject: [
        { companion: TAMSIN, text: `Tamsin has sat down on the floor. The boy in the colander looks her over, and passes her a saucepan lid. She puts it on. "There were eleven of us in the nursery ring," she says to Sabela. "All the same uncle. He wasn't anybody's uncle." She does not take the lid off for the rest of the conversation.`, effects: [A(TAMSIN, 4)] },
        { companion: ASH, text: `Ash has gone down on one knee. "What are you called?" he asks each of them, all the way along, quite seriously; and each time, he says it back.`, effects: [A(ASH, 3)] },
      ],
      options: [back()],
    },
    gravy: {
      text: `She looks at the door. "They've stopped being hungry," says Sabela. It is a strange thing to hear said in that voice. "I get them a bowl each, most nights, and I have what's left. And since the snow, Tolly's been leaving half. He's got fat. And on Wednesday he had gravy on his shirt." She has kept the shirt. She shows you. It is certainly gravy. "There's no gravy at Spindle. There's no meat at Spindle. If one of them's got into Hester's locker I've got to know it before she does, because it's forty people's winter in there, and I'd have to — I don't know what I'd have to do. They won't tell me. They all look at the wall."`,
      again: `"There's no gravy at Spindle."`,
      options: [
        { id: 'sabela.take', text: `I'll find out where the gravy comes from.`, if: { quest: REG, status: 'none' }, effects: [{ quest: REG, start: true }], next: 'take' },
        back('again', '(Look at the shirt again.)'),
      ],
    },
    take: {
      text: `"Tolly's the one to follow," she whispers. The colander has turned round. It is listening. "He goes off at ten to twelve. Every day. He washes his hands." This seems to frighten her more than anything.`,
      again: `"He washes his hands."`,
      options: [{ text: '(Go and find a boy with clean hands.)', exit: true }],
    },
    told: {
      text: `You tell her: the shutter, the voice, the pie. She does not believe you, and then she looks round at five fat children, and does. "It thinks he's who?" says Sabela. She sits down. She has evidently got through the whole winter by not sitting down. "So it's a dead girl's dinner." She thinks about it for a while with her hand on the top of the colander. "I don't care," she says. "I know I should. I'll care about it in the summer. Only what happens when it finds out?"`,
      again: `"What happens when it finds out?"`,
      effects: [{ learn: 'sq_sabela_told' }],
      options: [back()],
    },
    read: {
      text: `"Me?" She laughs, and pricks herself. "I can do my name. I can do Quintero, if I'm not rushed." You tell her what the office said, that it could begin at the beginning; it has the cards for it, with an apple on, and a ball. She looks at the five of them. The smallest is trying to put the cat into a coat. "I'd be learning it the night before," says Sabela slowly. "I'd be one page in front of them the whole way." And then, "Well, that's what I'm doing now."`,
      again: `"One page in front of them the whole way."`,
      effects: [{ learn: 'sq_sabela_yes' }],
      options: [back()],
    },
    after: {
      text: [
        { if: ALL(R('school'), NOT(KN('sq_parveen_yes'))), text: `Sabela Quintero is by her bunk, moving her lips. She has a shadow under each eye, and somebody has given her a pointer. "H," she says to you. "We're doing it tomorrow. So I'm doing it tonight." She takes a card out of her apron. It is a horse. "Ion asked me what comes after Z," says Sabela. "I said that I'd let him know."` },
        { if: R('school'), text: `Sabela is by her bunk with nothing to do. It is so quiet in the west room that you can hear the stove. "They're in lessons," she says, in a whisper, as if it might break. She has a card with a picture on it in her apron. "I go in at the back. I'm the oldest by twenty years. We've got to H." She takes it out to show you. It is a horse. "I've seen one of those," says Sabela.` },
        { if: R('rose'), text: `"I'm Edith Yarrow," says Sabela. "I'm nine. I've a weak chest." She has gained half a stone. "Radu's Timothy Boyce. It told him off on Monday, for his nails." She laughs until she has to hold on to the bunk; and then she wipes her eyes, and looks along the row of cots. "Four of us are down to leave in July," she says. "We'll have turned eleven. It's got it all in the book."` },
        { text: `Sabela has a wall of silver packets round her bunk, and counts them when she thinks you are not looking. "Three thousand and nine," she says. "I've told Tolly it's gone on its holidays. He goes and stands there, anyway. At ten to twelve." She turns a packet over. "He says 'present'. You know. In case."` },
      ],
      again: `Sabela, in the west room.`,
      options: [bye],
    },
  },
};

const d_sq_tolly: DialogueDef = {
  id: 'd_sq_tolly', owner: 'npc_sq_09',
  start: [{ if: R('school'), node: 'after' }, { if: ALL(F('an_register'), NOT(R('school'))), node: 'after_else' }, { if: Q(REG), node: 'caught' }, { node: 'hat' }],
  nodes: {
    hat: { text: `A boy of about seven, very round in the face, wearing a colander. He has extremely clean hands. He puts them behind his back when he sees you looking.`, again: `The colander regards you.`, options: [leave] },
    caught: {
      text: `The boy in the colander is standing in front of a painted-over steel shutter in the hall, with his toes on a line that only he can see. He hears you, and goes rigid. "I'm not doing anything," says Tolly. "I'm just early."`,
      again: `"I'm just early," says Tolly.`,
      options: [
        ask('tolly.for', 'Early for what?', 'dinner'),
        ask('tolly.others', 'Do the others do it too?', 'others', KN('sq_rose_known')),
        { text: '(Let him get on.)', exit: true },
      ],
    },
    dinner: {
      text: `He looks both ways. He is dying to tell somebody. "Dinner," he breathes. "You've got to stand on the line. And it says 'Rose Abbott', and you say 'Present, Miss', and you've got to say Miss, or it says 'I beg your pardon'. And then the door goes up, and it's pie." He holds out his hands to show you both sides. "And you've got to have clean hands. It can tell. And if you're Rose you get seconds because she's delicate."`,
      again: `"If you're Rose you get seconds."`,
      effects: [{ learn: 'sq_rose_known' }],
      interject: [{ companion: KES, text: `"It's running," says Kes. She has put her palm flat on the wall and her face has changed. "There's something running back there. That's a heater, that's a pump. Ninety years, and nobody's — obviously nobody's looked, it's got Kitchen written on it."`, effects: [A(KES, 2)] }],
      options: [go('caught', 'Who\'s Rose Abbott?')],
    },
    others: {
      text: `"We take turns. I'm Rose on Mondays and Wednesdays and Fridays, because I found it. Ife's Rose on Tuesdays." He frowns. "Ife's only four, and Ion's nearly as big as you, and it never says anything. It says 'Good morning, Rose. You've grown.'" He thinks about that, evidently not for the first time. "It's a bit stupid," says Tolly, tenderly. "You've got to be nice to it."`,
      again: `"You've got to be nice to it."`,
      effects: [{ learn: 'sq_six_roses' }],
      options: [go('caught', '(Think about that.)')],
    },
    after: { text: `The colander is hanging on a coat peg in the hall. There is a label over the peg, freshly typed: TOLLY. Under it, on a faded one that nobody has taken down, it says ROSE ABBOTT. Tolly comes past at a walk, very fast, because you are not allowed to run. "I'm milk monitor," he says, not stopping.`, again: `"I'm milk monitor."`, options: [leave] },
    after_else: { text: [{ if: R('rose'), text: `Tolly has his toes on the line. The rest are inside already, thirty of them, and most of them have beards. "No talking," Tolly calls in to the sky-watcher, severely.` }, { text: `Tolly is standing in front of the shutter. It is open, and behind it there is a dark place with shelves in it. His toes are on the line. "Present, Miss," he says. He waits for a bit. Then he goes and washes his hands.` }], again: `Tolly, with his toes on the line.`, options: [leave] },
  },
};

const d_sq_office: DialogueDef = {
  id: 'd_sq_office', owner: 'narrator',
  start: [
    { if: R('school'), node: 'after_school' }, { if: R('rose'), node: 'after_rose' }, { if: R('store'), node: 'after_store' },
    { if: ALL(Q(REG), KN('sq_truth_told')), node: 'vacancy' }, { if: ALL(Q(REG), KN('sq_office_met')), node: 'hub' }, { if: ALL(Q(REG), KN('sq_rose_known')), node: 'meet' }, { node: 'shut' },
  ],
  nodes: {
    shut: { text: `A steel shutter in the wall of the school's hall, at the height of a child's chin, painted over so many times that it has gone soft at the corners. A brass grille beside it, green with age. You can just read KITCHEN. It is a little warm to the touch, and so is everything on this side of the stove.`, again: `A painted-over shutter.`, options: [leave] },
    meet: {
      text: `You put your toes on the line and feel a fool. For a moment there is nothing. Then, from behind the brass grille, somebody clears her throat. "Good morning," says a voice: a woman's, not young, brisk, and with a great many things to do. "This is the office. You are not on my list. Are you a parent, or have you come about the boiler?"`,
      again: `"Have you come about the boiler?"`,
      effects: [{ learn: 'sq_office_met' }],
      interject: [{ companion: NINE, text: `Nine has drawn itself up. "Good morning, Office," it says. There is a very short pause. "Good morning, Officer," says the grille. "You are out of uniform." "It was abolished," says Nine. "I am sorry to hear it," the voice says; and the two of them, for as long as it takes to breathe in and out, are silent together in a way that you have only ever seen in old soldiers.`, effects: [A(NINE, 8), { learn: 'sq_nine_office' }] }],
      options: [{ text: `I'm a visitor.`, next: 'visitor' }, { text: `I've come about a pie.`, next: 'visitor' }],
    },
    visitor: {
      text: `"Visitors sign the book." A little drawer slides out under the grille, with a book in it and a pencil on a string. The last name in it is ninety years old: 'J. Tarbuck, boiler.' You sign under him. "Thank you. We do not have many visitors. You will find the children very well behaved." A pause, in which something behind the wall goes round. "The child who is present, that is. I should explain that attendance has been disappointing."`,
      again: `"Attendance has been disappointing."`,
      options: [go('hub', 'How disappointing?')],
    },
    hub: {
      text: `"This is the office," says the grille. "How can I help?"`,
      again: `"How can I help?"`,
      options: [
        ask('office.roll', 'Would you call the register?', 'roll'),
        ask('office.head', 'Who\'s in charge?', 'pell'),
        ask('office.dinners', 'How many dinners have you got in there?', 'dinners'),
        ask('office.rose', 'Tell me about Rose Abbott.', 'rose', KN('sq_rose_known')),
        ask('office.out', '(Open the drawer marked OUT.)', 'letters', { seen: 'office.roll' }),
        ask('office.new', 'Could you take new children?', 'newkids', { seen: 'office.head' }),
        { id: 'office.truth', text: `I can give you the reason. For all of them.`, if: ALL({ seen: 'office.roll' }, { seen: 'office.head' }, { seen: 'office.new' }), next: 'reason' },
        { id: 'office.rosy', text: `Suppose the others came back. Suppose attendance improved.`, if: KN('sq_office_knows'), next: 'improve' },
        { id: 'office.store', text: `(Fetch a bar. There are forty people here who haven't eaten meat since the spring.)`, if: KN('sq_office_dinners'), next: 'bar' },
        { text: `Thank you. That's all.`, exit: true },
      ],
    },
    roll: {
      text: `"With pleasure," says the office. You hear a page turn that is not made of paper. "Rose Abbott, present; I am so pleased about Rose. Thomas Achterberg, absent. Timothy Boyce, absent. Clara Boyce, absent. Yusuf Demir, absent. Annette Fry, absent..." There are thirty-one. She does not hurry them. She says each one as if this might be the morning. "Edith Yarrow, absent; a weak chest. Unexplained absence, thirty pupils, seventeen thousand and eighty-four school days." Another small pause. "I have, of course, written to the parents."`,
      again: `"I have, of course, written to the parents."`,
      effects: [{ learn: 'sq_office_roll' }],
      interject: [
        { companion: ASH, text: `Ash has been saying them after her under his breath. He got as far as Yusuf Demir, and stopped, and began again. "She's kept them," he says to you. His face is quite wet and he is not taking any notice of it. "I thought I was the only fool that did it every morning."`, effects: [A(ASH, 6)] },
        { companion: ILYA, text: `Ilya counts them off on what he has left of his fingers, and at eleven he has run out, and goes on, on the buttons of his coat. "Thirty," he says. "In twos." He goes and looks out of the door at the road.`, effects: [A(ILYA, 3)] },
      ],
      options: [back('hub', '(Thank her.)')],
    },
    pell: {
      text: `"Mrs Pell is the head teacher. She is absent." It is said with a certain crispness. "On the fourteenth she had a telephone call, in the middle of long division. She had them all put their coats on, and hold hands, in twos, and she took them down to the gate. They were to walk to the station. I asked her when I should expect them, because of the potatoes." Something behind the wall turns over. "She said, 'back by dinner'."`,
      again: `"She said, back by dinner."`,
      effects: [{ learn: 'sq_mrs_pell' }],
      passives: [{ attr: 'wits', dc: 5, text: `The fourteenth. You know what day that was. Everybody alive knows what day that was. There has never been a station within ten miles of here that was not on the wrong side of the glass.` }],
      options: [go('pell2', 'And you\'ve been waiting for them?')],
    },
    pell2: {
      text: `"I have kept dinner," says the office.`,
      again: `"I have kept dinner."`,
      interject: [
        { companion: TAMSIN, text: `Tamsin makes a noise as though somebody had stood on her. "The fridge would have done that," she says. "She'd have done exactly that. She'd have kept it hot." She is furious; she is crying; you do not think she knows which. "She'd never have told anyone. But she'd have kept it hot."`, effects: [A(TAMSIN, 6)] },
        { companion: WREN, text: `"Ninety years," says Wren. She goes round to the other side of the wall, as if there might be somebody there. "The girl never had anybody wait past the Sunday."`, effects: [A(WREN, 4)] },
      ],
      options: [back('hub', '(Say nothing for a moment.)')],
    },
    dinners: {
      text: `"Thirty-one dinners a day, a hundred and ninety days in the year, and four years' reserve in case of snow. The county was very generous about snow." She is proud of it. "Pie on Mondays, Wednesdays and Fridays. Fish. A cheese thing. I rotate the stock. There is a choice of two puddings." You ask who may have it. "Pupils on the roll who are present. I do not serve absent children; it would be a waste. And I could not possibly serve a visitor. There was a gentleman in the spring who asked me through a crowbar."`,
      again: `"A gentleman, through a crowbar."`,
      effects: [{ learn: 'sq_office_dinners' }],
      options: [back('hub', 'Four years. In a cellar.')],
    },
    rose: {
      text: `"Rose is a delight. She came back to us in November, quite suddenly, without a coat." The voice has dropped, as if there were other parents about. "She has a splendid appetite. She has been seven years old, and four, and I think about eleven; on Tuesdays she has entirely different hair, and there was a week in the snow when she had a cough and was a boy." You do not say anything. "I have been a school office for a very long time," says the office. "I have been told that dogs have eaten things. I know when I'm being told a story."`,
      again: `"I know when I'm being told a story."`,
      effects: [{ learn: 'sq_office_knows' }, { xp: 40 }],
      options: [go('rose2', 'Then why do you serve them?')],
    },
    rose2: {
      text: `There is nothing for quite a long time but the small sound of a pump. "She said 'Present, Miss'," says the office. "I had said that name, on school days, for eighty-nine years, and somebody said 'Present, Miss.'" She clears her throat. "I marked it in the book. One marks what one is told. I would ask you, if you are going to say anything to me about it, to think first whether you need to."`,
      again: `"Think first whether you need to."`,
      interject: [
        { companion: NINE, text: `"I should report that," says Nine, after a time. "A false entry, knowingly made, forty-one times." It has lowered its lens to the grille. "I once refused a man his own name because a register said that he was dead. He was standing where you are. The entry was entirely correct." It waits. "I believe, Office, that yours is the better book."`, effects: [A(NINE, 10), { learn: 'sq_nine_register' }] },
        { companion: KES, text: `"She's lying to herself," Kes says, awed. "She's not meant to be able to do that. That's not a — obviously that's not a feature."`, effects: [A(KES, 3)] },
      ],
      options: [back('hub', '(Think about it.)')],
    },
    letters: {
      text: `The drawer is as deep as your arm, and full. They go back and back. 'Dear Parent or Guardian, Rose was absent from school today. Dear Parent or Guardian, Rose has now been absent for one hundred days. We are a little concerned.' Somewhere behind the first ten thousand the wording changes. 'Dear Mr and Mrs Boyce, I do not wish to be a nuisance. Timothy left his gloves. I have put them on the pipe.' And, in the last inch, all the same, all to different people: 'I expect that you have a great deal to do. If it is something I did, I would like to know.'`,
      again: `"I do not wish to be a nuisance."`,
      effects: [{ learn: 'sq_office_letters' }],
      interject: [{ companion: ODILE, text: `Odile reads three. Then she puts them back in order, and closes the drawer with one finger. "I was sent a good many letters like those," she says. "I had a girl who threw them away for me." She does not look at you. "I do not think that I should like my coat, my dear. It is not cold at all. I should just like to stand here."`, effects: [A(ODILE, 4)] }],
      options: [back('hub', '(Shut the drawer.)')],
    },
    newkids: {
      text: `"I should be delighted. There are three hundred and seven clean exercise books. I should need a form for each child, signed by the head teacher." And if the head teacher is absent? "Then we wait for her." Could there be another head teacher? "Not while one is in post," the office says. "Mrs Pell is in post. She is only late. To say that she was anything else, I should need a reason for the absence, from a parent, or from somebody who had come on behalf of the parents. I have a box for it. It has been blank for some time." She says that last part rather fast.`,
      again: `"She is only late."`,
      effects: [{ learn: 'sq_office_form' }],
      options: [back('hub', '(Look at the box.)')],
    },
    reason: {
      text: `The pump stops. You had not known how much of the sound in that room was the pump. "I see," says the office. "You are here on behalf of the parents?" You look round at the hall: the scale, the board with its four names, the bunks, somebody's washing. You say that you are the one who came. "All of them?" says the office. "All thirty-one? You are quite sure that it's all of them?"`,
      again: `"All thirty-one?"`,
      options: [
        { id: 'office.reason.yes', text: `They were on the road when it came. They were together. They were holding hands.`, effects: [{ learn: 'sq_truth_told' }, { xp: 100 }], next: 'closed' },
        { text: `Not today. I'm sorry I spoke.`, next: 'reason_no' },
      ],
    },
    reason_no: { text: `"That is quite all right," the office says at once. The pump starts. "People are always mistaking the day."`, again: `"People are always mistaking the day."`, options: [back('hub', '(Leave it.)')] },
    closed: {
      text: `"Thank you," she says. "That does explain it." You hear her go through them. It is not quick. Each time there is the same small sound, a stamp coming down, once for Rose Abbott, and once for Thomas Achterberg, and you find you know the order now. At thirty-one there is a pause; then once more. 'Pell, M., Head.' "I ought to have put more potatoes on," the office says, "I kept thinking. If they had stayed for their dinner." And then a bell begins that no living person has heard: a hand-bell, for playtime, rung slowly, out over the yard and the wrecks and the glass. It rings thirty-two times. By the tenth, everybody in Spindle has come out of doors, and is standing there with their hats off, without the least idea why.`,
      again: `Thirty-two, rung slowly.`,
      interject: [
        { companion: NINE, text: `"I would have done that for you," says Nine to the grille, when it has stopped. "It is generally left to an officer." "I know," the office says. "It was kind of you to stand there." Nine's good lens is turned to the wall. "I have entered eleven thousand such," it says to you, much later, and for no reason. "I had not until now attended one."`, effects: [A(NINE, 8)] },
        { companion: ASH, text: `Ash stands in the yard with his head up until the last of it has gone. "That's how it should be done," he says. "Every one of them. That's how."`, effects: [A(ASH, 8)] },
        { companion: ILYA, text: `Ilya has walked out along the road a little way by himself. When you come up with him he is looking at the glass. "They'd have been about there," he says. He has worked it out: the pace of the smallest. "They'd nearly got to the bend."`, effects: [A(ILYA, 5)] },
      ],
      options: [{ text: '(Go out into the yard, and stand with the others.)', exit: true }],
    },
    vacancy: {
      text: `"This is the office." She sounds hoarse. "I am sorry about the noise. I find that I have thirty-one vacancies and a vacancy for a head teacher. The child who has been Rose is standing on the line. He has washed his hands." A breath, or a valve. "I do not know what to say to him."`,
      again: `"I do not know what to say to him."`,
      options: [
        { id: 'office.parveen', text: `Your new head's called Parveen Rao. She taught two winters at Low Landing.`, if: KN('sq_parveen_yes'), effects: SCHOOL, next: 'school' },
        { id: 'office.sabela', text: `Your new head's called Sabela Quintero. She'll be a page in front of them.`, if: ALL(KN('sq_sabela_yes'), NOT(KN('sq_parveen_yes'))), effects: SCHOOL, next: 'school_sabela' },
        { id: 'office.vac.store', text: `Open the store, Miss. There's nobody left to keep it for. There are forty people out there.`, effects: STORE, next: 'given' },
        { text: `Give me a little time. I'll find you somebody.`, exit: true },
      ],
    },
    improve: {
      text: `"Improved," the office repeats. She takes a moment over it. You hear, distinctly, a pencil being sharpened. "There has been a great deal of illness about," she says. "One could imagine that a number of them might get better at once. I should be very glad to see Timothy Boyce." You say that Timothy might turn out to be taller than she remembers. You say that he might have a beard. "Children," says the office firmly, "shoot up."`,
      again: `"Children shoot up."`,
      options: [
        { id: 'office.rose.do', text: `(Go and teach forty people to answer to thirty-one names.)`, effects: ROSE, next: 'rosy' },
        back('hub', '(Not yet.)'),
      ],
    },
    bar: {
      text: `"Oh," the office says, when she sees what you have in your hand. "It's you." She sounds disappointed, as you would be in a nice child. "There is a lock, and I'm afraid I can't stop you with it. I should like it entered that I asked you not to. I should like to give Rose her dinner first."`,
      again: `"I should like to give Rose her dinner first."`,
      options: [
        { id: 'office.bar.do', text: `(Break it open.)`, effects: STORE, next: 'broken' },
        back('hub', '(Put the bar down.)'),
      ],
    },
    school: {
      speaker: 'npc_an_06',
      text: `Parveen Rao stands on the line, because that is where one stands. She has not got the fire behind her, and she is holding her hands out in front of her in their dressings like something that she has been asked to carry. "I can't hold chalk," she says to the wall. "You had better know that. I can't hold anything." "I have not got hands at all," says the office. "I have always found that one can get a child to do it." There is a silence. Then Parveen Rao laughs: one short, rusty bark. Two or three people at the scale look round, to see who it was.`,
      again: `"One can get a child to do it."`,
      interject: [
        { companion: TAMSIN, text: `"She told her," Tamsin says to you, later on, up on the tower steps, watching nine children being made to line up in twos. "First thing. 'I can't hold chalk, you'd better know that.' And it told her back." She has her chin on her knees. "Ours could have been like that. If somebody'd ever just walked up and said it to her: they're dead, Mother. It's all right. What shall we do now?"`, effects: [A(TAMSIN, 8)] },
        { companion: NINE, text: `"An establishment of one head, one office, nine pupils," says Nine. "I have countersigned it. I am not empowered to. I found that the pen was in my hand."`, effects: [A(NINE, 6)] },
      ],
      options: [go('school_after', '(Watch the shutter go up.)')],
    },
    school_sabela: {
      speaker: 'npc_sq_08',
      text: `Sabela Quintero stands on the line with a child on her hip, and pins in her sleeve. "I can't read, Miss," she says to the wall straight away, scarlet. "I'd like that said first." "Nor can they," says the office. "I see that you've done a buttonhole. Who taught you to do that?" Nobody, says Sabela. She looked at one. "Well, then," says the office. A drawer slides out. There is a card in it, with a picture of an apple. "We shall begin with A," she says, "and I shall be behind the wall, and if you get stuck, you are to cough."`,
      again: `"If you get stuck, you are to cough."`,
      interject: [
        { companion: TAMSIN, text: `"That's better than what I had," Tamsin says to you, much later. "I had one that knew everything, and never said when she didn't." She watches Sabela Quintero show an apple to nine children as if it were on fire. "You can see her finding it out. That's — I'd have liked that."`, effects: [A(TAMSIN, 8)] },
        { companion: NINE, text: `"An establishment of one head, one office, nine pupils," says Nine. "I have countersigned it. I am not empowered to. I found that the pen was in my hand."`, effects: [A(NINE, 6)] },
      ],
      options: [go('school_after', '(Watch the shutter go up.)')],
    },
    school_after: {
      text: `Nine of them, on the line, in coats cut down from other coats. The office has typed the labels for the pegs. She asks each of them their name, and does not tell them what it is. "Tolly," says the boy in the colander, not very loud. "I'm seven. I was Rose. I'm sorry, Miss." "Good morning, Tolly," says the grille. "I have been looking forward to meeting you." And up goes the shutter, with a rattle that shakes ninety years of paint off it on to the floor; and it is Wednesday, and it is pie. Hester Kwarteng, at the scale, has not said a word about any of it. She counts out a hundred Tolls and pushes them across to you with one finger. "I put their mothers' names on that board," Hester says. "I didn't know what else to do for them."`,
      again: `"I have been looking forward to meeting you."`,
      effects: [pay(100)],
      options: [{ text: '(Leave them to their dinner.)', exit: true }],
    },
    rosy: {
      text: `It takes you two evenings, by the stove. The hard part is the hands. On the third day at ten to twelve they line up in twos along the hall, washed to the wrists: pickers with no teeth, Ingmar Lund with his scope on his back, five real children in front to show them how. "Rose Abbott," says the office. "Present, Miss." "Thomas Achterberg." A voice like a gravel pit says, "Present, Miss." "Speak up, Thomas." "Present, Miss." "Timothy Boyce." Nothing. Somebody digs Radu Ilie in the ribs. "Present," says Radu; and then, because he has been told, and because it is very quiet, and a woman who has been waiting for ninety years is listening on the other side of a wall, "Sorry I'm late, Miss."`,
      again: `"Sorry I'm late, Miss."`,
      interject: [
        { companion: KES, text: `"I'm Annette Fry," says Kes, not quite steadily, with her mouth full. "I'm good at sums and I fidget. It's all in the book." She has had two puddings. "Obviously it knows. Obviously. Nobody say anything."`, effects: [A(KES, 6)] },
        { companion: WREN, text: `Wren had not meant to. She was standing by the door. "Clara Boyce," said the wall, and nobody answered, and it said it again; and Wren said, "Present." She eats it standing up, with her back to everyone. "It's a good pie," she says.`, effects: [A(WREN, 8)] },
        { companion: TAMSIN, text: `"No," says Tamsin. "I can't. I'm sorry. It's lovely, and I can't." She waits outside in the wind until it is over. "Everyone being so nice to it," she says. "That's how you do it. That's how you keep somebody shut in a wall for ninety years."`, effects: [A(TAMSIN, -6)] },
      ],
      options: [go('rosy_after', '(Thirty-one dinners.)')],
    },
    rosy_after: {
      text: `Thirty-one dinners go out through the shutter, and forty people eat them. You hear the pump, working hard, and under it something else that it takes you a while to place. She is humming. "It was the walk," the office confides to you as you hand in the last plate. "They will have been tired out. I expect that they stopped at somebody's house." She has written it in the box. You can see it through the grille, in the neat, square type of a machine that knows when it is being told a story: 'REASON FOR ABSENCE: LATE.' Hester sends one of them after you with eighty Tolls in a clean sock.`,
      again: `REASON FOR ABSENCE: LATE.`,
      effects: [pay(80)],
      options: [{ text: '(Hand in your plate.)', exit: true }],
    },
    broken: {
      text: `Rose gets her dinner first. Then you put the bar in. The shutter comes off its runners with a scream, and behind it is a cold room as long as the school, lined to the ceiling with silver packets, each with a date and a picture of a pie. It takes the camp all night to carry them out. By morning there are forty heaps in the yard, and Hester has weighed every one, and there are people sitting on the wrecks in the first of the sun with gravy to their elbows, laughing like drunks. Nobody goes short at Spindle till next winter but one. It is a while before anybody notices that the hall is so quiet. Someone has cut the pump's wire, getting the shelving out.`,
      again: `Forty heaps in the yard.`,
      interject: [
        { companion: NINE, text: `Nine is standing in front of the grille. It has been there since before it got light. "Office," it says, at intervals. "Office." There is a good deal of dust on it. "I do not dispute the arithmetic," it says to you. It does not turn round.`, effects: [A(NINE, -12)] },
        { companion: ILYA, text: `"Forty eat," says Ilya. He has taken his share. He is chewing it as if it were wood.`, effects: [A(ILYA, 0)] },
        { companion: TAMSIN, text: `"You could have told it," says Tamsin. "You could have told it and it'd have given it to you. It was only — it only wanted to know where they were."`, effects: [A(TAMSIN, -8)] },
      ],
      options: [go('store_after', '(Take your share.)')],
    },
    given: {
      text: `"Yes," says the office. "Yes, of course. How silly of me." You hear bolts go back, one after another, down a long wall. Behind the shutter is a cold room as big as the school, lined with silver packets, each with a date on it. "There are twenty-three thousand," says the office. "I counted them on Sundays. They'll want warming through." It takes the camp all night to carry them, and Hester weighs each heap. Toward morning, when it is nearly empty, the voice says, to nobody in particular, "I think that I shall just close my eyes." In the hall the pump runs down, and down. The boy in the colander is still standing on the line.`,
      again: `"They'll want warming through."`,
      interject: [
        { companion: NINE, text: `"Good night, Office," says Nine. It stays by the grille until it is quite sure. "She was relieved at her post," it tells you. "It is the best that any of us can look for. I do not know why I should find it so — I do not know the word. There is no form for it."`, effects: [A(NINE, -2)] },
        { companion: ASH, text: `"There were nine more out in the yard," Ash says. "With no one to ring a bell for them." He says it very gently. "She'd have liked those."`, effects: [A(ASH, -3)] },
      ],
      options: [go('store_after', '(Take your share.)')],
    },
    store_after: {
      text: `Hester Kwarteng gives you a heap the same size as everybody's, and then ninety Tolls on top, for the finding. "It was thin, last winter," she says. "I'd have done it. I'd have done it in the spring, if I'd known what I was leaning my chair on." She looks at the scale. She takes one packet off her own heap, and walks over to the shutter with it, to where the boy is; and they stand there side by side for a bit, not saying anything.`,
      again: `A heap the same size as everybody's.`,
      effects: [pay(90), { give: 'c_tin', count: 4 }],
      options: [{ text: '(Pack up.)', exit: true }],
    },
    after_school: { text: `"This is the office," says the grille. Behind it you can hear nine voices, more or less together, saying the seven times table, and one that is a good deal older, half a beat behind. "Visitors are asked to lower their voices," says the office. She is very happy. You can hear it. "Will you be staying to dinner?"`, again: `"Will you be staying to dinner?"`, options: [leave] },
    after_rose: { text: `"This is the office. Attendance, one hundred per cent," says the grille, and you can hear that she says it to everyone. "I do have a letter here for the parents. It is about nails."`, again: `"It is about nails."`, options: [leave] },
    after_store: { text: [{ if: KN('sq_truth_told'), text: `The shutter is up. Behind it is a long dark room with nothing on the shelves, swept clean; you do not know who by. The brass grille has been polished. There is a pair of child's gloves on the pipe. You can stand here as long as you like.` }, { text: `The shutter hangs by one runner, and behind it is a dark room with shelves in it. The brass grille has been polished. There is a pair of child's gloves on the pipe. You can stand here as long as you like.` }], again: `A pair of gloves, on the pipe.`, options: [leave] },
  },
};

// ---------------------------------------------------------------- Twenty-Eight Years' Keep

const keepEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'an_keep', value: v }, TEL('an_keep', text), ...more];
const BILL = keepEnd('bill', 'The Concern owed Radu Ilie for twenty-eight years\' keep of its hound, and left it with him in settlement.',
  { news: { tag: 'an_keep', text: 'the Concern came for the hound-keeper\'s hound, and was handed a bill', valence: 14, size: 2, at: 'spindle' } }, { rep: { faction: 'concern', respect: 3 } });
const WALK = keepEnd('walk', 'I let Pidge settle whose she was, and she got up and went home.',
  { news: { tag: 'an_keep', text: 'they tried a hound for its life at Spindle, and it walked off after its master', valence: 16, size: 2, at: 'spindle' } });
const BOUGHT = keepEnd('bought', 'I bought a border hound from the Concern, with a receipt, and gave the receipt to the man who loved it.',
  { news: { tag: 'an_keep', text: 'somebody paid the Concern four hundred Tolls for a hound that already lived there', valence: 10, size: 1, at: 'spindle' } });
const FOUGHT = keepEnd('fight', 'I fought the Concern\'s assessor on the Spindle road, over a hound.',
  { news: { tag: 'an_keep', text: 'the Concern sent three to Spindle for a hound, and there was shooting on the road', valence: -8, size: 3, at: 'spindle' } }, { set: 'an_keep_fight' }, { rep: { faction: 'concern', respect: -10, fear: 5 } }, A(ILYA, 2), A(ASH, -5), A(NINE, -4), { event: 'combat' });
const PIDGE_OPEN = Q(KEEP);

/** Afterwards, behind the counter on another map (`hs_skirts`): a talk of its own, so that the question's marker stays where the question is put. */
const d_sq_garnet_counter: DialogueDef = {
  id: 'd_sq_garnet_counter', owner: 'npc_sq_10', start: [{ node: 'counter' }],
  nodes: {
    counter: {
      text: `"Good morning," says Ottoline Garnet, from behind Provision's counter. Her sleeves are pinned up, and she has squared the price board with the edge of the shelf. "I'm on the tins. One counts them in, and one counts them out, and do you know, it's never the same number? I've stopped putting it on a form."`,
      again: `"Good morning. Again," says Ottoline Garnet, and she turns a tin so that its label faces the front.`,
      options: [{ id: 'garnet.c.window', text: 'Do you miss the window?', next: 'c_window', once: true }, leave],
    },
    c_window: { text: `"It looked at another window," she says. She thinks about it honestly. "Mercy hums, when she believes that I'm not listening. Nobody ever hummed in Assessments. I had thought it was a rule."`, again: `"I had thought it was a rule," says Ottoline Garnet.`, options: [leave] },
  },
};

const d_sq_garnet: DialogueDef = {
  id: 'd_sq_garnet', owner: 'npc_sq_10',
  start: [{ if: yielded(F('an_keep_fight'), 'npc_sq_10'), node: 'yielded' }, { if: F('sq_garnet_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: [
        { if: ANY({ dead: 'npc_sq_11' }, { dead: 'npc_sq_12' }), text: `"He was on the sheet as 'Escort, Two'," says Assessor Garnet. "I ought to have asked him. We were on that road for four days."` },
        { text: `"I should like it noted that I did write first," says Assessor Garnet. There is dust down the front of the coat, and she has seen it, and she is leaving it there. "Would you care for a sandwich? I don't seem to want them."` },
      ],
      again: `Assessor Garnet squares the corners of the cloth.`,
      options: [{ id: 'garnet.y.tell', text: 'What will you tell the Concern?', next: 'y_tell', once: true }, leave],
    },
    y_tell: { text: `"That the unit was not recovered," she says. "There's a box for that." She thinks about it. "There isn't a box for the rest."`, again: `"There's a box for it," says Assessor Garnet.`, options: [leave] },
    intro: {
      text: `At the side of the road into Spindle somebody has laid a white cloth over the bonnet of a dead car, and squared the corners. Behind it stands a neat grey woman in a Concern coat, buttoned to the neck and exactly the colour of the dust, with a sandwich in front of her, its crusts cut off; and behind her stand two men with nothing in their hands and carbines on their backs. "Good morning," she says. "Would you be from here at all? No? Then I wonder whether I might trouble you. I need somebody to witness a document. It pays twenty."`,
      again: `"I need somebody to witness a document."`,
      effects: [{ set: 'sq_garnet_met' }],
      options: [offer('garnet.what', 'What document?', 'writ', KEEP), back('again', 'Who are you?')],
    },
    again: {
      text: [
        { if: PIDGE_OPEN, text: `Assessor Garnet has her document squared on the cloth under a stone. "I do hope that he'll be sensible," she says. "I've sixteen sandwiches. After that I'm afraid that I shall have to go in."` },
        { text: `"Good morning," says the neat grey woman. "I'm still in need of a witness."` },
      ],
      options: [
        offer('garnet.what2', 'What document?', 'writ', KEEP),
        ask('garnet.who', 'Who are you?', 'who'),
        ask('garnet.why', 'What does the hill want with one old hound?', 'why', PIDGE_OPEN),
        ask('garnet.clause', '(Read the writ again. All of it. Including the back.)', 'clause', PIDGE_OPEN),
        { id: 'garnet.bill', text: `There's a matter of twenty-eight years' keep.`, if: ALL(PIDGE_OPEN, KN('sq_keep_clause'), KN('sq_keep_book')), next: 'bill' },
        { id: 'garnet.trial', text: `Whose is she? Ask her.`, if: ALL(PIDGE_OPEN, KN('sq_keep_radu')), next: 'trial' },
        { id: 'garnet.buy', text: `What would you sell her for?`, if: ALL(PIDGE_OPEN, KN('sq_garnet_why')), next: 'price' },
        { id: 'garnet.fight', text: `You're not going in there. (Draw.)`, if: PIDGE_OPEN, effects: FOUGHT, exit: true },
        bye,
      ],
    },
    who: {
      text: `"Ottoline Garnet. Assessor. Recovery of Property, Halcyon." She has a card. "I go and fetch things back. Mostly it's limbs. I did think that I'd have a change with this one, I'm fond of animals." She folds the greaseproof paper into four, and puts it in her pocket. "I'm fifty-six. I've two more to bring in, and then I'm clear on my paper, and there is a room, with a window. They showed me a photograph of the window." It is said without any self-pity at all, as one says that it looks like rain.`,
      again: `"They showed me a photograph of the window."`,
      effects: [{ learn: 'sq_garnet_room' }],
      interject: [
        { companion: KES, text: `"I know her," Kes mutters, and has turned up her collar. "Crusts. She came for Baek's old arm. She was lovely about it. She brought him a cushion."`, effects: [A(KES, 1)] },
        { companion: ODILE, text: `"One should always be frightened of the ones who bring a cloth," says Odile. She has bowed to the grey woman, very slightly, and the grey woman has bowed to her.`, effects: [A(ODILE, 1)] },
      ],
      options: [back()],
    },
    writ: {
      text: `She turns it to face you. RECOVERY OF PROPERTY. ONE BORDER UNIT, LIGHT PATTERN, No. 0417-L, STRAYED. IN THE UNLAWFUL KEEPING OF ILIE, R. "It only wants a signature to say that it's here, and that you've seen it, and that I asked nicely," says Assessor Garnet. "Mr Ilie won't come out to me. He's sitting in his yard with a shotgun over his knees. I do quite see it. But these two gentlemen are paid by the day, and they've been told that they can go in on Thursday whether he's sitting there or not." She puts twenty Tolls on the cloth, in two neat piles. "Perhaps you'd go and talk to him. You've a nice open face."`,
      again: `ONE BORDER UNIT, STRAYED.`,
      effects: [{ learn: 'sq_garnet_writ' }],
      options: [
        { id: 'garnet.take', text: `I'll go and talk to him.`, if: { quest: KEEP, status: 'none' }, effects: [{ quest: KEEP, start: true }], next: 'take' },
        back('again', '(Leave the money where it is.)'),
      ],
    },
    take: {
      text: `"Thank you. I won't have you sign until you've seen it; that would be improper." She gives you ten of the twenty, and puts the other ten under the stone. "Do tell him that they're not going to hurt it. They only want to have a look inside." One of the two men behind her glances at the other. "And don't be brave, will you?" says Ottoline Garnet. "There's no need. People are so often brave at me, and I've only come about a thing on a list."`,
      again: `"I've only come about a thing on a list."`,
      effects: [pay(10)],
      options: [{ text: '(Go in to the hound-keeper\'s yard.)', exit: true }],
    },
    why: {
      text: `"I did ask." She looks about, and lowers her voice, and you understand that she has nobody to talk to. "There are four thousand and eleven of them on the March. I've seen the sheet. And every one is still doing just what it was told to on the last day. You can't stop them, you can't turn them. They lie there with the war still in them. All but that one. That one had it burned out." She aligns the document with the edge of the cloth. "There's a floor on the hill where they'd like to know what it does instead. They would like to see what's in there, if it isn't us." She thinks. "It'd be in quite small pieces, I should imagine. I didn't put that in the letter."`,
      again: `"What it does instead."`,
      effects: [{ learn: 'sq_garnet_why' }],
      interject: [
        { companion: NINE, text: `"I should like to hear that again," says Nine. Assessor Garnet looks at it for the first time, and reads the municipal crest, and you see her begin to do a sum. "A machine which has ceased to be told what it is for," Nine says, "and which, on being left to itself, has gone home with somebody. And there is an office that proposes to open it to see where that is written." It stands quite still. "I am obliged to declare an interest."`, effects: [A(NINE, 6)] },
        { companion: WREN, text: `"Small pieces," says Wren. Her hand has gone to her own shoulder, to where the brand is. "To see what's in there if it isn't them."`, effects: [A(WREN, 3)] },
      ],
      options: [back()],
    },
    clause: {
      text: `It is four pages, and you are the first person who has ever read the fourth. It is mostly about rust. Then, in the smallest type of all, under STRAYS: '9(c). A finder who shall have maintained the unit is entitled to its reasonable keep, on production of an account, which shall be met in full before removal.' You read it twice. Assessor Garnet is watching a bird. "It's a perfectly ordinary clause," she remarks, not turning her head. "It's for people who find a pump and grease it. I always point it out, if I'm asked. Nobody asks." The bird flies off. "One would need an account, of course. In writing. Who on earth keeps accounts out here?"`,
      again: `9(c). Reasonable keep.`,
      effects: [{ learn: 'sq_keep_clause' }],
      interject: [
        { companion: ODILE, text: `Odile takes the page out of your hand to read it for herself, holding it to the light. "'Which shall be met in full'," she says, tasting it. "Not 'up to the value of'. Oh, my dear. Some poor clerk forgot to put in a ceiling. Somebody has left a door open in the side of the Concern, and it has been standing open for a hundred years."`, effects: [A(ODILE, 6)] },
        { companion: NINE, text: `"9(c) has no upper limit," says Nine. "I observed it in the first week of my appointment, and drew it to the attention of the drafting office. They said that it would never arise."`, effects: [A(NINE, 4)] },
      ],
      options: [back()],
    },
    price: {
      text: `"Sell?" She has a second look at you, over her glasses. "Well, now. There's a book value. It's nine hundred, less wear." She turns to the third page. "Less the lineage, which is most of what one's paying for, and that's gone. Less a tail." A pencil comes out. "I could write it off as sold for parts at four hundred, and be asked about it for a month. Then I'd have to find another two." She looks at the end of the pencil. "The room will still be there, I dare say. It's only a window."`,
      again: `"It's only a window."`,
      options: [
        { id: 'garnet.buy.do', text: `(Count out 400 Tolls.)`, if: has(400), effects: [cost(400), ...BOUGHT], next: 'bought' },
        back('again', 'I\'ll think about it.'),
      ],
    },
    bought: {
      text: `She writes out the receipt in full. 'One hound, sold as seen.' You take it in to the yard yourself, and Radu Ilie reads it, and it takes him a long time, because his eyes are not what they were and he goes back to the beginning. "It says that she's mine," he says. You say that it says she is yours, that is your name at the top, but you'll put his. He looks down at the hound. "She'll be no different to live with, then," says Radu. He has to go into the tent for a while. When he comes back out he has got an implant cell in his hand, still in its oilcloth, that must have been the best thing that he owned.`,
      again: `One hound, sold as seen.`,
      effects: [{ give: 'u_powercell' }],
      interject: [
        { companion: WREN, text: `"You bought one," says Wren, "so as not to have one." She walks along beside you with her thumbs in her straps. "I knew a woman who did that at the block, once. We thought she was touched." It is about the warmest thing she has ever said.`, effects: [A(WREN, 7)] },
        { companion: ODILE, text: `"Four hundred," says Odile, "for something that he already had. It is called a quitclaim, my dear, and it's the only honest instrument I know. One pays to have a lie stop."`, effects: [A(ODILE, 4)] },
      ],
      options: [{ text: '(Leave them in the yard.)', exit: true }],
    },
    bill: {
      text: `You lay it on the cloth, in Hester's square hand: twenty-eight years of it, out of the weigh-book, every cell that Radu Ilie bought and never once said what it was for. One cell a week, at four Tolls. Grease. A lens cloth. 'Blanket (for hound).' Loss of trade, he having to be home by dark. Assessor Garnet puts on her other glasses. She reads all of it, right down to the total, and then she takes them off again, and cleans them. "Six thousand, three hundred and eleven Tolls," she says. "And eight."`,
      again: `"And eight."`,
      options: [go('bill2', '"In full," it says. "Before removal."')],
    },
    bill2: {
      text: `"It does say that." She looks up the road, toward the hill, as if to see how far off it was. "The unit's worth nine hundred. If I bring it in, I must first pay Mr Ilie six thousand three hundred and eleven, out of a petty cash box with thirty-five in it. Whereas if I were to abandon it to the keeper in settlement of his lien —" Something is happening to her face. It has started at one corner. "Do you know, I've been in Recovery for sixteen years," says Ottoline Garnet, "and I don't believe that I've ever before recovered anything for somebody." She signs. She has very small, clear writing. Then she stops with her pen in the air. "Might I see it? Him. Her. I needn't touch."`,
      again: `"I needn't touch."`,
      effects: BILL,
      interject: [
        { companion: NINE, text: `"Case the last," says Nine, "in the matter of Ilie, and of 0417-L. Judgment for the hound." It has bent down so as to look the other machine in the lens. "I should like to know what it does instead. I should like to know that very much. I do not propose to open it."`, effects: [A(NINE, 10)] },
        { companion: ODILE, text: `"I have ruined four hundred families with clauses like that," Odile says, walking back through the gate beside you. Her eyes are extremely bright. "They work the other way as well! Nobody ever told me! They work in both directions!"`, effects: [A(ODILE, 10)] },
      ],
      options: [go('bill_after', '(Take her in to the yard.)')],
    },
    bill_after: {
      text: `Radu Ilie will not put down the shotgun, but he lets it point at the ground. The assessor stands inside the gate with her hands folded. The hound turns its one lens on her shoes. They are good shoes, and she stands in them very still; and Pidge gets up, all four legs, with a noise like a gate, and comes over, and lies down again on the toes of them. Nobody says anything for a good long time. "She's heavy," says Ottoline Garnet faintly. "She does that," says Radu. In the end it is he who offers the sandwich, one of her own; and later, after they have gone, he puts a hundred and twenty Tolls into your hand. "I'd saved that," he says, "for a grave for the two of us. We'll be a while yet."`,
      again: `Pidge, lying on somebody's shoes.`,
      effects: [pay(120)],
      options: [{ text: '(Leave them to it.)', exit: true }],
    },
    trial: {
      text: `"Ask it?" says Assessor Garnet. She does not laugh. She thinks about it, tapping the pencil on her teeth. "There is a test. It's on page two. I have a whistle, here, with the recall on it. If a unit comes to the recall, then it's ours, whatever anybody has been calling it. If it goes to him, I suppose that it's his. And if it doesn't do either, it's scrap; and I'm entitled to scrap." She looks at you quite kindly. "I ought to say that they've always come. I have never blown it and had one not come."`,
      again: `"I've never had one not come."`,
      passives: [{ if: KN('an_pidge_deaf'), label: 'the collar', text: `Under that collar where the receiver should be there is nothing but a lump of fused slag. She can blow it until she faints. It is the other half of the test that you want to think about: Pidge cannot hear Radu, either.` }],
      options: [
        { id: 'garnet.trial.do', text: `Blow it, then. In the yard. In front of everyone.`, next: 'yard' },
        back('again', '(Not yet.)'),
      ],
    },
    yard: {
      speaker: 'narrator',
      text: `All of Spindle comes. They stand along the fence and on the wrecks, and nobody talks. The hound is lying in the middle of the yard with its lens down. Radu stands on one side of it, grey as the ground; Assessor Garnet stands on the other, and wipes the whistle on her handkerchief, and blows. You cannot hear anything. But far out on the glass, all along the edge of the world, there is a sort of flicker, as if a great many things had lifted their heads. Pidge does not move. The assessor blows again. "Well," she says. She has gone a little pink. "Well, I am surprised. Mr Ilie? It's your turn, I think." Radu opens his mouth. His eyes come round to you. He has never in his life called her. He doesn't know what one says.`,
      again: `He doesn't know what one says.`,
      options: [
        { id: 'garnet.trial.walk', text: `Don't call her, Radu. Turn your back. Go home.`, if: KN('sq_pidge_feet'), effects: WALK, next: 'walked' },
        { id: 'garnet.trial.call', text: `Call her, Radu! Go on!`, next: 'called' },
        { id: 'garnet.trial.hand', text: `Hold your hand out to her.`, next: 'called' },
      ],
    },
    called: {
      speaker: 'narrator',
      text: `He tries. He says her name, and it cracks in the middle. He holds his hand out, with the burned shiny fingers spread. The hound's lens goes to the hand and stays there. It does not know hands. It does not hear names. It lies in the dust, and looks from one to the other of these people making shapes at it, and something in its housing whines, very high, on and on. "Neither," says Assessor Garnet, after a decent time. She sounds sorry. The two men have started to unfold a sling. You have perhaps as long as that takes.`,
      again: `The two men, unfolding a sling.`,
      options: [
        { id: 'garnet.trial.walk2', text: `She knows feet. Radu. She knows feet. Walk home.`, effects: WALK, next: 'walked' },
        { id: 'garnet.trial.bill', text: `Wait. Page four. 9(c).`, if: ALL(KN('sq_keep_clause'), KN('sq_keep_book')), next: 'bill' },
        { id: 'garnet.trial.fight', text: `(Stand in front of the hound, and draw.)`, effects: FOUGHT, exit: true },
      ],
    },
    walked: {
      speaker: 'narrator',
      text: `It is the hardest thing you could have asked him. He looks at her; and he turns round, and puts his back to her, and walks to his tent. He has a bad hip. It goes step, drag, step, drag, across thirty feet of dust, and nobody breathes. And behind him, one after another, four legs unfold. She does not run. She comes up on his left, with her head at the height of his knee, where there is a place on his trouser leg worn through to the lining by twenty-eight years of it; and he puts his hand down without looking, and there she is. Somebody on the wrecks has begun to clap, and somebody else is telling them to hush. Ottoline Garnet is writing on her document. She has had to stop to find her handkerchief again.`,
      again: `Step, drag. Step, drag.`,
      interject: [
        { companion: NINE, text: `"I had wondered how one would know," says Nine. It has not moved. "If one had ceased to be told. I supposed that there would be some notification." It watches the tent flap fall to. "It appears that one simply finds that one has got up."`, effects: [A(NINE, 12), { learn: 'sq_nine_got_up' }] },
        { companion: WREN, text: `"Two riders, no dust," says Wren, under her breath. Then she tells you, not looking at you, "It's a thing we said. It means you know who it is by how they come." She clears her throat. "Fair," says Wren. "That was fair."`, effects: [A(WREN, 8)] },
        { companion: ILYA, text: `Ilya is standing with his face to the tower. "Dust," he says. He has never once needed to explain anything to you before. "In my eye."`, effects: [A(ILYA, 6)] },
      ],
      options: [go('walk_after', '(See what the assessor is writing.)')],
    },
    walk_after: {
      text: `'0417-L. Tested, two witnesses and a crowd. Not ours.' She blots it. "I shall be asked what I mean by that," says Assessor Garnet. "I shall say that it's the technical term." The two men are folding up the cloth; one of them has gone back, and is scratching the hound in the place behind its lens, when he thinks that nobody can see him. She gives you your other ten, for the witnessing. And when they are a good way up the road, Radu Ilie comes to the gate with a hundred and ten more in his hat. "I never knew that she'd follow me," he says. "I thought it was that I fed her."`,
      again: `"Not ours."`,
      effects: [pay(120)],
      options: [{ text: '(Go on in to the fire.)', exit: true }],
    },
  },
};

const d_sq_hands: DialogueDef = {
  id: 'd_sq_hands', owner: 'narrator', start: [{ if: yielded(F('an_keep_fight'), 'npc_sq_11', 'npc_sq_12'), node: 'yielded' }, { node: 'look' }],
  nodes: {
    yielded: { text: `"I told her that he let it lie on his feet," says the man. "I told her on the first day. I said, 'That's not a stray.'" He shakes his head. "I had a dog like that."`, again: `"That's not a stray," says the man. "I *said*."`, options: [leave] },
    look: {
      text: `One of the two men behind the assessor. He has his thumbs in his belt, and has plainly been told not to talk. "Is it right that he lets it lie on his feet?" he says, out of the side of his mouth. "I had a dog like that."`,
      again: `"I had a dog like that."`,
      options: [leave],
    },
  },
};

export const GLASS_SIDE_DIALOGUES: DialogueDef[] = [d_sq_sabela, d_sq_tolly, d_sq_office, d_sq_garnet, d_sq_garnet_counter, d_sq_hands];

export const GLASS_LAYS: Lay[] = [
  // ---- Present
  {
    tree: 'd_an_parveen', at: ['after', 'again', 'intro'],
    options: [ask('sq.parveen', 'The school wants a teacher.', 'sq_teach', Q(REG, 'head'))],
    nodes: {
      sq_teach: {
        text: `"No." It is out before you have finished. She has turned her shoulder to you and to the building behind you. "Who told you? I had two winters of it at Low Landing. I had fourteen of them in a net loft, with one book. I was good." She looks at the fire. "I taught Matei his letters up here. So that he could read the board. So that he could read what it said on that card." The hands hang in front of her like a pair of gloves that belong to someone else. "Ask me what I'd teach them now. Ask me what I've got to hold the chalk with."`,
        again: `"Ask me what I'd teach them now."`,
        options: [
          {
            id: 'sq.parveen.ask', text: `Matei's two are on that line. They can't read the board either.`, if: NOT(KN('sq_parveen_yes')),
            check: { skill: 'speech', dc: 55, mods: [{ if: { seen: 'parveen.dress' }, dc: -20, why: 'you dressed her hands and did not talk while you did it' }, { if: { seen: 'parveen.dress2' }, dc: -20, why: 'you dressed her hands and did not talk while you did it' }, { if: KN('an_parveen_told'), dc: -15, why: 'she has told you about the door' }, { if: KN('sq_office_letters'), dc: -10, why: 'you can tell her what the office wrote' }] },
            effects: [{ learn: 'sq_parveen_yes' }, { xp: 60 }], next: 'sq_teach_yes', fail: 'sq_teach_no',
          },
          back('again', '(Leave her by the fire.)'),
        ],
      },
      sq_teach_yes: {
        text: `She does not move for so long that you think she has not heard. "The big one's Ion," says Parveen. "He holds a pencil like a knife. I was going to do something about that." The fire settles. She gets her coat on, in two stages, with her elbows, because she cannot use her hands, and you know better than to help. "Is it true that it rang for them? That was that, this morning?" You say that it was. "I'd sooner go in there than sit here and hear it a second time," says Parveen Rao. "Tell it I'm coming. Tell it I've a temper."`,
        again: `"Tell it I've a temper."`,
        interject: [{ companion: ASH, text: `Ash has said nothing at all; but he has walked round to the side where the wind is, and he stays there, all the way across the yard to the school door, so that it does not blow on her hands.`, effects: [A(ASH, 4)] }],
        options: [{ text: '(Go in ahead of her.)', exit: true }],
      },
      sq_teach_no: {
        text: `"Don't use him," Parveen says very quietly. "Don't you ever use him on me." She does not say another word. As you get up you see that there is a small boy standing on the far side of the fire in a colander, who has been there for you do not know how long. He has a card in his hand with an apple on it. "Miss," he says to her. "The wall gave me this. It says to give it to somebody. What is it?" The fire cracks. "It's an apple," says Parveen, at last, as if it hurt her. "It's A." And then, "Stand up straight. Take that thing off your head. Come round here where I can see you."`,
        again: `"It's an apple," says Parveen.`,
        effects: [{ learn: 'sq_parveen_yes' }],
        options: [{ text: '(Go away, very quietly.)', exit: true }],
      },
    },
    says: [
      { at: 'after', if: ALL(R('school'), KN('sq_parveen_yes')), text: `Parveen Rao by the fire, with a long stick strapped to her forearm, and nine children gabbling in the hall behind her. "What does it say, Ion?" she calls over her shoulder, with no patience at all. "Not what you think it says. What does it say?"` },
      { at: 'again', if: ALL(R('school'), KN('sq_parveen_yes')), text: `Parveen Rao by the fire, with a long stick strapped to her forearm. "Late," she says to you, without turning round.` },
    ],
  },
  {
    tree: 'd_dw_wick', says: [
      { at: 'intro', if: R('school'), text: `Wick has a clean collar on, and a bag. "I'm going to school," he tells you. "At Spindle. There's a wall that gives you pie. I'll have to sit with the little ones. Grandmother says that I'm to go when it's warm, and learn it for all of us." He opens the bag to show you. There is a pencil in it.` },
    ],
  },
  // ---- Twenty-Eight Years' Keep
  {
    tree: 'd_an_radu', at: ['hub', 'intro'],
    options: [
      ask('sq.radu', 'There\'s a woman on the road with a writ for Pidge.', 'sq_yard', PIDGE_OPEN),
      ask('sq.radu.feet', 'She knows feet. What does that mean?', 'sq_feet', ALL(PIDGE_OPEN, KN('sq_keep_radu'))),
      ask('sq.radu.cost', 'What has she cost you, over the years?', 'sq_cost', ALL(PIDGE_OPEN, KN('sq_keep_clause'))),
    ],
    nodes: {
      sq_yard: {
        text: `"I know what she's got." He is by the bucket with the shotgun on his shoulder, and has been there all night, by the look of the frost on it. The hound lies on his feet. "Two of them with carbines. I've six shells and I'm fifty-two." He says it like a man reading out a recipe. "I'm not a fool. I know what she is. She killed people, I should think, when she was new. She doesn't know it and I don't bring it up." His hand is behind the lens, in the worn place. "There was a year when I didn't say one word to anybody but her. I'm not telling you that so you'll be sorry. I'm telling you that so you'll know what the six shells are for."`,
        again: `"I've six shells, and I'm fifty-two."`,
        effects: [{ learn: 'sq_keep_radu' }],
        interject: [
          { companion: ASH, text: `"What would she do," Ash asks him, "with you lying there?" Radu looks at him, and then at the hound. It is plain that he has not got that far. "She'd stop by me," he says slowly. "She'd not know to do anything else." "Aye," says Ash. "For how long, would you say?"`, effects: [A(ASH, 4)] },
          { companion: ILYA, text: `Ilya looks at the gate, the wrecks, the road, and the two men on it. "I could do that from the tower," he offers. "Both. Before they had them off their backs." It is a kindness, and Radu nods, to show that he has taken it as one.`, effects: [A(ILYA, 2)] },
        ],
        options: [back('hub', 'Give me till tomorrow.')],
      },
      sq_feet: {
        text: `"She's no ears. They went, with the rest." He shows you. He walks from the bucket to the crate, and it goes step, drag, on his bad hip; and the hound's lens follows his boots, and before he has got there she is up and beside him. He walks back. "It comes up through the ground. She had me by heart inside a week. I can shout till I'm blue, and she'll look at me like a cow at a gate. But I can't get up in the night for a —" He goes a bit red. "She comes along. That's all. Wherever it is. She's just there."`,
        again: `"She's just there."`,
        effects: [{ learn: 'sq_pidge_feet' }],
        options: [back('hub', '(Watch her settle.)')],
      },
      sq_cost: {
        text: `"Cost?" He has to think what you mean. "She drinks sun, but it's thin here in the winter. She wants a cell a week. That's — I never added it up. I didn't like to." He looks rather ashamed. "I get them off Hester. I never say what for. She writes it down; she writes down everything, she's got every scrap of glass that ever crossed that table since she was thirty." He scratches his burned cheek. "There was a blanket, once. I know that a hound doesn't want a blanket. It was a cold year."`,
        again: `"It was a cold year."`,
        effects: [{ learn: 'sq_keep_cost' }],
        options: [back('hub', 'Hester writes it down?')],
      },
    },
    says: [
      { at: 'hub', if: K('bill'), text: `Radu has a paper nailed up on the crate where he can see it from the bucket, with a very small, clear signature. ABANDONED TO THE KEEPER. "She came back, that woman," he says. "Last week. On her own. She brought it a ball." He shakes his head. "Pidge doesn't know balls. She had it under her chin all night."` },
      { at: 'hub', if: K('walk'), text: `Radu walks to the fence and back when he sees you, on purpose: step, drag; and Pidge gets up, and goes with him to the fence, and back. "I just like to do it now," he says.` },
      { at: 'hub', if: K('bought'), text: `The receipt is in a jar, with the lid soldered on. "I've read it to her," says Radu. "She wasn't very interested."` },
      { at: 'hub', if: K('fight'), text: `Radu has moved the bucket, so that it faces the road. The shotgun is leaning on it. "They'll send more," he says. "You know that? They'll send it down as a loss and then they'll send more." Pidge has her lens on your boots. "Thank you," says Radu. "I didn't want you to. Thank you."` },
    ],
  },
  {
    tree: 'd_an_hester', at: ['hub'],
    options: [
      ask('sq.hester.book', 'Would you copy out everything Radu Ilie ever bought from you?', 'sq_book', ALL(PIDGE_OPEN, KN('sq_keep_cost'))),
      ask('sq.hester.wall', 'You know what\'s behind that shutter?', 'sq_wall', ALL(Q(REG), KN('sq_office_dinners'))),
    ],
    nodes: {
      sq_book: {
        text: `"Why?" says Hester Kwarteng. You tell her why. She does not smile, but she turns round, and unlocks the cupboard behind the scale, and starts taking out books. There are nineteen. She licks her thumb. "'Cell, one. Cell, one. Cell, one, and grease.' He's told me for twenty years that they were for a radio. I've never seen a radio." She has pulled the lamp over, and is ruling a column. "I'll put in the winter he sold his boots," says Hester. "He thinks I didn't know what that was for. Sit down. It'll take me most of the night. I'm going to do it properly."`,
        again: `"I'm going to do it properly."`,
        effects: [{ learn: 'sq_keep_book' }, { xp: 40 }],
        options: [back('hub', '(Rule the columns for her.)')],
      },
      sq_wall: {
        text: `She reaches back, until her hand touches it. "I've sat against that for nineteen years because it's warm." You tell her what is in there. You watch her do the weighing. "Forty people," she says. "Two thin winters. I buried three in the last, that a bowl of something would have kept." She looks across at a boy in a colander. "I'm not going to tell you that I wouldn't. If somebody put a bar in my hand I'd likely do it, and I'd sleep." Her fingers have gone to the board, to the four names, and she takes them off it. "But that's one good year, for forty. And it'd be a dozen years, for nine of them. You've got the open face. You decide."`,
        again: `"One good year, for forty."`,
        effects: [{ learn: 'sq_hester_weighs' }],
        options: [back('hub', '(Leave her at the scale.)')],
      },
    },
  },
  {
    tree: 'd_an_ingmar', at: ['hub'],
    options: [ask('sq.ingmar', 'What do you make of Radu\'s hound?', 'sq_hound', PIDGE_OPEN)],
    nodes: {
      sq_hound: {
        text: `"I don't look at her, much. She makes me miss things." He does, though, now. "I'll tell you what I saw. Last summer a kite came in under the sun, and I was late with the flag. Olu's little girl was out by the wrecks. It had its wings back. And that hound got up off his feet, and she went over there, not fast, and stood over the child. She just stood there, with her legs all round her, like a table." He wipes the eyepiece. "It knew her for one of its own. It went round, and round, and went off. Now, nobody had told her to do that. There's nobody can. I've thought about that up here a good deal."`,
        again: `"Like a table," says Ingmar.`,
        effects: [{ learn: 'sq_hound_stood' }],
        options: [back('hub')],
      },
    },
  },
  {
    tree: 'd_hs_mercy', says: [
      { at: 'again', if: ANY(K('bill'), K('walk')), text: `There are two of them behind Provision's counter now: Mercy Adjei, and a neat grey woman with her sleeves pinned up, cutting the crusts off something. "They put two years on my paper," says Ottoline Garnet cheerfully. "For irregular terminology. It's quite all right. It wasn't much of a window." She slides a sandwich across to you, under the board, where the lens cannot see it.` },
      { at: 'again', if: K('fight'), text: `"Provision," says Mercy. There is a new notice behind her, edged in black, with a photograph of a neat grey woman. ASSESSOR O. GARNET. IN THE COURSE OF HER DUTIES. THE BALANCE OF HER PAPER TRANSFERS. "To her sister," Mercy says, not turning round to look at it. "She's seventy."` },
    ],
  },
];
