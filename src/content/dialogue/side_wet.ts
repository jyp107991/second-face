import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Effect } from '../../engine/world/logic';
import { A, ASH, bye, ILYA, IN, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, cost, F, go, has, KN, type Lay, NOT, pay, Q, TEL } from './side_lib';

/**
 * Two side quests of the Northern Wet: Warm Houses (Sawtown: the bonesetter's sticks and what the Row burns) and
 * Penhallow's Last Tow (Low Landing: the river's custom of asking a stranger how a man died).
 */

const ROW = 'q_nw_houses', TOW = 'q_nw_inquest';
const H = (v: string) => F('nw_houses', v);
const T = (v: string) => F('nw_inquest', v);

// ---------------------------------------------------------------- Sawtown: Warm Houses

const rowEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'nw_houses', value: v }, TEL('nw_houses', text), ...more];

const TOLD = rowEnd('told', 'You rang Sawtown\'s mill bell and told the Row what its firewood was doing to it.',
  { news: { tag: 'nw_houses', text: 'the boards the Row was given to burn were poison, and a stranger rang the bell and said so', valence: 12, size: 2, at: 'sawtown' } }, { memory: { npc: 'npc_sq_01', tag: 'said_it_out_loud', valence: 30, strength: 80 } });
const OWNED = rowEnd('owned', 'Halvard Nygaard went door to door down the Row and said it himself, because you showed him he could.',
  { news: { tag: 'nw_houses', text: 'the head sawyer knocked at eleven doors and told each one what he had given them to burn', valence: 15, size: 2, at: 'sawtown' } }, { memory: { npc: 'npc_sq_02', tag: 'eleven_doors', valence: 40, strength: 90 } });
const QUIET = rowEnd('quiet', 'You changed the Row\'s firewood in the night and let eleven houses go on wondering.',
  { memory: { npc: 'npc_sq_01', tag: 'kept_it_from_them', valence: -20, strength: 60 } });

const WHAT_BURNS = ANY(KN('sq_row_boards'), KN('sq_ash_known'));
const ROUND = ANY(KN('sq_same_water'), KN('sq_same_table'), KN('sq_ridge_wood'));

const d_sq_marthe: DialogueDef = {
  id: 'd_sq_marthe', owner: 'npc_sq_01',
  start: [{ if: F('nw_houses'), node: 'after' }, { if: Q(ROW), node: 'again' }, { if: F('sq_marthe_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `A broad woman at a table with the whole of Sawtown on it, drawn in carpenter's pencil on the back of a sail, and standing on the drawing, upright in blobs of pitch, forty-one splinters of kindling. She does not look up. "Not there. You're leaning on the Row." She moves your hand off the edge of the town as if it were a cup. "Rosvold. I set bones, and I pull teeth, and I tell people what they've got. I've stopped being able to do the third one."`,
      again: `Forty-one splinters, upright in pitch.`,
      effects: [{ set: 'sq_marthe_met' }],
      passives: [{ skill: 'medicine', dc: 35, text: `Her thumb is bleeding. She has run a splinter into the ball of it, a deep one, and she is talking with the hand and has not noticed.`, effects: [{ learn: 'sq_marthe_numb' }] }],
      options: [ask('marthe.sticks', 'What are the sticks?', 'sticks'), back('again', 'What can\'t you tell them?')],
    },
    again: {
      text: [
        { if: ALL(Q(ROW, 'fires'), NOT(F('sq_halvard_faced'))), text: `Marthe has put her stove out. She sits by it in her coat with her hands in her armpits. "Go and see Halvard," she says. "I can't. I've known him thirty years and I would hit him or I'd comfort him, and I don't trust either."` },
        { if: Q(ROW), text: `Marthe at the sail with the forty-one splinters. "Well? What do the well ones do that the sick ones don't? It's one thing. It's always one thing."` },
        { text: `"Mind the Row," says Marthe.` },
      ],
      options: [
        ask('marthe.sticks2', 'What are the sticks?', 'sticks', NOT({ seen: 'marthe.sticks' })),
        ask('marthe.feet', 'What have they got?', 'feet'),
        ask('marthe.say', 'What does Sawtown say it is?', 'say'),
        { id: 'marthe.take', text: `I'll ask round for you.`, if: { quest: ROW, status: 'none' }, effects: [{ quest: ROW, start: true }], next: 'take' },
        { id: 'marthe.fires', text: `It isn't the water and it isn't the food. It's what they burn.`, if: ALL(Q(ROW, 'sick'), WHAT_BURNS, ROUND), next: 'pull' },
        { id: 'marthe.fires_guess', text: `It's something in the houses themselves.`, if: ALL(Q(ROW, 'sick'), WHAT_BURNS, NOT(ROUND)), next: 'notyet', repeat: true },
        bye,
      ],
    },
    sticks: {
      text: `"People." She touches the head of one. "That's Mrs Aune at the end of the Row, that's her lodger, that's the three Haugen children. Eleven houses with a stick in, and nineteen without. I put them up in the order they came to me, to see if it walked from door to door like a fever does." She looks at the drawing with dislike. "It doesn't walk. It sat down in eleven houses at once and it stays there."`,
      again: `"It doesn't walk," says Marthe.`,
      interject: [
        { companion: TAMSIN, text: `Tamsin has gone very quiet, which on her is a kind of noise. "When people got sick at home," she says, "the fridge moved them behind a door and told the rest of us not to worry. It never once drew a picture." She bends over the sail with her hands behind her back so as not to touch it. "This is the best thing I've seen anybody do out here."`, effects: [A(TAMSIN, 2)] },
        { companion: ODILE, text: `"My dear, it is a ledger," Odile says, putting on her glasses to look at it. "Nineteen households in credit. One never asks why the debtors failed. One asks what the solvent ones did not sign."` },
      ],
      options: [ask('marthe.feet_s', 'What have they got?', 'feet', NOT({ seen: 'marthe.feet' })), back()],
    },
    feet: {
      text: `"No fever. No cough. Nothing catching." She counts it on her fingers and gets the count wrong and starts again. "First the belly, for a week, and they blame the fish. Then the feet go to sleep. Pins and needles, both feet, both the same height, like wet socks. Then the socks get longer. Then the hands. Haugen put his foot through a board in October and walked home on it and his wife saw the blood before he did." She rubs her own hands together. "It's worst in the dark months, and in the spring I think I've cured them. I had a good reputation, two springs running."`,
      again: `"Like wet socks," says Marthe.`,
      passives: [{ if: KN('sq_marthe_numb'), label: 'your own eyes', text: `She has still not noticed her thumb. There is blood on the sail now, on a house at the end of the street that has no stick in it. Hers.` }],
      options: [ask('marthe.nails', '(Look at your own hands, and then at hers.)', 'nails', KN('sq_marthe_numb')), back()],
    },
    nails: {
      text: `She follows your eyes down to her thumb and looks at the splinter for some time with her head on one side, professionally. Then she draws it out with her teeth. There is a thin white line across the nail, and across every other nail she has, all at the same height, like a tidemark. "Oh," says Marthe Rosvold. "Oh, that's annoying." She takes a splinter from the jar and a blob of pitch, and stands it up in the last house on the street. "Forty-two."`,
      again: `"Forty-two," says Marthe.`,
      effects: [{ learn: 'sq_white_lines' }],
      options: [back('again', 'White lines. All at one height.')],
    },
    say: {
      text: `"The Ridge says the Bottoms fouled the well. The Bottoms say the Ridge did. Berit says it's the lake when the dam's low, and she says it every year about everything. The guild says it's a deficiency, and sells a syrup for it down at the Landing at six Tolls the bottle, which is treacle; I've had it on bread." She pulls the sail straight. "Two men have been hit over the well already. If somebody doesn't say what it is by the thaw there'll be a stick in this town that isn't mine."`,
      again: `"Treacle," says Marthe.`,
      options: [back()],
    },
    take: {
      text: `"Good. People show me their feet; they don't tell me their lives. You've got the face of somebody people tell." She gives you a splinter to carry, for no reason you can see. "Ask what the well houses drink and what the sick ones drink. Ask what they eat. Then go and knock on the Row and look at it with somebody else's eyes, because I've lived opposite it thirty years and I can't see it any more." She has already gone back to the drawing. "It'll be one thing. I'll be furious."`,
      again: `"It'll be one thing."`,
      effects: [{ learn: 'sq_marthe_round' }],
      options: [{ text: '(Go round the houses.)', exit: true }],
    },
    notyet: {
      text: `"In the houses. Such as?" She waits, and you can feel the idea not quite holding. "I could stand a stick in 'the houses themselves', but it would fall over. What do the well ones do? Ask at the cookhouse, ask Berit, ask the Ridge. I want the thing with a hole in it the shape of nineteen houses."`,
      again: `"What do the well ones do?"`,
      options: [back()],
    },
    pull: {
      text: `You take the splinters out, and she lets you. First you ask her which of them drink from the well, and it is all of them, and it is all of the nineteen too; so the well can go. Then who eats at Dorit's. Then who works the boom. Each time the sail looks exactly the same as before, and each time her face gets a little tighter, and then you ask her which houses take their firewood free from the mill, and you stand the splinters back up one by one, and there are eleven of them, and they are the Row.`,
      again: `Eleven houses, and the mill's free wood.`,
      interject: [
        { companion: TAMSIN, text: `"Give them here," Tamsin says, and does the last six herself, fast, naming each one as it goes in. She has learned their names off the sail in a quarter of an hour. At the end she stands back and looks pleased for about a second. "Rust it," she says. "It's the nice thing. It's the one nice thing anybody does for them."`, effects: [A(TAMSIN, 5)] },
        { companion: KES, text: `"Obviously you check the feed," Kes says. "Something goes dark on eleven sets out of thirty, you don't open the sets, you go and look at what they're all plugged into."`, effects: [A(KES, 2)] },
      ],
      options: [go('stove', '(Stand the last one up in Marthe\'s own house.)')],
    },
    stove: {
      text: `She looks at the splinter in her own house, and then she looks at her stove, which is lit, and at the box beside it: board ends, short and square and dry as biscuits, a faint green to the grain. "He brings me those," she says. "He won't have me pay. He says a bonesetter shouldn't have cold hands." She gets up and opens the stove door and rakes the whole fire out on to the hearthstone, and stands over it with the rake while the green goes out of the flames. "Halvard Nygaard," she says. "He's the kindest man in this town. Go and ask him where he gets them, because if I ask him I'll shout, and I'd like to be sure first."`,
      again: `Green in the flames, going out.`,
      effects: [{ learn: 'sq_source_known' }, { xp: 60 }],
      options: [{ text: '(Go and find him at the mill.)', exit: true }],
    },
    after: {
      text: [
        { if: H('quiet'), text: `Marthe at the table, with the sail rolled up and tied. "They're better," she says. "Mrs Aune walked to the landing. She came in and thanked me for the lime in the well." She does not offer you a seat. "I've thirty years of telling people what they've got. I told her she was welcome."` },
        { if: H('owned'), text: `Marthe has the sail pinned up on the wall. There are nine splinters in it. "Two houses clean," she says. "The feet come back from the top down, like taking off a sock." She holds up a needle and pricks her own forefinger, and says "Ow," and looks so happy about it that you have to look at something else.` },
        { text: `Marthe has the sail pinned up on the wall. There are nine splinters in it. "Two houses clean. They sleep at the cookhouse and walk home to look at their cold beds." She pricks her finger with a needle and frowns. "Nearly. I felt that nearly." She puts the needle down. "Halvard doesn't come in. I go past the mill and it's dark. You said the true thing. I'd have said it. I'm only telling you what it looks like."` },
      ],
      options: [
        ask('marthe.after.never', 'Will all of it come back?', 'never'),
        bye,
      ],
    },
    never: {
      text: `"In the children. In me, probably, I'm stubborn." She looks at the sail, or where it was. "Mrs Aune is seventy-one. She'll drop cups for the rest of her life." She shrugs, and it costs her something. "The thing about finding out what it is, is that finding out doesn't go backwards."`,
      again: `"It doesn't go backwards."`,
      options: [bye],
    },
  },
};

