import { ALL, ANY, F, NOT, place } from './lib';

/** Halcyon, on the rim: the terraces and their gardeners, floor nine, the Board's hall, the works. */

const CAR = NOT(F('hs_car_down')), OPEN = NOT(F('hs_gate_shut')), WARD = NOT(ANY(F('hc_clinic', 'freed'), F('hc_clinic', 'closed')));
const UNREAD = NOT(F('hs_parts', 'exposed'));
const CHAIR = NOT(F('hc_chair', 'retired'));

export const TERRACE = place('hc_terrace', {
  corp: [
    { // a woman of fifty-six, in the garden, practising for her review
      open: `"Do I look rested?" says the woman on the bench. She has her hands folded. She's smiling at a hedge. "It's my tenure review, in the spring. They like one to look as though one hasn't *thought* about it. I've been practising since seven o'clock this morning."`,
      after: `The smile comes back on, from the left. "Ask me something difficult," she says. "I'm not going to mind."`,
      back: `"My assessor walked by," she says. She hasn't moved her lips. "I think I was too *rested*. He looked concerned."`,
      asks: [
        [`What happens at a review?`, `"They ask how one is. That's all it is. There's a gentleman, and there's a carafe. And one says, 'Oh, *very* well.' I had a friend who said that she'd been a little tired." She's still smiling. "It's a dreadful thing to say to a person with a pencil," she says.`],
        [`And if you aren't renewed?`, `"One's let go. It's done so kindly. There's a card. One goes down in the car, I suppose, and one *lives*, somehow, there must be shops." A petal lands on her knee, and she sees it, and she decides to leave it there. "Does that look natural?" she says.`],
        [`What do you do here?`, `"I'm in Harmonies. We go through the letters before they're sent, and we take out the word 'unfortunately'. I did eleven thousand last year. I dreamed that I'd met one, on the stairs, and it said, 'I'm afraid that...' And I *woke up*."`],
      ],
      bye: [`Very rested.`, `Leave the petal. It's perfect.`],
    },
    { // a woman of forty-five, in the lobby, whom the lift won't take home
      open: `"Six, please," says the woman, to a lift, and it opens its doors; and she looks in, and it's the gardens. "It's been two days," she says to you. "I live on *six*. It's only got the four buttons. It's always just known. I've been sleeping in a *fern*."`,
      after: `She steps up to the doors, and she puts her shoulders back. "I'm going to be calm with it," she says. "What was it?"`,
      back: `"It took me to six!" she says. "It wasn't mine. There was a man in the bath. He was *so* pleasant about it. He's in Lifts."`,
      asks: [
        [`Couldn't you take the stairs?`, `"What stairs?" She thinks about it. "There was a door that said 'stairs'," she says slowly. "It was on a school trip. We all had to hold hands. There was something with *edges*, that went down, and down. I'd thought I had dreamed that."`],
        [`Have you asked for help?`, `"I went to the desk, and she had her face to the lens, and she said, 'How may we help?' I said, 'It won't take me home.' And she said, 'Then you must be where you're needed.' It's on a *cushion* in my sitting room, that."`],
        [`What do you think it wants?`, `"I think that I've been rude to it." She lowers her voice. "I was on the way up from a dinner, and I said, 'Oh, do come *on*.' That was Tuesday." The doors slide open an inch, and shut. "It's not even *listening*," she says.`],
      ],
      bye: [`Say sorry to it.`, `(Hold the doors.)`],
    },
  ],
  gilded: [
    { // a man of thirty-eight, in the garden, a critic of the rain
      open: `"It was a bit *obvious*, yesterday," says the man under the parasol. He's talking about the rain. "It came straight down. There was no build to it. I'd have liked a doubt; a drop or two, on the back of the hand. One wants to be *asked*."`,
      after: `He holds his palm out, flat, at the sky, and has a look at it. "Not until four," he says. "You have my attention."`,
      back: `"Did you catch the ten o'clock?" he says. "There was *wind*. It was almost too much. I had to sit down."`,
      asks: [
        [`You review the rain?`, `"Somebody has to. It's out of pipes, at ten and at four, and it's been the same rain since my grandmother. One writes a little notice. We put it up by the lifts. I believe that they mind. I gave it two, in March, and the next day it was *hail*."`],
        [`Have you ever seen the real thing?`, `"I'm told that there's a great deal of it, lower down, and that it just goes on. Nobody's *chosen* it." He gives a small shiver. "I shouldn't know when to clap," he says.`],
        { if: CAR, q: `Have you been down the hill?`, a: `"One doesn't." He looks at the edge of the terrace. It's a long way off, with a nice low wall. "They're awfully interesting, I believe," he says. "I had a coat from there. It'd been made by *hands*. One could tell. It had somebody's hair in the lining."` },
      ],
      bye: [`(Hold out your palm.)`, `I'd have given it a three.`],
      when: [{ if: F('hs_car_down'), text: `There's a man under a parasol with his collar up. "There was a bang," he says, "from *below*. It wasn't at ten, and it wasn't at four." He's put out about it. He's also got two spots of colour in his cheeks. "It rattled the spoons," he says. "I haven't an adjective. I've been out here since, in case they do it *again*."` }],
    },
    { // a man of fifty-seven, in the garden, the other critic
      open: `"Don't listen to him," says the older man. "He's a *romantic*. It was a perfectly good rain. It was on time, it was wet, and it stopped. I sat under the great Hanrahan rain in the year of the frost, and nobody's touched it since. We all walked home in silence."`,
      after: `He dabs at his forehead with a folded handkerchief. "He gave it two," he says. "*Two!* I had to have my lunch sent up. Do go on."`,
      back: `"He's come round to my view," he says. "I've had to change it."`,
      asks: [
        [`What was the Hanrahan rain?`, `"Hanrahan was on the pipes. There was a blockage, he said; he said that he was sorry. And there was one drop. There was *one*, and we waited; and we waited; and somebody's child laughed. And then the lot came down, and it was brown. One doesn't get that by *trying*."`],
        [`Is there much to do here?`, `"One walks. One has a view about lunch. There's the orange tree; I'm on the committee for looking at it. And one's friends drop in, and one says, 'You're looking well.' We all look so *well*. I've had the same conversation with that hedge as I've had with my wife, and I'd say the hedge was fresher."`],
        [`Who are the people in brown?`, `"With the hoses? They're the gardeners. They come up out of the floor." He's lost interest, and then he hasn't quite. "There was one of them who sneezed," he says. "I said 'bless you.' It just came *out*. He dropped a pot. We were neither of us ourselves, all day."`],
      ],
      bye: [`(Admire the hedge.)`, `He's got a point about the wind.`],
    },
    { // a woman of thirty-six, in the garden, who has had a thought
      open: `"May I tell you something?" says the woman by the lavender. She takes hold of your cuff, and she looks at the cuff. "I had a thought. It was a *new* one. I was brushing my hair. I've told three people, and they've all of them said, 'How lovely.' You look as though you might *argue*."`,
      after: `"Oh, don't go," she says. "You've got a scratch on your hand. It's the most interesting thing that's been on this terrace since *June*."`,
      back: `"I've had another!" she says. "It's 'why'. That's all there is of it, so far."`,
      asks: [
        [`What was the thought?`, `"It was, 'Where does it go?' I'd put my cup down. One puts it down, and one looks round, and it isn't there. And I thought, somebody has *had* that. There's somebody who's picked it up, and they've felt that it was still warm. Do you see? There's a whole other person at the other end of my *cup*."`],
        [`Couldn't you go and find out?`, `"I followed one. It went through a little door. And there was a girl, with her sleeves up, and she'd got forty of them. She looked at me. She said, 'Are you lost, ma'am?' And I'd got my mouth open. And I said, 'I don't *know*.' It was the best afternoon that I've ever had."`],
        [`What do your friends say?`, `"They say that I should mention it to somebody. There's somebody who's very good with thoughts. It's only a chat, and there's a carafe, and one comes back so rested." She lets go of your cuff. "I haven't mentioned it," she says. "I've mentioned it to *you*."`],
      ],
      bye: [`Ask the girl her name.`, `(Show her the scratch.)`],
    },
    { // a man of thirty-seven, walking the terrace round, on his way to the sea
      open: `"Can't stop," says the man. He's walking very fast, in soft shoes, with a pedometer. He goes round the fountain, and he comes back. "It's twelve hundred steps to the terrace. I've done it nine times a day for two years. I've worked it out on a map. I'm just coming in to *Ninebridge*."`,
      after: `He's walking on the spot, so as not to fall behind. "I'm hoping to be over the river by dark," he says. "What is it?"`,
      back: `"I'm over," he says. He's radiant. "There was nobody there to *meet* me, naturally. I stood by the bird bath. I waved."`,
      asks: [
        [`Where are you going?`, `"I'm going to the sea. It'll be April, if I don't have a cold. I've read about it. There's a village, on legs; and one gets a boat. I've packed." He pats his pocket, and there's a toothbrush in it. "One does see the same *hydrangea*," he says, "but I've learned to look past her."`],
        { if: OPEN, q: `Couldn't you just walk down the hill?`, a: `"There's a gate." He says it kindly, as you'd explain it to a child. "There's a lens, and it'd say, 'Where are you going?' And one would have to *say*. No, no. This way they've no idea. I went right through the middle of the Precinct on Wednesday, and I nodded to somebody from Accounts."` },
        [`I've been to Ninebridge.`, `He stops. It's the first time, you think, that he's stopped in the daytime for two years. "Is it..." he says. "Are there *bridges*?" You tell him that there are eight, and a bit. "And a *bit*," he says, to himself, and he's off again, with his face turned up.`],
      ],
      bye: [`Safe journey.`, `Watch your feet on the ninth.`],
    },
    { // a woman of forty, on the terrace, who used to be one of four at cards
      open: `"We're three," says the woman. There are four chairs at the card table. She's dealt out four hands. "We were always four. And one plays, and it goes round, and there's a place where it *stops*. And nobody says anything. I just wondered if you knew how to play."`,
      after: `She turns the fourth hand over with one finger, and looks at it, and she turns it back. "It's rather a good one," she says. "Do go on."`,
      back: `"They sent us somebody," she says, "from Harmonies. She's very good. She laughs in all the same *places*."`,
      asks: [
        [`Who was the fourth?`, `"I don't think that one says." She squares up the pack. "She'd been reviewed," she says. "It was in the spring. I went by, and there was somebody else's coat in the hall. I said, 'Oh, I was looking for...' And he said, 'For whom?' He wasn't being unkind. He really wanted to *help*."`],
        [`Couldn't you write to her?`, `"I did. It came back. There's a stamp for it, it says, 'As per schedule.' I've started to put a card in my sleeve, when it's her turn. It's the four of cups. I've got nine. I'm going to be found *out*, and I don't seem able to stop."`],
        [`What are you playing for?`, `"We used to play for matches. She cheated. She cheated *so* badly, she'd drop them on the floor. And we'd all look at the ceiling till she'd got herself straight. It took up most of the evening. It was a very quiet sort of being *happy*, and one didn't know."`],
      ],
      bye: [`(Pick up the fourth hand.)`, `The four of cups. I never saw it.`],
    },
    { // a man of forty-eight, in the refectory, with one segment of the orange
      open: `"Don't *breathe*," says the man in the refectory. There's a plate in front of him, and in the exact middle of the plate there's one segment of orange. "I was on the list for three years. It came this morning. I've not decided how I'm going to *feel*."`,
      after: `He turns the plate by a very little, so that the light comes through it. "It's got a pip," he says faintly. "Yes?"`,
      back: `"I ate it," he says. The plate's still there. "I was thinking about something else. I don't even know what it *was*."`,
      asks: [
        [`Is there only the one tree?`, `"There's just the one. It's outside, you can go and be near it. The Board has the most of it, and there's a list. There's a fellow called Gallo who's always got one. He peels them in *public*. I had to have a word with myself about Gallo."`],
        [`What are you waiting for?`, `"I was brought up to it. My father had half of one, when he was fifty. He'd tell it to us, at bedtime. How it had a sort of skin, and it gave. And then there'd be the bit with the *juice*. We'd all be sat up in bed. And what if I put it in my mouth, and he was *exaggerating*?"`],
        [`Shall I look away?`, `"Would you?" He's really very moved. "One's so seldom alone with a thing," he says. You look away. There's a long silence. "No," he says. "No, I can still hear you *knowing* about it."`],
      ],
      bye: [`(Go, holding your breath.)`, `He wasn't exaggerating.`],
    },
    { // a woman of fifty-four, in the refectory, who sends parcels to the poor
      open: `"You've come up from *there*," says the woman, very warmly, and she makes room for you. "I do parcels. For the Skirts. I've done one every month for twenty years. It's candle ends, and there's a book about the table. Tell me, are they using the *forks*?"`,
      after: `She has a list, on a little ivory pad. "I'd thought of sending bath salts," she says. "Is there a feeling about bath salts?"`,
      back: `"I've put in some *soup* plates," she says. "You said they liked soup."`,
      asks: [
        [`Do they ever write back?`, `"Every time! It's so touching. They've such good typing. 'Received with gratitude, as per schedule.'" She has them all in a ribbon. She looks at the top one. "They do all say *that*," she says, a bit more slowly. "I suppose it's how they talk."`],
        [`They're hungry down there.`, `"Oh, but there's Provision," she says. "There's a board, with the prices up, I've seen the drawings." She looks at you, and goes on looking. The pencil's stopped. "How hungry?" she says. And then she glances at the lens over the door, and says brightly, "I'll put in some *biscuits*."`],
        [`Have you met anybody from there?`, `"There's a girl who does my room. I asked her what she'd like in the way of a parcel. I thought she'd say a scarf. She said, 'A door, ma'am. My auntie's had to sell the door.'" The woman turns the pad round in her hands. "I can't find anyone who'll *wrap* one," she says.`],
      ],
      bye: [`Bread. Send bread.`, `Send the door.`],
    },
  ],
  settler: [
    { // a man of fifty-two, in the garden, who smuggles seeds
      open: `"Keep walking," says the gardener, to the bed that he's raking. "Don't look at me. Look at the *roses*." His mouth's hardly moving. There's something odd about it. He's talking round a thing under his tongue.`,
      after: `He gets down on one knee and pulls at something that isn't a weed. "Go on," he says, to the ground. "I'm *pruning*."`,
      back: `"I swallowed it," he tells the roses. "Somebody said good morning."`,
      asks: [
        [`What's that in your mouth?`, `"It's a pip. They look in your boots, going out, and they look in your mouth. There's one of them who's a bit shy, and he doesn't look *under*. I've had one a year off that tree. That's thirty. I've got them in a yard on Nursery, in tins. You'd not call them trees."`],
        [`Do they grow?`, `"They come up. They get to about so high, and they look at where they are, and they *stop*. It's the dust. I've lost twenty-nine. And there's one that's got to my knee. It's got eleven leaves. My granddaughter washes them, every night, with a cloth, one at a time."`],
        [`What's it taste like, the fruit?`, `"I've never had one. That's thirty years I've been growing that. I pick them, and I've to hold them by the *stalk*." He rakes for a while. "I had my hand up near my face, once," he says. "I went home, and I didn't wash. I let the wife have a smell of it. We just sat there."`],
      ],
      bye: [`(Admire the roses.)`, `Eleven leaves.`],
    },
    { // a man of twenty-nine, on the terrace, who catches the leaves
      open: `"Got you!" says the man with the net. He's come over the back of a bench to do it, and he's lying across it, holding up a yellow leaf. "They're not to touch the *ground*. It's in the contract. It puts people off. That's my forty-first, and there's a beech over there that's looking at me."`,
      after: `He has one eye on a branch. "It's *thinking* about it," he says. "Talk fast."`,
      back: `"It was the beech," he says. He's got a bandage on. "It let go of the lot. I got nine. I've been *spoken* to."`,
      asks: [
        [`What do you do with them?`, `"There's a chute. But there's this one lady, she's always on her own; she'll be sitting there. And I put one down next to her, on the bench, when nobody's looking. A good red one. She's never said. She's got a *book*, and she shuts them in it."`],
        [`Is it all like this up here?`, `"It's all got to be the same tomorrow. That's what we're for. You get here at five in the morning, and the first job's to go round and put it all back. There's a hedge that I've cut the same quarter-inch off every day for six years. I reckon that it knows me by the *itch*."`],
        [`Where do you live?`, `"I'm down on Nursery. You come up through the floor, and you go home the same way, at seven. And I walk up my own street, and there's leaves! There's one tree. They're all over the place, they're black, they're stuck to everybody's *step*. I go right through the middle. I *kick* them."`],
      ],
      bye: [`Look out. The beech.`, `(Catch one.)`],
    },
    { // a man of forty-three, in the gardeners' tunnel, who answers to a dead man's name
      open: `"I'm Petrov," says the man in the queue. He's rehearsing it. "Present. *Present*. Petrov, present." He sees you. "I'm not him," he says. "He died, a year last March, and they've never taken him off the list. I come up on him. I'm not on it myself. I'm *Marco*. He's a lovely worker, is Petrov."`,
      after: `The queue goes up by one. He pulls his cap down, a bit further than it wants to go. "He'd a squint," he says. "What is it?"`,
      back: `"He's been commended," he says bitterly. "Petrov. For *punctuality*."`,
      asks: [
        [`What does it pay?`, `"It's a scrip for the day, and it isn't even that. They take one off what you owe. So it's *him* who's getting clear. He's down to sixty. He's been dead for near two years, and he's going to be a free man by the summer."`],
        [`Did you know him?`, `"We used to stand here. He'd be there, and I'd be behind. He taught me how you roll your boots down, so they don't make you take them off. He had this cough. He said to me, 'If I'm not here, son, just say it. They never look *up*.' And one day he wasn't, and she said it; and I heard my own voice."`],
        [`What about his family?`, `"There's his wife. I'd go round there. I said, 'I'm using his name.' I thought that she'd throw me out. She asked if I'd come on a Sunday, and just say it. In the *doorway*. 'Petrov, present.' So I do that. She's got the kettle on, she's got her back to me. She says, 'Boots.'"`],
      ],
      bye: [`Present.`, `Give him my regards.`],
      when: [{ if: NOT(OPEN), text: `"They've shut the list," says the man at the front of the tunnel. There isn't much of a queue. "It's nobody up from the slope. It's all got a line through. I'm down there. *Marco*. They'd put me *on*." He laughs, and he takes his cap off, and looks at it. "Petrov's still working," he says. "He's got no line."`, after: `He pulls his cap down, out of habit, a bit further than it wants to go. "There's nobody looking," he says. "What is it?"` }],
    },
    { // a man of thirty-eight, on the yard bench, who sees his wife for a minute a day
      open: `"She's a minute late," says the man on the bench. He's sat bolt upright, and he's combed his hair. "My wife does the floors, up there. She comes off at five, and I go on at five. There's this yard. So it's from that door to *that* door, if she walks slowly."`,
      after: `He's watching the door. His hand's gone up to his hair again. "I'm listening," he says. "She's got a *squeaky* bucket."`,
      back: `"We had two minutes!" he says. "The lamp had gone, and there was nobody could find the bulb. I'd nothing *ready*."`,
      asks: [
        [`What do you say, in a minute?`, `"You'd be surprised. You don't bother with the weather. I said, 'The boy's got a tooth.' And she said, 'Which side?' And that's it, she'd got to go in. I had it all day, that 'Which side?' I was up a ladder, and I thought, 'She was *smiling*.'"`],
        [`Couldn't one of you change shifts?`, `"There's a form. It asks for a reason. She put, 'To be with my husband,' and it came back; there was a line under it, and somebody had written, 'With him for *what purpose?*'" He thinks about that. "We've been laughing at it since the new year," he says. "In bits."`],
        [`Who looks after the boy?`, `"There's an old fellow on Nursery who takes them. He's got a lap like a *sofa*. The boy thinks that we're the one person. He'll say, 'You've got your other face on.' She's got the night one, and I've got the day."`],
      ],
      bye: [`(Listen for the bucket.)`, `Your hair looks very well.`],
    },
  ],
  labourer: [
    { // a man of forty-six, in the garden, who has planted a word
      open: `"You didn't see me smile," says the gardener. He's on his knees, with a bag of bulbs and a bit of string. "It's crocus. It's four hundred. They'll not be up till the spring. You'll only get the good of it from the *Board's* floor. You've got to be looking straight down."`,
      after: `He measures off a hand's breadth, and puts one in. He's humming. "That's the top of the B," he says. "What do you want?"`,
      back: `"I've had to go back and dig up the S," he says. "I'd done it the wrong way round. I'll not have them say that we can't *spell*."`,
      asks: [
        [`What does it say?`, `He tells you. It's one word. It's very short. "It'll be in *yellow*," he says. "They'll have breakfast, and they'll come over to the window. I thought about something longer. I'd got a bit about the ration. But my wife said, 'No, love. You want them to get it with their first *cup*.'"`],
        [`Won't they know it was you?`, `"There's forty of us. We're all bent over. There's nobody's ever seen but the tops of our caps." He firms the soil in with two fingers, ever so lightly. "And they'd have to go and *ask*," he says. "They'd have to say, 'Who has written this?' They'd have to say what it *was*."`],
        [`How long have you worked here?`, `"It's twenty years. I did that whole bank. I did the lilies for a wedding, and there was a lady who said, 'Aren't they clever?' And I thought, 'Thank you.' She was talking about the *lilies*."`],
      ],
      bye: [`I'll look out for it in the spring.`, `(Hand him a bulb.)`],
    },
    { // a woman of twenty-four, in the garden, who can't breathe at home any more
      open: `"It's when I go *home*," says the young gardener. She isn't coughing. She's got her hand on her chest, as if she might. "I'm all right here. I've been up here for five years, it's all been washed, there's nothing in it. And I get to the bottom, and I take a breath; and I'm on the floor. My mum's had to carry *me*."`,
      after: `She has a good big breath in, and holds it for a while before she'll let it go. "I'm saving it up," she says. "Yes?"`,
      back: `"I took some down for her in a bag," she says. "I'd blown it up. She said, 'What am I meant to *do* with it?' And we let it go in the kitchen."`,
      asks: [
        [`Couldn't you live up here?`, `"It's citizens. You'd have to have one of their contracts. There was a man who asked me; he was in Lifts. He'd got lovely teeth. He said, 'You wouldn't need to go down there again.' He thought that he was *giving* me something."`],
        [`What does your mother say?`, `"She says to go. She says, 'Get up there and stop in it.' And I'm lying there, and I can hear her, through the wall. She's coughing. She does it into a pillow, so I won't. I'd know it anywhere. It's how I know I'm *home*."`],
        [`What do you like best here?`, `"It's five o'clock. We've done, and they're not up, and there's an hour before they turn it on. It's all just *grey*. You can hear it dripping. It's like it was before anybody thought of owning it." She's gone red. "I don't know where I get it from," she says.`],
      ],
      bye: [`(Take a breath. Let her have the rest.)`, `I like five o'clock as well.`],
    },
    { // a man of thirty-six, in the gardeners' tunnel, who smuggles smells
      open: `"Put your nose there," says the man in the queue, and he holds out his palm. It's rough, and it's clean, and it smells of nothing. "Now you come and find me at seven tonight. It was *rosemary*, yesterday. They have your boots off, and they look in your mouth. They've never thought to have a *sniff*."`,
      after: `He's got his other hand in his pocket, wrapped up in a bit of cloth. "That one's for best," he says. "What was it?"`,
      back: `"I had *mint* on the left and roses on the right," he says. "She made me clap."`,
      asks: [
        [`Who's it for?`, `"My little girl. She's nine, she's never seen a thing, she was born that way. I come in, and she says, 'Hand!' And she has it all off me, she goes along every finger; and she says, 'You've been by the *pond*.' She knows that garden better than they do. She's got a path that she doesn't like."`],
        [`What's her favourite?`, `"You'd think it'd be the flowers. It's the *shed*. I'd been putting an edge on the shears, and there's oil, and there's cut grass, and a bit of rope. She said, 'That's you.' She had a good long breath of it. She went to bed, and she'd not let anybody else touch her nose."`],
        [`Would they stop you, if they knew?`, `"They'd find that it belonged to somebody." The queue moves up. He looks at his palm, the way that you'd look at a clean page. "I had some of the orange, once," he says. "I'd only leaned on it. I walked all the way down there with my hand up in the air. I must have looked like I was asking to be *excused*."`],
      ],
      bye: [`(Shake the other hand.)`, `Try the lavender.`],
    },
  ],
  tech: [
    { // a man of thirty, in the refectory, who does the rain
      open: `"I gave them a *gust*," says the man. He's got wet cuffs. "It's not on the schedule. There's a valve that you can sort of flutter. I'd been up all night with it. And there's two old men who sit out there and do the write-up." He has a card in his hand. "'Showy'," he reads.`,
      after: `He's drawing something on a napkin. It's all little lines, coming down at a slant. "I'm wondering about a *drizzle*," he says. "Go on."`,
      back: `"They *liked* it," he says. He's quite shaken. "I'd left the tap on. I'd gone for my lunch."`,
      asks: [
        [`You make the rain?`, `"It's ten o'clock and four o'clock. It's six hundred nozzles. There's a book, and the first page says, 'It shall be sufficient.' I did sufficient for four years. And I was lying there, one night, and I thought, 'It could come in from the *side*.'"`],
        [`What would you do, if they let you?`, `"Thunder." He says it right away. He looks round to see who's heard. "I've got a sheet of tin," he says. "It's under my bed. I'd need a dark afternoon. You'd have it a long way off, to start with, you'd not be sure. There'd be somebody put down a *cup*."`],
        [`Is there anyone who likes it?`, `"There's the gardeners. They've got to be out in it. I saw one of them stop, once; he'd got his face up, and his eyes were shut. He stood there for the whole of the ten o'clock. I kept it on for a bit. I put it down as a *fault*."`],
      ],
      bye: [`Try the drizzle.`, `Do the thunder.`],
    },
    { // a man of thirty-four, in the refectory, who does the birds
      open: `"That's *me*," says the man, with his fork up, as a blackbird starts, somewhere over your head. "There aren't any. There haven't been since the Burn, not up here. I do the birds. I've got nine of them, on a drum. That's a robin, now. Do you think that he comes in a bit *pat*?"`,
      after: `He whistles, under his breath, three notes along with a thrush that isn't there. "Sorry," he says. "I'm the only one who knows the *words*."`,
      back: `"It did it again," he says. "I've checked the drum. There's a note there that's not *mine*."`,
      asks: [
        [`Do they know they aren't real?`, `"There's a lady puts crumbs out. I sweep them up, at night, so that she'll think... You see how it gets hold of you. I went and made some little *footprints*. I've got a bent fork. I was out there on my hands and knees at three in the morning, being a wren."`],
        [`What do you mean, it did it again?`, `"I'd got the blackbird on, it was just getting light. He does his bit, and there's a gap; and there was something *answered*. It was over by the wall. It wasn't very good. It was somebody trying it out." He puts his fork down. "I've left the gap a bit longer," he says. "I do it every morning."`],
        [`Which one's your best?`, `"It's the nightingale. I only do her in June. I got her off a pre-war spool, and there's a man's voice on the end of it; and he says, 'Did we get that?' And somebody laughs. I ought to have cut it off. It's about four in the morning, there's nobody up. I let it *run*."`],
      ],
      bye: [`(Whistle the gap.)`, `He's not pat at all.`],
    },
    { // a man of forty-four, in the lobby, who writes what the walls say
      open: `"'Kindly'?" says the man in the lobby. He's got a pencil behind each ear. "Or do you think that it's kinder *without*? 'Nine is for staff.' That's one of mine. It took me a year. People used to cry at the old one. It just said 'No'."`,
      after: `He tries it over, with his eyes shut, in a voice that you know from the lift. "'Thank you,'" he says. "'*Thank* you.' It wants to be sad for you, but not so as you'd ask."`,
      back: `"They want one for if there's a fire," he says. "I've got as far as, 'You may have *noticed*.'"`,
      asks: [
        [`You write what the doors say?`, `"It's the doors, and it's the lifts, and what the lens says when it doesn't know you. That was the hard one. 'Not recognised.' I put up a fight for 'yet'. I had it all the way to committee. 'Not recognised *yet*.' They said that it was the wrong sort of hope."`],
        [`Whose voice is it?`, `"She was in the choir at the school. It was one afternoon, she was nineteen; and we did all of them. She's a grandmother now. She lives on five. She says 'good morning' to me in the lift, and then the *lift* says it. She told me she hasn't got anything left to say that she's not already heard."`],
        [`Which one are you proudest of?`, `"There's one that nobody's had. It's in there. It's only for if someone's stood in front of a door for more than an hour, and they've not touched it." He looks at his shoes. "It says, 'I'm still here too,'" he says. "I never put it on the *list*."`],
      ],
      bye: [`Without the "kindly".`, `Thank you. (Say it sadly.)`],
    },
    { // a woman of forty-six, in the lobby, whom the lens doesn't know since her haircut
      open: `"Face to the lens, please," says the wall; and the woman puts her face to it. It has a look at her. It goes on looking. "It's my *hair*," she says to you. "I had it cut. I put this lens in. I ran the wire myself. It's asking me if I'm expected."`,
      after: `"I've tried smiling," she says. "It put me down as 'agitated'. You go on. It's busy with my *ears*."`,
      back: `"It let me through!" she says. "I'd got my hand over my face. I was having a *cry*."`,
      asks: [
        [`How does it know anybody?`, `"It's how far apart you are. It's from there to there, and there to *there*. It isn't who you are, it's only where you keep it. I told them all that, at the start. There was a fellow who'd grown a beard, and he'd to live in the *garden* for a fortnight."`],
        [`What does it do with us all?`, `"It keeps you. You're on a drum, in the works. I've seen it run. It's every person who's ever come through that arch, one after the other, and they've every one of them got the same look. They're all hoping." She pushes her fringe up. "I looked for my mother," she says. "She was only there for the *second*."`],
        [`Couldn't somebody vouch for you?`, `"I've got a friend on the desk. We had lunch. She's got to go by what it says. She looked at the light, and she looked at me, and she said, 'I'm sorry, are you waiting for someone?'" She laughs; it isn't quite steady. "It's a very good *lens*," she says.`],
      ],
      bye: [`It suits you, the hair.`, `(Put your hand over your face.)`],
    },
    { // a man of twenty-two, on the freight dock, one half of one employee
      open: `"I'm Tunde," says the young man on the dock, "and so's *he*." He's pointing at another one, with a hose, who doesn't look anything like him. "The lens has got us down as the same person. It's one wage. He gets it on a Monday. I've got to be ever so nice to him."`,
      after: `He puts down a crate that says THIS SIDE UP, and checks that it is. "If anybody asks," he says, "I'm over *there*, hosing. What?"`,
      back: `"I got promoted," he says. "It was for something that he did. We've had *words*."`,
      asks: [
        [`Didn't you tell them?`, `"We both went. She looked at the screen, and she said, 'I've only the one of you.' I said, 'There's two of us stood here!' And she said, 'Then one of you will have to be *patient*.' I've been to the dentist for him. He's had my tonsils out."`],
        [`What's in the crates?`, `"It's medical, and it's cold. That's all it says. You're not to tip it, and you're not to leave it stood in the sun. I had one that was heavy on one side, and I thought, 'I'll just...'" He shakes his head. "It's got a seal," he says. "I don't want to know. *He* doesn't want to know. So that's all of me."`],
        [`Is it hard, being one person?`, `"You've to remember it all. He's engaged. I got in the lift, and there was this girl, and she looked at the lens, and it said, 'Good evening, Tunde'; and she gave me *such* a kiss." He goes back to the crates. "I've not told him," he says. "I suppose I ought to have told *me*."`],
      ],
      bye: [`Goodbye, Tunde. Both of you.`, `(Leave the crate the right way up.)`],
    },
    { // a man of twenty-two, on the freight dock, the other half
      open: `"I'm not him," says the young man with the hose. "I'm Tono. He'll have told you that I'm him. It's the other way about. *He's* me. I was here first, by a week. And he's got my name wrong on the form, and now I've got a badge that says *Tunde*."`,
      after: `He turns the hose down to a dribble, and he looks at his badge, and he sighs. "I've stopped *correcting* people," he says. "What was it?"`,
      back: `"I'm engaged!" he says. "I'd only asked her the once, and she went quiet. And then, on Thursday, she said yes. She said that I'd been so *different* in the lift."`,
      asks: [
        [`What do you do here?`, `"I do the dock. There's a car up at two, and it's crates; and then there's a cart, and I'm not on for that. They send me in for my tea. I come out and it wants hosing. You don't ask. I did ask. He said, 'It's *wet*, isn't it? So you've done it.'"`],
        [`Do you get on with him?`, `"I've got to. If he's ill then I've got a day off my wages, and I'm stood here, sweating. He broke his thumb. *I* had to wear the splint." He looks across at the other one. "He put half a sandwich in my locker, on my birthday," he says. "It was his birthday. I mean it was *ours*."`],
        [`What will you do if they find out?`, `"There's a review. It's for the both of us, it's the one chair. We've practised. I sit on his knee." He gives the hose a shake. "It's the only time that I've ever wanted there to be *less* of me," he says.`],
      ],
      bye: [`Goodbye, Tono. The first one.`, `(Congratulate him. Say no more.)`],
    },
  ],
});

