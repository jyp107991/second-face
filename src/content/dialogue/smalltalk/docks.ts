import { ALL, ANY, F, NOT, WARM, place } from './lib';

/** Carrick, Meridian's docks: the Stand and the quay, the freight shed, the fish stairs, the Hulls, the Boxes, the Bond. */

const TARP = NOT(F('dk_crane')), WON = F('dk_black', 'won'), LOST = F('dk_black', 'broken');
const CALLED = ANY(WON, F('dk_crane', 'gang'), F('dk_crane', 'bond')); // Gang Nine stands on the line again
const STAKED = NOT(F('dk_hulls')), GONE = ANY(F('dk_hulls', 'cleared'), F('dk_hulls', 'sold')), SAFE = ANY(F('dk_hulls', 'crewed'), F('dk_hulls', 'moved'));
const ROPE = NOT(F('dk_cradle', 'cut'));

export const DOCKS = place('md_docks', {
  trader: [
    { // a man of twenty-five, on the Stand, who hires out shoulders
      open: `"Shoulders!" says the young man. "Get your shoulders here!" He has a rail of padded jackets. "You're on that line at dawn, and he walks along it, and he's got about a second for you. You want to be a *big* second. It's a button, and it's two for the chest."`,
      after: `He looks you up and down with his head on one side. "You'd be a forty with that stood up straight," he says. "What is it?"`,
      back: `"I'd a man picked for Five's gang in one of mine," he says. "He couldn't lift it. He was all jacket. They'd to send him home, and he came and *shouted* at me."`,
      asks: [
        [`How does the line work?`, `"You stand on the white paint. The gang-master comes by, and he taps you or he doesn't. A day's eight in tallies, and you change it at the window. There's three hundred come, of a morning, and there's work for a hundred and twenty. So it's all in the *shoulders*."`],
        [`Doesn't he know they're padded?`, `"Platt? He's hired one off me. It was years back, when he was on the line himself. He puts his hand on somebody's arm, sometimes, and it goes *in*. And he looks over here. And he taps him anyway, if he's got kids."`],
        [`Is it a good trade?`, `"It was my dad's. He was five foot one. He'd got eleven of us, and he made himself a jacket out of a mattress; and he went down there, and he got tapped. He carried copper for nine years. He was that shape by the *end*."`],
      ],
      bye: [`(Stand up straighter.)`, `A forty will do.`],
    },
    { // a woman of forty-one, on the Stand, with hot potatoes
      open: `"It's not for eating," says the woman, when you look at the potato. "Well. It is, but not *yet*. It goes in your left pocket till they've called; and then if they've not called you, you eat it. It's so that you've got something."`,
      after: `She has a brazier made out of a bucket, and she turns them over with her bare fingers. "They've gone past hurting," she says. "Go on."`,
      back: `"I'd none come back uneaten yesterday," she tells you. She rakes at the coals. "I like it best if they come running by, and they *throw* me it."`,
      asks: [
        [`Where can I get a proper meal?`, `"Espe's, it's the box with its end cut out. It's soup. It's a good one. Next door she's got a bunk, for twenty, and you'll be warm as a pie, with the stove through the wall. She'll tell you to pay first. She's soft as butter, only don't you say that I said so."`],
        { if: NOT(CALLED), q: `Who's not being called?`, a: `"There's Gang Nine. There's been nobody called from Nine since the crane dropped that box, and that's eight families. They come down, still, they stand there. I've been giving them two. And they say, 'What's the other one for?' I say, 'It's for the *other pocket*.'"` },
        { if: WON, q: `How is it since the line stood?`, a: `"They walked back on as if they'd bought the place. All of them. I'd Nine come by, and every one of them threw me a potato. I was hit in the *eye*. I've had it bandaged, and I've been so happy that it hurts."` },
        [`Do they grow round here?`, `"They're Openfield's. They come down on the wagon, and there's a cross man with it who tells me how to cook them. I've been doing it since I was eight! He got quite upset. He said, 'You put them in *pockets*?'"`],
      ],
      bye: [`One for the left pocket.`, `(Eat it now.)`],
    },
    { // a man of twenty-seven, on the Stand, who buys tallies
      open: `"I'll give you seven for that," says the man with the cash tin; and then he sees that you haven't got a tally. "Sorry. It's habit. It's eight at the window, but the window's Friday. I'm *now*. I'm seven, and I'm now."`,
      after: `"They all call me something," he says. "I don't mind it. There's one that I quite like. What did you want?"`,
      back: `"I gave a man eight," he says, very low. "It was a little girl's birthday. It's got *out*. There's a queue."`,
      asks: [
        [`Isn't that robbing them?`, `"It's a Toll!" He shuts the tin. "My uncle did it at six. I came in at seven, and I thought that they'd carry me round on their shoulders. I've been spat on by a man while I was counting it into his hand. He said, 'Thank you.' He *said* it, and he spat."`],
        [`Why not pay them every day at the window?`, `"I did go and ask. There's a clerk up there, and he told me that it'd be sixty Tolls a week more in candles. Dahl keeps the port as it's written, and it's been written 'Friday' since before the Burn. So it's two hundred families who've got to eat on a *Monday*."`],
        [`Do you make a living?`, `"I'd be a rich man if I could say no. There's a widow, she brings me a button. It's got a number scratched on it. She thinks that I don't know. I've had it off her nine times, and I go round after dark, and I drop it back in her yard."`],
      ],
      bye: [`I'll wait for Friday.`, `Watch out for the queue.`],
    },
    { // a man of twenty-one, on the quay, who letters the crates
      open: `"Does that look right to you?" says the young man with the brush. It's a crate as big as a house, and he's done it very beautifully. It says FRAGLIE. "I've done four hundred of them," he says. "Somebody's just *laughed*."`,
      after: `He's got white paint on his nose. He is looking at the crate with a terrible doubt. "Ask me something," he says. "Nothing with an E in it."`,
      back: `"They're all saying it now," he says. "The whole quay. 'Mind out, it's fraglie!' There's one come in from *Two-Twelve* like it. I think it's just how it's spelled."`,
      asks: [
        [`Can't you ask somebody?`, `"I asked the gang, and there was a vote. There's one of them reads, and he's got a cold. I didn't like to go to the Customs House. They've got it all in *books* up there. I'd be stood in front of that Dahl with my brush, and she'd just look at me until I was spelled wrong too."`],
        [`What's in it?`, `"They don't tell me. I do FRAGLIE, and I do THIS WAY UP. There's a lot of the Bond's come out with nothing on but a number, and I've offered. I said that I'd do them a nice border. The man said, 'It's better if nobody wonders.' Well, *now* I do."`],
        [`Do you like the work?`, `"I started on boats. I did the names; it was only two boats, but I did them both in gold. There's nobody ever sinks on purpose with their name done nicely." He dips the brush. "You could come in on a crate," he says, "and I'd have been the first thing that anybody'd *read*."`],
      ],
      bye: [`It's exactly right.`, `Swap the L and the I. Tell nobody.`],
    },
    { // a man of thirty-five, at the fish stairs, an auctioneer who can't stop
      open: `"Mullet-and-what-am-I-bid-one-one-*two*-two-and-a-half-the-lady-with-the-bucket," says the man on the fish stairs, and he hits a box with a mallet. "Sorry. You scratched your ear. That's yours, that'll be three."`,
      after: `"Going-once-what-can-I-do-for-you-going-twice," he says. He puts a hand flat on his own chest, and breathes. "Sorry. *What*?"`,
      back: `"I was asked a question at home," he says, "and I sold her the *table*."`,
      asks: [
        [`Can you do it slowly?`, `"I... can," he says. There's sweat come out on him. "I did it at my wedding. 'Do you take this woman.' And I'd got to stand there, and I could hear all of the gaps. I got through it. I said, 'I do.' And I hit the table. She's *still* got the lot number."`],
        [`Where's the fish from?`, `"It's Grigor's line, there, off the third step; and there's what comes on the tide boat from the Stilts. It's up on the flood, and it's gone by dinner. It's small. It's *alive*, mind. The river stopped ninety years ago, and nobody's told the mullet."`],
        [`Who buys it all?`, `"It's the cookshop, for heads, and it's a girl from the Crown who takes the biggest one, in a hat box. The rest's for anybody who's in work. You can tell how the line's been, from up here. If it's a bad morning then they all come at the *end*, and I drop my voice."`],
      ],
      bye: [`(Keep both hands by your sides.)`, `Going, going.`],
    },
  ],
  street: [
    { // a woman of thirty-two, on the Stand, of Gang Nine
      open: `"I'm Nine," says the woman on the end of the line, when she sees you looking. She's got her arms folded over nothing. "You can stand here if you want. It's not catching. He'll go right by the both of us."`,
      after: `She keeps her toes on the paint, right on it, as if somebody might measure. "What?" she says.`,
      back: `"I used to do the stairs at the Customs House," she says. "On my knees, for two buttons. I did them *badly*."`,
      asks: [
        { if: NOT(CALLED), q: `What did Nine do?`, a: `"There were five of us on when it ought to have been eight. A box came off Six, and it killed Dmytro. So they've put it on the board that it was us, and we're stood down for a season. They needed somebody to have done it. We were already *there*."` },
        { if: CALLED, q: `What's it like to be back?`, a: `"It *hurts*. I'd gone soft. I couldn't get my arms up to do my hair, on the first night, and my boy did it for me, and I looked like a haystack." She rolls her shoulders. "It's eight of us on. *Eight*. There's one who only looks. I'd forgotten what it was to have somebody looking."` },
        { if: NOT(ALL(CALLED, NOT(LOST))), q: `Why do you still come down?`, a: `"If you don't stand then you're not a docker. You're just some woman with a sore back. My mother stood here, and I was stood next to her, I was about that high. She used to say, 'Look at the crane. Don't you look at *him*. Let him look at you.'"` },
        { if: NOT(ALL(CALLED, NOT(LOST))), q: `How do you manage?`, a: `"There's five of us in a box that's down for four. There's Espe, who's always just made too much. And my boy came home with a coat. I didn't ask. That's what gets me. It's a good warm coat, and I went, 'Oh, that's nice,' and I never *asked*."` },
      ],
      bye: [`(Stand with her, till he's gone by.)`, `Look at the crane.`],
      when: [{ if: ALL(CALLED, NOT(LOST)), text: `"I'm Nine!" says the woman at the end of the line, to nobody, to the whole quay. She's got both hands over her mouth. "He stopped. He tapped me on the shoulder. He said, 'Eight on.'" She looks at her shoulder as if it might have left a mark. "I've got to go and lift *copper*," she says, and she runs.`, then: `"Eight on," she says to you, as if it were good morning. She's got a hook through her belt, and her hair's all over the place. "I had a crate of lamps, today. I put it down like it was a *baby*. And the one who only looks gave me a nod."`, after: `"I'm on in five minutes," she says; and she says it again, only so as to hear it. "I'm *on* in five minutes. What is it?"` }, { if: LOST, text: `There's a gap at the end of the line. The woman who stands there is sitting down on a bollard, a yard behind it, with a bandage round her head. "They came through us with sticks," she says. "I was holding on to Connie's belt. I had it in my hand *afterwards*." She looks at the paint. "I'll stand tomorrow," she says.`, then: `She's standing. She's got the toe of one boot on the paint, and the bandage is off. "He went by me," she says. "I looked at the crane. I never looked at *him*." She breathes out. "That's one day," she says.` }],
    },
    { // a woman of twenty-nine, on the quay, who isn't whistling
      open: `The woman's whistling, two notes up and one down; and she sees you, and stops with her lips still in the shape of it. "That's not anything," she says. "It's just a *tune*." A lamp that was moving, away under the dead crane, has stopped as well.`,
      after: `She does a bit of another one, at random, to show that she does. It isn't good. "I'm very musical," she says.`,
      back: `"It's you, it's fine," she says, and she whistles something short. The lamp goes on again. "I've got you down as a bit of the wall."`,
      asks: [
        { if: ROPE, q: `How would somebody get over the river, at night?`, a: `"Papers. There's an hour's walk, round to the gate." She waits. She's got her head turned towards the dead crane at the north end, and its arm that sticks out over nothing. "I *love* that crane," she says. "I do like to look at it, after ten. There's an old man there who likes it as well. He's five a head."` },
        { if: NOT(ROPE), q: `What are you listening for?`, a: `"There's nothing to listen for. They cut the rope." She tries two notes up, and she can't seem to find the one that comes down. "I'm out of a job," she says. "I only know the *four tunes*. I don't know what they're like if they don't mean anything."` },
        [`What do you do in the day?`, `"I clean the lamps. It's the guild who pays me. There's forty-one of them, all along the edge, and it's up to me which ones I get round to. You'd be surprised how often it's the *same* three that go out."`],
        [`Aren't you afraid of being caught?`, `"I've got a story. I'm sweet on one of the guards. I had to be a bit sweet on him, to go with it." She pulls her sleeves down over her hands. "He brought me a bun," she says. "He's got a cousin who went over by the rope. He never *said* anything. He just told me that he'd a cousin."`],
      ],
      bye: [`(Whistle something else.)`, `I'm a bit of the wall.`],
    },
    { // a woman of twenty-three, in the Boxes, who runs the bath
      open: `"You're after Big Tam," says the young woman, about the bath, "and I *wouldn't*." It's half an oil drum with a sheet round it. She has a list. "It's one lot of water. It goes on at six, clean. There's twenty-two get in it. I can do you Friday, near the top."`,
      after: `She gives the water a stir with a stick, and she takes a look at the stick. "Quick, then," she says.`,
      back: `"You've moved up," she says. "Number nine's got married. She's gone and got herself a box with a *tap*."`,
      asks: [
        [`Who gets to go first?`, `"It's babies. And then it's whoever's got a court, or a funeral, or a boy. You've to say which. There was a girl put down 'boy' four weeks running, and we'd not seen one; and I said, 'What's he like?' And she said, 'I just like it when it's *clear*.' I've left her on."`],
        [`Where does the water come from?`, `"There's the column that they use for the engine. It takes sixty barrels, and there's a lad on it who's a bit slow with the tap. There's a bit goes on the ground. If you've got a bucket about, that isn't stealing. That's *tidying*."`],
        [`What's it like living in a box?`, `"It rings. You hear the rain, and you hear next door turn over. It's boiling, and then it's freezing. But I've a door that shuts, and I painted it. There was four of us, in one room, up in the Stacks, and you'd got to go down thirty floors to have a *cry*."`],
      ],
      bye: [`Friday. Near the top.`, `(Put yourself down as "funeral".)`],
    },
    { // a woman of sixty-two, in the Boxes, who lives in PIANOS
      open: `"I'm in Pianos," says the old woman. She jerks her head at the box behind her, and it's there, on the end, in faded paint: PIANOS, THIS WAY UP. "She's in Tinned Pears, and he's in Machine Parts. It does shape you. I took up *singing*."`,
      after: `She hums a bit of something, and her box hums it back to her, a tone lower. "Don't mind us," she says.`,
      back: `"There's a new family in Fireworks," she says. "I took them round a cake. You should *hear* them."`,
      asks: [
        [`Who's Tinned Pears?`, `"She's a widow. She's sweet, and she keeps very well. She's had eyes for Machine Parts since the winter. He comes in off the night gang, and he takes his boots off out on the step so as not to wake her. And she's lying there, awake, listening to him take his *boots* off."`],
        [`Was there ever a piano in it?`, `"There was one leg. It was right up in the corner. It'd got a little brass wheel on. I've got it by the bed. I lie there and I think, there's one of them, somewhere, in some lovely room, on three legs and a *book*."`],
        [`Is it safe, down here?`, `"There's nobody steals from you, for there's nobody hasn't seen what you've got. It's the lights that I mind. That yard, there, it's never dark. My sister was in this end one, and she'd not had a night's sleep in six years. She went to go and live down a *mine*."`],
      ],
      bye: [`(Knock on the box. Listen.)`, `Give my love to Machine Parts.`],
    },
  ],
  labourer: [
    { // a man of twenty-seven, by the Stand's fire, who worked the night the box fell
      open: `"Don't sit there," says the man by the fire. There's a crate, with a tin mug on it, set a bit apart from the others. He looks at the mug. "You can sit on *this* one," he says. "It's only that that one's Dmytro's."`,
      after: `He puts another bit of crate on the fire. He's got a burn on his hand that he's not looked at. "Say it," he says. "I'm all right."`,
      back: `"Somebody filled it," he says. The mug has got tea in it, and a skin on the tea. "I don't know who. It's been there since this morning, and nobody's said a word."`,
      asks: [
        [`Who was Dmytro?`, `"He was our hooker-on. He put the hooks on, and he'd say 'lift'. He sang. He'd got a bad voice, and he'd got a wife, Oksana, she's at the fish stairs; and a little girl with a chest. He knew those hooks like you know your own *teeth*. They've put it on the board that he didn't."`],
        [`What happened that night?`, `"It was a heavy one. It went up, and it stopped, and then it went up *again*. I'd got my back to it, I was lighting this fire. I heard him say, 'That's not...' And that's all he said. I've been trying to finish it for him. I lie there. 'That's not *what*?'"`],
        { if: TARP, q: `Why is he still under that tarp?`, a: `"It's because there's a paper wants signing. He's the Bond's, or he's the guild's. They're arguing over who's to *pay*. So we go round him. You'll see a gang coming along at a run, with a ton on, and it'll go round him. There's nobody ever gave the order."` },
      ],
      bye: [`(Sit on the other one.)`, `He sounds like somebody worth a crate.`],
      when: [
        { if: F('dk_crane', 'bond'), text: `There's a crate by the fire with a tin mug on it, set apart. The man next to it is looking into the mug. "He'd a key," he says. "He'd cut it himself. They were paying him. It was for the kid's chest." He fills it up. "I'd have *lent* it him," he says. "The stupid man. He never said."`, then: `"I keep on filling it," he says. "It's a waste of tea. He'd be the first to say so." He tips it out on the stones, and he fills it up again. "I went round there," he says. "The little one was *singing*. She's got his voice, poor kid."` },
        { if: ANY(WON, F('dk_crane', 'gang')), text: `The man by the fire is singing, very badly, under his breath. There's a crate next to his with a tin mug on it. "It's one of Dmytro's," he says. "They've paid his wife. They've got that *word* off the board." He moves the mug along an inch. "You can sit there," he says. "He'd shove up."` },
      ],
    },
    { // a man of twenty-four, who wants to drive a crane
      open: `"Slew left. *Slew*," says the young man. He's got two spoons stuck in a box, for levers, and he's looking up at nothing. There's a boot on a string, going round very slowly at the end of a plank. "And down. And *down*." The boot lands on a mark. "I've never dropped it," he says.`,
      after: `He takes his hands off the spoons, one and then the other, and he looks to see that nothing moves. "Right," he says. "She's safe. What?"`,
      back: `"I did it with my eyes shut," he says. "I did it with an *egg*."`,
      asks: [
        [`Who taught you?`, `"I watch Connie. She's on Two. She's been twenty-two years up there. She never jerks. I asked her what the trick was, and she said, 'Two lifts what you give her.' I went home, and I thought about that so hard I'd to lie down."`],
        [`Would they give you a crane?`, `"You've got to have someone die." He goes red. "I mean that they don't *leave*. There's three that work. I'm on hooks. I'm on hooks, and I look up, and I can see right in at the bottom of the cab, and there's her boots, on the pedals. They're ever so *small*."`],
        [`Isn't it dangerous?`, `"It's the bottom that's dangerous. It's not the top." He doesn't look at the place on the quay where Six stands. "She's got a thing in her," he says, "that won't let her lift more than she ought to. She'll just stop. So I don't know how that box got up there. She'd have *stopped*."`],
      ],
      bye: [`Slew right.`, `(Watch the boot land.)`],
    },
    { // a woman of thirty-eight, on the freight platform, who waters the engine
      open: `"She takes sixty," says the woman with the hose. "And she'd have more, if I let her. There's a man who comes and says, 'That's enough.' And he goes away; and she looks at me with that big *lamp*." The engine lets out a long breath, all over both of you.`,
      after: `She hits the side of the tank with her knuckles, low, and then higher, till it stops ringing. "There," she says. "I've got till she burps."`,
      back: `"I've had a warning," she says. "It's gone up on the board. 'Overfeeding.' I ask you! She's working *nights*."`,
      asks: [
        [`Is that Sixty?`, `"That's her. She's what brings the coach in, and then they turn her round. She's from before the Burn. I've been told that it's a boiler, and a fire, and that it's all just pipes. You come and tell me that at five in the morning, when it's just the two of us and she's *ticking*."`],
        [`Where does she go from here?`, `"It's West Halt, and Four Ways, and the Yard, and there's a coach goes on up to the hills. It's twenty-five a leg. I've never been. I get her full and I give her a slap, and she goes round that bend. I'm the last thing that she sees of the city. I always put a clean apron on."`],
        [`There are people short of water, here.`, `"Do you think I don't know that? There's a girl comes from the Boxes with a bucket. And I've got this bad *wrist*." She lets the hose go, off to one side, for about as long as it takes to fill one. "It just does that," she says.`],
      ],
      bye: [`(Pat the engine.)`, `Mind that wrist.`],
    },
    { // a woman of forty-two, on the freight platform, who guesses what's in the cars
      open: `"Harps," says the woman on the platform. There's a sealed car going by at a walk, and the man beside her's got his hand out for a button. "You can hear it on the points. It's *harps*. I've been doing this for six years. He said soup."`,
      after: `She has got her ear right up to the next one. She shuts her eyes. "No, go on," she says. "I'm only listening with this side."`,
      back: `"It *was* harps," she says. "One of them came down the ramp with a wire sticking out, and it went *ping*. He's had to give me his hat."`,
      asks: [
        [`Do you ever find out?`, `"You're not meant to. It goes in the Bond with its seal on, and it comes out with its seal on, and nobody gets a look. So who's to say that it's not harps? I've got a whole city up there in my head that's just people with *harps*."`],
        [`What don't you like the sound of?`, `"There's some that doesn't make any. You'd think that there'd be a rattle. They go by, and it's like when somebody's stood behind a door." She pulls her shawl up. "I don't bet on those," she says. "I say 'pillows'. We both say pillows."`],
        [`What does the guild say about it?`, `"That it's none of ours. It's weighed, and it's paid on; or it's *not* weighed. There's a plate there, look, and there's a man who writes down what goes over it, and I've seen him write 'not weighed' till his pen ran out. He's a very sad man. He's in Machine Parts."`],
      ],
      bye: [`Pillows.`, `(Put a button on soup.)`],
    },
    { // a man of thirty-six, on the freight platform, who sweeps the empty cars
      open: `"Blue sand," says the man with the broom. He shows you the dustpan. "That's yesterday's. I do them when they come out empty. I don't ask what was in it. I just put it in a jar." There's a row of them, along the ledge, as far as the lamp.`,
      after: `He picks something out of the bristles, and smells it, and offers it to you to smell. "Cloves?" he says. "I'd have said cloves."`,
      back: `"I had a *feather*," he says. "It was that long, and it was green. I went home and told the kids that it was still in there. I said I'd shut the door quick."`,
      asks: [
        [`What's the best thing that you've swept up?`, `"There was a tooth, and it was gold, and I handed that in. I was sorry after. There was a marble. There was a button with an *anchor* on." He thinks. "There's a bit of paper that had 'Yes!' on it," he says. "It hadn't got anything else. I've got that one over the bed."`],
        [`And the worst?`, `"There was hair. It was all colours, done up in bundles. It'll have been for wigs, they like a wig up on the hill. There's people will sell it. I swept it, it wanted sweeping. I had a bath that night, and it wasn't my turn." He knocks the pan out. "I didn't put that in a jar," he says.`],
        [`Does she really bet you what's inside?`, `"Lia? I always say soup. I've won it twice. It's the look on her when it isn't harps. You couldn't buy that. I've known what was in half of them, I'd got the *sweepings* off the last one. You'll not tell her that?"`],
      ],
      bye: [`Definitely cloves.`, `I never saw the jars.`],
    },
    { // a woman of twenty-six, in the freight yard, who races barrows
      open: `"*Mind your backs!*" There's a barrow coming at you, with a young woman running behind it. She leans on it, and it goes round you on one wheel, and stops dead. Not a sack's moved. "Eleven seconds," she says. "That's from the shed. I'd have done ten, but for your *feet*."`,
      after: `She's got the barrow tipped up, and she's putting grease on the axle with her thumb. "Yep," she says.`,
      back: `"I did nine!" she says. "I'd no sacks on. I'd a *clerk*. He was only standing there, and I scooped him up."`,
      asks: [
        [`Who do you race?`, `"Everyone. There's Sprat, off the night gang, and he's got the legs, but he's got no *corners*. There's a lad from the Hulls. We do it on a Sunday, down the length of the quay and round Two and back, and it's always the last crate that has you. You feel it start to go. You've got to go *with* it."`],
        [`Don't they mind?`, `"I shift more than any two of them. So they've gone and put up a rule: 'No running.' I don't run. Both my feet are off the ground." She spins the wheel. It goes on, and on, without any noise. "That's not running," she says. "That's *being carried*."`],
        [`What'll you do when you're older?`, `"I'll have a bad back. They've all got one. My dad's at home, on a board, he can tell you when it's going to rain. He had this barrow. He said, 'Don't you ever let it get heavy.' I didn't get that, for years. I thought that he meant the *barrow*."`],
      ],
      bye: [`(Keep your feet in.)`, `Ten. You can do ten.`],
    },
    { // a boy of ten, in the Hulls, on watch
      open: `"Halt! What ship?" says a boy, from up on the rail. He has a tin pot on his head and half a telescope. The ship's lying in dry mud with a washing line on it. "I'm the *watch*. I've got to put you in the log."`,
      after: `He looks through his telescope, all along the riverbed, very slowly, from one end to the other. "Nothing to port," he reports. "You can speak."`,
      back: `"I've had you before," the boy says, looking it up. "'Tuesday. A person. *Friendly*.' I put a question mark."`,
      asks: [
        [`What are you watching for?`, `"The river. Somebody's got to. It was up to there, there's a line. If it came back in the night then everybody'd be asleep, and we'd all have left our things *out*. I get two hours. My gran used to do it, and she saw a puddle."`],
        [`What do you put in the log?`, `"'Wind, from the west. Washing. One cat. Mr Lars has shouted at his sail.' You've got to put it even if it's boring. There's a log for every day since we stopped. I looked up my birthday, and it only says, 'Rain. Boy.'"`],
        { if: STAKED, q: `What are those painted stakes?`, a: `"They're the enemy's." He says it from behind the telescope. "There's a lady comes with a drawing. She gave me a biscuit. I ate it, but I put it in the log. 'She's going to put a bridge here, *on us*.' It's quite a nice drawing. We're not in it."` },
      ],
      bye: [`(Report to the log: friendly.)`, `Nothing to starboard, either.`],
      when: [
        { if: SAFE, text: `"What *ship*?" yells the boy in the tin pot; and then he can't wait. "We're a ship! It's official! It's a vessel, with a crew, and I'm the crew!" He's got a new page open in his log, and there's only the one word on it, right across both sides. It says AFLOAT.` },
        { if: GONE, text: `There's a boy sat up on the rail. The pot's beside him. He's got the log shut on his knees. "It's going up the stairs in a box," he says. "Mum says that I can go on doing it, from there. I said, 'What of?'" He gets his telescope out, and he looks all along the river, just the same.` },
      ],
    },
    { // a girl of eighteen, in the Boxes, who writes home about flowers
      open: `"What are some flowers?" says the girl on the step. She's writing a letter, with her tongue out, and her hands are all over cuts. "I've done roses. I told my mam that I work in a flower shop. It's been five weeks, and I've run out of *flowers*."`,
      after: `She's sucking the end of the pencil. "It's got to be something that they'd have in," she says. "Sorry. What?"`,
      back: `"She's written back," she says. "She says, 'What do you do with the dead ones?' I looked at that for an *hour*."`,
      asks: [
        [`What do you really do?`, `"I'm on copper. I got tapped on my first day. I'd got shoulders on. It's eight in tallies, and I send home five; and I say that it's tips. She'd only worry. She'd come. She'd be stood there on that line next to me in her good *hat*."`],
        [`Where's home?`, `"It's a farm, out by Openfield. There's nothing there but beans. I used to lie in bed and look at the glow over the hill, and that was *here*. I thought, 'They're all up. They're all up, and they're doing something.' And it's a fence. It's just the lights on the Bond's fence."`],
        [`Would you go back?`, `"Not till I've got something to tell her." She turns her hands over. "I can lift a hundredweight," she says. "I got it up on my back, on Thursday, and there was a cheer. I'd have liked to write that. I put that we'd had some *lilies* come in."`],
      ],
      bye: [`Marigolds. Tell her about marigolds.`, `Tell her about Thursday.`],
    },
  ],
  fisher: [
    { // a man of twenty-five, on the fish stairs, with a fish he can't sell
      open: `"That one's not for sale," says the young man on the stairs. There's a bucket between his boots, and there's a mullet in the bucket, and it's looking at him. "I caught him on Monday. I went to knock him on the head; and he looked as if he'd just *thought* of something."`,
      after: `He sprinkles a bit of bread on top of the water. The fish comes up for it. "Look at that," he says softly. "Go on. He likes a voice."`,
      back: `"I'm calling him the Harbour Master," he says. "He's got her *mouth*."`,
      asks: [
        [`Is the fishing good here?`, `"It's the only wet bit there is. The tide comes up as far as that third step, and it brings what it brings. There was a river here you couldn't see across. You've got nine ships over there, sat in a field. And there's eleven of us on these stairs, with our elbows in one another."`],
        [`Can I have a go?`, `"You ask Grigor. He'll lend you a line, it's two at dawn, and he'll want it back. He'll tell you that it's all in the wrist. He's been telling people that for fifty years, and he's got a wrist like an old *door*. He gets more than any of us."`],
        [`What will you do with him?`, `"I thought that I'd let him go. I had him on the step. And I thought, he'll go home, and he'll say to them all, 'They've got bread up there. There's a fellow who *talks* to you.'" He puts his hand over the top of the bucket. "They'd all come up," he says. "I couldn't live with it."`],
      ],
      bye: [`(Say something to the fish.)`, `He's thought of something else.`],
    },
    { // a woman of twenty-five, on the fish stairs, at war with the gulls
      open: `"Don't look round," says the young woman. She's gutting, very fast, under a broken umbrella. "There's three of them on the crane. That's the big one, with the leg. They *want* you to look round. That's when the other two come in from the river."`,
      after: `The knife goes in and out. She's watching the sky in a bit of mirror that she's got nailed to a post. "Talk," she says. "Act natural."`,
      back: `"They had my *lunch*," she says. "It was a trap. There was one of them pretending to be ill."`,
      asks: [
        [`They're only birds, aren't they?`, `"I moved my bucket, and they'd got somebody there the next morning, by the new place. They've a rota! There's one who does nothing but watch me go home. I went a different way. He was *there*. He was stood on my wall with his feet together."`],
        [`Couldn't you make peace?`, `"I put a head out for them. It was a good one. The big one came down, and he looked at it, and he looked at me; and he pushed it back with his beak." She's quiet for a while. "It wasn't about the fish," she says.`],
        [`Who's winning?`, `"I had an egg. It fell off the Customs House, and it was still warm, and I'd nobody there to see. I climbed all the way up and I put it back." She points at the sky with the knife. "He was sat there on the gutter," she says. "He's never *said* anything. It's made it worse."`],
      ],
      bye: [`(Act natural.)`, `There's one behind you.`],
    },
  ],
  settler: [
    { // a man of fifty-three, in the Hulls, who keeps the stew
      open: `"It's the *Orinoco's*," says the man with the ladle. The pot goes down into the ground; it's got a fire under it, and there are steps. "It's never been let out. My grandad lit it the day that the river stopped. You put in what you've got, and you take out what you need. There's a boot in there."`,
      after: `He stirs. Something comes up, and turns over, and goes back down. "I've not seen him for years," he says. "What was it?"`,
      back: `"You had some on Tuesday," he says, "so you're in it. It's a two-way thing. There's a bit of everybody."`,
      asks: [
        [`What does it taste of?`, `"You'd have to say when. At the top it's last week. If you go down with the long spoon then it's my mother's; there's a dark bit, about there, and that's the year there wasn't anything, and they put in the *belts*. I give that to the young ones. It's so they'll know."`],
        { if: NOT(GONE), q: `What's it like to live in a ship?`, a: `"She's a ship. She's got her head to the west and her mind on something else. You get the wind on her side, of a night, and she'll give a sort of a lean, and you'll hear forty people all put a hand out for their cups. She's not *moved*. It's only that she remembers."` },
        { if: STAKED, q: `And if the Crown builds its bridge?`, a: `"They want a leg of it just there. It's where the pot is. She said that they'd be very happy to move it. I said, 'It's ninety years *old*.' And she wrote down, 'Pot.'" He knocks the ladle on the rim. "We'd be up in the Boxes, I suppose. You can't dig a hole in a quay."` },
      ],
      bye: [`(Put something in.)`, `Mind the boot.`],
      when: [{ if: GONE, text: `The man's sitting on the steps of the great pot with a lid on his knees. It's never had a lid. "It's got to be put out," he says. "You can't get it up the stairs. There's everybody coming down with a *jar*." He feels the side of the pot. "They'll each take a bit," he says.`, then: `"It's gone out," he says. He has a jar in his lap with a rag tied over the top, and his coat's round it. "I've eleven people say that they've got theirs going, up in the Boxes. I go round. I've to *taste* it." He holds the jar up to his ear. "That one's all right," he says.`, after: `He puts a hand flat on the cold side of the pot. "Say it," he says. "I'm not stirring."` }],
    },
    { // a boy of thirteen, in the Hulls, who moves the stakes
      open: `"I haven't touched them," says the boy straight away. He's got orange paint on his hands, and on his ear. There's a line of stakes, going off across the mud, and there's a kink in it. "They *lean*. It's the frost."`,
      after: `He puts his hands in his pockets. The pockets have got paint on too. "What do you want to know?" he says. "I was in bed."`,
      back: `"She's been back and measured it all again," he says. He can't keep his face straight. "She said a *word*. And then she said to me, 'Do you know what that means?' I said, 'Yes, miss.'"`,
      asks: [
        { if: STAKED, q: `How far do they lean?`, a: `"It's only two inches." He looks behind him. "It's two inches a *night*. There's this bridge that she's going to build, and it's got to land just there; and it's been four months. I worked it out. It's going to come down in the Harbour Master's *office*."` },
        { if: NOT(STAKED), q: `Whatever happened with the stakes?`, a: `"They stopped coming to look. I went on doing it for a week. I was that used to it. I'd got them nearly round to Espe's." He scratches the paint off his thumb. "I sort of miss her," he says. "She'd got a really good *tape measure*."` },
        [`Do you go to school?`, `"There's the crew book. You learn to read off that, it's all names. So I can do *names*. I can do 'Drowned', and 'Married', and 'Went up the stairs'. I got hold of a proper book, and I couldn't find anybody in it that I knew."`],
        [`What do you want to be?`, `"I'd be one of them who builds the bridges." He says it to his feet. "I've seen the drawing. It goes from there to *there*, and there's nothing holding it up. I'd just not put it on top of people. I don't know why she can't see it. It'd only want to go two inches a night."`],
      ],
      bye: [`It's a very hard frost.`, `(Lean on a stake, slightly.)`],
    },
    { // a man of fifty-six, in the Hulls, mending a sail
      open: `"She'll want this," says the man. He's got a sail over his knees, and he's going along the edge of it with a needle as long as a finger. There's a ship at his back, up to her belly in dry mud, and she hasn't got a mast. "You can't leave it until you *need* it."`,
      after: `He holds a stitch up to the light, and unpicks it. "It wouldn't have stood a gale," he says. "Yes?"`,
      back: `"I got the last of it done," says the man. He's sitting with nothing in his lap. "I had a look at it. And then I thought that I'd just do it over, with the *good* thread."`,
      asks: [
        [`Do you think that the river's coming back?`, `"No!" He's surprised at you. "It's been ninety years. I'm not soft. But my father did this sail; and he'd learned it from a man who'd been up a mast. If I don't do it, then the boy can't. And then it does come back, and there we all are, with a *blanket*."`],
        [`Where would you go?`, `"Out past the Stilts. I've got it worked out. You'd have to take her round by the Rigs, with the lamp on your right hand. And then I'd put her nose to it, and I'd not go anywhere. I'd just like to feel what she's *for*."`],
        [`What does your wife make of it?`, `"She's sewn her name in the corner. It's very small. I found it in the spring. I said, 'What's this, then?' And she said, 'Well, you're not going without me.'" He goes back to the edge. "She's never so much as been on the *stairs*," he says.`],
      ],
      bye: [`(Hold the edge taut for him.)`, `It'd stand a gale now.`],
    },
    { // a man of eighteen, in the Hulls, with leeks in the silt
      open: `"Get off my leeks," says the young man; and you look down, and there they are, all round the ship's keel, in rows. "It's the best dirt in Meridian. It's four hundred years of *river*. There's nobody ever thought to plant anything in it. They were all waiting for the water."`,
      after: `He firms one in with his heel. "You can stand on that plank," he says. "What do you want to know?"`,
      back: `"The old ones have had a meeting," he says. "It's that I'm to have as far as the anchor. And if the tide comes in then it's *my* fault."`,
      asks: [
        [`Who buys them?`, `"Espe has the lot. She came all the way down the stairs, and she got hold of one, and she *smelled* it, and she'd got to sit down on the rudder. She'd not had one since she was a girl. It's in the soup. If it tastes green, that's me."`],
        [`What do you find when you dig?`, `"Anchors. It's nothing but anchors. And there was a wedding ring, that had been *thrown*. You could tell. It'd got a dent in it. And there's a bell, down there by the Star, I hit it with the fork. I've covered it up again. I didn't like how it sounded."`],
        [`Do the others mind?`, `"There's Lars, he'll not walk on it. He goes round. He says that I've given up. I said, 'I've got *leeks*, Lars.' He'd got a bowl of it in his hand while he was telling me." He grins. "He'd had two," he says.`],
      ],
      bye: [`(Walk along the plank.)`, `They're handsome leeks.`],
    },
    { // a man of sixty-seven, in the Boxes, a hooker-on with three fingers
      open: `"*Two* up," says the old man to a lad with a rope. He holds up his hand to show him; and there's a finger and a thumb on it, and half of another. "You see, it's all right if I'm asking for two. It was when I wanted *four* that we'd have a conversation."`,
      after: `He picks up his tea with what's left. It's very neat. "Yes, my friend?" he says.`,
      back: `"I waved to a fellow on Five, once," he says, "just to say hello. He sent me down three *tons*."`,
      asks: [
        [`How did you lose them?`, `"There was one to a hook, and that was my fault. There was one to a hook, and that wasn't. You'll get people who say 'accident'. I was on Six's gang for thirty years; and it was eight of us, always. *Eight*. You'd got one who'd nothing to do but look. That's the fellow they always want to save the wages on."`],
        [`Do you miss it?`, `"I come out at four to hear them go down. I've no need. I lie there, and I hear the boots go past, and I'm up. My wife says, 'Who are you, the *cock*?' It's a terrible thing to be good at something that kills you."`],
        [`What do you teach the young ones?`, `"To say 'no' to a gang-master, in a clear voice. I have them do it at me. 'Lift it!' I tell them. 'No!' And I say to them, 'It's still too quiet.' You'll hear us, about five in the evening, the lot of us, stood along that wall. '*No!*' People think that it's the Choir."`],
      ],
      bye: [`(Hold up two fingers.)`, `No! Was that loud enough?`],
      when: [{ if: WARM('meridian', 30), text: `The old man's got a dozen youngsters stood up along the wall of the Boxes. He sees you, and holds up his hand to them, with what there is of it. "That's *them*," he says. "That's who I was telling you about." And they all shout it at you, together, with their heads back, grinning. "*No!*" He's delighted. "It's a compliment," he says.` }],
    },
  ],
  corp: [
    { // a man of twenty-two, inside the Bond's line, who smells the soup
      open: `"Please stay outside the line," says the young man in grey, very pleasantly. He's looking over the top of your head. And then, with his lips hardly moving: "What sort of soup is it?"`,
      after: `"Everything inside the line is under bond," he says to the air. He breathes in through his nose. "Is there *leek*?"`,
      back: `"Good morning. Please stay outside the line," he says. "It was fish on Tuesday. The wind was right round."`,
      asks: [
        [`Can't you go and get some?`, `"We're provided for. It comes in a tray. It's got everything in it that you need, it says so on the lid." He's looking straight in front of him. "It's *beige*," he says. "She shouts, that lady. 'Who wants the end of the pot?' And I've got my mouth open. I nearly said it."`],
        [`What's in the boxes?`, `"I'm afraid that I couldn't say." He really couldn't, you can see it. "I had the training. There's a day and a half on how to not know. You're to picture a white wall." He's silent for a moment. "I've put a little window in mine," he says. "I expect I'll have to brick it up."`],
        [`Where are you from?`, `"Halcyon House. I was in the singing. We have lawns there." There's a gang going by, behind you, all shouting, and somebody's got hold of somebody's hat. He watches them until they're out of sight. "Nobody touches your *hat*, there," he says.`],
      ],
      bye: [`It's leek. With the end of a loaf.`, `(Stay outside the line. Fan the steam towards him.)`],
    },
  ],
  tech: [
    { // a man of thirty-eight, who keeps the Bond's lights on
      open: `"What does it *look* like?" says the man on the ladder. He's got dark glasses on, and he's doing something to a lamp that's as big as a door. "Dark. I keep these lit. I'm on nights and I sleep in the hut, and it's got a window. I've not seen any since I signed on. That's three years."`,
      after: `He's shut his eyes, behind the glasses. You can tell. "It's only red," he says. "It's my own *blood*. Go on."`,
      back: `"I put a tin over my head," he says, "for my break. It was lovely. There was a man asked me if I'd had bad news."`,
      asks: [
        [`Why are they never turned off?`, `"It's in the contract. 'There shall be no shadow within the line.' I asked what it was that they thought was going to be in one. You get a lot of looks if you ask things. There's a corner, behind the ninth box, where I'm a bit behind with the bulb. I go and stand in it."`],
        [`What do you miss?`, `"Going to *bed*. I mean, when you put it out, and there's a second when it's all still there. My wife used to say, 'Night, then,' and I'd say it. We've got it lit up like a wedding, at ours, it comes in through the seams. She says it anyway. It isn't the same. I can see her *face*."`],
        [`Do the people in the Boxes complain?`, `"They've hung up everything they own. There's a woman's written to me. It was a very nice letter. She asked if I could do just the one, for just the one night, as it was her sister's birthday." He takes his glasses off, and rubs his eyes. "I had it in my hand," he says. "The switch."`],
      ],
      bye: [`(Lend him your hat, for his face.)`, `Night, then.`],
    },
  ],
});