const d_sq_row: DialogueDef = {
  id: 'd_sq_row', owner: 'narrator',
  start: [{ if: H('quiet'), node: 'after_quiet' }, { if: F('nw_houses'), node: 'after' }, { node: 'street' }],
  nodes: {
    street: {
      text: [
        { if: Q(ROW), text: `The Row: eleven narrow houses under one long roof, built by the mill for its hands, every chimney going. It is the warmest-looking street in the Wet. A handrail has been nailed along the front of it, all the way down, at the height of a hand. It is new.` },
        { text: `The Row: eleven narrow houses under one long roof, built by the mill for its hands, every chimney going. It is the warmest-looking street in the Wet. Somebody has nailed a handrail along the front of it, all the way down.` },
      ],
      again: `Eleven doors, eleven chimneys, one handrail.`,
      options: [
        ask('row.aune', '(Knock at the end house.)', 'aune', Q(ROW)),
        ask('row.haugen', '(Knock where the children are.)', 'haugen', Q(ROW)),
        ask('row.ash', '(Look at the ash heap behind.)', 'ash', Q(ROW)),
        leave,
      ],
    },
    aune: {
      text: `It takes Mrs Aune a long time to come to the door, and you hear why: one hand along the wall, then a chair, then the wall. She is seventy-one and delighted. "Come in, come in, you're letting it out." The room is as hot as bread. She sits you nearest the stove, because you are a guest, and feeds it another board end from a box as high as her knee. "I never was warm in my life till Mr Nygaard took over the saw. My husband sawed for that mill forty years and we burned wet bark." She pats the stove. "Now I'm like a cat. I don't go out. Where would I go? I can't feel the street."`,
      again: `"Come in, you're letting it out."`,
      passives: [{ attr: 'senses', dc: 6, text: `The smoke has a taste, very faint, at the back of the tongue. Garlic. There is no garlic in the room, and none, as far as you know, north of Ninebridge.`, effects: [{ learn: 'sq_garlic' }] }],
      interject: [
        { companion: TAMSIN, text: `Mrs Aune has got hold of Tamsin's hand and is telling her she has cold fingers. "Everybody says that," Tamsin says. She lets the hand be held. Outside, twenty steps on, she says: "I had pins and needles. When I was little. There was a clinic. They'd do my feet with a pin and I'd say yes whether I felt it or not, because if you said no you stayed in." She walks faster. "I don't know why I told you that."`, effects: [A(TAMSIN, 3)] },
        { companion: ILYA, text: `Ilya will not sit. He is counting the cups on the shelf, and the saucers under them, and there are nine saucers and four cups. "She drops them," he says, outside.` },
      ],
      effects: [{ learn: 'sq_row_boards' }],
      options: [back('street', '(Out into the cold.)')],
    },
    haugen: {
      text: `The Haugens' door is opened by a boy of six, who shows you the way his feet slap when he walks and is proud of it; his sisters can do it too. Their father sits with one boot off and a bandage gone brown. "We're all right," he says. "The mill docks you for sick, so we're all right." On the hob the pan is full and the food is good. It is the same stew you can smell from the cookhouse, because it is the same stew. "Dorit sends it down. Everybody's kind," Haugen says helplessly. "We've never been looked after like it. That's what's so — " and he looks at his foot.`,
      again: `"We're all right," says Haugen.`,
      effects: [{ learn: 'sq_row_boards' }, { learn: 'sq_haugen' }],
      passives: [{ skill: 'medicine', dc: 30, text: `Three children, and on every nail of every hand the same white line, at the same height. Whatever it was, it came into this house on a day, and then again on another: the boy has two.`, effects: [{ learn: 'sq_white_lines' }] }],
      options: [back('street', '(Leave them to their supper.)')],
    },
    ash: {
      text: `Behind the Row, eleven families' ash in one long grey bank, and on it, where hens go to be warm and dust themselves, six dead hens. They have been dead different lengths of time. Nobody has eaten them, which in this country is a kind of notice. You turn the ash with your boot and find a board end that rolled out of somebody's grate only half burned, and there is a stamp on it, pre-war, in a neat small oval: GROUND CONTACT — TREATED — DO NOT BURN.`,
      again: `Six hens on a bank of ash.`,
      effects: [{ learn: 'sq_ash_known' }, { learn: 'sq_row_boards' }, { give: 'k_sq_board' }],
      interject: [
        { companion: WREN, text: `"Fox came as far as here," Wren says, reading the mud, "and looked, and went round." She stands up. "Foxes can't read either."`, effects: [A(WREN, 2)] },
        { companion: NINE, text: `"The marking is an instruction," Nine observes. "Municipal timber code, schedule four: copper, chromium and arsenic, for posts that must stand in wet earth. It was legible, it was correct, and it was placed on every board by a responsible person." A pause. "The record suggests that nobody in this street can read. That was not the responsible person's department."` },
      ],
      options: [back('street', '(Put the board end in your pack.)')],
    },
    after: {
      text: `The Row. Four of the eleven chimneys are going, and what comes out of them is the thin blue smoke of green alder that nobody would call a fire. The handrail is still there. A child runs the length of it without holding on.`,
      again: `Four chimneys, and a child running.`,
      options: [leave],
    },
    after_quiet: {
      text: `The Row, every chimney going, on good split alder that nobody in it remembers ordering. Mrs Aune is on her step in the thin sun with a rug on her knees. "It was the well," she tells you. "They limed it. You'd never think it, would you? You drink a thing all your life."`,
      again: `"It was the well," says Mrs Aune.`,
      options: [leave],
    },
  },
};

