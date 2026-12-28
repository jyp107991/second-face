import { ANY, F, NOT, place } from './lib';

/** Meridian, the lower city: Lantern Row, and Block Seven of the Stacks (the street and lobby, floor nine, the roof). */

const NIGHTS = NOT(F('lr_bout_won'));

export const LANTERN = place('md_lantern', {
  gilded: [
    { // a man of fifty-three, down from the Crown in a poor man's coat
      open: `"Evening," says the man, and he's working hard at it. "I'm from round here. I do... lifting." The coat has holes in it. The holes have been hemmed.`,
      after: `"Fire away, mate," he says, and he looks round to see if anybody has heard him say 'mate'.`,
      back: `"I've been lifting all day," he tells you happily. "I had to have a sit down. Is that right? Do they sit?"`,
      asks: [
        [`Where do you really live?`, `"Is it the hands?" He looks at them. "It's always the hands. I'm up on the hill. I've a very large house and nobody's ever spilled anything in it. Please don't say it so loud. There's a man over there who's been teaching me to spit."`],
        [`Why come down here?`, `"Somebody trod on my foot on Wednesday, and he said, 'Watch it, you daft old sod.' And he meant me! It was me that he was talking to. I've been back every night since."`],
        [`What should I see, on the Row?`, `"There's the pit, at the back, where they hit each other, and you'll feel dreadful. The green tube's cards, and don't. And the pink one's the Velvet; I only went in there to get warm, and I ended up telling a girl about my father for an hour."`],
      ],
      bye: [`Watch it, you daft old sod.`, `It's a very good coat.`],
    },
    { // a woman of twenty-eight, a Crown girl gone over to the Gilt, with a new tooth
      open: `"Don't make me laugh," says the woman. She's gold at the ears and gold at the wrist, and she's holding her jaw. "I've had the tooth done. It's the real stuff, it's the most beautiful thing you ever saw, and I can't open my mouth."`,
      after: `"Go on, but keep it boring," she says, through her teeth.`,
      back: `She smiles at you. It's like a door opening on a lit room. Then the cold gets at it, and she has to go and lean on a wall.`,
      asks: [
        [`Who did it for you?`, `"A man on the canal. The Concern'll do you a tooth, but it'll tell them when you've had a biscuit. This one doesn't tell anybody anything. It just sits there and it hates me."`],
        [`You're one of the Gilt?`, `"I'm two years down. Mother thinks that I'm at my aunt's. We take what the Crown's lost, and we sell it to the Crown. Half the time it's the same person. They say, 'Oh, I used to have one like that!' And you say, 'Did you?'"`],
        { if: NOT(F('bw_turf')), q: `What's past the chain?`, a: `"Bridgeward. We say it's ours up to the third lamp, and the Rustmouths say that it's theirs from there; and in between nobody's changed a bulb in a year, in case it means something. I dropped an earring there. I can see it. I can see it from here."` },
      ],
      bye: [`(Say something extremely boring.)`, `I hope it stops hating you.`],
    },
    { // a woman of twenty, outside the Velvet, who has never queued before
      open: `"What do you do in it?" The girl is dressed like a birthday, and she's third in the queue at the pink door. "Do you just stand there? And then it's you? I've never been in one. I think that it's the best thing I've ever done."`,
      after: `"Somebody pushed in, and everybody *tutted*," she says, thrilled. "Go on."`,
      back: `"I let somebody go in front of me," she says, "and then I got to stay in it for longer."`,
      asks: [
        [`Don't they have queues where you live?`, `"Things are already there. You come down and it's breakfast. I've been trying to think of something that I waited for. I think there was a horse." She thinks about it. "It was dead by the time I'd remembered that I'd asked."`],
        [`What are you here for?`, `"I'm being dressed. Madame Adeyemi does everybody for the Masques. You go in through that door as yourself, and there's pins, and she asks you things, and when you come out you're wearing the answer."`],
        [`What's it like up there?`, `"It's very clean," says the girl. She'd like to do better than that for you, and she can't. "You can see the whole of the city from it, and we've got a special chair to do it from. I hadn't known that it smelled."`],
      ],
      bye: [`You shuffle forward now.`, `(Tut at somebody for her.)`],
    },
  ],
  tech: [
    { // a man of twenty-three, who mends headsets at the violet door
      open: `"Do you like the sea?" says the young man. He has a coil of thin wire round his neck, and his eyes are red. "I do. I love it. And I was brushing my teeth today and I thought, I've never seen it. I've only mended it."`,
      after: `"Say something that's happened to you," he says. "I mean today. It helps."`,
      back: `"I know you," he says. He sounds happy about it, and then he doesn't. "Do I know you? Were you on a boat?"`,
      asks: [
        [`What is it you mend?`, `"The headsets, at the Lantern. You've got to run a reel through to test it, and it's somebody's best day, so I have it, at double speed, with a screwdriver in my hand. I've been married eleven times. I've been a woman with a dog."`],
        [`Should I try one?`, `"The first one's marvellous. You come out, and it's only the canal. But then you'll be sat at your own dinner some night, and it's good, it's a nice dinner, and you'll think, it's not as good as hers. That's when you want to stop."`],
        [`What's your own best day?`, `"I had one," he says at once. He thinks. You can see him going along a shelf, picking things up and putting them back. "There was a dog in it," he says. "Hang on. No."`],
      ],
      bye: [`I had some soup today.`, `Go and look at the actual canal.`],
    },
    { // a man of twenty-two, at the pit's chain, a cutter's boy, who reads the breaks for the odds
      open: `"Seventh rib," says the young man, and somebody behind him writes it down. "Left side. He'll be lifting that arm like a tray for a month." He sees you. "I can hear them. I'm with a cutter, days. You get an ear."`,
      after: `"Quick," he says. "They're only holding on to each other. I've got till they let go."`,
      back: `"You've got a bit of a click," he tells you. "No, I'm sure it's nothing. When you go up stairs?"`,
      asks: [
        [`Who's that writing it down?`, `"Mab's book-keeper. She likes to know what they'll be worth on Friday. And I get to see them after, for nothing, and set it, and he says that I've lovely hands. My own boss calls me 'you'."`],
        [`Is there any metal in there?`, `"There's not supposed to be. The house checks for it, with a magnet on a stick. But there's a lad had an elbow done in glass, all the way through, and he went by the magnet like a lamb. It was only when it *broke*."`],
        [`Does it bother you?`, `"It did at first. And then you've had your hand in one, and it's all packed in there so neatly, and he's been out here getting it hit." He shakes his head. "I'd keep mine in a box."`],
      ],
      bye: [`(Try not to click.)`, `It's when I go down stairs.`],
    },
  ],
  trader: [
    { // a man of twenty-six, who sells the morning after
      open: `"Buy it now, while you're still pretty," says the young man with the tray. "Lemon water, one Toll, for the head. A clean collar, two. And a note to say that you were with me: that's three, and I'll need to know who's asking."`,
      after: `"You look well," he says. He's a bit put out by it. "You're no good to me yet. What did you want?"`,
      back: `He looks at you, and he's already reaching for the lemon. "No?" he says. "I'd have put money on it."`,
      asks: [
        [`People buy a note?`, `"There's a judge up at the Spire who thinks that I'm forty people. I was somebody's sick uncle all through the spring. It got so real that I sent myself some grapes."`],
        [`What's the worst thing you can do here?`, `"Win. The hall gets sorry for you if you lose. It's in the pit, when you've won, and you've got it all in your pocket, and you think that you'll go home by the bridge. Go home by the boat. It's two Tolls, and he's never lost anybody."`],
        [`Is there somewhere to sleep it off?`, `"It's the bench at the tram stop or it's the canal wall. The wall's warmer. Nobody sleeps on the Row, though. They lie down for a bit, and they get up as if they'd just had an idea."`],
      ],
      bye: [`I'll come back uglier.`, `Give my love to your nephew.`],
    },
    { // a man of thirty-two, who hires out the crates round the pit
      open: `"That's a Toll, to stand on that," says the man, before you've stood on anything. "It's my crate. I carried it here. A foot off the ground, and you'll see it over anybody's hat. A Toll for the first round, and I'm not a monster, it's half for the second."`,
      after: `"I can talk," he says, "but you're to talk from down there."`,
      back: `"I've sold them all out but one," he tells you, "and the one's got a nail in it. I'm calling it the nail seat."`,
      asks: [
        [`What happens after the second round?`, `"There's never been one. I've got a price for it, though. I've got a price right up to the ninth." He looks at the pit, and his face goes soft. "Imagine that. *Nine*."`],
        [`Don't they just stand on them for nothing?`, `"They do when I'm not looking. So I took the bottoms out of two of them. You hear it go, and you go over there, and you say, 'That'll be a Toll.' They generally pay. They can't get off."`],
        [`Doesn't Mab mind?`, `"She gets a third. I didn't tell her that I was doing it, and I didn't offer. She came by on the first night and held her hand out. I don't know how she knew it was a third."`],
      ],
      bye: [`I'll stand on my toes.`, `(Look for the one with the nail.)`],
    },
  ],
  settler: [
    { // a man of twenty, on the kerb outside the Lantern
      open: `"I'm waiting for my dad," says the young man on the kerb. He nods at the violet door. "He's got a day in there that he likes."`,
      after: `"They put the light off for a second when the hour's up," he says. "I'll have to stop talking if it goes off."`,
      back: `"He came out," he says, "and he put his hand on my head. He hasn't done that since I was small. And then he saw me, and he said, 'Oh. Yes.' And he took it off."`,
      asks: [
        [`What day is it?`, `"It's got my mum in it. She'd got it recorded, for a joke, for his birthday. It's only them two going to the market. I'm in it, I'm four. I was being a pain about some shoes."`],
        [`How often does he come?`, `"It's every sixth day, and then it was every third. It's not that dear. They'd stop him, at the desk, if he asked for the evening as well, she's quite strict. So we go home, and I do him his dinner."`],
        [`Have you ever seen it?`, `"I had enough for it once. I got as far as the hook." He picks at the edge of the kerb. "It's not me that he goes in there to see," he says. "But I'd be stood right there, wouldn't I? I'd have to look at him looking."`],
      ],
      bye: [`Go easy on him.`, `I hope that you got the shoes.`],
    },
    { // a woman of twenty-five, off her shift at the Velvet, by the fire
      open: `"Don't tell me anything," says the young woman at the fire, before you've said a word. She's got her shoes off. "It's nothing against you. I've just had five of them, one after another, and I'm full."`,
      after: `"All right. But you've got to ask *me* things," she says. "You're not allowed to answer."`,
      back: `"It's my one that doesn't talk!" she says, and she moves her shoes along to make room for you.`,
      asks: [
        [`What is it you do?`, `"I'm at the Velvet. It's company, conversation, or the hour, and people think that they want the hour. They get there and they've paid for it, and they lie down, and they say, 'My mother never liked me.' And I look at the ceiling."`],
        [`Is she good to you, the Madame?`, `"She takes a third, and you've a room with a lock on it, on your side. If one of them's nasty then she goes in and she speaks to him. She doesn't raise her voice. There's one of them moved to the coast."`],
        [`What do you do when you're full?`, `"I come out here and I look at the fire. It's all just going up, isn't it? Nobody's asking it to understand." She wiggles her toes. "This is nice," she says. "You're ever so good at this."`],
      ],
      bye: [`(Say nothing, kindly.)`, `(Leave her to the fire.)`],
    },
    { // a woman of thirty-five, in the pit crowd, whose husband goes down in the second
      open: `"That's my husband, that is," says the woman next to you, very proud. "He's going down in the second. You watch his knees. Nobody does knees like him."`,
      after: `"Hush now. No, go on, he's only walking about," she says.`,
      back: `"Did you see him?" she says. "He put a little turn in it. I told him, 'Do a turn, you look like a sack.' And he did it!"`,
      asks: [
        [`He's losing on purpose?`, `"Don't be so loud, there's people here who've not been before. It's a job. He's a big soft lump, and he used to come home with his ears bleeding. Now he comes home with thirty Tolls and a bit of a limp, and he's got to remember which leg."`],
        [`Doesn't anybody mind?`, `"They all know. They bet on it as if they didn't, and they shout, and then they've had a night out. I'll tell you who minds. It's the little one who's got to hit him. She's got a real good left, and she's never got to find out."`],
        [`Who's the one who really fights?`, `"Anvil. You don't want to do that. He's three to one, and it's thirty to try, and he's as polite as you like, he'll help you look for your teeth."`],
      ],
      bye: [`I'll watch the knees.`, `Tell him that the turn was good.`],
    },
    { // a man of thirty, at the back of the pit, who is never right
      open: `"Who do you want to win?" says the man at the back. "Tell me, and I'll put twenty on the other one. I've never been right. Not once, in nine years. People buy me drinks."`,
      after: `"Don't tell me what you're going to do about it," he says. "I'd only think that it'd work."`,
      back: `"I thought that you'd not come back," he says, "so I knew that you would."`,
      asks: [
        [`You can't always be wrong.`, `"That's what I said! I put forty on it." He turns out his pocket for you, for evidence. "So I thought, I'll bet on me being wrong. And I was right. So then I was wrong. I'd to go and sit by the canal."`],
        [`What does it cost you?`, `"I had a flat. I'd got it from betting that I'd lose a flat, so I can't complain." He drinks. "I've had some very good friends out of it, though. When there's somebody poorly, their mum'll come and ask me, do I think they'll die."`],
        [`And what do you say?`, `"I say, 'I'm certain of it.' And I look them in the eye. There's four of them walking about now. I'm somebody's godfather." He watches the pit for a while. "I'm terrified that one day I'll just know something."`],
      ],
      bye: [`I think that I'll be fine. And you?`, `Bet against me, please.`],
    },
    { // a woman of twenty-four, on the pit's edge, who knits there for the lamps
      open: `"I'm not with them," says the woman. She has a ball of grey wool in her coat pocket and a sock on four needles. "It's the light. You find me another four lamps like that, on this side of the canal, that's free. I've done nine pairs, this winter."`,
      after: `"I'm turning a heel," she says. "So I may stop and swear at you. It's not you."`,
      back: `"Hold that," she says, and you're holding a sock. "I thought so. You've got normal feet. It's no use to me, I need a big one."`,
      asks: [
        [`Who are they for?`, `She points a needle into the ring. "Them. They fight in their bare feet, on *metal*, and nobody had thought. I leave them on the post. I've never said, and they've never said. But the big one had his on, on Tuesday, and he went round the whole pit so that I'd see."`],
        [`Don't you watch it?`, `"I can tell from the noise. When it goes quiet I drop a stitch. There's one in every pair. That one," and she finds it for you, under her thumb, "that's the night when the lad from the docks didn't get up."`],
        [`Would you make me a pair?`, `"You'd have to get in there first," she says, quite seriously, and she looks at your boots.`],
      ],
      bye: [`(Give the sock back.)`, `Mind the heel.`],
    },
  ],
  drifter: [
    { // a woman of thirty-six, outside the Gilt's door, who came for one night
      open: `She opens her hand to show you two Tolls, worn as smooth as buttons. "That's my tram home," she says. "I came down for the one night. That was nine years ago in the autumn."`,
      after: `Her hand's shut again. "I'll get the next one," she says. "What was it, my love?"`,
      back: `"I nearly went last night," says the woman with the two Tolls. "I'd got my coat on. And then they lit the pink one, and it was somebody's birthday."`,
      asks: [
        [`What kept you?`, `"I missed the last one. It was such a good night! I thought, I'll get the first one in the morning, and I'd met a man who juggled. You wouldn't credit how many mornings there are if you're not up for them."`],
        [`Is anybody waiting for you?`, `"There's a kettle that I left on. I do think about the kettle." She rubs one of the coins with her thumb. "I had a sister. She'll have gone round and turned it off. She'll have said something, too."`],
        [`Where would you send a stranger?`, `"Ask Kit, on the lamp post, and keep your hand on your purse while you ask. The boat's got the best view of it. You sit in the middle, and they're all upside down in the water, all the tubes, and it's so quiet that you'd think it was yours."`],
      ],
      bye: [`The tram's two Tolls. You've got it there.`, `Happy birthday to whoever it was.`],
    },
    { // a woman of twenty-seven, in the pit crowd, two Tolls short
      open: `"I've got twenty-eight," says the small woman with the strapped wrists. She isn't really telling you. "It's thirty to be the comer. I've been on twenty-eight since the summer. I keep having to eat."`,
      after: `She's bouncing on her toes. "Talk to me," she says. "I'm warm. I'll go cold."`,
      back: `"Twenty-nine!" she says; and then, quickly, "Don't give me one. People keep trying to give me one. It's got to be mine or he'll know."`,
      asks: [
        [`He's twice the size of you.`, `"He's got a bad right knee. He goes round on it, look, like a gate. I've stood here every night for a year. I could draw you his feet. He's never once looked at mine."`],
        [`Why do you want to?`, `"I've been hit," she says, "by someone I'd not paid. I'd like to see what it's like when I've put my money down for it, and there's a bell, and somebody stops it." She gives you a quick bright grin. "And I'd like to win."`],
        [`What are the rules?`, `"It's hands and iron. Guns go to Mab. She writes you down and she holds the money. He doesn't go for the head unless you do. So I shan't. That's how I'll get him to stop minding it."`],
      ],
      bye: [`Watch the knee.`, `I hope that you get your two.`],
      when: [{ if: F('lr_bout_won'), text: `"You did it!" says a small woman with strapped wrists. "You went and you *did* it, I was right here. I'd got twenty-eight." She doesn't know what to do with her face. "Did you see the knee? No? You did it without the knee?"` }],
    },
    { // a woman of twenty-four, at the pit's chain, who can't look and won't go
      open: `"What's he doing now?" The girl has her back to the pit and her hands over her eyes, as if one of them mightn't be enough. "Is he up? Don't tell me. Is there blood? Is there a lot? No, tell me."`,
      after: `"Keep talking," she says. "You keep looking at them, and keep talking."`,
      back: `"It's you," she says, with her eyes shut. "You had a good voice for it. The last one just kept on saying 'Ooh.'"`,
      asks: [
        [`Why do you come?`, `"It's the only place with a crowd that doesn't move. I've been walking since the thaw, on my own. And here everybody breathes in at once, and I'm doing it too, and I'm stood right up against somebody, and nobody thinks that it's odd."`],
        [`Where were you walking from?`, `"The coast. There was one house with a dog. I stopped a week for the dog." She opens two fingers, sees something, and shuts them. "Oh, his *ear*," she says.`],
        [`You could turn round.`, `"I did once. He was looking straight at me, he was upside down. He said, 'Evening.' I think that he was being polite."`],
      ],
      bye: [`He's up. He's all right.`, `(Say 'Ooh.')`],
    },
  ],
  street: [
    { // a woman of seventy, at the pit's edge, who used to fight in it
      open: `"I've stood in there," says the old lady, with her chin on the rail. Her nose has been broken so often that it's given up and gone sideways. "It was sand, in my day. You could hide a tooth in it."`,
      after: `"Budge up, I'm watching her feet," she says. "I can hear you from there."`,
      back: `"Give me your hand," she says, and she makes it into a fist for you, and moves the thumb. "You'll thank me."`,
      asks: [
        [`Were you good?`, `"I was slow. But I was hard to get off." She smacks a small fist into her other palm. "I'd a left that my own mother wouldn't stand near. I fought a man over a bed, once, and I won it, and I've still got it. I've still got him."`],
        [`Is it all fixed?`, `"The first one's a play. It always was, it's to get your coats off. But you watch the big lad after. He's never been fixed. He'd not know how. Somebody's going to put him down one of these nights, and he'll be so pleased."`],
        { if: NIGHTS, q: `How do I beat him?`, a: `"Don't get hit." She has a good wheeze at that. "Carry something for your knuckles. And get in *under*. Everybody stands back from a big one, where he's got the reach. Get in close and annoy him. You've the face for it."` },
      ],
      bye: [`(Move your thumb.)`, `I'll annoy him.`],
      when: [{ if: F('lr_bout_won'), text: `The old lady on the rail has got hold of your wrist and she isn't letting go of it. "I saw that," she says. She's seventy, and there are tears running down either side of a nose that's been broken nine times. "I saw it. You got in *under*."` }],
    },
    { // a woman of twenty-two, on the quay, with a magnet on a string
      open: `"Shh! I've got one," says the girl. She has a string going down into the canal, and she's drawing it up as if there were something asleep on the end of it. It's a spoon. "Oh well. That's a spoon."`,
      after: `She drops the magnet back in. Plop. "You talk," she says, "and I'll listen with my finger."`,
      back: `"I got a watch!" she says. "It's stopped. It's got 'Forever' on it. They've all got 'Forever' on them, the ones that get thrown in."`,
      asks: [
        [`What are you fishing for?`, `"Rings. They come out of the hall, and they've had a row, and there's a bridge right there. You hear them. 'Take your bloody ring!' and then, plop. I just wait till they've finished crying."`],
        [`Gold doesn't stick to a magnet.`, `"No," she says. You can see it going in. She looks at the string, and at the water, and back at the string. "I've been out here since the winter," she says slowly. "I've got a hundred and forty spoons."`],
        [`Is the water safe?`, `"It's warm. I wouldn't drink it. Shay's got the boat, he's two Tolls, and he'll not let you trail your hand in it. He says that you don't know what'll take an interest."`],
      ],
      bye: [`(Say nothing about the spoon.)`, `There's a man at Wen's who'd buy those.`],
    },
    { // a man of fifty-four, on the quay, whose street it was
      open: `"That's my front door," says the man on the quay. You look; it's a canal. "There, where that pink one's shining. When it's low you can see the top of the frame. Number fourteen. I'd just painted it."`,
      after: `He hasn't taken his eyes off the water. "I'm listening," he says. "I'm only making sure."`,
      back: `"It was low this morning," he says. "I got a look at the lintel. It could do with another coat."`,
      asks: [
        [`What happened?`, `"They turned the pumps round, twelve years back, and it was in the cellar on the Monday. And I thought, 'I'll get that seen to.' On the Thursday I was stood on the roof with a clock. I don't know why I'd got the clock."`],
        [`And then all this came?`, `"Perrin hung a tube up so that people wouldn't walk into it. That's all it was for. And then somebody came to look at the tube, and somebody else sold him a drink. They're dancing on my neighbours. They're not bad dancers."`],
        [`Would you go back?`, `"I've thought of that. If they ever pumped it dry. I'd have a street full of drunk people and a bridge over the top of me. But I'd wipe my feet," he says. "I'd go in and wipe my feet, and I'd shut the door."`],
      ],
      bye: [`It must have been a good colour.`, `(Look at the pink one for a while.)`],
    },
    { // a man of twenty-six, on the quay, the distraction
      open: `"Look out behind you!" shouts the young man, and points. There's nothing there. He looks at your belt, and he sighs. "You've still got it. She's not on tonight, is she? I'm only half of a thing."`,
      after: `"I'll not shout again," he says. "It's no good unless there's somebody round the back."`,
      back: `"Is that a *bear*?" he says to you, without much hope.`,
      asks: [
        [`Who's 'she'?`, `"Kit, by the bridge. She does the hands and I do the shouting. It took us a month to find the right word. 'Fire' is no good, they run. You want them to stop and turn round with their mouths open. It's 'Dad?'"`],
        [`You're telling me this?`, `"You've got to talk to somebody. I'm an artist, and I can't tell anyone. I did a whole fit, on the bridge, last week, I'd foam and everything, and there's this woman says to her husband, 'He's better than the one that we saw on Friday.' It was me, on Friday."`],
        [`What do you do with the money?`, `"She's got a mam in the Stacks. I've got a bad habit of buying hats." He's not wearing one. "They keep getting pinched," he says.`],
      ],
      bye: [`(Check your belt again.)`, `Dad?`],
    },
    { // a man of nineteen, at the pit's chain, who means to be on the card
      open: `"You look at that and you think, I could do that," says the lad. He's boxing the air a bit, and he keeps on hitting the fence. "Don't you? I've been practising. I've got a mattress. I've knocked that mattress all over."`,
      after: `"Go on, I can listen and do this," he says. He hits himself on the chin.`,
      back: `"I've got a name," he says. "For the card. I'm going to be The Hammer. There's already a Hammer. So I'm going to be The *Other* Hammer."`,
      asks: [
        [`Have you asked Mab?`, `"She felt my arm. She got hold of it, here, and she had a think, and she gave me a pie. She says that I can come back when I'm a different shape." He shows you the arm. "That's after nine pies."`],
        [`Have you ever been hit?`, `"By a door." He sees that that isn't it. "It was quite a fast door."`],
        [`What does your mother think?`, `"She thinks I'm at the mattress." He looks at the big one, who's breathing through what's left of his nose. "Does it hurt him, do you reckon? He never looks like it hurts him. I'd look like it hurt."`],
      ],
      bye: [`Eat the pies.`, `(Hold up your palm for him to hit.)`],
    },
  ],
  labourer: [
    { // a man of forty-one, with a bucket, who keeps the teeth
      open: `"Mind it, it's wet," says the man with the bucket. "I do the floor, between. And then I do the sawdust, and then I do the teeth." He's got a jar. He shakes it, and it's more than half full.`,
      after: `"It's wet there, too," he says. "It's all wet. Stand on that bit."`,
      back: `"There was a man came for one," he says, "and he went through the whole jar. He took one home, and it wasn't his. He said that it was close enough."`,
      asks: [
        [`Why keep them?`, `"You can't just tip them out! They're somebody's. I put the date on a bit of paper. There's a girl comes every spring to look at her dad's. I've got it in cotton wool, for when she comes."`],
        [`Is Mab a good boss?`, `"She pays on the night, and it's right, down to the button. I've seen her pay a man who'd cheated her. She said, 'That's what I owe you,' and she gave him it, and then she had him thrown in the canal."`],
        { if: NIGHTS, q: `How many have stood up to Anvil?`, a: `"There's not one this year. They come in, they're big lads, and they've told their friends. He lets them get a couple in, for their pride, and then it's my turn." He gives the bucket a bit of a swing.` },
      ],
      bye: [`(Stand on the dry bit.)`, `I'll try to keep mine.`],
      when: [{ if: F('lr_bout_won'), text: `"I've got something for you to see," says the man with the bucket. It's a scrap of paper with a date on it, and there's a tooth folded up in it. "That's his. That's *Anvil's*. I had to look up how to spell it. That's never been in the jar before."` }],
    },
    { // a man of sixty-two, at the pit's chain, stone deaf from the presses, who hears it through the fence
      open: `The old man has got both his hands flat on the fence and his eyes shut. "Don't talk," he shouts. "I can't hear you anyway. I was forty years on the presses. I get it through the wire. That's a good one! Did you feel that?"`,
      after: `He puts your hand on the fence, next to his. "THERE," he says.`,
      back: `"The big one's got slower," he shouts, for everybody. "It used to go boom. It's more of a *bom*."`,
      asks: [
        [`(Point at the fighters, and shrug.)`, `"The one on the left, he's quick, he comes through like a sewing machine. And then there's a gap, and that's him thinking. You don't want gaps. I'd not put money on a man with a gap."`],
        [`(Point at your ear.)`, `"The presses. You go home and it's still going, and then one night it isn't, and you lie there and you think, 'Oh, that's lovely.' And then your wife's stood there with her mouth going." He pats the fence. "She comes with me. She does the odds."`],
        [`(Shout) DO YOU EVER WIN?`, `"Half past nine," he shouts.`],
      ],
      bye: [`(Take your hand off the fence.)`, `(Shout) ENJOY IT!`],
    },
    { // a man of thirty-seven, at the pit's chain, who always bets on the wrong one, for the other's sake
      open: `"I've got next week's rent on him," says the man, and he nods at the ring, at the wrong one. "Everybody says he'll lose. Well, somebody's got to be on his side. It's not very nice for him, otherwise."`,
      after: `"I'm just going to shout something encouraging," he says, and he does, and it doesn't help.`,
      back: `"I lost it," he says. "But he looked up, you know, when he was on the floor. He looked right at me. He knew that there was somebody."`,
      asks: [
        [`Have you ever won?`, `"Once! They read my name out. I didn't know where you had to go for the money. I went and found the other lad after, the one who should have won it, and I bought him a dinner, and he cried. So it came out about even."`],
        [`What does your wife say?`, `"She says, 'Did he see you?' And if I say yes, then she says, 'Well then.' And if I say no, I'm on the floor for the night, with him."`],
        [`You could just clap.`, `He thinks about that for a long time. "No," he says. "They can tell."`],
      ],
      bye: [`(Clap for the wrong one.)`, `Did he see you?`],
    },
  ],
});

