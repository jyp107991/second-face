import { ALL, ANY, F, NOT, place } from './lib';

/** Meridian, its edges and its heights: Bridgeward, the Crown, the Spire's close and its stacks, and the Ring outside. */

const TURF = F('bw_turf'), DOGS = F('bw_dogs_hold');

export const BRIDGEWARD = place('md_bridgeward', {
  labourer: [
    { // a woman of twenty-six, at the street fire, who paints the walls
      open: `She has three tins of paint, a different brush in each, and all of it is up her arms. "I do the walls," she says. "I do them for the Gilt, and the Rustmouths, and the Pale. I'm not in anything. It's piece work."`,
      after: `"Mind, it's wet," she says. "It's always wet. It's the wettest wall in Meridian."`,
      back: `"I did you a nice bit on the corner," she says. "It was up for nearly an hour."`,
      asks: [
        { if: NOT(TURF), q: `Don't they mind that you do all three?`, a: `"They pretend that they've not noticed. The Gilt pay the best, and they want it shiny. The Rustmouths want it *big*. The Pale just want a hand. I did it off my own hand, so there's a bit of me all over this street."` },
        { if: NOT(TURF), q: `Who does this street belong to?`, a: `"It depends who I did last. That's gold, as far as the fire barrel. That's rust from there to the chain. And the hatch is the Pale's. You could put a cup of tea down in the middle, and there'd be a meeting about it."` },
        [`What would you paint, if it was yours?`, `"A door," she says at once. "Just there, a green one. A bit open. I had it done, once, at four in the morning, and a man walked into it. He came to find me. He said would I do it again."`],
      ],
      bye: [`(Keep your sleeves in.)`, `Do the door.`],
      when: [{ if: TURF, text: `There's only one tin by her, and one brush, and she's got clean elbows. "They've gone and settled it," says the young woman. "I'm down to one colour." She looks along all that dry wall. "I've been thinking," she says, "about doing a door."`, then: `"I'm short of a wall," she says. "They're all *finished*. There was a man had me do his shutters, and he doesn't want anything on them. He only wants them brown." She's got some on her nose. "It's a good brown," she says.`, after: `She looks at her elbows, and they're clean. "Go on," she says. "I've not got anything drying."` }],
    },
    { // a man of forty-three, who shouts across the river
      open: `"HOW'S THE LEG?" bellows the man, straight past your ear. He waits. He's leaning out to listen. Then he says, in quite an ordinary voice, "Sorry. That's my brother. He's over in Carrick."`,
      after: `"He'll be a minute, he's got to get up on something," he says. "What was it?"`,
      back: `"He says that it's either the leg or the *egg*," the man tells you. "It's better. Whichever it was."`,
      asks: [
        [`Why not go over?`, `"It's five to get on to it, and it stops in the middle. You could go round by Clover, and get the buggy, and that's a day gone. And then you're there, aren't you, stood next to him. We've never got on, close up."`],
        [`Can he really hear you?`, `"He gets the vowels. I've been telling him about our dad's house since the winter. I think he thinks that I've got a *mouse*. He keeps shouting back what to do about it."`],
        { if: NOT(ANY(TURF, DOGS)), q: `Who do you pay the five to?`, a: `"The Rustmouths; it goes in a box, and then there's a woman in a clean coat comes for the box. It's five for standing on a hole. I've put in enough by now to have bought the hole."` },
      ],
      bye: [`(Cover your ears.)`, `MIND THE MOUSE.`],
    },
    { // a woman of twenty-one, in the yard, who empties the glove boxes
      open: `"One glove," says the young woman, and she puts it on a row with some others. "There's always one. They called it a glove box, and I thought, 'That's nice.' And I've done four hundred, and there's never been the pair."`,
      after: `She's got her arm in under a dead seat, up to the shoulder. "Go on," she says. "I'm only feeling about."`,
      back: `"Guess," she says, with something behind her back. It's a glove.`,
      asks: [
        [`What else do you find?`, `"There's combs, and there's sweets, all in one lump. There's these maps that are so soft you could sleep on them. They've all got something ringed. It's never here. Nobody was ever coming *here*."`],
        [`How does the yard work?`, `"You cut it, and you drag it, and it's weighed on the Friday. A tenth goes up to the hall. Petrov'll lend you a torch, if you've got any eyebrows that you're tired of. It's fair. I've had worse from people who smiled at me."`],
        [`Do you think about them?`, `"I try not to. You get the seat, and it's got somebody's shape in it. So I say, 'Budge up.' I say it every time." She pulls out her arm, and looks at what's in her hand. "Oh, it's a *spoon*," she says.`],
      ],
      bye: [`(Give her a look at your own gloves.)`, `Budge up.`],
    },
    { // a woman of nineteen, at the yard fire, who puts sand in the doors
      open: `"It's Thursday!" says the girl by the fire. "I mean, it's not. But it'll *be* Friday, and I'm forty pounds under." She has got a car door across her knees, and she's pouring sand into it through the window slot, with a jug.`,
      after: `"I'm only cleaning it," she says loudly. The sand goes in with a long hiss.`,
      back: `"She knew," says the girl. "Auntie Scrap. She picked the door up, and it went *ssss*, and she looked at me. And she said, 'That's a good door.' And she put it through."`,
      asks: [
        [`Won't they catch you?`, `"The big one does the scales. I put a brick in a seat once, and he sat on it. He never said a word to me. He only got up again and had a look at the seat, and wrote down that it was a comfortable one."`],
        [`What do you get for a car?`, `"It's five a head, if there's enough of you, and you've to split it. It's boots, near enough, for a whole car. A family went about in that. I've got their *jack*. I look at it and I think, somebody was really pleased with that."`],
        [`Why do this?`, `"I was going to go in for the noodles, but you've got to have a clean neck. And my sister's a hauler, and so's her husband. You get used to what your hands look like. I went on a tram, and I sat on them."`],
      ],
      bye: [`It's a very clean door.`, `I hope that it's a heavy Friday.`],
    },
  ],
  trader: [
    { // a woman of forty-eight, who sells hub caps for plates
      open: `"It's a dinner service," the woman explains. She's set it out on a blanket, all eight places, and it shines. They're hub caps. "It's a full set. You try finding eight off the same model. I've been a bride for that set."`,
      after: `She gives one a rub with her elbow, and finds you in it. "There you are," she says.`,
      back: `"I had a couple look at them," she says, "and she wanted them, and he said, 'What about soup?' Well, there's always a man who says, 'What about soup.'"`,
      asks: [
        [`Who buys these?`, `"It's people who're getting wed, or who've had a row. They bounce, you see. That's what you say to them. I sold two sets to a lady up at the Stacks who throws."`],
        [`Is there anywhere to buy tools here?`, `"Petrov's got the shop with a car in the front of it. It's pipe, and wire, and a bit of something to shoot with, if he likes you. He'll say, 'Anything with wheels.' He says that whatever you ask him."`],
        [`Is it safe, at night?`, `"If you walk down the middle. The walls all belong to somebody. And you'll hear them, over at the mast, and it's not singing, and it's not talking. It's only folk sitting up with a lot of broken radios. I send a pie over."`],
      ],
      bye: [`What about soup?`, `They're lovely. All eight.`],
    },
    { // a woman of thirty-five, who sells dead radios
      open: `"It's guaranteed dead," says the woman against the wall, and she holds a radio up by its handle. "I've had it open. There's nothing in there that'll ever play a tune. They'll have it off me for six, over at the mast."`,
      after: `She gives it a shake, and listens. "No, it's fine," she says. "It's as dead as anything. What?"`,
      back: `"I had one brought back," she says. "He was in tears. It'd played him a *waltz*."`,
      asks: [
        [`Why do they want a broken one?`, `"They sit there with it on their ear till two, and it hisses at them, and they'll tell you that there's something under it. A good one'd only have the hiss. No, I don't know either, my love. I've got a daughter at school."`],
        [`Have you ever heard anything?`, `"I had one going in the bag, when I was coming home." She looks at the radio, and then away. "It was only numbers. It said six of them. That's what we pay, that's my rent. That was the new rent. And then the man came round, on the Monday, and he said it."`],
        [`Where do they come from?`, `"Out of the cars in the yard. There's one in every car. You'd think that it'd make you sad, all those people driving along with the music on. It does, a bit. And then I think, six, twelve, eighteen."`],
      ],
      bye: [`I'm glad that it's dead.`, `I'd rather have the waltz.`],
    },
  ],
  drifter: [
    { // a man of forty-one, waiting for the bridge to be finished
      open: `"I'm waiting for the bridge," says the man. He's got a suitcase with him, and it's strapped, and he's wearing his good shoes. You both look at the bridge. It goes out for a bit, and it stops.`,
      after: `"There's no rush," he says. "They'll ring a bell, I should think. Did you want something?"`,
      back: `"It's no further on," he tells you; "but there was a man there with a bit of string, and he was looking at it as if he meant it."`,
      asks: [
        [`Is somebody going to mend it?`, `"There's a lot of talk about the near end. You don't talk about the near end of a thing unless you've had a thought about the far one. The Crown wants a road, that's what I heard. So I bought a suitcase."`],
        [`Where do you want to go?`, `"Over there," he says. "It's the light, look, on the cranes. In the evening it goes the colour of tea. I know that it's only the docks! I've been told. They tell me that it's awful. But I've been awful *here*."`],
        [`There's a way round, you know.`, `"By Clover, yes. In a buggy." He is quite gentle about it. "You can go round to somewhere all your life, can't you? I'd like it, just the once, if I could get to a place by going to it."`],
      ],
      bye: [`(Wait with him for a moment.)`, `Good shoes for it.`],
    },
    { // a woman of twenty-five, in the chop-shop, building one car out of fourteen
      open: `"Get in!" says the young woman. It has one blue door and one yellow, and three wheels that agree and one that doesn't. "She's fourteen cars. She hasn't got an engine yet. But listen to this." She leans in and does the horn.`,
      after: `"Shut your door," she says. "The other one. It falls off if you only shut the one."`,
      back: `"I got as far as the seaside last night," she says. "In my head. You were in the back. You'd brought eggs."`,
      asks: [
        [`Where are you going to take her?`, `"Out. Have you ever seen one go? I saw one, when I was six. The Dogs had it. It came down here with all its lamps on, and there was a woman standing up in the back of it, *laughing*. I've never got over it."`],
        [`What does she need?`, `"Only an engine, a floor on that side, and something to drink. There's an old boy in the Ring who does engines, and they race them on a road like a knot. I went to look. I had to go and be sick, I liked it so much."`],
        [`Do they let you keep it here?`, `"I cut two for Petrov and he lets me have a bit off the third. He says that I'm soft in the head. And then I came in early, and he was sat in her. He'd both hands on the wheel. I went out again and I dropped something."`],
      ],
      bye: [`(Do the horn.)`, `I'll bring the eggs.`],
    },
    { // a woman of thirty, at the tower, who heard one word
      open: `"Bread," says the woman at the foot of the mast. She has dark rings round her eyes, and a radio with no back to it. "That's what I got. I sat here for eleven weeks, and it came up out of the hiss, as clear as you are, and it said, 'Bread.'"`,
      after: `"It wasn't 'dead'," she says. "People ask me that. I'd know."`,
      back: `"I've been eating a lot of it," she says, "in case."`,
      asks: [
        [`What do you think that it means?`, `"I've been over it. I've thought that it might be somebody's name. I went and stood in a baker's. And I thought, well, perhaps it's not *for* me. Perhaps it was reading out a list, and I only walked past at the bread."`],
        [`What are you all listening to?`, `"Between midnight and two it's hiss. At two there's something comes up underneath it, for about three minutes. They say it's the city, reading to itself. I'd never thought of it being lonely."`],
        [`Can anybody come?`, `"You sit down. Verity'll give you a radio, or a cushion. She doesn't push you. There's candles; it's quiet. Tobin's been here for three years, and he got his name in his first month, and he's never had anything since. He's jealous of the bread."`],
      ],
      bye: [`(Listen for a moment. It hisses.)`, `Try not to eat any more of it.`],
    },
    { // a woman of thirty-seven, at the tower, who has never heard a thing
      open: `"I've never heard a thing," she whispers. She's got the radio against her ear, and her eyes shut, and she's smiling. "It's two years, and it's just *shhhh*. I've got four boys at home."`,
      after: `"Shhhh," goes the radio. "Isn't it lovely?" she says. "Go on, love, if you must."`,
      back: `She moves along the crate for you, and pats it, and shuts her eyes again. It doesn't seem to need any words.`,
      asks: [
        [`Do the others know?`, `"I said that I got a number, once. I felt I ought to. They were ever so kind about it. They wrote it up on the wall. It was my shoe size."`],
        [`Where are the boys?`, `"With their father. He thinks that I've found something to believe in, and he's been very respectful. He's got the big one doing the dinner. I'm terrified that I'll get a message, and then I'd have to go home and tell people it."`],
        [`Don't you believe in it at all?`, `She thinks, for so long that you'd say she had gone to sleep. "I believe in sitting down," she says. "I'd put that on a wall. But I'll tell you this. I was here one night, at two, and all of their faces changed. All at once. I wasn't looking at a radio. I was looking at them."`],
      ],
      bye: [`Shhhh.`, `(Tiptoe away.)`],
    },
  ],
  street: [
    { // a woman of twenty, in the yard, who goes out on the broken end
      open: `"I've been out further than anybody," says the girl. She has scabs on both of her knees, and she's as proud of them as medals. "On the iron, past where it stops. You've got to go when the wind isn't. I wrote my name on it."`,
      after: `She's up on one leg on the edge of the kerb, with her arms out. "I'm listening," she says. "It's all in the ankles."`,
      back: `"I went out and did *your* name," she says. "I didn't know it. I put 'That One'."`,
      asks: [
        [`Whatever for?`, `"There's a bit where you look down and there's a boat. It's lying on its side, in the mud, with a little house on it. It's only got a *curtain*. Nobody knows about it but me. You can't see that from the bit you pay for."`],
        [`How do you get past the chain?`, `"Under. They're looking for people who walk like they've got five Tolls. My mum says I'll be the death of her. I said, 'It's me that'd be the death of me,' and she hit me with a slipper."`],
        [`What's over on the other side?`, `"Carrick. That's where the boats are. There's a cable, that comes down off the big dead crane, and it stops. It's about as far as from here to that wall." She's looking at the wall. You can see her measuring. "I've not said anything," she says.`],
      ],
      bye: [`Not when there's wind.`, `(Look at her ankles. Nod.)`],
    },
  ],
});

