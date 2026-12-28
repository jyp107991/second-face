import { ALL, ANY, DEAD, F, NOT, WARM, place } from './lib';

/** Shale's townsfolk: two pumps, a saloon, a flag that was a sheet once. */

const SHERIFF = NOT(F('ks_ada')), PIKE = NOT(DEAD('npc_sh_04')), DEPUTY = ALL(NOT(DEAD('npc_sh_02')), NOT(F('jonah_death')));
const RUNS = ANY(F('dw_restored'), F('dw_freed')), TITHE = NOT(F('tribute_resolved'));

export const SHALE = place('shale', {
  settler: [
    { // a woman of thirty-five, at the pump
      open: `"The back of the line's behind me." She says it kindly. "I'm not being rude. It's only that if you stand there I'll have to say something, and then it goes on all evening."`,
      after: `"I'm listening. I'm looking at the pump, but I'm listening."`,
      back: `"Still here," she says. "So's the line. It's got the same people in it."`,
      asks: [
        { if: NOT(RUNS), q: `When does it run?`, a: `"Six, eleven, four and nine, for as long as it feels like. It's two Tolls the measure. Come late and you get the bottom of the tank, and the bottom of the tank has been places."` },
        [`Is it all right to drink?`, `"Out of the pump, yes. The east street's on the old cistern, and that's gone green. My sister's over there. She boils it, and she lets it stand, and then she tries it on her husband."`],
        { if: NOT(RUNS), q: `Where does it come from?`, a: `"Up. If you want more than that you'll need Dov, and an afternoon. There's a station at Dry Wells, a day east, where the pipe comes out of the ground. Nobody goes. There's a rifle there that doesn't like it."` },
      ],
      bye: [`I'll go to the back.`, `I'll leave you your place.`],
      when: [{ if: RUNS, text: `"It ran all night." There is no line. She is standing where she always stands in it. "I got up three times to look. I've come down here every day for nine years, and this morning I didn't need to, and I'd got my boots on before I knew."`, then: `"I've come down to keep it company," she says. The pump's going by itself, and there isn't a soul waiting. "There's eleven of us used to stand here. We've none of us said good morning since. We've had no *reason* to."` }],
    },
    { // a man of twenty-seven, militia
      open: `"Number seven." It is a rifle, and he is holding it as you'd hold somebody else's baby. "It doesn't shoot. The Corporal says that nobody but us knows that, so I'm to look as if it does. How's this?"`,
      after: `He does the face again. It has got worse. "Better?"`,
      back: `"It's my day without," he says, and shows you his hands. "Eleven of us and nine rifles. You'd think that you'd enjoy the day off."`,
      asks: [
        [`Are you a good shot?`, `"With number seven? I've never missed." He is very proud of that one. You are not the first person to be told it today.`],
        { if: TITHE, q: `Who are you expecting?`, a: `"The Dogs. They're under the old highway, a day west. Twice a year they come with a truck and we give them forty measures, and nobody's hurt. You get used to it. That's what my mum can't forgive, that you get used to it."` },
        { if: SHERIFF, q: `Would they take me?`, a: `"Ask Corporal Lind, up at the sheriff's office. There's no pay, but there's an armband. My mum's sewn mine on. I'd lost two."` },
      ],
      bye: [`Very frightening. Well done.`, `Keep it pointed at the floor.`],
      when: [
        { if: F('tribute_outcome', 'fought'), text: `"I stood there with number seven, and I pointed it. At a man with a real one." He laughs, and it isn't steady. "Nobody's ever going to know but me and you and the Corporal. And she's told everybody."` },
        { if: F('militia_drilled'), text: `"It goes off!" says the man with number seven. "They've had it to bits and it goes off. I hit a bucket. It was next to the thing I was aiming at, but it was a long way away, and it was a bucket."` },
      ],
    },
    { // a man of thirty, a bricklayer of a sort
      open: `"Don't lean on that. I've only just talked it into standing up." Mud to the elbows. "I take the bricks from the empty houses to mend the full ones. It works very well until you think about it."`,
      after: `"Hold that. No, just there, with the flat of your hand." You are part of a wall. "What was it?"`,
      back: `"It came down," he says. "Not that one. That one's fine. The one behind it, out of sympathy."`,
      asks: [
        [`Why are so many of them empty?`, `"Fever, one year. Then water, every year. They go off up the toll road to look for something better, and they never write. So either it's very good, or it isn't."`],
        { if: SHERIFF, q: `Could somebody just move in?`, a: `"If they brought a door. We've been burning the doors. Tell the sheriff first, so that she can write you down; she'd sooner have a person in one than a draught."` },
        [`Is it any good, mud?`, `"It keeps the heat out till four, and then it gives you all of it back at bedtime. It won't stop a bullet. I get asked that more than I used to."`],
      ],
      bye: [`I'll not lean on anything.`, `Can I take my hand away now?`],
      when: [{ if: WARM('shale', 25), text: `"Lean on it! Go on, you can lean on that one." He slaps it, and some of it comes off. "They said it was you coming, and I thought, there's somebody who'll be stopping in town. I've done you a corner."` }],
    },
    { // a woman of twenty-eight, whose sheet it was
      open: `"You're looking at the flag. Everybody does. It's my sheet," she says. "The sheriff wanted something white, and I'd a double bed and nobody in the other half. I've been sorry every cold night since."`,
      after: `"I'm only out here to see that they've not left it up in the wind. Go on."`,
      back: `"Hear that? That's the hem going." She has her head on one side. "I did that hem."`,
      asks: [
        [`What does the town want with a flag?`, `"It's for the wagons. There's a lot of places out there that are only walls now, and from the road they look just like us. It's to say that somebody's in."`],
        [`Where do people sleep here, if they've no bed?`, `"Mags has a room at the Dry Well, ten a night, and there's a bolt on the door. The Choir's got cots by the west wall for the sick, and they'll stretch it to the tired. Or there's my floor. It's cold. It's short of a sheet."`],
        [`Couldn't you ask for it back?`, `"I did ask. It's got a hole through it now, off some Dog with nothing to do. I was told that it looks more like a flag. I said that it looks less like a sheet."`],
      ],
      bye: [`It's a good flag.`, `I hope that somebody finds you a blanket.`],
    },
    { // a boy of twelve
      open: `"Do you want to see where the bullet went in? It's one Toll." He studies your face. "It's half. It's free, but you've got to say 'ooh'."`,
      after: `"I've got a scab as well, but you'd have to pay for that."`,
      back: `"I've got something new. It's a tooth," says the boy. "It's not mine. I'm not saying whose."`,
      asks: [
        [`Go on, then. Ooh.`, `He takes you by the sleeve to the pump, and puts a finger in it up to the knuckle. "It fits just me. It's from before I was born. Pardo says that it was raiders, and Dov says that it was Pardo."`],
        { if: DEPUTY, q: `What'll you do when you're big?`, a: `"Deputy. You get the badge, and you go up the tower. Jonah let me hold it. He's read every single thing in the town. There isn't any more, he's had to go back to the beginning."` },
        [`What do you do for fun here?`, `"Old Hollis. He sits by the door of the Dry Well. If somebody's bought him a drink he tells you about boards as high as a house, with people's faces on, and he does the voices."`],
      ],
      bye: [`Ooh. From here.`, `That was worth half a Toll.`],
    },
    { // a boy of thirteen
      open: `"Message? It's a cup of water for this side of the street and two for the other. I don't read them." He draws himself up. "And I don't say if they cried."`,
      after: `"I can stand still. I'm just not used to it. Is it a message?"`,
      back: `"There's nothing for you," he says. "I'd have run."`,
      asks: [
        { if: SHERIFF, q: `Who sends the most?`, a: `"The Corporal, to the sheriff. Then there's the sheriff, back to the Corporal, and it's always 'No.' I've told them that I could just remember it."` },
        [`What if it's going further than the street?`, `"That's Ruth. The caravan post, down by the east gate. It goes with the next wagon. She'll want to know that it's a real person that you're writing to. You'd be surprised."`],
        [`What do you do with all the water?`, `"It's for my nan. She says that she's not thirsty." He looks at his feet, which want to be off. "She's been not thirsty since the spring."`],
      ],
      bye: [`No message. Run anyway.`, `Go on. Your nan'll be waiting.`],
    },
    { // a man of thirty-one, out in the evening
      open: `"I'm not drunk," he says. "I've had the one. I'm just taking it round the town."`,
      after: `"I'd ask you to walk with me, but I'm only going in a circle. What is it?"`,
      back: `"Round again. The pumps, the post, the sheriff's lamp. Four times does it, as a rule, and then I can sleep."`,
      asks: [
        [`What's it like in there?`, `"Warm. Your first one's on the house. It's brown; don't ask. There's a table with a game on it, and you want to sit where you can see everybody's hands. I lost my hat in there of an evening and bought it back at breakfast."`],
        [`What do people talk about?`, `"The water. Then the Dogs. Then it goes quiet for a bit, and then somebody'll say that the guild's man was civil to them, and we're all frightened for the rest of the night."`],
        [`Haven't you got a home to go to?`, `"I've got one with four rooms in it. There were five of us, before the fever. It's not that it's quiet. It's that you can hear which ones are empty."`],
      ],
      bye: [`Mind the step.`, `One more time round, then.`],
    },
  ],
  labourer: [
    { // a woman of twenty-nine, on crates
      open: `"Don't help! If you help, he'll say that it took two of us, and he'll halve it." She gets a knee under the crate. "Thirty-one. Talk if you like. Don't say any numbers."`,
      after: `"Thirty-two. Go on. Not a number, mind."`,
      back: `"Forty," she says. "Or it's thirty-nine. You did that. You walked over here with your face, and you did that."`,
      asks: [
        { if: PIKE, q: `Who's paying you?`, a: `"Pike, by the crate. And then it's two Tolls for a drink, and he sells that as well. I sat down once and worked it out. I've been carrying crates for him since the winter, and I've bought myself a cup."` },
        [`What's in them?`, `"It says on the side. And then you're told that what it says on the side is for the road, and never mind what's in it. So I couldn't tell you. It weighs the same as what it says."`],
        [`Is there other work going?`, `"There's the board by the pump, if you don't mind who you work for. There's Dov, if you don't mind heights. And there's walking next to a wagon, if you'd like to be somewhere else by the end of it. Ask Ruth."`],
      ],
      bye: [`I wasn't going to help.`, `Thirty-three. Sorry.`],
    },
  ],
  trader: [
    { // a woman of thirty-three, with her stock impounded
      open: `"I'd sell you something, but it's on a wagon, and the wagon's at Tollhouse 9 having its papers looked at." She opens her hands. "So I'm in conversation, this week. It's not moving."`,
      after: `"Ask away. It's all the trade I've had."`,
      back: `"Still at Tollhouse 9," she says. "They've found something. I knew that they'd find something. I packed it myself, and there was nothing in there to find."`,
      asks: [
        [`What are they looking for?`, `"Whatever there's a fee for. They had my pots for four days, once, because I'd put down 'pots'. It ought to have been 'vessels'. There's a rate for vessels."`],
        [`Who's buying in this town?`, `"Mags, if it's wet. Yusra, over on the east side, for wire and old works; she won't ask where you got it. And Pike will buy seed. Any seed, any price. It's the only time that you'll ever see him want something."`],
        [`What sells best?`, `"Lamps. Anything that was very nearly medicine. And lids. You can ask half as much again for a thing if it's got its lid."`],
      ],
      bye: [`I hope that your pots come home.`, `Thank you. What do I owe you?`],
    },
    { // a woman of twenty-seven, who buys Knock's wool
      open: `"You're from the salt cut. From Knock." She's pleased with herself. "It was how you looked at that pump. People from Knock always look round for somebody to say thank you to."`,
      after: `"It's Dov that you want to thank, by the way. He'll hate it. What else?"`,
      back: `"Did you thank somebody?" says the wool buyer. "You've got the look of a person who's thanked somebody and been told to get out of the light."`,
      asks: [
        [`You've been to Knock?`, `"Twice, for the wool. An old lady gave me soup and stood there to see that I ate it. They say that it was her house the guild burned." She stops. "I had two bowls. I'd like you to know that I've stopped selling to the guild."`],
        [`What's our wool worth up here?`, `"Mags puts it over the bar every spring. By the time that it's gone over the glass it's three times the money, and they've given it a different name. If you should meet whoever's wearing it, feel the cuffs for me."`],
        [`Where do you go from here?`, `"Ninebridge, when there's enough of us going. It's a whole town, up on a bridge, with a scale at each end, and they'll charge you for setting foot on it. You want to know what you came for before you go up."`],
      ],
      bye: [`Thank you. Sorry. I heard it as well.`, `I'll remember about the soup.`],
    },
  ],
  pilgrim: [
    { // a woman of twenty-seven, at the Choir's washing line
      open: `"Mind the line. It's clean, and every inch of it has been round somebody." She has pegs in her mouth, and she says it round them. "Is it a hurt, or is it a question?"`,
      after: `"Hold these." You have been given a handful of wet pegs. "Now, then."`,
      back: `"Hold your arms out. Both. I've a sheet to fold," she says, "and you're the right height, and you're here."`,
      asks: [
        [`What does it cost, to be mended?`, `"Nothing. People can't bear it, they'd sooner pay. We had a man come back a month later to leave us a boot. He'd thought about it, he said. He'd only the one that he could spare."`],
        [`How did you come to it?`, `"I came in with a bad foot, four years ago. Nobody's asked me to leave, and nobody's asked me to sing. I do sing. It's since been mentioned that I needn't."`],
        [`What do you see most of?`, `"Lungs. Feet. What's left when somebody's argued with a Dog. And falls. There's a tower by the pump house that's got half its rungs, and there isn't a soul in this town that can leave it alone."`],
      ],
      bye: [`A question. It'll keep.`, `Have your pegs back.`],
      when: [{ if: F('tribute_outcome', 'fought'), text: `"We ran out of line," she says. It goes right round the tent, twice, and there isn't any gap in it. "After the street. Ours and theirs, all pegged out together. You can't tell, when it's washed. I did look."` }],
    },
    { // a woman of thirty-five, at the Choir's pot
      open: `"The soup's for whoever." She looks at you over the ladle. "You look like whoever. Sit down, before it finds out what's in it."`,
      after: `"I can stir and talk. I can't stir and be stared at. What did you want to know?"`,
      back: `"There's a second bowl. It's the same as the first," she says. "I'm only telling you so that you don't get your hopes up."`,
      asks: [
        [`What is in it?`, `"Barley, and a turnip that laid down its life. If there's fruit down from the orchard then that goes in, and it's as sour as a judge, and we all say, 'Mm, fruit.'"`],
        [`There's an orchard?`, `"North of here, on the lane. Black trees, all in rows, and a dozen with leaves on. Brother Anselm talks to them. I thought that he was soft in the head. Then I walked up there, and I saw a leaf."`],
        [`How do you get on with the guild?`, `"They've never said a word. Their factor goes the whole way round by the street sooner than walk past the pot. I think he's afraid that I'll give him some. I wave."`],
      ],
      bye: [`I've eaten. Honestly.`, `Mm. Fruit.`],
    },
  ],
  drifter: [
    { // a woman of fifty-three, passing through
      open: `"I'm only passing through," she says. She has a chair, a tin mug on a nail, and a bit of matting. "I've been passing through since the spring before last."`,
      after: `"Mind the matting. What was it?"`,
      back: `"That's me packed. Look at that." It is a very small bundle, and she has sat down on it. "I'll be off, as soon as it's light."`,
      asks: [
        [`Where were you going?`, `"Meridian. They say that there's a line you stand in, and at the end of it something looks at your face. I got as far as here, and I thought, what if it looks, and it says no? So I'm having a rest."`],
        [`Where do you sleep?`, `"In among the wagons, when Ruth's not looking. She's very good at not looking. If it's cold there's the Choir, but you've to be ill for the Choir." She gives you a cough. It's a good one.`],
        [`What do they call you?`, `"Danso. It was on the door of the house that my gran was found in, and she was two, and there was nobody else in it to ask. You'll find that it's like that all over. You go by whoever fed you, love. It's got nothing to do with your face."`],
        [`What's out to the east?`, `"Dry Wells. That's a fence, and a door in the ground. Then a lot of windpumps that don't, and then glass, they say, for days, and you go blind if you look at it. You can see why a person might stop here."`],
      ],
      bye: [`Safe journey.`, `In the morning, then. When it's light.`],
      when: [{ if: WARM('shale', 25), text: `"They've got a story about you in the saloon. You're taller in it," says the woman on the bundle. "I told them that I knew you. I hope that you don't mind. I got a drink for it."` }],
    },
    { // a woman of nineteen, waiting for a cart, evenings
      open: `"I'm waiting for somebody." She looks you up and down. "You're not him. You're all right, though. You can stand there."`,
      after: `"If you see a cart, you say. Go on."`,
      back: `"No cart." She says it before you can. "Don't make that face. It's a long road."`,
      asks: [
        [`Who is he?`, `"He's a man with a cart, and he said a week. It's got my good boots in it. So either he's coming back, or he's wearing them."`],
        [`Where's he going to take you?`, `"Four Ways, where the trains are. You get on one there, and you get off where nobody knew your dad. That's the whole plan. I've had worse, and I've had them for longer."`],
        [`Have you eaten?`, `"Nell puts the scrapings out on the back step, last thing. She says that they're for the dog." She waits for you to work it out. "There isn't a dog."`],
      ],
      bye: [`I'll keep an eye out for a cart.`, `I hope he's got small feet.`],
    },
  ],
});
