import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { A3_OPEN } from '../world/a3_conds';
import { A, ASH, bye, ILYA, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ask, back, F, go, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';

/**
 * Two side quests of the Sallow, once the road has turned home (Act 3): Nine Weeks (Tollhouse 9 has not been paid, and is
 * guarding a box with four thousand Tolls in it) and Four Days (the Wheel has been camped for nine).
 */

const PAY = 'q_a3_pay', DAYS = 'q_a3_days';
const P = (v: string) => F('a3_pay', v);
const D = (v: string) => F('a3_days', v);

// ---------------------------------------------------------------- Nine Weeks

const payEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'a3_pay', value: v }, TEL('a3_pay', text), ...more];
const ORDER = payEnd('order', 'You wrote the guild a letter ordering it to pay its own people, and Tollhouse 9 obeyed it.',
  { news: { tag: 'a3_pay', text: 'Tollhouse 9\'s been paid, every week of it, and there\'s an order for it with a seal on', valence: 10, size: 2, at: 'tollhouse' } }, { memory: { npc: 'npc_th_02', tag: 'wrote_the_order', valence: 25, strength: 85 } });
const THEIRS = payEnd('theirs', 'You read Tollhouse 9 the letter that closed it six weeks ago, and they kept the gate.',
  { news: { tag: 'a3_pay', text: 'the guild shut Tollhouse 9 six weeks back and forgot to say, and now it belongs to the eleven people standing at it', valence: 16, size: 3, at: 'tollhouse' } }, { memory: { npc: 'npc_th_01', tag: 'read_them_the_letter', valence: 40, strength: 95 } }, { rep: { faction: 'tollmen', respect: -4 } });
const BURNT = payEnd('burnt', 'You burned the letter that closed Tollhouse 9, and left eleven people guarding a gate for nobody.',
  { news: { tag: 'a3_pay', text: 'they\'re taking the toll in bread at Tollhouse 9, and they\'ve stopped asking when the money\'s coming', valence: -8, size: 2, at: 'tollhouse' } }, { memory: { npc: 'npc_th_02', tag: 'burned_it_with_me', valence: 10, strength: 85 } });
const FOUGHT = payEnd('fight', 'You stood at the door of the booth at Tollhouse 9 when three of its own came for the box.',
  { news: { tag: 'a3_pay', text: 'there was shooting inside Tollhouse 9, guard against guard, over nine weeks\' wages', valence: -14, size: 3, at: 'tollhouse' } }, { set: 'a3_pay_fight' }, A(ILYA, 1), A(ASH, -4), A(TAMSIN, -4), { memory: { npc: 'npc_th_01', tag: 'shot_her_corporal', valence: -10, strength: 90 } }, { event: 'combat' });