const CHAIR = F('cr_chair'), NO_CHAIR = NOT(CHAIR);

export const CROWN = place('md_crown', {
  corp: [
    { // a man of forty-nine, on the promenade: he approves the water
      open: `"I'm in water," says the man with the thin glass. "Not *in* it. I approve it. A paper comes to me, and I put my name, and it goes off somewhere and it's wet." He considers you. "You've used some, I expect. How was it?"`,
      after: `"Do ask me something," he says. "Nobody ever does. I'm terribly well informed about valves."`,
      back: `"I've thought about what you said," he tells you; and his face goes blank, with great courtesy. "Do say it again."`,
      asks: [
        [`Where does all this come from?`, `"The Precinct lets us have it. They have it from down there somewhere." He waves the glass at the edge, and the haze. "There's a man called Sink, I think. He's always writing. He must be a very difficult person."`],
        [`Have you ever been thirsty?`, `"I had a headache, once." He's really trying. "I was in the lift, and it stopped. It was forty minutes. I found that I was looking at the ice in another man's glass. I've never told anybody that. I'd quite made up my mind to *hit* him."`],
        [`What happens if you don't sign?`, `"I was ill in the spring. There were eleven of them on my desk when I got back." He turns his glass round a little. "My wife says that they'd have sent somebody if it mattered. That's what one would do, isn't it? One would send somebody."`],
      ],
      bye: [`It was brown.`, `There isn't a man called Sink.`],
    },
    { // a man of thirty-one, on the promenade, new up here
      open: `"I've been invited," says the young man, all in a rush, before you can ask. He has the card out. "I've got it here. It doesn't say what to. I've been walking up and down since noon with my chin like this."`,
      after: `"Is somebody looking?" he says, without moving his lips. "Laugh. Say something and I'll laugh."`,
      back: `"It was yesterday," he says. He's still walking up and down. He's still got his chin like that.`,
      asks: [
        [`How did you get up here?`, `"I did the sums for a lady's lamp oil. I found her nine Tolls. She said, 'How clever! You must come up.' So I sold my mother's bed. I can't work out if it was something that they just *say*."`],
        [`What do you talk to them about?`, `"You don't. You say, 'Vane's season,' and they say, 'Oh, quite.' That's got me through eleven days. A woman said to me, 'And how is the dear old General?' and I said, 'Failing.' She was so upset that she had to be helped."`],
        [`Where do you sleep?`, `He looks round. "There's a cupboard by the pool, with cushions in it. If I'm out by six then I'm just somebody who gets up early." He laughs, beautifully, at nothing. "He's gone," he says. "Thank you. That was the man with the cushions."`],
      ],
      bye: [`Vane's season.`, `Go home. Buy back the bed.`],
      when: [{ if: ANY(F('cr_entry', 'lens'), F('cr_entry', 'standing')), text: `"You just walked through," says the young man on the promenade, in a sort of whisper. "The gate. The lens lit up, and they *looked* at you. I've been here for eleven days and I've had to come in with the ice. How did you do your face?"` }],
    },
    { // a woman of forty-five, on the promenade, who teaches the smile
      open: `"Left," says the woman, and she puts one finger on your chin and moves it. "It files you on your left. There. Now you look like somebody with a house." She lets go, and it all falls down again. "Oh, dear," she says.`,
      after: `"Shoulders," she murmurs; and then, "I am listening. I do it with my eyes."`,
      back: `"You've been practising," she says, "or you've got something in your teeth."`,
      asks: [
        [`This is your work?`, `"I do faces. The lens takes one when they come in and it takes one when they go out, and the Committee reads the difference. There was a man who yawned at Honora Ashby-Crane. He's in *trams* now."`],
        [`What do you teach them?`, `"One smiles as though somebody had just left the room. Not with the teeth, that's for downstairs. You think of a lawn. I had a girl who thought about her sister's funeral, and it came out exactly the same. So I let her keep it."`],
        [`And when you're at home?`, `"Do you know, I went to bed last week, and I put out the light, and I felt my face go." She demonstrates. She looks ten years older, and much nicer. "It *hurt*," she says. "It was like getting out of a shoe."`],
      ],
      bye: [`(Think of a lawn.)`, `I like that one better.`],
    },
    { // a woman of thirty-one, on the parapet, who is background
      open: `"Do sit. No, a bit further along. You're in the way of me," says the woman on the parapet. She's got a drink that she isn't drinking, and she's looking at the view as if it had been painted for her. "I'm background."`,
      after: `She lifts her glass at nobody. "Carry on," she says, through the smile. "It's only sound that they don't mind."`,
      back: `"I was in the back of a Vane last night," she says. "By the fern. They're thinking of hanging it."`,
      asks: [
        [`You're what?`, `"There's got to be someone on the parapet. It looks so sad in the portraits, otherwise, people think of falling. So I'm here from four till the lamps go off. It's this and it's a dinner. I've been in eleven pictures and I've not got a name in one of them."`],
        [`What do you see from here?`, `"I'm paid not to notice it. One mustn't *peer*." Her eyes go down and come back up. "The black bit moved," she says. "In the spring. It got bigger. I looked for somebody that I could say it to, and there was only a fern."`],
        [`Is that real, what you're drinking?`, `"It's tea. It's always been tea. There's a man in the next picture along who's had the same grape since we started. We nod. If he ever eats it, I don't know what I'll do."`],
      ],
      bye: [`(Move out of the way of her.)`, `You're the best thing in it.`],
    },
    { // a man of thirty-three, at the parapet, with a glass, who watches a kite
      open: `"There! Over there, the grey one with the lights in it, at the top." The man at the parapet has a small brass telescope, and he's holding it out to you before he knows who you are. "There's a man on the roof flying a *shirt*."`,
      after: `He's got the glass back up to his eye. "Yes?" he says. "It's gone behind a chimney. Yes."`,
      back: `"He got it over!" he says. "I saw the string go. I shouted. There was a woman beside me who said, 'Are you ill?'"`,
      asks: [
        [`Do you know him?`, `"I've never been down there. I come out after dinner, and I look for him. If he isn't there I don't sleep very well. I think he's trying to get to the other roof. There's somebody on it with a sheet."`],
        [`You could go and see.`, `"One can't just *go*. What would I say?" He turns the telescope round and round in his hands. "I've thought of what I'd say," he says. "I'd say that it wants a longer tail."`],
        [`What else can you see?`, `"Everything, and you can't hear any of it, that's what's so odd. There was a queue, at a tap. I watched it for an hour. It got to the end of the hour and I'd got no idea what I had been *doing* for thirty-three years."`],
      ],
      bye: [`(Have a look.)`, `A longer tail. I'll tell him.`],
    },
  ],
  gilded: [
    { // a woman of twenty-nine, on the bench, who cannot walk in her shoes
      open: `"I can't get up," says the woman on the bench. She says it with a lovely smile, for whoever's passing. "It's the shoes. One's supposed to be carried by the *conversation*. I've been here since luncheon. Please look as if I'm fascinating."`,
      after: `"Nod," she says. "Now look away, as if I'd said something. Thank you. What was it?"`,
      back: `She's on a different bench. "I made a run for it," she says. "It was eleven steps. I had to pretend to faint."`,
      asks: [
        [`Couldn't you take them off?`, `"*Here*?" You might have said it about her head. "There was a girl who took her shoes off at the Lornes'. That was four seasons ago. They still call her Barefoot. She's got a perfectly good name. I think that it's Anne."`],
        [`What's going on up here?`, `"It's Vane's season. Before that it was somebody else's, and we all had to have lilies. There's a chair, and there are two people who want it, and nobody will say so, and it's in all the *flowers*. You can't put a rose on a table without it being about the chair."`],
        [`Is there somebody I could fetch?`, `"There's a boy called Tom, in the kitchens. He comes past at six, with the glasses, and he gives me his arm, and I say, 'I feel a little faint, Tom.' He's never told anyone. I believe he's about seventy."`],
      ],
      bye: [`(Look away, as if she'd said something.)`, `(Offer her your arm.)`],
    },
    { // a man of fifty, in the hall, on the Committee
      open: `"Aye," says the stout man, waking up. He looks at you. "Oh. I do beg your pardon. I thought that it was a vote."`,
      after: `"I'm entirely awake," he says. His eyes are shut. "Do go on."`,
      back: `"Against," he says firmly; and then he sees that it's you. "Well. One has to do one of them now and again. It keeps them on their toes."`,
      asks: [
        [`What do you vote on?`, `"There's a list. They read it out. It's a sort of hum, and it goes on until lunch. I've been on the Committee for twenty-two years. I asked what it was a Committee *of*, the first week, and there was such a silence that I've never asked since."`],
        { if: NO_CHAIR, q: `Who gets the Chair?`, a: `"Celestine Vane, I should think. The file says so. Honora Ashby-Crane says that a file isn't a vote, and I said, 'Hear, hear!' and Celestine looked at me. So I'll be asleep for that one. I've told people that I feel it coming on."` },
        { if: CHAIR, q: `How did you vote for the Chair?`, a: `"I haven't the faintest idea," he says. "There was a good deal of standing up. I stood up. A woman hissed at me, so I sat down. And everybody was clapping. I've been getting very nice baskets of fruit from somebody."` },
        [`What does it do, up here, the Chair?`, `"It signs. There's the road, and there's the water, and there's something about futures; and then it goes down the hill in a little box, and it turns into *things*. I went to the edge once, to see if I could see one."`],
      ],
      bye: [`(Let him go back to sleep.)`, `Aye.`],
    },
    { // a woman of twenty-seven, in the hall, with a cockroach
      open: `"Can you keep a secret?" says the young woman. She opens her evening bag an inch. There is something in it, brown and shiny, on a bed of lettuce. "He came up in the lift. His name's Rupert."`,
      after: `The bag rustles. She coughs, to cover it. "I'm so sorry. You were saying?"`,
      back: `"There's two," she breathes. "I don't know how. I think that Rupert's a *girl*."`,
      asks: [
        [`You know what that is?`, `"I haven't the least idea! Isn't he beautiful? He's got a little face. I asked in the kitchen what they eat, and the woman went white, and she said, 'Where?' So I said that it was for a poem."`],
        [`Why keep it?`, `"Because he doesn't *care*. I told him who my mother was, and he went and stood on her card. Nobody's ever run away from me before. I was so happy that I had to sit down on the stairs."`],
        [`Is there anything to do up here?`, `"There's the Masques, and the pool, and one can sit for Halden and see oneself old. And there's a duel now and then, if two people can't agree about a chair. But you have to pretend that you'd have come anyway, for the *cheese*."`],
      ],
      bye: [`Good evening, Rupert.`, `Whatever you do, don't let the kitchen see.`],
    },
    { // a man of twenty-four, in the hall, a poet of poverty
      open: `"What rhymes with 'thirst'?" says the young man by the pillar. He has a very small gold pencil. "I'm doing the Poor. It's in nine parts. I've got 'cursed', but I used it in the one about the boots."`,
      after: `"I've put that down," he says. You hadn't said anything. "The way you *stood* there."`,
      back: `"I read it at the Lornes'," he says. "Two people wept. One of them had wanted to be asked to do the lilies."`,
      asks: [
        [`Have you ever been down there?`, `"Goodness, no. I'd be so afraid of it affecting the work." He looks at your hands with great love. "What are those? Are they from *lifting*? Would you say something? Just anything that you'd usually say."`],
        [`Read me a bit.`, `He puts one hand on his chest. "'O bucket! Thou that hast a hole, / And I a hole within my soul.'" He lets it settle. "It's about a bucket," he says.`],
        [`First. Burst. Worst.`, `"'Worst'!" He grips your arm. He writes it down, and he looks at it, and something goes slowly out of his face. "'And then the children always die the worst,'" he reads. "That's just... I don't know why I put that," he says. "I don't know where that's from. That isn't very nice, is it?"`],
      ],
      bye: [`(Say something that you'd usually say.)`, `Go and stand in a queue.`],
    },
    { // a man of twenty-four, in the hall, who lost a duel
      open: `"Do you see that?" says the young man, and he folds down the top of his ear for you. There's a nick in it, about the size of a grain of rice. "*Steel*. I was nearly killed. I've had it for two months, and I've been sitting on this side of every room."`,
      after: `He turns his head, so the light will be on it. "You were asking?"`,
      back: `"It's healing," he says, stricken. "You can hardly see it. I've been putting *lemon* on it."`,
      asks: [
        [`Who did that?`, `"Ettore Mancuso, who's on Vane's door. He's the best blade in the Crown. I'd said something about the soup. He bowed, and I bowed, and there was a noise like a page being turned; and he said, 'Will that do?' and I said, 'Yes, please.'"`],
        [`Do you duel over everything?`, `"Only what matters. Seats, mostly. If you win then you've won the argument, and if you lose you get a *scar*. I'm not at all sure that anybody's ever told us which one is the point."`],
        [`Were you frightened?`, `He looks round to see who's near. "I'd got a letter in my pocket," he says. "It was to my nurse. I'd put that I was sorry about the budgerigar. I didn't have anyone else that I could think of to write it to."`],
      ],
      bye: [`It's a very good ear.`, `Go and see your nurse.`],
    },
    { // a woman of twenty-nine, in the hall, who collects the authentic
      open: `"It's a real one," says the woman. There's a tin bucket, on a plinth, with a lamp over it. "It came from the Sink. A woman had actually been *using* it. Look at the handle. You simply can't fake that."`,
      after: `She stands back, to get the light on it. "Do go on. I can look and listen," she says.`,
      back: `"Somebody put an umbrella in it," she says. She's had to have a lie down.`,
      asks: [
        [`How did you come by it?`, `"My man bought it off her on the stair. He gave her four Tolls. He says that she looked at the four, and looked at him, and *ran*." She smiles, and then a bit less. "I suppose that she'd another one at home," she says. "She must have had."`],
        [`What else have you got?`, `"I've a door, with the numbers still on, and a child's shoe. I had a crust, but someone cleared it away. People do so like to be near something that's been *needed*. One goes home and looks at one's own spoons, and they've got nothing to say."`],
        [`Do you want to know what it's for?`, `"Oh, don't," she says quickly. "It's such a good shape." But she has turned back to it, and she's put out one finger, and she runs it along the wire where the rust's been rubbed bright. "It's just the size of a hand," she says. "Isn't it? There."`],
      ],
      bye: [`It's a bucket.`, `She'll be wanting that back.`],
    },
    { // a man of thirty-four, in the hall, who lives by his forecast sheet
      open: `The man looks at his watch. "Ha, ha, ha!" he says. He puts his watch away. "I do beg your pardon. It was a quarter past. I've a sheet, you see, and it says that I laugh."`,
      after: `"We've a minute or two," he says, "before I'm to be disappointed about a canapé."`,
      back: `"You're not on here," he says, running a finger down the paper. He looks at you with something quite like hope. "You're simply not on it."`,
      asks: [
        [`What sheet?`, `"My week. The Exchange sends it up, on the Mondays. One needn't *follow* it. But I had one that said, 'Stays in,' and I went out, to be original, and I met my wife. I've been rather careful of it ever since."`],
        [`Has it ever been wrong?`, `"It said that I'd cry at my father's funeral. I stood there, and I'd got the handkerchief. I was four minutes late." He folds the sheet along its creases. "But I did do it," he says. "I've wondered, since, which of us it was."`],
        [`What does it say for tonight?`, `He looks. "'Leaves early,'" he reads. He looks round, at the lamps, and the glasses, and all of the people. "Oh," he says. "Oh, well, that's nice." And he sits down where he is, and he crosses his legs, and folds his arms.`],
      ],
      bye: [`Ha, ha, ha.`, `Stay late.`],
    },
  ],
  settler: [
    { // a woman of twenty-seven, in the kitchens, who knows their teeth
      open: `"I know all their teeth," says the kitchen girl, scraping plates. "They have one bite out of everything. That's Lorne: she's careful. That's the poet. That's a new one, look, that's a *hungry* one. He had two."`,
      after: `She's eating a tart with one neat bite gone from it. "Go on," she says. "Brisk's got her back turned."`,
      back: `"He had three yesterday," she says, "the hungry one. I've started making his a bit bigger."`,
      asks: [
        [`Do you get to eat it?`, `"Not in front of anybody. It goes down with the rubbish at four, and there's a lot of us take a very long time to tie up a bag. My two think that every pie in the world's got a bite out of it. They think that's how you tell that it's done."`],
        [`How do you get up here?`, `"By the service lift. It's got no lens. It comes up from the market, round where the Loop's works are. You keep your head down and carry something. I've carried the same box since the winter. It's a very good box."`],
        [`What are they like?`, `"Quiet. You'd think that it'd be all shouting. They don't look at you. I had one hang his hat on me. It's not nasty, it's as if there was a pane of glass. I went right up to one, once, and breathed on her, to see if it'd mist."`],
      ],
      bye: [`(Take an end of the bag.)`, `Make it a bit bigger again.`],
    },
    { // a man of thirty-two, a footman, who practises not being there
      open: `You're quite sure that there was nobody there. "Good, isn't it?" says the footman, stepping off the wall. "It's all in the breathing. I once held a tray for an hour and a half, and they put their *coats* on me."`,
      after: `You have to look for him. "I'm here," he says. "Sorry. It's a habit."`,
      back: `"Boo," he says, right by your ear. He apologises at once. He says that he doesn't get to do that very often.`,
      asks: [
        [`What do you hear, standing there?`, `"All of it. They'll say anything. I know who's skint, and I know who's poorly, and who's going to be asked to marry who. I had a lady cry for ten minutes and then blow her nose on my sleeve. She said 'thank you'. I think it was to the sleeve."`],
        [`Do you never tell anyone?`, `"There's some who'd pay. There's a man at the back, in a plain coat, and he looks right *at* me. He's the only one of them who's ever done it. It frightened the life out of me. He said, 'Nobody has to decide anything.' I dropped a spoon."`],
        [`Is it hard to stop?`, `"My wife bought a bell," he says. "For my neck. It was a joke, only then she started to cry. I'd been in the kitchen since six, and she'd been telling the cat that I was late."`],
      ],
      bye: [`(Look right at him. Nod.)`, `Wear the bell.`],
    },
  ],
  labourer: [
    { // a man of seventy-two, who washes the glasses and is called Tom
      open: `"They call me Tom," says the old man at the sink. He holds a glass up to the lamp, turns it, and breathes on it. "The first one was called Tom. It was easier for them. I've been Tom for fifty-one years."`,
      after: `Another glass goes up to the lamp. "I'm all ears," he says. "It's only that my hands don't stop."`,
      back: `"You asked me what my name was," he says. "I had to go away and think."`,
      asks: [
        [`What's your real name?`, `He has to put the glass down. "Hiro," he says. He tries it again, more quietly, to hear how it goes. "My mother used to shout it down a stairwell. It had a bit at the end, she'd make it go up. I can't do it. You'd need a stairwell."`],
        [`Have you never wanted to stop?`, `"There's a lady who can't walk in her shoes. I give her my arm, at six. If I wasn't there, she'd be sat out there all night with that smile on. So you think, I'll just see her through the season. And there's always another season."`],
        [`Have you seen the terraces by day?`, `"Through the door, when it swings. It's green, isn't it? I get about that much." He shows you, with his two wet hands. "I've put it together, over the years," he says. "I've got nearly all of it, bar the middle."`],
      ],
      bye: [`Good night, Hiro.`, `(Shout it down the stairs, on your way out.)`],
    },
    { // a man of thirty, in the gardens, who swaps the flowers in the night
      open: `"Keep your voice down, they think they're the same ones," says the gardener. He has a barrow of flowers under a cloth. "I take out whatever's gone over, and I put a fresh one in the hole. They've got to come down and it's *all still there*."`,
      after: `He nips off a brown petal, looks about, and puts it in his mouth. "Evidence," he says.`,
      back: `"There was a lady said to me, 'Isn't it marvellous how they last?'" he tells you. "I've had to go and sit in the shed."`,
      asks: [
        [`They don't know that flowers die?`, `"I think they do *know*. But they've never been caught with it. There was a dead one got missed, in the spring, and there was a gentleman came on it, by himself. He sent for me. He didn't shout. He just wanted somebody to come and stand there with him."`],
        [`Where do the dead ones go?`, `"In the lift, at four, with the peelings. There's a woman at the bottom who has them for a grave. So they get another week. I've started sending her the good ones by mistake."`],
        [`What does all this drink?`, `"I'd sooner not say. I've a sister in the queue, down at the market. She's got a bucket. I did the sum once, on the side of the shed, and I had to paint over it."`],
      ],
      bye: [`They're marvellous. How they last.`, `Send her the good ones.`],
    },
    { // a man of thirty, on the garden bench, with the hose
      open: `"I'm not asleep," says the man with the hose. It's running, very gently, into the roots of something with white flowers. "This one has an hour. It's written on the label. It's got an hour, morning and night, and it's a *shrub*."`,
      after: `He moves the hose round to the other side. "It likes it on both sides," he says. "What?"`,
      back: `"It's got a cold, now," he says bitterly. "It's to have it warm."`,
      asks: [
        [`Do you drink from it?`, `He looks at the hose. "You put your thumb over the end, like you're testing it, and you bend down, like you've dropped something." He's gone red. "And you feel terrible. And then it's hot, and you've dropped something else."`],
        [`Where are you from?`, `"The Stacks. I'm on twenty-six. I do an hour for the shrub, and then I go home and I carry two cans up twenty-six floors for my nan. I told her about it. She didn't say anything for ages. Then she said, 'What colour are the flowers?'"`],
        [`What did you tell her?`, `"White. She said that was nice. So I took her one. It's in a cup, on the sill. It's had more visitors than she has. There was a *queue* on the stairs."`],
      ],
      bye: [`(Drop something, by the hose.)`, `Take her another one.`],
    },
  ],
});

