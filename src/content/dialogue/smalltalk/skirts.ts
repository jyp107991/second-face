import { ANY, F, NOT, place } from './lib';

/** The Teeth, below: the Skirts at Two-Twelve, and Number Four over the col. */

const OUT = NOT(F('hs_shift')), WON = F('hs_shift', 'won'), BROKEN = F('hs_shift', 'broken'), REVOLT = F('hs_shift', 'revolt');
const READ = F('hs_parts', 'exposed'), UNREAD = NOT(READ);

export const SKIRTS = place('hs_skirts', {
  labourer: [
    { // a woman of twenty-four, on the picket, who swapped her shift
      open: `"It ought to have been me," says the young woman by the brazier. She says it straight off, as you'd give your name. "Lidia Moss had my lamp that night. I'd asked her to swap. It was my mum's birthday, and there was a *cake*."`,
      after: `She has a lamp tag that she's turning over and over. It's worn quite smooth on the one side. "Sit down," she says. "I'm all right to talk. It's *stopping* that I don't like."`,
      back: `"I went to see her sister," she says. "I'd got it all ready, what I'd say. And she gave me her gloves. She said, 'They'll only go to waste.'"`,
      asks: [
        [`What happened down there?`, `"It's Six East. The roof came in, on the night shift, on eleven of them. The office has put up a notice, and it says 'geological'. I looked that up. It means that it was the *stone's* idea."`],
        { if: OUT, q: `What does the Shift want?`, a: `"We want them up. We want them buried, and not owing. And they're to say it, that it wasn't the stone. It isn't much to ask. It's not even money. I think that's what's got them so rattled."` },
        [`Do you talk to her?`, `"Lidia? I tell her what I've had for my tea. She was a terrible one for asking. I tell her that I've still got a bit of the cake, it's in a tin." She closes her hand on the tag. "I can't eat it, and I can't throw it out," she says. "I don't know what people do."`],
      ],
      bye: [`(Sit with her for a bit.)`, `Tell her that I asked after her.`],
      when: [
        { if: WON, text: `The young woman by the pit has got coal in her eyebrows, and a tag on a string round her neck that isn't hers. "I've been down," she says. "I went first. I stood there, where it was. And I said, 'It's all paid, Lidia. They've signed it.'" She wipes her nose. "And I had the cake," she says. "It was like a *brick*."` },
        { if: BROKEN, text: `"I'm going back down on Monday," says the young woman. There isn't a brazier now. She's got a lamp tag in her hand, that's been worn smooth. "There's a new man on her peg. He's from the salt. He said, 'Is this one free?' I said yes. He'd no idea. I said *yes*."` },
      ],
    },
    { // a man of twenty-seven, on the picket, staring at a guard
      open: `"He blinked," says the man on the picket, not moving his head. There's a guard by the cage, all in grey, looking straight back at him. "That's nine to me, and four to him. I've not slept. I went to *school* with him. He used to eat chalk."`,
      after: `His eyes are streaming. "Stand to one side a bit," he says. "He'll say that you got in the way. What?"`,
      back: `"He winked," he says. He's still thinking about it. "It was the eye that they gave him. It might've been a *fault*."`,
      asks: [
        [`You know him?`, `"Danny. He'd a runny nose, and he was off Nursery. He signed on for the grey when his dad got behind. And they've done his eye, and he's *clean*. His mum comes by with a pie for him, and he's got to say, 'Move along.' She leaves it on the wall."`],
        [`Are you winning?`, `"I'm on nine! I can't feel my face." There's a long pause. "He did a thing on Sunday. I'd nodded off, stood up. And I woke up, and he'd *shut* it. The good one, and the other one. He'd got them both tight shut, and he was waiting till I'd be ready."`],
        [`What do you do if they come at you?`, `"We link arms. It's what we've been told. You're not to swing first. And I thought, well, it'll be Danny. He'll come right for me. I know him. He'll want it to be somebody who *knows* him."`],
      ],
      bye: [`(Blink at Danny.)`, `Nine-four. Hold on.`],
    },
    { // a man of forty-three, on the picket, who recites the supper
      open: `"Pie," says the big man on the picket, with his eyes shut; and the whole line of them goes quiet. "It's mutton. There's a *lid* on it. You put the spoon through, and it goes, you know that noise that it makes?" Somebody groans. "And there's peas," he says.`,
      after: `"They'll not let me off till I've done a pudding," he says. "Go on. I'm letting the pie rest."`,
      back: `"I did them a roast goose," he tells you, "and there was a fellow asked for seconds."`,
      asks: [
        [`What do you really get?`, `"It's soup. It's Maren's, there's a pot on at the Lodge, and she writes your name down when you've had it, so that nobody goes twice, and nobody goes *without*. It's cabbage. I don't do cabbage. I've got my pride."`],
        [`Where did you learn to cook?`, `"I never did! I've not so much as boiled an egg. My wife had a book. It had pictures in it, and it'd been her gran's; and she used to read me it, in bed. We'd have a different one every night. We'd be lying there, with our bellies going, and she'd say, 'Now, take six *lemons*.'"`],
        [`Does it make it worse?`, `"I thought it would. And then the second day I didn't do it, and there was an old boy came and stood in front of me. He'd got his cap in his hands. He said, 'What was it going to *be*?'"`],
      ],
      bye: [`What's for pudding?`, `(Listen for the lid.)`],
    },
    { // a man of seventy, at the pithead, greasing the wheel
      open: `"I'm not *working*," says the old man, with his arm in the winding gear up to the shoulder. He's got a tin of grease. "I want that understood. I've had it out with the committee. It's not digging and it's not winding. It's only so that she won't *rust*."`,
      after: `He works a thumbful of it round, and sniffs, and works a bit more. "If anybody asks," he says, "I'm leaning."`,
      back: `"They took a vote on me," he says. "It was eleven to nine. I'm not a blackleg. I'm a *lubricant*."`,
      asks: [
        [`Why does it matter to you?`, `"I hung that wheel. I was twenty, and it came up the Line in four bits. There's men have gone up and down on it for fifty years, and they've all of them looked up at it, the once, just as she takes the weight. I never could go home and think that it was *squeaking*."`],
        [`Is the pit so bad?`, `"She's a good pit. She's been badly spoken to. You take the coal, and you leave her a pillar. That's manners. And then there's somebody up the hill with a pencil who says, 'What's all that coal doing there?' It's holding the *roof* up, son."`],
        [`Who runs the winch?`, `"Orrin. It's been him for thirty years. He heard it, he was up here with his hand on the rope, and he said that she'd *talked*. He hasn't been right. I give him a bit of grease to be going on with. It gives you something to do with your fingers."`],
      ],
      bye: [`You're leaning very well.`, `(Hold the tin.)`],
    },
    { // a man of fifty-five, on the picket, who leads the singing and has lost his voice
      open: `The man's lips are going, and there's a noise coming out like a gate. "I've *lost* it," he whispers. "I'm the singing. We've one song. We've done it for eleven days, and it's got a chorus." He shuts his eyes. "I hate it," he whispers. "I hate it so *much*."`,
      after: `He points at his throat, and he shakes his head; and then he can't help it. "What?" he whispers.`,
      back: `"It's come back," he says. His voice breaks in the middle. "I haven't told them. Don't you *tell* them."`,
      asks: [
        [`How does it go?`, `He leans right in to your ear. "'We'll all go up together, or we'll none of us go up at all.' And then it's that again. And then it's '*Hey*.' I was the one who put that in. I was twenty-six. There's three hundred people have shouted that at me."`],
        { if: OUT, q: `Is it doing any good?`, a: `"There's a window, over there. That's Dysart, that's the manager. He shuts it when we start. And on Tuesday it was so hot that he'd left it open; and I could see him. He'd got his pen. He was tapping it. He was tapping it on the '*Hey*'."` },
        [`Couldn't you sing something else?`, `"I tried them with a new one. It had four parts to it, and I'd worked on it for a year. They stood there. They were very polite. And then there was somebody at the back, very quietly, went, 'Hey.'"`],
      ],
      bye: [`Hey.`, `(Offer him some water.)`],
      when: [{ if: REVOLT, text: `The man with no voice has got a red rag round his arm. "They came up the street," he whispers. "The greys. And everybody ran, and I'd got nothing to throw. So I *sang* it. I was on my own. And it came back at me out of every window on Cascade." His mouth works. "In four *parts*," he says.`, then: `"They've put another part on it," he says. He's got a voice again, and it's a good one, with a crack down it. "It's the women up at the top of Cascade. It goes over the *top*. I never wrote that." He's trying to be cross. "It's better," he says.`, after: `He hums the first line, to see if it's still there. "Go on," he says. "I'm only making sure."` }],
    },
    { // a woman of forty-three, in the market, selling her front door
      open: `"It's a good door," says the woman on Cascade. It's leaning up against a wall. It's green, and it has got a number on, and a letterbox. "It'll keep anything out. I'll take nine scrip. I'd let you have the *frame*, but it's holding up the roof."`,
      after: `She gives the knocker a rub with her sleeve, and it goes *tock*. She winces. "I keep thinking there's somebody come," she says.`,
      back: `"I had an offer," she says. "It was a man from two doors up. He only wanted it so he could put it back where it *was*."`,
      asks: [
        [`What will you do without one?`, `"I've got a blanket up. It's quite sociable. You'd be surprised who'll come in if there's nothing to knock on. I've had two neighbours and a *goat*. I'd have sold the bed, but I've sold the bed."`],
        [`Is it because of the strike?`, `"It's because of the bread. They've cut the ration at the pay office. It's gone up twice in Provision, and it knows that you've come *in*, that board. It has a look at your tag. My sister gets it for four, and I go in behind her, and it's five."`],
        [`Is there nobody who'd lend you it?`, `"There's Vulpe, he's the change, on the platform. He'd lend me it. He's got a very nice way of doing it, you hardly feel it go in. No. You can get a door back. I've seen what they do to get their *names* back."`],
      ],
      bye: [`(Knock. Politely.)`, `It's a handsome door.`],
    },
    { // a man of twenty-nine, in the market, outsmarting Provision's board
      open: `"Give me your hat," says the man, quickly. He's walking backwards. He gets as far as Provision's doorway, and he bobs in and out again. "Five scrip," he says. "*Damn*. It was four for you. It knows me. It knows me by my *knees*."`,
      after: `He is limping, now, on purpose. He goes past the doorway and has a look at the board. "Four and a half!" he says. "What did you want?"`,
      back: `"I sent the cat in," he says. "*Three*."`,
      asks: [
        [`The prices change?`, `"They go up when it's me. It's only a bit. I've got forty over, on my paper, and it's got my lamp tag; and it says to itself, 'Here he is.' I left the tag at home, and it wouldn't serve me at *all*. It wrote me up as a draught."`],
        [`Have you complained?`, `"To Mercy? She's behind the counter. She pays the same as me. She gave me such a look, and she said, 'Try it with a baby.' So I borrowed one. It said four; and then it did me the *baby's* paper, and it said six."`],
        [`Is anywhere cheaper?`, `"There's Rosa's, for drink. It's a scrip, and she doesn't look at your tag, she looks at your *face*. And there's the cart. That's turnips. It's the same turnip, I think; I've had it before. I'd know that dent."`],
      ],
      bye: [`(Give him your hat.)`, `Try it hopping.`],
    },
    { // a man of sixty-two, in the market, a connoisseur of coughs
      open: `"Ah," says the old man, with his head up, like somebody hearing a bird. There's a cough, from behind a shutter, a long way up. "That's nine years on the face. It's a dry one. He'll be all right till the wet." He taps his chest. "Mine's got a *whistle* in it. Would you like to hear?"`,
      after: `He coughs. It goes on for some time, and it does whistle. "That's an A," he says, wiping his eyes. "Go on."`,
      back: `"I've lost the whistle," he says. He's quite put out. "I had it on Thursday. I feel as if I'd been *robbed*."`,
      asks: [
        [`Can you really tell them apart?`, `"I did it for the Lodge, for years. They'd walk past, and I'd write it down, so that there'd be a list. You get so many to a street. I took it to the pay office. She stamped it. She said it was very *thorough*; and it went in a drawer."`],
        [`Is there anything that you can do for it?`, `"There's a tin, and it's two scrip, and it's sugar. There's the doctor. Lev, up in the shacks; he'll have a listen to you, and he'll tell you the truth, so nobody goes. And there's goat's milk. It doesn't do a thing, but you've had a walk."`],
        [`What does a good one sound like?`, `"There's a little girl in number thirty who's got a proper *cold*. She got it off her cousin, it's all nose. I've been sat under her window for a week." His whole face has gone soft. "It'll clear up," he says. "It'll just go. You've no idea how it sounds."`],
      ],
      bye: [`(Cough for him.)`, `That's an A. I heard it.`],
    },
    { // a man of sixty, on Nursery, minding the night shift's children
      open: `"Shh," says the old man. He hasn't got a lap; he's got children. There are six of them, all asleep, all different ways up. "I'm the night shift. Everybody's mum's on nights. I've lost my left leg at about ten o'clock, and I've not had it *back*."`,
      after: `One of them puts a hand in his beard, without waking. He holds quite still until it's comfortable. "Go on," he breathes.`,
      back: `"There was one more this morning than I'd started with," he murmurs. "Nobody's come for him. I'm not *looking* very hard."`,
      asks: [
        [`Do you do this every night?`, `"I was thirty-four years on the face. I'd come up, and mine'd be asleep. And they'd go out, and I'd be asleep. I'd three of them, and they grew up in the *dark*. I know what their feet look like. So I'm having my go of it now."`],
        [`What do you tell them?`, `"There's an orange. That's the only one that they'll have. It's up on the hill, and it's all by itself, and it rolls down. Every night, it rolls down. It gets as far as Cascade, and then I stop. And they say, 'Did it get *here*?' And I say, 'You go to sleep, and I'll look out for it.'"`],
        [`What will they do when they're older?`, `"There's that one, he's got the hands for a fitter. And her, she'll be a steward, God help us." He looks at the rest for a while. "The paper comes down to you," he says. "They'll have mine. I look at them, and I try to see which one of them it'll *go* to."`],
      ],
      bye: [`(Go away on tiptoe.)`, `I'll look out for it.`],
    },
    { // a man of forty-six, on Nursery, who shares a bed by shifts
      open: `"It's *my* turn," says the man, to a man with a pillow. He turns round to you. "We've one bed. I'm on days, and he's on nights. It's worked for nine years, it's never been cold. And then the pit goes and shuts; and I came home, and he was *in* it."`,
      after: `He's got a corner of the pillow. He isn't pulling at it. He's just got it. "We're being very civil," he says.`,
      back: `"We tried it top to tail," he says. "I've nothing to say about that. He's got feet that you could *mine*."`,
      asks: [
        [`Couldn't one of you find another bed?`, `"There's a shack to let, along the row. It's thirty Tolls, and it's yours as long as you like, so that's for strangers. I did go and look at it. There was all that *room*, on the one side. I lay there, and I thought, 'Whose is this?' And I came home."`],
        [`What was it like, when it worked?`, `"I'd get in, and it'd be warm. He'd leave me the pillow the right way up. We'd meet at the door, at six, and he'd say, 'It's all yours.' I don't suppose that I'd said a hundred words to him. I knew when he'd had a bad shift. It was how the *blanket* was."`],
        { if: OUT, q: `So when will the pit open?`, a: `"When they say sorry. So I'd bring a cushion." He looks across at the headframe. "I had three mates go in there who'd got one of these beds," he says. "It's down on Sump Row. There's nobody been in it. They've left it *made*."` },
      ],
      bye: [`It's all yours.`, `(Offer to hold the pillow.)`],
    },
    { // a man of forty-three, at the Pond, who holds Baek's towel
      open: `"In the *corner*, son, that's it, sit down," says the man with the towel, to somebody twice his size. He's got a sponge, and he's got a bucket, and he has a needle stuck in his collar. "I'm Baek's second. He does the hitting. I do all the *worrying*."`,
      after: `He is winding tape round his own hand, to see that it's sticky. "He's not had his egg," he says. "He says that he has. What can I do for you?"`,
      back: `"I had him sat down with some soup," he says, "and he fell asleep in it. He'd got a bubble, just *there*. I didn't let anybody see."`,
      asks: [
        [`What are the rules?`, `"It's fists, and no chrome; and nobody dies. There's three rounds. You put your name on the slate, and it's ten scrip if you're stood up at the end. Most of them aren't. He goes and picks them up. He *apologises*. I've told him that it's bad for trade."`],
        [`What about that arm of his?`, `"That's the company's. They fitted it. If he's behind with the office, then it goes off, and it just hangs there. I've had him in the corner with one arm, saying, 'I'm all right.' I had to tuck it in his *belt*."`],
        [`Why does he do it?`, `"He's got a figure in his head. He's never told me what it is. He digs all day; and he comes here, and he goes home, and he puts it in a sock. I found the sock. I put some in it. He came back the next night, and he said, 'I must've counted it *wrong*,' and he took it back out."`],
      ],
      bye: [`See that he eats his egg.`, `(Admire the tape.)`],
    },
    { // a woman of thirty-three, at Lampblack, scrubbing for her wedding
      open: `"Is that *clean*?" says the woman, and she holds up both hands. They're red raw, and there's a fine black line along every crease. "It's Sunday. I'm getting married. I've been at it since Tuesday. I've used sand. He's got hands like a *plate*, and I'm going to have to put one of these in it."`,
      after: `She's dipping her nails in something out of a bottle. It smells as though it'd take off paint. "Talk," she says. "It stings less."`,
      back: `"I got one of them white," she says. She holds up a little finger. She's looking at it with a frown. "It doesn't look like *mine*."`,
      asks: [
        [`Who's he?`, `"He's that one. He's stood behind you, he's pretending that he isn't. He's from the pay office. He mends the board. My own mum's said that she'd sooner I'd brought home a *shaft*. He came down the street in the middle of a picket with a bunch of leeks."`],
        [`What will your people do on Sunday?`, `"They'll come. They'll be on the one side with their arms folded, and there'll be his lot on the other with a handkerchief. And it's all in the Lodge. It's one long table. I thought, 'Just get them *sat* down. There's only so long that you can hate somebody with your knees touching.'"`],
        [`Does it really never come off?`, `"My dad's didn't. They washed him, after, and it was still there. My mum held on to it. She said, 'That's him.'" She looks at the bottle, and puts the cork back in it. "Do you know," she says, "I don't think that I'll bother."`],
      ],
      bye: [`They're good hands.`, `(Whisper: he's still standing there.)`],
    },
  ],
  street: [
    { // a woman of twenty-eight, in the market, who farms by the hill's glow
      open: `"You're in my *light*," says the young woman. There's a mirror on a stick, wired to a shutter. It's tipped up at the green on the rim, and there's a patch of it, the size of a tray, on a box of dirt. "That's cress," she says. "They leave it on all night, up there. I'm just having what falls off the edge."`,
      after: `She turns the mirror by a hair, and the green patch moves along. "It's got to be kept on them," she says. "Go ahead."`,
      back: `"There's six of us doing it, now," she says. "You go up the street at midnight and it's all *mirrors*. It looks as though it's snowed."`,
      asks: [
        [`What is that glow?`, `"It's Halcyon, it's their gardens. They've got lamps on for the trees. My gran used to say that it was the moon, having a rest. I've never been. It's three hours, on foot, if you could; and it's four minutes in the car. And I've got a *salad* off it."`],
        [`Does it grow well?`, `"It's a bit pale. It leans. It all leans over the one way." She bends down and looks at it sideways, and you do too. It's all straining up at the hill. "I've tried turning the box," she says. "It just goes and turns itself *round* again."`],
        [`Won't they stop you?`, `"There was a grey came by. He looked at it. He said, 'That's Concern light.' I said, 'Go on and pick it up, then.' And he had a think about it, and I gave him a bit, on some bread. He'd got to have it with his back to the *lens*."`],
      ],
      bye: [`(Get out of her light.)`, `Mind that it doesn't lean too far.`],
    },
    { // a man of twenty, in the market, who wants to go into service
      open: `"It's oranges," says the lad. He's got one boot on the step, and he's bouncing on it. "I'm going to go and get weighed. I'm twenty, I've got good teeth. If you're a good weight then they take you up, for *service*. You're in a garden. You don't have to dig anything but a garden."`,
      after: `There's a woman with him, and she's got him by the sleeve. "She thinks that I'm soft," he says to you. "You tell her. What?"`,
      back: `"I went," he says, "and I was sat on the bench. There was a fellow went in ahead of me. And I'd left the *kettle* on. So I had to go home."`,
      asks: [
        { if: UNREAD, q: `Has anybody come back?`, a: `"Well, you wouldn't, would you?" He stops bouncing. "Would you? If it was oranges?" He looks up at the green. "They send you their boots," he says. "I saw some. There wasn't a mark on them. I thought that was a good *sign*."` },
        [`What do you do now?`, `"I'm on the tip. I pick over what they throw out. You get a sack of it by dinner time, and it's all burning if you leave it. I've got no feeling in this foot. I'd have liked to be a miner, but we'd nobody to put in a word."`],
        [`Is that your sister?`, `"No! That's Mira. She does the lamps. She'd a brother who went up, and he looked like me, she says. So she *feeds* me. I'd got a whole pie on Friday. I had to sit there and eat it, and she watched me do it. It was a bit much."`],
      ],
      bye: [`Listen to her.`, `Go and see to the kettle.`],
      when: [{ if: READ, text: `There's a lad on the step of the market with his arms round his knees, and a woman with a hand on the back of his neck. "I read it," he says. "It's up on the wall. I got my mate to read me it. I'd got the *bench* warm." He's shaking. "I've got good teeth," he says. "I went and *told* them that."`, then: `"I look at people's *boots*, now," says the lad. He's sitting quite still. "I'd a pair off that pile. There wasn't a mark on them. I've gone back to my old ones." He sticks a foot out to show you. It's mostly string.`, after: `There's half a pie on his knee, and for once he's eating it without being told. "What?" he says.` }],
    },
    { // a man of fifty, on Nursery, who shares a bed by shifts
      open: `"I'm on *nights*," says the man with the pillow, and he says it slowly, for you to be the judge of it. "I've had that bed from six in the morning since I was forty-one. There's no nights any more. So when am I meant to be tired? He says it's *his* when it's dark. It's always *been* his when it's dark."`,
      after: `"I'm not letting go of it," he says about the pillow. "It's a point of principle. It's also the only one."`,
      back: `"He snores," he says. "Nine years, and I never knew! I lay there and I listened to it. It was like finding out that you'd got a *brother*."`,
      asks: [
        [`Who is he to you?`, `"I couldn't say. He's the dent. I'd get in, and I'd be in his dent. We've both got the same dent. And then I'm out in the street with him, in the daylight, and he's got a *face*."`],
        [`What do you do all night, now?`, `"I walk about. I go up as far as the Weighhouse. There's a freight car goes up at two, with no lamps on, and there's a cart comes out to it. It doesn't make any noise at all. They must've *greased* it. I came home, and I got in with him, feet and all."`],
        [`Could you take it in turns?`, `"We *did* take it in turns! That's what it was! It was the only thing in this whole town that was fair." He's holding the pillow against his front. "They could've cut the ration," he says. "I'd have stood for that. I never thought they'd go for the *bed*."`],
      ],
      bye: [`It's a nice pillow.`, `(Rule in favour of the dent.)`],
    },
    { // a woman of twenty-eight, at the Pond, who sews up the losers
      open: `"Hold still, you big *baby*," says the woman, with a needle in her mouth; and then she sees that you're not him. "I'm the stitching. It's a scrip a cut, and I'll do you a pattern for two. I've got a man going about who's got *ivy*."`,
      after: `She's threading up again, against the lamp. "I'll not start till you've finished talking," she says. "It's worse when they nod."`,
      back: `"He came back," she says, "with his mate. They want a *matching* pair. I said, 'You'll have to go and get hit first.'"`,
      asks: [
        [`Where did you learn that?`, `"Curtains. I did them for the hill. It was all blind hem, you'd get a quarter-scrip a yard, and you couldn't see that you'd been there. So I like it to show. You've gone and got your face opened up by the *champion*. You don't want it looking as if you'd slept on a button."`],
        [`Has anybody died here?`, `"No. It's on the slate. There's one who nearly did; it was the cold, he'd gone home without a hat. So there's a rule about the hats. It's the only place on this whole slope where they stop it when somebody's *hurt*."`],
        [`Who should I bet on?`, `"Baek. You'll get no price. I'd put a bit on the other fellow lasting the round, if he's married. They don't like to go home and say." She squints at you. "I'd put you down for a *cable stitch*," she says. "From about there to there."`],
      ],
      bye: [`Ivy. If it comes to it.`, `(Protect your eyebrow.)`],
    },
    { // a woman of thirty-two, at the Pond, who has lasted three rounds with Baek
      open: `"Three rounds," says the woman leaning on the rail. She doesn't look round. "*Twice*. It's on the slate. That's me, that's Ann, there. It's him who puts his hand on his jaw when he walks by me." She's got one arm across her front. "I can't, this season," she says. "I'm two."`,
      after: `She jerks her chin at somebody in the ring. "Drop your *shoulder!*" she yells; and she turns straight back to you. "Yes, love?"`,
      back: `"It kicks," she says. "It's always when there's a good one on. I had a hand there last night, and it went left, right, *left*."`,
      asks: [
        [`How do you beat him?`, `"Nobody beats him. You *last*. He's got the reach, so you've to get in there under it, where it's warm. You put your head on his chest, and you let him get tired of being nice. And then you've got to be the one who isn't."`],
        [`What does the father think?`, `"He's the one on his back over there. I said to him, 'You'd better be able to say you've *done* it.' That's his fourth go. He got up, last time. He got right up, and he looked at me, and he fell over the bucket."`],
        [`What will you do when it's born?`, `"I'll be back on that slate in the spring." She watches a man's knees go. "I'll not have it say that I stopped on account of *her*," she says. "I'll have it say, 'Ann, three rounds, *and* a baby.' There's plenty of things that she'll be told she can't do. She'll have it from *there*."`],
      ],
      bye: [`Drop your shoulder!`, `Left, right, left. Good girl.`],
    },
  ],
  tech: [
    { // a woman of thirty-nine, in the market, a lamp-mender with a brother gone up
      open: `"No," says the woman, before you've said a word, and she gets a better hold of the lad's sleeve. "It isn't you I'm talking to. It's him. He's got it into his head that he wants to be *weighed*. You say something. You look like you've been places."`,
      after: `She's mending a cap lamp, one-handed. The other one hasn't let go of the lad. "I'm listening to you," she says. "I'm *watching* him."`,
      back: `"He's still here," she says. "I'm on my third pie. I've had to tell him that there's some sort of pie *season*."`,
      asks: [
        [`Who did you lose?`, `"My brother. It's two winters. He went in there with his hair combed. We'd one letter. It said that he was very well, and that the weather was *nice*." She tightens a screw. "He couldn't spell 'weather'," she says. "It's the first thing I looked at. He'd got it *right*."`],
        { if: UNREAD, q: `Have you asked about him?`, a: `"There's a counter. She says, 'Discharged in service.' And she turns over to the next page. There's a woman with a notice up on the wall, and it's the same as mine, but for the name. We say good morning. There's getting to be quite a few of us who say good *morning*."` },
        [`Could you mend a lamp for me?`, `"You'd want to go to the lamp room. I'm only doing the ones that don't belong to anyone. You find that somebody's scratched a bit of a heart on it, or a number. I put a cell in and I hang it up. It burns for about a week. I think that somebody ought to be *seen* to have it on."`],
      ],
      bye: [`Listen to her, lad.`, `Make it a long season.`],
      when: [{ if: READ, text: `The woman who mends the lamps has got every one of them lit. There must be forty, all along the market, at midday. "I found him," she says. "He's on page nine. He's a K, and an L." The lad's holding the ladder for her. "They're not going to be able to say that it was *dark*," she says.`, then: `"He's asleep," she says. The lad's on a heap of sacks behind her, with his mouth open. "I've put the K and the L up, over the door. There's people come and stand under it. I don't know them." She lowers her voice. "I've run out of *pies*," she says.`, after: `She's mending a cap lamp, and for once she's got both hands for it. "I'm listening to you," she says. "I'm not watching anybody."` }],
    },
    { // a woman of thirty, at Lampblack, whose hand is switched off
      open: `"Would you play that for me?" says the woman at the card table. "The seven. My hand's asleep." It's lying beside her glass, grey and smooth, to the wrist. "I'm two weeks behind with the office. It goes off at *midnight*. You're in the middle of something, and it just puts itself down."`,
      after: `She picks up her glass with the other. She's got quite good at it. "It'll be on again Friday," she says. "It's like having a *lodger*. What is it?"`,
      back: `"I've paid," she says, and she gives you a wave. All five of the fingers go, one after the other. "Look at it. It's *showing off*."`,
      asks: [
        { if: NOT(F('hc_leash', 'cut')), q: `They can switch it off?`, a: `"It's theirs. I lost mine in a belt, and there was a woman there with a form before I'd stopped *bleeding*. It's a very good hand. It's only that it isn't on my side. I was holding a baby, once, when I was late. I'd got the other arm there. I always have, since."` },
        [`What do you play for?`, `"It's scrip, it's buttons. There's a table there, the dust table, and you don't put money on it. You put something you'd *miss*. I've won a photograph, and a tooth; and there was a man put his singing voice. He'd just sit there, after. You'd say, 'Go on, Pavel,' and he'd say, 'I can't. It's hers.'"`],
        { if: NOT(F('hc_leash', 'cut')), q: `Would you give it up?`, a: `"There's a doctor on Nursery who does it. He'd have it off, and he'd fit me a hook. It'd be mine." She turns the grey hand over on the table with her good one, and it lies there, palm up. "I've had it for six years," she says. "I do its *nails*."` },
      ],
      bye: [`(Play the seven.)`, `Friday, then. Wave when you're paid.`],
      when: [{ if: F('hc_leash', 'cut'), text: `"It's *mine*," says the woman at the card table. She's got a grey hand up in front of her face, opening and shutting. "It was Thursday, and I was a fortnight behind, and it went midnight. And it *twitched*, and I thought, 'Here we go.' And it stayed." It picks up a card, very delicately. "It's never been up this late," she says.`, then: `"It does things while I'm *thinking*," she says. The grey hand's got hold of your cuff, to have a feel of the cloth. "I'd a letter from the office about the arrears. I let it open the envelope. And it tore it in half." She's delighted. "I never told it to," she says.`, after: `She picks up her glass with the grey one, not looking, and it gets there. "Did you *see* that?" she says. "Go on."` }],
    },
    { // a man of thirty-three, at Lampblack, a pay-office fitter about to marry a miner
      open: `"Is she still scrubbing?" says the man in the corner. He's got his clean hands under the table. "I told her that I don't care. I'm *not* being nice. I'm the one who's wrong. I've been going round for a week, picking things up out of the grate, so as I'd have a *bit*."`,
      after: `He shows you his thumb. There's a smut on it. "That's from Wednesday," he says. "I've been washing round it."`,
      back: `"Her uncle bought me a drink," he says. "He put it down in front of me, and he said, 'There.' And he stood there until I'd finished it. I think that it went *well*."`,
      asks: [
        [`What do you do at the pay office?`, `"I do the wires. I don't do the numbers. I did say that to her dad." He rubs his face, and it leaves a mark, and he looks to see if it's stayed. "I put that board up in Provision," he says. "I ran the cable for it. I didn't know what it was going to *say*."`],
        { if: OUT, q: `Whose side are you on?`, a: `"I walk through that picket every morning, and they all turn their backs. They do it very nicely, it's all together. And there's just the one back, on the end, that's got a bit of *lace* on the collar. She's my side," he says. "I've got a side. It's got its back to me."` },
        [`How did you meet?`, `"I was up a pole. She shouted, 'You've dropped your pliers,' and I had. They were on her foot. She gave them me back; and she said, 'You want to get those *dirty*.'" He's smiling at the wall. "I'm going to have it put in the vows," he says.`],
      ],
      bye: [`She's nearly done.`, `(Rub a bit of coal on him.)`],
    },
  ],
  settler: [
    { // a man of twenty-three, on Nursery, a father since yesterday
      open: `"She's a *day* old," says the young man by the fire. There's a bundle inside his coat, and there's a foot sticking out of it, about as big as your thumb. "She weighs six pounds, and she owes forty scrip. It's for the being born. They've sent it already. It's got her *name* on."`,
      after: `He is rocking, from one foot onto the other. He'd still be doing it if you took her away. "Mm?" he says.`,
      back: `"She's two days old," he says. "She's had a *reminder*."`,
      asks: [
        [`What have you called her?`, `"Penny. My wife thought it'd be lucky. I said, 'What, and have her going about *owing* herself?' But she'd already looked round when you say it. Penny. There, look! She did it then."`],
        { if: NOT(WON), q: `Can they really charge a baby?`, a: `"It's on your paper, and there's a page for dependants, and she goes down on it, and it grows. She'll be fourteen when she starts at the pit. I worked it out. I sat up last night. If she never eats anything, then she'll be clear by the time she's *thirty*."` },
        [`What will you do?`, `"I've got to find a way of being a bit less tired." He bends down and breathes in the top of her head. "Have you smelled one of these?" he says. "You'd think that they'd *charge* for that. They can't have thought of it."`],
      ],
      bye: [`Hello, Penny.`, `(Shake the foot.)`],
      when: [{ if: WON, text: `The young man by the fire has got a paper in one hand and a baby in the other. "It's been struck *out!*" he says. "It's page four, it's the dependants. You can't be born owing. The steward read it to me twice, and then she read it to Penny." The baby's asleep. "She took it very well," he says.`, then: `"She laughed," he says. "It was at a *bucket*. My wife says it's wind." The baby looks at you as if you might be another one. "She doesn't owe anything to anybody," he says. "I tell her, every night. It's in case she's worrying."` }],
    },
    { // a girl of fifteen, on Nursery, reading the contract
      open: `"What's a 'residual'?" says the girl. She's peeling something into a bucket, and there's a wad of paper propped up against the wall in front of her. "I'm reading my dad's contract. It's forty pages. He signed it, and *his* dad signed it. I asked, and there's not one person on this row who's ever got to the *end*."`,
      after: `She marks her place with a bit of peel. "I've got a list of words," she says. "Go on, you can have a turn."`,
      back: `"I'm on page twelve!" she says. "It's got *good*. It stops being about us. There's a bit there that's about them."`,
      asks: [
        [`It's what's left owing. The residual.`, `"I thought that it'd be that. It's always that." She writes it down. "There's 'yield', and there's 'warrants', and there's 'in perpetuity'. That's just 'always', in a hat. I read a bit out to them of an evening. They like it if I do the *voices*."`],
        [`Why are you reading it?`, `"It's got us in it. It says what you get for an arm. It says what we're to do if we're dead." She's pulling a face at a potato. "I thought that somebody ought to know how it comes out," she says.`],
        [`What will you be, when you're grown?`, `"It says here." She turns back a few leaves. "'The issue of the holder shall be entered at fourteen.' That's me, I'm the *issue*. I'm fifteen. There's been a mistake, nobody's come. I'm reading *quickly*."`],
      ],
      bye: [`Keep going. Do the voices.`, `(Hand her a potato.)`],
      when: [{ if: F('hs_claim', 'upheld'), text: `"*Page twelve!*" yells the girl, all the way down the row, with a knife in one hand and a potato in the other. "Clause eleven! It's the one that I'd *got* to! It's been up at the office, and it's been stamped!" She has to stop for breath. "I'd put a bit of peel in it," she says. "I'd *marked* it."`, then: `"I've finished it!" she says. "It just *stops*. There's a line for your name, and there's a line for the date. It's forty pages, and they don't even say goodbye." She's got it under her arm, done up with string. "I've started on next door's," she says.` }],
    },
    { // a man of forty-two, in the Weighhouse queue, with stones in his pockets
      open: `"Do I rattle?" says the man in the queue. He shifts his feet, and he does. There are stones in his pockets. "It's a *scale*. You want to be a good weight, don't you? Or is it that you don't? There's nobody'll say. I've got six in this side. I can take them out."`,
      after: `He puts a hand in his pocket, and then he can't decide. "I had a big breakfast," he says. "It was a *cup of tea*. Go on."`,
      back: `"I got as far as the chair," he says. "She looked at me, and I took them all out, and I put them on her desk. In a row. She didn't say *anything*."`,
      asks: [
        { if: UNREAD, q: `What are they weighing?`, a: `"What I can still carry. If your paper's over the line, you've got to come and show them. Most people get sent home with a schedule, it's a bit more off your ration. And there's some who stop in. They go up to work it off." He clinks. "I've got a wife," he says. "I'd sooner have the *schedule*."` },
        [`How did you get so far behind?`, `"It was a tooth. Then it was a week off with the tooth, and there was a fine for the week, and I'd to borrow the fine. I had a look at it the other night. It's all still the one *tooth*. It's got a house, and a carriage."`],
        [`Couldn't you leave?`, `"There's people who've gone over the col. It's the Number Four road, there's a camp, there's no paper there. You hear that some of them never got down the other side." He looks at his boots. "I'm from Two-Twelve," he says. "I get out of breath on the *stairs*."`],
      ],
      bye: [`Take out two. Keep the rest.`, `(Try not to hear the rattle.)`],
      when: [{ if: READ, text: `There's a man standing at the Weighhouse, and there's nobody else in the queue. The door's got planks across it. There are six stones on the step, in a row. "I threw the first one," he tells you. "At the *lamp*. It was me. I'd had them in my pocket for a week, and I never knew what they were for."`, then: `"I keep on putting my hand in for them," he says. He turns the pocket out for you. There's only the hole. "My wife won't have a stone in the house, now. There was one on the *path*, and she went out there and she swept it."`, after: `He puts his hand in his pocket, and there's nothing there, and he looks glad. "Go on," he says.` }],
    },
    { // a woman of thirty-two, in the Weighhouse queue, in her mother's place
      open: `"I'm Greta Holub," says the woman in the queue; and she's not very good at it. She says it again, a bit lower. "I'm Greta Holub. I'm *sixty-one*." She has a shawl on, and she's holding her shoulders in. She sees you looking. "I've had a very easy life," she says.`,
      after: `She remembers to stoop. "It's my back," she says, in a voice from somewhere. "What is it, dear?"`,
      back: `"She asked me my date of birth," she says. "I had it ready. And then she asked me what I'd had for my *twenty-first*. I said a scarf. She *smiled* at me."`,
      asks: [
        { if: UNREAD, q: `Who's Greta Holub?`, a: `"My mum. She's at home, she's in bed. The paper's hers. They called her for the bench; and I thought, they'll have a look at her, and there's nothing to her, she's like a *bird*. I'm as strong as a horse. They want somebody who can carry. So it might as well be somebody who can."` },
        { if: UNREAD, q: `What if they keep you?`, a: `"Then it's service, and I'll be up there, in the warm. It's not for ever." She doesn't believe that, or she'd not have her best boots on. "I've told her that I'm at the shop," she says. "I've left her a pan of soup. It's a big one. I've put a *plate* on it."` },
        { if: UNREAD, q: `Does she know that you're here?`, a: `"She said, 'Pass me my shawl.' I said, 'I'm wearing it, Mum, it's cold.' And she got hold of my hand." She's got her chin up. "She said, 'You've got my mother's hands.' She's not said that before. She was just *looking* at them."` },
        { if: READ, q: `What'll you do about the paper?`, a: `"It's in the drawer. I was going to burn it, and she said, 'You will not. It's the only thing I've got with my name spelled *right*.'" She has a look up the street, at the grey end of it. "There's nobody come for it," she says. "I think they don't like to knock."` },
      ],
      bye: [`Good luck, Mrs Holub.`, `Stoop a bit more.`],
      when: [{ if: READ, text: `"I'm *Pia*," says the woman, very loudly, to everybody outside the Weighhouse. She's got a shawl in her hand, and she's not stooping. There are planks nailed across the door. "I'm thirty-two. I'm Pia Holub, and I'm not going *in* there, and nor's she." She stops. She's laughing, and her teeth are chattering. "I've left the soup on," she says.`, then: `"Mum's up," says Pia. "She's got her shawl back. She said, 'What did you want with it?' and so I told her, I told her all of it; and she hit me with a *spoon*." She rubs her arm, and she's smiling. "There's not a thing to her," she says. "It really hurt."`, after: `She's standing up as straight as a post. She's a good deal taller than you'd thought. "What is it?" she says.` }],
    },
    { // a man of sixty-five, in the Weighhouse queue, who is never wanted
      open: `"This is my eleventh go," says the old man in the queue. He has a cushion with him, and a flask. "They sit me down, and they have a look at me, and they write something. And she says, 'Thank you, Mr Lund, you can go home.' She's *very* nice about it." He sniffs. "It does get to you," he says.`,
      after: `He unscrews the top of the flask, and offers you it, as a man does who knows where he is with a queue. "Ask away," he says. "I'm behind the *rattler*."`,
      back: `"She had a trainee in," he says. "He read out what's down on my card. It's got 'No', and there's a line under it."`,
      asks: [
        { if: UNREAD, q: `You want to be taken?`, a: `"I don't say *want*. But you'd like to be asked! I was a hewer. I could shift nine ton in a day. And there's lads go by me who've never lifted more than a cat; and she says, 'Oh, *yes*,' and she gets out the good pen."` },
        { if: UNREAD, q: `Is there any work for you here?`, a: `"I do the queue. I hold places, it's a button. I tell them what'll happen, there's a cold bit, and then there's a bit with a lamp. I had a young girl on Monday. I said to her, 'It's nothing, it's only a chair.' I waved. I had her place kept for her till *six*."` },
        { if: UNREAD, q: `Do they tell you why not?`, a: `"I asked. She put her hand on my arm. She's got cold hands. She said, 'You've done your bit, Mr Lund.'" He's screwing the top back on. It takes him a few goes. "I've been trying to work out if that's a *compliment*," he says.` },
        { if: READ, q: `You couldn't have known.`, a: `"No. That's what everybody says. They're very good about it, they bring me soup." He unscrews the flask, and he screws it up again. "It was *warm* in there," he says. "I'd tell them that. I'd say, 'It's warm, at any rate.'"` },
      ],
      bye: [`It's their loss, Mr Lund.`, `(Hold his place for him.)`],
      when: [{ if: READ, text: `The old man's on the step of the Weighhouse on his cushion, with his flask between his feet. He hasn't unscrewed it. "I sent them *in*," he says. "I'd say, 'It's only a chair.' I'd wave to them." There's somebody's page nailed up behind his head. "Eleven times," he says, "and she kept on sending me home. She was being *kind*."`, then: `"I go over it," says old Mr Lund. "Who I waved to." He's got his cushion under his arm, and nowhere to put it. "There was a young girl, on a Monday. I kept her place for her." He looks at the planks on the door. "I'm still keeping it," he says. "I know. But I'd *said* that I would."`, after: `He turns the flask round in his hands. "You don't have to stand," he says. "There's no queue."` }],
    },
  ],
  drifter: [
    { // a man of twenty-six, at the Pond, who took Baek on for ten scrip
      open: `"Which way's the platform?" says the man, very carefully. He has one eye shut, and it's a remarkable colour. "I only came up to see. There was a slate. It said 'ten scrip.' I remember putting my *coat* down."`,
      after: `He turns his head till he's got you in the eye that works. "There you are," he says. "Were you saying something?"`,
      back: `"I've found my coat," he says. "I was *wearing* it."`,
      asks: [
        [`How long did you last?`, `"I've been told. It was the time that it takes to say, 'Look out.' There was a fellow said it to me. I turned round to thank him." He feels his jaw. "I've had a tooth come *in*," he says. "I'm nearly sure that I'd not got that one before."`],
        [`Where were you going?`, `"I was going to go on the Line. I've been to the city, I've been to Four Ways; I'm seeing the whole thing. I'd got to the end, and there it was. There's nothing after this. It's just the hill. I think I took it *personally*."`],
        [`Did he say anything to you?`, `"He carried me over here. He'd got me like you'd carry a baby. He said, 'You've got a good chin.' He put some of my scrip back in my pocket. It wasn't *mine*. I'd come with nothing. I've been sat here trying to work out if I won."`],
      ],
      bye: [`(Turn him to face the platform.)`, `I think you won.`],
    },
    { // a woman of thirty-six, on the platform, who came for work and found a strike
      open: `"I walked here," says the woman on the platform. She's got one shoe off, and there's not much of the sock. "It was nineteen days. There was a man told me that they'd always take on at Two-Twelve. And I came round that corner, and there was a big *sign*, and everybody stood there with their arms linked."`,
      after: `She's putting a folded bit of paper in the shoe. It says HANDS WANTED on it. "It's thicker than the leather," she says. "Yes?"`,
      back: `"I had some of the soup," she says. "I'd to sign for it. I thought, 'They'll want something.' I'm still waiting for them to *want* something."`,
      asks: [
        { if: OUT, q: `Did you think of crossing the line?`, a: `"There's a door round the side. A fellow in a good coat came to find me, he said that it's double. I'd got my hand out." She's looking at the hand. "There was a woman in the picket, with a baby. She wasn't shouting. She just moved *over*, so I'd be able to get past."` },
        [`Where will you go?`, `"There's Number Four. It's over the col. They've got no paper and no boss, and it's tin, and you eat what you dig. Only it's up *there*." You both look at it. There's snow blowing off the top. "I'd want the other shoe," she says.`],
        [`What did you do before?`, `"I'd a stall in the Old Market, I sold thread. There was a water fine. I don't know, I can tell it so that it was somebody's fault. I can tell it so it was mine. I'd nineteen days, I had it *both* ways."`],
      ],
      bye: [`(Give the shoe a look.)`, `Have another bowl.`],
    },
  ],
  trader: [
    { // a man of twenty-six, on the platform, who sells collars
      open: `"Nobody ever got a contract with a dirty neck," says the young man with the tray. It's all collars. "You only want the *front*. It's a scrip for an hour. You go into the office, and she'll look up, and all that she can see is from about here to here. You could have a *tail*."`,
      after: `He clips one on you, and stands back. "Oh, that's a *citizen*," he says. "That's a man who's never carried anything. Go on."`,
      back: `"I had a fellow go in with it," he says, "and he got it! He's gone up on the car. He's gone up with my *collar* on."`,
      asks: [
        [`What sort of contracts are there?`, `"There's labour, and that's a pick. There's service, and there's citizen. She'll lay it out for you, it's all as written. I tell them to look at the plant that she's got. It's alive. It's the only one on this whole platform. You think to yourself, 'That's what she can do for things that keep *still*.'"`],
        [`Have you been in yourself?`, `"I did it in four minutes. She said, 'What have you to offer the Concern?' And I said, 'I've got forty collars.' She'd not got a box to put that in. She looked at me as though she was going to have to go and get a *man*."`],
        [`Who does your washing?`, `"My nan. She's got the only white hands on Nursery. It's lye. She'll have forty of them out on the line, all in a row, on a Sunday, and the wind gets up. It looks as if there were forty fellows all stood there with their *heads* blown off, bowing."`],
      ],
      bye: [`(Keep your chin up.)`, `An hour. And I'll mind it.`],
    },
    { // a woman of forty-two, on the platform, who hires out a telescope
      open: `"A scrip a minute," says the woman. She's got a brass telescope on a tripod, and it's pointed at the hill. "It's all green, up there. You can see the orange tree. If they've left a blind up then you can see somebody having their *breakfast*. Mind the eyepiece. It's hot. There's been people *crying* on it."`,
      after: `She gives the glass a wipe on her skirt, and has a quick look herself. "They've moved a chair," she says. "Go on."`,
      back: `"He's got a new dressing gown," she says. "Him on the third terrace. It's *blue*. There's been a crowd."`,
      asks: [
        [`What do people look for?`, `"There's a woman, Saba, she comes every morning. I don't charge her. She goes along every terrace, from the left, looking for her husband. And she gets to the end, and she says, 'He'll be on *lates*.' And she goes to work."`],
        [`What do you look at?`, `"There's an old man who sweeps. He's got a broom, and he stops, every day, under the tree. He looks up at it. He never touches it. He's got such a way of standing there. I've been thinking that I'd like to give him my *arm*."`],
        [`Do they know that you can see them?`, `"There was a little girl, once. She'd be six or seven. She'd got hold of a pair of glasses, and she was looking *back*. I'd got one eye on her and she'd got one eye on me. I waved. She put them down, and she looked at her hand; and then somebody came and drew the blind."`],
      ],
      bye: [`A minute, please. The tree.`, `He'll be on lates.`],
    },
  ],
});

