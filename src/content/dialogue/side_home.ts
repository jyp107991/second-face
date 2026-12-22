import type { DialogueDef, OptionDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { A3_OPEN } from '../world/a3_conds';
import { A, ASH, bye, ILYA, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, F, go, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';

/**
 * A side quest of the pan and of Shale, once the road has turned home (Act 3): All Change (forty people have walked out from
 * the city behind a tram conductor, and sat down at the windpumps because there are six poles in a row).
 */

const FORTY = 'q_a3_forty';
const E = (v: string) => F('a3_forty', v);

/** The five of Shale who may be asked; three will do. */
const VOICES = ['sq_v_dov', 'sq_v_yusra', 'sq_v_hollis', 'sq_v_nell', 'sq_v_pardo'];
const triples: Cond[] = [];
for (let a = 0; a < VOICES.length; a++) for (let b = a + 1; b < VOICES.length; b++) for (let c = b + 1; c < VOICES.length; c++) triples.push(ALL(KN(VOICES[a]), KN(VOICES[b]), KN(VOICES[c])));
export const THREE_VOICES: Cond = { any: triples };

const fortyEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'a3_forty', value: v }, TEL('a3_forty', text), ...more];
const SCENE: Effect = { event: 'dialogue', data: { tree: 'd_sq_change', name: 'All change' } };

