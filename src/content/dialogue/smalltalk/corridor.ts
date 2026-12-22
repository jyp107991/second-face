import { ALL, F, NOT, place } from './lib';

/** The Line: Four Ways and its clock, the two halts, and Yard Nine. */

const PAID = F('rc_halts', 'paid'), PASSED = NOT(PAID), WRECK = F('rc_derailed'), RUNS = NOT(WRECK); // the through

export const FOURWAYS = place('rc_fourways', {
  settler: [
    { // a woman of thirty-one, under the canopy, with a fast watch
      open: `"It'll chime in a second," says the woman, looking at her watch. Nothing happens. A good while after that, the clock chimes. "There," she says. "I'm four minutes fast. I've had it all already, you see. I'm only waiting for you lot."`,
      after: `"You're about to ask me something," she says. She checks. "Yes. Now."`,
      back: `"I've said hello to you," she tells you. "You'll have been a bit behind."`,
      asks: [
        [`Couldn't you put it right?`, `"I could. But I've got used to it. If the soup's going to boil over then I'm *there*. I got to my own wedding and there was nobody in. I sat there, and I'd four minutes on my own, being married. It was the nicest bit of the day."`],
        [`Does everybody here live by that clock?`, `"You can't help it. It's a guild town, and it's the Line's town, and the clock's the only one of them that never put its prices up. They shut the shops by it. There's a baby born and they all look up."`],
        [`When do the trains go?`, `"There's the seven o'clock, and it's seven in the morning, both ways: the west, and the Yard. It's twenty-five a leg. It's Sixty that pulls it, and you'll hear her before you see her. *I'll* have heard her before that."`],
      ],
      bye: [`(Wait four minutes.)`, `I'll catch you up.`],
    },
    { // a woman of forty-five, under the canopy, who keeps the lost property
      open: `"Is this yours?" says the woman with the handcart. It's a wooden leg. She looks at both of yours. "No. Well, somebody got off without it, and I'd just like to know how he was *walking*."`,
      after: `She has a rummage. "Umbrella," she says. "Umbrella. Half a flute. What were you after?"`,
      back: `"He came back for the leg!" she says. "It wasn't his. He'd just always *wondered* about it."`,
      asks: [
        [`What do people leave on trains?`, `"It's never what you'd think. There was a cake, with a name on it. There's a letter that says, 'Don't read this until I've gone,' and it's not been opened, so I suppose he didn't know either. I've got a tin with somebody's grandfather in it. I say good morning to him."`],
        [`How long do you keep it?`, `"The guild says a month, and then it's sold. I've a very big shed, and a very bad memory for dates. I had a girl come for a glove after six years. She'd still got the *other* one on."`],
        [`Have you ever left anything?`, `"I got off here to stretch my legs," she says, "when I was twenty-three." She waits for you to see it. "And it went. So I thought, well, somebody'll be along. I went and sat in the office." She gives the cart a shove. "I'm on the list," she says.`],
      ],
      bye: [`It's not my leg.`, `Say good morning to him for me.`],
    },
    { // a woman of twenty-five, under the canopy, meeting a man she has only written to
      open: `"Do I look like somebody called Ona?" says the young woman. She's holding a paper flower. "He's on the seven o'clock. We've been writing for two years. I told him that I was *tall*."`,
      after: `She's up on her toes. She's been up on them for so long that they're shaking. "Go on," she says. "It takes my mind off my calves."`,
      back: `"He came," she says. She has let go of the flower. "He told me that he'd got a horse. He hasn't got a horse. He was so *sorry*. I said, 'I've got something to tell you as well,' and I got down off the box."`,
      asks: [
        [`How did you find each other?`, `"I sent off for a kettle. He was the one who packed it. There was a note in the spout that said, 'This one whistles in tune.' So I wrote back, and I said, 'It's flat.' That was all. That was two *years* ago."`],
        [`What did he say about himself?`, `"That he's got brown hair, and he's kind to things, and he has a horse. I thought, 'I don't mind about any of it.' But I'd been going on about these shelves that I can reach."`],
        [`What if he doesn't like you?`, `"Then he can get the next one back, and it's tomorrow at seven. There's a berth on the dead siding, Batista rents it out. So he'd have a whole night to change his mind in." She thinks. "And so would I," she says.`],
      ],
      bye: [`You could be. If you kept your chin up.`, `Is there a box that you could stand on?`],
    },
    { // a woman of forty-eight, in the street, at war with the through train
      open: `"Hold that end!" says the woman, and you've got a wet sheet. "It goes by at two in the night, at I don't know *what* speed, and it takes the lot. I've had pegs go through a window. I've seen my own nightie going to Meridian."`,
      after: `"Pull," she says. "And *snap* it. There. I can listen to you round a peg."`,
      back: `"I've moved it round to the south side," she says grimly. "And now it's the smoke."`,
      asks: [
        { if: RUNS, q: `Doesn't it slow down for the station?`, a: `"It's got a green lamp, all the way from the hills to the city. It belongs to those people. It doesn't blow, even. They used to blow. You'd lie there, and you'd hear it coming, and you'd know that somebody knew you were there."` },
        [`Whose train is it?`, `"It's the guild's engine and it's the Concern's cars. My husband says that's progress. I said to him, 'Then *you* go and get my nightie.'"`],
        [`What's it like to live here, apart from that?`, `"It's clean, and it's regular. Nobody's ever late for anything, and there's nobody ever comes round for no reason. My sister's in Shale. She says that people just walk *in*. I don't know if I'd hate that or not."`],
      ],
      bye: [`(Fold your end into hers.)`, `I hope that it got to see the city.`],
      when: [{ if: WRECK, text: `The woman's washing is out across the street, and it's hanging perfectly straight. She has a peg in her hand, and she's just looking at it. "Two o'clock came," she says, "and there was nothing. It's lying on its side out past the East Halt. I'd been wishing it all sorts." She pegs up a nightie. "Not that," she says.`, then: `"I can't sleep," she says. "I lie there, and it gets to two, and it doesn't come. And I *hated* that thing." She gives you the end of a sheet. "My husband says that I'm the only woman he knows who could miss having her pegs stolen."` }],
    },
    { // a girl of fourteen, in the street, who spots trains
      open: `"Quick! Don't *talk*," says the girl. She's flat on her stomach with her ear to the rail. "It's Sixty. She's got a flat on her third wheel, it goes *tunk*. She's past Kettle." She sits up. She has a line across her cheek. "You can say something now," she says.`,
      after: `She's got her book open on her knee, and she's sharpening the pencil with her teeth. "What?" she says.`,
      back: `"You were on page nine," says the girl. "I've started doing people as well. You go *tunk* too, but only when you're tired."`,
      asks: [
        [`What's in the book?`, `"All of them. It's what time, and which engine, and how many cars on. There's a man at the window says that he's got a register, and it's official. I asked him if I could look and see who's *right*. He had to go and lie down."`],
        { if: NOT(F('rc_engine')), q: `How many engines are there?`, a: `"There's Sixty. And there's Dorcas, she's a proper big one, she's in the shed at Yard Nine, and people come out of there looking sad. Everything's got to be Sixty. She does the seven o'clock, and then it's her that does the through. Nobody's asked her."` },
        [`You're allowed to do that on the track?`, `"The watch shoots, if you're on it out of the timetable. So I look at the timetable." She says it with some pity. "I know when it's *not* coming. That's most of the time. That's what grown-ups don't get about trains."`],
      ],
      bye: [`(Try not to go tunk.)`, `Put me down as on time.`],
      when: [{ if: F('rc_engine'), text: `"There's *two*!" the girl yells at you, all the way down the street. "It's Dorcas! She's out! She goes *whump*, and then there's a bit where you think she's forgotten, and then she goes *whump*!" She's crying, and she's still writing down the time.` }],
    },
  ],
  labourer: [
    { // a man of twenty, under the canopy, learning to shout
      open: `"All *change!*" shouts the young man, and it goes up at the end like a kettle. Two pigeons leave. "I've got to do it so it comes from down here," he says, and he hits himself in the stomach. "I'm on trial till the end of the month."`,
      after: `"*Change*," he says, very low; and he shakes his head. "Go on. It rests it."`,
      back: `"All change!" he booms. Everybody on the platform stands up. He's appalled. "It *worked*," he says. "What do I do now?"`,
      asks: [
        [`Is it hard?`, `"You've got to sound like you don't mind if they do or not. Old Pettit used to do it, and they'd cry. He could do 'Yard Nine and the East' so that you'd *miss* people. I do it and somebody says, 'Are you lost, son?'"`],
        [`What are the rules here?`, `"There's four of them, up on the board. You don't go on the track. You don't steal. There's two more, and I shout them every day and I couldn't tell you. It's when you've got to *think* of it that it goes."`],
        [`Where can I get a drink?`, `"Batista's. He'll not serve you till the seven o'clock has gone, so there's a whole room of people in there looking at a cup. He does food as well. And he's got a berth, out on the siding, with a real curtain."`],
      ],
      bye: [`From down here.`, `(Stand up when he shouts.)`],
    },
    { // a man of thirty, at Batista's, who walks the track and counts
      open: `"Eleven thousand, two hundred and six," says the man at the bar, and he shuts his eyes. "And then there was a *butterfly*." He drinks what's in front of him. "It was a good one, I'll give it that. I'll have to start again tomorrow."`,
      after: `His lips are moving. He gets to the end of something. "Right," he says. "I've parked it. What?"`,
      back: `"I got to fourteen thousand," he says. You wait. "It was my mother," he says. "She'd brought me my *sandwiches*."`,
      asks: [
        [`What are you counting?`, `"Sleepers. I walk the length and I look at every one of them, to see if it's rotten, and you've got to have a number for it. They want to know how many there are. They've got a figure in the office. It's *round*. You can't tell me that it's a round number."`],
        [`What do you see out there?`, `"Hares. A boot. There's writing on some of them, underneath, if you turn it over: that's the first gangs. There's one that just says 'Hot'." He nods to himself. "It *is*," he says. "It's right by a culvert. You're stood there, and you think, 'Yes, mate.'"`],
        [`Is it safe, by the cut at Kettle?`, `"I walk through that bit whistling, so that they'll know that I'm nobody. It's a deep old place, with the sides up over you. There was a guard got killed there. You'll hear that it was robbers. I didn't hear that they'd *taken* anything."`],
      ],
      bye: [`Eleven thousand, two hundred and seven.`, `Watch out for butterflies.`],
    },
    { // a man of thirty-nine, in the street, who winds the clock
      open: `"Two hundred and twelve steps," says the man. He has a crank handle over his shoulder as long as his arm. "And it's forty turns. And you've got to do it before it wants it, or it *looks* at you. I'm the one who winds it."`,
      after: `The clock chimes, over your heads. He listens, right to the end of it, like a man listening to his child do a recitation. "Yes?" he says.`,
      back: `"I overslept," he says, "and I ran, and I got there with a *minute* on it. Nobody knew. Only I've not been able to eat."`,
      asks: [
        [`What happens if you're late?`, `"I was ill, once. There was a boy did it. It lost four minutes. There was a man missed the seven o'clock, and he never got to his brother. He came up those stairs to find me. He wasn't angry. He only wanted to see what it *looked* like, from the back."`],
        [`What's it like up there?`, `"It breathes. You wouldn't think so. It takes a big one just before it strikes, and all of the pigeons know, and they shut their eyes. I've got a chair. My wife says, 'It's me or the clock,' and I said, 'What time is it?' It was a joke!"`],
        [`Is it ever wrong?`, `"Not for ninety years. There's a little window in it, with a number that goes up on the first of the year, and it does that by itself. I've looked all over for what does it. I've had the whole back off. There's a cog in there that isn't *joined* to anything, going round."`],
      ],
      bye: [`It looks very well.`, `(Listen to it with him.)`],
    },
  ],
  trader: [
    { // a man of forty-three, under the canopy, who sells bolts
      open: `"Bolts," says the man, "by the pound. Rust's extra." There's a blanket spread with them. "And before you say it, no. They're all *loose* ones. I've never undone a bolt in my life that wasn't already thinking about it."`,
      after: `He closes his hand round one, and puts it in a pocket. "That's a personal one," he says. "Go on."`,
      back: `"I've had a man in from the Line," he says. "He bought eleven, and he said, 'I know this one.' He knew its *name*."`,
      asks: [
        [`Where do you find them?`, `"I walk behind the train. It shakes them out. That's all it is, it's only gleaning. I had a real bad night about it, once; I got up at three, and I went out there with a spanner, and I put nine back."`],
        [`Who buys loose bolts?`, `"The halts do, on the quiet. They've to keep up the length and they've not been paid for it, so they come to me, and they buy back what fell off. I do them a price. I can't *look* at them, mind."`],
        [`What does the guild say?`, `"There's Kask, who's the factor, and he sat in that window and watched me for a whole morning. I thought, that's it. And then he came down, and he bought one. He said that it was for his desk." He shakes his head. "I think about that," he says. "I think that he was *lonely*."`],
      ],
      bye: [`I'll leave them to think about it.`, `Put another nine back.`],
    },
    { // a man of thirty-four, under the canopy, with one cup
      open: `"Clean cup, clean water," says the man, giving the cup a wipe. There's just the one, on a chain, and the chain's round his wrist. "It's a button. You wouldn't believe who's had their mouth on that. I could write a *book*."`,
      after: `"Drink up," he says. "I can't go anywhere until you've finished."`,
      back: `"There's a lipstick on it," he says. He turns the cup to the light. "I didn't sell to any lipstick."`,
      asks: [
        [`Where's the water from?`, `"That's the engine's. It's out of the column. There's Sixty has six tons of it and I have a bucket, and nobody's ever complained, although I did have a man who said that he felt *punctual*."`],
        [`What do people talk about, waiting?`, `"Where they're going to. It's never where they've been. And if it's late then they start to look at one another. I saw two people fall in love over nineteen minutes, and it pulled in and they never spoke. It was the *right* train. That's what killed it."`],
        [`What do they say about the robberies?`, `"That it's always the one car, and it's got a seal on it, and they're in and out before you've got your boots on. There's two hundred on the board for whoever says who. I've got two hundred people a week drink from this, and there's not one of them has said, 'I could do with that.'"`],
      ],
      bye: [`(Drink up.)`, `I'd wear it round your neck.`],
    },
    { // a man of thirty-seven, on the platform, a traveller in glass eyes
      open: `"Do you mind if I open this?" says the man on the platform bench. He undoes the catches. There are sixty eyes in it, on blue velvet, and they all look at you. "I travel in them," he says. "I like to give them some air."`,
      after: `He is polishing a brown one. He holds it up next to you, and he puts it back. "No, no, you've got two," he says. "Go on."`,
      back: `"There's one of them's started to follow people," he says. "It's the green. I've turned her round."`,
      asks: [
        [`Is there much call for it?`, `"One a week, perhaps. You can't *push* it. You sit there, and they come and stand a bit to one side, and they say, 'I'm only looking.' And I say, 'Well, quite.' I had to wait nine years before I could use that."`],
        [`Where do you go?`, `"All up and down. The Yard; and there's a coach goes on to the hills, and it's all turnips and lamps there, and they're very proud. Then it's the city, for the browns. I had a night at Tollhouse, and there was a man in a *cage*. He bought a blue one."`],
        [`Is there one that you wouldn't sell?`, `He lifts out the tray. There is another one beneath it, by itself, hazel, with a fleck. "It's very like," he says. "It isn't *hers*. I got the fleck a bit low down." He looks at it, and it looks at him, and he puts the tray back.`],
      ],
      bye: [`(Nod to all sixty.)`, `I'm only looking.`],
    },
    { // a woman of forty-four, on the platform, who lends handkerchiefs for waving
      open: `"Have you brought something to wave?" says the woman on the platform. She's got a tray of folded white squares. "They never have. They get right up to it, and they've only got their *hand*. It's a button to borrow, and I'll want it back dry."`,
      after: `"If it's wet it's two," she says. "I don't make the rules. Well, I do. What was it?"`,
      back: `"Eleven out this morning," she says, "and nine back, and they were all of them wet. I haven't the heart. I'll charge the *next* lot."`,
      asks: [
        [`Does it matter what you wave?`, `"You try it. You're stood there with your arm up, and the train's going, and you look like you're asking to be excused. But if you've got a *hanky*, then you've done it right. It lets the rest of your face alone."`],
        [`Who do people wave to?`, `"It's girls going into service, mostly. And there's boys, going to go and be rich. There's a woman who comes on Tuesdays and there's nobody on the train. She has a good wave, and gives me it back, and says, 'Thank you, that's *much* better.'"`],
        [`Is there anyone who'd wave to you?`, `"What a question!" She squares up her pile. "I had a lad went on the seven o'clock with his father's coat on. He was all right. He leaned out. And I was looking for a button in my purse, because I'd got to pay for my hanky." The corners are all exactly straight. "It was somebody else's tray, then," she says.`],
      ],
      bye: [`I'm not waving to anyone.`, `(Borrow one, anyway.)`],
    },
  ],
  drifter: [
    { // a man of thirty, on the platform, who is handsomer on his ticket
      open: `"Who does that look like to you?" says the man leaning on the pillar. He's got a toll card, with a likeness on it in pencil. It's of somebody clear-eyed and rather splendid. "She did it in half a minute," he says. "I've been stood here since, trying to *do* it."`,
      after: `He lifts his chin a bit, and looks sideways at the card. "Is that nearer?" he says. "Never mind. What?"`,
      back: `"I had a shave," he says. "It's made it worse. You can see that it's *me*."`,
      asks: [
        [`Who drew it?`, `"The girl at the ticket window. She does everyone. They've got to have your face on it so that you can't sell it on. She's never looked at you above a second. I went back and I asked her, 'Where did you see that?' She said, 'You'd just decided to go somewhere.'"`],
        [`Where are you going?`, `"I was going to go to the city, and be nobody. That's what I bought it for. But *he's* not going to go and be nobody, is he? Look at him. I think that he's got a sister he ought to write to."`],
        [`What happens to all the faces?`, `"They keep a copy. They all go off south in a bag. So that's down there in some drawer, thinking that I'm like that." He puts it away, inside his coat, on the left. "I'd hate for them to be *disappointed*," he says.`],
      ],
      bye: [`It's the eyes. It's very like.`, `Write to her.`],
    },
    { // a man of forty-two, on the platform, who plays chess by train
      open: `"He's had my bishop," says the man on the platform. He has a folding board on his knees with nine pieces left on it. "It came up on the seven o'clock, wrapped up in a sock. There's a note. It just says, 'Oh dear.'"`,
      after: `He has got a finger on a pawn, and he takes it off. "I've got until seven tomorrow to do something stupid," he says. "What is it?"`,
      back: `"I sent him the queen," he says. He's pale. "I meant to send him the *knight*. It went out of here at thirty miles an hour."`,
      asks: [
        [`Who are you playing?`, `"He's a signalman, out at the edge of the hills, past the Yard. I've never met him. We've been at it for three years, a move a day. I know that he bites his nails. He's left-handed, and he was very low last winter. It was all pawns."`],
        [`Weren't you waiting for a wagon?`, `"To Tollhouse, yes. It was three days ago. It was here, and it was leaving, and he'd just gone and opened up his whole left side. I couldn't *leave* him like that. I said to the driver, 'I'll walk.'"`],
        [`Who's winning?`, `"It isn't really that sort of game. He could have had me in the spring. I saw it, and I thought, well, that's that. And there was a sock came, and he'd moved his rook one along, to no purpose at all. So I moved mine one along too." He smiles at the board. "There's no rush," he says.`],
      ],
      bye: [`(Point at the knight.)`, `Give him my regards. In a sock.`],
    },
  ],
  guard: [
    { // a man of twenty, at Batista's, on Gorse's stool
      open: `"It's not taken," says the young guard at the bar, in a rush, about the stool that he's sitting on. "I mean that it was. It was Gorse's. They said, 'You've got his post, so you'd better have his *stool*.' I can't get my feet down on it."`,
      after: `His feet don't reach the rail. He hooks them round the legs. "Go on," he says.`,
      back: `"I've had it cut down an inch," he says. "There was a silence. And then Batista gave me the bit he'd sawn off."`,
      asks: [
        [`Who was he?`, `"He was the guard on the last car. He was shot at Kettle, up on the roof. They all say that he'd a temper, and that he paid for every drink. That's all I can get. You'd think if you'd been *alive* there'd be a third thing."`],
        [`What do you do on the last car?`, `"I sit up on the top with a lamp and a rifle. You're supposed to look backwards. It just goes away from you, all night. I've started saying goodbye to things. 'Goodbye, tree.' It helps you to stay awake."`],
        { if: NOT(F('rc_bandits')), q: `Are you afraid of the band?`, a: `"They say it's one car they want, and they're gone in the time it takes to drink a cup. They've never hurt anyone who wasn't..." He stops there, and he looks at the rail, and at his boots. "They never say what he was *doing*," he says. "When he got shot. I asked, and they all looked at the clock."` },
      ],
      bye: [`Goodbye, tree.`, `It's your stool now.`],
    },
    { // a woman of thirty-seven, at Batista's, who always misses
      open: `"I've never hit anybody," says the guard at the bar, and there's a sort of challenge in it. "Eleven years on the watch, with a rifle, and it's a *shooting* offence, being on that track. They've sent me on a course."`,
      after: `She holds out her hand for you to see. It's as steady as a shelf. "I don't know *what* it is," she says. She drinks. "Ask."`,
      back: `"I got the weathercock," she says, "at four hundred yards. There was a boy on the line. I said, 'Oh! *Damn*.'"`,
      asks: [
        [`Do you miss on purpose?`, `"What a thing to say to a guild guard." She looks into her cup. "The first one was a man who'd dropped his hat. He was going back for it. I had him right there on the end of it. I thought, well, it's quite windy." She shrugs. "It's been windy ever since."`],
        [`What did they teach you, on the course?`, `"To breathe out. I came top. I'd got to be careful after that, there was a sergeant looking at me. I missed a *cow*. I said that it had moved."`],
        [`Is anybody else like that here?`, `"There's old Brodsky, who made the rule. 'The watch shoots.' He'll read you it, and he won't blink. And he goes through the sheets at night, and he knows how many rounds go out and what they hit. He sent me a note. It said, 'Windy again.' That was all. He'd put it in the *file*."`],
      ],
      bye: [`It's a breezy sort of place.`, `Watch out for weathercocks.`],
    },
    { // a woman of twenty-four, at the handcar sprint, who counts
      open: `"One, *two*, one, *two*," says the young guard, not to you. She's a hand on each knee, and her head down. She holds up a finger, and gets her breath. "We're the left car. I count and he pumps. He's got arms like that, and no more *rhythm* than a landslide."`,
      after: `She's got one ear on the other car. "They're off the beat," she says, delighted. "Go on, I'm listening."`,
      back: `"He was in time!" she says. "For a quarter of a mile. He got so pleased about it that he *stopped*."`,
      asks: [
        [`What is all this?`, `"It's the sprint. It's after the last down train, when there's nothing due, it's all in the timetable. Two handcars, and you go to the signal and back. There's money on it. It's for the watch, but they'll let anyone have a go who can keep his thumbs in."`],
        [`What's the trick?`, `"It's going up that does it, not coming down. Everybody shoves *down*. And let the points come to you, they've got a bite. There was a man from the city who did it all with his back. We posted him home."`],
        [`Do the guards all get along?`, `"There's some who think that it's a war, and there's some who took it for the coat. I'm for the coat. But you get out there, and it's dark, and you're going like *that*, and there's somebody's breath going in and out with yours..." She straightens up. "It's a very warm coat," she says.`],
      ],
      bye: [`One, two.`, `Two on the left car.`],
    },
    { // a man of twenty-two, at the sprint, who pumps
      open: `"I'm the *arms*," says the young guard, and he shows you. They're very large, and there's steam coming off him. "I just go up and down till she says. She said 'stop', once, and I didn't hear, and I'd got to West Halt."`,
      after: `He's lying on his back on the platform, with his boots still going gently up and down. "Mm?" he says.`,
      back: `"She says I've got to *feel* it," he tells you, very worried. "I feel it in my arms. Is that not where it is?"`,
      asks: [
        [`What did you do in West Halt?`, `"They gave me a bun. There was this little lady, she never said a word, she put it in my hand. And they'd nothing on the shelf behind her. I saw that. I ate it on the way home, and I kept thinking, 'I've had their *bun*.' I've not told the factor."`],
        [`Do you win?`, `"We're the fastest there is, only it's not always in the right direction." He sits up. "I'd do it if there wasn't a race," he says. "There's a bit, on the flat, where you're not doing it any more. It's doing you."`],
        [`What do you think of her?`, `"Who, Liya?" He goes the colour of a signal. "She counts," he says. "She's got a very good... It's how she says 'two'." He lies down again and puts his hat on his face.`],
      ],
      bye: [`(Put his boots together for him.)`, `Listen for the two.`],
    },
    { // a man of twenty-five, at the sprint, who holds the flag
      open: `"On my flag," says the young guard to both of the handcars; and then to you, through his teeth, "I dropped it. It's down there. It's between the rails. Is there anybody *looking*?"`,
      after: `"Do I look as though I've got a flag?" he says. He's got one arm straight up, and a glove in it. "Good. What?"`,
      back: `"I used a sock," he says. "It was a *false start*. There was somebody's bishop in it."`,
      asks: [
        [`Couldn't you just get it?`, `"On the *track*? Out of the timetable?" He looks up the platform to where a woman with a rifle is leaning on a post. "She'd have to have a shot at me. She'd miss, they say that she always does. But what if she's been waiting for someone she doesn't *like*?"`],
        [`Is it a good job, the watch?`, `"It's boots and a coat, and Batista does us half price. You do your bit up and down. There's a rack of rifles, and we get told not to think about it. I got told that so many times that I started."`],
        [`Where's the next train?`, `"It's seven tomorrow. I'll nip down for it then. If I'm quick I'll get the flag, and I'll be on the platform, and I'll wave it. I'll be the only one that's ever been *early* with a flag." He looks quite hopeful about it.`],
      ],
      bye: [`(Stand so that nobody can see.)`, `It's a very convincing glove.`],
    },
  ],
});