export const PIT = place('tm_pit', {
  settler: [
    { // a woman of twenty-five, of the face crew, who won't say the word
      open: `"Don't say it," says the young woman with the pick. "Whatever it was. You were going to say something about the roof. We don't. We say, 'She's *resting*.' You can say 'rest', and you can say 'sit down'. You never say that she might do the other."`,
      after: `She raps on a prop with her knuckles, twice, and she listens to it with her mouth a bit open. "All right," she says. "Go on."`,
      back: `"There was a new man said it," she says, "in the *cage*. We'd all to turn round three times. You try that, there were nine of us."`,
      asks: [
        [`Is it safe down there?`, `"There's always one who digs and there's one who looks up. We swap. You get so that you know what she's thinking. She'll tick. She'll drop a bit of dust on your neck, very gently. It's when she's *polite* that you want to be off."`],
        [`Who owns the mine?`, `"It's whoever's down it. You hang your tag on the board, and you go and dig, and Gaspard weighs it; and there's no office. I was born owing, over the hill. I got my first pay here, and I held it. I said, 'Who do I give this to?' And they all *fell* about."`],
        [`Can I dig?`, `"You ring for the cage and you take a tag. It's the old pillars, for a beginner. It's nine for a tub from the east side, if you can read a roof. Can you read a roof?" She looks at you. "Then it's the *pillars*," she says.`],
      ],
      bye: [`She's resting.`, `(Rap twice on the prop.)`],
      when: [{ if: F('tm_digger', 'tamed'), text: `"We've got a *beast*," says the young woman with the pick. She isn't using the pick. "It does what it's told! It goes along the face, and you walk behind it with a shovel, and it *hums*. I've been doing the looking up. That's all I do, now. I look up." She raps on a prop, twice. "She doesn't mind it," she says.` }],
    },
    { // a man of fifty-three, on the spoil heap, who builds walls
      open: `"It's not a wall," says the man on the spoil. It's a wall. It's as high as his chest, and it goes all round the heap, without a drop of mortar; and there's a gate. "I only started so it'd stop *sliding*. And then there was a nice flat one. And then I'd got to find something to go next to it."`,
      after: `He turns a stone over in his hands, and tries it, and takes it back out. "It wants to be *there*," he says. "It just doesn't know. What was it?"`,
      back: `"I took it all down," he says. "There was one near the bottom that I'd never been happy with."`,
      asks: [
        [`What's it going to be?`, `"My wife says it's a house. She came out, and she stood in it, and she said, 'That's where the stove is.' I hadn't thought that it was a house. I moved a bit, so there'd be somewhere for the *smoke*."`],
        [`What did you do before you came here?`, `"I was on the Concern's roads. It was twenty years, and I never finished a thing. You'd do your mile, and they'd move you on. There was somebody came along behind me and put the *name* on it."`],
        [`Does anything grow up here?`, `"There's pines. There's a sort of a grey moss. I've got a row of something along the south side of that, where it's warm. I don't know what it is. It came in on somebody's boots." He steps over it with great care. "It's doing *very* well," he says.`],
      ],
      bye: [`(Find a flat one. Hold it out.)`, `It's a good place for a stove.`],
    },
    { // a man of forty-six, on the spoil heap, once a pay-office clerk
      open: `"I'm on the shovel," says the man. He says it before anybody can ask him to do anything else. He's got soft hands with new blisters on them. "I came over the col in the autumn. I was a clerk. I don't generally tell people. They generally *know*."`,
      after: `He leans on the shovel, and it slips, and he gets it again. "I'm getting better," he says. "What did you want?"`,
      back: `"One of them gave me some grease for my hands," he says. "I wrote his mother up in *March*. He knows I did. He showed me how you rub it in."`,
      asks: [
        [`What did you write?`, `"'Over the line.' That was my part of it. They'd pass me a sheet, and I'd write that at the bottom, with the date. I've a very clear hand. I'd do forty of a morning. And I did one, and it was *mine*. I'd written it out before I'd looked. I'd done a nice tail on the 'y'."`],
        [`Do they hold it against you?`, `"There's a woman here who I did. She came and sat down next to me, on the first night, with her bowl. She didn't say anything. I couldn't eat. She said, 'You want to get that down you, it's *cold* up here.' That's worse than if she'd hit me. I told her so. So she hit me."`],
        [`Would you ever write again?`, `"There's nothing here to write. 'No paper past this point.' I had a bit of chalk, and I did the slate for Gaspard, the once; and I did it very neat; and everybody went *quiet*. He rubbed it out with his sleeve. He said, 'No offence.' He does it all in lumps."`],
      ],
      bye: [`You're getting the hang of that shovel.`, `(Look at the blisters. Nod.)`],
    },
    { // a woman of forty-nine, at the stream, with sixty people's washing
      open: `"Sixty," says the woman at the stream, up to the elbows in snowmelt. "It's sixty shirts, and it's sixty of the other. I know this lot better than their mothers did. There's a man here who's got a stripe on him like a *badger*, and he's told everyone that he can swim."`,
      after: `She slaps something on a rock till it gives up. "I can't feel my hands," she says, "so I'm in no hurry to get them back. Go on."`,
      back: `"There was a sock over," she says. "There's *always* a sock over. But it was a left, and it was still warm."`,
      asks: [
        [`Whose is that one?`, `It's a grey shirt, with a darn in the elbow, on the end of the line by itself. "He's Abasi's," she says. "He went down the path one night, and the greys had him. He'd left it with me. I do it with the rest. It isn't *dirty*. I just don't like to miss him out."`],
        [`Who's safe to talk to here?`, `"They'll all talk to you. There's Ragna, on the winding drum. She walked the first twelve of them over that hill in the snow; and there's nobody comes or goes but she hears about it. She has two pairs of socks, and she's worn them through to the *leg*. She paces."`],
        [`How do you get it dry in this cold?`, `"You don't. It goes stiff. You bring it in like a plank, and you stand it up round the stove, and it sits *down*, one after another. You've got the whole camp there, kneeling. The little ones say good night to it."`],
      ],
      bye: [`(Wring the other end.)`, `Leave him on the line.`],
    },
    { // a man of thirty-six, in the yard, who wants the place renamed
      open: `"What happened to *Three*?" says the man in the yard. He's got a hand up, as if you'd been about to argue. "That's all I'm asking. We're called Number Four. It's the *Concern's* number. We've got no paper, and we've got no boss, and we're still answering to what they painted on the box!"`,
      after: `"I'm bringing it up again on Friday," he says. "I've got a seconder. She thinks that it's about the *latrine*."`,
      back: `"It went to a vote!" he says. "I'd got 'Freehold', and 'New Tin', and there was some wag put down 'Emilio'. It *won*."`,
      asks: [
        [`What would you call it?`, `"Something with a bit of a *lift* to it. I said 'Highmost', and Gaspard asked me if I'd had a knock on the head. I said, 'All right then, what do you say when you wake up in the morning, and you look out?' He said, 'I say, *shut that door*.'"`],
        [`Is there a Number Five?`, `"There's One and Two on the far side, they're drowned. There's Six, at the Skirts, that's where they had the fall." He counts it up on his fingers. "There's somebody up that hill who's got a list," he says, "and we're still *on* it. We're just the one that hasn't sent anything in."`],
        [`Does it matter to anyone else?`, `"It does to my boy. He was born here. He's the first that ever was. He's four, and he's four at Four; and he thinks that it's named after *him*. I'd have to get it past him. He'll be five in the spring, and I don't know what he's expecting."`],
      ],
      bye: [`Highmost has something.`, `I'd have voted for Emilio.`],
    },
    { // a man of thirty-eight, at the lamp board, laid up with a broken leg
      open: `"Boots," says the man by the lamp board, with his eyes closed. He's got a leg up on a crate, in splints. "That's Lubna; and she's been running. That's two of the east crew, and one's got a stone in it." He opens an eye. "I don't know *you*. You walk as if there'd be a floor."`,
      after: `He has his back against the board, with all of the brass tags hanging round his ears. "I'm not going anywhere," he says. "Ask."`,
      back: `"There you are," he says, before you've come round the corner. "You've had those *mended*."`,
      asks: [
        [`What do the tags mean?`, `"You go down, you take it with you. You come up, you put it back. So you look at the pegs, and you know who's under your feet. I'd never looked at it from this side. I'm sat here of an evening, and there's a gap, and it's *six minutes past*. I never knew that anybody did this for me."`],
        [`How did you break it?`, `"I'd love to say that it was the pit. I was hanging up a *shelf*. I've been under that mountain for nine years, I've had a ton of rock go by my ear. And there was my wife, stood there with a jar in her hand, saying, 'Left a bit.'"`],
        [`Do they ever lose anyone?`, `"There's not been one, below, since the snow. It's the path. It's them who try to come over to us." He turns his head and looks along the pegs. "We've sixty," he says. "There's three that I'd cut a tag for, this year. I've got them in my pocket. I didn't know where to *hang* them."`],
      ],
      bye: [`(Walk away normally. If you can.)`, `Listen out for me.`],
    },
  ],
  street: [
    { // a man of thirty-eight, in the bunkhouse, who had a port taken out
      open: `"What time is it?" says the man on the bunk. He's got a dressing, under his ear, that he keeps putting a hand to. "It used to tell me. I had it in my head. It'd say, 'It is seven o'clock, and you're *late*.' I had her cut it out. I've not known what time it is since *Tuesday*."`,
      after: `He tips his head, as you would with water in your ear. "There's nothing there," he says. "I keep on looking. Go on."`,
      back: `"I was hungry," he tells you, "and I thought, 'It must be dinner time.' And it *was!* I worked it out from the *inside*."`,
      asks: [
        [`Did it hurt?`, `"Tova gives you a bit of leather. She says, 'It's quicker than you'd think.' It isn't. But there's a second, right at the end, and it all goes off. It's like when somebody's been hammering, next door, for eleven years. I thought that I'd gone deaf. I could hear the *stove*."`],
        [`What did it say to you?`, `"It's what you owe, mostly. It'd be there when you woke up. It had a lovely voice. It'd say it so gently. And it did my mum's birthday, I'll give it that; it'd say, 'It is your mother's birthday. A card is four scrip.'" He touches the dressing. "I'll have to *remember* it, now," he says.`],
        [`Will they come after you?`, `"I'm off their board. I'm a bit of something in a dish. If they wanted me then they'd have to come up here and *look*." He seems to find that very funny. "They'd have to go round, knocking," he says, "like anybody else."`],
      ],
      bye: [`It's about now.`, `(Listen to the stove, with him.)`],
    },
    { // a boy of twelve, by the lamp board, who isn't as tall as the pick
      open: `"I'm the same as the *pick*," says the boy. He's got his back up against it, and his heels are off the ground. "You can go down when you're as tall as the pick. That's the rule. Is it touching? You've got to look from the *side*."`,
      after: `He's come down off his toes. There's about two inches in it. He looks at you, daring you to have seen. "What?" he says.`,
      back: `"I've put some moss in my boots," he says. "Don't *tell*. It's squelching."`,
      asks: [
        [`Do you want to go down that much?`, `"They all come up *black*, and they're all laughing about something, and you say, 'What is it?' and they say, 'Oh, you had to be there.' I'm never there! I do the goats. There's nothing's ever happened with the *goats*."`],
        [`Whose rule is it?`, `"Ragna's. She keeps the pick by the drum. She measured me on my birthday, and she looked for ages. She said, 'No.' And I think that she'd got her *thumb* on it. She looked glad. Why'd she be glad?"`],
        [`What else is there to do here?`, `"There's a hole in the west side that goes in, and it's warm, and it smells. We're not to go in it. There's a bucket that goes right down the mountain, on a rope. Grown-ups can ride in that. I got in it, once, for a go. I was nearly at *East Halt*."`],
      ],
      bye: [`(Look from the side. Say nothing.)`, `It's touching. Nearly.`],
      when: [{ if: ANY(F('tm_family_in', 'escorted'), F('tm_family_in', 'path'), F('tm_family_in', 'adit')), text: `"There's a *boy*," says the boy by the pick, in a sort of shout that he's trying to whisper. "He's called Ikenna, and he's twelve! He's come over the top. He's seen a *garden*." He's got two sticks, and he's holding one of them out for somebody who isn't there yet. "I'm going to show him the bucket," he says.` }],
    },
  ],
});
