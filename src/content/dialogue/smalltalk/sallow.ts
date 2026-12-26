import { ALL, DEAD, F, NOT, WARM, place } from './lib';

/** The Sallow, out of the towns: the overpass, the toll wall, the dead windpumps, the salt, the orchard, and the Wheel's ring. */

const KESSLER = NOT(DEAD('npc_rd_01')), FOUGHT = F('tribute_outcome', 'fought');

export const OVERPASS = place('overpass', {
  street: [
    { // a man of forty-nine, at the pot
      open: `"It was a hare," he says, stirring. "Now it's a hare for forty. Don't look for it. You'll only upset yourself."`,
      after: `He tastes it, and looks at the spoon for a while afterwards. "Go on. I'm not going anywhere, and nor's this."`,
      back: `"It's the same pot," says the cook. "It's always the same pot. I'm not sure that I could get it off now if I tried."`,
      asks: [
        [`Who eats first?`, `"The dogs. The ones with four legs. Then the hall, and then whoever's bled this week. I go last, and I eat it out of the pan. I've worked it out, and I get more than anybody."`],
        [`Where do you get your water?`, `"There's a tank, and there's a town's name on the tank. I can read, so I fill the bucket from round the other side."`],
        [`How long have you been here?`, `"The guild took my cart, and I came in under the road to get out of the sun. Perpetua says it's eleven years. She keeps all of that in her head. I offered her a Toll to say that it was ten, and she wouldn't."`],
      ],
      bye: [`I've eaten, thanks.`, `Good luck with the hare.`],
    },
    { // a man of twenty-two, in debt
      open: `"You're not from the guild, are you?" He has a hand on the pier, ready to be round the other side of it. "Say you're not. You don't have to mean it."`,
      after: `"I'm all right if I can see the road. Go on, I can see it."`,
      back: `"It's you. That's fine, then. You're not them," he says, a little out of breath. "I count to three before I run. It's got me into trouble, that three."`,
      asks: [
        [`I'm not. What do you owe?`, `"Thirty, when I signed. Then there's the keeping of the thirty. It was fifty-five when I ran. Somebody at Ninebridge has got a bit of paper with my name on it, and as far as they're concerned that's me. This is only what got away."`],
        { if: KESSLER, q: `Do they let you stop here for nothing?`, a: `"You carry what you're told to, you don't touch the tank, and you're at the fire when Kessler does his count. If there's one short he goes out and looks. Nobody's looked for me before who didn't want money."` },
        [`What do they do for fun?`, `"They race the dogs, when Perpetua says it's a race day. Right down the old road. I had a Toll on one that was called Regret. It came over, after, and it was sick on my foot."`],
      ],
      bye: [`I'm not from the guild.`, `Take your hand off the wall. Breathe.`],
    },
    { // a man of thirty-one, who likes a sign
      open: `"Hands," he says, and he looks at yours, both sides. "No, you're all right. That's not the rule. That's the gate, for the rule. I just like to see who's done any work."`,
      after: `"You've got a callus there that I can't place. Go on, what?"`,
      back: `"Exit Fourteen," he says, looking up at the sign, as you might at a photograph of somebody. "It never says what to."`,
      asks: [
        [`What was this place?`, `"There was a road up there with that many cars on it that they had to give them numbers for where to get off. Fourteen's this. I think about it a lot. All of them, sat up there in a line, waiting to get down here."`],
        [`Where do the roads go now?`, `"That way there's a wall, two days, where they charge you for the road. That way there's Shale, one day, where we do. It's the same thing, but they've got a stamp."`],
        [`Do you ever get visitors?`, `"There's you. There's Wheel people, when the ring comes by this side. And there was a man once who thought that we were an inn. Nobody liked to tell him. He had two nights, and he left something for the staff."`],
      ],
      bye: [`They're only hands.`, `I'll ask to be let off at Fourteen.`],
    },
  ],
  raider: [
    { // a man of forty-six, with a dog
      open: `"That's Duchess. She doesn't like you." The dog has not moved, and has not blinked. "Don't take it to heart. She doesn't like me, and I was there when she was born."`,
      after: `"Slowly. She doesn't mind talking, it's elbows. What?"`,
      back: `"She remembers you," says the man with the dog. "That's not a good thing or a bad thing. It's a thing that she does."`,
      asks: [
        [`How many have you got?`, `"Dogs? Nine. Of the other sort there's about forty. They get counted every night, out loud, and if there's one missing then somebody's got to put his boots back on. The nine have never been one short."`],
        [`What do they eat?`, `"What we don't, and before we do. It's a good rule. If you want somebody to be awake for you at four in the morning, then you want it to be somebody who's had their supper."`],
        [`Would you really set her on someone?`, `"I've never had to. I say her name, that's all. I say it in a worried sort of a voice." He does it for you, quite softly: "Duchess." You find that you have taken a step back.`],
      ],
      bye: [`(Leave, without any elbows.)`, `Good dog.`],
      when: [{ if: { rep: { faction: 'rust_dogs', respect: 20 } }, text: `"Look at that," he says. The dog has got up. She has walked over, and she has leaned on you, once, with her whole weight, and gone back. "She's not done that to me since the spring. What have you been doing?"` }],
    },
    { // a man of forty-nine, who has robbed better
      open: `"You've got nothing that I want. I had a look when you came in." He is quite nice about it. "Don't be hurt. It's only that I've got the eye."`,
      after: `"I've got all day. That's what the job is, nobody tells you. It's nearly all sitting."`,
      back: `"No, still nothing. You could do with a better coat," he says. "I'm telling you as somebody who'd take it."`,
      asks: [
        [`What is worth robbing, then?`, `"Guild wagons; so they're guarded. That only leaves people, and people haven't got anything. It's a rotten trade, if you look at it. Shale's different. Shale's more of a bill."`],
        [`Does it ever trouble you?`, `"There was a woman who had her ring off and in my hand before I'd asked. She thought that it'd make me kinder. And it did. I gave it her back. I've been cross about that for nineteen years."`],
        [`What'll you do when you're old?`, `"I'm forty-nine." He waves an arm at the piers, the smoke, the underside of the road. "This is it. This is me with my feet up."`],
      ],
      bye: [`I like this coat.`, `I'll look out for a better one.`],
      when: [{ if: FOUGHT, text: `"Some of ours went up to Shale for the water, and you were stood on the other side of it. I used to drink with two of them." He has not raised his voice. "I'm not going to do anything. I'd just like you to know that I thought about it."`, then: `"Sit where I can see you," he says. He has left a place empty on either side of him. "That's not for you. That's where they'd be." He looks at your coat, from habit, and gives it up.` }],
    },
  ],
});

