import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Effect } from '../../engine/world/logic';
import { A, ASH, bye, ILYA, IN, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, cost, F, go, has, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';

/**
 * Two side quests of the Drowned Shore: Port Ellery's Bell (Gull Stilts: the tide-boat's master wants a drowned bell hung
 * where the swell can ring it) and Goodnight, Tray Nine (the Rigs: a girl who hears a list of names twice a night).
 */

const BELL = 'q_ds_bell', EAR = 'q_ds_ear';
const B = (v: string) => F('ds_bell', v);
const E = (v: string) => F('ds_ear', v);
const BY = (v: string) => F('sq_bell_by', v);

// ---------------------------------------------------------------- Gull Stilts: Port Ellery's Bell

const bellEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'ds_bell', value: v }, TEL('ds_bell', text), ...more];
const NEWS_BELL: Effect = { news: { tag: 'ds_bell', text: 'there is a bell on the Jesty\'s roof, out of drowned Ellery, and the swell rings it, and boats come home by it in the fog', valence: 16, size: 2, at: 'hamlet_shore' } };
const KEPT = bellEnd('kept', 'I kept Mele Tui\'s secret: the tide boat\'s master steers by a bell because she cannot see.',
  NEWS_BELL, { memory: { npc: 'npc_ds_08', tag: 'kept_her_secret', valence: 35, strength: 85 } });
const SHARED = bellEnd('two', 'I put two people on one tiller: Corrie Straker steers the tide boat in clear weather, and Mele Tui in fog.',
  NEWS_BELL, { memory: { npc: 'npc_ds_08', tag: 'two_on_a_tiller', valence: 40, strength: 90 } });
const WRITTEN = bellEnd('book', 'I told Oona Brack that Mele Tui is blind, and the Book took her tiller away.',
  NEWS_BELL, { memory: { npc: 'npc_ds_08', tag: 'told_the_book', valence: -35, strength: 90 } });

const LIFTS = ANY(KN('sq_bell_boats'), KN('sq_bell_drums'), has(180));

