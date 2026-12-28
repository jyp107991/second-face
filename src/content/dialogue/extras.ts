import type { DialogueDef } from '../../engine/dialogue/dialogue';

/**
 * Shallow talk for background people, by role, for a place that has no words of its own (smalltalk/). It may be said
 * anywhere in the world, so nothing here names a place, a person or a price.
 */

const bye = { text: 'Take care.', exit: true };

/** `again`: what they say when the talk comes back to them after a question (U7: a hub is not said twice). */
function tree(id: string, lines: { if?: unknown; text: string }[], asks: { text: string; reply: string }[], again: string): DialogueDef {
  const nodes: DialogueDef['nodes'] = {
    hello: {
      text: lines as DialogueDef['nodes'][string]['text'],
      again,
      options: [...asks.map((a, i) => ({ id: `${id}.${i}`, text: a.text, next: `a${i}`, once: true })), bye],
    },
  };
  asks.forEach((a, i) => { nodes[`a${i}`] = { text: a.reply, options: [{ text: 'Thanks.', next: 'hello' }] }; });
  return { id, owner: 'narrator', start: [{ node: 'hello' }], nodes };
}

export const d_x_settler = tree('d_x_settler', [
  { text: '"Morning. Evening. Whichever it is." They have a bucket in each hand and no intention of putting either down. "Were you after somebody?"' },
], [
  { text: 'Who should I talk to here?', reply: '"Whoever\'s got the keys. If you can\'t find them, then whoever\'s got the kettle. It\'s the second one that knows things."' },
  { text: 'How is it, living here?', reply: '"We\'ve a roof, and it\'s ours when the wind\'s in the right place. You\'ll find people who\'ll tell you worse. You\'ll find them here, if you wait."' },
], '"Something else?" They\'re already half turned back to their day.');

export const d_x_labourer = tree('d_x_labourer', [
  { text: '"Two more loads." They don\'t stop. "Talk fast."' },
], [
  { text: 'What are you hauling?', reply: '"Whatever\'s heavy. If it was light they\'d carry it themselves."' },
  { text: 'Hard work.', reply: '"Work\'s work. It beats the road." They heft it. "It doesn\'t beat much else."' },
], 'They shift the load to the other shoulder. "Still two loads. Still talking?"');

export const d_x_trader = tree('d_x_trader', [
  { text: '"Looking or buying?" The stall is three planks and a cloth, and everything on it has been owned before.' },
], [
  { text: 'What have you got?', reply: '"Odds. Wire, a lamp that works, a boot that doesn\'t. There\'s always somebody bigger up the street with the real stock; I have what they won\'t touch."' },
  { text: 'Who buys here?', reply: '"Anyone with Tolls. Drifters, mostly, and people who\'ve just stopped being one. Guild scrip at a discount, and you didn\'t hear that from me."' },
], '"Still looking?" The cloth gets a twitch, so the lamp shows.');

export const d_x_drifter = tree('d_x_drifter', [
  { text: '"Don\'t." They say it before you have asked anything. Then, softer: "Spare a water?"' },
], [
  { text: 'Where are you from?', reply: '"Somewhere with a name. It\'s gone; I\'m not. That\'s the whole story, friend."' },
  { text: 'Where are you going?', reply: '"Up the road, like everyone. Or down it, if up doesn\'t want me." They look at the road. "The road doesn\'t care."' },
], '"Still here." They are looking at your water, not at you.');

export const d_x_pilgrim = tree('d_x_pilgrim', [
  { text: '"The sky is open, friend." A grey scarf, clean hands, a look that is kinder than the place. "Are you hurt? We don\'t charge for asking."' },
], [
  { text: 'What do you believe?', reply: '"That the sky keeps no books. That what\'s buried under it is free. That\'s most of it; the rest is farming."' },
  { text: 'Do you have a house here?', reply: '"Wherever there\'s a cot and somebody on it. Look for the open circle on a board. If there isn\'t one, look for the queue."' },
], '"Ask what you like, friend. The sky has time."');

export const d_x_queue = tree('d_x_queue', [
  { text: '"There\'s forty in this, if you were thinking of it." They have a can in each hand and have not put either down. "Thirty-nine. One fainted."' },
], [
  { text: 'How long have you been here?', reply: '"Since the bell. My feet have been here longer. I think that I sent them on ahead."' },
  { text: 'What happens at the front?', reply: '"You put your can under it, and you listen. You get so that you can tell by the note. It\'s been singing flat all week."' },
], '"Same place," they say. "Same cans."');

