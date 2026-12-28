import type { DialogueDef, NodeDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { yielded } from './yielded';
import { LINK, LINK_USED } from '../chrome/use';

/**
 * Tollhouse 9: the wall on the highway. Every way through is a way the guild can see or a way it cannot;
 * both are remembered somewhere east.
 */

/** Companions who can be on the highway with the player at the Tollhouse in Act 1 (U7 interjections). */
const WREN = 'npc_rd_03';
const ILYA = 'npc_sh_17';
const TAMSIN = 'npc_c9_03';

const bye = { text: 'That\'s all.', exit: true };
const PASS_EFFECTS = (how: string, text: string) => [{ set: 'th_admitted' }, { set: 'th_passed' }, { set: `th_${how}` }, { decision: { id: `th_${how}`, text } }, { xp: 60 }];
const NIGHT = { hour: { from: 22, to: 5 } };
/** The clerk's own night: he is in his bunk from nine to seven, and his desk is nobody's. */
const CLERK_ABED = { hour: { from: 21, to: 7 } };

export const d_th_gate: DialogueDef = {
  id: 'd_th_gate', owner: 'npc_th_01',
  start: [{ if: { flag: 'th_passed' }, node: 'stamped' }, { if: { all: [{ flag: 'rd_raid_agreed' }, { not: { flag: 'th_raided' } }] }, node: 'raid_intro' }, { if: NIGHT, node: 'night' }, { node: 'intro' }],
  nodes: {
    intro: {
      comes: true,
      text: 'The sergeant comes out from behind the sandbags with a shotgun held the easy way, pointed at the ground. "Tollhouse 9. Rates are posted. Bearer, twenty; goods by the measure; animals, we\'ll look. Pass, contract, or coin — pick one and we\'ll both have a nice day. Contracts are the clerk\'s; ask at the booth."',
      again: 'The sergeant hasn\'t moved from the sandbags. "Rates are still posted. Pass, contract, or coin."',
      passives: [
        { attr: 'senses', dc: 7, text: 'The guard on the tower has a rifle. The one by the far posts has a stamp on a chain round his neck.', effects: [{ learn: 'th_stamp_far_posts' }] },
        { skill: 'barter', dc: 35, text: 'Twenty a head is the posted rate for strangers. The caravan people behind you paid twelve.', effects: [{ learn: 'th_toll_rate' }] },
      ],
      options: [
        { id: 'gate.pay', text: '(Pay. 20 Tolls)', if: { item: 'tolls', count: 20 }, effects: [{ take: 'tolls', count: 20 }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('paid', 'I paid the guild\'s toll at Tollhouse 9: twenty Tolls and a stamp.'), { rep: { faction: 'tollmen', respect: 3 } }], next: 'stamped_now' },
        { id: 'gate.pike', text: 'Factor Pike sends me. Post nine-south. I\'m on the seed.', if: { all: [{ knows: 'pike_seed_offer' }, { item: 'tolls', count: 10 }] }, effects: [{ take: 'tolls', count: 10 }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('pike_rate', 'I passed Tollhouse 9 at the guild\'s own rate, on Factor Pike\'s name.'), { memory: { npc: 'npc_th_01', tag: 'pike_runner', valence: 5 } }], next: 'pike_ok' },
        { id: 'gate.forged', text: '(Show the pass.)', if: { item: 'k_pass_forged' }, check: { skill: 'speech', dc: 35, mods: [{ if: NIGHT, dc: -10, why: 'lamplight is kind to paper' }, { if: { knows: 'th_stamp_far_posts' }, dc: -5, why: 'you hold it the way the stamped ones do' }] }, next: 'forged_ok', fail: 'forged_caught' },
        { id: 'gate.contract', text: '(Show the sealed packet.) Courier. Ninebridge.', if: { item: 'k_packet' }, effects: [{ give: 'k_pass_stamped' }, ...PASS_EFFECTS('contract', 'I passed Tollhouse 9 as a guild courier, carrying a sealed packet to the Exchange.')], next: 'contract_ok' },
        { id: 'gate.stranger', text: 'An old man came down this road three weeks ago. Shot.', if: { quest: 'q_ch1_name' }, next: 'stranger', once: true },
        { id: 'gate.who', text: 'Who are you people?', next: 'who', once: true },
        { id: 'gate.fight', text: 'I\'m not paying, and I\'m going through.', next: 'threat' },
        { text: 'I\'ll think about it.', exit: true },
      ],
    },
    night: {
      text: 'The night guard is a shape behind the sandbags and a voice behind the shape. "Rates are posted. Night rate\'s the same as the day rate. Pass, contract or coin."',
      again: 'The shape behind the sandbags shifts. "Still night. Still the same rate."',
      options: [
        { id: 'gate.n.pay', text: '(Pay. 20 Tolls)', if: { item: 'tolls', count: 20 }, effects: [{ take: 'tolls', count: 20 }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('paid', 'I paid the guild\'s toll at Tollhouse 9: twenty Tolls and a stamp.'), { rep: { faction: 'tollmen', respect: 3 } }], next: 'stamped_now' },
        { id: 'gate.n.forged', text: '(Show the pass.)', if: { item: 'k_pass_forged' }, check: { skill: 'speech', dc: 25 }, next: 'forged_ok', fail: 'forged_caught' },
        { id: 'gate.n.contract', text: '(Show the sealed packet.) Courier. Ninebridge.', if: { item: 'k_packet' }, effects: [{ give: 'k_pass_stamped' }, ...PASS_EFFECTS('contract', 'I passed Tollhouse 9 as a guild courier, carrying a sealed packet to the Exchange.')], next: 'contract_ok' },
        { text: 'I\'ll come back in daylight.', exit: true },
      ],
    },
    who: {
      text: '"The guild. We own the road from here to the bridge and the bridge and the road after it. You pay us, nobody robs you between posts; if they do, we pay you. That\'s the whole idea and it works." She looks you over. "Most people have heard of us."',
      interject: [{ companion: WREN, text: '"Most people owe them," Wren says, to the sandbags. The sergeant hears it and lets it go.' }],
      effects: [{ learn: 'th_guild_insurance' }, { learn: 'loc_ninebridge' }],
      options: [{ text: 'Rates, then.', next: 'intro' }],
    },
    stranger: {
      text: 'She doesn\'t look at the yard, which is how you know. "Nobody like that came through this gate. What happens on the road past the posts is the road\'s business." A pause. "If you\'ve a complaint about the road, the clerk takes complaints. In writing."',
      interject: [
        { companion: WREN, text: '"She looked at the yard," Wren says, low, once the sergeant has turned away. "Two bikes in it, washed. Nobody washes a bike out here unless something got on it."' },
        { companion: TAMSIN, text: '"She\'s lying," Tamsin says, not nearly quietly enough. "Rust it, she isn\'t even good at it."' },
      ],
      effects: [{ learn: 'th_sergeant_dodged' }, { lead: 'l_outriders' }],
      options: [{ text: 'Rates, then.', next: 'intro' }],
    },
    threat: {
      text: 'The shotgun comes up one inch. On the tower the rifle finds you. "Then you\'re going through the ledger as a loss, and I\'ll write it myself." Behind her the night guard has woken up. Nobody is in a hurry.',
      again: 'The shotgun is still an inch higher than it was. Up on the tower, the rifle hasn\'t moved off you.',
      options: [
        { id: 'gate.draw', text: '(Draw.)', effects: [{ set: 'th_fight' }, { set: 'th_admitted' }, { decision: { id: 'th_fought_gate', text: 'I drew on the guild at the gate of Tollhouse 9.' } }, { rep: { faction: 'tollmen', fear: 10, respect: -20 } }, { event: 'combat' }], exit: true },
        { text: 'Easy. Rates, then.', next: 'intro' },
      ],
    },
    raid_intro: {
      text: 'The sergeant looks past you at the verge, where four Rust Dogs are not quite hiding, and back at you, and something in her face closes like a ledger. "Well. That answers that." The shotgun comes up.',
      again: 'The shotgun is up. At the verge the Dogs have stopped pretending to hide.',
      interject: [
        { companion: ILYA, text: '"Kade." Ilya has the rifle up, and for a breath it is not the gate he is looking at down the barrel. Then it is. "After," he says. "Right."' },
        { companion: WREN, text: '"Vasha kept the best cover for herself," Wren says. "However this goes, it was her idea, and you\'ll owe her for it."' },
      ],
      options: [
        { id: 'gate.raid', text: 'Dogs. Now.', effects: [{ set: 'th_fight' }, { set: 'th_admitted' }, { set: 'th_raid_started' }, { decision: { id: 'th_raid', text: 'I brought Vasha\'s Dogs down on Tollhouse 9.' } }, { rep: { faction: 'tollmen', fear: 20, respect: -30 } }, { rep: { faction: 'rust_dogs', respect: 15 } }, { event: 'combat' }], exit: true },
        { id: 'gate.raid.off', text: 'They\'re with me. They\'ll wait. (Pay. 20 Tolls)', if: { item: 'tolls', count: 20 }, check: { skill: 'speech', dc: 50 }, effects: [{ take: 'tolls', count: 20 }, { give: 'k_pass_stamped' }, { set: 'rd_raid_agreed', value: false }, { set: 'th_raided' }, ...PASS_EFFECTS('paid', 'I paid the toll with Vasha\'s Dogs at my back, and called the raid off.'), { memory: { npc: 'npc_rd_02', tag: 'called_off_raid', valence: -25, strength: 80 } }], next: 'stamped_now', fail: 'raid_forced' },
      ],
    },
    raid_forced: { text: '"No," she says, and fires.', effects: [{ set: 'th_fight' }, { set: 'th_admitted' }, { set: 'th_raid_started' }, { decision: { id: 'th_raid', text: 'The raid on Tollhouse 9 started whether I wanted it or not.' } }, { rep: { faction: 'tollmen', fear: 20, respect: -30 } }, { event: 'combat' }], options: [{ text: '(Fight.)', exit: true }] },
    stamped_now: { text: 'The clerk stamps a pass without looking up, the sergeant tears it off and hands it over. "Bearer and goods. Keep it dry. The far posts will want to see it, and so will the bridge." She steps aside. The highway runs on.', options: [{ text: '(Go through.)', exit: true }] },
    pike_ok: { text: '"Nine-south." She says it like a password she doesn\'t like. "Guild rate for guild business. Ten." The stamp comes down. "Tell the Factor the road\'s clear to the bridge. Tell him that\'s the last free thing he gets from me."', options: [{ text: '(Go through.)', exit: true }] },
    forged_ok: { text: 'She tilts the pass at the lamp, once, and hands it back. "Bearer and goods." The stamp comes down on it, and now it is real. The highway runs on.', effects: [{ take: 'k_pass_forged' }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('forged', 'I passed Tollhouse 9 on a forged pass, and the guild stamped it real.')], options: [{ text: '(Go through.)', exit: true }] },
    forged_caught: { text: 'She tilts the pass at the lamp, and then at the clerk, who shakes his head. "Wrong hand. Right paper, though — I\'d like to know where you got the paper." She folds it into her pocket. "That\'s twenty for the toll and twenty for my time, or you walk back the way you came."', effects: [{ take: 'k_pass_forged' }, { memory: { npc: 'npc_th_01', tag: 'forged_pass', valence: -15, strength: 70 } }, { rep: { faction: 'tollmen', respect: -5 } }], options: [{ id: 'gate.fine', text: '(Pay. 40 Tolls)', if: { item: 'tolls', count: 40 }, effects: [{ take: 'tolls', count: 40 }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('paid_fine', 'Caught with a forged pass at Tollhouse 9, I paid double and went through.')], next: 'stamped_now' }, { text: 'I\'ll walk.', exit: true }] },
    contract_ok: { text: 'She checks the seal against a card from her pocket and her face changes by exactly one degree. "Courier." The stamp comes down free. "Don\'t open it. Don\'t lose it. Don\'t be late. The Exchange counts days." The highway runs on.', options: [{ text: '(Go through.)', exit: true }] },
    stamped: { text: '"Stamped." The sergeant doesn\'t stop you.', again: 'Brecht glances at the pass in your hand and back at the road.', options: [{ text: '(Go through.)', exit: true }] },
  },
};

export const d_th_sergeant: DialogueDef = {
  id: 'd_th_sergeant', owner: 'npc_th_01',
  start: [{ if: yielded({ flag: 'th_fight' }, 'npc_th_01'), node: 'yielded' }, { if: { flag: 'th_fight' }, node: 'hostile' }, { if: { flag: 'th_sergeant_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: [
        { if: { any: [{ dead: 'npc_th_g1' }, { dead: 'npc_th_g2' }, { dead: 'npc_th_g3' }, { dead: 'npc_th_g4' }] }, text: `"I wrote their names down myself," says Sergeant Brecht. "The clerk would have put them under losses." She waits for you to say something useful.` },
        { text: `"The rates are posted," says Sergeant Brecht. "They were posted the whole time." She sounds tired more than anything. "What is it?"` },
      ],
      again: `"What is it?" says Sergeant Brecht. She doesn't look at the gate.`,
      options: [
        { id: 'sgt.y.riders', text: 'The outriders. Whose are they?', if: { not: { knows: 'outriders_named' } }, next: 'y_riders' },
        { id: 'sgt.y.hill', text: 'What\'s the hill with the mast, further on?', if: { not: { knows: 'signal_mast' } }, next: 'hill' },
        { id: 'sgt.y.page', text: 'Your clerk\'s ledger says the guild paid for a killing.', if: { item: 'k_ledger_page' }, next: 'y_page', once: true },
        bye,
      ],
    },
    y_riders: { text: `"Cass Mohr and Nikko Bracco. They ride the road between posts and they answer to paper. They were never mine." She thinks about that. "I used to say it as if it let me off."`, effects: [{ learn: 'outriders_named' }, { lead: 'l_outriders' }], options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    y_page: { text: `She reads it without touching it. "That's Sayle's hand, and that's Pike's name," she says. "I'd heard that there was one of these. I'd made up my mind not to have heard." She gives you a nod, which is more than you had expected. "Take it to somebody."`, options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    intro: {
      text: '"Sergeant Brecht. I keep the gate and the people who keep the gate." She has the look of someone who has been asked every question twice. "If it\'s about rates, they\'re posted. If it\'s about the road, it\'s behind me, and it\'s ours."',
      effects: [{ set: 'th_sergeant_met' }],
      options: [
        { id: 'sgt.riders', text: 'The outriders. Who are they?', next: 'riders', once: true },
        { id: 'sgt.hill', text: 'What\'s the hill with the mast, further on?', next: 'hill', once: true },
        { id: 'sgt.cage', text: 'There\'s a man in a cage in your warehouse.', if: { knows: 'seen_debt_cage' }, next: 'cage', once: true },
        { id: 'sgt.stranger', text: 'An old man was shot on this road three weeks ago.', if: { all: [{ quest: 'q_ch1_name' }, { not: { knows: 'th_sergeant_dodged' } }] }, next: 'stranger', once: true },
        bye,
      ],
    },
    again: { text: '"Still here." It isn\'t a question.', again: 'Brecht nods at you the way she nods at the road: once, to show she has seen it.', options: [
      { id: 'sgt.riders.again', text: 'The outriders.', if: { not: { seen: 'sgt.riders' } }, next: 'riders' },
      { id: 'sgt.hill.again', text: 'The hill with the mast.', if: { not: { seen: 'sgt.hill' } }, next: 'hill' },
      { id: 'sgt.cage.again', text: 'The man in the cage.', if: { all: [{ knows: 'seen_debt_cage' }, { not: { seen: 'sgt.cage' } }] }, next: 'cage' },
      { id: 'sgt.page', text: 'Your clerk\'s ledger says the guild paid for a killing.', if: { item: 'k_ledger_page' }, next: 'page', once: true },
      bye,
    ] },
    riders: { text: '"Cass and Nikko. They ride the road between posts and they keep it clear, which is what you pay for. What they do between posts is in the ledger and the ledger is guild property." She looks at the yard for the first time. "They\'re not mine. I\'d like that written down somewhere too."', effects: [{ learn: 'outriders_named' }, { lead: 'l_outriders' }], options: [bye] },
    hill: { text: '"Signal Hill. A mast and a dead station and a voice that talks to itself. The guild doesn\'t go up there, and the guild goes everywhere." A shrug. "Track leaves the highway a day on. You\'d see the mast before you saw the track."', effects: [{ learn: 'signal_mast' }, { learn: 'loc_signalhill' }, { lead: 'l_signal_mast' }], options: [bye] },
    cage: { text: '"Tulley. He owes. The guild doesn\'t hang people and doesn\'t hit them; it counts. He\'ll count his way out by spring." She doesn\'t sound like she believes it. "Buy his paper from Rask if it bothers you. It\'s thirty-five. It bothers everyone for about a day."', interject: [{ companion: WREN, text: '"By spring," Wren says, once the sergeant has gone back to the road. "It\'s always by spring. Nobody counts their way out of a guild book by spring."' }], effects: [{ learn: 'debtor_price' }], options: [bye] },
    stranger: { text: '"Nobody like that came through this gate." She says it to the wall. "Past the posts it\'s the road\'s business. The clerk takes complaints."', effects: [{ learn: 'th_sergeant_dodged' }, { lead: 'l_outriders' }], options: [bye] },
    page: { text: 'She reads it without touching it. "That\'s Sayle\'s hand and that\'s Pike\'s name." A long breath out. "I keep the gate. I don\'t keep that. Take it to someone who wants it and don\'t tell me who." She turns back to the road.', effects: [{ memory: { npc: 'npc_th_01', tag: 'saw_ledger_page', valence: 0, strength: 60 } }, { trust: { npc: 'npc_th_01', by: 5 } }], options: [bye] },
    hostile: { text: 'She has nothing to say to you that the shotgun hasn\'t.', again: 'The shotgun answers for her. It hasn\'t changed its mind.', options: [{ text: '(Back off.)', exit: true }] },
  },
};

/** The packet for the Exchange is still to be had: one's own toll paid or not, till the Exchange has nobody left to sign for it. */
const PACKET_WAITS: Cond = { all: [{ not: { flag: 'th_contract' } }, { not: { out: 'npc_nb_01' } }, { not: { flag: 'a3_summoned' } }] };
const PASSED: Cond = { flag: 'th_passed' };
/** Taken before the gate it is one's pass as well; after it, only the errand. */
const CARRY = (id: string, text: string, when: Cond[] = []) => [
  { id, text, if: { all: [...when, PACKET_WAITS, { not: PASSED }] }, next: 'contract_yes' },
  { id: `${id}.passed`, text, if: { all: [...when, PACKET_WAITS, PASSED] }, next: 'contract_paid' },
];
const COURIER: Effect[] = [{ give: 'k_packet' }, { set: 'th_contract' }, { set: 'th_contract_day' }, { decision: { id: 'th_took_contract', text: 'I took a guild courier contract: a sealed packet to the Exchange at Ninebridge, unopened.' } }, { lead: 'l_packet' }];

export const d_th_clerk: DialogueDef = {
  id: 'd_th_clerk', owner: 'npc_th_02',
  start: [{ if: { flag: 'th_fight' }, node: 'hostile' }, { if: { flag: 'th_clerk_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: '"Name, cargo, destination." He has started to write before you\'ve answered. "Stamps are twenty. Contracts are free. Complaints are in writing, and there is a fee for the paper."',
      effects: [{ set: 'th_clerk_met' }],
      passives: [{ attr: 'wits', dc: 7, text: 'The ledger is open on the desk behind him: columns of names, sums, and a column headed ROAD.', effects: [{ learn: 'ledger_on_desk' }] }],
      options: [
        { id: 'clerk.stamp', text: 'A stamp. (Pay. 20 Tolls)', if: { all: [{ item: 'tolls', count: 20 }, { not: { flag: 'th_passed' } }] }, effects: [{ take: 'tolls', count: 20 }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('paid', 'I bought a stamp at the Tollhouse 9 booth: twenty Tolls.'), { rep: { faction: 'tollmen', respect: 3 } }], next: 'stamped' },
        { id: 'clerk.contract', text: 'Contracts. What kind?', next: 'contract', once: true },
        { id: 'clerk.complaint', text: 'A complaint. An old man was shot on your road.', if: { quest: 'q_ch1_name' }, next: 'complaint', once: true },
        { id: 'clerk.forged', text: '(Put the forged pass on the counter with ten Tolls under it.)', if: { all: [{ item: 'k_pass_forged' }, { item: 'tolls', count: 10 }] }, check: { skill: 'barter', dc: 40 }, next: 'forged_stamp', fail: 'forged_no' },
        bye,
      ],
    },
    again: { text: '"As before. Stamps, contracts, complaints."', again: 'The pen has not stopped. "Stamps, contracts, complaints. In that order, preferably."', options: [
      { id: 'clerk.stamp.again', text: 'A stamp. (Pay. 20 Tolls)', if: { all: [{ item: 'tolls', count: 20 }, { not: { flag: 'th_passed' } }] }, effects: [{ take: 'tolls', count: 20 }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('paid', 'I bought a stamp at the Tollhouse 9 booth: twenty Tolls.'), { rep: { faction: 'tollmen', respect: 3 } }], next: 'stamped' },
      { id: 'clerk.contract.again', text: 'The courier contract.', if: { all: [{ not: { seen: 'clerk.contract' } }, { not: { flag: 'th_contract' } }] }, next: 'contract' },
      ...CARRY('clerk.take', 'I\'ll take the packet.', [{ any: [{ seen: 'clerk.contract' }, { seen: 'clerk.contract.again' }] }]),
      { id: 'clerk.forged.again', text: '(Put the forged pass on the counter with ten Tolls under it.)', if: { all: [{ item: 'k_pass_forged' }, { item: 'tolls', count: 10 }, { not: { seen: 'clerk.forged' } }] }, check: { skill: 'barter', dc: 40 }, next: 'forged_stamp', fail: 'forged_no' },
      bye,
    ] },
    contract: {
      text: '"One, at present. A sealed packet for the Exchange at Ninebridge. Bearer carries it unopened, by hand, and the Exchange signs for it. Passage free both ways on this road while you carry it." He turns a page toward you with a half-moon seal printed on it. "The guild pays the toll; the guild owns the road."',
      again: '"The packet is still on offer." He turns the page back toward you. "The terms have not improved. They never do."',
      passives: [{ skill: 'barter', dc: 40, text: 'Free passage on the highway is worth more than twenty Tolls. Which means the packet is worth more than that to them.', effects: [{ learn: 'packet_worth_more' }] }],
      options: [
        ...CARRY('clerk.contract.yes', 'I\'ll carry it.'),
        { id: 'clerk.contract.what', text: 'What\'s in it?', next: 'contract_what', once: true },
        { text: 'Not today.', next: 'again' },
      ],
    },
    contract_what: { text: '"Paper. The Exchange buys and sells paper; this is some." He does not smile. "If the seal is broken at Ninebridge the bearer owes the face value, and the face value is not written on the outside. People find that very motivating."', effects: [{ learn: 'packet_penalty' }], options: [...CARRY('clerk.contract.yes2', 'I\'ll carry it.'), { text: 'Not today.', next: 'again' }] },
    contract_yes: { text: 'He writes your description — not your name, you notice — in a column, stamps a pass, and hands you the packet. It is lighter than it looks. "The Exchange signs for it. Until it does, you are the guild\'s, as per."', effects: [{ give: 'k_pass_stamped' }, ...COURIER], options: [{ text: '(Take it.)', exit: true }] },
    contract_paid: { text: 'He finds your stamp in one column, writes your description in another — not your name, you notice — and hands you the packet. It is lighter than it looks. "You have paid once. While you carry this you will not be asked again." The pen goes back in its stand. "The Exchange signs for it. Until it does, you are the guild\'s, as per."', effects: COURIER, options: [{ text: '(Take it.)', exit: true }] },
    complaint: { text: 'The pen stops. "The road between posts is insured for guild custom. Was the deceased guild custom?" He waits exactly long enough. "Then there is nothing to record." The pen starts again, on something else.', interject: [{ companion: TAMSIN, text: 'Tamsin leans on the counter until he has to look at her. "He was a person," she says. "Put that in a column." He does not.' }], effects: [{ learn: 'th_clerk_stonewalled' }, { lead: 'l_outriders' }], options: [bye] },
    forged_stamp: { text: 'The ten Tolls go somewhere and the stamp comes down without the pass ever being looked at. "Bearer and goods." He is already writing the next line.', effects: [{ take: 'tolls', count: 10 }, { take: 'k_pass_forged' }, { give: 'k_pass_stamped' }, ...PASS_EFFECTS('forged', 'The clerk stamped my forged pass for ten Tolls he did not write down.'), { memory: { npc: 'npc_th_02', tag: 'took_bribe', valence: 5, strength: 60 } }], options: [{ text: '(Take it.)', exit: true }] },
    forged_no: { text: 'He looks at the pass, and then at the ten Tolls, and slides both back. "The hand is wrong and I am not that cheap." He does not call anyone. That, you understand, costs extra.', effects: [{ memory: { npc: 'npc_th_02', tag: 'refused_bribe', valence: -5 } }], options: [bye] },
    stamped: { text: '"Bearer and goods. The far posts will want to see it."', options: [{ text: '(Take it.)', exit: true }] },
    hostile: { text: 'He has put the desk between himself and you, and is not coming out.', again: 'Still behind the desk. He has taken the ledger down there with him.', options: [{ text: '(Leave him.)', exit: true }] },
  },
};

/** The toll ledger on the clerk's desk: the outriders' pay, with Pike's name beside it. */
export const d_th_ledger: DialogueDef = {
  id: 'd_th_ledger', owner: 'narrator',
  start: [{ if: { flag: 'th_page_taken' }, node: 'torn' }, { if: { any: [CLERK_ABED, { flag: 'th_fight' }] }, node: 'open' }, { node: 'watched' }],
  nodes: {
    watched: {
      text: 'The ledger lies open on the desk a yard from the clerk\'s elbow. Names, sums, a column headed ROAD. He has not looked up; he does not need to.',
      again: 'The ledger, open, a yard from the clerk\'s elbow. He still has not looked up.',
      options: [
        { id: 'ledger.lift', text: '(Turn the pages while he writes.)', check: { skill: 'stealth', dc: 40, mods: [{ if: { knows: 'ledger_on_desk' }, dc: -5, why: 'you already know where to look' }] }, next: 'open', fail: 'caught' },
        { text: '(Leave it. Come back when the booth is empty.)', exit: true },
      ],
    },
    caught: { text: '"That is guild property." He hasn\'t raised his voice; he has raised a hand, and the guard at the gate has turned round. "Thirty Tolls for the paper you were about to damage, or the sergeant can explain it."', effects: [{ memory: { npc: 'npc_th_02', tag: 'caught_at_ledger', valence: -15, strength: 70 } }, { rep: { faction: 'tollmen', respect: -5 } }], options: [{ id: 'ledger.fine', text: '(Pay. 30 Tolls)', if: { item: 'tolls', count: 30 }, effects: [{ take: 'tolls', count: 30 }], exit: true }, { text: '(Walk away.)', effects: [{ rep: { faction: 'tollmen', respect: -5 } }], exit: true }] },
    open: {
      text: 'Pay lines, toll lines, a column headed ROAD. Three weeks back, in the clerk\'s tidy hand: OUTRIDERS MOHR, BRACCO — four days — "one traveller, southbound, confirmed" — eighty Tolls — as per Factor Pike, post nine-south. A tick beside it.',
      again: 'The book lies open at the same page: the ROAD column, eighty Tolls, Pike\'s name, and the tick beside it.',
      effects: [{ learn: 'ledger_read' }, { lead: 'l_pike_paid' }, { quest: 'q_a1_ledger', start: true }],
      options: [
        { id: 'ledger.tear', text: '(Tear the page out.)', effects: [{ give: 'k_ledger_page' }, { set: 'th_page_taken' }, { decision: { id: 'th_page_taken', text: 'I tore the page naming Pike out of the Tollhouse 9 ledger.' } }, { news: { tag: 'ledger_torn', text: 'a page went missing from the Tollhouse ledger', valence: -5, size: 3, at: 'tollhouse' } }], exit: true },
        { id: 'ledger.copy', text: '(Copy the line into the notebook and leave the book as it was.)', effects: [{ set: 'th_page_copied' }], exit: true },
        { text: '(Close it.)', exit: true },
      ],
    },
    torn: { text: 'The ledger lies open where a page is missing. The clerk has not noticed, or has decided not to.', again: 'The ragged stub in the gutter of the book. Nobody has written over it.', options: [{ text: '(Leave it.)', exit: true }] },
  },
};

/** The gate terminal: the stamp, in a machine, for anyone who can talk to it. */
export const d_th_terminal: DialogueDef = {
  id: 'd_th_terminal', owner: 'narrator',
  start: [{ if: { flag: 'th_passed' }, node: 'done' }, { if: { any: [CLERK_ABED, { flag: 'th_fight' }] }, node: 'alone' }, { node: 'watched' }],
  nodes: {
    watched: { text: 'A guild terminal, pre-Burn casing, a slot for passes and a screen that says TRANSIT — POST 9 — INSERT. The clerk is a yard away.', again: 'TRANSIT — POST 9 — INSERT. The clerk is still a yard away.', options: [{ text: '(Not with him here.)', exit: true }] },
    alone: {
      text: 'A guild terminal, pre-Burn casing, a slot for passes and a screen that says TRANSIT — POST 9 — INSERT. Nobody is a yard away.',
      again: 'TRANSIT — POST 9 — INSERT. The booth is still empty, and the screen still patient.',
      options: [
        { id: 'term.science', text: '(The pass format is a record format. Write yourself one.)', check: { skill: 'science', dc: 40, mods: [{ if: { origin: 'archive_clerk' }, dc: -15, why: 'you know the record format' }] }, next: 'hacked', fail: 'alarm' },
        { id: 'term.security', text: '(Open the casing; the stamp solenoid has a manual lever.)', check: { skill: 'security', dc: 45, mods: [{ if: { skill: 'mechanics', gte: 40 }, dc: -10, why: 'you know solenoids' }] }, next: 'hacked', fail: 'alarm' },
        { id: 'term.link', text: '(Put the link to the slot and let the booth think you are a pass. Drift +5)', if: LINK, effects: [LINK_USED], next: 'hacked' },
        { text: '(Leave it.)', exit: true },
      ],
    },
    hacked: { text: 'The screen says COURIER — BEARER AND GOODS — POST 9 and the slot hums and gives you a pass that is, in every way the guild can check, real. Somewhere up the line a record says the same.', effects: [{ give: 'k_pass_stamped' }, ...PASS_EFFECTS('hacked', 'I stamped myself through Tollhouse 9 on the gate terminal.'), { lead: 'l_terminal_record' }], options: [{ text: '(Take it.)', exit: true }] },
    alarm: { text: 'The screen says FAULT and something in the tower begins to ring, flat and patient. Boots on the apron.', effects: [{ set: 'th_alarm' }, { rep: { faction: 'tollmen', respect: -10 } }], options: [{ id: 'term.run', text: '(Get out of the booth.)', effects: [{ time: 5 }], exit: true }, { id: 'term.fight', text: '(Draw.)', effects: [{ set: 'th_fight' }, { set: 'th_admitted' }, { event: 'combat' }], exit: true }] },
    done: { text: 'TRANSIT — POST 9 — INSERT. You already have what it gives.', again: 'The terminal hums to itself. It has nothing else for you.', options: [{ text: '(Leave it.)', exit: true }] },
  },
};

/** The chain-link at the wall's north end: climbable, at night, if the lamp is looking elsewhere. */
export const d_th_fence: DialogueDef = {
  id: 'd_th_fence', owner: 'narrator',
  start: [{ if: NIGHT, node: 'night' }, { node: 'day' }],
  nodes: {
    day: { text: 'Where the concrete runs out the guild finished the wall with chain-link and barbed wire. In daylight the tower sees every inch of it.', again: 'The chain-link in daylight, and the tower looking down every inch of it. Night, then.', effects: [{ learn: 'fence_climbable' }, { lead: 'l_fence_night' }], options: [{ text: '(Not now.)', exit: true }] },
    night: {
      text: 'Chain-link, barbed wire, and the tower lamp sweeping across it every minute or so. Between sweeps the wire is just wire.',
      again: 'The wire, the dark, the lamp coming round. Between sweeps it is still just wire.',
      options: [
        { id: 'fence.climb', text: '(Wait for the lamp, then climb.)', check: { skill: 'stealth', dc: 45, mods: [{ if: { inParty: 'npc_rd_03' }, dc: -10, why: 'Wren goes first and holds the wire' }] }, next: 'over', fail: 'seen' },
        { text: '(Not tonight.)', exit: true },
      ],
    },
    over: { text: 'The wire takes a piece of your sleeve and nothing else. You drop into the dark on the guild\'s side of the wall with the lamp still sweeping the road.', effects: [{ set: 'th_admitted' }, ...PASS_EFFECTS('sneaked', 'I went over the chain-link at Tollhouse 9 in the dark.'), { time: 10 }], options: [{ text: '(Go.)', exit: true }] },
    seen: { text: 'Halfway up, the lamp comes back early. You drop and lie in the salt crust with the light on your back for a long ten seconds, and then it moves on. Not this sweep.', effects: [{ time: 20 }, { learn: 'fence_lamp_early' }], options: [{ text: '(Wait, then try again.)', exit: true }] },
  },
};

export const d_th_rates: DialogueDef = {
  id: 'd_th_rates', owner: 'narrator',
  start: [{ node: 'read' }],
  nodes: { read: { text: 'TOLLHOUSE 9 — RATES POSTED. Bearer 20. Goods by the measure. Animals by inspection. Guild custom 12. Contracts at the booth. THE ROAD IS INSURED BETWEEN POSTS. Someone has scratched under it: FOR WHOM.', again: 'RATES POSTED. Under it the scratching still asks FOR WHOM, and the board still doesn\'t say.', effects: [{ learn: 'th_toll_rate' }], options: [{ text: '(Done.)', exit: true }] } },
};

export const d_th_bikes: DialogueDef = {
  id: 'd_th_bikes', owner: 'narrator',
  start: [{ node: 'look' }],
  nodes: { look: { text: 'Two bikes on their stands, fuel cans chained to the frames, the guild\'s half-moon on each tank. One has a rifle scabbard, oiled. The tyres have salt in the tread, from somewhere down in the Sallow.', again: 'The bikes on their stands, the half-moon on each tank, and salt still in the tread.', passives: [{ skill: 'survival', dc: 35, text: 'The salt is salt-pan salt. The pan is the road the stranger took to Shale.', effects: [{ lead: 'l_bikes_salt' }] }], effects: [{ learn: 'seen_outrider_bikes' }], options: [{ text: '(Leave them.)', exit: true }] } },
};

/** What the companions say when Cass owns to it, before the fight or after it. */
const CASS_SAID: NodeDef['interject'] = [
  { companion: WREN, text: '"He walked off it as far as our camp," Wren says, to Cass and nobody else. "I put water in him. Now I know who put the hole there."' },
  { companion: TAMSIN, text: '"Paid on confirmation," Tamsin says back to him, slowly, like a word in a language she means to hate. "That\'s what a man costs out here."' },
  { companion: ILYA, text: '"Eighty Tolls. Four days. One old man." Ilya counts it under his breath, the way he counts everything. "Right."' },
];

export const d_th_outrider_a: DialogueDef = {
  id: 'd_th_outrider_a', owner: 'npc_th_04',
  start: [{ if: yielded({ any: [{ flag: 'th_fight' }, { flag: 'th_outriders_hostile' }] }, 'npc_th_04'), node: 'yielded' }, { if: { any: [{ flag: 'th_fight' }, { flag: 'th_outriders_hostile' }] }, node: 'hostile' }, { if: { knows: 'outriders_confessed' }, node: 'after' }, { if: { flag: 'th_cass_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: [
        { if: { knows: 'outriders_confessed' }, text: `"You'd had it out of me already," says Cass. "The rest of it was for you, I suppose." He opens and shuts the hand with the oil on it. "Did it help?"` },
        { text: `"Well, get on with it," says Cass. He waits. When nothing happens he looks almost put out. "What, then?"` },
      ],
      again: `"I'm still here," says Cass. "I don't know why that is."`,
      options: [
        { id: 'cass.y.mask', text: 'Three weeks ago. An old man on the salt pan. You shot him.', if: { all: [{ any: [{ quest: 'q_ch1_name' }, { lead: 'l_outriders' }] }, { not: { knows: 'outriders_confessed' } }] }, next: 'y_confess' },
        { id: 'cass.y.name', text: 'Say the name on the paper.', if: { all: [{ knows: 'outriders_confessed' }, { not: { lead: 'l_pike_paid' } }] }, next: 'y_name' },
        { id: 'cass.y.help', text: 'Some.', if: { knows: 'outriders_confessed' }, next: 'y_help', once: true },
        { text: '(Leave him.)', exit: true },
      ],
    },
    y_confess: {
      text: `"Yes," says Cass. "It was a contract. Paper from nine-south: one traveller, old, southbound, paid on confirmation. We confirmed. He got up and walked off it." He looks at your face a moment too long, and then at the ground. "They don't put a face on the paper. You'd think that would make it easier, after."`,
      interject: CASS_SAID,
      effects: [{ learn: 'outriders_confessed' }, { lead: 'l_outriders_confessed' }, { decision: { id: 'outriders_confessed', text: 'The guild\'s outriders admitted shooting the stranger on a contract from Pike.' } }, { xp: 60 }],
      options: [{ id: 'cass.y.name2', text: 'Say the name on the paper.', if: { not: { lead: 'l_pike_paid' } }, next: 'y_name' }, { text: '(Walk away.)', exit: true }],
    },
    y_name: { text: `"Pike. Factor, post nine-south," says Cass. "It's in the booth, with the rest of them. There's a drawer." He thinks. "It's quite a deep drawer."`, effects: [{ lead: 'l_pike_paid' }], options: [{ text: '(Walk away.)', exit: true }] },
    y_help: { text: `"Good," says Cass, and he seems to mean it. "I'd hate to think that it was for nothing."`, options: [{ text: '(Leave him.)', exit: true }] },
    intro: {
      text: 'He is getting carbine oil off his fingers with a cloth, one at a time, and does not stop. "Yard\'s guild. You\'re not." He looks up. "Unless you\'re buying fuel, in which case you\'re not either, because we don\'t sell it."',
      effects: [{ set: 'th_cass_met' }],
      options: [
        { id: 'cass.road', text: 'You ride the road down. Toward Shale.', next: 'road', once: true },
        { id: 'cass.mask', text: 'Three weeks ago. An old man on the salt pan. You shot him.', if: { any: [{ quest: 'q_ch1_name' }, { lead: 'l_outriders' }] }, next: 'mask' },
        { text: 'Just looking.', exit: true },
      ],
    },
    again: { text: '"Still not buying fuel."', again: 'The cloth, the fingers, the same slow strokes. He doesn\'t look up this time.', options: [{ id: 'cass.mask.again', text: 'The old man on the salt pan.', if: { any: [{ quest: 'q_ch1_name' }, { lead: 'l_outriders' }] }, next: 'mask' }, { text: 'Just looking.', exit: true }] },
    road: { text: '"Between posts. That\'s the job. Nobody robs guild custom between posts, and if somebody tries, somebody doesn\'t get to try twice." The cloth moves. "Shale isn\'t a post. Shale\'s a place the road goes past."', effects: [{ learn: 'outriders_patrol_west' }], options: [{ id: 'cass.mask2', text: 'Three weeks ago. A man in a mask, on the salt pan.', if: { any: [{ quest: 'q_ch1_name' }, { lead: 'l_outriders' }] }, next: 'mask' }, { text: 'Noted.', exit: true }] },
    mask: {
      text: 'The cloth stops. Across the yard Nikko has stopped too. "Lot of people on the road," he says. "Lot of old men. Lot of salt." He looks at the carbine instead of you. "Who\'s asking?"',
      options: [
        { id: 'cass.page', text: '(Show him the ledger page.) The guild\'s asking. Eighty Tolls, four days, confirmed.', if: { item: 'k_ledger_page' }, next: 'confess' },
        { id: 'cass.speech', text: 'Someone he walked thirty miles to die in front of. He had my face. You\'ll have seen it.', check: { skill: 'speech', dc: 45, mods: [{ if: { knows: 'ledger_read' }, dc: -15, why: 'you know the sum and the days' }, { if: { attr: 'presence', gte: 7 }, dc: -5, why: 'he can\'t quite look away' }] }, next: 'confess', fail: 'deny' },
        { id: 'cass.draw', text: '(Draw.)', effects: [{ set: 'th_outriders_hostile' }, { decision: { id: 'th_outriders_fought', text: 'I drew on the guild\'s outriders in their own yard.' } }, { rep: { faction: 'tollmen', fear: 8, respect: -15 } }, { event: 'combat' }], exit: true },
        { text: 'Nobody. Yet.', exit: true },
      ],
    },
    deny: { text: '"Then nobody shot anybody." He goes back to the carbine. Nikko doesn\'t.', effects: [{ memory: { npc: 'npc_th_04', tag: 'asked_about_mask', valence: -10, strength: 60 } }], options: [{ text: '(Leave it. For now.)', exit: true }] },
    confess: {
      text: 'He puts the cloth down. "A contract. Paper from nine-south: one traveller, old, southbound, confirmed and paid on confirmation." He says it flat, like reading it. "We confirmed. He walked off it. I\'ve never seen anyone walk off that." Nikko, behind you: "Cass."  "She can hear it. Everyone can hear it. Contracts don\'t have faces." He looks at yours. "His did."',
      interject: CASS_SAID,
      effects: [{ learn: 'outriders_confessed' }, { lead: 'l_outriders_confessed' }, { decision: { id: 'outriders_confessed', text: 'The guild\'s outriders admitted shooting the stranger on a contract from Pike.' } }, { xp: 60 }],
      options: [
        { id: 'cass.kill', text: '(Draw.)', effects: [{ set: 'th_outriders_hostile' }, { decision: { id: 'th_outriders_fought', text: 'I drew on the outriders after they admitted it.' } }, { rep: { faction: 'tollmen', fear: 8, respect: -15 } }, { event: 'combat' }], exit: true },
        { id: 'cass.name', text: 'Say the name on the paper.', next: 'name', once: true },
        { text: '(Walk away.)', exit: true },
      ],
    },
    name: { text: '"Pike. Factor, post nine-south. It\'s on the paper, and the paper is in the booth, and the booth is the guild\'s." He picks the cloth up again. "You want someone to be sorry, you\'re in the wrong yard. Sorry isn\'t a column."', effects: [{ lead: 'l_pike_paid' }], options: [{ text: '(Walk away.)', exit: true }] },
    after: { text: 'He doesn\'t look up. "Said what I said."', again: 'He works the cloth down the barrel and says nothing. He has said it.', options: [{ id: 'cass.kill.after', text: '(Draw.)', effects: [{ set: 'th_outriders_hostile' }, { rep: { faction: 'tollmen', fear: 8, respect: -15 } }, { event: 'combat' }], exit: true }, { text: '(Leave him.)', exit: true }] },
    hostile: { text: 'He has put the cloth down, and the carbine is not on its peg any more.', again: 'The carbine is still not on its peg.', options: [{ text: '(Fight.)', exit: true }] },
  },
};

export const d_th_outrider_b: DialogueDef = {
  id: 'd_th_outrider_b', owner: 'npc_th_05',
  start: [{ if: yielded({ any: [{ flag: 'th_fight' }, { flag: 'th_outriders_hostile' }] }, 'npc_th_05'), node: 'yielded' }, { if: { any: [{ flag: 'th_fight' }, { flag: 'th_outriders_hostile' }] }, node: 'hostile' }, { if: { knows: 'outriders_confessed' }, node: 'after' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: [
        { if: { dead: 'npc_th_04' }, text: `"Cass did the talking," says Nikko. It takes her two goes.` },
        { text: `"Cass does the talking," says Nikko. Her voice isn't up to much. "Is he all right? He won't tell me."` },
      ],
      again: `Nikko looks at the gate.`,
      options: [
        { id: 'nikko.y.word', text: 'The old man on the salt pan.', if: { all: [{ any: [{ quest: 'q_ch1_name' }, { lead: 'l_outriders' }] }, { not: { knows: 'nikko_heard_word' } }] }, next: 'y_word' },
        { text: '(Leave her.)', exit: true },
      ],
    },
    y_word: { text: `"He said something," says Nikko. "When he was down. It was one word, and it wasn't for us. He said it past us, towards wherever he was going." She looks at you. "If that's where you're from, then you know it. I'd sooner not."`, effects: [{ learn: 'nikko_heard_word' }, { lead: 'l_nikko_word' }], options: [{ text: '(Leave her.)', exit: true }] },
    intro: { text: '"Cass does the talking." She has her boots unlaced, and she does not stop looking at the gate. "I do the other thing. Ask him."', again: '"Still Cass." She hasn\'t moved off the tyre, and she hasn\'t stopped watching the gate.', passives: [{ attr: 'senses', dc: 8, text: 'Her hands are not steady. She has put them under her thighs so you won\'t see.', effects: [{ learn: 'nikko_shaken' }] }], options: [{ id: 'nikko.sleep', text: 'You said you sleep fine.', if: { knows: 'nikko_shaken' }, next: 'sleep', once: true }, { text: 'I will.', exit: true }] },
    sleep: { text: '"I do." A long pause. "He said something. When he was down. Not to us. Past us, the way he\'d been going. One word." She looks at you for the first time. "If you\'re from where he was going, you know it. I don\'t want to."', effects: [{ learn: 'nikko_heard_word' }, { lead: 'l_nikko_word' }], options: [{ text: '(Leave her.)', exit: true }] },
    after: { text: '"Told you. Cass does the talking." She has her boots laced now.', again: 'Boots laced, eyes on the gate. Nothing for you.', options: [{ text: '(Leave her.)', exit: true }] },
    hostile: { text: 'The revolver is already out.', again: 'The revolver hasn\'t gone anywhere.', options: [{ text: '(Fight.)', exit: true }] },
  },
};

export const d_th_quartermaster: DialogueDef = {
  id: 'd_th_quartermaster', owner: 'npc_th_03',
  start: [{ if: { flag: 'th_fight' }, node: 'hostile' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: '"Guild prices. Guild water. Guild everything." She doesn\'t move. "Shelf\'s for sale. Cage isn\'t, unless you\'re buying the paper on him, which is thirty-five, which nobody ever does."',
      again: [
        { if: { flag: 'th_debtor_freed' }, text: '"Shelf\'s still for sale. The cage isn\'t anything, now." She still doesn\'t move.' },
        { text: '"Guild prices haven\'t moved." She still doesn\'t move. "Shelf or the cage?"' },
      ],
      options: [
        { text: 'Let\'s see the shelf.', effects: [{ event: 'barter' }], exit: true, repeat: true },
        { id: 'qm.debtor', text: 'The paper on the man in the cage. (Pay. 35 Tolls)', if: { all: [{ item: 'tolls', count: 35 }, { not: { flag: 'th_debtor_freed' } }] }, effects: [{ take: 'tolls', count: 35 }, { set: 'th_debtor_freed' }, { decision: { id: 'th_debtor_freed', text: 'I bought Oren Tulley\'s debt from the guild and let him walk.' } }, { news: { tag: 'debtor_freed', text: 'someone bought a debtor out of the Tollhouse cage', valence: 10, size: 4, at: 'tollhouse' } }, { rep: { faction: 'tollmen', respect: 2 } }, { xp: 40 }], next: 'freed' },
        bye,
      ],
    },
    freed: { text: 'She writes PAID across a line without looking at it and shouts "Tulley!" toward the cage. "Gate\'s open. Don\'t fix anything on the way out."', interject: [{ companion: WREN, text: '"Thirty-five Tolls for a man," Wren says, watching Tulley come out of the cage blinking. "Cheap. That\'s the part I can\'t stand."', effects: [{ approval: { companion: WREN, by: 5 } }] }], options: [bye] },
    hostile: { text: 'She has a shotgun under the counter, and both her hands are out of sight.', again: 'Both hands still out of sight under the counter.', options: [{ text: '(Back off.)', exit: true }] },
  },
};

export const d_th_debtor: DialogueDef = {
  id: 'd_th_debtor', owner: 'npc_th_06',
  start: [{ node: 'intro' }],
  nodes: {
    intro: {
      text: '"Thirty-one days." He says it before you ask. "I fixed their pump for a tank of water and the tank was short, so I said so, and saying so is a fee." He goes round the cot like a man who has learned the exact size of the cage. "Rask has the paper. Thirty-five. I had thirty-four once."',
      again: [
        { if: { flag: 'th_debtor_freed' }, text: '"Paid." He says it like a word he is trying out. "I keep sitting on the cot anyway. Habit."' },
        { text: '"Still thirty-five." He hasn\'t moved off the cot. "I counted again. It\'s still thirty-five."' },
      ],
      effects: [{ learn: 'debtor_price' }, { learn: 'debtor_story' }],
      options: [
        { id: 'debtor.pumps', text: 'You fix pumps?', next: 'pumps', once: true },
        { text: 'I\'ll see what I can do.', exit: true },
      ],
    },
    pumps: { text: '"Fixed. Past tense. There\'s a well-town south of here with two pumps that run on their own clock, and I\'d have liked a look at those." He shrugs. "Dry Wells, out past it, the station there: that one answers to somebody. Everything with a pipe in it answers to somebody."', interject: [{ companion: TAMSIN, text: '"Pumps on their own clock," Tamsin says. "Ours never changed in twenty years. The fridge said constant was good."' }], effects: [{ learn: 'debtor_pump_talk' }, { lead: 'l_drywells_station' }], options: [{ text: 'Noted.', exit: true }] },
  },
};

export const d_th_caravan: DialogueDef = {
  id: 'd_th_caravan', owner: 'npc_th_07',
  start: [{ if: { flag: 'th_caravan_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: '"Kamara. I run the guild\'s caravan from Shale to the bridge and back, which means I run it from here to the bridge and back, because Shale can\'t pay for the other leg." She pours you something from a kettle without asking. "Walking on? Everyone is. It\'s what the road\'s for."',
      effects: [{ set: 'th_caravan_met' }, { learn: 'loc_ninebridge' }],
      options: [
        { id: 'car.east', text: 'What\'s up ahead?', next: 'east', once: true },
        { id: 'car.ride', text: 'Can I ride with you?', next: 'ride', once: true },
        { id: 'car.stranger', text: 'An old man came down this road, hurt. Did you see him?', if: { quest: 'q_ch1_name' }, next: 'stranger', once: true },
        bye,
      ],
    },
    again: { text: '"Kettle\'s on."', again: 'Kamara fills a second cup without asking. "Still walking on?"', options: [{ id: 'car.east.again', text: 'What\'s up ahead?', if: { not: { seen: 'car.east' } }, next: 'east' }, { id: 'car.ride.again', text: 'Riding with you.', if: { not: { seen: 'car.ride' } }, next: 'ride' }, bye] },
    east: { text: '"A day of highway, then the track north to the hill with the mast — don\'t — then the glass, then Ninebridge, which is a bridge with a town on it and a market where they sell things that haven\'t happened yet." She lets that sit. "Then the city. I don\'t go to the city."', effects: [{ learn: 'loc_signalhill' }, { learn: 'loc_ninebridge' }, { learn: 'signal_mast' }], options: [bye] },
    ride: { text: '"Twelve to ride, or work your passage: guard, cook, carry. Leaves when the guild says, every three days, from the gate." She nods at the wall. "Stamp first. The caravan doesn\'t argue with the wall either."', effects: [{ learn: 'caravan_fare' }], options: [bye] },
    stranger: { text: '"Saw where he\'d been. Blood on the salt pan a day south, going the wrong way: toward the salt cut, not away from it." She looks into her cup. "The outriders came back that night with the bikes very clean."', interject: [{ companion: TAMSIN, text: '"Toward the salt cut," Tamsin says. "Toward us. With that in him."' }], effects: [{ learn: 'caravan_saw_blood' }, { lead: 'l_outriders' }], options: [bye] },
  },
};