const d_sq_corrie: DialogueDef = {
  id: 'd_sq_corrie', owner: 'npc_sq_06',
  start: [{ if: F('ds_bell'), node: 'after' }, { if: F('sq_corrie_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `A long-legged girl of about seventeen, all elbows, is on the jetty's end by the tide boat with a half-whipped rope's end stuck in her belt. She watches you walk the length of the planks. "Third board from the lamp's rotten," she calls out, and you step over it. "Mele says that to everybody," she adds, for some reason. "I just say it first."`,
      again: `Corrie, whipping a rope's end.`,
      effects: [{ set: 'sq_corrie_met' }],
      options: [ask('corrie.who', 'You work the boat?', 'who'), back('again', 'I didn\'t see it.')],
    },
    again: {
      text: [
        { if: ALL(Q(BELL), KN('sq_mele_blind')), text: `Corrie looks at your face, and her hands stop. "You were on the six o'clock," she says. "So you know."` },
        { text: `"Third board from the lamp," says Corrie, not looking up.` },
      ],
      options: [
        ask('corrie.who2', 'You work the boat?', 'who', NOT({ seen: 'corrie.who' })),
        ask('corrie.bell', 'Why does Mele want that bell?', 'bell', Q(BELL)),
        ask('corrie.port', 'You keep telling her where things are.', 'port', ALL(Q(BELL), ANY(KN('sq_corrie_calls'), KN('sq_mele_blind')))),
        ask('corrie.steer', 'Could you take the boat up the delta by yourself?', 'steer', ALL(Q(BELL), KN('sq_mele_blind'))),
        bye,
      ],
    },
    who: {
      text: `"Corrie Straker. I'm the ropes." She bites off the twine. "Five years. She found me on the city stairs with a bucket, selling eels that weren't eels. She said, 'Can you tie a bowline?' and I said yes, and I couldn't, and I had her best line round the pier and off down the river by dinner time." She grins at the rope. "She never shouted. She says the water does the shouting. Now I do all the ropes, and the fares, and I call the marks for her. Bit to port, Mele. Lady with a pram, Mele. It's a sort of joke we have."`,
      again: `"It's a sort of joke we have."`,
      effects: [{ learn: 'sq_corrie_calls' }],
      options: [back()],
    },
    bell: {
      text: `"For the fog." It comes out very fast. "Five boats on that roof this season. Two men drowned. It's for the fog, everybody knows that." She picks up the rope's end she has just finished, and starts to whip it again. "She asked them for a bell the year before last, too, at the court. There weren't any boats on the roof that year. They laughed at her." Then, crossly: "You'd better ask her. I only do the ropes."`,
      again: `"I only do the ropes."`,
      effects: [{ learn: 'sq_bell_before' }],
      options: [back()],
    },
    port: {
      text: `She does not say anything for a bit. The boat lifts and settles under her feet. "It started with the posts," says Corrie. "Two winters ago. She took the paint off one. She laughed about it. Then she stopped going out on the ebb when the sun was low. Then one day I'd cut my hair, all of it, with the net shears, and I sat there all the way to the city waiting for her to say something, and at Carrick's Water she said, 'You're quiet, have you a cold?'" She wipes her nose on her wrist. "So I started calling the marks. I made it a joke so that she could laugh at it. We've never said. Two years. I think she thinks I don't know that she knows I do."`,
      again: `"We've never said."`,
      effects: [{ learn: 'sq_mele_blind' }, { learn: 'sq_corrie_told' }],
      interject: [
        { companion: ILYA, text: `Ilya is looking along the jetty at the boat, and the woman in it. "She knows it's me," he says. "Every time. Before I say. I thought it was the boots." He thinks about it. "I had a dog that went blind. He'd stand downwind of a thing and look straight at it. He was right more than I was."`, effects: [A(ILYA, 2)] },
        { companion: TAMSIN, text: `"You should say," Tamsin tells her. "One of you should just say it. It's horrible when everyone's being careful at you, you can feel them doing it." Corrie looks at her boots. "It's not horrible," she says. "It's the nicest anyone's ever been to me. It's only that it's going to kill us."`, effects: [A(TAMSIN, 2)] },
      ],
      options: [back()],
    },
    steer: {
      text: `"In the light? Yes." She does not have to think, so she has thought about it a good deal. "I know every post. I've been saying them out loud for two years, haven't I? In the fog, no. In the fog I'm just a girl shouting. She goes quiet, and puts her head over, and she knows where it is, all of it, the whole bay, like it was her own kitchen. I'd put us on the roof." She picks at the whipping. "She'd never give me the tiller, though. She'd have to say why."`,
      again: `"She'd have to say why."`,
      effects: [{ learn: 'sq_corrie_steers' }],
      options: [back()],
    },
    after: {
      text: [
        { if: B('two'), text: `Corrie Straker has her sleeves rolled and a face of terrible seriousness, and Mele is behind her with nothing to do, enjoying it. "Lady with a pram," Mele remarks to the sky. "WHERE?" shouts Corrie. "There's no lady," says Mele, much pleased. "I was only seeing whether you were awake."` },
        { if: B('book'), text: `Corrie Straker steers the tide boat. She does it well, and does not talk. Mele Tui goes amidships among the passengers these days, facing backwards. "I didn't ask for it," Corrie says to you, low, taking your line. "Tell her I didn't ask for it. She won't let me say it."` },
        { text: `"I sing out bit to port, and she's done it already," says Corrie. From out among the posts, on the wind, comes the bell. "She's not hit one since," she adds, under her breath. "Not one." She touches the wood of the jetty when she says it.` },
      ],
      again: `Corrie, and the tide boat.`,
      options: [bye],
    },
  },
};

const d_sq_bell: DialogueDef = {
  id: 'd_sq_bell', owner: 'narrator',
  start: [{ if: F('ds_bell'), node: 'after' }, { if: F('sq_bell_up'), node: 'ringing' }, { node: 'ridge' }],
  nodes: {
    ridge: { text: `The highest place on the Jesty: a brick stack on the drowned hotel's ridge, with an iron bracket on it that used to hold up the letter M. It is the last dry thing between the Stilts and the open bay. You could hang something heavy here, and the swell coming under the roof would never let it be quiet.`, again: `A brick stack, and an iron bracket.`, options: [leave] },
    ringing: { text: `Port Ellery's bell, on the Jesty's bracket. It is green to the shoulder and bright where the ropes went. The swell goes under the roof, and the roof breathes, and the bell says so: not a peal, only the one low note, over and over, never twice at the same distance. Round the rim it says I CALL THE ONES STILL OUT.`, again: `I CALL THE ONES STILL OUT.`, options: [leave] },
    after: { text: `Port Ellery's bell on the Jesty, ringing whenever the sea likes. Somebody has painted a white ring on the brick at the height of a hand, and there are finger-marks in it. Round the rim it says I CALL THE ONES STILL OUT.`, again: `I CALL THE ONES STILL OUT.`, options: [leave] },
  },
};

/** The lift, told from the tide boat, and what comes of it: opened from Mele's tree. */
const d_sq_lift: DialogueDef = {
  id: 'd_sq_lift', owner: 'narrator',
  start: [
    { if: ALL(F('sq_bell_up'), KN('sq_page_seven')), node: 'talk' }, { if: F('sq_bell_up'), node: 'six' },
    { if: BY('tide'), node: 'lift_tide' }, { if: BY('drums'), node: 'lift_drums' }, { node: 'lift_barge' },
  ],
  nodes: {
    lift_tide: {
      text: `Dead low water, half past four in the morning, the bay like a plate. Fourteen boats in a ring over the custom house, every one the Stilts own, gunwale to gunwale, with twelve lines going straight down between them into the green. The divers have been at it since two. "Now make them short," says Mele Tui, "and tie them off, and sit down." They tie them off. Nobody does anything. Somebody passes a flask. "What are we waiting for?" a child asks; and Mele says, "The moon."`,
      again: `Fourteen boats, and nobody doing anything.`,
      options: [go('lift_tide2', '(Wait for it.)')],
    },
    lift_tide2: {
      text: `It comes in as it always does, with no fuss at all. The boats go down by the bow, all fourteen, bowing toward the middle like people round a grave. The ropes sing. A plank goes somewhere like a shot and nobody moves. The water is an inch from Hassan's gunwale and he is looking at it with great interest. Then far down something lets go of something, with a sound you feel in your teeth, and fourteen boats sit up all at once and everybody in them falls over; and under you, turning slowly, coming up out of the high street of a town that nobody living has ever walked in, there is a shape like a great dark flower.`,
      again: `Fourteen boats, sitting up.`,
      interject: [
        { companion: ILYA, text: `Ilya has not fallen over. He has one hand on the rope and his face turned down toward the water. "Three tons," he says. "Nobody lifted it." It is as near to wonder as you have ever heard him go.`, effects: [A(ILYA, 3)] },
        { companion: ASH, text: `"They all sat still for it," says Ash. "Did you see? You'd think that the lifting would be the hard thing." He has wet boots and is smiling like a boy. "It's keeping your hands in your lap."`, effects: [A(ASH, 3)] },
        { companion: WREN, text: `"Nobody was in charge," says Wren. She sounds as if somebody had shown her a card trick. "She said sit down, and they sat down, and it came up."`, effects: [A(WREN, 3)] },
      ],
      options: [go('hang', '(Tow it to the Jesty.)')],
    },
    lift_drums: {
      text: `Hum's launch comes in through the Gut at slack water with forty empty drums lashed behind it like a string of ducks, and all along Low Row people come out to look, and nobody shouts. That is the first thing. The second is Sun-hee Park going over the side from a Stilts boat, with Ade on the pump for her, and Ade counting. They chain the drums on empty, down in the dark, and then Leila Farouk opens a valve and sends Hum's breath down a hose. "Forty years we've been putting stuff into this bay," she shouts over the compressor.`,
      again: `Forty drums, like a string of ducks.`,
      options: [go('lift_drums2', '(Watch the water.)')],
    },
    lift_drums2: {
      text: `For a long time there are only bubbles. Then a drum pops up by itself, and there is a groan from both sides, and then the sea goes white in a patch as big as a house, and thirty-nine of them come up at once with a noise like a goods train, and in the middle, hung by its crown and shedding ninety years of mud down its own shoulders, the bell. It tilts. It rings: once, of its own accord, choked with weed. An old man on Low Row takes his hat off. Beside him somebody in a Hum jersey is thumping him on the back, and neither of them has noticed yet.`,
      again: `Thirty-nine drums, and a bell.`,
      interject: [
        { companion: KES, text: `"Obviously that shouldn't have worked," Kes says, soaked to the waist, lit up like a board. "The load's all wrong. She did it on the back of a seed packet." She means Leila. She has spent the whole of it with her head inside the compressor.`, effects: [A(KES, 4)] },
        { companion: ASH, text: `"That's two peoples on one rope," says Ash. "I've ordered men to dig together that wouldn't have done it for me. Nobody ordered that."`, effects: [A(ASH, 3)] },
      ],
      options: [go('hang', '(Tow it to the Jesty.)')],
    },
    lift_barge: {
      text: `The salvage barge comes down from the city on the morning ebb: a crane, a boiler, and four men in oilskins who do not give their names. They are very good. A diver goes down with a wire, and in the time it takes to drink a cup of tea the bell is hanging in the air, streaming, turning, with weed on it. It takes forty minutes. Then they put the wire down again. "The bell's yours," says the bargemaster. "The rest is the usual." The usual, it turns out, is the custom house's lead, and the copper off its dome, and the brass off its doors, and to get at it they pull the roof off with the crane.`,
      again: `"The rest is the usual."`,
      interject: [
        { companion: ODILE, text: `"One should always ask what the usual is," Odile says, watching a hundred years of somebody's front steps come up in a net. "I speak as one who used to be it."`, effects: [A(ODILE, 1)] },
        { companion: WREN, text: `Wren watches the Stilts' own divers watching. "That was next winter's gleaning," she says. "All of it. Four men and a cup of tea."`, effects: [A(WREN, -3)] },
      ],
      options: [go('hang', '(Tow it to the Jesty.)')],
    },
    hang: {
      text: `It takes until dark to get it up on to the ridge. Corrie does the ropes. When the last wedge is in, and everyone has got their fingers out of the way, there is a silence with a good deal of sea in it. Then a swell comes under the Jesty, a slow one, from a long way out. The whole roof lifts about an inch. And it speaks. It is far lower than you expected; you hear it with your ribs. Somebody has scraped the rim clean, and Mele Tui goes round it with her fingertips, all the way, though there are four lamps on it and she could read it from where she is. "I call," she says slowly. "The ones. Still out."`,
      again: `You hear it with your ribs.`,
      effects: [{ set: 'sq_bell_up' }, { xp: 80 }],
      passives: [{ attr: 'senses', dc: 6, text: `She read it with her fingers. You are standing beside her, holding a lamp, and she has not once asked you to bring it nearer.`, effects: [{ learn: 'sq_mele_fingers' }] }],
      options: [{ id: 'bell.tryher', text: `(Mele has got hold of your sleeve. "Come out and try her," she says.)`, next: 'six' }],
    },
    six: {
      text: `So you are on the tide boat when the fog comes in: you, and Corrie on the ropes, and an old man with a goose. It comes the way it does here, from underneath. In five minutes you cannot see the goose. Mele shuts the outboard off. "Now hush," she says to everybody. You sit in white wool with the water ticking on the planks and think of brick. And there it is, low, off to the left: and again; and Mele leans on the tiller and lets out a breath like somebody taking off a tight pair of boots. "There's the Jesty," she says. "There's Lean, with Ewan's gas making that whistle. There's the Greta's hull. She's talking to herself. Oh, listen to it. It's all there."`,
      again: `White wool, and the water ticking.`,
      options: [go('six2', '(Hold on to the gunwale.)')],
    },
    six2: {
      text: `She takes you in between the posts as if she were threading a needle. You see each one arrive out of the wool, a yard off, black, dripping, and pass. The fog thins at the Landing and all at once there are lamps. "Bit to port, Mele," says Corrie. "I know," says Mele. And in the light of four good lamps she ships the tiller, stands up, puts out her hand for the jetty post, and misses it. She misses by a foot. She finds it the second time by patting the air. The old man is seeing to his goose. Corrie is looking at you. Mele has gone quite still, with her palm flat on the post. "Well," says Mele Tui, to nobody. "You'll have noticed that."`,
      again: `"You'll have noticed that."`,
      effects: [{ learn: 'sq_mele_blind' }],
      interject: [
        { companion: NINE, text: `"I had noticed it on the first day," says Nine. "I did not remark on it. There is a reason, which is not creditable." It lowers its voice, a thing you did not know that it could do. "My left lens has been unserviceable for forty years. I ought to have entered it in the log on the day. Clause 6: an officer reports his own defect. Each morning I have found some cause to leave it until the evening. I should be obliged if you would not make me the one to say what must be done about her."`, effects: [A(NINE, 6), { learn: 'sq_nine_lens' }] },
        { companion: ILYA, text: `"What do you see of me?" Ilya asks her. It is just the question nobody else would have asked. Mele turns her head and considers him from the side, like a bird. "Something tall," she says, "that stands still. I like it that you stand still." Ilya nods. "Right," he says. "That's me."`, effects: [A(ILYA, 6)] },
        { companion: TAMSIN, text: `Tamsin has got her hand out before anybody, and then she stops, and puts it behind her back, and waits until Mele has found the post for herself. You have known her since you were five years old and you know exactly what that cost.`, effects: [A(TAMSIN, 3)] },
      ],
      options: [go('talk', '(Sit down on the jetty with her.)')],
    },
    talk: {
      text: `Corrie takes the goose and the old man a tactful distance away. "It's the middle that goes first," Mele says. "Like a thumb on a picture. I can see you're there if I look at your ear." She turns her face to the bay, where the bell is. "Twenty-six years I've had this boat. Page seven of Oona's Book: a boat goes to the eyes that can steer her. It's a good page. A man called Fonoti had the tide boat before me, and he couldn't see his own bow, and he was too proud to say, and he drowned six. I was the one that got to the plank." She rubs her knees. "I thought, if I could only have a bell. Then I'd be as good as I ever was. And I am. You were there. And I'm as big a liar as Fonoti was. You were there for that too."`,
      again: `"Like a thumb on a picture."`,
      effects: [{ learn: 'sq_page_seven' }],
      options: [
        { id: 'bell.kept', text: `I noticed you didn't touch a single post. (Say nothing to anyone.)`, if: NOT(F('ds_bell')), effects: KEPT, next: 'kept' },
        {
          id: 'bell.two', text: `In clear weather you're blind and she isn't. In fog it's the other way about. That's one good pilot between you.`, if: NOT(F('ds_bell')),
          check: { skill: 'speech', dc: 55, mods: [
            { if: KN('sq_corrie_steers'), dc: -20, why: 'Corrie has told you that she could do it' }, { if: KN('sq_corrie_told'), dc: -10, why: 'you know how long Corrie has been calling the marks' }, { if: { skill: 'survival', gte: 45 }, dc: -5, why: 'you know what fog is' }, { if: IN(ILYA), dc: -5, why: 'Ilya, whose dog was right more often than he was' },
          ] }, effects: SHARED, next: 'two', fail: 'two_no',
        },
        { id: 'bell.book', text: `(Tell Oona Brack. Six people drowned the last time.)`, if: NOT(F('ds_bell')), effects: WRITTEN, next: 'book' },
        { text: `(Sit there a bit longer.)`, next: 'talk2' },
      ],
    },
    talk2: {
      text: `You sit. The bell goes, and goes, and stops as if it had thought of something, and goes. "It's not the dark I mind," says Mele, after a while. "I'll tell you what it is. People take your arm. They take it off you, your own arm, like a parcel." She sniffs. "Well? You'd better say something. I can't see what your face is doing."`,
      again: `"I can't see what your face is doing."`,
      options: [back('talk', '(Say something, then.)')],
    },
    two_no: {
      text: `"Between us." Mele laughs, not very well. "She's seventeen. She'd be sick on her boots." You try to say it another way, and it comes out as though you were being kind to her, and she hears that, and takes her elbow in out of your reach. "That's a nice thought," says Mele Tui. "Who'd tell the girl, though, eh? You?" You realise that you have no idea what the girl would say to it.`,
      again: `"Who'd tell the girl?"`,
      options: [back('talk', '(Let it lie.)'), { text: `(Go and ask the girl. Come back to this.)`, exit: true }],
    },
    kept: {
      text: `She thinks about that. The corner of her mouth goes. "I didn't, did I?" says Mele. "Not one." She finds your hand, first go, and gives it one hard shake, like a man closing on a horse. "I'll make you a promise, then. The day I hit something, I'll walk up on to the Greta by myself and say it to the Book. Just that first something." She means it. You both listen to what is wrong with it. Then she puts a purse in your hand that has twenty-six years of fares in the seams, and will not be argued with, and calls out, "Corrie! Is that goose paid for?"`,
      again: `"Is that goose paid for?"`,
      effects: [pay(120)],
      interject: [
        { companion: NINE, text: `"A defect known, and not entered," says Nine, some way down the jetty. "There are now two of us who are party to it. Three, with the goose." It walks on. "I find that I am relieved. I find that that is what concerns me."`, effects: [A(NINE, 4)] },
        { companion: WREN, text: `"The girl'd have kept quiet too," says Wren. Then: "The girl'd have got off that boat at the next stop, though, and walked."`, effects: [A(WREN, 2)] },
      ],
      options: [{ text: '(Leave them bickering about the goose.)', exit: true }],
    },
    two: {
      text: `Mele opens her mouth to laugh. She shuts it. You can see her take the thing and look at it from the side, as she looks at everything. "She calls the marks," she says. "I thought she did it to be funny. I thought, that child will never grow up." Nobody says anything. She turns her head toward the rope that has been getting quieter and quieter at the far end of the jetty. "Corrie Straker. How long have you known?" There is a long pause, out of the dark. "Since I cut my hair," says a small voice. "What hair?" says Mele; and then, "Oh, you daft, wicked — come here. Come here. Let me see what you've done to it," and she puts up both her hands.`,
      again: `"Let me see what you've done to it."`,
      interject: [
        { companion: TAMSIN, text: `Tamsin has to go and look at the tide table for a while. "It's very interesting," she says thickly. "They've got it all worked out for the whole year."`, effects: [A(TAMSIN, 6)] },
        { companion: ASH, text: `"There," says Ash quietly. "Two years it took the pair of them to carry that forty feet."`, effects: [A(ASH, 4)] },
        { companion: NINE, text: `"The Concordance makes no provision for a post held by two officers, each defective," says Nine. It has watched the whole of it with its good lens. "I shall draft one. I believe that I shall declare an interest."`, effects: [A(NINE, 8)] },
      ],
      options: [go('two_after', '(Go with them to the Greta.)')],
    },
    two_after: {
      text: `Oona Brack hears it at the chart table with the pen in her hand, all of it, the posts and the hair and the bell. Mele says it herself, standing up. "Page seven," says Oona. "A boat goes to the eyes that can steer her." She looks for a good while at the two of them, the old one staring hard at her ear. "Fonoti was my mother's cousin," she remarks. Then she dips the pen, and writes one word, small, over the top of her mother's hand, and turns the Book so that you can see. 'A boat goes to the eyes, or ears, that can steer her.' "It wants two of you aboard," says Oona, "and if I see that boat go out with one, I'll have the pair of you on the Steps." She pays you out of the court's box, for the bell, and blows on the ink.`,
      again: `The eyes, or ears.`,
      effects: [pay(130)],
      options: [{ text: '(Leave the ink to dry.)', exit: true }],
    },
    book: {
      text: `You do not have to say much. Oona Brack puts the pen down at the second sentence. "I wondered why she'd stopped looking at me," she says. "I thought I'd offended her." She finds page seven without hurrying. They send for Mele, and she comes up the ramp by herself, with one hand on the rail, and stands where the court sees her; and when Oona reads it out she nods at the right place, as you nod along to a tune. "That's fair," says Mele Tui. "That's what it's for. I'd have done the same to Fonoti, if I'd had the sense." She takes the tiller-pin out of her pocket and holds it out, a foot to the left of where Oona is.`,
      again: `The tiller-pin, a foot to the left.`,
      interject: [
        { companion: TAMSIN, text: `"She was going to say," says Tamsin. "You could've made her say it. You went round her." She will not walk beside you.`, effects: [A(TAMSIN, -7)] },
        { companion: ILYA, text: `"Six people," says Ilya. "It was the right shot." A few steps on, he says, "I don't always like them," and does not say which.`, effects: [A(ILYA, -1)] },
        { companion: NINE, text: `"The entry is proper," says Nine. "An officer who will not report a defect must be reported." It has stopped at the foot of the ramp. "Counsel. The left lens. It has been dark for forty years. You will want to make a note of that, too. You are evidently the person to whom one says it."`, effects: [A(NINE, 2)] },
      ],
      options: [go('book_after', '(Somebody has to take the pin.)')],
    },
    book_after: {
      text: `It is Corrie who takes it. The Book gives Mele a seat on the boat for her life, free, with a cushion, and has it written in. Oona pays you for the bell out of the court's box and does not look as if she enjoyed any of the day. As you go down the ramp the swell comes in, and out on the Jesty the thing you raised says its one word. Mele stops, with somebody's hand under her elbow. "Hark at it," she says. "Clear as clear. I could take her in by that with a sack on my head." Nobody knows what to say to her. The hand under her elbow gives it a little pat.`,
      again: `A little pat.`,
      effects: [pay(130)],
      options: [{ text: '(Go down to the water.)', exit: true }],
    },
  },
};

// ---------------------------------------------------------------- the Rigs: Goodnight, Tray Nine

const earEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'ds_ear', value: v }, TEL('ds_ear', text), ...more];
const DARK = earEnd('dark', 'I had both wires cut in Ondine Weir\'s ear: she can hear the sea, and not the names.',
  { memory: { npc: 'npc_sq_07', tag: 'cut_both', valence: 15, strength: 70 } });
