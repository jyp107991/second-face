import type { DialogueDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { A3_OPEN } from '../world/a3_conds';
import { A, ASH, bye, ILYA, KES, leave, NINE, ODILE, TAMSIN, WREN } from './rc_line';
import { ALL, ANY, ask, back, F, go, KN, type Lay, NOT, offer, pay, Q, TEL } from './side_lib';

/**
 * A side quest of Exit Fourteen and Shale, once the road has turned home (Act 3): Who Sits by Whom (a Dog is marrying a
 * townsman, and there is one peg that the Dog-mother cannot put anywhere on the plank).
 */

const TABLE = 'q_a3_table';
const E = (v: string) => F('a3_table', v);
const SCENE: Effect = { event: 'dialogue', data: { tree: 'd_sq_table', name: 'The plank' } };
/** Hob is there to be seated, and the Dogs are still speaking to you. */
const CAN: Cond = ALL(A3_OPEN, NOT(F('rustdogs_hostile')), NOT({ dead: 'overpass/npc_rd_g4' }), NOT({ dead: 'npc_rd_g4' }));

const tableEnd = (v: string, text: string, ...more: Effect[]): Effect[] => [{ set: 'a3_table', value: v }, TEL('a3_table', text), ...more];

const d_sq_tansy: DialogueDef = {
  id: 'd_sq_tansy', owner: 'npc_sq_26',
  start: [{ if: F('a3_table'), node: 'after' }, { if: KN('sq_tansy_told'), node: 'told' }, { if: F('sq_tansy_met'), node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: `A Rust Dog of about twenty is sitting on a tyre with a needle in her mouth, letting out the shoulders of a man's coat. The coat has been a good many colours, and all of them are still there. "He's wide," she says round the needle. "You'd not think so. It's the buckets." She holds it up against the light. "I robbed him," she says. "That's how we met. It was my first tithe, I'd to hold the barrel, and he'd to pour. I'd a face on me like murder. And he says, 'Mind your sleeve.'" She bites off the thread. "Well, I'd never been so angry in my life," says Tansy.`,
      again: `"He says, 'Mind your sleeve.'"`,
      effects: [{ set: 'sq_tansy_met' }],
      options: [go('again', '(Hold the other sleeve for her.)')],
    },
    again: {
      text: `"Does that look level to you?" says Tansy, holding the coat out by the shoulders. It is not level. "He's not level," she says fondly.`,
      options: [
        ask('tansy.father', 'What does your father say about it?', 'father', Q(TABLE)),
        ask('tansy.town', 'Will you live in Shale?', 'town'),
        { id: 'tansy.tell', text: `It was your father who shot Lew's. (Tell her.)`, if: ALL(Q(TABLE), ANY(KN('sq_lew_knows'), KN('sq_hob_cart'))), next: 'truth' },
        { text: '(Leave her to her sewing.)', exit: true },
      ],
    },
    town: {
      text: `"There's a room over the wells. It's got a window, it looks this way. I asked." She threads the needle again at the fourth go. "His mum's been feeding me. She stands there with her arms folded and watches it go down. She says, 'Well, somebody left you hungry.' And she cuts me another bit." Tansy has gone slightly pink. "I keep taking her things. I took her a hubcap. She's got it up on the wall."`,
      again: `"She's got it up on the wall."`,
      options: [back()],
    },
    father: {
      text: `"Hob? He's got the road to watch." She stabs the coat. "That's what he said! It's been there for eighty years, it's not going anywhere, and it's my wedding. He thinks I'm marrying down. I said, 'He's got a trade, Da. He's got a mother.' And he just went off up the bank." She sews three or four stitches very badly. "Everybody goes, 'Hob. Don't.' Have you heard them? They've done it ever since I was fourteen. He'll get up to fetch something, and somebody'll say it. 'Hob, don't.' Don't what?" says Tansy. "I asked Brindle. I asked Mother Perpetua. They all go and look at the dogs."`,
      again: `"Don't what?" says Tansy.`,
      effects: [{ learn: 'sq_tansy_dont' }],
      interject: [
        { companion: WREN, text: `Wren finds that she needs to look at the dogs. She goes a good long way off to do it. You catch up with her beside the pens. "The girl washed the cart," Wren says, without turning. "After. She was told what for." She rubs an ear, the nearest one; it belongs to something with a great many teeth. "She'd a good arm for scrubbing."`, effects: [A(WREN, 3), { learn: 'sq_wren_cart' }] },
        { companion: TAMSIN, text: `"Everyone knows a thing about her, and nobody's telling her that there's a thing," says Tamsin, when you have walked on. "I hate that. That's the whole of what I hate." She kicks a wheel-nut as far as it will go. "That was the fridge. All of it. It was all of them looking at the dogs."`, effects: [A(TAMSIN, 3)] },
      ],
      options: [back()],
    },
    truth: {
      text: `The needle stops. You say what there is to say; it is not much. Eight winters back; the water cart; a light pull. For a while she does nothing at all. Then she lays the coat down across the tyre, and smooths the sleeves, one and then the other. "He gave him the good bit," Tansy says. "When he came to dinner. The bit off the shoulder, he never gives anyone that. I thought, oh, he likes him." She gets up, and she walks off up the bank, quite slowly, to where there is one fire on the far side with a man sitting at it. You can't hear any of it. You can see that at one point she takes something out of his hands, and throws it as far as she can. When she comes back she has dust to the elbows, and her eyes are quite dry.`,
      again: `The needle has stopped.`,
      effects: [{ learn: 'sq_tansy_told' }, { until: 17 }],
      options: [go('told', '(Wait till she can talk.)')],
    },
    told: {
      text: `"Lew knows?" says Tansy. She can see from your face. "Course he does. He's been going round knowing it. They all have; there's the whole lot of them been tiptoeing round me with it, like it was a cake." She picks up the coat, and starts to unpick one of the shoulders; and puts it down again. "I'm marrying him. I'm not marrying that table. She can take her pegs and she can feed them to the dogs. There's a stone on the road, halfway. It says fourteen one side and it says nothing on the other." She blows her nose on the hem of a wedding coat. "You tell her," Tansy says. "Or you don't, and I'll sit there, and I'll smile till my teeth fall out. I don't care. You've got the pegs."`,
      again: `"You've got the pegs."`,
      options: [{ text: '(Go and find Perpetua.)', exit: true }],
    },
    after: {
      text: [
        { if: E('told'), text: `"She makes him come Saturdays," says Tansy. "With the water. She stands there with her arms folded and she watches him pour. He's frightened to death of her." She is wearing a hubcap, on a string. "He came home and he said, 'I've to do her gutters.' He looked about ten years younger. He said, 'I've got to do her gutters, Tans.'"` },
        { if: E('chair'), text: `"She gave me the coat to look after," Tansy says. It is a green one, with an odd button. "She said it wants wearing. I asked my Da what she meant, and he went out and stood in the road." She thinks about it. "I'm not stupid," she says. "I'll ask him when he can say it. I reckon he's working up to it."` },
        { text: `"It was the best day of my life," says Tansy. "Honestly. Only that Da never came down." She has a frown between her eyes that is new. "She'd sent him up a coat. Lew's mum. Did you know? He's never had it on. It was a cold night, and I took him up a plate, and he was sitting there with his arms round it, shaking like a dog. I said, 'Da, put it on.'"` },
      ],
      again: `Tansy, with a needle in her mouth.`,
      options: [bye],
    },
  },
};

const d_sq_hob: DialogueDef = {
  id: 'd_sq_hob', owner: 'npc_rd_g4',
  start: [{ if: F('a3_table'), node: 'after' }, { if: ALL(CAN, KN('sq_hob_will')), node: 'will' }, { if: ALL(CAN, Q(TABLE)), node: 'road' }, { node: 'dont' }],
  nodes: {
    dont: { text: `A heavy man by a fire on the far side of the road, with a sawn-off across his knees. He looks up; he begins to get to his feet. "Hob," says someone from the tents. "Don't." He sits down again.`, again: `"Hob. Don't."`, options: [{ text: '(Go by.)', exit: true }] },
    road: {
      text: `"I've the road to watch," says Hob, before you have said anything. He is a big man, forty-five or so, and he has built his fire so that his back is to the camp. He has the sawn-off across his knees. He is not holding it in the way that people do who like them. He holds it like something asleep.`,
      again: `"I've the road to watch," says Hob.`,
      options: [
        ask('hob.want', 'Your daughter would like you at that table.', 'want'),
        ask('hob.gun', 'Why do they say "Hob, don\'t"?', 'gun'),
        ask('hob.cart', 'It was you at the water cart.', 'cart', ANY(KN('sq_lew_knows'), KN('sq_perp_cart'), KN('sq_wren_cart'))),
        ask('hob.lew', 'Lew knows that it was you.', 'lew', ALL(KN('sq_lew_knows'), KN('sq_hob_cart'))),
        {
          id: 'hob.tell', text: `Go and say it to her. You; before she sits down.`, if: KN('sq_hob_cart'),
          check: { skill: 'speech', dc: 75, mods: [{ if: KN('sq_hob_lew'), dc: -30, why: 'he knows now that the boy knows' }, { if: KN('sq_wenna_asks'), dc: -20, why: 'you know what she has asked for' }, { if: KN('sq_wenna_caught'), dc: -20, why: 'she knows that he is here' }, { if: KN('sq_tansy_told'), dc: -20, why: 'his daughter has been up the bank' }] },
          effects: [{ learn: 'sq_hob_will' }, { xp: 60 }], next: 'yes', fail: 'no', repeat: true,
        },
        { text: '(Leave him to watch the road.)', exit: true },
      ],
    },
    want: { text: `"She'd like it," says Hob. "She'd like it till about the soup." He puts a stick on the fire, and then he takes it off again; it was a good stick, and there's a long night to go. "She thinks that I think he's not good enough," he says. "I let her. It's better."`, again: `"She'd like it till about the soup."`, options: [back('road')] },
    gun: {
      text: `He looks at it for some time. "It's loaded," says Hob. "It's always loaded. That was Kessler. He said, 'You don't get to put it down. You carry it, and you carry it loaded, and every time that you pick it up you'll have to think.'" He moves his thumb a quarter of an inch, away from something. "And so they say it. In case I'm not. It's meant kindly." It is eight winters now, he tells you, and he has thought every time.`,
      again: `"It's meant kindly."`,
      effects: [{ learn: 'sq_hob_gun' }, { learn: 'sq_perp_cart' }],
      interject: [{ companion: ILYA, text: `"What's it loaded with," says Ilya. "Same two," says Hob. "Same two as that day. One's fired." Ilya looks at him across the fire. You would not care to say what is in that look; they killed his wife, from this camp, three springs before. "Right," says Ilya, in the end. He turns round so that he's facing the road as well. "I'll do an hour," he says. "Shut your eyes."`, effects: [A(ILYA, 7)] }],
      options: [back('road')],
    },
    cart: {
      text: `He does not say that it wasn't. "It was that cold," says Hob. "I couldn't feel my hands. I'd had this off Jack that same week, and he'd said to me, 'It's a light pull.' He did say so." The fire has burned down to where you can see through it. "The lad was pouring. And the barrel slips, and it's on his foot. And his dad comes at me. Shouting. He'd both of his hands out. Kessler's law was three years old, we take the tithe, we don't take lives, and I was proud of that. I stood there thinking how proud I was." You wait. "He was coming for the barrel," says Hob. "That's all it was. He was only wanting me to lift the other end."`,
      again: `"He was only wanting me to lift the other end."`,
      effects: [{ learn: 'sq_hob_cart' }],
      interject: [
        { companion: ASH, text: `"What did he say?" says Ash. "The man. You'll have it. They always leave you that." Hob's jaw works. "'Mind the boy,'" he says. Ash bows his head. "You've been keeping something that isn't yours, friend," says Ash after a little. "She'd want that."`, effects: [A(ASH, 9), { learn: 'sq_hob_words' }] },
      ],
      options: [back('road', '(Put his good stick on the fire.)')],
    },
    lew: {
      text: `The big face goes quite empty. "He never," says Hob. "He's been up here. He had his dinner." You say when it was: the second time, and the shoulder. You see him go back to that table and look at it again. "He said, 'Thank you, Mr Hob,'" says Hob. "He ate all of it. I couldn't look at him. And he went out, I thought, he's gone to be with her; and he came back in, and he was grey, and he sat down, and he said, 'Is there any more?'" He has put his hand over his mouth. The sawn-off has slid down off his knees and into the dust, and it's the first time in eight winters that nobody has said a word.`,
      again: `"'Is there any more?'"`,
      effects: [{ learn: 'sq_hob_lew' }],
      options: [back('road')],
    },
    no: { text: `"I've thought about it," says Hob. "I've thought it right through. I get as far as the gate, and she opens it. And then I've put it on her." He shakes his head, slowly, like an ox. "Bring me a reason that's for her," Hob says. "I've got all the ones that are for me."`, again: `"I've got all the ones that are for me."`, options: [back('road')] },
    yes: {
      text: `He doesn't answer. He picks up the sawn-off, and breaks it, and looks at the two of them sitting there, the one with the dent in and the one without; and then he takes them out. It takes him three goes. He puts them in your hand. "There," says Hob. He looks sick. He gets to his feet, and across the road, in the tents, somebody says at once, "Hob. Don't"; and he stands there, the size of a door, with an empty gun, listening to it. "No," he calls back to them. "I think that I'd better."`,
      again: `"I think that I'd better."`,
      effects: [{ give: 'k_sq_shells', count: 1 }],
      options: [{ text: '(Tell him you\'ll put his peg down.)', exit: true }],
    },
    will: { text: `He has shaved. He has done it with something not meant for it. "Is it time?" says Hob. The gun is lying in the dust on the other side of the fire, open. "I've got it down to six words," he says. "I keep on wanting to put in the cold."`, again: `"I've got it down to six words."`, options: [{ text: 'Not yet. Soon.', exit: true }] },
    after: {
      text: [
        { if: E('told'), text: `There is no gun on his knees. He has a length of gutter there, and is straightening it. "Saturdays," says Hob. "I take the water. She has me sit down after. She doesn't talk to me, she does her mending. I sit there till she says." He looks along the gutter with one eye. "She said on Saturday that it looked like rain," he tells you. It is clear that he has thought about little else.` },
        { if: E('chair'), text: `"She sent me down the salt," says Hob. He has the sawn-off across his knees; he has got his hand flat on it, as one would on a dog. "All down that table. Forty people. I'd not asked for it." He looks into the fire. "I've got it up to four words," he says. "I say them to the road."` },
        { if: E('away'), text: `The fire is out. He's sitting at the end of the plank, down by the drums; it has never been put away. "She comes up Sundays," says Hob. "The mother. She sits up that end, and I sit down this. It's thirty foot. We don't say anything." He turns a peg over in his fingers. "There was a letter from the pair of them. She read it out. She'd to shout."` },
        { text: `He has got a green coat on his knees, where the gun is as a rule. It has one odd button. He has folded it, very small and square. "I can't give it back," says Hob, "or she'd ask me. And I can't put it on." He does not look up. "You said that you'd fixed it," he says to you.` },
      ],
      again: `Hob, by his fire.`,
      options: [{ text: '(Leave him to watch the road.)', exit: true }],
    },
  },
};

const d_sq_lew: DialogueDef = {
  id: 'd_sq_lew', owner: 'npc_sh_15',
  start: [{ if: F('a3_table'), node: 'after' }, { if: ALL(CAN, Q(TABLE)), node: 'groom' }, { node: 'water' }],
  nodes: {
    water: { text: `Lew Doran has a yoke across his shoulders, and two buckets. "Can't stop," he says. "It slops if you stop."`, again: `"It slops if you stop."`, options: [{ text: '(Let him by.)', exit: true }] },
    groom: {
      text: `He stops, which he never does, and it slops. "You've come from up there. Is it the pegs? Tans said that there were pegs." Lew Doran is twenty-five, and he looks as if someone had told him to hold something and gone away. "It'll be all right, won't it?" he says. "If people just sit down."`,
      again: `"If people just sit down."`,
      options: [
        ask('lew.met', 'She says you told her to mind her sleeve.', 'met'),
        ask('lew.father', 'What happened to your father?', 'father'),
        ask('lew.who', 'You were there. You saw who it was.', 'who', KN('sq_lew_father')),
        { text: '(Let him by.)', exit: true },
      ],
    },
    met: { text: `He goes red, and then he laughs. "It was trailing in it! I'd got a Dog's gun about that far from my nose, and I thought, she'll be wet through to the elbow all the way home." He puts the buckets down. "I hadn't said a word to one of them for seven years. I used to go and stand in the back till they'd gone. And I looked up, and she'd got a hole in her glove, and she was trying to frown." He considers his boots. "I carried their water for them once before that," says Lew. "Just the once."`, again: `"She'd got a hole in her glove."`, options: [back('groom')] },
    father: {
      text: `"There was a gun went off," Lew says. "At the tithe. I was seventeen." It has the sound of something that's been said the same way every time. "Kessler came down himself, after. He stood in our kitchen with his hat off, and he told Mum that it was one of his and it had been dealt with. She said, 'Who?' And he said, 'It's been dealt with, missus.'" He pushes at the handle of the bucket with his toe, so that it goes over, and comes back. "She's still got his coat up on the door. I go past it," says Lew. "You get so you go past it."`,
      again: `"'It's been dealt with, missus.'"`,
      effects: [{ learn: 'sq_lew_father' }],
      options: [back('groom')],
    },
    who: {
      text: `You think that he is going to say no. "I only saw boots," says Lew. "I was under the barrel. That's what I told them. That's what I told Mum." He looks up the street and down it. "And then I was up there, for my dinner, it was the second time I'd been, and this big bloke's carving; and he gives me the good bit. Off the shoulder. And he couldn't look at me. And I looked down," says Lew Doran, "and there were the boots." The water has stopped moving in the buckets. "I ate it. It was good. I went round the back and I was sick, and I washed my face, and I thought, well, she's in there, and she's saved me the chair. So I went back in." He gets the yoke on to his shoulders. "Don't tell Mum," he says. "Don't tell Tans. Don't tell him. It'll be all right. It just has to not be said, just the one day."`,
      again: `"And there were the boots."`,
      effects: [{ learn: 'sq_lew_knows' }],
      interject: [
        { companion: ODILE, text: `Odile watches him go up the street, not spilling any. "I have been married twice," she says, "and there was something like that at each of them. One thinks that it will only have to not be said on the day." She draws on her glove. "It gets a place laid for it," says Odile. "Every night. It has a very good appetite."`, effects: [A(ODILE, 7)] },
        { companion: KES, text: `"He went back in," says Kes. She has to say it several times. "He was sick and he washed his face and he went back in. Because she'd saved him a chair." She blows out her cheeks. "I've been going out with the wrong people," says Kes. "Obviously."`, effects: [A(KES, 5)] },
      ],
      options: [{ text: '(Let him go. It\'ll slop.)', exit: true }],
    },
    after: {
      text: [
        { if: E('told'), text: `"He's doing the gutters," says Lew Doran. There is only the one bucket on his yoke, and it's making him walk in a circle. "He took the other one off me. He won't let me carry on a Saturday." He leans in. "She told me what Dad said. I never knew it. I was there. I was making that much noise." He straightens up. "'Mind the boy,'" says Lew, and he goes off up the street with his one bucket, very wide in the shoulders.` },
        { if: E('chair'), text: `"Mum's taken the coat down," says Lew. "Off the door. There's a patch where it was. I still go round it." He shifts the yoke. "She said to me, 'Do you want to tell me something, Lew?' And I said, 'No, Mum.' And she said, 'No. Good.' And gave me an egg."` },
        { text: `"See?" says Lew Doran. "It was all right. It was lovely. Nobody said anything." He has two full buckets, and he has not noticed that they are both slopping. "She keeps on asking me who the one was up by the road," he says. "I said, 'Which one, Mum?'"` },
      ],
      again: `"It slops if you stop."`,
      options: [{ text: '(Let him by.)', exit: true }],
    },
  },
};

const d_sq_wenna: DialogueDef = {
  id: 'd_sq_wenna', owner: 'npc_sq_27',
  start: [{ if: F('a3_table'), node: 'after' }, { if: ALL(Q(TABLE), KN('sq_wenna_asks')), node: 'again' }, { if: Q(TABLE), node: 'cake' }, { node: 'street' }],
  nodes: {
    street: { text: `"If you're looking for Lew, he's carrying," says a small square woman with flour to the elbows. "If you've an egg, I'll look at it."`, again: `"If you've an egg, I'll look at it."`, options: [{ text: '(You haven\'t an egg.)', exit: true }] },
    cake: {
      text: `Wenna Doran is making a cake out of not enough. She's got it as far as the bowl, and she is standing over it with her arms folded. "Eleven eggs," she says. "I've had to be polite to people." She looks you over. "You're the one with the pegs. Well, I'll save you your trouble. You can put me by anybody. I've nothing against that girl; she eats as if somebody was going to take it away from her, it's a pleasure to watch. I'll sit down with the lot. I'll sing, if there's singing." She picks up the spoon, and lays it down. "I've got one thing to ask," says Wenna Doran, "and I'm asking you because you've no side."`,
      again: `"I've got one thing to ask."`,
      options: [go('asks', 'Ask it.')],
    },
    asks: {
      text: `"Is he there?" She does not raise her voice. "I don't want to know who. Don't you tell me who. If I knew who, I should have to do something, and it's my boy's wedding, and I've used the eggs. But I've sat here for eight winters, and I'm not going to pass that man the bread, and smile at him, and not know. So I want somebody to look me in the face, and tell me that he's not going to be at that table." She has very pale eyes. There is a green coat hanging on the door behind her.`,
      again: `"Is he there?"`,
      effects: [{ learn: 'sq_wenna_asks' }],
      options: [
        go('again', 'I\'ll find out.'),
      ],
    },
    again: {
      text: [
        { if: KN('sq_wenna_lied'), text: `"Good," says Wenna Doran, as though you had only just said it. She has got the cake into the tin. "Good. That's all right, then. I can enjoy myself."` },
        { if: KN('sq_wenna_caught'), text: `"So he's there," says Wenna Doran. She is beating the eggs as if they'd done something. "Then he can say so. It needn't be long."` },
        { text: `"Well?" says Wenna Doran. She waits, with her arms folded, and the coat behind her on the door.` },
      ],
      options: [
        ask('wenna.coat', 'Is that his coat?', 'coat'),
        {
          id: 'wenna.lie', text: `He won't be there. I've seen to it. (Look her in the face.)`, if: NOT(ANY(KN('sq_wenna_lied'), KN('sq_wenna_caught'))),
          check: { skill: 'speech', dc: 65, mods: [{ if: { attr: 'presence', gte: 7 }, dc: -10, why: 'people like to believe you' }, { if: KN('sq_wenna_coat'), dc: 15, why: 'she has told you about the button' }] },
          effects: [{ learn: 'sq_wenna_lied' }], next: 'lied', fail: 'caught',
        },
        { text: 'Not yet.', exit: true },
      ],
    },
    coat: {
      text: `"Tobin's. He'd left it off to carry. He'd have been warm." She doesn't look round. "That top button is off one of mine. He'd lost the other, and he went about for a month with it held shut with his hand, like a duchess, sooner than ask me. I did it while he was asleep." She scrapes round the bowl. "He could not abide a fuss," says Wenna Doran. "I never knew what he said. At the end. The boy didn't hear. I asked Kessler, and he turned his hat round. I'd have thought that there'd be something, that's all. He'd usually a remark."`,
      again: `"He'd usually a remark."`,
      effects: [{ learn: 'sq_wenna_coat' }],
      interject: [{ companion: ASH, text: `Ash goes over to the coat. He doesn't touch it. "Tobin Doran," he says, to have it said; and the small woman looks at him with great surprise. "Nobody says it," says Wenna. "They say 'your husband'."`, effects: [A(ASH, 6)] }],
      options: [back()],
    },
    lied: { text: `She looks at you for as long as it takes to read a page. You keep your face where it is. And then all of the breath goes out of her, and she puts a floury hand flat on her chest. "Well, thank God for that," says Wenna Doran. "I thought that I was going to have to be brave." She pours in the eggs. She is humming. You had no idea that it would be so easy, or feel so much like a stair that isn't there.`, again: `"I thought that I was going to have to be brave."`, options: [{ text: '(Leave her humming.)', exit: true }] },
    caught: { text: `She looks at you for as long as it takes to read a page. "No," says Wenna Doran. "You've a nice face. You want to be careful where you take it." She does not seem angry. She has picked up the whisk. "So he is there; and you know who; and I expect they all of them do. I expect that my own boy does. Well, I asked." She beats for a time. "He's been stood about somewhere for eight years knowing where I live," she says. "You go and tell them that. I'll not have it whispered. If he's got a tongue in his head, he can use it."`, again: `"If he's got a tongue in his head, he can use it."`, effects: [{ learn: 'sq_wenna_caught' }], options: [{ text: '(Go and tell them that.)', exit: true }] },
    after: {
      text: [
        { if: E('told'), text: `"He's up my ladder," says Wenna Doran. She has her arms folded. From the roof comes a sound of somebody large being careful. "I don't forgive him. I thought that you'd want to know; people do ask. I don't know that I ever shall." There is a crash; a voice says that it's sorry. "But I'd sooner have him where I can see him," says Wenna. "And I do like to have it all said. You can put your feet up."` },
        { if: E('chair'), text: `"It was nicely done, that chair," says Wenna Doran. There is a pale patch on the door where a coat has been. "I saw him. You'll have known I would. There's forty people went past Tobin's coat, and one that couldn't." She turns a hubcap a little on its nail, so that it's straight. "I've not said, and he's not said. It's their way. It's not a bad way," says Wenna, "for some things. I should like to have known if there was a remark."` },
        { if: E('away'), text: `"They wrote," says Wenna Doran. She has a letter under the hubcap. "They've two rooms, and a stove that smokes. They got it done at a milestone. With you, and a goat." She folds her arms, and unfolds them. "I took the cake up, all the same. There was only the one there. Great big fellow, sitting at the far end." She looks at her hands. "I knew when he couldn't cut it," Wenna says. "So then we both knew. I sat down. My feet hurt."` },
        { text: `"That was a lovely day," says Wenna Doran. She's looking at a pale patch on the back of the door. "There was a poor soul sat out the whole of it up by the road, on the watch. I sent him up Tobin's coat. I thought, it's only hanging there." She smooths her apron. "I asked them all who it was," she says, "so I could get it back; and do you know, there wasn't one of them who could tell me."` },
      ],
      again: `Wenna Doran, with her arms folded.`,
      options: [bye],
    },
  },
};

const d_sq_table: DialogueDef = {
  id: 'd_sq_table', owner: 'narrator',
  start: [{ if: F('a3_table'), node: 'done' }, { node: 'plank' }],
  nodes: {
    done: { text: `The plank, across its two drums.`, again: `The plank, across its two drums.`, options: [leave] },
    plank: {
      text: `The plank is laid out with washing pegs, a name scratched into each. TANSY and LEW, in the middle, where the light will come. BRINDLE by the food. You move SPRAT, who bites, and put OLD PARDO next to CLINKER, since neither of them will talk about anything but his knees. Yusra Hadid between two people who won't let her see to their teeth. It goes round quite easily, once you have met them. WENNA DORAN, at the head of the town's side, facing down the hill. That leaves one peg in Perpetua's apron. She holds it out to you on the flat of her hand.`,
      again: `It leaves one peg: HOB.`,
      options: [
        { id: 'plank.told', text: `(Put HOB down across from WENNA DORAN. He'll say it to her himself.)`, if: KN('sq_hob_will'), effects: [{ until: 19 }], next: 'told' },
        { id: 'plank.chair', text: `(Set an empty chair at the head, and hang Tobin Doran's coat on it. Let nobody say who.)`, if: ALL(KN('sq_wenna_coat'), KN('sq_bowl')), effects: [{ until: 19 }], next: 'chair' },
        { id: 'plank.lie', text: `(Put HOB back in the apron. He'll watch the road, and she'll never know.)`, if: KN('sq_wenna_lied'), effects: [{ until: 19 }], next: 'lie' },
        { id: 'plank.away', text: `(Pick up TANSY and LEW, and put them in your pocket. They'll do it at the milestone.)`, if: KN('sq_tansy_told'), effects: [{ until: 5 }], next: 'away' },
        { text: '(Give it back to her for now.)', exit: true },
      ],
    },
    // ---- said
    told: {
      text: `They come up the road at dusk with lamps, thirty of them, carrying their own chairs. The Dogs have washed. Both sides have stopped, about ten yards apart, with the old white line down the middle of the road between them; and nobody has thought of what happens next. And then a very big man comes out from among the tents with nothing in his hands. "Hob," says someone. "Don't." He walks right up to the line. "Mrs Doran," says Hob. "It was me. At the water cart." You can hear the lamps burn. You count: it is a good deal more than six words. "It was a light pull," he says, "and that's not a reason."`,
      again: `"Mrs Doran. It was me."`,
      options: [go('told_ii', '(Watch her.)')],
    },
    told_ii: {
      text: `She is holding a cake. It comes to you that she's going to drop it, or throw it. She looks up at him, she has to look up a long way, and it goes on until a child begins to cry. "Did he say anything?" says Wenna Doran. Hob opens his mouth, and shuts it. "'Mind the boy,'" says Hob. Something goes over her face, and is gone. "Yes," she says. "He would." She has to wait. "You've had that for eight years," says Wenna. "That was mine." And she gives the cake to somebody, and steps over the white line, and walks along the plank, reading the pegs, till she gets to her own; and she sits down. Everyone looks at the peg across from it. "Well, you'd better come and sit there," she says to him, "where I can see you. You can cut up my meat. I've a bad wrist."`,
      again: `"That was mine."`,
      effects: tableEnd('told', 'Hob of the Rust Dogs walked up to the white line and told Wenna Doran that it was him; and then the two towns sat down.',
        { news: { tag: 'a3_table', text: 'there was a wedding at Exit Fourteen, Dogs and Shale at the one table, and the man who shot Tobin Doran stood up and said so before the soup', valence: 14, size: 4, at: 'shale' } }, { memory: { npc: 'npc_sq_27', tag: 'got_her_the_remark', valence: 45, strength: 95 } }, { rep: { faction: 'rust_dogs', respect: 4 } }),
      interject: [
        { companion: ILYA, text: `Ilya has not sat down. There's a peg for him; he has it in his hand. He is watching the big man cut up a small woman's meat, into very small pieces, with the whole of his attention. "Nobody said it to me," says Ilya. "Not one of them ever came up the road and said." A minute goes by. Then he goes along the plank, and finds the place, and puts it down.`, effects: [A(ILYA, 9)] },
        { companion: TAMSIN, text: `"He just said it," Tamsin says. She's holding on to the back of your coat with both hands. "And nobody died. They all thought that somebody would die if anybody said, and he said, and she's got him cutting up her dinner!" She lets go. "I'm going to be sick," she says, delighted, "and then I'm going to have cake."`, effects: [A(TAMSIN, 9)] },
        { companion: WREN, text: `Wren has sat down with the Dogs, on the end, as if she'd only got up to see to something. No one remarks on it. Brindle has moved up. "The girl never heard him say that many words," says Wren.`, effects: [A(WREN, 6)] },
      ],
      options: [go('feast', '(Sit down.)')],
    },
    feast: {
      text: `Nobody knows afterwards who began the singing. It's the wrong song: it's the Dogs' one, about the Sheriff's daughter, and halfway down the second verse they remember who they are sitting with; and it is Old Pardo who does the last line, all alone, at the top of his voice. They step over the white line together, the two of them, because that is how a Dog does it. They fill one jug from two, because that's how it is done in Shale. The coat fits him nearly everywhere. Perpetua is going up and down behind the benches collecting her pegs, and putting them, one by one, into her apron; and at the last of them she stops, and gives it to you instead, with ninety Tolls folded round it. It hasn't got anyone's name on. "That's you," says the Dog-mother. "You never sat down."`,
      again: `"You never sat down."`,
      effects: [pay(90)],
      interject: [
        { companion: NINE, text: `"There is a column for it," says Nine. It has been waiting some time to say so. "Union, of persons. I have not had occasion to use it for some while; one gets so many of the others." It has written them down on the back of a waybill, with the hour, and the weather. "I put 'witnessed'," says Nine, "and then I could not get all of you into the space."`, effects: [A(NINE, 8)] },
      ],
      options: [{ text: '(Sit down, then.)', exit: true }],
    },
    // ---- a chair
    chair: {
      text: `They come up the road at dusk with lamps, thirty of them, carrying their own chairs. There is a chair already at the head of the plank. It has a green coat on the back of it, with an odd button, and before it there is a bowl set down, full, and steaming. Wenna Doran brought the coat up herself that morning, over her arm; you had only to ask her for it. "That's for Tobin Doran," says Perpetua, in a voice for calling dogs. "That's our way. We put the bowl down the one night. We don't say how." And there's nowhere else for them to go but past it. One after another, Dogs and town, they go by; and each puts a hand on the plank, next to the bowl, or touches a hat, or only looks. It goes on for a long time.`,
      again: `"We put the bowl down the one night."`,
      options: [go('chair_ii', '(Watch who can\'t.)')],
    },
    chair_ii: {
      text: `And a big man at the back gets as far as the end of the plank, and stops. The people behind him stop too. He stands with his hands hanging down. He cannot go past it. Somebody says, "Hob," very low; and nobody says the rest. Along the whole length of that table the one person not looking at him is Wenna Doran, who is looking at her plate. "It'll get cold," she remarks to it. And she takes up the salt, and gives it to the man on her left. "Pass that down," says Wenna. It goes from hand to hand, down one side, the entire thirty feet, till it comes to the end, and a boy of the Dogs holds it out to Hob, not knowing why. He takes it. He looks as if he had been handed something alive. After that he sits down, right where he is, on the ground.`,
      again: `"Pass that down," says Wenna.`,
      effects: tableEnd('chair', 'At the wedding at Exit Fourteen there was a chair for Tobin Doran, with his coat on it, and nobody said how.',
        { news: { tag: 'a3_table', text: 'they\'d a chair for Tobin Doran at the Dogs\' wedding, and his coat on it, and every Dog in the camp went by and touched the table', valence: 12, size: 3, at: 'shale' } }, { memory: { npc: 'npc_sq_27', tag: 'nicely_done', valence: 35, strength: 85 } }, { rep: { faction: 'rust_dogs', respect: 3 } }),
      interject: [
        { companion: ASH, text: `Ash is the last one to go by. He says the name, not loudly. Then he says two or three others, that you don't know; and a Dog, somewhere behind him, says one; and somebody from Shale does. The bowl has stopped steaming by the time that they have done.`, effects: [A(ASH, 9)] },
        { companion: ODILE, text: `"Now that," says Odile, "is manners." She is speaking of the salt. She doesn't say a thing more until the cheese, which for her is a very long time.`, effects: [A(ODILE, 7)] },
        { companion: TAMSIN, text: `"So she knows," Tamsin whispers. "And he knows she knows. And they're both going to just have that. For ever?" She stares along the plank. "I'd burst," says Tamsin.`, effects: [A(TAMSIN, -1)] },
      ],
      options: [go('feast', '(Sit down.)')],
    },
    // ---- unsaid
    lie: {
      text: `They come up the road at dusk with lamps, thirty of them, carrying their own chairs. And it is lovely; you'd have to say so. It goes like a wheel. Brindle asks a girl from the saloon to dance, by falling over her. The coat fits him nearly everywhere. The cake has eleven eggs in it. Up on the bank, on the far side of the road, there is one small fire with somebody sitting beside it, and from time to time Tansy looks at it over Lew's shoulder. "Who's that, all by himself up there?" says Wenna Doran. She has had two cups of something. She's got her hand on your sleeve. "That's the watch," says Lew, before you can. "He'll be perished," Wenna says. She has turned round in her chair. "I've Tobin's coat with me. I brought it for the look of the thing. Here," she says to you. "You run up with it."`,
      again: `"He'll be perished."`,
      options: [go('lie_ii', '(Take it up to him.)')],
    },
    lie_ii: {
      text: `It's a good thick coat. It smells of flour. He sees you come up the bank with it, and he sees which coat it is; and he starts to get up, and there isn't anywhere to go. You tell him who sent it. You tell him what she said. Below you they have begun on the singing. "Does she —?" says Hob. No, you tell him. She doesn't know. She just thought you'd be cold. He takes it out of your hands, because you're holding it out. He doesn't put it on. You leave him with it. When you get back down to the table everybody is laughing, and Wenna Doran has saved you a corner piece, and she says, "There. Was he pleased?"`,
      again: `"Was he pleased?"`,
      effects: tableEnd('lie', 'You looked Wenna Doran in the face and told her that he wasn\'t there, and it was a lovely wedding.',
        { news: { tag: 'a3_table', text: 'there was a wedding at Exit Fourteen, Dogs and Shale at the one table, and not a cross word all night', valence: 10, size: 3, at: 'shale' } }, { memory: { npc: 'npc_rd_g4', tag: 'brought_him_the_coat', valence: -20, strength: 90 } }, { rep: { faction: 'rust_dogs', respect: 2 } }),
      interject: [
        { companion: TAMSIN, text: `Tamsin has not eaten her cake. "You told her that he wasn't here," she says. "She asked you." She pushes the plate at you across the plank; it's quite a gentle push. "You're really good at it," says Tamsin. "I couldn't even tell."`, effects: [A(TAMSIN, -12)] },
        { companion: ILYA, text: `"I'd want to know," says Ilya. It is all he says, all that night.`, effects: [A(ILYA, -8)] },
        { companion: WREN, text: `"It's a good night," says Wren. "The girl's not going to say it isn't. They're owed one." She turns her cup round. "It's said that you can't put a thing down till somebody's seen you carry it," Wren says. "But it's a good night."`, effects: [A(WREN, 1)] },
      ],
      options: [go('feast_lie', '(Yes. He was pleased.)')],
    },
    feast_lie: {
      text: `They step over the white line together, because that is how a Dog does it, and they fill one jug from two, because that is how it's done in Shale. Late on, Perpetua comes along behind the benches gathering up her pegs. She puts ninety Tolls down beside your plate. "That's for the seating," says the Dog-mother. She's looking up at the bank. "I've kept two sets of books," she says. "It's easy enough. It's only that you've got to keep them for ever."`,
      again: `"You've got to keep them for ever."`,
      effects: [pay(90)],
      options: [{ text: '(Look up at the bank.)', exit: true }],
    },
    // ---- the milestone
    away: {
      text: `The stone is up to your knee. There's a 14 on the east side of it, and on the west there was once something else, and the wind has had it. It is five in the morning, and there is frost. They have come from the two ends of the road, one with a bundle and the other with a bucket: "I didn't know what to bring," says Lew. Nobody else is there, unless you count a goat. They stand on either side of the painted line, looking at each other. "You knew," says Tansy. "Yes," says Lew. "You ate his dinner." "You'd saved me a chair," Lew says. She starts to cry then, at last, extremely loudly, and it brings her over the line without noticing; and that, as you point out to them, is all that a Dog has to do.`,
      again: `"You'd saved me a chair."`,
      effects: tableEnd('away', 'Tansy and Lew Doran were married at a milestone at five in the morning, with nobody there but you and a goat.',
        { news: { tag: 'a3_table', text: 'there was a table laid for forty at Exit Fourteen, and the two it was laid for had gone off up the Line at dawn', valence: 2, size: 3, at: 'shale' } }, { memory: { npc: 'npc_sq_26', tag: 'stood_witness', valence: 45, strength: 90 } }),
      interject: [
        { companion: NINE, text: `"Witnessed," says Nine, and gives them each a copy. It has ruled the lines itself. Under 'Place' it has put 'Fourteen', and then, after some thought, 'or not'.`, effects: [A(NINE, 6)] },
        { companion: TAMSIN, text: `"That's right," says Tamsin. "That's how to do it. You just walk out, and you get to the middle, and you see who's there." She wipes her eyes on her sleeve. "I'm not crying. It's five in the morning."`, effects: [A(TAMSIN, 7)] },
        { companion: KES, text: `"On the hill they last for three days," says Kes. "Weddings. There's a rehearsal. My mother has a book about it." She has given them her good screwdriver, with a bit of wire tied round it in a bow. "I like this one," she says.`, effects: [A(KES, 7)] },
      ],
      options: [go('away_ii', '(Fill the jug from the bucket.)')],
    },
    away_ii: {
      text: `You watch the pair of them up the road toward the Halt, until the bucket stops catching the light. Then there is the other thing. There are forty places laid at Exit Fourteen, and somebody has to walk up there and tell them; and it's you. The Dogs take it better than Shale does. By noon there's nobody at the plank, the dogs have had the meat, and Perpetua has given you sixty Tolls and a very old-fashioned look. But when you go by at dusk there are two people sitting there. There's a small square one at the one end, with a cake in front of her. There's a big one down at the other. There is thirty feet of empty plank between them; and neither has got up to go.`,
      again: `Thirty feet of empty plank.`,
      effects: [pay(60)],
      options: [{ text: '(Go by quietly.)', exit: true }],
    },
  },
};

export const PLANK_SIDE_DIALOGUES: DialogueDef[] = [d_sq_tansy, d_sq_hob, d_sq_lew, d_sq_wenna, d_sq_table];

export const PLANK_LAYS: Lay[] = [
  {
    tree: 'd_rd_perpetua', at: ['intro'],
    options: [
      offer('sq.perp', 'Who\'s the long table for?', 'sq_plank', TABLE, CAN),
      ask('sq.perp.wenna', 'Wenna Doran wants to know if he\'ll be there.', 'sq_cart', ALL(Q(TABLE), KN('sq_wenna_asks'))),
      ask('sq.perp.bowl', 'What do the Dogs do for their dead?', 'sq_bowl', ALL(Q(TABLE), ANY(KN('sq_wenna_coat'), KN('sq_perp_cart')))),
      { id: 'sq.perp.table', text: `(Lay out the pegs.)`, if: Q(TABLE), effects: [SCENE], exit: true, repeat: true },
    ],
    nodes: {
      sq_plank: {
        text: `It is a plank, thirty feet long. It has been the side of something, and then a bridge, and now it's lying across four oil drums in the shade of the deck, and Dog-mother Perpetua is going up and down it with an apron full of washing pegs. Each one has a name scratched into it. "Tansy's marrying a towner," she says. "Lew Doran; he carries water. He's got nice hands. So there'll be the whole of that place sitting down to eat with the whole of this one, and that's not been done since there's been either." She puts a peg down on the wood, and looks at it, and takes it up again. "I've seen out three chiefs. I've wormed four hundred dogs. I can't do this," says Perpetua. "Every time I sit one down, two more get up."`,
        again: `"Every time I sit one down, two more get up."`,
        interject: [{ companion: ODILE, text: `Odile walks once round the plank. "How perfectly delightful," she says. "I did the Exchange dinner for nine years. There was only one stabbing." She has picked up two of the pegs, and moved them apart. "You see? Those two owe each other money."`, effects: [A(ODILE, 4)] }],
        options: [
          { id: 'sq.perp.take', text: `Give me the pegs. I'm neither.`, if: { quest: TABLE, status: 'none' }, effects: [{ quest: TABLE, start: true }], next: 'sq_peg' },
          back('intro', 'It\'ll sort itself out.'),
        ],
      },
      sq_peg: {
        text: `"Neither," says Perpetua. "That's what I want." She tips them into your hands. "Go and see the pair of them, and his mother; she's in the town, she'll be cooking at somebody. Find me who sits by whom. I can do most of it." She has kept one back. She turns it over, so that you can read it. HOB. "It's the father. The bride's," says the Dog-mother. "I can't put it down. I've had it in every place on that plank, and wherever I put it I have to move the woman." She drops it in her apron, on its own. "I'm not to say why. We all said that we wouldn't."`,
        again: `"We all said that we wouldn't."`,
        options: [{ text: '(Take the rest of them.)', exit: true }],
      },
      sq_cart: {
        text: `"She'd ask that." Perpetua sits down on the end of the plank, and it lifts a little at the other. "Eight winters back. Kessler's law was three years old: we take the tithe, we don't take lives. There'd been a bad thing, before; he said, never again. And they'd kept it. And then Hob, who wouldn't hurt a flea, Hob, with his hands froze, let one off at the water cart." She rubs her knees. "It broke Kessler's heart. He'd have hanged him, only then that's two. So he gave him the gun. Has Hob told you about the gun?" She shakes her head at it. "And we said that nobody would tell the girl, she was fourteen. And then she was fifteen; and you look up," says Perpetua, "and she's sewing him a coat."`,
        again: `"And you look up, and she's sewing him a coat."`,
        effects: [{ learn: 'sq_perp_cart' }],
        options: [back('intro')],
      },
      sq_bowl: {
        text: `"We put the bowl down," says the Dog-mother. "One night. It's full, and it's hot, and it's in his place, and nobody says how. That's the whole of it. You'd be surprised who can't walk by it." She scratches behind the nearest ear. "I had it from the dogs. When one goes, the others leave his bowl. You'd think they'd be on it like knives. They'll walk all round it. And in the morning they've had it, and that's that; that's done." She looks at you sideways, with sixty years of reading faces across a fire. "It's never been a towner's bowl," says Perpetua. "I don't know that there's a rule."`,
        again: `"I don't know that there's a rule."`,
        effects: [{ learn: 'sq_bowl' }],
        options: [back('intro')],
      },
    },
  },
  {
    tree: 'd_rd_brindle', at: ['intro'],
    options: [ask('sq.brindle', 'What does Hob do?', 'sq_hob', Q(TABLE))],
    nodes: {
      sq_hob: { text: `"He doesn't," says Brindle. It appears to be what he was brought up on. "You say, 'Hob, don't.' And he doesn't. I've never found out what. I was only eight. I think that he used to steal." He leans down from the gate. "He made me a cart once," says Brindle. "With wheels. Out of a tin. So I don't know."`, again: `"He doesn't," says Brindle.`, options: [back('intro')] },
    },
    says: [
      { at: 'intro', if: E('told'), text: `"Brindle. Gate." He is taller by about an inch. "I danced," he tells you. "I trod on the mender. And nobody says it now, did you notice? You go to say it, 'Hob, —', and then you've got to think of something. I said, 'Hob, do you want a hand with that?'"` },
      { at: 'intro', if: E('lie'), text: `"Brindle. Gate. I danced." He looks round behind him, up at the bank, where there is a small fire. He drops his voice. "What's he want that coat for?" says Brindle. "He just sits there and holds it. I said, 'Hob, don't.' I don't even know what I meant."` },
    ],
  },
  {
    tree: 'd_sh_nell', says: [
      { at: 'intro', if: E('away'), text: `"Hi. Nell." She has a peg pinned to her apron, with her own name on it. "I'd done my hair," she says. "We'd all got our chairs. And you came up the road by yourself." She is trying to be cross. "They wrote to Mags. They've got a stove. He put, 'Tell Nell that she can do it too.'" She has rubbed the same glass so clean that it squeaks. "Do what?" says Nell. She knows what.` },
      { at: 'intro', if: ANY(E('told'), E('chair')), text: `"Hi. Nell." She has a peg pinned to her apron, with her own name on it. "I sat next to a Dog," says Nell. "I was so scared that I ate my napkin. And he said, 'Do you want that crust?'" She shows you a very small scar on her wrist. "That's from his dog. It's only that it liked me." It is plain that she would not part with it for a hundred Tolls.` },
    ],
  },
];