const ROOF = F('st_roof'), WET = ANY(F('st_roof', 'shared'), F('st_roof', 'nines')), BURNT = F('st_roof', 'burned'), THIRST = NOT(ROOF);

export const STACKS = place('md_stacks', {
  street: [
    { // a man of twenty-two, at the street fire, who races the stair
      open: `"Time me," says the young man, and he gives you a watch with no hands. "Oh, you just count. I'm only doing ten this time. My chest's still tight off the last one."`,
      after: `He's got one heel up behind him and he's hopping. "I'm keeping loose," he says. "Go on."`,
      back: `"Bo did nine in two minutes," he says bitterly. "He's twelve. He did it with a message in his mouth."`,
      asks: [
        [`Has anybody run all forty?`, `"I have. Well, thirty-eight. I woke up on thirty-eight with an old lady patting me with a wet sock. She says that I was still going, with my legs. There ought to be something for that."`],
        [`What do you get, if you win?`, `"You get to shout out of the window. Everybody stops what they're doing, all the way down, and they bang on a pan. I've heard it three times. I've never had it be for me."`],
        [`Is there a trick to it?`, `"Don't look at the numbers. And never sit down, not on any of them, and not on nine. There's people who sat down on nine years ago, and they've got curtains up."`],
      ],
      bye: [`One. Two. Three.`, `I'll bang on a pan.`],
    },
    { // a woman of thirty-seven, who runs the baskets
      open: `"Below!" bellows the woman, and a basket comes down past your ear on a long rope and stops at her knee. She looks in. "Two eggs, a boot, and a note. 'Dear Agnes. No.'" She sends it back up.`,
      after: `She's got a rope in each hand, and one round her foot. "I can hear," she says. "It's only my arms that are busy."`,
      back: `"Below!" You're already standing to one side. "They're all like that, after the first time," she says.`,
      asks: [
        [`What is all this?`, `"It's forty floors and no lift. You want an egg to come down, and you don't want to come down with it. It's a button for a drop, and it's three to go up past twenty, on account of the wind."`],
        [`What's the oddest thing you've had?`, `"There was a cat, from twenty-two, and I never got to the bottom of that. It's got a job. It sits in the laundry. There was a man lowered himself, once, and his wife was up there on the other end. They'd had words at about fifteen."`],
        [`Can I send something up?`, `"Who do you know?" She waits. "No, well. It's no use sending an egg to nobody. You go in and meet someone first. There's always somebody on a bench in the lobby who'll tell you about their knees."`],
      ],
      bye: [`(Step back from the ropes.)`, `Give my best to Agnes.`],
    },
  ],
  settler: [
    { // a woman of thirty-two, down from thirty-one for the first time in a year
      open: `"I've come down for something," says the woman, standing in the middle of the street with an empty bag. "It's been a year. I got to the bottom, and I came out here, and I can't think what it was."`,
      after: `"It'll come to me if I don't look at it," she says. "Talk about something else."`,
      back: `"It wasn't string," she says. She's got some string. "I got all the way back up to nineteen, and I knew that it wasn't."`,
      asks: [
        [`What floor are you on?`, `"Thirty-one. It's lovely, it's dry, and you get birds. I look at people from up there. They're about so big. I hadn't thought how much noise they'd be making."`],
        [`A whole year?`, `"You don't mean to. You're out of salt, and you think, I'll go tomorrow, and there's a basket. And then your knees find out. I had a sister on four. I used to wave." She looks up. "I ought to go and see if she's in," she says.`],
        [`Bread? Matches?`, `"No. It was somebody's *face*. I wanted to see somebody's face, up close." She looks at yours. She takes her time about it. "Well," she says. "It's a bit like that. Thank you."`],
      ],
      bye: [`I hope that it comes back to you.`, `Fourth floor. Go on.`],
    },
    { // a woman of thirty-four, watching the washing
      open: `"That's my blouse," says the woman. She's leaning on the wall, watching somebody go by. "That's fine. I've got her skirt. Her husband's in my dad's pyjamas. It's the wind. It gets in off the balconies, and we've all just stopped fighting it."`,
      after: `"Hold still a minute," she says, and turns your collar over to look at the name in it. "No. Go on."`,
      back: `"There's a green sock been going round this block for eleven years," she says. "I had it on Tuesday. I passed it on."`,
      asks: [
        [`Don't you ask for them back?`, `"You'd have to climb up there. You see something of yours go past on somebody, and you think, how has she got it so *white*? I followed a shirt up fourteen floors to ask."`],
        { if: THIRST, q: `Is there water for washing?`, a: `"It's Tuesdays, if Nine's got any. The Twelves have the tank for their trays, up on the roof, and Nine has the floor of it, and the rest of us have whatever Fitch is selling. You'll know when it's Wednesday. Everybody's shiny."` },
        [`Who sorts out the arguments?`, `"Gudrun Pruett does, in the lobby, with a book. She lets them shout. She writes down every word that you say, and then she reads you it back. I've never known anybody get past the first page."`],
      ],
      bye: [`It's a nice blouse.`, `(Do up your coat.)`],
    },
    { // a man of twenty-seven, on the lift motor
      open: `"There's nothing wrong with it," says the young man. He's sitting on the lift motor, giving it the crust off his sandwich to look after. "I've had it in bits four times. I put it all back. It's in better shape than I am."`,
      after: `He pats the casing. "She doesn't mind," he says. "Go on. We were only sitting."`,
      back: `"I oiled her," he says, "and I said, 'There you go.' And there was a sort of a click. I thought about that all night. It was probably the sandwich tin."`,
      asks: [
        [`Then why won't it go?`, `"It's waiting to be told. There's a wire goes off under the floor to wherever it is that tells it, and nobody's ever said. It's very good about it. It's been ready to go for about ninety years."`],
        [`They say that it does something at night.`, `"At two. It wakes up and it goes through the floors, it doesn't move, it only *thinks* it. Go up to Nine. There's a lady sits in the shaft room with her ear on the wall. She'll shift up for you."`],
        [`What if it did go?`, `"I'd be first in," he says. "I'd press forty. And I'd stand there with my hands down by my sides, like you're meant to. I wouldn't even look at the numbers."`],
      ],
      bye: [`Save her a crust.`, `Stand back when the doors open.`],
    },
    { // a woman of twenty-five, in the lobby, whose boy is in the laundry
      open: `"He isn't lost," says the young woman, reading the board. FOUND: ONE CHILD, FLOOR 22. "He's mine. He goes and sits in the laundry, since it's warm, and somebody finds him. That's the fourth time this month."`,
      after: `"I'll fetch him in a minute," she says. "It's the only chance I get to sit down."`,
      back: `"He's been found again," she says peacefully. "I've got till six."`,
      asks: [
        [`Don't you worry about him?`, `"In here? There's four hundred doors, and he's been fed behind most of them. I lost him for two days once, on the thirties. He'd put on weight."`],
        [`Is this a good place to live?`, `"You've got to climb it. But if you're ill there's somebody up and down with soup, and if you're noisy there's a broom. There's nobody going to look after you in the Precinct. They'd only know where you were."`],
        { if: NOT(F('st_flat')), q: `Could I get a room here?`, a: `"There's 9-14 empty. It was the Ostrows'. You'd ask Gudrun, over at the desk. It's two hundred and fifty, and she'll be wanting to know what you think about the roof. Whatever you do, don't have an opinion on the stairs."` },
      ],
      bye: [`Enjoy your sit.`, `I'll not find him, if I see him.`],
      when: [{ if: F('st_flat'), text: `"You're 9-14!" says a young woman on the lobby bench. "I said to them, somebody'll have that, it's got a stove. If you come home some night and there's a small boy asleep in it, just put a blanket on him and write it up on the board."` }],
    },
  ],
  tech: [
    { // a man of fifty-one, on the tram deck: the lift inspector
      open: `"I inspect the lifts," says the man with the case. He's waiting for the tram. "I come out every morning, and I look at them, and I sign to say that they're running. And then I go home on the tram."`,
      after: `"I've a minute," he says. He's got the form out, and he's blowing on it. "I like the ink to be dry."`,
      back: `"All in order," he says, tapping his case; and he looks up, at forty floors of people carrying water, and gets on with looking at the tram board.`,
      asks: [
        [`But they aren't running.`, `"No." He looks at his shoes. "There's only the one box. It says 'Running as per schedule', and there's a place for my name. I asked for a second box, in my first year. They sent me another copy of the first."`],
        [`How long have you been doing this?`, `"Twenty-six years. There was a boy on that stair, the day that I started, with a bucket on each arm. He said, 'Are you here to fix it?' He's got grandchildren." He shuts the case. "I sit on the other side of the platform now," he says.`],
        [`What if you didn't sign?`, `"I think of that. I think that it would go round and round up there, looking for a place to be put. And then there'd be a man out here with a different case." The tram's lamp comes round the bend. "I've got quite a nice pen," he says.`],
      ],
      bye: [`They're running late.`, `Try leaving it blank, some day.`],
    },
  ],
  labourer: [
    { // a man of thirty-five, by the stall, who carries water
      open: `"I'm not stopped, I'm resting it," says the man. There's a pole across his shoulders with a full can swinging on each end of it. "If you put it down, it's heavier. It thinks that you've given in."`,
      after: `"Ask me quick," he says, "I'm starting to feel them."`,
      back: `"That was twenty-six," he says, "and she'd only wanted the one can."`,
      asks: [
        [`What's it cost, to have it brought?`, `"It's a button a floor, for the pair. So you're better off living low, and it's cheaper high up, and it comes out the same. I worked that out on the stair. I've worked out nearly everything on the stair."`],
        [`Whose water is it?`, `"Fitch's. And if you ask him whose it was before that, he'll tell you about his cousin. I don't mind it being pinched. It weighs the same."`],
        { if: THIRST, q: `What's all this about the roof?`, a: `"The Twelves pump the tank for their greens, and by the time they've finished there's nothing in it for Nine. They've got beds up there, with real dirt. I've carried for both of them. It's the same can! They could've had a drink each while they were shouting."` },
        { if: ROOF, q: `Is the roof settled now?`, a: `"There was an evening when it all went quiet up there, and people came out on the stairs to listen to it. It doesn't make any odds to me. They've still got to have it carried down."` },
      ],
      bye: [`Don't put it down.`, `I'll take the stairs behind you.`],
    },
    { // a man of twenty-two, in the lobby, moving in
      open: `"Get the other end of that, would you?" It's a bed end. It is propped on the bottom step, and so is he. "We're on thirty-six. I've been bringing it up a bit at a time since the summer. She's got the mattress up there. She's got one leg."`,
      after: `"I'm only getting my breath," he says. He's been getting it for a while. "Go on."`,
      back: `"I got it to fourteen," he says, "and there was a man coming down with a wardrobe."`,
      asks: [
        [`Why thirty-six?`, `"It was the first place where you couldn't hear her mother." He smiles all over his face. "There's a window. You can see right out past the wall to where it's just yellow. She stands there and she tells me what the weather's going to do to us."`],
        [`Where do you sleep in the meantime?`, `"On the floor. We've got it all laid out, where it's going to go. You can walk round it. I banged my shin on it on Sunday, and there's nothing there!"`],
        [`How do you do it, every day?`, `"You sort of don't live anywhere, between about ten and thirty. You're not down and you're not home. I had some of my best ideas there. I proposed on twenty-three. She'd stopped to do her shoe."`],
      ],
      bye: [`(Take the other end, as far as the landing.)`, `Mind out for wardrobes.`],
    },
  ],
  trader: [
    { // a man of twenty-three, who swaps flats
      open: `"Twelve with a view, or six with your knees?" says the young man on the bench. He's got a tray of keys on his lap, with labels. "I do swaps. Everybody up there wants to be lower, and everyone lower wants it quiet. It's only a matter of who cracks."`,
      after: `The keys chink. "I had a thought about you," he says. "Go on, you first."`,
      back: `"I've had a nineteen come in," he says. "It's got a balcony, and there's only one of the neighbours does the trumpet."`,
      asks: [
        { if: NOT(F('st_flat')), q: `What's going on nine?`, a: `"9-14. I can't touch that one, it's the committee's, it's two-fifty to Gudrun Pruett at the desk. It's a good flat! The stove draws. It's just that people hear 'nine', and they think that they'll never get up again."` },
        [`What's the best floor?`, `"Eleven. It's above the smells and it's below the wind. There's a woman on eleven who's been offered three flats and a goat. She came down here and she looked me in the eye and she said, 'I know what I've got.'"`],
        [`How do you live?`, `"I take a week in every one, while they're moving. I've never paid rent. I've never seen the same ceiling in the same month." He looks at all his keys. "I've got a nice little place in mind, you know, for when I stop," he says.`],
      ],
      bye: [`I'll keep my knees.`, `Find somebody for the trumpet.`],
      when: [{ if: F('st_flat'), text: `"9-14," says the young man with the keys, and he shakes his head at you, full of respect. "Two rooms, a stove, and a window on the canyon. I'd have swapped you that for a seventeen and a piano. If you ever get tired of it, don't tell anyone but me."` }],
    },
    { // a woman of thirty-eight, who sells tins with no labels
      open: `"It's a Toll a tin, and I don't know either," says the woman. They're stacked up beside her on the bench, dozens of them, bright and bare. "The labels came off in the damp. There's a peach in there somewhere. Everybody's looking for the peach."`,
      after: `She holds one up to her ear and shakes it. "That's either soup or it's paint," she says. "What did you want, love?"`,
      back: `"Somebody got the peach," she says. She lets you have a moment with it. "It was him on six, and he doesn't even like them. There was nearly a riot."`,
      asks: [
        [`Don't people mind?`, `"There's a family on twenty do one every Sunday. They all sit round, and they've got to eat whatever it is, all of them, even the grandma. They had candle, once. They still talk about it."`],
        [`Where do they come from?`, `"There was a flat on thirty-three with nobody in it, and there was a door behind the wardrobe. It was tins up to the ceiling. She'd saved them all up for something dreadful, and then she'd died of a cold."`],
        [`What do you eat?`, `"Bread," she says firmly. "I've got to have one thing in my life where I know what it's going to be."`],
      ],
      bye: [`(Shake one, and put it back.)`, `What if it is paint?`],
    },
  ],
});

