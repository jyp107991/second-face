import type { JobTemplateDef } from '../../engine/world/jobs';
import { check, later, out, over, res, tell } from './parts';

/** A night's watching, for someone who would like to sleep. */
export const WATCH: JobTemplateDef = {
  id: 'watch',
  titles: ['One night\'s watching', 'Someone to stay awake', 'Eyes, for one night'],
  briefs: [
    'Something comes to my {store} on the {place} road, in the night, and in the morning there is less of it. I cannot stay awake any more. {client}.',
    'Wanted for one night: someone to sit in the dark by a {store} and see what I am being robbed by. Bring a coat. {client}, on the {place} road.',
    '{client} pays for one night\'s watching at the {store} on the {place} road. Nothing has ever been hurt. It is only that it keeps happening.',
  ],
  goal: 'Sit up for a night by the {store} on the {place} road.',
  words: { store: ['grain shed', 'smokehouse', 'root cellar', 'fuel store'] },
  client: { role: 'settler', ages: [38, 68] },
  twists: [
    {
      id: 'youths', words: { store: ['grain shed', 'smokehouse', 'root cellar'] },
      people: { eldest: { role: 'drifter', ages: [18, 19], spot: 'ahead', courage: 20, barks: ['We only take off the back. So it lasts.'] } },
      start: [{ if: { flag: '{job}.sat' }, node: 'caught' }, { node: 'dark' }],
      nodes: {
        dark: {
          speaker: 'narrator', text: 'The {store} has a good place to sit, with a wall behind it. The light goes. It gets cold in the usual order, feet first.',
          options: [
            { text: '(Sit against the wall, and wait.)', effects: [{ until: 2 }, { set: '{job}.sat' }], next: 'caught' },
            { text: '(Look for how they get in first.)', check: check('survival', 25), effects: [{ until: 2 }, { set: '{job}.sat' }, { learn: '{job}.board' }], next: 'board', fail: 'nothing' },
          ],
        },
        nothing: { speaker: 'narrator', text: 'There is nothing to see that the dark does not get to first. You find the wall again with your hand.', options: [{ text: '(Sit against it, and wait.)', effects: [{ until: 2 }, { set: '{job}.sat' }], next: 'caught' }] },
        board: { speaker: 'narrator', text: 'One board at the back hangs from a single nail. It has been put back so carefully, so many times, that the wood round the nail is polished. The gap is not wide. Nobody who eats regularly could use it.', options: [{ text: '(Wait beside it.)', next: 'caught' }] },
        caught: {
          speaker: 'eldest', text: 'It is a little after two when the board swings, and a sack comes out, and an arm after it. {eldest} is eighteen, or says so. Behind {eldest.them}, back along the ditch, two smaller shapes have got down flat, the way they have been taught. "Just me," {eldest} says at once. "There\'s only me."',
          again: '"There\'s only me," {eldest} says. One of the shapes sneezes.',
          options: [
            { text: '"All right. There\'s only you. What have you got in the sack?"', next: 'sack' },
            { text: '"Whose are they?"', next: 'whose' },
            { text: '(Take hold of the arm.)', effects: [{ outcome: 'held' }], exit: true },
          ],
        },
        sack: { speaker: 'eldest', text: 'It is not a lot. It has been taken from the back and from the bottom, and the rest levelled off with a hand. "If you take off the back it lasts," says {eldest}. "I did it so it would last. I wasn\'t trying to be bad at it."', options: [{ text: '"Whose are they, the two in the ditch?"', next: 'whose' }, { text: '"Put half back, and go. I fell asleep."', effects: [{ outcome: 'slept' }], exit: true }, { text: '"Come and knock on the front door with me, in the morning."', check: check('speech', 30), effects: [{ until: 7 }, { outcome: 'door' }], next: 'door', fail: 'nodoor' }] },
        whose: { speaker: 'eldest', text: '"Mine," says {eldest}. You work out the ages, and it does not come out. "They are now," {eldest.they} says. "Someone had to be who they were."', options: [{ text: '"Come and knock on the front door with me, in the morning."', check: check('speech', 30), effects: [{ until: 7 }, { outcome: 'door' }], next: 'door', fail: 'nodoor' }, { text: '"Go on. I fell asleep."', effects: [{ outcome: 'slept' }], exit: true }, { text: '(Give {eldest.them} ten Tolls.)', if: { item: 'tolls', count: 10 }, effects: [{ take: 'tolls', count: 10 }, { outcome: 'slept' }], exit: true }, { text: '(Take hold of the arm.)', effects: [{ outcome: 'held' }], exit: true }] },
        nodoor: { speaker: 'eldest', text: '"I did knock on one," says {eldest}. {eldest.They} does not say which, or what came of it, but one of the shapes in the ditch gets a bit flatter.', options: [{ text: '"Go on, then. I fell asleep."', effects: [{ outcome: 'slept' }], exit: true }, { text: '"I\'ll do the knocking. You stand behind me."', effects: [{ until: 7 }, { outcome: 'door' }], next: 'door' }] },
        door: { speaker: 'eldest', text: 'They sleep, in the end, against the inside of the wall, in a row, with you at the end of it. In the morning {eldest} wets {eldest.their} hand and does the hair of the other two. Then {eldest.they} does {eldest.their} own.', options: [{ text: '(Go and knock.)', exit: true }] },
      },
      outcomes: {
        slept: out('It was a quiet night. I may have fallen asleep.', '{client} is up before you. "Well?"', tell('"Quiet. I might have dropped off."', 'dropped'), tell('"You\'re losing about a bowl a night. It\'s being taken very carefully."', 'bowl')),
        door: out('Three of them, washed. I did the knocking.', '{client} opens the door, and looks out over your head, and then has to look down.', tell('"This is what\'s been at your {store}."', 'three')),
        held: out('I have one. The other two have run off along the ditch.', '{client} looks at {eldest}, by lamplight, and does not say anything for a bit. "Is that it?" {client.they} says.', tell('"That\'s it."', 'held'), tell('"There are two more, in the ditch. They\'re smaller."', 'ditch')),
        killed: over('{eldest} is dead, for a sack. There was somebody in the ditch, and then there was not.', 'dead'),
      },
      results: {
        dropped: res('"I always do," says {client}. {client.They} pays you half, for half a night. {client.They} looks at the back of the {store} on the way past, at a board there, and does not get out {client.their} hammer.', 'Half pay. {client} knows about the board.', { pay: 0.5, xp: 1.1, standing: 2 }),
        bowl: res('"Carefully," says {client}. "I know. They level it off." {client.They} had been hoping that you would tell {client.them} it was rats. In the evening there is a pot on the step, with the lid on, and three spoons.', 'Paid in full. There is a pot on the step in the evenings.', { pay: 1, xp: 1.2, standing: 5, news: '{client} is leaving a pot on the step at night, with three spoons.' }),
        three: res('"I don\'t need anybody," says {client}. Nobody had asked. "I\'ve nobody to do the hens," {client.they} says, after that, and one of the small ones says that they can do hens, and it is settled so fast that you are still standing in the door.', 'Paid in full. {client} has somebody to do the hens.', { pay: 1, xp: 1.2, standing: 7, news: '{client} on the {place} road has taken in three, to do the hens.' }),
        held: res('{client.They} pays you. {client.They} makes {eldest} sweep the yard, all day, and then lets {eldest.them} go, and feels that this was fair. It is a cold night. Nobody comes to the {store}. Nobody comes the next night, either.', 'Paid in full. {eldest} swept the yard.', { pay: 1, standing: -3, effects: [later('{job}.ditch', 4, [{ news: { tag: '{job}.ditch', text: '{eldest} has been asking along the {place} road for two small ones who ran off in the night.', valence: -7, size: 3, at: '{far}' } }])] }),
        ditch: res('{client} is out of the door with the lamp before you have finished. You find them a mile off, still flat, as they were told. {client} carries one and you carry the other. They are not heavy. {client.They} keeps saying so, all the way back, more and more crossly.', 'Paid in full. {client} is cross with everybody, and has put three beds in the loft.', { pay: 1, xp: 1.2, standing: 5, effects: [{ time: 180 }], news: '{client} was out half the night with a lamp after two small ones, and has put beds in the loft.' }),
        dead: res('', 'I did not go up to the house.', { xp: 0.1, standing: -12, news: '{eldest} was killed at {client}\'s {store}, for a bowl of grain.', end: 'failed' }),
      },
      dead: 'killed',
    },
    {
      id: 'partner', words: { store: ['fuel store', 'smokehouse', 'grain shed'] },
      people: { partner: { role: 'settler', ages: [40, 66], spot: 'ahead', fights: true, courage: 35, barks: ['It\'s my {store} as well.'] } },
      start: [{ if: { flag: '{job}.sat' }, node: 'key' }, { node: 'dark' }],
      nodes: {
        dark: { speaker: 'narrator', text: 'You sit with your back to the wall of the {store}. There is frost, and there is a moon, and after midnight there is somebody coming down the path who does not mind being seen.', options: [{ text: '(Wait, and watch.)', effects: [{ until: 2 }, { set: '{job}.sat' }], next: 'key' }] },
        key: {
          speaker: 'partner', text: 'They have a key. {partner.They} opens the door with it, as you would your own door, and is half in before {partner.they} sees your boots. "Ah," {partner.they} says. "{client.They}\'s hired somebody." {partner.They} thinks about it. "How much is {client.they} paying you? Because half of it\'s mine."',
          again: '"Half of it\'s mine," says {partner}. "That\'s all I keep coming back to."',
          options: [
            { text: '"Half of what?"', next: 'half' },
            { text: '"Why at night, if you\'ve a key?"', next: 'night' },
            { text: '"You can tell that to {client.them}."', check: check('speech', 35), effects: [{ until: 7 }, { outcome: 'both' }], next: 'both', fail: 'notell' },
          ],
        },
        half: { speaker: 'partner', text: '"All of it. The {store}, the field, your wages. We went in together, fourteen years ago." {partner.They} has a sack over {partner.their} arm. It is empty. {partner.They} seems to have forgotten about it.', options: [{ text: '"Then why at night?"', next: 'night' }, { text: '"Tell {client.them} that yourself."', check: check('speech', 35), effects: [{ until: 7 }, { outcome: 'both' }], next: 'both', fail: 'notell' }, { text: '"Take what you came for. I\'ll say what I saw."', effects: [{ outcome: 'saw' }], exit: true }] },
        night: { speaker: 'partner', text: '"There was a bad winter," says {partner}. "Mine was worse. I took a bit over, to tide me. I thought, I\'ll say so in the spring. And then in the spring {client.they} said, {partner}, I think there\'s something getting in." {partner.They} looks at the key. "And I said, is there."', options: [{ text: '"Come up to the house in the morning, and say this."', check: check('speech', 25), effects: [{ until: 7 }, { outcome: 'both' }], next: 'both', fail: 'notell' }, { text: '"Give me the key."', next: 'givekey' }, { text: '"Take what you came for. I\'ll say what I saw."', effects: [{ outcome: 'saw' }], exit: true }] },
        givekey: { speaker: 'partner', text: '{partner} gives you the key as if it was hot, and has been hot for some time. "Tell {client.them} it was rats," {partner.they} says. "Would you? Say it was rats, and you\'ve seen to them. It would be true, in a way."', options: [{ text: '(Take the key.)', effects: [{ outcome: 'key' }], exit: true }] },
        notell: { speaker: 'partner', text: '"I\'ve been going to," says {partner}. "I\'ve been going to since March."', options: [{ text: '"Then give me the key, at least."', next: 'givekey' }, { text: '"I\'ll have to say what I saw."', effects: [{ outcome: 'saw' }], exit: true }, { text: '(Bar the door.) "You\'re coming with me."', next: 'bar' }] },
        bar: { speaker: 'partner', text: '{partner} is a big {partner.person}, and frightened, and it is a small door.', options: [{ text: '(Hold it.)', effects: [{ fight: true }], exit: true }, { text: '(Let {partner.them} by.)', effects: [{ outcome: 'saw' }], exit: true }] },
        both: { speaker: 'partner', text: 'Neither of you sleeps. {partner} talks about the field, mostly, and what they were going to do with it. When it gets light {partner.they} folds up the empty sack very small. "Do I knock?" {partner.they} says. "I\'ve never knocked."', options: [{ text: '(Go up to the house.)', exit: true }] },
      },
      outcomes: {
        both: out('It was {partner}. {partner.They} has a key. {partner.They} is coming up to the house to say so.', '{client} opens the door, and sees the two of you, and the key. "Oh, {partner}," {client.they} says.', tell('(Leave them to it.)', 'both')),
        key: out('It was somebody with a key. I have the key.', '"Well?" says {client}. "What was it?"', tell('"Rats. I\'ve seen to them."', 'rats'), tell('(Put the key on the table.)', 'key')),
        saw: out('It was {partner}, with {partner.their} own key.', '"Well?" says {client}. "What was it?"', tell('"{partner}. {partner.They} has a key."', 'name'), tell('"Somebody who thinks it\'s theirs."', 'theirs')),
        fought: out('It was {partner}. It was a small door.', '"Well?" says {client}. Then {client.they} sees the key, and who it was on.', tell('"{partner.They} wouldn\'t come quietly."', 'quiet')),
        beaten: over('Whoever it was, they were bigger than the door. They put my coat over me afterwards.', 'coat'),
      },
      results: {
        both: res('You can hear them from the yard. It is all about a winter. Then it is about a field. Then somebody laughs, and you go and look for your boots. You are paid by both of them, separately, half each.', 'Paid in full, in two halves.', { pay: 1, xp: 1.2, standing: 6, news: '{client} and {partner} have had out a winter that was years ago, and are mending the wall together.' }),
        rats: res('"Rats," says {client}. {client.They} lets out a breath. "Well, that\'s a relief. I\'d started to think all sorts." {client.They} asks if you are sure, and you say that you are.', 'Paid in full. It was rats.', { pay: 1, xp: 1.1, effects: [later('{job}.rats', 7, [{ news: { tag: '{job}.rats', text: 'Someone left four sacks at {client}\'s {store} in the night. The door was open. Nobody has a word for it.', valence: 6, size: 2, at: '{far}' } }])] }),
        key: res('{client} knows the key. {client.They} cut it. {client.They} puts it back on the nail that it belongs on, next to {client.their} own, and it looks as though it had never been anywhere. "Was {partner.they} thin?" {client.they} says.', 'Paid in full. {client} is going to see if {partner} is thin.', { pay: 1, xp: 1.2, standing: 4, news: '{client} went over to {partner}\'s with a sack, and stayed to supper.' }),
        name: res('"{partner}," says {client}. {client.They} had rather it had been rats. {client.They} pays you, and goes and stands in the field, on {client.their} own half of it.', 'Paid in full. {client} had rather it had been rats.', { pay: 1, standing: -1, news: '{client} and {partner} have put a fence down the middle of the field.' }),
        theirs: res('{client} starts to say that there isn\'t anybody who, and stops. {client.They} is quiet for as long as it takes to count fourteen years. "I\'ve been a fool," {client.they} says. "I\'ll go over."', 'Paid in full. {client} has gone over there.', { pay: 1, xp: 1.2, standing: 4, news: '{client} went over to {partner}\'s, and said it first.' }),
        quiet: res('{client} says that {partner} never did anything quietly. Then {client.they} sits down on the step. The money is on the table, inside, and you have to ask if you should go in and get it.', 'Paid in full. I got it myself.', { pay: 1, standing: -7, news: '{partner} was killed at the door of {partner.their} own {store}.' }),
        coat: res('', 'I slept until ten. Nobody is paying for that.', { xp: 0.4, end: 'failed' }),
      },
      won: 'fought', lost: 'beaten',
    },
    {
      id: 'round', words: { store: ['fuel store', 'grain shed'] }, terrain: ['road', 'track'],
      people: {},
      start: [{ if: { flag: '{job}.sat' }, node: 'truck' }, { node: 'dark' }],
      nodes: {
        dark: { speaker: 'narrator', text: 'By one in the morning you know every sound that the {store} makes. At ten past there is a different one. It is on the road, and it is a long way off, and it is an engine.', options: [{ text: '(Get down behind the wall.)', effects: [{ until: 2 }, { set: '{job}.sat' }], next: 'truck' }] },
        truck: {
          speaker: 'narrator', text: 'It comes up the {place} road at the pace of someone walking, with one lamp, and nobody in it. It has gone round this corner so many times that it has worn its own. It stops at the {store}. An arm comes out, and picks up a sack, and puts it on the back, very neatly, with the others. A ticket comes out of a slot.',
          again: 'It is waiting. It has a clock on the front, and it seems to be a little ahead of itself.',
          options: [
            { text: '(Read the ticket.)', next: 'ticket' },
            { text: '(Get up on the back.)', effects: [{ time: 240 }, { outcome: 'rode' }], next: 'ride' },
            { text: '(Look for how to stop it.)', check: check('mechanics', 35), next: 'panel', fail: 'nopanel' },
          ],
        },
        ticket: { speaker: 'narrator', text: 'COLLECTED WITH THANKS, 1 SACK. REFUSE. There is a sign on the {store}, under ninety years of paint. You can read it with your fingers. NO DUMPING. COLLECTIONS NIGHTLY.', again: 'The ticket still says thank you.', options: [{ text: '(Take the sign down.)', check: check('mechanics', 15), effects: [{ outcome: 'sign' }], next: 'sign', fail: 'stuck' }, { text: '(Get up on the back, and see where it goes.)', effects: [{ time: 240 }, { outcome: 'rode' }], next: 'ride' }, { text: '(Look for how to stop it.)', check: check('mechanics', 35), next: 'panel', fail: 'nopanel' }] },
        stuck: { speaker: 'narrator', text: 'It was put up to stay up. You bend a knife, and get one corner. The truck has gone by the time you look round, with the sack. It will be back tomorrow.', options: [{ text: '(Go and tell {client} what it says.)', effects: [{ outcome: 'sign' }], exit: true }] },
        sign: { speaker: 'narrator', text: 'It comes off with half the paint. The truck puts out its arm for the next sack, and stops, and looks, if that is what it is doing, at the place where the sign was. Then it puts the first sack back. It is just as neat about that. It goes away up the road with its lamp.', options: [{ text: '(Watch it go.)', exit: true }] },
        ride: { speaker: 'narrator', text: 'It is a good ride, if you are dressed for it. It stops at eleven places, and there is nothing at ten of them. Toward morning it backs up to the edge of a pit, and tips. There, at the bottom, dry as the day they went in, are four winters of {client}\'s sacks.', options: [{ text: '(Climb down, and count them.)', exit: true }] },
        panel: { speaker: 'narrator', text: 'There is a red handle under a flap. It is meant for this. Somebody has written next to it, in pencil, a long time ago: Please don\'t. He is never late.', again: 'The flap is still up. The pencil is still there.', options: [{ text: '(Pull it.)', effects: [{ outcome: 'stopped' }], exit: true }, { text: '(Shut the flap. Read the ticket.)', next: 'ticket' }, { text: '(Shut the flap. Get up on the back.)', effects: [{ time: 240 }, { outcome: 'rode' }], next: 'ride' }] },
        nopanel: { speaker: 'narrator', text: 'You walk round it twice while it waits. It is all one piece. It is very clean.', again: 'It is still all one piece. The arm has wiped off your handprint.', options: [{ text: '(Read the ticket.)', next: 'ticket' }, { text: '(Get up on the back.)', effects: [{ time: 240 }, { outcome: 'rode' }], next: 'ride' }] },
      },
      outcomes: {
        sign: out('It was the refuse collection. It thought the {store} was a dump, because there was a sign on it that said so.', '"Well?" says {client}. "Who is it?"', tell('(Give {client.them} the ticket.)', 'ticket'), tell('"Nobody. It won\'t be back."', 'nobody')),
        rode: out('It goes to a pit. It has been putting {client}\'s sacks in it for four years, and they are all still good.', '"Well?" says {client}. You are grey to the eyebrows. "Who is it?"', tell('"I\'ll show you. Bring a cart."', 'cart')),
        stopped: out('I stopped it. It is standing in the road with its lamp on.', '"Well?" says {client}. "Who is it?"', tell('"Come and look."', 'look'), tell('"Nobody. It won\'t be back."', 'nobody')),
      },
      results: {
        ticket: res('{client} reads it. {client.They} reads it again, out loud. "With thanks," {client.they} says. {client.They} has kept a gun by the bed for four years. {client.They} puts the ticket up over the stove, where other people have a picture.', 'Paid in full. {client} has the ticket up over the stove.', { pay: 1, xp: 1.2, standing: 4, news: '{client} was being robbed by the dustcart. It gave {client.them} a ticket.' }),
        nobody: res('"Nobody," says {client}. {client.They} would have liked there to be somebody, after four years. {client.They} pays you.', 'Paid in full. It was nobody.', { pay: 1 }),
        cart: res('It takes three trips. {client} does not say anything on the first one. On the second {client.they} has begun to laugh, and by the third {client.they} has asked half the road to come, and they have brought their own carts. It is all still good.', 'Paid in full, and a sack. Half the road went to look at the pit.', { pay: 1.2, xp: 1.2, standing: 7, effects: [{ time: 360 }], news: 'There were four winters of grain in a pit on the {place} road, all still good, and {client} shared it out.' }),
        look: res('You both stand in the road. {client} walks round it. {client.They} finds the pencil, under the flap, and reads it. "Can you start it again?" {client.they} says. It goes off up the road, eleven minutes behind. {client.They} takes the sign down {client.themself}.', 'Paid in full. {client} made me start it again. It was eleven minutes late.', { pay: 1, xp: 1.2, standing: 3, news: 'The night cart on the {place} road was eleven minutes late, for the first time in ninety years.' }),
      },
    },
    {
      id: 'company', words: { store: ['grain shed', 'smokehouse', 'root cellar', 'fuel store'] },
      people: {},
      start: [{ if: { flag: '{job}.sat' }, node: 'late' }, { node: 'dark' }],
      nodes: {
        dark: {
          speaker: 'narrator', text: '{client} has left out a chair for you, by the {store}, and a rug, and a pot of something with a cloth over it, and a second cup. It is a very good lock on the {store}. There are no marks on it.',
          passives: [{ skill: 'security', dc: 20, text: 'Nobody has ever tried this lock. The dust is still in the keyhole.', effects: [{ learn: '{job}.dust' }] }],
          options: [
            { text: '(Sit down, and watch.)', effects: [{ until: 1 }, { set: '{job}.sat' }], next: 'late' },
            { text: '(Count what is in there.)', check: check('barter', 25), effects: [{ until: 1 }, { set: '{job}.sat' }, { set: '{job}.count' }], next: 'counted', fail: 'nocount' },
          ],
        },
        nocount: { speaker: 'narrator', text: 'There is a lot in there. If there was once more, it would have been hard to shut the door.', options: [{ text: '(Sit down, and watch.)', effects: [{ until: 1 }, { set: '{job}.sat' }], next: 'late' }] },
        counted: { speaker: 'narrator', text: 'It is all written up on the inside of the door, in chalk, in and out, for years. You count it against the chalk. There is nothing missing. There is nothing missing at all. The last thing written up is not a number. It says: thirty-one days.', options: [{ text: '(Go out, and sit down.)', next: 'late' }] },
        late: {
          speaker: 'narrator', text: 'About one there are steps, and it is {client}, in a coat, with a lamp. "I couldn\'t sleep," {client.they} says. "Anything?" There has not been anything. {client.They} looks at the second cup. "I don\'t want to disturb you," {client.they} says.',
          again: '{client} is still not disturbing you.',
          options: [
            { text: '(Pour the second cup.)', effects: [{ until: 6 }, { outcome: 'sat_up' }], next: 'talk' },
            { text: '"There\'s nothing missing, is there?"', check: check('speech', 25), next: 'true', fail: 'nottrue' },
            { text: '"Best you go in. You\'ll scare it off."', effects: [{ until: 6 }, { outcome: 'watched' }], exit: true },
          ],
        },
        talk: { speaker: 'narrator', text: '{client} talks about how the {store} was built. {client.They} talks about who built it, and then for a long time {client.they} does not talk, and that is all right too. Toward five a fox goes by. "There," {client.they} says, very low. "That\'ll be it." You both watch it go across the whole of the field.', options: [{ text: '"That\'ll be it."', exit: true }] },
        true: { speaker: 'narrator', text: '"No," says {client}. {client.They} sits down on the step. "It\'s thirty-one days since there was anybody. I counted. You can\'t put that on a paper. I did try. I wrote it out and I looked at it." {client.They} rubs {client.their} knees. "People will always come out for a thief."', options: [{ text: '(Pour the second cup.)', effects: [{ until: 6 }, { outcome: 'sat_up' }], next: 'talk' }, { text: '"You could move into {home}."', next: 'move' }] },
        move: { speaker: 'narrator', text: '"I could," {client.they} says. {client.They} looks at the {store}, and the field, and the place where another chair has been. "And who\'d know where I was?" You do not think {client.they} means you.', options: [{ text: '(Pour the second cup.)', effects: [{ until: 6 }, { outcome: 'sat_up' }], next: 'talk' }, { text: '"I\'ll watch till it\'s light."', effects: [{ until: 6 }, { outcome: 'watched' }], exit: true }] },
        nottrue: { speaker: 'narrator', text: '"There\'s been a good deal missing," says {client}, with dignity. {client.They} has gone red. {client.They} picks up the lamp.', options: [{ text: '(Pour the second cup.) "You\'d better tell me about it."', effects: [{ until: 6 }, { outcome: 'sat_up' }], next: 'talk' }, { text: '"I\'ll keep looking, then."', effects: [{ until: 6 }, { outcome: 'watched' }], exit: true }] },
      },
      outcomes: {
        sat_up: out('We sat up. There was a fox.', '{client} has your money ready, in an envelope, with your name on it. It has been spelled carefully. "It was the fox, then," {client.they} says.', tell('"It was the fox. It\'ll want watching."', 'fox'), tell('"I pass this way. I\'ll look in."', 'look_in'), tell('"Keep it. I\'ve been paid worse to be colder."', 'keep')),
        watched: out('I watched until it was light. Nothing came.', '{client} has your money ready, in an envelope, with your name on it. "Nothing at all?" {client.they} says.', tell('"Nothing at all."', 'nothing_came'), tell('"Something. I didn\'t get a good look. I\'d want somebody else out, next week."', 'next')),
      },
      results: {
        fox: res('"It will," says {client}. "Every so often." {client.They} tells everyone in {home} about the fox. Quite a few of them have come out to see if they can see it. {client.They} has had to get more cups.', 'Paid in full. People are going out there to look for the fox.', { pay: 1, xp: 1.2, standing: 5, news: 'There is a fox at {client}\'s, on the {place} road, and people are sitting up for it.' }),
        look_in: res('"If you pass," says {client}, as if it was nothing to {client.them}. {client.They} rubs something off the inside of a door with {client.their} sleeve, and writes: one day.', 'Paid in full. I have said that I will look in.', { pay: 1, xp: 1.2, standing: 4, effects: [{ decision: { id: '{job}', text: 'Said I would look in on {client}, on the {place} road.' } }] }),
        keep: res('{client} holds on to it with both hands. "No," {client.they} says, "I had it down as a proper job." You are made to take half. The rest goes back behind the clock, for the next one.', 'Half. {client.They} had it down as a proper job.', { pay: 0.5, xp: 1.2, standing: 5, news: 'Someone sat up all night with {client}, on the {place} road, and wouldn\'t take the whole of the money.' }),
        nothing_came: res('"No," says {client}. "Well, it wouldn\'t, with somebody there." {client.They} says you were very good company. You had not said anything.', 'Paid in full. {client} says that I was good company.', { pay: 1 }),
        next: res('{client.They} looks at you. You look at the {store}. "Next week," says {client}. "Yes. I\'d better put up another paper." {client.They} is writing it before you are out of the gate.', 'Paid in full. There will be another paper.', { pay: 1, xp: 1.2, standing: 3, news: 'There is something at {client}\'s {store}, on the {place} road, and it takes somebody new every week to nearly see it.' }),
      },
    },
  ],
};