export const SPIRE = place('md_spire', {
  corp: [
    { // a woman of forty-one, in the close, who counts who goes by
      open: `"Forty-one," says the woman in the close, and she makes a mark in a small book. "It's all right, I've got you. You were forty-one yesterday as well. Isn't that nice? 'All persons are recorded,' it says, and I'm how."`,
      after: `"Forty-two, forty-three. The dog's not a person. Go on," she says.`,
      back: `"You've come back," she says, "so that's two of you. I'm not allowed to say it's the same one. I'd need a form."`,
      asks: [
        [`Isn't there a lens for that?`, `"There is. I'm what they check it against. If it says a hundred and I say ninety-nine, then somebody comes down. It's me that's wrong. I put a hundred, now, and I just look out for who it might have been."`],
        [`What's the tower?`, `"It's the Archive. It's everything that anybody's ever written down in this city, and it's ninety-one landings of it. My books go up there, they've got a shelf. I asked if I could go and see it. They said, 'What for?' And I couldn't think."`],
        [`Can anybody go in and read?`, `"The east wing is readers. You need a slip, and it's quiet, and there's a lady called Marwood who'll look at your hands. The west wing's the Court. You'll know which it is. There's one where they come out blinking, and there's one where they come out crying."`],
      ],
      bye: [`I'll be forty-four, then.`, `Count the dog.`],
    },
    { // a man of twenty-six, in the reading room, who looked himself up
      open: `"There's another one," says the young man at the reading desk, much too loudly. He looks round, and ducks. "There's another *me*. It's the same name and the same year. He's a baker in the Stacks. He's got three commendations for a bun."`,
      after: `He has his finger on a line of the register so as not to lose the place. "Yes? Quickly, they ring a bell," he whispers.`,
      back: `"He's been fined," he whispers. He's delighted. "He shouted at a pigeon."`,
      asks: [
        [`What were you looking for?`, `"Me! You go in with a slip, and you ask for your own file. I thought that it'd be, you know, *thick*. It's a card. It says that I was born, and it says I was on time. I've had it out for an hour, in case there's something on the back."`],
        [`Is it hard to find things here?`, `"It's by slip, and then it's by index, and you've got to spell it the way that they'd spell it. There's a man in here who's been looking for his street since the summer. It got renumbered. He keeps finding people that he used to know."`],
        [`Will you go and see him?`, `"I've thought about that. What if he's nice?" He looks at the card in his hand, with its two lines. "What if he looks *me* up?" he says.`],
      ],
      bye: [`(Whisper goodbye.)`, `Take him a bun.`],
    },
    { // a woman of forty-three, in the reading room, bringing back a book
      open: `"I'd like to give this back," the woman is saying, to nobody; she's practising. She has a small blue book, in a cloth. "I would like to give this *back*. It's my grandmother's. I mean that it's not. That's what I've come about."`,
      after: `"Do I look sorry enough?" she says. "I've been doing it in the mirror."`,
      back: `She still has it. "I got right up to the desk," she says, "and she smiled at me."`,
      asks: [
        [`When was it due?`, `"The year that the Archive opened. She'd only popped in out of the rain. We used to hide it, when there was somebody at the door. My mother wouldn't have it in the same room as her when she was dying. She made me swear."`],
        [`What will they do?`, `"It's a button a day. I worked it out, and I'd have to sell the flat, and my husband, and I'd still be paying for the *cover*. But if I don't, then it'll go to my daughter. And she's such a nervous child already."`],
        [`Is it any good?`, `She opens the cloth. She doesn't open the book. "I don't know," she says. "None of us ever dared to look." It has a duck on the front of it, with a hat on.`],
      ],
      bye: [`I'd just leave it on a chair.`, `(Open it for her, at the first page.)`],
    },
  ],
  trader: [
    { // a woman of forty-four, in the close, who sells the forms
      open: `"Do you need the form, or the form for the form?" says the woman with the satchel. "It's a button for either. People go in there and they stand for three hours, and there's a window, and they get told. I'm the window. I'm just outdoors."`,
      after: `She's got a pen behind each of her ears. "What's it regarding?" she says.`,
      back: `"I've had a new one in," she says. "It's to ask for longer to fill in the other one. I've sold out twice."`,
      asks: [
        [`What do people come for?`, `"It's walls, mostly, and widows. And there's a lot now who've been fined for what they haven't done yet. They come out of the lane holding the notice away from themselves, like it was something the cat had brought."`],
        [`How do I speak in the Court?`, `"There's a rail. You put your papers on the rail, and it only reads what's on there, it won't take your word. If you've got nobody to speak for you then somebody can stand up and do it. Anybody. It's in the charter. They don't tell you that at the window."`],
        [`Where do you get them?`, `"I went in and asked for one of everything. It took four days. The man who gave me them was crying, by the end, he was so happy. He said that nobody had ever asked him for the *green* one."`],
      ],
      bye: [`I'll try without.`, `(Buy the green one.)`],
    },
    { // a man of forty-two, in the close, who hires out the suit
      open: `"She's a forty-two chest," the man says, "but she lets out." There's a suit on his arm: black, brushed, with a flower in it. "She's never lost a boundary case. You put her on, and the lens gives you a second look. It's three Tolls till the bell."`,
      after: `He picks off a hair. "She's got one at two o'clock," he says, "so I can't be long."`,
      back: `"She won!" he says. "It was a drain. The woman who had her on couldn't stop crying, so she'll have to have the lapels done."`,
      asks: [
        [`Does it make a difference?`, `"It *shouldn't*. It only reads what's on the rail. But you stand different, don't you? They go up those steps like somebody who's going to be told, and they come out from behind my screen, and they've got shoulders. I've seen them speak up. I've seen a man say 'whereas'."`],
        [`Whose was it?`, `"My dad's. He'd a case. He bought it special, and he used to put it on every morning, and sit there. They never called him. He'd got it on when he went. I thought about burying him in it. And I thought, no. One of you's going to get in there."`],
        [`What do people do wrong in there?`, `"They tell it how they *feel*. It just waits. You want paper, or somebody who saw. And they never sit through anyone else's. I'd do that. You sit on that bench for a morning, and you'll see what it likes."`],
      ],
      bye: [`It's not my size.`, `Good luck at two o'clock. To both of you.`],
    },
  ],
  settler: [
    { // a man of fifty-two, on the close's bench, who answered to another man's name
      open: `"They called out 'Harker'," says the man on the bench. "They called it eleven times. And there was nobody stood up. It was so *embarrassing*. So I stood up." He's got a goat with him, on a string. "I won," he says.`,
      after: `The goat has a look at your coat. "He doesn't mean anything by it," he says. "Go on."`,
      back: `"I've had a letter," he says, "about the *other* goat."`,
      asks: [
        [`Who's Harker?`, `"I've no idea. He'd a dispute with somebody about a hill. I've got the hill as well. I've not been to look at it. I just sat there, and they'd say something, and I'd say, 'That's right.' You'd be amazed how far you can go on that."`],
        [`What did you come here for?`, `"It was about my window. There's a wall in it. I've been coming for six years." He scratches the goat's head. "I'd forgotten all about the window," he says. "Do you know, I don't think I'd have won that."`],
        [`What if he turns up?`, `"I keep his place for him. I'm here every day from seven. If he comes, then I'll say, 'There's your goat, and there's your hill, and I'm very sorry, I only stood up.'" He thinks about it. "I'd miss the goat," he says.`],
      ],
      bye: [`(Take your coat back from the goat.)`, `Good day, Mr Harker.`],
    },
    { // a man of thirty-two, in the Court, against his neighbour over a hen
      open: `"That's her. Don't look," says the man on the court bench. He means the woman next to him. "Three years. It's about a hen. She says that it was her hen, and I say it was in my garden." He passes her half of his sandwich without turning his head.`,
      after: `"She's got the crusts," he says. "She likes the crusts. What?"`,
      back: `"They nearly called us," he says. He is quite pale. "We both held our breath."`,
      asks: [
        [`Whose hen was it?`, `He leans in close. "Don't tell her that I said this. I've forgotten what it *looked* like. I'd know the one I've got in here." He taps his papers. "But if they brought in a hen, and they asked me on my honour, I'd have to say that it was a hen."`],
        [`Is it always this slow?`, `"There's four hundred and something in front. A case gets called, and nobody's there, because they've died; and it's called again. The usher's very good about it. He does the name a bit more softly every time."`],
        [`What'll you do if you win?`, `He's got his mouth open to tell you. You watch him walk all the way up to it, and look over the edge, and see that there's nothing there: no bench, no sandwiches, no Tuesday. "I hadn't thought about that," he says.`],
      ],
      bye: [`(Don't look.)`, `I hope that they never call you.`],
    },
    { // a woman of twenty-six, in the Court, his neighbour
      open: `"Is he talking to you about me?" says the young woman on the court bench. She's knitting something. It's brown, and it's exactly as long as the man beside her. "It's an open case. I'm not supposed to have an opinion on his *neck*."`,
      after: `"He gets cold," she says; "it's a big hall. That's all it is. Go on."`,
      back: `"I've had to start on a hat," she says. "It was getting to be a blanket."`,
      asks: [
        [`Tell me about the hen.`, `"She was called Duchess. She got through the fence and she laid in his boot. And he brought me the egg." The needles stop. "He came round, and he'd got it in his two hands," she says. "And I said, 'That's *evidence*.' I don't know why I said that. I'd not met him before."`],
        [`You could just drop it.`, `"You'd have to sign something, and then you'd go home, by separate trams. He's in the Stacks and I'm over by the wall." She counts her stitches. "They've got me down as 'the other party'," she says. "I like that. It sounds as if there's going to be one."`],
        [`Whatever happened to her?`, `"She died, bless her, the first winter. I haven't told him." She glances sideways. "I think that he knows. He asked how she was, and I said, 'She's keeping well,' and he said, 'I'm glad.' And he moved up a bit."`],
      ],
      bye: [`It's a very nice neck.`, `To the other party.`],
    },
  ],
  street: [
    { // a woman of thirty-one, in the Court, fined for a purse she has not stolen yet
      open: `"I've not done it yet," says the woman on the court bench. She holds up the notice. "'Theft of a purse, on the avenue.' It's for the spring! It says that it was *red*. I didn't even know that I was going to, and now I keep looking at people's purses."`,
      after: `"It's a good one, I'll say that," she says. "It's got a clasp. Go on."`,
      back: `"I saw it," she says. "The red one. It was on a woman by the tram. I ran. I ran all the way here."`,
      asks: [
        { if: NOT(F('prec_forecast_fine', 'void')), q: `They can fine you for that?`, a: `"It's fifteen, if you pay it now. It's forty if you wait till you've done it. My sister said, 'Pay the fifteen, and then you may as well.' So that's where I'm at. I've never stolen a thing, and I'm trying to work out if I can afford not to."` },
        { if: NOT(F('prec_forecast_fine', 'void')), q: `What will you say to them?`, a: `"I'm going to say, 'Look at me. Do I look like it?' And then they'll look at me, and I'll *go* like it. I do. I get it on the tram. Somebody says, 'Tickets, please,' and I feel like I've killed a man."` },
        { if: NOT(F('prec_forecast_fine', 'void')), q: `Has anybody ever won one?`, a: `"There's a woman in here says that it's got to be a thing that's happened, or else it isn't one. She's had it written on her arm. But she's four hundred and nine. We'll all of us have done it by the time that they get to her."` },
        { if: F('prec_forecast_fine', 'void'), q: `What did they say, exactly?`, a: `"'A forecast is not an act.' And it stopped. We were all sat here waiting for the other half of it. There's a man on the end had nineteen of them, he's been paying it off by the week. He asked me what he was meant to *do*, now, on a Tuesday."` },
      ],
      bye: [`(Put your purse out of sight.)`, `Go home by a different street.`],
      when: [{ if: F('prec_forecast_fine', 'designate'), text: `"It's been withdrawn," says the woman on the court bench. "'For the designate.' I put my hand up. I said, 'Would that be for all of us?'" She's holding her notice in both hands. It still says that the purse is red. "It wasn't," she says.` }, { if: F('prec_forecast_fine', 'void'), text: `"Somebody won!" says the woman on the court bench. "It's in the book. It's a *ruling*. 'A forecast isn't an act.' I've been let off a purse!" She's laughing, and she's got both hands over her mouth. "I'm never going near the avenue again as long as I live."`, then: `"I only came back for my scarf," she says. "I'd left it on the bench. And I sat down to put it on, and I got talking." She has a purse on her lap. It's brown. "I *bought* it," she says. "I've kept the paper."` }],
    },
  ],
  labourer: [
    { // a woman of thirty-three, on the scaffold, a stone short
      open: `"Have you seen a stone?" says the woman on the scaffold. "It's about so big. It's got 4,117 on the bottom. We took it down, and we numbered it, and we cleaned it. We've put back 4,116, and we've put back 4,118."`,
      after: `She is looking under a tarpaulin that she has clearly looked under before. "Don't tell the foreman," she says.`,
      back: `"I've put a bit of bread in," she says. "It's the right colour. The pigeons are being very good about it."`,
      asks: [
        [`What are the works for?`, `"It's to get it back how it was. You take a stone out, and you give it a wash, and you put it back. There was nothing wrong with it. I said that to him, my first day. He said, 'How d'you think it *stays* like that?'"`],
        [`When do they finish?`, `"When the board says. My mum was on this. She did the low bit. She's got her initials in it, round the back, where the pipe is. I touch it when I go past. You're not supposed to. It's got quite shiny."`],
        [`Somebody might be sitting on it.`, `She looks at you. She turns and looks, very slowly, right across the close; at the steps, and the bench, and a man on it with a goat. "What's he got his *feet* on?" she says.`],
      ],
      bye: [`It'll be in the last place you look.`, `Leave the bread. It suits it.`],
    },
    { // a woman of twenty-nine, leaning by the steps, who paints the rail
      open: `"Don't touch that. It's wet," says the woman with the brush. She's leaning on the rail, on the same bit that you were going to. She looks down at herself. "Oh, for heaven's *sake*," she says.`,
      after: `"I'm all right if I don't move," she says. "It'll dry. Then I just sort of peel. What was it?"`,
      back: `She's got a stripe down her that wasn't there before. "That's me and the handrail," she says. "We're engaged."`,
      asks: [
        [`Have you been painting it long?`, `"I start at that end, and I get to this end, and by then that end needs it. It's five weeks. It's got so many coats on, it used to be *square*. I'm not painting a rail. I'm making one, very slowly, out of paint."`],
        [`Has anybody been up the steps?`, `"There's nobody goes up. I sweep them, and there's never so much as a leaf that somebody's trodden on. You get folk who come and look at them, though. They stop just there, with one foot out. You stopped. You all do it."`],
        [`Why do they shut it?`, `"For the works. And I'm the works." She thinks about that, and you can hear the paint letting go of her elbow. "I could just not come in," she says. "Couldn't I? I bet nobody's ever thought of that."`],
      ],
      bye: [`(Do not touch the rail.)`, `I hope that you'll be very happy.`],
    },
  ],
  guard: [
    { // a man of forty-one, a warden on the steps
      open: `"The steps are closed," says the warden. You weren't on them. "I know. It's only that nobody ever tries. I've got a whole speech, about the works, with a bit of a hand. I've had it ready since I was twenty-six."`,
      after: `"You could just put a foot on it," he says, wistfully. "Only the bottom one. No? Go on, then, what is it?"`,
      back: `He's straightened his coat. He looks at your feet, and at the bottom step. "Any time you like," he says.`,
      asks: [
        [`What's the speech?`, `He takes a breath, and up comes the hand. "'Halt! In the matter of these steps...'" He stops. "I had it better this morning," he says. "I did it to a cat. It went right up them and it sat down at the *top*. I didn't know what to do. I saluted."`],
        [`What are you guarding?`, `"I asked that. My sergeant said, 'If you don't know, then you can't tell anybody.' He's dead now. I stood here on the day of his funeral, and I thought, well, that's another one who never told me."`],
        [`Is it worth going in the Court?`, `"Sit at the back. It's warm. There's a big old chair in there, that's nobody's, with dust on it, and you'd be surprised how often you find that you're looking at it. The whole room does. It's like sitting with somebody who's just about to say something."`],
      ],
      bye: [`(Put one foot on the bottom step.)`, `It's a good speech. Keep the hand.`],
    },
  ],
});

