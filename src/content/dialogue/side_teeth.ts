import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Effect } from '../../engine/world/logic';
import { A, ASH, bye, ILYA, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ask, back, cost, F, go, has, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';

/**
 * A side quest of the Teeth, at Number Four: Till Sunday (the woman who has stopped the cage five times over a rope with
 * nothing wrong with it).
 */

const ROPE = 'q_tm_rope';
const R = (v: string) => F('tm_rope', v);

const end = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'tm_rope', value: v }, TEL('tm_rope', text), ...more];
const TURNED = end('turned', 'Gaspard Okoro said at the lamp board what he had said eighteen winters ago, and sixty people turned the winding rope end for end.',
  { news: { tag: 'tm_rope', text: 'Number Four stopped winding for four days and turned its rope by hand, all sixty of them, and their furnace man stood up and said why', valence: 18, size: 3, at: 'number_four' } }, { memory: { npc: 'npc_sq_13', tag: 'made_him_say_it', valence: 45, strength: 95 } }, { memory: { npc: 'npc_tm_04', tag: 'made_him_say_it', valence: 20, strength: 95 } });
const SWAPPED = end('swapped', 'You hung Number Four\'s bad rope on the bucket line and the bucket line\'s good one on the cage.',
  { news: { tag: 'tm_rope', text: 'don\'t stand under Number Four\'s buckets, they\'ve put the old winding rope on them', valence: -4, size: 2, at: 'east_halt' } }, { memory: { npc: 'npc_sq_13', tag: 'swapped_the_ropes', valence: 15, strength: 70 } });
const BOUGHT = end('bought', 'You bought Number Four a new winding rope, off the guild\'s own crane.',
  { news: { tag: 'tm_rope', text: 'somebody has paid four hundred and fifty Tolls for a rope for a pit they don\'t live at', valence: 14, size: 2, at: 'number_four' } }, { memory: { npc: 'npc_sq_13', tag: 'bought_the_rope', valence: 30, strength: 80 } });
const CUT = end('cut', 'You cut the winding rope at Number Four in the night, with the cage at the bottom and nobody in it, and said nothing.',
  { news: { tag: 'tm_rope', text: 'the rope-woman at Number Four cut her own rope to be proved right, and they have put her down the bucket line', valence: -12, size: 3, at: 'number_four' } }, { memory: { npc: 'npc_sq_13', tag: 'blamed_for_the_cut', valence: -20, strength: 95 } });

