import { ALL, ANY, F, NOT, place } from './lib';

/** The shore: Gull Stilts over its drowned town, and Hum, out on the Rigs. */

const CLEAN = ANY(F('ds_valve', 'shut'), F('ds_valve', 'sleeved')), FOUL = NOT(CLEAN);
const UNRULED = NOT(F('ds_claim')), POST = NOT(ANY(F('ds_post', 'gone'), F('ds_thorne', 'fled'))), BELL = F('ds_bell');

export const STILTS = place('ds_stilts', {
  fisher: [
    { // a woman of twenty, on the Gut, who has lost a boot
      open: `"Don't walk there!" says the young woman. She's lying on her front, with one boot on, looking down through a gap in the boards. "It's gone through. It's landed on a street lamp. It's *stuck* there. It looks as though somebody's standing on his head."`,
      after: `She's let down a bent nail on some string. "Left a bit," she tells it. "Go on. I can talk and fish."`,
      back: `"The tide took it," she says. She's got two odd ones on. "It went off up the high street, all by itself. It *turned the corner*."`,
      asks: [
        [`What's down there?`, `"It's a town. That's the bank, and there's a hairdresser's. You get a low water and a bit of sun, and you can see right in at the upstairs windows. There's a bath in one of them with a fish that lives in it. He's got the hot tap end."`],
        [`Which are the bad boards?`, `"By the Greta, they've been rotten since the spring. And there's this one. Everybody knows, and so nobody ever mends them. You just learn it. My mum can do the whole Gut in the dark, and she's never once been able to tell me how."`],
        { if: FOUL, q: `What's that on the water?`, a: `"The colours? It's oil. It's ever so pretty, and it's killed the lot. You pull up a net and it comes up black to the shoulder. I've had to wash my hair in vinegar. Everybody'll tell you that it's the Rig, and they'll tell you quite *loudly*."` },
      ],
      bye: [`Left a bit more.`, `(Step over the gap.)`],
    },
    { // a man of forty-six, on the net row, who isn't speaking to the man beside him
      open: `"Would you tell my brother-in-law," says the fisherman, "that it's his turn to bail?" The brother-in-law is mending a creel about two feet away. He doesn't look up. "He'll not take it from me," says the fisherman.`,
      after: `"Has he said something?" says the fisherman. He's staring straight in front of him. "I thought I heard a sort of *noise*."`,
      back: `"We've had a word," he says. "It was 'duck'. I said it, and he did, and the boom went over. I don't think that it counts."`,
      asks: [
        [`What did you fall out over?`, `"He knows what he did." He knots something and bites it off. "It was a pie. It was four years ago. I'm not going to go into it with a stranger. She'd *made* it for the two of us, and there's such a thing as looking at a pie and thinking."`],
        { if: FOUL, q: `You still share a boat?`, a: `"There's only the one! He's up at the front and I'm at the back. It's worked very well. He puts up a hand for left. I had the fever, in the winter, and I couldn't go; and he went out, and he put *half* of it on my step. In a cloth. He never knocked."` },
        { if: FOUL, q: `How's the fishing?`, a: `"There's none. There's what floats. You're out three hours for a bucket of something you'd not give to a gull. And we can't talk about that, either; so we go out there and look at it."` },
      ],
      bye: [`He's right beside you.`, `I'll tell him.`],
      when: [{ if: CLEAN, text: `The fisherman's got mackerel to the knees, and he's crying, or it's the salt. His brother-in-law's next to him, up to the knees in it as well. "I said, 'Would you *look* at that?'" says the fisherman. "I said it right out. And he said, 'I know.'" He wipes his face. "That'll do us for this year," he says. "You don't want to *rush* it."`, then: `"He talks all the *time*," the fisherman says, low, with his eyes on the boom. "He's told me about his knee. He's told me about a dream that he had. He'd been saving it up." The brother-in-law looks round. "I'm only saying," says the fisherman. "I *like* it."`, after: `"Go on," says the fisherman; and "Go on," says the brother-in-law, just after; and they look at one another.` }],
    },
    { // a woman of sixty-nine, at the Netlofts, who mends
      open: `"My mother's net," says the old woman. It goes over her lap, and across the floor, and out of the door. "I had it from her when I was twelve. There's not a knot in it now that she tied. It's all been me. And it's *still* my mother's net."`,
      after: `Her fingers go on without her. She looks up from them, quite free. "Go on, love," she says.`,
      back: `"I found one," she says. She has it between her finger and her thumb. "It's right up in the corner. I tie them left over right, and that one's right over *left*. I've put a bit of wool on it."`,
      asks: [
        [`Can you tell who tied a knot?`, `"As if they'd signed it. That's Paz, she pulls it too tight. That one there's a man who was in a hurry to get home. There's the little Tanoa boy's." She covers it over with her hand. "He was eleven. He'd got it nearly right," she says. "I'm not mending *that*."`],
        { if: POST, q: `Where does the twine come from?`, a: `"The guild. It's sold to us by the measure, at the back end of the Greta. It's dearer than what we catch in it. I did ask him, that Thorne, 'What if we stopped?' And he said, 'Then what would you do with your *hands*?' He wasn't being nasty. He'd really thought about it."` },
        [`Would you show me how?`, `"Give me a finger." She's got the twine round it, and under, and through, and it's done. "That's a sheet bend. It'll hold a ton, and it comes undone with a push. That's all I've got to tell anybody about anything."`],
      ],
      bye: [`(Undo it with a push.)`, `Left over right.`],
    },
    { // a man of forty-five, taking the salt off a wreck
      open: `"Lick that," says the man on the hotel roof. He's been taking sacks out of what's left of a barge. "No? It's salt. It's dry, some of it. I've to do every one of them, to see if the sea's been in. I've had nineteen. I'd give you my *boat* for a drink of water."`,
      after: `"Dry," he says to himself, and he puts one down on the left. He has to work his tongue about before he can get at any words.`,
      back: `"There was one that was sugar," he says. He's still not over it. "It was number forty. I sat down, and I *finished* it."`,
      asks: [
        [`Whose was it?`, `"It's the guild's barge. It came up onto the roof here in the fog. The Book says that what the water wrecks, the water gives. So it's ours. There were two of them drowned, off her. That's in the Book as well, but it's a different page."`],
        [`Does it happen a lot?`, `"There's been five, since the thaw. We'd have been starving but for that. You're stood there with a sack on your back, and you're saying thank you." He looks out to where the bank of fog is lying. "I did wonder who to," he says.`],
        [`Did you know the crew?`, `"I found his hat. It's got a name in it, and a bit of paper, so that it'd fit him. He'd a small head. I put it on a post, where you can see it from the water. I don't know what for. I thought that his mum might be coming past."`],
      ],
      bye: [`(Give him your water bottle to smell.)`, `Leave the hat up.`],
    },
    { // a woman of thirty-seven, on the drowned hotel's roof
      open: `"Are you checking in?" says the woman. She's sat on the edge of the roof with her feet in the sea, and there's a ring of brass keys beside her as big as a cartwheel. "It's the Jesty. It's a hundred and ten rooms. I can do you one with a view of a crab."`,
      after: `"We don't do breakfast," she says. "*You're* breakfast. What can I do for you?"`,
      back: `"There's been somebody in 212," she says. "The bed's been slept in. It's an eel, but he's left it very *tidy*."`,
      asks: [
        [`Where did you get the keys?`, `"I dived for them. They were all on their hooks, behind the desk, in rows; and there was one gone. 407. So somebody never handed it in. I think about 407. I think that he was right down the coast by then, on a train, and he felt in his pocket."`],
        [`Do you know what it was like?`, `"My great-gran did the rooms. It's come down to us. It's all what people left: teeth, and a python. There was a couple who came every June. She used to turn down the sheet and put a sweet on the pillow. I do it. You needn't laugh. I put a *limpet*."`],
        [`What do you do up here all day?`, `"It's winkles. That's the job. You feel along under the gutter. I only do the keys at dinner time. I pick one out, and I go down with a breath in, and I knock on the door." She shrugs. "It's manners," she says.`],
      ],
      bye: [`Could you wake me at seven?`, `I'll take the crab.`],
    },
    { // a man of fifty-five, by the wreck, who hates fog
      open: `"I *hate* it," says the man, about the fog. He's got a rope tied round his waist, and the other end's round a chimney, though there's hardly a wisp. "You can't hit it, and you can't row round it. It comes up behind you with its hands out. I've been out in it since before you were born, and it doesn't get any *better*."`,
      after: `He has a look behind him. He gives the rope a bit of a tug. "I'm listening," he says. "I'm not doing anything *else*."`,
      back: `"There was some this morning," he says, "about up to here. I had to go to the shop in it. I couldn't see if I'd got *legs*."`,
      asks: [
        [`How do you find your way in it?`, `"There's a lamp on Lean, out at the Rigs, and an old boy who lives with it. You get that over your left shoulder and you're home. Only it's been out, some nights, and always the thick ones. I came in on my own nose. There's not much of me that I'd swear by, but it's a *big* nose."`],
        [`What's the worst you've had?`, `"I came right up on a light, and I thought, 'There's the Landing!' and it was *low*. It was swinging about. I backed off it. I don't know why. My hands did it. I went by, and I could hear the water going *over* something." He's gone quite grey. "I've not told anyone about that," he says.`],
        { if: NOT(BELL), q: `Isn't there anything to warn you?`, a: `"There used to be a bell, so they say. My gran's gran could cross the bay in soup with her eyes shut. It's down there in the high street. There's a big old eel got the lease on it."` },
      ],
      bye: [`(Check the knot at the chimney end.)`, `It's quite clear now. Look.`],
      when: [{ if: BELL, text: `The man's sitting on the ridge of the hotel's roof, and he hasn't got a rope round him. He puts up a finger. Over the water there's a bell: a slow one. "It says *here*," he tells you. "That's all it says. It just keeps on saying it. I went out last night, in the worst of it, on *purpose*."`, then: `"It went right round me, this morning," he says, about the fog. "You could tell that it was *looking* for me. And there was the old girl, over on the Jesty: 'Here. Here.'" There's no rope on him. "I had my breakfast in it," he says. "Outdoors."`, after: `He turns his face to the water till the bell's gone, once. "That's her," he says. "You carry on. I'm not going to *lose* anything."` }],
    },
    { // a man of fifty-seven, at the Ebb Steps, waiting for his wife's news
      open: `"She's late," says the man on the bottom step. The tide's coming in round his boots. "My wife. She went out from here, eleven years ago, on the ebb, the same as they all do. And every flood, she sends me something back."`,
      after: `A bit of green glass comes in on the next one. He turns it over with his toe. "No, that's not her," he says. "What was it?"`,
      back: `"She sent a *spoon*," he says. He shows you. "That's what I'd said to her. I was sat here on Friday, and I said, 'Do you know, I'm always short of a spoon.'"`,
      asks: [
        [`What sort of thing does she send?`, `"There was a cork. There was half a chair, and I've got that in the kitchen. There was a very cross crab, and I'd had words with her that week. My sister says, 'Piet, it's the *tide*.' I know it's the tide. What did she think that I thought it was?"`],
        [`What happens at these steps?`, `"This is where we put our people in. You wrap them up and somebody says the words; and there's a bit where it's got hold of them and you've still got hold of them. And then you haven't. It's very quick. It's the quickest thing I ever did."`],
        [`Do you send anything back?`, `"What is there that she'd want?" He thinks. The water's up to the next step. "I tell her the news. I told her that the oil had come. I shouldn't have, I could tell that she was upset. It was *all* boots, that week."`],
      ],
      bye: [`(Wait for the next one, with him.)`, `I hope it's something good.`],
    },
    { // a man of seventy-two, at the Ebb Steps, who has rehearsed his funeral
      open: `"You're just in time," says the old man. He's stretched out on the top step with his arms crossed. "They're doing me. I'm not *dead*, it's a run-through. I said that I'd like to hear it. Do you think that I look all right?"`,
      after: `He opens one eye. "I'm going to do the face again," he says. "Tell me if it's peaceful, or if it's more like *wind*."`,
      back: `"I had them do it with a drum," he says. "I didn't like it. You'd think that something was *coming*."`,
      asks: [
        [`Why do you want to hear it?`, `"I've been to four hundred of these! I've heard it said over idiots. I heard it said over my brother; and it was so good that I looked round to tell him. I thought, 'He'd have loved that. He's the *one* person who's missed it.'"`],
        [`What do they say about you?`, `"'A fair hand with a boat.' *Fair!* I've sent it back. I've asked for 'uncommon'." He crosses his arms again, the other way about. "She's a hard woman, my daughter," he says. "She's got it from somewhere."`],
        [`Aren't you frightened?`, `"I was, until I tried it. You lie down here, and it's warm off the stone, and you can hear them all going on about their dinners. I dropped off. I had to be woken up for the end." He shuts his eyes. "It's a very good *step*," he says.`],
      ],
      bye: [`More like wind.`, `Uncommon. Definitely.`],
    },
    { // a man of twenty-three, at the Ebb Steps, who taught Kai to swim
      open: `"I'm not going in," says the young man. He's got his shirt off, and his feet are wet, and he's shivering. "I come down here and I get as far as that. I was the best swimmer on the Stilts. I taught all the kids. I taught *Kai*."`,
      after: `He is looking at the water, in under the Gut, at the third pile along. "What?" he says.`,
      back: `"I got up to my knees," he says. "It let me." He doesn't seem to know what to do about it.`,
      asks: [
        [`Who's Kai?`, `"He's Lua's boy. He was. He was eleven. It was his first proper net, and it got caught on something under there, and he went down for it. I taught him that. 'You go down slowly, and you keep your eyes open.' He'll have had his eyes open. I keep on thinking that."`],
        [`It wasn't the swimming that killed him.`, `"I know." He says it as somebody does who's been told it by everyone. "It was the black. It was in his mouth. He'd have been up and laughing. He could do two minutes, I timed him." He wraps his arms round himself. "He was *so good*," he says.`],
        { if: FOUL, q: `Do the others still swim?`, a: `"They're not let. There's nobody goes under the Gut. They sit all along the edge there, on a hot day, with their feet up out of it. You never heard anything so quiet as that, twelve kids being good."` },
      ],
      bye: [`(Stand in it with him, up to the ankles.)`, `He had a good teacher.`],
      when: [{ if: CLEAN, text: `There's a lot of screaming coming from the Ebb Steps. It's the good sort. There are about nine children in the water, and a young man up to his chest in it with his hands held out. "Slow!" he's yelling. "Go down *slowly*!" He sees you, and he puts his wet arm across his eyes. "They made me," he says.`, then: `He's wet through, and there's a small girl hanging round his neck like a sack. "She did forty seconds," he says. "I said, 'That's enough.' She said, 'Kai did two minutes.'" He shifts her up a bit higher. "And I could say, 'Yes,'" he says. "'He did.'"`, after: `He's counting heads in the water, with his lips moving. "Eight," he says. "Where's... *nine*. Sorry. What?"` }],
    },
    { // a woman of forty-one, on the Greta, who comes every night for the court
      open: `"Shh, they're on," says the woman on the bench. She's got a paper of fried whelks. There's nobody on the deck but an old woman, and a book. "Well, they *will* be. I like to be here for when they come up the steps. You can always tell. It's the ones who've combed their hair."`,
      after: `She holds out the whelks to you, and doesn't take her eyes off the table. "Mm?" she says.`,
      back: `"You missed the one about the oar!" she says. "Oh, it was *lovely*. He said that he'd never seen it before; and it was sticking out of his trousers."`,
      asks: [
        [`Who runs things here?`, `"Nobody does. There's the Book; and there's Oona, when the Book wants a mouth. It's sixty years of what everybody ever did to one another. They look it up. 'Page thirty: a man shall not play a pipe after dark.' I know the man. I know the *pipe*."`],
        [`What do they come for?`, `"It's boats. It's who's got whose boat. And there's nets, and there's babies. It's page nine that you've got to look out for: a life for a life. I've only seen that opened twice. She didn't even have to read it out. She just turned to it, and the whole deck went cold."`],
        { if: UNRULED, q: `And what about the oil?`, a: `"There'll be a case. There'll have to be, there's a child dead. They'll all be up here, shouting that it's the Rig." She's folded over the top of her whelks. "I'll come to it," she says. "I don't think that I'll bring anything to *eat*."` },
      ],
      bye: [`(Take a whelk.)`, `Save me a place on the bench.`],
    },
    { // a woman of forty-two, on the Greta, going to law about a cat
      open: `"It's *my* cat," says the woman. She has a large ginger tom under her arm, as you'd carry a parcel. "I feed him. He has his dinner off my own plate. And that girl there has got the front to say that he's *hers*." The cat looks at you, and you can see that he's got nothing to add.`,
      after: `"He's shedding," she says. "It's the worry. It's all *her* doing. What did you want?"`,
      back: `"It's been put off till Thursday," she says. "He was sick on the Book."`,
      asks: [
        [`What makes him yours?`, `"I found him in a bucket! He'd have fitted in a cup. He came in on a flood tide with a dead gull and half a door, and page twelve says found is found. I got the door as well. Nobody's come and claimed the *door*."`],
        [`Couldn't you share him?`, `"That's what Oona said. 'Cut him in half,' she said, and she'd a look on her as if she'd got it out of somewhere. And I said, 'No!' And so did *she*. We both of us said it. And Oona wrote something down, and she's not told us what it was."`],
        [`What's he called?`, `"Kipper." From the other side of the deck there's a voice that says, "*Admiral*." The cat puts his ears flat. "You see?" says the woman. "You see what he's got to put up with?"`],
      ],
      bye: [`(Address the cat.)`, `Good luck on Thursday, Kipper.`],
    },
  ],
  settler: [
    { // a woman of twenty-six, on the Gut, who keeps the street names
      open: `"You're on Station Road," says the young woman. She's hanging up a tin sign, on a nail, over the water. "It's down there, about four fathoms. That's the turning for the library. I've got nineteen of them up, so that people know where they're *not*."`,
      after: `"It's no good saying 'by the bridge'," she says. "Which one? There's this one, and there's the one that's under it. What are you looking for?"`,
      back: `"There's been a complaint," she says. "It's him at number six. He says that he's a *Crescent*."`,
      asks: [
        [`Where can I get a bed?`, `"You go along Station Road, and you turn at the dentist's. There's an old hull upside down, up over Hassan's net store, and he does it for twenty. You're right over the dentist's *chair*. I don't tell everyone that."`],
        [`Where did you get the signs?`, `"The divers bring me them. Everybody else wants tins. I asked for a sign, and Ade came up with 'NO THROUGH ROAD' round his neck; and he'd nearly drowned himself laughing."`],
        [`Why do you do it?`, `"I had a dream that there was somebody walking about down there, with a bag, looking up. He'd got the number, and he'd got the street, and he couldn't find it." She gives the sign a rub with her cuff. "It's facing *down* as well," she says. "I do both sides."`],
      ],
      bye: [`(Turn left at the dentist's.)`, `I'll tell him he's a Crescent.`],
    },
    { // a man of thirty-three, on the net row, who isn't speaking to the man beside him
      open: `"You can tell *him*," says the man with the creel, "that I bailed yesterday." His brother-in-law's right there, near enough to touch. "And you can tell him that he's got his jersey on inside out. He's had it like that since Tuesday. I'd have said, but I'm not speaking to him."`,
      after: `"Is he looking?" says the man out of the side of his mouth. "Don't look! Is he?"`,
      back: `"He's turned it the right way out," he says. "He's not said who told him. He looked at me *very* hard."`,
      asks: [
        [`What's it all about?`, `"He says that it's a pie. It was never the pie! He said something about how I row." He pulls a withy through as though it had wronged him. "I lost my dad when I was nine. *He* taught me how to row," he says. "So what's he got to go and say that for?"`],
        [`Couldn't one of you just say something?`, `"I'd got it all ready. It was his birthday. I got in the boat, and I'd opened my mouth; and he put his hand up for left. So we went left." He sighs. "It was a good fish, too. It was a *really* big one. I'd nobody to say it to."`],
        [`What does your wife think?`, `"She goes from his house to mine with the news. She does his voice when she's telling me, and she does me when she's telling him. She says that we're a lot nicer when *she* does us."`],
      ],
      bye: [`He's looking.`, `You could start with the fish.`],
    },
    { // a man of nineteen, on the net row, who has only once stood on land
      open: `"What's it like," says the young man, "when it doesn't *move*?" He's looking at your boots. "I went ashore. It was at the end of the sea wall, there's a bit of field. I fell over. There's no give in it, is there? I lay there and I held on to the grass."`,
      after: `The boards go up a little and down a little, and he goes with them, and you don't. "Yeah?" he says.`,
      back: `"I've been practising," he says. He's stood in a bucket of sand. "Ten minutes. I had to think about something else."`,
      asks: [
        [`Do you want to leave?`, `"There's a girl at Openfield. I've not met her. But there *must* be. It stands to reason, it's all girls and turnips up there. I'd got it worked out; I'd say, 'I'm off the Stilts.' And then I'd be lying on the ground in front of her."`],
        [`What do you do here?`, `"I row for Hassan. He goes out at dawn, there's a board by his door if you wanted to come. You get a fish, if there is one. He sings. It's not that he's bad. It's that he does the *echo*, as well."`],
        [`How far is the city?`, `"It's three days if you're walking, along the wall and up the old river. Or there's the tide boat with Mele, and you're there before you've finished being sick. She'll take you out to the Rigs as well. You'd be all right there. It's metal, but it *hums*."`],
      ],
      bye: [`You bend your knees.`, `(Do a turn in the bucket.)`],
    },
    { // a man of sixty-eight, by the Netlofts, checking the city's tides
      open: `"Four minutes past," says the old man. He has a stick stood in the water, with a notch cut in it. There's a printed paper in his other hand. He looks at the one, and then he looks at the other. "It's *right* again," he says. "It's right to the minute. I can't tell you how much that annoys me."`,
      after: `"I'll have them, one of these days," he says, and he puts the paper in his hat. "Go on. I've six hours."`,
      back: `"I thought that I'd got it!" he says. "It was a whole hand out. I ran up and down. I told everybody. And then I saw that I'd got my stick on a *turtle*."`,
      asks: [
        [`What's the paper?`, `"It's the city's table. It comes down on the boat, and it goes up on the Landing. It's every tide for the year. Nobody's ever been down here with a stick to look. So how do they *know*? I've asked. Mele says, 'It's arithmetic.' I said, 'Then who's *doing* it?'"`],
        [`What if it were ever wrong?`, `"We'd drown. There's divers who go down by that, and there's boats. We've all got our whole lives leaning up against a bit of paper. So there's got to be somebody stood here with a stick. They all laugh at it. I notice that they *ask* me, though, before they go down."`],
        [`Were you a fisherman?`, `"I was a clerk at the tide post. I sat inside it for thirty years, writing down the weight of fish. I'd hear the water going up and down, under the floor, and I never once got up to look. So now I'm looking."`],
      ],
      bye: [`(Look at the stick, and at the paper.)`, `It'll slip up some day.`],
    },
    { // a woman of sixty-nine, by the Netlofts, who knits the family stitch
      open: `"Arms up," says the old woman, and there's a jersey against your chest, half done. "You're about my nephew. That's an anchor, and that's a ladder, and that's *us*. Every family's got one. It's so that they'd know who you are, if the sea had had your face."`,
      after: `She counts along the needle under her breath, and gets to the end. "I've dropped you," she says. "No. There you are. Ask."`,
      back: `"He's asked for it *plain*," she says. "He's sixteen. He says that everybody'll have plain ones. I said, 'And how do I find you, then?' He'd no answer. He just went red."`,
      asks: [
        [`Has it ever been needed?`, `"Twice, in mine. My father came in at the Ebb Steps, nine weeks after. It was the ladder. My mother put her hand on it, and she said, 'That's my tension.' And she took him home." She does three stitches. "I do mine tighter than she did," she says.`],
        [`What would you put on mine?`, `She looks at you for longer than you'd like. "I'd have to know who was going to be looking," she says. "It isn't for *you*, is it? You're the one person who'll never need it." She goes back to her ladder. "I'd put a road," she says. "I'd leave the end of it open."`],
        { if: FOUL, q: `Is that black in the wool?`, a: `"It's the water. It's in everything. I wash it, and I hang it out, and it comes back in off the line with a tide mark on it. I've had to buy guild wool. It's got no grease in it. It doesn't smell of anybody."` },
      ],
      bye: [`(Put your arms down.)`, `Tell him the plain ones itch.`],
    },
    { // a woman of thirty-seven, at the Ebb Steps, whose father rehearses
      open: `"He's had three funerals this month," says the woman with the washing. There's an old man lying on the step beside her with his arms crossed. "I've got to say it, and I've got to do the *cry*. He stopped me, last time. He sat up. He said, 'You went a bit early there.'"`,
      after: `"Lie still, Dad," she says, over her shoulder. "Go on. It'll do him good to be ignored."`,
      back: `"He's asked to do it with a crowd," says the woman. "I said, 'You'll get your crowd.' And neither of us knew where to look."`,
      asks: [
        [`Is he ill?`, `"He's got a cough." She wrings out a shirt, and she goes on wringing it for some time after it's done. "He's a bit yellow. He hasn't said anything. He just asked me one morning if I'd still got the words written down."`],
        [`What do you say, at the end?`, `"'Out on the ebb, the same as my mother. The water had the lend of you.' And then it's just his name. And then you let go." She pegs the shirt out by its arms. "I can do all of it but that," she says. "I do it with a *fish box*, and I can't let go of it."`],
        [`Does he do anything else?`, `"He's teaching my boy to scull. He holds him by the belt. He roars at him. And he's got the lad to promise him he'll *laugh*, on the day, right at the quiet bit. He thinks that I don't know."`],
      ],
      bye: [`You didn't go early.`, `(Hand her a peg.)`],
    },
    { // a woman of twenty, on the Greta, going to law about a cat
      open: `"He's called Admiral," says the young woman. She has put on a clean collar for it. "He sleeps on my *feet*. He's slept there every night for two years. She gives him fish heads, and he goes, because he's polite. That's all it is. He's just been very well brought up."`,
      after: `"He's looking at me," she says. "Did you see? He did the slow blink. She'll say it was at *her*."`,
      back: `"I've got a witness," she says. "It's my mum. She says he's a horrible cat, and that he's *mine*."`,
      asks: [
        [`What does the Book say?`, `"It hasn't got cats! It's got dogs, and it's got a pig that went over the side. Oona looked right back to the start. So whatever she says, it's going to be *it*. For always. There'll be a page, and it'll have his name on it." She goes a bit pink. "The proper one," she says.`],
        [`Why does it matter so much?`, `"There's only me and Mum. My dad went out, and there's nothing came back, not a board. It's very quiet at ours. And there's this *weight*, about ten at night. It turns round twice, and it goes down." She picks a ginger hair off her collar, and doesn't throw it away.`],
        [`What if you lose?`, `"Then he'll come to me anyway." She says it with great dignity. "He'll do it at *night*. Nobody can stop a cat. I just want it written down that he's not trespassing."`],
      ],
      bye: [`Good luck on Thursday, Admiral.`, `(Do the slow blink.)`],
    },
  ],
  trader: [
    { // a woman of forty-two, on the Gut, who sells rain
      open: `"Rain," says the woman, "by the cup. That one's Tuesday's, and there's a bit left of the big one that we had in the spring. That's a *good* year." There are nine jars, and they've all got labels on. The sea's going by under her, as far as you can see.`,
      after: `She has her face turned up. "It's thinking about it," she says. She means the sky. "Go on. I'll hear it on the tin."`,
      back: `"I had a taste of the spring one," she admits. "I'd sworn that I wouldn't. It was as good as I'd remembered it. That's *never* happened."`,
      asks: [
        [`What makes one better than another?`, `"It's what it's come through. You get a west one, and it's clean, it tastes of nothing with a bit of an edge on it. And there's what comes off the city, and that's *pennies*. I did a jar of that. I had a man drink it who'd been born there, and he had to go and stand on his own."`],
        [`You're surrounded by water.`, `"You're the ninth one this week." She points, with a cup, at a mark on the post behind her. She adds one to it. "There was a man who said it, and he drank some, to be clever. We put him out on the ebb. It was a lovely turnout."`],
        [`Do you ever run short?`, `"There were thirty-one days, once. We licked the boards. The guild sent us a barge; it was six Tolls a cup. I'd got a jar put by, and I'd not told anyone. I gave it to a baby, in the end, in a thimble. I tell people about the thimble. I don't generally tell them that it was *day thirty*."`],
      ],
      bye: [`A cup of Tuesday, please.`, `(Listen for it on the tin.)`],
    },
    { // a man of forty-six, on the net row, with a drowned optician's stock
      open: `"Read me the top line," says the man with the tray. It's all spectacles. "Never mind the bottom one, nobody's got that far since the Burn. They're out of a shop, eight fathoms down. I've a woman who can thread a needle, now. I've a man who's seen his *wife*."`,
      after: `He's got a pair on, and there's another on top of them. His eyes swim up at you from a long way in. "Yes?" he says. "There are three of you."`,
      back: `"He wants to bring them back," he says. "The one who saw his wife. It isn't *her*. It's that she can see him doing it."`,
      asks: [
        [`How do you know which will fit?`, `"You go along the tray until somebody says, 'Oh.' That's all it is. They always say it the same way. I had an old man who said it; and he turned right round, and looked at the sea, and he said, 'It's got *edges*.' He'd been a fisherman for sixty years."`],
        [`Is it honest, taking from down there?`, `"It's in the Book. The street's ten yards deep, there's nobody going to come for a fitting. I do leave a bit of something. I send Ade down with a button, and he puts it in the till. It *rings*, he says. It still rings."`],
        [`Do you sell much else?`, `"There's a glass eye that some fellow swapped me. It's blue. I don't put it out." He lifts the corner of a cloth, and drops it again. "It's a bit forward," he says.`],
      ],
      bye: [`(Try a pair on. Say "Oh.")`, `E. The top line's an E.`],
    },
    { // a man of twenty-five, on the Greta, who takes bets on the court
      open: `"Evens on the cat," says the young man, not moving his lips. He's got a slate up his sleeve. "It's three to one that she finds for the older party; and it's tens that the *cat* decides. I've had a lot of money on the cat."`,
      after: `He sees an old woman's white head come up from the book, and the slate's gone. "I'm here for the *law*," he says loudly. And then: "Go on. Quick."`,
      back: `"I'm wiped out," he says. "It was the oar. Who'd have thought that he'd say *yes*?"`,
      asks: [
        [`Does Oona know that you do this?`, `"She fined me two buttons. I'd offered threes on it." He shakes his head. "She's page forty all over. She asked me what I'd got her down at, for being fair. I said, 'Nobody'll take it. I couldn't give you a *price*.' And she gave me one of my buttons back."`],
        [`What won't you take bets on?`, `"There was a fellow wanted odds on the Tanoa boy. On who it'd turn out to be. I put my slate away, and I walked him to the edge, there, and I asked him to say it again. I'm not proud of much. I was quite proud of *that*."`],
        [`Is there anybody who always wins?`, `"Mele, off the tide boat. It's uncanny. She'll sit with her eyes shut, and she'll say, 'He's lying, he's got a loose tooth.' She put a fish on it that the guild would raise the salt again. I'm not running a book on *that*. That's just a calendar."`],
      ],
      bye: [`A button on the cat.`, `(Look at the law, with him.)`],
    },
    { // a woman of thirty-four, on the Landing, who has lost control of her crabs
      open: `"Stand *still*," says the woman on the Landing. "There's one by your foot. I had twelve. I'd a lid, and I'd a stone on the lid; and they waited until I'd sat down." Something goes *tick, tick, tick* along the boards behind you. "That's Eight," she says.`,
      after: `She's got one in each hand, held out from her as if they were hot. "Five," she says. "And six. Talk to me from over there."`,
      back: `"They're all in," she says. She's sitting on the lid. "I counted thirteen. I don't want to think about it."`,
      asks: [
        [`Where are you taking them?`, `"To the city, on the tide boat, if she'll have us. She won't, last time there was an incident. There's a restaurant up on the hill there that gives me nine apiece. They're for people who like it if their dinner's *looked* at them."`],
        [`Are they safe to eat?`, `"These are off the wall end, where it's clean. I give them two days in rainwater, and I watch what comes off. I wouldn't sell you anything I'd not eat. I'd not eat *Eight*, mind. He's got a way of folding his hands."`],
        [`When does the boat go?`, `"Six, on the flood. It's the Rigs, and Blackcap, and then up to the city, to the fish stairs. She'll not wait for you. She waits for the *water*, she says, and if you happen to be standing in the boat then that's very nice for everyone."`],
      ],
      bye: [`(Stand still.)`, `There's one going down the ladder.`],
    },
    { // a man of forty-eight, on the Landing, a city buyer who can't face the boat home
      open: `"Is that *it*?" says the man, as a wave the height of a cup goes by. He's in a city coat, and he's holding on to a post with both arms. "I came down for one day, to buy fish. That was a fortnight ago. She says that I've only to step in. It's just there. It's got a *cushion*."`,
      after: `"I'm looking at the horizon," he says. "It's what they tell you to do. It's looking *back*."`,
      back: `"I sat in it," he says. "It was tied up. I was sick on the cushion. She was very decent about it."`,
      asks: [
        [`Couldn't you walk?`, `"It's three days! It's along a *wall*! There are birds!" He takes a breath. "I'm in fish," he says. "I'm the fourth generation of us who's been in fish. We've a picture of the sea over the fireplace. Nobody told me that it goes up and down."`],
        [`Where are you sleeping?`, `"There's a cabin that they rent out, and it's a boat. It's upside down! I said, 'Is there anything that *isn't* a boat?' They had a think about it. An old gentleman offered me his coffin; but that turned out to be one as well."`],
        [`What will you do?`, `"I've been helping with the smoking. I'm quite good. That big fellow, Benali, he let me do a whole rack." There's a sort of wonder in it. "I go home at night, and I smell *appalling*. My wife would make me sleep in the yard. I've not been so..." Another wave comes along, and he shuts his eyes.`],
      ],
      bye: [`It's quite flat, really.`, `(Stand between him and the sea.)`],
    },
    { // a man of twenty-seven, on the Landing, who sells the Rigs' oil
      open: `"Lamp oil," says the young man, a bit wearily, and somebody going past spits. He's got a rag ready for it. "That's four since breakfast. They'll all be back tonight. They come round the side, and they've got the can under their coat, and they say, 'It's for my *mother*.'"`,
      after: `He wipes his boot. "He got the good one," he says. "Go ahead. You're all right there, he's a left-hander."`,
      back: `"I had one who spat, and he bought, and he said, 'No offence,'" he says. "I gave him his change. I'd kept it *dry* for him."`,
      asks: [
        { if: UNRULED, q: `Why do they spit?`, a: `"It's from the Rigs, and they're saying that it's the Rigs who've fouled the bay. I was *born* here. I've been round there with the launch, and there's Hamid, and he puts his hand on that engine as if it were a horse. I don't say that he didn't. I say that he'd have *noticed*."` },
        { if: NOT(UNRULED), q: `Do they still spit?`, a: `"It's gone down to about one a day. The Book's said what it's said, and that ought to be the end of it. There's one old fellow who's told me that it isn't about the oil any more. It's just that he'd got used to the *walk*."` },
        { if: NOT(F('ds_rig', 'stilts')), q: `What's it like out there?`, a: `"It's an iron island, on legs, and it never stops shaking. You get on and your teeth go. You put your tea down and it walks off. They're forty people, and they've got one onion, and they showed it to me. I had to *queue*."` },
        [`Is there good money in it?`, `"There's everybody needs a light. I put a bit by. I've got my eye on a house on Station Road, it's only had one careful owner and he was washed out of the window. But I'd want to know that they'd say good morning."`],
      ],
      bye: [`It's for my mother.`, `(Lend him a clean rag.)`],
    },
  ],
  labourer: [
    { // a man of twenty-eight, breaking up the barge
      open: `"Your go," says the man in the wreck. He's got a crowbar under one arm. There's a table down there, bolted to the floor, with a card game laid out on it. Nobody's touched it. "There were two of them playing when she struck. I've looked at both hands. He was *winning*, this one."`,
      after: `He's sat down on the wet bench in front of the cards. He doesn't pick them up. "What would you have done?" he says. "Sorry. You were asking me something."`,
      back: `"I played it out," he says. "I went round and did both of them. It was a draw. I don't think that it would have been, if they'd done it."`,
      asks: [
        [`What are you doing down here?`, `"I'm having her ribs out. It's good oak, there's a whole floor in this. There's six families got a cut of it, and there's all of the brass. Somebody said that I'd to have the table up too. I said, 'I'll do that *last*.'"`],
        { if: NOT(F('ds_light')), q: `What did she hit?`, a: `"It's a roof. It's the old hotel. Every one of them's hit it in the same place, as if there was a slot. I've been out here in all weathers, and I couldn't put a boat there if I *tried*." He runs his thumb down the crowbar. "I mean, that's just the fog," he says.` },
        [`Do you want to be out of here?`, `"I've a baby due at the end of the month. So I want a floor. I know what it is that I'm doing. I'll be lying there one night, I expect, and she'll be asleep, and I'll hear it creak; and it'll sound like somebody saying, 'Twist.'"`],
      ],
      bye: [`He'd have won it.`, `Leave them the table.`],
      when: [{ if: F('ds_light'), text: `The man in the wreck has got his crowbar across his knees. He hasn't been using it. "I said that there was a slot," he says. "I *said* it. I'd the whole of it there in my mouth, and I thought, 'I've got a baby coming.'" The two hands of cards are still on the table. He's turned them both face down.`, then: `"I've picked the cards up," he says. "They're in my pocket. I thought, that's somebody's. That's two people who thought that they'd got all night." There's only the one bench left to come out, and he's sitting on it.`, after: `"I keep on wanting to deal," he says. He's got his hand in his pocket, on the cards. "What was it?"` }],
    },
  ],
});

