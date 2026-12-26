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
        gives: 'The militia\'s locker in Shale is open to you, and Mags and Old Pardo take 5% off.', how: 'Corporal Lind takes in people she can count on.' },
      { id: 'deputy', title: 'Deputy', mods: [{ target: 'skill:firearms', add: 5 }], flags: ['militia_authority'],
        gives: 'Firearms +5. In the Sallow your badge can call a parley, once in a fight.', how: 'The sheriff deputises a volunteer the town has reason to thank.' },
      { id: 'hand', title: 'Sheriff\'s Hand', flags: ['frontier_justice'], priceMul: 0.9,
        gives: 'The militia take your side in a fight near them. Shale pays 10 Tolls for every raider you put down in the Sallow. 10% off in Shale.', how: 'Do something for Shale that nobody could have paid you for, and ask the sheriff what else it needs.' },
    ], conflicts: ['rust_dogs'] },
  { id: 'rust_dogs', name: 'Rust Dogs', desc: 'Raiders of the overpass. Hungry, loyal, and not the worst thing on the road.', home: 'rustdogs',
    ranks: [
      { id: 'prospect', title: 'Prospect', access: ['overpass_gate'],
        gives: 'The overpass lets you in on sight, and the hall crate is open to you.', how: 'Carry something for the Dogs, and ask Kessler or Vasha.' },
      { id: 'dog', title: 'Dog', mods: [{ target: 'skill:melee', add: 5 }], flags: ['dog_safe_passage'], priceMul: 0.9,
        gives: 'Melee +5. The Dogs\' scouts let you by on the road. 10% off with Sallow Jack.', how: 'Ride with them once, or be well thought of at the overpass.' },
      { id: 'lieutenant', title: 'Lieutenant', flags: ['dog_command'], access: ['overpass_bus'],
        gives: 'Dogs near you take your side in a fight. Jack\'s shelf is open to you.', how: 'Whoever leads the Dogs wants somebody who can be trusted with a warning.' },
    ], conflicts: ['shale_militia'] },
  { id: 'tollmen', name: 'Tollmen', desc: 'The guild that owns the roads, the bridges, the Line\'s tickets and everyone\'s debt.', home: 'tollhouse',
    ranks: [
      { id: 'ticket', title: 'Ticket-holder', paper: true, priceMul: 0.9, access: ['toll_gate'],
        gives: 'No toll at the Tollhouse gate, and 10% off with the guild\'s traders.', how: 'Do the guild a service it can enter in a book.' },
      { id: 'hand', title: 'Factor\'s Hand', mods: [{ target: 'skill:barter', add: 5 }], flags: ['toll_exempt'], access: ['guild_lockers'],
        gives: 'Barter +5. The Line, the barges and the guild\'s caravans carry you free. The guild\'s lockers at the Tollhouse and on the bridge are open to you.', how: 'Save the Exchange money, and tell the Grand Factor so.' },
      { id: 'factor', title: 'Factor', flags: ['futures_access'], priceMul: 0.8, access: ['exchange_vault', 'line_firstclass'],
        gives: 'Guild boards keep one more paper for you. The Exchange vault is open to you, and a sleeper berth at Four Ways is yours. 20% off with the guild.', how: 'Be in credit with the Grand Factor: a debt served, a name given, or a good opinion.' },
      { id: 'circle', title: 'Grand Factor\'s Circle', flags: ['grand_factor_ear'],
        gives: 'The guild\'s guards take your side in a fight near them.', how: 'Stand very high with the guild, or bring the Grand Factor what she cannot buy.' },
    ], conflicts: ['choir', 'the_shift'] },
  { id: 'choir', name: 'Choir of the Open Sky', desc: 'Healers, farmers, open-sky burials. The sky keeps no books.', home: 'openfield',
    ranks: [
      { id: 'lay', title: 'Lay Healer', mods: [{ target: 'skill:medicine', add: 5 }], access: ['choir_store'],
        gives: 'Medicine +5. The yard crate at Openfield is open to you.', how: 'Help the Choir\'s healers with their work.' },
      { id: 'sibling', title: 'Sister / Brother', flags: ['sky_rite'], priceMul: 0.85, access: ['openfield_halls'],
        gives: 'The Choir\'s healers mend you and yours as often as you come. A bed in the halls at Openfield, and the store there. 15% off with the Choir.', how: 'Stand with Petra when the Choir buries its own.' },
      { id: 'unwritten', title: 'Unwritten', flags: ['unwritten_sworn'],
        gives: 'What you are seen to take is remembered by those who saw it, and goes no further.', how: 'Learn what the Choir does not say aloud, and speak to Petra afterwards.' },
    ], conflicts: ['tollmen', 'wardens'] },
  { id: 'wardens', name: 'Ledger\'s Wardens', desc: 'Meridian\'s law in grey. Fair by rule; deaf to need.', home: 'meridian',
    ranks: [
      { id: 'citizen', title: 'Citizen', paper: true, priceMul: 0.95, access: ['loop_tram'],
        gives: 'Meridian\'s trams are free to you, and the Precinct\'s counters take 5% off.', how: 'Be entered in the city\'s register.' },
      { id: 'warden', title: 'Warden', flags: ['warden_authority'], access: ['precinct_station'],
        gives: 'In Meridian your coat can call a parley, once in a fight. The gate and clinic lockers at the Precinct are open to you.', how: 'Captain Lowe may recruit from those who have come before the schedule. Not from the Choir\'s own.' },
      { id: 'sergeant', title: 'Sergeant', mods: [{ target: 'skill:speech', add: 5 }], flags: ['warden_command'], access: ['precinct_armoury'],
        gives: 'Speech +5. Wardens near you take your side in a fight. The armouries at the Precinct and the Spire are open to you.', how: 'Be somebody Captain Lowe would stand behind.' },
      { id: 'deputy_assessor', title: 'Assessor\'s Deputy', flags: ['court_standing'],
        gives: 'Every ground you argue in the Court of Accounts is easier by 30.', how: 'Speak in three cases before the Court.' },
    ], conflicts: ['choir', 'gilt', 'saints', 'pale', 'rustmouths'] },
  { id: 'tenured', name: 'Tenured', desc: 'The old families of the Crown: patrons, duellists, collectors.', home: 'meridian',
    ranks: [
      { id: 'client', title: 'Client', access: ['crown_lift'],
        gives: 'The invitation car takes you up to the Crown without an invitation, and the doors there open to your house\'s name.', how: 'Ask one of the houses to take you.' },
      { id: 'retainer', title: 'Retainer', flags: ['crown_invitation'], access: ['crown_salons'],
        gives: 'When the houses vote, you are heard: your word there is easier by 50. The kitchens and the wine at the Crown are open to you.', how: 'Put something into a house\'s hands that it could not get for itself.' },
      { id: 'house', title: 'House Member', flags: ['tenured_standing'], access: ['crown_terraces'],
        gives: 'The houses\' guards take your side in a fight near them. The Shelf of Favours is open to you.', how: 'Stand with a house when it takes the Chair.' },
    ] },
  { id: 'gilt', name: 'Gilt', desc: 'Crown-born kids slumming in chrome.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Runner', access: ['gilt_stash'], gives: 'The stash under the bar in Lantern Row is open to you.', how: 'Do Pip a favour.' },
      { id: 'crew', title: 'Crew', priceMul: 0.9, flags: ['gilt_fence'], gives: 'Pip buys anything you bring, whatever it is, and takes 10% off what is sold.', how: 'Be there when the Gilt take the bridge.' },
      { id: 'captain', title: 'Captain', flags: ['gang_command'], gives: 'Gilt near you take your side in a fight.', how: 'Hold what the Gilt took.' },
    ] },
  { id: 'saints', name: 'Saints of Static', desc: 'They hear voices in dead radios. Some of the voices are true.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Listener', access: ['saints_shrine'], gives: 'A place to sleep among the radios at the shrine in Bridgeward.', how: 'Sit up with a radio until the hiss changes.' },
      { id: 'crew', title: 'Voice', flags: ['saints_prophecy'], gives: 'On the roads in and out of Meridian you know who is waiting before they see you.', how: 'Keep the Saints\' secret from those who ask for it.' },
      { id: 'captain', title: 'Choirmaster', flags: ['saints_chorus'], gives: 'On every road there is you know who is waiting before they see you.', how: 'Ask Verity what the wire says, and listen to it.' },
    ] },
  { id: 'pale', name: 'Pale', desc: 'No chrome. Ever. They remember what the Scald did.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Sworn', access: ['pale_hatch'], gives: 'The hatch in Bridgeward lets you down into the Sink, past the gates.', how: 'Swear the vow with no chrome in you.' },
      { id: 'crew', title: 'Kin', flags: ['pale_kin'], gives: 'Among the Pale you are healed and given a bed, and nobody asks what for.', how: 'Stand with the Pale when it costs you, and stay as you were born.' },
      { id: 'captain', title: 'Elder', flags: ['gang_command'], gives: 'The Pale near you take your side in a fight.', how: 'Bring the crews of Bridgeward to one table.' },
    ] },
  { id: 'rustmouths', name: 'Rustmouths', desc: 'A salvage union that became a mob. Bridgeward is theirs.', home: 'meridian', group: 'meridian_gangs',
    ranks: [
      { id: 'runner', title: 'Hauler', access: ['rustmouth_hall'], gives: 'No toll at the chain in Bridgeward, and the hall locker is open to you.', how: 'Pay Corvo the tithe, or bring him a haul.' },
      { id: 'crew', title: 'Mouth', priceMul: 0.9, flags: ['rustmouth_tolls'], gives: 'Corvo keeps 40 Tolls a week for you out of the chain while the Rustmouths hold it, and Petrov takes 10% off.', how: 'Be on the chain when somebody comes for it.' },
      { id: 'captain', title: 'Boss\'s Hand', flags: ['gang_command'], access: ['rustmouth_shop'], gives: 'Rustmouths near you take your side in a fight. The chop-shop locker is open to you.', how: 'Hold the bridge for the boss.' },
    ] },
  { id: 'the_shift', name: 'Shift', desc: 'The Skirts\' miners\' union, and the nearest thing the Skirts has to a gang.', home: 'skirts', initiation: 'q_hs_cavein',
    ranks: [
      { id: 'member', title: 'Member', access: ['shift_hall'], gives: 'The Shift\'s crate at Number Six is open to you.', how: 'Dig when there is digging to do.' },
      { id: 'steward', title: 'Shop Steward', flags: ['shift_voice'], priceMul: 0.9, gives: 'The board in the Skirts keeps one more paper for you, and Rosa takes 10% off.', how: 'Be there when the Shift wins.' },
      { id: 'committee', title: 'Committee', flags: ['shift_command'], gives: 'Union scale: work taken from a board in the Teeth pays you 25% more.', how: 'Get something out of the Concern for people who could not.' },
    ],
    conflicts: ['concern', 'tollmen'] },
  { id: 'concern', name: 'Concern', desc: 'The last corporation. A contract, a clinic, a leash.', home: 'halcyon', initiation: 'q_hc_contract',
    ranks: [
      { id: 'probationary', title: 'Probationary', access: ['halcyon_gate'], gives: 'The car up from the Skirts carries you, and the arch at Halcyon knows your face.', how: 'Sign a term.' },
      { id: 'contract', title: 'Contract Citizen', priceMul: 0.85, access: ['halcyon_gardens', 'halcyon_clinic'],
        gives: 'The Concern\'s doctors mend you and yours for nothing. The dispensary and the garden stores are open to you. 15% off at the company store.', how: 'Have the Concern\'s chrome in you, and register it with Dr Arata.' },
      { id: 'tenure', title: 'Tenure', flags: ['board_audience'], access: ['halcyon_board'],
        gives: 'The Concern\'s guards take your side in a fight near them. The Chair\'s door and the guests\' shelf are open to you, and Soto signs what you ask her to.', how: 'Say yes to the Board, and mean it.' },
    ],
    conflicts: ['the_shift', 'choir'] },
  { id: 'wheel', name: 'Wheel', desc: 'Nomad caravan families. Guests are fed; road-kin are trusted.',
    ranks: [
      { id: 'guest', title: 'Guest', access: ['wheel_fire'], gives: 'Food, and a place by the fire at the Wheel\'s camp.', how: 'Come to their fire.' },
      { id: 'roadkin', title: 'Road-kin', priceMul: 0.85, flags: ['wheel_passage'], gives: 'The Wheel\'s wagons carry you free, from its camp and from its post in Shale. 15% off with the Wheel.', how: 'Share a road with the Wheel, or be well thought of there.' },
      { id: 'wheelborn', title: 'Wheel-born', flags: ['wheel_rite'], gives: 'At any fire of the Wheel\'s, you and yours are healed.', how: 'Help a wagon of theirs on the road, and listen to what Sefa says about her son.' },
    ] },
  { id: 'menders', name: 'Menders\' Code', desc: 'Back-street surgeons and chrome-smiths. Fit only what the patient can bear.', home: 'shale',
    ranks: [
      { id: 'apprentice', title: 'Apprentice', mods: [{ target: 'skill:medicine', add: 5 }], access: ['mender_shelf'], gives: 'Medicine +5. The mender\'s shelf in Shale is open to you.', how: 'Hold the clamp for Ocho.' },
      { id: 'mender', title: 'Mender', flags: ['mender_surgery'], priceMul: 0.8, gives: 'No surgeon outside the Concern charges you for a fitting, a repair or a removal. 20% off with menders who sell.', how: 'Medicine 60, and Ocho\'s table.' },
    ] },
];

export const FACTIONS: Record<string, FactionDef> = Object.fromEntries(F.map((f) => [f.id, f]));