const TURNED = earEnd('turned', 'I left Ondine Weir listening to the Concern\'s own roll, with nobody able to listen back.',
  { news: { tag: 'ds_ear', text: 'somebody out at sea has the pay office\'s own list, every night, and writes it down', valence: 8, size: 1, at: 'rigs' } }, { memory: { npc: 'npc_sq_07', tag: 'kept_the_names', valence: 40, strength: 90 } });
const RETURNED = earEnd('returned', 'I sent the Concern back its ear, off a deaf child, for a hundred and fifty Tolls.',
  { memory: { npc: 'npc_sq_07', tag: 'sent_it_back', valence: -10, strength: 80 } });

const EWAN_HERE = NOT(F('ds_ewan_dead'));

const d_sq_ondine: DialogueDef = {
  id: 'd_sq_ondine', owner: 'npc_sq_07',
  start: [{ if: F('ds_ear'), node: 'after' }, { if: ALL(Q(EAR), KN('sq_finch_found'), NOT(F('sq_finch_told'))), node: 'news' }, { if: F('sq_ondine_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `Under the great lamp a girl of twelve stands with chalk on her chin and her head tipped over, like somebody listening at a door. Behind her left ear, where the hair is cut short round it, there is a thing like a grey limpet, with a closed eye stamped in it. "Shh," she says, without opening her own. Her lips move. "...tray nine. Fit." She writes something down. Then she sees you and goes scarlet. "Sorry! It's the names. You mustn't miss the start or you don't know where you are."`,
      again: `"Shh. It's the names."`,
      effects: [{ set: 'sq_ondine_met' }],
      options: [ask('ondine.names', 'What names?', 'names'), back('again', 'I didn\'t hear anything.')],
    },
    again: {
      text: [
        { if: ALL(Q(EAR), F('sq_finch_told')), text: `Ondine has her hand over the grey thing behind her ear, as you would cover a candle. "Leila says it's got two halves," she says. "Ewan won't talk about it. He just keeps making me soup."` },
        { if: Q(EAR), text: `"Fenn, D.," Ondine says to the slate. "Flood, R. There ought to be somebody in the middle." She looks up. "Did you find him?"` },
        { text: `Ondine, chalk on her chin. "They're on in a bit," she says.` },
      ],
      options: [
        ask('ondine.names2', 'What names do you hear?', 'names', NOT({ seen: 'ondine.names' })),
        ask('ondine.ear', 'What is that, behind your ear?', 'ear'),
        offer('ondine.finch', 'You look worried.', 'finch', EAR, ANY({ seen: 'ondine.names' }, { seen: 'ondine.names2' })),
        ask('ondine.home', 'Do you live up here?', 'home'),
        { text: 'About those two halves.', if: ALL(Q(EAR), F('sq_finch_told'), KN('sq_ear_sends')), next: 'halves' },
        bye,
      ],
    },
    names: {
      text: `"Ten to six in the morning and ten to six at night. It's a lady. She's ever so calm." The girl sits up, folds her hands, and does it for you, in a level, pleasant, slightly nasal voice that is not her own. "'Four one one, seven nine. Ames, B. Tray six. Fit. Four one one, eight three. Azeez, L. Tray two. Unfit. Docked.'" She stops. "There's a hundred and sixty-four of them. I know them all. I know who's been poorly. When she's done I say goodnight." She glances at you sideways. "I know that they can't hear me. Ewan says they can't. I don't see that it does any harm."`,
      again: `"When she's done, I say goodnight."`,
      interject: [
        { companion: KES, text: `Kes has put her tool roll down on the deck very slowly. "Do that again," she says. "Do Azeez." The girl does Azeez. All the colour has gone out of Kes's face; it has gone the grey of old solder. "That's me," she says. "That isn't like me. That's me. They sat me in a cupboard when I was seventeen with a lamp and a list. Every name there is, front ends and back ends, and the numbers nought to nine, so a machine could stick them together. It took two days. They gave me an orange." The girl is staring at her with her mouth open. "You're the goodnight lady," says Ondine. "Obviously," Kes says, and has to go outside.`, effects: [A(KES, 5), { learn: 'sq_kes_voice' }] },
        { companion: NINE, text: `"A muster," says Nine. "I have called some thousands. It is customary for those who are called to answer, and for the officer to hear them." It inclines its head to the girl. "Yours appears to be the first reply that this one has had."`, effects: [A(NINE, 3)] },
      ],
      options: [ask('ondine.ear2', 'And how do you hear her?', 'ear', NOT({ seen: 'ondine.ear' })), back()],
    },
    ear: {
      text: `"It's my ear." She turns her head to let you look, with some pride. "I had the spots when I was four and everything went out. Like when you put a lid on. Then the winter before last Ewan went to the city with a case of gin and came back with this, and a man came with him who had a drill." She taps it. "First thing I heard was Hum. I thought it was me. I thought, that's what I sound like! And then I heard Ewan. He was crying, he makes a noise like the pump." She thinks. "And then at ten to six I heard Ames, B."`,
      again: `"I thought it was me."`,
      effects: [{ learn: 'sq_ear_bought' }],
      options: [back()],
    },
    home: {
      text: `"I'm crew," says Ondine Weir. "I'm Lamp." It is plainly a rank. "My mum was on the stills, and she got burned. Ewan was only supposed to have me till the launch went, but there was fog." She shrugs. "That's eight years. He's not my dad. He says that he's not anybody's dad, he's a disgrace. He does my fractions." She looks past you at the lens, the great slow gold of it. "If he's had a drop I do the lamp. I've never told anyone that. He does it mostly."`,
      again: `"I'm Lamp."`,
      options: [back()],
    },
    finch: {
      text: `She hugs the slate. "There's one who's the same as me. 'Finch, A. Tray nine.' He's eleven. She says how old, if they're under twelve; it's so they get the milk. He was eleven when I was eleven. He's been unfit twice, and he had a cough at New Year, and I've said goodnight to him five hundred and something times. And nineteen days ago she said Fenn, and then she said Flood." You wait. "You go Fenn, Finch, Flood," says Ondine. "She went Fenn, Flood. She didn't say unfit. She didn't say deceased, she does say that, she says it just the same. There was just a place where he goes and he wasn't in it." Her chin is going. "Ewan says perhaps he's gone somewhere nice."`,
      again: `"You go Fenn, Finch, Flood."`,
      options: [
        { id: 'ondine.take', text: `I'll find out where he's gone.`, if: { quest: EAR, status: 'none' }, effects: [{ quest: EAR, start: true }], next: 'take' },
        back('again', '(Say nothing yet.)'),
      ],
    },
    take: {
      text: `"Would you? Really?" She has gone pink again. "I'd go, only I'm not allowed off Lean unless it's flat calm." She rubs a corner of the slate clean and draws you a map of what she knows, and it is not a map of anywhere. It is a building made of voices: trays along the bottom, one to twelve; something called Belt; something called Face; a Doctor Lisle; a counter where the milk is. In the middle of tray nine she has drawn a small person with his arms up. "I don't know what he looks like," says Ondine. "I had to guess."`,
      again: `"I had to guess."`,
      passives: [{ if: ANY(KN('loc_skirts'), F('hs_rosa_met'), F('hs_pim_met')), label: 'you have been there', text: `You have been there. You have stood on that slope in the coal dust. It is the Skirts, at Two-Twelve, under the Concern's hill.`, effects: [{ learn: 'sq_ear_skirts' }] }],
      options: [{ text: '(Keep the drawing in your head.)', exit: true }],
    },
    news: {
      text: `She sees you come up the ladder, and she puts the slate face down on the floor, the way you would if you did not want it to hear. "Is he dead?" says Ondine.`,
      again: `"Is he dead?"`,
      options: [go('news2', `He had his birthday.`)],
    },
    news2: {
      text: `You tell her. Under-twelves are on the morning list and they pick slate off the belt. When you are twelve you go on the other list, with the men, and that one is read at four in the morning, by the same lady. "So he's there?" says Ondine. "He's just on a different — he's there?" You tell her he has a lamp of his own now, and that his boots don't reach the floor when he sits down. You tell her what he asked. She stops breathing to listen. "'What time?'" she repeats. "He said, what time?" You give her the piece of coal. She turns it over, and there is the fern in it, every leaf. For a long while she does not say anything at all. "It's ten to six," she whispers. "Tell him it's ten to six."`,
      again: `"Tell him it's ten to six."`,
      effects: [{ set: 'sq_finch_told' }, { take: 'k_sq_fern' }, { xp: 80 }],
      interject: [
        { companion: KES, text: `Kes crouches down, so as to be the same height. "My mother was four o'clock," she says. "You go down and it's dark, you come up and it's dark. She said that you get to like the lamps." She clears her throat. Then, in the calm voice, the nasal one, the one from the cupboard, she says: "'Finch, A. Fit.'" Ondine puts both arms round her neck. You did not know that Kes Oyelaran could be hugged; nor, by the look of it, did she.`, effects: [A(KES, 8)] },
        { companion: TAMSIN, text: `"He got promoted," Tamsin says on the ladder, going down, in a tight voice. "He's twelve, and he's down a mine, and that was the good news. That was us bringing her the good news."`, effects: [A(TAMSIN, 3)] },
        { companion: WREN, text: `"Four o'clock list," says Wren. "Men's list." She has a look you have seen on her at the block. "At least on the block they looked at your teeth. They had to come and look at you."`, effects: [A(WREN, 2)] },
      ],
      options: [go('twelve', '(Let her have a minute.)')],
    },
    twelve: {
      text: `"I'm twelve in a fortnight," says Ondine after a time, working it out. "If I lived there I'd be on it too." She has got the fern held against the grey thing behind her ear, as though it might have something to say. "Leila told me it's got two halves," she says. "I asked her, and she went and shouted at Ewan. What did she shout at him for?"`,
      again: `"What did she shout at him for?"`,
      options: [{ text: '(Go and find out what she shouted.)', exit: true, if: NOT(KN('sq_ear_sends')) }, { text: `I know what the other half does.`, next: 'halves', if: KN('sq_ear_sends') }],
    },
    halves: {
      text: `You tell her, because it is her head. One half hears the names. The other half tells the hill where she is, all day and all night, and that a dead man's ear is still switched on; and the hill has written to ask for it back. She listens to that with the whole of her face. "It's somebody's," says Ondine. "It was somebody's ear." Then: "Do they know about Lamp? Do they know about Ewan?" You say: they know a number, and that it is at sea. She thinks for a while, with her tongue between her teeth, exactly as she does her fractions. "What can you do to it?" she asks. "You say all of them, and I'll listen."`,
      again: `"You say all of them, and I'll listen."`,
      options: [
        { id: 'ondine.dark', text: `Leila can cut both wires. You'd hear us, and the gulls, and Hum. Not the names, ever again.`, effects: DARK, next: 'dark' },
        {
          id: 'ondine.turned', text: `(Open it up yourself, and cut only the half that talks.)`,
          check: { skill: 'science', dc: 60, mods: [
            { if: IN(KES), dc: -35, why: 'Kes, who has turned one of these round before, on herself' }, { if: KN('sq_ear_plan'), dc: -15, why: 'Leila has drawn you which wire is which' }, { if: { skill: 'medicine', gte: 50 }, dc: -5, why: 'steady hands near a skull' }, { if: { skill: 'mechanics', gte: 50 }, dc: -10, why: 'you know small work' },
          ] }, effects: TURNED, next: 'turned', fail: 'turned_no',
        },
        { id: 'ondine.returned', text: `Give it back to them. They'd have no reason to look for you. But everything would go out again.`, effects: RETURNED, next: 'returned' },
        { text: `Think about it. I'll come back.`, exit: true },
      ],
    },
    turned_no: {
      text: `You have the back off it, and she is holding very still with her eyes screwed shut and her hand in Leila's. There are two wires. They are the same wire. You put the tip of the iron to one and Ondine says "Ow," and then, "It's gone all — it's shouting —" and Leila has your wrist. "No," says Leila Farouk. "Not like that. Not by guessing. I can take them both out clean, because I don't have to know which one's which." The noise stops. The girl opens one eye. "I'm all right," she says. "Do you want another go?" You find that you do not.`,
      again: `"Not by guessing."`,
      options: [back('halves', '(Put the back on it again.)')],
    },
    dark: {
      text: `She asks if it can be after ten to six. So you all sit there in the gold light, Leila with her iron in the gas flame, and Ewan if he can be made to sit, and a hundred and sixty-three people you will never meet go by in a child's moving lips. She says goodnight to them by name. It takes some time. Then she says, "And Finch, A.," and tips her head over, and shuts her eyes, and Leila does it: one, two. Two tiny sparks. The girl listens. The sea is going in and out of Lean's legs. "Oh," says Ondine, in rather a small voice. "Isn't it roomy."`,
      again: `"Isn't it roomy."`,
      interject: [
        { companion: KES, text: `Kes stood at the rail for the whole of it with her back turned. "Good," she says. "Nobody ought to have me in their head." Then, after a bit: "Nobody ever said goodnight to me before, though. That was a new one."`, effects: [A(KES, 2)] },
        { companion: ASH, text: `"She'll say them anyway," says Ash. "I'd put money on it. You can stop hearing a name. It's a different thing to stop having it."`, effects: [A(ASH, 2)] },
      ],
      options: [go('ear_paid', '(Leave them the quiet.)')],
    },
    turned: {
      text: `There are two wires, and they are the same wire, unless you know that the one that talks is a little warmer. It is: a hair's breadth. You touch the iron to it. A spark no bigger than a grain of salt goes up between you and is gone; and somewhere on a hill a hundred miles off, a small light that has been out at sea for two years goes out too, and a clerk writes LOST. Ondine has not moved. Her lips have. "...'Flood, R.'," she murmurs. "'Tray three. Fit.'" She opens her eyes, enormous. "She's still there! They're all still there! And they don't know?" No, you say. "I'm a spy," says Ondine Weir, with the deepest satisfaction of her life.`,
      again: `"I'm a spy."`,
      interject: [
        { companion: KES, text: `"You want the four o'clock as well," says Kes, "and I'll tell you what to listen for. She says fit for the ones who are dead. If Bell's still drawing their ration. You write down every fit and send it up to the Lodge at Two-Twelve, and they'll count heads." She has hold of the slate and she's talking too fast. "I read them that. In the cupboard. I said fit four hundred times. It'd be nice if it — obviously it'd be nice if that were some use to somebody."`, effects: [A(KES, 12), { learn: 'sq_ear_lodge' }] },
        { companion: NINE, text: `"A registrar," Nine observes, "twelve years of age, in a lighthouse, without instruction. The Precinct employed ninety." It considers her slate. "Your sevens are a credit to you," it says, and Ondine looks at them.`, effects: [A(NINE, 4)] },
      ],
      options: [go('turned_after', 'Then you\'d better write it down for somebody.')],
    },
    turned_after: {
      text: `You tell her about the Lodge at Two-Twelve, and what a list is worth to people who are never shown it: who has been marked unfit and docked and did not know it; who is dead, and still, according to the lady, drawing milk. She starts a clean slate there and then. Every tanker that goes up to the Line will have a packet for a bar called the Lampblack, in with the invoices. "I'll need chalk," Ondine says. "I'll need a lot of chalk." Then she looks to see where Ewan has got to, and lowers her voice. "I'll still say goodnight, though. Spies can, can't they? If they do it quietly?"`,
      again: `"I'll need a lot of chalk."`,
      effects: [{ learn: 'sq_ear_lodge' }],
      options: [go('ear_paid', 'They can.')],
    },
    returned: {
      text: `She wants to know if it will hurt, and you say not much, and that is so. She wants to know if she can hear something first. So Ewan Tulloch, or somebody, goes round the platform, and one by one they come up the ladder to Lean, forty people who work for a living, and say a thing to her, whatever they can think of. Mostly it is "Hello, Lamp." Hamid Farouk says his whole name, and his father's. Leila says, "I'm going to teach you to weld." At ten to six she says goodnight to them all, and to Finch, A.; and then she takes your hand and puts it up to the grey thing herself.`,
      again: `"Hello, Lamp."`,
      options: [go('returned2', '(Do it.)')],
    },
    returned2: {
      text: `It comes away with a click. Her face goes smooth, like water when the wind drops. She watches your mouth, and Leila's, and the sea. Then she picks up the slate, and writes on it, and holds it out, and it is in very large letters because she knows that grown-ups are upset by things. IT'S ALL RIGHT. I KNOW THEM ALL BY HEART. The unit goes up on the tanker with a docket. The money comes back by return: a hundred and fifty Tolls, and a form to say that the matter is closed. You give it to the lamp. It buys a great deal of chalk.`,
      again: `I KNOW THEM ALL BY HEART.`,
      interject: [
        { companion: KES, text: `"They'll wipe it and fit it to somebody else," says Kes, "by the weekend." She is watching the tanker go. She does not say it to hurt you, that you can tell. "Whoever gets it'll hear me at ten to six and think that it's in their own head. Obviously. That's what it's for."`, effects: [A(KES, -6)] },
        { companion: TAMSIN, text: `"She let us," says Tamsin. "She was being good about it. She was being good so that we'd feel better, I know that face, I've done that face." She rubs her own arm, where the needles used to go.`, effects: [A(TAMSIN, -4)] },
        { companion: ASH, text: `Ash has asked the girl for the slate. He writes a name on it, badly, and holds it up for her. She reads it, and nods, and writes it down underneath, with the others. He has never told you who that was.`, effects: [A(ASH, 3)] },
      ],
      options: [{ text: '(Climb down.)', exit: true }],
    },
    ear_paid: {
      text: [
        { if: EWAN_HERE, text: `Ewan Tulloch comes down the ladder after you. He has shaved, in places. He holds out a bag that chinks, and it is the hundred and ten he had by, he says, for the man with the drill, in case the thing ever stopped; and he has not had a drop since you came, he says, and then he says, well, one. "I bought it off a fellow behind Carrick's fish stairs," says Ewan. "He'd a box of them. I never asked him whose." He looks up at the gold light going round. "She's never asked me either. She will, though, won't she? One of these days."` },
        { text: `At the foot of the ladder Leila Farouk gives you a bag that chinks. "The crew's," she says. "A hundred and ten. It was to get the thing mended, if it ever stopped." She looks up at the gold light going round. "Nobody ever asked where he got it from. She will. One of these days she'll ask."` },
      ],
      again: `The gold light, going round.`,
      effects: [pay(110)],
      options: [{ text: '(Take it. Go down to the boat.)', exit: true }],
    },
    after: {
      text: [
        { if: E('turned'), text: `Forty slates are stacked along the wall of the lamp room, both sides full, with a date on each. "I'm busy," says Ondine importantly. "I've got the four o'clocks as well now. I set the lamp by them." She turns one round for you to read. FINCH, A. FACE, LEVEL TWO. FIT. "And the Lodge sent back that he is," she says. "They went and looked. They said his ears stick out."` },
        { if: E('returned'), text: `Ondine has a welder\'s mask pushed up on her forehead and a new burn in each sleeve, and there is a bracket in the lamp room that was not there before. She feels your boots through the floor, and waves at you with a glove that is still smoking in a way that would worry anybody. On the wall behind her in neat chalk, a hundred and sixty-four of them: Ames, B. Azeez, L. There is no gap between Fenn and Flood. She has put him back in.` },
        { text: `"Listen," says Ondine, and you listen: wind, gulls, the great lens ticking round on its rollers. "That one's a kittiwake. That one's the other kittiwake." Her slate has birds on it now, in columns. At the bottom of it, small, as if it had got there by itself, is written ten to six.` },
      ],
      again: `Ondine, on Lean.`,
      options: [bye],
    },
  },
};

export const SHORE_SIDE_DIALOGUES: DialogueDef[] = [d_sq_corrie, d_sq_bell, d_sq_lift, d_sq_ondine];


export const SHORE_LAYS: Lay[] = [
  // ---- the bell
  {
    tree: 'd_ds_mele', at: ['again', 'intro'],
    options: [
      offer('sq.mele', 'What are you listening for?', 'sq_listen', BELL),
      ask('sq.mele.when', 'Five boats on that roof. Why did nobody raise it before?', 'sq_before', Q(BELL, 'down')),
      { id: 'sq.mele.lift', text: `I've found a way to bring the bell up.`, if: ALL(Q(BELL, 'down'), LIFTS, KN('sq_bell_seen')), next: 'sq_ways' },
      { id: 'sq.mele.jetty', text: `(Sit down on the jetty with her again.)`, if: ALL(Q(BELL), F('sq_bell_up'), KN('sq_page_seven')), effects: [{ event: 'dialogue', data: { tree: 'd_sq_lift', name: 'Mele Tui' } }], exit: true, repeat: true },
      { id: 'sq.mele.six', text: `(Go out with her, and try the bell.)`, if: ALL(Q(BELL), F('sq_bell_up'), NOT(KN('sq_page_seven'))), effects: [{ event: 'dialogue', data: { tree: 'd_sq_lift', name: 'The tide boat' } }], exit: true, repeat: true },
    ],
    nodes: {
      sq_listen: {
        text: `"What isn't there." She has her head on one side. "You hear that? Off the Jesty? No. Nor does anybody." She spits, downwind. "My gran said that before the Burn you could cross this bay in soup with your eyes shut, because Port Ellery had a bell on its custom house, on an arm out over the water, and the sea rang it. Three ton of bronze. It rang for two hundred years. Then the sea came up and got the custom house, and the bell with it, and it's down there now, not eighty yards from where I'm sat. Not broken. Ade's seen it. Sitting up in the mud in the high street like a cake on a plate."`,
        again: `"Like a cake on a plate."`,
        options: [
          { id: 'sq.mele.take', text: `You want it up.`, effects: [{ quest: BELL, start: true }], next: 'sq_take' },
          back('again', '(Leave it for now.)'),
        ],
      },
      sq_take: {
        text: `"On the Jesty's ridge. There's an iron bracket there would take it." She has clearly had this worked out for years. "Lamps are all very well. A lamp's only as honest as whoever's holding it, and I'll not say more than that. But nobody ever moved a bell on a foggy night to put a boat on a roof." She pulls her hat down. "I can't pay for the raising. I can pay you for finding out how. Ask somebody who's been down. Then find me something that'll lift three ton. A tide would. Air would. Money would, it always does." You are a good way up the jetty when she calls after you. "And don't say it's for me! Say it's for the fog!"`,
        again: `"Say it's for the fog!"`,
        options: [{ text: '(Go and ask who has been down.)', exit: true }],
      },
      sq_before: {
        text: `"I asked," says Mele. "Two years back, in front of the court. They laughed. It was a fair laugh. Clear nights, that year, and nothing on the roof, and I stood up there on the car deck and said that what we wanted was three ton of bronze." She runs her hand along the gunwale to the thwart, and along the thwart to her cup, and picks it up. "Oona said, what do you want it for, Mele? I said for the fog. She wrote that down." She drinks. "She looked at me, though. I think."`,
        again: `"She looked at me, though. I think."`,
        effects: [{ learn: 'sq_bell_before' }],
        passives: [{ attr: 'senses', dc: 6, text: `The cup was in plain sight. She went to it along the wood.`, effects: [{ learn: 'sq_mele_fingers' }] }],
        options: [back()],
      },
      sq_ways: {
        text: `She ships the tiller to listen properly. "Go on, then," says Mele. "Which is it? The moon, the Rigs, or somebody's money?"`,
        again: `"The moon, the Rigs, or somebody's money?"`,
        options: [
          { id: 'sq.lift.tide', text: `The moon. Every boat on the Stilts, roped to it short at low water, and then the tide.`, if: KN('sq_bell_boats'), effects: [{ set: 'sq_bell_by', value: 'tide' }, { event: 'dialogue', data: { tree: 'd_sq_lift', name: 'Slack water' } }], exit: true },
          { id: 'sq.lift.drums', text: `The Rigs. Forty of Hum's empty drums, and Hum's own air.`, if: KN('sq_bell_drums'), effects: [{ set: 'sq_bell_by', value: 'drums' }, { event: 'dialogue', data: { tree: 'd_sq_lift', name: 'Slack water' } }], exit: true },
          { id: 'sq.lift.barge', text: `Money. There's a salvage barge at the Docks with a crane. (180 Tolls.)`, if: has(180), effects: [cost(180), { set: 'sq_bell_by', value: 'barge' }, { event: 'dialogue', data: { tree: 'd_sq_lift', name: 'Slack water' } }], exit: true },
          back('again', 'Let me see if there\'s a better one.'),
        ],
      },
    },
    says: [
      { at: 'again', if: ALL({ quest: BELL, status: 'none' }, NOT({ hour: { from: 21, to: 6 } })), text: `Mele by the tide boat, with her head on one side like a bird at a window. She holds up one finger at you: wait. Then she lets it drop. "No," she says. "Where to?"` },
      { at: 'again', if: B('two'), text: `Corrie has the tiller these days, and Mele has the leisure. "Where to?" says Corrie, very businesslike. "She'll want the money first," Mele tells you. "I taught her that."` },
      { at: 'again', if: B('book'), text: `Corrie Straker has the tiller. "Where to?" she says. Mele, who rides with the passengers now, turns her head toward your boots. "It's you," says Mele. She does not say anything else, and she says it perfectly civilly.` },
      { at: 'again', if: B('kept'), text: `Mele by the tide boat, with her head over, and the bell going behind her. "Boots," she says, before you have opened your mouth. "I'd know them anywhere. Where to?"` },
    ],
  },
  {
    tree: 'd_ds_ade', at: ['pump', 'runs'],
    options: [ask('sq.ade', 'There\'s a bell down there.', 'sq_seen', Q(BELL, 'down'))],
    nodes: {
      sq_seen: {
        text: `"I've sat on it." He is delighted to be asked. "Everybody has, once, it's for luck. It's in the high street, outside what used to be a hat shop. Dead upright. There's a conger lives in it called the Mayor." He shows you with his hands, and does not lose the count. "It's not stuck. It's bedded. If you try to snatch it out you'll pull the arm off your crane. You've got to take a strain and hold it, and then just wait there until the mud changes its mind." He considers. "Three ton. I'll sling it for nothing. I'd pay to sling it. Only somebody's got to tell the Mayor."`,
        again: `"Somebody's got to tell the Mayor."`,
        effects: [{ learn: 'sq_bell_seen' }],
        options: [{ text: 'I\'ll leave the Mayor to you.', next: 'pump', if: NOT(ANY(F('ds_coker_dead'), F('ds_coker_off'))) }, { text: 'I\'ll leave the Mayor to you.', next: 'runs', if: ANY(F('ds_coker_dead'), F('ds_coker_off')) }],
      },
    },
    says: [
      { at: 'pump', if: ALL(F('ds_bell'), BY('barge')), text: `Ade on the pump, slowly, with nobody on the end of the hose. "There's nothing to go down for," he says. "That barge had the lot. The hat shop. The hats." Forty a minute; he does it anyway. "It's a good bell," he says after a bit.` },
      { at: 'pump', if: F('ds_bell'), text: `Ade on the pump. He has got out of time with himself, and stops, and laughs. "It's that bell," he says. "She goes at about thirty-eight. I keep trying to breathe people to it."` },
    ],
  },
  {
    tree: 'd_ds_oona', at: ['again', 'intro'],
    options: [ask('sq.oona', 'Lend me every boat on the Stilts, for one tide.', 'sq_boats', Q(BELL, 'down'))],
    nodes: {
      sq_boats: {
        text: `"Every boat." The pen goes down. "You want fourteen skippers who haven't agreed about anything since my mother died to tie themselves to one rock and to each other, on a rising tide." You say, yes, that is about it. She turns the Book back a long way, to where the ink is brown, and reads you out a line. "'Ellery's bell. We heard it under the water for a month after.' That's page two. I've always wondered who 'we' was." She looks up. "Mele asked me for this once and I let them laugh at her. I've not been easy about it. Tell her she can have her boats." And then: "What does she want it for? Did she tell you?"`,
        again: `"Tell her she can have her boats."`,
        effects: [{ learn: 'sq_bell_boats' }],
        options: [{ text: `For the fog.`, next: 'sq_fog' }, { text: `She didn't say.`, next: 'sq_fog' }],
      },
      sq_fog: {
        text: `"Hm," says Oona Brack. She writes that down too. You see that she has left a space after it.`,
        again: `She has left a space after it.`,
        options: [back()],
      },
    },
  },
  {
    tree: 'd_ds_leila', at: ['again', 'intro'],
    options: [
      ask('sq.leila.bell', 'Could Hum lift three tons off the bottom of the Stilts\' bay?', 'sq_drums', Q(BELL, 'down')),
      ask('sq.leila.ear', 'Ondine Weir. The thing behind her ear.', 'sq_ear', Q(EAR)),
      ask('sq.leila.plan', 'Show me which wire is which.', 'sq_plan', ALL(Q(EAR), KN('sq_ear_sends'))),
    ],
    nodes: {
      sq_drums: {
        text: `"With what?" Then you watch her not be able to help herself. She has turned over a gasket and is drawing on the back of it. "Forty drums. You'd take them down flooded, chain them round the shoulder, and blow them. I've a compressor that does nothing all day but annoy my father. That's — yes. That's four ton of lift. Yes." She stops. "They'd have to let us into the Gut, though. The launch. Hum hasn't been through the Gut since before I was born. They throw things." She looks across at the smoke over the Stilts. "Ask them if we can stop in there when it's thick. Just that. Just to tie up when we can't see. I'll lift their bell for that."`,
        again: `"Just to tie up when we can't see."`,
        effects: [{ learn: 'sq_bell_drums' }],
        options: [back()],
      },
      sq_ear: {
        text: `Leila takes you outside and shuts the door, and leans on it. "It's a workman's ear. Concern issue. If you're deaf from the drills they fit you one, so you can hear them telling you things. She gets their muster because that's the channel it was made for. It feeds every pay machine on the hill." She takes her ear defenders off her neck and turns them over. "It's got two halves. There's a half that hears. And there's a half that says, here I am. I found it with the meter. It's been saying it every minute for two years, from the top of our lamp." A breath. "They wrote. Father had a letter off the tanker. 'Recovery of property. The wearer's contract having ended on decease. One hundred and fifty Tolls for the unit. The wearer need not attend.'"`,
        again: `"The wearer need not attend."`,
        effects: [{ learn: 'sq_ear_sends' }],
        interject: [{ companion: KES, text: `"The channel's got a back door," says Kes at once, "they've all got a back door, you can turn it round." She is touching the nape of her own neck. "I did mine. An hour a night. I could do hers for good. It's a kid's, it's a cheap one, there's nothing in it but a yes and a no." She hears herself. "Obviously I'd ask her first."`, effects: [A(KES, 4)] }],
        options: [back('again', '(Leave her at the rail.)')],
      },
      sq_plan: {
        text: `"I can take both of them out in half a minute, clean. That's safe. Just the one —" She draws it for you on a bit of sheet lead, with a nail: a snail shell, a coil, two hairs. "They're the same colour, and the same gauge. I think that the one that talks will run warm. A very little. I'd not do it. I've hands like a fitter." She gives you the lead. "If you do it, do it slowly, and if she says ow, stop."`,
        again: `"If she says ow, stop."`,
        effects: [{ learn: 'sq_ear_plan' }],
        options: [back()],
      },
    },
    says: [
      { at: 'again', if: ALL(F('ds_bell'), BY('drums')), text: `Leila, with salt in her hair and a net-maker's bill sticking out of her pocket, greasy with fish. "I was over there four hours," she says, "in the fog, tied up right under the old woman's window. Someone gave me this. Nobody threw it. They gave it me."` },
    ],
  },
  {
    tree: 'd_ds_ewan', at: ['again', 'intro'],
    options: [
      ask('sq.ewan.bell', 'Mele Tui says that lamps are all very well.', 'sq_bright', Q(BELL)),
      ask('sq.ewan.ear', 'Where did you get Ondine\'s ear?', 'sq_bought', ALL(Q(EAR), KN('sq_ear_sends'))),
    ],
    nodes: {
      sq_bright: {
        text: `"Does she?" He is a little hurt. "She was up here in the spring. She'd never climbed that ladder before in her life. She said, Ewan, will you turn it up? I said, Mele, my dear, it's up. She stood there with the lamp full on her face, and she said, well, turn it up, then." He scratches his chin. "She came back in the summer and asked again. I put a second mantle in, to please her. It lit up half the bay. She said thank you, that's better. She was looking at the wall."`,
        again: `"She was looking at the wall."`,
        effects: [{ learn: 'sq_mele_lamp' }],
        options: [back()],
      },
      sq_bought: {
        text: `The bottle comes out from behind the hose, and he looks at it, and puts it back. "Behind the fish stairs at Carrick's. There was a fellow with a box." He says it to the lens. "I'd had her six years by then. You'd put a hand on her shoulder, and she'd jump out of her skin. I'd got a case of gin that I'd been saving for my funeral. He had thirty of them in there, in straw, like eggs, and some of them had a bit of hair on." He stops for a time. "So I picked a clean one. There's a letter come. I told her it was the tax."`,
        again: `"I picked a clean one."`,
        effects: [{ learn: 'sq_ewan_told' }],
        interject: [{ companion: ODILE, text: `"Do not look at him like that," Odile says to you, very low. "I have bought a great many things out of boxes and been told what they were for. He is the only man I ever met who bought one in order to be heard by it."`, effects: [A(ODILE, 3)] }],
        options: [back()],
      },
    },
    says: [
      { at: 'again', if: ALL(F('ds_bell'), NOT(F('ds_ear', 'turned'))), text: `Ewan in the lamp room with one window propped open. "I like to hear it," he says. The bell comes over the water, small and slow. "Company. It's the only other fool on this coast that's up all night." You notice that the kettle is on.` },
    ],
  },
  // ---- the Skirts, where the names come from
  {
    tree: 'd_hs_rosa', at: ['again', 'intro'],
    options: [ask('sq.rosa', 'I\'m looking for a boy called Finch. He\'s on tray nine.', 'sq_finch', Q(EAR))],
    nodes: {
      sq_finch: {
        text: `"Was," says Rosa. She jerks her head at the corner, by the stove. "Arlo! He had his birthday. Under twelve, you're on the trays, picking slate off the belt, and the pay office gives you milk. Twelve, you go on the men's list and you get a lamp." A boy looks up from a bowl. He is black to the eyes, with ears that stick out like handles, and his boots do not reach the floor. He gets down when he sees you are a stranger, as if you might be somebody who counts things. "I'm not late," says Arlo Finch. "I'm four o'clock. I'm off till four."`,
        again: `"I'm not late," says Arlo Finch.`,
        effects: [{ learn: 'sq_ear_skirts' }],
        options: [go('sq_finch2', '(Tell him that somebody says goodnight to him.)')],
      },
      sq_finch2: {
        text: `He thinks you are making fun of him, and looks to Rosa to see. She has stopped wiping. So you tell him about the lamp, and the slate, and Fenn, and Flood. You can see him try to find the catch in it. "Every night?" he says. "Me?" Every night, for a year and a half. He looks at his bowl, and at the door, and at his own two hands, black in every crease. Nobody in the Lampblack is talking. "What time?" says Arlo Finch.`,
        again: `"What time?"`,
        interject: [
          { companion: KES, text: `"Ten to six," says Kes, in a voice with a crack down the middle of it. "Right after me."`, effects: [A(KES, 5)] },
          { companion: ILYA, text: `Ilya turns round and looks at the bottles for a while. "Right," he says to them.`, effects: [A(ILYA, 3)] },
        ],
        options: [go('sq_finch3', 'Why do you want to know what time?')],
      },
      sq_finch3: {
        text: `"So I can say it back," says Arlo, as if you were a bit slow. He feels in his jacket and brings out something wrapped up in a rag. It is a flat bit of coal, and when he turns it to the stove there is a whole fern on it, every leaf, finer than a drawing. "They're all through the roof on Two. I was keeping it for my mam, but she says it's dirt." He puts it in your hand and closes your fingers over it with both of his. "Tell her it's from down the bottom," he says. "Tell her there's a forest."`,
        again: `"Tell her there's a forest."`,
        effects: [{ give: 'k_sq_fern' }, { learn: 'sq_finch_found' }, { xp: 40 }],
        options: [back('again', '(Put it somewhere safe.)')],
      },
    },
    says: [
      { at: 'again', if: E('turned'), text: `"There's a parcel comes on the tanker now," Rosa says, pouring. She does not look at the shelf where it is. "Slates. A child's writing. Last week it had old Dunmore down as fit, two trays of bread a day, and we buried him in the autumn. Maren took it up to the pay office and read it out to them." She smiles, slowly. "They went white. They think it's one of theirs that's talking."` },
      { at: 'again', if: ANY(E('dark'), E('returned')), text: `"See that?" says Rosa. The bar has gone quiet. In the corner by the stove a small boy, black with coal to the eyes, with his boots off the floor, is looking at the clock. It is ten to six. His lips move. Then he gets on with his soup. "Every night," says Rosa. "I turn the pump off for it."` },
    ],
  },
];