export const CLINIC = place('hc_clinic', {
  medic: [
    { // a man of forty-four, on the ward, with a tune in his head
      open: `The orderly's humming. It's four notes, very low; and he hears himself, and stops, and looks along the cots. "It isn't mine," he says. "It's off one of them. I take it home. My wife's got it now. It goes *up*, at the end, and then he doesn't finish it."`,
      after: `He is writing something on a chart. His lips have started to go. He puts the pencil between them, to keep them shut. "Mm?" he says.`,
      back: `"I found the rest of it," he says. "I was in the bath. It's a *lullaby*. I wish that I'd not found it."`,
      asks: [
        { if: ALL(WARD, UNREAD), q: `Who are they?`, a: `"They're service. They're comfortable." It comes out all in one piece, like something off a card. "You read the numbers, not the faces. It's bed seven who hums. I don't know which one's bed seven. I've been very careful not to."` },
        { if: WARD, q: `Can they hear us?`, a: `"No." He looks at the nearest cot. "I shouldn't think so. I read out the football, once. We'd got a match on, it was Lifts and Harmonies. I said, 'Two-all.' And there was one of them, right down at the end, who *sighed*. I expect that it was the pipes."` },
        { if: WARD, q: `How do you stand it?`, a: `"There's a rail. You keep your hand on it, and you go along. It's sixty-one steps, and there's a door. I've got two girls. They're at the school, they're doing decimals." His mouth's humming again, and he doesn't know it. "You don't stand it," he says. "You just get to the *door*."` },
        { if: NOT(WARD), q: `Where are they now?`, a: `"Down the hill. I went with them as far as the gate. There was one who'd no shoes; and I'd got mine on, and I stood there and I thought about it." He looks at his feet. "They were a size too big for him," he says.` },
      ],
      bye: [`(Hum the rest of it.)`, `It goes up at the end.`],
      when: [{ if: ALL(NOT(WARD), UNREAD), text: `The orderly's sitting on the end of an empty cot. They're all empty. The sheets have been thrown off, any way at all. "He looked straight at me," he says. "Bed seven. I said, 'It goes up at the end.' And he said, 'It's my *wife's*.' And he sang me it, all of it. And then he asked me where his boots were."`, then: `"I've been put on cupboards," he says. He's folding sheets, and there are a great many of them. "I know the whole of it, now. It's got a second verse. It's about a *goat*." He squares one up, on the pile. "My girls keep asking me where he is," he says.`, after: `He's got a sheet by two of the corners, and there's nobody to take the other two. "Mm?" he says.` },
        { if: ALL(NOT(WARD), NOT(UNREAD)), text: `The orderly's sitting on the end of an empty cot. They're all empty, with the sheets thrown off any way at all; and there's one down at the end that's been made. "There's twenty-two went out of that door," he says. "I counted. I'd never counted them. I was hoping for twenty-three."`, then: `"It's all sheets, now," he says. He's folding one, and he's a great many to go. "I do the corners, and I think, 'That was *somebody's*.' I never used to think that. I used to think, 'It's Tuesday.'"`, after: `He's got a sheet by two of the corners, and there's nobody to take the other two. "Mm?" he says.` },
        { if: NOT(UNREAD), text: `The orderly isn't humming. There's a cot down at the end with clean sheets on it, squared off, very tight. "That was bed seven," he says. "I'd never known which one he was. Well. I know *now*." His mouth goes to do it, and stops. "It goes up, at the end," he says, "and then I don't know what it does."`, then: `"My wife sang it last night, at the sink," he says. "All the four notes. I asked her not to. And she said, 'Why? It's *nice*.'" He's got a hand on the rail. "I couldn't think how you'd say it," he says.`, after: `He's looking along the cots, and he's counting. He never used to. "Mm?" he says.` }],
    },
    { // a woman of twenty-seven, on the ward, who trims their nails
      open: `"They *grow*," says the young orderly. She's got a small pair of scissors, and she's holding somebody's hand, very lightly, over a dish. "Nobody'd said. It's not on the chart. I came on, and I'd got the list; and I looked down, and I thought, 'Oh. You want your *nails* doing.'"`,
      after: `She files the edge of a thumb, and blows on it. "He's nearly done," she says. "He's got one that *splits*. What is it?"`,
      back: `"I did them all on Tuesday," she says. "It's every pair. I put a bit of cream on. I'm not going to tell anyone. It's only that somebody might want to hold one."`,
      asks: [
        { if: WARD, q: `Is this your job?`, a: `"I'm on fluids. I do this in my break. I asked Doctor if somebody should be doing it, and she said, 'For *whom?*' And I hadn't got an answer to that. She wasn't being hard. She'd gone on to the next bed. She's got a beautiful bedside manner. I don't know who it's *for*."` },
        { if: WARD, q: `How long have you been here?`, a: `"It's five weeks. I'm from three. It's good money, it's a step up. They all told me that I'd stop seeing them by the end of the first month." She lays the hand back down on the sheet, and turns it so that the palm's up, and then the other way. "I keep on thinking that he'd be more *comfortable*," she says.` },
        { if: WARD, q: `Do you know anything about him?`, a: `"He was a miner. It's under the nails, I can't get it out. He's bitten the left ones. There's a dent where he's had a ring." She's still got two of his fingers in hers. "They do ask you not to learn them," she says. "I've not learned *him*. I've only learned his hand."` },
        { if: NOT(WARD), q: `What will you do now?`, a: `"There's a place on the front desk. It's all visitors. You ask them what their *name* is, and you write it down. It's the first thing that you do." She says it very carefully, as if somebody might take it back. "I've said that I'd like to," she says.` },
      ],
      bye: [`(Hold the dish for her.)`, `For him.`],
      when: [{ if: NOT(WARD), text: `There's a young orderly in the empty ward, holding a pair of scissors. "They all went," she says. "They could hardly *walk*. And there was one of them stopped; and he looked at his hands. He held them up. He said, 'Who did this?'" She puts the scissors away in her pocket. "I said I didn't know," she says. "I wish that I'd said."`, then: `"I've still got the scissors," she says. "I've handed in everything else." She's looking at your hands; and she sees that you've seen. "Sorry," she says. "It's only that you've got a *corner*, on that one."`, after: `She folds her arms, so as to have somewhere to put her hands. "Yes?" she says.` }],
    },
    { // a woman of thirty-six, in the corridor, who leaves it all in her locker
      open: `"I'm not on yet," says the woman in the corridor. She's got one shoe on and one shoe in her hand. "I'm nobody, until I've got the other one on. That's how I do it. I come up in the lift, and I'm Lena, and I'm thinking about *tea*. And I put that on. And then I'm only somebody who's on nine."`,
      after: `She looks at the shoe. "I've got four minutes," she says. "Go on. I'm still *me*."`,
      back: `"I went home in them," she says. "The shoes. I'd got as far as my own front door, and my little boy put his arms up. I said, 'Wait there.' I had to stand on the *mat*."`,
      asks: [
        [`What do you do when you're on?`, `"I do the six o'clocks. You've to say it out loud, 'Holdfast, one,' and there's somebody says it back to you. You do that twenty-three times. It's quite soothing, if you listen to it. I had to be told that I'd done a bed twice. There'd been nobody *in* it."`],
        [`Does anybody ever refuse?`, `"There was Lev. He was before my time. He put his tray down on that trolley, there, he put it down ever so quietly, and he went and got in the lift. They've never moved the *trolley*. We all go round it. There's a girl dusts it."`],
        [`What would you be doing, if you weren't here?`, `"I wanted to do hair." It's surprised out of her. "I did my sister's, and I did all of her friends'. You'd get them sat down, and you'd put your hands on their head, and they'd *talk*. They'd just shut their eyes and tell you." She puts the other shoe on. She does up the strap. "Nobody dies on this floor," she says.`],
      ],
      bye: [`Tea, Lena. Think about tea.`, `(Go round the trolley.)`],
    },
  ],
});