export const TOLLHOUSE = place('tollhouse', {
  drifter: [
    { // a woman of thirty-four, waiting on the caravan
      open: `"Twelve to ride," she says. "I've got nine. I've got nine, and a really good spoon." She shows you the spoon. She has plainly been showing it to people for some days.`,
      after: `"Have another look at it, if you like. It's got a pattern. Go on, what?"`,
      back: `"Ten!" says the woman with the spoon. "I found one. It was in my boot. I thought that I'd a stone in there, I'd been walking on it since Shale."`,
      asks: [
        [`Could you walk it?`, `"It's three days to the bridge, if nothing happens. That's what they all say, 'if nothing happens', and then they give you a look. I'll walk it if the spoon doesn't go."`],
        [`Couldn't you work your passage?`, `"It's guard, cook or carry. I can't shoot, I've got a back, and they let me have a go with the pot on Thursday. So there's just the spoon."`],
        [`What's at Ninebridge?`, `"My sister. Her last letter is, at any rate. There's a market there where they'll sell you what's going to happen, she said, and she sounded very taken with it. That was a year ago. I'd like to know what she bought."`],
      ],
      bye: [`It is a good spoon.`, `I hope that nothing happens.`],
    },
  ],
  labourer: [
    { // a lad of nineteen, a guild hand
      open: `"I joined up to see the world," he says. He has a broom. He looks along the wall to the left, and then along it to the right. "That's the world. I've swept it."`,
      after: `"I'm meant to look busy." He sweeps a bit of the yard that he has already done. "Go on."`,
      back: `"I did that side today," says the sweeper. "I thought, I'll do that side first, for once. It didn't make any difference."`,
      asks: [
        { if: ALL(NOT(F('th_debtor_freed')), NOT(DEAD('npc_th_06'))), q: `What did the man in the cage do?`, a: `"He mended the pump, and then he told them that they'd paid him short. And they had. It's being right that costs you extra. It's thirty-five if you wanted him out; you'd see Rask, at the shelf."` },
        [`Where are you from?`, `"Up by the railway. My mum thinks that I'm in the city. I write and tell her all about it." He leans on the broom. "She's started asking what the food's like. I'll have to find somebody who's been."`],
        [`What's the wall for, do you think?`, `"It's to keep this bit of road away from that bit of road. They're the same underneath. I've been down and looked, there's a drain."`],
      ],
      bye: [`You've missed a bit.`, `Tell her that the food's grey.`],
    },
    { // a lad of twenty, stuck on the wrong side of twenty Tolls
      open: `"Twenty. To walk through a gate." He's lying on his back on a crate. "I've worked it out. It's a Toll a step. I could do it in twelve, if I jumped."`,
      after: `"I'm still here. Obviously I'm still here."`,
      back: `"I've got it down to eleven," he says. "Steps. I've been practising, over there, where they can't see."`,
      asks: [
        [`Is there no way round?`, `"The concrete stops, up at the north end, and after that it's wire. I got half my trousers over it. You can see them, if the sun's right."`],
        [`How often does the lamp come by?`, `"About a minute. I sat and I sang to it, and you get to the end of the second verse. Then now and again it'll come back early, for no reason at all, and that's the one that you remember."`],
        [`What'll you do on the other side?`, `He gives it some thought. "I'd have a look at this side," he says. "From there."`],
      ],
      bye: [`Keep up the jumping.`, `I'll give your regards to the trousers.`],
    },
    { // a man of twenty-four, a carter
      open: `"If Kamara asks, I'm greasing the axle." He has his back against the wheel and a tin plate on his knees. "And if the axle asks, I'm having my dinner."`,
      after: `"Sit down, or stand where you'll block the view. What do you want to know?"`,
      back: `"Still greasing," says the carter, with his mouth full.`,
      asks: [
        [`When does the caravan go?`, `"When the guild says, and that's every three days, about. It's twelve to ride, and she'll want to see a stamp. There's always tea, stamp or no stamp. It's the only thing in this place that hasn't got a rate."`],
        [`Is it a safe road?`, `"It's an insured road. That's not the same. If you're robbed on it then they pay you, and there's a form, with a drawing of a person on it, and you put a cross where."`],
        [`Which bit of it don't you like?`, `"Where the track goes off north to the hill with the mast. If the wind's wrong then you get a voice. It isn't singing and it isn't asking for anything. The mules won't walk past it, so we all start telling jokes."`],
      ],
      bye: [`I never saw you.`, `You've got grease on your dinner.`],
    },
  ],
  settler: [
    { // a woman of forty-four, camped outside the wall
      open: `"We're not begging," she says. Her wrists are the widest part of her arms. "We're only sitting down next to a road, and some people that walk on it have got pockets."`,
      after: `"It passes the time, talking. It doesn't use anything up. Not much."`,
      back: `"Still sitting," says the woman by the road. "You can put that down in the ledger. Bearer, sitting, no goods."`,
      asks: [
        [`Why don't you go through?`, `"It's twenty a head. There were three of us when we got here, and it was sixty." She looks at the wall for a bit. "It's got cheaper. That's one way that you can look at it."`],
        [`What do you live on?`, `"Kamara's tea. What drops off a cart. When they change the guard there's one of them who throws his crusts over the wall, up at the far end, and he shouts out that it's for the birds. There aren't any birds."`],
        [`Where did you walk from?`, `"We'd a farm on the edge of the pan, and the well went to salt. You don't notice it for a week. You think that it's your own mouth."`],
      ],
      bye: [`I'll let you sit.`, `I'm sorry about the third.`],
    },
    { // a woman of thirty-six, a forger in training
      open: `"Have you got a pass on you? I don't want it. I only want to see how he does the tail on the nine." There is ink all up her thumb.`,
      after: `"Say it to the top of my head, I've got to finish this line. What?"`,
      back: `"He says that I'm coming on," she tells you. "The clerk does. 'Wrong hand, right spelling.' That's the first time that he's mentioned the spelling."`,
      asks: [
        [`You're forging passes?`, `"I've done fourteen. He looks at it, and he says 'Wrong hand', and he gives it me back so that I can see where I went wrong. I think that he's the only one here who likes his work."`],
        [`Why not turn round and go home?`, `"It's two days to Shale. We did it in four, and that was with something inside us." She blows on the ink. "It'd be a very good reason to learn to write, if anybody asked."`],
        [`Doesn't anybody inside help?`, `"The clerk takes complaints, if they're in writing, and there's a charge for the paper. So I did think of forging the paper."`],
      ],
      bye: [`Mine's got somebody's thumb on it.`, `Watch the tail on that nine.`],
    },
  ],
});

