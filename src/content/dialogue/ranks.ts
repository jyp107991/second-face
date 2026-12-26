import type { DialogueDef, NodeDef, OptionDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';
import { legs, STOPS } from './caravan';

/**
 * What a rank in a faction is worth in talk (DESIGN §2d): who gives each rank and what for, and the doors, beds, rides and
 * services a rank opens (the texts of the ranks themselves are in ../factions/index.ts; the stores in ../factions/stores.ts; what the
 * rules read is in the Unity project, Core/World/Ranks.cs). Written here in one place and laid over the finished trees, so that a
 * tree is not edited for every faction that has something to say in it.
 *
 * Every rank has a way to it, no rank is needed for the story, and whoever hands one out says first what it costs.
 */

const R = (faction: string, rank?: string): Cond => ({ member: faction, ...(rank ? { rank } : {}) });
const NOT = (c: Cond): Cond => ({ not: c });
const ALL = (...all: Cond[]): Cond => ({ all });
const ANY = (...any: Cond[]): Cond => ({ any });
const F = (flag: string, eq?: string): Cond => (eq === undefined ? { flag } : { flag, eq });
const RESPECT = (faction: string, respect: number): Cond => ({ rep: { faction, respect } });
/** Holds `from` and not yet `to` (from: any rank when omitted). */
const NEXT = (faction: string, to: string, from?: string): Cond => ALL(R(faction, from), NOT(R(faction, to)));

const GO: OptionDef = { text: 'That\'s all.', exit: true };
const NO: OptionDef = { text: 'Not today.', exit: true };
const REST = (id: string, text: string, when: Cond): OptionDef => ({ id, text, if: when, effects: [{ event: 'camp' }], exit: true, repeat: true });
const raise = (faction: string, rank: string): Effect => ({ promote: { faction, rank } });

/** Options (and the nodes they lead to) laid into trees: `at` says in which nodes of which tree, before the node's way out. */
interface Laid { at: Record<string, string[]>; options: OptionDef[]; nodes?: Record<string, NodeDef> }

/** A rank offered: what it costs is said before it is taken. */
const offer = (at: Laid['at'], o: { id: string; when: Cond; ask: string; says: string; take: string; faction: string; rank: string; then: string; also?: Effect[] }): Laid => ({
  at,
  options: [{ id: o.id, text: o.ask, if: o.when, next: `${o.rank}_offer`, repeat: true }],
  nodes: {
    [`${o.rank}_offer`]: { text: o.says, again: o.says, options: [{ id: `${o.id}.yes`, text: o.take, next: `${o.rank}_given` }, NO] },
    [`${o.rank}_given`]: { text: o.then, effects: [{ enlist: o.faction, rank: o.rank }, ...(o.also ?? [])], options: [GO] },
  },
});

/** A rank given to somebody who has earned it. */
const given = (at: Laid['at'], o: { id: string; when: Cond; ask: string; says: string; faction: string; rank: string; way?: string }): Laid => ({
  at,
  options: [{ id: o.id, text: o.ask, if: o.when, next: `${o.rank}_given`, repeat: true }],
  nodes: { [`${o.rank}_given`]: { text: o.says, effects: [raise(o.faction, o.rank), { xp: 60 }], options: [{ text: o.way ?? 'That\'s all.', exit: true }] } },
});

// ---- who gives a rank, and what for

const ADA = { d_sh_ada: ['again'] };
const UNFITTED: Cond = NOT({ any: (['eyes', 'neural', 'armL', 'armR', 'legs', 'spine', 'skin', 'organs'] as const).map((chromeSlot) => ({ chromeSlot })) });

const GIVEN: Laid[] = [
  // Shale's militia
  offer({ d_sh_issa: ['intro'] }, {
    id: 'issa.join', faction: 'shale_militia', rank: 'volunteer',
    when: ALL(NOT(R('shale_militia')), ANY(F('militia_drilled'), { knows: 'issa_counts_you' })),
    ask: 'You count rifles. Count mine.',
    says: '"Volunteer. No pay. You turn out when the bell goes." She has the armband in her pocket and leaves it there a moment. "You can\'t wear this and run with the Dogs. Shale won\'t have it, and neither will they."',
    take: '(Take the armband.)',
    then: '"Locker\'s inside the office, on the left. What\'s in it is for whoever is on the wall, and that\'s you now. Mags and Pardo knock a bit off for the band." She looks at how you have tied it. "Other arm. That\'s your trigger arm."',
  }),
  given(ADA, {
    id: 'ada.deputy', faction: 'shale_militia', rank: 'deputy',
    when: ALL(NEXT('shale_militia', 'deputy'), ANY(F('tribute_resolved'), { standing: { settlement: 'shale', gte: 15 } })),
    ask: 'I wear the armband. What else is there?',
    says: '"This." It is a badge, with somebody\'s name filed off the back. "Deputy. People in the Sallow know what it is, the ones who don\'t like it best of all. If it comes to guns, say who you are first. Now and then somebody listens." She pushes it across the desk with one finger. "It won\'t stop them twice."',
    way: '(Pin it on.)',
  }),
  given(ADA, {
    id: 'ada.hand', faction: 'shale_militia', rank: 'hand',
    when: ALL(NEXT('shale_militia', 'hand', 'deputy'), ANY(F('jonah_lived'), F('hound_for_shale'), { standing: { settlement: 'shale', gte: 30 } })),
    ask: 'What does Shale still need?',
    says: '"A second pair of these." She holds up her hands. "You say so, and the rifles move. No waiting for me. And the town pays ten Tolls for every raider in the Sallow who is dead or has given up, because it is cheaper than burying ours." She puts her hands down again. "Sheriff\'s Hand. It isn\'t an honour. It\'s a job."',
    way: 'I\'ll do it.',
  }),

  // the Rust Dogs
  offer({ d_rd_kessler: ['menu'] }, {
    id: 'kessler.join', faction: 'rust_dogs', rank: 'prospect',
    when: ALL(NOT(R('rust_dogs')), NOT(F('tribute_fight')), ANY(F('rd_terms_carried'), F('rd_raid_agreed'), RESPECT('rust_dogs', 10))),
    ask: 'I could run with you.',
    says: '"You could." He looks at your boots, and then at your hands. "Prospect. You eat out of the hall crate and you carry what you\'re told to. If you\'re wearing Shale\'s cloth you\'re not wearing it tomorrow; I don\'t share, and their sheriff doesn\'t either."',
    take: 'I\'ll carry.',
    then: '"Crate\'s open. Close it after you." He raises his voice, not much, and the hall stops to hear it. "This one\'s a prospect. Nobody shoots it."',
  }),
  offer({ d_rd_vasha: ['menu', 'after_coup', 'leads'] }, {
    id: 'vasha.join', faction: 'rust_dogs', rank: 'prospect',
    when: ALL(NOT(R('rust_dogs')), NOT(F('tribute_fight')), ANY(F('rd_terms_carried'), F('rd_raid_agreed'), F('rd_coup'), RESPECT('rust_dogs', 10))),
    ask: 'I could run with you.',
    says: '"You already do. You just haven\'t been told what to carry." She is pleased, and lets you see it. "Prospect. The hall crate is yours to eat out of. The militia\'s cloth isn\'t yours to wear, if you had any; Shale will hear by morning."',
    take: 'I\'ll carry.',
    then: '"Then carry." She tells the yard your name, once, the way you would tell a dog. "They\'ll know it by dark."',
  }),
  given({ d_rd_kessler: ['menu'], d_rd_vasha: ['menu', 'after_coup', 'leads'] }, {
    id: 'dogs.dog', faction: 'rust_dogs', rank: 'dog',
    when: ALL(NEXT('rust_dogs', 'dog'), ANY(F('th_raided'), RESPECT('rust_dogs', 25))),
    ask: 'I\'ve carried enough.',
    says: '"Dog, then." It is said to the whole camp, and the camp bangs on whatever is nearest. Somebody shows you how to hold a pipe so that it doesn\'t come back at you. "The scouts will know you on the road. Jack will take a tenth off and swear about it."',
  }),
  given({ d_rd_kessler: ['menu'] }, {
    id: 'kessler.lieutenant', faction: 'rust_dogs', rank: 'lieutenant',
    when: ALL(NEXT('rust_dogs', 'lieutenant', 'dog'), ANY(F('warned_kessler'), RESPECT('rust_dogs', 40))),
    ask: 'You need somebody who tells you things.',
    says: '"I had one. She told me what she liked." He turns his cup round once. "Lieutenant. When you shout, they come; don\'t shout for nothing, I only have so many. Jack\'s shelf is open to you. He\'ll say it isn\'t."',
  }),
  given({ d_rd_vasha: ['after_coup', 'leads'] }, {
    id: 'vasha.lieutenant', faction: 'rust_dogs', rank: 'lieutenant',
    when: NEXT('rust_dogs', 'lieutenant', 'dog'),
    ask: 'You\'ll want a second.',
    says: '"I was a second. Look how that went." She thinks about it for less time than she lets you see. "Lieutenant. When you shout, they come. Jack\'s shelf is open to you; tell him I said so, and then tell him who I am."',
  }),

  // the Tollmen
  given({ d_nb_sarr: ['again'] }, {
    id: 'sarr.factor', faction: 'tollmen', rank: 'factor',
    when: ALL(NEXT('tollmen', 'factor', 'hand'), ANY(F('nb_packet_served'), F('nb_rook_reported'), RESPECT('tollmen', 30))),
    ask: 'What does a hand have to do to be a factor?',
    says: '"Be worth more than it costs." She turns the ledger round so that you can read your own line in it. It is in credit. "Factor. The guild\'s boards will hold a paper back for you, the vault here opens, and there is a berth at Four Ways with nobody\'s name on it. You buy at four-fifths." She turns the ledger back. "Don\'t thank me. It\'s arithmetic."',
  }),
  given({ d_nb_sarr: ['again'] }, {
    id: 'sarr.circle', faction: 'tollmen', rank: 'circle',
    when: ALL(NEXT('tollmen', 'circle', 'factor'), ANY(F('bw_static', 'sold'), RESPECT('tollmen', 50))),
    ask: 'What comes after factor?',
    says: '"Sit down." Nobody is asked to sit in this office. "There are five people I stop counting for. Now there are six. The guild\'s guards will be told your face; if there is shooting where they stand, they will shoot for it." The pen again. "You may get up."',
  }),

  // the Choir
  given({ d_of_petra: ['again'] }, {
    id: 'petra.unwritten', faction: 'choir', rank: 'unwritten',
    when: ALL(NEXT('choir', 'unwritten', 'sibling'), ANY(F('unwritten_met'), F('of_blight_outcome', 'unwritten'))),
    ask: 'I\'d like to be where nothing is written down.',
    says: '"Then nothing will be." She doesn\'t lower her voice; she only stops feeding the fire. "What people see you do, they\'ve seen, and you\'ll answer to them for it. But it won\'t travel. We have friends who carry the news, and friends who lose it." She picks up the next stick. "Nobody will call you by it. That\'s the whole of it."',
  }),

  // the Wardens (never one whom the Choir calls brother or sister: that would cost more than the coat)
  offer({ d_md_lowe: ['again'] }, {
    id: 'lowe.warden', faction: 'wardens', rank: 'warden',
    when: ALL(NEXT('wardens', 'warden'), NOT(F('sky_rite')), NOT(R('choir', 'sibling')), ANY({ knows: 'md_lowe_offer' }, F('md_fines_paid'))),
    ask: 'The schedule says you recruit.',
    says: '"It does." He takes a card from the drawer and squares it on the desk. "A grey coat, and the schedule under it. Inside these walls people stop when you tell them to, once. The gate locker and the clinic locker are yours to draw on." The card stays where it is. "The Choir will put you out of their halls for it, and so will any gang whose sign you carry. That is not a clause. It is only true."',
    take: '(Sign the card.)',
    then: '"Warden." He says it as if checking it against something. "If you have to choose between the clause and the person, choose slowly. I am told I do."',
  }),
  given({ d_md_lowe: ['again'] }, {
    id: 'lowe.sergeant', faction: 'wardens', rank: 'sergeant',
    when: ALL(NEXT('wardens', 'sergeant', 'warden'), ANY({ knows: 'lowe_heard_verdict' }, { knows: 'lowe_heard_ruling' }, F('sk_variance_lowe'))),
    ask: 'I\'d like people behind me when I say it.',
    says: '"I would like that too." It takes him a moment to find the form, because he has not filled in one of these for some time. "Sergeant. Any warden in sight of you stands with you. The armoury is signed out to your name, here and in the Spire." He blots it. "Talk first. They will be watching how you do it."',
  }),
  given({ d_ca_court: ['bench'] }, {
    id: 'three.deputy', faction: 'wardens', rank: 'deputy_assessor',
    when: ALL(NEXT('wardens', 'deputy_assessor', 'sergeant'), { flag: 'ca_cases_heard', gte: 3 }),
    ask: 'I\'ve spoken in three cases. Do I have to stand out here?',
    says: '"No." Something behind the bench unlocks. "Three rulings stand in the register with your name against the ground. The schedule permits an assessor a deputy; the entry has been blank since the schedule was written. A deputy\'s ground is read as if it had been argued well." A click. "It is still better to argue it well."',
  }),

  // the Tenured
  given({ d_cr_celestine: ['after'] }, {
    id: 'celestine.house', faction: 'tenured', rank: 'house',
    when: ALL(NEXT('tenured', 'house'), F('cr_chair', 'vane')),
    ask: 'You have the Chair. What do I have?',
    says: '"A place at this table, which is what everyone in this room has been trying to buy all evening." She moves a cup one place along. "House Vane. The guards at the door will know it before you have crossed the floor; if anyone up here lifts a hand to you, they lift it to them. The shelf by the window is where we keep what we owe people. Take something."',
  }),
  given({ d_cr_honora: ['after'] }, {
    id: 'honora.house', faction: 'tenured', rank: 'house',
    when: ALL(NEXT('tenured', 'house'), F('cr_chair', 'ashby')),
    ask: 'You have the Chair. What do I have?',
    says: '"The name, if you want it." She does not make it sound like a gift. "House Ashby-Crane, by standing. The guards up here are told tonight; they will stand where you stand. And there is a shelf in the hall of things we were given and never used. Use them."',
  }),

  // the gangs
  given({ d_bw_jax: ['after'] }, {
    id: 'jax.captain', faction: 'gilt', rank: 'captain',
    when: ALL(NEXT('gilt', 'captain', 'crew'), F('bw_turf', 'gilt')),
    ask: 'Who gives the orders here now?',
    says: '"Pip." It comes out too fast. He looks at the chain, and at the people holding it, who are looking at you. "You. Pip says you. Captain. If it kicks off, they go where you go; I\'ll tell them." He writes it on the slate, in gold, and spells it nearly right.',
  }),
  given({ d_bw_verity: ['after'] }, {
    id: 'verity.voice', faction: 'saints', rank: 'crew',
    when: ALL(NEXT('saints', 'crew'), F('bw_static', 'kept')),
    ask: 'I kept her out of their files.',
    says: '"You did. So she\'ll talk to you." Verity gives you a wire with a bead of solder at one end, for the ear. "It hears the roads in and out of the city: engines, boots, somebody lying down in a ditch and thinking nobody can hear them. If there is something waiting for you, you\'ll know before it does." She closes your hand on it. "Voice."',
  }),
  given({ d_bw_verity: ['after'] }, {
    id: 'verity.choirmaster', faction: 'saints', rank: 'captain',
    when: ALL(NEXT('saints', 'captain', 'crew'), { knows: 'verity_season' }),
    ask: 'How far out does it hear?',
    says: '"As far as you want it to. Most people stop at the walls because they\'re frightened of the rest." She turns one dial on every radio on the shelf, one after another, a hair to the left, and the hiss drops. "There. All of it. Every road there is." She steps back from the shelf and leaves the place in front of it to you. "Choirmaster. It only means you listen first."',
  }),
  given({ d_bw_nell: ['again'], d_sk_dray: ['held'] }, {
    id: 'pale.kin', faction: 'pale', rank: 'crew',
    when: ALL(NEXT('pale', 'crew'), UNFITTED, ANY(F('sk_pumps', 'seized'), F('bw_turf', 'peace'))),
    ask: 'Is a painted hand all there is to it?',
    says: '"No." She turns your hand over and looks at the other side of it, the side without paint. "Kin. You sleep where we sleep, and if you\'re cut we close it, and nobody writes down what it cost. You don\'t ask. You just come in." She gives you the hand back. "Don\'t knock. We hate knocking."',
  }),
  given({ d_bw_nell: ['again'] }, {
    id: 'pale.elder', faction: 'pale', rank: 'captain',
    when: ALL(NEXT('pale', 'captain', 'crew'), UNFITTED, F('bw_turf', 'peace')),
    ask: 'Three crews at one table, and nobody dead.',
    says: '"I was there." It is a while before she says the next thing. "The old ones talked. They want somebody who can sit at a table. I can\'t; I look at people\'s eyes for the seams." She takes the paint tin and puts it down in front of you. "Elder. If it comes to machetes, ours are yours."',
  }),
  given({ d_bw_dagmar: ['after'] }, {
    id: 'dagmar.captain', faction: 'rustmouths', rank: 'captain',
    when: ALL(NEXT('rustmouths', 'captain', 'crew'), F('bw_turf', 'rustmouths')),
    ask: 'Corvo has one pair of hands.',
    says: '"And he\'s tired of them." She writes in the ledger while she talks. "Boss\'s Hand. You lift, they lift. Whoever\'s on the chain or in the yard when somebody starts something, they\'re with you, and the chop-shop locker\'s on your key." She blows on the ink. "It was a union once. A hand meant a vote. I\'d like that back, some day."',
  }),

  // the Shift and the Concern
  given({ d_hs_maren: ['won'] }, {
    id: 'maren.committee', faction: 'the_shift', rank: 'committee',
    when: ALL(NEXT('the_shift', 'committee', 'steward'), ANY(F('hs_scrip', 'par'), F('hs_scrip', 'cut'), F('hs_nils', 'freed'))),
    ask: 'Is there a chair at that table?',
    says: '"There\'s a bench." She moves along it. "Committee. We set the rate, so from today you\'re paid it: anything off a board from here to the Works, a quarter over what\'s written. If they won\'t pay you they\'re not paying us, and they know how that goes." She slides you the ledger. "Read it first. Then sign. We\'re not them."',
  }),
  offer({ d_hc_soto: ['again', 'chairs'] }, {
    id: 'soto.tenure', faction: 'concern', rank: 'tenure',
    when: ALL(NEXT('concern', 'tenure', 'contract'), F('hc_offer', 'accepted')),
    ask: 'A seat in waiting. What is it while it waits?',
    says: '"Tenure." She has the paper ready, which tells you how long she has had it ready. "No term, no renewal. The greys answer to you as they answer to me, the Chair\'s door is not locked to you, and nor is anybody\'s pass, if you ask me for it. In the Skirts they will spit when you go by. I would, if I were them."',
    take: '(Sign.)',
    then: 'She reads your name upside down as you write it, and puts the cap back on her own pen. "Colleague," she says, and does not seem to like how easily it comes.',
  }),

  // the Wheel and the Menders
  given({ d_wh_sefa: ['again'] }, {
    id: 'sefa.kin', faction: 'wheel', rank: 'roadkin',
    when: ALL(NEXT('wheel', 'roadkin'), ANY({ quest: 'q_a1_escort', status: 'done' }, { standing: { settlement: 'wheel', gte: 10 } }, RESPECT('wheel', 10))),
    ask: 'When does a guest stop being a guest?',
    says: '"When somebody says kin and nobody says no." She waits. The fire talks. Nobody says no. "Road-kin. There is a place on a wagon for you, here or from Ruth\'s post in Shale, wherever we go, and we go most places. You share the road, you pay what you owe, and you don\'t steal from us. That\'s all the law there is."',
  }),
  given({ d_wh_sefa: ['again'] }, {
    id: 'sefa.born', faction: 'wheel', rank: 'wheelborn',
    when: ALL(NEXT('wheel', 'wheelborn', 'roadkin'), { knows: 'sefa_son' }, ANY({ knows: 'axle_fixed' }, { knows: 'axle_lifted' }, RESPECT('wheel', 14))),
    ask: 'You had a town once.',
    says: '"I was born on a wagon. Then I had a town. Then I was born on a wagon again." She takes a brand out of the fire, blows it to a coal and touches it to the rim of the wheel you are leaning on; there are a great many marks there already. "You can be born twice. That one is you. Whoever is hurt among yours, bring them to any fire of ours, and we will sit up with them."',
  }),
  {
    at: { d_sk_ocho: ['again'] },
    options: [{
      id: 'ocho.mender', text: '(Hold the clamp. Close.) Let me finish this one.', if: ALL(NEXT('menders', 'mender'), F('sk_organ_fitted')),
      check: { skill: 'medicine', dc: 60 }, next: 'mender_given', fail: 'mender_not_yet', repeat: true,
    }],
    nodes: {
      mender_given: {
        text: 'He watches your hands and not the patient, all the way to the last stitch. Then he washes his own, although he has touched nothing. "Mender." It is the only word he gives you for it. After a time there are some more. "None of us charges another. Yusra in Shale, Ostrander in the Skirts; say Ocho held the lamp. The ones in white don\'t count. They send a bill."',
        effects: [raise('menders', 'mender'), { xp: 60 }, { time: 60 }], options: [GO],
      },
      mender_not_yet: { text: '"No." His hand is on top of yours, and the clamp has not moved. "Good. Not yet. Hold."', effects: [{ time: 60 }], options: [GO] },
    },
  },
];

// ---- what a rank opens in talk

const HEAL: Effect[] = [{ event: 'heal' }, { time: 45 }];
/** Healed by people who ask nothing for it, as often as it is needed. */
const healed = (at: Laid['at'], id: string, when: Cond, ask: string, says: string): Laid => ({
  at, options: [{ id, text: ask, if: when, next: 'rank_healed', repeat: true }],
  nodes: { rank_healed: { text: says, again: says, effects: HEAL, options: [{ text: 'Thank you.', exit: true, repeat: true }] } },
});

/** The Wheel takes its kin along: from its camp, and from its post in Shale. */
const RIDES = (from: string): OptionDef[] => ['shale', 'tollhouse', 'ninebridge', 'meridian', 'wheel'].filter((to) => to !== from).map((to) => {
  const on = to === 'wheel' ? { name: 'the Wheel', map: 'wheel', spawn: 'start' } : STOPS[to];
  const hours = 10 + (to === 'wheel' ? 0 : legs('shale', to).hours);
  return {
    id: `wheel.ride.${from}.${to}`, text: `(Get up on the wagon for ${on.name}.)`, if: { knows: `loc_${to}` },
    effects: [{ until: 6 }, { time: hours * 60 }, { set: `visited_${to}` }, { event: 'goto', data: { location: on.map, spawn: on.spawn } }], exit: true, repeat: true,
  };
});
const rides = (tree: string, node: string, from: string, says: string): Laid => ({
  at: { [tree]: [node] },
  options: [{ id: 'wheel.ride', text: 'Is there room on a wagon?', if: { ability: 'wheel_passage' }, next: 'wheel_rides', repeat: true }],
  nodes: { wheel_rides: { text: says, again: says, options: [...RIDES(from), { text: '(Stay.)', exit: true }] } },
});

const TICKET: Effect[] = [
  { give: 'k_pass_stamped' }, { set: 'th_admitted' }, { set: 'th_passed' },
  { decision: { id: 'th_ticket', text: 'I passed Tollhouse 9 on a guild ticket.' } }, { xp: 60 },
];

const OPENED: Laid[] = [
  { at: { d_rd_gate: ['intro'] }, options: [{ id: 'gate.dog', text: 'You know me.', if: { access: 'overpass_gate' }, next: 'in' }] },
  {
    at: { d_th_gate: ['intro', 'night'] },
    options: [{ id: 'gate.ticket', text: '(Show the guild\'s ticket.)', if: { access: 'toll_gate' }, effects: TICKET, next: 'ticket_ok' }],
    nodes: { ticket_ok: { text: '"Guild." She turns the ticket over, because she turns everything over, and the stamp comes down without a word about twenty Tolls. The highway runs on.', options: [{ text: '(Go through.)', exit: true }] } },
  },
  { at: { d_of_petra: ['again'] }, options: [REST('petra.bed', '(Sleep in the halls. Rest, mend, write.)', { access: 'openfield_halls' })] },
  healed({ d_sh_calla: ['menu'] }, 'calla.rite', ALL({ ability: 'sky_rite' }, F('calla_healed_today')), 'Again, Sister. All of us.',
    '"All of you, then." Clean water, the needle, the thing that stings. She doesn\'t count how often you have come. The Choir doesn\'t count, for its own.'),
  healed({ d_of_imre: ['again'] }, 'imre.rite', ALL({ ability: 'sky_rite' }, F('imre_healed_today')), 'Again, Sister. All of us.',
    '"You\'re of the house. Sit." She does the worst of you first and the loudest of you last. "South trough," she says to everyone, at the end.'),
  { at: { d_bw_shrine: ['shrine'] }, options: [REST('shrine.bed', '(Lie down among the radios. Rest, mend, write.)', { access: 'saints_shrine' })] },
  {
    at: { d_bw_hatch: ['hatch'] },
    options: [{ id: 'pale.hatch.down', text: '(Go down, and come up in the Sink.)', if: { access: 'pale_hatch' }, effects: [{ event: 'goto', data: { location: 'md_sink', spawn: 'from_market', minutes: 40 } }], exit: true, repeat: true }],
  },
  { ...healed({ d_bw_nell: ['again'], d_sk_dray: ['again', 'held'] }, 'pale.heal', { ability: 'pale_kin' }, '(Let the kin close what is open.)',
    'Boiled thread, a lamp, four hands that do not hurry. Nobody asks how you came by it. Somebody puts a cup down by your foot.') },
  { at: { d_bw_nell: ['again'], d_sk_dray: ['again', 'held'] }, options: [REST('pale.bed', '(Sleep where the kin sleep. Rest, mend, write.)', { ability: 'pale_kin' })] },
  {
    at: { d_bw_corvo: ['member'] },
    options: [{
      id: 'corvo.share', text: 'My share of the chain.', next: 'share', repeat: true,
      if: ALL({ ability: 'rustmouth_tolls' }, NOT(F('bw_chain_share')), NOT(F('bw_turf', 'gilt')), NOT(F('bw_turf', 'peace'))),
    }],
    nodes: {
      share: {
        text: 'He counts it out of a tobacco tin, forty, in small coin that has been in a great many hands. "Five a head, and a tenth to the mouths. Weigh\'s on Friday. There\'ll be more in the tin by then."',
        again: 'The tobacco tin again. Forty.',
        effects: [{ give: 'tolls', count: 40 }, { set: 'bw_chain_share' }, { after: { minutes: 7 * 1440, id: 'bw_chain_share', effects: [{ set: 'bw_chain_share', value: false }] } }],
        options: [GO],
      },
    },
  },
  { at: { d_hc_gate: ['arch'] }, options: [{ id: 'arch.term', text: '(Face the lens. You are on its books.)', if: ALL({ access: 'halcyon_gate' }, NOT({ item: 'k_hc_contract' })), next: 'citizen' }] },
  healed({ d_hs_lisle: ['again'], d_hc_arata: ['again'] }, 'concern.clinic', { access: 'halcyon_clinic' }, '(Show your number. Everybody on this side of the desk.)',
    'The number goes in, and after that nobody asks anything. Clean sheets, a light with no flicker in it, a needle you do not feel. What it would have cost is written at the foot of the form and struck through.'),
  { at: { d_hc_chairdoor: ['door'] }, options: [{ id: 'cd.tenure', text: '(Go in. The lens looks at you, and the lock turns.)', if: ALL({ access: 'halcyon_board' }, NOT(F('hc_chair_invited'))), effects: [{ event: 'goto', data: { location: 'hc_board', spawn: 'chair_room', minutes: 1 } }], exit: true, repeat: true }] },
  { at: { d_wh_sefa: ['again'] }, options: [REST('sefa.fire', '(Eat, and lie down by the fire. Rest, mend, write.)', { access: 'wheel_fire' })] },
  rides('d_wh_sefa', 'again', 'wheel', '"There is always room. There isn\'t always a seat." She points with the stick. "They go at first light. Tell the driver where."'),
  rides('d_sh_ruth', 'intro', 'shale', '"For kin? There\'s room between the salt and the letters." Ruth looks at the board and not at your purse. "First light. Where?"'),
  healed({ d_wh_sefa: ['again'], d_sh_ruth: ['intro'], d_re_wheel: ['trough', 'again'] }, 'wheel.rite', { ability: 'wheel_rite' }, '(Bring your hurt to the fire.)',
    'They make room, and somebody takes the first watch and somebody else the second. There is salt, and hot water, and an old song with a great many verses, so that you will not notice what the needle is doing. In the end you do not.'),
];

/** Checks a rank makes easier: every one of a tree, or the ones named. */
const EASIER: { tree: string; ids?: string[]; ability: string; dc: number; why: string }[] = [
  { tree: 'd_ca_court', ability: 'court_standing', dc: -30, why: 'An assessor\'s deputy is read as argued well' },
  { tree: 'd_cr_lectern', ability: 'crown_invitation', dc: -50, why: 'The houses hear a retainer out' },
  { tree: 'd_hc_soto', ids: ['soto.linh'], ability: 'board_audience', dc: -50, why: 'You have tenure; she signs' },
];

/** Meridian's trams: a citizen rides free. The fare stays for everybody else. */
const TRAM = /loop\.|^dk\.tram\./;
function free(o: OptionDef): OptionDef[] {
  const fare = o.effects?.find((e): e is { take: string; count?: number } => 'take' in e && e.take === 'tolls');
  if (!o.id || !TRAM.test(o.id) || !fare) return [o];
  const pays = (c: Cond) => 'item' in c && c.item === 'tolls';
  const rest = o.if && 'all' in o.if ? o.if.all.filter((c) => !pays(c)) : o.if && !pays(o.if) ? [o.if] : [];
  return [
    { ...o, if: ALL(...(o.if ? [o.if] : []), NOT({ access: 'loop_tram' })) },
    { ...o, id: `${o.id}.citizen`, text: (o.text as string).replace(/\(\d Tolls\)/, '(Free to a citizen)'), if: ALL(...rest, { access: 'loop_tram' }), effects: o.effects!.filter((e) => e !== fare) },
  ];
}

/** Lays all of it into the finished trees, in place: a tree told again in a later act has the nodes of the first telling (d_a3_ada has
 * d_sh_ada's), and goes on sharing them, the new ones with the old. */
export function ranked(trees: Record<string, DialogueDef>): Record<string, DialogueDef> {
  const tree = (id: string): DialogueDef => {
    if (!trees[id]) throw new Error(`ranks: no dialogue ${id}`);
    return trees[id];
  };
  for (const l of [...GIVEN, ...OPENED]) {
    // (the nodes of two things laid into one tree may bear one name: each keeps its own)
    const name = (n: string): string => (l.nodes?.[n] ? `${n}_${l.options[0].id!.replace(/\W/g, '_')}` : n);
    const to = (o: OptionDef): OptionDef => ({ ...o, ...(o.next ? { next: name(o.next) } : {}), ...(o.fail ? { fail: name(o.fail) } : {}) });
    const nodes = Object.fromEntries(Object.entries(l.nodes ?? {}).map(([n, node]) => [name(n), { ...node, options: node.options.map(to) }]));
    const laid = new Set<NodeDef>();
    for (const [id, hubs] of Object.entries(l.at)) {
      const d = tree(id);
      for (const t of Object.values(trees)) if (hubs.some((h) => Object.values(t.nodes).includes(d.nodes[h]))) Object.assign(t.nodes, nodes);
      hubs.forEach((hub, i) => {
        const n = d.nodes[hub];
        if (!n) throw new Error(`ranks: no node ${id}/${hub}`);
        if (laid.has(n)) return;
        laid.add(n);
        const last = n.options[n.options.length - 1];
        n.options.splice(last?.exit ? n.options.length - 1 : n.options.length, 0, ...l.options.map((o) => to(i ? { ...o, id: `${o.id}.${hub}` } : o)));
      });
    }
  }
  for (const e of EASIER) for (const n of Object.values(tree(e.tree).nodes)) {
    n.options = n.options.map((o) => (!o.check || (e.ids && !e.ids.includes(o.id ?? '')) ? o : { ...o, check: { ...o.check, mods: [...(o.check.mods ?? []), { if: { ability: e.ability }, dc: e.dc, why: e.why }] } }));
  }
  for (const d of Object.values(trees)) for (const n of Object.values(d.nodes)) if (n.options.some((o) => free(o).length > 1)) n.options = n.options.flatMap(free);
  return trees;
}