export const RIGS = place('ds_rigs', {
  labourer: [
    { // a boy of eighteen, at the still, new on the crew
      open: `"What's *that*?" says the boy at the still, and he grabs your sleeve. There's a hum, and there's been a hum the whole time. "It went up. Did it go up? They told me, 'You'll know it when it stops.' So I'm listening to it. I've been listening to it for nine days."`,
      after: `He has his palm flat against a pipe. He's got a look on him like someone holding his breath. "Go on," he says. "It's still going."`,
      back: `"I slept!" says the boy. "I slept right through. And then I woke up, because I'd *stopped listening*."`,
      asks: [
        [`What happens if it stops?`, `"That's the turbine. It's what does the lights, and it does the pumps; and it's what lifts the gas up that it burns so that it can lift the gas up. So if it stops then there's nothing to start it *with*. I wish they hadn't explained it."`],
        [`How did you end up here?`, `"I can't swim. I'm off the Stilts, and I can't swim, and I was always being fished out. My mum said, 'You'd best go and live somewhere *high*.' There's a rail all the way round. I've counted the bolts in it."`],
        [`What do they have you doing?`, `"I turn that tap when he nods. It's lamp oil off the top, and rig diesel off the middle; and tar's what's left, and that's me too, I have to go in with a shovel. I got a bit on my eyebrow. He says that it'll come off when the *eyebrow* does."`],
      ],
      bye: [`It's still going.`, `(Put your own hand on the pipe.)`],
    },
    { // a man of forty-two, at the still, without eyebrows
      open: `"Don't strike anything," says the man at the still. He hasn't any eyebrows. He's nothing at the front of his head at all, up to about here. "I just like to say it to people. I didn't say it to a fellow once, and he'd got a *pipe*."`,
      after: `He puts his nose over the vat, like a man over a stew. "Another ten minutes," he says. "What can I tell you?"`,
      back: `"I'd some growing back," he says. "I'd three. My wife had *named* them." He strokes the place.`,
      asks: [
        [`How do you know when it's ready?`, `"It's by the smell. It goes from cat, to church, and then there's a moment when it's just like the inside of a violin. You shut it off *there*. I tried to put it down on paper for the lad. He says that he's never smelled a violin. I said, 'Nor have I, son.'"`],
        [`Who does it all go to?`, `"There's a tanker comes for it, once a month, from the guild. And there's the lamp oil and the tar, which goes over to the Stilts. They'll buy it, and they spit when they do. We've their fish back, and it tastes of us. It's a sort of *marriage*, when you look at it."`],
        [`Have you ever wanted to do something else?`, `"I'm from a long line of men with no eyebrows. My dad had a go at farming. He got a bucket of dirt, and he sat and looked at it. He said that it didn't *do* anything."`],
      ],
      bye: [`(Pat your pockets.)`, `Cat, church, violin.`],
    },
    { // a man of twenty-seven, on the deck, with the onion
      open: `"You can look," says the man, "but you can't breathe on it." He's got a paint tin, full of dirt; and out of the dirt, about as long as your finger, there's something green. "That's an onion. That's the only one there is, in thirty miles, in *any* direction."`,
      after: `He's turned the tin an inch, to follow the sun. "You've got till the hooter," he says. "There's a queue."`,
      back: `"There's a bulge," he whispers. "I moved the dirt a bit, with a match. I've seen its *shoulder*."`,
      asks: [
        [`Where did you get the soil?`, `"It was a present! I had it off a man on the tanker. It took eleven months, he'd bring me it in his boots. There's a bit of everywhere in that. I think that this side's Openfield. There was a *worm*. He was only with us for a week, but I've never known a deck so happy."`],
        [`What happens when it's ripe?`, `"We had a meeting. There's some who say soup, and it'd be forty spoons; and there's them who say that you let it go to seed. And old Rafa stood up. He's never said a word in one of those before. He said, 'I'd like to *cry* at it. The right way. With a knife.'"`],
        [`Couldn't you grow more?`, `"You'd want a yard of ground. There isn't one. It's all steel, and it's all salt, and it's all shaking. That's why they carry on about it so over at the Stilts, how we'd sell our mothers for a yard of soil." He considers it. "I'd want to see the soil," he says.`],
      ],
      bye: [`(Breathe out, over your shoulder.)`, `Give it my best.`],
    },
    { // a woman of twenty-nine, on the deck, signalling
      open: `"Long, short, short," says the woman on the deck. She's got a lamp with a tin lid, and she's working it at the horizon. You can just see the Stilts. "I'm not doing anything. It's *maintenance*." A very small light over there goes long, short, short.`,
      after: `She has got the lamp behind her back. It's shining out on both sides of her. "What maintenance?" she says. "I mean, what?"`,
      back: `"It was his *brother*," she says, "on Tuesday. He'd got hold of the lamp. He told me that his feet smell. I'd said some very personal things by then."`,
      asks: [
        [`Who's that at the other end?`, `"Nobody. He mends nets." She's as red as a flare. "He's on the end of the Gut. I've met him the once, off the launch, and he spat, because they've got to; and then he looked so *worried* in case it had landed on me."`],
        [`Don't your people get on?`, `"My own mother was a Stilts girl. Don't you tell anyone. She came over on the launch with a hen under her coat, and she said, 'Well, I'm here now.' They crossed her out of the Book. She used to stand just about there, on a clear night. She said that she was looking at the *weather*."`],
        [`What do you say to each other?`, `"It takes so long that you've got to leave out all the rubbish. I got three words last night, and it took him an hour, with the fog coming and going." She opens the lid, and she shuts it. "I'm not going to tell you what they *were*," she says.`],
      ],
      bye: [`(Look at the weather.)`, `Very good maintenance.`],
    },
    { // a man of forty-four, in the mess, who cooks mackerel
      open: `"It's not mackerel," says the cook, and puts down a plate. It's mackerel. "It's a *loaf*. It's mackerel loaf. Yesterday was mackerel in the hole. I've got a book with two hundred and six in it, and I did them a cake, on Leila's birthday, and nobody's ever talked about it since."`,
      after: `He watches the fork go all the way up. "Is it the texture?" he says. "Never mind. Ask me. I'm used to it."`,
      back: `"Two hundred and seven," he says. He's got a look in his eye. "I can't tell you yet. It's *setting*."`,
      asks: [
        [`Is there nothing else to eat?`, `"There's a tin comes with the tanker, if they've remembered. There's the onion, but there'd be blood. So it's mackerel. The guild brings us some tablets for our teeth. I put one of those in, once. It was the only time that anyone's come up for *more*."`],
        [`What's the worst that you've made?`, `"There was the jelly. I'd got it to stand up. It had an eye in it, just the one, for effect; and we've a deck here that's never still, you see. It *followed* people. I threw it over the side, and Sun-hee says that it's still down there."`],
        { if: FOUL, q: `Do they ever thank you?`, a: `"They moan. They moan every night, from the minute they sit down. And I had the flu, and there was nobody cooked, and they all came and stood outside my door. Forty of them, in their socks. One of them said, 'We don't know what to *say* about it, if there isn't any.'"` },
      ],
      bye: [`(Eat it all. Look him in the eye.)`, `It's the best loaf I've had here.`],
      when: [{ if: CLEAN, text: `"Taste that," says the cook, before you're through the door. It's mackerel, on a plate, by itself. He hasn't done anything to it at all. It tastes of mackerel. "It's come in *clean*," he says. "It doesn't want me. I just stood there with my book." He sits down, a bit lost. "I might do them a sauce," he says.`, then: `"Two hundred and eight," he says, and he holds up the page. "It's just called 'Mackerel'. I've not put anything under it. They had it last night, and there wasn't one of them *moaned*." He shuts the book. "I went and stood outside for a bit," he says.` }],
    },
    { // a man of fifty-two, in the mess, who hasn't been ashore for twenty years
      open: `"Double six," says the man, and puts it down; and the whole table gives a shiver, and the double six walks off to the left. "You've got to *aim*," he says. "You allow for it. I went ashore once, and I put my cup down, and it just stayed there, and I felt sick."`,
      after: `The dominoes have started to creep. He puts out a forearm, not looking, like a man shutting a gate. "I'm with you," he says.`,
      back: `"I won," he says. He's looking under the table. "I had it there. I'd only to put it *down*."`,
      asks: [
        [`When were you last on land?`, `"It'd be twenty years. I went to bury my dad. I lay in a bed, and there was nothing in it! There wasn't a hum, there wasn't a tremble. I thought that I'd died, and it was *him* who'd be coming to the funeral. I sat up all night with my hand on the kettle."`],
        { if: ALL(FOUL, NOT(F('ds_hamid'))), q: `Is it true that she's failing?`, a: `"Hamid says that she's tired. His girl says she isn't. I'm only on pipes. But I've known her for thirty years, and there's tired, and there's *bled*. I'd not say that in front of him. He'd got his hand on that desk when he was four years old."` },
        [`Would you ever leave?`, `"Where'd I go? I've got a wife in the ground, on the end of a beach, and a son who's in the city, and he's something in lamps. He sent me a likeness. He's stood there in a street." He gets a tile back by its corner. "He's got his feet *apart*," he says. "He doesn't know that he's doing it."`],
      ],
      bye: [`(Allow for it.)`, `Keep your feet apart.`],
      when: [{ if: F('ds_valve', 'shut'), text: `"Double six," says the man, and he puts it down; and it goes off along the table at a fair lick, and he catches it in his cap. "She's got it *back*," he says. "They were hardly moving, since the thaw. I didn't like to say. I've been playing on a *flat* one."` }],
    },
  ],
  tech: [
    { // a woman of thirty, in the mess, who minds the flame
      open: `"Can you keep something to yourself?" says the woman at the end of the table. She's got soot in the lines of her hands. "I look after the flare. The one that's not gone out in ninety years. They bring the *children* to see it." She pulls her chair closer. "It went out," she says.`,
      after: `She keeps looking up, at the ceiling, at where the flame would be. "Ask me something ordinary," she says.`,
      back: `"I've told the cook," she says. "I had to, it was just coming *out* of me. He said, 'I know. I saw it. I thought that it was me.'"`,
      asks: [
        [`When did it go out?`, `"It was in March. It was forty-one seconds. There was a sort of cough; and I looked up, and there was the *sky*. I'd never seen it from there. There were stars in it. I had the lighter in my hand, and I'm ashamed to tell you, I stood there and I looked at them."`],
        [`What did you do?`, `"I lit it. It went up like a door slamming, and I'd got no fringe. And I came down the ladder. They were all sat here, eating; and Rafa said, 'It went a bit dark,' and I said, 'It's the *wind*.' And they said it all back to me. 'It'll be the wind.' It's a very big thing to have in a mess."`],
        [`Does it matter?`, `"It's how they set their boats. It's what you see from your cradle. 'As long as the flame's lit.' So it's just me who knows, that it can go out, and nothing happens, and you can light it again." She thinks about that. "It ought to be a *comfort*," she says.`],
      ],
      bye: [`It was the wind.`, `(Look up at the ceiling.)`],
    },
  ],
});
