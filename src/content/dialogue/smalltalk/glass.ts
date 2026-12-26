import { OPENFIELD as FIELD } from '../../world/a3_conds';
import { ANY, F, NOT, WARM, place } from './lib';

/** The Glass Flats: the bridge with a town on it, the farm in the glass, and the two rims of the Sump. */

const STRIKE = NOT(F('nb_strike_over')), WON = ANY(F('nb_strike_outcome', 'won'), F('nb_strike_outcome', 'paid'));

export const NINEBRIDGE = place('ninebridge', {
  drifter: [
    { // a woman of thirty-five, leaning on the deck rail
      open: `"I've got a sheet in here," she says, with her hand flat on her chest. "Sealed. It says what's going to happen, and where. And if I open it then it isn't worth anything. I paid forty for it."`,
      after: `"I can feel it when I breathe in," she says. "Go on, take my mind off it."`,
      back: `"I haven't opened it." She has not slept, either. "I held it up to the light. It's very good paper."`,
      asks: [
        [`Who sold it to you?`, `"The Exchange, in the middle of the bridge; it's the big box with the brass moon on it. You've got to have a ticket, or be carrying something for them. I'd saved up for a coat."`],
        [`Where do you sleep?`, `"At the Span. Lazlo's got a berth with a bolt on it, for thirty, and it's thirty the once, not by the night. I have a chair. It's free, as long as you keep ordering, so it isn't."`],
        [`What if it's something bad?`, `"Then it's worth more!" She hears herself. She looks over the rail for a while, at where the river was. "I didn't use to talk like this," she says.`],
      ],
      bye: [`I'd open it.`, `Put it somewhere that you can't feel it.`],
    },
    { // a man of twenty-two, a porter, sitting down
      open: `"You're on my strap." You aren't quite. He moves it along anyway. "I'm on strike at it," he explains. "It's got to be where they can see that I'm not wearing it."`,
      after: `"I've never sat down for so long in my life. I'm starting to notice things. What?"`,
      back: `"Mind the strap," he says. "I know. I only say it because you've got big feet."`,
      asks: [
        { if: STRIKE, q: `What is it that you want?`, a: `"A tenth. It's twelve Tolls a head to cross, and there's forty of us who get all of it up that ramp, and we don't see a button. One in every ten, that's all. I've had it explained to me that the bridge can't afford it."` },
        [`How heavy is a load?`, `"Ninety pounds, a decent one. You lean till you think that you're going to fall on your face, and then you lean a bit more. And your feet have to come along, to save you."`],
        [`Do they ever drop any?`, `"I've dropped one. It was somebody's mirror. I was finding him in it for a week." He scratches his chin. "He was all right about it. He said that he'd never liked what was in it."`],
      ],
      bye: [`They're ordinary feet.`, `Lean well.`],
      when: [
        { if: WON, text: `"A tenth!" He opens his hand and there's a Toll in it, and two bits. "Off the bridge. It's the first money that I ever had off this bridge that I didn't find on it."`, after: `"I've got a load to get up there, and there's something in it for me," he says. "I can't get used to it. What did you want?"` },
        { if: F('nb_strike_outcome', 'broken'), text: `"It's the same ramp," he says. "It's the same strap. I've worn it through on the one side, so I'm turning it round. That's all that's new here." He does not look at you while he does it.`, after: `"Ask me on the way up," he says. He's got the strap on, and he's leaning already. "I've not got the wind for both."` },
      ],
    },
    { // a man of twenty-eight, a porter with a box
      open: `"Don't say it," he says, and holds up a tin box with a slot in the lid. "There's a certain day of the week. If you say it, it's a button."`,
      after: `The box comes up, just in case. "Carefully, now."`,
      back: `He rattles it at you. It's a good deal heavier. "It's the ones that you don't expect," he says. "Voss put in four."`,
      asks: [
        { if: STRIKE, q: `What, the third day?`, a: `"That's one." He waits, with the box. "The guild's got a paper that says that's when we go back up. It was written before we'd even sat down. And then everybody was saying it, all the time. I heard my own mouth say it."` },
        [`Is there other work round here?`, `"There's a board, up on the deck. Openfield'll take on hands for the rows, and they feed you before you've done anything, it's quite upsetting. And there's the Sump, if you'd sooner not get any older."`],
        { if: STRIKE, q: `What are you going to do with all of that?`, a: `"It was going to be for a party. But people have started coming down here and putting in a button and not saying anything at all. I think it's for luck. I don't like to stop them."` },
      ],
      bye: [`I won't say it.`, `(Put a button in the box.)`],
      when: [
        { if: WON, text: `"You can say it now! Go on. Third day. Third day, third day!" He has no need for the box, and he's holding it in both arms. "It came and it went, and we were sat down for the whole of it. I'm keeping this."`, then: `"It's empty," he says, and he holds the box upside down to prove it. "We had the party. Somebody said 'third day' all the way through the speeches, and there was nobody had the heart to make him pay."`, after: `He puts the box down beside him, carefully, the right way up. "You can say whatever you like," he says. "It's very odd."` },
        { if: F('nb_strike_outcome', 'broken'), text: `"Nobody says it now," he tells you. He's wearing the box on a string round his neck, under the strap. "It came round, like they said, and we stood up. You could hear everybody's knees. You owe it a button. We all do."`, then: `"There's a button gone in this morning," he says. He gives the box on his chest a tap. "Nobody had said anything. I expect that she'd only *thought* it."`, after: `"Walk along with me," he says. "If I stop, then it gets heavy."` },
      ],
    },
    { // a woman of forty-six, a porter
      open: `"I've been twenty-six years up that ramp," she says, "and it's got steeper."`,
      after: `"Don't make me turn round. Come round here, where I can see you, and say it again."`,
      back: `"You again. You've come up that like it was nothing," she says. "I could go right off you."`,
      asks: [
        [`Has it really?`, `"It's got the same number of ribs in it that it had when I was a girl. So it's either me or it's the ramp. And I've known the ramp for longer."`],
        [`What do you do for your knees?`, `"Voss straps his, and I swear at mine. Mine get up quicker."`],
        { if: STRIKE, q: `What would you do with a tenth?`, a: `"Sit down with it. I would! I'd work out what a tenth of a day comes to, and I'd go and find a chair that somebody else had carried up here, and I'd sit in it for that long."` },
      ],
      bye: [`I'll come up slower next time.`, `I hope that it's a good chair.`],
      when: [{ if: WON, text: `She's in a chair. It is in the middle of the camp, with nothing round it. "It's a tenth of a day. I'm not to be talked to for another..." She looks at the sun. "Go on. But quietly. I'm paid up to here."` }],
    },
  ],
  street: [
    { // a man of thirty-six, who tells people where they keep their purse
      open: `"You've just touched your money," he says pleasantly. "It's on the left. You heard somebody shout, and you touched it, so now I know, and so does he." He nods at nobody in particular.`,
      after: `"You've done it again. Go on, what do you want to know?"`,
      back: `"You've moved it!" he says, as pleased as a schoolteacher. "You've gone and put it in your boot. Everybody goes for the boot."`,
      asks: [
        [`Are you a thief?`, `"I'm a warning. There's a thief as well, and he's very good, and he isn't going to come over here and tell you about it." He holds out a hand. "Most people give me a button."`],
        [`What's worth seeing up here?`, `"The planks. It's right down at the far end, on the south side, where the ninth span was. It went down with the market on it. If you know what you're looking for you can pick out the awnings."`],
        [`Who runs this bridge?`, `"There's a Grand Factor. You won't see her. You'll see a light on. Varga's got the toll, and Dent's got the deck, and Fen's got whoever couldn't pay. That's the whole of the government."`],
      ],
      bye: [`(Take your hand off your purse.)`, `I'm keeping it in my boot.`],
    },
    { // a woman of twenty-three, on a blanket
      open: `"Your fortune, for half a Toll," says the young woman on the blanket. "The Exchange'll want forty, and theirs is sealed. Mine's nicer, and I do it out loud."`,
      after: `"I knew that you'd say that," she says, to whatever it was. "What else?"`,
      back: `"I've been expecting you," she says; and then, as you'd tell a friend, "I say that to everybody. They love it."`,
      asks: [
        [`Go on, then.`, `She takes your hand, and turns it over, and gives you it back. "You're going to walk a long way," she says, "and your feet are going to hurt. I've never had one come back and complain."`],
        [`Doesn't the guild mind?`, `"They sent a man. I told him that he was going to lose something he was fond of, and he ran all the way home to check. That was it. That was the whole of the raid."`],
        [`What do people want to know?`, `"When. They never say what, they only ask you when. So I say that it's before the winter. There's always one coming."`],
      ],
      bye: [`I'll be surprised, thank you.`, `Before the winter. Got it.`],
    },
    { // a man of thirty, at the back of the auction crowd
      open: `He's in the crowd by the block, and he's coughing; a great wet bark of a thing. When he sees you he stops. "I'm not ill," he says. "I do it when somebody looks like bidding."`,
      after: `He coughs, looks to see who has turned round, and comes back to you. "Yes?"`,
      back: `"I had one look round so fast yesterday that he fell off the step," he says, and has to cough, properly this time, from laughing.`,
      asks: [
        [`Does it do any good?`, `"It did once. There was a man who thought that I'd got the lung, and he moved to the back, and he missed a clerk. She went home. I live on that. I've been living on that since the spring."`],
        [`Why do you do it?`, `"I was lot nine. I went for thirty-one. You'd think that you'd not want to know the number." He thinks about it. "And I'll be ninety years old, and I won't know what day it is, and I'll know that."`],
        [`Who bought you?`, `"The porters. All of them. Voss came up here with it in his hat, in buttons, near enough. I've gone up that ramp with a strap on ever since. It isn't owed. They've told me that it isn't owed."`],
      ],
      bye: [`That's a horrible cough. Well done.`, `(Cough, on your way out.)`],
    },
  ],
  trader: [
    { // a man of twenty-four, who sells ink
      open: `"Do you want to know what's going to happen on market day?" he says. "No? Oh, good. I sell ink."`,
      after: `"I've got black, and I've got blue-black, and I've got one that goes brown when it's read twice. What was it?"`,
      back: `"It's a grand day for ink," he says. There is nothing about the day that you can see. He says it's always a grand day for ink.`,
      asks: [
        [`Is there money in ink?`, `"This whole bridge is paper. Everybody looks at the paper, and nobody looks at me, and I've never had a bad week in my life. I don't care what it says. Somebody's got to sign it."`],
        [`Do they come true, the sealed ones?`, `"Pretty nearly all of them. I'd a friend who opened his. And he went and stood in a different place, on purpose, so that it'd miss him. It did miss him. It got the fellow who'd gone to look for him."`],
        [`What does it cost to live up here?`, `"It's twelve just to get on, and the water tastes of the bridge. Gunnar'll do you a tin that's only a bit bulged. Folake does guns, and she's honest. She'll write the guild's price up, so that you can see what she's put on."`],
      ],
      bye: [`I'll stick to pencil.`, `Save me some of the brown.`],
    },
    { // a woman of twenty-seven, at the block, come for a cook
      open: `"I came for a cook. I'd like that understood. I'm not one of these people," she says, looking round at them. "It's just that they've only got a mechanic."`,
      after: `"I keep thinking that somebody I know will see me here," she says. "Isn't that funny? They'd have to be here."`,
      back: `"I'm only looking," she says, before you've opened your mouth. She was only looking last time.`,
      asks: [
        [`You'd buy a person?`, `"I'd buy the paper. It isn't the same as..." She stops. She doesn't look at the cage. "I heard that come out," she says. "I heard my own mouth say that. That's what they say."`],
        [`How does it work?`, `"It starts at nine and it's settled by six, and Fen does the voice. You pay what they owe and whatever he can get on top. The guild's never once lost money on somebody."`],
        [`And after that?`, `"They work until it's clear. There's interest, so I don't know that it does clear. We'd a cook when I was little. I thought that she lived with us because she was fond of us. I've only just thought of that. Just now."`],
      ],
      bye: [`Learn to cook.`, `You could always go home.`],
    },
  ],
  guard: [
    { // a man of fifty-three, at the planks
      open: `"Single file. No goods." He hears himself, and sighs. "I've been nineteen years on this plank. I say it in my sleep. My wife says that she gets up and stands in line."`,
      after: `"I can talk and count. That's one across. What was it?"`,
      back: `"Single file," says the old guard, to you, on your own.`,
      asks: [
        [`Has anybody ever gone off?`, `"Not on my day. It's forty feet, and there's bits of a market at the bottom of it. It isn't the walking that does it. It's that they get to the middle and they stop to look."`],
        [`Why doesn't somebody mend it?`, `"It'd be two Tolls in planks. I put that in writing. They wrote back that it was a very interesting figure. I've still got the letter. I've got it on the wall, next to the hole in the wall."`],
        [`What's over the far side?`, `"The block. I'd go through that with your eyes to the front. And then it's the road, to the farms and on to the city. Tie something thin round your eyes for the glass. It gets at you from underneath."`],
      ],
      bye: [`Single file. No goods.`, `Give my regards to your wife.`],
      when: [{ if: WARM('ninebridge', 25), text: `"Go on over, you're all right. I'll not say it," says the guard at the planks. You can see him trying. You get one foot on, and it bursts out of him behind you: "Single file!"` }],
    },
  ],
});