const d_sq_halvard: DialogueDef = {
  id: 'd_sq_halvard', owner: 'npc_sq_02',
  start: [
    { if: H('owned'), node: 'after_owned' }, { if: H('quiet'), node: 'after_quiet' }, { if: H('told'), node: 'after_told' },
    { if: ALL(Q(ROW), KN('sq_source_known')), node: 'faced' }, { if: F('sq_halvard_met'), node: 'again' }, { node: 'intro' },
  ],
  nodes: {
    intro: {
      text: `A man at the mill's great saw with sawdust in his eyebrows, singing to it. He stops the belt so as to be able to hear you, which nobody else in Sawtown would. "Nygaard! Halvard. Head sawyer. Are you cold? You look cold." He is already filling your arms with board ends from a heap by the door, square and dry and light. "Take them, take them. Everybody does. There's no charge for warm."`,
      again: `"There's no charge for warm."`,
      effects: [{ set: 'sq_halvard_met' }],
      passives: [{ attr: 'senses', dc: 7, text: `Three dog collars hang on a nail by the door, one inside the other. There is no hair on the floor, and no bowl.`, effects: [{ learn: 'sq_dogs' }] }],
      options: [ask('halvard.where', 'Where do they come from?', 'where'), { text: '(Put them back on the heap, politely.)', next: 'again' }],
    },
    again: {
      text: `"Still cold?" says Halvard Nygaard, over the saw.`,
      options: [
        ask('halvard.where2', 'Where does the dry wood come from?', 'where', NOT({ seen: 'halvard.where' })),
        ask('halvard.row', 'You give this to the whole Row?', 'row'),
        ask('halvard.dogs', 'You had dogs.', 'dogs', KN('sq_dogs')),
        bye,
      ],
    },
    where: {
      text: `"Under the hill!" He is delighted to be asked. "When I got the saw I went looking for a belt and I found a yard, all grown over, and in it a stack as long as this building, sawn and squared before the Burn and never sold. Ninety years under a tin roof and not a worm in it. Not one! Oak would have gone to powder." He slaps a board. "I've cut it up for five winters and I'm not a third through."`,
      again: `"Ninety years and not a worm in it."`,
      effects: [{ learn: 'sq_yard_known' }],
      passives: [{ skill: 'survival', dc: 35, text: `Ninety years in the wettest country in the Reach, and not a worm in it. You have never met a worm that turned down a free dinner without a reason.` }],
      options: [back()],
    },
    row: {
      text: `"Eleven houses." The delight goes in a little. "The mill used to owe its hands a cord a month. Dry. It was in the paper my father signed. Then the guild's tugs began to pay cash for dry cordwood, at the Landing, and the mill found it had been meaning to look at that paper again." He straightens the heap with his foot. "I can't give them the cordwood. I'm not the mill, I'm only the saw. But nobody ever counted the old stack. So."`,
      again: `"Nobody ever counted the old stack."`,
      effects: [{ learn: 'sq_cord_owed' }],
      options: [back()],
    },
    dogs: {
      text: `He looks at the nail. "Three," he says. "They used to sleep in the old stack. It was dry." He starts the belt, and stops it. "Dogs get old," says Halvard, who a moment ago was a man who would tell you anything.`,
      again: `"Dogs get old."`,
      effects: [{ learn: 'sq_dogs_stack' }],
      options: [back()],
    },
    faced: {
      text: `He sees your face, and he does not offer you any wood. "You've been at Marthe's," he says. "She's let her stove out; I saw the chimney." He takes the belt off the saw, though it is the middle of the day, and hangs it up, and there is nothing left for him to do with his hands. "It's the boards. Isn't it."`,
      again: `"It's the boards," says Halvard.`,
      effects: [{ set: 'sq_halvard_faced' }],
      options: [
        ask('halvard.know', 'How long have you known?', 'know'),
        ask('halvard.stamp', '(Show him the stamp on the board end.)', 'stamp', { item: 'k_sq_board' }),
        ask('halvard.owe', 'What happens if you say so?', 'owe'),
        go('choose', 'So what are we going to do?'),
      ],
    },
    know: {
      text: `"I didn't know." He says it quickly, and then he hears it, and you watch him put it down again. "I wondered. The dogs died the second winter. I thought, dogs. Then Haugen's hens. I took a load of it home and burned nothing else for a month, in my own stove with the door shut, to see, because if it was bad then it ought to be me." He holds up his hands. There are three white lines on every nail, one above the other, like the marks on a door where you measure a child. "It's slow, you see. It's so slow. By the time I was sure, I'd been warm for three years, and so had they."`,
      again: `"I wondered," says Halvard.`,
      effects: [{ learn: 'sq_halvard_wondered' }],
      interject: [{ companion: ASH, text: `"There's a weight to that word," Ash says. "I had one like it. Mine was ordered." He does not say it unkindly. "It got no lighter for being carried where nobody could see it, friend."`, effects: [A(ASH, 2)] }],
      options: [back('faced', 'You tested it on yourself.')],
    },
    stamp: {
      text: `He holds it a long way off, and then close. "What does it say?" You read it to him. He nods several times. "It's on all of them," he says. "I thought it was the maker's name. I thought, there's a man who was proud of his work."`,
      again: `"I thought it was the maker's name."`,
      options: [back('faced', '(Give him a moment.)')],
    },
    owe: {
      text: `"Then I've poisoned eleven houses with a smile on, and they've no wood." He counts it out for you, because he has evidently counted it often. "Eleven cords a month, November to March. The mill has fifty-five, dry, under the west shed, and it's all promised to the guild's tugs. If I say what the boards are, the Row stops burning them that night. And it's four below. So every morning I thought: when it's warmer I'll tell them." He looks at the shut saw. "And then it was warmer, and they were better."`,
      again: `"When it's warmer, I'll tell them."`,
      effects: [{ learn: 'sq_cord_owed' }],
      options: [back('faced', 'And round it went.')],
    },
    choose: {
      text: `"I'll do whatever you say," says Halvard Nygaard, and you can hear that he would, that he has been waiting five winters for somebody to come in and say it. The bell rope hangs by the door. The boards are stacked by the wall. It is about four in the afternoon and in an hour the Row will be lighting its fires.`,
      again: `The bell rope, and the boards by the wall.`,
      options: [
        { id: 'halvard.told', text: `(Ring the mill bell, and tell all of Sawtown now.)`, effects: TOLD, next: 'bell' },
        {
          id: 'halvard.owned', text: `Not me. You. Eleven doors, tonight, and you say what you've just said to me.`,
          check: { skill: 'speech', dc: 55, mods: [
            { if: KN('sq_halvard_wondered'), dc: -15, why: 'he has already said the worst of it once' }, { if: KN('sq_dogs_stack'), dc: -5, why: 'the dogs' }, { if: IN(ASH), dc: -5, why: 'Ash, who will walk down the Row with him' }, { if: { skill: 'medicine', gte: 40 }, dc: -5, why: 'you can tell him what will get better' },
          ] }, effects: OWNED, next: 'doors', fail: 'cannot',
        },
        { id: 'halvard.quiet_pay', text: `Nobody has to know. I'll buy the Row dry wood, and tonight we change it over. (120 Tolls.)`, if: has(120), effects: [cost(120), ...QUIET], next: 'night' },
        { id: 'halvard.quiet', text: `Nobody has to know. The west shed isn't guarded. Tonight we change it over.`, effects: [{ set: 'sq_shed_robbed' }, ...QUIET], next: 'night_shed' },
        back('faced', 'Wait. Tell me again.'),
      ],
    },
    cannot: {
      text: `"I can't." He has gone the colour of the boards. "I can stand there while you say it. I could stand there till I fell down. But she'll be at the door, Mrs Aune, and she'll say 'come in, come in', and I — I can't be the one with the words in my mouth." He sits down on the saw bed. "I'm sorry. Think of something else."`,
      again: `"Think of something else."`,
      options: [back('choose', '(Think of something else.)')],
    },
    bell: {
      speaker: 'narrator',
      text: `They come down in their coats with sawdust in their hair, the Row holding on to one another, and you stand on the saw bed and say it: the boards, the ash, the hens. You hold up the stamp. Marthe Rosvold holds up her own two hands. It takes about as long as it takes to boil an egg, and at the end of it there is the kind of quiet that has a direction, and it is facing Halvard. "Did you know?" says Mrs Aune. She has to be held up on both sides to ask it. "I wondered," says Halvard. "Since when?" "Since the dogs."`,
      again: `"Since the dogs."`,
      interject: [
        { companion: TAMSIN, text: `"That was right," Tamsin says, on the way out, too loudly. "It was. They get to know." Then she looks back, at the man sitting on his own saw with a clear space all round him. "Rust it," she says. "I wanted it to feel better than that."`, effects: [A(TAMSIN, 5)] },
        { companion: ODILE, text: `"The market has been informed," Odile says, buttoning her coat to the neck. "It is always the kindest creditor who goes under first. That is a cost, my dear. I do not say it was the wrong trade."` },
      ],
      options: [go('bell_after', '(Wait and see what they do.)')],
    },
    bell_after: {
      speaker: 'narrator',
      text: `What they do is carry the boards out. All of them, all night, from the Row and the mill and the yard under the hill, hand to hand, up to the old cut, and bury them. Nobody lays a finger on Halvard Nygaard. Nobody says a word to him either, that night or, as it turns out, after. By midnight the Row is asleep on Dorit's floor in one long heap with the cookhouse range roaring, and the great saw has no sawyer. Berit counts ninety Tolls out of the boom's tin. "For the telling," she says. "I'd sooner it had been a stranger. He taught me to whistle."`,
      again: `The boards going up the hill, hand to hand.`,
      effects: [pay(90)],
      options: [{ text: '(Leave the mill dark.)', exit: true }],
    },
    doors: {
      speaker: 'narrator',
      text: `He washes his face first. Then he goes down the Row in the dark with his hat in his hands, and you stay at the end of it by the handrail, because he asked you to be where he could see you. You cannot hear the words, only how long each door stays open. The first shuts in his face. The second is a very long time. At the fourth a man comes out and hits him, once, and then stands there holding his own hand. At the ninth, Haugen's, the children come out and show him how their feet slap. At the last door Mrs Aune says, "Come in, come in, you're letting it out," and he goes in, and there is no light in the window and no smoke from the chimney, and he does not come out for an hour.`,
      again: `How long each door stays open.`,
      interject: [
        { companion: TAMSIN, text: `Tamsin watches the whole of it with her arms wrapped round herself. "Nobody ever did that for me," she says. "Came to the door and said, 'it was us, we knew, here's what we did.' I'd have shouted at them." She wipes her nose on her sleeve. "I'd have let them in, though."`, effects: [A(TAMSIN, 8)] },
        { companion: ASH, text: `"That is how it is done," says Ash. He has watched the way a man watches somebody cross a river he has got to cross himself. "Eleven doors. I could wish I had only eleven."`, effects: [A(ASH, 5)] },
      ],
      options: [go('doors_after', '(Wait for him by the handrail.)')],
    },
    doors_after: {
      speaker: 'narrator',
      text: `They vote on him next morning in the cookhouse, with spoons: six for keeping him, five against, and one of the six is the man who hit him. Then Halvard does the only dishonest thing anybody has ever seen him do. He walks into the west shed with a cart and takes the guild's fifty-five cords of dry alder down the Row, in daylight, whistling, and stacks a fair share at each door. "It was in the paper," he says to the mill's clerk. "November to March. You want to look at that paper again." Marthe finds you at the landing with a tin. "They went round with it," she says. "The Row did. Don't argue, it's a hundred and ten, and I can very nearly feel it."`,
      again: `Six spoons to five.`,
      effects: [pay(110), { set: 'sq_shed_robbed' }],
      options: [{ text: '(Take the tin.)', exit: true }],
    },
    night: {
      speaker: 'narrator',
      text: `The clerk takes your money and does not ask what a stranger wants with eleven cords. You and Halvard do it between midnight and five, in socks, one house at a time: the box by the stove emptied, the box by the stove filled. In Mrs Aune's he stops to put a cup back on its saucer. By dawn there is a cartload of green-grained boards under a tarp at the landing and good alder in eleven houses, and Halvard is almost singing. "They'll be better by the thaw," he says. "They'll never know a thing about it."`,
      again: `In socks, one house at a time.`,
      interject: [
        { companion: TAMSIN, text: `Tamsin carried her share and did not speak once. She waits until he has gone. "'They'll never know a thing about it'," she says, in a voice that is not hers: slow, level, very kind. It takes you a moment to recognise a machine you grew up with. "You decided for them. You did it in the night with your shoes off." She picks up her pack. "I know why. They always know why."`, effects: [A(TAMSIN, -10)] },
        { companion: WREN, text: `"Clean job," says Wren. She is looking at the tarp on the landing. "What happens to those?" You realise you do not know.` },
      ],
      options: [go('night_after', '(Ask him about the cartload.)')],
    },
    night_shed: {
      speaker: 'narrator',
      text: `The west shed has a padlock for show. You and Halvard do it between midnight and five, in socks: fifty-five cords' worth of the guild's best dry alder looks the same with eleven out of it, if you know how to stack. One house at a time, the box by the stove emptied, the box by the stove filled. In Mrs Aune's he stops to put a cup back on its saucer. By dawn there is a cartload of green-grained boards under a tarp at the landing, and Halvard is almost singing. "They'll be better by the thaw," he says. "They'll never know a thing about it."`,
      again: `In socks, one house at a time.`,
      interject: [
        { companion: TAMSIN, text: `Tamsin carried her share and did not speak once. She waits until he has gone. "'They'll never know a thing about it'," she says, in a voice that is not hers: slow, level, very kind. It takes you a moment to recognise a machine you grew up with. "You decided for them. You did it in the night with your shoes off." She picks up her pack. "I know why. They always know why."`, effects: [A(TAMSIN, -10)] },
        { companion: WREN, text: `"Clean job," says Wren. She is looking at the tarp on the landing. "What happens to those?" You realise you do not know.` },
      ],
      options: [go('night_after', '(Ask him about the cartload.)')],
    },
    night_after: {
      text: `"Oh, those have gone," says Halvard. "Well, they're going. Bao Tran takes them, down at the Landing. He's had two loads off me since the autumn; he floors the hulk with them, and he's a stove." It arrives on his face in stages. He looks at the tarp. The barge that was standing by it is a hundred yards out already with its lamp lit. "I'll write to him," he says. He cannot write. "I'll — I'll tell him, when I see him."`,
      again: `"I'll tell him, when I see him."`,
      effects: [{ learn: 'sq_bao_boards' }],
      options: [{ text: '(Watch the lamp go down the river.)', exit: true }],
    },
    after_owned: {
      text: `The saw is going, and he is singing to it, though he does not stop the belt for you any more; he only lifts a hand, and the hand has a clean half-moon of new nail coming at the bottom of every finger. "Aune has me in Thursdays!" he shouts. "She makes me sit by the door!"`,
      again: `"She makes me sit by the door!"`,
      options: [bye],
    },
    after_quiet: {
      text: `"There you are!" Halvard is filling somebody's arms with split alder. "No charge for warm," he tells them, and winks at you, and you see that he has forgiven himself completely. The collars are gone from the nail.`,
      again: `He winks at you.`,
      options: [bye],
    },
    after_told: {
      text: `The mill is dark and cold. Halvard Nygaard is sitting on the bed of his saw with his coat on. "They were right to bury it," he says. "I'd have liked to carry some." He thinks. "They'd have let me, I think, if I'd asked. I didn't like to ask." After a while he says, "Mrs Aune's step wants mending," as if to himself, and looks at the tools on the wall.`,
      again: `"Mrs Aune's step wants mending."`,
      options: [ask('halvard.step', 'Then mend it.', 'step'), bye],
    },
    step: {
      text: `He looks at you to see if it is a joke. Then he gets down off the saw, and takes a hammer and a plane, and stands at the door of the mill for so long that you think he will put them back. "In the morning," he says. "Before she's up. She needn't see who." He goes. He has left the door open behind him, and the light comes in on the saw.`,
      again: `The light on the saw.`,
      effects: [{ trust: { npc: 'npc_sq_02', by: 10 } }, { learn: 'sq_step_mended' }],
      options: [bye],
    },
  },
};