export const SPIRE_TOP = place('md_spire_top', {
  corp: [
    { // a man of twenty-five, in the high stacks, who reads to the dust
      open: `"'And one brown jug,'" the young man is reading aloud, to a cabinet. "'With a chip.'" He sees you, and he shuts the drawer on his own thumb. "I dust," he says. "That's all. I was dusting. *Ow*."`,
      after: `He's got his thumb in his mouth. "Mm?" he says.`,
      back: `"It's you! I did a bit extra last night," he says, "in case you came. It's a woman who wants to know what's become of her piano."`,
      asks: [
        [`Who are you reading to?`, `"Whoever it is. They wrote it all *down*. That's somebody's whole house, the week that they had to leave it. He's done the jug, and he's done the hat stand, and there's been nobody up here to read it for ninety years. So I do a drawer a night."`],
        [`Is that allowed?`, `"It says, 'No reader without a slip.' It doesn't say anything about reading *out*. I thought about that very hard." He blows on his thumb. "I do the voices," he says. "I shouldn't think that I've got them right."`],
        [`How did you end up here?`, `"I said that I liked quiet. You ought to be careful who you say that to. It's ninety-one landings, and I've got a flask. I've stopped going down for my dinner. You get to the bottom and it's time to come up."`],
      ],
      bye: [`(Sit down, and listen to a drawer.)`, `Tell me how the piano comes out.`],
    },
    { // a woman of forty-one, in the high stacks, who misfiled one thing
      open: `"Don't lean on *P*," says the woman with the feather duster, without turning round. "There was somebody leaned on P in R11, and I'm still finding it." She has a pencil through her hair, and another one that she has forgotten about.`,
      after: `She draws one finger along a shelf and looks at the end of it, and she nods. "I'm listening," she says.`,
      back: `"I've found something under Q," she says darkly. "I'm not going to tell you what. But it was *not* a Q."`,
      asks: [
        [`Do you know where everything is?`, `"All but one. It was my second day. I'd a letter in my hand, and somebody spoke to me, and I put it down. That was nineteen years ago. It's in here. It's in one of these. I say good night to it."`],
        [`What was in it?`, `"I'd only read the start. It said, 'My darling, by the time that anybody finds this,'" she says, "and then the bell went." She has another look along the shelf. She does it as you'd look down a street.`],
        [`Does anybody ever come up?`, `"There was a man in R20. He'd got the wrong floor. I gave him a cup of tea, and he told me all about drains. I don't expect that he knew what it meant to me." She pulls the pencil out, and finds the other. "You take your time," she says.`],
      ],
      bye: [`(Stand up straight.)`, `I hope that you find it.`],
    },
  ],
});