export const WINDPUMPS = place('windpumps', {
  drifter: [
    { // a man of twenty-seven, after the bearings
      open: `"If it's yours, then I was only looking after it." He has both hands behind his back, and something heavy in them.`,
      after: `It's a bearing. He has decided that you may see it. "Go on, ask. I've got all of them to do before the sun gets round."`,
      back: `"You again. I've had another two since," he says, and he opens a rag to show you, as proud as a hen. "Listen to that spin. Nobody's listened to that for sixty years."`,
      asks: [
        { if: NOT(F('wp_pumps_freed')), q: `What are you taking?`, a: `"Bearings. Marit's had the copper, and she'll tell you so herself, from the top of something. She doesn't want anything that's round. The Wheel gives me two Tolls for a good one."` },
        [`Whose were they, these pumps?`, `"Farmers'. They went to bed one night with six pumps, and in the morning they'd none, and so they walked off and started Shale. That's sixty years back. There's a hare that comes to this trough every evening and looks in it."`],
        [`Where do you sleep out here?`, `"Under number two. I wouldn't go under number four; it leans. It's leaned ever since I've been coming. But I've never known it to lean back."`],
      ],
      bye: [`It isn't mine.`, `I'll keep out from under number four.`],
      when: [{ if: F('wp_pumps_freed'), text: `"They were going round!" He is standing well back, with his hat held on. "All six, all at once. I was up there with a spanner in it. I've come down. I want you to see that I've come down."`, then: `"I'm living off string," he tells you. "You can't take a bearing out of a thing that's going round. I tried it. I've still got the thumb." He watches them. "It does make a lovely noise, though, when they've all of them got one *in*."`, after: `He has his head on one side, listening to the pumps. "Number four wants grease," he says. "Not that I'd know. Go on, ask."` }],
    },
  ],
  labourer: [
    { // a woman of forty
      open: `"Don't stand under me," she says. She's on the ground. "I'm not up there yet. But I'm going, and I like to have said it."`,
      after: `"I'm still not up there. Ask while you can."`,
      back: `"I went up," says the woman, "and I came down, and I counted my fingers. That's what I call a morning."`,
      asks: [
        [`What does the brass plate say?`, `"Network 4. It's on every one of these, and it's on the pumps at Shale, and there's a box at Dry Wells that's got it on. I don't know who Four was. He got about."`],
        { if: NOT(F('wp_pumps_freed')), q: `Could they be made to work?`, a: `"There's a concrete box over there with six levers in it. I put my whole back into one of them, and it went about a hand. And then it went back, by itself. I don't care for a thing that does that."` },
        [`Whose are the ruts, over there?`, `"The Wheel's. They stop under the long hill, four days at a time. You want to have something to swap. And you don't want to touch the horses."`],
      ],
      bye: [`I'll stand over here.`, `Count your toes as well.`],
    },
  ],
});