export const NINE = place('md_stacks_9', {
  street: [
    { // a man of forty-nine, who keeps the corridor lamps lit
      open: `"There's thirty-one," says the man with the taper. He touches it to a lamp, and waits, and gives the glass a wipe with his cuff. "By the time I've got to that end, this end wants doing. So I'm never out of a job."`,
      after: `"That one flickers," he says, watching it. "It's all right, it always has. It's just nosy. Go on."`,
      back: `"Mind the wet glass," he says. "I've just done that one. It was looking at me."`,
      asks: [
        [`Who pays you for it?`, `"They leave things out on the step. An egg, or a bit of cake. I had a mitten from 9-22, and then I had the other one the next winter. It's not wages. But I've never been hungry, and I've never been in the dark."`],
        [`Is it all right to live, on Nine?`, `"It's the best floor in the block. It's all people who only stopped for a minute. You can't be stuck-up about it, if that's how you came. We've got a rota for everything, and there's nobody keeps to any of them."`],
        [`What's the oldest thing on this floor?`, `"The warm, in the shaft room. It's been warm in there since before the Restoration. Ulla sleeps up against it. I put a lamp in there for her, and she put it out. She said that it was trying to listen."`],
      ],
      bye: [`(Stand out of its light.)`, `Good night, nosy.`],
    },
    { // a woman of twenty-one, on the bench by 9-14
      open: `"I'm not nosy, I'm just near," says the young woman on the bench. From there you can see into six doorways. "9-11's having fish. 9-20's had a letter, and he's not said anything since."`,
      after: `"Shh a second." A door shuts, along the corridor. "That's him gone out without his hat," she says. "Well! Go on."`,
      back: `"There you are," she says. "I heard you on the stair. You do seven, and stop, and then two quick."`,
      asks: [
        { if: NOT(F('st_flat')), q: `Who lives in 9-14?`, a: `"Nobody. It was the Ostrows. They'd a notice, and they went off to the Ring with it in the middle of the night, to be no trouble. They left the kettle. I hear it, sometimes. I know that I don't, but I do."` },
        { if: THIRST, q: `What do they say about the roof?`, a: `"There's Kimani, who's got a can of something, and there's Mama Deel, who's told him what she'll do to him. They don't shout about it. They come down for a cup of tea, and they shut the door, and you can hear them not shouting through two walls."` },
        [`What do they say about me?`, `"That you've good boots, and you didn't sit down on the stair." She has clearly left something out. She knows that you know it. She gives you a lovely smile.`],
      ],
      bye: [`Seven, and stop, and then two quick.`, `Enjoy the fish. It's only through the wall.`],
      when: [{ if: F('st_flat'), text: `"You've got the Ostrows' kettle!" says the young woman on the bench. "I heard you put it on. I came right out in goosebumps, I'd not heard that for a year. It still does the little hiccup, doesn't it, before it goes?"` }],
    },
  ],
  labourer: [
    { // a man of thirty-four, who sat down on nine
      open: `"I'm on my way up to seventeen," says the man. He's got slippers on. "I was carrying a table for somebody. I just put it down here, for a minute, to get my breath." He nods at the table. It's got a cloth on it, and a plant.`,
      after: `"I'll be off in a bit," he says. "It's only that I've got something on the stove."`,
      back: `"I'm off up to seventeen in a minute," he says, and shows you his daughter. She's about two. "She's coming with me."`,
      asks: [
        [`How long ago was that?`, `"It'll be six years in the winter. It says it on the wall, at the bottom of the stair. 'If you sit down on nine.' I read it! I thought, well, I'll lean. I leaned on her door. And she opened it."`],
        [`Did they ever ask for the table?`, `"He came down to look for it, from seventeen. He sat down at it to give me a piece of his mind. He's in 9-31 now. He's got the end flat, the one with the good light."`],
        [`Is there work round here?`, `"There's carrying. There's always carrying. You want to go and look at the floor board, or see Gudrun, down in the lobby, if you'd like to be shouted at by both sides. Or there's the hatch, at Old Market. They've got people coming back from that with money. Some of them."`],
      ],
      bye: [`(Do not sit down.)`, `It's a nice table.`],
    },
    { // a man of twenty-three, on the bench, in love with a Twelve
      open: `"Can you smell anything?" says the young man, and he holds his sleeve out to you. "Something sort of green? Like a tin? You can't. Good. If anybody says that they saw me on twelve, it was somebody with my coat."`,
      after: `"It's just soap," he says, to the corridor in general. "What do you want to know?"`,
      back: `"She taught me how to do a tray," he whispers. "You've got to talk to it in numbers. Don't tell my dad."`,
      asks: [
        { if: NOT(BURNT), q: `Who's on twelve?`, a: `"Nobody. Her name's Ines. She does the bottom row, under the lamps. Her hands are green right up to the wrist, and she's *Twelve*, she's one of them, and she thinks that dirt's unhygienic. I grow *beans*."` },
        { if: THIRST, q: `Is it as bad as that, with the water?`, a: `"The beds are dust by dinnertime. My dad cried at a marrow. And she's got two little brothers who eat off that deck, and nothing else, and I've seen how thin they are. So whose side is it, then? You tell me. I'd just like to know what to wear."` },
        { if: WET, q: `It's better now, though?`, a: `"There's water in the beds. I went up at six to look at it, and she'd come up to look too. We stood there. She put a finger in the dirt. I thought, well, that's it, I'm going to have to marry you."` },
        { if: NOT(BURNT), q: `Where do you meet her?`, a: `"On ten and a half. There's a landing with no lamp. We take a stair each, and we stop, and we both say that we were just going past." He checks his sleeve again. "We've been going past since April," he says.` },
        { if: BURNT, q: `Did you know that it was going to happen?`, a: `"I knew the *can*. It was by our door. I used to move it, to get at my boots. I thought, it'll be for the stove." He looks at you. "I didn't think that," he says. "I thought about what to wear."` },
      ],
      bye: [`(Sniff. Shake your head.)`, `Bring her a bean.`],
      when: [{ if: BURNT, text: `He isn't hiding his sleeve. It's black. "I went over and carried trays out," he says. "I thought, they'll see me; and I thought, good. She'd got her brothers by the hand. She looked at me, with the beans in my pocket. She's not on the landing any more."`, then: `"I still go up to ten and a half," he says. "I'm not *going past*, now. There's nothing to be going past to. I just stand there." He pulls the black sleeve down over his hand. "I'd got a thing all ready to say to her," he says, "about dirt."`, after: `He listens to the stair for a moment, and he lets his breath go. "No. It's nobody," he says. "What did you want to know?"` }],
    },
    { // a man of twenty-one, in the corridor, who can't sleep at two
      open: `"It's nearly got a tune," says the young man. He's got his back to the wall, and he's drumming on it, very lightly, with his fingertips. "It goes at two. The lift does the counting, and then the pump comes in under it. If I could only sleep, I'd miss it."`,
      after: `"Tum, tum, tum," he goes, and stops. "I lose it if I talk about it. Never mind."`,
      back: `"I had a man complain," he says. "And then the next night he was out here with a pan."`,
      asks: [
        [`What does it count?`, `"Forty. It does it in the same order every time, and there's one that comes a bit late. I leave a gap for it. My mum says that it's only the pipes. I said, 'Well, then it's a very sad pipe.'"`],
        { if: THIRST, q: `And the pump's the Twelves'?`, a: `"It's two till five. You can lie there and hear Nine's water going up past your bed. It's a really good bass line. I feel terrible about it."` },
        [`Do you play for people?`, `"On the stair. It rings, all the way down. There was a wedding on thirty, and they left the doors open, and I did it from here, and they danced. I never saw it. You could tell, though. The lamps were jumping."`],
      ],
      bye: [`(Tap out a bit of it.)`, `Leave the gap.`],
    },
  ],
});