const ILL = NOT(F('a2_openfield_done')), BURNED = FIELD('burned'), GREEN = NOT(BURNED);

export const OPENFIELD = place('openfield', {
  pilgrim: [
    { // a woman of twenty-five, weeding
      open: `"Mind the millet," she says, from somewhere below your knee. "It's had a hard enough year of it without you."`,
      after: `"You can talk to my back. My back's a good listener. It never stops telling me things."`,
      back: `"You've trodden on that one," she says. She props it up with a twig and tells it something, and goes on along the row.`,
      asks: [
        { if: GREEN, q: `What do you grow here?`, a: `"Millet, beans, squash. And glass. You turn up a bit with every fork, and you put it in the bucket; and you get to the end of your row, and there's more come up out of the bucket than there is in the row."` },
        { if: ILL, q: `What's wrong with those rows?`, a: `"It's every third one. Not the ones in between, ever. I said to the Elder, 'It can count.' I only meant it for a joke, and he went and sat down."` },
        { if: GREEN, q: `Is there somewhere for a stranger to sleep?`, a: `"The common hall. There's a blanket for whoever turns up. They'll get you up at dawn to look at the sky, but that's all it is, it's looking. You can do it lying down, if you're by the door."` },
        { if: BURNED, q: `What'll you do now?`, a: `"Dig. It's what they did the last time, and there were fewer of them, and they'd not got a bucket." She sits back on her heels. "It's good for it, you know. Ash is. I said that out loud, at breakfast, and I could have bitten my tongue off."` },
      ],
      bye: [`(Step over the millet.)`, `I'll go round by the path.`],
      when: [{ if: BURNED, text: `She's on her knees in the black, with a bucket, and there is nothing in the row at all. "It's the best time to get the glass out," she says. Her voice isn't quite up to it. "You can see it, now. I've never been able to see it."`, then: `She has a row marked out with string, and nothing in it but holes. "There's squash seed," she says. "It was in somebody's *hat*. He'd put it there to dry, and he'd forgotten. So mind where you tread. You're to imagine it."` }],
    },
    { // a woman of twenty-five, who used to have a number
      open: `"I used to have a number," she says. "I'm not going to tell you it. It's only that I was hoeing, and I got to the end of a row, and I found that I'd been hoeing in time to it."`,
      after: `"Lost it," she says, relieved. "The rhythm. You talked right over it. Thank you, go on."`,
      back: `"I had a whole morning without it," she tells you. "And then I went to tell somebody, and there it was."`,
      asks: [
        [`You're from the city?`, `"Meridian. You look into a lens first thing, and it tells you what you'll be getting. I walked out of there with my shoes in my hand. And nobody stopped me. That's what I can't get over. I needn't have taken my shoes off."`],
        [`Do you miss any of it?`, `"The lifts. Isn't that dreadful? People have died getting out of there, and I lie awake and think how nice it was, just to stand still and arrive."`],
        [`Is it better here?`, `"My back's gone, and somebody sings through the wall. And no one's told me what I'll be doing on Thursday. I think about that. I think, I could do anything, on Thursday." She leans on the hoe. "Then I do this."`],
      ],
      bye: [`Have a good Thursday.`, `I hope that you forget it.`],
    },
    { // a man of twenty-six, with a scarecrow
      open: `"That's Gerald." It is a coat on two sticks, with a bucket for a head. "The birds got used to him inside a week. So he's not much use, but it gets lonely up this end."`,
      after: `"You carry on," he says. "Gerald's listening, and I'll see to the row."`,
      back: `"He's been moved!" He walks all the way round the coat. "Somebody's gone and moved him. He was looking at the well." It's a while before he'll let it go.`,
      asks: [
        [`What do you do here at night?`, `"There's a fire at the shrine that never gets let out, and everybody takes a turn. I had four in the morning for a month. People come and stand there and they tell you things, since you're only the one with the sticks."`],
        [`Is it true that you don't mark your graves?`, `"We say the name, the once, out loud. Then it's gone up, and nobody's got it. Somebody asked me, doesn't it bother you, not knowing which is which? But it's stones, and it's grass. They're all right."`],
        [`Where do the birds come from?`, `"Up out of the gorge, over by the bridge. They can't stand on the glass, it's too hot for them. So they come and stand on us."`],
      ],
      bye: [`Goodbye, Gerald.`, `Turn him to face the well.`],
      when: [{ if: FIELD('stands'), text: `"He was in it, you know. Gerald was," he tells you. There's a clean hole in the coat, front and back. "They came with wagons and paper, and it got dark, and somebody shot him. He never moved. I've been telling everybody."` }],
    },
  ],
  labourer: [
    { // a man of twenty-nine, hired by the row
      open: `"I'm paid by the row," he says, hoeing. "So if I slow down, then that's you."`,
      after: `"You're about a turnip and a half, so far. Go on."`,
      back: `"Here comes my wages, going the other way," says the hired man. But he stops, and he leans on the hoe.`,
      asks: [
        [`What do they pay?`, `"Two meals and a Toll, and they make you lie down when the sun's on the glass. You have to! Somebody comes round and looks at you to see that you're lying down. I've been worse treated by people with more money."`],
        [`What do you make of them?`, `"They mean it. I can't get used to it. I did a year on the docks at Meridian, and I never heard anybody mean anything there till after dinner."`],
        [`Where do the tracks go?`, `"That way it's the bridge, and that's two days, and they'll have twelve off you. That way it's the city, and that's three. I've done both. I came back here for the lying down."`],
      ],
      bye: [`I'll let you earn.`, `Lie down. I'll tell them that I looked.`],
    },
  ],
  settler: [
    { // a girl of seven
      open: `"I can do the sky-song," she says. "Do you want all of it, or only the loud bit?"`,
      after: `"I can do it quieter," she offers. "But it isn't as good."`,
      back: `"I've got a new loud bit," says the small girl. "It wasn't in it. I put it in."`,
      asks: [
        [`Only the loud bit.`, `It's loud. Over on the far side of the green somebody drops a bucket. "There's another loud bit," she says, "but you've got to wait for it."`],
        [`Who taught you that?`, `"Nobody. It was already on when I got here."`],
        { if: ILL, q: `Which trough do I drink from?`, a: `"The one with the moss on. The other one's cleaner," she says, "but you mustn't."` },
      ],
      bye: [`I'm saving it for later.`, `That was very loud.`],
    },
    { // a girl of twelve
      open: `"I'm not allowed to talk to strangers," she says. "Petra says so. But you've been stood there for a minute now, so you're not one. It's about a minute."`,
      after: `"You're all right," she decides again. "What?"`,
      back: `"You were gone for ages. You'll have to stand there again," the girl says. "It doesn't keep." She counts you in, under her breath.`,
      asks: [
        [`What do you want to do, when you're older?`, `"Go over the planks at the bridge, with my eyes shut. I've been practising, on the wall of the yard. I've only fallen off on the side that doesn't matter."`],
        { if: ILL, q: `Is somebody ill here?`, a: `"Wyn. She had a drink out of the wrong trough, and now her hands go. She said that it tasted of pennies." She thinks. "How does she know what a penny tastes of? I asked her that, and she wouldn't say."` },
        [`Are you two sisters?`, `"No! She just stands next to me." The smaller one is standing next to her. "She's been doing it since the spring. I don't mind it."`],
      ],
      bye: [`I'll be a stranger again, then.`, `Keep your eyes open. On the wall.`],
    },
    { // a girl of eleven
      open: `"I'm not playing," she says. "I'm the one who says who's out."`,
      after: `"I'm still watching them," she says, and she is. Without turning her head: "Out! Go on, what?"`,
      back: `"You're still out," she says. "I haven't forgotten. It's just that nobody's thought of a way to get you back in."`,
      asks: [
        [`Who's out?`, `"You are. You've been out ever since you came in at the gate. It's all right, you're allowed to watch."`],
        [`What's the game?`, `"Wardens. Somebody stands still and says your name, and if she gets it right then you're caught. So we've all got different ones on. I'm Elder Mason."`],
        [`Where does Elder Mason think you are?`, `"Hoeing," says the girl. She slides down a little on the bench.`],
      ],
      bye: [`(Go, being out.)`, `Good day to you, Elder Mason.`],
    },
  ],
  drifter: [
    { // a woman of twenty-four, camped by the lane
      open: `"They fed us first." She says it like somebody turning over a coin. "They'd not had theirs. They fed us, and then they had theirs. I keep looking for what's wrong with it."`,
      after: `"I'm only sitting. They told me to sit. I'm no good at it. What was it?"`,
      back: `"I got up at dawn and I looked at the sky," she tells you. "On purpose. Nobody asked me to. Don't say anything to my brother."`,
      asks: [
        [`Have you found it yet?`, `"It could do with some salt," she says, after real thought. "That's as far as I've got."`],
        [`Where have you come from?`, `"The Sump. It's two lots of people who can't stand each other, and a hole, and the guild pays the both of them to dig in it. My husband stopped there. He'd found something that he was good at. It was the not standing people."`],
        [`Are you going to stay?`, `"There's a corner of the yard that wants digging over. I said I'd do that before we went. That was five weeks ago." She looks at her hands. "I've started on another corner."`],
      ],
      bye: [`Sit. It gets easier.`, `I won't tell your brother.`],
      when: [{ if: BURNED, text: `"They fed us first," she says. The hall is a black frame, and there's a pot on a stone in front of it with a line of people. "It was all gone, and they'd the one sack left. And that woman came down the lane with it. To us, first. I had to go behind the wall."` }],
    },
    { // a lad of eighteen
      open: `"Is there anything to do round here," says the boy by the fire, "that isn't beans?"`,
      after: `"I've nothing on," he says. He looks at the field with dislike. "They've not started picking."`,
      back: `"I did a row," he says, as if you had accused him of it. "I was bored. It was only the one row."`,
      asks: [
        [`What did you do before?`, `"I was a lamp. In the tunnel, at the Sump. You stand there and you hold it. They'd shout 'Lamp!' and I'd say, 'What?' It got so that I'd answer to it."`],
        [`Where would you sooner be?`, `"In the city. It's lit up all night, and they never run out of anything, everybody says so. I've been as far as the wall of it. You've got to have a card. And to get a card you've got to know somebody who's got a card."`],
        [`You might get to like it here.`, `"I know." He pokes the fire. "That's what I'm afraid of."`],
      ],
      bye: [`I'm told that there's squash.`, `Good night, Lamp.`],
    },
  ],
});