export const SALTPAN = place('saltpan', {
  settler: [
    { // a woman of fifty-five, thirty years a cutter
      open: `"Don't look straight at it." She pulls your hat brim down, or where a brim would be. "Look at it through your lashes, or you'll be looking at nothing for a week."`,
      after: `"Lashes," she says. "What was it?"`,
      back: `"You've been squinting," says the salt cutter. "Good. You'll have lines like mine, and you'll be able to see them in the glass."`,
      asks: [
        [`How do you stand it out here?`, `"You start in the dark, and you cut till the sun's on the back of your neck, and then you stop. That's all there is to know. I've been thirty years at it. I've had two husbands, and just the one saw."`],
        [`What happened to that truck?`, `"It's guild. It came over from the south, in the night, going like the clappers, with nothing after it that I could see. And then it lay down. I thought that somebody would come and ask us. Nobody's come and asked us."`],
        { if: NOT(F('hound_for_shale')), q: `And the thing in the ring?`, a: `"We don't cut on that side." She goes on with her saw. After a bit she says: "It turns its head. I said to Luca, it doesn't, it's the heat. But I've moved my hat, and it turns its head."` },
      ],
      bye: [`(Go, looking at your feet.)`, `Through my lashes. Thank you.`],
    },
    { // a man of forty-seven
      open: `"I don't suppose that you've any water that you're not selling?" He looks at your face, and nods. "No. Nobody has. It's always worth asking, though, isn't it?"`,
      after: `He licks his lips, and is sorry that he did. "Go on, I'm listening."`,
      back: `"I'm not going to ask again," he says. He has a go at not asking. It is terrible to watch.`,
      asks: [
        [`Where does it all go, the salt?`, `"To Shale, and then up the toll road on the Wheel's wagon. I sell it by the block. And I've seen it where they sell it by the pinch. I try not to do the sum when I'm holding the saw."`],
        [`What does it do to you?`, `"It gets the eyes first. Then it's the hands; I can't hold a cup, for the cracks. My wife's stopped putting any in the soup. She says that she just gets me to stir it."`],
        [`Is there anything out here at night?`, `"There's no telling. We're off the pan by four. My father stopped out once for a bet, and he never said what it was; but he'd get up from the table if anybody whistled."`],
      ],
      bye: [`Sorry. I've only what I need.`, `Look after those hands.`],
    },
  ],
  labourer: [
    { // a woman of twenty-two
      open: `"Is it true that there's places where water just drops on you?" She holds her hand up. "I know. I know that it's true. I only like hearing somebody say so."`,
      after: `"Say it again, about the water. No, go on, ask me what you were going to."`,
      back: `"I dreamed about it," says the girl with the saw. "I was stood there with my mouth open. And I woke up, and I was."`,
      asks: [
        [`It's true. It falls out of the sky.`, `"And nobody owns it? It just lands on you?" She thinks about that for the whole of a block of salt. "I'd be no use to anybody. I'd go outside and I'd never come back in."`],
        [`Would you go and see?`, `"There's a train from Four Ways that goes up there. North, where it's trees. I've got eleven Tolls. I had fourteen, but I needed a hat." It is a very big hat.`],
        [`Who do you cut for?`, `"Us. Whoever's got a saw. The guild did send a man to sell us the pan. He'd got it all drawn out, with a line round it. Kim asked him could he show her the line. He was out there for ages."`],
      ],
      bye: [`It's true. It drops on you.`, `I like the hat.`],
    },
  ],
});