// ---------------------------------------------------------------- Low Landing: Penhallow's Last Tow

const ROUTE = KN('sq_route_known');
const towEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'nw_inquest', value: v }, TEL('nw_inquest', text), ...more];

const DRINK = towEnd('drink', 'You told Low Landing that Jory Penhallow drowned drunk, and what he had really been doing went on being done.',
  { news: { tag: 'nw_inquest', text: 'the tug captain fell off the plank in drink; a stranger said so to the river', valence: -4, size: 1, at: 'low_landing' } });
const DRINK_BLIND = towEnd('drink', 'You told Low Landing that Jory Penhallow drowned drunk, because it was the easiest thing to say.',
  { news: { tag: 'nw_inquest', text: 'the tug captain fell off the plank in drink; a stranger said so to the river', valence: -4, size: 1, at: 'low_landing' } });
const HAWSER = towEnd('hawser', 'You laid a cut hawser on the table at Low Landing and made the guild pay for its own rotten rope.',
  { news: { tag: 'nw_inquest', text: 'the guild was made to pay for a drowned man, on a stranger\'s word and a yard of bad rope', valence: 14, size: 2, at: 'low_landing' } }, { rep: { faction: 'tollmen', respect: -4 } });
const TRUTH = towEnd('truth', 'You told Low Landing the whole of how Jory Penhallow died, and who he died for.',
  { news: { tag: 'nw_inquest', text: 'Jory Penhallow ran men off the guild\'s paper for three years, and drowned getting one out of the river', valence: 16, size: 3, at: 'low_landing' } }, { rep: { faction: 'tollmen', respect: -6 } });

