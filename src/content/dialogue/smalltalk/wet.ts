import { ANY, F, NOT, place } from './lib';

/** The Wet: Sawtown on its lake, and Low Landing on its river. */

const TRUTH = F('nw_feud', 'truth'), BURNED = F('nw_feud', 'burned');
const EVEN = F('nw_river', 'even'), FIRES = F('nw_houses', 'told');

export const SAWTOWN = place('nw_sawtown', {
  settler: [
    { // a man of twenty-nine, on the boom, who can't stand on dry land
      open: `"Come out here if you want to talk," says the man on the logs. He's dancing a bit, from foot to foot, without looking. "I can't do it over there. It doesn't *move*. I've eleven years on the boom, and I step off onto the street and I'm sick in a bucket."`,
      after: `A log rolls under him, and he rolls it back, as you'd settle a horse. "Where were we?" he says.`,
      back: `"I went to a wedding," he says. "I'd to hold on to the wall for the vows. They thought that I was *overcome*."`,
      asks: [
        [`What do you do out here?`, `"I walk them home. Crow's foot goes to the north pens, that's the Ridge; and it's a hook for the Bottoms, and they go south. You read it off the butt with your toes. Berit's up at the head, calling. She's not called one wrong in forty years. She's called it *rude*, once or twice."`],
        [`Where do you sleep?`, `"I've a hammock. I had a bed. I lay there, and I could feel it, just *being* there." He shifts his pole. "The wife rocks it with her foot," he says. "She does it in her sleep. She says that she's had two children, and neither of them was as much trouble."`],
        [`Could I get a morning's work?`, `"Ask Berit. It's four hours with a pole, and she'll pay you whether you're any good or not. You'll go in once. Everybody does. Go in on the *lake* side. If it's between two logs then you want to breathe in first, and be thin."`],
      ],
      bye: [`I'll stay on the bank.`, `Sleep well. Swing well.`],
    },
    { // a man of twenty-five, on the boom, who can't swim
      open: `"Keep your voice down," says the sorter. He's the neatest walker on the boom; you'd been watching him. He's not got a splash on him. "They think that I'm *gifted*. It's been seven years. I've never been in, not once." He looks at the water. "I can't swim," he says.`,
      after: `He's stood quite still, in the very middle of the widest log there is. "I'm fine," he says. "Go on. I'm just not going to *turn round*."`,
      back: `"They've asked me to teach the little ones," he says. He's rather pale. "I said that I'd do the *theory*."`,
      asks: [
        [`Couldn't you learn?`, `"Who'd I ask? I've got a name. They call me 'the Heron'. There's men who bring their *sons* to look at me." He wipes his hands down his trousers. "I went out by night, to the shallow end, by the Bottoms' camp," he says. "I got in up to here. And there was somebody else there, doing the very same thing. We nodded."`],
        [`Who was it?`, `"I'm not saying. He's a tug hand. They've none of them got it, you know, on the river. They'll tell you that it's better not to; it only makes it take longer." He tries out a laugh. "He's got as far as putting his *face* in," he says.`],
        [`What's out there, past the boom?`, `"It's just the Water. It goes up to the dam. There's a street under it, there's a steeple, on a still day you can catch your pole on it. My gran knew who'd lived there." He takes a very careful step. "She couldn't swim either," he says. "She said it'd be like *calling* on them."`],
      ],
      bye: [`You're a marvel. I'll say so loudly.`, `Face first. Good luck.`],
    },
    { // a boy of thirteen, on the street, half Ridge and half Bottoms
      open: `The boy's got a crow's foot drawn on the back of one hand, in tar, and there's a hook on the other. "That's my mum," he says, and holds one up, "and that's my dad." He puts his hands in his pockets. "I've got to remember which one to *wave* with," he says.`,
      after: `"I'm waiting for my gran," he says. "She's the one who isn't eating in there." He kicks at the rain. "What?"`,
      back: `"I shook somebody's hand with the wrong one," he says. "He looked at it, and he went and washed."`,
      asks: [
        { if: NOT(ANY(TRUTH, BURNED)), q: `Which side do you sit on?`, a: `"I sit on the *step*. Dorit brings it out to me. It's the Ridge on the left, in there, and it's the Bottoms on the right. I went in and I sat in the middle, once, on the floor. I only wanted to see. And it went really quiet; and then there was somebody on both sides who budged *up*."` },
        { if: NOT(BURNED), q: `What do you do all day?`, a: `"I write for Berit. She shouts them and I put them down, it's a foot or it's a hook. I do four hundred, and my hand goes dead. I like it. It's all just marks. You can put one next to the other one, in the *book*, and nobody burns anybody's shed."` },
        [`Have you ever ridden the drive?`, `"That's the chute, it comes out from under the mill. It's twenty Tolls if you stay up all the way in to the boom. I'm not to. I'm not to till I'm sixteen." He's looking at it. "I did it on Thursday," he says. "I went under, and it was all *green*. Don't tell my gran."`],
      ],
      bye: [`(Wave. With both hands.)`, `I won't tell her about Thursday.`],
      when: [{ if: BURNED, text: `The boy's got a crow's foot on the one hand. The other's in his pocket, and he's keeping it there. "My dad's gone off down the river with them," he says. "He said that I'm to look after my gran. And she said that it's *her* who's to look after *me*." He sniffs. "Somebody's got it wrong," he says.`, then: `He takes the hand out of his pocket for you, quickly, and puts it back. It's still there, the hook. It's been gone over again in fresh tar. "It's so he'll know me," he says. "When he comes. I'll have got *taller*."`, after: `He looks down the river, and then he looks as if he hadn't. "What?" he says.` }, { if: TRUTH, text: `The boy's washing his hands in the horse trough. There's a crow's foot on the one and a hook on the other, and neither's coming off. "It's one table now," he says. "I went in, and I didn't know where to *sit*. There were too many places." He holds them both out to look at them. "I might just leave it," he says.`, then: `"I've rubbed one off," says the boy, "and I can't remember which it was." He shows you. It's only a smudge. "I asked my gran, and she had a look, and she said, 'Well, which hand do you *eat* with?'"`, after: `"I'm waiting for my gran," he says. "She's in there. She's having *thirds*." He kicks at the rain. "What?"` }],
    },
  ],
  labourer: [
    { // a man of fifty-one, at the mill, deafened by the saw
      open: `"Say it to my *face!*" shouts the mill hand, smiling. He turns you round by the shoulders until you're in the light. "It's the saw! I've not heard a thing in twelve years! I do it all off your mouth! You've had *onions!*"`,
      after: `He's watching your lips with great attention. "'What do you do here?'" he shouts. "Is that what you were going to ask? It's what they all *ask!*"`,
      back: `"You were talking about me!" he shouts. "Last time! As you went out the door! You said I was *nice!*"`,
      asks: [
        [`What's Halvard like to work for?`, `"He's a lovely man! He sings! He does it all day, he's got his head back, you should see it, it's *beautiful!*" Behind him another mill hand catches your eye, and very slowly shakes his head. "They all say that I don't know how lucky I am!" shouts the deaf man.`],
        [`Does the saw always run this slow?`, `"It's the race! It's down off the lake, and there's a dam up there and an old woman sat on it! You can feel it in your feet! It ought to be a sort of a *hum!* It's been more of a *walk* since I was a lad! We get half the boards we should!"`],
        [`Do you miss it, hearing?`, `He doesn't shout this one. He doesn't seem to know that he hasn't. "I miss the rain," he says. "I can see it. I've got it all down my neck. And it's like a person who's come in, and won't *speak* to you." He slaps you on the back. "Onions!" he shouts.`],
      ],
      bye: [`(Mouth it: you're nice.)`, `(Shake your head, very slowly, at nobody.)`],
    },
    { // a girl of seventeen, at the mill, who reads the rings
      open: `"Come and see," says the girl in the sawdust. She's got her nose nearly on the end of a log, and a pin in her hand. "You count in from the bark. That's me, that's a wet spring. And that's my mum. And you go in, and in, and it's *there*." It's a thin black line. "That's the Burn," she says.`,
      after: `She licks a finger, and wipes a bit of the wood so it goes dark and clear. "You can do yours," she says. "How old are you?"`,
      back: `"I did a really big one," she says. "I got to somebody called *before*."`,
      asks: [
        [`What does it look like, after the black?`, `"It's nothing, there's six or seven where you can't put a pin between them. It just held its *breath*. And there's a little one, and then there's a bigger one. I showed it to Arvid Brandvold, off the Ridge. He put his great thumb on it. He said, 'That's how it's done, is it?' and he went off up the hill."`],
        [`Do you keep any of them?`, `"I'm not meant to. It's all to go for boards. I had a slice of one, and it's my gran's, it's got her year in it. She has her tea off it. She puts the cup down on the day that she got *married*."`],
        [`What's further in?`, `"It gets very close, and very even. It's hundreds. There was nobody looking at them, and they were doing it all the *same*." She's moving the pin, a hair at a time. "There's a bit of metal in this one," she says. "Somebody hung a gate on it. It's grown right round. It's still got the *latch*."`],
      ],
      bye: [`(Find your own year.)`, `That was a good spring, then.`],
    },
    { // a man of thirty-nine, at the foot of the chute, who fishes out the riders
      open: `"That's not a jump, that's a *fall*," says the man with the long hook, to the lake. There's nobody in it. He's practising. "I get them out. They come down that chute on a log, stood up, for a bet, and they go in just about there. I've had ninety-one. I've had one of them nine *times*."`,
      after: `There's a row of hats on pegs behind him. They're all still wet. "They never come back for them," he says. "What did you want?"`,
      back: `"I had a lad on Thursday," he says. "He'd be thirteen. He'd got something drawn on his hands. I never *saw* him, if anybody asks."`,
      asks: [
        [`Has anyone ever stayed up?`, `"There's four. There was a woman, she'd a basket on her arm. She'd come to see if there was any fish. She got on it by *mistake*. She came all the way in to the boom, and she stepped off; and she said, 'Is it far to the shop?' There's a lot of men gave up drink that night."`],
        [`What's it pay?`, `"It's twenty Tolls if you get in dry, and Berit has it in a tin. And you'll get five for giving us a laugh. I've a bit of advice, and nobody takes it. Don't look at your feet. You look at the *hat pegs*. You'll be seeing them soon enough."`],
        [`Do you ever have a go yourself?`, `"I've a bad knee." He pokes at the water. "I was going to," he says. "I'd be twenty. I was stood up there, and I thought, 'If I go in, who'll get me *out?*' So I came down, and I got a pole. My wife was in the crowd. She says it's the only sensible thing she ever saw a man do in public."`],
      ],
      bye: [`(Count the hats.)`, `If I go in, it's a brown one.`],
    },
    { // a woman of fifty-eight, on the street, Ridge-born and Bottoms-wed
      open: `"I'm eating in the *rain*," says the woman, over a bowl, "since you're looking. It's Ridge on the left, in there, and Bottoms on the right. And I was born up that hill and married down on that shore. So I've had my dinner stood up since the winter before last. It's mostly water by the time that I get to the *carrots*."`,
      after: `She tips a bit of the rain out of the bowl, and goes on. "That's my grandson, there," she says, "drawing on himself. What is it?"`,
      back: `"Dorit put a chair out here for me," she says. "It's *warped*."`,
      asks: [
        { if: NOT(ANY(TRUTH, BURNED)), q: `What do they say it's about?`, a: `"There was a boy killed, on the boundary. It was a tree. You'll hear whose fault that was; you'll hear it from the left, and then from the right. I'd known him in his pram. I took a cake up the hill, and I took one down to the shore. I got them both back. They'd neither of them cut it."` },
        { if: NOT(ANY(TRUTH, BURNED)), q: `Whose side is your husband on?`, a: `"He's a hook. He's on the flats, he's slow, and he's patient, and he talks to mud. And my brother's a crow's foot. They used to go fishing. They've a boat between them, it's down there; and it's two years, and neither one'll be seen going near it. I bail it. I don't let on to *either* of them that the other hasn't asked."` },
        { if: NOT(ANY(TRUTH, BURNED)), q: `Where's safe to walk, for a stranger?`, a: `"You're all right. It's only us that we hate. Stop in at Dorit's, she's got a dry room, mostly. I'd not go down by the skid camp after dark, though. There's been a shed go up already, and there's lads up that hill who can't see a thing without wondering how it'd *burn*."` },
        { if: TRUTH, q: `Is it really over?`, a: `"They've stopped. It's not the same. There's a man in there passed me the bread, and I know what he did to my cousin's shed; and he knows I know. He cut me the *crust*." She considers it. "It'll do," she says. "You can go a long way on a crust."` },
        { if: BURNED, q: `Will they come back?`, a: `"They'd want something to come back to. It's all black, down at the skid camp. You can smell it when the wind's off the lake." She wipes the rain off her face. "He took his good boots," she says. "You don't take your good boots, if you're going to be home for your tea."` },
      ],
      bye: [`(Hold your coat over her bowl.)`, `Mind you find the carrots.`],
      when: [
        { if: TRUTH, text: `"I'm eating *indoors*," says the woman in the cookhouse, with her mouth full and her elbows out. "That's my brother, and that's my husband. They've not spoken. They both of them went to pass me the salt." She has to stop chewing. "They've gone out to look at the boat," she says. "They found it *dry*. They're each of them blaming the other."`, then: `"They've put it in the water," she says. "The *boat*. The two of them. It's not been in for two years, and it went down like a bucket." She's got a spoon, and she's pointing with it. "They were up to their necks. I've not heard them laugh like that since I was *married*."`, after: `She's got both elbows on the table, and there's a roof over it. "I'm stopping in here till I'm dry," she says. "What is it?"` },
        { if: BURNED, text: `The woman's standing outside the cookhouse in the wet without a bowl. "They've gone down the river," she says. "All of the Bottoms. My husband had his boots in his hand. He said, 'You're Ridge, Carla. They'll not touch you. You stop with the boy.'" She's looking at the lake. "It's a dreadful thing," she says, "to be *safe*."`, then: `"I've had a letter," she says. "It came up on a barge. He's not a man for letters. It says, 'Carla. There is mud here.'" She has it inside her dress, out of the wet. "That's a *good* letter," she says. "You'd have to know him."`, after: `She looks at the water, and then at the path, and then she looks for the boy. "Go on," she says. "I'm listening."` },
      ],
    },
    { // a woman of nineteen, at the cookhouse, who keeps the book on the stew
      open: `"What's in it?" says the young woman, and she pushes her spoon at you. "Go on. I'm running a book. It's a Toll a guess. I've got 'otter' at nine to one. I've had it every day for three years, and I've written it all down, and I've had 'meat' a hundred and six times, and I've had '*a* meat'."`,
      after: `She's holding a bit up to the lamp on the end of a fork. It isn't giving anything away. "It's got a *grain* to it," she says. "Yes?"`,
      back: `"It was *chicken!*" she says. "It was on a Tuesday. There was a riot. There was nobody'd bet on that."`,
      asks: [
        [`Doesn't the cook tell you?`, `"Dorit? She'll say, 'Food.' I got her a drink, on my birthday. I said, 'What's the brown?' And she had a look round, and she got up close. She said, 'It's what's left when you've taken out the *green*.' I've had that looked at by three different people."`],
        [`Is it any good?`, `"It's lovely. That's what gets you! It's sixty people, and there's not a one of them goes away hungry, and they none of them speak to each other, and it's all out of the same pot. I had an old boy of the Ridge say that it's got *better* since the Bottoms stopped coming over. They'd not stopped. They were sat behind him."`],
        [`What do I get if I'm right?`, `"There's forty Tolls in the tin, now. It's never been won." She drops her voice. "I think that she *knows*," she says. "I was one out, on Friday. I'd got the turnip, I'd got the barley; I'd got the eel. And she came by, and looked at my paper, and she went and put something in it."`],
      ],
      bye: [`Otter. A Toll on otter.`, `I'd sooner not know.`],
    },
    { // a man of twenty-five, on the Ridge, who plants one for every one he fells
      open: `"Don't step there!" says the faller. You look down. There's a stick, with a rag on it, and there's something next to it that's as tall as your thumb. "That's a *tree*. It's a fir. I put one in for every one I've had down. It's four hundred and nine. They've trodden on about four hundred."`,
      after: `He gets down on his hunkers, and pushes the wet earth up round it with a knuckle. "It'll be ready in eighty years," he says. "I'm in no *rush*. Go on."`,
      back: `"I went round them all, in the wind," he says. "I'd a lamp. I was telling them it'd be all right. I heard somebody *laugh*."`,
      asks: [
        [`What do the crew say?`, `"They call me 'Mother'. They put a bonnet on my peg. Arvid came up behind me, that's the foreman, and he's not a man who says things. He stood there a while. He said, 'It wants to be in a bit deeper.' And he got his great axe out, and he made the hole with the *handle*."`],
        [`Is there much left to cut?`, `"You look up there. That was all trees, when my dad was on it. It was that dark that you'd want a lamp at noon. We're over the top, now, we're going down the back. There's nobody says it. You just notice that you've got further to walk for your *work*."`],
        [`Will you see any of them grown?`, `"No. I'll be a hundred and five." It doesn't appear to bother him. "Somebody'll come up here to cut that," he says, "and he'll be hot, and he'll sit down against it to have his bread. And he'll think, 'What's this doing in a straight *line*?'" He's grinning. "That's me," he says. "I'll have got him."`],
      ],
      bye: [`(Step very carefully.)`, `Four hundred and ten.`],
    },
    { // a man of thirty-four, on the Ridge, on the left end of a two-man saw
      open: `"It's him you want," says the big man on the stump, and nods at the other one. "I'm only the left. He's the right. We've had the one saw for nine years. You pull, and then you let *go*. You never push. There's people who've been married for thirty years who've not got the hang of that."`,
      after: `He's got a file, and he's going along the teeth. He only does the half of them, and he passes it across. "Yes?" he says.`,
      back: `"We did a big one," he says. "It was four hours. There was a bit in the middle when I'd have sworn that there was only the *one* of us."`,
      asks: [
        [`What do you talk about?`, `"We don't, there's no call to. It comes down the saw. I know when he's had his breakfast. I knew that his mum had died. I felt it go, he pulled, and there was nobody on the *end* of it. And I stopped, and I said, 'Go home, Ren.' He'd not said a word to me. He'd not known that he knew."`],
        [`Is something wrong now?`, `He looks to see where the other one is. "He's off," he says. "He's got a berth on the barge. He's not told me. It's been in the saw since *Monday*. It's gone all polite." He works the file along. "I'm not going to say anything," he says. "I'm just giving it a bit more on my side. So he'll not think he's heavy."`],
        [`Who'd you saw with, if he went?`, `"There's a lad. He pushes." He blows the dust off the teeth, and he holds it up, and looks along it to where the other handle is. "I'd have to start him off on something small," he says. "A *shelf*."`],
      ],
      bye: [`You pull, and you let go.`, `(Say nothing to the right.)`],
    },
    { // a man of thirty-two, on the Ridge, on the right end of the saw
      open: `"Is he looking?" says the man on the other side of the stump. He's got a face like a guilty dog. "I've got a berth. It's on the barge, it's Friday, down to the city. I've had it in my boot since Monday. I'm going to tell him. I'm just waiting until he's in a good *mood*. He's been so nice."`,
      after: `The file comes across to him, and he takes it without looking up, and starts on the next tooth. "He's always done the hard end," he says. "He thinks that I don't *know*."`,
      back: `"I've not gone," he says. "It rained."`,
      asks: [
        [`Why do you want to go?`, `"I've never been anywhere! I'm thirty-two. I've seen the one hill, and I've cut it *down*. There's a street down there that's all lamps, they say, and it's lit all night, and you can get noodles. I've had the word in my mouth all week. '*Noodles*.' I said it out loud on the back-cut. He thought that it was a warning."`],
        [`What are you afraid he'll say?`, `"He'll say, 'All right, then.' He'll carry my bag down for me." He turns the file over. "I could stand it if he'd *shout*," he says. "I dropped a tree on his dinner, once. He looked at it. He said, 'I wasn't hungry.' We'd been up since four."`],
        [`He could go with you.`, `He stares at you. His mouth's come a little bit open. It has very clearly never once crossed his mind. "What, *both* ends?" he says. He looks across the stump. The big man's looking carefully at nothing. "He'd need a hat," says the man on the right.`],
      ],
      bye: [`Tell him before Friday.`, `Noodles. Mind your heads.`],
    },
  ],
  street: [
    { // a man of twenty, in the cookhouse, thrown out by his wife over a chair
      open: `"I've not *left* her," says the young man. He's got a bedroll under his arm, and he has a way of saying it as if you'd asked. "I'm only sleeping here. It's me and three others off the Row, we've all been put out. It was over a chair. I said that it was a nice chair. It'd been her *mother's* chair."`,
      after: `He's got his boots off by the range, and he's bending his toes, one after the other, and looking pleased with them. "Go on," he says. "I'm not doing anything. That's been *mentioned*."`,
      back: `"I took her some flowers," he says. "She had a look at them. She said, 'And where are they going to *sit*?'"`,
      asks: [
        { if: NOT(FIRES), q: `What's the Row like?`, a: `"It's thirty houses and a handrail. There's a lot of folk poorly. It's their feet, they go dead, you'll see them holding on to things. They say that it's the well." He wiggles his toes at you. "Mine were as bad as anybody's, and they've come *back*," he says. "I put it down to not being shouted at."` },
        { if: NOT(FIRES), q: `Can't you just apologise?`, a: `"I did! I said, 'I'm sorry about the chair.' She said, '*What* about the chair?' So I'd got to have a guess at it. I was stood there, in the rain. I said, 'It's got nice legs?'" He shakes his head. "I'd been doing quite well up till then," he says.` },
        [`What's it like, living at Dorit's?`, `"It's warm. She'll have you peeling, but there's always a pot on, and it's good alder on the fire, it doesn't half burn. I sleep like a log. There's one of us who snores, and he's a baritone. We've been asked if we'd do the *wedding*."`],
      ],
      bye: [`It was a lovely chair.`, `(Practise the apology with him.)`],
      when: [{ if: FIRES, text: `"She came and *got* me," says the young man with the bedroll. There's a woman on his arm, walking on somebody else's feet. "It was the wood, the whole time, it was in the *grate!* If she'd not put me out I'd have been as bad as her. So I was right about the chair." She looks at him. "In a way," he says.`, then: `"She's moved in," he says. "*Here*. We all have, it's the whole of the Row on Dorit's floor. I'm in between her and the baritone." He can't say it without grinning. "She walked up there and back, to have a look at the house. She told me off the whole way."` }],
    },
  ],
});