export const ORCHARD = place('orchard', {
  pilgrim: [
    { // a woman of thirty-five
      open: `"Twelve. You can count them, everybody does." She waits while you count. "Don't look at the thirteenth, over by the wall. We're not saying anything about the thirteenth."`,
      after: `"You can stay in the rows if you walk where I walk. What was it?"`,
      back: `"Still twelve," she says at once, much too quickly, and she steps to one side so that you can't see the wall.`,
      asks: [
        [`What about the thirteenth?`, `"I said that we weren't saying." She lasts about as long as it takes to fill a can. "It's a bud. Or it's a blister. He goes out and stands by it at night, and he thinks that we're all asleep."`],
        [`Is this all you do, water trees?`, `"We bury people. It's at the foot of the rows, if they've asked for it. It isn't grim. There's a man here who never had a kind word for anyone in his life, and you should see the blossom on him."`],
        [`Does anybody live up here?`, `"There's Brother Anselm, and Hanne, and Dun, and whoever's hiding from something. There's a fire and there's a tent. You'll be given a hoe, mind. It's the only thing that we're strict about."`],
      ],
      bye: [`Twelve. I make it twelve.`, `I never saw a thirteenth.`],
    },
  ],
  labourer: [
    { // a man of thirty-six, a waller
      open: `"I'm not Choir, I'm the wall," he says. "They pay me in soup, and I pay them in wall. It's come out about even, so far. It's thin soup."`,
      after: `He turns a stone over, and over again, and puts it back where he got it. "It'll come to me. Go on."`,
      back: `"I took a yard of it down again," says the waller. "I wasn't happy with it. Nobody asked me to be happy with it. That's how it gets you."`,
      asks: [
        [`What's the matter with it?`, `"It's low. There's a bit on the north side where somebody's had the top off, and put it back like a child would. I said, 'Brother, shall I build it up?' He said, 'No. Leave them a way out.'"`],
        [`Do you believe in any of it? The sky?`, `"When I'm up a ladder I do. They're all right. They feed you first. I've done walls for the guild; and they gave me a bill for the time that I'd spent looking at it."`],
        [`Is that well any good?`, `"It's the best in the Sallow. It's never been near a pipe. It tastes of stone, and I'm a man who likes stone. Watch your knuckles on the windlass, that's all, and pull more than you think."`],
      ],
      bye: [`It looks like a wall to me.`, `I'll try the well.`],
    },
    { // a man of thirty-five, on the buckets
      open: `"Eighty-one," he says, and puts down two buckets. "He tells me that it's not a competition. I know that it isn't. The tree's winning."`,
      after: `"If I don't pick them up again now then I never will. Quick. What?"`,
      back: `"A hundred and four," says the man with the buckets. "I'm not telling you which day."`,
      asks: [
        [`What's the fruit like?`, `"It's sour. It's like being told off." He looks along the row. "And then you'll want to be told off again. I can't explain it."`],
        [`Who gets to eat it?`, `"It goes down to the tents at Shale, for whoever's lying in them. And the pips all come back up here in a twist of paper, and he counts them. He's never been one short. I think they're afraid to."`],
        { if: NOT(F('or_thieves_caught')), q: `Do you have any trouble up here?`, a: `"There's hares. And there's something that comes over the wall that isn't a hare, and it only takes the green ones. You ask Hanne, she hears it. I'd hear it myself, but by night I'm dead."` },
      ],
      bye: [`I'll not hold you up.`, `Give it another drink from me.`],
    },
  ],
});