const d_sq_keren: DialogueDef = {
  id: 'd_sq_keren', owner: 'npc_sq_03',
  start: [{ if: F('nw_inquest'), node: 'after' }, { if: F('sq_keren_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `A young woman in a tug hand's jersey is sitting on a bollard beside something long under a tarpaulin, with one hand flat on the tarpaulin, the way you keep a hand on a boat. She looks at your boots, and at your pack, and at the dust of six other places on the pair of them. "You're not river," she says. "Good. Everyone's been waiting for one of you to walk in."`,
      again: `One hand flat on the tarpaulin.`,
      effects: [{ set: 'sq_keren_met' }],
      options: [ask('keren.waiting', 'Waiting for what?', 'custom'), ask('keren.who', 'Who is it?', 'who')],
    },
    again: {
      text: [
        { if: ALL(Q(TOW), KN('sq_keren_told')), text: `Keren on the bollard. She has washed her face. "Go on in, then," she says. "I know what I know. Say whatever you've got to say to them. I'll keep my face still."` },
        { if: Q(TOW), text: `Keren on the bollard, with her hand on the tarpaulin. "Well? Have they told you he was a drunk yet?"` },
        { text: `Keren on the bollard. "Still not river," she says.` },
      ],
      options: [
        ask('keren.waiting2', 'What were you waiting for?', 'custom', NOT({ seen: 'keren.waiting' })),
        ask('keren.who2', 'Who was he?', 'who', NOT({ seen: 'keren.who' })),
        { id: 'keren.take', text: `I'll ask your questions.`, if: ALL({ quest: TOW, status: 'none' }, { seen: 'keren.waiting' }), effects: [{ quest: TOW, start: true }], next: 'take' },
        { id: 'keren.take2', text: `I'll ask your questions.`, if: ALL({ quest: TOW, status: 'none' }, { seen: 'keren.waiting2' }), effects: [{ quest: TOW, start: true }], next: 'take' },
        ask('keren.drink', 'Did your father drink?', 'drink', Q(TOW)),
        ask('keren.thursdays', 'Where did he go at night?', 'thursdays', Q(TOW)),
        ask('keren.tell', `(Sit down on the next bollard, and tell her where he went on Thursdays.)`, 'told', ALL(Q(TOW), ROUTE)),
        bye,
      ],
    },
    custom: {
      text: `"The Landing's got no warden. The guild would send one if we asked, so we don't ask." She says it like something she learned at school. "When somebody dies on the river and nobody saw, the river asks a stranger. Somebody with no boat, no debt here and no cousin. They go round and put the questions. Then three people sit down in the barge office and hear them, and whatever the stranger says is what happened." She shrugs. "It gets written up. It's what's on the stone. My gran's says SHE WAS TIRED, because a tinker thought so."`,
      again: `"Whatever the stranger says is what happened."`,
      interject: [
        { companion: NINE, text: `"A coroner without a term of office, a salary or a clause," says Nine. It considers the bollard, the tarpaulin and the river. "I have attended four thousand inquests. The record suggests that the principal defect of each was that somebody present had a cousin."`, effects: [A(NINE, 3)] },
        { companion: ODILE, text: `"They let a stranger write the entry," Odile murmurs. "And then they are bound by it. My dear, do you know what I could have done with that at twenty-five?"` },
      ],
      options: [ask('keren.who3', 'And who is it, this time?', 'who', NOT(ANY({ seen: 'keren.who' }, { seen: 'keren.who2' }))), back()],
    },
    who: {
      text: `"Jory Penhallow. Captain of the guild's tug eleven years. My dad." She does not take the hand away. "He's been dead since Thursday night and it's cold, so he'll keep. Bao Tran found him at first light, up against the hulk's chain." Her jaw works. "By breakfast it was all over the quay that he came back from somewhere with a skinful and walked off the plank. Everybody falls off that plank. It's a joke, here. Dad used to tell it."`,
      again: `"Everybody falls off that plank."`,
      options: [ask('keren.waiting3', 'You said people were waiting for me.', 'custom', NOT(ANY({ seen: 'keren.waiting' }, { seen: 'keren.waiting2' }))), back()],
    },
    take: {
      text: `"Ask them all, then. Bao, who found him. Magda Kowal, who couldn't stand him. Factor Pryce, who paid him. The lads on the winch. And him." She means the tarpaulin. "He'll not lie to you, he never could; he went red." She stands up to let you by, and it is plain that she has not moved for some time. "Then go in to Pryce, and say how he died, and I'll have it cut. I only want it to be so. I don't mind if it's bad."`,
      again: `"I don't mind if it's bad."`,
      options: [{ text: '(Start with him.)', exit: true }],
    },
    drink: {
      text: `"No." Then, because she is honest: "He did when I was small. He stopped the day the tug did for Willie Marsh's hand. Eleven years. He used to smell the cork, on feast days, and put it back." She looks at the barge office. "If it's drink, the guild doesn't pay. If a man drowns sober on guild rope it's most of a year's wage to whoever's left. So you'll hear a good deal about drink."`,
      again: `"He used to smell the cork."`,
      effects: [{ learn: 'sq_no_drink' }, { learn: 'sq_pension' }],
      options: [back()],
    },
    thursdays: {
      text: `She has been hoping you would not ask that. "Every second Thursday. He'd say he was easing the boiler. He'd take the tug down past the Chute with no lamp lit, and come home at five in the morning with his boots wet, whistling." She looks at the tarpaulin as if it might still explain. "My mother thought it was a woman. She asked him, and he went red, and she left. That's three years. I stopped asking. I thought if I asked, I'd have to leave as well."`,
      again: `"He went red, and she left."`,
      effects: [{ learn: 'sq_thursdays' }],
      options: [back()],
    },
    told: {
      text: `You tell her. The bunker. The bread for six. Thirty-one, and the one who slipped. How he took his boots off first. She does not say anything at all until you get to what he shouted. "He called him a what?" says Keren Penhallow, and she starts to laugh, and it turns over halfway, and you look at the river for as long as it takes. "He could have told her," she says at last. "He could have told me, the stupid, stupid — I'd have made the bread." She wipes her face on the guild's jersey. "If you say it in there, Pryce will have the hall searched in ten minutes, and Bao'll be on the bar by night. And if you don't say it, he fell off the plank." She looks at you. "You see why we ask a stranger. I couldn't pick."`,
      again: `"I'd have made the bread."`,
      effects: [{ learn: 'sq_keren_told' }, { trust: { npc: 'npc_sq_03', by: 20 } }],
      interject: [
        { companion: ILYA, text: `Ilya takes his cap off his shaved head and stands there holding it. "He took his boots off," he says. It seems to matter to him more than the rest. "You don't, if you fall."`, effects: [A(ILYA, 3)] },
        { companion: TAMSIN, text: `"You told her," Tamsin says afterwards, and bumps you with her shoulder, hard. "Before the ones in the office. Good. Good."`, effects: [A(TAMSIN, 5)] },
      ],
      options: [{ text: '(Leave her with him.)', exit: true }],
    },
    after: {
      text: [
        { if: T('truth'), text: `There is a stone on the quay, new, set in the wall where the hulk's chain comes ashore. JORY PENHALLOW. HE WENT IN AFTER A MAN. Keren is oiling the tug's winch. The guild took the captaincy off the family and then could not find anybody on the river who would steer her. "So I'm hired by the day," she says. "Till they do." She looks as if she could wait.` },
        { if: T('hawser'), text: `There is a stone on the quay. JORY PENHALLOW. THE ROPE WAS ROTTEN. "Three hundred and forty," says Keren. "And new hawsers on every bollard from here to the Chute." She has a berth on the Patience, and her own oilskin. "I've had Willie Marsh and his one hand in tears on my neck. Pryce watches the river now like it owes him. It isn't Thursdays any more. I don't know what day it is. I was told not to ask, and this time I like it."` },
        { if: KN('sq_keren_told'), text: `There is a stone on the quay. JORY PENHALLOW. HE WAS THIRSTY. Keren is baking, in the hulk's little galley, with flour to her elbows: a great deal of bread for one. "Six loaves," she says. "I get through it." She looks at you, and goes slowly, helplessly red.` },
        { text: `There is a stone on the quay. JORY PENHALLOW. HE FELL OFF THE PLANK. The bollard beside it is empty. "Gone down to the city," Magda says from the Patience, without being asked. "She said if that's what he was, she'd been keeping house for a stranger." She spits in the river. "He wasn't, you know. I couldn't stand him, and he wasn't."` },
      ],
      again: `The stone in the quay wall.`,
      options: [bye],
    },
  },
};

