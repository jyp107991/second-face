import type { JobTemplateDef } from '../../engine/world/jobs';
import { check, later, out, over, res, tell } from './parts';

/** Something to be walked from here to there, shut. */
export const CARRY: JobTemplateDef = {
  id: 'carry', settledThere: true, weight: 1.2,
  titles: ['For {client}, in {place}', 'To {place}, shut', 'A box for {place}'],
  briefs: [
    'My box is in {home} and I am in {place}. {cargo}. Bring it to me shut and we will stay friends. {client}.',
    'Wanted, someone with a steady back, to walk one box to {place}. Inside: {cargo}. It leaves shut and it arrives shut. Ask for {client}.',
    'Paid for and waiting in {home}: {cargo}. I cannot come for it. You can bring it. {client}, {place}.',
  ],
  goal: 'Carry the box along the road to {place}.',
  words: { cargo: ['Pump seals', 'Lamp glass, packed in straw', 'Seed, dry', 'Needles, boiled and papered'] },
  client: { role: 'trader', ages: [30, 62] },
  twists: [
    {
      id: 'breathing', words: { cargo: ['Winter blankets', 'Work clothes, second hand', 'Rags for the presses'] },
      people: { runaway: { role: 'labourer', ages: [18, 30], spot: 'ahead', barks: ['Give me a minute with the sky.'] } },
      start: [{ if: { flag: '{job}.open' }, node: 'again' }, { node: 'cough' }],
      nodes: {
        cough: {
          speaker: 'narrator', text: 'Halfway there, the box coughs. You stop. It stops too, the way a person stops.',
          passives: [{ skill: 'survival', dc: 25, text: 'It has been getting heavier on one side and then the other since the first hill. Freight does not shift its weight to help you.' }],
          options: [
            { text: '(Cut the cords.)', effects: [{ set: '{job}.open' }], next: 'open' },
            { text: '(Put your mouth to the lid.) "Are you in there because you want to be?"', next: 'through' },
            { text: '(Walk on. Shut is shut.)', effects: [{ outcome: 'shut' }], exit: true },
          ],
        },
        through: {
          text: 'Nothing, for as long as it takes to decide something. Then, close to the wood: "I wanted to be somewhere else. This was the way that was going."',
          options: [
            { text: '(Cut the cords.)', effects: [{ set: '{job}.open' }], next: 'open' },
            { text: '"Then hold on to something." (Walk on.)', effects: [{ outcome: 'shut' }], exit: true },
          ],
        },
        open: {
          text: 'A {runaway.person} of {runaway.age} or so unfolds out of the straw in stages and stands there with {runaway.their} face turned up. "{client} paid what I owed in {home}. {client.They} says that makes it wages in advance. I said yes to the box because the gate asks questions, and I have had since the gate to think about the rest of it."',
          again: '"I\'m thinking," {runaway} says. "It goes quicker standing up."',
          options: [
            { text: '"What is the work?"', next: 'work' },
            { text: '"What did you owe?"', next: 'owe' },
            { text: '"Do you want to go to {place} or not?"', next: 'ask' },
          ],
        },
        work: {
          text: '"Cleaning the flues. You have to fit." {runaway.They} holds {runaway.their} elbows in to show you how you have to fit. "It\'s wages after the first year. {client.They} was very clear about the year."',
          options: [
            { text: '"And what did you owe?"', next: 'owe' },
            { text: '"Do you want to go or not?"', next: 'ask' },
          ],
        },
        owe: {
          text: '"Thirty. It was nine when I borrowed it."',
          options: [
            { text: '(Do the sum with {runaway.them}, out loud, in the dust.)', check: check('barter', 30), next: 'sum', fail: 'nosum' },
            { text: '"Do you want to go or not?"', next: 'ask' },
          ],
        },
        sum: {
          text: 'Nine, at what they charge in {home}, for the months {runaway.they} had it, is fourteen. {runaway} looks at the fourteen in the dust for some time. "So I\'m worked off by the end of the winter," {runaway.they} says. "If somebody says it to {client.their} face."',
          effects: [{ set: '{job}.sum' }],
          options: [
            { text: '"Then we say it to {client.their} face. Walk in beside me."', effects: [{ outcome: 'sums' }], exit: true },
            { text: '"Or you could just go."', effects: [{ outcome: 'freed' }], exit: true },
          ],
        },
        nosum: {
          text: 'You get to three different answers, and the wind takes two of them. {runaway} is kind about it.',
          options: [{ text: '"Do you want to go or not?"', next: 'ask' }],
        },
        ask: {
          text: '"Nobody asked, up to now." {runaway.They} looks back up the road and then along it. "There are wagons that will take anyone who can lift. But you would be walking in with an empty box, and {client} does not like an empty box."',
          options: [
            { text: '"I\'ll carry an empty box. Go on."', effects: [{ outcome: 'freed' }], exit: true },
            { text: '"Come in on your feet, then, and I\'ll stand next to you while you talk to {client.them}."', effects: [{ outcome: 'walked' }], exit: true },
            { text: '"I was paid to bring it shut." (Hold the lid.)', next: 'back' },
          ],
        },
        back: {
          text: '{runaway.They} gets back in. That is the part you will think about: {runaway.they} does not argue, {runaway.they} moves the straw to make it easier for you.',
          options: [
            { text: '(Tie the cords.)', effects: [{ outcome: 'shut' }], exit: true },
            { text: '"No. Get out. Go."', effects: [{ outcome: 'freed' }], exit: true },
          ],
        },
        again: { text: '{runaway} is sitting on the edge of the box. "Well?"', options: [{ text: '"Do you want to go or not?"', next: 'ask' }, { text: '"What did you owe?"', next: 'owe' }] },
      },
      outcomes: {
        shut: out('The box coughed. I carried it anyway.', '{client} knocks twice on the lid and listens, and is pleased by what {client.they} hears. "No trouble on the road?"',
          tell('"None. It\'s shut."', 'paid'), tell('"There is somebody in there, and you knew it."', 'shamed')),
        freed: out('There was someone in the box. There is not now. I have an empty box to deliver.', '{client} looks into the box, then at you, then into the box again, in case.',
          tell('"It was that light when I picked it up."', 'believed', { check: check('speech', 35), fail: 'unpaid' }), tell('"I asked. {runaway.They} said no."', 'unpaid')),
        walked: out('{runaway} is walking in on {runaway.their} own feet. I said I would stand there while {runaway.they} talked.', '{client} sees two people where {client.they} ordered none. {runaway} has not rehearsed anything. "Wages from the first day," {runaway.they} says. "Or I go and lift for the wagons."',
          tell('(Say nothing. Stand there.)', 'terms'), tell('"You heard {runaway.them}."', 'terms')),
        sums: out('{runaway} owed fourteen, not thirty. We are going to say so.', '{client} starts to talk about what {client.they} paid. {runaway} says "fourteen," and then says how.',
          tell('"I did the sum with {runaway.them}. It\'s fourteen."', 'fair')),
        lost_them: over('{runaway} is dead on the road, out of the box and in the open. There is nothing to deliver.', 'nothing'),
      },
      results: {
        paid: res('"Good," says {client}, and counts, and pats the lid the way you would a horse.', 'Paid in full. The box was still coughing when I left.', { pay: 1, standing: -3, news: 'A box came in shut, and it was not blankets.' }),
        shamed: res('"I know what I ordered," {client.they} says, not loudly. There are people at the board. {client.They} pays you to stop there being.', 'Paid, and told to keep walking. At least four people heard it said.', { pay: 0.7, standing: 3, news: 'Someone said out loud what was in {client}\'s box.' }),
        believed: res('{client.They} believes you, which is worse for somebody in {home}. "Half, for the walk. I\'ll have the rest out of them."', 'Half pay for an empty box and a straight face.', { pay: 0.5 }),
        unpaid: res('"Then you can go and ask {runaway.them} for your money," says {client}. A {client.person} by the board laughs, but not at you.', 'No pay. Somewhere {runaway} is lifting something heavy, for wages.', { standing: 6, news: 'The courier opened the box and let {runaway} go.', effects: [later('{job}.thanks', 6, [{ post: { from: '{runaway}', text: 'They pay us on the fifth day here, every fifth day, in the hand. I counted it twice the first time. I am sending what I think a road is worth. {runaway}.' } }, { give: 'tolls', count: 12 }])] }),
        terms: res('{client} looks at the people who are listening. "From the first day," {client.they} says at last, and pays you for a box, less the box.', '{runaway} works for wages, from the first day, and said it in front of people.', { pay: 0.6, standing: 5, news: '{runaway} walked in on {runaway.their} own feet and named {runaway.their} wage.' }),
        fair: res('It takes {client} a while to find the place where the sum is wrong, because there isn\'t one. "Fourteen. Until the thaw." {client.They} looks at you as if you had brought weather.', 'Fourteen, not thirty. {client} paid me less than {client.they} meant to and remembered my face.', { pay: 0.8, xp: 1.2, standing: 4, news: 'Someone did {client}\'s sums for {client.them} at the board.' }),
        nothing: res('', 'Nothing to deliver and nobody to tell.', { xp: 0.3, end: 'failed' }),
      },
      dead: 'lost_them',
    },
    {
      id: 'marked', words: { cargo: ['A pump head, greased', 'A hand mill', 'A set of dies, in oil'] },
      people: {
        owner: { role: 'settler', ages: [40, 66], spot: 'ahead', fights: true, courage: 35, barks: ['I made the lid, too.'] },
        second: { role: 'labourer', ages: [19, 34], spot: 'ahead2', fights: true, courage: 45, barks: ['Say it and I\'ll do it, {owner}.'] },
      },
      start: [{ if: { flag: '{job}.mark' }, node: 'mark' }, { node: 'stop' }],
      nodes: {
        stop: {
          speaker: 'owner', text: 'Two people are standing in the road and neither of them is hiding, which is the odd part. "That\'s mine," says the older one. "What you\'re carrying. Look under the lid if you like. I burned my mark in it."',
          options: [
            { text: '(Look under the lid.)', effects: [{ set: '{job}.mark' }], next: 'mark' },
            { text: '"I was paid to carry it, not to look at it."', next: 'stand' },
          ],
        },
        mark: {
          text: 'There was a mark. Someone has planed it off, and not well: you can feel the edge of it with your thumb. {owner} watches you feel it. "It went out of my shed in the spring. I\'m not saying {client} took it. I\'m saying {client.they} did not ask who did."',
          again: '{owner} waits. {owner.They} has been waiting since the spring.',
          options: [
            { text: '"Take it, then."', effects: [{ outcome: 'returned' }], exit: true },
            { text: '"What would you take for it?"', next: 'price' },
            { text: '"Come with me and say it to {client}."', check: check('speech', 30), effects: [{ outcome: 'brought' }], exit: true, fail: 'nocome' },
            { text: '"I believe you, and I\'m still carrying it."', next: 'stand' },
          ],
        },
        price: {
          text: '"I would sooner have it. But I would sooner have money than this conversation." {owner.They} thinks. "Fifteen. That\'s not what it\'s worth. It\'s what I could buy a worse one for."',
          options: [
            { text: '(Pay {owner.them} fifteen Tolls.)', if: { item: 'tolls', count: 15 }, showLocked: true, effects: [{ take: 'tolls', count: 15 }, { outcome: 'bought' }], exit: true },
            { text: '"Not out of my pocket."', next: 'stand' },
          ],
        },
        nocome: {
          text: '"I went once," {owner} says. "I got a cup of tea and a talk about how hard it is to know where things come from. I\'m not going twice."',
          options: [{ text: '"Then take it."', effects: [{ outcome: 'returned' }], exit: true }, { text: '"Then we have a problem."', next: 'stand' }],
        },
        stand: {
          text: '"Then put it down," says {second}, "and nobody has a bad afternoon."',
          options: [
            { text: '(Put it down.)', effects: [{ outcome: 'returned' }], exit: true },
            { text: '(Leave the road with it while they are still talking to each other.)', check: check('stealth', 35), effects: [{ outcome: 'slipped' }], exit: true, fail: 'seen' },
            { text: '(Fight for the box.)', effects: [{ fight: true }], exit: true },
          ],
        },
        seen: {
          text: 'You get as far as the ditch. "It rattles," {second} tells you, almost sorry. "It always rattled."',
          options: [{ text: '(Put it down.)', effects: [{ outcome: 'returned' }], exit: true }, { text: '(Fight for it.)', effects: [{ fight: true }], exit: true }],
        },
      },
      outcomes: {
        returned: out('I gave the box to the {owner.person} whose mark was planed off it. {client} is not going to like that.', '{client} looks for the box, and then behind you for the box.',
          tell('"It had {owner}\'s mark on it. {owner.They} has it now."', 'half'), tell('"I was robbed on the road."', 'robbed', { check: check('speech', 30), fail: 'half' })),
        bought: out('I paid {owner} for it, so now it has been sold once honestly.', '{client} runs a thumb along the inside of the lid and stops at the place.',
          tell('"I paid {owner} for that. You owe me fifteen and an answer."', 'square'), tell('(Say nothing.)', 'full')),
        brought: out('{owner} is coming with me to say it to {client.their} face.', 'It is not a long conversation. {owner} puts {owner.their} thumb on the planed place, and {client} puts {client.their} thumb next to it.',
          tell('(Let them have it out.)', 'bargain')),
        slipped: out('I got the box away from the two people who said it was theirs.', '{client} opens the lid, looks at the inside of it, not at what is in it, and shuts it again.',
          tell('"Two people on the road say it\'s theirs."', 'full'), tell('"Shut, as asked."', 'full')),
        beat: out('I fought two people for a box with a planed lid, and won it.', '"There\'s blood on it," says {client}.',
          tell('"It isn\'t mine."', 'blood'), tell('"It\'s {owner}\'s. So was the box."', 'blood')),
        beaten: out('They took the box off me and left me the rest. That was more than some would.', '{client} looks you over and does the sum: no box, a split lip.',
          tell('"It was theirs. They made that clear."', 'robbed')),
      },
      results: {
        half: res('"I bought that in good faith," says {client}, to the board more than to you. The people at the board have heard about {client.their} good faith. {client.They} pays for the walk.', 'Half pay, and the box is back where it was made.', { pay: 0.5, standing: 4, news: 'A stolen box went home to {owner}.' }),
        robbed: res('"That road," says {client}, and gives you something for the lip.', '{client} paid me a little for having been robbed.', { pay: 0.3 }),
        full: res('"Shut, as asked." {client.They} counts it out fast and does not meet your eye while {client.they} does it.', 'Paid in full. The mark is still under the lid if anyone looks.', { pay: 1, effects: [later('{job}.word', 5, [{ news: { tag: '{job}.word', text: 'The box that came in for {client} had {owner}\'s mark planed off it, and the courier knew.', valence: -4, size: 2, at: '{far}' } }])] }),
        square: res('There is a silence with fifteen Tolls in it. Then {client} counts the pay and puts fifteen beside it, separately, so that everyone can see they are separate.', '{client} paid me back what I paid {owner}. It is an honest box now.', { pay: 1, standing: 4, news: '{client} paid {owner} for the box, by way of the courier.', effects: [{ give: 'tolls', count: 15 }] }),
        bargain: res('What they come to is this: {client} keeps the box, {owner} gets a third of whatever it earns until the winter, and neither of them thanks you. You are paid by both, a little.', '{owner} and {client} are partners, and it is my fault.', { pay: 0.8, xp: 1.2, standing: 5, news: '{owner} and {client} share one box between two towns.' }),
        blood: res('{client.They} wipes the lid before {client.they} opens it. Then {client.they} pays you all of it, holding the coins out by the edges.', 'Paid in full, by someone who would not touch my hand.', { pay: 1, standing: -6, news: 'Someone was hurt on the road over {client}\'s box, and it was not {client.their} box.' }),
      },
      won: 'beat', lost: 'beaten',
    },
    {
      id: 'chalk', words: { cargo: ['Fever powders, two hundred papers', 'Powders for the cough, in twists'] },
      people: {},
      start: [{ if: { flag: '{job}.tasted' }, node: 'chalk' }, { node: 'split' }],
      nodes: {
        split: {
          text: 'You set the box down to change hands, and when you pick it up it has left a white square on the road. A corner has split. It is bleeding dust down your leg.',
          passives: [{ skill: 'medicine', dc: 30, text: 'Fever powder is faintly yellow, and it clumps. This runs like flour.' }],
          options: [
            { text: '(Taste it.)', effects: [{ set: '{job}.tasted' }], next: 'chalk' },
            { text: '(Tape the corner and walk on.)', effects: [{ outcome: 'taped' }], exit: true },
          ],
        },
        chalk: {
          text: 'Chalk. You open a second twist, and a third. The top layer is good, bitter enough to pull your face in. Under it, where nobody would look until somebody was already sick, it is all chalk.',
          again: 'It is still chalk.',
          options: [
            { text: '(Sort them by the taste and the clump: good in the box, chalk in the ditch.)', check: check('medicine', 30), effects: [{ time: 120 }, { outcome: 'sorted' }], exit: true, fail: 'mixed' },
            { text: '(Leave it as it is, and tell {client} what it is.)', effects: [{ outcome: 'honest' }], exit: true },
            { text: '(Tape the corner. You were paid to carry it.)', effects: [{ outcome: 'known' }], exit: true },
          ],
        },
        mixed: {
          text: 'After an hour your tongue is numb and you no longer trust it. You have a heap that is probably good and a heap that is probably not, and the wind is interested in both.',
          options: [
            { text: '(Put it all back, and tell {client} what it is.)', effects: [{ outcome: 'honest' }], exit: true },
            { text: '(Put it all back, and tape the corner.)', effects: [{ outcome: 'known' }], exit: true },
          ],
        },
      },
      outcomes: {
        taped: out('The box split on the road and leaked something white. I taped it.', '{client} takes the box in both arms. "You don\'t know how long we have waited for this."', tell('"It split a little. I taped it."', 'paid')),
        known: out('Most of the powders are chalk. I taped the corner.', '{client} takes the box in both arms. "You don\'t know how long we have waited for this."',
          tell('"Shut, as asked."', 'silent'), tell('"Wait. Taste the ones underneath."', 'warned')),
        honest: out('Most of the powders are chalk. {client} should know before anyone swallows one.', '{client} takes the box in both arms. "You don\'t know how long we have waited for this."', tell('"Don\'t give it to anyone yet. Taste the ones underneath."', 'warned')),
        sorted: out('I threw a hundred and sixty papers of chalk in a ditch. The forty that are left are medicine.', '{client} lifts the box and it comes up too fast. "Where is the rest of it?"', tell('"In a ditch. It was chalk. What\'s in there is real."', 'sorted')),
      },
      results: {
        paid: res('{client} pays you, and gives you a cup of water you did not ask for, and has the box open before you are through the door.', 'Paid. They were already handing them out.', { pay: 1, effects: [later('{job}.chalk', 4, [{ news: { tag: '{job}.chalk', text: 'The fever powders in the taped box were chalk. Two people are worse for it.', valence: -5, size: 3, at: '{far}' } }])] }),
        silent: res('{client} pays you, and gives you a cup of water you did not ask for. You drink it. It takes a long time.', 'Paid in full. I knew.', { pay: 1, effects: [{ decision: { id: '{job}', text: 'Carried chalk to {place} as medicine, and said it was shut.' } }, later('{job}.chalk', 4, [{ news: { tag: '{job}.chalk', text: 'The fever powders were chalk, and the courier knew it at the board.', valence: -12, size: 4, at: '{far}' } }])] }),
        warned: res('{client} tastes one from the top and one from the bottom. Then {client.they} sits down on the box. "I paid for two hundred," {client.they} says after a while. "I can give you something for the walk. I need the rest to buy it again."', 'Half pay, and nobody swallowed any chalk.', { pay: 0.5, standing: 8, news: 'The courier tasted the powders and said they were chalk before anyone took one.' }),
        sorted: res('{client} tastes four, at random, and at the fourth {client.their} shoulders come down. "Forty is forty people," {client.they} says.', 'Forty papers that work. {client} paid me as if there were more.', { pay: 0.8, xp: 1.2, standing: 9, news: 'Forty papers of real fever powder came in, and the chalk went in a ditch.' }),
      },
    },
    {
      id: 'splints', words: { cargo: ['Splints and boiled dressings', 'Dressings, and spirit to go with them'] },
      people: {
        hurt: { role: 'nomad', ages: [24, 50], spot: 'ahead2', barks: ['Don\'t tell me what it looks like.'] },
        kin: { role: 'nomad', ages: [24, 50], spot: 'ahead', barks: ['Keep talking to me. Say anything.'] },
      },
      start: [{ node: 'road' }],
      nodes: {
        road: {
          speaker: 'kin', text: 'A cart is on its side with one wheel still going round. {kin} is kneeling on {hurt}\'s leg with both hands, and does not look up, because looking up would mean moving. "Tell me that\'s not a box of nothing."',
          passives: [{ skill: 'medicine', dc: 25, text: 'It is the wrong red. That leg has minutes, or it has a tie above the knee.' }],
          options: [
            { text: '(Break the box open.)', next: 'used' },
            { text: '(Use what you have on you: two bandages.)', if: { item: 'c_bandage', count: 2 }, showLocked: true, effects: [{ take: 'c_bandage', count: 2 }, { outcome: 'both' }], next: 'saved' },
            { text: '(Leave the box shut. A belt, a tent peg, and hold {hurt.them} down.)', check: check('medicine', 35), effects: [{ outcome: 'both' }], next: 'saved', fail: 'slips' },
            { text: '"It\'s for somebody else. I\'m sorry."', next: 'sorry' },
          ],
        },
        slips: {
          text: 'The peg turns, and the belt turns with it, and it all has to be done again. {hurt} has stopped making a noise about it. "The box," says {kin}. "Please."',
          options: [{ text: '(Break the box open.)', next: 'used' }, { text: '"It isn\'t mine to open."', next: 'sorry' }],
        },
        used: {
          text: 'It takes half of what is in there, and all of the spirit. When it is done {kin} sits back in the road with {kin.their} hands held away from {kin.them}, as if they were somebody else\'s. {hurt} asks if the cart is all right.',
          effects: [{ outcome: 'opened' }],
          options: [{ text: '(Tie the box up again, and go on.)', exit: true }],
        },
        saved: {
          text: 'It holds. {kin} looks at the shut box and then at you, and works out what you just did, and says nothing about it, and gives you a strip of dried meat as long as your arm.',
          effects: [{ give: 'c_jerky', count: 3 }],
          options: [{ text: '(Go on.)', exit: true }],
        },
        sorry: {
          text: '"No," says {kin}. "You aren\'t." {kin.They} still has not looked up.',
          options: [{ text: '(Go on.)', effects: [{ outcome: 'passed' }], exit: true }, { text: '(Break the box open.)', next: 'used' }],
        },
      },
      outcomes: {
        opened: out('Half the dressings went on a stranger\'s leg.', '{client} unties your knot, which is not {client.their} knot, and looks in.',
          tell('"Someone on the road needed it. I used half."', 'understood'), tell('"It was packed short in {home}."', 'short', { check: check('speech', 35), fail: 'caught' })),
        both: out('I saved the leg, and the box is still shut.', '{client} unpacks it, counting. It is all there.', tell('"Shut, as asked."', 'paid')),
        passed: out('I did not open the box.', '{client} unpacks it, counting. It is all there.', tell('"Shut, as asked."', 'passed')),
        gone: over('Somebody died by the cart who need not have, and I was the last one there.', 'nobody'),
      },
      results: {
        understood: res('{client} goes on looking at what is left. "Did it hold?" It did. "Then it was used for what it was for," {client.they} says, and pays you for half a box.', 'Half pay. It was used for what it was for.', { pay: 0.5, standing: 6, news: 'The courier opened a box of dressings for somebody bleeding in the road.' }),
        short: res('"Again," says {client}, and writes a name down. Somebody in {home} is going to get a letter.', 'Paid most of it. Somebody in {home} will be blamed for a leg.', { pay: 0.8 }),
        caught: res('{client.They} holds up a strip of cloth from the bottom of the box. It is brown at one end. "Packed short," {client.they} says.', 'Caught in a lie about a good thing. A little for the walk.', { pay: 0.3, standing: -2, news: 'The courier used the dressings, and then lied about it.' }),
        paid: res('"All of it," says {client}, surprised, and pays you all of it.', 'Paid in full, with a leg saved that nobody asked me about.', { pay: 1, xp: 1.2, effects: [later('{job}.leg', 7, [{ post: { from: '{kin}', text: 'It itches, so it is alive. We are on the west road until the cold. If you see our cart you eat with us. {kin}.' } }])] }),
        passed: res('"All of it," says {client}, and pays you all of it. "Did you have any trouble?"', 'Paid in full. {client} asked if I had any trouble.', { pay: 1, effects: [later('{job}.leg', 4, [{ news: { tag: '{job}.leg', text: 'Someone went past an overturned cart with a box of dressings under their arm.', valence: -8, size: 3, at: '{far}' } }])] }),
        nobody: res('', 'I will not be asking to be paid for this.', { xp: 0.2, end: 'failed' }),
      },
      dead: 'gone',
    },
  ],
};