const d_sq_lubna: DialogueDef = {
  id: 'd_sq_lubna', owner: 'npc_sq_13',
  start: [{ if: F('tm_rope'), node: 'after' }, { if: F('sq_lubna_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `The cage is hanging in its gate with a chain across it and a card on the chain: STOPPED. L.S. A woman of about fifty is standing on an upturned crate beside it, running a rag down the winding rope, an inch at a time, with her eyes shut. A dozen men sit along the wall with their lamps lit and their arms folded. "Fifth time since the thaw," says one of them, to you, or to God. The rag snags. She opens her eyes, looks, moves her lips, and makes a chalk mark. "Four," she says. She has not turned round. "You're new. Good. Can you count? They tell me that I can't."`,
      again: `"Can you count?"`,
      effects: [{ set: 'sq_lubna_met' }],
      options: [ask('lubna.what', 'What are you counting?', 'what'), offer('lubna.five', 'Why did you stop it?', 'why', ROPE)],
    },
    again: {
      text: [
        { if: Q(ROPE, 'load'), text: `Lubna Sarkis has the bottom forty feet marked in red. She keeps going back to look at it, as you would with a tooth. "Now what do I do?" she says. She has never been believed as far as this before.` },
        { text: `Lubna Sarkis, on her crate, with her rag. "Mm? Mind the chalk."` },
      ],
      options: [
        ask('lubna.what2', 'What are you counting?', 'what', NOT({ seen: 'lubna.what' })),
        offer('lubna.why2', 'Why do you keep stopping it?', 'why', ROPE),
        ask('lubna.cascade', 'You\'ve seen one go.', 'cascade', ALL(Q(ROPE), KN('sq_rope_rule'))),
        ask('lubna.who', 'Somebody asked you to pass it. Who?', 'who', KN('sq_lubna_log')),
        { id: 'lubna.count', text: `Show me. I'll count with you.`, if: ALL(Q(ROPE, 'count'), NOT(KN('sq_rope_seen'))), next: 'up' },
        { id: 'lubna.below', text: `Where haven't you looked?`, if: ALL(Q(ROPE, 'count'), KN('sq_rope_sound'), NOT(KN('sq_rope_seen'))), next: 'below' },
        { id: 'lubna.now', text: `What will it take to put it right?`, if: Q(ROPE, 'load'), next: 'ways' },
        bye,
      ],
    },
    what: {
      text: `"Wires. It's six strands, nineteen wires to a strand, a hundred and fourteen all told, and they don't go all together. They go one at a time. You hear it at night sometimes: tick." She shows you the end of one, standing up out of the rope like a hair on a chin. "They snag the rag. So you go down it a foot at a time and count what snags. Four in a foot, you write it down. Six, you write it down and you don't sleep. Eight, and it's not a rope any more. It's just what everybody's standing under."`,
      again: `"It's what everybody's standing under."`,
      effects: [{ learn: 'sq_rope_rule' }],
      interject: [
        { companion: ILYA, text: `Ilya has taken his glove off to feel it. "Barrels go like that," he says. "Fine. Fine. Fine." He puts the glove on again. He looks at the woman on the crate with something like fellow feeling. "You keep a book?" "Every day," says Lubna. "Right," says Ilya.`, effects: [A(ILYA, 3)] },
        { companion: KES, text: `Kes has not come any nearer to the shaft than the doorway. "It's a rope," she says. "Over a hole. And you all just get in it. Obviously there's a camera, or a — no? There's a lady with a rag?"`, effects: [A(KES, 1)] },
      ],
      options: [back()],
    },
    why: {
      text: `"Because it's going to break." She says it as if she were telling you the time. One of the men along the wall groans aloud. "It's four in a foot," he says. "It's been four in a foot since the day she came. You said that it was going in March. You said it was going at the new moon." "It was four and three then," says Lubna Sarkis. "It's four and four now." "She has us up the ladders," the man says to you. "Four hundred feet, on rungs, in the wet, with a pick. Twice a week. There's nothing the matter with it!" She waits until he has done. "I can feel it," she says to you, quite low. "I run the cloth and it's fine, and I don't believe the cloth. I know what they think. I'd think it."`,
      again: `"I don't believe the cloth."`,
      options: [
        { id: 'lubna.take', text: `I'll look at it with you. If it's sound, you take that chain off.`, if: { quest: ROPE, status: 'none' }, effects: [{ quest: ROPE, start: true }], next: 'take' },
        back('again', 'Maybe they\'re right.'),
      ],
    },
    take: {
      text: `"And if it isn't sound?" says Lubna. Nobody along the wall has anything to say to that. She gets down off the crate and holds out the rag. She has the hands of somebody who has been pricked by wire every day for thirty years; they look as if they had been sewn. "It starts up there," she says, and points at the roof. "Are you all right with heights?"`,
      again: `"Are you all right with heights?"`,
      options: [go('up', 'I suppose we\'ll find out.')],
    },
    up: {
      text: `It takes the two of you until dark. You start on the headframe with the wind coming over the col and the whole bowl turning very slowly under your boots, and you go down it, foot by foot, with Ragna's drum paying out for you: rag, snag, count, chalk. Four. Three. Four. Four. Two. She does not say anything when you call them; she only writes. At the bottom, when your hands are bleeding in nine places, she adds it up twice. It is an old rope, and a tired one, and there is nothing the matter with it anywhere. She looks at that for a while. "Well," says Lubna Sarkis. Her face has gone perfectly smooth. "Then it's me."`,
      again: `"Then it's me."`,
      effects: [{ learn: 'sq_rope_sound' }, { time: 240 }],
      passives: [
        { skill: 'mechanics', dc: 45, label: 'the drum', text: `The drum in the winding house never emptied. When the cage is in its gate the last forty feet are still lapped on it, under everything else, and you did not go down those, and nor, by the look of the grease, has anybody.`, effects: [{ learn: 'sq_rope_lap' }] },
        { attr: 'senses', dc: 7, label: 'a small noise', text: `Somewhere behind the wall, in the winding house, where there is nobody standing under it: tick.`, effects: [{ learn: 'sq_rope_lap' }] },
      ],
      interject: [
        { companion: NINE, text: `"I have audited a great many inspectors," says Nine. "The careless ones find nothing. The frightened ones find something every day. I have met only two who found nothing, and were not reassured." It considers her. "One of them was correct."`, effects: [A(NINE, 3)] },
        { companion: TAMSIN, text: `"No," says Tamsin. "No, hang on. If it was her, she'd have found something. If you're making it up, you find it." She is chewing the end of her sleeve. "So where's she not looked?"`, effects: [A(TAMSIN, 3)] },
      ],
      options: [
        { id: 'lubna.up.below', text: `Is that all of it? All the rope there is?`, next: 'below' },
        { text: `(Let her sit down for a moment.)`, next: 'again' },
      ],
    },
    below: {
      text: `"That's all that there is with the cage down at the bottom level," says Lubna. And then she stops. You see it go across her face like a lamp being carried past a window. "It isn't at the bottom," she says. "The bottom's the old drive. They've gone below that. Since the thaw, since he pumped it. There's another forty feet." She has started walking. "It was made for that level. It's never been off the drum in fifteen winters: it'll have sat there, under the lap, in the damp, on the same bend. I only ever look at it with the cage at the gate." At the winding-house door she turns round. She is very pale, and she looks ten years younger. "Nobody's ever looked at it," says Lubna Sarkis. "They're standing on it now."`,
      again: `"Nobody's ever looked at it."`,
      options: [{ id: 'lubna.below.go', text: `(Send the cage down empty, to the lower level, and look at the last forty feet.)`, effects: [{ learn: 'sq_rope_seen' }, { xp: 60 }], next: 'seen' }],
    },
    seen: {
      text: `The drum gives up its last turns one at a time, and they come off black. You do not need the rag. Where the rope has lain on one bend for fifteen winters it is flat on one side, like a coin left on a rail, and all along the flat the wires have gone in rows, and stand up, and glitter. She puts her hand round it and calls the numbers out loud, for the men in the doorway. "Seven. Eight. Nine. Eleven." She does not sound frightened any more; you have never heard anyone so calm. "Eleven in a foot. There you are," says Lubna, to the rope. Behind you someone takes off his cap. "I came up on that," he says. "I came up on that at noon."`,
      again: `"Eleven in a foot. There you are."`,
      interject: [
        { companion: ASH, text: `"Sit down," says Ash to her. "You've been holding that up by yourself since the spring. Someone else can have an end of it." She does sit. She sits on the floor.`, effects: [A(ASH, 4)] },
        { companion: WREN, text: `"Fair," says Wren to the woman with the rag. It is not a word she throws about.`, effects: [A(WREN, 2)] },
        { companion: KES, text: `"That's what's been over my head," says Kes faintly. "The whole — I rode in that." She has sat down as well.`, effects: [A(KES, 2)] },
      ],
      options: [{ text: '(Think about how it went so fast.)', exit: true }],
    },
    cascade: {
      text: `"Yes," she says. The rag stops. "In the Skirts. Cascade had a goods hoist, eighteen winters ago; they'd let you ride it down off shift if the foreman wasn't looking, or if he was. I was the ropes. I was thirty. I'd had eight in a foot on the Thursday and I went to say so." She folds the rag in half, and in half again. "And I was told that there was a quota, and it was only three days, and he'd have a new one on it by Monday. He was very nice about it. He was a nice man. So I passed it." There is a small black book in her coat. She takes it out, and does not open it. "Eleven," says Lubna. "On the Saturday."`,
      again: `"Eleven. On the Saturday."`,
      effects: [{ learn: 'sq_lubna_log' }],
      interject: [
        { companion: KES, text: `"The Cascade hoist?" says Kes. She has dropped her voice. "There's a skipping rhyme. We did it on the stairs. 'Eleven went down and the rope came after.'" She has turned a very odd colour. "I never — obviously it was a thing that happened. I never thought there'd be a lady."`, effects: [A(KES, 5)] },
        { companion: ASH, text: `"Do you know their names?" says Ash. She opens the book then, and she does; and he stands beside her with his head bent and learns them, there and then, moving his lips, while a dozen men along a wall look at their boots.`, effects: [A(ASH, 5)] },
      ],
      options: [back('again', '(Give her back the rag.)')],
    },
    who: {
      text: [
        { if: KN('sq_till_sunday'), text: `She does not need to ask how you know. "He said the same words," says Lubna. "'It'll do till Sunday.' I was standing in the doorway with my rag. I'd come over that col two winters ago in the snow, and it was the first thing I ever heard him say here; it was about a barrow." She laughs a little. "He doesn't know me. I was thirty, and I'd hair. He walked out on that Saturday night, and he's built a furnace out of a river, and he's fed sixty people for fifteen years, and not one of them's ever had an arm switched off. What would I say it for?" The book goes back into her coat. "I just thought that I'd stay near the rope," she says.` },
        { text: `"No," says Lubna Sarkis. She has closed the book. "He's done a lot of good since. It wouldn't mend anything." She looks out of the cage-house door, across the yard, to where the smoke is going up from the furnace; and then she looks somewhere else, a little too quickly.` },
      ],
      again: `"What would I say it for?"`,
      effects: [{ learn: 'sq_lubna_who' }],
      options: [back()],
    },
    ways: {
      text: `"Turn it end for end," she says at once. She has evidently had it ready for years. "Take it off, all of it, and put it on again the other way about. Then the bad end's at the top, and I cut that off, and there's a good end on the cage. It's got ten years in it like that. But it's four hundred and sixty feet, and it's two and a half tons, and it's got to be walked. It'd take everyone at Four, four days, and no tin." She looks at her hands. "They'd not do that for me. They'd do it for him. Or there's the bucket line's; that's a younger rope, and it's the same lay. You could swap the two in a night. Tin doesn't mind what it hangs on." A pause. "People do ride down on it, though. And there's a new one on the guild's crane at Yard Nine, and it's four hundred and fifty Tolls."`,
      again: `"It'd take everyone at Four."`,
      effects: [{ learn: 'sq_rope_ways' }],
      options: [
        { id: 'lubna.swap', text: `Swap them. Tonight. The buckets can have the bad one.`, next: 'swap' },
        { id: 'lubna.buy', text: `(Put four hundred and fifty Tolls on the crate.)`, if: has(450), next: 'buy' },
        { id: 'lubna.cut', text: `(Say nothing. Think about where the bolt cutters are.)`, next: 'cut' },
        back('again', `Let me see what he'll do.`),
      ],
    },
    swap: {
      text: `"It'd hold buckets," Lubna says. You can see her working it out, and not wanting to be the one. "It's a quarter of the pull. It'd hold them for years, likely. I'd want to walk under it every week with my neck bent. And I'd want that board painted out, where it says 'Down, anybody'." She looks down the mountain, to where the line goes over the trees, and the track, and the end of somebody's washing. "There's a halt at the bottom of that," she says.`,
      again: `"There's a halt at the bottom of that."`,
      options: [
        { id: 'lubna.swap.do', text: `(Do it.)`, effects: [{ time: 480 }, ...SWAPPED], next: 'swapped' },
        back('ways', '(Think again.)'),
      ],
    },
    swapped: {
      text: `You do it in one night, with six of the face crew and a lamp on a pole, and the wind trying to take the whole lot off the mountain. By first light the cage is hanging on a rope with nothing in it that would snag a stocking, and out over the pines the buckets have begun to go round again, on the other one. They look just the same. The men are delighted with you. Not a day lost; not so much as a shift. "And who tells East Halt?" says Lubna. No one answers. They have all begun to look for their gloves. In the end it is she who paints the board, and she who goes down the track on foot, with the brush still in her hand. She comes back up at dusk with eighty Tolls for you from the crew. "I told the boy with the tins to move his stall," she says. "He wanted to know how far."`,
      again: `"He wanted to know how far."`,
      effects: [pay(80)],
      interject: [
        { companion: ODILE, text: `"You have moved a risk," says Odile, "from the people who own it, to some people who do not know that they have it. I could show you a building in Ninebridge that was put up with the commission on that." She watches a bucket go out over the trees. "It is not nothing, that she walked down and told them. I never knew it done."`, effects: [A(ODILE, 4)] },
        { companion: WREN, text: `"So it falls on somebody else," says Wren. She has nothing more to say about it, all the way down to the road, on which she walks well out from under the wire.`, effects: [A(WREN, -4)] },
        { companion: TAMSIN, text: `"You could have told them why," says Tamsin. "Up here, I mean. They still think that it was luck."`, effects: [A(TAMSIN, -3)] },
      ],
      options: [{ text: '(Go and get warm.)', exit: true }],
    },
    buy: {
      text: `She looks at the money as though it were a very large dog. "That's not Four's," says Lubna. You say it isn't. "You don't live here. You don't even ride in it, you've only been down the twice." She does not touch it. "What do you want for it?" It has plainly not crossed her mind that there might not be an answer to that, and she waits, quite patiently, with her rag, to hear.`,
      again: `"What do you want for it?"`,
      options: [
        { id: 'lubna.buy.do', text: `(Push it across.)`, effects: [cost(450), ...BOUGHT], next: 'bought' },
        back('ways', '(Pick it up again.)'),
      ],
    },
    bought: {
      text: `It comes up the bucket line on a drum, in grease and sacking, with the guild's mark on it, and she will not let anybody else take the wrapping off. She goes down the whole of it with a clean rag. It takes her nine hours. It does not snag once. When she has come to the end she stands there holding on to it, with an expression that you cannot read; and then she takes the black book out of her coat, and looks across at the furnace, and opens the door of the cage-house stove, and puts it in. "I kept that so there'd be one of us who hadn't forgotten," says Lubna. It burns slowly; it was a good book. "I don't think that I'm going to forget." Nobody at Four ever does find out how close it was. They are pleased with the new rope. They say it runs quieter.`,
      again: `It runs quieter.`,
      interject: [
        { companion: ASH, text: `"I've got them," says Ash to her quietly, when the stove door is shut. "The eleven. I'll do them with mine, mornings." She looks at him, and nods, and then for some reason she shakes his hand.`, effects: [A(ASH, 8)] },
        { companion: ODILE, text: `"You have bought him his silence," Odile remarks, "and he does not know that it was for sale. How very expensive you are, my dear." But she says it gently.`, effects: [A(ODILE, 3)] },
      ],
      options: [{ text: '(Leave her with it.)', exit: true }],
    },
    cut: {
      text: `The bolt cutters are where they always are, on a nail in the smelter. It would be simple. After the last wind, with the cage at the bottom and nobody in it: one good strand, then another, and a hundred and fourteen wires will do the rest. In the morning it would have broken, and they would all have seen that it could. Nobody would be hurt. Nobody would have to be asked anything. The one person who has been saying for months that the rope would go would be standing beside it, with a rag in her hand.`,
      again: `Nobody would have to be asked anything.`,
      passives: [{ attr: 'wits', dc: 6, text: `They will think it was her. You should be clear with yourself about that before you go and get the cutters.` }],
      options: [
        { id: 'lubna.cut.do', text: `(Do it tonight.)`, effects: [{ until: 2 }, ...CUT], next: 'cutdone' },
        back('ways', '(Don\'t.)'),
      ],
    },
    cutdone: {
      speaker: 'narrator',
      text: `It does not go like a rope. It goes like a gun; and then the whole length of it comes off the wheel, and goes down the shaft after the cage with a noise that you will hear for the rest of your life, and four hundred feet below there is a bang, and all the lamps come on. By morning somebody has found the end. It is a good clean end, for the first forty wires. They pass it round from hand to hand, and nobody says anything, and then one after the other they look at Lubna Sarkis. She has it in her fingers. She turns it to the light. She knows a cut wire when she sees one; and she lifts her head, and looks along the whole line of them to you. "I told you it would go," she says. That is all. They put her on the bucket line at noon, with her coat and a loaf. She does not say it to anyone else.`,
      again: `A good clean end, for the first forty wires.`,
      interject: [
        { companion: TAMSIN, text: `"She knew," says Tamsin. She is white. "She looked right at you. And she never — why didn't you say? You could have said it any time! She was standing there!" She does not walk with you for the rest of the day.`, effects: [A(TAMSIN, -12)] },
        { companion: ASH, text: `"Twice," is all that Ash says. "That's twice that she's carried it for somebody."`, effects: [A(ASH, -12)] },
        { companion: ILYA, text: `Ilya looks at you for as long as it takes to breathe out. "Clean shot," he says. It is not praise. "Wrong one."`, effects: [A(ILYA, -8)] },
        { companion: ODILE, text: `"Nobody hurt," says Odile. "Nobody asked. I congratulate you. It is exactly how I would have done it." She has gone to stand with her back to you.`, effects: [A(ODILE, -6)] },
      ],
      options: [{ text: '(Watch the bucket go out over the trees.)', exit: true }],
    },
    after: {
      text: [
        { if: R('turned'), text: `"Two," says Lubna Sarkis. "Two. One. Two." She is on her crate. There is somebody else on another crate beside her, a girl of about fourteen from the face crew, with a rag of her own and her eyes shut. "She snagged one that I'd missed," says Lubna, "on Tuesday." She has slept. It makes her look like quite a different person. "They stand and wait for me now, of a morning. They take their caps off. I wish that they wouldn't."` },
        { if: R('swapped'), text: `She has a crick in her neck. "I've walked it," she says. "Top to bottom, looking up. Five in a foot, over the cutting." She rubs it. "It's only tin," says Lubna, as if she had been saying it to herself all the way back.` },
        { if: R('bought'), text: `"It doesn't talk," says Lubna. She lays her palm on the new rope as you would on a horse. "I come in at five and do it all the same. Not one. I don't know what to do with my mornings." She has washed the rag.` },
        { text: `The crate is there, and the chalk. There is a man on it with a rag, doing it as she did, but fast, because it is cold.` },
      ],
      again: `Lubna Sarkis, with her hand on the rope.`,
      options: [bye],
    },
  },
};

const d_sq_emrys: DialogueDef = {
  id: 'd_sq_emrys', owner: 'npc_sq_14',
  start: [{ if: F('tm_rope'), node: 'after' }, { if: Q(ROPE, 'load'), node: 'asked' }, { node: 'hi' }],
  nodes: {
    hi: {
      text: `The eldest of the face crew has his back against the cage-house wall, and his boots off, and is wringing out a sock. "Emrys Vance," he says. "Thirty years under. I've come up those ladders twice this week with a pick down my trousers." He puts the sock back on wet. "She's a good hand. I'd not hear a word said. But there's nothing wrong with that rope, and I'm fifty-eight."`,
      again: `"And I'm fifty-eight," says Emrys.`,
      options: [leave],
    },
    asked: {
      text: `He is standing in the winding-house door with his cap in his hand. He has not taken his eyes off the flat place in the rope. "Fifteen winters it sat like that," says Emrys Vance. "And it goes in one spring." It is not quite a question. He looks at his boots, and he looks at the others. They look at theirs.`,
      again: `"And it goes in one spring."`,
      options: [
        {
          id: 'emrys.what', text: `What's different since the thaw?`,
          check: { skill: 'speech', dc: 45, mods: [{ if: KN('sq_cage_floor'), dc: -40, why: 'you have looked under the floor of the cage' }, { if: { skill: 'mechanics', gte: 45 }, dc: -15, why: 'you can tell him what weight it would take' }, { if: KN('sq_lubna_log'), dc: -10, why: 'you tell him about Cascade' }] },
          effects: [{ learn: 'sq_double' }, { xp: 40 }], next: 'double', fail: 'asked_no',
        },
        { text: '(Leave them to look at their boots.)', exit: true },
      ],
    },
    asked_no: { text: `"The damp," says Emrys, too quickly. Someone else says that it'll be the damp. They are all agreed about the damp. A young one at the back has gone scarlet to the ears; and as you go by he says, without moving his lips, "Look under the floor of the cage."`, again: `They are all agreed about the damp.`, effects: [{ learn: 'sq_cage_hint' }], options: [{ text: '(Go and look.)', exit: true }] },
    double: {
      text: `"It's men or it's tin," says Emrys Vance. "That's the rule. You send your tub up, and you wait, and it comes down, and then you go up. It's twenty minutes." He turns his cap round by the brim. "You do ten hours in the lower level. You're wet to the neck. You can hear it going up without you. Twenty minutes." No one is looking at anybody. "So since the thaw we've been laying the bars under the floor and riding on top of them. All ten of us, and half a ton. There's no harm in it, we said. It's only four in a foot. She'd say if there was anything." He has to stop. "Every time she had us on the ladders, we'd come down the next day and put in extra. To make it up."`,
      again: `"It's twenty minutes," says Emrys.`,
      effects: [{ learn: 'sq_double' }],
      interject: [
        { companion: ILYA, text: `"I've done that," Ilya says. They all turn round to look at him. "Not a cage. A watch. Twenty minutes." He does not add anything, and it is some time before anybody breathes.`, effects: [A(ILYA, 6)] },
        { companion: ODILE, text: `"It is always the twenty minutes," says Odile. "I have seen a bank go down for less. No one ever does it for the money, you know. They only want to go home."`, effects: [A(ODILE, 3)] },
        { companion: NINE, text: `"The rule was known, the reason was known, and the inspector was in daily attendance," says Nine. "I find no defect in the system. I note that it was cold."`, effects: [A(NINE, 4)] },
      ],
      options: [go('double2', 'Does Gaspard know?')],
    },
    double2: {
      text: `"God, no." He is really shocked. "He'd have our hides. He made the rule. He's never said why, either; you'd think that he'd killed somebody." He laughs, and hears it, and leaves off. "I'll tell him," says Emrys. "I'll tell her first. It's her I'd sooner face him than." He gets as far as the door, and stands there with his hand on it, a big old man in wet socks, for a very long time.`,
      again: `"You'd think he'd killed somebody."`,
      options: [{ text: '(Leave him to find his way through it.)', exit: true }],
    },
    after: {
      text: [
        { if: R('turned'), text: `Emrys Vance is sitting on the bottom rung of the ladder with his lamp out, waiting. The cage has gone up with the tin. "Nineteen minutes," he says. "We sing, now. It's terrible." He pats the rung. "Sit down. It isn't as long as I thought."` },
        { if: R('cut'), text: `"I'd not have believed it of her," says Emrys Vance. He is splicing, badly. "I keep looking at it. She'd have cut it cleaner. She'd have been ashamed of a cut like that." He raises his eyes to you, and goes on looking for rather a long time. "Well," says Emrys. "You'd be on your way."` },
        { text: `"Runs lovely," says Emrys Vance. He has got his socks dry. "You could put a piano in there, and the lot of us on top." He sees your face. "I'm only saying that you could," says Emrys.` },
      ],
      again: `Emrys, by the cage.`,
      options: [leave],
    },
  },
};

export const TEETH_SIDE_DIALOGUES: DialogueDef[] = [d_sq_lubna, d_sq_emrys];

export const TEETH_LAYS: Lay[] = [
  {
    tree: 'd_tm_cage', at: ['cage'],
    options: [ask('sq.cage.floor', '(Look under the boards of the cage\'s floor.)', 'sq_floor', ALL(Q(ROPE), NOT(KN('sq_double'))))],
    nodes: {
      sq_floor: {
        text: `The floor of the cage is deal planks, and three of them are cleaner at the edges than the rest. They lift out. Underneath, on the iron, where there ought to be nothing but a good deal of air, there are tin bars, side by side and end to end, as neat as sardines. You count to fifty and stop. That is half a ton, before anybody gets in. Someone has laid a folded sack along the edge of the boards, so that they should not rattle.`,
        again: `Tin bars, as neat as sardines.`,
        effects: [{ learn: 'sq_cage_floor' }],
        options: [{ text: '(Put the boards back as they were.)', next: 'cage' }],
      },
    },
  },
  {
    tree: 'd_tm_gaspard', at: ['again', 'intro'],
    options: [
      ask('sq.gaspard', 'The winding rope\'s eleven in a foot, at the bottom end.', 'sq_rope', Q(ROPE, 'load')),
      ask('sq.gaspard.said', 'You\'ve said that before. Cascade, eighteen winters ago.', 'sq_said', ALL(Q(ROPE, 'load'), KN('sq_till_sunday'), KN('sq_lubna_log'))),
    ],
    nodes: {
      sq_rope: {
        text: `He has a mould full and cannot stop. "Eleven?" says Gaspard Okoro over his shoulder. "Is that bad? What's she had before, four?" You tell him what is bad. He tips, and it hisses, and he sets the ladle down, and wipes his face with the inside of his arm. He looks tired to death. "Right. Well. The bucket goes Saturday, and there's flour on that; and if I've no tin on it then there isn't. It'd be, what? A week, to do it properly?" He is reaching for the next mould. "It'll do till Sunday," says Gaspard.`,
        again: `"It'll do till Sunday."`,
        effects: [{ learn: 'sq_till_sunday' }],
        passives: [{ attr: 'wits', dc: 5, text: `He has heard himself. It takes about a second. The ladle does not move, and a skin is forming on the metal; and he is looking at the furnace wall as if somebody were standing in front of it.` }],
        options: [back('again', '(Go and find Lubna.)'), { text: '(Say nothing. Wait.)', next: 'sq_wait' }],
      },
      sq_wait: {
        text: `"Don't look at me like that," he says. You were not looking at him like anything. He picks up the ladle, and the metal in it has gone hard. "Who is she?" says Gaspard Okoro, not to you. "The rope-woman. Lubna. What's her other name? Where did she say that she was from?" But he does not go to ask her. He begins to scrape out the ladle, very thoroughly, with his back to you.`,
        again: `He scrapes out the ladle.`,
        options: [{ text: '(Leave him.)', exit: true }],
      },
      sq_said: {
        text: `It is very hot in the smelter, and he is shivering. "Eleven," says Gaspard. You do not think that he means wires. "I was twenty-seven. I'd a white hat. They had a board up with our number on it, and a red light if we fell behind." He holds his burned arm in his other hand. "There was a girl who did the ropes. She came up to me on the Thursday with a book. And I said —" He cannot say it. He has said it to you not an hour ago, about flour. "I went to work on the Monday, and the light was green," says Gaspard Okoro. "They'd put it back to green for us. Out of respect. So I walked out, and I kept on walking until there was snow on it. I never told them here. Not one of them. They think that I'm a good man who's bad-tempered about a cage."`,
        again: `"They'd put it back to green for us."`,
        interject: [
          { companion: ASH, text: `"Eleven years I fed people who thought I'd always been a man who fed people," says Ash. He has lowered himself on to a crate of tin. "I kept waiting to be found out. It's a poor way to rest." Gaspard looks at him. "What did you do?" "I said it," says Ash. "It didn't get any smaller. But I could put it down to eat."`, effects: [A(ASH, 8)] },
          { companion: KES, text: `"I've got one," says Kes suddenly. Her voice comes out too high. "A light. In my — I could see it all the time, down the side. Green was good. You'd do anything. You wouldn't even think that it was you." She wraps both her arms round herself. "You were twenty-seven. Obviously you said it."`, effects: [A(KES, 7)] },
        ],
        options: [
          {
            id: 'sq.gaspard.say', text: `She's standing over there with a rag in her hand. She's known you for two winters. Go and say it.`,
            check: { skill: 'speech', dc: 60, mods: [{ if: KN('sq_lubna_who'), dc: -20, why: 'you know why she never told' }, { if: KN('sq_double'), dc: -20, why: 'his own crew broke the rule because he never told them the reason' }, { if: { seen: 'lubna.cascade' }, dc: -10, why: 'you have heard it from her' }] },
            next: 'sq_board', fail: 'sq_no',
          },
          back('again', '(Not now.)'),
        ],
      },
      sq_no: {
        text: `"I can't," he says. "I'll stop the cage. I'll buy a rope. I'll go down and turn the damned thing by myself." He is a big man, and he has got himself into the corner between the furnace and the wall. "Not that. They'd never —" The door is open. In it, with her rag, stands Lubna Sarkis. There is no telling how long she has been there. "You had a white hat," she says to him, "and I'd hair." Neither of them moves. "I should have said no to you," Lubna says. "I've been wanting to tell you. I had the book in my hand. I should have just said no."`,
        again: `"I should have just said no."`,
        options: [go('sq_board', '(Get out of the doorway, so that they can both get through it.)')],
      },
      sq_board: {
        text: `He rings for the lamp meeting himself, at noon, when nobody has ever rung it, and they all come running, because they think that somebody is dead. He gets up on Lubna's crate. "This is the ropes," says Gaspard, "and she's right, and I'm going to tell you why there's a rule." He tells them: the hat, the light, the book, the Saturday. He says it badly, and he leaves nothing out. When he comes to 'it'll do till Sunday', there is a sort of sigh, all through the yard, as if sixty people had put something down. Nobody speaks. Then a big old man in wet socks steps out from the wall, and takes off his cap. "We've been riding on the tin," says Emrys Vance. "Since the thaw. All of us." And you see the two men look at one another; and Lubna Sarkis, between them, holding up a rag, says, "Well? It wants walking. I'll need everyone who's got two arms, and Tova can tell me who hasn't."`,
        again: `"I'll need everyone who's got two arms."`,
        effects: [{ time: 720 }, ...TURNED],
        interject: [
          { companion: TAMSIN, text: `"That's all you have to do," Tamsin says. She is watching them pour out through the gate. She looks as though somebody had shown her a conjuring trick, and then how it was done. "You just get up on a box and say it. And they don't — nobody shouted. She could have done that. She could have said it any day for ninety years."`, effects: [A(TAMSIN, 6)] },
        ],
        options: [go('sq_walk', '(Take hold of the rope.)')],
      },
      sq_walk: {
        text: `You will remember it as the longest animal in the world. It lies down the track, and round the spoil heaps, and back; and every ten feet of it there is somebody with a sack on his shoulder: the furnace man, the trapper, a boy of twelve, a woman whose arm was taken out in the spring, taking it on the other side. Lubna walks up and down calling the step. Every third pace someone sits down in the snow. There is no tin that week, and on Saturday the bucket goes down empty, and comes up, for some reason, with flour in it. On the fourth evening she cuts off the bad end with a saw, forty feet, and it falls in the mud and lies there. Then she shuts her eyes, and puts the rag round what is left. The whole of Number Four stands and listens to it not snag. "Two," says Lubna. "Two!" The noise they make brings snow down off the headframe. Gaspard finds you afterwards, and gives you a hundred and forty Tolls, and a short bit of flattened wire rope, for a paperweight. "To keep where you can see it," he says.`,
        again: `Sixty people, listening to it not snag.`,
        effects: [pay(140), { give: 'k_sq_wire' }],
        interject: [
          { companion: ILYA, text: `Ilya walked at number six, behind a child, and took the child's weight as well and did not mention it. He is counting under his breath, still. "They keep step," he says. "Nobody told them to."`, effects: [A(ILYA, 4)] },
          { companion: WREN, text: `Wren has a raw shoulder, on the side with the brand. She has not let anyone look at it. "I had an end," says Wren. She sounds as if she were trying the word out. "The girl had an end."`, effects: [A(WREN, 7)] },
        ],
        options: [{ text: '(Go and find some of that flour.)', exit: true }],
      },
    },
    says: [
      { at: 'again', if: R('turned'), text: `There is something chalked over the furnace mouth, where he has to look at it: SUNDAY, with a line through it. Gaspard Okoro is teaching a boy to pour. "I tell them why, now," he says. "Everything. It takes all bloody day." He looks as if he has been ill, and is getting over it.` },
      { at: 'again', if: R('cut'), text: `"Eighteen years," says Gaspard Okoro. He is not pouring anything. "I'd a girl come to me once and tell me that a rope would go. And I'd another, and I put her on the bucket line." He rubs his arm. "I never even asked her where she'd learned it."` },
    ],
  },
  {
    tree: 'd_tm_bucket', says: [
      { at: 'day', if: R('swapped'), text: `The bucket line's top station: a wheel the size of a cart, a cable going out over the edge of the bowl and down the mountain in a long sag, and buckets coming round on it one by one, half full. The board has been painted out, and painted in again, in a hand that you know. DOWN — TIN. And smaller, below that: YOU, IF YOU MUST. ASK L.S. HOW MANY IN A FOOT.` },
    ],
  },
  {
    tree: 'd_rc_kofi', says: [
      { at: 'stall', if: R('swapped'), text: `Kofi has moved his stall. He has moved it a good forty yards along the platform, pyramid and all, and he keeps looking up. "It's fine," he says. "A lady came and told me it's fine. She told me to count the wires if I heard one." He looks up again. "Tins?" says Kofi.` },
      { at: 'stall', if: R('cut'), text: `There is a woman sitting on the end of Kofi's crates, with a rag, wiping down his tins one by one with her eyes shut. "She came in a bucket," says Kofi in a whisper. "She doesn't say anything. She found the one with the hole." Lubna Sarkis opens her eyes, and sees who it is, and shuts them. "Tell him three in a foot," she says presently. "Whoever's doing it. Tell him to go slow."` },
      { at: 'stall', if: R('turned'), text: `"They sent the buckets down empty!" says Kofi. "For a whole week! So Imani put flour in one anyway, and then everybody did, and then somebody put a cat in." He rearranges the pyramid. "They sent us a bar each. Every house. It says SUNDAY on it, crossed out. Nobody knows why."` },
    ],
  },
  // Spindle is a long way from anywhere: how the road's second half hears of it
  {
    tree: 'd_rc_nuno', at: ['again', 'intro'],
    options: [ask('sq.nuno.road', 'What do you hear from up the road?', 'sq_road')],
    nodes: {
      sq_road: {
        text: `"From the glass? They're up at Spindle, still, the pickers. You go out past Dry Wells till it shines. I'd one in on Tuesday with no eyebrows, spending like a lord." He leans over the counter. "He'll have it that there's a wall in the old school up there that gives out hot pies. To children. If they ask it nicely." Nuno Batista polishes a glass that is quite clean already. "I've been thirty years behind a bar," he says, "and I've heard them all, and I've never heard that one."`,
        again: `"A wall that gives out hot pies."`,
        effects: [{ learn: 'loc_spindle' }],
        options: [back()],
      },
    },
  },
  {
    tree: 'd_hs_notice', at: ['wall'],
    options: [ask('sq.wall.recovery', '(Read the one with the closed eye at its head.)', 'sq_recovery', NOT(F('an_keep')))],
    nodes: {
      sq_recovery: {
        text: `RECOVERY OF PROPERTY. It is typed, and quite new. WANTED FOR RETURN TO STOCK: ONE BORDER UNIT, LIGHT PATTERN, No. 0417-L, STRAYED, AND BELIEVED KEPT AS A PET BY A GLASS-PICKER AT SPINDLE, IN THE ASHLANDS, EAST OF DRY WELLS. AN ASSESSOR HAS BEEN SENT. Beneath it, in pencil, somebody has written: Good dog.`,
        again: `Good dog.`,
        effects: [{ learn: 'loc_spindle' }],
        options: [{ text: '(Leave it.)', next: 'wall' }],
      },
    },
  },
];