const FEUD = NOT(F('sp_feud_outcome')), UNITED = F('sp_united');

export const SUMP = place('sump', {
  raider: [
    { // a man of thirty-six, Grel's
      open: `"You came across the bowl," he says. "You walked on my bit of it. I'm not angry about it. I'm only letting you know whose it was."`,
      after: `"I've not finished being civil. Go on."`,
      back: `"That's twice you've been on it," says the man by the fire, and he moves over so that you can sit down.`,
      asks: [
        { if: FEUD, q: `What's the quarrel about?`, a: `"They had our lamp." He sees your face. "There's years of it, there's more to it than that. There's a tunnel. But if you're asking what gets me up of a morning, it's the lamp."` },
        [`What do they pay you for?`, `"Forty feet a week, on the fourth day, in scrip. The guild counts it in feet. So when they come round to measure, it's always my cousin who paces it. She's got very small feet."`],
        [`Where would I sleep?`, `"You don't want to be in the bowl, at night. There's the south rim, that's nobody's. There's a guild lad up there with a box on wheels and a horse. He'll not mind you. He talks to the horse all night, though."`],
      ],
      bye: [`I'll walk round, next time.`, `Which bit was it?`],
      when: [{ if: UNITED, text: `"They brought it back." There's a lamp on the crate next to him, and he has cleaned the glass. "They walked right over with it, in broad daylight, and said was this ours. I'd had a whole speech ready for that. I just said, 'Yes. Ta.'"` }],
    },
  ],
  drifter: [
    { // a woman of forty-four, with a sister on the other rim
      open: `"Do you see a tent over there with a blue patch on?" She shakes out a cloth over the edge of the rim. Across the bowl, very small, somebody shakes out a cloth. "That's my sister. Don't look."`,
      after: `She gives the cloth another shake, and waits, and nods at whatever it was. "What did you want?"`,
      back: `"She's got a cold," the woman says, folding up her cloth. "It was two and then a long one. That's a cold."`,
      asks: [
        { if: FEUD, q: `Can't you just walk over?`, a: `"It's sixty yards. They'd a falling-out about a rope, and her man was on that side when it stopped. I've written to her. It goes by way of Ninebridge, and it's a fortnight. I can see her get it."` },
        [`What do you live on, here?`, `"It's what Openfield sends up, when there's scrip. When there isn't, it's what Openfield sent up last week. We've a woman who can do eleven things with a squash. You'd not want to meet nine of them."`],
        [`What's down the hole?`, `"Drains. I've washed those men's shirts for six years. I don't need anybody to tell me what's down there."`],
      ],
      bye: [`I'm not looking.`, `Tell her to keep warm.`],
      when: [{ if: UNITED, text: `There are two of them. They have the same nose, and they're sitting on the one crate, not speaking. "All that time I'd been saving things up to tell her," says the one with the cloth, "and I've done it all by dinner time." The other one blows the nose.`, then: `"She's been stopping with me," she says. "She folds it wrong. She's always folded it wrong. I'd forgotten." She shakes the cloth out over the edge, for no reason; and there's nobody over there to do it back, and she laughs.`, after: `"I'm only folding," she says. "There's twice as much of it, with two. What did you want?"` }],
    },
    { // a man of twenty-one, on watch
      open: `"That's three today," he says, and makes a mark on a post. "There was you, there was a crow, and then there was you again, only closer."`,
      after: `"Quiet, isn't it? I've started to enjoy it. That's when they take you off."`,
      back: `He counts back along his marks with a finger. "I had you down as a crow," he says. "I'll change it."`,
      asks: [
        [`Where does the tunnel go?`, `"In, and then there's a turn. After the turn you're not to have a lamp. It's the gas. I've noticed that it's always somebody else who saw what the gas did."`],
        [`Is it true that there's a door?`, `"Everybody's got a door. It's at a hundred and sixty feet, or it's two hundred, and there's a number on it, or it's a skull. Nib says that Nib's touched it. Nib says a lot of things."`],
        [`Does anybody cross the bowl in the dark?`, `"There's one who does. It's about so high, and it's got a sack with it. I've not mentioned it to a soul." He looks at the post. "I've mentioned it to you, now."`],
      ],
      bye: [`Put me down as a crow.`, `I never heard it.`],
    },
  ],
  labourer: [
    { // a man of thirty-two, a digger, half of a tent
      open: `"You look like a fair sort of person," he says, and points at a tent with a stick lying down the middle of it. "Which half would you say was the bigger?"`,
      after: `"He's moved the stick," the man says. "He did it while I was looking at you. What?"`,
      back: `"I measured it," he tells you, low. "It's in feet. He says whose feet."`,
      asks: [
        [`What's Hesk like to work for?`, `"He's clever. He draws it all up on the wall, and he stands there, and he looks at it. I worked for a stupid man, once. We were always home before dark."`],
        [`How far in have you got?`, `"A hundred and forty foot. It's up in chalk, at the mouth. It's been a hundred and forty since the spring, though, because we ran out of chalk."`],
        [`Is it worth it?`, `"I had a trade. I was a roofer. And then I came to a place where everybody lives in tents, to dig a hole." He lets you look at that from several sides. "It was very good money, the way that they put it."`],
      ],
      bye: [`They're exactly the same.`, `It's his. By about a foot.`],
    },
    { // a man of thirty-two, a digger, the other half
      open: `"What would you say this was?" It's brown, and it's about as long as a hand. "I've asked everybody on this rim. And I can't ask anybody on the other one, can I?"`,
      after: `He has got another one out to show you. It might be the same one. "Go on, I'm listening."`,
      back: `"I'm up to twelve of these now," he says. "I've started to dream about what they're off."`,
      asks: [
        [`A hinge?`, `"But off what? That's what gets me. If you've found a hinge, there's a door. And I've dug all round it, and there isn't a door. There's only more hinges."`],
        [`What do you get for a day's scrap?`, `"It goes by weight. So there's a skill to it, and the skill is wet sand. You're not from the guild, are you?" It has come to him rather late.`],
        [`What will you do with the money?`, `"I'm going to put a clean shirt on, and go up to Ninebridge, and buy something that I don't need off somebody who's pleased to see me."`],
      ],
      bye: [`It's a spoon.`, `I'm not from the guild. You're lucky.`],
    },
    { // a man of twenty-three, on the edge
      open: `"Don't lean out," he says. He's leaning out. "They can see you if you lean out."`,
      after: `"There's one of them leaning out," he reports. "Don't wave. What was it?"`,
      back: `"It's quiet over there. I don't like it," he says. "I didn't like it when it was noisy, either."`,
      asks: [
        { if: NOT(F('sp_tunnel_open')), q: `How would I get down there?`, a: `"You'd need a yes off Hesk, or else one off Grel, and either way you'll pay for it. And I'd not tell the one that you've been to see the other."` },
        [`What does the guild want with it?`, `"They don't say. There's a neat young fellow who comes up with the money on the fourth day, and he's never once looked in the hole. You'd look, wouldn't you? If you were paying for it?"`],
        { if: FEUD, q: `Have you tried talking to them?`, a: `"I shouted good morning. I did! It went all the way over there, and I could see them passing it along the rim to try and work out what I'd meant by it."` },
      ],
      bye: [`(Lean back.)`, `Good morning to both sides.`],
      when: [{ if: UNITED, text: `"I shook hands with one of them. It's just a hand," he says. He's sitting on the edge with his legs over it, where anybody could see him. "I'd thought that there'd be more to it."`, then: `"They've asked us over for our dinner," he says. He's got a clean shirt on, and he isn't happy in it. "What do you *say* to them? I've only ever shouted."`, after: `"I'm not keeping an eye on anything," he says, surprised. "I'm just looking. What was it?"` }],
    },
  ],
});
