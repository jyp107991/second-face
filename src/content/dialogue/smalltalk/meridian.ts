import { ANY, F, NOT, WARM, place } from './lib';

/** Meridian, the lower city: the Precinct and the line at its gate, Old Market, the Sink, Lantern Row and the Stacks. */

const IN = F('md_inside');
const CUT = ANY(F('dw_restored'), F('dw_freed'));

export const PRECINCT = place('md_precinct', {
  tech: [
    { // a man of twenty-seven, on the avenue
      open: `He has a ladder over one shoulder and a very clean rag. "I do the lenses," he says. "I wipe their eyes for them. Don't stand under it, it gets confused if there's two of us."`,
      after: `"I've to be at the next one by the half hour," he says. "It'll know if I'm not. It'll be looking right at where I'm not."`,
      back: `"It's you! I did you this morning," he says. "I mean that I saw you go across. You were a bit smeared."`,
      asks: [
        [`What does it do with everybody?`, `"It writes down that they went by. That's all, mostly. It's got eleven years of my mum going out for bread. I asked if I could have one, after. There's a form for it."`],
        [`What happens if one's dirty?`, `"It guesses. There was a fortnight when the one at the tram stop had a moth in it, and forty people got let off, and forty got sent for. I left the moth another day. I'm not saying why."`],
        [`Is there anywhere that they don't look?`, `"Down the Sink stair. There's no wire. And over at the mall, once you're through the doors; they count that from outside. I've got nothing to do there, so I go on my day off."`],
      ],
      bye: [`(Step out from under it.)`, `Look after the moths.`],
    },
  ],
  settler: [
    { // a woman of forty-four, on the avenue, who reports herself
      open: `"I've written myself in," says the woman, with some satisfaction. "'Swept the shared step, unasked.' I dropped it in at the station. Well, it's got to have something nice to read, hasn't it?"`,
      after: `"I'm just composing the next one," she says. "Is there an e in 'courteous'?"`,
      back: `"I put you in!" she says. "'Was civil to a visitor.' That's done us both some good, that has."`,
      asks: [
        [`Does anybody read them?`, `"It reads all of them. Everybody else only writes in to tell on people, so just think what it must be like in there. I put in a recipe, once. I got a receipt."`],
        [`What's it like to live here?`, `"The lamps work, and the water comes, and nobody's been stabbed on my stair. And I dream that I've left something switched on. I've had it for nineteen years. I don't own anything that switches on."`],
        [`Where should I get what I need?`, `"Kemp's, over the square: she's licensed, and you'll pay for that. The doctor's next along, and the same goes for her. If it's anything that you'd blush at, that's Old Market. It's only up the avenue."`],
      ],
      bye: [`I'll try to stay civil.`, `Put in that I said thank you.`],
      when: [{ if: F('md_flag_taken'), text: `"Somebody's had the flag," she whispers. She has her eyes shut tight. "I never saw. I've written in that I never saw. And I've written that I was looking the other way at the time and I thought that it was a lovely day."` }],
    },
    { // a woman of twenty-six, walking the avenue
      open: `"What time is it? Don't look at the bell, it'll see you looking." She is dressed, under the grey coat, in something that isn't grey at all. "I've got till nine, and it's two Tolls each way."`,
      after: `"I'm counting," she says, "but I can count and talk. What?"`,
      back: `"I got as far as the platform," she says. "The doors were open. And I stood there, and I thought, what if it's late coming back? And they shut."`,
      asks: [
        { if: NOT(F('lr_bout_won')), q: `Where are you going?`, a: `"Lantern Row. I've had this on under my coat every sixth day since the summer. It doesn't get going there till you've got to be home. They've thought of everything, haven't they?"` },
        [`What happens if you miss the bell?`, `"You're written down. Three times, and it's a night on the station bench, and then your landlord gets told, and he's got to think about whether he knew you. It isn't the bench. It's Mr Aske, thinking."`],
        { if: NOT(F('lr_bout_won')), q: `Why not go early?`, a: `"It'd be light. I couldn't. I'd have to look at people." She does up the top button. "I'm only going to stand on the bridge," she says. "I just want to see it with all the pink on."` },
      ],
      bye: [`The next tram's got doors as well.`, `It's a good colour on you.`],
      when: [{ if: F('lr_bout_won'), text: `"Was that you? In the pit?" It bursts out of her, and she claps both her hands over it. "I was there! I missed the bell. I've been written down. I've been written down, and I don't care, I shouted till I was sick."`, then: `"I've been again," she whispers. "That's two bells I've missed. One more, and it's the bench, and Mr Aske, thinking." She undoes the top button of the grey coat, and does it up again. "It was worth it just for the *hats*," she says.` }],
    },
    { // a woman of twenty-six, in the line outside the gate
      open: `"Are you in the line, or are you walking past it?" she says. "It's just that I've got to know. I'm the one who does the numbers."`,
      after: `She licks the chalk. "Quickly, then, or somebody'll say that they were in front of you."`,
      back: `"You were behind the man with the goose," she says. "He's gone. The goose got in, though. It's got a tag on its leg."`,
      asks: [
        [`How does it work?`, `"You put your face in front of the lens. If it's met you, you're in. If it hasn't, then it's a hearing. That's Tuesdays and Fridays, and there's been a lot of Tuesday. So I chalk a number on your hand, and we're fair about it."`],
        { if: NOT(IN), q: `And if I can't wait?`, a: `"There's the Ring, that's north up the wall, they'll have anybody. There's the docks, south. And there's a drain." She looks at the drain, and away. "I didn't say that. There's a warden goes over the top of it every quarter of an hour."` },
        [`What did you leave behind?`, `"A pump. I kept a pump, out in the Sallow, and it went off, and that's that. You'd be amazed what you can carry. I've got the handle. I don't know why I've got the handle."`],
      ],
      bye: [`I'm just walking past.`, `(Hold out your hand for the number.)`],
      when: [{ if: IN, text: `"It let you in." It isn't a question; she's looking at you as if you'd come back from under the ground. "What's it like? No, don't. Is it warm, though? You can tell me if it's warm."` }],
    },
    { // a woman of thirty-one, in the line, minding three children, none of them hers
      open: `"None of these are mine," she says. There are three of them, asleep on her coat in a heap. "I sat down. That's all that I did. I sat down and I looked as if I wasn't going anywhere."`,
      after: `"Shh." She moves somebody's foot off her knee. "All right. They're off."`,
      back: `"It's four now," she whispers.`,
      asks: [
        [`Where are their people?`, `"There's one's at the front, holding a place. There's one's inside, and they won't let her out in case she can't get back in. And this one says he's by himself. He's six. He's been very polite about it."`],
        [`What do you eat out here?`, `"There's a warden, the old woman, who can't stand to throw anything out. She comes off shift and she puts her tin down on the ground, and walks away from it, and shouts that somebody's stolen her dinner."`],
        [`Would they let you in?`, `"They would, I should think. I've got a trade, I can set type. But if I go up there now I'll have to get up." She doesn't look as if she minds as much as she'd like you to believe.`],
      ],
      bye: [`(Go away quietly.)`, `I hope it stops at five.`],
    },
  ],
  corp: [
    { // a woman of thirty-two, of the Plan office
      open: `"The trams are never late," says the woman in the good grey coat. "I'd like you to know that I'm the reason. If one's late, I move the time."`,
      after: `She looks at her watch, and then at the bell, and writes something on her cuff. "I have a minute. I've just made one."`,
      back: `"You're punctual," she tells you. You had not arranged to meet.`,
      asks: [
        [`Isn't that cheating?`, `"The Plan says that the schedule holds. It doesn't say what holds it." She lowers her voice. "I've done it so long that there's a Wednesday missing. I know where it went. Nobody's ever asked."`],
        [`What is the Plan?`, `"It's what is going to happen, with the dates in. People think that it's an order. It's more like... You know when somebody's so sure about dinner that you find you've laid the table?"`],
        [`What does it cost to ride?`, `"Two to Old Market, two to Lantern Row. The Stacks and Bridgeward are three. Clover's four, and you get off outside of the law. Don't ask for the docks. The board says that there's a line, and the river says there isn't."`],
      ],
      bye: [`I mustn't keep you.`, `I'm glad that somebody's in charge of it.`],
    },
  ],
  trader: [
    { // a woman of forty-nine, licensed for a shoe
      open: `"I do shoes. Well." The woman in the doorway holds up a licence, in a frame. "Have a look at that. 'To deal in shoe.' It's one letter. I put in for the other letter nine years ago."`,
      after: `"I've got the left on me," she says. "Was there something else?"`,
      back: `"It's a right-foot day today," says the shoe woman, looking up and down the avenue. "Come round tomorrow and I'll do you the other."`,
      asks: [
        [`So how do you sell a pair?`, `"On two days. You have your left on the one, and your right on the next, and I give you two receipts. I've got customers who've only ever come back for the one, and I think about them a lot."`],
        [`Can't you just ignore it?`, `"There was a man did hats. He put a feather in one. That's millinery, that is, that's another desk altogether." She breathes on the glass and shines it. "He's got a stall in the market now. He says that he's happy."`],
        { if: CUT, q: `Has the water changed things?`, a: `"It's down a fifth, since that business in the Sallow. You'll see people washing a shirt in what they boiled the egg in. It's been very good for shoes. Nobody's walking anywhere they don't have to."` },
        { if: NOT(CUT), q: `Is it dear to live here?`, a: `"It's not what it costs, it's what it costs to be let. There's a licence for the window. There's one for the step. My neighbour's got a cat, and it's got better papers than I have."` },
      ],
      bye: [`I'll come back for the right one.`, `I hope that you get your letter.`],
    },
  ],
  guard: [
    { // a man of thirty-five, on patrol
      open: `"Papers," says the warden. He looks at your boots while you're looking for them, and sighs. "Never mind that. Where did you get those?"`,
      after: `"Keep moving," he says, "or walk with me, and then we're both moving."`,
      back: `"Papers. Oh, it's the boots." He's lifted his heel out of his own, and he puts it back.`,
      asks: [
        [`Bad feet?`, `"It's eleven thousand steps, a shift. It tells me. It said that I'd fallen off by a third since the spring, and was there anything that I wanted to tell it. I'm thirty-five. I wanted to tell it plenty."`],
        [`What do I need to know in here?`, `"Curfew's nine. Keep to the avenue after dark, and carry your card where you can get at it. If somebody asks you what you're doing then have an answer. It doesn't have to be a good one. It goes in a box, and the box is small."`],
        [`Do you like it?`, `"I like the bit just before it gets light. You've got the whole place to yourself, all swept, with the lamps going. You think, this is what they meant. Then people start coming out."`],
      ],
      bye: [`I found them on somebody.`, `Put your feet up.`],
      when: [{ if: F('sk_pumps', 'seized'), text: `"I had a post on that pump house," says the warden. "Indoors. There was a stool." He's not angry with you. He just wants somebody to know. "The Pale have got it now. They've got my stool."` }],
    },
    { // a woman of sixty-four, a warden for forty years
      open: `"Stand still a second." She studies your face, from a good way back, with her head on one side. "No. I don't know you," the old warden decides. "I like to have a go before I ask the machine."`,
      after: `"I've still got the shape of you," she says. "Eyes, ears, chin. Go on."`,
      back: `"There you are! I had you before the lens did." She's as pleased as anything. "I had you by the walk."`,
      asks: [
        [`Didn't they always have the lens?`, `"I was on that gate for eleven years with a pencil. I'd have known your mother. You'd hear, 'That's Bett's lad, he's all right.' Now it's all in there, and nobody's anybody's lad."`],
        [`Shouldn't you have stopped by now?`, `"I'm down to retire in R61. It's a slip of somebody's pen, they had me as thirty. I've got the letter here. I'm not complaining. It says that I'm in excellent health."`],
        [`What's going on in the line outside?`, `"The hearings have got stuck. They'll tell you that it's Tuesday." She looks at the gate. "I lose my dinner out there, most nights. I'm terrible with it. I put it down and I can never find it again."`],
      ],
      bye: [`It's a good face to know.`, `I hope that you never find it.`],
      when: [{ if: F('md_status', 'citizen'), text: `"It says that you're a citizen," says the old warden, and she looks at you, and then for a long while at the card. "Does it? Well, it'd know. I've never seen you before in my life. Welcome home."` }],
    },
  ],
  drifter: [
    { // a man of thirty-six, in the line outside the gate
      open: `"It said 'no match'," says the man, to you, or to the wall. "I've been called some things. But you stand there and you put your face right up to it, and it's never even seen anybody like you."`,
      after: `"I've got one that people forget," he says, feeling his jaw. "I've had it said to me. What were you asking?"`,
      back: `"Have we met?" he says. He means it. He's hoping that you'll say yes.`,
      asks: [
        [`What happens now?`, `"A hearing. You tell somebody who you are, and they write it down, and then you're him. I've been practising. I keep putting in things that I've always thought that I should have done."`],
        [`Where do people sleep out here?`, `"Up against the wall. It holds the sun a bit, till about midnight. The fire's for the children and whoever's coughing. After that you just lie there and you learn a lot about other people's feet."`],
        [`Why come here at all?`, `"There's light. You see it from the last hill, and you think, there's somebody down there who's leaving it on for no reason. I'd walked for eight days. I cried, if you want to know. And then you get closer."`],
      ],
      bye: [`I'll remember you.`, `Put in all the things that you should have done.`],
      when: [{ if: IN, text: `"You were in front of me," he says, slowly. "You got in. I told them that I knew you, and they said, 'Who?' And I said, 'Exactly!'" He laughs, and after a time he stops. "What did you say to it?"`, then: `"You're the one who got in," he says. He's pleased with himself. "I'd know you anywhere. You see? That's all they've got to *do*. It's not hard."` }],
    },
    { // a woman of thirty-four, in the line, who sells her place in it
      open: `"I'm ninth," she says out of the side of her mouth. "Do you want to be ninth? It's two Tolls, and I'll go round to the back and come up again. I've been ninth six times."`,
      after: `"I'm eighth now, since we've been talking. It's gone up."`,
      back: `"Twenty-third," she says gloomily. "It was a rush on. I'll be worth something by tomorrow."`,
      asks: [
        [`Don't you want to get in?`, `"I've been in. I had a room with a tap." She watches somebody shuffle up. "I got a notice. It said that I'd be 'realised elsewhere'. I'm being realised here. I'm making more than I did inside."`],
        [`Is there any work, for people out here?`, `"There's a man comes down from the Ring for hands to strip the towers. He weighs the steel and he pays. There's the docks, if you can stand to be shouted at in the dark. Neither of them'll ask you for your face."`],
        [`Does anybody pay it?`, `"People with children, mostly, so I don't charge them. And then I'm at the back with nothing and I say to myself, 'Never again.' That's the worst thing about it. It's just no way to run a business."`],
      ],
      bye: [`I'll wait my turn.`, `Good luck with ninth.`],
    },
  ],
});

