import type { FactionDef } from '../../engine/world/factions';

/**
 * Joinable factions (DESIGN §2d). Ranks are ordered; perks accumulate. Initiation quest ids are filled in
 * as each faction's content lands (validated against QUESTS when set).
 *
 * What a rank gives is what its `gives` says, and nothing else. A flag is read by the rules (Core/World/Ranks.cs in the Unity project)
 * or asked for by an `ability` condition; an access id is asked for by an `access` condition (./stores.ts, ../dialogue/ranks.ts and the
 * trees); a price is taken by the merchants that carry the faction. At most one flat number to a rank.
 */
const F: FactionDef[] = [
  { id: 'shale_militia', name: 'Shale Militia', desc: 'The sheriff\'s volunteers. Shale\'s only law and most of its courage.', home: 'shale',
    ranks: [
      { id: 'volunteer', title: 'Volunteer', priceMul: 0.95, access: ['shale_armoury'],
        gives: 'Access to the militia locker in Shale. 5% discount with Mags and Old Pardo.', how: 'Help train the Shale militia, or earn Corporal Lind\'s trust, then speak to her.' },
      { id: 'deputy', title: 'Deputy', mods: [{ target: 'skill:firearms', add: 5 }], flags: ['militia_authority'],
        gives: '+5 Firearms. In the Sallow, negotiate with enemies once per combat.', how: 'Raise your reputation in Shale or settle the tribute, then speak to the sheriff.' },
      { id: 'hand', title: 'Sheriff\'s Hand', flags: ['frontier_justice'], priceMul: 0.9,
        gives: 'Nearby militia join your side in combat. 10 Tolls bounty for each raider defeated in the Sallow. 10% discount in Shale.', how: 'Reach a high reputation in Shale or complete a major quest for it, then speak to the sheriff.' },
    ], conflicts: ['rust_dogs'] },
  { id: 'rust_dogs', name: 'Rust Dogs', desc: 'Raiders of the overpass. Hungry, loyal, and not the worst thing on the road.', home: 'rustdogs',
    ranks: [
      { id: 'prospect', title: 'Prospect', access: ['overpass_gate'],
        gives: 'Free entry to the overpass. Access to the hall crate.', how: 'Work with the Rust Dogs or raise your reputation with them, then speak to Kessler or Vasha.' },
      { id: 'dog', title: 'Dog', mods: [{ target: 'skill:melee', add: 5 }], flags: ['dog_safe_passage'], priceMul: 0.9,
        gives: '+5 Melee. Rust Dog scouts no longer attack you on the road. 10% discount with Sallow Jack.', how: 'Join a Rust Dogs raid, or raise your reputation with them.' },
      { id: 'lieutenant', title: 'Lieutenant', flags: ['dog_command'], access: ['overpass_bus'],
        gives: 'Nearby Rust Dogs join your side in combat. Access to Jack\'s shelf.', how: 'Warn the Rust Dogs\' leader of a threat, or reach a high reputation with them.' },
    ], conflicts: ['shale_militia'] },
  { id: 'tollmen', name: 'Tollmen', desc: 'The guild that owns the roads, the bridges, the Line\'s tickets and everyone\'s debt.', home: 'tollhouse',
    ranks: [
      { id: 'ticket', title: 'Ticket-holder', paper: true, priceMul: 0.9, access: ['toll_gate'],
        gives: 'No toll at the Tollhouse gate. 10% discount with guild traders.', how: 'Complete a quest for the Tollmen.' },
      { id: 'hand', title: 'Factor\'s Hand', mods: [{ target: 'skill:barter', add: 5 }], flags: ['toll_exempt'], access: ['guild_lockers'],
        gives: '+5 Barter. Free travel by the Line, barges and guild caravans. Access to the guild lockers at the Tollhouse and on the bridge.', how: 'Save the Exchange money, then report to the Grand Factor.' },
      { id: 'factor', title: 'Factor', flags: ['futures_access'], priceMul: 0.8, access: ['exchange_vault', 'line_firstclass'],
        gives: 'One extra job on guild job boards. Access to the Exchange vault and a sleeper berth at Four Ways. 20% discount with the guild.', how: 'Do the Grand Factor a favour, or raise your reputation with the Tollmen.' },
      { id: 'circle', title: 'Grand Factor\'s Circle', flags: ['grand_factor_ear'],
        gives: 'Nearby guild guards join your side in combat.', how: 'Reach a very high reputation with the Tollmen, or bring the Grand Factor something she cannot buy.' },
    ], conflicts: ['choir', 'the_shift'] },
  { id: 'choir', name: 'Choir of the Open Sky', desc: 'Healers, farmers, open-sky burials. The sky keeps no books.', home: 'openfield',
    ranks: [
      { id: 'lay', title: 'Lay Healer', mods: [{ target: 'skill:medicine', add: 5 }], access: ['choir_store'],
        gives: '+5 Medicine. Access to the yard crate at Openfield.', how: 'Complete a quest for the Choir\'s healers.' },
      { id: 'sibling', title: 'Sister / Brother', flags: ['sky_rite'], priceMul: 0.85, access: ['openfield_halls'],
        gives: 'Free healing for your party from the Choir\'s healers. A bed and access to the store at Openfield. 15% discount with the Choir.', how: 'Attend the burial with Petra.' },
      { id: 'unwritten', title: 'Unwritten', flags: ['unwritten_sworn'],
        gives: 'Theft only affects your standing with witnesses, not your reputation.', how: 'Learn the Choir\'s secret, then speak to Petra.' },
    ], conflicts: ['tollmen', 'wardens'] },
  { id: 'wardens', name: 'Ledger\'s Wardens', desc: 'Meridian\'s law in grey. Fair by rule; deaf to need.', home: 'meridian',
    ranks: [
      { id: 'citizen', title: 'Citizen', paper: true, priceMul: 0.95, access: ['loop_tram'],
        gives: 'Free trams in Meridian. 5% discount at the Precinct.', how: 'Register as a citizen.' },
      { id: 'warden', title: 'Warden', flags: ['warden_authority'], access: ['precinct_station'],
        gives: 'In Meridian, negotiate with enemies once per combat. Access to the gate and clinic lockers at the Precinct.', how: 'Pay your fines or receive Captain Lowe\'s offer, then speak to the captain. Not available to Choir Sisters or Brothers.' },
      { id: 'sergeant', title: 'Sergeant', mods: [{ target: 'skill:speech', add: 5 }], flags: ['warden_command'], access: ['precinct_armoury'],
        gives: '+5 Speech. Nearby Wardens join your side in combat. Access to the armouries at the Precinct and the Spire.', how: 'Gain Captain Lowe\'s trust.' },
      { id: 'deputy_assessor', title: 'Assessor\'s Deputy', flags: ['court_standing'],
        gives: 'Checks in the Court of Accounts are 30 easier.', how: 'Argue three cases in the Court of Accounts.' },
    ], conflicts: ['choir', 'gilt', 'saints', 'pale', 'rustmouths'] },
  { id: 'tenured', name: 'Tenured', desc: 'The old families of the Crown: patrons, duellists, collectors.', home: 'meridian',
    ranks: [
      { id: 'client', title: 'Client', access: ['crown_lift'],
        gives: 'Free access to the Crown without an invitation.', how: 'Ask one of the houses to sponsor you.' },
      { id: 'retainer', title: 'Retainer', flags: ['crown_invitation'], access: ['crown_salons'],
        gives: 'Checks during house votes are 50 easier. Access to the kitchens and wine store at the Crown.', how: 'Bring a house something it could not obtain itself.' },
      { id: 'house', title: 'House Member', flags: ['tenured_standing'], access: ['crown_terraces'],
        gives: 'Nearby house guards join your side in combat. Access to the Shelf of Favours.', how: 'Support a house when it takes the Chair.' },
    ] },
  { id: 'gilt', name: 'Gilt', desc: 'Crown-born kids slumming in chrome.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Runner', access: ['gilt_stash'], gives: 'Access to the stash under the bar in Lantern Row.', how: 'Complete a favour for Pip.' },
      { id: 'crew', title: 'Crew', priceMul: 0.9, flags: ['gilt_fence'], gives: 'Pip buys any item, including stolen goods. 10% discount with Pip.', how: 'Help the Gilt take the bridge.' },
      { id: 'captain', title: 'Captain', flags: ['gang_command'], gives: 'Nearby Gilt join your side in combat.', how: 'Ensure the Gilt keep control of the bridge.' },
    ] },
  { id: 'saints', name: 'Saints of Static', desc: 'They hear voices in dead radios. Some of the voices are true.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Listener', access: ['saints_shrine'], gives: 'A bed at the shrine in Bridgeward.', how: 'Complete the radio vigil at the shrine after midnight.' },
      { id: 'crew', title: 'Voice', flags: ['saints_prophecy'], gives: 'Detect ambushes in advance on roads to and from Meridian.', how: 'Keep the Saints\' secret.' },
      { id: 'captain', title: 'Choirmaster', flags: ['saints_chorus'], gives: 'Detect ambushes in advance on every road.', how: 'Ask Verity about the signal.' },
    ] },
  { id: 'pale', name: 'Pale', desc: 'No chrome. Ever. They remember what the Scald did.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Sworn', access: ['pale_hatch'], gives: 'Use the Bridgeward hatch to enter the Sink, bypassing the gates.', how: 'Take the vow. You must have no implants.' },
      { id: 'crew', title: 'Kin', flags: ['pale_kin'], gives: 'Free healing and a bed among the Pale.', how: 'Side with the Pale in a major dispute. You must have no implants.' },
      { id: 'captain', title: 'Elder', flags: ['gang_command'], gives: 'Nearby Pale join your side in combat.', how: 'Negotiate peace between the crews of Bridgeward. You must have no implants.' },
    ] },
  { id: 'rustmouths', name: 'Rustmouths', desc: 'A salvage union that became a mob. Bridgeward is theirs.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Hauler', access: ['rustmouth_hall'], gives: 'No toll at the chain in Bridgeward. Access to the hall locker.', how: 'Pay Corvo\'s tithe, or bring him salvage.' },
      { id: 'crew', title: 'Mouth', priceMul: 0.9, flags: ['rustmouth_tolls'], gives: 'Collect 40 Tolls a week from Corvo while the Rustmouths hold the chain. 10% discount with Petrov.', how: 'Help the Rustmouths defend the chain.' },
      { id: 'captain', title: 'Boss\'s Hand', flags: ['gang_command'], access: ['rustmouth_shop'], gives: 'Nearby Rustmouths join your side in combat. Access to the chop-shop locker.', how: 'Ensure the Rustmouths keep control of the bridge.' },
    ] },
  { id: 'the_shift', name: 'Shift', desc: 'The Skirts\' miners\' union, and the nearest thing the Skirts has to a gang.', home: 'skirts', initiation: 'q_hs_cavein',
    ranks: [
      { id: 'member', title: 'Member', access: ['shift_hall'], gives: 'Access to the Shift\'s crate at Number Six.', how: 'Help with the dig at Number Six.' },
      { id: 'steward', title: 'Shop Steward', flags: ['shift_voice'], priceMul: 0.9, gives: 'One extra job on the Skirts job board. 10% discount with Rosa.', how: 'Help the Shift win its dispute.' },
      { id: 'committee', title: 'Committee', flags: ['shift_command'], gives: 'Jobs from boards in the Teeth pay 25% more.', how: 'Win a concession from the Concern for its workers.' },
    ],
    conflicts: ['concern', 'tollmen'] },
  { id: 'concern', name: 'Concern', desc: 'The last corporation. A contract, a clinic, a leash.', home: 'halcyon', initiation: 'q_hc_contract',
    ranks: [
      { id: 'probationary', title: 'Probationary', access: ['halcyon_gate'], gives: 'Access to the cable car from the Skirts and entry to Halcyon.', how: 'Sign an employment contract.' },
      { id: 'contract', title: 'Contract Citizen', priceMul: 0.85, access: ['halcyon_gardens', 'halcyon_clinic'],
        gives: 'Free healing for your party from Concern doctors. Access to the dispensary and garden stores. 15% discount at the company store.', how: 'Have a Concern implant installed, then register it with Dr Arata.' },
      { id: 'tenure', title: 'Tenure', flags: ['board_audience'], access: ['halcyon_board'],
        gives: 'Nearby Concern guards join your side in combat. Access to the Chair\'s office and the guests\' shelf. Soto approves your requests.', how: 'Accept the Board\'s offer, then speak to Soto.' },
    ],
    conflicts: ['the_shift', 'choir'] },
  { id: 'wheel', name: 'Wheel', desc: 'Nomad caravan families. Guests are fed; road-kin are trusted.',
    ranks: [
      { id: 'guest', title: 'Guest', access: ['wheel_fire'], gives: 'Free food and rest at the Wheel\'s camp.', how: 'Visit the Wheel\'s camp.' },
      { id: 'roadkin', title: 'Road-kin', priceMul: 0.85, flags: ['wheel_passage'], gives: 'Free travel on the Wheel\'s wagons from its camp and its post in Shale. 15% discount with the Wheel.', how: 'Travel with the Wheel, or raise your reputation with them.' },
      { id: 'wheelborn', title: 'Wheel-born', flags: ['wheel_rite'], gives: 'Free healing for your party at any Wheel camp.', how: 'Help a Wheel wagon on the road or raise your reputation with the Wheel, then speak to Sefa about her son.' },
    ] },
  { id: 'menders', name: 'Menders\' Code', desc: 'Back-street surgeons and chrome-smiths. Fit only what the patient can bear.', home: 'shale',
    ranks: [
      { id: 'apprentice', title: 'Apprentice', mods: [{ target: 'skill:medicine', add: 5 }], access: ['mender_shelf'], gives: '+5 Medicine. Access to the mender\'s shelf in Shale.', how: 'Assist Ocho in surgery.' },
      { id: 'mender', title: 'Mender', flags: ['mender_surgery'], priceMul: 0.8, gives: 'Free implant installation, repair and removal from any surgeon outside the Concern. 20% discount with menders.', how: 'Reach Medicine 60, then speak to Ocho.' },
    ] },
];

export const FACTIONS: Record<string, FactionDef> = Object.fromEntries(F.map((f) => [f.id, f]));