export const LANDING = place('nw_landing', {
  trader: [
    { // a man of thirty-two, on the quay, who sells the guild's syrup
      open: `"It's a *deficiency*," says the man with the tray, before you've sat down. It's all brown bottles. "It's what you've got. It's in the feet first. It's six Tolls, it's the guild's own, and you take a spoon at night. It's done wonders for *me*. I couldn't sell a thing before."`,
      after: `He has a pull at one himself, and holds it up to the light. "That's nearly half a one that I've had today," he says. "I'm *extremely* well. Yes?"`,
      back: `"I've put on a stone," he says. "It's all health."`,
      asks: [
        [`What's in it?`, `"I don't ask. It comes in a barrel." He looks along the quay to see where the Factor is. "It's treacle," he says, very low. "It's treacle, and there's a bit of something to make it nasty. They've got to think that it's doing something. I tried it on them without; and they brought it back, and said it was *nice*."`],
        { if: NOT(FIRES), q: `Who buys it?`, a: `"It's Sawtown, mostly. There's a street up there with bad feet. They walk down here, holding on to each other. I had an old lady kiss my hand. She'd had nine bottles." He puts the cork back, and it takes him some time. "I gave her the tenth," he says. "I said it was on the *guild*. I put the six in myself."` },
        [`Doesn't that trouble you?`, `"I've a boy with a chest. He's on the guild's doctor. You'd be amazed what a man can swallow." He looks at the bottle in his hand. "I thought that I'd have to stop when I'd got used to the taste," he says. "And then I *did* get used to it."`],
      ],
      bye: [`I'll keep my feet.`, `Try them on plain treacle.`],
      when: [{ if: FIRES, text: `"I can't *shift* it," says the man with the tray. "They've had word from Sawtown. It was in the *firewood*." He doesn't look as put out as you'd expect. "That old lady came by. I thought that she'd come to hit me. She said, 'You looked so worried, dear. I only bought it to cheer you *up*.'"`, then: `"I've gone into socks," says the man. He's got a tray of them, and the bottles are underneath. "I sold three pair. And they went off, and they came back by, and they'd got *warm feet*. It's true. It's only what it says on the card." He's quite shaken. "You could do it for years," he says.` }],
    },
    { // a man of forty-six, by the hulk's end of the quay, who sells what floats
      open: `"Is that yours?" says the man on the quay. He's got a hat on the end of a boathook, and it's running with water. "It'll fit you. It's three Tolls. If it *is* yours then it's four, on account of the sentiment. It all comes down here. You lose it up there, you buy it back off me."`,
      after: `He's got it all laid out on a sheet: there's one boot, and a kettle, and there's half of an accordion. "I had a door on Tuesday," he says. "It *knocked*."`,
      back: `"I'd a man bought his own coat back," he says. "He tried to beat me down. He said it'd got *wet*."`,
      asks: [
        [`What's the best thing you've had?`, `"There was a cradle. It was coming down, end over end, in the spring flood; and there's half the quay in up to the waist. We got a rope on it. And it was a cat. It was lying there, with its paws crossed. I've still got it. It thinks that I'm the *staff*."`],
        [`Do you ever get anything back to people?`, `"There's a bottle comes down, every month, there's always a letter in it. It's from somebody at the dam. It says what the weather's doing. It says, 'If you find this, I hope that it's dry where you are.' I write back. I've got to walk a day upriver to put it *in*."`],
        [`What does the river take that it doesn't bring back?`, `He considers it. He has a look at the row of single boots, from the left to the right. "The other one," he says.`],
      ],
      bye: [`(Check your own hat.)`, `I hope it's dry where you are.`],
    },
  ],
  settler: [
    { // a man of thirty-two, on the quay, who has yet to fall off the plank
      open: `"I haven't fallen off it," says the loader. He's got a crate on his shoulder, and he's looking at a plank. "*Everybody* falls off the plank once. Bao Tran says so. I've been here for four years, I've been over it nine times a day. It's *coming*. I've not had a good night's sleep since I started."`,
      after: `He puts one foot on it, and takes the foot off again. "You go first," he says. "What was it?"`,
      back: `"I thought that I'd just get it *over*," he says. "I went up there, and I jumped. I landed in a boat."`,
      asks: [
        [`What's the work like?`, `"It's coming down off the boats at six, if there's a boat. It's timber, and it's oil, and there's whatever the guild's got a sheet over. You don't lift up the sheet. They'll dock you for the looking. And they'll do you double if you've *seen* anything."`],
        { if: NOT(EVEN), q: `Why's the river so low?`, a: `"It's the dam. There's an old woman up there at Ashby, she's got the tap, and she's sat on it. She lets a bit go at noon. The barges have to come in half empty, or they'd be on the bottom. And you pay the whole of the mooring. It's *Pryce* who's got the only straight back on this quay."` },
        [`Where can I sleep here?`, `"There's the guild's doss house, and you'll have company. Or there's the old hulk, that's Bao's, and it's twenty-five for the week, and it's dry. You've only got to go over the *plank*." He's looking at you with real sympathy. "I'd take your boots off first," he says. "They all say that they wish they'd done that."`],
      ],
      bye: [`(Go over the plank. Look back.)`, `It'll come when you're not expecting it.`],
      when: [{ if: EVEN, text: `"I've *done* it!" says the loader. He's soaked to the skin, and shaking hands with everybody. "The river's come up, and the plank's gone all steep. I'd got a crate of eggs, and off I went!" He's got hold of your hand now. "Four *years*," he says. "I'm going to go home and sleep like a baby."`, then: `"I went over it this morning with my eyes shut," he says. "I *slept*. I slept for eleven hours. I'd no idea that you could." He looks at the plank as a man looks at his old schoolteacher. "It's only a bit of wood," he says.`, after: `He's halfway up the plank with a crate on him, and he turns right round on it to talk to you. "What was it?" he says.` }],
    },
    { // a woman of fifty-one, on the quay, once married to a bargeman
      open: `"We're waiting on the barge," says the woman on the bollard. She's got her arm through another woman's arm. "This is Nita, she's his wife. I'm Nia. I'm his wife as well. He'd got the one at this end of the river, and he'd got one at the *other*. We've eleven years, the each of us. He was very regular."`,
      after: `"He'd bring me a cheese," she says, "every fortnight. And I found out that he'd got it off *her*."`,
      back: `"She's moved in," she says. "It's worked out so much *cheaper*. We've only got to buy the one cheese."`,
      asks: [
        [`How did you find out?`, `"He called me by it. 'Nita.' I said, 'It's Nia.' He said, 'That's what I said.' Eleven years, I'd thought that he'd got a bit of a *cold*. So I got on the barge. I went down there with a rolling pin; and she'd opened the door, and she'd got my own *curtains* up."`],
        [`What are you going to do when he comes in?`, `"We're only going to stand here." She gives a little shift along the bollard, and the other one does too. "That's all. We'll be just like this. He'll come round that bend, and he'll have his cheese; and he'll see the *one*, and he'll wave." She smiles at the river. "I want to see his arm stop," she says.`],
        [`Is the barge often late?`, `"It's the water. They can't come up till the dam lets some down, and then it's all of them at once. There's a card up. It says six." She has a look round at the light. "It's been six for three *days*," she says. "He'll be on the mud, somewhere. He'll be telling them that he's got to get home to his wife."`],
      ],
      bye: [`(Stand next to them for a bit.)`, `I want to see it too.`],
    },
    { // a woman of forty-eight, on the quay, also married to the bargeman
      open: `"She'll have told you that she's the first," says the woman on the bollard, very comfortably. "She's got the ring, and I've got the *receipt*. I was that angry. I'd got the poker down. And there was this poor soul on the step, all over mud, and she said, 'Have you got a Tuesday cardigan?' I'd *knitted* it."`,
      after: `She's knitting now. It's got one arm that's a good deal longer than the other. "It's for him," she says. "I'm not putting a *neck* in it."`,
      back: `"I'd a letter from him," she says. "It'd come to the both of us. He's put 'Dear', and then he's left a *gap*."`,
      asks: [
        [`Do you miss him at all?`, `"I miss the fortnight. You'd get yourself ready. You'd have the place nice, you'd have a wash, and there'd be a bit of a flutter. And he'd come in, and he'd sit down; and by the Wednesday you'd be looking at the back of his head, thinking, 'When's that *barge*?' I've no quarrel with it. It's the best way to have one."`],
        [`What do people here say?`, `"There's a card come round. It was the wives of the other tug hands, there's six of them. They'd like to know what we asked, and how we *put* it." The needles go click, click. "There's four of those tugs that haven't come in this week," she says. "I expect that it's the water."`],
        [`What's Meridian like?`, `"It's stairs. And it's all lit up, and there's nobody knows if you're dead. I'd a flat with a view of a wall. Nia said, 'Come up for a week.' And somebody said good morning to me; I'd to go and sit down." She holds the knitting up, to see the length of it. "She *snores*," she says. "It's like having the river in."`],
      ],
      bye: [`It'll suit him.`, `Have you thought about a hood?`],
    },
    { // a woman of eighteen, in the grey houses, who lives above the boat
      open: `"Third floor," says the young woman on the step. "There's the kitchen, and there's my gran, and there's the *boat*. It's tied up to the window. It's never been in the water. There's a line on the wall, that's how high it came the last time. So we keep a boat. My gran dusts it. She's put in *cushions*."`,
      after: `She tips her head back and looks up at the window. There's the front end of a rowing boat, and a geranium in it. "You get used to it," she says. "What?"`,
      back: `"My gran's had us practise," she says. "I got my aunt in, and two chairs, and the hens. She stood there with a *spoon*, timing it."`,
      asks: [
        [`When did it last flood?`, `"It does the meadows every spring, it comes up to the doorsteps. But the *line*, that's from when my gran was four. They'd got out onto the roof. She says that you could hear the tables bumping about underneath. She's never sat with her back to a river, since; it's got to be where she can *see* it."`],
        [`What was this place?`, `"It's where they landed it all. It was for the machines, up in those halls. There were thousands of them, all thinking, and it made them hot, so they built a dam to cool them down." She shrugs. "We've one of the big rooms to dry the washing in," she says. "You go in there and you find you're being *quiet*."`],
        [`Would the boat fit through the window?`, `She doesn't say anything for a while. She turns round and has a good look at it, and she measures something in the air with her two hands. "Don't tell my gran," she says.`],
      ],
      bye: [`(Measure the window.)`, `I'll say nothing. Take the hens.`],
    },
    { // a man of fifty-five, in the grey houses, an eel man
      open: `"Where do they come *from?*" says the man with the bucket. It's full of eels, and they're all looking somewhere else. "That's what I'd like to know. I've had forty years at it. I've never seen a small one. I've never seen one that was, you know, *expecting*. They just turn up. It's as if somebody's thinking of them."`,
      after: `One of them gets its chin up over the edge of the bucket, and he moves it back in with a finger. "I don't like to ask them outright," he says. "Yes?"`,
      back: `"One got out," he says. "It went across the floor. It didn't hurry. It went *south*."`,
      asks: [
        [`Are they good eating?`, `"They're very good, if you don't get to know them. You put it in the pan, and it goes round once more, with no head on. My wife does them in vinegar. I have the *potato*." He looks down in the bucket. "They don't hold it against you," he says. "It's worse, that."`],
        [`Where do you catch them?`, `"It's under the hulk, and it's off the end of the winch, at night. You want a bit of old meat and a basket. There's a reach further down that's thick with them. I don't go there. It's all reeds, and there's *folk* in it. They'll come up alongside with no lamp and say, 'Good evening, what are you carrying?'"`],
        [`Where do you think they go?`, `"They go down to the sea. All of them, in the back end of the year, in the dark. I stood out in it, once. They were going by my legs, for *hours*. It was like being a gate." He's got a hand in the bucket. He's just resting it there. "I thought, 'You've an appointment,'" he says. "I'd have given anything."`],
      ],
      bye: [`Good evening, all.`, `(Look an eel in the eye.)`],
    },
    { // a man of twenty-one, in the grey houses, about to sign guild paper for a boat
      open: `"It's only eighteen *months*," says the young man. He's got a sheet of paper on his knee, with a green seal on it. "It's the guild's. I walk the winch for them, and then I'm clear, and there's thirty Tolls at the end. That's a boat. It's just my name, at the bottom. I've been doing it on the *table*, to see how it'd look."`,
      after: `He's got the pen, and he's got it the wrong way up. "I'll do it when I've had my dinner," he says. "What is it?"`,
      back: `"I've not signed it," he says. "I'd got the pen in, and there was an eel came through the *door*. My dad says that's not an omen. He went a funny colour."`,
      asks: [
        { if: NOT(F('nw_emeka_free')), q: `Read me the bit about breakages.`, a: `"'Breakages to be made good.' That's fair, isn't it?" He runs his finger along it. "'In time.' What's that? I thought that they meant, sort of, *presently*." He's gone back to the beginning of it, and his lips are moving. "There's a fellow on the bar there called Emeka," he says slowly. "He's been a month off finished ever since I've *known* him."` },
        { if: NOT(F('nw_emeka_free')), q: `Is there no other work?`, a: `"There's day work. They'll give you ten for the day on the winch, and there's no paper on it. You go home after. But you've got to turn up and be picked. My dad's got the eels." You both look at the bucket. "I like a thing that you can finish," he says. "That's all it is. I'd like to have *finished* something."` },
        [`What would you call the boat?`, `"I hadn't..." He goes red. "'Presently'," he says.`],
      ],
      bye: [`Don't sign it. Ask Emeka.`, `Have your dinner first. A long one.`],
      when: [{ if: F('nw_emeka_free'), text: `"I put it in the *stove*," says the young man in the doorway. "Emeka came by. He'd no tag on. He kept feeling at his neck for it. He said, 'What day is it?' And I told him. He said, 'No. Just the *day*.'" He's holding the pen. There isn't any paper. "I've been thinking about eels," he says.`, then: `"I've gone in with my dad," says the young man. There's a bucket between his feet, and he's keeping an eye on it. "There's no *end* to eels. You get to the bottom, and it's morning, and there's some more." He thinks. "I finished a net, though," he says. "That was all right."`, after: `He's wet up to the elbow, and he wipes it down his front, and it doesn't help. "What is it?" he says.` }],
    },
  ],
  labourer: [
    { // a woman of twenty-seven, on the winch, who calls the time and stretches it
      open: `"On three," calls the woman on the bar. "One. And *two*." You wait. The whole winch waits, leaning, with their eyes shut. "And two and a *half*," she calls. "I'm the count," she says to you, without turning her head. "He can dock us for stopping. There's nothing down on the paper about *slow*."`,
      after: `"One," she calls. She's got a tag on a cord round her neck. "Go on. I've put in a bit extra, for *visitors*."`,
      back: `"I got it up to four and three-quarters, yesterday," she says. "There was a man had a *dream*."`,
      asks: [
        [`How long have you got left?`, `"It's three months. It was two, and then there was a window. I've not got a window. There's thirty of us in there and it's all *planks*. I said, 'Whose window?' And the Factor turned over the page, and he said, 'It's a very *old* paper, this one.'" She lets go a breath. "And two," she calls.`],
        [`Does he know what you're doing?`, `"He came out with a watch. He stood there. He said, 'It appears to be slower.' I said, 'It's the river, sir. She's low.' It's always the river. He wrote it down. There's a line in that book that says the river *owes* him a day and a half."`],
        [`What will you do when you're out?`, `"I'm going to sit down on something, and somebody's going to say, 'Ready?' And I'll say, '*No*.'" Nobody on the bar laughs. They've all of them got the same look, for a moment, as if there were a window. "And *three*," she calls, quite gently, and it goes round.`],
      ],
      bye: [`(Count to three. Slowly.)`, `And two and three-quarters.`],
    },
    { // a woman of forty-six, on the winch by the day, behind her daughter's bar
      open: `"I'm not on paper," says the woman on the capstan. "I do it by the day, it's ten Tolls. I get to go home." She's leaning on her bar so hard that the one in front is going round by itself. "That's my Jen, there. She *is*. They'll let you walk behind. They can't stop a person from *pushing*."`,
      after: `She has got her eyes on the back of a neck. "She thinks that she's strong," she says. "Let her think it. Go on, love."`,
      back: `"She turned round today," she says. "She said, 'Mum, it's *moving*.' I said, 'You've got your grandad's shoulders.'"`,
      asks: [
        [`How did she come to be on paper?`, `"It was a moorings fee, it was my mooring. I'd a boat. I was at the city, I was a week late back; and he'd come round with the book, and she'd said, 'Put it on me.' She was *nineteen*. She'd got her hair in a ribbon. She thought that it'd be like minding a shop."`],
        [`Couldn't you buy her out?`, `"I've got it in a sock. I went in there with all of it, counted; and he said, 'That was *March*, madam.' So now I don't count it till I'm on the step." She sets her shoulder. "There's thirty of them," she says. "There's thirty of them have got a mother, somewhere. I give the lad on the left a shove as well."`],
        [`Does she know what you do?`, `"I told her that I needed the exercise." It comes round, and it comes round. The girl in front has got her head up; she's looking at the river. "She was singing, before," says her mother. "You can't sing if you're *pulling*. I thought, 'There. That's how much it is.' So that's how much I do."`],
      ],
      bye: [`(Lean on a bar as you go by.)`, `Her grandad's shoulders. I see it.`],
    },
    { // a woman of twenty, by the winch, on paper, who knows what her mother is doing
      open: `"Don't look round," says the young woman with the guild's tag. "That's my mum, that's on the bar behind mine. She's pushing it. She thinks that I don't *know*. She's forty-six, she's got a bad hip. So I've got to go a bit quicker, so that she'll not have to lean so hard. And then she thinks I'm getting *tired*."`,
      after: `She's got her break, it's as long as a cup of water. "We'll have that barge up the bank and into a tree," she says. "What?"`,
      back: `"I let up for a bit," she says, "to see. And she let up! We were both of us stood there. The whole thing *stopped*. He docked the river."`,
      asks: [
        [`Couldn't you tell her?`, `"She'd stop. And then she'd be sat at home, thinking about it. She goes home and she *sleeps*, my aunt says. She'd not slept since the day they put it on me." She drinks the water. "So I sing," she says. "I've to do it all on the breath out. I've gone nearly blue. She thinks that I'm having a lovely time."`],
        [`Is there no way off?`, `"You hear things. I'm not saying it to you, I don't know you." Her eyes go to the barge office, and come back. "I'd not go anyhow," she says. "They'd only go and look for who was *behind* me."`],
        [`What do you want, when it's done?`, `"I want to have a row with her. I want a proper one. We used to be terrible, we'd have the neighbours in. I'd slam a door, and she'd open it so that she could slam it herself." She's putting the cup back on its nail. "She's been *kind* to me for ten months," she says. "It's killing the both of us."`],
      ],
      bye: [`(Don't look round.)`, `Save the best door for her.`],
    },
  ],
});