const d_sq_body: DialogueDef = {
  id: 'd_sq_body', owner: 'narrator',
  start: [{ if: F('nw_inquest'), node: 'gone' }, { if: Q(TOW), node: 'look' }, { node: 'tarp' }],
  nodes: {
    tarp: { text: `A tarpaulin on the quay by the hulk's chain, weighted at the corners with shackles, and the shape under it that tarpaulins have. A young woman sits beside it. This is not a thing to walk up to and lift.`, again: `The tarpaulin.`, options: [leave] },
    look: {
      text: `Jory Penhallow, fifty-odd, a big mild face gone the colour of the river. Somebody has combed his hair. There is a great deal to read, if you can bear to read it.`,
      again: `A big mild face, combed.`,
      options: [
        ask('body.feet', '(His feet.)', 'feet'), ask('body.hands', '(His hands.)', 'hands'), ask('body.rope', '(The rope.)', 'rope'), ask('body.pockets', '(His pockets.)', 'pockets'),
        { text: '(Cover him.)', exit: true },
      ],
    },
    feet: {
      text: `Grey wool socks, darned at both heels in two different colours. No boots. You look round for them, and Keren says, not turning her head, "They were on the hulk's deck. Side by side." A man who walks off a plank in the dark walks off it in his boots.`,
      again: `Side by side on the deck.`,
      effects: [{ learn: 'sq_boots_off' }, { set: 'sq_body_read' }],
      options: [back('look', '(Go on.)')],
    },
    hands: {
      text: `Both palms are laid open, straight across, to the white. You have seen that on people who tried to hold a rope that did not intend to be held. Under the nails, coal. You put your face close to his and there is river, and wool, and pipe tobacco. There is no drink at all.`,
      again: `Two palms, opened by a rope.`,
      effects: [{ learn: 'sq_sober' }, { set: 'sq_body_read' }],
      passives: [{ skill: 'medicine', dc: 40, text: `One more thing. The bruise goes round his left wrist three times and up the forearm, and it is a rope's lay, a thick one. He was not only holding it. It was holding him.`, effects: [{ learn: 'sq_wrapped' }] }],
      options: [back('look', '(Go on.)')],
    },
    rope: {
      text: `They have coiled it beside him: a fathom of the guild's towing hawser, as thick as your arm, that had to be taken off his wrist with a spike. One end is unlaid and ragged, with grey dust in the heart of it where good hemp should be. That end broke, and would have broken for anybody. The other end is cut: six strokes with a short knife, at an angle, by somebody in a great hurry, under water.`,
      again: `One end broken, one end cut.`,
      effects: [{ learn: 'sq_rope_known' }, { give: 'k_sq_hawser' }, { set: 'sq_body_read' }],
      interject: [{ companion: WREN, text: `Wren works her thumb into the ragged end and it comes away as powder. "This parted first," she says. "Then he had a loose end of it in a dark river, whipping about, with something in the bight." She looks at the cut end. "He wasn't cutting himself free. Wrong side of the knot."`, effects: [{ learn: 'sq_wrong_side' }, A(WREN, 2)] }],
      options: [back('look', '(Keep a yard of it. Go on.)')],
    },
    pockets: {
      text: `A clasp knife, open, that somebody has shut for safety and that has river sand in the hinge. A pipe. A stopped watch: ten past three. And a paper gone soft as cloth, a chandler's tally in Bao Tran's square hand. BREAD, 6. LAMP OIL, SMALL. BLANKETS, 2, OLD. There are two men in a tug's crew, and on Thursday one of them had been home sick since noon.`,
      again: `Bread, for six.`,
      effects: [{ learn: 'sq_bread_known' }, { set: 'sq_body_read' }],
      options: [back('look', '(Go on.)')],
    },
    gone: { text: `The quay by the hulk's chain. They have scrubbed the stones. In the wall above, a square of new mortar, and a stone in it.`, again: `A stone in the quay wall.`, options: [leave] },
  },
};

const d_sq_lindani: DialogueDef = {
  id: 'd_sq_lindani', owner: 'npc_sq_04',
  start: [{ if: KN('sq_route_known'), node: 'again' }, { node: 'found' }],
  nodes: {
    found: {
      text: `Behind the dead machines at the back of the campus hall there is a tarpaulin rigged like a tent, two old blankets, a small lamp shaded with a tin, and a man with a boathook held in both hands and no idea how to use it. He is shaking so hard that the hook taps the wall. On the inside of his wrist is a Ninebridge brand. There is half a loaf beside him. He has been trying to make it last.`,
      again: `The hook taps the wall.`,
      options: [
        { id: 'lindani.bread', text: `I'm the stranger. I'm here about Jory Penhallow.`, next: 'story' },
        { id: 'lindani.sit', text: `(Put your own bread down where he can reach it, and sit.)`, next: 'story_sat', effects: [{ trust: { npc: 'npc_sq_04', by: 10 } }] },
      ],
    },
    story_sat: {
      text: `He looks at the bread for a while and then at you. The hook goes down by inches. "He said somebody would come," he says. "He said wait, and somebody'll come, and don't light the lamp. Then he was dead. I didn't know if that still counted."`,
      again: `"I didn't know if that still counted."`,
      options: [go('story', 'Tell me about Thursday.')],
    },
    story: {
      text: `"Dube. Lindani. Four years on the block's paper, five months on that winch." He holds on to his own elbows. "There's a way. You don't ask who told you. You go off the bar on a Thursday when the shift turns, and you come behind this hall, and there's a man with a cart, and then you're in the tug's coal with five others and he's put a bucket over the grating and told you a joke. Thirty-one, he's taken. He told us the number. He was so pleased with the number. Down past the Chute with no lamp, and in the morning you're on the shore road, and nobody."`,
      again: `"He was so pleased with the number."`,
      options: [go('slip', 'But not this Thursday.')],
    },
    slip: {
      text: `"The tow parted. That rope's been rotten since I came. It went like a gun, and the tug swung in on the hulk, and I was on the plank." He shows you how wide, with his hands. "I went down between them. The rope had come down on top of me, I had it round my chest, and every time the tug moved it pulled. I couldn't — I don't swim. Where would I have swum? And then he's there, in the water next to me, in his socks, sawing away with a little knife and shouting."`,
      again: `"In his socks. Shouting."`,
      options: [go('shout', 'What did he shout?')],
    },
    shout: {
      text: `"He called me a great long bloody heron." Lindani says it very carefully, as if it were a thing he had been given to look after. "He said 'kick, you heron, kick, I have not come in here to talk to myself.' And it let go. And he got his shoulder under me and he put me up that chain like a sack, and I turned round to pull him up, and the end of it had him by the wrist. The tug moved." He stops. "I couldn't hold it. I held it till it took the skin off. He looked annoyed. He looked like a man who's left something on the stove."`,
      again: `"He looked annoyed."`,
      effects: [{ learn: 'sq_route_known' }, { xp: 80 }],
      interject: [
        { companion: WREN, text: `"Thirty-one," says Wren. She has her back to you both and is watching the door of the hall. "I know what that costs. I know what it costs to get one." It is a while before she says anything else. "There'll be somebody still running it. Don't ask him who. Then he can't have told us."`, effects: [A(WREN, 5)] },
        { companion: ASH, text: `"What was his name?" says Ash. "The whole of it." Lindani tells him. Ash says it over, once, under his breath, with his hand open. "That one will be easy to carry," he says. He looks almost startled. "I did not know there were any."`, effects: [A(ASH, 3)] },
        { companion: ODILE, text: `Odile has been looking at the brand on the boy's wrist, and it is a number she could price from here. "The paper on him will be worth sixty," she says, "less the breakages." Then she takes off her good gloves and gives them to him. "They are only gloves," she says crossly to you. "Do not look at me like that."`, effects: [A(ODILE, 3)] },
      ],
      options: [go('ask', 'I have to say how he died. In front of the factor.')],
    },
    ask: {
      text: `He understands that quicker than you would like. "If you tell it, he's what he was," Lindani says. "And they'll come in here with lamps. Me, all right, I'm only one. But there's a woman and two brothers on that bar waiting for the Thursday after next." He looks at his hands. "I'd want him to have it on his stone. I'd want it as big as a house. I don't get a say, do I? It's you that says."`,
      again: `"I'd want it as big as a house."`,
      options: [
        { id: 'lindani.move', text: `Whatever I say in there, don't be here when I say it. Go tonight, by the towpath. (Give him 30 Tolls.)`, if: has(30), effects: [cost(30), { set: 'sq_dube_away' }], next: 'moves' },
        { id: 'lindani.move_free', text: `Whatever I say in there, don't be here when I say it.`, effects: [{ set: 'sq_dube_away' }], next: 'moves' },
      ],
    },
    moves: {
      text: `He folds the two old blankets, square, as if somebody were going to inspect them, and leaves the lamp where the next person will find it. At the gap in the hall's back wall he turns round. He is very tall, and all knees. He would, you see, look exactly like a heron.`,
      again: `Two blankets, folded square.`,
      options: [{ text: '(Let him go first.)', exit: true }],
    },
    again: { text: `The back of the hall: two blankets folded square, and a small lamp with a tin round it, waiting for somebody.`, options: [leave] },
  },
};

