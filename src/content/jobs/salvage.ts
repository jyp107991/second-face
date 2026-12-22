import type { JobTemplateDef } from '../../engine/world/jobs';
import { check, later, out, over, res, tell } from './parts';

/** Something wanted out of somewhere empty. */
export const SALVAGE: JobTemplateDef = {
  id: 'salvage',
  titles: ['{part}, from the old {site}', 'Somebody to go in', 'The {site} on the {place} road'],
  briefs: [
    'There is a {site} on the {place} road that nobody has finished with. I need one thing out of it: {part}. Whatever else you find in there is between you and it. {client}.',
    'Wanted: {part}. There is one in the {site} past the second marker towards {place}. I have been as far as the door. {client}.',
    '{client} needs {part} and knows where one is. {client.They} does not go into places like that any more. The {site}, {place} road.',
  ],
  goal: 'Get {part} out of the {site} on the {place} road.',
  words: { part: ['a pump bearing', 'a filter housing', 'a fuse the size of a hand', 'a good gasket, uncut'], site: ['pumping station', 'cold store', 'print works', 'bus garage'] },
  client: { role: 'engineer', ages: [30, 62] },
  twists: [
    {
      id: 'running',
      words: { part: ['a filter housing', 'a pump bearing', 'a rotor'], site: ['pumping station', 'water works'] },
      people: {},
      start: [{ if: { flag: '{job}.told' }, node: 'asks' }, { node: 'hum' }],
      nodes: {
        hum: {
          speaker: 'narrator', text: 'The {site} is running. It has a floor you could eat off. Something low, with a brush on one arm, comes round the end of a tank and stops when it sees your boots, and looks at the floor behind you, where you have walked. Water goes in at one end of the room brown. At the other end it goes out into a pipe, and you can see the bottom of the pipe.',
          passives: [{ skill: 'mechanics', dc: 25, text: 'You can see {part} from here. It is in the pump. It is most of what the pump is.', effects: [{ learn: '{job}.inuse' }] }],
          options: [
            { text: '"Who is this for?"', effects: [{ set: '{job}.told' }], next: 'asks' },
            { text: '(Look for a spare.)', check: check('mechanics', 35), effects: [{ outcome: 'spare' }], next: 'spare', fail: 'nospare' },
            { text: '(Stop the pump and take {part}.)', next: 'stop' },
          ],
        },
        asks: {
          speaker: 'narrator', text: '"THREE HUNDRED AND TWELVE CONNECTIONS," says the tender. It thinks about it. "ONE CONNECTION." A lamp comes on over a plan on the wall, all dark except for one line. The line goes down the {place} road, a long way, and ends in a square with a tap drawn on it.',
          again: 'The tender has finished the floor behind you, and is waiting for your boots.',
          options: [
            { text: '"Have you got another one of these?"', check: check('science', 30), effects: [{ outcome: 'spare' }], next: 'given', fail: 'nospare' },
            { text: '(Wipe your boots, and go.)', effects: [{ outcome: 'left' }], exit: true },
            { text: '(Stop the pump and take {part}.)', next: 'stop' },
          ],
        },
        spare: { speaker: 'narrator', text: 'In the end bay, behind a sheet, there is a second pump that has not been started since it was put in, and on the shelf over it there is {part}, still in its grease. The tender follows you all the way to the door with it, and signs you out. There is a book. You are the first name in it for eighty-eight years.', options: [{ text: '(Sign.)', exit: true }] },
        given: { speaker: 'narrator', text: '"SPARES ARE HELD FOR THE RESIDENT ENGINEER," says the tender. You tell it, in the sort of words it uses, that there is a resident, and {client.they} is an engineer. It goes away for some time. It comes back with {part}, in its grease, and a book for you to sign.', options: [{ text: '(Sign.)', exit: true }] },
        nospare: { speaker: 'narrator', text: 'If there is a spare, it is not anywhere that a person would put one. The tender follows you round, doing the floor.', again: 'You have looked everywhere a person would put one.', options: [{ text: '"Who is this for?"', if: { not: { flag: '{job}.told' } }, effects: [{ set: '{job}.told' }], next: 'asks' }, { text: '(Go, and leave it running.)', effects: [{ outcome: 'left' }], exit: true }, { text: '(Stop the pump and take {part}.)', next: 'stop' }] },
        stop: { speaker: 'narrator', text: 'You find the lever. The tender does not try to stop you. "MAINTENANCE," it says, and it holds the lamp for you. When the sound goes, the quiet comes in from all sides. "RESTART EXPECTED AT," says the tender, and waits for you to tell it.', options: [{ text: '"Soon."', effects: [{ outcome: 'stopped' }], exit: true }, { text: '(Put the lever back.)', effects: [{ outcome: 'left' }], exit: true }] },
      },
      outcomes: {
        spare: out('There was a spare, in its grease. I signed for it.', '{client} turns {part} round in both hands. "This has never been used," {client.they} says. "Where was this?"', tell('"In its grease, behind a sheet. The place is still running."', 'running'), tell('"Where you said."', 'plain')),
        stopped: out('I took {part} out of the pump. It asked me when it would be starting again.', '"Still warm," says {client}.', tell('"It was running."', 'warm'), tell('(Say nothing.)', 'kept')),
        left: out('It is in use. I left it where it was.', '{client} looks at your hands.', tell('"It\'s still running. It\'s somebody\'s water."', 'somebody'), tell('"It wasn\'t there."', 'nothing')),
      },
      results: {
        running: res('"Running," says {client}, and sits down with it. You have to tell {client.them} about the floor. You have to tell {client.them} about the floor twice. "Did it look well?" {client.they} says.', '{client} paid in full, and wants to go and see it, and not touch anything.', { pay: 1, xp: 1.1, standing: 4, news: 'There is a {site} on the {place} road still running, with a floor you could eat off.' }),
        plain: res('It is the right one. {client} is happy and pays you and has forgotten you before you are out of the door.', 'Paid in full.', { pay: 1 }),
        kept: res('It is the right one. {client} wraps it in a cloth to keep the warm in, as if it was bread, and pays you, and does not say anything either.', 'Paid in full. We neither of us said anything about how warm it was.', { pay: 1, effects: [later('{job}.tap', 6, [{ news: { tag: '{job}.tap', text: 'A tap went dry on the {place} road. It had run for ninety years.', valence: -6, size: 3, at: '{far}' } }])] }),
        warm: res('{client.They} puts it down. "Somebody\'s?" {client.they} says. {client.They} pays you, and does not pick it up again while you are there.', 'Paid in full. It was running when I got there.', { pay: 1, standing: -2, effects: [later('{job}.tap', 6, [{ news: { tag: '{job}.tap', text: 'A tap went dry on the {place} road. It had run for ninety years.', valence: -6, size: 3, at: '{far}' } }])] }),
        somebody: res('"Whose?" {client.they} says. You say one tap, a long way down the {place} road. {client.They} thinks about it with {client.their} hand flat on the bench. "I\'d want mine left," {client.they} says, and pays you something for the walk.', 'Half, for the walk. {client} will make {client.their} own.', { pay: 0.5, xp: 1.2, standing: 4, news: 'The one who went to the {site} left it running, for the sake of one tap.' }),
        nothing: res('"It was there last year," {client.they} says. "I could hear it." {client.They} looks at you, and then {client.they} does not ask.', 'No pay. {client} could hear it from the door last year.', { xp: 0.9 }),
      },
    },
    {
      id: 'names',
      people: {},
      start: [{ if: { flag: '{job}.in' }, node: 'back' }, { node: 'door' }],
      nodes: {
        door: {
          speaker: 'narrator', text: 'Somebody has written on the door of the {site}, in grease pencil, at about chest height. It is a list of five names. The first four have a line through them. Next to the fifth it says, DONT.',
          passives: [{ skill: 'survival', dc: 30, text: 'There is a dead crow on the sill, and a dead beetle next to it, and nothing has eaten either one.', effects: [{ learn: '{job}.air' }] }, { skill: 'science', dc: 30, text: 'Cold store. Ammonia, in pipes ninety years old. It is heavier when it is cold. It lies in the low places and waits.', effects: [{ learn: '{job}.air' }] }],
          options: [
            { text: '(Open everything that opens, and wait for the wind.)', effects: [{ time: 480 }, { set: '{job}.in' }], next: 'aired' },
            { text: '(Take a breath and go in.)', check: check('survival', 35), effects: [{ set: '{job}.in' }, { outcome: 'quick' }], next: 'quick', fail: 'cough' },
            { text: '(Write your own name underneath, and go home.)', effects: [{ outcome: 'home' }], exit: true },
          ],
        },
        cough: { speaker: 'narrator', text: 'You get as far as the second room. It is like being hit in the face with a wet cloth. You come back out on your hands, and lie by the crow until the sky stops turning. That takes most of the afternoon.', effects: [{ time: 300 }], options: [{ text: '(Open everything that opens, and wait for the wind.)', effects: [{ time: 480 }, { set: '{job}.in' }], next: 'aired' }, { text: '(Go home.)', effects: [{ outcome: 'home' }], exit: true }] },
        quick: { speaker: 'narrator', text: 'Forty steps in, one hand on the wall. You put your other hand on {part}. Forty steps out. You passed a man sitting on a crate with a grease pencil behind his ear, and you did not stop, because you were counting.', options: [{ text: '(Breathe.)', exit: true }] },
        aired: { speaker: 'narrator', text: 'By evening the smell has gone thin, and you can walk about in there like anybody. They are not far in. Four are together. The fifth is on a crate by the inside of the door, with a grease pencil behind his ear and his back against it. He got the door shut, from in here, so that nobody else would.', options: [{ text: '(Look through what they were carrying.)', next: 'bags' }, { text: '(Take {part}, and go.)', effects: [{ outcome: 'plain' }], exit: true }] },
        bags: {
          speaker: 'narrator', text: 'A crew, from {home}, by the stamps on their tools. Good tools. There is a paper in the oldest one\'s pocket, folded in four: Wanted, {part}, from the {site} on the {place} road. It is signed {client}. It is dated last spring.',
          again: 'The five of them are where they were.',
          options: [
            { text: '(Take the paper, and the names, and {part}.)', effects: [{ outcome: 'knows' }], exit: true },
            { text: '(Take {part}, and the tools. They are good tools.)', effects: [{ give: 'j_scrap', count: 3 }, { give: 'j_electronics' }, { outcome: 'plain' }], exit: true },
            { text: '(Bury them first.)', effects: [{ time: 360 }, { set: '{job}.buried' }, { outcome: 'knows' }], exit: true },
          ],
        },
        back: { speaker: 'narrator', text: 'The door is open, and the wind goes through. There is nothing in there now but them.', options: [{ text: '(Go in.)', next: 'aired' }] },
      },
      outcomes: {
        quick: out('In and out in one breath. Somebody was sitting just inside the door.', '{client} takes {part}, and does not look at it. "Did you see anyone?" {client.they} says.', tell('"A man on a crate. I didn\'t stop."', 'crate'), tell('"Should I have?"', 'should')),
        plain: out('I have {part}. The last crew is still in there.', '{client} takes {part}, and does not look at it. "Did you see anyone?" {client.they} says.', tell('"Five."', 'five'), tell('"Nobody."', 'nobody')),
        knows: out('{client} sent a crew last spring. {client.They} did not put that on the paper.', '{client} takes {part}, and does not look at it. "Did you see anyone?" {client.they} says.', tell('(Read out the five names.)', 'read'), tell('(Give {client.them} last spring\'s paper.)', 'paper')),
        home: out('There were five names on the door. I left them their door.', '"You didn\'t go in," says {client}. {client.They} does not sound angry.', tell('"There were five names on it. You might have written them on yours."', 'unsaid')),
      },
      results: {
        crate: res('"With a pencil?" says {client}. {client.They} pays you. {client.They} asks you to tell the pencil part to someone, and tells you which house.', '{client} paid me, and sent me to a house to tell somebody about a pencil.', { pay: 1, xp: 1.1, standing: 2, news: 'The {site} crew have been seen, just inside the door.' }),
        should: res('"I ought to have said," says {client}. "I thought if I said, nobody would go." {client.They} is quite right about that.', 'Paid in full. {client} ought to have said.', { pay: 1.2 }),
        five: res('{client.They} nods five times, small ones. {client.They} pays you what {client.they} said, and then what {client.they} has left over from paying them.', '{client} paid me the last crew\'s money, too. They had not come back for it.', { pay: 1.2, standing: 2, news: 'The {site} crew are all dead in there, and it was the air.' }),
        nobody: res('"No," says {client}. "Well, they may have gone on." You both look at {part} for a while.', 'Paid in full. {client} thinks they may have gone on.', { pay: 1, effects: [later('{job}.search', 8, [{ news: { tag: '{job}.search', text: 'Two more went to look for the {site} crew, and one came back.', valence: -7, size: 3, at: '{home}' } }])] }),
        read: res('Doors open while you are reading. By the fifth name there are thirty people at the board, and {client} has {client.their} hat off. Nobody says anything to {client.them}. {client.They} would rather they did.', 'I read the names out. {client} paid me in front of everyone. It seemed to be what {client.they} wanted.', { pay: 1, xp: 1.2, standing: 7, news: 'The names of the {site} crew were read out at the board, and who sent them.' }),
        paper: res('{client.They} knows what it is by how it is folded. "I put the money up each time," {client.they} says. "I thought, somebody careful." {client.They} pays somebody careful.', 'Paid more than the paper said. It will say so on the next one, {client} tells me.', { pay: 1.2, standing: 2, news: '{client} is going to write down, from now on, how many went before.' }),
        unsaid: res('"I might," says {client}, after a bit. {client.They} takes the paper down, and writes something on the bottom of it, and puts it back up. It is a number. It does not get a lot of takers after that.', 'No pay. {client} has added a line to the paper.', { xp: 1.2, standing: 5, news: '{client} has put the last crew\'s number on the bottom of the {site} paper.' }),
      },
    },
    {
      id: 'lived_in',
      people: { squatter: { role: 'settler', ages: [40, 66], spot: 'ahead', fights: true, courage: 55, barks: ['Wipe your feet. I mean it.'] } },
      start: [{ node: 'curtain' }],
      nodes: {
        curtain: {
          speaker: 'squatter', text: 'There are curtains in the {site}. The {squatter.person} who comes out from behind them has a poker in one hand and a cup in the other, and has not decided. "If it\'s for the {client.person}, {client.they} can come and ask me {client.themself}," says {squatter}. "If it\'s for {part}, it\'s holding my stove up."',
          again: '"Still holding my stove up," says {squatter}.',
          options: [
            { text: '"What would hold it up instead?"', next: 'instead' },
            { text: '"How long have you been here?"', next: 'long' },
            { text: '"What would you take for it?"', check: check('barter', 30), next: 'price', fail: 'noprice' },
            { text: '(Take it.)', next: 'take' },
          ],
        },
        long: { speaker: 'squatter', text: '"Six winters. I had to throw a tree out." {squatter.They} has painted the walls to the height {squatter.they} can reach. "People come past and look in and see curtains and they go away again. It\'s wonderful what it does, a curtain."', options: [{ text: '"What would hold the stove up instead?"', next: 'instead' }, { text: '"What would you take for it?"', check: check('barter', 30), next: 'price', fail: 'noprice' }, { text: '"I\'ll tell {client.them} it wasn\'t here."', effects: [{ outcome: 'left' }], exit: true }] },
        instead: { speaker: 'squatter', text: '{squatter} looks at the stove as if nobody had ever put it to {squatter.them} like that. "Four bricks," {squatter.they} says. "But there\'s a pot on it."', again: '"Four bricks," says {squatter}, "and somebody to hold the pot. It\'s been the pot that\'s stopped me."', options: [{ text: '(Find four bricks, and hold the pot.)', effects: [{ time: 90 }, { outcome: 'bricks' }], next: 'bricks' }, { text: '(Take it.)', next: 'take' }] },
        bricks: { speaker: 'squatter', text: 'You hold the pot. {squatter} does the bricks, and swears at them. When it is done the stove is straighter than it was, and {squatter.they} goes round it twice. "Well, have it, then," {squatter.they} says. "It was only ever ugly." You are given what was in the pot.', options: [{ text: '(Eat, and go.)', effects: [{ time: 30 }], exit: true }] },
        price: { speaker: 'squatter', text: '"Glass," {squatter.they} says at once. "For that window. Any glass." {squatter.They} has thought about this more than {squatter.they} has thought about the stove.', options: [{ text: '(Give {squatter.them} two bottles. They can be cut.)', if: { item: 'j_glass', count: 2 }, showLocked: true, effects: [{ take: 'j_glass', count: 2 }, { outcome: 'bricks' }], exit: true }, { text: '"What would hold the stove up instead?"', next: 'instead' }, { text: '"I\'ll tell {client.them} it wasn\'t here."', effects: [{ outcome: 'left' }], exit: true }] },
        noprice: { speaker: 'squatter', text: '"I wouldn\'t take anything for it. It\'s holding my stove up," says {squatter}, slower, for you.', options: [{ text: '"What would hold it up instead?"', next: 'instead' }, { text: '"I\'ll tell {client.them} it wasn\'t here."', effects: [{ outcome: 'left' }], exit: true }, { text: '(Take it.)', next: 'take' }] },
        take: { speaker: 'squatter', text: 'You take one step on the clean floor, and {squatter} puts the cup down. That was the hand that had not decided.', again: 'The cup is still down. {squatter} has not picked it up again.', options: [{ text: '(Fight.)', effects: [{ fight: true }], exit: true }, { text: '(Step back.) "What would hold it up instead?"', next: 'instead' }] },
      },
      outcomes: {
        bricks: out('{squatter} lives in the {site}, behind curtains. {squatter.Their} stove is on four bricks now.', '"Any trouble?" says {client}.', tell('"None. There was nobody there."', 'nobody'), tell('"There\'s somebody living in it."', 'somebody')),
        left: out('It is holding a stove up. I left it.', '{client} looks at your hands.', tell('"It wasn\'t there."', 'nothing'), tell('"It\'s holding somebody\'s stove up."', 'stove')),
        fought: out('I have {part}. The stove is on its side, and {squatter} is on the floor {squatter.they} painted.', '"Any trouble?" says {client}. Then {client.they} sees there was.', tell('"Somebody lived there."', 'lived')),
        beaten: over('It was only a poker. I am going to tell people that it was not only a poker.', 'poker'),
      },
      results: {
        nobody: res('"That\'s what I thought," says {client}, pleased. "It\'s funny, I could have sworn I saw curtains."', 'Paid in full. Nobody lives in the {site}.', { pay: 1, xp: 1.1 }),
        somebody: res('"In that?" {client} is quiet for a moment, seeing it. "Curtains," {client.they} says. "I thought I\'d dreamt those." A week later there is a glazier\'s cart on the {place} road.', 'Paid in full. {client} is sending {squatter} a window.', { pay: 1, xp: 1.1, standing: 3, news: '{squatter} lives in the {site} on the {place} road, and has a new window.' }),
        nothing: res('"There were curtains," says {client}. "I did wonder." No money changes hands. {client.They} does not send anybody else.', 'No pay, and no more papers about the {site}.', { xp: 1, standing: 1 }),
        stove: res('{client} laughs until {client.they} has to hold the bench. "I\'ll take {squatter.them} a trivet," {client.they} says. {client.They} goes and does, and comes home with {part}, and pays you for having had the idea.', '{client} went out with a trivet and came home with {part}.', { pay: 0.7, xp: 1.1, standing: 3, news: '{client} swapped a trivet for {part}, at a house with curtains.' }),
        lived: res('{client.They} holds {part} a good way from {client.themself}. There is a bit of paint on it, where the stove had been painted round it. "I only wanted the one thing," {client.they} says.', 'Paid in full. There was paint on it.', { pay: 1, standing: -6, news: 'The {squatter.person} who lived in the {site} was killed over what was holding {squatter.their} stove up.' }),
        poker: res('', 'The {site} is taken.', { xp: 0.5, end: 'failed' }),
      },
      won: 'fought', lost: 'beaten',
    },
    {
      id: 'crew',
      people: {
        boss: { role: 'raider', ages: [30, 54], spot: 'ahead', fights: true, courage: 55, barks: ['Lift with your legs, I said. He lifts with his face.'] },
        lad: { role: 'labourer', ages: [18, 26], spot: 'ahead2', fights: true, courage: 25, barks: ['Is that one with us?'] },
      },
      start: [{ node: 'cart' }],
      nodes: {
        cart: {
          speaker: 'boss', text: 'There is a cart outside the {site} with nearly all of the {site} on it. {boss} is sitting on the last of it, breathing. "We were first," {boss.they} says. "So you know. I\'ve not got a paper. I\'ve just got here first."',
          passives: [{ skill: 'mechanics', dc: 25, text: 'The off wheel is a hand\'s width from coming off, and there are nine miles of ruts between them and anywhere.', effects: [{ learn: '{job}.wheel' }] }],
          options: [
            { text: '"I only want one thing off that cart."', next: 'one' },
            { text: '"That wheel won\'t get you to {place}."', check: check('mechanics', 30), effects: [{ time: 120 }, { outcome: 'wheel' }], next: 'wheel', fail: 'nowheel' },
            { text: '"Get off the cart."', next: 'off' },
          ],
        },
        one: { speaker: 'boss', text: '"Which?" says {boss}. You tell {boss.them}. {boss.They} gets the {lad.person} to hold it up. They both look at it. "What\'s it do?" says {lad}. "It\'s worth something to somebody," says {boss}, "or it\'d be on the ground."', options: [{ text: '"Fifteen tolls to me."', if: { item: 'tolls', count: 15 }, showLocked: true, effects: [{ take: 'tolls', count: 15 }, { outcome: 'bought' }], exit: true }, { text: '"Ten, and you don\'t have to lift it again."', if: { item: 'tolls', count: 10 }, check: check('barter', 35), effects: [{ take: 'tolls', count: 10 }, { outcome: 'bought' }], exit: true, fail: 'lift' }, { text: '"I\'ll load the rest for it."', effects: [{ time: 240 }, { outcome: 'loaded' }], next: 'loaded' }, { text: '"Get off the cart."', next: 'off' }] },
        lift: { speaker: 'boss', text: '"I don\'t lift it now," says {boss}. "{lad.They} does."', options: [{ text: '"I\'ll load the rest for it, then."', effects: [{ time: 240 }, { outcome: 'loaded' }], next: 'loaded' }, { text: '"Fifteen."', if: { item: 'tolls', count: 15 }, showLocked: true, effects: [{ take: 'tolls', count: 15 }, { outcome: 'bought' }], exit: true }, { text: '(Leave them to it.)', effects: [{ outcome: 'left' }], exit: true }] },
        loaded: { speaker: 'lad', text: 'It is four hours, and it is mostly pipe. {lad} lifts with {lad.their} face. You show {lad.them} about the legs. By the last load {boss} has stopped saying things and is just doing it, and that is as near as {boss.they} will come to thanking anyone. They have left {part} on top, where you can reach it.', options: [{ text: '(Take it. Go, before your back finds out.)', exit: true }] },
        wheel: { speaker: 'boss', text: 'You have it off and on again in two hours, with one of their own pipes for a lever. {boss} pushes the cart a yard forward and a yard back, listening. "That\'s been singing since the spring," {boss.they} says. "I thought it was the {lad.person}." You can have what you like off the top.', options: [{ text: '(Take {part}.)', exit: true }] },
        nowheel: { speaker: 'boss', text: '"It\'s got us this far," says {boss}. You cannot say exactly what is wrong with it. "Exactly," {boss.they} says.', options: [{ text: '"I only want one thing off it."', next: 'one' }, { text: '(Leave them to it.)', effects: [{ outcome: 'left' }], exit: true }] },
        off: { speaker: 'boss', text: '{boss} does not get off the cart. {boss.They} sighs. The {lad.person} looks at {boss.them}, and at you, and picks up a length of the {site}. "I don\'t want to," {lad.they} says, to nobody.', options: [{ text: '(Fight.)', effects: [{ fight: true }], exit: true }, { text: '"No. All right. I\'ll load the rest for it."', effects: [{ time: 240 }, { outcome: 'loaded' }], next: 'loaded' }, { text: '(Leave them to it.)', effects: [{ outcome: 'left' }], exit: true }] },
      },
      outcomes: {
        bought: out('Another crew got there first. I bought it off the top of their cart.', '{client} looks at {part}, and at you. "They didn\'t strip the place?" {client.they} says.', tell('"They did. This cost me."', 'cost'), tell('"There\'s a crew. They\'ve got the rest of it on a cart."', 'crew')),
        loaded: out('Another crew got there first. I loaded their cart for it.', '{client} looks at {part}, and at the way you are standing. "Sit down," {client.they} says.', tell('"There\'s a crew. They\'ve got the rest of it on a cart."', 'crew'), tell('(Sit down.)', 'plain')),
        wheel: out('Another crew got there first. I mended their wheel, and they gave me the pick of the cart.', '{client} looks at {part}, and at the grease up to your elbows.', tell('"There\'s a crew. They\'ve got the rest of it on a cart."', 'crew'), tell('(Hold out a clean hand.)', 'plain')),
        left: out('There was a crew there before me. The {site} is on a cart.', '{client} looks at your hands.', tell('"It\'s gone to {place}, on a cart, with everything else."', 'gone')),
        fought: out('They were there first. I took {part} off the top of the cart.', '{client} looks at {part}, and at what is on it.', tell('"There was a crew."', 'blood')),
        beaten: over('They put me on the cart as far as the road. {lad} kept saying sorry.', 'cart'),
      },
      results: {
        cost: res('{client} makes it good without arguing. {client.They} knows what crews are.', 'Paid in full, and what I laid out besides.', { pay: 1.2 }),
        crew: res('"All of it?" says {client}. "The big valves?" {client.They} already has {client.their} coat. {client.They} pays you with one arm in it.', 'Paid in full. {client} has gone after the cart to buy the big valves.', { pay: 1, xp: 1.1, standing: 2, news: '{client} met {boss}\'s cart on the {place} road and bought half of it.' }),
        plain: res('It is the right one. You are paid, and given something hot.', 'Paid in full, and something hot.', { pay: 1 }),
        gone: res('"To {place}," says {client}. "They\'ll want twice for it in {place}." {client.They} gives you a little for knowing where it went.', 'A little, for knowing where it went.', { pay: 0.4 }),
        blood: res('{client.They} wipes it with a rag, and then looks at the rag. The money is the right money.', 'Paid in full.', { pay: 1, standing: -5, news: '{boss}\'s crew were killed on the {place} road for what was on their cart.' }),
        cart: res('', 'The {site} is on a cart, and for a while so was I.', { xp: 0.4, end: 'failed' }),
      },
      won: 'fought', lost: 'beaten',
    },
  ],
};