const d_sq_iskra: DialogueDef = {
  id: 'd_sq_iskra', owner: 'npc_sq_15',
  start: [{ if: F('a3_pay'), node: 'after' }, { if: F('sq_iskra_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `The bar is down at Tollhouse 9, and a corporal is leaning on it with a basket on her arm. "Toll's a loaf," she says. "Or two eggs. Or anything hot." She is perfectly serious. Behind her on the wall there are three guards in the guild's red scarf sharing one cigarette, and one of them is asleep on his feet. She looks you up and down for eggs. "It used to be Tolls," the corporal says. "You can't eat a Toll. We've gone into it."`,
      again: `"Toll's a loaf. Or two eggs."`,
      effects: [{ set: 'sq_iskra_met' }],
      options: [offer('iskra.why', 'What\'s happened to the money?', 'weeks', PAY), back('again', '(Look for something hot.)')],
    },
    again: {
      text: [
        { if: ALL(Q(PAY), KN('sq_letter_read')), text: `Corporal Dane, at the bar, with an empty basket. "You've gone a funny colour," she says. "What did he say?"` },
        { if: Q(PAY), text: `"Well?" says Corporal Dane. "Has he got a reason? I'd love a reason. I could boil it."` },
        { text: `Corporal Dane leans on the bar. "Eggs?" she says.` },
      ],
      options: [
        offer('iskra.why2', 'What\'s happened to the money?', 'weeks', PAY),
        ask('iskra.boy', 'You could go home.', 'boy', Q(PAY)),
        ask('iskra.guild', 'What do you think\'s happened to the guild?', 'guild', Q(PAY)),
        { id: 'iskra.night', text: `What happens if there isn't a reason?`, if: Q(PAY), next: 'night' },
        bye,
      ],
    },
    weeks: {
      text: `"Nine weeks," she says. "The pay wagon comes the first of the month, and it hasn't. And it hasn't. Iskra Dane, corporal of the gate; I'm owed sixty-three Tolls, I've got it written on the wall by my cot." She jerks her chin at the booth. "Now I'll tell you the good bit. In there, under the clerk, there's a box. That's the takings. That's everything that's come through this gate since the autumn, and it's four thousand Tolls. It's got to go to Ninebridge, on the wagon. The one that doesn't come." She lets you have a moment to enjoy it. "So I stand here," says Corporal Dane, "with a rifle, all night long, keeping it safe from anybody who's hungry."`,
      again: `"Safe from anybody who's hungry."`,
      interject: [
        { companion: ODILE, text: `"Oh, that is very fine," says Odile softly. "One would not dare to put it in a play. They are starving to death on top of their own wages, out of 'respect for the filing'." She has taken her glasses off, to see it better.`, effects: [A(ODILE, 3)] },
        { companion: WREN, text: `Wren has not come under the wall. She is out in the road, where she can see all three of the ones on top. "They used to shoot at the girl from up there," she says. "They were fatter."`, effects: [A(WREN, 1)] },
      ],
      options: [
        { id: 'iskra.take', text: `I'll ask the clerk why he won't open it.`, if: { quest: PAY, status: 'none' }, effects: [{ quest: PAY, start: true }], next: 'take' },
        back('again', 'That\'s a bad joke.'),
      ],
    },
    take: {
      text: `"I've asked him," Corporal Dane says. "The sergeant's asked him. He says that it isn't his to open. Him! I've seen that man take ten Tolls to stamp a pass that had been drawn in crayon." She lifts the bar for you with one hand. It is a big bar, and she has to do it in two goes. "Ask him nicely. There's some of us who've stopped wanting to."`,
      again: `"There's some of us who've stopped wanting to."`,
      options: [{ text: '(Go in to the booth.)', exit: true }],
    },
    boy: {
      text: `"I could." She looks along the highway, east. "I've a boy at Four Ways. He's six. He's with a landlady. She's very decent; she's put it on the slate, and she says that when it gets to seventy she's going to have to have a think." She shifts the basket up her arm. "If I walk off now, that's breach, I don't get the nine weeks. If I stop here one more, it's ten. It's always one more. You'd have to be stupid to walk away from ten weeks' money." She has said this to herself before, you can tell; it has gone quite smooth. "I sent him an egg," says Iskra Dane.`,
      again: `"It's always one more."`,
      effects: [{ learn: 'sq_iskra_boy' }],
      interject: [{ companion: ILYA, text: `"How far," says Ilya. "Four Ways." "Two days," she says. He nods, and he goes on nodding. "I was a day and a half," Ilya says. "Once. I thought, one more." He walks off to look at the wall.`, effects: [A(ILYA, 6)] }],
      options: [back()],
    },
    guild: {
      text: `"Dead, or busy." She has plainly had this argument with everyone on the wall. "The outriders say there was a night at Openfield, and after it nobody's paying anybody till they've worked out who won. Bettany says that she was in Ninebridge at the new moon and they were burning paper in the yard, in the daytime, with all the shutters closed. The sergeant says it's snow." She looks up, politely, at a sky with nothing in it from one end to the other. "Where?" says Corporal Dane.`,
      again: `"The sergeant says it's snow."`,
      options: [back()],
    },
    night: {
      text: `She puts down the basket. "Then there's three of us who are going to go in there at two o'clock in the morning, on a night when it's the sergeant's turn to sleep," says Iskra Dane, no louder than before, "and get what we're owed out of it. Only that. Sixty-three, and seventy, and he's owed eighty-one. And if you've been sat with Sayle all day, making friends, then I'd be somewhere else at two o'clock, if I was you." Her eyes are very tired. "He's not to be hurt. I've told them. Only you know what it's like, once you've got the rifles out, and it's dark. Somebody always says something."`,
      again: `"Somebody always says something."`,
      effects: [{ learn: 'sq_iskra_night' }],
      options: [
        { id: 'iskra.fight', text: `Then you'll find me in the doorway at two o'clock.`, effects: [{ until: 2 }], next: 'door' },
        back('again', 'Give me a day.'),
      ],
    },
    door: {
      speaker: 'narrator',
      text: `Two o'clock. There is one lamp in the booth, and Emmett Sayle under the desk with his arms round the box. They come across the yard in their socks, with their boots round their necks, so as not to wake the sergeant; you would not have thought there was anything in the world that could have made it worse. The corporal stops, ten feet away. "I said to be somewhere else," says Iskra Dane. Behind her someone's teeth are chattering. Somebody's thumb goes over a safety catch: tick. "It's only what we're owed," says a voice, high up, a boy's voice. "Just get out of the door."`,
      again: `"Just get out of the door."`,
      options: [
        {
          id: 'iskra.door.talk', text: `Sixty-three. Seventy. Eighty-one. He'll count it out. Put those down and stand in a line like it's pay day.`,
          check: { skill: 'speech', dc: 70, mods: [{ if: KN('sq_iskra_boy'), dc: -20, why: 'you know who the sixty-three is for' }, { if: KN('sq_letter_read'), dc: -20, why: 'you can tell them what the letter says' }, { if: { attr: 'presence', gte: 7 }, dc: -10, why: 'you take up the whole doorway' }] },
          next: 'door_talk', fail: 'door_no',
        },
        { id: 'iskra.door.fight', text: `(Don't move out of the door.)`, effects: FOUGHT, exit: true },
        { id: 'iskra.door.aside', text: `(Get out of the door.)`, next: 'aside' },
      ],
    },
    door_no: {
      text: `"It's not 'pay day'," says the boy's voice, and cracks. The corporal says his name, sharply. It is all going to happen in the next second or two. It has got that look.`,
      again: `It has got that look.`,
      options: [
        { id: 'iskra.no.fight', text: `(Don't move out of the door.)`, effects: FOUGHT, exit: true },
        { id: 'iskra.no.aside', text: `(Get out of the door.)`, next: 'aside' },
      ],
    },
    door_talk: {
      text: `Nobody breathes. Then from under the desk there comes a small, dry, furious voice. "In 'alphabetical order'," it says. And there he is, Emmett Sayle, in his nightshirt, with a pen; and he has put the box on the counter, and he is ruling a line. "Achterman. Dane. Then Ferreira. And I'll want a signature." It takes them a moment. They do, in the end, get into a line. They put their boots on first. It is so quiet in there that you can hear the nib. Outside, in the yard, Sergeant Brecht has been standing in her stockinged feet, with a shotgun, for some considerable time. "Is there room on the end of that?" she says.`,
      again: `"I'll want a signature."`,
      effects: [{ learn: 'sq_box_open' }, { xp: 80 }],
      interject: [
        { companion: TAMSIN, text: `Tamsin has been standing next to you in the door with a spanner. She has bitten right through her lip. "I didn't think that was going to work," she says. "I thought that somebody was going to be dead."`, effects: [A(TAMSIN, 5)] },
      ],
      options: [{ text: '(Let him count.)', next: 'line' }],
    },
    aside: {
      speaker: 'narrator',
      text: `You stand aside. They go in past you, one, two, three, with their eyes down. You hear the lid; and you hear Sayle say, in a voice like a sheet of paper tearing, "You'll sign for it." There is a silence. And then, unbelievably, there is the scratch of a pen, and another; and when you look round the door, there they are, in a row, three armed robbers in their socks, waiting for each other to finish with the ink. Outside, in the yard, Sergeant Brecht has been standing in the dark for some time with a shotgun over her arm. "Is there room on the end of that?" she says.`,
      again: `"You'll sign for it."`,
      effects: [{ learn: 'sq_box_open' }],
      options: [{ text: '(Let him count.)', next: 'line' }],
    },
    line: {
      speaker: 'narrator',
      text: `By four o'clock everybody at Tollhouse 9 has been paid, by lamplight, in alphabetical order, to the last cent, and there are still nearly three thousand in the box. No one goes to bed. They stand about in the yard and look at the gate. "He'll have to put something in the book," says Corporal Dane, finally. "What's he going to put? 'Robbed, by the garrison?'" They all look at the clerk; and the clerk, with a face like a wet Sunday, looks at you, and takes an envelope out of the front of his nightshirt.`,
      again: `They stand about in the yard and look at the gate.`,
      effects: [{ learn: 'sq_letter_seen' }],
      options: [{ id: 'iskra.line.read', text: `(Take the envelope.)`, effects: [{ learn: 'sq_letter_read' }, { event: 'dialogue', data: { tree: 'd_sq_muster', name: 'The yard' } }], exit: true }],
    },
    after: {
      text: [
        { if: P('theirs'), text: `The basket has gone. Corporal Dane has a small boy on the bar beside her, swinging his legs. "Toll's a Toll a head," she says. "It's posted. It's eleven ways, at the end of the week, and it comes out of there in front of everybody." She nods at the clerk's window. "Kids are free. That was his idea," and she jogs the boy with her elbow. "He's on the committee."` },
        { if: P('order'), text: `"Sixty-three," says Corporal Dane, "and he'd put another seven on it, for the tenth week, and I hadn't even asked." She has a new pair of boots. "An order's an order. I'll tell you what, though. I read it. I've been reading guild orders for nine years." She scratches her nose. "It's the first one I ever saw that said sorry."` },
        { if: P('burnt'), text: `"Two eggs," she says. She is thinner. "Or a loaf. Eleven weeks, this Friday." She shifts the basket up her arm, and looks down the highway to the east. "It'd be stupid to walk off now," says Iskra Dane.` },
        { text: `There is nobody at the bar.` },
      ],
      again: `The bar at Tollhouse 9.`,
      options: [bye],
    },
  },
};

const d_sq_muster: DialogueDef = {
  id: 'd_sq_muster', owner: 'narrator',
  start: [{ if: F('a3_pay'), node: 'done' }, { node: 'letter' }],
  nodes: {
    done: { text: `The yard at Tollhouse 9.`, again: `The yard at Tollhouse 9.`, options: [leave] },
    letter: {
      text: `It is on the guild's good paper. POST 9, SALLOW ROAD. 'In view of present circumstances the post is discontinued. Personnel are released with immediate effect. Regrettably no provision can be made for arrears. Takings to be held against collection.' It is dated six weeks ago last Tuesday. All of Tollhouse 9 is out in the yard, waiting to be told: the sergeant, the quartermaster with her arms folded, the corporal, the ones off the wall, a man who only does the horses. They have not been guards for a month and a half. They have been eleven people standing in the road.`,
      again: `Released with immediate effect.`,
      passives: [{ attr: 'wits', dc: 6, text: `If the post is closed, nobody here was ever going to be paid. And if the post is closed, then for six weeks nobody has had the right to take so much as an egg at that gate, or to stop anyone from walking through it.` }],
      options: [
        { id: 'muster.read', text: `(Read it out to them. All of it.)`, next: 'read' },
        { id: 'muster.burn', text: `(Look at the brazier.)`, if: NOT(KN('sq_box_open')), next: 'burn' },
        { text: '(Put it back in the envelope for now.)', exit: true },
      ],
    },
    read: {
      text: `You read it out. When you get to regrettably, someone laughs. At the end no one does anything at all, and then Corporal Dane walks over to the bar, and puts both of her hands under it, and heaves it up as far as it will go; and she lets go, and it stays there. "Six weeks," she says. "I had an old man turn his pockets out for me on Sunday. I took his onion." Sergeant Brecht has not moved. She has a grey look round the mouth. "Nineteen years," says Freya Brecht. "I kept the gate, and I kept the people who kept the gate." She turns round to Emmett Sayle. "You knew."`,
      again: `"I took his onion."`,
      options: [go('sayle', '(Look at the clerk.)')],
    },
    sayle: {
      speaker: 'npc_th_02',
      text: `"I was at Post 6," says Sayle. He is holding on to his pen. "They got a letter. The clerk read it out, in the yard, just like that, on a Friday; and it was fourteen people with rifles and nobody to say no to. By the Monday they had robbed a caravan. By the next one they'd robbed it and —" The pen has broken. "They were perfectly nice. I'd done their pay for years. I had their children's birthdays in the back of the book." He makes himself look round at them, one after another, in alphabetical order. "I thought that as long as I didn't say," says Emmett Sayle, "you'd still be the guard."`,
      again: `"You'd still be the guard."`,
      interject: [
        { companion: NINE, text: `"I was discontinued on a Thursday," says Nine. All of them look up at it. "There was a letter. I went on for some while afterwards. One finds that the work is still there, you know. Somebody is still coming along the road, in the dark, with a child." It adjusts the sash that it no longer has the right to. "I should be glad to say which of the regulations were any use."`, effects: [A(NINE, 10)] },
        { companion: WREN, text: `"Six went to the Dogs," says Wren. She has come in under the wall after all. "What was left. Kessler wouldn't have the ones who'd been at the caravan. There was a boy who'd do the birthdays." She is looking hard at the clerk. "He knew all of them by heart. The girl always wondered where he'd got it."`, effects: [A(WREN, 5)] },
        { companion: ASH, text: `"Well, he's told you now," says Ash to the eleven of them. "And here you all still are. It's gone a good minute, and nobody's robbed anybody."`, effects: [A(ASH, 5)] },
      ],
      options: [go('ways', 'So what are you now?')],
    },
    ways: {
      text: `Nobody knows. It is the quartermaster who says it, in the end. "There's still a gate," says Dunya Rask. "And there's still a road through it, and Dogs one end of it and God knows what at the other. People sleep behind this wall. I've sold them the blankets." She uncrosses her arms. "What did the guild ever do for it? They sent us scarves." They have all turned to you, for some reason, as if you had brought it with you in your bag.`,
      again: `"There's still a gate."`,
      options: [
        { id: 'muster.theirs', text: `Then it's yours. Pay yourselves what you're owed, and send the rest back to the guild with a receipt.`, effects: THEIRS, next: 'theirs' },
        { id: 'muster.order', text: `Sayle. You've got the paper, and you've got the seal. Who's to say there wasn't a second letter?`, effects: ORDER, next: 'order' },
      ],
    },
    theirs: {
      text: `It takes until dark, and there is a good deal of shouting, all of it about small things. By the end of the day they have agreed on a Toll a head and nothing for children; that it goes into the box, and the box is opened Fridays on the bonnet of the wreck in the yard, where everyone can see; that nobody gets put in the cage again; that Rask can keep the padlock, she is fond of it. When every arrear has been counted out and signed for, Sayle puts what is left, two thousand nine hundred and four, in a sack, with a letter. You see him write it. 'Received: one gate. With thanks.' And the sergeant goes up the ladder by herself, in the last of the light, and unscrews the guild's half-moon from the top of the tower; and stands there with it for a time, not knowing where one puts such a thing.`,
      again: `Received: one gate. With thanks.`,
      interject: [
        { companion: TAMSIN, text: `"They voted," says Tamsin. "Did you see? With their hands. And the cook got the same as the sergeant." She walks round the box as you would go round a horse. "I'd have thought that it'd be bigger," she says. "The thing you do. I thought there'd be more to it."`, effects: [A(TAMSIN, 7)] },
        { companion: ODILE, text: `"They have sent it back," says Odile. "Two thousand, nine hundred. To the Exchange! With a receipt!" She is laughing so much that she has to hold on to you. "Oh, they will be sick. They have a department for thieves, my dear. There's no department for that."`, effects: [A(ODILE, 6)] },
      ],
      options: [go('theirs_after', '(Help her down with it.)')],
    },
    theirs_after: {
      text: `"I'd like that written down somewhere," Sergeant Brecht says, when she is on the ground again. "That we kept it. From here on, I mean; not the rest." She has got the half-moon under her arm. She gives you a hundred and twenty Tolls out of her own arrears, and will not be argued with. The corporal went an hour ago, with a borrowed bike and an egg. She has gone to fetch somebody.`,
      again: `"I'd like that written down somewhere."`,
      effects: [pay(120)],
      options: [{ text: '(Walk out through the gate.)', exit: true }],
    },
    order: {
      text: `He does not pretend to be shocked. He takes a sheet of the good paper out of the drawer, and squares it, and unscrews the ink. "They always begin with 'in view of'," says Emmett Sayle. It is a terribly good forgery; it ought to be. IN VIEW OF PRESENT CIRCUMSTANCES ALL ARREARS AT POST 9 ARE TO BE MET FROM TAKINGS. He writes it in the hand of a man at Ninebridge who has never once answered him. He has sealed it, and is blowing on the wax, when he pulls it back, and with a very odd expression adds four more words above the seal. Then he folds it in three, and goes out into the yard, to where eleven people have been carefully looking at the sky; and he reads them their orders.`,
      again: `They always begin with 'in view of'.`,
      interject: [
        { companion: ODILE, text: `Odile has read it over his shoulder. "You have dotted that as Ferrand dots them," she says to the clerk. "He was my pupil. It's quite perfect." And then, "What did you put at the end?" Sayle shows her. She looks at it for a while. "Oh," says Odile. "No. He'd never have written that. Leave it in."`, effects: [A(ODILE, 7)] },
        { companion: NINE, text: `"I did not see it," says Nine. "I was attending to a bird." After a hundred yards it says, "There was not a bird."`, effects: [A(NINE, 2)] },
        { companion: TAMSIN, text: `"So they're the guard because of a letter that isn't true," Tamsin says. "And before that they were the guard because of a letter that nobody'd shown them." She thinks about it. "It's a bit thin," she says.`, effects: [A(TAMSIN, -2)] },
      ],
      options: [go('order_after', '(Go and listen.)')],
    },
    order_after: {
      text: [
        { if: KN('sq_box_open'), text: `They all know. They have had the money in their boots since four o'clock this morning. They stand to attention for it, in their red scarves. "'Are to be met from takings'," reads Emmett Sayle, in his flat little voice, "'with the guild's regret.'" There is a pause, in which somebody blows his nose. "Then it seems that we were acting under orders, clerk," says Sergeant Brecht. She has to say it twice. He writes it in the book, in front of all of them, and blots it, and he has put you down for ninety: 'courier, one letter, by hand'. As you go out under the wall, the bar comes down behind you, and it is lifted for the next cart, and you hear the corporal's voice say, "One Toll. Thank you. Mind how you go."` },
        { text: `They all know. You can see them knowing. They stand to attention for it, in their red scarves. "'Are to be met from takings'," reads Emmett Sayle, in his flat little voice, "'with the guild's regret.'" There is a pause, in which somebody blows his nose. "Well, that seems to be in order, clerk," says Sergeant Brecht. She has to say it twice. He pays them on the counter, and it is dusk when he has done, and he has put you down for ninety: 'courier, one letter, by hand'. As you go out under the wall, the bar comes down behind you, and it is lifted for the next cart, and you hear the corporal's voice say, "One Toll. Thank you. Mind how you go."` },
      ],
      again: `"With the guild's regret."`,
      effects: [pay(90)],
      options: [{ text: '(Mind how you go.)', exit: true }],
    },
    burn: {
      text: `Nobody has read it but the clerk and you. They are all looking at the fold in your hand, and you are standing next to the brazier. Sayle has seen you look, and his whole face has gone still, like a dog's. "They wouldn't have to know," he says under his breath. "It'd only be till something came. They've got used to the bread." He is not a stupid man, and he does not say it as if he believed it. "You could say that it was about the lamp oil."`,
      again: `"They've got used to the bread."`,
      options: [
        { id: 'muster.burn.do', text: `(Drop it in.)`, effects: BURNT, next: 'burnt' },
        { text: `(No. Fold it up.)`, next: 'letter' },
      ],
    },
    burnt: {
      text: `The good paper burns with a green edge. "Lamp oil," you tell the yard, and the yard breathes out, and somebody laughs. When it has gone, Emmett Sayle gives you forty Tolls out of his own pocket, and does not say what for. The seven are back on the wall. Somebody has got a drum of soup going, from what came through today: an onion, some carrots, half a hare. "Any word?" calls the sergeant across the yard. "Not yet," says the clerk. "Any day." You see them settle down to it, one after another, with their backs against the concrete. They really are very good at waiting. It is the thing about them that you will remember.`,
      again: `"Any word?" "Not yet."`,
      effects: [pay(40)],
      interject: [
        { companion: TAMSIN, text: `"You burned it?" says Tamsin. She has gone very quiet. "You read it, and then you decided that they'd better not." She takes a step away from you. "That's what she used to say. She used to say that we'd got used to the bread."`, effects: [A(TAMSIN, -14)] },
        { companion: ILYA, text: `"They'll stop there," says Ilya. "Till they drop." He would know.`, effects: [A(ILYA, -7)] },
        { companion: ASH, text: `"There's a boy at Four Ways on a slate," Ash says. He does not raise his voice. "That's got a weight to it. I hope that you can carry it, friend, because you've just picked it up."`, effects: [A(ASH, -8)] },
      ],
      options: [{ text: '(Walk out under the wall.)', exit: true }],
    },
  },
};

const d_sq_wall: DialogueDef = {
  id: 'd_sq_wall', owner: 'npc_sq_17',
  start: [{ if: P('theirs'), node: 'theirs' }, { if: P('order'), node: 'order' }, { if: P('burnt'), node: 'burnt' }, { if: ALL(Q(PAY), KN('sq_iskra_night')), node: 'night' }, { node: 'asleep' }],
  nodes: {
    asleep: {
      text: `He is asleep with his eyes open. You can tell because a fly is walking along his eyebrow. He is nineteen, perhaps. On the wall by his shoulder somebody has scratched MILO FERREIRA, and under it, in rows of seven, sixty-odd small strokes. When you say good morning he says at once, very clearly, "One Toll a head and the geese go round," and then he wakes up, and blushes to the ears. "Was that out loud?" he says.`,
      again: `"Was that out loud?"`,
      options: [
        ask('wall.geese', 'What about the geese?', 'geese'),
        ask('wall.owed', 'What will you do with it, when they pay you?', 'owed', Q(PAY)),
        bye,
      ],
    },
    geese: {
      text: `"There was a man came through with forty." He is looking past you, down the road, as one looks at the place where a thing happened. "In the summer. They don't stop, you know? They just come at you, with their necks out, all together, making that noise; and he says, 'They won't hurt you, son.' And I had the rifle and everything." He has had time to think it over. "We never charged him," says Milo Ferreira. "I expect that's why they stopped sending the money."`,
      again: `"They won't hurt you, son."`,
      interject: [{ companion: WREN, text: `"The girl walked behind those, the once, for a day," says Wren. "For the cover." She is trying not to smile. "She got bitten as well."`, effects: [A(WREN, 3)] }],
      options: [back('asleep')],
    },
    owed: {
      text: `"Sleep," he says. He has not had to consider it. "You can get a bed at Shale, with a door on it, for six. I'd get ten nights. I wouldn't do anything." It is eighty-one, what he is owed; he stood other people's watches in the winter, for the extra. "My aunt says that I'm not to say that where they can hear me," says Milo. "She's the sergeant. I'm not to say that either."`,
      again: `"I wouldn't do anything."`,
      options: [back('asleep')],
    },
    night: {
      text: `He is wide awake today. He has cleaned his rifle; it is so clean that it looks like somebody else's. "I don't know what she's told you," says Milo Ferreira. He looks up at the sergeant on the gate and then very quickly at his boots. "Nobody's going to get hurt. We've said. It's only that my hands go, when it's dark." He holds them out so that you can see. They are going now.`,
      again: `"It's only that my hands go."`,
      options: [{ text: 'Go and lie down, Milo.', exit: true }],
    },
    theirs: { text: `"I've had 'nine nights'," Milo Ferreira tells you, before you can say good morning. He looks about fourteen. "I had a door. I shut it. Then I'd open it, to have another go at shutting it." He leans on his rifle, looking down the road with real pleasure. "I voted for the geese," he says. "They're to be free. It's posted."`, again: `"I voted for the geese."`, options: [bye] },
    order: { text: `"Eighty-one," says Milo Ferreira. He has it in his boot. He keeps moving his foot to feel it. "My aunt says that it was all in a letter, it had just got lost. I said, 'What's he crying for, then?' And she said, 'Hay fever.'"`, again: `"Hay fever."`, options: [bye] },
    burnt: { text: `He is asleep with his eyes open. The strokes on the wall by his shoulder have gone round the corner. "Any word?" he says, without waking up.`, again: `"Any word?"`, options: [{ text: '(Let him sleep.)', exit: true }] },
  },
};

// ---------------------------------------------------------------- Four Days

const daysEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'a3_days', value: v }, TEL('a3_days', text), ...more];
const LED = daysEnd('led', 'The Wheel moved on the tenth morning with Sefa Oduya at its head, and an old mare who knew the way.',
  { news: { tag: 'a3_days', text: 'the Wheel sat nine days on one pan, and then it got up and went, and nobody will say why', valence: 4, size: 2, at: 'wheel' } }, { memory: { npc: 'npc_wh_03', tag: 'kept_it_quiet', valence: 25, strength: 85 } });