const d_sq_verdict: DialogueDef = {
  id: 'd_sq_verdict', owner: 'narrator',
  start: [{ node: 'sit' }],
  nodes: {
    sit: {
      text: `The barge office, with the door propped open so that the quay can hear. Three chairs: Factor Pryce, with a clean page; Magda Kowal, smelling of tar; Bao Tran, because he is the oldest person on the quay who will admit to it. Keren Penhallow stands against the wall. There is a fourth chair, facing the others. It is for you. "Put it in your own words," says Pryce. "The river is only a listener." He has already written the date, and, very small, at the bottom of the page, where he thinks it does not show, a D.`,
      again: `Four chairs, and a clean page.`,
      passives: [{ if: KN('sq_pension'), label: 'the pension', text: `D for drink. Three hundred and forty Tolls, the guild saves, if you say one word.` }],
      options: [
        { id: 'tow.drink_known', text: `He'd been drinking. He came off the plank in the dark. (It isn't so. It keeps the Thursdays.)`, if: ROUTE, effects: DRINK, next: 'drink' },
        { id: 'tow.drink', text: `He'd been drinking. He came off the plank in the dark.`, if: NOT(ROUTE), effects: DRINK_BLIND, next: 'drink_blind' },
        {
          id: 'tow.hawser', text: `(Lay the yard of hawser on the clean page.) The guild's rope killed him. Look at it.`, if: { item: 'k_sq_hawser' },
          check: { skill: 'speech', dc: 60, mods: [
            { if: KN('sq_sober'), dc: -10, why: 'you smelled his breath; there was no drink' }, { if: KN('sq_boots_off'), dc: -5, why: 'boots side by side on the deck: he was working' }, { if: KN('sq_magda_rope'), dc: -10, why: 'Magda will swear the rope was rotten in the spring' }, { if: { skill: 'mechanics', gte: 45 }, dc: -5, why: 'you know what a hawser should bear' }, { if: IN(ODILE), dc: -5, why: 'Odile, who has read the guild\'s own liability clause' },
          ] }, effects: HAWSER, next: 'hawser', fail: 'hawser_no',
        },
        { id: 'tow.truth', text: `He went in after a man. I'll tell you all of it.`, if: ROUTE, effects: TRUTH, next: 'truth' },
        { text: `I'm not ready to say.`, exit: true },
      ],
    },
    hawser_no: {
      text: `Pryce picks the hawser up by the end that is cut. "A knife did this," he says pleasantly. "I see one end that broke and one end that somebody went at. Which of them killed him?" He turns it to the light. "I should be very interested to know who was cutting guild rope, at ten past three in the morning, and what was in it." Bao Tran is looking at the floor with such care that you feel the whole quay hold its breath. "But perhaps you are not certain," says Pryce. You find that you are not certain.`,
      again: `"Which of them killed him?"`,
      options: [back('sit', '(Take the rope back.)')],
    },
    drink: {
      text: [
        { if: KN('sq_keren_told'), text: `You say it. Pryce blots the page before you have quite finished. "The river has heard," he says, and Magda Kowal says the same, looking at you as if you had tracked something in, and Bao Tran opens his mouth, and shuts it, and says it too. It is Keren you watch. She keeps her face as still as she promised, and only you can see what it is costing. "He was thirsty," she says to the three of them, loudly. "Put that. Put, he was thirsty."` },
        { text: `You say it. Pryce blots the page before you have quite finished. "The river has heard," he says, and Magda Kowal says the same, looking at you as if you had tracked something in, and Bao Tran opens his mouth, and shuts it, and says it too. It is Keren you watch. You see it land. "He was thirsty," she says to the three of them, loudly. "Put that. Put, he was thirsty."` },
      ],
      again: `"Put, he was thirsty."`,
      interject: [
        { companion: NINE, text: `Nine does not speak until you are on the quay. "A false entry," it says. "Clause 40. I keep a file of such entries." Its cracked lens turns toward the hall, and the dark gap in the back of it, and then, with great precision, away. "I find that I have mislaid the number under which this one would be filed."`, effects: [A(NINE, 5)] },
        { companion: WREN, text: `"Good," says Wren, quietly. "A name's only a name. He'd have traded it. He traded his boots."`, effects: [A(WREN, 5)] },
        { companion: TAMSIN, text: `"I hate it," Tamsin says. "I know. I know. I still hate it."`, effects: [A(TAMSIN, -3)] },
      ],
      options: [go('drink_after', '(Go out past the three chairs.)')],
    },
    drink_after: {
      speaker: 'npc_nw_14',
      text: `Bao Tran catches you up by the crates, though he is not a man who hurries. He does not thank you. He puts a coil of good line over your shoulder and a purse inside the coil. "You'll want rope," he says, "where you're going. It isn't guild rope." A few steps away he stops to do something to his pencil. "I had a paper of Jory's," he remarks to it, "that I'd have hated to see read out. Every second Thursday I shall raise a glass to him. He'd be livid."`,
      again: `"He'd be livid."`,
      effects: [pay(70), { trust: { npc: 'npc_nw_14', by: 15 } }],
      options: [{ text: '(Take the rope.)', exit: true }],
    },
    drink_blind: {
      text: `"Drink, and the plank," Pryce writes, and blots it. "The river has heard." Magda Kowal says it too, looking at you as if you had tracked something in. Bao Tran says it last, and he lets out a breath that he seems to have been holding since Thursday. Keren Penhallow comes off the wall. "He took his boots off," she says. "Did you even look? Who takes his boots off to fall in?" Nobody answers her. She goes out by the open door, and the quay makes way. "For your trouble," says Pryce, and he gives you forty Tolls, out of three hundred and forty.`,
      again: `"Who takes his boots off to fall in?"`,
      effects: [pay(40)],
      interject: [{ companion: ILYA, text: `"We didn't look at his feet," Ilya says, on the quay. He counts something off on the three fingers of his left hand and does not tell you what.` , effects: [A(ILYA, -3)] }],
      options: [{ text: '(Leave the barge office.)', exit: true }],
    },
    hawser: {
      text: `You unlay the broken end in front of them, and it goes to dust on the guild's clean page. You say what a hawser that size should bear, and what this one bore. You say sober, and boots, and working. "It was rotten in the spring," says Magda Kowal suddenly. "It parted on me at the Chute and nearly took my head. I told your office. I've got the date." Pryce looks at the dust, and at the door, where most of Low Landing seems to be standing. He draws a line through the little D, and pays: three hundred and forty, counted, into Keren's two hands. "And the cut end?" he asks you softly, over the counting. "He cut himself loose," you say. "Nearly."`,
      again: `Dust on a clean page.`,
      effects: [pay(60)],
      interject: [
        { companion: ODILE, text: `"'Fair wear'," says Odile, on the quay, with deep contentment. "He was going to say fair wear, I saw it in his throat, and he looked at that door full of people and swallowed it. Three hundred and forty! I have closed bridges for less pleasure."`, effects: [A(ODILE, 5)] },
        { companion: ASH, text: `"You said a true thing to hide a truer one," says Ash. He turns it over as if it were a handful of earth. "I'd not known that could be done kindly."`, effects: [A(ASH, 2)] },
      ],
      options: [{ text: '(Go out past the counting.)', exit: true }],
    },
    truth: {
      text: `You tell it all, from the cork to the socks. You see Bao Tran shut his eyes at 'bread, six'. When you come to the number, thirty-one, there is a sound from the quay like a wave going back down shingle, and when you come to what he shouted, somebody out there laughs, and is crying. Pryce has stopped writing. "Those men," he says, "are the guild's property at law, to the value of some two thousand Tolls," and he looks up, and perhaps sees for the first time how few guild men there are in Low Landing, and how many people. Magda Kowal takes the pen out of his fingers. She writes it herself, in capitals. "The river," says Magda, "has heard."`,
      again: `"The river has HEARD."`,
      interject: [
        { companion: TAMSIN, text: `Tamsin is standing on a crate at the back so as to see. She has her fist in the air and does not seem to know it.`, effects: [A(TAMSIN, 8)] },
        { companion: WREN, text: `"That's the road shut," Wren says in your ear, under the noise. "Nobody goes down it now. There were three people waiting." She is not angry, exactly. "It's said. It was a good story. I hope they like it, on the winch."`, effects: [A(WREN, -8)] },
        { companion: ASH, text: `"Jory Penhallow," says Ash aloud, from the door, and the quay says it back to him.`, effects: [A(ASH, 5)] },
      ],
      options: [go('truth_after', '(See what Pryce does.)')],
    },
    truth_after: {
      text: `Pryce sends four hands with lamps to the campus hall. They find two blankets, folded square. By evening the guild has put a chain across the winch-house door at the turn of the shift, and a man on the towpath, and Bao Tran's shop has its shutters up and a green seal on them. He is sitting outside it on a barrel with a pencil behind each ear. "I'm too old for the bar," he says. "They'll fine me. I'll pay it in rivets." He looks along the quay at the crowd round the girl. "Heron," he says, and shakes his head. "I never knew that. I was holding the lamp, and I never heard that." Somebody has started a tin going round, and when it reaches you they will not let you put anything in. They make you take.`,
      again: `The shutters up, and a green seal.`,
      effects: [pay(80), { set: 'sq_bao_shut' }],
      options: [{ text: '(Leave them to it.)', exit: true }],
    },
  },
};

export const WET_SIDE_DIALOGUES: DialogueDef[] = [d_sq_marthe, d_sq_row, d_sq_halvard, d_sq_keren, d_sq_body, d_sq_lindani, d_sq_verdict];

