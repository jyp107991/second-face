import { COLUMN_HERE } from '../../world/a3_conds';
import { F, place } from './lib';

/** Knock's own neighbours: they have known the player since the cradle, and say so. */

const BURNED = F('kn_posthouse_burned'), BACK = F('c9_left');

export const KNOCK = place('c9_mouth', {
  drifter: [
    { // a man of twenty-five, the last to come
      open: `"Hold the end of this, will you, {name}?" It is a rope, and it is mostly knots. "I said that I'd stop in Knock for one winter. This is my third, and I'm still the new lad."`,
      after: `"You've let go of the rope." You have. "Go on, then, what?"`,
      back: `"The new lad, still," he says, before you can. "I asked Binta when it wears off. She said there's somebody in their second winter who's up for it. She meant a goat."`,
      asks: [
        [`Why did you stay?`, `"I came up for a day's work on the wool, and your Maud put a bowl in my hand and didn't ask how long. Nobody's told me to go since. I sleep up against Sim's wash-house wall. It's the only warm one that isn't somebody's bedroom."`],
        [`Where would you go, if you went?`, `"Shale. It's a day down the toll road, and there's always some wagon that's short of a pair of hands. Read the board by the pump before you talk to anybody. The board's got prices on it."`],
        [`Do you ever hear them, down there?`, `"By the vent, when the wind drops. A spoon in a pan. Somebody getting told off for running. Three winters I've lived on top of them, and I couldn't tell you what one of them looks like."`],
      ],
      bye: [`I've got to get on.`, `Mind that rope, new lad.`],
      when: [
        { if: COLUMN_HERE, text: `"They've put their tents up where I dry the rope. They asked first. They were very nice about it." He is coiling it, tight. "One of them's written me down as 'seasonal', {name}. Three winters!"` },
        { if: BACK, text: `"You've been to Shale and past it, they say. And I've not gone anywhere, and you're 'our {name}', and I'm still the new lad." He holds out the end of a rope. "Where's the justice in that?"` },
      ],
    },
    { // a woman of twenty-four, home between wagons
      open: `"There you are. You owe me a button, {name}. The good coat, the horn one. You were nine, and you swore that you'd find it. I've been away for a season, I haven't been dead."`,
      after: `"You've got goat on your sleeve. You've always got goat on your sleeve. What else?"`,
      back: `"No button? Then we're not speaking," she says. "We're only stood next to each other."`,
      asks: [
        [`Where did you get to?`, `"Out with the Wheel. Seven wagons, four horses, and a fire that they really do want you to sit at. They stop for four days and then they turn. Every fourth day I wanted to stop for a fifth. So I came home."`],
        [`What's the road like?`, `"Long. And everyone on it wants to know your business. Walk with a wagon, if one'll have you. Fill up here, because it's two Tolls a measure once you're past Orme. And don't sleep in a culvert, however nice it looks."`],
        [`I'll find you the button.`, `"You will not. It went in the goat pen, and you went in after it. Your Maud put you in the wash with your boots on." She is trying to keep her face straight. "I just like to have something on you."`],
      ],
      bye: [`I'm not speaking to you either.`, `It was a horrible coat.`],
      when: [{ if: BACK, text: `"They told me you'd gone down the road for good. I said you couldn't have." She folds her arms and looks you over, hair to boots, and seems to find most of it. "You owe me a button."` }],
    },
  ],
  settler: [
    { // a man of forty-two
      open: `"Eleven kilos, she says, last hatch day. I'd made it twelve. That's a measure of water gone in grit, {name}, and you try arguing with a door."`,
      after: `"Lean on the bale, if you like. It's the only honest way that we'll get it to twelve. What were you asking?"`,
      back: `"Twelve," he says. He has a hand flat on the bale, as if it might get up. "By my scales. You're my witness, {name}. You stay there and be my witness."`,
      asks: [
        [`What does MOTHER want with all that wool?`, `"I've stopped asking. Sixty people down there, that's what we've always been told, and it's cold under a hill. Socks, I'd say. There's a whole town in good socks under my feet, and look at mine."`],
        [`Can't you comb the grit out?`, `"I do comb it out. The wind puts it back in between my door and the tray. You used to take the other end for me, at a run. It came out heavier when you ran. I never got to the bottom of that."`],
        [`Has the hatch ever stayed shut?`, `"Twice, that I remember. Once we were a month without. We drank out of the yard tank, and by the end of it we'd all got very polite to each other. I don't want to be that polite again."`],
      ],
      bye: [`You've got your witness. I'm off.`, `Twelve. I'll swear to it.`],
      when: [{ if: BURNED, text: `"I'd half a bale put by at your place. Don't you think about it; it grows back." He looks at the black end of the post-house, and then hard at you. "You tell me what wants carrying, {name}. And don't be proud."` }],
    },
    { // a woman of twenty-five
      open: `"Is there post?" She has asked it before you have stopped walking, and now she has gone pink. "I'm only asking. He's a slow writer. And don't you tell your Linnet that I asked, either."`,
      after: `"The whole slope knows what he puts before I do. You might as well ask. Go on."`,
      back: `"I know. It's not the day for it," she says. "I'm not looking at the road, {name}. It's only that it's in front of me."`,
      asks: [
        [`Who is he?`, `"Piet. He's on the boats at Low Landing, up in the wet. He wrote to the post-house to ask what a hatch was, and Maud gave it to me to answer. That was two years ago." She thinks. "He knows what a hatch is by now."`],
        [`What does he write about?`, `"Mud. And what's come down the river. A door, once, with the number still on. He asked me what the sky does here. I told him that it sits there."`],
        [`Would you go to him?`, `"It's as far as there is. Over the glass, and then north till it rains. I got as far as the toll stand, once, to ask what it'd cost me. Orme wrote it down. She wrote down that I'd asked."`],
      ],
      bye: [`No post. Sorry.`, `I never saw you ask.`],
      when: [{ if: BURNED, text: `"His letters were in your drawer," she says. "Maud had them for me, for safety. I've got them by heart, that's the daft thing. I'm only writing them out again so that I don't lose any of the middle ones."` }],
    },
    { // a woman of twenty-two
      open: `"Don't shout." Nobody was. "I had the stool last night. All of it; Sim's back had gone. That's ten hours of looking at a door, {name}, and I want you to know that it won."`,
      after: `"I'm awake. I had my eyes shut so as to hear you better. What?"`,
      back: `"Ask me how long it is since I slept." She holds up a hand. "No, don't. It makes it longer."`,
      asks: [
        [`Did you see anything?`, `"A hare. Then the lamp, and then the hare again, having a look at the lamp. Round about four I said good morning to the door. It gets so that you feel rude if you don't."`],
        [`Why do we still watch it?`, `"Because my gran did, and I'd never hear the last of it. It's not that they're coming out. It's that if one of them ever knocks, somebody ought to be up."`],
        [`Go to bed, for pity's sake.`, `"I've got water to fetch and a goat that thinks it's mine. Bed's for people with sisters. You go to bed. You look worse than I do, and you've no excuse."`],
      ],
      bye: [`(Leave her to it, quietly.)`, `Good night. Morning. Whichever.`],
      when: [{ if: COLUMN_HERE, text: `"There's a grey coat asked if he might have the stool. By the lamp." She still sounds astonished. "I've wanted rid of that stool my whole life, {name}. And I looked him in the face and I told him that it was taken."` }],
    },
    { // a girl of ten
      open: `"You didn't knock." She has come a long way at a run to say it. "You went right past the door and you didn't knock, {name}, I saw you. You've got to go back and do it."`,
      after: `"Have you done it yet?" You have been standing in front of her the whole time.`,
      back: `"You still haven't. I'm counting. That's two that you owe it," she says. She has the fingers ready.`,
      asks: [
        [`Who says I've got to?`, `"Everybody. Once. Twice is cheeky. Old Amos says that nobody should, ever, at all. But he does it with his foot when he goes by, and he thinks we can't see."`],
        [`What do you hear, when you listen?`, `"A cat. But as big as a house, and it's asleep. It goes lower on hatch days. Kim says that she can hear it as well, and she can't, because she talks."`],
        [`What if it knocks back?`, `She has plainly thought about very little else. "Then I'd say, 'Who is it?'" says the girl. "You've got to say that. And then I'd get your Maud."`],
      ],
      bye: [`I'll do it on the way back.`, `All right. Once.`],
      when: [{ if: COLUMN_HERE, text: `"We're not to knock. It's in an order. The grey one read it out to us, and he said please." She looks very good, suddenly. "So we all do it on the yard tank instead. It's much louder."`, then: `"I did it on the tank," she says, "and they *all* came out. The grey one dropped his pencil." She looks over at the door, and down at her knuckles. "I'm still counting you," she says. "You'll owe it three, by the time that we're let."` }],
    },
    { // a boy of ten
      open: `"Guess what I've got." Two hands, one on top of the other, and a whisker of something coming out between the thumbs. "It isn't dead. You can't look, {name}, you've got to guess."`,
      after: `"You can hold him, if you don't breathe on him." The boy doesn't offer him. "What?"`,
      back: `"He got out," the boy says, quite calmly; and then, not at all calmly, "Don't stand there. Don't stand there!"`,
      asks: [
        [`A beetle?`, `"He's called Factor. It's because he takes things and doesn't give them back. He's had a whole corner of your Maud's algae cake. He's the only one who likes it."`],
        [`Where did you find him?`, `"In the rocks, where the mast fell down. We're not let go in there. So I didn't go in, I only put my arm in."`],
        [`Is Nita looking for you?`, `"She says that I can't hear the door hum. I can. It goes 'mmmm'. She says it's me that's doing it." A silence. Very faintly, with his mouth shut: "Mmmm."`],
      ],
      bye: [`Keep hold of him.`, `Say good night to Factor for me.`],
      when: [{ if: BURNED, text: `"You haven't got a bed," he says. He has been thinking about it. "You can have my blanket, {name}. Not the good one. The good one's Factor's. He's a beetle."` }],
    },
  ],
});