const PASSED = daysEnd('passed', 'Sefa Oduya told nine families at the fire that she was forgetting them, and put her stick into somebody else\'s hand.',
  { news: { tag: 'a3_days', text: 'Sefa Oduya\'s handed on her stick, and walks behind the last wagon now, telling the children which way it was', valence: 14, size: 3, at: 'wheel' } }, { memory: { npc: 'npc_wh_01', tag: 'asked_her_straight', valence: 35, strength: 60 } });
const CORD = daysEnd('cord', 'Sefa Oduya still leads the Wheel, with a girl of nine at her elbow who tells her every morning what day it is.',
  { news: { tag: 'a3_days', text: 'there\'s a child tells Sefa Oduya the way now, out loud, and Sefa says thank you, and that\'s the Wheel', valence: 18, size: 2, at: 'wheel' } }, { memory: { npc: 'npc_wh_01', tag: 'found_her_a_cord', valence: 40, strength: 60 } });

const d_sq_zuri: DialogueDef = {
  id: 'd_sq_zuri', owner: 'npc_sq_16',
  start: [{ if: F('a3_days'), node: 'after' }, { if: Q(DAYS), node: 'on' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `A girl of about nine is lying on her stomach under the salt wagon with her chin on her fists. There is grass growing up round the wheel. She has been watching it. "That wasn't there before," she says to you. "We've never stopped long enough to see any." She shows you with her finger how much it has grown since yesterday. "Don't tell Bisi. She'll say it's bad luck."`,
      again: `Zuri, watching the grass.`,
      options: [leave],
    },
    on: {
      text: `"I know what it is," says Zuri from under the wagon, before you have opened your mouth. "Everyone thinks I don't. Gran calls me Nneka. Nneka was my mum's sister." She pulls up one blade of the grass, and looks at the white end of it. "So I'm Nneka. I don't mind. Nneka was good at finding things, Gran says; so I say 'It's this way, Gran.' And it is. I've been round eleven times. It's a circle."`,
      again: `"It's a circle," says Zuri.`,
      effects: [{ learn: 'sq_zuri_knows' }],
      interject: [
        { companion: KES, text: `Kes has crawled in under the wagon next to her. For a while you can only see two pairs of boots. "My mother gets the colours wrong," you hear her say. "Of the days. They tag them. Obviously they do it to everyone, up there, it's not — I just used to say, 'It's blue, Mum.' And she'd say, 'So it is.'" "Yes," says Zuri. "Like that."`, effects: [A(KES, 7)] },
        { companion: ASH, text: `"What do you do when she's frightened?" Ash asks the wheel. "I ask her for a song," says the voice under the wagon. "She's got them all."`, effects: [A(ASH, 5)] },
      ],
      options: [{ text: '(Leave her with her grass.)', exit: true }],
    },
    after: {
      text: [
        { if: D('cord'), text: `Zuri has a cord round her neck with three knots in it. "It's the third day, Gran," she calls, without looking up from what she is doing. "Thank you, Zuri," says somebody at the fire. The girl's head comes up. She looks over at you with her mouth open. "She said Zuri," she says.` },
        { if: D('passed'), text: `"She walks at the back with me now," Zuri says. "She does the names of all the pans, and I do the numbers. She knows where there was a shop." She has got a stick of her own, cut down to size.` },
        { text: `Zuri is under the wagon. There is no grass here; they only came yesterday. "The mare knows," she says. "I know. Mirren knows." She counts them on her fingers. "Bisi knows, and she doesn't know that we know." It is evidently hard to keep straight. "What do I do when I'm not allowed to say it's this way?"` },
      ],
      again: `Zuri, under the wagon.`,
      options: [leave],
    },
  },
};