export const WHEEL = place('wheel', {
  nomad: [
    { // a man of forty-nine, one of two arguing
      open: `"He says it was at the orchard, and I say it was at Dry Wells." He has turned round and put his whole face to you. "You weren't there. That makes you the fairest person we've got."`,
      after: `"We've left it. We'll have it again after supper. What did you want?"`,
      back: `"It was at Dry Wells," he tells you, low and quick, before the other one can turn round.`,
      asks: [
        [`What was?`, `"Where the wheel came off. He says that he held up the wagon, and I say that it was me. That's nine years ago. If we ever settle it, then I don't know what we'll talk about."`],
        [`What do you do, when you stop?`, `"Water the horses. Mend things. Have this argument. Then when it's time she gets up off her blanket, and you've got as long as it takes to lace a boot, and if you're in a boot at the time then so much the better."`],
        [`What does the Wheel want from a town?`, `"Nails. Rope. People who don't ask. And news, if it's bad. You can't get anything for good news."`],
      ],
      bye: [`I'd say it was the orchard.`, `Dry Wells. Definitely.`],
    },
    { // a man of thirty-one, the other of the two
      open: `"Don't you listen to him. I was under the wagon," he says. "I ought to know who was holding it up. I was the one that it was being held up off."`,
      after: `"I'll say one thing for him. No, it's gone. What was it you wanted?"`,
      back: `"The orchard," he says, over the other man's shoulder, without any voice, making the shape of it.`,
      asks: [
        [`What was it like, under there?`, `"Quiet." He thinks about it. "You could hear him deciding."`],
        [`How does somebody join you?`, `"You ride along till somebody says 'kin' and nobody says no. We've a man who's been two years at it. It's not that anyone's said no. It's that no one's said anything, and he's too proud to cough."`],
        [`How do you get on with the guild?`, `"They tax the road, and we go next to it. You'd not think that would work. They'd not think so either, if one of them ever got down off the road to have a look."`],
      ],
      bye: [`Dry Wells, he says.`, `He did hold it up, though.`],
    },
    { // a man of twenty-eight, on watch
      open: `"Stand there a minute. No, there. That's it." He turns his collar down. "That's the wind off my neck. You can stop as long as you like."`,
      after: `"You moved," he says. You move back. "Ah. What did you want to know?"`,
      back: `"There's my wall," says the man on watch, and he shuffles round until you are between him and the weather.`,
      asks: [
        [`What are you watching for?`, `"The Dogs, if they're hungry. The guild, if they're bored. Dust, that's what you'd see. If it's got a bend in it then it's wind, and if it's coming straight then it's somebody."`],
        [`Where does the ring go?`, `"Shale, and then over to Dry Wells, up under the orchard, and round on the overpass side, and then it's Shale again. If you miss us you can just stand still. We'll come round."`],
        [`Don't you ever want to stop?`, `"There's one of us who does, and he'll tell you so if you stand next to him. I did try it. I had a night in a bed, in a house, and I lay there right till the morning, waiting for it to pull off."`],
      ],
      bye: [`I'm not a wall.`, `Turn your collar up.`],
    },
    { // a man of twenty-five, on harness
      open: `"Pull on that. Harder." It is a strap, and the other end of it is in his teeth. He takes it out to look at your hands. "You've got a guest's hands," he says.`,
      after: `"Keep pulling. You can pull and talk."`,
      back: `"You can have the other end," he says, generously, and you find that you're holding the strap again.`,
      asks: [
        [`What's it going to be?`, `"It's harness. It was out of a car. They had one each, everybody, to strap them in with. It's the best webbing there is." He gives it a tug. "I don't know what they thought was going to happen to them."`],
        [`Could I have a look at the horses?`, `"From the front. And don't ask Mirren. If you just go and stand there then she'll let you, but if you ask her then she's got to think about it."`],
        [`How many have you got?`, `"Four." He looks over at the line before he goes on. "It was six, last year. We don't talk about it where they can hear."`],
      ],
      bye: [`(Give him back his strap.)`, `I'll go round by the front.`],
    },
  ],
  labourer: [
    { // a man of fifty, a wheelwright, afraid of horses
      open: `"I'm the only man here who's frightened of horses," he says. He is sitting where the fire's between him and them. "I've walked behind four of them since the spring. I thought that I'd get used to it."`,
      after: `"Is one of them loose? No? Then go on."`,
      back: `"She looked at me," says the wheelwright. "The bay. This morning. I had to come and sit down."`,
      asks: [
        [`Then why do you do it?`, `"It's the wheels. I'm a wheel man. They don't come to you, wheels. That's the whole trouble with them. You've got to go round after them, going round."`],
        [`What goes wrong with a wheel?`, `"If it's dry then the wood shrinks, and the rim gets off and goes for a walk. If it's wet it swells, and you can't shift it. I'd say that there's a week in the year when a wheel fits."`],
        [`Wouldn't a truck be better?`, `"The Dogs have got one. It drinks, and it breaks down, and nobody's fond of it, and when it dies you can't eat it." He looks across at the line. "I'd sooner walk behind it, though. I'll give it that."`],
      ],
      bye: [`They're all tied up. I looked.`, `Mind the bay.`],
    },
  ],
  trader: [
    { // a woman of twenty-seven, sorting buttons
      open: `"If you're buying then it's Bisi, at the blanket. I just sort." She has a tray on her knees. "Two hundred and six buttons, and no two of them had the same mother."`,
      after: `"Is that horn, or is it bone?" She has bitten it. "Horn. Yes?"`,
      back: `"Two hundred and five," she says darkly. "Don't move your feet."`,
      asks: [
        [`What's the oddest thing that you've carried?`, `"A door. It was for a man out at Dry Wells way. He hadn't got a house. He said that you've got to start somewhere."`],
        [`What sells, in a town?`, `"Whatever the last town was sick of. You take it a day down the road and it's come from a long way off."`],
        [`Is there anything that you won't carry?`, `"Somebody who doesn't want to go. A man came and asked us, once, with a half-moon on his collar. Auntie gave him his supper. And by the time that he'd eaten it somebody had turned his horse round for him."`],
      ],
      bye: [`(Stand very still, and then go.)`, `It might have gone down your boot.`],
    },
    { // a man of twenty-five, with the post
      open: `"Any letters? There's always room for a letter," he says. "It's people that are the trouble. People have got knees."`,
      after: `"I've got you down as 'no letter'. I can change it. What?"`,
      back: `"Still no letter?" says the man with the bag. "Everybody's got somebody. You go away and think about it."`,
      asks: [
        [`Where would you take one?`, `"Anywhere we stop, and most places that the guild does. You write it at a caravan post, and it goes with whoever's next. The answer comes back the same way. If there is one. You can tell, sometimes, by the feel."`],
        [`Do you read them?`, `"Never!" He's shocked. "I smell them. You can always tell a love letter. It's been in somebody's shirt for a week before they had the nerve to send it."`],
        { if: NOT(F('hound_for_shale')), q: `Is there any news?`, a: `"There's a guild truck lying dead on the pan, west of Shale, and they're not saying so. And a man on the salt swore to me that there's a dog out there next to it, as big as a mule. It's sitting in a ring. He says it isn't breathing."` },
      ],
      bye: [`No letter.`, `I'll have a think about who.`],
    },
    { // a woman of twenty-three, learning to haggle
      open: `"I've got to learn to haggle," she says. "Bisi says so. I've got to make you a really stupid offer, and then you've got to be insulted. Is that all right?"`,
      after: `"Was that you being insulted, or is that your face?" She is asking in order to learn.`,
      back: `"I did one! I sold a man a lamp for more than it was," says the young woman. "And then I felt bad, and I gave him the oil."`,
      asks: [
        [`Go on, then.`, `"Two Tolls for your boots." You tell her that they're not for sale. "Oh, that's good," she says. "That's really good." She writes it down. "I'd never have thought of that one."`],
        [`What's Bisi like to work for?`, `"She can look at a thing and tell you what it cost, and what it's worth, and what you'd give for it. Those are three different numbers. I've got as far as two."`],
        [`How is a guest meant to behave?`, `"You sit down, and you eat it. Don't say thank you till you're going, or else they'll think that you're going. And there's water, and it's paid for, and you don't ask who by."`],
      ],
      bye: [`I'm deeply insulted.`, `You'll get there. Mind the oil.`],
    },
  ],
  settler: [
    { // a man of thirty-five, the cook
      open: `"Guests first," he says, and there's a bowl in your hand. "That's the rule. You eat it, and the rest of us stand here and watch what happens to you."`,
      after: `"You're still on your feet. That's encouraging. What was it?"`,
      back: `"You came back!" The cook is really touched. He calls over his shoulder, "That one came back!"`,
      asks: [
        [`What's in it?`, `"It's whatever we stopped next to. At Shale it's algae, and at the orchard it's windfalls, and round by the overpass we eat what we've got left and we do it quietly."`],
        [`How do you feed nine families from one pot?`, `"In a circle. It starts with whoever's youngest, and it ends up with me. If you give a pot to a line of people there's an end of the line. If it's a ring then nobody can work out where it is."`],
        [`Could I sleep here?`, `"There's a blanket, and there's the ground that's under a wagon. Ask for some ground that's been sat on, it's warmer. And don't get up in the night to be helpful. The horses don't like it."`],
      ],
      bye: [`It was very hot.`, `It was good. No, it was.`],
    },
    { // a woman of sixty-five
      open: `"I've been round this ring for sixty-five years," she says, "and I couldn't tell you where I live." She moves over on the step of the wagon. "Come and sit down. I'm tired of looking up at you."`,
      after: `"I'm not asleep. I'm letting the light in slowly. What was it?"`,
      back: `"Oh, good. It's the one with the knees," she says, and moves over again on the step.`,
      asks: [
        [`Where were you born?`, `"Third wagon." She pats it. "It's had two axles since then, and a floor, and all of its wheels, more than once. It's the same wagon. I'll not be told that it isn't. I've had a hip."`],
        [`Did you never want a house?`, `"I stopped in one when I had my second. It was very nice. You opened the shutter in the morning, and there it was. And the next morning, there it was again."`],
        [`Did you know anyone from before the Burn?`, `"My gran. She'd not be drawn on it. She said that it was loud, and that you could have an orange. She said it as though those were the same thing."`],
      ],
      bye: [`I'll sit next time.`, `Thank you for the step.`],
      when: [{ if: WARM('wheel', 25), text: `"They've started saving you a place," says the old woman on the step. "Did you notice? No one's said it. There's just a gap at the fire, and it's your width. I should sit in it, if I were you, before somebody says."` }],
    },
    { // a girl of ten
      open: `"Are you from a town?" she says. "Do you just stay in it?"`,
      after: `"I've got to go and do sums in a minute. You can ask me something else first. You can ask me two."`,
      back: `"I told Mam about you. About you staying in it," says the girl. "She says that it isn't your fault."`,
      asks: [
        [`Yes. You just stay in it.`, `"What, at night as well?" She looks at you very kindly. "But what do you look at?"`],
        [`What do you do all day?`, `"There's water for the horses, and sticks, and then sums. You do it with buttons, and you've got to give them back. If it's a turning day then there aren't any sums. I wish it was always turning day."`],
        [`Where's the best place on the ring?`, `"The dead windpumps. You can climb up one, if nobody's looking. There's a lady at the top. She says 'Copper's mine', and you've got to shout, 'I don't want your copper!' And she likes it, really."`],
      ],
      bye: [`I like staying in it.`, `Good luck with the buttons.`],
    },
    { // a boy of eleven
      open: `"You lost," says the boy. He's out of breath, and he has a hand on the water wagon. "It was a race. I said 'go' in my head."`,
      after: `"I'm not even tired. Do you want to go again?"`,
      back: `"You lost that one as well," he says. "I started it when you were over there."`,
      asks: [
        [`That's cheating.`, `"It's not cheating, it's a head start. You can have one if you want. You've got to say how much, and then I do it as well."`],
        [`Who's the fastest?`, `"Me. Then it's Mirren's bay. Then Hana, but only if there's something chasing her."`],
        [`What's the best thing that you've ever found?`, `"Half a mirror. You can put the sun on things with it. I put it on a Dog once, when we were going by, he was right up on top of his road. And he waved." He's plainly still thinking about it.`],
      ],
      bye: [`Go. In my head.`, `I'll beat you to the fire.`],
    },
    { // a boy of nine
      open: `"I'm not here," the boy says, very quietly. "I'm meant to be doing the sticks. If you look at me they'll see you looking."`,
      after: `"Talk to the wagon. Talk as if you're talking to the wagon."`,
      back: `"I've got a better place now," says a voice, from somewhere round your knees. "Don't look down."`,
      asks: [
        [`Who's after you?`, `"Everyone who's bigger. That's everyone." He considers. "Hana's only bigger if she's stood on something. But she'd tell."`],
        [`Have you got a horse?`, `"I've got the bay one. Nobody knows about it. I haven't told her yet."`],
        [`Do you like it, always moving?`, `"You don't move. You sit in the wagon, and it all goes past," he explains. "We did the orchard on the way here. It wasn't moving either, when you got up close."`],
      ],
      bye: [`(Walk on, looking at the sky.)`, `Lovely wagon. Goodbye, wagon.`],
    },
  ],
});
