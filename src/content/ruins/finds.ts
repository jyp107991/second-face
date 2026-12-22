import type { FindDef, RuinNode, RuinOption } from '../../engine/world/ruins';
import { check } from '../jobs/parts';

/** Most of these are a thing to read or work out, and one thing to do about it. */
const n = (text: string, again: string, ...options: RuinOption[]): RuinNode => ({ speaker: 'narrator', text, again, options });
const leave = (text = '(Leave it.)'): RuinOption => ({ text, exit: true, repeat: true });
const f = (id: string, plans: string[], name: string, nodes: Record<string, RuinNode>, more: Partial<FindDef> = {}): FindDef => ({ id, plans, name, start: [{ node: Object.keys(nodes)[0] }], nodes, ...more });

export const FINDS: FindDef[] = [
  f('till', ['fill', 'motel'], 'Till', {
    till: n('The drawer is open and empty, and has been since the first week. Taped underneath, where you would only find it by running your hand along, is a list of first names with a sum against each. At the bottom: LET THEM OFF.', 'LET THEM OFF, it says, underlined twice.',
      { text: '(Feel further back.)', check: check('security', 25), effects: [{ share: 0.6 }, { earn: 0.3 }], next: 'back', failEffects: [{ time: 10 }], once: true, fail: 'nothing' }, leave()),
    back: n('Behind the drawer there is a second drawer, as long as a finger. Whoever let them off did not let off quite everybody.', 'The small drawer is empty now.', leave('(Close it.)')),
    nothing: n('There is only the tape, and what it was stuck to.', 'There is only the tape.', leave()),
  }),
  f('prices', ['fill'], 'Price Board', {
    board: n('The last person to change the prices ran out of nines, and used sixes upside down, and then ran out of sixes. After that somebody has just written ASK. After that: DON\'T.', 'DON\'T, it says.',
      { text: '(Look at the dates.)', effects: [{ earn: 0.4 }], next: 'dates', once: true }, leave()),
    dates: n('From the first price to DON\'T is eleven days. The figures go up by a little, by a little, by double, and on the ninth day they go down, once, by a lot. Next to that one is a child\'s drawing of a car.', 'Eleven days.', leave()),
  }),
  f('ledger_fill', ['fill', 'depot', 'cold'], 'Counter Book', {
    book: n('A book of what was owed, kept by {clerk}, in ink and then in pencil and then in something brown. It goes on for years after there can have been anything to sell. People are down for a bolt, a boiled egg, "loan of ladder".', '"Loan of ladder," it says. It has not been crossed off.',
      { text: '(Look for the ladder.)', check: check('survival', 25), effects: [{ unlock: true }, { earn: 0.3 }], next: 'ladder', fail: 'none' }, leave()),
    ladder: n('It was brought back. It is behind the building, laid along the wall under a sheet of tin, with a note tied to the top rung that says THANKS. From the top of it you can get a hand in through a high window, and lift a hook, and after that nothing in the place is really locked.', 'The ladder is where it was brought back to.', leave()),
    none: n('You look. It may still be out on loan.', 'No ladder.', leave()),
  }, { people: { clerk: { role: 'trader' } } }),
  f('bed_letter', ['farm', 'motel', 'block'], 'Under the Mattress', {
    letter: n('A letter, folded very small. "{to}, I have gone on ahead to see if it is any good. If it is good I will come back and get you. If I am not back it is because it is so good that I have lost track of the time. Your {from}."', '"I have lost track of the time," it says.',
      { text: '(Look at how it was folded.)', effects: [{ earn: 0.4 }], next: 'folds', once: true }, leave('(Put it back where it was.)')),
    folds: n('It has been opened and shut so many times that it is four pieces of paper, held together by having always been together.', 'Four pieces, now.', leave('(Put it back.)')),
  }, { people: { to: { role: 'settler' }, from: { role: 'settler' } } }),
  f('cot_names', ['farm', 'block'], 'Bedpost', {
    post: n('There are notches in the bedpost. You think what anybody would think, and then you see that they are in two columns, and that the columns are headed HENS and FOX.', 'HENS, 41. FOX, 38.',
      { text: '(Count up the score.)', effects: [{ earn: 0.4 }], next: 'score', once: true }, leave()),
    score: n('It was close all the way. The last notch on the FOX side has been cut much deeper than the others. Under it, very small, is a drawing of a fox, done by somebody who had by then looked at one a good deal, and did not really mind it.', 'It is a good drawing.', leave()),
  }),
  f('wagon_seed', ['barn'], 'Wagon Bed', {
    wagon: n('It is loaded. Ninety years ago somebody loaded it: beds, a clock, a mangle, roped down properly, with the ropes gone to dust in the shape of the knots. Nobody ever put a horse to it.', 'Beds, a clock, a mangle.',
      { text: '(See what is at the bottom.)', check: check('survival', 30), effects: [{ share: 0.8 }, { earn: 0.3 }], next: 'bottom', fail: 'clock' }, leave()),
    bottom: n('You put what matters most in first, and then you pile everything else on it. It is under the mangle, in a flour bag. They had a good deal to lose by staying and they stayed.', 'The flour bag is empty now.', leave()),
    clock: n('You shift the clock, and it strikes, once, with great confidence. When you have finished with that, you do not feel like shifting anything else.', 'The clock has nothing to add.', leave()),
  }),
  f('milk', ['barn', 'cold'], 'Tally on the Wall', {
    wall: n('Chalk, under a century of whitewash that has let go. BUTTERCUP 11. DUCHESS 9. MISS LITTLE 14, 14, 15. Somebody has drawn a crown over Miss Little.', 'MISS LITTLE 14, 14, 15.',
      { text: '(Follow it along the wall.)', effects: [{ earn: 0.5 }], next: 'along', once: true }, leave()),
    along: n('The numbers go down in the last week, all at the same rate. Nobody was feeding them. Somebody was still milking. On the last day it says only MISS LITTLE 2, and then GATE OPEN, and the date.', 'GATE OPEN.', leave()),
  }),
  f('chart', ['clinic'], 'Bed Chart', {
    chart: n('The chart is still clipped to the end of the cot. The writing gets faster, down the page. The last entry was made by somebody else, with no idea how to do it: "HE IS ASLEEP. HE LOOKS ALRIGHT."', 'HE LOOKS ALRIGHT.',
      { text: '(Read it as a doctor would.)', check: check('medicine', 30), effects: [{ earn: 0.6 }], next: 'doctor', fail: 'nodoctor' }, leave()),
    doctor: n('He was. The fever had broken two entries before. You go down the ward, cot by cot, and it is the same all along: they were getting better. The person who could not fill in a chart had been getting it right for nine days, by going round with water, and looking.', 'They were getting better.', leave()),
    nodoctor: n('It is mostly numbers. You find that you are hoping about them anyway.', 'It is mostly numbers.', leave()),
  }),
  f('code', ['clinic', 'relay', 'pumps'], 'Note by the Lock', {
    note: n('Somebody has written THE CODE IS THE SAME AS BEFORE and drawn an arrow at a cabinet. Below, in a different hand: AS BEFORE WHAT.', 'AS BEFORE WHAT.',
      { text: '(Work out what was before.)', check: check('science', 30), effects: [{ unlock: true }, { earn: 0.5 }], next: 'before', fail: 'worn' }, leave()),
    before: n('There is an older note under the paint, and an older one under that. Three people, over some years, each thought that the code was obvious. It is the telephone number on the wall. You try it on the others, and it is the telephone number for everything.', 'It is the telephone number.', leave()),
    worn: n('You try the ones that anyone would try. The second hand has already tried them. There is a list, on the side of the cabinet, with a growing amount of bad language in it.', 'The list goes round the corner.', leave()),
  }),
  f('valve', ['pumps'], 'Control Panel', {
    panel: n('Every valve has a brass plate, and every plate has been written over by hand with what it really does. COOLING OUT says KETTLE. EMERGENCY says DO NOT, IT IS THE BATH.', 'IT IS THE BATH.',
      { text: '(Turn what is left of the pump over by hand.)', check: check('mechanics', 35), effects: [{ earn: 0.7 }, { give: 'c_water', count: 2 }], next: 'water', fail: 'dry' }, leave()),
    water: n('It coughs, and sulks, and brings up a bucket of rust, and then a bucket of water. It is not much. It is the first there has been here since the person who wanted a bath.', 'It will do it again, if it is asked properly.', leave()),
    dry: n('It turns, and turns, and there is nothing on the other end of it.', 'Nothing.', leave()),
  }),
  f('log_last', ['pumps', 'relay', 'halt', 'wind'], 'Log Terminal', {
    log: n('The screen wakes up, to your surprise and possibly its own, on the last page. NOTHING TO REPORT. NOTHING TO REPORT. NOTHING TO REPORT. It has been filling itself in, once a day, for ninety years. It has just done today\'s.', 'NOTHING TO REPORT.',
      { text: '(Report something.)', next: 'report', once: true }, { text: '(See what else it kept.)', check: check('science', 35), effects: [{ unlock: true }, { earn: 0.4 }], next: 'kept', fail: 'asks' }, leave()),
    report: n('You type that you are here. It thinks. It puts the time, and, in the column for the name of the officer, VISITOR. Then it says THANK YOU, which it must always have been able to do.', 'It has gone back to NOTHING TO REPORT, but underneath you.', leave()),
    kept: n('It kept the doors. It has been locking them at six and trying to unlock them at eight, every day, with nothing to do it with. You give it a few seconds of power from your lamp, at what it believes to be eight o\'clock, and all along the building you hear things let go.', 'It is, as far as it knows, still eight o\'clock.', leave()),
    asks: n('It asks who you are, very politely, and then it asks again.', 'It asks who you are.', leave()),
  }),
  f('desk', ['school'], 'Desk Lid', {
    desk: n('There is a whole conversation inside the lid, in two hands, carried on by people who sat here at different hours and never met. "who are you" "tuesdays. who are you" "wednesday" "is it better on wednesdays"', '"is it better on wednesdays"',
      { text: '(Read to the end.)', effects: [{ earn: 0.5 }], next: 'end', once: true }, leave()),
    end: n('It takes them most of a year to arrange to meet. The last line says "friday, gates, i will have a red scarf". It is dated two days before the Burn. You look for a third hand, or a reply, and what you find is a very small scrap of red wool, shut in the hinge.', 'A scrap of red wool.', leave()),
  }),
  f('register', ['school'], 'Register', {
    reg: n('The register goes on past the end. There are ticks for every child for nineteen days when there cannot have been any school. Then you see that it was kept in one hand up to the Burn, and after that in crayon.', 'It is in crayon, after that.',
      { text: '(See who was marked away.)', effects: [{ earn: 0.4 }], next: 'away', once: true }, leave()),
    away: n('Nobody was. They had the caretaker\'s cupboard, and the canteen, and each other, and somebody called {eldest}, aged ten, who took the register. On the twentieth day it says "a lady came with a cart", and everybody\'s name is ticked again, to show that everybody got on it.', 'Everybody got on it.',
      { text: '(Look in the caretaker\'s cupboard.)', effects: [{ share: 0.4 }], once: true, next: 'cupboard' }, leave()),
    cupboard: n('They left it tidy. There is a jar of coins, with a label: FOR THE NEXT ONES.', 'The jar is empty now.', leave()),
  }, { people: { eldest: { role: 'settler', ages: [20, 40] } } }),
  f('parcel', ['depot'], 'Undelivered', {
    parcel: n('One parcel was put aside from the others, on the sorting table, with a slip on it: INSUFFICIENT ADDRESS. The address is "Grandad, the house with the blue gate, past {place}".', 'Past {place}, it says. The blue gate.',
      { text: '(Open it.)', effects: [{ share: 0.7 }, { set: '{job}.opened' }], next: 'open', once: true }, { text: '(Work out where it was going.)', check: check('survival', 35), effects: [{ earn: 0.8 }], next: 'gate', fail: 'nogate' }, leave()),
    open: n('It is a tin with some money in it, for a bicycle, and a drawing of the bicycle. The money is no good to anybody but a collector. There are more of those than there used to be.', 'You have had what was in it.', leave()),
    gate: n('There is a sorting map on the wall behind you. Somebody, very late in the day, has added a small blue mark on the road past {place}, with "try here?" You have been past it. There is no house there now, but there is still a gate, and when you think about it, it is blue.', 'You know which gate.', leave()),
    nogate: n('There are a great many places past {place}. You turn the slip over. Somebody has written "does ANYONE know". ', 'Does anyone know.', leave()),
  }),
  f('scales', ['depot', 'cold'], 'Weighing Desk', {
    desk: n('A set of scales, and a rack of weights, and a notice: SHORT WEIGHT WILL BE PROSECUTED. The scales are still true. You check with your own water bottle. The weights are not.', 'SHORT WEIGHT WILL BE PROSECUTED.',
      { text: '(Look inside the heaviest one.)', check: check('barter', 30), effects: [{ share: 0.7 }, { earn: 0.4 }], next: 'hollow', fail: 'solid' }, leave()),
    hollow: n('They were drilled out, and the holes stopped up with wax, and over the years somebody had come to use them as somewhere to keep the difference.', 'They ring, now, when you flick them.', leave()),
    solid: n('You knock one on the desk. It sounds like a weight. That, you suppose, was the idea.', 'It sounds like a weight.', leave()),
  }),
  f('wall_days', ['post'], 'Scratched Wall', {
    wall: n('Somebody was kept here, and counted. The lines go round the cot and along to the door in fives. About halfway the lines stop, and there are only drawings: a loaf, a boat, a hand of cards, a great many different hats.', 'A loaf, a boat, a hand of cards.',
      { text: '(Look at the hats.)', effects: [{ earn: 0.4 }], next: 'hats', once: true }, leave()),
    hats: n('They are the guards. You can tell by the last one, which has the hat, and under the hat a face that somebody took some trouble over, and a key, held out.', 'He is holding out a key.',
      { text: '(Look where he is looking.)', check: check('survival', 30), effects: [{ unlock: true }, { earn: 0.3 }], next: 'key', fail: 'noki' }, leave()),
    key: n('It is on top of the door frame. It was put back there afterwards, by one or the other of them. It does for all the locks. It was that sort of place.', 'The key fits everything.', leave()),
    noki: n('He is looking at the person who drew him, you suppose.', 'He looks well, for a guard.', leave()),
  }),
  f('orders', ['post', 'relay'], 'Pinned Orders', {
    orders: n('Six orders, one over another on the same nail. Let everyone through. Let no one through. Let through those with papers. Papers are no longer valid. Let everyone through. The last sheet is blank, except for the stamp.', 'The last sheet is blank.',
      { text: '(Look at the times.)', effects: [{ earn: 0.4 }], next: 'times', once: true }, leave()),
    times: n('They are all from one afternoon. On the back of the fourth, in pencil: "letting them through anyway. if asked, i was at the toilet. {guard}."', '"If asked, I was at the toilet."', leave()),
  }, { people: { guard: { role: 'guard' } } }),
  f('stamps', ['post'], 'Cot Frame', {
    cot: n('The leg of the cot unscrews. You know that because it has been unscrewed so often that the paint has gone from it in the shape of a hand.', 'The leg of the cot unscrews.',
      { text: '(Unscrew it.)', effects: [{ share: 0.6 }], next: 'leg', once: true }, leave()),
    leg: n('A roll of money, and a rubber stamp cut from a boot heel. It says APROVED. It evidently worked. Whoever it was did not come back for the money, and you like to think that is why.', 'APROVED.', leave()),
  }),
  f('guests', ['motel'], 'Guest Book', {
    book: n('"Clean, quiet." "Clean, quiet." "Shower temperamental." "We were very happy here, never mind why." "Clean." Then a gap of forty years, and then, in charcoal: "Dry in the back two rooms. Look out for the step."', 'Look out for the step.',
      { text: '(Turn to the last page.)', effects: [{ earn: 0.4 }], next: 'last', once: true }, { text: '(Write something.)', effects: [{ earn: 0.1 }], next: 'write', once: true }, leave()),
    last: n('People have gone on signing it. They give where they were from and where they were going, and after a time you see that they are leaving messages: "left water, third room, behind bath." You look behind the bath.', 'Third room, behind the bath.',
      { text: '(Take it.)', effects: [{ give: 'c_water', count: 2 }], once: true, next: 'took' }, leave('(Leave it for the next one.)')),
    took: n('Two bottles, sealed. There is a space beside them, for somebody to put something in.', 'There is a space, still.',
      { text: '(Leave something in the space.)', if: { item: 'c_bandage' }, effects: [{ take: 'c_bandage' }, { earn: 0.5 }], once: true, next: 'left' }, leave()),
    left: n('You put a bandage in the space, and write it in the book, under the others.', 'It says where to look.', leave()),
    write: n('You look at what the others put. You write "Clean, quiet."', '"Clean, quiet."', leave()),
  }),
  f('signal', ['relay', 'halt'], 'Speaker', {
    speaker: n('There is a hiss, when you put your ear to it. There is still a little current coming from somewhere. Behind the hiss there is a voice, or a thing like a voice, saying the same few words, and leaving a gap, and saying them again.', 'The hiss, and behind it the voice.',
      { text: '(Clean the contacts, and listen.)', check: check('science', 35), effects: [{ earn: 0.8 }], next: 'voice', fail: 'hiss' }, leave()),
    voice: n('"This is a test," it says. "If you can hear this, please say so." And a gap. It is a patient sort of gap. There is a microphone, on a hook, with a button that has never been pressed; it still has the paper on it.', '"If you can hear this, please say so."',
      { text: '(Press the button, and say so.)', effects: [{ earn: 0.4 }], next: 'say', once: true }, leave()),
    say: n('Nothing happens. The recording comes round again. You were not expecting anything else, and you notice that you wait for three more of them, all the same.', 'It is still testing.', leave()),
    hiss: n('You have made it worse. Now it is only a hiss.', 'A hiss.', leave()),
  }),
  f('jars', ['cold', 'farm'], 'Shelf of Jars', {
    jars: n('Forty jars, labelled. PLUM. PLUM. PLUM, NOT GOOD. PLUM. One, at the back, says NOT PLUM.', 'NOT PLUM.',
      { text: '(Open the one that is not plum.)', effects: [{ share: 0.6 }, { earn: 0.2 }], next: 'notplum', once: true }, leave()),
    notplum: n('It is not. It is coins, and a ring, and a note that says "if you are Robert, put it BACK".', '"If you are Robert, put it BACK."', leave('(You are not Robert.)')),
  }),
  f('hooks', ['cold'], 'Row of Coats', {
    coats: n('There are nine thick coats on nine hooks, with a name over each. They were for working in the cold. One hook has two coats on it.', 'Nine hooks, ten coats.',
      { text: '(Go through the pockets.)', effects: [{ share: 0.4 }], next: 'pockets', once: true }, leave()),
    pockets: n('String. A tooth. Eight sorts of small change. In the pocket of the tenth coat, which is too small for the work and has been let down twice, there is a drawing of nine large people and one small one, all in coats.', 'Nine large people and one small one.', leave()),
  }),
  f('timetable', ['halt'], 'Timetable', {
    table: n('Two trains a day, one each way. Somebody waiting has worked out, in biro, in the margin, how much of their life it came to. The sum goes round the edge of the paper twice, and the answer has been scribbled out.', 'The answer has been scribbled out.',
      { text: '(Do the sum again.)', check: check('science', 25), effects: [{ earn: 0.6 }], next: 'sum', fail: 'nosum' }, leave()),
    sum: n('Four years, one month, and some days. Under the scribble it says the same. Then, after the scribble, smaller, there is a second name, and a second sum, starting from the same bench, and that one is not crossed out at all.', 'Four years, one month.', leave()),
    nosum: n('You lose count somewhere in the second winter. So, you think, did they.', 'You lose count.', leave()),
  }),
  f('lost', ['halt', 'motel'], 'Left Luggage', {
    shelf: n('One case, with a ticket on it. The ticket says that it may be kept for up to seven days.', 'Up to seven days.',
      { text: '(It has been more than seven days. Open it.)', check: check('security', 30), effects: [{ share: 0.9 }, { earn: 0.3 }], next: 'case', fail: 'noopen' }, leave()),
    case: n('Everything in it is new. New shirt, with the pins in. New shoes. A wedge of money in a sock, and a return ticket, with the return half cut off neatly with scissors, and kept in with the rest, so as to look at it.', 'A return ticket, with the return cut off.', leave()),
    noopen: n('It is a better lock than the case deserved.', 'It is a good lock.', leave()),
  }),
  f('barrels', ['boats'], 'Barrel Lid', {
    lid: n('Names of boats, burned into the lid with a hot wire, and beside each a mark: a line for back, a cross for not. There are a lot of lines. There are more than you were expecting.', 'There are a lot of lines.',
      { text: '(Look at the crosses.)', effects: [{ earn: 0.4 }], next: 'cross', once: true }, leave()),
    cross: n('Four. One of the crosses has been turned, later on, with great care and a hotter wire, into a line with a small flag on it. It says, "eleven WEEKS, the fool".', '"Eleven WEEKS, the fool."', leave()),
  }),
  f('net', ['boats'], 'Half a Net', {
    net: n('There is a net on the frame, half made, with the needle still in it. The knots are very even up to a place about two thirds along, and then they are very bad for a yard, and then they are even again.', 'The needle is still in it.',
      { text: '(Look at the bad yard.)', effects: [{ earn: 0.4 }], next: 'yard', once: true }, { text: '(Do a row.)', check: check('survival', 30), effects: [{ earn: 0.5 }], next: 'row', failEffects: [{ time: 20 }], fail: 'badrow', once: true }, leave()),
    yard: n('Somebody was being taught. You can see where the other pair of hands took over, for three knots at a time, and gave it back.', 'Three knots at a time.', leave()),
    row: n('You do a row. It is even. You put the needle back in where the next person will find it.', 'It is one row longer than it was.', leave()),
    badrow: n('You do a row. It is not good. It fits in quite well next to the bad yard.', 'It is one bad row longer than it was.', leave()),
  }),
  f('fingers', ['saw', 'wind'], 'Accident Board', {
    board: n('DAYS SINCE LAST ACCIDENT, it says, with two hooks for the numbers. The numbers on the hooks are 0 and 0. On the floor beneath, where they were thrown, are a 1, a 1, a 4, and a 1.', '00.',
      { text: '(Hang up what it had got to.)', effects: [{ earn: 0.4 }], next: 'hang', once: true }, leave()),
    hang: n('You try them. Eleven. Fourteen. Forty-one. On the back of the 4 it says "BEST SO FAR, drinks on {boss}", and a list of who came. It was everybody.', 'It was everybody.', leave()),
  }, { people: { boss: { role: 'labourer' } } }),
  f('blade', ['saw'], 'Bench', {
    bench: n('Something is still clamped to the bench, half cut. It was going to be a chair leg. The other three are leaning against the wall, finished, waiting for it.', 'Three legs, and most of a fourth.',
      { text: '(Finish the cut.)', check: check('mechanics', 25), effects: [{ earn: 0.6 }], next: 'cut', fail: 'split' }, leave()),
    cut: n('It takes a quarter of an hour, by hand. The four of them stand up. There is a seat, when you look, under the bench, with a name on the bottom that is not in the hand of anybody who ever worked in a sawmill. You leave it standing in the light.', 'It is a good chair.', leave('(Sit in it, for a minute.)')),
    split: n('It splits, along the grain, the way it was always going to. You put the pieces back in the clamp. You are not sure why.', 'Three legs, and some firewood.', leave()),
  }),
  f('paybook', ['wind', 'saw', 'depot'], 'Pay Tins', {
    tins: n('There is a rack for the pay tins, each with a number. They have all been collected, except for 212.', '212.',
      { text: '(Open 212.)', check: check('security', 25), effects: [{ share: 0.8 }], next: 'tin', fail: 'notin' }, leave()),
    tin: n('It is a week\'s money, and a slip: "{man}, less 1 boot, less 1 lamp, less fine for singing." There is a mark by the fine. Somebody in the pay office has put the money for it back in, out of their own pocket, and initialled it.', '"Less fine for singing."', leave()),
    notin: n('It is shut tight. Something slides about in it, when you shake it. It sounds like not very much.', 'It sounds like not very much.', leave()),
  }, { people: { man: { role: 'labourer', sex: 'm' } } }),
  f('stairs', ['block'], 'Kitchen Table', {
    table: n('The table is laid. There are five plates, and at each one a card with a name on it. In the middle there is a sheet of paper, with a stone on it. "Gone down to the cellar with the others. Dinner is in the oven. Knock THREE times, so that we know it is you."', 'Knock THREE times.',
      { text: '(Find the cellar.)', check: check('survival', 35), effects: [{ earn: 0.7 }, { share: 0.6 }], next: 'cellar', fail: 'nocellar' }, { text: '(Look in the oven.)', next: 'oven', once: true }, leave()),
    cellar: n('It is under the stairs, behind a dresser that somebody moved from the inside. You knock three times. You feel stupid, and you do it anyway. It is empty. The beds are made. On the back of the door they have written the date that they all came out, and that they were going west, and that they were well, and there is a bit left over on the shelf.', 'They were going west. They were well.', leave()),
    nocellar: n('You go up and down the stairs twice. You knock on some things, three times. Nobody knows it is you.', 'You have knocked on most things.', leave()),
    oven: n('Whatever it was, it was done a long time ago.', 'It was done a long time ago.', leave()),
  }),
  f('meter', ['block'], 'Rent Book', {
    book: n('A rent book, with every week stamped. It is stamped for a year and a half after the Burn. The landlord cannot have been well, or cannot have been told.', 'Every week is stamped.',
      { text: '(Look at the stamps.)', check: check('barter', 25), effects: [{ earn: 0.6 }], next: 'stamp', fail: 'nostamp' }, leave()),
    stamp: n('The later ones were done with a potato. The rent went on being paid, by all four floors, to a woman called {collector} on the ground floor, who had never collected rent in her life, and it bought coal. She put it in the book so that nobody could say it had not been paid.', 'It was done with a potato.', leave()),
    nostamp: n('They get a little fainter toward the end. The ink, you suppose.', 'They get fainter.', leave()),
  }, { people: { collector: { role: 'settler', sex: 'f' } } }),
  f('radio', ['block', 'farm', 'clinic'], 'Cassette', {
    tape: n('There is a cassette, in a player, with the button down. It ran out in the middle of something. The label says: FOR {who} WHEN SHE IS OLDER.', 'WHEN SHE IS OLDER.',
      { text: '(Wind it back with a finger, and put a cell across it.)', check: check('mechanics', 30), effects: [{ earn: 0.8 }], next: 'play', fail: 'slow' }, leave()),
    play: n('It is somebody trying to remember how a song goes. They get it wrong, and laugh, and start again, and a second voice, further from the machine, puts them right. That is all there is. It is eleven minutes long. They never do get to the end of the song, but between the two of them they get every part of it, at one time or another.', 'It is eleven minutes long.', leave('(Wind it back to the beginning.)')),
    slow: n('It turns, for a moment, too slowly to be anything but a sort of groan. You take the cell off before you do it any harm.', 'You leave it as it was.', leave()),
  }, { words: { who: ['EDIE', 'MARGIT', 'ROSA', 'BEA'] } }),
  f('hat', ['relay', 'wind', 'post'], 'Bunk', {
    bunk: n('There were two of them here, for a long time, after there was any reason to be. You can tell by the chess set, which is made of cartridges, and by the line painted down the middle of the room.', 'There is a line down the middle of the room.',
      { text: '(Look at the chess.)', effects: [{ earn: 0.4 }], next: 'chess', once: true }, leave()),
    chess: n('It is a game about eight moves from its end. There is a tally on the wall: 1,106 to 1,098. The line on the floor has been painted out, and painted in again, and painted out. The last time was out.', '1,106 to 1,098.',
      { text: '(Work out who was winning.)', check: check('science', 35), effects: [{ earn: 0.5 }], next: 'win', fail: 'nowin' }, leave()),
    win: n('The one who was eight wins behind. You check it twice. It is mate in three, and there is nothing the other one could have done, and on the evidence of the chair he had seen it, and gone to put the kettle on.', 'Mate in three.', leave()),
    nowin: n('You move one of the cartridges to see, and cannot remember where it was. You put it back somewhere. Somebody would have been furious.', 'It was probably there.', leave()),
  }),
];