const d_sq_fire: DialogueDef = {
  id: 'd_sq_fire', owner: 'narrator',
  start: [{ if: F('a3_days'), node: 'done' }, { if: KN('sq_sefa_tells'), node: 'tell' }, { node: 'mare' }],
  nodes: {
    done: { text: `The fire, in the middle of the ring.`, again: `The fire, in the middle of the ring.`, options: [leave] },
    mare: {
      text: `You do it as the sky goes grey, you and Mirren Tarrow, with sacking round the buckles. The old mare has never gone in the lead shafts in her life. She stands there between them and thinks about it, and breathes on Mirren's neck. When it is light Sefa Oduya comes out to the front of the line with her stick, as she has each fourth morning for thirty years, and looks out over nine miles of white pan with not a mark on it. You see her not know. It is only a second: a kind of widening. Then the mare lets out a sigh, and leans, and the lead wagon's wheels come up out of the grass; and she walks off, a little to the left of where you would have gone. "There," says Sefa. She has set off after her. "What are you all standing about for? 'North, under the orchard!'"`,
      again: `A little to the left of where you would have gone.`,
      effects: [{ until: 6 }, ...LED],
      interject: [
        { companion: ILYA, text: `Ilya falls in on the mare's other side, for no reason that he gives, and walks a mile there. "She's counting," he says, when he drops back. He means the horse. "I could hear it."`, effects: [A(ILYA, 4)] },
        { companion: TAMSIN, text: `"Everybody knew," says Tamsin. "Nine families. They were all looking at each other. It was the kindest thing I ever saw, and I felt sick." She kicks at the salt. "Somebody could have just taken her hand."`, effects: [A(TAMSIN, -4)] },
        { companion: ODILE, text: `Odile is watching the straight back at the head of the line, going away. "I have a horror of that," she says. "I should tell you so, while I still can. If it comes to me, then I do not want a horse. I should like to be told." She takes your arm. "By you, I think. In a good light."`, effects: [A(ODILE, 8)] },
      ],
      options: [go('mare_after', '(Walk behind for a bit.)')],
    },
    mare_after: {
      text: `Seven wagons, one behind another, with their shadows stretched out on the salt for a quarter of a mile. Someone has started a song. Mirren Tarrow walks at the mare's head with one finger hooked in the bridle, which is all that it takes; she looks like anyone walking beside a horse. She puts eighty Tolls in your hand without turning her face. "She'll do it as long as she lives," says Mirren. She does not say which of them she means. "Old horses die in winter. I'll have to teach the bay."`,
      again: `"I'll have to teach the bay."`,
      effects: [pay(80)],
      options: [{ text: '(Let them go on.)', exit: true }],
    },
    tell: {
      text: `She waits until they have all eaten. Then she gets up, which takes a while, with the stick; and nine families go quiet, because she has never got up to talk to them before. She has always let them come to her. "It is the ninth day," says Sefa Oduya. "Somebody told me. I would have said that it was the third." You hear the fire shift. "Last ring I took you twice round the orchard. You saw it. You were very polite." She looks round, face by face, with great care, like someone checking a load. "I am losing you," Sefa says. "I had you all this morning. I haven't got him; the one with the beard. I know that I love him. I don't know what he's called." The one with the beard has put his hand over his eyes. "It's Juma, Auntie," he says.`,
      again: `"I know that I love him."`,
      interject: [
        { companion: NINE, text: `"I lost a volume," says Nine. It is a moment before you understand that it is speaking to her, across the whole width of the fire. "Eleven years of the district of Tann Street. There was damp. I had been fond of it. I know that there was a woman who used to say good morning to me; I have an entry that refers to her. I do not have the entry." Sefa Oduya looks at it. "What do you do?" she says. "I say good morning," says Nine, "to all of them."`, effects: [A(NINE, 10)] },
        { companion: ASH, text: `Ash has begun it, very low, and it goes round: each of them says their own name, that is all, one after another, right round the ring, the children too; and she turns her head to each, and nods, as if someone were handing her things. It takes a long time. Nobody hurries it.`, effects: [A(ASH, 8)] },
        { companion: WREN, text: `"The girl never belonged to one of these," Wren says in your ear. She means the ring. "You'd have to stay in it, wouldn't you? For when it was you."`, effects: [A(WREN, 5)] },
      ],
      options: [
        { id: 'fire.pass', text: `(Look at the stick in her hand.)`, next: 'pass' },
        { id: 'fire.cord', text: `You don't need to hand it on. You need somebody to tell you what day it is.`, next: 'cord' },
      ],
    },
    pass: {
      text: `"Who gets this?" She holds it up: a plain ash stick, with the end burned hard. "My son wants a town. He would saw the wheels off, and he'd be happy, and in two years there would be a sheriff." There is some laughter; it is not unkind. "Mirren can talk to a horse and to God. Bisi can talk to anybody, and she can't stop." She turns to you, of all people. "You've walked further than any of us. Who would you follow, across that, in the dark?"`,
      again: `"Who would you follow, in the dark?"`,
      options: [
        { id: 'fire.pass.mirren', text: `Mirren. She knows when something's tired.`, effects: [{ set: 'sq_wheel_to', value: 'mirren' }, ...PASSED], next: 'passed' },
        { id: 'fire.pass.bisi', text: `Bisi. She knows what everybody needs, and what it costs.`, effects: [{ set: 'sq_wheel_to', value: 'bisi' }, ...PASSED], next: 'passed' },
      ],
    },
    passed: {
      text: [
        { if: F('sq_wheel_to', 'mirren'), text: `Mirren Tarrow looks as if you had offered to shoot her. She takes the stick, in the end, by the wrong end. She has to say something. They are all waiting. "The mare's off side wants greasing," she says; and there is a roar, and people are beating on pans. She has gone dark red to the ears. In the morning she does not get up in front of them. She walks down the line, touching each of the wagons as she would a flank; and she gets to the front, and clicks her tongue; and nine families lean, all together, and go. Sefa stands and lets them pass her. When the last wagon comes by there is a girl on the tail of it, holding out her hand. "This way, Gran," says Zuri.` },
        { text: `"Me?" says Bisi Oduya; and for once in her life that seems to be all she has. Then she takes hold of the stick, and she looks at it, and you can see her weigh it, and think what it would fetch. "Right," says Bisi. She wipes her eyes with the back of her wrist. "Right. Then we are nine days late, and Shale owes us for salt, and there's a wheel on the third wagon that I would be ashamed to sell. Up! All of you! What am I, a clock?" It is the first time that the Wheel has ever left at a run. Sefa stands and lets them go past her, laughing. When the last wagon comes by there is a girl on the tail of it, holding out her hand. "This way, Gran," says Zuri.` },
      ],
      again: `"This way, Gran."`,
      effects: [pay(90)],
      interject: [
        { companion: ODILE, text: `"She did it standing up," says Odile. "In front of everyone, while it was still hers to give." She has to stop on the road, to do up a shoe that was not undone. "I shall want you to remind me of that, my dear. In some years. I may say that I have never heard of it."`, effects: [A(ODILE, 8)] },
      ],
      options: [{ text: '(Walk with the last wagon for a while.)', exit: true }],
    },
    cord: {
      text: `She has a cord round her wrist, with knots in it. She has never let anyone see it. "I tie one each night," says Sefa. "And at the fourth, we go. Only I would wake up in the dark and think, did I tie it? So I'd tie another one. Or I'd take one out." She holds it to the light. There are eleven knots in it, and a place where there have been a good many more. "Give it here, Gran," says somebody, down by her hip. It is a small girl with grass in her hair. She takes the cord in both hands, and picks it bare with her teeth, and ties nine knots in it, out loud. She hangs it round her own neck. "I'll do that," says Zuri. "You do the songs."`,
      again: `"I'll do that. You do the songs."`,
      effects: [...CORD],
      interject: [
        { companion: TAMSIN, text: `Tamsin has hold of your sleeve. She does not seem to know it. "That's it," she says. "She doesn't stop being — nobody took it off her. Somebody just does the bit that she can't." She watches the child go stumping off to bed with the whole of the Wheel's time hanging round her neck. "We could have done that. We could have done the counting, and let her sing."`, effects: [A(TAMSIN, 9)] },
        { companion: KES, text: `"That's just a — obviously that's a prosthetic," says Kes. She has got something in her throat. "It's a really, really good one."`, effects: [A(KES, 5)] },
      ],
      options: [go('cord_after', '(Wait for the morning.)')],
    },
    cord_after: {
      text: `"It's the tenth day, Gran," says a small clear voice in the dark, before it is properly light. "Is it?" says Sefa Oduya. "Then what are we doing here?" "Going," says the voice. "North, under the orchard." You hear the stick come down on the ground. You hear nine families begin to laugh, one after another, inside their blankets; and then the harness, and the pans; and when the sun gets up there is only a ring of flat grass, and a warm place where the fire was. Bisi has left you ninety Tolls and a strip of jerky, under a stone, on a clean cloth. She has written the price on it, and crossed it out.`,
      again: `"It's the tenth day, Gran."`,
      effects: [pay(90)],
      options: [{ text: '(Go on.)', exit: true }],
    },
  },
};