export const BOARD = place('hc_board', {
  corp: [
    { // a man of forty-two, in the hall, with a rehearsed laugh
      open: `"Ha!" says the man beside you, softly; and he frowns. "Ha, *ha*. No." He sees that you've heard. "I've been asked up," he says. "It's my first. They say that one ought to have a good laugh about one. I've had lessons. I'm waiting for somebody to say something *funny*."`,
      after: `He's watching the group by the lectern as a cat watches a tap. "Was that a joke?" he says. "They've stopped. Damn. What did you say?"`,
      back: `"I got it in!" he says. "It was perfect. It came from right *down* here. He'd been telling us about his brother's funeral."`,
      asks: [
        [`What are you up here for?`, `"One's *looked* at. There's a seat that comes free on the lower table, once in, oh, I couldn't tell you; and they ask up six of us, and they give us a drink. The one last time was marvellous. He never spilled anything. And then he did, it was only a drop, and he went as white as his *shirt*."`],
        { if: CHAIR, q: `Have you met the Chair?`, a: `"He took my hand! He has it in both of his, and he goes, pat, pat. And he said, 'How kind of you to come.' I nearly wept. And he'd moved on; and I heard him say it to the fellow with the *tray*." He straightens his cuffs. "It was just as kind," he says.` },
        [`What do they all talk about?`, `"It's the light, and who's looking well. I said that I'd come up by the car, and there was a silence. One doesn't *come*, you see. One's simply here." He tries it again, under his breath. "Ha," he says. "I had a perfectly good laugh of my *own*. It used to make my wife laugh."`],
      ],
      bye: [`A man walks into a lift.`, `Use the old one.`],
    },
    { // a man of forty-four, in the hall, who prices things
      open: `"Forty," says the man in the hall, about you. It's quite friendly. "I'm sorry. I'm in Valuations. I can't stop. It's the boots that let you down. That chandelier's six thousand; and she's nine, with the earrings, and three without. I was at my own *sister's*, and I'd done the baby."`,
      after: `His eyes go down you, and up again. He writes nothing down. "Forty-*two*," he says. "It's the way that you listen. Go on."`,
      back: `"I did myself this morning," he says. "I was shaving. I did it twice, in case I'd left something *out*."`,
      asks: [
        [`What was the most you ever put on anything?`, `"There was a woman came in with a jug. It'd been her gran's, it was cracked. I said, 'It's a quarter-scrip.' She said, 'I know that. I only want somebody to look at it.' So I looked at it." He takes a while over it. "I couldn't get it to *stop*," he says. "It just kept on going up."`],
        [`And the hill itself?`, `"I've done that. It's a big number. It's a *very* big number, and it's all of it down there." He tips his glass towards the floor. "It's all underneath," he says. "It's the coal, and it's the paper; and there's a line that just says 'yield'. You take that away, and it's a nice view and an orange tree."`],
        [`What does it cost to stay here?`, `"One doesn't get a bill." He's looking round at the necks, and at the glasses. "I did ask, once, in my first year. They told me that it was all *included*. I said, 'In what?' There was such a silence. I went and had a lie-down."`],
      ],
      bye: [`(Hide your boots.)`, `Forty-three. I'm improving.`],
    },
  ],
  gilded: [
    { // a woman of forty-six, in the hall, who has had every conversation
      open: `"You're going to say, 'What a lovely room,'" says the woman on the sofa, not opening her eyes. "And I'm to say, 'It's the glass.' And then you'll ask after my dog. I've had it four hundred times. Would you do something for me? Would you say *anything else?*"`,
      after: `She's opened one eye. "That was nearly something," she says. "Do another."`,
      back: `"Somebody told me that they'd got a stone in their shoe," she says. "I've been thinking about it for *days*."`,
      asks: [
        [`There's coal in the ice.`, `She sits up. She has a look in her glass, and she looks at you, and there's a smile starting, somewhere a long way down. "Is there?" she says. "There *isn't*. You made that up. You just looked at me, and you made it *up*." She lies back. "Oh, that's delicious," she says. "I'm going to have it with my supper."`],
        [`How long have you been coming to these?`, `"I had a green dress," she says, as if that were a date. "I broke my heart in this room, over by the piano. I came back the next year, and I couldn't remember who it *was*. I had to ask the piano."`],
        [`What happened to the dog?`, `"What a clever thing to ask. Everybody asks how he *is*." She's quiet. There are people laughing, across the room, all on the same note. "He died," she says. "He did it under that chair, during the speeches, and he never made a sound. I've always thought that it was the best *manners* I ever saw in this room."`],
      ],
      bye: [`It's the glass.`, `(Give her the stone out of your shoe.)`],
    },
    { // a man of forty-six, in the hall, who has been married to the same woman twice
      open: `"We've *met*," says the man, and takes your hand. "No, don't tell me. It was at the lake. You had a little boat." The woman on his arm is looking at the ceiling. "He's never seen you before in his life," she says. "He said it to me at our *wedding*."`,
      after: `"It was the boat that I remember," he says to you. He's got no doubt at all. "It had a stripe."`,
      back: `"There you are!" he says. "How's the *boat?*"`,
      asks: [
        [`Which wedding was that?`, `"The second," he says. "We'd been apart. I saw this marvellous woman across a room, and I went right over; and I said, 'We've met.' And she said, 'Hiro, you've got my *umbrella*.'" He turns to look at her. "My name isn't Hiro," he says. "I never got to the bottom of that."`],
        [`Was there ever a lake?`, `"There was! One rowed. There were *swans*." "It was the fountain," says the woman on his arm. "It was my birthday. You were stood in it, with a tray." He gives that some thought. "There was very definitely a breeze," he says.`],
        [`What do you do all day?`, `"I forget things. I'm really awfully good at it. I put it all in a book, and then there's the business of the book. She'll say, 'It's in your pocket, dear.' It always is." He pats the pocket. He takes it out, and he opens it. "It just says 'boat'," he says.`],
      ],
      bye: [`It had a stripe.`, `The boat's very well. Thank you.`],
    },
    { // a woman of thirty-eight, in the hall, who has married the same man twice
      open: `"You'll have to be a dear," says the woman, across her husband, "and say that you had a boat. It's so much *quicker*." He's beaming at somebody over your shoulder. "He'll do the lake," she says. "And I'll do the face. We're really rather good. We've had people cry."`,
      after: `"He's off," she says. "Look. He's telling that waiter that they've met. Quick, while there's a *gap*."`,
      back: `"He called me by my name this morning," she says. "I dropped a cup. We neither of us knew where to *look*."`,
      asks: [
        [`Why did you marry him twice?`, `"Nobody else asked. No, that's what I say. That's the *line*. He'd forgotten that we'd parted, you see. He came home. He hung his hat up, and he said, 'What's for supper?' I had a whole speech. I'd had it by me for a year. I said, 'It's *fish*.'"`],
        [`Is he ill?`, `"He's perfectly well! He's always done it. He left his own brother in a lift." She's watching him. He has hold of somebody's hand, and he's delighted. "I used to mind," she says. "And then I thought, there's nobody else in this room who gets to be met by him for the first time every single *morning*. He's awfully good at it."`],
        [`Were you happy?`, `"Oh, one was so *young*," she says; and she looks across at him, and she begins to laugh. It goes on a moment longer than it ought to. "Would you get me some water?" she says. "Not from *him*. He's armed."`],
      ],
      bye: [`I had a boat. It had a stripe.`, `(Fetch the water.)`],
    },
    { // a man of forty-six, in the hall, trying to look like his portrait
      open: `"It's the *chin*," says the man in the hall. There's a portrait behind him, in a gold frame. It's of him, and it's a good deal nobler. "I was looking at a bird. He got it down in an afternoon. I've been trying to get my face round it ever since. Is that nearer? It's the left side that *goes*."`,
      after: `He gets the chin up. It trembles, but it stays. "Ask me quickly," he says. "I can do about a minute."`,
      back: `"There was a man bowed to it," he says. "I was standing *next* to it. I said, 'How do you do?' and he asked me to mind the frame."`,
      asks: [
        [`Who are all the others?`, `"That's the Board. One's told to think of something *large*. And one's to keep one's mouth shut, it's the teeth, they never come out." He squints along the gold frames, one after another. "Do you know," he says, "I think that they were every one of them looking at a bird."`],
        [`What was the bird?`, `"I don't know. It was on the sill. It was small, and it was cross, and it was all rain; it looked in at us. And I thought, 'I wonder where you're *going*.' That's what he's got there. That's the face. I've never had it since. I thought that it was *me*, and it was only the bird."`],
        [`Couldn't you have it done again?`, `"I did sit. I sat for a week. He was very good about it. He's got it at the back, with a cloth on. He said, 'It's an excellent likeness, sir.'" The chin goes, all at once, and he puts a hand over it. "And we agreed," he says, "that it had better not be *hung*."`],
      ],
      bye: [`Think about the bird.`, `(Mind the frame.)`],
    },
  ],
});