const FIXED = F('mk_dial_fixed'), BROKE = F('mk_dial_broken'), DRY = NOT(ANY(FIXED, BROKE));
/** Taken away by the gate (sold, it goes on talking); cut off, it stands there dumb. */
const KIOSK_GONE = F('mk_kiosk_outcome', 'reported');
const KIOSK_CUT = F('mk_kiosk_outcome', 'cut');

export const MARKET = place('md_market', {
  settler: [
    { // a man of thirty-five, with a box
      open: `"I think that it's a knee," says the man on the crate. He's got a sealed steel box in his lap, and he shakes it by his ear. "It was only six Tolls. He said I'd be able to tell by the weight."`,
      after: `Something shifts in the box. "Hear that? That's a hinge," he says. "What did you want?"`,
      back: `"It's not a knee," he tells you. "I had it by the stove, to see if it'd open, and it said something."`,
      asks: [
        [`What do you want a knee for?`, `"I don't. I've got two. But I've been past those stalls every day of my life, and it's all in boxes, and I thought, just the once." He strokes the lid. "You don't know, do you? It could be anything."`],
        [`Can't somebody open it for you?`, `"There's Liesel Kuhn, up in the north corner, with the eyeglass. She'd open it. But she'd tell me what it was, wouldn't she? And if I had to have it put in, then I'd have to go down to the Sink, and I don't like stairs."`],
        [`Who sold it to you?`, `"A young man on a blanket. He'll buy anything, and I suppose that he's got to put it somewhere after. He said, 'No questions.' I only had the one."`],
      ],
      bye: [`Put it back by the stove.`, `Ask it what it is.`],
    },
    { // a man of twenty-seven, on the dead escalator
      open: `"It moved," says the young man on the escalator. He has both hands flat on the step. "I'm not joking. It went down a tooth. My granddad sat here till he was seventy, waiting for that, and he'd just gone home for his tea."`,
      after: `"Say it quietly. You can feel it better when it's quiet."`,
      back: `He is one step lower than he was the last time you saw him. He points to it. He's too moved to talk about it.`,
      asks: [
        [`What's it for?`, `"It takes you up. You stand on it, you don't do anything, and it takes you up to where the shops were, and there were lights in the floor. Everybody did it. They did it with their hands full."`],
        [`There isn't an up any more.`, `"There's the sky," he says. "It goes up to that." He's plainly thought about it for years, and it's never struck him as a difficulty.`],
        [`Don't you have work to go to?`, `"I had. I've a cousin who comes by and tells me about it. I'm not going to be the second one in the family who'd just gone home for his tea."`],
      ],
      bye: [`I hope that it goes.`, `(Go down quietly, one step at a time.)`],
    },
    { // a woman of twenty-seven, in the standpipe queue
      open: `"I'm not pushing in," says the young woman, and she turns, so you can see that there's a baby on the front of her. "I'm only leaning. If I lean then people sort of flow round."`,
      after: `The baby has got hold of your sleeve. "You're part of it now," she says. "What was it?"`,
      back: `"She knows you," says the young woman. The baby is looking at you with open hatred. "That's her knowing face."`,
      asks: [
        { if: DRY, q: `Is it always like this?`, a: `"The wardens count us at noon, and then at six. They write how many. You'd think that somebody'd look at it and say, 'Forty people, for that dribble?' But I think it goes in under 'forty people'."` },
        { if: BROKE, q: `Is the water any good?`, a: `"It's coming up brown first thing, and then it's lovely. It just runs. She was sat in the gutter in it yesterday, shouting. I should have moved her. There were six of us stood there, and nobody could."` },
        [`How old is she?`, `"Five months. I'm meant to take her up to the gate and have her looked at, by that lens. If you leave it past the half year there's a fine. I keep thinking, if I don't, then nobody'll ever know about her but us."`],
        [`Where do you live?`, `"Up over the cloth. It was a shop for just socks. There's still a leg in the window, only the one, pointing. My husband hangs his hat on it."`],
      ],
      bye: [`(Take your sleeve back, gently.)`, `Goodbye. I'm sorry about my face.`],
      when: [
        { if: FIXED, text: `"It says point eight and it's point eight!" says a young woman with a baby on her front. "I counted it out at home, in cups. I've had to sit down. You get so used to being told, don't you?"` },
      ],
    },
    { // a man of twenty-eight, at Auntie Wen's, who asked
      open: `"Don't," says the man at the end of the table, very quietly, as you look at the board. "It says don't ask. I asked." He's got a full bowl in front of him, and it's gone cold.`,
      after: `"It's a lot of small ones," he says, to himself. And then, "Sorry. What?"`,
      back: `He's got the plain. He is eating it with his eyes shut. "I'm all right as long as nobody describes anything," he says.`,
      asks: [
        [`What is it?`, `He opens his mouth. He looks across at the counter, where the small old woman's ladle has stopped moving. "It's delicious," he says loudly. The ladle starts again.`],
        [`Is the plain all right?`, `"The plain's two, and it's the best thing in this whole city. I've had it every day for nine years. I was happy. I'd got a rise. I just thought that I'd treat myself."`],
        [`What do they talk about in the queue?`, `"It's better than the paper. The paper's a day late. If there's somebody dead, or somebody with chrome, or there's a do up at the Crown, then it's been round this queue before they've got their coat on."`],
      ],
      bye: [`I'll have the plain.`, `(Do not ask.)`],
    },
    { // a man of twenty-four, at Auntie Wen's, who is on his third bowl
      open: `"I don't even like noodles," says the young man, in despair. It's his third bowl. He's looking over your shoulder at the queue, and he sits up very straight. "No. That's somebody else's hat."`,
      after: `"Move a bit to the left. I can't see the door. Thanks. What?"`,
      back: `"She came!" he says. "She sat there. She said, 'Is anybody sitting there?' and I said, 'I don't like noodles.'" He puts his head down on the table.`,
      asks: [
        [`Who are you waiting for?`, `"She's got a green hat. She told a story in the queue, about a goat, and everybody was laughing, and I'd got to the front, so I never heard the end. That was in the spring. It's two Tolls a day."`],
        [`Why not ask somebody?`, `"I did. I asked Auntie Wen. She looked at me, and she said, 'Tomorrow's two Tolls.' She's known all along. She knows how it ends, the goat and everything."`],
        [`Is there anywhere else worth eating?`, `"There's an old man does tea, on the other side of the court. He doesn't wait for the two. I'd go there, if I'd got any choice in it. The chairs are better."`],
      ],
      bye: [`Next time, ask about the goat.`, `(Move out of the way of the door.)`],
    },
  ],
  drifter: [
    { // a man of forty-four, by the court, who was called by his brother's name
      open: `"What does it call you?" asks the man. He nods over at the east side, where the boy with the kiosk is. "It calls everybody something. It called me Edwin."`,
      after: `"I keep turning round when I hear it," he says. "Not mine. His. Go on."`,
      back: `"I went back," he says, "and I gave it the two Tolls. I just wanted to hear somebody say it."`,
      asks: [
        [`And you're not Edwin?`, `"That's my brother. He'd got my card on him, the night he went into the river. We'd swapped, for a joke, so he could get in at the gate. So as far as that thing knows, it's me that's drowned."`],
        [`Couldn't you put it right?`, `"I've been to the gate. They said they'd be glad to. They said that all I had to do was sign for him." He thinks about it. "I couldn't. He's got a very good record. He's never been late once."`],
        { if: NOT(ANY(KIOSK_GONE, KIOSK_CUT)), q: `How does it know?`, a: `"There's a wire goes up to the lamp. The boy'll tell you not to pull it. I don't want to know how it works. You don't ask, do you? If it's somebody that you haven't heard from."` },
      ],
      bye: [`Goodbye, Edwin.`, `What's your own name?`],
      when: [{ if: KIOSK_GONE, text: `"It's stopped," says the man. "That box of the boy's, over on the east side. It used to call me by my brother's name." He looks across at the clean square where it stood. "I'd got two Tolls out ready. I don't know where to put them."`, then: `"I said it myself, last night," he says. "'Edwin.' Out loud, in the kitchen, just to see." He rubs his jaw. "It's not the same. I knew who it was."`, after: `"I'm all right," he says. "I've only got the one name to listen for, now. Go on."` },
        { if: KIOSK_CUT, text: `"It's stopped," says the man. "That box of the boy's, over on the east side. It used to call me by my brother's name." He looks across at it, standing there with its front dark. "I'd got two Tolls out ready. I don't know where to put them."`, then: `"I said it myself, last night," he says. "'Edwin.' Out loud, in the kitchen, just to see." He rubs his jaw. "It's not the same. I knew who it was."`, after: `"I'm all right," he says. "I've only got the one name to listen for, now. Go on."` }],
    },
    { // a woman of fifty-seven, in the standpipe queue, who counts
      open: `"There's thirty-nine in front, and there's you, if you're stopping," she says. She's sitting on her bucket. "I've done it in beans. I've done it with a bit of string. It always comes out that I go home with my knees wet and that's all."`,
      after: `"Forty," she says to somebody, and then she's all yours.`,
      back: `"I've brought a smaller bucket," she tells you. "It's just for my pride."`,
      asks: [
        { if: DRY, q: `Is it really being shorted?`, a: `"It's point eight on the notice, and it's point six on the dial. The notice has got a seal on it. My bucket hasn't. Caddo Vell goes up and hits the pipe with his wrench, and it doesn't do any good. We all feel better, though."` },
        { if: FIXED, q: `Is it better now?`, a: `"It's what it says that it is! You don't know what to do with yourself. I went home after a quarter of an hour, and there was the whole rest of the day, sitting in my kitchen, looking at me."` },
        [`Who gets the rest of it?`, `"It goes up the avenue. They're not bad people. I had a cleaning job up there, and they'd leave the tap running while they thought about something. I used to have to go and stand in the hall."`],
        [`Do you know everybody in it?`, `"Four of them are called Ofori, and no two of them related. There was a Mrs Ofori on our stair, the winter after the Burn, and she took in eleven. I'm an Ofori. You'd not think it to look at me. She'd have had you too, if you'd been there and you'd been cold."`],
        [`What did you do before this?`, `"This, love." She pats the bucket. "I've had three husbands and I met all of them in this queue. It's not what you'd choose. But you do get a good long look at them first."`],
      ],
      bye: [`I'm not stopping.`, `Keep an eye out for a fourth.`],
      when: [
        { if: BROKE, text: `"There's no queue," says a woman sitting on an upturned bucket, in the wet, with water going past on both sides of her. "They broke the dial, and it just comes. I've been coming here for forty years. I don't know who I'm behind."`, then: `"Some of us still come down at the old time," she says. "We stand in a line. It's only so that we can have a talk." She shifts along on the bucket. "You'd be fourth."`, after: `She looks behind her for whoever's next, and there's nobody. "I'm all yours," she says. "I don't know what else I'd be."` },
      ],
    },
  ],
  trader: [
    { // a woman of forty-five, who sells cloth
      open: `"That was a picture house," says the cloth woman, and she flaps a length of red at you. "It's the curtain. You get forty coats out of a curtain. If there's half a dozen people in red, all on the one tram, then that's me."`,
      after: `"Feel that. You don't have to buy it, just feel it. What did you want?"`,
      back: `"I've still got the red," she says. "I've got a yellow in, as well, off a bouncing castle. I won't lie to you, it squeaks."`,
      asks: [
        [`Where does the colour come from?`, `"Onion skin, rust, and walnut. And there's a blue that a man brings up from the docks, and I don't ask him. I boil it all on the roof of the shoe shop. You can tell what day it is by my arms."`],
        [`Who's behind the hatch?`, `"Half-Price? There's a hood and there's a box that talks. The jobs go up on the board, you do it, and there's a hand comes out with the money. He pays half. People complain about that, but they come back with all their fingers."`],
        [`Don't the wardens mind all this?`, `"They stop at the doors. They stand out there and count us in, and they count us out. One of them's been in for a waistcoat, though. He took his hat off, so that he wasn't there."`],
      ],
      bye: [`I'll think about the red.`, `Does it stop squeaking?`],
    },
    { // a man of thirty-eight, at Auntie Wen's, who rents spoons
      open: `"Spoon?" says the man, and he opens his coat. There's about thirty of them in there, in loops. "It's a button for the bowl. It's three if you're going to bite it."`,
      after: `"You think about that spoon," he says kindly, "and I'll think about yours."`,
      back: `"I've been keeping the good one back for you," he says. He says it to the woman behind you as well.`,
      asks: [
        [`Doesn't she have spoons?`, `"She did. People walked off with them. So I went round, and I bought them all back, and I said to her, 'What do you want for the lot?' And she thought about it, and she said, 'Peace.'"`],
        [`Is that a living?`, `"It's a button here and a button there, and then you hear things. You'd be surprised how much people say to a man who's washing up. I got my flat from it. I got my wife! She was a three-button."`],
        [`What do you hear, then?`, `"There's always work on that board in the court, if you've got a strong stomach. There's rooms going in the Stacks, in Block Seven, if you've got strong legs. And don't buy anything on the Row that you've got to lie down for."`],
      ],
      bye: [`I've brought my own.`, `(Hand him a button.)`],
    },
  ],
  labourer: [
    { // a man of fifty-eight, scrap, who took the roof off
      open: `"I took the roof off this," says the big man, by the scrap. He looks up at where it isn't. "Me and eleven others. It was glass, all of it, right the way along. You never saw anything as good as the day we'd finished."`,
      after: `"I'm only sorting," he says. "It'll all still be scrap in a minute."`,
      back: `"It was raining," says the scrap man, "and she said, 'Who had the roof off?' And I said, 'It wasn't me.' It's thirty years, and I still say it wasn't me."`,
      asks: [
        [`Why take it off?`, `"It was coming down by itself, a pane at a time, on people. So we thought, let's get it over with. And then there was a sky. There were people born in here who'd never thought to go and look at it."`],
        [`Who buys all this?`, `"The steel goes round to the Ring, or it goes down to Carrick, on the river, for the boats. The copper I don't show to anybody. There's a gunsmith up the far end who wants springs, and he never says what for, and I never say 'I know what for.'"`],
        [`What did you do with the glass?`, `"It's out on the Flats. It's a joke! There was a warden wrote that down, though. They sent somebody out to look."`],
      ],
      bye: [`It's a good sky.`, `I won't tell her that it was you.`],
    },
  ],
  street: [
    { // a man of thirty-six, who queues for other people
      open: `"I'm not here," says the man, comfortably. "I'm at the standpipe, and I'm outside Wen's, and I'm third for the tram. I queue for people. I'll be wherever you like, for a button an hour."`,
      after: `"I'll have to put you down as a client if this goes on. What is it?"`,
      back: `"I'm on my break," he says. He's in the queue for the tea. He's nearly at the front of it. "I just like to watch," he says.`,
      asks: [
        [`How can you be in three queues?`, `"You need a good coat, and somebody who'll say, 'He's just behind that pillar.' I've got a lad who does the pillar. The rest of it's being remembered. I tell every one of them that their hair looks nice."`],
        [`What's the longest you've done?`, `"The gate. I did four days, for a family, and I got up to the lens for them, and it knew me. It said, 'Welcome home.' I had to turn round and explain that I was only holding it for someone."`],
        [`What's worth queueing for, here?`, `"Wen's. And there's the hatch, if you're after a job of work, although that's more of a crowd. Nobody's ever asked me to hold a place for chrome. They seem to want to be there."`],
      ],
      bye: [`I'll stand in my own, thanks.`, `Your hair looks nice.`],
      when: [{ if: WARM('meridian', 25), text: `"I've had three people this week pay me to stand next to you," says a man in a good coat, who seems to be in more than one queue. "They want to be seen. They've heard about you. I've told them that you never stop anywhere for long, so it's extra."` }],
    },
    { // a man of twenty-nine, in the standpipe queue, who writes the slogans
      open: `"'The dial's theirs, the thirst's ours,'" he says, trying it. "No? What about, 'Point eight, my arse'? I like that. But you've got to be able to chant it, and people breathe in at the wrong place."`,
      after: `"Say something in three beats," he says. "It doesn't matter what. I'll take anything."`,
      back: `"'Turn, it, up,'" he says. "Oh, that's good. That's been there the whole time."`,
      asks: [
        [`Do they listen?`, `"A warden told me that he liked the one about the pipe. He asked if he could have it for a birthday. That's the trouble. It's a small city. They all go home and hum it."`],
        { if: DRY, q: `What would you do, if it was up to you?`, a: `"There's some want to go up the avenue with a sheet of names, and there's some want to go at the dial with a wrench. I'm a words man. I'll have to find something that goes with either."` },
        { if: ANY(FIXED, BROKE), q: `You'll be out of work now.`, a: `"I've had an offer! There's a man who does tea, and he wants something for his sign. I've given him, 'Sit.' He said that he'd already got that. I said, 'Yes, but now you've chosen it.'"` },
        [`Did you write the one on the wall?`, `"The one outside the gate? 'You count'?" He looks at his feet. "I wish that I had. I went out and stood in front of it for an hour. It's only got the two words, and they're both somebody else's."`],
      ],
      bye: [`Turn. It. Up.`, `Leave a gap for them to breathe.`],
    },
  ],
});