export const HALT_W = place('rc_halt_w', {
  labourer: [
    { // a woman of forty-one, on the south side, who airs the empty houses
      open: `"That's the Dragans' stove drawing," says the woman. She has a ring of keys at her belt, and she's come out of a door with nails in it. "I light them all, turn and turn about. If you let a house go cold it gets it into its head that nobody's coming."`,
      after: `She breathes on a window pane and rubs it with her sleeve. "They'd a cat that used to sit just there," she says. "What is it?"`,
      back: `"I had my dinner at the Afolabis'," she tells you. "I laid it for five. I wasn't being daft. It's only that it's a five sort of a table."`,
      asks: [
        [`Where did they all go?`, `"Where there's money. We keep the track. There's an old agreement about it, so much a week; and there was a new man, and a new paper, and it stopped. They all said that they'd write. I've got a shelf of what they said they'd send for."`],
        { if: ALL(PASSED, RUNS), q: `Does the train ever stop here?`, a: `"If you put up the flag, for the seven o'clock. There's a big one goes by in the night, and that wouldn't stop for the Burn. It's got all its blinds down. I shake my duster at it."` },
        { if: PAID, q: `Will they come back now?`, a: `"There's a letter from the Dragans! It says, 'Is it true that it's stopping?' I ran in and I told the stove." She's half laughing, and she wipes her face with the duster. "I've got to get all those *nails* out," she says.` },
      ],
      bye: [`(Wipe your feet, for the Dragans.)`, `It smells lived in.`],
    },
    { // a woman of sixty-seven, on the south side, who bakes
      open: `"Mice," says the old woman, before you've said anything at all. She's got flour up to her elbows, and there's a great many loaves behind her. "We get a lot of mice. Big ones. They like it with a bit of salt."`,
      after: `She slaps the dough over. "I'm just baking," she says. "There's nothing in that. People *bake*."`,
      back: `"They're very clean mice," she says. "One of them's sent me back the cloth. It'd been folded."`,
      asks: [
        [`That's a lot of bread for a small place.`, `"Is it?" She looks at it as though somebody else had brought it. "I'm no good with numbers. I'm sixty-seven. You start, and you think of who might be cold, and you go on a bit." She gives you one. It is still hot. "There," she says. "*You're* a mouse."`],
        [`Is there anywhere here to buy anything?`, `"Socorro, at the keeper's house, she'll find you a bed if there's one to be found, and she'll not hear of money. We've a tower, but the tank leaks. It's shut. You don't want to go up there." She says that last bit to the oven.`],
        [`Has it always been this hard?`, `"I've seen three of them. There was the winter that we ate the seed. You find out who you've got next door. I've got the *best* next door." She punches the dough down, with her whole weight behind it. "They can write that on their paper," she says.`],
      ],
      bye: [`I never saw a mouse.`, `(Fold the cloth.)`],
    },
    { // a woman of fifty, on the platform bench, who knits
      open: `"Hold up your foot," says the woman on the platform bench. She squints at it, and goes on knitting. "It's not for you. It's only that I've twelve to do, and I've had to guess. They're about like that, I should think, or a bit less."`,
      after: `The needles don't stop. "Knit one," she says. "Go on. Purl one."`,
      back: `"That's nine," she says. "One of them's come out for somebody with a very *thin* leg. I expect that I had it right."`,
      asks: [
        [`Who are they for?`, `"Whoever." Click, click. "There's always somebody who's come a long way in the wrong shoes. You don't ask them. I had an uncle on this halt who used to ask everybody everything, and he's the only one of us who ever went and lived in the city."`],
        [`What do you do when it's quiet?`, `"It's always quiet. I sit here, and I listen to it. There's the wire, that sings, and that means that it's going to be cold. There's Eamon talking to a bolt. And there's twice a day that everybody shuts up at once, and it goes by, and then somebody says, 'Well.'"`],
        [`Where does the path go?`, `"South? That's Openfield, it's a day. They'll feed you if you'll dig. It's a good road for going down in the dark, that one, if you'd a reason to. It's got a wall most of the way." She turns her row. "I only mean that it's *sheltered*," she says.`],
      ],
      bye: [`Well.`, `They'll be glad of them. Whoever.`],
      when: [{ if: F('rc_stock_gone'), text: `She's still there on the bench, and she isn't knitting. She doesn't look as though she knows what to do with her hands. "I heard that it went all right," says the woman. "I don't know what. I just heard that something did." She looks at your feet. "Come here," she says. "Those'll want doing."` }],
    },
    { // a man of twenty-five, leaning on the platform, with a bag packed
      open: `"I'm off," says the young man. There's a bag at his feet. The strap has worn a groove in the platform. "I've said goodbye to everybody. I said it on Tuesday as well. My mum's stopped coming out for it."`,
      after: `He looks up the line, and down the line. "I've got till seven," he says. "So."`,
      back: `"The kettle was *on*," he says. He kicks the bag. "You can't go when the kettle's on."`,
      asks: [
        [`Where are you going to go?`, `"Yard Nine. They'd have me on the engines. Or I'd go to the city, and see what a stair looks like that goes *up*. I'd a cousin who went, and he writes that it's marvellous. He's asked us to send him some of the bread."`],
        [`What's stopping you?`, `"There's nineteen families. I got the pencil out. There's who does the tower, there's who can lift a rail; and there's who carries old Tahoma in when his chest's bad. It came out that it was *me*, three times. I rubbed it out, and I did it again."`],
        [`Do you want to go?`, `"I want to have *been*." He says it as if he'd only now got it in his hands to look at. "I'd like to come back up that track in a hat. And they'd all say, 'Look who it is,' and I'd put the kettle on."`],
      ],
      bye: [`It's a good groove. Keep the strap in it.`, `Get the hat first.`],
    },
  ],
  settler: [
    { // a man of sixty-five, on the south side, with a flag
      open: `"It might stop," says the old man. He's got a red flag, rolled up under his arm, as neat as an umbrella. "I was the flagman. I put this up in the air and it'd come down off the hill with the sparks flying, and stop *there*. Just there. By my boot."`,
      after: `He's looking up the line past your shoulder. He's polite about it. "I'm listening," he says. "It's only the one ear that I want."`,
      back: `"It didn't," he says. "But I'll tell you what. I had a feeling that it *thought* about it."`,
      asks: [
        { if: ALL(PASSED, RUNS), q: `Do you still put the flag up?`, a: `"Every night at two, for the through. It's not allowed. I stand well back. It goes by with a noise like the end of the world, and I hold it out like that, till it's gone. He sees me. I know that he does. He'll put his hand up to the glass."` },
        [`What was it like, when they all stopped?`, `"You'd get your tea off the step of it. There'd be a parcel; there'd be a man with a joke. There was a girl got down to buy an apple, and it went without her. That's my wife. She never did forgive the apple."`],
        [`Don't you get cold out here?`, `"There's a lad comes and carries me in, if I've been coughing. He grumbles about it. He's off to Yard Nine, he tells me. I get him to tell me it every night, all about the engines, and we're home before he knows it."`],
      ],
      bye: [`It might stop.`, `(Stand well back, with him, for a bit.)`],
      when: [{ if: PAID, text: `"By my *boot*," says the old man with the flag. He is standing very straight, and he can't get any further. He points. There's a chalk mark there on the platform's edge, and somebody has drawn a box round it, and written: HERE. "I put it up," he says, "and it stopped. It was only the seven o'clock. It stopped."`, then: `"It stopped again," he says. "I've stopped counting. There was a fellow leaned out, and he said, 'Morning, Dad.'" He shifts the flag to the other arm. "I'll have to have a think about a new one," he says. "This has only ever been *held*."` }],
    },
  ],
});