export const WORKS = place('hc_works', {
  tech: [
    { // a woman of forty-six, on the chip line, with a family sneeze
      open: `"Hold your *breath*," says the woman, through her mask, and she waits, with a pair of tweezers up in the air, until you have. "Thank you. We'd an aunt who sneezed. It was one time. There's a whole year of eyes that went out of here that blink *twice*."`,
      after: `She puts something down that you can't see, on something that you can only just see. "There," she breathes. "Talk to the floor."`,
      back: `"I had a tickle," she says. Only her eyes show, and they're enormous. "I held it for eleven *hours*."`,
      asks: [
        [`What do you make here?`, `"It's what goes in. It's the bit in the hand that tells it to be a hand. My mother was on this stool, and her mother. They knew what it all did. I've got it in a book. It says, 'Do this,' and it says, 'Don't do that.' It doesn't say *why*. There's a page missing, and we've all of us left a gap."`],
        [`Is it hard on the eyes?`, `"I don't see anything that's further off than a teacup. I met my husband at that distance. I went home, once, without my glasses on, and there was a man in my kitchen. I *waved*." She moves a speck by a speck. "I'm told that there's a view," she says.`],
        [`What does "down a point" mean?`, `"It means there was one in the hundred that wasn't right. It's always the one. We've looked. We've had the floor up. My mother thought that it did it on *purpose*. She'd say, 'It wants us to know it could stop.' She used to put a saucer of milk out."`],
      ],
      bye: [`(Breathe out. In the corridor.)`, `(Say it to the floor: thank you.)`],
    },
    { // a man of twenty-five, on the chip line, who hears clicks from behind the door
      open: `"Was that it?" says the young man. He's got his back to a steel door, and he's gone very still. "It went *click*. It's behind there. It's the core, and nobody goes near it. I'm on the end stool. I drew the short straw. I'd not known that there were *straws*."`,
      after: `He tries to look at you, and his eyes slide away to the door again. "It's when you're *not* listening," he whispers. "Say something."`,
      back: `"I clicked back," he says. He's gone the colour of his mask. "I did it with my tongue. I did two. It did *three*."`,
      asks: [
        [`What's behind it?`, `"It's what runs it all. It's every hand, and it's every eye. There's Lawal, he sits with it, he's got the wires in. He's been there forty-one years. He's nice. He'll say, 'Hello, Jonah.' I've never told him my *name*. I thought about that, after. I suppose that I'd thought it quite loudly."`],
        [`Couldn't it just be the pipes?`, `"That's what I said! I said it to the shift, 'It's the pipes.' And they all nodded. They all said, 'It'll be the *pipes*, Jonah.' It was like when you're little, and you say there's something under the bed, and nobody'll come and *look*."`],
        [`Can you change stools?`, `"When there's somebody new. That's when you move up. There's nobody been new since me." He glances down the line, at the five white backs. "I could do with your name," he says. "I'm not *asking* you. I'm only saying that it's a good stool. It's got a cushion."`],
      ],
      bye: [`It'll be the pipes, Jonah.`, `(Click. Just the once.)`],
    },
  ],
  corp: [
    { // a man of thirty-three, by the chip line, sent to find the missing point
      open: `"I'm not here," says the man with the clipboard. "I'm from Yields. I was sent down for the afternoon, to find a point that's gone missing off line three. That was four *years* ago. I've got a peg. They've knitted me a hat."`,
      after: `He ticks something on the clipboard. You can see it. It's a drawing of a duck. "I'm being thorough," he says. "What was it?"`,
      back: `"There was a letter from upstairs," he says. "It said, 'Any progress?' I've put it with the *others*."`,
      asks: [
        [`Did you ever find it?`, `"It was in the first week." He looks along the line, and he lowers the clipboard. "It's the third machine. She's got a bearing that's a hair out. It's ten minutes with a spanner. And I'd have written it up, and gone back to a room with no window and forty desks. I came down here, and there was somebody *singing*."`],
        [`What would they do, if they knew?`, `"I'd be reviewed. And so would they, there's six of them on a line that ought to take four. That's what else I found." He hasn't written that down, either. "It's the only bit of proper work I've ever done," he says. "I've been *not* finishing it, as hard as I can."`],
        [`What's the hat like?`, `"It's got *ears*," he says, with great dignity. "It was for my birthday. I wasn't sure if I ought to declare it."`],
      ],
      bye: [`Be thorough.`, `(Admire the duck.)`],
    },
    { // a woman of twenty-six, by the chip line, in love with a pair of eyes
      open: `"They're brown," says the young woman, sitting by the glass with her mask pulled down for a minute. "There's a bit of green in the left one. That's all I've got! He's on the second machine, and we're all wrapped up to *here*. We've been looking at each other since the spring. I went to the refectory. I couldn't find him *anywhere*."`,
      after: `She puts the mask back up, and all at once there's nobody there but a pair of very worried eyes. "Yes?" they say.`,
      back: `"I sat next to somebody at lunch," she says. "He'd got crumbs all down him. He was telling a story about a *drain*. And he looked up. Oh dear. I had to go. I'm giving it till Thursday."`,
      asks: [
        [`Couldn't you say something?`, `"You can't talk on the line. It's the breath. So I blinked. I did it slowly, it's what cats do. And he dropped a tray." She presses her hands together. "It was six thousand scrip's worth of *thumbs*," she says. "He's still paying it off. He's never once blamed me. I can see that he hasn't."`],
        [`What if he isn't what you think?`, `"I know! I've given him a chin. I've given him a voice; it's quite low. I've got him being kind to his mother. And he's probably done the same, he's probably got me being *tall*. What if there's the four of us, and only the two who aren't there get on?"`],
        [`What are you doing down here?`, `"I'm Records. I count them out. It's four hundred a day, and I put them in the book; and it's got a column for where they went. It's all just the one word, it's 'Slope', all down the page. I'd like to *see* one of them. I'd like to see somebody pick up a cup."`],
      ],
      bye: [`(Blink slowly.)`, `Give him till Friday.`],
      when: [{ if: F('hc_leash', 'cut'), text: `The young woman's got the book open, and she isn't writing in it. "It's gone quiet," she says. "They all used to say where they were. It was like having the window open. And now they've gone off, all of them, and there's not one that's *telling* us." She's got the mask pulled down. She looks frightened, and she looks about sixteen. "Good," she says.` }],
    },
  ],
});
