import { F, NOT, place } from './lib';

/** The Ashlands: Spindle, on the edge of the glass. */

const DOWN = F('an_kites', 'down');

export const SPINDLE = place('an_spindle', {
  nomad: [
    { // a boy of sixteen, by the fire, off a convoy that will be back in the spring
      open: `"I sleep in that one," says the boy by the fire. He's pointing at a dead truck, in the ring of them. "I'm off the convoys. They left me here to learn the glass. I can't sleep in a *house*. I get in the cab, and I put my hands on the wheel. I've to do about an hour before I drop off."`,
      after: `He's got a bit of wire, and he's bending it round and round into something like a road. "I'm at the pass," he says. "I had to stop for *water*. Go on."`,
      back: `"I went past my auntie's," he says. "It was the middle of the night. I didn't sound the horn."`,
      asks: [
        [`Do they still run, those trucks?`, `"No. They've been here since before my gran. There's one with a tree in it. I've been all through them, and there's a list in the door of that one, it's what they'd stopped for. It's 'fuel, oil, bread, card for Mick'. I look at it, going off to sleep. I hope that they *got* it."`],
        [`What have you learned?`, `"It's mostly not to. Don't look at it, and don't run. Don't put your hand down. And you write your name on the board, and you come *back*. I said, 'What do you do when it's pretty?' It was in the morning, it'd gone all pink. She looked at me for a bit, Hester did. She said, 'That's when.'"`],
        [`What if they don't come in the spring?`, `"They will." The wire's got a kink in it, and he's working at it with his thumbnail. "You can hear it a day off," he says. "You feel it in your teeth. I've been putting my ear on the road. I do it when there's nobody looking." He holds out the wire. "That's you," he says. "That little bit. You just went *by*."`],
      ],
      bye: [`(Sound the horn as you go.)`, `Card for Mick.`],
    },
  ],
  drifter: [
    { // a man of fifty, by the fire, who never signs his own name
      open: `"I'm Harold," says the picker by the fire, "today." He's got a chalky thumb. "You put your name on the board, before you go out. Well, I'm not going to tell it who I *am*. I've been Harold, and Gus, I was Philippa for the whole of June. The glass has been out there looking for Philippa for six months."`,
      after: `He looks over at the board, and he's counting. "I've come back two hundred and twelve times," he says, "and I've not been *me* for one of them. What did you say your name was? No. *Don't* tell me."`,
      back: `"Somebody called out 'Wen'," he says, "in the yard. I never turned round. I felt *terrible*. It was my dinner."`,
      asks: [
        [`Does Hester mind?`, `"She weighs, and she ticks. She said to me, 'If you go down out there, then what am I to put?' And I said, 'You put Harold.' She thought about it. She said, 'I'd know.' She's never said it to anybody else. I had to go and stand behind the truck for a bit."`],
        [`Is it dangerous, the edge?`, `"It's boots, mostly. It'll go through a sole like it was cheese. I do mine out of tyre. You stay up this side of the pylon, and you'll have a bit of wire and a cut thumb. It's when a fellow says, 'I'll just go as far as that *shine*.' There's always another shine. They do it on purpose."`],
        { if: NOT(DOWN), q: `Who are you, really?`, a: `He leans over, and he puts a hand up, and he says it in your ear. It's a very ordinary name. He sits back, and looks out at the glass, and waits. Nothing happens. "There you are," he says, rather shaken. "You've got to look *after* that, now."` },
      ],
      bye: [`Goodbye, Harold.`, `I'll look after it.`],
      when: [{ if: DOWN, text: `"I've put it *up*," says the picker by the fire. It's on the board, in very small letters. "There's nothing in the sky now. I thought, 'Go on, then.' It's three letters. It took me an hour." He wipes his thumb on his knee. "I went out as me," he says. "I was sick as a dog the whole way. I found a *spoon*."`, then: `"They shouted for me," he says, "right across the yard. My *name*. It was only that I'd left the gate." He's still a bit white. "I'd turned round before I'd thought. And nothing got me. It was Hester. So I went and shut the gate."`, after: `He looks over at the board. "It's still up," he says. "It's a bit crooked. I'm leaving it. What is it?"` }],
    },
    { // a man of twenty-six, in the yard, who grinds spectacles out of the glass
      open: `"Can you see that?" says the man in the yard. He's got a sort of spectacles made of wire, and he's put them on your face. The yard swims, and then there's a crack in the wall, as clear as a word. "It's the *glass*. It takes their eyes, after ten years or so. So I thought that it could give them back."`,
      after: `He's got a round of it on a wheel, and he's leaning on it, and it sings. "I've to go through about forty," he says, "to get one that isn't *green*. Yes?"`,
      back: `"I did a pair for old Nam," he says. "He put them on, and he looked at me. He said, 'I'd thought that you were a *big* lad.'"`,
      asks: [
        [`How do you find the good ones?`, `"You go out when it's low, first thing, and you lie on your front. There'll be a bit that's got no bubbles. It was sand, and then it was so hot, for a second, that it was *water*. I found one with a footprint in it. It was only the toes. I can't bring myself to cut that."`],
        [`What do people say when they get them?`, `"They look at their hands. It's always the hands. And then they'll go and find somebody. I did Ingmar's, that's the sky-watcher. He won't wear them for the sky. He says that they're for *indoors*. He sat there all through his supper, looking from one of us to the next. He never said what it was."`],
        [`Would you do a pair for me?`, `"You don't need them." He's taking them back, and he huffs on them, and wipes them on his shirt. "You come back in ten years," he says. "If you've been where I think you're going, you'll want them. I'll be the big *lad*, over there."`],
      ],
      bye: [`(Look at your hands.)`, `Ten years, then.`],
    },
    { // a girl of fourteen, by the board, who has learned her letters off the dead
      open: `"That's an M," says the girl by the board. She's got a nail, and she's scratching on a bit of slate. "I'm learning it off that. They wipe all the rest off when they come back in. It's only those four that *stay*. So I've got M, and S, and O, and D; and I've got the bits after. I can write 'mat'."`,
      after: `She turns the slate round to show you. It says DOVE, or it might be DONE. "It's from all of them," she says. "They're quite good ones to have. There's a lot of *a*. What?"`,
      back: `"I did 'moss'," she says, "and 'toad'. And I did 'sun', off Sunniva. I'm only short of about *half*."`,
      asks: [
        [`Who were they?`, `"They went to Kelso. It was in the spring. It was Matei who'd used to tell me what it said. I'd say, 'What's that one?' and he'd say, 'That's Harold.'" She goes over the M again, on the slate. "He does them with a sort of a tail," she says. "I've kept that. I thought that somebody ought to go on *doing* it like that."`],
        { if: NOT(F('an_register', 'school')), q: `Couldn't somebody teach you the rest?`, a: `"There's Parveen. She knows all of them, she won't say how. She can't hold the chalk. I asked her what comes after D. I'd only asked. She got up and went out." She picks at the slate. "She came back, though," she says. "She said, '*E*.' And she went out again."` },
        { if: NOT(F('an_register', 'school')), q: `What do you want to write?`, a: `"It's my name. It's only got the two in it, and I haven't got either one." She looks up at the board, all the way to the top, as if there might be something there she'd missed. "I'd have to wait for somebody with a J," she says; and you see her hear it. "I don't mean..." she says. "I can *wait*."` },
      ],
      bye: [`(Take the nail. Write a J. And an I.)`, `Keep the tail on the M.`],
      when: [{ if: F('an_register', 'school'), text: `"J," says the girl at the board, and she writes it, as high as she can reach. "*I*." She stands back from it. "It's not to go out with," she says quickly. "It's only so that it's *there*. Miss said to go and put it where I could see it." She looks at it, sideways. "I've put a tail on," she says.`, then: `"I've got one with a J in it," she says. "It's 'jam'." She shows you the slate, both sides of it, and there isn't any slate left. "Miss says to do ten. I've done *forty*. I've done it on the truck."`, after: `She turns the slate round. It says JI, eleven times, and there's a tail on every one. "I'm *practising*," she says. "What?"` }],
    },
  ],
  labourer: [
    { // a man of fifty-five, in the yard, who keeps the still beside the well
      open: `"You don't want it straight," says the old man, and takes the cup off you. He's got a fire going, and a still, and one drop on the end of a pipe that's thinking about it. "It comes up brown. It's the pump, it's got a bad board. I boil it. I've boiled every cup that's been drunk here for twelve *years*."`,
      after: `The drop falls. He watches it go in. "That's one," he says. "It's four thousand to the bucket. Go on, I've got till *Thursday*."`,
      back: `"I nodded off," he says. "I dreamed that I was at the seaside. I woke up, and I said, 'Somebody's got to *do* all that.'"`,
      asks: [
        [`What did you do before the still?`, `"I was a picker. I was good. I'd a partner. And I came in one night, and she'd gone back for her gloves." He gives the fire a poke. "I found that I didn't care to go out again," he says. "But I'd got to do something that'd still be there in the *morning*. It drips. You'd be surprised. It's a great deal of company."`],
        { if: NOT(F('an_well_clean')), q: `Can the pump not be mended?`, a: `"It wants an army board, that's what Hester says. There's some in the old engines, there's some out under that. It'd put me out of work." He watches the pipe. "I'd be *glad*," he says. "I think that I'd be glad. I've not looked at it straight on."` },
        [`What does it taste of?`, `"It doesn't. That's what I'm proud of! I've people come here from Dry Wells, and they have a cup, and they make a face. They say, 'It's got no *taste*.' I say, 'No. I took it out.'" He holds one up to the light, for you to have a look through. "You can have that," he says. "That's an *afternoon*."`],
      ],
      bye: [`(Drink the afternoon. Slowly.)`, `Three thousand nine hundred and ninety-nine.`],
      when: [{ if: F('an_well_clean'), text: `The old man's sitting by the well with his hands hanging down. The still's cold. There's a child at the pump, and it's coming out clear. "I don't know what to *do* with myself," he says. "I got up at four. There was nothing to light." He has a sip of it. "It's very good," he says. "It's a bit like *mine*."`, then: `"I've been sitting here since breakfast, being *retired*," he says. He keeps looking round for the drip. "They come by, and they have a cup of it, and they say, 'It's not as good as yours.'" He has a think about that. "It's very kind of them," he says. "It's better."`, after: `He cocks his head for the drip, and there isn't one. "It's very quiet, being finished," he says. "Go on. I've got till Thursday, and then I've got *Friday*."` }],
    },
  ],
  settler: [
    { // a woman of thirty-two, in the school hall, writing down the song of the glass
      open: `"Can you read music?" says the woman in the hall. She's folded up behind a desk that was made for a six-year-old, and there's lines ruled right across it, with dots on. "It's the glass. It sings, when the sun's gone off it. It's only cooling, it's *cracking*. But I've been putting it down since the autumn. It's got a tune."`,
      after: `She hums a bit of it, and she stops, and rubs out a dot, and puts it in a finger's breadth lower. "It's a sort of a waltz," she says. "It drags its *foot*. What did you want?"`,
      back: `"It did a new bit," she says. "It was four in the morning. I ran out there in my socks."`,
      asks: [
        [`Were you a musician?`, `"I sang in the city, in a bar, for people who were talking. And I'd got to the end of something, one night, and a man turned round. He said, 'Oh, was that *you?*' So I walked. I got as far as I could get. And it was dusk, and I sat down on my bag, and I thought, 'Oh. Is that *you?*'"`],
        [`What will you do when it's finished?`, `"I don't think that it finishes. It's got about a mile of it to every star." She puts a finger on the desk, where somebody once cut a name. "I thought that I'd sing it to them," she says. "Here. After supper. They all lie there, every night, with their blankets over their ears. I'd like them to know that it isn't being *nasty*."`],
        [`Does it frighten the children?`, `"It did. I told them it was only the ground, getting itself down to sleep, and it was a bit stiff. There's a little boy in a colander; and he went and stood in the door, and he shouted, 'Good *night!*' And it went *tink*." She holds up a finger and thumb, very close together. "I've put that in," she says.`],
      ],
      bye: [`(Hum the bit that drags its foot.)`, `Good night, then. (Tink.)`],
    },
  ],
});