export const HALT_E = place('rc_halt_e', {
  settler: [
    { // a woman of twenty, on the south side, who does the names on the doors
      open: `"I do them over when it rains," says the young woman. She's got a lump of chalk and she's on her knees at a nailed-up door, going round the letters. HAAS. "It's thirty-one doors. I didn't know most of them. I've only ever met their *names*."`,
      after: `She blows the dust off an A. "Tell me when it's straight," she says. "I've stopped being able to see it."`,
      back: `"I've done yours," she says. She shows you; it's on a bit of wall with no house to it. "It's in case you wanted to stop. You needn't."`,
      asks: [
        [`How many of you are there?`, `"It's fourteen. It was forty-five, when I was little. You'd get up, and there'd be somebody's curtains gone. They'd never tell you to your face. So I started looking at everybody's curtains, first thing. I still do. I do *mine*."`],
        [`Why don't you go yourself?`, `"There's Kofi, who's thirteen; and there's nobody near his age but me, and I'm twenty, and he thinks that I'm a hundred. If I went then he'd be a boy on his own, with a lot of very old people being nice to him. I had two years of that. I know what it's *like*."`],
        [`What's here to see?`, `"There's a drawing on the tower, down low. It's a train with faces in the windows, and it's got more windows than you'd think. I've never found out who did it. I don't go over it when it rains. It doesn't seem to need it."`],
      ],
      bye: [`It's straight.`, `(Straighten your name, a little.)`],
      when: [{ if: WRECK, text: `The young woman's got her chalk, and she isn't writing. The cutting's lying there behind her with the through on its side in it. "I'd got it in my head that I wanted it to *stop*," she says. "Just the once. I used to lie there and wish for it." She puts the chalk back in her pocket.` }],
    },
    { // a man of fifty-one, on the south side, the last of the band
      open: `"You've missed the *tune*," says the man with the tuba. He empties it onto the step. "That's all right. So did I. We were nine, once, the East Halt Band. I'm the oom. They've all gone off somewhere and taken the pah."`,
      after: `"Oom," goes the tuba. He waits, where the other bit would be. "That was us," he says. "What can I do for you?"`,
      back: `"There's a boy's been doing it on a *tin*," he says. "I went 'oom,' and there was somebody behind the tower went 'pah.' I had to put her down for a minute."`,
      asks: [
        [`Who did you play for?`, `"The trains! There was a band at every halt, and they'd come in, and you'd strike up. We played in a duchess. She'd got off by mistake. It was only two minutes, and off she went, and we'd got *thirteen* people here who knew somebody who'd nodded."`],
        { if: RUNS, q: `Do you still do it?`, a: `"When the seven o'clock goes by. There's no use playing to the other one, you'd never get your breath in. I do the oom, and I nod for the rest of them. I nod for the cornet a bit longer. She'd always come in late."` },
        { if: RUNS, q: `What do you all live on here?`, a: `"There's water, and nobody stops for it. There's a lad who sells tins. We don't ask him about the tins, and he doesn't ask us why we're so *thin*. You'll want to be talking to Imani, in the keeper's house, if it's anything that's got to be decided."` },
      ],
      bye: [`(Pah.)`, `(Nod for the cornet.)`],
      when: [{ if: WRECK, text: `The tuba's on the step, with a coat over it. "I heard it come off," says the man. "It's the lowest note I ever heard. It went right on down, and I could feel it in my *feet*." He pulls the coat a bit straighter. "I'll not play for a bit," he says. "It wouldn't be right, to go after that."`, then: `"I gave her a clean," he says. The tuba's still got the coat on, but there's a shine coming off the rim of it. "There was a *nut* in there. It's come off something. I've put it on the step, in case there's anybody comes back for it."`, after: `He has one hand on the coat, as you would with a dog. "She's all right," he says. "What can I do for you?"` }],
    },
  ],
});