const SK_FLOOD = F('sk_flooded'), SK_DRY = NOT(SK_FLOOD), SK_WON = ANY(F('sk_pumps', 'retimed'), F('sk_pumps', 'paid')), SK_LINE = NOT(ANY(SK_FLOOD, SK_WON, F('sk_pumps', 'seized')));

export const SINK = place('md_sink', {
  drifter: [
    { // a man of twenty-four, on the shelf, drying one boot
      open: `"I had two of these when I came down," says the young man. He's got a boot on a stick, over the fire. "The third board's loose. Everybody tells you that. They tell you as you're going in."`,
      after: `He turns the boot. It steams. "It's going to be a small one, when it's done," he says. "What is it?"`,
      back: `"It's a different boot," he tells you. "It came up by the raft. I've got a left, and a left."`,
      asks: [
        [`Why come down here at all?`, `"Nobody asks you who you are. I like that. There's no lens. I went a whole week before I noticed that I'd stopped doing my face." He shows you what doing his face looked like. It's very pleasant, and it's dreadful.`],
        [`Where do you get across?`, `"There's Jory, with the raft, he's two Tolls, and you stay dry. Or it's the walks. Test the middle of the board with your heel. It's the water's favourite, the middle."`],
        [`Is it safe?`, `"It's all right, if you keep west. East is the Pale's end. They don't like chrome, and they don't like debts. There's a white hand painted up, so that you can't say you didn't know."`],
      ],
      bye: [`The third board. Got it.`, `They'll go with anything, two lefts.`],
    },
    { // a woman of forty-four, on the shelf, chalking a line
      open: `"I do my own," says the woman. There's a chalk mark on the wall by her bed roll, with a date, and one under it, and one under that. "There's the big one on the pier. But I like to know what it's going to do to me."`,
      after: `She sights along the line with one eye shut. "Well, it's not come up while we've been talking," she says.`,
      back: `"I moved my bed up," she tells you, "and then I found that I'd moved it up to where next year's is."`,
      asks: [
        { if: SK_LINE, q: `Why does it rise every spring?`, a: `"There's three pumps, and in the spring they send two of them up the hill. It's on a board, with the clause and everything. I've read it. It's very clear. It's about how there's got to be growth."` },
        [`Why don't you leave?`, `"I did. I went up and I had a room, with a window. And I'd wake up in the night, and I couldn't hear it. That's a terrible thing, you know, to lie there and not be able to hear where the water is."`],
        [`What's the wall over there?`, `"That's Mother Lusk's. You give her the name and the year and where. It doesn't cost anything, it's only the chalk that's a Toll. I've got two on it, up by the corner. I tell them what it's doing."`],
      ],
      bye: [`I hope that it stays where it is.`, `Sleep a bit higher.`],
      when: [
        { if: SK_WON, text: `"Look at that. Come here and look!" There's a chalk line on the wall by her bed roll, and there's the water, and there's a hand of dry wall between them. "I keep touching it. It's just wall. Somebody's gone and given us back the pumps."`, then: `"I've drawn next year's in," she tells you, and it's *under* this one. She's put the date, and she's gone over it twice. "I've never had to bend down for it before."` },
        { if: SK_FLOOD, text: `There's no chalk line on the wall by her bed roll any more. There isn't a bed roll. "It went over the top of all of them," says the woman. "I'd got next year's drawn in. I thought that I was being gloomy."`, then: `"I found the chalk," she says. "It was in my coat. I went all round, looking for a wall." She shows you the place. It's up at the turn of the stair, and it's only the one line, and she'll have had to stand on something.`, after: `"Talk to me about something," she says. "Not that. I'll tell you if I'm not listening."` },
      ],
    },
    { // a woman of twenty-eight, on the landing, in Ocho's queue
      open: `"I'm not ill, I'm next," says the young woman. She's got one hand wrapped up in a scarf, and she's holding it up in the air like someone with a question. "It's a lot better than being ill."`,
      after: `"It only hurts if I put it down," she says. "What do you want to know?"`,
      back: `She shows you the hand. It has a row of very small neat stitches in it. "I counted them while he did it," she says. "He hums. Did you know that he hums?"`,
      asks: [
        [`What did you do to it?`, `"I was opening a tin for a cat. I haven't even got a cat. It was just sitting there on the walk, and it looked at me as if I had."`],
        { if: SK_DRY, q: `Is he really free, the doctor?`, a: `"He's free. He gets annoyed if you say it twice. I brought him an onion, and he looked at it like I'd hit him, and he gave it to the man on the next cot. So I don't know. Bring two."` },
        [`What does the other man do, with the green light?`, `"Teng? He buys." She pulls the scarf a bit tighter. "He came along the queue once, ever so polite, and asked if anybody was thinking of parting with anything. And there was somebody who was."`],
      ],
      bye: [`You can put it down now.`, `Mind the tins.`],
      when: [{ if: SK_FLOOD, text: `"He did this," says a young woman on the landing, and holds up her hand. There's a neat row of scars in it. "Ocho did. I'd cut it on a tin. It was about the least important thing that happened in here that whole day, and he hummed all the way through it."`, then: `"They've chalked him up on the wall," she says, "right at the top. He'd be *cross*. He'd say that there were people who wanted that space." She's turning the hand over, and back. "It's healed," she says. "You can hardly see."`, after: `"I keep on looking at it," she says. "You say something. I'm only looking at my hand."` }],
    },
    { // a man of twenty-eight, on the landing, listening to the pump
      open: `"One, two," says the man, with his head on one side; "one, two." He puts up a finger. "There. That's the third one resting. You stop hearing it after a year or so. I'm trying not to."`,
      after: `"I've lost my place," he says. "That's all right, it goes round. Go on."`,
      back: `"It missed one," he says. "In the night. The whole shanty woke up. And nobody said a thing, we just all lay there till it did it again."`,
      asks: [
        [`Who looks after them?`, `"Dagny Roos. She's got a scar down her face off a wrench. She keeps them going, and that's all that she does, she doesn't say where it goes to. You don't say anything to her about the stair. She lost her lad there."`],
        [`Is anybody in charge down here?`, `"No. We had a man who wanted to be. He got up on a crate and he gave a speech, and Mother Lusk asked him how he was spelling his name. She'd got the chalk out ready. He went and sat down."`],
        [`Where do people eat?`, `"There's Lusk's kettle, up on the shelf. There's whatever's on a stick. You don't buy meat down here, unless you saw it when it was walking about. I'm not being funny."`],
      ],
      bye: [`One, two.`, `I hope that it never misses.`],
    },
  ],
  street: [
    { // a woman of thirty-six, on the shelf, who sells dry things
      open: `"Dry matches," says the woman, very low, the way somebody else would say a name. "Dry socks. I've got a dry *book*. I can't let you hold it, you'll breathe on it."`,
      after: `"It's all sealed," she says, patting the bag. "Don't stand so close to it. You're damp."`,
      back: `"I sold the book!" she says. "He came down from the mall. He didn't want to read it. He just stood there and riffled it."`,
      asks: [
        [`Where do you keep it all?`, `"There's a cupboard at the top of the stair, up by the Precinct side. It's the driest place I've ever been in. I go and stand in it. Sometimes I'll have somebody else stand in it, for a button."`],
        [`Is there trade down here?`, `"There's me. There's Teng, but I don't count him, that isn't trade. If it's bandages that you want then you go to Ocho's place, over the water, and they give you them. It's no way to carry on. It's lovely."`],
        [`What do people want the most?`, `"Socks. You'd think they'd say 'out', wouldn't you? They'd say, 'I want to get up that stair.' I've asked. They look down at their feet, and they think about it, and it's socks."`],
      ],
      bye: [`(Breathe the other way.)`, `Keep them dry.`],
    },
    { // a man of thirty-seven, on the landing, who fishes things out
      open: `"Don't tread on the piano," says the man. There's a row of black and white keys laid out on the boards. "That's the top end. I've been a year getting it up. I've got it down to where it's just the low notes that are missing."`,
      after: `"You hold that," he says. It's an F sharp. "I can listen with my hands full. What?"`,
      back: `He plays you something on the planks with one finger. It goes tock, tock, tock. "You've got to imagine it," he says.`,
      asks: [
        [`Where is it?`, `"There's a pub under here. It's just by that post, about nine feet down. The glasses are still on the shelf. I go in by the window, and I have a look round, and I come out again. It's how I spent most of my twenties as well."`],
        [`What else is down there?`, `"All of it. It's a street. There's a barber's, with the chair. And I found a shoe shop, and I was down there trying things on, holding my breath, like an idiot, and I looked up, and I could see somebody's feet going by on the walk."`],
        [`Doesn't it frighten you?`, `"Only the stairs do. When there's a stair, and it's going down." He puts a key back straight. "I came up by one, the spring before last, and there were people coming the other way. I don't do stairs now."`],
      ],
      bye: [`(Step over middle C.)`, `I'd buy a ticket.`],
    },
  ],
  labourer: [
    { // a man of fifty, on the shelf, who used to be a pump hand
      open: `"Listen to that," says the big grey man, and he breathes in. It crackles. "That's nineteen years on the pump house floor. The girl over at the clinic says that it's coming along nicely. I said, 'What is?'"`,
      after: `"I'll do the talking on the way out," he says. "You ask me on the way in."`,
      back: `"I walked to the end of the shelf," he tells you. "And then I'd got to come back. They don't tell you that."`,
      asks: [
        [`What's it like in there?`, `"It's up to your shins and it's warm. And it's so loud that you stop having a voice. We'd do it all with our hands. I met my wife that way. It was a week before I found out that she'd a stammer."`],
        [`Why is the water warm?`, `"They run the hill's hot pipes alongside of ours. So it's their bath, really, going by. We used to say that you could tell when it was the Crown's night for it. It'd smell of oranges."`],
        [`Did they look after you?`, `"I'd a letter to say that my service had been recorded. I believe them. If there's one thing that they'll do for you, it's that."`],
      ],
      bye: [`(Breathe out, slowly.)`, `I'll go. You have a rest from it.`],
      when: [{ if: SK_WON, text: `"All three!" The big grey man on the shelf holds up three fingers, and he has to wait for a while for the breath to go with them. "All three of ours. I stood in there for nineteen years, wanting to lean on that lever. I'd like to shake whoever it was by the hand."` }],
    },
    { // a man of twenty-three, on the shelf, who carries people up the stair
      open: `"Up or down?" says the young man. He has got a chair strapped to his back, and he turns round so that you can see it. "Down's a button. Up's a Toll. I don't do pianos. There's a man keeps asking me."`,
      after: `"You could sit in it while you're asking," he says. "It'd help me to see how you'd go."`,
      back: `"There was a lady had me stop halfway," says the lad with the chair. "She wanted to look at the view. It's a wall. She said that she'd only ever seen it going past."`,
      asks: [
        [`Who can't manage a stair?`, `"The old ones, and anybody with the wet in them. They stop, on the fifth step. It's always the fifth. If there's water on it then you've not got time to stop. So I thought, well, I've a back."`],
        [`Where does it come out?`, `"There's two. The one's the Precinct, and you come up right by the square, under the lamps, and they look at you. The other one's the market. I like that one better. There's a smell of soup at the top."`],
        { if: SK_DRY, q: `Is there money in it?`, a: `"They give me what they've got. I got a tooth, once. I practise at night, when there's nobody on it, with sacks. I've got it down to forty seconds. I want it to be thirty, before the spring."` },
      ],
      bye: [`I'll walk.`, `Go for thirty.`],
      when: [{ if: SK_FLOOD, text: `The lad has got a chair strapped to his back, and he's sitting on the bottom step with it still on him. "I got nineteen up," he says. "I carry people. I'd practised for it. I'd got it down to thirty seconds. Everyone keeps telling me that it was nineteen."`, then: `He's carrying the chair up empty, and he's counting. "Twenty-eight," he says, when he gets to you. "I can do it in twenty-eight. I could have gone down twice more." He turns round, and he starts again from the bottom.`, after: `He's got one hand on the strap. "I can hear you," he says. "I've just got to keep my legs warm."` }],
    },
    { // a woman of twenty, on the walks
      open: `"Hold this, would you?" She has given you the end of a plank before you've said a word. "It's the third one. Everybody says to mind it, and they've been saying it since before I was born. I just thought, I've got a hammer."`,
      after: `"Lift your end a bit. That's it," she says. "You can talk and lift."`,
      back: `"I've mended it," she says, "and there's a man been in the water already. He'd stepped over it. He'd been stepping over it for thirty years."`,
      asks: [
        [`Who keeps the walks up?`, `"Whoever's getting wet. There's no rota. There was one, but it was written on a board, and somebody used it for a board." She takes a nail out of her mouth. "It's over there. You're standing on it."`],
        [`Where do they go?`, `"This one goes round by the pump house, and there's two wardens there who'll tell you to keep walking, so do. The clinic's south, over by the big light. East, there's a white hand on the wall. You turn round when you get to that."`],
        [`Aren't you frightened of the Pale?`, `"My mum owes them. They sent a girl round, and I was up a ladder, and she held it for me. She was about my age. She said, 'Ours is worse than this.' And then she remembered, and she did the voice."`],
      ],
      bye: [`(Let go of the plank, carefully.)`, `I'll tell people it's mended.`],
    },
    { // a man of twenty-seven, on the walks, who used to bail
      open: `"Don't mind me. It's a habit," says the young man. He's got a tin on a string, and he drops it in, and hauls it up, and pours it back in a bit further along. "I find it settles me."`,
      after: `In goes the tin. "Go on," he says. "I'm not getting anywhere with this."`,
      back: `"I did four hundred yesterday," he says. "It's the same tin. It's probably the same water."`,
      asks: [
        [`What's the good of that?`, `"What's the good of anybody's? There's a woman up there who gets paid to sweep the avenue. It's outdoors." He lets the string run through his fingers. "At least I know where mine goes."`],
        [`Have you never wanted to live up there?`, `"They'd have to see my face, and they did see it once. I was going to be hearing about something. I thought about it, and I went downstairs instead." He looks round, at all of it. "They've never sent anybody. I was quite offended."`],
        [`Is there anything down here worth finding?`, `"The old streets are still under there, with the numbers on the doors. Jory'll take you over the deep bit, on the raft. If you want to be frightened for nothing then go and look at the marks on the first pier, and see how tall you are."`],
      ],
      bye: [`I'll leave you to it.`, `Four hundred and one.`],
    },
  ],
  settler: [
    { // a woman of thirty-seven, at the clinic door
      open: `"Boots off, or it's the other door," says the woman on the clinic step, and she sees you looking for it. "There isn't one. It's just that they ask. It gives me a chance to look at their feet."`,
      after: `"I'm not a nurse. I'm only the step," she says. "But you can ask."`,
      back: `"Your left's a bit better," she says. She's not looked up as high as your face.`,
      asks: [
        [`What can you tell from feet?`, `"If they've got the rot, or the sugar, or if they walked here. If somebody's drunk. I can tell who's going to say that it's nothing. It's always somebody who's walked a very long way to say so."`],
        [`Do you work here?`, `"They had my husband on the end cot for eleven weeks. I swept up, so as not to sit. And then he went home, he's grand, he's a pain; and I'd got used to the broom."`],
        { if: SK_DRY, q: `Is there anything they need?`, a: `"Water that's been boiled. Bandage. Somebody to tell people to go away. It's that sign, it says 'free', and then it says 'sit', and there's folk who'll come in and do both and they've not a thing wrong with them."` },
      ],
      bye: [`(Take your boots off.)`, `They walked here.`],
      when: [{ if: SK_FLOOD, text: `She's sweeping the clinic step. The water's been over it, and there's mud on it, and she's sweeping that. "He held the door," she says. "Ocho did. So I'm doing the step." She waits, politely, for you to stand somewhere else.` }],
    },
  ],
});