export const WET_LAYS: Lay[] = [
  // ---- Warm Houses, asked round the town
  {
    tree: 'd_nw_dorit', at: ['again', 'intro'],
    options: [ask('sq.dorit', 'Marthe Rosvold wants to know who eats at your tables.', 'sq_table', Q(ROW, 'sick'))],
    nodes: {
      sq_table: {
        text: `"Everybody." Dorit counts with the spoon. "Ridge, Bottoms, boom, the Row, sixty mouths a night out of three pots. If it was my pots I'd have sixty with bad feet, and I've got forty, and I'll tell you a thing I haven't told Marthe because she'd want to draw it." She lowers her voice. "The four Row lads who sleep here, over the winter, on my floor, because they've quarrelled with their wives? They got better. I thought it was my cooking. I was going to put it on a sign."`,
        again: `"I was going to put it on a sign."`,
        effects: [{ learn: 'sq_same_table' }],
        options: [ask('sq.dorit.burn', 'What do you burn in that range?', 'sq_range'), back()],
      },
      sq_range: {
        text: `"Alder. Off the skid, split, two years dry; I pay for it. Halvard's forever trying to give me his nice square ones." She bangs the range's door with her foot. "I won't have them. They spit green and they smell of somebody else's dinner."`,
        again: `"They spit green."`,
        effects: [{ learn: 'sq_same_table' }],
        options: [back()],
      },
    },
    says: [
      { at: 'again', if: H('told'), text: `Dorit has bedrolls stacked to the ceiling by the back stair. "Thirty-eight, on my floor, till the wood's cut," she says. "They snore in parts." She ladles without looking round. "I'd have taken them two years ago, if anyone had told me why. Eat."` },
    ],
  },
  {
    tree: 'd_nw_berit', at: ['again', 'intro'],
    options: [ask('sq.berit', 'Does the Row drink from the same water as everybody else?', 'sq_water', Q(ROW, 'sick'))],
    nodes: {
      sq_water: {
        text: `"One well, one pump, one Water." She does not need the book for it. "The mill hands drink it, the Ridge comes down for it with a yoke, I've drunk it for sixty-four years, and I can feel my feet, thank you; they're killing me." She taps the pen on the desk. "It isn't in the water. I've said it's in the water, because when I said I didn't know, two men went at each other with peaveys. Now they've got something to blame that can't be hit."`,
        again: `"Something to blame that can't be hit."`,
        effects: [{ learn: 'sq_same_water' }],
        options: [back()],
      },
    },
  },
  {
    tree: 'd_nw_cillian', at: ['again', 'intro'],
    options: [ask('sq.cillian', 'Is anybody sick up on the Ridge?', 'sq_ridge', Q(ROW, 'sick'))],
    nodes: {
      sq_ridge: {
        text: `"Us? No." He looks almost offended. "We burn our own slash. It's wet, and it smokes, and you can't see your hand in that bunkhouse, and nobody's feet have dropped off. Arvid won't have mill wood in the place. He says a man who can't keep himself warm on a hill covered in trees should take up knitting." He thinks. "Old Nygaard sends us a load every autumn anyway. We made a jetty out of it." He frowns. "You know, nothing's ever grown on that jetty. Not a weed."`,
        again: `"Not a weed."`,
        effects: [{ learn: 'sq_ridge_wood' }],
        options: [back()],
      },
    },
  },
  // ---- Penhallow's Last Tow, asked along the quay
  {
    tree: 'd_nw_bao', at: ['again', 'intro'],
    options: [
      ask('sq.bao.found', 'You found Jory Penhallow.', 'sq_found', Q(TOW)),
      ask('sq.bao.bread', '(Show him his own tally: bread, for six.)', 'sq_bread', ALL(Q(TOW), KN('sq_bread_known'))),
      ask('sq.bao.boards', 'Those board ends by your stove. Halvard Nygaard\'s?', 'sq_boards', ALL(H('quiet'), KN('sq_bao_boards'))),
    ],
    nodes: {
      sq_found: {
        text: `"At first light. Against the hulk's chain." He says it to a box of rivets. "I came down to see to the plank. Poor Jory. He'd had a drop, I suppose. Everybody falls off the plank once." He has told you that about the plank before, and he was smiling then. He sorts six rivets into a row, and looks at them, and quickly makes it five.`,
        again: `"Everybody falls off the plank once."`,
        effects: [{ learn: 'sq_bao_said' }],
        passives: [{ attr: 'senses', dc: 6, text: `His hands. There is a rope burn across his own left palm, two or three days old, with chandler's grease on it. It is a thing you get from hauling on a line that somebody else is hauling on harder.`, effects: [{ learn: 'sq_bao_hand' }] }],
        options: [back()],
      },
      sq_bread: {
        text: `Bao Tran reads his own handwriting for longer than it takes to read three lines. Then he goes to the shop door and looks both ways along the quay and pulls it to. "I'm a chandler," he says. "A man asks for bread, I sell him bread." He takes the pencil from behind one ear, and puts it behind the other, where there is one already. "If somebody were to walk into the campus hall," he tells the pencils, "the big one, round behind the machines, and if they weren't guild, and if they had the sense to cough first. I couldn't stop them. I'm fifty-seven years old."`,
        again: `"I couldn't stop them."`,
        effects: [{ learn: 'sq_hall_known' }, { xp: 40 }],
        options: [back()],
      },
      sq_boards: {
        text: `"Lovely, aren't they? Dry as bone. I've done the hulk's floor with them, and I've a stove that —" He stops, because of how you are looking at the stove. You tell him. It is quite a short thing to tell. Bao Tran looks down at his own two feet in their felt slippers, for some time. "I thought that was age," he says. Then he picks up the poker and rakes out the fire. "Did Halvard ask you to come?" You say that he meant to write. "Ah," says Bao. "Well. That's something. You came."`,
        again: `"I thought that was age."`,
        effects: [{ learn: 'sq_bao_told' }, { trust: { npc: 'npc_nw_14', by: 10 } }, { xp: 40 }],
        interject: [{ companion: TAMSIN, text: `"One told," Tamsin says to you outside. She holds the finger up in front of your face. It is not forgiveness, but it is arithmetic.`, effects: [A(TAMSIN, 5)] }],
        options: [back()],
      },
    },
    says: [
      { at: 'again', if: ALL(H('quiet'), KN('sq_bao_boards'), NOT(KN('sq_bao_told'))), text: `Bao is sitting down behind his counter, which he never used to do. "Rope?" he says. "You'll have to reach it down yourself. My feet have gone to sleep." There is a box of square board ends beside his stove, and the shop is beautifully warm.` },
      { at: 'again', if: F('sq_bao_shut'), text: `The shutters are up, with a green seal across them. Bao serves from the barrel outside, out of his pockets. "Rope?" he says. "I have a very short piece."` },
    ],
  },
  {
    tree: 'd_nw_magda', at: ['again', 'intro'],
    options: [ask('sq.magda', 'You couldn\'t stand Jory Penhallow.', 'sq_jory', Q(TOW))],
    nodes: {
      sq_jory: {
        text: `"Who told you that? I did, I suppose; I told everybody." She twists the wire. "He cut across my bow in the spring at the top of the Chute, in the pitch dark, with no lamp on her. I said, a tug with no lamp is carrying something or hiding something. He said, 'Magda, my love, I'm easing the boiler.' He called me his love for eleven years, and rammed me twice." She bites the wire through. "That rope of his parted on me the same week. Rotten. I reported it to Pryce. I've got the date. If you want to know who killed him, ask who saved the price of a hawser."`,
        again: `"I've got the date."`,
        effects: [{ learn: 'sq_magda_rope' }, { learn: 'sq_no_lamp' }],
        options: [back()],
      },
    },
  },
  {
    tree: 'd_nw_pryce', at: ['again', 'intro'],
    options: [
      ask('sq.pryce', 'I\'m asking how Jory Penhallow died.', 'sq_pay', Q(TOW)),
      { id: 'sq.pryce.hear', text: `I'm ready to say how he died. Call the other two.`, if: ALL(Q(TOW), F('sq_body_read')), effects: [{ event: 'dialogue', data: { tree: 'd_sq_verdict', name: 'The barge office' } }], exit: true, repeat: true },
    ],
    nodes: {
      sq_pay: {
        text: `"The custom of the river. Charming." He puts his pen exactly parallel to the edge of the desk. "Captain Penhallow was a valued employee with an unfortunate history of drink. The guild provides for the families of men who drown at their work. It does not provide for men who drown at their leisure. I say so only to be helpful." He turns a page. "I have also two men gone off the winch since Thursday. People will walk off, when they ought to work off. It is the same night. I am sure it is nothing. Come and tell me when you have decided."`,
        again: `"Come and tell me when you have decided."`,
        effects: [{ learn: 'sq_pension' }, { learn: 'sq_two_gone' }],
        options: [back()],
      },
    },
  },
  {
    tree: 'd_nw_emeka', at: ['again', 'free', 'intro'],
    options: [ask('sq.emeka', 'Who went off the winch on Thursday?', 'sq_thursday', Q(TOW))],
    nodes: {
      sq_thursday: {
        text: `He looks to see where Pryce is before he answers. "Nobody went anywhere." Then, with his mouth hardly moving: "You're the stranger. You're asking for Keren. So ask yourself what a man buys bread for. He used to come and stand there where you are, Jory, and complain about the weather to us. Every other week. He'd say 'it's a filthy night for a walk, lads,' and look at one of us. And I had one month to go, so I never looked back." He breathes. "I had one month to go for nine months."`,
        again: `"It's a filthy night for a walk, lads."`,
        effects: [{ learn: 'sq_emeka_said' }, { learn: 'sq_hall_known' }],
        options: [back('again', '(Leave it there.)')],
      },
    },
  },
  // ---- heard further on
  {
    tree: 'd_rc_nuno', says: [
      { at: 'again', if: ALL(F('nw_inquest'), F('sq_dube_away')), text: `Nuno Batista is winding a watch. It is a big steel river watch, and it is telling the right time. "A fellow paid for a berth with this," he says. "Tall. Ate like a horse and asked was there any honest work. It was stopped at ten past three when he gave it to me." He holds it to his ear. "I said to him, that's worth ten nights, not one. He said, keep it going, then. He said somebody ought to."` },
    ],
  },
];