export const d_x_vigil = tree('d_x_vigil', [
  { text: '"We came. You needn\'t do anything about it." A grey scarf, and road dust to the knee. "There\'s bread, if you\'re going up there on nothing."' },
], [
  { text: 'What are you singing?', reply: '"It hasn\'t got a name. It\'s got a middle. Everybody joins in at the middle, and then you find that you can\'t get out."' },
  { text: 'Aren\'t you afraid?', reply: '"Yes. It turns out that you can do that sitting down."' },
], '"Still here," they say. "That\'s the whole of it, really."');

export const d_x_raider = tree('d_x_raider', [
  { if: { rep: { faction: 'rust_dogs', respect: 20 } }, text: '"The boss\'s friend." A nod with no warmth in it, which from a Dog is warmth. "Don\'t steal anything. That\'s our job."' },
  { text: '"What are you looking at." Scrap plates, a knife, a face that has been hit more than once. "Keep walking."' },
], [
  { text: 'What is it like, under the overpass?', reply: '"Dry. Loud. Nobody dies alone, which is more than most towns can say." They spit. "Somebody counts us, every night. That\'s the deal."' },
], '"Still looking." It isn\'t a question.');

export const d_x_guard = tree('d_x_guard', [
  { text: '"Move along." The carbine stays where it is, which is the courtesy. "Nothing to see. If there was, you\'d have paid for it."' },
], [
  { text: 'Quiet post?', reply: '"Quiet is the job. Loud is a report I have to write." A glance along the wall. "I\'ve run out of ways to spell nothing."' },
], '"Anything else, or are you moving along?" The carbine stays where it is.');

export const d_x_nomad = tree('d_x_nomad', [
  { text: '"Horses first." They finish with the horse before they look at you. "Trade or go; the Wheel doesn\'t stop for talk."' },
], [
  { text: 'Where is the Wheel going?', reply: '"Where the water is. The mother decides; the rest of us find out at dawn." A shrug. "It\'s a good way to live if you don\'t need to know."' },
], 'They have gone back to the horse. "Trade or go."');

export const d_x_street = tree('d_x_street', [
  { text: '"Got a light?" They don\'t want a light. They want to know what you are, and they decide fast.' },
], [
  { text: 'Who runs this corner?', reply: '"Whoever\'s standing on it. Right now that\'s me, and I\'m not selling, so."' },
], '"Still here?" They have already decided what you are.');

export const d_x_medic = tree('d_x_medic', [
  { text: '"Wash it. Then come back." They say it without looking up, to anyone, about anything.' },
], [
  { text: 'Busy?', reply: '"Always. Dust in the lungs, salt in the cuts, the water doing what the water does. Sit if you\'re bleeding; otherwise I\'m working."' },
], '"Still not bleeding?" They don\'t look up. "Then I\'m still working."');

export const d_x_corp = tree('d_x_corp', [
  { text: '"Do we have an appointment?" The eyes go to your boots, and then to the floor that your boots are on.' },
], [
  { text: 'What do you do here?', reply: '"I approve things. Well. I recommend them for approval." There is a small, clean silence. "It\'s a great deal more than it sounds."' },
], '"I have a moment. I have, in fact, exactly a moment."');

export const d_x_gilded = tree('d_x_gilded', [
  { text: '"Oh! You\'re not staff." It is said with real interest, the way you\'d speak to a bird that had come in at the window.' },
], [
  { text: 'What do you do all day?', reply: '"One\'s expected at things." A hand turns over, and there is a stone on it that would buy a street. "You\'d be amazed at how little of it one can sit down for."' },
], '"Go on, do. Nobody\'s asked me a question since breakfast."');

export const d_x_tech = tree('d_x_tech', [
  { text: '"Don\'t touch that rail, it\'s live. That one isn\'t. That one, nobody knows." They say all of it without turning round.' },
], [
  { text: 'What\'s wrong with it?', reply: '"It\'s ninety years old and it\'s been mended by eleven people, and I\'m the only one who wrote down what they did." They tap a pocket. "I don\'t lend it out."' },
], '"Hold the lamp, if you\'re stopping. Higher. What?"');

export const EXTRA_DIALOGUES = [d_x_settler, d_x_labourer, d_x_trader, d_x_drifter, d_x_pilgrim, d_x_queue, d_x_vigil, d_x_raider, d_x_guard, d_x_nomad, d_x_street, d_x_medic, d_x_corp, d_x_gilded, d_x_tech];