export const SALLOW_SIDE_DIALOGUES: DialogueDef[] = [d_sq_iskra, d_sq_muster, d_sq_wall, d_sq_zuri, d_sq_fire];

const MUSTER: Effect = { event: 'dialogue', data: { tree: 'd_sq_muster', name: 'The yard' } };
const FIRE: Effect = { event: 'dialogue', data: { tree: 'd_sq_fire', name: 'The fire' } };

export const SALLOW_LAYS: Lay[] = [
  // ---- Nine Weeks
  {
    tree: 'd_th_clerk', at: ['again', 'intro'],
    options: [
      ask('sq.clerk.box', 'There\'s four thousand Tolls under your desk.', 'sq_box', Q(PAY)),
      ask('sq.clerk.wrote', 'Have you written to Ninebridge?', 'sq_wrote', Q(PAY)),
      { id: 'sq.clerk.reply', text: `Somebody wrote back. What did they say?`, if: ALL(Q(PAY), KN('sq_clerk_wrote'), NOT(KN('sq_letter_read'))), next: 'sq_reply' },
      { id: 'sq.clerk.muster', text: `Call them all into the yard.`, if: ALL(Q(PAY), KN('sq_letter_read')), effects: [MUSTER], exit: true, repeat: true },
    ],
    nodes: {
      sq_box: {
        text: `"Four thousand, one hundred and sixty." He says it with his foot on it. "Sealed. For Ninebridge." You remark that he is known, the length of the road, to take ten Tolls to look out of the window. "Yes," says Emmett Sayle. He has shadows under his eyes that you could keep pens in. "I'm quite aware of what I am. I have taken twenty. That was mine. A person can be bought, everyone understands that. But you can't have the clerk going into the box." He looks truly horrified. "If one could simply go into the box, then what is any of it?"`,
        again: `"Then what is any of it?"`,
        effects: [{ learn: 'sq_clerk_box' }],
        interject: [{ companion: ODILE, text: `"He is quite right," says Odile, rather to your surprise. "I have known two honest clerks. They were both of them like that. Crooked as a corkscrew, and they would have died for the box."`, effects: [A(ODILE, 3)] }],
        options: [back()],
      },
      sq_wrote: {
        text: `"Nine times." He opens the letter-book, and shows you: nine carbons, and each a little shorter than the last. 'I have the honour to draw your attention. I must respectfully repeat. They are eating the mule.' You notice that the ninth is dated seven weeks ago; and that he has a new nib, and plenty of paper, and is a person who writes things down. You ask why he left off. The pen goes on moving for a second or two, on nothing. "There seemed to be no further point," says the clerk.`,
        again: `"There seemed to be no further point."`,
        effects: [{ learn: 'sq_clerk_wrote' }],
        options: [back()],
      },
      sq_reply: {
        text: `He is a very good liar, for other people. He opens his mouth to do it for himself, and nothing comes.`,
        again: `Nothing comes.`,
        options: [
          {
            id: 'sq.clerk.press', text: `You've stopped writing, and you've stopped sleeping. Show me.`,
            check: { skill: 'speech', dc: 50, mods: [{ if: KN('sq_clerk_box'), dc: -15, why: 'you let him explain about the box' }, { if: KN('sq_post_six'), dc: -25, why: 'you know what happened at Post 6' }, { if: KN('sq_iskra_night'), dc: -15, why: 'you know what will happen at two in the morning' }] },
            effects: [{ learn: 'sq_letter_read' }, { xp: 60 }], next: 'sq_shows', fail: 'sq_shut',
          },
          back(),
        ],
      },
      sq_shut: { text: `"There is no reply," says Emmett Sayle. "When there is a reply, it will be posted on the board." His hand has gone to the front of his shirt. He sees you see it, and moves it, and it goes back there by itself.`, again: `"There is no reply."`, effects: [{ learn: 'sq_clerk_shirt' }], options: [back()] },
      sq_shows: {
        text: `He takes it out of the front of his shirt. It has been folded and unfolded until it has gone soft as cloth. You read it. You read the date. "They don't exist," says Emmett Sayle. It comes out of him all in a rush. "They've not been anything for six weeks. There isn't a post. I'm not a clerk. I sit there of a night and I think, somebody will say something, somebody's bound to; and they come in, and they say, 'Any word?' And I say, 'Any day.'" He holds out his hand for it, as if he could have it back. "They look so tired," he says. "I couldn't think how it would go, after I'd said it. I got as far as the first line."`,
        again: `"I got as far as the first line."`,
        options: [
          { id: 'sq.clerk.yard', text: `They'd better hear it. Come on. I'll read it, if you can't.`, effects: [MUSTER], exit: true },
          back('again', 'Let me think.'),
        ],
      },
    },
    says: [
      { at: 'again', if: P('theirs'), text: `The half-moon has gone from the front of the desk, and there is a pale place where it was. "Name, cargo, destination," says Emmett Sayle, and then he stops with his pen in the air. "I don't believe that we need the cargo," he says. "It was never any of our business. Do you know, I've written it down for 'eleven years'."` },
      { at: 'again', if: P('order'), text: `"As before. Stamps, contracts, complaints." He looks as though he has slept. There is a letter in a frame over the desk, under glass, with a seal. "I had an acknowledgement," says Emmett Sayle, very low. "From Ninebridge. 'Our order of the ninth is noted.' They must have looked it up." He is struggling with his face. "They think they wrote it."` },
      { at: 'again', if: P('burnt'), text: `"As before," says Emmett Sayle. There is a carbon on his desk. It is the tenth. You can read it upside down. 'I have the honour to draw your attention.' He sees you looking. "They like to see me writing," he says.` },
      { at: 'again', if: P('fight'), text: `He has three pay-books open in front of him, and is ruling a line across the bottom of each. "Sixty-three," says Emmett Sayle. "Seventy. Eighty-one." The box is under the desk. It is still sealed. "It's all there," he says to you, in a dreadful voice. "Every cent."` },
    ],
  },
  {
    tree: 'd_th_sergeant', at: ['again', 'intro'],
    options: [ask('sq.sgt', 'Nine weeks, Sergeant.', 'sq_weeks', Q(PAY))],
    nodes: {
      sq_weeks: {
        text: `"I can count," says Sergeant Brecht. She has a needle and red thread and is darning a scarf, on the gate, with her rifle leaning on her hip. "It's happened before. The spring of eighty-three we went five." She bites the thread. "You want to know why I don't break it open. I've forty yards of wall, and I've ten people, and not one of them has had a square meal since the thaw. There's one thing holding them on it, and it isn't me. It's that they're the guard." She looks along the wall, at the one who is asleep on his feet. "You take the lid off that box and you've got a full belly and a rifle. I've met those. They come down the road at me most weeks."`,
        again: `"It's that they're the guard."`,
        effects: [{ learn: 'sq_sgt_guard' }],
        interject: [{ companion: ILYA, text: `"Which one's yours," says Ilya. He has seen her look along the wall. She doesn't pretend not to understand. "The one who's asleep," says the sergeant. "My sister's." Ilya goes up the ladder. He stands next to the sleeping man, not touching him, facing out, until the watch is changed.`, effects: [A(ILYA, 7)] }],
        options: [back()],
      },
    },
    says: [
      { at: 'again', if: P('theirs'), text: `"Still here," says Freya Brecht. It turns out that she was talking about herself. She has a bare patch on her collar where the half-moon was. "Ninebridge wrote. They want to know by what authority." She hands you the letter, which has been used to light something. "I sent them back the scarves."` },
      { at: 'again', if: P('fight'), text: `There are three new crosses on the verge, with red scarves on them. Sergeant Brecht is standing at the gate with a needle in her hand and no thread. "I'd have paid them," she says to you. "I'd have done it that night. I'd got my boots on."` },
    ],
  },
  {
    tree: 'd_th_quartermaster', at: ['intro'],
    options: [ask('sq.qm', 'What\'s left on the shelf?', 'sq_shelf', Q(PAY))],
    nodes: {
      sq_shelf: {
        text: `"Blankets," says Dunya Rask. "Lamp oil. A gross of boot polish; you can eat that, it turns out, if you're Ferreira." She has a stove lid across two crates and is making something out of flour and nothing. "I've been here for eleven years, selling guild water at guild prices. I counted it up last night. I've sold these people back their own wages, every month, less four per cent." She turns the thing over. "I've been giving it to them since the snow went. Don't tell Sayle. It's thirty-eight blankets short, that book. He's initialled every page." She frowns at the pan. "I don't know why he's doing that," says Rask.`,
        again: `"I don't know why he's doing that."`,
        effects: [{ learn: 'sq_qm_shelf' }],
        options: [back('intro')],
      },
    },
  },
  {
    tree: 'd_th_caravan', at: ['again', 'intro'],
    options: [ask('sq.car', 'What happened at Post 6?', 'sq_six', Q(PAY)), ask('sq.car.wall', 'Would you take a caravan through here, if it wasn\'t the guild\'s?', 'sq_wall', ALL(Q(PAY), KN('sq_letter_read')))],
    nodes: {
      sq_six: {
        text: `Bettany Kamara puts the kettle down. "Who's been talking about Six? He's been talking about Six. He never talks about Six." She looks across the yard at the booth. "It was closed. Four springs ago. They read it out on the Friday; there was a clerk there who did it by the rules. And on the Monday they stopped a caravan, just to ask for some flour, and the driver said something." She takes a time over the cups. "It wasn't mine. It was my husband's. The clerk walked here, after. He's never said, but I saw the name in his book, when he came: he'd got them all down, whose they were, and how old." She pours. "I have my tea with him Sundays," says Bettany. "We don't mention it."`,
        again: `"We don't mention it."`,
        effects: [{ learn: 'sq_post_six' }],
        options: [back()],
      },
      sq_wall: {
        text: `"I've been taking them through that," says Bettany Kamara, and nods at the three on the wall, "not through the guild. I couldn't tell you what the guild looks like. That one's Ferreira, he's afraid of geese." She blows on her tea. "There's a lamp on that tower. You see it from the pan, coming in, at night, with the wind up. I've never once thought, oh, good, there's the Exchange."`,
        again: `"There's a lamp on that tower."`,
        options: [back()],
      },
    },
  },
  {
    tree: 'd_sh_ruth', says: [
      { at: 'intro', if: P('theirs'), text: `"Caravan post," says Ruth Avel. There is a new card nailed up beside the board. TOLLHOUSE 9: ONE TOLL. CHILDREN FREE. SOUP FRIDAYS. "I thought it was a joke," she says. "Then I went through it. They said good morning. One of them carried my box."` },
      { at: 'intro', if: P('fight'), text: `"Caravan post. Nothing's going east this week." Ruth Avel is doing up a parcel, with a great deal of string. "Three of theirs, at the Tollhouse, by their own booth. One had a boy at Four Ways. There's a landlady wants to know who she sends him to." She pulls the knot tight. "You came through there, didn't you?" says Ruth.` },
    ],
  },
  // ---- Four Days
  {
    tree: 'd_wh_tulla', at: ['intro'],
    options: [
      { id: 'sq.bisi', text: `You've been on this pan a while.`, if: ALL(A3_OPEN, { quest: DAYS, status: 'none' }), next: 'sq_nine', repeat: true },
      ask('sq.bisi.pretend', 'What do people say about it?', 'sq_pretend', Q(DAYS)),
    ],
    nodes: {
      sq_nine: {
        text: `She goes on folding. "Four days," says Bisi Oduya. "And we turn. You ask anyone on this pan and they'll tell you, it's four days." There is a square of white salt round the blanket where the wind has cleaned it, and in the middle, where the blanket has been lying, a square of brown. You both look at that. "It's nine," says Bisi, without moving her lips. "I ask her every night, 'Is it tomorrow, Auntie?' And she says, 'It's tomorrow.' And it isn't. Mirren says that it's the mare, she's close. That mare isn't close. I've sold four horses, I know what close looks like." She folds the same shirt again. "Nobody's said. I'd be the one who said it. You're a guest. You could say something stupid, and nobody would mind."`,
        again: `"It's nine," says Bisi.`,
        interject: [{ companion: ODILE, text: `"You may leave the stupid remark to me," Odile says to her graciously. "I have a gift."`, effects: [A(ODILE, 2)] }],
        options: [
          { id: 'sq.bisi.take', text: `I'll go and say something stupid.`, if: { quest: DAYS, status: 'none' }, effects: [{ quest: DAYS, start: true }], next: 'sq_go' },
          back('intro', '(Look at the brown square.)'),
        ],
      },
      sq_go: { text: `"Ask Mirren first," she says. "Ask her about the mare. And then go and sit down by the fire, and be a guest. Just listen. She does it so well." Bisi has stopped folding. She has the shirt pressed against her mouth. "She does it so well," says Bisi Oduya.`, again: `"She does it so well."`, options: [{ text: '(Go and find the horse-master.)', exit: true }] },
      sq_pretend: {
        text: `"That it's the mare. That it's the wind. That there's guild on the road." She counts them off. "Juma told me yesterday that it was restful. My mother had a town under her once that was going down in the salt, an inch every year, and do you know what everyone said? They said that the doors were sticking." She shakes out the blanket. "If we stop another week, then somebody'll put up a shed. And then we're a town. And nobody will ever have decided it."`,
        again: `"They said the doors were sticking."`,
        effects: [{ learn: 'sq_wheel_sticks' }],
        options: [back('intro')],
      },
    },
    says: [
      { at: 'intro', if: D('passed'), text: `"Everything on the blanket walked here." Bisi Oduya spreads her hands over it; and she is up again at once, looking at the sky, looking at the wagons. "One night, two at the most. We've time to make up. Looking or buying? Buy quickly."` },
      { at: 'intro', if: D('led'), text: `"Everything on the blanket walked here," says Bisi. She has set it out on the grass a good way from the fire. "Don't ask me anything," she says in an undertone. "I'm so happy that I'm afraid I'll say it."` },
    ],
  },
  {
    tree: 'd_wh_mirren', at: ['intro'],
    options: [
      ask('sq.mirren', 'Bisi says the mare isn\'t close.', 'sq_mare', Q(DAYS)),
      ask('sq.mirren.knows', 'Would the horses know the way?', 'sq_way', ALL(Q(DAYS), KN('sq_mirren_said'))),
      { id: 'sq.mirren.do', text: `Put the old mare in the lead. Before it's light. Nobody needs to say anything.`, if: ALL(Q(DAYS), KN('sq_mare_knows'), KN('sq_sefa_heard')), effects: [FIRE], exit: true },
    ],
    nodes: {
      sq_mare: {
        text: `She does not turn round. She has her forehead against the mare's shoulder. "No," says Mirren Tarrow, after a time. "She'll foal when it's warm. I said it because somebody had to say something." The mare shifts her weight. "Last ring she took us twice round the orchard. We all saw the same burnt tree come up again. No one said. I thought, well, she's got a reason. The night after that I found her in the shafts." She means it exactly: that she found Sefa Oduya, at two in the morning, standing between the shafts of the lead wagon with the straps over her own shoulders. "She said she'd got to get home, the doors would be sticking. She said it to me very politely. She thought that I was somebody else."`,
        again: `"She thought that I was somebody else."`,
        effects: [{ learn: 'sq_mirren_said' }],
        interject: [
          { companion: ASH, text: `"What did you do?" says Ash. "Undid the straps," Mirren says. "Said that the horses would want to come too, so we'd best wait till it was light." He nods. He seems to think that was as good an answer as he has heard to anything.`, effects: [A(ASH, 4)] },
          { companion: ILYA, text: `Ilya has his hand out to the mare, from the front, slowly, as he was once told to. "She was walking," he says. "That's something. Most just sit."`, effects: [A(ILYA, 3)] },
        ],
        options: [back('intro')],
      },
      sq_way: {
        text: `"The ring?" Mirren takes her head away from the mare's shoulder. It is a question that nobody has ever asked her. "This one's twenty-four. She's done it ninety times. Bay's done it sixty." She runs her palm down the long bone of the nose. "I've gone to sleep on the box and she's brought us in to the Dry Wells pans, and stopped, and waited for me to wake up. I never told anybody that." She thinks for a bit longer. "She's never gone in front," says Mirren slowly. "I'd have to be by her head. It'd look as if I was only walking there."`,
        again: `"I never told anybody that."`,
        effects: [{ learn: 'sq_mare_knows' }],
        options: [back('intro')],
      },
    },
    says: [
      { at: 'intro', if: ALL(D('passed'), F('sq_wheel_to', 'mirren')), text: `Mirren Tarrow is leaning on a plain ash stick, with an expression of dread, while three people talk to her at once. When she sees you she shuts her eyes. "They want to know about everything," she says. "I tell them what I'd tell the bay. It seems to do." The three of them have gone away satisfied.` },
      { at: 'intro', if: D('led'), text: `"Not behind her," says Mirren Tarrow. She has the bay in the lead shafts, next to the old mare, on a long rope. Neither of them has a wagon. "Teaching," she says. She does not look round to see who is listening. She has been looking round a good deal lately.` },
    ],
  },
  {
    tree: 'd_wh_sefa', at: ['again', 'intro'],
    options: [
      ask('sq.sefa', '(Sit down by the fire, and be a guest.)', 'sq_guest', Q(DAYS)),
      ask('sq.sefa.day', 'Sefa. How many days have you been on this pan?', 'sq_day', ALL(Q(DAYS), KN('sq_sefa_heard'))),
      { id: 'sq.sefa.tell', text: `They already know. They're waiting for you to say it.`, if: ALL(Q(DAYS), KN('sq_sefa_said')), next: 'sq_will' },
    ],
    nodes: {
      sq_guest: {
        text: `She does it beautifully. She looks at your boots, and then your hands, and then your face, and nods at the fire as if it were a chair. There is water, already paid for. She asks you what the places that don't move are doing. You tell her a thing or two, and she laughs where she should; and there is a small silence, and she looks at your boots, and then your hands, and then your face. "Sit," says Sefa Oduya. "You're a guest till you're not." You are sitting. You have the cup in your hand. "Sefa Oduya," she says. "This is my wheel." Not one of the people round the fire looks up. A man with a beard is mending a strap with extraordinary attention.`,
        again: `"Sit," says Sefa Oduya.`,
        effects: [{ learn: 'sq_sefa_heard' }],
        passives: [{ attr: 'senses', dc: 6, label: 'her wrist', text: `Under her sleeve there is a cord with knots in it. While she talks to you, her thumb is going along them, one by one, and then back again, and then along.`, effects: [{ learn: 'sq_sefa_cord' }] }],
        interject: [
          { companion: NINE, text: `"Thank you," says Nine. "I am honoured to be your guest." It says so a second time, a minute later, when it is asked again; and a third. Its tone does not vary by a hair.`, effects: [A(NINE, 6)] },
          { companion: TAMSIN, text: `Tamsin opens her mouth. You see her see everyone's faces; and she shuts it, and holds out her cup, and says, "Yes, please." It is the first time you have ever heard her say it.`, effects: [A(TAMSIN, 3)] },
        ],
        options: [back('again', '"Thank you. I\'m glad to be here."')],
      },
      sq_day: {
        text: `"Three," she says at once. Her thumb has stopped on the cord. You do not say anything. You look at the ground round the fire, trodden as hard as a floor; at the ash heap; at the grass. She follows your eyes. You see her get there: she was always quick. "Ah," says Sefa Oduya. She pulls her sleeve down over her wrist. "No. More than that." For a little while there is only the fire. "I had a town that went down in the salt," she says. "An inch in a year. It isn't the water that frightens you. It's that you come out one morning and the step's gone, and you think, but I always stepped on that." She looks at you straight. "How many of them know?"`,
        again: `"How many of them know?"`,
        effects: [{ learn: 'sq_sefa_said' }, { trust: { npc: 'npc_wh_01', by: 10 } }],
        interject: [
          { companion: ODILE, text: `Odile has sat down on the ground beside her, in the dust, in the good coat. She does not say anything clever. "All of them," says Odile. "They think very highly of you. It is quite unbearable, isn't it?" "Yes," says Sefa Oduya, and they begin, both of them, helplessly, to laugh.`, effects: [A(ODILE, 9)] },
          { companion: KES, text: `"Does it hurt?" says Kes, before she can stop herself. "No," says Sefa. "It's very comfortable. That's what is so wrong with it."`, effects: [A(KES, 3)] },
        ],
        options: [back('again', '"I\'ll tell you anything you ask me."')],
      },
      sq_will: {
        text: `"Waiting," says Sefa. "Nine families, sitting in a ring, with their mouths shut, waiting for me to be brave." She thinks about it; and there is all at once a gleam in her that must have been a good deal of trouble to somebody, forty years ago. "I suppose I taught them that." She holds out her arm, for you to help her up. "Do it now, then. Tonight. While I have got it. Come and stand where I can see you, and if I start asking them how the road was, cough."`,
        again: `"While I have got it."`,
        options: [
          { id: 'sq.sefa.go', text: `(Give her your arm.)`, effects: [{ learn: 'sq_sefa_tells' }, { until: 20 }, FIRE], exit: true },
          back('again', 'Not tonight.'),
        ],
      },
    },
    says: [
      { at: 'again', if: D('passed'), text: `She is sitting on the tail of the last wagon with a blanket round her, and three children, and the oldest song there is. She looks at your boots, and your hands, and your face. "I know those boots," says Sefa Oduya, delighted. "Don't tell me. Don't tell me! You coughed."` },
      { at: 'again', if: D('cord'), text: `"Guest." The nod. "Sit. It's the second day." She says it with enormous satisfaction, like somebody putting down a winning tile. From behind the wagon a small voice says, "It is, Gran."` },
      { at: 'again', if: D('led'), text: `"Guest." The nod again. "Sit. The water's been paid for. We turn north on the fourth morning, under the orchard." Her thumb is moving along under her sleeve. Round the fire they are all very busy. "It's a fine thing, to know your own road," says Sefa.` },
    ],
  },
];