const d_sq_lorna: DialogueDef = {
  id: 'd_sq_lorna', owner: 'npc_sq_19',
  start: [{ if: E('pump'), node: 'at_pump' }, { if: E('shale'), node: 'at_shale' }, { if: E('stops'), node: 'at_stops' }, { if: F('sq_lorna_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `There are people sitting along the stone troughs in a row, two by two, with their bundles on their knees, all facing the same way. It takes you a moment to see what is odd about it: they have left an aisle. A woman in a peaked cap is coming down it with a ticket machine strapped to her chest. "Any more, please," she says. "Thirty-eight. Thirty-nine." Nobody has a ticket. She punches the air beside each of them, very gently, and the machine says ting, and she moves on. "Forty," says the woman in the cap. She looks along the row, and under it, and then behind her, down the whole white length of the pan. "Forty," she says again.`,
      again: `"Forty," says the woman in the cap.`,
      effects: [{ set: 'sq_lorna_met' }],
      options: [offer('lorna.short', 'Are you one short?', 'short', FORTY), offer('lorna.where', 'Where are they all going?', 'where', FORTY), back('again', '(Let her finish.)')],
    },
    again: {
      text: [
        { if: ALL(Q(FORTY), KN('sq_counted')), text: `"Move down inside, please," says Lorna Greaves. She has a paper ticket pinned to the front of her own coat, with a hole in it. "Forty-one," she says, and her face goes when she says it, every time, like a blind going up. "That's all very well, though. It's still not a stop."` },
        { if: Q(FORTY), text: `Lorna Greaves is walking up and down the aisle. No one has asked her to. "Hold tight," she says to somebody, out of habit; and he does.` },
        { text: `"Any more, please," says the woman in the cap.` },
      ],
      options: [
        offer('lorna.short2', 'Are you one short?', 'short', FORTY),
        offer('lorna.where2', 'Where are they all going?', 'where', FORTY),
        ask('lorna.count', '(Walk down the row with her, counting.)', 'count', ALL(Q(FORTY), NOT(KN('sq_counted')))),
        { id: 'lorna.her', text: `You haven't counted the conductor.`, if: ALL(Q(FORTY), KN('sq_count_done'), KN('sq_hollo_steps'), NOT(KN('sq_counted'))), next: 'counted' },
        ask('lorna.lorry', 'What do you think would have happened to them?', 'lorry', Q(FORTY)),
        ask('lorna.cap', 'Whose cap is that?', 'cap', Q(FORTY)),
        { id: 'lorna.shale', text: `Shale will have you. There are three people there who've said so out loud.`, if: ALL(Q(FORTY), THREE_VOICES), next: 'to_shale' },
        { id: 'lorna.stops', text: `There's a board in Shale with forty cards on it. They needn't all get off at the same place.`, if: ALL(Q(FORTY), KN('sq_cards')), next: 'to_stops' },
        bye,
      ],
    },
    short: {
      text: `"Every night," she says. She has lowered her voice so that the row won't hear. "There were forty-one of us on it when we went through the buffers. I'd counted them on, at Carrick, and I'm never out; I did the Clover car for twenty-six years. And I count them off of an evening, and it's forty." She takes off the cap and puts it on again. "I went back. Two days, by myself. I was calling in the ditches. And I don't know who it was I was calling, that's what I can't — because I say to them, 'Who's not here?' And they all look round at each other. And they're all here."`,
      again: `"And they're all here."`,
      interject: [
        { companion: ILYA, text: `"How many nights," says Ilya. "Twenty-two." He looks along the row: you see him do it, left to right, the lips just moving. "I was short," Ilya says. "I knew who, though." He thinks about whether that is better. "No," he says.`, effects: [A(ILYA, 7)] },
      ],
      options: [offer('lorna.buffers', 'What do you mean, through the buffers?', 'where', FORTY), back()],
    },
    where: {
      text: `"There was a letter," says the conductor. "It went under every door on Salt Stair, on the quays, the same night. 'Premises required. Transport provided.' And a stamp. Well, I was the transport." Ting, says the machine; she doesn't seem to know that she is doing it. "I'd a full car, and a man in a grey coat on the step, with a list, and I was to set them down at the nineteenth halt, out on the ring road, where there'd be a lorry. And there was. It had its back to us and its doors open, so you could see in." She looks at you. "There weren't any seats in it," she says. "Twenty-six years, and I'd never once missed a stop. And I thought, I'll just not ring the bell."`,
      again: `"I'll just not ring the bell."`,
      interject: [
        { companion: ODILE, text: `"Premises required," says Odile. She has gone a strange colour. "'Transport provided.' That is mine, you know. I wrote it for a warehouse; it must be twenty years. I was rather pleased with it. One doesn't say who requires them." She looks along the row of bundles, all the way to the end. "It did not occur to me to put, 'if empty'. That is a cost," says Odile. "That's quite a large one."`, effects: [A(ODILE, 8)] },
        { companion: KES, text: `"What did the driver do?" says Kes. "Went faster," says the conductor. "He's the one with the ears." Kes looks at the man with the ears as if he had wings.`, effects: [A(KES, 4)] },
      ],
      options: [go('stop', 'And then you ran out of rail.')],
    },
    stop: {
      text: `"And then we ran out of rail. So I said, 'All change,' and we got down, and walked." She waves her hand at the whole of the west. "Only there's nowhere to put them down at. You can't just put people off. It's regulations: a passenger is to be set down at a stop. I've walked them past I don't know how many places, and there was always something, there was a gate with a gun on it, or no roof, or they'd have us but not Mr Hollo. And then we came over that rise last week. Six poles, in a row." She looks up at the windpumps. "And they all sat down," says Lorna Greaves. "They think that it's a stop. I can't shift them."`,
      again: `"They think that it's a stop."`,
      options: [
        { id: 'lorna.take', text: `Then let's find you one.`, if: { quest: FORTY, status: 'none' }, effects: [{ quest: FORTY, start: true }], next: 'take' },
        back('again', '(Look up at the six poles.)'),
      ],
    },
    take: {
      text: `"With a name," she says at once. "It's got to have a name on it, or how would they know that they were there?" She rolls you off a ticket, and punches it, and gives it to you as though you had paid. "Thessaly's got the lid off that pump. She says here's as good as anywhere, but she would, she's sick of walking. Mr Hollo says that he doesn't mind. He'd tell you it was Threnody Street." She looks down the row again. You see her start. "One," says Lorna Greaves. "Two."`,
      again: `"It's got to have a name on it."`,
      effects: [{ give: 'k_sq_ticket', count: 1 }],
      options: [{ text: '(Hold tight.)', exit: true }],
    },
    count: {
      text: `You go down the one side of the aisle, and she goes down the other. A man with big ears. Two brothers with one pair of gloves between them. A woman who has carried a birdcage from Carrick, and there is a bird in it. A baby; "He counts," says Lorna, "he's just little." You make it forty. You do it again from the far end, and you make it forty; and there she is, waiting by the last pole, in her cap, with her hand on the strap, to hear what you'll say.`,
      again: `You make it forty.`,
      effects: [{ learn: 'sq_count_done' }],
      passives: [{ attr: 'wits', dc: 6, label: 'the last pole', text: `Forty, from either end. And she was standing at both of them.`, effects: [{ learn: 'sq_hollo_steps' }] }],
      options: [
        { id: 'lorna.her2', text: `You haven't counted the conductor.`, if: KN('sq_hollo_steps'), next: 'counted' },
        back('again', 'Forty. I make it forty.'),
      ],
    },
    counted: {
      text: `"The conductor isn't a passenger," says Lorna Greaves. "You don't count the —" She stops. Her hand has gone up for a strap that is not there. "I went back two days," she says. "I was calling in the ditches." And you see her do the whole of it again: the bell, and the grey coat, and the lorry with its doors open; and herself, up on the step, in the good boots, the one person on that car who had not been sent a letter. She starts to laugh. It is not altogether laughing. A woman in the row has got up, and then the brothers have, and they have her by the elbows. "I've been telling her so since Tuesday week," an old man says crossly. Somebody lifts the machine off her neck, and holds it against her coat. Ting. "Forty-one!" says the whole of the row.`,
      again: `"Forty-one!"`,
      effects: [{ learn: 'sq_counted' }, { xp: 80 }],
      interject: [
        { companion: TAMSIN, text: `"She never put herself on the list either," says Tamsin, close to your ear. "At home. I found it when I was ten. I thought that it was a mistake in the list." She rubs her nose with her wrist, hard. "They all do it. The ones who do the counting."`, effects: [A(TAMSIN, 8)] },
        { companion: NINE, text: `"The clerk does not appear in the register," says Nine, to nobody. "I looked for my own entry, once. I was a little surprised at how long I looked."`, effects: [A(NINE, 8)] },
        { companion: ASH, text: `"There," says Ash. "There she is." He says it exactly as if they had found somebody in a ditch.`, effects: [A(ASH, 5)] },
        { companion: ILYA, text: `Ilya has walked off a little way. He comes back. "Good," he says to her. "That's good." It is some time before he says anything else.`, effects: [A(ILYA, 5)] },
      ],
      options: [back('again', '(Let them have her for a minute.)')],
    },
    lorry: {
      text: `"I don't know. That's God's truth. It might have been beds." She has started the row again; she cannot leave it be. "I had a niece go on a contract, up the hill. She used to write. 'It's very clean,' she'd say, 'you'd laugh.' Every month, for a year; and then they got to be shorter; and then it was a card, with a number on it, and the number of her bed. And I've still got that one, and I turn it over. I think there'll be something on the back." Ting. "So it might have been beds," says Lorna Greaves. "But she'd had a letter, too. She'd packed."`,
      again: `"It might have been beds."`,
      effects: [{ learn: 'sq_lorna_niece' }],
      interject: [
        { companion: KES, text: `"What colour was it?" says Kes. "The card." Lorna Greaves has to think. "Green." "Green's all right," says Kes, much too fast. "They keep green. Obviously. Green's — you get a window." She goes and stands on the far side of the pump-head for a while, where there is nothing to look at.`, effects: [A(KES, 6)] },
      ],
      options: [back()],
    },
    cap: {
      text: `"My mother's." She takes it off to show you: CLOVER 2, in brass, worn nearly flat. "She had the car before me. Thirty years. She used to say, there's them that pay, and there's them that can't, and there's them that are running; and you look at their feet, and you punch all three the same." She turns it round by the peak. "She never wrote one of them down. I used to think that was a disgrace. They took it out of her pay."`,
      again: `"You punch all three the same."`,
      effects: [{ learn: 'sq_lorna_cap' }],
      options: [
        { id: 'lorna.hollis', text: `There's an old man in Shale who owes your mother a fare.`, if: ALL(KN('sq_v_hollis')), next: 'fare' },
        back(),
      ],
    },
    fare: { text: `You tell her: a green car, a brass rail, a wet night forty years ago, and a man with paint on his hands who was running. She listens to it with her lips pressed together. "She said there was a painter," says Lorna Greaves. "She said, he got off at the very end and he said, 'Which way's the sea?' And she sent him the wrong way. On purpose. She said that he looked like someone who'd be followed." She puts the cap on, with both hands, and gets it perfectly straight. "He's never still alive," she says.`, again: `"He's never still alive."`, effects: [{ learn: 'sq_fare_told' }], options: [back()] },
    to_shale: {
      text: `"Said it out loud?" She makes you tell her who. She makes you tell her exactly what they said, and what their faces were like when they said it. All down the row the bundles have begun to creak. "They'd have us all," says Lorna Greaves. "And Mr Hollo." She has got as far as her whistle; and there she stops, with it halfway to her mouth. "It's a proper place? It's got a name up?" On a post, you tell her, by the road. You can read it from a good way off.`,
      again: `"It's got a name up?"`,
      options: [
        { id: 'lorna.shale.go', text: `Shale. All aboard for Shale.`, effects: [{ learn: 'sq_go_shale' }, { until: 18 }, SCENE], exit: true },
        back('again', 'Let me be sure first.'),
      ],
    },
    to_stops: {
      text: `"Not all at the same —" She looks at you as you would look at somebody who has suggested letting go of the rail. "I've kept them together," says Lorna Greaves. "Twenty-two days. I've not lost one. I've not let them out of my sight to go behind a bush." Along the row a few of them have turned their heads. Nobody says anything at all. The two brothers have stopped sharing out the gloves. "I'm to let them get off?" she says. It does seem to have come to her as news. "I suppose that's what it's for," the conductor says at last, very doubtfully. "A tram."`,
      again: `"I'm to let them get off?"`,
      options: [
        { id: 'lorna.stops.go', text: `Bring them to the caravan post. You call the stops, and let them choose.`, effects: [{ learn: 'sq_go_stops' }, { until: 6 }, SCENE], exit: true },
        back('again', 'Think about it.'),
      ],
    },
    at_pump: {
      text: [
        { if: F('sq_pump_unasked'), text: `"ALIGHT," says the board on the pole, and Lorna Greaves is up a crate, going round the letters again. "We had a man come out from Shale," she says, without turning. "With a stick, and a bad hip. He'd walked the pipe. He looked at the pump, and he looked at the baby, and he said 'Set,' and he went home again." She dips her brush. "What's he mean by that? 'Set'?"` },
        { text: `"ALIGHT," says the board on the pole, and Lorna Greaves is up a crate, going round the letters again. There are four roofs. "One and forty," she says when she sees you. "I don't do it of a night now. I do it Sundays. Just the once." She thinks. "And a birthday," says Lorna Greaves, "if there's a birthday."` },
      ],
      again: `ALIGHT, says the board on the pole.`,
      options: [bye],
    },
    at_shale: {
      text: `Lorna Greaves is on the step of the caravan post in her stockinged feet, with her good boots beside her. The machine is hanging on a nail by the door. Children come and make it go ting. "I got as far as the gate with the lamp, the first night," she says. "To count. And there was a light on in every one of those windows." She wriggles her toes. "You don't count people who are home," says Lorna Greaves.`,
      again: `"You don't count people who are home."`,
      options: [
        ask('lorna.end.fare', 'Did he pay you?', 'paid', KN('sq_v_hollis')),
        bye,
      ],
    },
    paid: { text: `"One single, from the quays." She has it in her pocket. It is a brass bit forty years out of date; you could not buy a button with it. "He'd kept it. He said that he'd had it in his hand the whole of the way, and he'd got off before he remembered." She shows you, and shuts her hand. "I'm to put it in with her takings," Lorna says. "I shall have to go all the way back to Carrick. I think I'll leave it till it's convenient."`, again: `"I think I'll leave it till it's convenient."`, options: [back('at_shale', 'Mind how you go.')] },
    at_stops: {
      text: `"Tollhouse, Ninebridge, and all stops to the Wall," Lorna Greaves is saying, on the tail of the guild's wagon, with one hand on the hoop. The drivers have got used to it. One of them has rigged her a bell. "I've had eleven letters," she says to you. "From eleven different places. Ruth reads them out to me when we get in, and I do the count." She taps her cap. "It's a very long tram, is all," says Lorna Greaves. "It's got people on it from here to the sea."`,
      again: `"It's a very long tram, is all."`,
      options: [bye],
    },
  },
};

const d_sq_hollo: DialogueDef = {
  id: 'd_sq_hollo', owner: 'npc_sq_20',
  start: [{ if: E('pump'), node: 'after' }, { if: E('shale'), node: 'bench' }, { if: E('stops'), node: 'post' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `At the end of the row an old man is sitting bolt upright, with one hand round the leg of the windpump, as you would hold the pole in a moving car. His eyes are the colour of milk. "Threnody Street," he says to you, politely. "I beg your pardon. No. You would have heard the bell." He turns his face up. The vane goes tick overhead. "I kept the tally at the cold store for thirty-one years. By ear. I went to work on the Clover car and I came home on it, and I have never seen it in my life. Istvan Hollo. They have told you that this is not a stop?"`,
      again: `Istvan Hollo has his hand round the pole.`,
      options: [
        ask('hollo.many', 'How many of you are there?', 'steps', Q(FORTY)),
        ask('hollo.bell', 'What was it like, when she didn\'t ring it?', 'bell', Q(FORTY)),
        ask('hollo.stop', 'Is it a stop?', 'stop', Q(FORTY)),
        ask('hollo.off', 'Where would you get off?', 'off', Q(FORTY)),
        bye,
      ],
    },
    steps: {
      text: `"Forty-one," he says instantly. "Madam has it as forty. I've told her, and she won't have it." He tilts his head toward the row. "At night one hears forty people breathe. The gentleman with the ears whistles. The infant has a cold. And one hears one more, who does not breathe like a person asleep, because she isn't; who walks to the end, and stands, and walks back; in very good boots." He folds his hands on his stick. "I said to her, 'Madam, have you counted the boots?' She thought that I was wandering."`,
      again: `"Madam, have you counted the boots?"`,
      effects: [{ learn: 'sq_hollo_steps' }],
      options: [back('intro')],
    },
    bell: {
      text: `"Ah." He is silent for a time. "It rings twice for a stop. One hears it, oh, four hundred times in a week, one doesn't hear it. That morning we slowed. I knew the bend. I had my bundle on my knees, I had on my other coat. And everyone about me began to breathe in, the way that they do, before a stop." The hand has tightened on the pole. "And there was no bell," says Istvan Hollo. "I have been in the war, I was under the bridge when it came down. I never heard anything as loud as that."`,
      again: `"And there was no bell."`,
      interject: [
        { companion: NINE, text: `"There was one like it in the Year 61," Nine says. "I was reading the names for a removal, and a clerk beside me shut the book. That was all. She shut it. I remember that it made almost no noise."`, effects: [A(NINE, 7)] },
        { companion: WREN, text: `"The girl's done that," says Wren. "Once. Not rung it." She does not go on; and he turns his white eyes to her and nods, as though she had.`, effects: [A(WREN, 6)] },
      ],
      options: [back('intro')],
    },
    stop: {
      text: `"Listen to it," says the old man. "Six poles, evenly spaced. A place to sit. Someone waited here for something, a long while, and so somebody else set out a bench. What more is a stop?" He pats the stone. "They say to me there's no shelter, and that there is no water, and no street. But I must tell you that I've lived in a number of places where people could see all of those, and they were not at all sure that they had arrived."`,
      again: `"What more is a stop?"`,
      options: [back('intro')],
    },
    off: {
      text: `He laughs until he has to wipe his eyes. "Do you know that you're the first who has asked? In twenty-two days. They ask us if we are all here. They ask it every evening, with such love; and we say, 'Yes, Madam,' and nobody dares to say it." He leans over to you. "Nobody ever rode to the terminus because he wanted the terminus. The one with the bird had a stall. She'd like a street with a corner. The brothers can't abide each other. They've one pair of gloves, so they've not been able to say so. A tram is only for getting off," says Istvan Hollo. "But I'm fond of her. You tell her."`,
      again: `"A tram is only for getting off."`,
      effects: [{ learn: 'sq_hollo_off' }],
      options: [back('intro')],
    },
    bench: { text: `"Is that the one who asked where I should get off?" says Istvan Hollo. He has turned his face up before you have said a word; it is your boots. "Here," he says. "You may write it down." Hollis Crane passes him the bottle, and he passes it back. "The company is very low," the old man says happily.`, again: `"The company is very low."`, options: [bye] },
    post: { text: `He has one hand round the post, and his head on one side. "The Tollhouse wagon," says Istvan Hollo. "Not yet. Ten minutes. The near horse has a new shoe; he's vain about it." He listens a while longer. "I hear them all come in," he says to you. "Do you know, that was the only part of it I ever minded? That one got off, and it went on, and one never heard how it came out."`, again: `"Not yet. Ten minutes."`, options: [bye] },
    after: { text: `"Good morning," says Istvan Hollo from the bench. He has his hand round the pole. Over his head the vane is going round and round. "I like to sit here and be at it," he says.`, again: `"I like to sit here and be at it."`, options: [bye] },
  },
};

const PUMP: Effect[] = [{ learn: 'sq_go_pump' }, SCENE];
const UNASKED: Effect = { set: 'sq_pump_unasked' };
const ROD: OptionDef['check'] = { skill: 'mechanics', dc: 65, mods: [{ if: KN('sq_marit_rod'), dc: -25, why: 'Marit told you how a seized rod is freed' }, { if: F('wp_pumps_freed'), dc: -20, why: 'the brakes are off already' }, { if: KN('sq_lent_spanner'), dc: -10, why: 'you have Dov\'s long spanner' }] };

const d_sq_thessaly: DialogueDef = {
  id: 'd_sq_thessaly', owner: 'npc_sq_21',
  start: [{ if: E('pump'), node: 'after' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: [
        { if: Q(FORTY), text: `The boots are still sticking out of the bottom of number three. "Is that you?" they say. "Pass us the long one. No. The other long one."` },
        { text: `A pair of boots is sticking out of the bottom of the third windpump. "Pass us the long one," they say. You pass the long one. "The other long one," say the boots. There is a crack, and a word that you have only ever heard on a quay; and a young woman comes out from under it, on her back, with rust in her eyes. "You're not Huw," she says. "Thessaly Boyd. Sluices. Don't mind that lot; they're waiting for a tram."` },
      ],
      again: `"Pass us the long one."`,
      options: [
        ask('thess.dead', 'Is it dead?', 'dead', Q(FORTY)),
        ask('thess.stay', 'Lorna says you\'re sick of walking.', 'stay', Q(FORTY)),
        { id: 'thess.do', text: `Dov Reese says that you can have a hand's breadth off the tank. Let's wake it.`, if: ALL(Q(FORTY), KN('sq_forty_well'), KN('sq_dov_yes')), check: ROD, next: 'woke', fail: 'slip' },
        { id: 'thess.do.take', text: `Let's wake it. Shale can find out when its tank drops.`, if: ALL(Q(FORTY), KN('sq_forty_well'), NOT(KN('sq_dov_yes'))), check: ROD, effects: [UNASKED], next: 'woke', fail: 'slip' },
        bye,
      ],
    },
    dead: {
      text: [
        { if: F('wp_pumps_freed'), text: `"It's not even poorly." She wipes the plate with her sleeve to show you: NETWORK 4 — FIELD 2 — No. 3. "Somebody's had the brakes off, up there; it's going round lovely. It's just not got hold of anything. Sixty metres of rod, and I'll swear it's sound, and it's rusted solid in the collar. So it stands there waving." She lies back on the stone and folds her arms. "There's water at the bottom of it, and it's sweet; I had a bucket down. Not a lot of it. But here's the thing, I've been following pipes since I was six. That says Network. So it goes somewhere. So it's the end of somebody's supper I'd be having." She squints along the pan at the smudge of roofs. "What's that place?"` },
        { text: `"It's not even poorly." She wipes the plate with her sleeve to show you: NETWORK 4 — FIELD 2 — No. 3. "Sixty metres of rod, and I'll swear it's sound. Somebody put the brake on. That's all. They put the brake on and went home, and it's been stood here ever since like a horse." She lies back on the stone and folds her arms. "There's water at the bottom of it, and it's sweet; I had a bucket down. Not a lot of it. But here's the thing, I've been following pipes since I was six. That says Network. So it goes somewhere. So it's the end of somebody's supper I'd be having." She squints along the pan at the smudge of roofs. "What's that place?"` },
      ],
      again: `"It's been stood here ever since like a horse."`,
      effects: [{ learn: 'sq_forty_well' }],
      options: [back('intro', 'That\'s Shale.')],
    },
    stay: {
      text: `"I'm not getting back on. I've told her." She says it to the sky. "I love Lorna. I'd kill for Lorna. But I got moved up from the Stair to the Bond when I was six, and out of the Bond to the sheds, and then we got a letter. Everyone's always been that nice about it. You'd get a blanket." She rolls her head over to look at you. "I'd like to mend a thing, once, and then have it stop mended, and me still be there. I'd like to get sick of the sight of it," says Thessaly Boyd.`,
      again: `"I'd like to get sick of the sight of it."`,
      effects: [{ learn: 'sq_thess_stay' }],
      interject: [
        { companion: TAMSIN, text: `"You should hear it at night, a pump," Tamsin tells her. "When you've lived with one. You only notice it if it stops." The two of them look at each other with great interest. It is quite a while before you can get either of them to come out from underneath it.`, effects: [A(TAMSIN, 7)] },
      ],
      options: [back('intro')],
    },
    woke: {
      text: `"A quarter," says Thessaly Boyd between her teeth. "And back." It is like trying to turn the hand of a very large person who is asleep. "A quarter. And back." Flakes of red come down in your eyes. You have both of you got your cheeks against the iron. "And back," says Thessaly; and then she stops dead, and her eyes go round. "It moved," she whispers. "Did you do that? I didn't do that."`,
      again: `"I didn't do that."`,
      options: [{ id: 'thess.woke', text: `(Get out from under it.)`, effects: PUMP, exit: true }],
    },
    slip: {
      text: `You both heave. The rod gives the width of a thumbnail, and shrieks like a pig, and goes back; and something small flies off it and hits the trough with a clang. All along the row they have ducked. "Well, it knows we're here," says Thessaly Boyd. She sucks her knuckles. "That's sixty years of rust in the collar. There's a way of doing it. There's always a way of doing it, and there's always some old woman who knows and won't say. Who's that up the last pole with the cutters?"`,
      again: `"There's always some old woman who knows."`,
      options: [
        { id: 'thess.paid', text: `(Give the four strongest in the row ten Tolls each, and all heave.)`, if: ALL({ item: 'tolls', count: 40 }, KN('sq_dov_yes')), effects: [{ take: 'tolls', count: 40 }], next: 'woke' },
        { id: 'thess.paid.take', text: `(Give the four strongest in the row ten Tolls each, and all heave. Shale can find out later.)`, if: ALL({ item: 'tolls', count: 40 }, NOT(KN('sq_dov_yes'))), effects: [{ take: 'tolls', count: 40 }, UNASKED], next: 'woke' },
        back('intro', '(Leave it for now.)'),
      ],
    },
    after: {
      text: `You can see the whole of Thessaly Boyd, for once. She is sitting on an upturned bucket, listening to number three go up and down. "It wants a new leather," she says, with deep contentment. "It'll want one every spring. I've told it, I'm not made of leather." She pulls a face at it. "I'm that sick of the sight of it," says Thessaly.`,
      again: `"I'm that sick of the sight of it."`,
      options: [bye],
    },
  },
};

const d_sq_change: DialogueDef = {
  id: 'd_sq_change', owner: 'narrator',
  start: [{ if: F('a3_forty'), node: 'done' }, { if: KN('sq_go_shale'), node: 'shale' }, { if: KN('sq_go_stops'), node: 'stops' }, { node: 'pump' }],
  nodes: {
    done: { text: `The poles, in a row.`, again: `The poles, in a row.`, options: [leave] },
    // ---- they stay
    pump: {
      text: [
        { if: F('wp_pumps_freed'), text: `It comes with a groan that you feel in your teeth. The vane has been going round up there with nothing to do; now it stops, and shivers all over, and takes hold. Down in the dark the rod lifts, and drops, and lifts. Nothing. Forty people have got up from the troughs. Nothing. And then the pipe coughs, and spits out a dead mouse, and something the colour of tea, and it runs, and it runs; and the brown gets paler, and one of the brothers puts his whole head in it, gloves and all. "Is it clean?" somebody shouts. "It's wet!" yells Thessaly Boyd. She is dancing. "It's wet! It's WET!"` },
        { text: `It comes with a groan that you feel in your teeth. The vane swings its face into the wind, and stops, and shivers all over; and goes round. Down in the dark the rod lifts, and drops, and lifts. Nothing. Forty people have got up from the troughs. Nothing. And then the pipe coughs, and spits out a dead mouse, and something the colour of tea, and it runs, and it runs; and the brown gets paler, and one of the brothers puts his whole head in it, gloves and all. "Is it clean?" somebody shouts. "It's wet!" yells Thessaly Boyd. She is dancing. "It's wet! It's WET!"` },
      ],
      again: `"It's wet! It's WET!"`,
      effects: fortyEnd('pump', 'You woke the third windpump on the pan, and forty-one people from the city stopped walking.',
        { news: { tag: 'a3_forty', text: 'there\'s a pump going on the windpump pan, for the first time in sixty years, and forty people living under it', valence: 10, size: 3, at: 'shale' } }, { memory: { npc: 'npc_sq_21', tag: 'passed_the_long_one', valence: 40, strength: 90 } }),
      interject: [
        { companion: ILYA, text: `Ilya is looking up at the vane, not the water. "South-west," he says. "Steady. It'll hold till morning." He holds his hand under the pipe for a moment, and then he puts it over his eyes.`, effects: [A(ILYA, 5)] },
        { companion: TAMSIN, text: `Tamsin has got her ear against the pipe. She is crying and she doesn't seem to have noticed. "It's the same note," she keeps on saying. "It's the same note as ours."`, effects: [A(TAMSIN, 8)] },
        { companion: ASH, text: `Ash has taken up a handful of the wet ground and is smelling it. "You could have beans in this," he says to a woman whom he has never met. "Not this year. But you could have beans."`, effects: [A(ASH, 6)] },
      ],
      options: [go('pump_name', '(Wait till it runs clear.)')],
    },
    pump_name: {
      text: `"But what's it called?" says the conductor. She has been standing off to one side, holding on to her strap. "It wants a name. They won't know that they're there." Everybody looks at the pole. Then the man with the ears goes to his bundle and unrolls a shirt, and there is a piece of enamel in it, blue, a foot long. He had it off the car, the day that they left it, with a screwdriver; he couldn't have told you why. ALIGHT HERE FOR, it says. The rest was broken off. They hold it up. They look at it this way and that way. "It's for whatever you like," says Thessaly at last. "Isn't it?" Lorna Greaves climbs up on the trough. She has to clear her throat. "Alight," she calls, down the whole of the row. "This is Alight. All change, please. All change."`,
      again: `"This is Alight. All change, please."`,
      effects: [pay(80)],
      interject: [
        { companion: ODILE, text: `"Someone will send them a letter, of course," says Odile. She has been doing something with a pencil. "In a year or two. They'll need to have been here first, and on paper; the city can't require what's been required already." She tears off the page, and gives it to the man with the ears. "I have made it out in very disagreeable language. I know just what they will find most annoying."`, effects: [A(ODILE, 8)] },
      ],
      options: [{ text: '(Get off here for a while.)', exit: true }],
    },
    // ---- the town takes them
    shale: {
      text: [
        { if: F('a3_shale', 'company'), text: `They come up the road to Shale at six in the evening, two by two, in the order that they sat in, with their bundles in their arms. You have never heard so many people being so quiet. In front of the sheriff's door two of Pike's hands have come down off the porch with a sheaf of forms: the town's under guild paper, and there's a contract for every head that sleeps in it. And the old man from the pumps has limped out into the middle of the street, and is standing in front of them. He has brought his crowbar. "I'm seeing to the vane," says Dov Reese. It is not anywhere near the vane. Doors are opening, all along the street, and people have come out, and stand on their steps.` },
        { if: F('a3_shale', 'dogs'), text: `They come up the road to Shale at six in the evening, two by two, in the order that they sat in, with their bundles in their arms. You have never heard so many people being so quiet. There are two Dogs on the sheriff's porch, with their boots up on the rail. They look at the forty of them; at the baby, at the birdcage. After a moment, one takes his boots down. "Do we stop them?" he says. "You stop them," says the other. Doors are opening, all along the street, and people have come out, and stand on their steps.` },
        { text: `They come up the road to Shale at six in the evening, two by two, in the order that they sat in, with their bundles in their arms. You have never heard so many people being so quiet. The militia on the wall have put their rifles down to look. It is a plain, dusty street, with a pump at the one end and a bar at the other; half the windows have had boards over them since the winter. And you see it, for a moment, as they do: it has got lamps in it. Doors are opening, all along the street, and people have come out, and stand on their steps.` },
      ],
      again: `Doors are opening, all along the street.`,
      options: [go('shale_call', '(Look at the conductor.)')],
    },
    shale_call: {
      text: [
        { if: KN('sq_v_hollis'), text: `"Shale," calls Lorna Greaves. Her voice cracks, and she gets hold of it. "This is Shale. All change, please. All change." And nobody moves. They have been so good for so long at staying together; they stand there with their bundles, looking at the ground. It is dreadful. And then somebody says, "Pup, get out of the road"; and Hollis Crane gets up from his bench, seventy years old, and as sober as a stone, and comes the entire width of that street, by himself, with one hand held out in front of him. He stops at the woman in the cap. "One single," says Hollis. "From the quays. I'm sorry that it's late." And she looks at what is in his hand, and gives him a ticket; and there is a noise all down the row, like a breath let go, and a woman with a birdcage walks up to the nearest open door, and says, "Is there a corner?"` },
        { text: `"Shale," calls Lorna Greaves. Her voice cracks, and she gets hold of it. "This is Shale. All change, please. All change." And nobody moves. They have been so good for so long at staying together; they stand there with their bundles, looking at the ground. It is dreadful. And then Nell Durrow comes down off the porch of the bar, very red, with a dishcloth over her shoulder, and walks up to the first two that she gets to. "Do you like stairs?" she says. "I've got one up and one down." They look at each other. "Down," says the man with the ears. "It's me knees." And there is a noise all along the row, like a breath let go, and a woman with a birdcage walks up to the nearest open door, and says, "Is there a corner?"` },
      ],
      again: `"This is Shale. All change, please."`,
      effects: fortyEnd('shale', 'Forty-one people out of the city walked up the street at Shale, two by two, and the doors were open.',
        { news: { tag: 'a3_forty', text: 'forty people walked in from the city, and Shale took down its boards and put them in the houses', valence: 18, size: 4, at: 'shale' } }, { memory: { npc: 'npc_sq_19', tag: 'found_them_a_stop', valence: 45, strength: 95 } }),
      interject: [
        { companion: ILYA, text: `Ilya stands at the corner by the pump, where he can see both ends of the street, and counts them in. When the last door shuts he goes on standing there. "Every one," he tells you. He sounds as if he would like someone to check it. "Every one of them went in."`, effects: [A(ILYA, 9)] },
        { companion: TAMSIN, text: `"That's what I thought that it would be like," says Tamsin. "When I came up. I thought, you walk along, and somebody opens a door." She watches a window light up, and then the one next to it. "It was just you," she says. "You were all right."`, effects: [A(TAMSIN, 8)] },
        { companion: WREN, text: `"They'll be a week finding out who snores," says Wren. She is sitting up on the wall with her back to it all. After a bit she turns round.`, effects: [A(WREN, 4)] },
        { companion: KES, text: `Kes has carried somebody's bundle up somebody's stairs, and come down without it, looking stunned. "She gave me a cup of tea," says Kes. "In a — I didn't do anything. She'd only had the cup for five minutes."`, effects: [A(KES, 5)] },
      ],
      options: [go('shale_night', '(Walk up the street, when it\'s dark.)')],
    },
    shale_night: {
      text: `By nine o'clock there are thirteen windows alight that were not alight yesterday, and an argument about a chamber pot. Someone is prising the boards off number eleven by the light of a lamp that somebody else is holding. Old Pardo sits by his jars, with a queue. "Forty more," he tells you bitterly. "Two a measure." He looks along it, and scowls. "One," says Pardo, "if you've carried your own cup." In the middle of the road a woman in a peaked cap has come out with a lantern, to do her rounds; and got as far as the second door; and she is just standing there.`,
      again: `Thirteen windows.`,
      effects: [pay(100)],
      options: [{ text: '(Leave her to it.)', exit: true }],
    },
    // ---- each to a stop
    stops: {
      text: `It is ten to six in the morning at the caravan post in Shale, and cold. The wagons are drawn up nose to tail. All forty of them are there, with their bundles, in their row; and Ruth Avel has got the cards down off the board, and is holding them like a hand of whist. Lorna Greaves climbs up onto the last tailboard. She takes hold of the hoop. She looks at them for so long that the horses begin to shift. "Low Landing," she says. It is hardly a voice. "Low Landing. That's by the water. They want someone for the — for sums." Nobody moves. And then a thin man, whom you had never noticed, puts up his hand; as you do on a tram.`,
      again: `"Low Landing," she says.`,
      options: [go('stops_ii', '(Hand him up.)')],
    },
    stops_ii: {
      text: `After that it goes quite fast. "Sawtown. One for the saws and one that can cook." It's the brothers; they look at each other, and then the elder takes off his left glove, and gives it to the younger, and does not get up on the same wagon. "Four Ways, lamps. The Halt, a stall, with a corner." The birdcage goes up, over people's heads, from hand to hand. "The Wheel. Any child that likes a horse, and its mother." It is a small voice that shouts out for that one. She calls them out like beads. At each she gives them a ticket, and punches it, and says, "Mind the step"; and they say "Thank you"; and it's exactly what they would have said, any morning of their lives, getting down to go to work. The row gets shorter. Then there's a good deal of bench.`,
      again: `"Mind the step."`,
      effects: fortyEnd('stops', 'A tram conductor stood on the back of a wagon at Shale and called out the names of the whole country, and one by one forty people got off.',
        { news: { tag: 'a3_forty', text: 'there\'s people from the quays turning up all along the road with a tram ticket, punched, and a card that says what they can do', valence: 16, size: 5, at: 'shale' } }, { memory: { npc: 'npc_sq_19', tag: 'let_them_get_off', valence: 40, strength: 95 } }),
      interject: [
        { companion: WREN, text: `Wren knows every one of the places. She has gone along the wagons saying things into people's ears: which well, which dog, who to ask for and who not to. "Fair," she says, when you look at her. "The girl had to find out by getting bitten."`, effects: [A(WREN, 8)] },
        { companion: TAMSIN, text: `"Nobody told them," says Tamsin. "Did you see? She just said what there was." She lets a long breath go. "If she'd opened the door and just read out what there was. I bet that half of us would have stopped in anyway."`, effects: [A(TAMSIN, 9)] },
        { companion: ASH, text: `"That's a good seed-bed, a road," says Ash. "You'll see them come up all the way along it."`, effects: [A(ASH, 6)] },
        { companion: ILYA, text: `Ilya does not like it. He watches each wagon till it is out of sight, and then he watches where it was. "Forty places to look," he says. But he had lifted the birdcage up himself.`, effects: [A(ILYA, 1)] },
      ],
      options: [go('stops_iii', '(Wait for the last wagon.)')],
    },
    stops_iii: {
      text: `At the end there is only the old man, sitting bolt upright, with his hand round the post. "Mr Hollo," says the conductor. "Where are you for?" "I am for the bench, Madam, if this lady does not object," says Istvan Hollo. "I like to hear them come in." Ruth Avel doesn't object. That makes forty; and Lorna Greaves is left standing on the back of an empty wagon with her machine, and nobody in it, and her mouth not quite under control. "And where are you for?" says Ruth. The conductor looks at her as if she had spoken Greek. "Only that I've four wagons," Ruth says, "and drivers who can't count to twelve." There is a short silence. Then a hand goes up, and takes hold of the strap. "Hold tight," says Lorna Greaves; and she rings the bell. She hasn't got a bell. She does it with her voice.`,
      again: `"And where are you for?"`,
      effects: [pay(90)],
      options: [{ text: '(Watch it down the road.)', exit: true }],
    },
  },
};

export const HOME_SIDE_DIALOGUES: DialogueDef[] = [d_sq_lorna, d_sq_hollo, d_sq_thessaly, d_sq_change];

export const HOME_LAYS: Lay[] = [
  {
    tree: 'd_wp_marit', at: ['again', 'intro'],
    options: [
      ask('sq.marit.row', 'You\'ve got company.', 'sq_row', A3_OPEN),
      ask('sq.marit.rod', 'How do you free a rod that\'s been seized for sixty years?', 'sq_rod', ALL(Q(FORTY), KN('sq_forty_well'))),
    ],
    nodes: {
      sq_row: { text: `"Forty of them," says Odd Marit from the top of the last tower. "They came over the rise and sat down. I said, 'Copper's mine.' And the one with the hat said, 'Yes, dear, move down inside.'" She cuts a length of wire with a great deal of force. "They sing," she says. "Of an evening. I've been out here nine years so as not to be sung at." She lets the wire drop. It is a moment before she goes on. "They know some of the ones I know," says Marit.`, again: `"I've been out here nine years so as not to be sung at."`, options: [back()] },
      sq_rod: {
        text: `"You don't pull it." She has come down eight rungs, against her will. "Every fool pulls it. You turn it. A quarter, back; a quarter, back. And vinegar on the collar, and you leave it a night, and you talk to it nicely. My mother had the care of these. Not that she ever saw one go: she had the care of them stopped." She wipes the cutters on her thigh. "I've been cutting them up," says Odd Marit. "Nine years. I'd got it down to the last three." She looks along at the row of people, with their bundles on their knees. "Tell her a quarter, back," she says.`,
        again: `"Tell her a quarter, back."`,
        effects: [{ learn: 'sq_marit_rod' }],
        options: [back('again', 'A quarter, back.')],
      },
    },
    says: [
      { at: 'again', if: E('pump'), text: `"Still here," says Odd Marit. She's on the ground, for once. She has a tin cup in her hand and a look of great annoyance. "They've put a stool out for me. It's got my name on. I never asked for a stool."` },
      { at: 'again', if: ANY(E('shale'), E('stops')), text: `"Still here. Still copper." It is very quiet. The wind goes along the troughs. "They left me the birdseed," says Odd Marit. "I haven't got a bird." She cuts something. "It's not as if I can't sing," she says.` },
    ],
  },
  {
    tree: 'd_sh_dov', at: ['intro'],
    options: [ask('sq.dov', 'There are forty people sitting at the windpumps.', 'sq_forty', Q(FORTY))],
    nodes: {
      sq_forty: {
        text: `He puts the spanner down. It takes him a while, he does it so carefully. "At the poles," says Dov Reese. "Sitting down." You tell him. He looks at the casing of the pump, not at you. "My father was nine," he says. "They had the farm out there. And one morning there's no water, and they gave it a week, and then my grandad took the door off and put my gran on it, and dragged her here. There was a row of sheds, then, and a bar. And nobody'd said they could." He bangs the casing with the flat of his hand, once. "Somebody got up out of a bed. That's all I know about it. He never found out who. He used to look at people."`,
        again: `"He used to look at people."`,
        effects: [{ learn: 'sq_v_dov' }, { learn: 'sq_dov_yes' }],
        interject: [{ companion: ILYA, text: `"Who dragged it," says Ilya. "The door." "I told you. My grandad." "On his own?" says Ilya. Dov thinks about it. It seems that he never has. "No," he says slowly. "No, he can't have, can he?"`, effects: [A(ILYA, 4)] }],
        options: [go('sq_forty_ii', 'What do I tell them?')],
      },
      sq_forty_ii: {
        text: `"Tell them there's four beds over the pump house that no one's slept in since the fever. And there's all that side of the east street." He has got his back to you. "Or if it's their own water they're after, then they can have a hand's breadth off my tank, and no more than that, and I'll know if it's more. I don't care which. You'd best take this, if it's that. They'll not have a long one." It is a spanner the length of your arm. "I want it back," says Dov Reese. "Right?"`,
        again: `"I want it back. Right?"`,
        effects: [{ learn: 'sq_lent_spanner' }],
        options: [back('intro', 'Right.')],
      },
    },
    says: [
      { at: 'intro', if: F('sq_pump_unasked'), text: `"You're in the light," says Dov Reese, and then he sees who it is. "I walked the pipe," he says. "Nine miles. On this hip. I thought we'd a leak." He turns back to the pump. "I'd have said yes," says Dov. "I'd have given them the spanner. You'd only to ask."` },
      { at: 'intro', if: E('pump'), text: `"You're in the light," says Dov Reese. "They're dropping me a hand's breadth. To the line. I check it, mornings." He bangs the casing. He has something else to say, and it takes him two goes. "I went out there Sunday. I sat on the trough. There was a woman tried to give me a ticket." He sniffs. "Right," says Dov.` },
      { at: 'intro', if: E('shale'), text: `"You're in the light. No, you're not. It's him." There is a man with very large ears at the other end of the pump, holding a lamp. "He used to drive a tram," says Dov Reese. "He's got a feel for a thing that goes along on a rail." It is the highest praise that you have ever heard him give. "He's in my father's bed," Dov says.` },
    ],
  },
  {
    tree: 'd_sh_yusra', at: ['intro'],
    options: [ask('sq.yusra', 'If forty people came in from the pan, would you have them?', 'sq_forty', Q(FORTY))],
    nodes: {
      sq_forty: {
        text: `"What's wrong with them?" says Yusra Hadid. It is the first thing she'd ask about anybody. Feet, you say, mostly. A baby with a cold. A man who can't see. "Can any of them sew?" You think of the woman with the birdcage, turning up a hem by firelight in stitches that you couldn't find. "I've the whole of the east street, and one pair of hands," says the mender. "I sat up with four of them last week, and I lost the one I'd gone to sleep on. There's a room behind here with a door. I'd not even ask that she was good; I'd just want somebody to say 'Yusra, wake up.'" She has gone back to her blade. "So, yes. And I'll do the feet. You can say it was me who said so."`,
        again: `"I'd just want somebody to say 'Yusra, wake up.'"`,
        effects: [{ learn: 'sq_v_yusra' }],
        interject: [{ companion: KES, text: `"I could say it," says Kes. "I mean, not every day. If I was passing." Yusra Hadid looks at her quick, scarred hands for a time. "You could do more than that," says the mender. Kes goes pink.`, effects: [A(KES, 5)] }],
        options: [back('intro')],
      },
    },
    says: [{ at: 'intro', if: E('shale'), text: `"Hold still. No, not you," says Yusra Hadid. She is holding a lamp, for a change, and someone else is sewing. A bird is singing its head off in the back. "She does it so that you can't see where it was," the mender says under her breath. "I slept for nine hours on Sunday. I thought that I'd died."` }],
  },
  {
    tree: 'd_sh_hollis', at: ['intro'],
    options: [ask('sq.hollis', 'Did you ever ride the Clover car?', 'sq_forty', Q(FORTY))],
    nodes: {
      sq_forty: {
        text: `The cup stops on its way up. "Green," says Hollis Crane. "With a brass rail. It used to smell of wet dog." He is looking at something a long way behind you. "That's what I left on, pup. The last one of a night, and it was raining. I'd paint to here, and not a bit on me but a brass one from the quays that nobody would take. And they were on the step, checking. And the clippie gets to me; big girl, cap; and she looks at my feet. And she punches one. And she says to them, 'He's with the car.'" He puts the cup down. His hand is not very steady. "I'd meant to pay her," Hollis says. "I had it in my hand the whole way. I got off, and I'd gone a mile. Why do you want to know that?"`,
        again: `"He's with the car."`,
        options: [go('sq_forty_ii', 'There\'s a car\'s worth of them at the windpumps. She\'s wearing the same cap.')],
      },
      sq_forty_ii: {
        text: `He says nothing for so long that you think that he has gone, the way he does. Then he feels about in all of his pockets, one after another, down to the lining. "Well, they had better come here, hadn't they?" says the oldest living thing in Shale. "You tell anyone who asks. You tell that Pardo. They're with the car."`,
        again: `"They're with the car."`,
        effects: [{ learn: 'sq_v_hollis' }],
        interject: [{ companion: NINE, text: `"There is a note of that evening," says Nine. "The Clover 2, the last car: 'checked, all correct.' It is signed by two wardens." It looks at Hollis Crane for some time. "I have always taken it to be true," Nine says. "I believe that I still do."`, effects: [A(NINE, 8)] }],
        options: [back('intro', '(Leave him looking.)')],
      },
    },
    says: [{ at: 'intro', if: E('shale'), text: `"Pup! Sit. No, not there, that's his." There is an old blind man on the other end of the bench, bolt upright. Between them is a bottle that neither seems to have touched. "We're doing the stops," says Hollis Crane. "Go on, then. After Cooper's Row." "Threnody Street," says Istvan Hollo. "God, yes," says Hollis, with his eyes shut. "There was a girl at Threnody Street."` }],
  },
  {
    tree: 'd_sh_nell', at: ['intro'],
    options: [ask('sq.nell', 'How many rooms has your aunt got, upstairs?', 'sq_forty', Q(FORTY))],
    nodes: {
      sq_forty: {
        text: `"Eleven," says Nell. "With sheets over. She says that they're for the trade." She looks at the ceiling. "What trade? We had a man in the spring who wanted a bath." You tell her, then: the row, the bundles, the ticket machine. She has stopped wiping. "People," says Nell Durrow. "To live here? Who'd only just met us?" It turns out that there is a thing she's been wanting for a long time, and had not known the shape of. "They wouldn't know that I was the one whose mum died," she says. "They wouldn't know that I cried at the harvest supper. I could just be somebody who works in a bar." She has gone bright red. "I'll do the sheets. I'll tell Aunt Mags that it was a booking."`,
        again: `"I'll tell Aunt Mags that it was a booking."`,
        effects: [{ learn: 'sq_v_nell' }],
        interject: [{ companion: TAMSIN, text: `"You'd only just met me," says Tamsin. "I came up a ladder." "You ate nine eggs," says Nell. They both start to giggle, and you have to wait.`, effects: [A(TAMSIN, 5)] }],
        options: [back('intro')],
      },
    },
    says: [{ at: 'intro', if: E('shale'), text: `"Hi! Can't stop." Nell Durrow has four plates up one arm. "We're full. We're full! I've had to say that to a person. There's a boy in number six who thinks that I've always been like this." She stops. She shows you with her chin. "Like this," says Nell.` }],
  },
  {
    tree: 'd_sh_pardo', at: ['intro'],
    options: [ask('sq.pardo', 'What if there were forty more to sell to?', 'sq_forty', Q(FORTY))],
    nodes: {
      sq_forty: {
        text: `"Forty!" says Old Pardo. He is outraged. "There's not the water for the ones that we have. You go and look in that tank. You'll have the east street on green again by the first hot week. And they'll want it in cups! It was a hundred and eleven people here when I came, and there wasn't enough to go round then, either, and they said so. They stood there in that road and they said so to my face; I'd a wife with me, and a hand-cart, and it was raining, and old Reese says to me, his father that was, 'There isn't the water, Pardo.'" He draws breath for the next of it. It doesn't come. He looks at the road. He looks at the jar in his hand, and the ladle, and the stool he has been sitting on for thirty years.`,
        again: `"There isn't the water, Pardo."`,
        options: [go('sq_forty_ii', '(Wait.)')],
      },
      sq_forty_ii: {
        text: `"And then he says, 'You'd better come in out of it,'" says Pardo. He takes a drink of his own water. He makes a face over it. "Forty," he says. "Two a measure. I'm not running a charity." You wait a bit longer. "One, the first week," says Old Pardo. "Till they know where to buy a cup. You needn't tell them that it was me."`,
        again: `"You needn't tell them that it was me."`,
        effects: [{ learn: 'sq_v_pardo' }],
        options: [back('intro')],
      },
    },
    says: [
      { at: 'intro', if: F('sq_pump_unasked'), text: `"Water? Three a measure," says Pardo. "It was two. The tank's down by a hand and it's stopping down. Dov won't say why. He's been and walked the whole pipe, and he came back with a face on him." He holds up the ladle to the light. "You'd not know anything about it," Old Pardo says.` },
      { at: 'intro', if: E('shale'), text: `"Water? Two a measure." There is a row of odd cups on a plank beside him, each with a name on it in chalk. "Those are for sale," Pardo says, very quickly. No price is marked on any of them. "I've been meaning to get round to it."` },
    ],
  },
  {
    tree: 'd_sh_ruth', at: ['intro'],
    options: [ask('sq.ruth.cards', 'What are all the cards on the board?', 'sq_cards', Q(FORTY))],
    nodes: {
      sq_cards: {
        text: `"Wants," says Ruth Avel. She hasn't got to look round. "They give them to me all along the road, and I pin them up, and I take them down when they've gone brown. LOW LANDING, a person who can teach sums. SAWTOWN, one for the saws and one that can cook. FOUR WAYS wants a lamplighter; theirs got married. There's a boy at EAST HALT who'd give up half his stall to a quiet woman. The Wheel will have any child that likes a horse, and take the mother with it." She runs her thumb down the edges, and they clatter. "It's the same with all of them. There's a country out there with one chair empty in every place in it," Ruth says. "And nobody goes, because it's only a card. They'd want somebody to read it out to them. As if it was somewhere."`,
        again: `"They'd want somebody to read it out."`,
        effects: [{ learn: 'sq_cards' }],
        interject: [{ companion: WREN, text: `Wren has read down the whole of it, with her hands in her pockets. "The girl could tell you who wrote each of those," she says. "And which ones would open the door." She taps one. "Not him."`, effects: [A(WREN, 4)] }],
        options: [back('intro')],
      },
    },
    says: [{ at: 'intro', if: E('stops'), text: `"Caravan post. She's gone out with it," says Ruth Avel. There is only one card on the board; it is about a goat. An old blind man is sitting beneath it, bolt upright, with his hand on the post. "Two horses, and the near one's cast a shoe," he remarks. A good minute later the wagon comes round the corner. "I don't know how I did without him," Ruth says.` }],
  },
  {
    tree: 'd_rc_kofi', says: [
      { at: 'stall', if: E('stops'), text: `Half of the stall has a birdcage hanging over it now, and under the birdcage a thin grey woman is hemming something without looking at it. Pinned on the canvas there is a tram ticket, punched. "She has a corner," Kofi says to you, very low. "It was all that she asked. I keep offering her more of the stall. She says to me, 'No, dear. This is my stop.'"` },
    ],
  },
];
