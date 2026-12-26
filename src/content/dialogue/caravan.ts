import type { DialogueDef, NodeDef, OptionDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { WORLD_MAP } from '../world/map';
import { NINE, TAMSIN, TOLLS, WREN, leave } from './rc_line';

/**
 * The Tollmen's caravan (P12): four towns on the one road, with a post in each where its wagons load. The network's own fare
 * and hours (content/world/map.ts), a leg at a time; whoever has no Tolls, or would sooner keep them, works the passage and
 * is longer on the road, on foot by the wheels.
 */
const RUN = WORLD_MAP.networks.net_caravan;
/** Where each stop puts you down. */
export const STOPS: Record<string, { name: string; map: string; spawn: string }> = {
  shale: { name: 'Shale', map: 'shale', spawn: 'east' },
  tollhouse: { name: 'the Tollhouse', map: 'tollhouse', spawn: 'start' },
  ninebridge: { name: 'Ninebridge', map: 'ninebridge', spawn: 'start' },
  meridian: { name: 'Meridian', map: 'md_precinct', spawn: 'from_ninebridge' },
};

export function legs(from: string, to: string): { n: number; hours: number } {
  const i = RUN.stops.indexOf(from), j = RUN.stops.indexOf(to);
  const a = Math.min(i, j), b = Math.max(i, j);
  return { n: b - a, hours: RUN.legHours.slice(a, b).reduce((t, h) => t + h, 0) };
}

function on(from: string, to: string, work: boolean): NodeDef {
  const at = STOPS[to];
  const arrive: Effect[] = [{ set: 'caravan_rode' }, { learn: `loc_${to}` }, { set: `visited_${to}` }, { event: 'goto', data: { location: at.map, spawn: at.spawn } }];
  return {
    speaker: 'narrator',
    text: work
      ? `You walk on the near side with a hand on the tailboard, because the driver says a wagon likes to be told. You carry water, you scrub the pan, and you stand the second watch with a rifle that has another man's name cut in the stock. All night there is nothing to hear but the horses. Nobody thanks you. On the last morning somebody has put your pack up on the wagon. Then ${at.name}.`
      : [
        { if: { not: { flag: 'caravan_rode' } }, text: `A man with a stamp takes your Tolls and stamps the back of your hand as he would a crate. At six the horses lean and the road begins to go by: four wagons, a water cart, two guards who have done this for years and one who keeps asking them how much further. You ride on seed sacks under a canvas hoop. At night they draw the wagons nose to tail around one fire, and a woman goes round with a pan and counts heads twice, once for the supper and once for the watch. Then ${at.name}.` },
        { text: `The stamp, the sacks, the canvas hoop. The guards nod at you now. Four wagons and a water cart, at the pace of the slowest horse, and one fire a night. Then ${at.name}.` },
      ],
    again: `The caravan, to ${at.name}.`,
    interject: [
      { companion: TAMSIN, if: { not: { flag: 'caravan_rode' } }, text: 'Tamsin has learned all the horses\' names by the first noon. "That one\'s Tuesday," she says. "They had a Wednesday."' },
      { companion: WREN, if: { not: { flag: 'caravan_rode' } }, text: '"Third wagon rides low on the left," Wren says, not loudly. "That\'s where I\'d look. If I still looked."' },
      { companion: NINE, if: { not: { flag: 'caravan_rode' } }, text: '"Twelve a leg, and the guild insures the wagon," Nine says. "I have read the sheet twice. It does not mention the passengers."' },
    ],
    options: [{ id: `caravan.${from}.${to}.${work ? 'w' : 'r'}`, text: `(Down at ${at.name}.)`, effects: arrive, exit: true, repeat: true }],
  };
}

function post(here: string): DialogueDef {
  const nodes: Record<string, NodeDef> = {}, opts: OptionDef[] = [];
  const id = `d_caravan_${here}`;
  for (const to of RUN.stops) {
    if (to === here) continue;
    const L = legs(here, to), fare = RUN.fare * L.n, label = `${STOPS[to].name[0].toUpperCase()}${STOPS[to].name.slice(1)}, ${L.n === 1 ? 'one leg' : `${L.n} legs`}`;
    const wait: Effect = { until: RUN.firstHour };
    // (a town nobody has told you of is a name on a piece of tin)
    const told: Cond = { knows: `loc_${to}` };
    opts.push(
      // (the guild does not charge its own)
      { id: `${id}.${to}.free`, text: `(${label}. The guild's own ride free.)`, if: { all: [told, { ability: 'toll_exempt' }] }, effects: [wait, { time: L.hours * 60 }], next: `ride_${to}`, repeat: true },
      { id: `${id}.${to}.fare`, text: `(${label}. ${fare} Tolls.)`, if: { all: [told, { not: { ability: 'toll_exempt' } }, TOLLS(fare)] }, effects: [{ take: 'tolls', count: fare }, wait, { time: L.hours * 60 }], next: `ride_${to}`, repeat: true },
      { id: `${id}.${to}.work`, text: `(${label}. Work your passage.)`, if: told, effects: [wait, { time: Math.round(L.hours * 75) }], next: `work_${to}`, repeat: true },
    );
    nodes[`ride_${to}`] = on(here, to, false);
    nodes[`work_${to}`] = on(here, to, true);
  }
  nodes.post = {
    speaker: 'narrator',
    text: 'A square of tin on a post, the letters punched through so the rain can\'t have them: SHALE. TOLLHOUSE. NINEBRIDGE. MERIDIAN. Under it, in guild paint: FULL CARAVAN EVERY THIRD DAY, SIX IN THE MORNING. ODD WAGONS BETWEEN. TWELVE A LEG, PAID BEFORE THE WHEELS TURN. Somebody has scratched below that with a nail: *or walk alongside & cook*.',
    again: 'The tin, the four names, the price of a leg.',
    effects: [{ learn: 'caravan_fare' }, { learn: `loc_${here}` }],
    options: [...opts, leave],
  };
  return { id, owner: 'narrator', start: [{ node: 'post' }], nodes };
}

export const CARAVAN_DIALOGUES: DialogueDef[] = RUN.stops.map(post);