const ASH = F('dr_leven_burned'), UP = NOT(ASH), CUT_TOP = F('dr_leven', 'stripped'), WON = F('dr_final', 'won');
const BELLO = NOT(F('dr_bello', 'inside'));

export const RING = place('md_ring', {
  street: [
    { // a man of fifty-three, in the stands, who used to be a warden
      open: `"I used to chase these," says the man in the stands. He nods down at the start line. "Eleven years. On *foot*. They'd slow down for me on the bends, so that I'd not get discouraged."`,
      after: `"Sit where you like," he says, "but not there. That's where the wheel came in."`,
      back: `"I still get up, when I hear one," he tells you. "I get right up on my toes. My wife says, 'Sit down, Eli, you're retired.'"`,
      asks: [
        [`What made you stop?`, `"One of them turned over. I got there, and I'd got my hand on her collar, for the arrest, and she said, 'Did you *see* it?' I had. It was the best thing that I'd ever seen. I went back in, and I couldn't do the form."`],
        [`How do I get in a race?`, `"You talk to Dorota Wilk, at the booth. It's twenty, and it's at dusk. You'll need something with wheels on it, and there's old Emil for that. He'll rent you a Mule. Everybody starts on the Mule."`],
        [`What do the wardens think of all this?`, `"Out here's outside of the law. That's official. They stand on the top of the wall, with their backs to it. You want to look at them, some night, when there's a close one. They've got their backs to it, and they're all *leaning*."`],
      ],
      bye: [`(Sit somewhere else.)`, `Up on your toes.`],
      when: [{ if: WON, text: `"I was up on my *toes*," says the man in the stands, and he's got you by both arms. "When you came off the last bend. I shouted a thing that I've not shouted for thirty years. I shouted, 'Stop!'" He's crying with laughing. "I couldn't think of anything else!"` }],
    },
    { // a man of thirty-six, in the stands, who loses his hat every night
      open: `"Has it come down yet?" says the man in the stands. He's bareheaded, and he's searching the sky. "They go by at about ninety, and it lifts your hat off. It's a *feeling*. I've lost forty. I've got it down to where I just buy the cheap ones."`,
      after: `He puts his hand up to check, and it isn't there. "I always do that," he says. "Yes?"`,
      back: `"It's on Bello's aerial!" he says. "She did a whole lap in it. I could've died."`,
      asks: [
        { if: BELLO, q: `Who should I be watching?`, a: `"Bello, in the Heron. It's long and it's grey, and it drinks. She goes into that cloverleaf like she's putting a letter in a box. It's never in doubt. But you go home with your heart going like a rabbit's, so where's the sense in *that*?"` },
        [`Is it worth a bet?`, `"There's a man in a good coat with a book. Don't you bet with him. He's always so *pleased*. If he says that it's three to one, then count the wheels. The Ring's own slate's all right. It's Dorota's, and it's in chalk, and you can go and shout at it."`],
        [`Do people get hurt?`, `"There's always somebody goes into the tyres. They get up, and they do this," and he shakes an imaginary hand by an imaginary wrist, "and we cheer. There was one who didn't. We all took our hats off. I'd not got one. I just stood there with my hand on my head."`],
      ],
      bye: [`(Look up. No sign of it.)`, `Try a scarf.`],
    },
    { // a man of twenty, in the stands, who wants to drive
      open: `"Vrrrm," says the young man, quietly, and he leans. He's sitting on a plank with his hands out in front of him, and there's nothing in them. He sees you. "I was only stretching," he says.`,
      after: `His foot goes down on a pedal that isn't there. "I can talk and corner," he says. "Go on."`,
      back: `"I took it *wide* last night," he says, "and I came off. It was awful. I had to walk home."`,
      asks: [
        [`Do you race?`, `"I've done every lap she's done. I'm just in the stands. I know it so well that I can do it with my eyes shut, and I did, and I fell off the back." He shows you his elbow. "It's twenty to enter," he says. "It's twenty, and the buggy, and it's knowing if you're any good."`],
        [`What's the course like?`, `"It's a straight, and that's only holding on. Then it's the cloverleaf, and it wants you to go wide, and you mustn't let it. And then there's the last bit, and there isn't any lamp on the last bit. You just have to be sure."`],
        [`What would you call your own?`, `"The *Wren*," he says. "Or the Fist. It depends if I'm winning." He's gone pink. "I've got the number done already. It's on my door. It's on the outside, so people have to knock on it."`],
      ],
      bye: [`Lean in, not out.`, `Vrrrm.`],
      when: [{ if: WON, text: `"It's a different line," says the young man in the stands. He doesn't say hello. "You went *in*, before the bend, and I thought, that's wrong, and you just... I've been doing it ever since. I've done it two hundred times." His hands are shaking. "It's better," he says.` }],
    },
    { // a man of forty-seven, on a cot in Leven, who listens to the rain tank
      open: `"One," says the man on the cot. He's flat on his back, and he has his eyes on the ceiling. A long way up, something goes *tink*. "It wasn't one for a week. It's one an hour, now. If you hear it get to be two then would you shout down?"`,
      after: `*Tink.* "Oh, that's a big one," he says. "Go on. I've got till the next."`,
      back: `"It was *four* last night," he says. "I lay there and I thought, somebody's rich."`,
      asks: [
        { if: UP, q: `What's the matter with you?`, a: `"It's my back. I carried a stove up here for a woman I liked. I got it to the top, and I put it down, and I straightened up, and I didn't. That's in the autumn. She comes and cooks on it. So it's worked out."` },
        { if: UP, q: `What's it like, living here?`, a: `"There's no windows, and there's no water but that, and there's a woman downstairs who writes your name in a book every night and gives it a tick. I've lived in a place with a lock and a tap. Nobody ever ticked me." *Tink.* "There," he says.` },
        [`Do you want for anything?`, `"I'd have liked to see a race. I can hear them. I've worked it all out, off the noise. There's one goes past like a big cat with a cold. If anybody asks, though, I'm all right. I'm on the list."`],
      ],
      bye: [`(Listen for the next one.)`, `I'll shout, if it's two.`],
      when: [{ if: ASH, text: `They've made him up a cot against what's left of the wall. "Four of them carried me down," says the man on it. "The stairs were going. I kept saying, 'Leave me the *stove*.' I don't know why I said that." He's looking up. There's no ceiling there to listen to.`, then: `"It rained on me last night," he says from the cot, amazed. "Right on my *face*. I'd been listening to it come down through that building all that time, and I never thought." He thinks about it now. "It's very cold," he says.`, after: `He waits, with his head on one side, for something to go *tink*. "No," he says. "Go on."` }],
    },
  ],
  tech: [
    { // a man of forty-five, in the stands, who listens with his eyes shut
      open: `"Don't tell me who's in front," says the man in the stands, with his eyes tight shut. "I'm doing it by ear. That's a cracked manifold. That one's in love. That one wants to go home."`,
      after: `"You've got a loose nail in your left heel," he says. "Go on."`,
      back: `He hasn't opened his eyes. "You had it seen to," he says. "The heel."`,
      asks: [
        [`Can you really hear all that?`, `"I was on a pump, for twenty years, and it spoiled me. I can't sit in a room with a clock. My wife used to hum, and she'd be a bit *flat*. I never said anything. I'd give this whole race to hear it."`],
        [`Which is the best engine here?`, `"The Heron's the best *made*. But listen to the Mule. She's got no right to be going. Every single bit of her is wearing out at its own speed, and they've come to an arrangement. That's a marriage, that is. That's not an engine."`],
        [`What does the Ring sound like?`, `"It's wind. Then there's a hammer, that's the yard. There's always a baby. And if you get up in the towers, at the very back of it, there's a hum that I don't care for. It isn't the wind and it's not any engine I know. I don't go up there."`],
      ],
      bye: [`(Walk off carefully, on your right heel.)`, `Who's in front?`],
    },
    { // a woman of twenty-six, at the yard fire, who cuts towers down
      open: `"You find out what it's leaning on," says the young woman with the torch, "and you take that away. That's the whole of the trade." She's got no eyebrows at all, and it makes her look very interested in you.`,
      after: `She turns a glove over, on the hot edge of the drum. "Ask away," she says. "I'm only drying."`,
      back: `"I've got one coming in," she says, and points to her forehead. If you get the light on it there's a sort of a shadow.`,
      asks: [
        [`Is it dangerous?`, `"It *talks* to you. There's a tick, and then a sort of a sigh, and you've got as long as it takes to say a name. You walk, you don't run, and you don't look back. I looked back once. It bowed. I'd swear to it. It took its hat off and it knelt down."`],
        [`Who owns the towers?`, `"There's nobody. It's outside of the law, so it's whoever's got a torch. Ruben weighs it, and he pays on the day. I've never known him be a pound out. I've never known him smile, neither."`],
        [`What about people who live in one?`, `"I don't do lived in." She says it a bit too fast. She turns the other glove. "I go up first, always, and I shout. There's some who don't shout," she says. "You'd have to ask who. But you'd have to ask somebody who'd tell you."`],
      ],
      bye: [`I hope the other one grows as well.`, `Always shout.`],
    },
    { // a man of fifty, in the yard, who saves the doors
      open: `"What do you think of that?" says the man. It's a door. It's propped up against nothing in the middle of the yard. "I can't let them weigh the *doors*. Somebody came home through that. I've got forty-one."`,
      after: `He opens it, to let you in. You're both still in the yard. "There," he says.`,
      back: `"I had a woman come and knock on one," he says. "She just wanted to do it. I went round and I opened it. She said, 'Oh, I'm sorry, I must have the wrong house.'"`,
      asks: [
        [`What will you do with them all?`, `"I'm going to put them up in a row, out by the road, just standing there. You'd come along from the gate, and you've been turned away, and there's *forty-one doors*. And not one of them's locked."`],
        [`Doesn't the boss mind?`, `"Ruben? He takes it off my wages, by the pound. He's never missed one. But there was a morning when I came in, and there was a blue one, with a brass letterbox, leaned up against my hut. And there was nothing off my wages. I've never mentioned it. Nor has he."`],
        [`Is there work here, for a stranger?`, `"If you've got hands. It's by the ton, at the gate. Wear a hat. If somebody shouts, then you don't look up to see why." He gives the door a small push, and it swings to. "Lovely action, that," he says.`],
      ],
      bye: [`(Go out by the door.)`, `(Knock first.)`],
    },
    { // a man of fifty-two, in the pits
      open: `"Hold that," says the man under the buggy, and a hand comes out with a bolt in it. "And that. And that." You've got eleven bolts. There's a long silence. "What was I doing?" says the man under the buggy.`,
      after: `The hand comes out, and it opens and shuts. "Bolt," it says. "And talk. I like a bit of talk."`,
      back: `"It was the *gasket*," says the voice, from underneath. "I remembered. It came to me in the bath."`,
      asks: [
        [`Whose is it?`, `"She's nobody's, till dusk. She's got to have a new front end every time, since they *will* go and use the old one on the wall. Emil's the clever one. I'm the one who's got thin arms."`],
        [`What do you run them on?`, `"It's alcohol, out of anything. It's potatoes mostly, or it's somebody's jam. You can tell what's in it from the smell when they go by. We had a week when the whole of the Ring smelled of *plums*. There were people out dancing."`],
        [`Would you drive one?`, `The hand stops. "I did. The once," it says. "I got to the end of the straight, and I'd shut my eyes. I'd been so busy listening to see if that nut'd hold." A pause. "It held," says the voice, and there's a good deal of quiet pride in it.`],
      ],
      bye: [`(Give him back all eleven.)`, `Mind your arms.`],
    },
  ],
  drifter: [
    { // a woman of forty-three, leaning at the stands, who mends the jackets
      open: `"That's a cloverleaf," says the woman, holding up a sleeve that's got no elbow in it. "You can always tell. If they lose it on the straight then it's the *back* that goes." She bites off her thread.`,
      after: `"I can sew and talk," she says. "It's when I stop sewing that you want to get worried."`,
      back: `She takes hold of your cuff as you go by, has a look at it, and puts in two stitches. "There," she says. "That was bothering me."`,
      asks: [
        [`Do they pay you?`, `"I get what's in the pockets. It's gum, and a lucky something. There was a letter, once, that said, 'If I win I'm coming home.' He'd come in fourth. So I put it back, and I sewed the pocket up. I did it in *red*, so he'd wonder."`],
        [`Who are the regulars?`, `"There's a jacket that I've done nineteen times. It's only the collar that's hers now. There's one I've never had to touch. That's Bello's. She sent it round once, for a button, and we all had to have a feel."`],
        [`Where do you live?`, `"I've a corner, down in the underpass, and there's a stove. You find that out here nobody asks you for anything. You go in to look for work in the city, and they want your face. I've had this one for forty-three years. I'm not leaving it with *them*."`],
      ],
      bye: [`(Look at the two stitches.)`, `I'll try to lose it on the straight.`],
    },
    { // a man of fifty-seven, in Leven, who was in Tower Six
      open: `"I came with a chair," says the man by the fire. He's on it. "There were eleven families in Six. We had the mark on the door, and we thought, that'll be kids. So now if I go anywhere I take a chair. You can always *start* from a chair."`,
      after: `He gets up, and dusts it off, and gives it to you. He stands. "Go on," he says.`,
      back: `"You sit," he says. "It's done its bit for me today."`,
      asks: [
        [`What happened at Six?`, `"It went up about four in the morning. The wall had it in their book the next day: 'Fire, no dead.' They'd got that right. We were stood there, all of us, in blankets, reading about it. And before it was cold there was somebody weighing the stairs."`],
        { if: UP, q: `Is it better here, in Leven?`, a: `"She counts you. That's Ha-eun, at the table. She does everybody, by name, every night, with a pencil. I'd forgotten that I had a middle one. If there's a fire, then she'll know who to shout for. It's not much, is it? I've slept every night since."` },
        [`Did you get anything out?`, `"There were nine who got a child, and there was one who went back for a cat. And I'd got a *chair*. I felt such a fool. And then there was an old lady, and there was nowhere for her to sit."`],
      ],
      bye: [`(Give him his chair back.)`, `Thank you for the chair.`],
      when: [{ if: ASH, text: `"That's twice," says the man on the chair. There's soot in all the lines of his face. "I had it in my hand. I was out on the road with it before I knew that I was up. I've got *good* at it." He gets up, stiffly, and he looks about for somebody who needs to sit down.` }],
    },
  ],
  settler: [
    { // a woman of forty-one, at Leven's fire, who does the count for her floor
      open: `"Say something, so I know which one you are," says the woman at the fire. "I do our floor. I go round with a candle, when they're all asleep, and I count feet. It's nineteen. It was twenty, and then a dog moved."`,
      after: `"Eighteen, nineteen," she says, to the dark. "All right. What's the matter?"`,
      back: `"I did you last night," she says. "I know you weren't here. I just like the sound of twenty."`,
      asks: [
        { if: UP, q: `Why count?`, a: `"They come and they put a mark on a door, and it burns, and then somebody says that it was empty. That's what they always say. So we're not going to be empty. Ha-eun's got it all in the one book. She's got my *mother* in it, and she only came for the soup."` },
        { if: ALL(UP, CUT_TOP), q: `What happened to the upstairs?`, a: `"We sold it. The top was only wind. So now it goes out of the gate by the ton, and we've got it in writing, and there's no mark on the door. My washing's out there on the ninth where there used to be a wall. It's never been so dry."` },
        { if: UP, q: `What do you live on?`, a: `"There's twenty of ours go and work at the yard. There's the races, somebody's always got to clear up. And it's rain. You learn to love a gutter. I'd a cup of tea off that roof last week that was as good as anything I've ever had."` },
        { if: ASH, q: `Where will you all go?`, a: `"There's some gone down to the docks, and there's some in under the stands, where there's a bit of roof. Ha-eun's got the book. She's got it inside her coat. She went round last night and did every one of us, wherever we'd got to. It took her till it was light."` },
      ],
      bye: [`(Say something, so she knows which one you are.)`, `Twenty.`],
      when: [{ if: ASH, text: `"I got to seventeen," says the woman at the fire. She's got a candle, and it isn't lit. "I'd got them all out on the road, and I did the feet, and I did them again. There's an old man and his boy, up on nine. They said they'd be right behind me. I keep *starting* again."`, then: `"I still do it," she says. "I do it going off to sleep. I get to seventeen, and I put the two of them in, and it comes out right, and I drop off." She looks into the fire. "It's the waking up," she says.` }],
    },
    { // a woman of thirty-seven, sitting in Leven, with a lamp in her lap
      open: `"I've got a lamp," says the woman on the steps. She has it in her lap, and it's off. "You've got to have a card, for the wire. But my husband says that you can't have a home without a lamp. So we bought the lamp. We sit round it."`,
      after: `She turns the switch: click. She waits, and she turns it back. "Go on," she says. "You never know."`,
      back: `"We had a moth!" she says. "It came and it sat on it. It's got *faith*, I'll say that for it."`,
      asks: [
        [`Did you live inside, before?`, `"We'd a flat on the avenue, for nine years, and I was in the paper office. They'd a notice come, and it was the *form* that I'd have typed. It said 'surplus'. I looked to see if there was a mistake in it. There was a comma. I took it back to them, and they thanked me."`],
        [`Could you go back?`, `"They'd want me to say what I've been doing. What would I put? I've carried water. I held a woman's hand for two days, and there was a baby at the end of it. I've found out that I can shout." Click, goes the lamp. "There isn't a box for it," she says.`],
        { if: UP, q: `Is it safe out here at night?`, a: `"It's safer than you'd think. Everyone knows your step. There's one thing. If you see somebody going round the doors with a bit of chalk in his hand, then you come and tell us. We'll want to have a word about his *spelling*."` },
      ],
      bye: [`(Admire the lamp.)`, `Leave it switched on. You never know.`],
      when: [{ if: ASH, text: `She's got the lamp in her lap still. The shade's gone, and the glass has run down one side. "It *lit*," she tells you. "I'd got it in my arms, and I turned round, and it was all lit up. It was only the fire in it." She turns the switch over: click.`, then: `"My husband's found us another shade," she says. "He went all the way in to the market. It doesn't fit." The lamp's in her lap, with a hat on that's too big for it. "You can't say that it's not a *home*," she says. "There's a lamp."` }],
    },
  ],
  labourer: [
    { // a man of thirty-six, in the yard, with a very long pipe
      open: `"Can you see the other end of this?" says the man. He has a steel pipe on his shoulder, and it goes round the corner. "Is there anybody *on* it? It got lighter by the gate, and I thought, that's kind of somebody."`,
      after: `"Stop there a second," he says, "and tell me if it's touching."`,
      back: `"There was a goose on it," he says. "The other end. It'd come all the way from the road."`,
      asks: [
        [`What do they pay you?`, `"It's by the ton, at the gate. You get so that you can't look at a thing. I went to see my sister's new flat, and she says, 'What do you think?' and I said, 'About forty hundredweight.' She's still not talking to me."`],
        [`What happens to it all?`, `"It goes down to the docks. They make it into boats, or they lay it on something. I'd like to think I'd been a bit of a boat. The rest's sold to the wall. They're mending the wall with it! So there's people in there being kept in by where I *used to live*."`],
        { if: UP, q: `Do you live out here?`, a: `"I'm in Leven, on the fourth. There's a lot of us are. We cut them down all day, and then we go home to one, and wipe our feet." He shifts the pipe, and somewhere round the corner somebody shouts.` },
      ],
      bye: [`It's clear. Go left a bit.`, `Mind the goose.`],
      when: [{ if: ASH, text: `He's got nothing on his shoulder. He's just standing at the gate, with his gloves on. "They've sent us to cut Leven," says the man. "It's a job. It's by the ton. I went up to the fourth, and I'd got the torch lit, and there was my own *hook*. With my coat on it."`, then: `"I did the stairs today," he says. "I know those stairs. You miss out the sixth one, it's loose." He's looking at his gloves. "I missed it out," he says. "I'd come up there to *cut* it, and I stepped over."`, after: `He's got nothing to carry, and he doesn't know where to put his arms. "What?" he says. "Go on. It's better if I'm talking."` }],
    },
    { // a man of sixty-three, in the yard, who worked on the towers in better days
      open: `"My granddad put that up," says the old man, and he points with his chin at a tower. "He was on the rivets. He used to say, 'It'll see you out.' Well." He strikes his torch, and pulls down his goggles. "We'll see."`,
      after: `He lifts the goggles off one eye. "Speak up," he says. "I've been standing next to noise since I was nine."`,
      back: `"It's still up," he says. "I've been doing the one next to it. I'm working round."`,
      asks: [
        [`Doesn't it bother you?`, `"I found his mark. It's a little fish, he'd put one on every hundredth. I was going to cut it out and keep it. And I thought, if I take that out, the whole lot'll come down on my head. He'd have *laughed*."`],
        [`What were they for, all these?`, `"People! They'd a bath each. They had a room that was only for putting coats in. He said that you'd see them at night with every window lit, all the way round, like a cake. He said that they never even used to look out."`],
        [`Will you do that one?`, `"There's nobody in it. It'll have to be done, and I'd sooner that it was me. I'd go up to the top, first, though, and I'd have my sandwich." He pulls the goggles down. "He never got to," he says. "They'd got a different lift, for the men."`],
      ],
      bye: [`It'll see you out.`, `(Look for the fish.)`],
    },
    { // a man of thirty-eight, in the pits, with the fuel
      open: `"I've not had any," says the man sitting in the pits with a jug between his feet. He says it slowly. He's being very careful with all of the words. "I'm only testing it. It's a *position*."`,
      after: `"I'm entirely upright," he says. He's sitting down. "Ask."`,
      back: `"They've put me on the wheels," he says. He's clear-eyed, and dreadfully bored. "You can't taste a wheel."`,
      asks: [
        [`What are you testing for?`, `"If it's too rough, it'll knock, and if it's too smooth then somebody's watered it. You want it to be like being told off by a person who loves you. That's a good batch. This is a good batch. That one's *vinegar*."`],
        [`Is it safe to smoke?`, `"There's a sign." There's a black patch on the wall, the shape of a man with his arms up. "That's the sign," he says. "He was all right! It was only his outline. He comes and stands in it, for visitors."`],
        [`Who drives the Mule?`, `"Whoever's new. It says on her, 'One more season.' It's said that since I was sober. You put your foot down, and she thinks about it, and then she goes, 'Oh, all *right*.' If you're ever any good, it'll be her that taught you."`],
      ],
      bye: [`(Move the lamp a bit further off.)`, `It's the vinegar for me, then.`],
    },
  ],
  trader: [
    { // a woman of twenty-six, on the Ring road, who sells lifts to people the gate turned away
      open: `"Did they say no?" says the young woman at the roadside, and she looks at your face. "Oh, sit down. Have that. It's only hot water, but it's hot." She's got a kettle on a wheel hub, and a row of odd cups. "It's a button. It's nothing if you're crying."`,
      after: `She tops up your cup without asking. "There's no hurry," she says. "It's not as if they're going to move it."`,
      back: `"You're my first who ever came *back*," she says. "They mostly just go on."`,
      asks: [
        [`You set up here on purpose?`, `"It's the exact place where people stop. I watched. They come along by the wall, all stiff, being all right about it; and they get to just there, where that post is; and they sit down. It was where I sat down. There wasn't anything here then."`],
        [`Where do they go, after?`, `"There's Leven, if they'll be counted. There's the yard. If they can drive, or they think so, there's the races. And some of them have a cup of water and go right back to the end of the line. I don't say anything. I give them the *blue* cup. It's lucky. It isn't. But it's blue."`],
        [`Did you ever get in?`, `"I had the letter come. It was two winters back. 'Your hearing is on Tuesday.' I'd the kettle on, and there was a man with two little girls coming along by the wall. And I thought, I'll go when I've done these."`],
      ],
      bye: [`(Take the blue cup.)`, `(Leave a button on the wheel hub.)`],
    },
    { // a woman of sixty-one, leaning by the Ring road, who sells the wall
      open: `"That's a genuine bit of the wall," says the old woman, and she puts it into your hand. It's a lump of grey. "It's a Toll. There's some who want to spit on it. I had a man take his home and shout at it. It's done wonders for him."`,
      after: `She picks up her chisel, looks both ways, and puts it down again. "It'll keep," she says.`,
      back: `"I'm through to the metal!" she says. "I'll be in the captain's *bath* by the time I'm ninety."`,
      asks: [
        [`Don't they stop you?`, `"There's a lad up there who looks down, and I look up. He drops me a biscuit. It's five storeys, and it's twelve foot thick, and I've got a chisel. He told me that I was the only thing on that wall that's getting anywhere."`],
        [`What's on the other side of it, here?`, `"It's a lot of people who're frightened of us. I've got a sister in there. She's *lovely*. She said, 'What are they like?' I said, 'Who?' She said, 'The people outside.' And I'd got my coat on, I was sitting in her kitchen."`],
        [`How far does it go?`, `"All the way round. It's half a day if you keep your hand on it. North's the towers and the racing. You go south and it's the river, and the docks. I walked it when I was a girl, to find the end. That was how I found out about circles."`],
      ],
      bye: [`(Keep the bit of wall.)`, `Save me a place in the bath.`],
    },
  ],
});