export const ROOFTOP = place('md_stacks_roof', {
  labourer: [
    { // a man of fifty, at the beds, who carried the dirt
      open: `"That's the Precinct square," says the man, and he picks up a pinch out of the bed and lets it run through his fingers. "That end's from the canal. And this bit here is my mother's window box. It's where I put the tomatoes. She'd want to be in charge."`,
      after: `He dusts his hands off over the bed, so as not to waste it. "Carry on," he says.`,
      back: `"You've some on your boots," he says; and he looks at it, and at the bed, and at you. You stamp your feet. "Thank you very much," he says.`,
      asks: [
        [`You carried all of this?`, `"There's a lot of us did. You'd take a pocketful with you wherever you went, and you'd come home up the stairs with a bit less knee. I've carried the whole of a park up here. It took me eleven years. I've left them the bench."`],
        { if: THIRST, q: `How's it doing?`, a: `"Put your hand on that. It's like a biscuit. The tank's full at six and the trays have had it, and there's Mama Deel with a teacup, going along the row. I can't watch it. I go and stand round the back of the shed."` },
        { if: WET, q: `Is it any better, with the water?`, a: `"There's a worm." He shows you. He shows you where it was. "I never brought any worms. He must have come up in the parsley, about twenty years ago, and just kept his head down, waiting for somebody to put the water on."` },
        [`What grows best?`, `"Beans. They'll grow in a hat. There's a tree there that's as high as a child, and it's never had an apple on it. We don't say so in front of it."`],
      ],
      bye: [`(Stamp the other boot.)`, `Give the tree my regards.`],
    },
    { // a man of twenty-six, at the beds
      open: `"Don't lean on that. Do you know what that is?" It's a cane. There's a thread of something green, wound round it, about as long as your finger. "That's a melon," says the young man. "There's a *melon* in there."`,
      after: `He's crouched down again, looking at the finger's length of green. "It's grown," he says. "Did you see that? It leaned."`,
      back: `"It's got a leaf," he says. He has made it a small tent.`,
      asks: [
        [`Have you ever had one?`, `"My gran did. She said it was like eating cold water that loved you. I found the seed in the lining of her coat. It could be anything, really. It could be a marrow. I'm calling it a melon, and we'll see."`],
        { if: THIRST, q: `Where do you get the water for it?`, a: `"I go without a cup, and he has it. Lio Brand, over on the deck, says that he'd do me one in a tray, with nothing under it. In ten days! I said, 'What would it remember?' He'd no answer to that."` },
        { if: ROOF, q: `What happened up here?`, a: `"You tell me!" he says. "I came up one morning and it was all different, and everybody was looking at their boots. I put my hand over the melon until they'd finished. That's all I did. It's all I'm for."` },
        [`What will you do with it?`, `"There's fifty-one people on Nine who come up here. I've drawn it out on a bit of paper, with the slices. They come out very thin. You could read through them." He smooths the tent. "Everybody gets one," he says.`],
      ],
      bye: [`Goodbye, melon.`, `I hope that it isn't a marrow.`],
    },
    { // a man of thirty-three, at the trays, who has found an odd one
      open: `"Eleven centimetres," says the man, and he moves the ruler along. "Eleven. Eleven. They all come up the same, down to the last leaf. It's a triumph." He looks up and down the deck, and drops his voice. "Do you want to see something?"`,
      after: `"Eleven," he says loudly, as someone goes by. Then he winks.`,
      back: `He lifts a lid for you. It's twelve and a half now. "I've been putting it down as two," he says.`,
      asks: [
        { if: NOT(BURNT), q: `Go on. What is it?`, a: `Behind the last rack there is one that's gone up crooked, and it's a darker green, and it's got a red edge to it. "It just did that," he breathes. "On its own. I've called it Harold. If Latch sees it, he'll have it in a bag."` },
        { if: NOT(BURNT), q: `Who's Latch?`, a: `"Thursdays. He brings the nutrient and he takes a third. He's got a coat that you could eat your dinner off. He walks along with his hands behind him, and he doesn't say anything, and you find that you're telling him about your mother."` },
        { if: NOT(BURNT), q: `Does it taste of anything?`, a: `"It tastes of *food*." He's a loyal man. He measures one more. "It's very consistent," he says. "Sixty people eat off this deck, and there's not one of them had the flux since we started. I'd like to see dirt do that."` },
        { if: BURNT, q: `What are people eating?`, a: `"What there is. We buy it by the bowl, down in the market. And there's a woman off Nine who's been leaving a marrow on the stair. She doesn't knock. It's got *dirt* on it." He turns the ruler over. "I washed it," he says. "And then I went and put a bit of the dirt back."` },
      ],
      bye: [`I never saw Harold.`, `Eleven. All of them.`],
      when: [{ if: BURNT, text: `He's measuring where the racks were. There's a black line on the deck, and he's laid his ruler against it. "I'd got one that was different," says the man. "It was round the back. I went in for that one. I left all the good ones and I went in for that."`, then: `"I found a bit of him," he says. "Harold." It's one leaf, in a jar lid, with wet wool under it, and the edge of it's red. "It's eleven centimetres," he says. He waits, to see if you'll believe that. "It's *four*."`, after: `He lays the ruler down along the black line, and picks it up, and lays it down. "It's the same all the way along," he says. "Go on."` }],
    },
  ],
  settler: [
    { // a man of twenty-one, on the bench by the beds, learning to be a citizen
      open: `"'The city's first duty, by clause'," the young man reads, off his own wrist. He shuts his eyes. "The drains. It's the drains! I wouldn't have thought that. You'd say that it was people, wouldn't you? That's how they get you."`,
      after: `"Ask me one," he says. "No, don't. Ask me something that isn't on it."`,
      back: `"I had it off by heart," he says, "and then I sneezed."`,
      asks: [
        [`What's it for?`, `"There's an exam. You can go in to the records office, down in the Precinct, and ask for the assessor, and if you get three out of five then you're a citizen. You don't have to have a hearing. Hardly anybody knows! It's on a very small card."`],
        [`What do they ask you?`, `"They've not changed it in forty years, so it gets about. There's the one about the drains. There's what year they count from, and it isn't the Burn, it's sixty years after. You can never void a contract. And there's one where the answer's just, 'As per schedule.'"`],
        [`Why do you want to be one?`, `"You'd get a card. You'd have your name on it, and if somebody shouted 'Oi, you' then you could show them." He looks out over the edge, at the lamps along the avenue. "And they'd have to say it," he says.`],
      ],
      bye: [`The curfew's at nine.`, `Write smaller, and use both wrists.`],
      when: [{ if: F('md_exam_passed'), text: `"It was you!" says a young man on the bench. "They said that somebody'd done it. They said that somebody went in off the road and sat down and just *did* the exam. Was it the drains? Tell me that it was the drains. I've got it all up my arm."` }],
    },
  ],
  street: [
    { // a man of thirty-three, on the trays' post, who has eaten a tomato
      open: `"Deck's ours. Keep it moving," says the man with the pipe on his shoulder. He looks back at the beds, over on the other side, and you'd think that somebody was calling him. "Nobody goes over there," he says. "I don't, anyway."`,
      after: `"I'm on watch," he says. He's watching the beds. "Say it quietly."`,
      back: `He's got something in his cheek. He looks at you, and he swallows. "Deck's ours," he says, thickly.`,
      asks: [
        { if: NOT(BURNT), q: `What are you guarding?`, a: `"The trays. There's sixty people have their dinner off that. You can't have folk wandering about with their boots." He shifts the pipe. "It's a very good dinner. It's *green*," he says.` },
        [`What's over there?`, `He looks to see who's near. "There was a tomato," he says. "It had come through the fence. I only picked it up to throw it back. And I'd bitten it." He has to stop. "I'm thirty-three," he says. "I'd no idea. It was *loud*."`],
        { if: THIRST, q: `Is there going to be trouble?`, a: `"There's a lad on Nine with a jerry-can who comes and looks at us. I've got a pipe. I've thought about it, and if he ever came over that line I'd have to hit him. I would, too. And then I'd have to ask him if there was any more of that basil."` },
      ],
      bye: [`You've got a pip on your chin.`, `I won't tell the trays.`],
      when: [
        { if: BURNT, text: `There's nothing on the deck to guard, and he's still got the pipe on his shoulder. "I never hit him," says the man. "The lad with the can. I saw him coming. I'd got the pipe, and I was thinking about a tomato, and I let him walk right past me."`, then: `"I stand where I stood," he says. The pipe's leaning on the wall behind him. "The wife says, 'What is it you're guarding?' I said, 'It's my shift.'" He looks across at the other side of the fence. "They sent us over a tomato," he says. "I couldn't."`, after: `"There's nothing to watch but you," he says. "Go on."` },
      ],
    },
    { // a man of thirty-three, at the roof's edge, who points
      open: `"It's a button for the view," says the man at the edge. He's got a blanket, and a fire in a can. "You can have it for nothing, only then nobody'll tell you what you're looking at. You'd be stood there thinking, 'That's nice.'"`,
      after: `"You're looking at the wrong bit," he says kindly. "Never mind. What?"`,
      back: `"It's a clear one today!" says the man at the edge. He says that every time.`,
      asks: [
        [`(Give him a button.) What am I looking at?`, `"That needle's the Spire. All that light over there, sat on top of its own smoke, that's the Crown. The line's the wall. And that black patch that you keep looking past, that's the Sink. You can only see it by where there isn't anything."`],
        [`And past the wall?`, `"It's the Ring first, those are the burnt towers, and that spark's somebody's supper. And then it goes yellow, and that's the Sallow, and it doesn't stop. I had a woman up here who'd walked it. She put her thumb up, like that, and she'd covered a whole year."`],
        [`Do you get many customers?`, `"It's forty floors. By the time they're up here they just want to lie down. I had a pair on the longest night, though. I told them all of it, and he said, 'Which one's ours?' and I found it for him. It was only a little yellow window. They stood there till it went out."`],
      ],
      bye: [`That's nice.`, `(Look for the place where there isn't anything.)`],
    },
  ],
  drifter: [
    { // a man of thirty-five, at the roof's edge, with a kite
      open: `"Hold the reel," says the man, and he puts it into your hands, and runs. The kite goes up off the edge of the roof with a noise like a shirt. It's made out of a shirt. "Let it out! Let it out! Not that much."`,
      after: `"She's pulling nicely," he says. "What is it?"`,
      back: `"I had her over the other roof," he says. "I had her right there. And a boy came out, and he looked up, and he *waved*, and I waved back. I let go of it."`,
      asks: [
        [`What are you trying to do?`, `"That's Block Eight. If I can drop the string on their roof, then they can tie a rope on it. If there's a rope then there's a chair, and there's a bridge. I've a woman over there. I've never met her. She holds up a sheet with writing on it."`],
        [`Can't you go round by the street?`, `"It's forty down and it's forty up! By then it's dark, and she'd have to be let in from the lobby, and they don't have us in there. There was something about a boiler. It was before I was born. I think that we won."`],
        [`What does she write?`, `"It was 'Hello', to start with. It was a pillowcase. Then it was a whole bed sheet, and it said, 'Stop falling over things.' There was one yesterday, and I couldn't make it out, because of the wind. It said 'Will you', and then it was just flapping."`],
      ],
      bye: [`(Give him back the reel, very carefully.)`, `Take a sheet of your own.`],
    },
  ],
});
