import type { DialogueDef, NodeDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { QUESTS } from '../quests';
import { ODILE_PRICE_NODES, ODILE_PRICE_START } from './a3_fire_ii';
import { SARR_TERMS_NODES, SARR_TERMS_START } from './a3_close';
import { payFirst } from './first';
import { yielded } from './yielded';
import { LINK, LINK_USED, VOICE, VOICE_USED } from '../chrome/use';

/**
 * Ninebridge: the guild's Exchange on the broken bridge. The toll at the sandbags, the porters sitting down
 * under the ramp, the Span and its berths, the floor where paper is sold, the block where people are, and an
 * old trader with a tab who knows the hand on the map.
 */

/** Companions who can cross Ninebridge with the player in Act 2 (U7 interjections): the three from the Sallow, Odile once
 * she has left the Span with them, and Ash on the road back west. */
const TAMSIN = 'npc_c9_03';
const WREN = 'npc_rd_03';
const ILYA = 'npc_sh_17';
const ODILE = 'npc_nb_03';
const ASH = 'npc_of_03';

const bye = { text: 'That\'s all.', exit: true };
const NIGHT = { hour: { from: 23, to: 6 } };
const BLOCK_HOURS = { hour: { from: 9, to: 18 } };
// The Broker's board at Old Market: a sealed case for the floor clerk, and lot seven off the block.
const GIG_CASE: Cond = { all: [{ item: 'k_gig_case' }, { quest: 'q_gig_case' }, { not: { flag: 'gig_case_delivered' } }] };
const GIG_CASE_DONE: Effect[] = [{ take: 'k_gig_case' }, { set: 'gig_case_delivered' }, { xp: 30 }];
const GIG_LOT7: Cond = { all: [{ quest: 'q_gig_lot7' }, { not: { item: 'k_gig_lot7' } }, { not: { flag: 'nb_lot7_sold' } }] };
const LOT7_SOLD: Effect[] = [{ give: 'k_gig_lot7' }, { set: 'nb_lot7_sold' }, { approval: { companion: 'npc_rd_03', by: -15 } }, { approval: { companion: 'npc_nb_03', by: -10 } }];
const TRUTH = (how: string) => [{ learn: 'nb_paid_truth' }, { lead: 'l_exchange_paid' }, { set: `nb_truth_${how}` }, { xp: 120 }];

// What the floor takes from people with no coin: a town. It asks for no skill and no money, it is always there, and Shale pays for it
// (d_sh_ada `again`, d_a3_ada `paper`). Reached from the hall door and from the clerk's desk.
const SELL_ASK: Cond = { all: [{ quest: 'q_a2_ninebridge' }, { not: { knows: 'nb_paid_truth' } }] };
const SELL_NODES: Record<string, NodeDef> = {
  desk: {
    speaker: 'narrator',
    text: [
      { if: { flag: 'nb_rook_reported' }, text: 'The new clerk finds a clean sheet and squares it. "Place," he says, as if he had been told to say it. That is all the question there is. The floor buys sums, and it buys towns: what a place has in its tank tonight, what it owes, how many guns it has and who is holding them. You have stood in Shale\'s street and drunk its water. You know all of that, and nobody there ever thought to ask you to keep it.' },
      { text: 'The floor clerk moves her two ledgers a hand\'s width further from you and takes a clean sheet. "Place," she says. That is all the question there is. The floor buys sums, and it buys towns: what a place has in its tank tonight, what it owes, how many guns it has and who is holding them. You have stood in Shale\'s street and drunk its water. You know all of that, and nobody there ever thought to ask you to keep it.' },
    ],
    again: 'The clean sheet, and the pen over it. "Place?"',
    options: [
      { id: 'sell.shale', text: 'Shale.', next: 'sell_count' },
      { id: 'sell.why', text: 'What does the floor do with it?', next: 'sell_why', once: true },
      { text: '(Get up.)', exit: true },
    ],
  },
  sell_why: {
    speaker: 'narrator',
    text: '"Sells it on. To whoever\'s about to deal with them." The pen has not moved. "So when the town sends to buy, the price has already heard how thirsty it is. Nobody\'s hurt. That\'s what I\'m to say, if I\'m asked." A look at the door, where the guard is. "You asked."',
    options: [{ text: '(Go on.)', next: 'desk' }],
  },
  sell_count: {
    speaker: 'narrator',
    text: 'It takes less than an hour, and you are good at it, which you did not know. The mark on the side of the tank, and how far under the mark the water stands. How many rifles, and how many of them can shoot. What the town owes at its own water-seller\'s counter, and that it is behind. The pen writes small and does not stop, except once, to ask how many children. At the bottom it rules a line. "The floor would say forty, for a town that size," the clerk says. "You didn\'t come in here for forty."',
    again: 'Shale, on one side of one sheet, with a line ruled under it.',
    options: [
      { id: 'sell.line', text: 'The protection account. Two riders, four days, Tollhouse 9.', effects: [
        { give: 'k_exchange_line' }, ...TRUTH('sold_count'), { set: 'nb_floor_ok' }, { set: 'nb_floor_entered' }, { set: 'nb_shale_sold' }, { time: 60 },
        { decision: { id: 'nb_shale_sold', text: 'I sold the Exchange a count of everything Shale has, and took the line about the outriders for it.' } },
        { news: { tag: 'shale_counted', text: 'the guild\'s cart came into Shale knowing to the bucket what was in the tank; somebody had told it', valence: -10, size: 6, at: 'shale' } },
      ], next: 'sell_line' },
      ...payFirst({ id: 'sell.back', text: '(Take the sheet out from under the pen, and tear it across.)', effects: [{ time: 60 }], next: 'sell_torn' }, [{ trust: { npc: 'npc_nb_06', by: 10 } }], 'nb_sheet_torn'),
    ],
  },
  sell_line: {
    speaker: 'narrator',
    text: [
      { if: { flag: 'nb_rook_reported' }, text: 'The new clerk carries your sheet to the door at the east end, and knocks, and is gone no time at all. He comes back with a lot card in a hand like a knife. PROTECTION — TOLLHOUSE 9 — TWO RIDERS, FOUR DAYS — "SOUTHBOUND TRAVELLER, CONFIRMED" — PAID FROM THE SARR ACCOUNT, BY ORDER OF THE FLOOR. "She says square," he says. On the board behind him the green letters shuffle up one place to make room. SHALE, WHAT IT HAS. SEALED. 60.' },
      { text: 'The clerk folds your sheet once and puts it under the blotter, where the lots for the board go. Then she turns over the lower ledger, openly, in front of the guard, because it is a trade now, and copies one line of it onto a lot card. PROTECTION — TOLLHOUSE 9 — TWO RIDERS, FOUR DAYS — "SOUTHBOUND TRAVELLER, CONFIRMED" — PAID FROM THE SARR ACCOUNT, BY ORDER OF THE FLOOR. "Square," she says. On the board behind her the green letters shuffle up one place to make room. SHALE, WHAT IT HAS. SEALED. 60.' },
    ],
    interject: [
      { companion: ILYA, text: '"You told them how many can shoot," Ilya says on the deck. He has stopped walking. "I know those boys. I could give you their names, and she\'d have paid more." He starts walking again. "Right."', effects: [{ approval: { companion: ILYA, by: -15 } }, { set: 'ilya_heard_count' }] },
      { companion: TAMSIN, text: '"They let us in, in Shale," Tamsin says outside. "They didn\'t have to. I keep thinking that. They didn\'t *have* to."', effects: [{ approval: { companion: TAMSIN, by: -10 } }] },
      { companion: WREN, text: '"I used to do that for Kessler," Wren says. "Lie on a ridge and count a town. I told myself he\'d find out anyway." She doesn\'t say whether it worked.', effects: [{ approval: { companion: WREN, by: -10 } }] },
      { companion: ODILE, text: '"Tank, guns, debts, children," Odile says on the deck. "In that order. I drew up the form, my dear. I put the children last because people stop, there, if they are going to."', effects: [{ approval: { companion: ODILE, by: -5 } }] },
      { companion: ASH, text: '"Sixty," Ash says, reading it off the board over your shoulder. He goes and waits outside.', effects: [{ approval: { companion: ASH, by: -10 } }] },
    ],
    options: [{ text: '(Pocket it.)', exit: true }],
  },
  sell_torn: {
    speaker: 'narrator',
    text: [
      { if: { flag: 'nb_rook_reported' }, text: 'The new clerk looks at the pieces, and then at the guard, in case one of them is supposed to do something about it. Nobody does. The guard walks you back to the door the way he walked you in.' },
      { text: 'She lets you. She even lifts the pen out of the way. "Floor\'s no record of that," she says to the blotter, and for a moment there is somebody there, behind the face she keeps for not being looked at. Then the guard shifts his feet, and there isn\'t.' },
    ],
    options: [{ text: '(Get up.)', exit: true }],
  },
};

// ---------------------------------------------------------------- the west bank: toll and strike

export const d_nb_toll: DialogueDef = {
  id: 'd_nb_toll', owner: 'npc_nb_04',
  start: [{ if: { flag: 'nb_fight' }, node: 'fight' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: [
        { if: { flag: 'nb_toll_rate', eq: 'fair' }, text: 'The toll-warden lifts a hand from the sandbags without getting up. "Twelve to cross. One of that\'s the porters\' now, so you can feel good about it. Pay, ticket, or courier."' },
        { text: 'The toll-warden steps out from the sandbags with a shotgun on a sling and a face that has said the next sentence ten thousand times. "Ninebridge. Twelve to cross. Pay, ticket, or courier — there\'s no fourth thing."' },
      ],
      again: '"Twelve," the warden says, as if you had not left. "Pay, ticket, or courier."',
      passives: [
        { skill: 'barter', dc: 30, text: 'The porters sitting under the ramp with their straps off are the reason the warden looks tired. Nothing has moved up the ramp today but people.', effects: [{ learn: 'nb_strike_seen' }] },
      ],
      options: [
        { id: 'toll.ticket', text: '(Show the guild ticket.)', if: { member: 'tollmen' }, effects: [{ set: 'nb_toll_paid' }, { learn: 'nb_crossed' }], next: 'in' },
        { id: 'toll.packet', text: '(Show the sealed packet.) Courier. For the Exchange.', if: { item: 'k_packet' }, effects: [{ set: 'nb_toll_paid' }, { learn: 'nb_crossed' }, { set: 'nb_courier_seen' }], next: 'courier' },
        { id: 'toll.pay', text: '(Pay. 12 Tolls)', if: { item: 'tolls', count: 12 }, effects: [{ take: 'tolls', count: 12 }, { set: 'nb_toll_paid' }, { learn: 'nb_crossed' }], next: 'in' },
        { id: 'toll.stamp', text: '(Show the Tollhouse stamp.) I\'ve paid the guild once.', if: { item: 'k_pass_stamped' }, check: { skill: 'barter', dc: 35 }, next: 'stamp_ok', fail: 'stamp_no' },
        { id: 'toll.strike', text: 'What are they doing under the ramp?', next: 'strike', once: true },
        { id: 'toll.no', text: 'I\'m not paying twelve to walk on a road.', next: 'threat' },
        { text: 'I\'ll come back.', exit: true },
      ],
    },
    stamp_ok: { text: 'He looks at the stamp, and at you, and decides it is not worth the sentence. "Wall\'s stamp. Not the bridge\'s. Eight, and don\'t tell the bridge."', again: '"Eight," he says again, lower. "Before I remember it\'s twelve."', options: [{ id: 'toll.eight', text: '(Pay. 8 Tolls)', if: { item: 'tolls', count: 8 }, effects: [{ take: 'tolls', count: 8 }, { set: 'nb_toll_paid' }, { learn: 'nb_crossed' }, { xp: 20 }], next: 'in' }, { text: 'Twelve, then.', next: 'intro' }] },
    stamp_no: { text: '"That\'s the wall\'s stamp. This is a bridge. Different thing, same guild, twelve."', again: '"Still the wall\'s stamp," he says. "Still a bridge. Still twelve."', options: [{ text: 'Twelve, then.', next: 'intro' }] },
    strike: {
      text: '"Sitting. Straps off. They want a tenth of the crossing for carrying it up the ramp, which they will not get, because the guild has it in writing that they\'re back on the third day." He says it flatly, like a man reading off a card. "Goods wait. People can walk."',
      passives: [{ attr: 'senses', dc: 7, text: 'In writing. He glanced at his pocket when he said it, where a folded paper makes a square under the cloth.', effects: [{ learn: 'nb_sheet_strike' }, { lead: 'l_strike_forecast' }] }],
      effects: [{ learn: 'nb_strike_heard' }, { quest: 'q_nb_strike', start: true }],
      options: [{ text: 'Twelve, you said.', next: 'intro' }],
    },
    courier: { text: '"Courier." He touches the seal with one finger as if it might be hot. "Hall\'s mid-span. The Grand Factor signs for paper herself. Don\'t drop it in the river." He waves you through.', options: [{ text: '(Cross.)', exit: true }] },
    in: { text: '"Guild deck past the sandbags. Mind the ninth span — planks on the south side. Block\'s on the far bank if you\'re buying people, Exchange is mid-span if you\'re buying paper, the Span if you\'re buying the other thing."', options: [{ text: '(Cross.)', exit: true }] },
    threat: {
      text: 'The shotgun does not move. A guard you had not seen steps out of the booth behind you. "Then you\'re a loss to the bridge, and we write losses in the river." He waits. "Twelve."',
      again: 'The guard behind you has not gone back into the booth. "Twelve," the warden says, as if for the first time.',
      options: [
        { id: 'toll.draw', text: '(Draw.)', effects: [{ set: 'nb_fight' }, { set: 'nb_toll_paid' }, { decision: { id: 'nb_fought_toll', text: 'I drew on the guild at the Ninebridge toll.' } }, { rep: { faction: 'tollmen', fear: 10, respect: -25 } }, { event: 'combat' }], exit: true },
        { text: 'Twelve. Fine.', next: 'intro' },
      ],
    },
    fight: { text: 'The warden has nothing to say to you now that the guns are out.', again: 'The sandbags, the shotgun over them, and nothing said.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

export const d_nb_toll_warden: DialogueDef = {
  id: 'd_nb_toll_warden', owner: 'npc_nb_04',
  start: [{ if: yielded({ flag: 'nb_fight' }, 'npc_nb_04'), node: 'yielded' }, { if: { flag: 'nb_fight' }, node: 'fight' }, { if: { flag: 'nb_break_claim' }, node: 'paid_out' }, { if: { all: [{ flag: 'nb_strike_outcome', eq: 'broken' }, { not: { flag: 'nb_break_claim' } }] }, node: 'claim' }, { if: { flag: 'nb_strike_over' }, node: 'after' }, { if: { flag: 'nb_warden_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: `"Twelve a head," says Bors Varga. "That's what all that was for. Twelve." He seems to be doing the sum again, and it doesn't come out any better.`,
      again: `"Twelve," says Bors Varga.`,
      options: [
        { id: 'esk.y.stop', text: 'Is anybody going to stop me now?', next: 'y_stop', once: true },
        { id: 'esk.y.third', text: 'The porters. Who says they\'re back on the third day?', if: { all: [{ knows: 'nb_strike_heard' }, { not: { knows: 'nb_sheet_strike' } }] }, next: 'y_third' },
        bye,
      ],
    },
    y_stop: { text: `"What with?" he says. "Go over. Keep to the south side at the ninth, and one at a time. The planks don't know who won."`, options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    y_third: { text: `"The guild. It's on a sheet; I've seen the paper. Third day, straps on, nothing gained." He rubs his jaw. "I used to find that sort of thing a comfort. You weren't on it."`, effects: [{ learn: 'nb_sheet_strike' }, { lead: 'l_strike_forecast' }], options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    intro: {
      text: '"Bors Varga. Toll-warden, Ninebridge." He does not offer a hand; he has a count going. "If it\'s about the rate, the rate\'s on the sign. If it\'s about the porters, I\'ve a job going."',
      effects: [{ set: 'nb_warden_met' }],
      options: [
        { id: 'esk.job', text: 'What job?', next: 'job' },
        { id: 'esk.third', text: 'You said they\'re back on the third day. Who says?', if: { knows: 'nb_strike_heard' }, next: 'third', once: true },
        { id: 'esk.bridge', text: 'Tell me about the bridge.', next: 'bridge', once: true },
        bye,
      ],
    },
    again: { text: '"You again." The count goes on behind his eyes.', again: 'He waits, still counting whatever he was counting.', options: [{ id: 'esk.job.again', text: 'The job.', if: { not: { flag: 'nb_strike_over' } }, next: 'job' }, { id: 'esk.third.again', text: 'Who says the third day?', if: { all: [{ knows: 'nb_strike_heard' }, { not: { seen: 'esk.third' } }] }, next: 'third' }, { id: 'esk.bridge.again', text: 'The bridge.', if: { not: { seen: 'esk.bridge' } }, next: 'bridge' }, bye] },
    job: {
      text: '"Forty backs under the ramp. Talk them up the ramp with their straps on, on the guild\'s terms, and the guild pays eighty. I\'d do it myself but they know my face, and I\'m the face." He shrugs. "They\'re back on the third day regardless. You\'d be saving them two days of hungry. Call it charity."',
      effects: [{ set: 'nb_break_offer' }, { quest: 'q_nb_strike', start: true }, { learn: 'nb_strike_heard' }],
      options: [{ text: 'I\'ll think about it.', exit: true }, { text: 'What makes you sure about the third day?', next: 'third' }],
    },
    third: {
      text: '"The guild." A beat too long. "The guild is sure about a lot of things. It has paper on most of them." He looks at the camp, and for one second he is a man and not a post. "Third day. I\'ve seen the paper."',
      effects: [{ learn: 'nb_sheet_strike' }, { lead: 'l_strike_forecast' }],
      options: [{ text: 'Paper.', exit: true }],
    },
    bridge: { text: '"Nine spans when it was built. Then the river stopped, and people came up here to live. The ninth went into the bed one night two years before I was born, with the market on it, and the guild bought the other eight from whoever was standing on them. Planks across the gap. Twelve to cross. That\'s the history."', effects: [{ learn: 'nb_history' }], options: [bye] },
    claim: { text: 'He has heard. "Straps on, terms unchanged, and the Grand Factor asked me who did it." He counts eighty from a belt pouch into your hand without looking at it. "Don\'t drink it here. They\'re watching."', effects: [{ give: 'tolls', count: 80 }, { set: 'nb_break_claim' }, { rep: { faction: 'tollmen', respect: 12 } }], options: [bye] },
    paid_out: { text: '"Paid. We\'re square." He looks at the ramp, where the goods are moving.', again: '"Still square." He doesn\'t look away from the ramp.', options: [bye] },
    after: {
      text: [
        { if: { flag: 'nb_toll_rate', eq: 'fair' }, text: 'A new line is painted on the rates board, and the warden has a new way of not looking at you. "A tenth to the porters. First time the bridge ever paid for its own legs. The Grand Factor says it\'s a cost."' },
        { text: '"Straps on. Goods moving. The paper was right, which it usually is." He does not say thank you; the guild does not.' },
      ],
      options: [bye],
    },
    fight: { text: 'Nothing.', again: 'He has the shotgun across the sandbags and nothing to say over it.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

export const d_nb_rates: DialogueDef = {
  id: 'd_nb_rates', owner: 'narrator',
  start: [{ node: 'read' }],
  nodes: {
    read: {
      text: [
        { if: { flag: 'nb_toll_rate', eq: 'fair' }, text: 'NINEBRIDGE — CROSSING 12 — GOODS BY THE MEASURE — TICKET-HOLDERS FREE — COURIERS FREE — and under it, fresh paint over old: PORTERS\' TENTH, PAID AT THE RAMP.' },
        { text: 'NINEBRIDGE — CROSSING 12 — GOODS BY THE MEASURE — TICKET-HOLDERS FREE — COURIERS FREE — NO CREDIT — THE GUILD IS CREDIT. Someone has scratched FOR WHOM under the last line and someone else has painted over it, badly.' },
      ],
      options: [{ text: '(Leave it.)', exit: true }],
    },
  },
};

export const d_nb_strike_sign: DialogueDef = {
  id: 'd_nb_strike_sign', owner: 'narrator',
  start: [{ node: 'read' }],
  nodes: {
    read: { text: 'A plank painted in tar: STRAPS OFF. A TENTH OR NOTHING MOVES. — THE BACKS OF NINEBRIDGE. Under it, smaller and newer: DAY TWO.', again: 'STRAPS OFF. A TENTH OR NOTHING MOVES. The tar has run a little in the sun.', effects: [{ quest: 'q_nb_strike', start: true }, { learn: 'nb_strike_heard' }], options: [{ text: '(Leave it.)', exit: true }] },
  },
};

export const d_nb_voss: DialogueDef = {
  id: 'd_nb_voss', owner: 'npc_nb_05',
  start: [{ if: { flag: 'nb_strike_outcome', eq: 'broken' }, node: 'broken' }, { if: { flag: 'nb_strike_over' }, node: 'won' }, { if: { flag: 'nb_voss_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: 'A broad man with a porter\'s shoulders and a porter\'s ruined knees stands by the fire with his strap coiled at his feet like a sleeping dog. "If you\'re the guild\'s, say so and I\'ll save us both the breath. If you\'re not, sit. We\'ve water. We\'ve nothing else."',
      effects: [{ set: 'nb_voss_met' }, { quest: 'q_nb_strike', start: true }, { learn: 'nb_strike_heard' }],
      options: [
        { id: 'voss.what', text: 'What do you want?', next: 'what', once: true },
        { id: 'voss.third', text: 'The warden says you\'re back on the third day.', if: { knows: 'nb_strike_heard' }, next: 'third', once: true },
        { id: 'voss.sheet', text: '(Give him the guild\'s sheet.)', if: { item: 'k_strike_sheet' }, next: 'sheet' },
        { id: 'voss.carry', text: '(Pick up a strap.) Where do you want it?', next: 'carry' },
        { id: 'voss.pay', text: '(Pay the tenth yourself. 60 Tolls) Call it a loan against the guild.', if: { item: 'tolls', count: 60 }, next: 'pay' },
        { id: 'voss.break', text: 'You\'ll lose. The guild has it written. Go up the ramp and keep your knees.', check: { skill: 'speech', dc: 40, mods: [{ if: { knows: 'nb_sheet_strike' }, dc: -10, why: 'you have seen the paper and can describe it' }, { if: { rep: { faction: 'tollmen', fear: 15 } }, dc: -5, why: 'they have heard what you did to the guild' }] }, next: 'break_ok', fail: 'break_no' },
        bye,
      ],
    },
    again: { text: '"Still sitting."', again: 'He turns the coiled strap over with his boot and waits for you to say it.', options: [{ id: 'voss.what.again', text: 'What do you want?', if: { not: { seen: 'voss.what' } }, next: 'what' }, { id: 'voss.third.again', text: 'The warden says the third day.', if: { all: [{ knows: 'nb_strike_heard' }, { not: { seen: 'voss.third' } }] }, next: 'third' }, { id: 'voss.sheet.again', text: '(Give him the guild\'s sheet.)', if: { item: 'k_strike_sheet' }, next: 'sheet' }, { id: 'voss.carry.again', text: '(Pick up a strap.)', next: 'carry' }, { id: 'voss.pay.again', text: '(Pay the tenth yourself. 60 Tolls)', if: { item: 'tolls', count: 60 }, next: 'pay' }, { id: 'voss.break.again', text: 'You\'ll lose. Go up the ramp.', if: { not: { seen: 'voss.break' } }, check: { skill: 'speech', dc: 40, mods: [{ if: { knows: 'nb_sheet_strike' }, dc: -10, why: 'you have seen the paper' }] }, next: 'break_ok', fail: 'break_no' }, bye] },
    what: { text: '"A tenth of the crossing. Twelve Tolls a head comes over this bridge and not one of them goes to the backs that carry the goods up the ramp. One in ten. The guild says the bridge can\'t afford it." He looks up at eight spans of concrete. "The bridge was free when it was built."', effects: [{ learn: 'nb_strike_demand' }], options: [{ text: 'And the guild?', next: 'third' }] },
    third: { text: '"They said that before we sat down. Third day. Like weather." He turns the strap over. "I don\'t know how they know. I know that if a man tells you how a fight ends before it starts, he\'s either lying or he\'s fixed it. And the guild doesn\'t lie; it\'s too dear."', effects: [{ learn: 'nb_voss_suspects' }], options: [bye] },
    sheet: {
      text: 'He reads slowly, lips moving over the guild\'s capitals. NINEBRIDGE — PORTERS\' STOPPAGE — ENDS THIRD DAY, STRAPS ON, TERMS UNCHANGED. Dated the day before they sat down. He reads it twice. Then he stands, which takes a while, and holds it up so the fire can see it. "They wrote our ending before we started," he says, not loudly. "Then we\'re off their page." Forty people put their straps down harder.',
      interject: [
        { companion: TAMSIN, text: '"Off their page," Tamsin says under her breath, trying the words for size. Then she grins at the fire, all teeth. "Rust it. Off their page."', effects: [{ approval: { companion: TAMSIN, by: 5 } }] },
        { companion: ILYA, text: 'Ilya watches the paper go up into the firelight and counts the porters standing, under his breath, to forty. "Right," he says.' },
        { companion: ODILE, text: '"Read aloud, a sealed sheet is worth nothing," Odile murmurs. "You\'ve just bankrupted a lot, my dear, in front of forty witnesses." She sounds as if she would like to buy you a drink.', effects: [{ approval: { companion: ODILE, by: 10 } }] },
        { companion: ASH, text: '"Off their page," Ash says, and the porters\' fire is in his face. "There\'s a weight to that, friend. A good one."', effects: [{ approval: { companion: ASH, by: 5 } }] },
      ],
      effects: [{ take: 'k_strike_sheet' }, { set: 'nb_strike_sheet_given' }, { set: 'nb_strike_outcome', value: 'won' }, { set: 'nb_strike_over' }, { learn: 'nb_forecast_broken' }, { decision: { id: 'nb_strike_sheet', text: 'I gave the Ninebridge porters the guild\'s forecast of their defeat. They sat past the third day and won.' } }, { xp: 150 }, { time: 60 }],
      options: [{ text: '(Watch them sit.)', effects: [{ time: 1440 }], next: 'won_now' }],
    },
    won_now: { text: 'The third day comes, and nobody stands up. By evening the goods are still at the foot of the ramp, and the Grand Factor sends the warden down to the fire with a rate painted on a board. A tenth. Voss does not gloat; he puts his strap on. "First time," he says, "the bridge paid for its legs."', options: [bye] },
    carry: {
      text: '"We\'re not carrying. That\'s the point." He looks at your shoulders. "But the goods at the foot of the ramp are the guild\'s, and if a stranger carried them up — for free, mind, and slow — the guild would have to decide whether that was a strike broken or a strike with help. Make the warden decide something. I\'d like to see his face."',
      options: [
        { id: 'voss.carry.do', text: '(Carry. All day.)', check: { attr: 'grit', dc: 6, mods: [{ if: { attr: 'brawn', gte: 7 }, dc: -1, why: 'you have the back for it' }] }, next: 'carry_ok', fail: 'carry_no' },
        { text: 'Not today.', exit: true },
      ],
    },
    carry_ok: { text: 'You carry from the foot of the ramp to the sandbags from first light to dusk, slow, alone, in front of forty people who do not help and do not stop watching, and by the afternoon the warden has sent for the Grand Factor twice. At dusk a board comes down the ramp with a rate on it. A tenth. "He decided," Voss says, and puts his strap on.', effects: [{ time: 600 }, { set: 'nb_strike_carried' }, { set: 'nb_strike_outcome', value: 'won' }, { set: 'nb_strike_over' }, { decision: { id: 'nb_strike_carried', text: 'I carried the guild\'s goods up the Ninebridge ramp alone until the guild gave the porters their tenth.' } }, { xp: 120 }], options: [bye] },
    carry_no: { text: 'Your shoulders go at noon. Voss sits you down by the fire kindly and does not say anything, which is worse. "Tomorrow, maybe. Or not. Nobody\'s counting but the guild."', effects: [{ time: 300 }], options: [bye] },
    pay: {
      text: 'He looks at the coin for a long time. "That\'s a day\'s tenth. One day." He does not take it yet. "If the guild sees a stranger pay what the bridge won\'t, either they match it or they\'re shamed in front of their own deck. The Grand Factor doesn\'t like to be seen. Try it."',
      options: [{ id: 'voss.pay.do', text: '(Put it in his hand.)', effects: [{ take: 'tolls', count: 60 }, { set: 'nb_strike_paid' }, { set: 'nb_strike_outcome', value: 'paid' }, { set: 'nb_strike_over' }, { time: 240 }, { decision: { id: 'nb_strike_paid', text: 'I paid the Ninebridge porters a day\'s tenth out of my own pocket and shamed the guild into matching it.' } }, { xp: 90 }], next: 'pay_done' }, { text: 'Keep it. For now.', exit: true }] },
    pay_done: { text: 'By evening a board comes down the ramp with a rate painted on it, and a guild clerk with a face like a closed drawer to say the guild had always meant to. A tenth. Voss hands you back twelve of your sixty. "The first day\'s. Ours now."', interject: [{ companion: ODILE, text: '"You paid a debt that wasn\'t yours," Odile says. "That\'s either saintly or very bad business. I\'ve never been able to tell the two apart."', effects: [{ approval: { companion: ODILE, by: 5 } }] }], effects: [{ give: 'tolls', count: 12 }], options: [bye] },
    break_ok: {
      text: 'You talk the way the guild talks, in numbers, and you do not raise your voice, and you describe the paper. Something goes out of the fire. Voss looks at the ramp for a long time. "Third day," he says. "Straps on." Forty people stand up slower than they sat down, and none of them look at you, which is its own kind of looking.',
      interject: [
        { companion: ILYA, text: 'Ilya says nothing until the last of them is on the ramp. "Right," he says then, and goes to stand at the parapet, where there is something else to count.', effects: [{ approval: { companion: ILYA, by: -5 } }] },
        { companion: TAMSIN, text: '"They looked at you like you were weather," Tamsin says. "The bad kind." For once it isn\'t a joke.', effects: [{ approval: { companion: TAMSIN, by: -5 } }] },
        { companion: ODILE, text: '"You talked like the floor," Odile says afterwards, not looking at you. "In numbers, without raising your voice. I taught a girl to do that once. I didn\'t like it then, either."', effects: [{ approval: { companion: ODILE, by: -10 } }] },
        { companion: ASH, text: '"Friend," Ash says, watching the last of them go up the ramp, and nothing after it.', effects: [{ approval: { companion: ASH, by: -10 } }] },
      ],
      effects: [{ set: 'nb_strike_outcome', value: 'broken' }, { set: 'nb_strike_over' }, { set: 'nb_strike_broke' }, { decision: { id: 'nb_strike_broken', text: 'I talked the Ninebridge porters back up the ramp on the guild\'s terms.' } }, { rep: { faction: 'tollmen', respect: 8 } }, { memory: { npc: 'npc_nb_05', tag: 'broke_strike', valence: -40, strength: 90 } }, { time: 60 }],
      options: [{ text: '(Go and collect from the warden.)', exit: true }],
    },
    break_no: { text: '"Keep your knees." He says it back to you, slowly. "That\'s what they said to my father when the ninth span fell with him on it. Sit down or go up the ramp, stranger, but don\'t tell a porter about his knees."', effects: [{ memory: { npc: 'npc_nb_05', tag: 'tried_to_break', valence: -15, strength: 50 } }], options: [bye] },
    broken: { text: 'He has the strap\'s mark across his brow. He does not speak, and he does not look at you, and the forty behind him have learned your face the way porters learn a step that gives.', again: 'He looks at the fire, and then at the ramp, and neither time does he see you.', options: [{ text: '(Nothing.)', exit: true }] },
    won: { text: 'He has his strap on, and when he sees you he lifts two fingers off it. A tenth. "Off the page," he says, and looks up the ramp.', again: 'Two fingers off the strap as he passes, and he is gone up the ramp again.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

// ---------------------------------------------------------------- the deck: the Span and the berths

export const d_nb_span_sign: DialogueDef = {
  id: 'd_nb_span_sign', owner: 'narrator', start: [{ node: 'read' }],
  nodes: { read: { text: 'THE SPAN — BITTERS · WATER · DUST · BERTHS — NAMED FOR THE ONE THAT\'S MISSING. A hull door in a wall of welded scrap, and lamplight under it.', again: 'The Span\'s hull door, and the lamplight under it.', options: [{ text: '(Leave it.)', exit: true }] } },
};

export const d_nb_hall_sign: DialogueDef = {
  id: 'd_nb_hall_sign', owner: 'narrator', start: [{ node: 'read' }],
  nodes: { read: { text: 'THE EXCHANGE — NINEBRIDGE — PAPER BOUGHT AND SOLD — TICKET-HOLDERS AND COURIERS — THE FLOOR CLOSES AT NINE. The guild\'s half-moon, cast in brass, bolted to a shipping container.', again: 'The guild\'s brass half-moon on the container. THE FLOOR CLOSES AT NINE.', effects: [{ learn: 'nb_hall_seen' }], options: [{ text: '(Leave it.)', exit: true }] } },
};

export const d_nb_planks: DialogueDef = {
  id: 'd_nb_planks', owner: 'narrator', start: [{ node: 'read' }],
  nodes: { read: { text: 'Four planks, bolted to the south parapet where the ninth span used to be, over forty feet of air and a riverbed of concrete pieces. A sign: SINGLE FILE. NO GOODS. The guild charges twelve to cross a bridge and will not spend two to mend it.', again: 'Four planks over forty feet of air. SINGLE FILE. NO GOODS.', effects: [{ learn: 'seen_ninth_span' }], options: [{ text: '(Leave it.)', exit: true }] } },
};

export const d_nb_dust_table: DialogueDef = {
  id: 'd_nb_dust_table', owner: 'narrator', start: [{ node: 'look' }],
  nodes: { look: { text: 'A table scarred with dice-cup rings, three stools, and a chalk tally nobody has rubbed out since the river stopped. Lazlo deals. Ask at the bar.', again: 'The dice-cup rings, the chalk tally. Lazlo deals, at the bar.', options: [{ text: '(Leave it.)', exit: true }] } },
};

export const d_nb_lazlo: DialogueDef = {
  id: 'd_nb_lazlo', owner: 'npc_nb_11',
  start: [{ if: { flag: 'nb_lazlo_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: 'The man behind the bar has forearms like bridge cable and a beard with bitters in it. "The Span. Bitters, water, Dust, a berth if you\'re clean and thirty if you\'re not." He nods at the corner table without looking at it. "Don\'t buy her a drink. She\'ll let you."',
      effects: [{ set: 'nb_lazlo_met' }],
      options: [
        { id: 'lazlo.trade', text: 'Let me see what you\'ve got.', effects: [{ event: 'barter' }], exit: true, repeat: true },
        { id: 'lazlo.dust', text: 'A game of Dust. (5 Tolls)', if: { item: 'tolls', count: 5 }, effects: [{ event: 'dust', data: { stake: 5 } }], exit: true, repeat: true },
        { id: 'lazlo.berth', text: 'The berth. Thirty?', if: { not: { flag: 'nb_berth' } }, next: 'berth' },
        { id: 'lazlo.her', text: 'Who\'s at the corner table?', next: 'her', once: true },
        { id: 'lazlo.news', text: 'What\'s the talk?', next: 'news', once: true },
        bye,
      ],
    },
    again: { text: '"Bitters, water, Dust." He is already pouring something.', again: 'Lazlo looks along the same yard of bar and waits.', options: [{ id: 'lazlo.trade.again', text: 'Let me see what you\'ve got.', effects: [{ event: 'barter' }], exit: true, repeat: true }, { id: 'lazlo.dust.again', text: 'A game of Dust. (5 Tolls)', if: { item: 'tolls', count: 5 }, effects: [{ event: 'dust', data: { stake: 5 } }], exit: true, repeat: true }, { id: 'lazlo.berth.again', text: 'The berth. Thirty?', if: { not: { flag: 'nb_berth' } }, next: 'berth' }, { id: 'lazlo.her.again', text: 'Who\'s at the corner table?', if: { not: { seen: 'lazlo.her' } }, next: 'her' }, { id: 'lazlo.news.again', text: 'What\'s the talk?', if: { not: { seen: 'lazlo.news' } }, next: 'news' }, bye] },
    berth: {
      text: '"Berth A. A bed, a locker, a door that locks from your side. Thirty, once, and it\'s yours for as long as I\'m alive and you don\'t bring the guild to my door." He puts a brass tag on the bar. "Berth B is hers. Has been for years. Don\'t ask."',
      options: [{ id: 'lazlo.berth.pay', text: '(Pay. 30 Tolls)', if: { item: 'tolls', count: 30 }, effects: [{ take: 'tolls', count: 30 }, { give: 'k_berth_token' }, { set: 'nb_berth' }, { learn: 'nb_berth_rented' }, { xp: 20 }], next: 'berth_done' }, { text: 'Not yet.', exit: true }] },
    berth_done: { text: '"South side, first box. Sleep well. Nobody does, on the bridge; the river talks even when it\'s dry."', options: [bye] },
    her: { text: '"Odile. She was the Exchange, before there was a Grand Factor to be it. Wrote the first paper they ever sold, they say. Drinks on a tab older than the bridge and the Grand Factor pays it, which tells you something, and I\'ve never worked out what." He wipes the bar. "She\'ll talk to you. She talks to everyone. Listen anyway."', effects: [{ learn: 'odile_told' }], options: [bye] },
    news: {
      text: [
        { if: { flag: 'nb_strike_over' }, text: '"The porters, mostly. And a stranger from the salt cut asking after things on the floor." He looks at you. "That\'ll be you."' },
        { text: '"The porters sat down. Guild says third day. Lot four on the block\'s young, which draws a crowd. And the Grand Factor\'s had a packet coming up from the Sallow for a week and keeps asking the warden if it\'s come."' },
      ],
      effects: [{ learn: 'nb_news_heard' }],
      options: [bye],
    },
  },
};

export const d_nb_berth: DialogueDef = {
  id: 'd_nb_berth', owner: 'narrator',
  start: [{ if: { flag: 'nb_berth' }, node: 'yours' }, { node: 'not_yours' }],
  nodes: {
    not_yours: { text: 'Berth A: a shipping container with a bed in it and a bolt on the inside of the door. Lazlo rents it. Thirty, he said.', again: 'Berth A, bolted from nobody\'s side yet. Thirty, at the bar.', options: [{ text: '(Leave it.)', exit: true }] },
    yours: { text: 'Your berth. A bed with a real mattress, a locker, a door that locks from your side, and the river talking under the deck all night though it has been dry for ninety years.', again: 'Your berth: the mattress, the locker, the bolt on your side.', options: [{ text: '(Rest, mend, write.)', effects: [{ event: 'camp' }], exit: true, repeat: true }, { text: '(Leave it.)', exit: true }] },
  },
};

export const d_nb_berth_b: DialogueDef = {
  id: 'd_nb_berth_b', owner: 'narrator',
  start: [{ if: { flag: 'odile_joined' }, node: 'gone' }, { node: 'hers' }],
  nodes: {
    hers: { text: 'Berth B. The door is bolted from inside though nobody is in it: Odile\'s, Lazlo said, for years. A reading-glasses chain hangs on the handle.', again: 'Berth B, bolted from inside, the glasses chain on the handle.', options: [{ text: '(Leave it.)', exit: true }] },
    gone: { text: 'Berth B. Empty now but for a shabby coat on a nail she did not come back for, and the tab, which Lazlo says the Grand Factor will keep paying because nobody has told her to stop.', again: 'The shabby coat on its nail, in an empty berth.', options: [{ text: '(Leave it.)', exit: true }] },
  },
};

// ---------------------------------------------------------------- Odile

// Odile's arc (U8): four talks at the fire, her sheet in the Grand Factor's paper room, a red line, a break and a floor.
// Stages read the flags her own talks set; plan and approval ladder in story/U8_odile_SECRET.md.
const OD_IN: Cond = { inParty: ODILE };
const OD_FLOOR: Cond = { approval: { companion: ODILE, lte: -30 } };
const OD_BAND = (gte: number): Cond => ({ approval: { companion: ODILE, gte } });
/** Her opinion of the player falls short of what the next talk asks. */
const OD_SHORT = (lte: number): Cond => ({ approval: { companion: ODILE, lte } });
/** Her sheet is still in the paper room and she is with you to fetch it. */
const ROOM_ASK: Cond = { all: [OD_IN, { flag: 'odile_quest' }, { not: { flag: 'odile_room_done' } }] };
/** The Grand Factor sleeps in her chair (her schedule: 21 to 8); the night route waits for her to be well under. */
const SARR_ASLEEP = { hour: { from: 22, to: 7 } };
/** One of Meridian's own lines settled (the Masque, High Water, Turf): the city has shown what it costs. */
const MD_LINE: Cond = { any: [{ quest: 'q_cr_masque', status: 'done' }, { quest: 'q_sk_highwater', status: 'done' }, { quest: 'q_bw_turf', status: 'done' }] };
/** Her line's journal (q_comp_odile) once that quest is registered; the flags carry the arc either way. */
const ODILE_JOURNAL: Effect[] = QUESTS.q_comp_odile ? [{ quest: 'q_comp_odile', start: true }] : [];
const SHEET_KEPT: Effect[] = [{ set: 'odile_sheet_held' }, { set: 'odile_archive', value: 'stands' }, { decision: { id: 'odile_sheet_held', text: 'Odile took her sheet on Shale out of the paper room at Ninebridge and left the room standing.' } }, { xp: 100 }];

/** The paper room behind the Grand Factor's office, reached by day through her desk or by night past her chair. */
const PAPER_ROOM: Record<string, NodeDef> = {
  odroom: {
    speaker: 'narrator',
    text: 'The paper room is a second container welded behind the first, cold as a cellar, lined to the roof with pigeonholes of wax and paper in the order Odile taught the floor: by place, then by date. She goes to the S row without a lamp, and her hand finds it first time. SHALE — FAILS — and a date two springs off, in her own hand from when her hand was younger. She turns it over.',
    again: 'The pigeonholes, by place, by date. Odile with the sheet turned over in the chrome hand.',
    effects: [{ set: 'odile_room_done' }],
    options: [{ id: 'odroom.back', text: '(Look at the back.)', next: 'odroom_back' }],
  },
  odroom_back: {
    speaker: 'narrator',
    text: [
      { if: { knows: 'packet_water' }, text: 'Under the floor\'s stamp, BOUGHT FOR A CLIENT, the client has signed acceptance, and it is not a signature: a line of letters too even to be a hand, every one the same as the last. You have seen that hand once before, on a water schedule under the guild\'s wax. "Oh," Odile says. Only that.' },
      { text: 'Under the floor\'s stamp, BOUGHT FOR A CLIENT, the client has signed acceptance, and it is not a signature: a line of letters too even to be a hand, every one the same as the last. "Oh," Odile says. Only that.' },
    ],
    again: 'BOUGHT FOR A CLIENT, and under it the hand that is not a hand.',
    effects: [{ learn: 'odile_counterparty_seen' }],
    options: [{ id: 'odroom.wait', text: '(Wait for her.)', next: 'odroom_lamp' }],
  },
  odroom_lamp: {
    speaker: 'narrator',
    text: 'She does not explain it. She puts the sheet inside her coat and looks up the rows instead, every town on the road filed by place and date, until her eyes stop at a frame by the door: NB-1, the first sheet the guild ever sold, in a younger hand that is also hers. A lamp hangs on the hook beside it. "One match, my dear," she says, quite lightly. "And nobody reads my name again. Or anybody else\'s."',
    again: 'NB-1 in its frame. The lamp on its hook. Odile, not touching either.',
    options: [
      { id: 'odroom.stand', text: 'Leave it standing. It\'s the only record of who buys.', effects: [...SHEET_KEPT, { approval: { companion: ODILE, by: 10 } }], next: 'odroom_stand' },
      { id: 'odroom.yours', text: 'It\'s your name. Your call.', if: OD_BAND(20), effects: [...SHEET_KEPT, { approval: { companion: ODILE, by: 5 } }], next: 'odroom_trust' },
      { id: 'odroom.yours.low', text: 'It\'s your name. Your call.', if: { approval: { companion: ODILE, lte: 19 } }, effects: [...SHEET_KEPT, { set: 'odile_first_burned' }], next: 'odroom_first' },
      { id: 'odroom.burn', text: 'Burn it. Every sheet in here is somebody sold.', next: 'odroom_no' },
    ],
  },
  odroom_stand: {
    speaker: 'narrator',
    text: 'She hangs the lamp back on its hook without ever having lifted it. "You\'re right, and I hate it. That is the whole of good advice." NB-1 stays in its frame and the rest in their rows, and she walks out ahead of you with her own sheet against her ribs.',
    again: 'The lamp back on its hook. NB-1 in its frame.',
    options: [{ text: '(Go.)', exit: true }],
  },
  odroom_trust: {
    speaker: 'narrator',
    text: 'She looks at you for a moment as if you had paid her in a coin she did not recognise. Then she hangs the lamp back on its hook. "Nobody has ever let me choose a thing I was owed a say in. I\'d forgotten how heavy it is." NB-1 stays in its frame. Her sheet goes inside her coat.',
    again: 'The lamp on its hook, unlit. NB-1 where it was.',
    options: [{ text: '(Go.)', exit: true }],
  },
  odroom_first: {
    speaker: 'narrator',
    text: 'She takes NB-1 out of its frame, glass and tin and a sheet no bigger than a hand, folds it once, and feeds it to the lamp\'s chimney. It goes brown, and then it goes. Only that one. "That one was mine," she says. "The rest belong to the people on them." She hangs the lamp up. Her own sheet goes inside her coat.',
    again: 'An empty frame by the door. The rest in their rows.',
    options: [{ text: '(Go.)', exit: true }],
  },
  odroom_no: {
    speaker: 'narrator',
    text: '"No." She does not raise her voice; she puts her hand, the one that is hers, flat over the lamp\'s hook. "Not with my hand, my dear. Every sheet in here is somebody sold, yes. Every sheet in here also says who bought them. Burn the room and the buyers were never here." She does not move her hand.',
    again: 'Her hand flat over the lamp\'s hook. She has not moved it.',
    options: [
      { id: 'odroom.leave', text: 'Then leave it.', effects: [...SHEET_KEPT, { approval: { companion: ODILE, by: -5 } }], next: 'odroom_left' },
      { id: 'odroom.take', text: '(Take the lamp past her hand.)', next: 'odroom_burned' },
    ],
  },
  odroom_left: {
    speaker: 'narrator',
    text: '"You asked. That is a cost; I\'ll carry it." She takes her hand off the hook. Her sheet goes inside her coat, and she walks out of the room ahead of you and does not look at the rows again.',
    again: 'The rows, standing. Odile already outside.',
    options: [{ text: '(Go.)', exit: true }],
  },
  odroom_burned: {
    speaker: 'narrator',
    text: 'Lamp oil on dry paper goes the way the Sallow goes in a dry year, all at once and then row by row, by place, by date. Odile stands in the doorway with her sheet in the chrome hand and watches the whole road burn, and does not try to stop you again. When the roof of the container begins to tick with the heat she says, "That was a cost," quite pleasantly, and walks down the deck toward the Span without looking back to see whether you follow.',
    again: 'Smoke out of the welded seams, and the smell of wax.',
    effects: [
      { set: 'nb_archive_burned' }, { set: 'odile_archive', value: 'burned' }, { set: 'odile_gone' }, { leave: ODILE }, { approval: { companion: ODILE, by: -50 } },
      { rep: { faction: 'tollmen', respect: -15, fear: 10 } }, { memory: { npc: 'npc_nb_01', tag: 'burned_my_room', valence: -60, strength: 100 } },
      { decision: { id: 'nb_archive_burned', text: 'I burned the paper room behind the Grand Factor\'s office at Ninebridge, every sheet in it. Odile walked back to the Span without me.' } },
      { news: { tag: 'nb_paper_burned', text: 'the paper room behind the Grand Factor\'s office burned with every sheet in it, and the floor sold nothing for a week', valence: 5, size: 8, at: 'ninebridge' } },
    ],
    options: [{ text: '(Let her go.)', exit: true }],
  },
};

export const d_nb_odile: DialogueDef = {
  id: 'd_nb_odile', owner: 'npc_nb_03',
  start: [
    { if: { all: [OD_IN, OD_FLOOR, { flag: 'odile_won_back' }] }, node: 'floor_final' },
    { if: { all: [OD_IN, OD_FLOOR] }, node: 'floor' },
    ...ODILE_PRICE_START,
    { if: { all: [OD_IN, { flag: 'at_camp' }] }, node: 'camp' },
    { if: OD_IN, node: 'party' },
    { if: { flag: 'odile_gone' }, node: 'gone' },
    { if: { all: [{ flag: 'odile_left' }, { not: { flag: 'odile_won_back' } }] }, node: 'left' },
    { if: { flag: 'odile_joined' }, node: 'waiting' },
    { if: { flag: 'odile_met' }, node: 'again' },
    { node: 'intro' },
  ],
  nodes: {
    intro: {
      text: 'A woman of fifty-some in a good coat gone shabby has the corner table, with reading glasses on a chain and a glass of bitters she is not drinking. She looks at your boots, your pack, the way you stand, and has priced you before you sit. "You came in over the planks and you didn\'t look down. Either brave or from somewhere flat. Sit, my dear. I don\'t bite; I negotiate."',
      effects: [{ set: 'odile_met' }, { learn: 'odile_seen' }],
      passives: [
        { attr: 'senses', dc: 7, text: 'Her left hand is chrome: an old, beautiful piece, every joint visible, that she uses to turn the glass the way other people use a breath.', effects: [{ learn: 'odile_hand' }] },
        { skill: 'barter', dc: 40, text: 'Three rounds on the table, none paid for, and the barkeep has not pressed her once. Somebody pays her tab and it is not her.', effects: [{ learn: 'odile_tab' }] },
      ],
      options: [
        { id: 'odile.who', text: 'Who are you?', next: 'who', once: true },
        { id: 'odile.exchange', text: 'What does the Exchange sell?', next: 'exchange', once: true },
        { id: 'odile.map', text: '(Show her the map.)', if: { item: 'k_map' }, next: 'map', once: true },
        { id: 'odile.packet', text: '(Show her the packet, sealed.) What is this?', if: { item: 'k_packet' }, next: 'packet', once: true },
        { id: 'odile.paid', text: 'Who paid for the riders who shot a man at Tollhouse 9?', if: { quest: 'q_a2_ninebridge' }, next: 'paid', once: true },
        { id: 'odile.join', text: 'Come with me. Unwind your trade on the road.', if: { flag: 'odile_offer' }, next: 'join' },
        bye,
      ],
    },
    again: {
      text: [{ if: { flag: 'odile_offer' }, text: '"My dear." She turns the glass. "The offer stands. Offers are the only things I keep."' }, { text: '"Back. Sit. The bitters are terrible; that\'s why they\'re free."' }],
      again: 'She turns the glass a quarter-turn with the chrome hand, and waits for the rest of it.',
      options: [
        { id: 'odile.who.again', text: 'Who are you?', if: { not: { seen: 'odile.who' } }, next: 'who' },
        { id: 'odile.exchange.again', text: 'What does the Exchange sell?', if: { not: { seen: 'odile.exchange' } }, next: 'exchange' },
        { id: 'odile.map.again', once: true, text: '(Show her the map.)', if: { all: [{ item: 'k_map' }, { not: { seen: 'odile.map' } }] }, next: 'map' },
        { id: 'odile.packet.again', once: true, text: '(Show her the packet, sealed.)', if: { all: [{ item: 'k_packet' }, { not: { seen: 'odile.packet' } }] }, next: 'packet' },
        { id: 'odile.paid.again', text: 'Who paid for the riders at Tollhouse 9?', if: { all: [{ quest: 'q_a2_ninebridge' }, { not: { seen: 'odile.paid' } }] }, next: 'paid' },
        { id: 'odile.join.again', text: 'Come with me.', if: { flag: 'odile_offer' }, next: 'join' },
        bye,
      ],
    },
    who: {
      text: '"Odile Marchetti. I was the Exchange, before there was a hall to put it in — I wrote the first sheet the guild ever sold, on this bridge, on a crate, and the girl who held the ink is the Grand Factor now." She does not sound bitter; she sounds like someone quoting a contract. "I left. One leaves. There is a trade I made that I would like to unwind, and one cannot unwind a trade from inside the house that holds it."',
      interject: [{ companion: WREN, text: '"The first sheet," Wren says. She hasn\'t sat down, and doesn\'t. "So you\'re where it starts." Odile inclines her head as if she has been paid a compliment, which Wren did not mean.' }],
      effects: [{ learn: 'odile_history' }],
      options: [{ text: 'What trade?', next: 'trade' }, { text: 'Go on.', exit: true }],
    },
    trade: { text: '"I shorted a town." She says it plainly. "Bet that it would fail, by a date, and sold the bet. The town is called Shale, and the counterparty is — well. The counterparty is the reason I drink here and not there." She finishes the bitters at last. "You\'ve a Sallow look. Is it still there? Shale?"', interject: [{ companion: ILYA, text: '"Shale," Ilya says. He looks at her the way he looks down a range. "You bet against it." "I did," she says. "Right," says Ilya, and goes on looking.' }], effects: [{ learn: 'odile_short' }, { set: 'odile_offer' }], options: [{ text: 'It\'s still there.', next: 'shale_yes' }, { text: 'For now.', next: 'shale_yes' }] },
    shale_yes: { text: '"Good." Something in her unclenches by one notch. "Then the trade is still open, and I am still wrong, and that is the best news I have had in a year. Take me with you, my dear, when you go on. I\'ll pay my way. I know what the paper means, and I know the hand on most of it, and I have one chrome hand that has never lost at Dust."', options: [{ id: 'odile.join.now', text: 'Come with me.', next: 'join' }, { text: 'I\'ll think about it.', exit: true }] },
    exchange: {
      text: '"Futures." She taps the table with the chrome finger. "Sealed sheets: a place, a date, a thing that happens. Bought from somebody who knows; sold to somebody who wants to be on the right side of it when it does. The seal is the product — open it and it\'s only news." She watches you work that out. "Yes. Somebody knows. No, I won\'t say who, at this table, for free."',
      effects: [{ learn: 'nb_futures' }, { lead: 'l_futures' }],
      options: [{ text: 'Who knows?', next: 'who_knows' }, { text: 'Go on.', exit: true }],
    },
    who_knows: { text: '"The city." She says it the way the Sallow says *rain*. "Its machine keeps books on everyone it has ever seen the face of, and it writes down what they\'ll do, and some of what it writes leaks out through the guild, for a price, in sealed sheets. The outriders who shot your man were protecting the trade. Everyone on this deck is." She turns the glass. "That\'s free. Everything after this costs."', effects: [{ learn: 'nb_city_source' }, { learn: 'nb_paid_hint' }], options: [bye] },
    map: {
      text: 'She puts the glasses on and does not touch the cloth. For a long time she reads the blocks beside the pins the way other people read faces. "Oh, my dear." Very quietly. "That\'s ours. That\'s the Exchange\'s hand — the notation, I mean; I taught it to the girl who taught it to the clerks. Twelve lots." She takes the glasses off. "I can read every one of these. Two a night; more and the eyes go, and the eyes are the only thing I have that isn\'t borrowed."',
      effects: [{ learn: 'odile_knows_hand' }, { lead: 'l_odile_hand' }, { set: 'odile_offer' }, { xp: 60 }],
      options: [{ id: 'odile.map.price', text: 'Your price?', next: 'price' }, { id: 'odile.join.map', text: 'Come with me.', next: 'join' }],
    },
    price: { text: '"A seat at your fire, all the way. And when we reach the place that holds my trade, one hour of your time and no questions until it\'s done." She holds out the chrome hand. "That is the whole contract. I\'ve written longer ones for less."', options: [{ id: 'odile.join.price', text: '(Take her hand.) Come with me.', next: 'join' }, { text: 'I\'ll think about it.', exit: true }] },
    packet: {
      text: 'She weighs the packet in the chrome hand without touching the seal, turns it to the lamp, and sniffs the wax. "Water." She hands it back. "That\'s a schedule. A number and a date for a town\'s water — the seal\'s the floor\'s, the paper\'s the Precinct\'s, and the number is written in a hand that has never been thirsty. Somebody here buys a town\'s water by the measure, in advance." She looks at your Sallow boots. "Yours, I expect. Deliver it or don\'t. Opening it costs more than you have."',
      effects: [{ learn: 'packet_water' }, { lead: 'l_packet_water' }, { xp: 40 }],
      options: [bye],
    },
    paid: {
      text: [
        { if: { flag: 'odile_joined' }, text: '"The floor. The protection account, out of the Sarr ledger, by the floor\'s order — two riders, four days, *southbound traveller, confirmed*. I\'d swear to it, and I\'ve read the line." She looks at you steadily. "You wanted it from someone who was there. I wasn\'t. I was here, hearing it done."' },
        { if: { flag: 'odile_offer' }, text: '"You\'ll want it from the ledgers, in the hand that wrote it, and you\'ll want to be sure. I can tell you where it is written: the floor\'s protection account, the Sarr ledger, after the closing line for the week the Tollhouse paid two riders four days\' wage." She shrugs. "Or ask the Grand Factor. She\'ll sell it to you. She sells everything."' },
        { text: '"That costs, my dear, and I don\'t know you yet." She turns the glass. "Ask me again when you do."' },
      ],
      effects: [{ learn: 'nb_paid_hint' }],
      options: [{ id: 'odile.paid.sworn', text: 'I\'ll take your word.', if: { flag: 'odile_joined' }, effects: [...TRUTH('odile'), { approval: { companion: 'npc_nb_03', by: 5 } }], exit: true }, bye],
    },
    join: {
      text: 'She comes out from behind it, which she does well for someone who has been there for a year, puts the glasses in the coat, and leaves the glass. "Lazlo. The tab stays open; let her keep paying it." At the door she takes your arm with the hand that is not hers. "Two blocks a night, my dear. Any more and the eyes go."',
      effects: [{ join: 'npc_nb_03' }, { set: 'odile_joined' }, { give: 'k_odile_note' }, { approval: { companion: 'npc_nb_03', by: 10 } }, { decision: { id: 'odile_joined', text: 'Odile Marchetti, who was the Exchange once, left the Span with me to unwind a trade.' } }, { news: { tag: 'odile_left', text: 'the old trader with the tab left the Span with a stranger from the salt cut', valence: 0, size: 5, at: 'ninebridge' } }, { xp: 100 }],
      options: [{ text: '(Go.)', exit: true }],
    },
    waiting: { text: '"Well? Are we going, or shall I order?"', again: '"I\'ve ordered." She hasn\'t. "Well?"', options: [{ text: 'We\'re going.', effects: [{ join: 'npc_nb_03' }], exit: true }, { text: 'Wait here a while.', exit: true }] },
    party: {
      text: [{ if: { at: 'ninebridge' }, text: '"Don\'t let me near the floor. I\'ll start pricing things." She says it lightly. She is not joking.' }, { text: '"Weather\'s turning, my dear. I mean the money. I always mean the money."' }],
      options: [
        { id: 'odile.party.paid', text: 'Who paid for the riders at Tollhouse 9?', if: { all: [{ quest: 'q_a2_ninebridge' }, { not: { knows: 'nb_paid_truth' } }] }, next: 'paid' },
        { id: 'odile.party.trade', text: 'Tell me about the trade.', if: { not: { seen: 'odile.party.trade' } }, next: 'party_trade', once: true },
        { id: 'odile.party.wait', text: 'Wait here.', effects: [{ leave: 'npc_nb_03' }], exit: true },
        { text: 'Keep up.', exit: true },
      ],
    },
    party_trade: { text: '"Not here. At a fire, with the map out, and nobody\'s ledger within a day\'s walk." She looks up the road. "I\'ll read you two names a night. You\'ll wish I read slower."', options: [{ text: 'Keep up.', exit: true }] },
    camp: {
      text: [
        { if: { flag: 'odile_price' }, text: 'She has the glasses off and the fire at her back, and for once she is not reading anything. "Sit, my dear. Nothing tonight costs."' },
        { if: { all: [{ flag: 'odile_sheet_held' }, { not: { flag: 'odile_s2_done' } }, { approval: { companion: ODILE, lte: 14 } }] }, text: 'She has the sheet inside her coat and her hand flat on the coat, and she does not take it out while you are looking. "Sit. We\'ll talk about the weather. The ordinary kind."' },
        { if: { knows: 'odile_read_two' }, text: 'She has the glasses on and the fire at her back, so the light falls on the cloth and not in her eyes. "The next two, then. Or let me rest them."' },
        { text: 'She has the glasses on and your map weighted flat with a tin. "Two a night. Sit; this is slow, and I want you to see how it\'s done so that when I\'m gone you can do it badly yourself."' },
      ],
      again: 'She turns the chrome hand over in the firelight, the way she turns a glass at the Span, and waits for the next thing.',
      options: [
        { id: 'odile.camp.read', text: '(Read two blocks with her.)', if: { all: [{ item: 'k_map' }, { not: { knows: 'odile_read_two' } }] }, next: 'read_two' },
        { id: 'odile.camp.more', text: '(Read on.)', if: { all: [{ knows: 'odile_read_two' }, { not: { seen: 'odile.camp.more' } }] }, next: 'read_more' },
        { id: 'odile.camp.trade', text: 'The trade. Tell me now.', if: { not: { knows: 'odile_trade_told' } }, next: 'camp_trade' },
        { id: 'odile.camp.hand', text: 'The back of the sheet. You haven\'t said a word about it.', if: { all: [{ flag: 'odile_sheet_held' }, { not: { flag: 'odile_s2_done' } }, OD_BAND(15)] }, next: 'hand' },
        // (what is wanting is her opinion of the player: she says so, and it can be mended)
        { id: 'odile.camp.hand.cold', text: 'The back of the sheet. You haven\'t said a word about it.', if: { all: [{ flag: 'odile_sheet_held' }, { not: { flag: 'odile_s2_done' } }, OD_SHORT(14)] }, next: 'account_short' },
        { id: 'odile.camp.city.cold', text: 'You\'ve read the city\'s paper now. What is the sheet for?', if: { all: [{ flag: 'odile_s2_done' }, { flag: 'a2_precinct_done' }, { not: { flag: 'odile_sheet' } }, OD_SHORT(19)] }, next: 'account_short' },
        { id: 'odile.camp.price.cold', text: 'You said once you had a price.', if: { all: [{ flag: 'odile_sheet' }, MD_LINE, { not: { flag: 'odile_price' } }, OD_SHORT(24)] }, next: 'price_short' },
        { id: 'odile.camp.city', text: 'You\'ve read the city\'s paper now. What is the sheet for?', if: { all: [{ flag: 'odile_s2_done' }, { flag: 'a2_precinct_done' }, { not: { flag: 'odile_sheet' } }, OD_BAND(20)] }, next: 'city' },
        { id: 'odile.camp.price', text: 'You said once you had a price.', if: { all: [{ flag: 'odile_sheet' }, MD_LINE, { not: { flag: 'odile_price' } }, OD_BAND(25)] }, next: 'her_price' },
        { id: 'odile.camp.shale.sold', text: 'Shale. You asked at the Span whether it was still there.', if: { all: [{ flag: 'dw_sold' }, { not: { flag: 'odile_shale_done' } }] }, next: 'shale_sold' },
        { id: 'odile.camp.shale.drinks', text: 'Shale. You asked at the Span whether it was still there.', if: { all: [{ any: [{ flag: 'dw_restored' }, { flag: 'dw_freed' }] }, { not: { flag: 'odile_shale_done' } }] }, next: 'shale_drinks' },
        { id: 'odile.camp.shale.kept', text: 'Shale. You asked at the Span whether it was still there.', if: { all: [{ flag: 'dw_kept' }, { not: { flag: 'odile_shale_done' } }] }, next: 'shale_kept' },
        { id: 'odile.camp.sarr', text: 'Imelda Sarr. Tell me about her.', if: { all: [{ flag: 'nb_sarr_met' }, { not: { flag: 'odile_sarr_done' } }] }, next: 'sarr' },
        { id: 'odile.camp.chrome', text: 'The hand. Where did it come from?', if: { not: { flag: 'odile_chrome_done' } }, next: 'chrome' },
        { id: 'odile.camp.bridge', text: 'What was Ninebridge before the Exchange?', if: { not: { flag: 'odile_bridge_done' } }, next: 'bridge' },
        { id: 'odile.camp.farms', text: 'Openfield. What did you make of it?', if: { all: [{ flag: 'of_mason_met' }, { not: { flag: 'odile_farms_done' } }] }, next: 'farms' },
        { id: 'odile.camp.close', text: '(Sit closer.) We\'d make a good trade, you and I.', if: { all: [{ flag: 'odile_s2_done' }, OD_BAND(30), { not: { flag: 'odile_close_done' } }] }, next: 'close' },
        { text: 'Rest your eyes.', exit: true },
      ],
    },
    read_two: {
      text: 'She reads the way a surveyor walks: the first block, the second, back to the road. "The second lot: KESSLER, the overpass, day forty-five — *by Kade\'s hand*. The third: VEY, ADA, Shale, four months — *resigns; a company town*." She takes the glasses off and presses the bridge of her nose. "That\'s two. Your sheriff and your raider. Both written on the same cloth as your deputy." She folds the map for you. "The eyes go. Tomorrow."',
      again: 'The map folded on her knee, two blocks read. "The eyes go," she says again.',
      effects: [{ learn: 'name2_decoded' }, { learn: 'name3_decoded' }, { lead: 'l_broadcast_kessler' }, { lead: 'l_name_vey' }, { learn: 'odile_read_two' }, { xp: 80 }, { time: 60 }, { decision: { id: 'odile_read_names', text: 'Odile read the second and third names on the stranger\'s map by firelight.' } }],
      options: [{ text: '(Fold it.)', exit: true }],
    },
    read_more: { text: '"The next blocks are further on: names from the farms and the city, and I\'d rather read them with the places under our feet; the notation leans on the place." She closes the glasses. "Get us along, my dear. I\'ll read as we go."', again: '"Along," she says again, and keeps the glasses folded.', options: [{ text: 'On, then.', exit: true }] },

    // Stage 1 (she has joined): the trade, told once, and her line opened.
    account_short: {
      text: 'The paper goes back inside her coat. "I keep an account of you, my dear. I keep one of everybody; it\'s the only hobby I have." She turns a page of something else. "You\'re a little short on it. I would like to see how you deal with one or two more people, before I show you what I\'m afraid of. Ask me again."',
      again: '"Still a little short," says Odile, not unkindly.',
      options: [{ text: 'Rest your eyes.', exit: true }],
    },
    price_short: {
      text: '"I have." She takes her glasses off to look at you. "One quotes to customers one expects to see again. You and I have not agreed about much lately, have we? Let that improve, and ask me."',
      again: '"Let it improve," says Odile, from behind the glasses.',
      options: [{ text: 'Rest your eyes.', exit: true }],
    },
    camp_trade: {
      text: '"I shorted Shale." She takes the glasses off to say it, which is how you know it costs. "Wrote a sheet that says the town fails by a date — its water, its debts, its roofs — and sold it to the floor, who bought it for a client and never told me who. A sheet like that is a deed to a ruin, my dear. Whoever holds it gets the town at a dead town\'s price, the day the date comes round."',
      again: 'She has the glasses folded in the chrome hand. "Shale," she says again, as if you might have misheard the price.',
      effects: [{ learn: 'odile_trade_told' }, { approval: { companion: ODILE, by: 5 } }],
      options: [
        { id: 'odile.trade.why', text: 'Why bet against a town?', next: 'trade_why' },
        { id: 'odile.trade.want', text: 'What do you want with the sheet now?', next: 'trade_want' },
      ],
    },
    trade_why: {
      text: '"Because I had read its water." She says it plainly. "Every spring the pumps at Dry Wells gave Shale a little less, on a schedule nobody in Shale could see, and I could see it, and a town that drinks a little less every spring fails on a date you can write down. So I wrote it down." She looks at the fire. "I was right about the water. I should very much like to have been wrong about the town."',
      again: '"Right about the water," she says. "I keep saying it, as if it were a defence."',
      options: [{ id: 'odile.trade.why.want', text: 'And now? What do you want with it?', next: 'trade_want' }],
    },
    trade_want: {
      text: '"The date hasn\'t come. The sheet is still open — in the paper room behind Imelda\'s office, in a pigeonhole under S, where I filed it myself." She holds out the chrome hand, palm up, empty. "I want it in this. Then I\'ll know who bought a town I said would die, and I\'ll decide what a sheet like that is for."',
      again: 'The chrome hand, palm up, still empty.',
      effects: [{ set: 'odile_quest' }, ...ODILE_JOURNAL],
      options: [
        { id: 'odile.trade.yes', text: 'We\'ll get it.', effects: [{ approval: { companion: ODILE, by: 5 } }], next: 'trade_yes' },
        { id: 'odile.trade.challenge', text: 'You bet on a town going dry. Why should I help you get it back?', next: 'trade_challenge' },
        { id: 'odile.trade.cut', text: 'What\'s in it for me?', effects: [{ approval: { companion: ODILE, by: 2 } }], next: 'trade_cut' },
      ],
    },
    trade_yes: { text: '"Good." She folds the glasses. "Imelda will want something for it. She always does, and she\'ll want it from you, not me, because she knows my credit. Ninebridge, then, when the road takes us past. I\'ll be the one not looking at the floor."', again: '"Ninebridge," she says. "When the road takes us past."', options: [{ text: 'Rest your eyes.', exit: true }] },
    trade_challenge: {
      text: '"Because I\'m asking you, and not the floor." She does not look away. "That is the whole of my credit, my dear. Spend it or don\'t."',
      again: '"Spend it or don\'t," she says again, and waits.',
      options: [
        { id: 'odile.trade.spend', text: 'All right. We\'ll get it.', effects: [{ approval: { companion: ODILE, by: 5 } }], exit: true },
        { text: 'We\'ll see.', exit: true },
      ],
    },
    trade_cut: { text: '"There it is." She is delighted. "Two names a night, a woman who knows where the floor keeps its knives, and my good opinion, which is not for sale and is therefore the only thing I own outright. Fairly priced."', again: '"Fairly priced," she says, pleased with it.', options: [{ text: 'Rest your eyes.', exit: true }] },

    // Stage 2 (the sheet is out of the paper room): who bought it, and the line she says once.
    hand: {
      text: 'She has the sheet out on her knee with the back turned up to the fire, where the light can get at the buyer\'s line. "Every water schedule the floor ever sold was written in that hand. I sold dozens, and never once asked who wrote them, because the floor only asks who buys." She smooths it flat with the chrome thumb. "Now I know who bought Shale\'s failure. The same thing that sets Shale\'s water."',
      again: 'The sheet on her knee, back side up. The hand that is not a hand.',
      effects: [{ set: 'odile_s2_done' }, { learn: 'odile_counterparty' }],
      options: [
        { id: 'odile.hand.bet', text: 'Then it was never a bet.', next: 'hand_order' },
        { id: 'odile.hand.knew', text: 'Did you know, when you wrote it?', next: 'hand_knew' },
      ],
    },
    hand_order: {
      text: '"No. It was an order, written up as a bet so the floor could sell the paper, and I took the fee for writing it." She does not look at you. "I was right about Shale, my dear, because the buyer could make me right. That is the thing I have been afraid of for twenty years without letting it have a name."',
      again: '"Because the buyer could make me right," she says, quieter.',
      options: [{ id: 'odile.hand.order.on', text: '(Let her finish.)', next: 'hand_wells' }],
    },
    hand_knew: {
      text: '"No." Then, because she has decided to stop lying and is still bad at it: "I knew enough not to ask. That\'s a trade too. It\'s the oldest one on the floor."',
      again: '"Enough not to ask," she says again.',
      options: [{ id: 'odile.hand.knew.on', text: '(Let her finish.)', next: 'hand_wells' }],
    },
    hand_wells: {
      text: [
        { if: { knows: 'packet_water' }, text: '"There\'s one line more, and I\'ll say it once." The chrome hand is still. "The year I left the floor, I sold Imelda the Dry Wells schedule: every spring\'s number, worked out from the pumps. My going-away present. The packet you carried — 0.62 — was my arithmetic first, in somebody else\'s hand."' },
        { text: '"There\'s one line more, and I\'ll say it once." The chrome hand is still. "The year I left the floor, I sold Imelda the Dry Wells schedule: every spring\'s number, worked out from the pumps. My going-away present. Every water sheet the floor has sold since is my arithmetic in somebody else\'s hand."' },
      ],
      again: 'She has said it once. She does not say it again.',
      effects: [{ learn: 'odile_sold_schedule' }],
      options: [
        { id: 'odile.wells.cost', text: 'It was a cost. Shale paid it.', effects: [{ approval: { companion: ODILE, by: 5 } }], next: 'wells_cost' },
        { id: 'odile.wells.comfort', text: 'You couldn\'t have known what they\'d do with it.', effects: [{ approval: { companion: ODILE, by: -5 } }], next: 'wells_comfort' },
        { id: 'odile.wells.use', text: 'Then you know where the floor\'s water paper is weak. That\'s worth something.', effects: [{ set: 'odile_s2_use' }], next: 'wells_use' },
      ],
    },
    wells_cost: { text: '"Yes." She lets out a breath she has been holding since the Span. "Say it like that, my dear. Nobody ever has. They either hang you for it or tell you it wasn\'t your fault, and both are cheaper than the truth."', again: '"Like that," she says. "Nobody ever has."', options: [{ text: 'Rest your eyes.', exit: true }] },
    wells_comfort: { text: '"I could. I priced it." Quite gently. "Don\'t sell me comfort at that rate. I know what it\'s worth, and it isn\'t worth you."', again: '"I priced it," she says again, gently.', options: [{ text: 'Rest your eyes.', exit: true }] },
    wells_use: { text: 'She laughs, short and real. "You\'d make a factor, if you had the patience. Yes. I know where every one of those sheets is weak." A beat. "I\'ll want to be asked nicely."', again: '"Nicely," she says, still amused.', options: [{ text: 'Rest your eyes.', exit: true }] },

    // Stage 3 (inside Meridian's Wall): what the sheet is for, now she has seen whose paper it is.
    city: {
      text: '"I read the gate today. Every form, every notice, the lens\'s little card: all of it in that hand." She has the sheet on her knee. "I came all this way to tear this up. Now that I\'ve seen whose desk it would be torn in front of, I can\'t tell whether tearing it is unwinding a trade or burning a witness."',
      again: 'The sheet on her knee. She is waiting for you to say which.',
      effects: [{ set: 'odile_s3_seen' }],
      options: [
        { id: 'odile.city.tear', text: 'Tear it. You came all this way to unwind it.', next: 'city_tear' },
        { id: 'odile.city.keep', text: 'Keep it. It\'s the only proof of who bought Shale.', next: 'city_keep' },
        { id: 'odile.city.give', text: 'Give it to me. I\'ll carry it where it\'s needed.', if: OD_BAND(35), next: 'city_give' },
        { id: 'odile.city.give.low', text: 'Give it to me. I\'ll carry it where it\'s needed.', if: { approval: { companion: ODILE, lte: 34 } }, next: 'city_not_yet' },
        { id: 'odile.city.nine', text: 'The assessor keeps a second ledger the city doesn\'t read. Put it in that.', if: { knows: 'nine_two_ledgers' }, next: 'city_nine' },
      ],
    },
    city_tear: {
      text: 'She looks at you for a long moment. Then she tears it across, once, and again, and feeds the pieces to the fire one at a time and watches each go. "Shale is nobody\'s ruin on paper tonight." What the pumps will do she does not say; pumps cannot read. "That is a cost, my dear. I\'ve wanted to pay it for twenty years."',
      again: 'Ash in the fire where the sheet was.',
      effects: [{ set: 'odile_sheet', value: 'torn' }, { approval: { companion: ODILE, by: 5 } }, { decision: { id: 'odile_sheet', text: 'Odile tore up her sheet on Shale by a fire in sight of Meridian.' } }],
      options: [{ text: 'Rest your eyes.', exit: true }],
    },
    city_keep: {
      text: '"Then I\'m still short a town." She folds it back inside her coat, against the lining, where she can feel it. "I\'ll carry it. I\'ve carried worse in this coat, and less honest."',
      again: 'The sheet back inside her coat, where she can feel it.',
      effects: [{ set: 'odile_sheet', value: 'kept' }, { approval: { companion: ODILE, by: 5 } }, { decision: { id: 'odile_sheet', text: 'Odile kept her sheet on Shale as proof of who bought it.' } }],
      options: [{ text: 'Rest your eyes.', exit: true }],
    },
    city_give: {
      text: 'She holds it out a long time before she lets go of it. "The only honest thing I ever wrote, and the name on it is mine." The chrome hand opens. "Don\'t lose it, and don\'t sell it, and if you must do one of those, my dear, lose it."',
      again: 'Her hand, empty now, on her knee.',
      effects: [{ set: 'odile_sheet', value: 'player' }, { approval: { companion: ODILE, by: 5 } }, { decision: { id: 'odile_sheet', text: 'Odile gave me her sheet on Shale to carry.' } }],
      options: [{ text: 'Rest your eyes.', exit: true }],
    },
    city_not_yet: {
      text: '"No." Kindly. "Not yet. I don\'t lend the only honest thing I ever wrote to anyone I\'ve known less than a season." She waits. "Tear it or keep it. Which?"',
      again: '"Tear it or keep it," she says again.',
      options: [
        { id: 'odile.city.tear2', text: 'Tear it.', next: 'city_tear' },
        { id: 'odile.city.keep2', text: 'Keep it.', next: 'city_keep' },
      ],
    },
    city_nine: {
      text: '"Litigate." She smiles at the fire. "Of course. It\'s what I\'ve always done instead of paying." But she does not say no. "A sheet in a book the city doesn\'t read is a sheet nobody can sell." She folds it away for the assessor.',
      again: 'The sheet folded away, for the assessor\'s other book.',
      effects: [{ set: 'odile_sheet', value: 'nine' }, { decision: { id: 'odile_sheet', text: 'Odile set her sheet on Shale aside for Assessor Nine\'s second ledger.' } }],
      options: [{ text: 'Rest your eyes.', exit: true }],
    },

    // Stage 4 (one of the city's own lines has run its course): her price for what comes.
    her_price: {
      text: '"The guild buys Openfield\'s harvest before it\'s grown. The city buys Shale\'s failure. Somebody in the Crown sells the Committee\'s forecasts by the season." She counts them off on the chrome fingers. "When the floor and the farms come to blows — and they will, my dear; it\'s on a sheet somewhere — I\'d like to be standing where you stand. For a price."',
      again: 'The chrome fingers, three of them folded down. She is waiting to be asked.',
      options: [{ id: 'odile.price.name', text: 'Name it.', next: 'price_name' }],
    },
    price_name: {
      text: '"Imelda walks out of it alive." She does not dress it up. "She paid the riders who shot your stranger. She held my ink the night I wrote the first sheet. Both are true, and I would like her alive to be ashamed of the first." A beat. "That\'s all. Nothing for me."',
      again: '"Alive," she says again. "That\'s all."',
      options: [
        { id: 'odile.price.yes', text: 'If I can help it, she lives.', effects: [{ set: 'odile_price', value: 'sarr' }, { approval: { companion: ODILE, by: 10 } }, { decision: { id: 'odile_price', text: 'I told Odile that, if I could help it, Imelda Sarr would live.' } }], next: 'price_yes' },
        { id: 'odile.price.never', text: 'I won\'t price a life in advance. Not hers, not anyone\'s.', effects: [{ set: 'odile_price', value: 'none' }, { approval: { companion: ODILE, by: 5 } }], next: 'price_never' },
        { id: 'odile.price.no', text: 'She bought a man\'s death. I\'ll promise her nothing.', effects: [{ set: 'odile_price', value: 'refused' }, { approval: { companion: ODILE, by: -5 } }], next: 'price_no' },
      ],
    },
    price_yes: {
      text: 'She nods once, a trader closing. Then, because nothing tonight costs, she tells you about Ninebridge with nine spans — the market on the ninth, the lamps along the rail, the night she was born on the deck between two bales of salt — and this time you let her finish, and it takes an hour, and she does not apologise for it. "There," she says at the end. "Now somebody else has it."',
      again: 'The fire, and the nine spans she put in it for you.',
      options: [{ text: 'Rest your eyes.', exit: true }],
    },
    price_never: { text: '"Then you\'re better than me, my dear, and worse at business." She looks pleased. "I\'ll stand where you stand anyway. Call it credit."', again: '"Credit," she says, and seems to like the word tonight.', options: [{ text: 'Rest your eyes.', exit: true }] },
    price_no: { text: '"Fair." She doesn\'t argue. "I taught her that too: a promise is a sheet, and you don\'t write one you can\'t cover." She turns the chrome hand over. "I\'ll stand where you stand. I\'ll just stand a little in front of her."', again: '"A little in front of her," she says again.', options: [{ text: 'Rest your eyes.', exit: true }] },

    // Lighter talk at the fire: places, people, the hand, the bridge.
    shale_sold: {
      text: '"Sold." She has heard; the Span hears everything. "Its water, by the measure, to the guild. To the people who hold my paper, my dear, and it was your hand on the console." She does not raise her voice. "My sheet is worth a great deal more tonight. I\'d congratulate you, but I\'ve been on that end of a deal and it doesn\'t want congratulating."',
      again: '"Sold," she says again, without heat.',
      effects: [{ set: 'odile_shale_done' }, { approval: { companion: ODILE, by: -10 } }],
      options: [{ id: 'odile.shale.sold.on', text: '(Let it sit.)', next: 'camp' }],
    },
    shale_drinks: {
      text: '"Drinking the full measure." Something in her face unclenches by a notch, the way it did at the Span. "Ahead of the sheet. Every spring it drinks like that, my paper on it is worth a little less." She lifts a glass she hasn\'t got. "That is the best trade anybody has made on my behalf in twenty years, and I didn\'t even have to be there."',
      again: '"The full measure," she says, and almost smiles.',
      effects: [{ set: 'odile_shale_done' }, { approval: { companion: ODILE, by: 10 } }],
      options: [{ id: 'odile.shale.drinks.on', text: '(Go on.)', next: 'camp' }],
    },
    shale_kept: {
      text: '"At 0.62. As written." She nods slowly. "You stood at the console and left it as you found it. I\'d like to say I don\'t understand that, but I made my living off people who did exactly that."',
      again: '"As written," she says again.',
      effects: [{ set: 'odile_shale_done' }],
      options: [{ id: 'odile.shale.kept.on', text: '(Go on.)', next: 'camp' }],
    },
    sarr: {
      text: '"Imelda held the ink the night I wrote the first sheet, on a crate on this bridge, with both our coats over it to keep the wind off. Clever, and frightened of nothing, and she wanted to know why the market was kinder than a plan." Odile turns the hand over. "I told her: because you can bargain with it. She learned it better than I did. Now she is the market, and nobody bargains with her at all."',
      again: '"Nobody bargains with her," she says again.',
      effects: [{ set: 'odile_sarr_done' }],
      options: [{ id: 'odile.sarr.on', text: '(Go on.)', next: 'camp' }],
    },
    chrome: {
      text: '"Gyro work, from before the Burn. A Mender in the Teeth rebuilt it, and he\'s dead now." She flexes it; every joint shows, the way it was meant to. "I lost the one I was born with at a Dust table on the bridge, when it had eight spans and I had more nerve than sense. I bet it." She turns it to the fire. "I bought this out of the next night\'s winnings. Everything is borrowed, my dear. Some of it you get to keep."',
      again: 'She flexes the chrome hand, and every joint shows.',
      effects: [{ set: 'odile_chrome_done' }],
      options: [{ id: 'odile.chrome.on', text: '(Go on.)', next: 'camp' }],
    },
    bridge: {
      text: '"Oh — before the Exchange. When the bridge still had all nine spans and the ninth had the market on it, salt and fish and rope, and lamps along the rail at night so the carters could see where the edge was, and the family who sold eels in vinegar — terrible, wonderful — and the bell they rang for the tide, though there\'d been no tide in forty years, because somebody\'s grandmother always had — " She stops. "I\'m doing it."',
      again: 'She has stopped herself, and is waiting to see if you\'ll let her start again.',
      effects: [{ set: 'odile_bridge_done' }],
      options: [
        { id: 'odile.bridge.on', text: '(Let her go on.)', effects: [{ approval: { companion: ODILE, by: 3 } }], next: 'bridge_on' },
        { id: 'odile.bridge.stop', text: 'You\'re doing it.', next: 'bridge_stop' },
      ],
    },
    bridge_on: { text: 'She does. It takes the rest of the fire. The ninth span fell in her ninth year, at night, with the market on it; she remembers the bell going down. "And after that there was nothing left on the bridge to sell," she says at last, "so we sold what hadn\'t happened yet." She does not say anything for a while.', again: 'The bell going down, at night, with the market on it. She has finished.', options: [{ id: 'odile.bridge.on.on', text: '(Go on.)', next: 'camp' }] },
    bridge_stop: { text: 'She laughs. "I am. Lazlo used to charge me a Toll a story. He did very well out of it."', again: '"A Toll a story," she says, still amused.', options: [{ id: 'odile.bridge.stop.on', text: '(Go on.)', next: 'camp' }] },
    farms: {
      text: '"Mason keeps no books, he says." She smiles. "Every farmer keeps books, my dear; he keeps his in his head, where the guild can\'t buy them. I\'ve never admired anything more, and I couldn\'t afford to do it myself for a week."',
      again: '"In his head," she says, admiring it again.',
      effects: [{ set: 'odile_farms_done' }],
      options: [{ id: 'odile.farms.on', text: '(Go on.)', next: 'camp' }],
    },
    close: {
      text: '"Oh, my dear." She is not offended; she is delighted, and then kind. "I\'m fifty-five, I\'ve read your contract, and you\'d be the one paying. Sit there and be my friend. It\'s the better rate, and I don\'t offer it often." She pats your hand with the one that is hers.',
      again: 'She pats your hand again, with the one that is hers.',
      effects: [{ set: 'odile_close_done' }],
      options: [{ id: 'odile.close.on', text: '(Stay where you are.)', next: 'camp' }],
    },

    // Leaving and coming back: below the floor she settles up; once, a closed tab brings her back.
    floor: {
      text: '"My dear." She has her coat buttoned, which she never does. "I keep a tab on everyone. It\'s a habit. Yours has run past what I can carry." She doesn\'t make a speech of it. "I\'m going back to the Span. If you ever want me, you know where the bitters are terrible."',
      again: 'Her coat buttoned. She is already going.',
      effects: [{ leave: ODILE }, { set: 'odile_left' }, { decision: { id: 'odile_left', text: 'Odile went back to the Span: my tab with her had run past what she would carry.' } }],
      options: [{ text: '(Let her go.)', exit: true }],
    },
    floor_final: {
      text: '"Twice." She buttons the coat. "I don\'t extend credit twice, my dear. Nobody on this bridge would, and they\'re right." She goes, and that is the last of it.',
      again: 'She is gone down the road with her coat buttoned.',
      effects: [{ leave: ODILE }, { set: 'odile_gone' }, { decision: { id: 'odile_gone', text: 'Odile left me a second time, and did not offer a third.' } }],
      options: [{ text: '(Let her go.)', exit: true }],
    },
    left: {
      text: '"Sit, if you\'re paying." She has her glass, and her tab, and the look of a woman who has been right about something and isn\'t enjoying it.',
      again: 'She turns the glass a quarter-turn and does not ask what you want.',
      options: [
        { id: 'odile.left.tab', text: '(Close her tab with Lazlo, out of your own pocket. 60 Tolls) Come back.', if: { item: 'tolls', count: 60 }, check: { skill: 'speech', dc: 45, mods: [{ if: { flag: 'odile_s2_done' }, dc: -10, why: 'she told you the worst of it, and you stayed' }] }, effects: [{ take: 'tolls', count: 60 }, { join: ODILE }, { set: 'odile_won_back' }, { set: 'odile_left', value: false }, { approval: { companion: ODILE, by: 40 } }], next: 'left_back', fail: 'left_no' },
        { text: 'Another time.', exit: true },
      ],
    },
    left_back: { text: '"Imelda has paid that for years." She watches Lazlo strike it out. "You\'ve just bought my debt off the Grand Factor, my dear. That\'s either a kindness or a very good trade." She stands. "Two names a night. Let\'s go."', again: '"Let\'s go," she says, already standing.', options: [{ text: '(Go.)', exit: true }] },
    left_no: { text: '"That\'s money." She doesn\'t touch it. "I\'ve never been short of people paying for me. Come back when it isn\'t only money."', again: '"Only money," she says again, and turns the glass.', options: [{ text: 'Another time.', exit: true }] },
    gone: { text: '"No, my dear." She does not look up from the glass. "Some trades don\'t unwind."', again: 'She does not look up from the glass.', options: [{ text: '(Leave her.)', exit: true }] },
    ...ODILE_PRICE_NODES,
  },
};

// ---------------------------------------------------------------- the Exchange

export const d_nb_floor_door: DialogueDef = {
  id: 'd_nb_floor_door', owner: 'npc_nb_g2',
  // (getting onto the floor pays once: after a catch at the ledgers, the way back in is the same check without the XP)
  start: [{ if: { flag: 'nb_fight' }, node: 'fight' }, { if: NIGHT, node: 'night' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: 'A guard in guild grey fills the hall door with a carbine held the easy way. "Floor\'s for ticket-holders and couriers. Day ticket\'s fifteen if you\'ve business and no paper."',
      again: '"Fifteen," the guard says, not moving out of the door. "Or paper."',
      options: [
        { id: 'floor.ticket', text: '(Show the guild ticket.)', if: { member: 'tollmen' }, effects: [{ set: 'nb_floor_ok' }], next: 'in' },
        { id: 'floor.packet', text: '(Show the sealed packet.) Courier, for the Grand Factor.', if: { item: 'k_packet' }, effects: [{ set: 'nb_floor_ok' }, { set: 'nb_office_ok' }], next: 'courier' },
        { id: 'floor.pay', text: '(Pay. 15 Tolls)', if: { item: 'tolls', count: 15 }, effects: [{ take: 'tolls', count: 15 }, { set: 'nb_floor_ok' }], next: 'in' },
        { id: 'floor.odile', text: 'Odile Marchetti sent me.', if: { all: [{ knows: 'odile_history' }, { not: { flag: 'nb_floor_entered' } }] }, check: { skill: 'speech', dc: 30 }, next: 'odile_ok', fail: 'odile_no' },
        { id: 'floor.odile.again', text: 'Odile Marchetti sent me.', if: { all: [{ knows: 'odile_history' }, { flag: 'nb_floor_entered' }] }, check: { skill: 'speech', dc: 30 }, next: 'odile_back', fail: 'odile_no' },
        { id: 'floor.talk', text: 'I\'m expected.', if: { not: { flag: 'nb_floor_entered' } }, check: { skill: 'speech', dc: 40, mods: [{ if: { knows: 'nb_news_heard' }, dc: -10, why: 'you know the Grand Factor is waiting on a packet from the Sallow' }] }, next: 'talk_ok', fail: 'talk_no' },
        { id: 'floor.talk.again', text: 'I\'m expected.', if: { flag: 'nb_floor_entered' }, check: { skill: 'speech', dc: 40, mods: [{ if: { knows: 'nb_news_heard' }, dc: -10, why: 'you know the Grand Factor is waiting on a packet from the Sallow' }] }, next: 'talk_back', fail: 'talk_no' },
        { id: 'floor.seller', text: 'I haven\'t got fifteen. What do you do with people who\'ve come to sell?', if: SELL_ASK, next: 'seller' },
        { text: 'Another time.', exit: true },
      ],
    },
    seller: {
      text: '"Sellers go in free." He looks at your hands for the goods, and at your pack, and then, when you don\'t reach for either, at your face. "Oh. That sort." He hooks the door open with his boot. "They pay by the town. I\'ll walk you to the desk, and I\'ll walk you back, and you don\'t wander in between."',
      again: '"That sort," the guard says, and hooks the door open with his boot.',
      options: [{ id: 'floor.seller.in', text: '(Go with him.)', next: 'desk' }, { text: '(Stay outside.)', exit: true }],
    },
    ...SELL_NODES,
    night: {
      text: 'The night guard at the hall door is asleep on his feet, the way guards learn to be, carbine hooked in an elbow. The door behind him is on a latch.',
      again: 'The night guard, still asleep on his feet. The latch, still a latch.',
      options: [
        { id: 'floor.sneak', text: '(Slip past him.)', if: { not: { flag: 'nb_floor_entered' } }, check: { skill: 'stealth', dc: 40 }, effects: [], next: 'sneak_ok', fail: 'sneak_no' },
        { id: 'floor.sneak.again', text: '(Slip past him.)', if: { flag: 'nb_floor_entered' }, check: { skill: 'stealth', dc: 40 }, next: 'sneak_back', fail: 'sneak_no' },
        { id: 'floor.n.ticket', text: '(Wake him. Show the ticket.)', if: { member: 'tollmen' }, effects: [{ set: 'nb_floor_ok' }], next: 'in' },
        { text: 'Another time.', exit: true },
      ],
    },
    sneak_ok: { text: 'The latch lifts on a breath and you are in the dark of the hall with the board humming to itself and the clerk asleep over her ledgers.', effects: [{ set: 'nb_floor_ok' }, { set: 'nb_floor_entered' }, { set: 'nb_floor_sneaked' }, { xp: 40 }], options: [{ text: '(In.)', exit: true }] },
    sneak_back: { text: 'The latch lifts on a breath, the same as before, and the hall is dark and humming.', effects: [{ set: 'nb_floor_ok' }, { set: 'nb_floor_sneaked' }], options: [{ text: '(In.)', exit: true }] },
    sneak_no: { text: 'The latch clicks. The guard\'s eyes open without the rest of him moving. "Fifteen. Daylight." The carbine is pointed at the deck, which is a courtesy.', effects: [{ rep: { faction: 'tollmen', respect: -3 } }], options: [{ text: 'Daylight.', exit: true }] },
    courier: { text: 'He checks the seal against a card and steps aside so fast you feel the draught. "Office is at the east end. She\'s been asking."', effects: [{ set: 'nb_floor_entered' }], options: [{ text: '(In.)', exit: true }] },
    odile_ok: { text: 'The name does something to his face. "Her." He steps aside. "She still drinks here? Tell her the tab\'s — never mind. In."', effects: [{ set: 'nb_floor_ok' }, { set: 'nb_floor_entered' }, { xp: 30 }], options: [{ text: '(In.)', exit: true }] },
    odile_back: { text: '"Her again." He steps aside, slower than the first time. "In."', effects: [{ set: 'nb_floor_ok' }], options: [{ text: '(In.)', exit: true }] },
    odile_no: { text: '"Odile Marchetti sends everyone. Fifteen."', again: '"She still sends everyone," the guard says. "Still fifteen."', options: [{ text: 'Fifteen, then.', next: 'intro' }] },
    talk_ok: { text: 'You say it the way the guild says things, and he decides that whoever is expecting you outranks him. "In. Don\'t touch the board."', effects: [{ set: 'nb_floor_ok' }, { set: 'nb_floor_entered' }, { xp: 40 }], options: [{ text: '(In.)', exit: true }] },
    talk_back: { text: 'He looks at you a long moment, decides again, and steps aside. "In. Don\'t touch the board."', effects: [{ set: 'nb_floor_ok' }], options: [{ text: '(In.)', exit: true }] },
    talk_no: { text: '"Everyone\'s expected. Fifteen."', again: '"Still expected," the guard says. "Still fifteen."', options: [{ text: 'Fifteen, then.', next: 'intro' }] },
    in: { text: 'He steps aside. "Clerk\'s at the desk. Board\'s not for touching. Office at the east end is by appointment, and she makes them."', effects: [{ set: 'nb_floor_entered' }], options: [{ text: '(In.)', exit: true }] },
    fight: { text: 'Nothing.', again: 'The guard has the carbine up now, and the door shut behind him.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

/** The north door of the hall has a guard of its own: the same words, said by who stands there. */
export const d_nb_floor_door_n: DialogueDef = { ...d_nb_floor_door, id: 'd_nb_floor_door_n', owner: 'npc_nb_g4' };

export const d_nb_office_door: DialogueDef = {
  id: 'd_nb_office_door', owner: 'narrator',
  start: [{ if: { all: [SARR_ASLEEP, ROOM_ASK] }, node: 'night' }, { node: 'door' }],
  nodes: {
    night: {
      text: 'GRAND FACTOR, and no pen. Through the slot, the lamp turned low and the Grand Factor asleep upright in her chair with the pen still in her hand. The paper room is the door behind her. Odile looks at its latch the way she looks at a contract she drafted. "It sticks on the second notch," she breathes. "It always did."',
      again: 'The slot, the low lamp, the Grand Factor asleep upright. The latch behind her that sticks on the second notch.',
      options: [
        { id: 'office.night.in', text: '(Ease both latches, and go past her.)', check: { skill: 'stealth', dc: 45, mods: [{ if: OD_IN, dc: -10, why: 'Odile knows the latch and the boards that talk' }] }, effects: [{ set: 'odile_room_by', value: 'night' }, { xp: 40 }], next: 'odroom', fail: 'night_woke' },
        { text: '(Leave it.)', exit: true },
      ],
    },
    night_woke: {
      text: 'The second notch goes like a shot. "Odile." The Grand Factor has not opened her eyes. "By appointment." Then she opens them. "Come back in daylight, both of you, and we\'ll discuss what it costs to wake me."',
      again: 'The Grand Factor, awake in her chair, writing again as if she had never stopped.',
      effects: [{ rep: { faction: 'tollmen', respect: -4 } }, { memory: { npc: 'npc_nb_01', tag: 'woke_me', valence: -10, strength: 50 } }],
      options: [{ text: '(Go.)', exit: true }],
    },
    ...PAPER_ROOM,
    door: {
      text: 'A container door with GRAND FACTOR stencilled on it and a brass half-moon for a knocker. From inside, the sound of a pen.',
      again: 'GRAND FACTOR, and the brass half-moon, and the pen going on behind it.',
      options: [
        { id: 'office.packet', text: '(Knock.) Courier. A packet from Tollhouse 9.', if: { item: 'k_packet' }, effects: [{ set: 'nb_office_ok' }], next: 'open' },
        { id: 'office.ticket', text: '(Knock.) Ticket-holder, with business.', if: { member: 'tollmen' }, effects: [{ set: 'nb_office_ok' }], next: 'open' },
        { id: 'office.rook', text: '(Knock.) The clerk sent me up.', if: { flag: 'nb_rook_vouch' }, effects: [{ set: 'nb_office_ok' }], next: 'open' },
        { id: 'office.talk', text: '(Knock.) I\'ve something to sell that she\'ll want to buy.', check: { skill: 'speech', dc: 45, mods: [{ if: { knows: 'odile_history' }, dc: -10, why: 'you can drop a name she has not heard in years' }] }, next: 'talk_ok', fail: 'talk_no' },
        { id: 'office.pay', text: '(Knock, and put forty Tolls under the door.) An appointment, then. (40 Tolls)', if: { all: [{ seen: 'office.talk' }, { item: 'tolls', count: 40 }] }, showLocked: true, effects: [{ take: 'tolls', count: 40 }, { set: 'nb_office_ok' }], next: 'pay_ok' },
        { id: 'office.voice', text: '(Knock, and say it in the floor clerk\'s voice. Drift +3) A seller, Factor. I\'d hear this one.', if: { all: [VOICE, { flag: 'nb_rook_met' }] }, effects: [VOICE_USED, { set: 'nb_office_ok' }, { xp: 30 }], next: 'voice_ok' },
        { text: '(Leave it.)', exit: true },
      ],
    },
    open: { text: '"Come." The pen does not stop.', options: [{ text: '(In.)', exit: true }] },
    talk_ok: { text: 'A pause in the pen. "Everything is for sale. Come in and name it."', effects: [{ set: 'nb_office_ok' }, { xp: 30 }], options: [{ text: '(In.)', exit: true }] },
    voice_ok: { text: '"Would you, Amity." The pen does not stop. "Then send them in, and go back down; the board does not watch itself." Below, on the floor, the clerk is watching the board.', options: [{ text: '(In.)', exit: true }] },
    pay_ok: { text: 'The pen stops. The forty go away from the gap under the door, one at a time, as if somebody were counting them with a fingernail. "That is a price," says the voice. "Come."', options: [{ text: '(In.)', exit: true }] },
    talk_no: { text: '"Not at that price." The pen goes on. Down on the floor the clerk has looked up at the knocker. She looks at you, and at the door, and rubs her thumb over two inky fingers: on this span even a knock is a lot, and has a price.', options: [{ text: '(Leave it.)', exit: true }] },
  },
};

export const d_nb_clerk: DialogueDef = {
  id: 'd_nb_clerk', owner: 'npc_nb_06',
  start: [{ if: { flag: 'nb_fight' }, node: 'fight' }, { if: { flag: 'nb_rook_reported' }, node: 'reported' }, { if: { flag: 'nb_rook_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: 'The floor clerk has ink on three fingers and a face arranged for not being looked at. "Lots are on the board. Sealed sheets are by the lot number; the floor takes a tenth on resale. If you\'re selling a contract, I need the paper and a thumb. If you\'re buying, I need the sum first." She does not ask what you want. People on the floor say.',
      effects: [{ set: 'nb_rook_met' }],
      passives: [
        { attr: 'senses', dc: 7, text: 'A folded sheet in her sleeve, the guild\'s paper, with the seal cut clean — a copy, by the ink on her fingers, and not for the board.', effects: [{ learn: 'nb_rook_leak' }] },
        { skill: 'science', dc: 35, text: 'The board shows lots and sums. Accounts — who paid whom — are not on it; they are in the two ledgers under her hand, which she turns face down when you look.', effects: [{ learn: 'nb_ledgers_desk' }] },
      ],
      options: [
        { id: 'rook.what', text: 'What is it you sell?', next: 'what', once: true },
        { id: 'rook.protection', text: 'The protection account. Two riders, four days, Tollhouse 9.', if: { quest: 'q_a2_ninebridge' }, next: 'protection', once: true },
        { id: 'rook.leak', text: 'You\'re copying paper. For whom?', if: { knows: 'nb_rook_leak' }, next: 'leak', once: true },
        { id: 'rook.sell', text: 'I\'ve a debt contract to sell.', if: { item: 'k_sable_contract' }, next: 'sell_contract' },
        { id: 'rook.case', text: '(Put the sealed case on the desk.) From the board at Old Market. By hand, unopened.', if: GIG_CASE, effects: GIG_CASE_DONE, next: 'case' },
        bye,
      ],
    },
    again: { text: '"Lots are on the board."', again: 'She writes a line and waits for you to say what you want, the way the floor does.', options: [{ id: 'rook.what.again', text: 'What is it you sell?', if: { not: { seen: 'rook.what' } }, next: 'what' }, { id: 'rook.protection.again', text: 'The protection account.', if: { all: [{ quest: 'q_a2_ninebridge' }, { not: { seen: 'rook.protection' } }] }, next: 'protection' }, { id: 'rook.leak.again', text: 'You\'re copying paper.', if: { all: [{ knows: 'nb_rook_leak' }, { not: { seen: 'rook.leak' } }, { not: { any: [{ flag: 'nb_rook_deal' }, { flag: 'nb_rook_kept' }, { flag: 'nb_rook_told' }] } }] }, next: 'leak' }, { id: 'rook.trade.again', text: 'I\'ve no coin for the Grand Factor. What else does the floor take?', if: { all: [SELL_ASK, { knows: 'nb_ledgers_desk' }] }, next: 'desk' }, { id: 'rook.line', text: 'The line. You said you\'d get it.', if: { all: [{ flag: 'nb_rook_deal' }, { not: { item: 'k_exchange_line' } }, { not: { knows: 'nb_paid_truth' } }] }, next: 'line' }, { id: 'rook.sell.again', text: 'I\'ve a debt contract to sell.', if: { item: 'k_sable_contract' }, next: 'sell_contract' }, { id: 'rook.case.again', text: '(Put the sealed case on the desk.) From the board at Old Market.', if: GIG_CASE, effects: GIG_CASE_DONE, next: 'case' }, bye] },
    case: { text: 'She does not open it. She does not ask. A receipt comes across the desk already written, as if the case had been expected since morning: RECEIVED — EXCHANGE FLOOR — ONE CASE, SEALED. "Tell the hatch it still ticks," she says, not looking up. "They like to know."', effects: [{ learn: 'nb_case_received' }], options: [bye] },
    case_new: { text: 'The new clerk weighs it, listens to it, and puts it under the desk without a receipt. "Half-Price\'s," he says, to the board. "Tell the hatch the floor has it."', options: [bye] },
    what: { text: '"Futures. A sealed sheet says what happens at a place on a date. You buy it, you\'re on the right side of the date. You don\'t open it; opened, it\'s news, and news is free." She says it like the rates. "Where they come from is not a floor question."', effects: [{ learn: 'nb_futures' }, { lead: 'l_futures' }], options: [bye] },
    protection: { text: 'Her pen stops for exactly as long as it takes to decide. "Accounts aren\'t lots. Accounts are the Grand Factor\'s." She turns the ledgers a quarter-inch further face down. "The floor closes at nine. I lock them in this desk." It is not clear whether that is a warning or a map.', effects: [{ learn: 'nb_ledgers_desk' }], options: [{ id: 'rook.trade', text: 'I\'ve no coin for the Grand Factor. What else does the floor take?', if: SELL_ASK, next: 'desk' }, bye] },
    ...SELL_NODES,
    leak: {
      text: 'The colour goes out of her. "For — " She looks at the hall door, where the guard is, and back. "For people who\'ll be on the wrong side of a date and can\'t afford to know it. The porters. A farmer in Openfield, once." Her hands are flat on the ledgers. "Tell her and I\'m on the block by nine."',
      interject: [
        { companion: ODILE, text: '"Good girl," Odile murmurs, to nobody. Then, to you, without any warmth at all: "If you sell her, my dear, do it where I can\'t watch. I taught the girl who taught her."' },
        { companion: WREN, text: 'At "the block" Wren\'s eyes go to the far bank and stay there.' },
      ],
      effects: [{ learn: 'nb_rook_confessed' }],
      options: [
        { id: 'rook.deal', text: 'Get me the protection line — two riders, four days — and I never saw a sleeve.', check: { skill: 'speech', dc: 30 }, next: 'deal_ok', fail: 'deal_no' },
        { id: 'rook.report', text: 'The Grand Factor will want to know.', effects: [{ set: 'nb_rook_told' }], next: 'report_warn' },
        { id: 'rook.keep', text: 'I didn\'t see anything.', effects: [{ set: 'nb_rook_kept' }, { trust: { npc: 'npc_nb_06', by: 20 } }, { xp: 30 }], next: 'kept' },
      ],
    },
    deal_ok: { text: '"Come back before nine." Her voice is steady and her hands are not. "And when you go up to her, say the clerk sent you. She\'ll believe that. She thinks I\'m hers."', effects: [{ set: 'nb_rook_deal' }, { set: 'nb_rook_vouch' }, { trust: { npc: 'npc_nb_06', by: 10 } }, { xp: 40 }], options: [bye] },
    deal_no: { text: '"I copy forecasts. I don\'t copy accounts. There\'s a difference and it\'s the difference between the block and the river." She will not look at you again today.', options: [bye] },
    report_warn: { text: 'She does not beg. She squares the ledgers. "Then do it before nine. I\'d rather be sold in daylight."', options: [bye] },
    kept: { text: 'She breathes out. "Thank you is a floor word. I\'ll say it anyway." A beat. "If you need the office — say the clerk sent you."', effects: [{ set: 'nb_rook_vouch' }], options: [bye] },
    line: {
      text: 'She slides a torn corner of guild paper across the desk under a lot card. In her small clerk\'s hand: PROTECTION — TOLLHOUSE 9 — TWO RIDERS, FOUR DAYS — "SOUTHBOUND TRAVELLER, CONFIRMED" — PAID FROM THE SARR ACCOUNT, BY ORDER OF THE FLOOR. "That\'s the line. That\'s all of it. Don\'t read it here."',
      effects: [{ give: 'k_exchange_line' }, ...TRUTH('rook')],
      options: [{ text: '(Pocket it.)', exit: true }],
    },
    sell_contract: {
      text: '"Lot four. Sable Calloway, fifty-eight and interest." She reads the paper, not the person. "The floor pays ninety; it takes its tenth off the buyer\'s end, not yours. Thumb here." She does not ask where the debtor is. The floor never does.',
      interject: [{ companion: ODILE, text: '"Ninety is the floor\'s price, my dear," Odile says, before she can stop herself. "I know a buyer at a hundred and thirty." Then she hears what she has said, and looks at the paper, and does not take it back.' }],
      options: [
        { id: 'rook.sell.odile', text: '(Let Odile sell it. 130 Tolls)', if: OD_IN, next: 'odile_sells' },
        { id: 'rook.sell.do', text: '(Sell. 90 Tolls)', effects: [{ take: 'k_sable_contract' }, { give: 'tolls', count: 90 }, { set: 'nb_sable_outcome', value: 'resold' }, { set: 'nb_sable_settled' }, { set: 'nb_sable_resold' }, { approval: { companion: 'npc_rd_03', by: -40 } }, { approval: { companion: 'npc_nb_03', by: -20 } }, { rep: { faction: 'tollmen', respect: 4 } }], next: 'sold' },
        { text: 'Not today.', exit: true },
      ],
    },
    sold: { text: 'The thumb. The sum. The paper goes into a drawer with others like it. "Lot four," she says to nobody, and writes.', interject: [
      { companion: ODILE, text: '"Ninety," Odile says on the deck afterwards, to nobody. "I\'d have got one-thirty." She puts her glasses away. "Don\'t ever ask me how I know."' },
      { companion: ASH, text: '"Ninety," Ash says on the deck, the way he says a name over a grave. "Friend." Nothing after it.', effects: [{ approval: { companion: ASH, by: -10 } }] }, { companion: ILYA, text: '"Ninety," Ilya says, flat. "Right." He walks out ahead of you.', effects: [{ approval: { companion: ILYA, by: -10 } }] }], options: [bye] },
    odile_sells: {
      speaker: 'narrator',
      text: 'She takes the paper out of your hand and is, for ten minutes at the end of the desk, the woman who wrote the first sheet on this bridge: a buyer fetched from the Span, a figure, a smaller figure, a thumb. A hundred and thirty, counted into your palm by the chrome hand. Then she takes her glasses off. "That was somebody\'s sister," she says. "Everybody had one once. I sold her for you, and I was good at it." She buttons her coat, which she never does. "That is a cost I won\'t carry next to you, my dear." She walks back down the deck to the Span, and she does not come with you again.',
      again: 'The drawer, shut. Odile gone down the deck.',
      effects: [
        { take: 'k_sable_contract' }, { give: 'tolls', count: 130 }, { set: 'nb_sable_outcome', value: 'resold' }, { set: 'nb_sable_settled' }, { set: 'nb_sable_resold' },
        { set: 'odile_sold_sable' }, { set: 'odile_gone' }, { leave: ODILE }, { approval: { companion: ODILE, by: -40 } }, { approval: { companion: WREN, by: -40 } }, { rep: { faction: 'tollmen', respect: 4 } },
        { decision: { id: 'odile_sold_sable', text: 'I let Odile sell lot four\'s contract on for a hundred and thirty. She went back to the Span without me.' } },
      ],
      options: [{ text: '(Let her go.)', exit: true }],
    },
    reported: { text: 'There is a new clerk at the desk, with no ink on him yet, learning the board. The ledgers lie where they lay. Lot nine on the block this morning was young and knew her numbers.', again: 'The new clerk, learning the board. He does not know your face, and nobody tells him.', options: [{ id: 'rook.case.new', text: '(Put the sealed case on the desk.) From the board at Old Market.', if: GIG_CASE, effects: GIG_CASE_DONE, next: 'case_new' }, { id: 'rook.trade.new', text: 'What does the floor take, from people with no coin?', if: SELL_ASK, next: 'desk' }, { text: '(Nothing.)', exit: true }] },
    fight: { text: [{ if: { flag: 'nb_rook_reported' }, text: 'The new clerk keeps his hands on the desk, where you can see them. The two ledgers are under them.' }, { text: 'The clerk keeps her hands on the desk, where you can see them. The two ledgers are under them.' }], again: 'The hands on the desk haven\'t moved.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

export const d_nb_board: DialogueDef = {
  id: 'd_nb_board', owner: 'narrator',
  start: [{ if: { flag: 'nb_board_locked' }, node: 'locked' }, { node: 'look' }],
  nodes: {
    look: {
      text: 'The board: a pre-Burn screen in a brass frame, green on black, lots scrolling — a place, a date, a sum, SEALED. NINEBRIDGE PORTERS 3RD DAY, 40. OPENFIELD HARVEST, 120. SHALE WATER 0.62, 200. A keyboard under a hinged lid, the lid padlocked, the padlock open.',
      again: 'The lots scroll on, green on black: a place, a date, a sum, SEALED.',
      effects: [{ learn: 'nb_board_seen' }],
      options: [
        { id: 'board.pull', text: '(Lift the lid. Find the accounts behind the lots.)', if: { not: { knows: 'nb_paid_truth' } }, check: { skill: 'science', dc: 45, mods: [{ if: { knows: 'nb_ledgers_desk' }, dc: -5, why: 'you know the accounts are kept apart from the lots' }, { if: NIGHT, dc: -10, why: 'nobody is watching the screen but you' }] }, next: 'pull_ok', fail: 'pull_no' },
        { id: 'board.link', text: '(Leave the lid shut. Lean on the brass frame like anyone, and go in by the link. Drift +5)', if: { all: [LINK, { not: { knows: 'nb_paid_truth' } }] }, effects: [LINK_USED], next: 'pull_ok' },
        { id: 'board.shale', text: '(Read the Shale line.)', next: 'shale', once: true },
        { text: '(Leave it.)', exit: true },
      ],
    },
    shale: { text: 'SHALE WATER 0.62 — a sealed sheet for sale at two hundred, dated the month you were at Dry Wells. Somebody has bought one already; the lot count has gone from three to two.', effects: [{ learn: 'nb_shale_lot' }, { lead: 'l_packet_water' }], options: [{ text: '(Leave it.)', exit: true }] },
    pull_ok: {
      text: 'Behind the lots, three keys deep, the floor keeps its books in the same green. PROTECTION. The week the Tollhouse paid two riders four days: TOLLHOUSE 9 — SOUTHBOUND TRAVELLER, CONFIRMED — PAID, SARR ACCT, BY ORDER OF THE FLOOR. You copy it onto the back of a lot card in the dark and close the lid.',
      effects: [{ give: 'k_exchange_line' }, { set: 'nb_board_pulled' }, ...TRUTH('board')],
      options: [{ text: '(Close the lid.)', exit: true }],
    },
    pull_no: { text: 'The screen blinks, thinks, and shows you a single word — LOCKED — and a sum: FIFTEEN, for the clerk to open it again. The guard at the door has turned his head.', effects: [{ set: 'nb_board_locked' }, { rep: { faction: 'tollmen', respect: -4 } }], options: [{ text: '(Step away.)', exit: true }] },
    locked: { text: 'LOCKED, in green. The clerk will open it for fifteen and a look.', again: 'LOCKED. FIFTEEN.', options: [{ id: 'board.unlock', text: '(Pay the clerk. 15 Tolls)', if: { all: [{ item: 'tolls', count: 15 }, { not: NIGHT }] }, effects: [{ take: 'tolls', count: 15 }, { set: 'nb_board_locked', value: false }], next: 'look' }, { text: '(Leave it.)', exit: true }] },
  },
};

export const d_nb_ledgers: DialogueDef = {
  id: 'd_nb_ledgers', owner: 'narrator',
  // (fought on the bridge: nobody minds the desk any more, or the story would hang on a skill for whoever drew first)
  start: [{ if: { knows: 'nb_paid_truth' }, node: 'done' }, { if: { flag: 'nb_fight' }, node: 'unminded' }, { if: { hour: { from: 21, to: 7 } }, node: 'night' }, { node: 'day' }],
  nodes: {
    unminded: {
      text: 'Two ledgers, face down, and for once no hands on them. Everybody in this hall heard what happened on the deck, and nobody in it is going to put a palm down on a page in front of you.',
      again: 'The two ledgers, face down, and nobody minding them.',
      options: [
        { id: 'ledgers.unminded', text: '(Turn over the lower one.)', next: 'read' },
        { text: '(Leave them.)', exit: true },
      ],
    },
    day: {
      text: [{ if: { flag: 'nb_rook_reported' }, text: 'Two ledgers under the new clerk\'s hands, face down. He has been told what they are, and he sits as if they might wake.' }, { text: 'Two ledgers under the clerk\'s hands, face down. She does not move them and she does not look up.' }],
      again: 'The ledgers, face down, and the clerk\'s hands on them.',
      options: [
        { id: 'ledgers.nose', text: '(Turn one over while the clerk writes.)', check: { skill: 'stealth', dc: 55, mods: [{ if: { knows: 'nb_ledgers_desk' }, dc: -5, why: 'you know which of the two to turn' }] }, next: 'read', fail: 'caught_day' },
        { text: '(Leave them.)', exit: true },
      ],
    },
    night: {
      text: [{ if: { flag: 'nb_rook_reported' }, text: 'The two ledgers, shut, one on the other, and nobody\'s hands on them. The new clerk sleeps behind the partition, and has told the whole hall that he sleeps lightly.' }, { text: 'The two ledgers, shut, one on the other, and nobody\'s hands on them. The clerk sleeps behind the partition, an arm\'s length from her desk, and has never been known to sleep well.' }],
      again: 'The ledgers, shut. Behind the partition the clerk turns over.',
      options: [
        { id: 'ledgers.night', text: '(Ease the lower one out and read by the board\'s green.)', check: { skill: 'stealth', dc: 40 }, next: 'read', fail: 'caught_night' },
        { text: '(Leave them.)', exit: true },
      ],
    },
    read: {
      text: 'PROTECTION, in the clerk\'s small hand, week after week: outriders\' wages, posts, "confirmed". The week after the stranger reached your door: TOLLHOUSE 9 — TWO RIDERS, FOUR DAYS — "SOUTHBOUND TRAVELLER, CONFIRMED" — PAID FROM THE SARR ACCOUNT, BY ORDER OF THE FLOOR. You copy the line onto a lot card and put the ledger back the way it lay.',
      effects: [{ give: 'k_exchange_line' }, { set: 'nb_ledgers_read' }, ...TRUTH('ledgers')],
      options: [{ text: '(Put it back.)', exit: true }],
    },
    caught_day: { text: [{ if: { flag: 'nb_rook_reported' }, text: 'His hand comes down flat on the page before yours reaches it, and he looks more frightened of it than you are. "Guard," he says, and the guard at the door has already turned round. "Floor\'s closed to you today."' }, { text: 'Her hand comes down flat on the page before yours reaches it. "Accounts aren\'t lots." The guard at the door has turned round. "Floor\'s closed to you today."' }], effects: [{ set: 'nb_floor_ok', value: false }, { rep: { faction: 'tollmen', respect: -5 } }, { memory: { npc: 'npc_nb_06', tag: 'grabbed_ledger', valence: -15, strength: 60 } }], options: [{ text: '(Go.)', exit: true }] },
    caught_night: { text: [{ if: { flag: 'nb_rook_reported' }, text: 'He wakes all at once, with the print of the page on his cheek. "I wasn\'t asleep," he says, to whoever he thinks you are, and then he sees who you are. "Go. North door. I never saw you, and I wasn\'t asleep."' }, { text: 'She wakes the way clerks wake, all at once and quietly. "Don\'t." A whisper. "He\'ll hear. Go out the north door and I never saw you, and don\'t come back tonight."' }], effects: [{ set: 'nb_floor_ok', value: false }, { memory: { npc: 'npc_nb_06', tag: 'night_ledger', valence: -10, strength: 50 } }], options: [{ text: '(Go.)', exit: true }] },
    done: { text: 'Two ledgers. You have what was in them.', again: 'Two ledgers, and nothing in them you need now.', options: [{ text: '(Leave them.)', exit: true }] },
  },
};

export const d_nb_sarr: DialogueDef = {
  id: 'd_nb_sarr', owner: 'npc_nb_01',
  start: [{ if: { flag: 'nb_fight' }, node: 'fight' }, SARR_TERMS_START, { if: { not: { flag: 'nb_office_ok' } }, node: 'closed' }, { if: { flag: 'nb_sarr_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    static: { text: 'The pen stops. "For nothing." She says it the way other people say a death. "A sealed sheet is worth what it is worth because it is sealed. A girl who says the sheet aloud in a gang street is a hole in the floor." She writes a figure and turns it to you: two hundred. "The name of the street, and the tower. Riders will fetch her at dawn, with a sheet of her own, and she will be sealed where sealed things are kept, and fed, and listened to by people who pay."', options: [{ id: 'static.sell', text: 'The Saints\' tower in Bridgeward. Under the mast. (200 Tolls)', effects: [{ give: 'tolls', count: 200 }, { set: 'bw_static', value: 'sold' }, { rep: { faction: 'tollmen', respect: 8 } }, { rep: { faction: 'saints', respect: -30 } }, { xp: 80 }, { decision: { id: 'bw_static_sold', text: 'I sold the Exchange the Saints\' girl who hears the city\'s wire.' } }], next: 'static_sold' }, { text: 'I haven\'t decided.', exit: true }] },
    static_sold: { text: '"Sealed." The figure goes into the ledger under a line that says nothing about a girl. "The floor thanks you. The floor always thanks you; it is the floor\'s only expense."', interject: [
      { companion: WREN, text: '"Sealed where sealed things are kept," Wren says, outside, on the deck. "Fed. Listened to." She looks at you the way she reads a wall. "You sold her."', effects: [{ approval: { companion: WREN, by: -15 } }] },
      { companion: ODILE, text: '"Sealed where sealed things are kept," Odile repeats on the deck, very pleasantly, the way she says a bad price back to a buyer. "I wrote that phrase, my dear. It was meant for paper."', effects: [{ approval: { companion: ODILE, by: -15 } }] },
      { companion: ASH, text: '"A girl who says things for nothing," Ash says, outside. "And you got two hundred for her." He does not say friend.', effects: [{ approval: { companion: ASH, by: -10 } }] }, { companion: 'npc_md_nine', text: '"Sealed," Nine says, outside. "Fed. Listened to." The lens clicks. "The record has a word for a person kept so that others may hear her: an asset. I did not know it could be done to people."', effects: [{ approval: { companion: 'npc_md_nine', by: -10 } }] }], options: [bye] },
    closed: { text: 'The Grand Factor does not look up. "By appointment."', again: 'The pen. "By appointment," she says again, to the page.', options: [{ text: '(Go.)', exit: true }] },
    intro: {
      text: 'A woman of nearly sixty with silver hair swept back and ink on two fingers, who has not looked up from the desk since you came in. Clocks on every shelf, none of them agreeing. "Imelda Sarr. Grand Factor." She looks at you once, the way the board looks at a lot. "Everything is for sale. Say what you want and I\'ll say what it costs, and we\'ll save each other the part where you pretend it\'s free."',
      effects: [{ set: 'nb_sarr_met' }, { learn: 'sarr_seen' }],
      passives: [{ attr: 'wits', dc: 7, text: 'The clocks: each is set to a different day, not a different hour. She keeps time by dates.', effects: [{ learn: 'sarr_clocks' }] }],
      options: [
        { id: 'sarr.packet', text: '(Put the packet on the desk.) From Tollhouse 9. Sealed.', if: { all: [{ item: 'k_packet' }, { not: { flag: 'packet_opened' } }] }, next: 'packet_ok' },
        { id: 'sarr.packet.open', text: '(Put the packet on the desk.)', if: { all: [{ item: 'k_packet' }, { flag: 'packet_opened' }] }, next: 'packet_opened' },
        { id: 'sarr.what', text: 'What is it you sell here?', next: 'what', once: true },
        { id: 'sarr.paid', text: 'Who paid for the riders who shot a man at Tollhouse 9?', if: { all: [{ quest: 'q_a2_ninebridge' }, { not: { knows: 'nb_paid_truth' } }] }, next: 'paid' },
        { id: 'sarr.water', text: 'You sell Shale\'s water by the number.', if: { knows: 'packet_water' }, next: 'water', once: true },
        { id: 'sarr.rook', text: 'Your clerk copies paper for the porters.', if: { all: [{ knows: 'nb_rook_confessed' }, { not: { flag: 'nb_rook_reported' } }, { not: { flag: 'nb_rook_kept' } }] }, next: 'rook' },
        { id: 'sarr.hand', text: 'I broke your strike. I\'d like more than eighty.', if: { all: [{ flag: 'nb_strike_outcome', eq: 'broken' }, { member: 'tollmen' }, { not: { member: 'tollmen', rank: 'hand' } }] }, next: 'hand' },
        { id: 'sarr.odile', text: 'Odile Marchetti sends her regards.', if: { knows: 'odile_history' }, next: 'odile', once: true },
        { id: 'sarr.sheet', text: 'Odile\'s sheet. The one on Shale.', if: ROOM_ASK, next: 'sheet' },
        { id: 'sarr.sheet.alone', text: 'Odile\'s sheet. The one on Shale.', if: { all: [{ flag: 'odile_quest' }, { not: OD_IN }, { not: { flag: 'odile_room_done' } }, { not: { flag: 'odile_gone' } }] }, next: 'sheet_alone', once: true },
        { id: 'sarr.static', text: 'I know where your forecasts leak. A girl in Bridgeward hears them off the city\'s wire and says them for nothing.', if: { all: [{ knows: 'bw_immy_heard' }, { not: { flag: 'bw_static' } }] }, next: 'static' },
        { id: 'sarr.sell', text: 'I\'ve a debt contract. Lot four.', if: { item: 'k_sable_contract' }, next: 'contract' },
        bye,
      ],
    },
    again: {
      text: '"Back, and still not buying." The pen. "What costs?"',
      again: 'The pen moves. The clocks disagree. She waits for a figure.',
      options: [
        { id: 'sarr.packet.again', text: '(Put the packet on the desk.) Sealed.', if: { all: [{ item: 'k_packet' }, { not: { flag: 'packet_opened' } }] }, next: 'packet_ok' },
        { id: 'sarr.packet.open.again', text: '(Put the packet on the desk.)', if: { all: [{ item: 'k_packet' }, { flag: 'packet_opened' }] }, next: 'packet_opened' },
        { id: 'sarr.what.again', text: 'What is it you sell here?', if: { not: { seen: 'sarr.what' } }, next: 'what' },
        { id: 'sarr.paid.again', text: 'Who paid for the riders at Tollhouse 9?', if: { all: [{ quest: 'q_a2_ninebridge' }, { not: { knows: 'nb_paid_truth' } }] }, next: 'paid' },
        { id: 'sarr.water.again', text: 'You sell Shale\'s water by the number.', if: { all: [{ knows: 'packet_water' }, { not: { seen: 'sarr.water' } }] }, next: 'water' },
        { id: 'sarr.rook.again', text: 'Your clerk copies paper for the porters.', if: { all: [{ knows: 'nb_rook_confessed' }, { not: { flag: 'nb_rook_reported' } }, { not: { flag: 'nb_rook_kept' } }] }, next: 'rook' },
        { id: 'sarr.hand.again', text: 'I broke your strike. I\'d like more than eighty.', if: { all: [{ flag: 'nb_strike_outcome', eq: 'broken' }, { member: 'tollmen' }, { not: { member: 'tollmen', rank: 'hand' } }] }, next: 'hand' },
        { id: 'sarr.odile.again', text: 'Odile Marchetti sends her regards.', if: { all: [{ knows: 'odile_history' }, { not: { seen: 'sarr.odile' } }] }, next: 'odile' },
        { id: 'sarr.sheet.again', text: 'Odile\'s sheet. The one on Shale.', if: ROOM_ASK, next: 'sheet' },
        { id: 'sarr.sheet.alone.again', text: 'Odile\'s sheet. The one on Shale.', if: { all: [{ flag: 'odile_quest' }, { not: OD_IN }, { not: { flag: 'odile_room_done' } }, { not: { flag: 'odile_gone' } }, { not: { seen: 'sarr.sheet.alone' } }] }, next: 'sheet_alone' },
        { id: 'sarr.static.again', text: 'A girl in Bridgeward says your forecasts for nothing.', if: { all: [{ knows: 'bw_immy_heard' }, { not: { flag: 'bw_static' } }] }, next: 'static' },
        { id: 'sarr.sell.again', text: 'I\'ve a debt contract. Lot four.', if: { item: 'k_sable_contract' }, next: 'contract' },
        { id: 'sarr.service', text: 'About the broken seal. The service.', if: { all: [{ flag: 'nb_packet_debt' }, { flag: 'nb_strike_outcome', eq: 'broken' }] }, next: 'service_done' },
        bye,
      ],
    },
    packet_ok: {
      text: 'She checks the seal against the pad of her thumb, not a card, and for the first time the pen stops. "Unopened. Nine days." She counts forty onto the desk without looking at the coins. "Bearer\'s fee. And a ticket, if you haven\'t one — the guild likes a courier who doesn\'t read." She puts the packet in a drawer that locks. "That was water, if you wondered. You didn\'t wonder. Good."',
      effects: [{ take: 'k_packet' }, { give: 'tolls', count: 40 }, { set: 'nb_packet_delivered' }, { enlist: 'tollmen', rank: 'ticket' }, { rep: { faction: 'tollmen', respect: 12 } }, { learn: 'packet_water' }, { lead: 'l_packet_water' }, { decision: { id: 'nb_packet_delivered', text: 'I carried the guild\'s packet from Tollhouse 9 to the Exchange unopened and were paid for it.' } }, { xp: 100 }],
      options: [{ text: 'Water.', next: 'water' }, bye],
    },
    packet_opened: {
      text: 'She looks at the seal for a long second and then at you with something like interest. "Opened. Then it\'s news, and news is worth nothing, and the bearer owes the floor the price of the lot." She writes a number: three hundred. "Or a service. The guild prefers services. Coin is so impersonal."',
      effects: [{ take: 'k_packet' }, { set: 'nb_packet_debt' }, { rep: { faction: 'tollmen', respect: -8 } }],
      options: [
        { id: 'sarr.debt.pay', text: '(Pay. 300 Tolls)', if: { item: 'tolls', count: 300 }, effects: [{ take: 'tolls', count: 300 }, { set: 'nb_packet_debt', value: false }, { set: 'nb_packet_paid' }], next: 'debt_paid' },
        { id: 'sarr.debt.service', text: 'What service?', next: 'service' },
        { text: 'I\'ll be back.', exit: true },
      ],
    },
    debt_paid: { text: '"Square." The number is crossed out with one line. "Most people choose the service. I\'ll remember that you didn\'t."', options: [bye] },
    service: { text: [{ if: { flag: 'nb_strike_over' }, text: '"There was a stoppage under my ramp. It\'s over, one way or the other, so that\'s gone. There\'ll be another thing. There always is." She writes DEFERRED beside the number. "I\'ll send."' }, { text: '"Forty porters under my ramp with their straps off. Put the straps on them. Bors will pay you the eighty he pays anyone; the debt is what I\'ll forgive." She goes back to the pen. "Go on."' }], effects: [{ set: 'nb_sarr_service' }, { quest: 'q_nb_strike', start: true }], options: [bye] },
    service_done: { text: '"Straps on. The number\'s gone." She crosses it out. "You\'d make a factor, if you had the patience. You don\'t."', effects: [{ set: 'nb_packet_debt', value: false }, { set: 'nb_packet_served' }, { xp: 50 }], options: [bye] },
    what: { text: '"Certainty." She does not smile. "Sealed sheets: a place, a date, what happens. Most people want to be on the right side of a date. Some want to be the date. Both pay." The pen moves. "Where the certainty comes from is a floor matter and the floor is me."', effects: [{ learn: 'nb_futures' }, { lead: 'l_futures' }], options: [bye] },
    paid: {
      text: '"The protection account." She does not pretend not to know. "Two riders, four days, a traveller walking south with something that was ours. It\'s a line in a book, and lines in books are for sale." She writes a number without looking: two hundred. "Or make me want to tell you, which is cheaper and takes longer."',
      options: [
        { id: 'sarr.paid.buy', text: '(Pay. 200 Tolls)', if: { item: 'tolls', count: 200 }, effects: [{ take: 'tolls', count: 200 }, { give: 'k_exchange_line' }, ...TRUTH('bought'), { decision: { id: 'nb_bought_line', text: 'I bought the Exchange\'s protection line from the Grand Factor for two hundred Tolls.' } }], next: 'paid_told' },
        { id: 'sarr.paid.talk', text: 'You\'ll tell me for nothing, because then I\'ll remember who told me.', check: { skill: 'speech', dc: 50, mods: [{ if: { knows: 'odile_history' }, dc: -10, why: 'Odile taught her, and you can say so' }, { if: { member: 'tollmen', rank: 'hand' }, dc: -15, why: 'a factor\'s hand is owed the floor\'s books' }, { if: { flag: 'nb_packet_delivered' }, dc: -5, why: 'you carried her paper unopened' }] }, effects: [], next: 'paid_free', fail: 'paid_no' },
        { id: 'sarr.paid.hand', text: 'I\'m a factor\'s hand. The books are mine to read.', if: { member: 'tollmen', rank: 'hand' }, effects: [{ give: 'k_exchange_line' }, ...TRUTH('hand')], next: 'paid_told' },
        { text: 'Not at that price.', exit: true },
      ],
    },
    paid_free: { text: 'She considers that for longer than she has considered anything since you came in, and then she laughs, once, short. "Yes. All right." She writes the line on a lot card in a hand like a knife and slides it across. "Two riders, four days, the Sarr account, by order of the floor. The floor is me. Remember who told you." The pen goes back to work. "That cost me nothing. Everything after it will cost you."', effects: [{ give: 'k_exchange_line' }, ...TRUTH('talked'), { xp: 60 }, { memory: { npc: 'npc_nb_01', tag: 'talked_the_line', valence: 10, strength: 60 } }], options: [bye] },
    paid_no: { text: '"No." Not unkindly. "Two hundred."', options: [{ text: 'Not at that price.', exit: true }] },
    paid_told: { text: '"The traveller was carrying paper that was ours, and paper that was ours is the floor\'s business, and the floor protects its business. That is the whole of it. It cost us two riders\' wages and it cost him more, and I would do it again at that price." She looks at you properly. "You came a long way to be told something you knew."', interject: [{ companion: ILYA, text: '"Two riders\' wages," Ilya says, half to himself, the way he counts rounds. "Four days." The Grand Factor glances at him as if at a sum she has already paid. "Right," he says.' }], options: [bye] },
    water: { text: '"The city rebalances. We buy the rebalancing." She says it like a rate. "A number for a town\'s water, a date; whoever holds the sheet knows what the town will drink before the town does. Pike sells the water; I sell the knowing. The town has it worst, but the town always does."', effects: [{ learn: 'nb_water_buyer' }, { learn: 'nb_city_source' }], options: [bye] },
    rook: {
      text: 'The pen stops. "Does she." Not a question. "Amity Sethi. Six years. Never late." She looks at the door to the floor. "Lot nine tomorrow, then. The floor can\'t have a leak; the whole product is the seal." A beat. "You\'ll have told me for a reason. Name it."',
      options: [
        { id: 'sarr.rook.hand', text: 'A hand\'s ticket. I\'d like to be more than a bearer.', if: { member: 'tollmen' }, effects: [{ set: 'nb_rook_reported' }, { promote: { faction: 'tollmen', rank: 'hand' } }, { decision: { id: 'nb_rook_sold', text: 'I gave the Exchange\'s clerk to the Grand Factor for a factor\'s hand\'s ticket. She went on the block.' } }, { rep: { faction: 'tollmen', respect: 15 } }, { approval: { companion: 'npc_nb_03', by: -25 } }, { approval: { companion: 'npc_rd_03', by: -15 } }, { xp: 60 }], next: 'rook_sold' },
        { id: 'sarr.rook.coin', text: 'Coin.', effects: [{ set: 'nb_rook_reported' }, { give: 'tolls', count: 100 }, { decision: { id: 'nb_rook_sold', text: 'I sold the Exchange\'s clerk to the Grand Factor for a hundred Tolls. She went on the block.' } }, { rep: { faction: 'tollmen', respect: 6 } }, { approval: { companion: 'npc_nb_03', by: -25 } }, { approval: { companion: 'npc_rd_03', by: -15 } }], next: 'rook_sold' },
        { id: 'sarr.rook.back', text: 'Nothing. Forget I said it.', effects: [{ set: 'nb_rook_told_back' }], next: 'rook_back' },
      ],
    },
    rook_sold: { text: '"Done." She writes a name on a lot card. The clocks go on disagreeing. "Fen will have her by nine. Don\'t be on the east bank; people find it hard to watch."', interject: [
      { companion: ODILE, text: '"Six years," Odile says to the clocks, very pleasantly. "Never late." She does not look at you, and she does not take your arm on the way out.' },
      { companion: WREN, text: '"By nine," Wren says. "On the block." She walks out ahead of you, and you hear nothing more from her that day.' },
      { companion: ASH, text: '"Six years," Ash says on the deck, as if he were reading it off a stone. He does not look at you.', effects: [{ approval: { companion: ASH, by: -10 } }] },
    ], options: [bye] },
    rook_back: { text: '"The floor doesn\'t forget. It defers." She writes something small. "She\'ll be watched. You\'ve bought her a month, perhaps. That\'s not nothing; months are what we sell."', effects: [{ set: 'nb_rook_watched' }], options: [bye] },
    hand: { text: '"You put the straps back on forty backs with words. That\'s a factor\'s work." She takes a brass ticket with a notch in it from a drawer. "Factor\'s hand. The floor\'s books open to you; the floor\'s enemies too. Don\'t drink at the Span with it in your pocket; Lazlo\'s fond of the porters."', effects: [{ promote: { faction: 'tollmen', rank: 'hand' } }, { decision: { id: 'nb_hand', text: 'The Grand Factor made me a factor\'s hand for breaking the porters\' strike.' } }, { xp: 80 }], options: [bye] },
    odile: { text: 'The pen stops for the second time. "Does she." Something old crosses her face and is filed. "Her tab is paid. Tell her it will go on being paid. Tell her — " She stops. "Tell her nothing. She hears everything anyway." Then, drier: "Whatever she told you about me is true, and whatever she told you about herself is a trade."', interject: [{ companion: ODILE, text: '"Hello, Imelda," Odile says from the doorway, mild as milk. The Grand Factor does not look up, and the pen does not move again until Odile has stepped back out of the light.' }], effects: [{ learn: 'sarr_odile' }, { memory: { npc: 'npc_nb_01', tag: 'odile_named', valence: 5, strength: 70 } }], options: [bye] },
    sheet: {
      text: '"Her sheet." The pen stops. Odile stands in the doorway with her hands in her coat. "SHALE, FAILS, two springs off. Bought by the floor for a client, held in the room behind me, and the only paper in Ninebridge with her name on it twice." The Grand Factor looks at Odile at last. "You taught me never to sell a thing back to the one who wrote it, Odile. They know what it\'s worth." Then, to you: "Two hundred."',
      again: '"Two hundred," the Grand Factor says again, to Odile and not to you.',
      options: [
        { id: 'sarr.sheet.pay', text: '(Pay. 200 Tolls)', if: { item: 'tolls', count: 200 }, effects: [{ take: 'tolls', count: 200 }, { set: 'odile_room_by', value: 'bought' }], next: 'sheet_key' },
        { id: 'sarr.sheet.weather', text: 'It\'s paper on a town that hasn\'t failed. You\'re holding a bet on the weather.', check: { skill: 'speech', dc: 50, mods: [{ if: { any: [{ flag: 'dw_restored' }, { flag: 'dw_freed' }] }, dc: -15, why: 'Shale drinks the full measure now; the sheet is losing' }, { if: { flag: 'dw_sold' }, dc: 15, why: 'Shale\'s water is the guild\'s now; the sheet is winning' }, { if: { knows: 'odile_history' }, dc: -5, why: 'you know who taught her to price' }] }, effects: [{ set: 'odile_room_by', value: 'talked' }, { xp: 40 }], next: 'sheet_weather', fail: 'sheet_firm' },
        { id: 'sarr.sheet.hand', text: 'A factor\'s hand may draw on the floor\'s paper.', if: { member: 'tollmen', rank: 'hand' }, effects: [{ set: 'odile_room_by', value: 'hand' }], next: 'sheet_hand' },
        { text: 'Not at that price.', exit: true },
      ],
    },
    sheet_firm: {
      text: '"Two hundred." Not unkindly. "The weather has a price too."',
      again: '"Two hundred," she says, to the page.',
      options: [
        { id: 'sarr.sheet.pay2', text: '(Pay. 200 Tolls)', if: { item: 'tolls', count: 200 }, effects: [{ take: 'tolls', count: 200 }, { set: 'odile_room_by', value: 'bought' }], next: 'sheet_key' },
        { text: 'Not at that price.', exit: true },
      ],
    },
    sheet_key: { text: '"Sold." She takes a key from a cord round her own neck without looking at it and holds it out: not to you; to Odile. "The S row. You filed it." Odile takes the key with the chrome hand.', again: 'The key in Odile\'s chrome hand. The door behind the desk.', options: [{ id: 'sarr.sheet.in', text: '(Go through.)', next: 'odroom' }] },
    sheet_weather: { text: '"A bet on the weather." She considers it with the pen still. "Yes. A sheet that is losing is a sheet I pay to keep dry." She takes a key from a cord round her own neck and holds it out: not to you; to Odile. "The S row. You filed it. Take nothing else; I\'ll know."', again: 'The key in Odile\'s chrome hand. The door behind the desk.', options: [{ id: 'sarr.sheet.in2', text: '(Go through.)', next: 'odroom' }] },
    sheet_hand: { text: '"So a hand may." She takes the key from her neck and holds it out to Odile, not to you. "The S row. You filed it."', again: 'The key in Odile\'s chrome hand. The door behind the desk.', options: [{ id: 'sarr.sheet.in3', text: '(Go through.)', next: 'odroom' }] },
    sheet_alone: { text: '"Odile\'s paper goes to Odile, or nowhere." The pen moves again. "Bring her, and we\'ll talk about what it costs."', again: '"Bring her," the Grand Factor says, to the page.', options: [bye] },
    ...PAPER_ROOM,
    contract: { text: '"The floor pays ninety for lot four. The clerk handles it; I don\'t touch paper that small." She goes back to the pen. "Unless you were going to ask me to tear it up, in which case: not at that price."', options: [bye] },
    ...SARR_TERMS_NODES, // Act 3 (B6l): the guild's copy of the Concern's paper
    fight: { text: 'She has not moved from the desk. "You\'ll find the guild is credit, and I am the guild. Go on, then."', again: 'She has still not moved from the desk. The clocks go on.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

export const d_nb_captain: DialogueDef = {
  id: 'd_nb_captain', owner: 'npc_nb_07',
  start: [{ if: yielded({ flag: 'nb_fight' }, 'npc_nb_07'), node: 'yielded' }, { if: { flag: 'nb_fight' }, node: 'fight' }, { if: { flag: 'nb_captain_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: [
        { if: { any: [{ dead: 'npc_nb_g1' }, { dead: 'npc_nb_g2' }, { dead: 'npc_nb_g3' }, { dead: 'npc_nb_g4' }] }, text: `"I write to their people myself," says Captain Dent. "The guild sends a bill for the coat." He looks at the ramps, one and then the other, though there is nothing he could do about either. "What is it?"` },
        { text: `"The deck's yours," says Captain Dent. "I've never said that to anybody." He looks at the ramps, one and then the other, though there is nothing he could do about either. "What is it?"` },
      ],
      again: `"What is it?" says Dent.`,
      options: [
        { id: 'dent.y.strike', text: 'The porters.', if: { all: [{ knows: 'nb_strike_heard' }, { not: { knows: 'dent_sympathy' } }] }, next: 'y_strike' },
        { id: 'dent.y.span', text: 'Why hasn\'t the guild mended the span?', if: { not: { knows: 'nb_span_reason' } }, next: 'span' },
        bye,
      ],
    },
    y_strike: { text: `"Voss is a decent man with ruined knees, and the guild will starve him anyway, because it has paper that says it can." He doesn't lower his voice. "I can say so now. I don't suppose I've a post to lose."`, effects: [{ learn: 'dent_sympathy' }], options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    intro: {
      text: 'The captain of the deck guard stands mid-span where he can see both ramps and the planks, and does not stop seeing them to talk to you. "Dent. Weapons stay down on the deck. Trouble goes in the river. The ninth span fell on its own; everything since, somebody pushed."',
      effects: [{ set: 'nb_captain_met' }],
      options: [
        { id: 'dent.strike', text: 'The porters.', if: { knows: 'nb_strike_heard' }, next: 'strike', once: true },
        { id: 'dent.block', text: 'The block on the east bank.', next: 'block', once: true },
        { id: 'dent.span', text: 'Why hasn\'t the guild mended the span?', next: 'span', once: true },
        bye,
      ],
    },
    again: { text: '"Still upright." His eyes are on the ramps.', again: 'He watches a porter cross the deck, and waits.', options: [{ id: 'dent.strike.again', text: 'The porters.', if: { all: [{ knows: 'nb_strike_heard' }, { not: { seen: 'dent.strike' } }] }, next: 'strike' }, { id: 'dent.block.again', text: 'The block.', if: { not: { seen: 'dent.block' } }, next: 'block' }, { id: 'dent.span.again', text: 'The span.', if: { not: { seen: 'dent.span' } }, next: 'span' }, bye] },
    strike: { text: '"Voss is a decent man with ruined knees and the guild will starve him anyway, because it has paper that says it can." He does not lower his voice. "I keep the deck. I don\'t keep the ramp. That\'s Bors\'s, and I thank the river for it."', effects: [{ learn: 'dent_sympathy' }], options: [bye] },
    block: { text: '"Fen sells debt. Somebody has to; the guild is credit and credit has to go somewhere when it goes bad." He watches a porter not carrying. "He hates it, which is why he\'s good at it. The ones who like it get careless."', options: [bye] },
    span: { text: '"Two Tolls of planks against twelve a head to cross one at a time, slow, in sight of the guard." He almost smiles. "The guild doesn\'t mend things that pay better broken."', effects: [{ learn: 'nb_span_reason' }], options: [bye] },
    fight: { text: 'Nothing.', again: 'The captain has the deck guard between you and the ramps. Nobody is talking.', options: [{ text: '(Nothing.)', exit: true }] },
  },
};

// ---------------------------------------------------------------- the block

export const d_nb_lots: DialogueDef = {
  id: 'd_nb_lots', owner: 'narrator',
  start: [{ node: 'read' }],
  nodes: {
    read: {
      text: [
        { if: { flag: 'nb_sable_settled' }, text: 'TODAY\'S LOTS, in chalk. Lot four has a line through it.' },
        { text: 'TODAY\'S LOTS, in chalk. 1 — PORTER, 40, SUM 31. 2 — COOK, 55, SUM 19. 3 — CLERK, 23, SUM 70. 4 — CALLOWAY, S., 19, SUM 58 AND INTEREST. 5 — MECHANIC, 48, SUM 44. Under the fourth, smaller: OPENS 60.' },
      ],
      effects: [{ learn: 'sable_name' }, { quest: 'q_nb_auction', start: true }],
      passives: [{ if: { flag: 'rd_wren_met' }, attr: 'wits', dc: 6, text: 'Calloway. Wren\'s name. The Sallow is not so large that it is a common one.', effects: [{ lead: 'l_sable' }, { learn: 'sable_is_wren_sister' }] }],
      options: [{ text: '(Leave it.)', exit: true }],
    },
  },
};

export const d_nb_fen: DialogueDef = {
  id: 'd_nb_fen', owner: 'npc_nb_02',
  // (lot four's paper comes off the block once, bought or taken by night: Fen does not sell or leave out a second copy)
  start: [{ if: { flag: 'nb_sable_settled' }, node: 'settled' }, { if: { all: [NIGHT, { flag: 'nb_fen_help' }, { not: { flag: 'nb_sable_fen' } }, { not: { flag: 'nb_sable_bought' } }] }, node: 'night_help' }, { if: { not: BLOCK_HOURS }, node: 'off' }, { if: { flag: 'nb_fen_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: 'The auctioneer is young for the voice: a bright, carrying, cheerful voice that does not reach his eyes. "Lots at nine, settled by six, no credit, the guild is credit. Lot four\'s young, if that\'s what you came for. Everyone\'s come for lot four today. I open at sixty."',
      effects: [{ set: 'nb_fen_met' }, { learn: 'sable_name' }, { quest: 'q_nb_auction', start: true }],
      passives: [{ attr: 'senses', dc: 6, text: 'His hands are shaking very slightly, and he keeps them on the counter so they don\'t show. He has looked at the cage exactly once.', effects: [{ learn: 'fen_hates_it' }] }],
      options: [
        { id: 'fen.four', text: 'Lot four.', next: 'four', once: true },
        { id: 'fen.bid', text: '(Bid.) Sixty.', if: { all: [{ item: 'tolls', count: 60 }, { not: { item: 'k_sable_contract' } }, { not: { flag: 'nb_sable_bought' } }, { not: { flag: 'nb_sable_fen' } }] }, next: 'bid' },
        { id: 'fen.hate', text: 'You hate this.', if: { knows: 'fen_hates_it' }, check: { skill: 'speech', dc: 40 }, next: 'hate_ok', fail: 'hate_no' },
        { id: 'fen.let', text: '(Let it go. Someone else will buy her.)', if: { all: [{ not: { flag: 'nb_sable_bought' } }, { not: { flag: 'nb_sable_fen' } }] }, next: 'let_go' },
        { id: 'fen.lot7', text: 'Lot seven. The mechanic.', if: GIG_LOT7, next: 'lot7' },
        bye,
      ],
    },
    again: { text: [{ if: { any: [{ flag: 'nb_sable_bought' }, { flag: 'nb_sable_fen' }] }, text: '"Lot four\'s off the board." The voice, cheerful. The hands, on the counter. "Lot five, a mechanic."' }, { text: '"Lot four. Sixty opens it."' }], again: 'He says a sum to the crowd and waits for you between lots.', options: [{ id: 'fen.four.again', text: 'Lot four.', if: { not: { seen: 'fen.four' } }, next: 'four' }, { id: 'fen.bid.again', text: '(Bid.) Sixty.', if: { all: [{ item: 'tolls', count: 60 }, { not: { item: 'k_sable_contract' } }, { not: { flag: 'nb_sable_bought' } }, { not: { flag: 'nb_sable_fen' } }] }, next: 'bid' }, { id: 'fen.hate.again', text: 'You hate this.', if: { all: [{ knows: 'fen_hates_it' }, { not: { seen: 'fen.hate' } }, { not: { flag: 'nb_fen_help' } }] }, check: { skill: 'speech', dc: 40 }, next: 'hate_ok', fail: 'hate_no' }, { id: 'fen.let.again', text: '(Let it go.)', if: { all: [{ not: { flag: 'nb_sable_bought' } }, { not: { flag: 'nb_sable_fen' } }] }, next: 'let_go' }, { id: 'fen.lot7.again', text: 'Lot seven. The mechanic.', if: GIG_LOT7, next: 'lot7' }, bye] },
    lot7: {
      text: '"Lot seven. Bexley, forty-one, a mechanic, forty-eight and interest. Signed for parts he fitted to a truck that then left without him." The voice, and under it: "Nobody comes for mechanics. He\'s been on the board since spring." He looks at you properly for the first time. "Seventy opens it. There is nobody to bid against you. There never is."',
      effects: [{ learn: 'lot7_story' }],
      options: [
        { id: 'fen.lot7.pay', text: '(Bid.) Seventy.', if: { item: 'tolls', count: 70 }, effects: [{ take: 'tolls', count: 70 }, ...LOT7_SOLD], next: 'lot7_sold' },
        { id: 'fen.lot7.low', text: 'Nobody\'s bidding. Fifty, and your board is a card shorter.', if: { item: 'tolls', count: 50 }, check: { skill: 'barter', dc: 30 }, next: 'lot7_low', fail: 'lot7_firm' },
        { text: 'Not today.', exit: true },
      ],
    },
    lot7_low: { text: '"Fifty." He writes it in the voice that says sums. "Going — gone, to the stranger at fifty, and the guild can take the twenty out of my cheer." The paper comes across.', effects: [{ take: 'tolls', count: 50 }, ...LOT7_SOLD, { xp: 30 }], options: [{ text: '(Take the paper.)', next: 'lot7_sold' }] },
    lot7_firm: { text: '"Seventy opens it. The guild counts what I open at, not what I close at."', options: [{ id: 'fen.lot7.pay2', text: '(Bid.) Seventy.', if: { item: 'tolls', count: 70 }, effects: [{ take: 'tolls', count: 70 }, ...LOT7_SOLD], next: 'lot7_sold' }, { text: 'Not today.', exit: true }] },
    lot7_sold: { text: '"Lot seven." The thumb-print on the paper is a working man\'s, broad and oil-dark. "He\'s wherever the guild has him working till the paper says otherwise. Whoever you\'re buying for — " He stops himself. "I say the sums."', effects: [{ learn: 'lot7_held' }], options: [bye] },
    four: { text: '"Sable Calloway, nineteen, fifty-eight and interest. Her brother\'s debt, if you want the story — he signed and ran, and the paper doesn\'t care who signed." The voice does not change. "Service until cleared. Most buyers want a cook or a carrier. Some want nineteen." He looks at the counter. "I say the sums. I don\'t say the rest."', interject: [{ companion: WREN, text: '"The girl," Wren says, so low it is nearly nothing. Then her face shuts like a door and she is a scout again, counting the guards round the cage.' }], effects: [{ learn: 'sable_story' }], options: [bye] },
    bid: {
      text: '"Sixty from the stranger." The voice rises and the crowd leans. "Seventy from the back. Eighty — the gentleman in the coat, thank you, eighty." He looks at you. He is very slightly, under the voice, on your side.',
      options: [
        { id: 'fen.bid.ninety', text: 'Ninety.', if: { item: 'tolls', count: 90 }, effects: [{ take: 'tolls', count: 90 }, { give: 'k_sable_contract' }, { set: 'nb_sable_bought' }, { set: 'nb_sable_price', value: 90 }], next: 'sold' },
        { id: 'fen.bid.barter', text: '(Talk the room down.) The coat bought lot two for a cook. He doesn\'t want a girl, he wants to be seen.', check: { skill: 'barter', dc: 40 }, next: 'bid_low', fail: 'bid_high' },
        { text: '(Drop out.)', exit: true },
      ],
    },
    bid_low: { text: 'The coat colours, and finds he has business elsewhere, and the back goes quiet. "Seventy, then. Going — gone, to the stranger at seventy." The hammer is a tin cup on the counter.', effects: [{ take: 'tolls', count: 70 }, { give: 'k_sable_contract' }, { set: 'nb_sable_bought' }, { set: 'nb_sable_price', value: 70 }, { xp: 40 }], options: [{ text: '(Take the paper.)', next: 'sold' }] },
    bid_high: { text: '"Ninety from the coat." He will not look at you. "Against you, stranger."', options: [{ id: 'fen.bid.hundred', text: 'A hundred.', if: { item: 'tolls', count: 100 }, effects: [{ take: 'tolls', count: 100 }, { give: 'k_sable_contract' }, { set: 'nb_sable_bought' }, { set: 'nb_sable_price', value: 100 }], next: 'sold' }, { text: '(Drop out.)', exit: true }] },
    sold: { text: '"Sold." The contract comes across the counter with a thumb-print already on it that is not yours. "She\'s yours till it clears. The cage key\'s on the paper. I don\'t ask what for." Very quietly, under the voice: "Please don\'t make me wish I had."', effects: [{ learn: 'sable_held' }], options: [bye] },
    hate_ok: {
      text: 'The voice stops. What is left is a man of thirty with shaking hands. "Every day. Every lot." He looks at the cage, the second time. "I can\'t lose a lot in daylight; the guild counts. But the box isn\'t counted till nine, and I lock it badly, and I sleep by the fire on the east bank." He does not say anything else. He does not need to.',
      effects: [{ set: 'nb_fen_help' }, { trust: { npc: 'npc_nb_02', by: 20 } }, { learn: 'fen_box_tonight' }, { xp: 40 }],
      options: [{ text: 'After dark, then.', exit: true }],
    },
    hate_no: { text: 'The voice does not even flicker. "Everybody hates it, friend. I\'m paid to say the sums." He turns to the crowd. "Lot four, sixty, do I hear sixty."', options: [bye] },
    night_help: {
      text: 'He is by the fire on the east bank, awake, not looking at the block. "Box is open. Paper\'s on top. The cage key\'s under it." He looks into the fire. "If anyone asks, you stole it, and I\'ll say so with my whole chest."',
      again: 'Still by the fire, still not looking at the block. "It\'s still open," he says.',
      options: [{ id: 'fen.take', text: '(Take the contract.)', effects: [{ give: 'k_sable_contract' }, { set: 'nb_sable_fen' }, { learn: 'sable_held' }, { xp: 60 }], next: 'took' }, { text: 'Not tonight.', exit: true }] },
    took: { text: '"Lot four, stolen in the night," he says to the fire, in the voice, and then not in it: "Thank you."', options: [bye] },
    let_go: { text: '"Lot four, sixty — seventy — ninety to the gentleman in the coat, going, gone." The cup on the counter. The crowd moves to lot five. Somebody opens the cage.', interject: [
      { companion: WREN, text: 'Wren watches the coat go with the paper in his pocket. She does not say anything. She does not look at you, then or for a long time after.', effects: [{ approval: { companion: WREN, by: -20 } }] },
      { companion: ODILE, text: 'Odile watches the coat take the paper, and you can see her price it, and see her hate that she did.', effects: [{ approval: { companion: ODILE, by: -5 } }] },
      { companion: ASH, text: 'Ash looks at the cage a long time after it is empty.', effects: [{ approval: { companion: ASH, by: -5 } }] }, { companion: ILYA, text: 'Ilya counts the cup coming down on the counter. "Right," he says, and nothing else.', effects: [{ approval: { companion: ILYA, by: -5 } }] }], effects: [{ set: 'nb_sable_outcome', value: 'sold_on' }, { set: 'nb_sable_settled' }], options: [{ text: '(Walk away.)', exit: true }] },
    off: { text: 'Off the block he is somebody else: smaller, and nearer the fire. "Lots at nine. I don\'t sell at night; it\'s the one rule I made myself."', again: 'He lifts two fingers by way of a greeting. "Nine," he says. "Not before."', options: [bye] },
    settled: { text: [{ if: { all: [{ flag: 'nb_sable_outcome', eq: 'freed' }, { not: { flag: 'nb_lot7_sold' } }] }, text: '"Lot four, stolen, lost, mislaid — I\'ve said all three to the guild and they wrote down the one they liked." He almost smiles. "Lot seven\'s a mechanic. Nobody comes for mechanics."' }, { if: { flag: 'nb_lot7_sold' }, text: '"Lot eight. A carrier, thirty." The voice is back, and the board is one card shorter.' }, { text: '"Lot seven. A mechanic, forty-eight." The voice is back.' }], options: [{ id: 'fen.lot7.settled', text: 'Lot seven. The mechanic.', if: GIG_LOT7, next: 'lot7' }, bye] },
  },
};

export const d_nb_sable: DialogueDef = {
  id: 'd_nb_sable', owner: 'npc_nb_08',
  start: [{ if: { item: 'k_sable_contract' }, node: 'held' }, { if: { flag: 'nb_sable_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    intro: {
      text: 'A young woman in a cage, as far off the cot as it lets her get, who looks at you the way the lots look at the crowd: as a sum. "Sixty. I heard him. If you\'ve sixty, don\'t stand there being sorry about it."',
      effects: [{ set: 'nb_sable_met' }],
      passives: [{ if: { flag: 'rd_wren_met' }, attr: 'senses', dc: 7, text: 'A burn scar on the inside of her left forearm, old, the shape of a hand that grabbed. Wren has one like it, on her left hand.', effects: [{ lead: 'l_sable' }, { learn: 'sable_is_wren_sister' }] }],
      options: [
        { id: 'sable.name', text: 'Your name?', next: 'name', once: true },
        { id: 'sable.wren', text: 'Wren.', if: { inParty: 'npc_rd_03' }, next: 'wren', once: true },
        { id: 'sable.sister', text: 'You\'ve a sister. A scout, with the Dogs.', if: { all: [{ knows: 'sable_is_wren_sister' }, { not: { inParty: 'npc_rd_03' } }] }, next: 'sister', once: true },
        bye,
      ],
    },
    again: { text: '"Still sixty."', again: 'She has her arms folded again. "Sixty," she says, to the bars.', options: [{ id: 'sable.name.again', text: 'Your name?', if: { not: { seen: 'sable.name' } }, next: 'name' }, { id: 'sable.wren.again', once: true, text: 'Wren.', if: { all: [{ inParty: 'npc_rd_03' }, { not: { seen: 'sable.wren' } }] }, next: 'wren' }, { id: 'sable.sister.again', text: 'You\'ve a sister.', if: { all: [{ knows: 'sable_is_wren_sister' }, { not: { inParty: 'npc_rd_03' } }, { not: { seen: 'sable.sister' } }] }, next: 'sister' }, bye] },
    name: { text: '"Sable. Calloway, if the paper wants it. My brother signed for a bike and rode it away and the paper doesn\'t care who signed." She looks at the chalk board. "I had a sister. Everyone had a sister once."', effects: [{ learn: 'sable_name' }, { learn: 'sable_story' }], options: [bye] },
    wren: {
      text: 'Wren has not said a word since the block came in sight. Now she steps up to the cage and says, "Sable," and the girl in the cage looks up and says nothing at all for a long time, and then, "You left," and Wren says, "I know," and that is all either of them can manage.',
      effects: [{ lead: 'l_sable' }, { learn: 'sable_is_wren_sister' }, { set: 'wren_found_sable' }, { approval: { companion: 'npc_rd_03', by: 15 } }, { memory: { npc: 'npc_rd_03', tag: 'found_sable', valence: 20, strength: 90 } }],
      options: [{ text: '(Give them a minute.)', exit: true }],
    },
    sister: { text: 'Something goes across her face and is put away. "Wren." Not a question. "Is she alive?" You tell her. "Then she can come and buy me herself." But she has turned so you cannot see her eyes.', effects: [{ learn: 'sable_knows_wren' }], options: [bye] },
    held: {
      text: [
        { if: { inParty: 'npc_rd_03' }, text: 'You hold her paper. Wren is looking at you, not at her sister.' },
        { text: 'You hold her paper. She has seen the thumb-print on it and has stopped looking at you as a sum and started looking at you as weather.' },
      ],
      options: [
        { id: 'sable.free', text: '(Give her the contract.) It\'s yours. Tear it.', effects: [{ take: 'k_sable_contract' }, { set: 'nb_sable_outcome', value: 'freed' }, { set: 'nb_sable_settled' }, { set: 'nb_sable_freed' }, { decision: { id: 'nb_sable_freed', text: 'I put Sable Calloway\'s debt contract in her own hands at the Ninebridge block.' } }, { approval: { companion: 'npc_rd_03', by: 30 } }, { approval: { companion: 'npc_nb_03', by: 10 } }, { memory: { npc: 'npc_nb_08', tag: 'freed_me', valence: 40, strength: 100 } }, { xp: 100 }], next: 'freed' },
        { id: 'sable.keep', text: '(Keep it.) You work for me until it clears.', effects: [{ set: 'nb_sable_outcome', value: 'kept' }, { set: 'nb_sable_settled' }, { set: 'nb_sable_kept' }, { approval: { companion: 'npc_rd_03', by: -35 } }, { approval: { companion: 'npc_nb_03', by: -10 } }, { memory: { npc: 'npc_nb_08', tag: 'kept_me', valence: -40, strength: 100 } }], next: 'kept' },
        { text: '(Not yet.)', exit: true },
      ],
    },
    freed: { text: [
      { if: { inParty: WREN }, text: 'She tears it in half and in half again, slowly, as if it might be a trick, and then she is standing outside the cage with four pieces of paper in her fist. She looks at Wren. "I was going to come and find you," she says. "I had a speech."\n\n"Say it in Shale," says Wren. "I\'ll come and hear it."\n\nThe girl thinks about that, and nods once, like someone signing. "Bring a bottle," she says. "It\'s a long one." And she goes up the ramp by herself, because she can.' },
      { if: { knows: 'sable_knows_wren' }, text: 'She tears it in half and in half again, slowly, as if it might be a trick, and then she is standing outside the cage with four pieces of paper in her fist and nowhere to put them. "I\'ll be in Shale," she says. "You can tell her that, your scout. She can come and find me, this time." She does not thank you; she has decided not to. Then, at the ramp, she does, without turning round.' },
      { text: 'She tears it in half and in half again, slowly, as if it might be a trick, and then she is standing outside the cage with four pieces of paper in her fist and nowhere to put them. "I\'m going down the road," she says. "To Shale. There was a sister." She does not thank you; she has decided not to. Then, at the ramp, she does, without turning round.' },
    ], interject: [
      { companion: WREN, text: 'Wren watches her all the way to the ramp. "Four pieces," she says at last, to nobody. "She always tore things in four."' },
      { companion: ODILE, text: '"Paper is only paper," Odile says softly, "until somebody tears it." She looks pleased, and tries not to.' },
      { companion: ASH, text: '"Good," Ash says, the way he says it to a row that came up.', effects: [{ approval: { companion: ASH, by: 5 } }] },
    ], options: [{ text: '(Let her go.)', exit: true }] },
    kept: { text: [
      { if: { inParty: WREN }, text: 'She takes the blanket off the cot and folds it and does not look at you, or at her sister. "Where do you sleep? I\'ll keep it." Her voice is level. Wren has already gone. You can see her back, a long way down the deck, not hurrying, and nobody finds her until morning.' },
      { text: 'She takes the blanket off the cot and folds it and does not look at you. "Where do you sleep? I\'ll keep it." Her voice is level.' },
    ], interject: [
      { companion: TAMSIN, if: { inParty: WREN }, text: '"You bought a person," Tamsin says. It isn\'t a question, and she doesn\'t wait for an answer; she walks off after Wren.', effects: [{ approval: { companion: TAMSIN, by: -10 } }] },
      { companion: TAMSIN, if: { not: { inParty: WREN } }, text: '"You bought a person," Tamsin says. It isn\'t a question. She takes the other end of the blanket out of the girl\'s hands and folds it with her, and goes on not looking at you.', effects: [{ approval: { companion: TAMSIN, by: -10 } }] },
      { companion: ILYA, text: '"Right," Ilya says, and that is all he says for the rest of the day.', effects: [{ approval: { companion: ILYA, by: -5 } }] },
      { companion: ASH, text: '"You bought a person, friend," Ash says. "Hold the paper, then. Feel what it weighs."', effects: [{ approval: { companion: ASH, by: -10 } }] },
    ], options: [{ text: '(Go.)', exit: true }] },
  },
};

// ---------------------------------------------------------------- the stalls

export const d_nb_oyo: DialogueDef = {
  id: 'd_nb_oyo', owner: 'npc_nb_09',
  start: [{ node: 'intro' }],
  nodes: {
    intro: { text: '"Guns, cells, and things that were somebody\'s." A broad woman behind a counter of oiled steel, a machine pistol slung and a boxed something under the counter she does not mention. "Guild price on the sign; your price on your face."', again: 'Oyo looks you over again and revises the price on your face. "Well?"', options: [{ text: 'Let\'s see.', effects: [{ event: 'barter' }], exit: true, repeat: true }, { id: 'oyo.chrome', text: 'What\'s in the box?', next: 'chrome', once: true }, bye] },
    chrome: { text: '"Chrome. Concern-made, sealed, a leg that doesn\'t tire. I don\'t fit it; the Sink has people for that, or the Mender in Shale if you\'re going back." She does not open the box. "Ask when you\'ve the coin. Everyone asks before."', effects: [{ learn: 'oyo_chrome' }], options: [bye] },
  },
};

export const d_nb_pim: DialogueDef = {
  id: 'd_nb_pim', owner: 'npc_nb_10',
  start: [{ node: 'intro' }],
  nodes: {
    intro: { text: '"Water, jerky, tins. Fruit from Openfield when the Choir sends it, and they haven\'t — blight, they say, or the guild says it for them." An old man with a goatee and a tin cup. "Eat something. You look like a forecast."', again: '"Still no fruit." Gunnar rattles the tin cup. "Still tins."', effects: [{ learn: 'openfield_blight_heard' }], options: [{ text: 'Let\'s see.', effects: [{ event: 'barter' }], exit: true, repeat: true }, bye] },
  },
};

// ---------------------------------------------------------------- papers

export const d_nb_futures_read: DialogueDef = {
  id: 'd_nb_futures_read', owner: 'narrator',
  start: [{ node: 'look' }],
  nodes: {
    look: {
      text: 'Guild paper, wax, the half-moon. On the outside: LOT 3 — NINEBRIDGE — DAY 2. Odile said the seal is the product. Opened, it is only news.',
      again: 'LOT 3 — NINEBRIDGE — DAY 2, under the half-moon, unbroken.',
      options: [
        { id: 'futures.open', text: '(Break the seal.)', effects: [{ take: 'k_futures_paper' }, { give: 'k_strike_sheet' }, { learn: 'nb_sheet_strike' }, { lead: 'l_strike_forecast' }, { xp: 30 }], next: 'read' },
        { text: '(Keep it sealed.)', exit: true },
      ],
    },
    read: { text: 'NINEBRIDGE — PORTERS\' STOPPAGE — ENDS THIRD DAY, STRAPS ON, TERMS UNCHANGED. Dated the day before the porters sat down. The hand is not the clerk\'s; it is nobody\'s — too even, every letter the same.', options: [{ text: '(Fold it.)', exit: true }] },
  },
};

export const d_packet_read: DialogueDef = {
  id: 'd_packet_read', owner: 'narrator',
  start: [{ if: { flag: 'packet_opened' }, node: 'opened' }, { node: 'sealed' }],
  nodes: {
    sealed: {
      text: 'Oilcloth, wax, the guild\'s half-moon. Lighter than it should be. The clerk at Tollhouse 9 said: opened, the bearer owes a sum nobody has.',
      again: 'The packet, sealed. Still lighter than it should be.',
      options: [
        { id: 'packet.open', text: '(Break the seal.)', effects: [{ set: 'packet_opened' }, { learn: 'packet_water' }, { lead: 'l_packet_water' }, { decision: { id: 'packet_opened', text: 'I broke the seal on the guild\'s packet and read it.' } }, { xp: 20 }], next: 'opened' },
        { text: '(Leave it sealed.)', exit: true },
      ],
    },
    opened: { text: 'One sheet. SHALE — WATER — 0.62 — and a date a month after you stood at Dry Wells, and a sum, and no signature, in a hand too even to be a hand. A schedule for a town\'s thirst, sold in advance to whoever wanted to know.', again: 'SHALE — WATER — 0.62, in a hand too even to be a hand.', options: [{ text: '(Fold it.)', exit: true }] },
  },
};

export const NINEBRIDGE_DIALOGUES: DialogueDef[] = [
  d_nb_toll, d_nb_toll_warden, d_nb_rates, d_nb_strike_sign, d_nb_voss,
  d_nb_span_sign, d_nb_hall_sign, d_nb_planks, d_nb_dust_table, d_nb_lazlo, d_nb_berth, d_nb_berth_b, d_nb_odile,
  d_nb_floor_door, d_nb_floor_door_n, d_nb_office_door, d_nb_clerk, d_nb_board, d_nb_ledgers, d_nb_sarr, d_nb_captain,
  d_nb_lots, d_nb_fen, d_nb_sable, d_nb_oyo, d_nb_pim, d_nb_futures_read, d_packet_read,
];