export const YARD = place('rc_yard', {
  labourer: [
    { // a man of thirty-six, in the yard, who lives in a car
      open: `"Mind the *paintwork*," says the man. He's got his feet up on the dashboard of a car with no wheels and a small tree in the boot. "I'm in number nine. It's all numbered, along here. That's a very nice class of person, in the estate."`,
      after: `He winds down the window to hear you better. There isn't any glass in it. "Yes?" he says.`,
      back: `"Him in the van's been and put up a *gnome*," he says. He can't look in that direction.`,
      asks: [
        [`You live in that?`, `"There's no stairs, and the seat goes back. I had a house, and I'd always got to be somewhere *in* it. I sit here, and I've got the wheel, and I look out of the front. I've never felt so much as though I was getting somewhere."`],
        [`Who are the neighbours?`, `"It's yard hands, and there's a fellow by the fire who rides about under trains. And there's a couple in the hatchback. She threw him out, in the spring, and he went and lived in the *back*. You could hear them not speaking, through the parcel shelf."`],
        [`What's the work here?`, `"It's a depot. There's a shed for the engines, and there's a still for what they drink, and there's me, who shovels what they leave. There's one engine that does the lot. If she coughs in the night then all the lights come on, in all the cars. You'd laugh. It looks like a *road*."`],
      ],
      bye: [`(Close the car door gently.)`, `I hope you get there.`],
    },
    { // a man of thirty-three, in the yard, who sieves the grain
      open: `"That's a tooth," says the man with the sieve. He puts it with the others. "It's not a bad one. It's Openfield's grain, that's gone over, for the still, and they send it down in sacks, and you find *all* sorts. I had a ring yesterday. I had a lizard. He was all right."`,
      after: `He shakes the sieve, and has a look, and picks something out and puts it behind his ear. "Go on," he says.`,
      back: `"It was the ring I meant to tell you about," he says. "It's got 'Not Yet' written on the inside of it. I've been up half the night with that."`,
      asks: [
        [`What do you do with what you find?`, `"I send it back up with the empties, in a jar. There's a girl at that end writes a list. 'One button, thank you, that's Gerald's.' I've got a very clear picture of the whole place, and it's all small and it's been *dropped*."`],
        [`What's it for, the grain?`, `"It's drink, for the engine. That's what she runs on. It's bread that nobody could eat, so Jide boils it, in there, and out it comes at the other end as miles. You think that a train's iron. It's not. It's *toast*."`],
        [`Does the lizard work here now?`, `He opens his top pocket and you both look in. There's a bit of a stir. "He's on nights," he says.`],
      ],
      bye: [`Good night, lizard.`, `Not yet. That's a good one.`],
    },
    { // a man of fifty-four, in the yard, who used to fire Dorcas
      open: `"I was her fireman," says the grey man in the yard. He nods at the shed. You can hear someone in there, hitting something and talking to it. "Dorcas. Nineteen years. I've only ever been in love with two things, and I've outlived the one that could *cook*."`,
      after: `He's got a rag, and he's polishing a brass whistle that isn't on anything. "I can hear you," he says. "I'm a bit deaf on the whistle side."`,
      back: `"I said good morning to her," he tells you, "through the wall. It's daft. I left a gap."`,
      asks: [
        { if: NOT(F('rc_engine')), q: `What's wrong with her?`, a: `"There's nothing *wrong* with her. She ran, and then one day she didn't. There's some little green lamp blinking away in there, and Ida says that it's thinking. I said, 'She never had to think. She only had to be asked.'"` },
        { if: NOT(F('rc_engine')), q: `What was she like to work?`, a: `"Greedy. She'd have your arm. And she'd got a way of taking the bank out of the cutting, she'd drop her shoulder. You'd feel it right up through your boots, and you'd think, 'Oh, here we *go*, then.' I've not had that since. I've had stairs."` },
        { if: NOT(F('rc_whitlock_gone')), q: `Who's the man in the office?`, a: `"Whitlock. He's the Concern's. He's forever so sorry about everything. He came and stood next to me, and he looked at her, and he said, 'The old ones reach the end of their service.' I looked at him. There wasn't a mark on him. I thought, 'What did you ever do *yours* in?'"` },
        { if: F('rc_engine'), q: `What was it like, when she started?`, a: `"She coughed. She always did. She'd cough, and then she'd have a think about it. There was a whole yard full of people, and nobody breathed. And then she caught." He looks at the whistle. "Ida said a word that I'd no idea she had," he says.` },
      ],
      bye: [`(Leave a gap.)`, `Say good morning from me.`],
      when: [{ if: F('rc_engine'), text: `The grey man is sitting on an upturned bucket by the shed, black from head to foot, with two white tracks down his face. "They let me ride out on her," he says. "To the signal. She dropped her *shoulder*." He's holding the brass whistle in both hands. "It's only for tonight," he says. "I'm warming it."`, then: `"She goes by, and she drops her shoulder, and I put my hand up," he says. "I don't need to. The lad on the plate, he's not looking." He gives the whistle a rub. "*She* is," he says.` }],
    },
  ],
  tech: [
    { // a woman of forty-four, a fitter, who files things
      open: `"Give me your hand," says the woman at the vice, and she puts your thumb on a bit of steel. "Do you feel that? No? There's a hair on it. There's half a hair." She takes it back, and has one more stroke at it with the file. "Now you can't feel it *not* there," she says.`,
      after: `She blows off the dust and holds it up to the light. "It's getting there," she says. "I've only been on it since Sunday. What?"`,
      back: `"I finished it," she says. "I put it in the box, and it went *click*. I've been out here ever since. I didn't want to hear anything else for a while."`,
      asks: [
        [`What is it?`, `"It's a slide block, for Sixty. She does four hundred miles in a week, and there's no other. Ida won't stop her, since she can't. So I make whatever's going to break next, and I have it ready. I listen to her come in at night like you'd listen to somebody on the *stairs*."`],
        [`Don't they send you the parts?`, `"The Concern's got parts. It's all very shiny, and it comes in a case with a paper on top for you to sign. I read the paper. It says that it's ours for as long as it's *theirs*. I showed it to my boy, and he's eight, and he said, 'That's not what "ours" is.'"`],
        [`Where did you learn it?`, `"My gran. She'd give me a brick, and she'd say, 'Make me a round one.' It took me till I was eleven. She put it up on the shelf, and she said, 'Now do me another.'" She tries the edge with her thumb. "I've got them *both*," she says.`],
      ],
      bye: [`(Feel for the half a hair.)`, `Click.`],
    },
  ],
});
