import type { DialogueDef } from '../../engine/dialogue/dialogue';
import { yielded } from './yielded';
import { LINK, LINK_USED } from '../chrome/use';

/**
 * Signal Hill: the Hollow on the track, the relay that still answers something east, and the voice in the
 * station that reads the same words every night.
 */

/** Companions who can climb Signal Hill with the player in Act 1 (U7 interjections). */
const WREN = 'npc_rd_03';
const ILYA = 'npc_sh_17';
const TAMSIN = 'npc_c9_03';

const bye = { text: 'That\'s all.', exit: true };
const PASSED = (how: string, text: string) => [{ set: 'sg_camp_passed' }, { set: `sg_${how}` }, { decision: { id: `sg_${how}`, text } }, { xp: 40 }];

export const d_sg_camp: DialogueDef = {
  id: 'd_sg_camp', owner: 'npc_sg_01',
  start: [{ if: { flag: 'sg_fight' }, node: 'hostile' }, { if: { flag: 'sg_alert' }, node: 'alert' }, { node: 'intro' }],
  nodes: {
    intro: {
      comes: true,
      text: 'Three of them come off the terrace at once: a big one with a pipe, a kid with something in each hand, and a woman with a zip gun and rag wound to her elbows who does the talking. "Track\'s closed. Hill\'s ours — the copper\'s ours. Whatever you\'re here for, it\'s on the other side of us."',
      again: 'The three of them are still between you and the hill. "Still closed," the woman says. "Still ours."',
      passives: [
        { attr: 'senses', dc: 7, text: 'They are thin. The copper has not bought much yet.', effects: [{ learn: 'hollow_thin' }] },
        { skill: 'survival', dc: 30, text: 'West of the terrace a crack in the rock runs up past the camp. Goat track. Nobody is watching it.', effects: [{ learn: 'gully_seen' }] },
      ],
      options: [
        { id: 'camp.pay', text: '(Pay the track toll. 15 Tolls)', if: { item: 'tolls', count: 15 }, effects: [{ take: 'tolls', count: 15 }, ...PASSED('paid', 'I paid the Hollow fifteen Tolls to walk up Signal Hill.')], next: 'through' },
        { id: 'camp.board', text: '(Hold up a circuit board.) Worth more than the copper. For the track.', if: { item: 'j_electronics' }, effects: [{ take: 'j_electronics' }, ...PASSED('traded', 'I traded the Hollow a circuit board for the track up Signal Hill.'), { trust: { npc: 'npc_sg_01', by: 10 } }], next: 'through' },
        { id: 'camp.voice', text: 'I\'m not here for copper. I\'m here for the voice.', check: { skill: 'speech', dc: 40, mods: [{ if: { knows: 'hollow_thin' }, dc: -10, why: 'they want to be told it is somebody else\'s problem' }] }, effects: [...PASSED('talked', 'I talked the Hollow into letting me up Signal Hill: the voice is my problem now.')], next: 'voice', fail: 'voice_no' },
        { id: 'camp.wren', text: 'Wren Calloway walks with me. You know the name.', if: { inParty: 'npc_rd_03' }, effects: [...PASSED('wren', 'Wren\'s name opened the track up Signal Hill.'), { approval: { companion: 'npc_rd_03', by: 5 } }], next: 'wren' },
        { id: 'camp.haul', text: 'I\'ve got nothing you\'d want. I\'ve got a back.', next: 'haul' },
        { id: 'camp.fight', text: '(Draw.)', effects: [{ set: 'sg_fight' }, { set: 'sg_camp_passed' }, { decision: { id: 'sg_fought', text: 'I fought the Hollow on the track up Signal Hill.' } }, { event: 'combat' }], exit: true },
        { text: '(Back off.)', exit: true },
      ],
    },
    haul: {
      text: '"A back," the woman says. She looks at the kid, and the kid looks at the big one, and the big one puts a hand to the small of his. Behind them on the terrace there is a coil of copper as thick as a leg, and three poles, and a strap that has been let out and let out. "It\'s to go down to the road. We\'ve been down with it once." She doesn\'t say how that went. "You\'d be the fourth corner. Two days, there and back and there again. You eat what you\'ve brought."',
      again: '"Two days," the woman says. "You eat what you\'ve brought."',
      interject: [{ companion: TAMSIN, text: '"I\'m carrying as well, aren\'t I," Tamsin says. "I can tell. It\'s how you\'re not looking at me."' }],
      options: [
        { id: 'camp.haul.yes', text: '(Take the fourth corner.)', effects: [{ time: 2880 }, ...PASSED('hauled', 'I carried copper down Signal Hill for the Hollow for two days, for leave to walk up it.'), { trust: { npc: 'npc_sg_01', by: 15 } }, { rep: { faction: 'tollmen', respect: -3 } }, { news: { tag: 'copper_off_the_hill', text: 'four people carried a coil of copper off Signal Hill, and the guild\'s mast is that much shorter of it', valence: -3, size: 3, at: 'tollhouse' } }], next: 'hauled' },
        { text: 'Two days is too long.', exit: true },
      ],
    },
    hauled: {
      text: 'It weighs what a man weighs, and it doesn\'t help. The strap goes into the same place on your shoulder for two days, and the skin comes off there on the first of them. Nobody talks on the way down. On the way back up the kid tells you all the names he has for the light on the mast. "That\'s you, then," the woman says at the top of the terrace, and she gives you a wet cloth for the shoulder. The cloth isn\'t clean. She has none that is. "Don\'t take a light up. It talks louder when there\'s a light."',
      effects: [{ learn: 'voice_louder_light' }],
      options: [{ text: '(Go up.)', exit: true }],
    },
    alert: {
      text: 'They are already standing, and the kid is already holding something. "Heard you in the gully," the woman says. "Track\'s closed. Twice as closed now."',
      again: '"Twice as closed," the woman says again. The kid hasn\'t put anything down.',
      options: [
        { id: 'camp.alert.pay', text: '(Pay. 30 Tolls)', if: { item: 'tolls', count: 30 }, effects: [{ take: 'tolls', count: 30 }, ...PASSED('paid', 'Caught in the gully, I paid the Hollow double to walk up Signal Hill.')], next: 'through' },
        { id: 'camp.alert.haul', text: 'Then I\'ll work for it. I\'ve got a back.', next: 'haul' },
        { id: 'camp.alert.fight', text: '(Draw.)', effects: [{ set: 'sg_fight' }, { set: 'sg_camp_passed' }, { decision: { id: 'sg_fought', text: 'I fought the Hollow on the track up Signal Hill.' } }, { event: 'combat' }], exit: true },
        { text: '(Back off.)', exit: true },
      ],
    },
    through: { text: 'The big one steps aside, which is the whole of the Hollow\'s ceremony. "Don\'t take a light up," the woman says. "It talks louder when there\'s a light."', effects: [{ learn: 'voice_louder_light' }], options: [{ text: '(Go up.)', exit: true }] },
    voice: { text: 'The three of them look at each other, and something passes between them that is mostly relief. "Then it\'s yours," the woman says. "Thanh went in once. Tell it we\'re only here for the copper."', effects: [{ learn: 'voice_louder_light' }, { trust: { npc: 'npc_sg_01', by: 5 } }], options: [{ text: '(Go up.)', exit: true }] },
    voice_no: { text: '"Everybody\'s here for the voice. Nobody says so." The zip gun doesn\'t move. "Fifteen."', options: [{ id: 'camp.voice.pay', text: '(Pay. 15 Tolls)', if: { item: 'tolls', count: 15 }, effects: [{ take: 'tolls', count: 15 }, ...PASSED('paid', 'I paid the Hollow fifteen Tolls to walk up Signal Hill.')], next: 'through' }, { id: 'camp.voice.haul', text: 'I haven\'t got fifteen. I\'ve got a back.', next: 'haul' }, { id: 'camp.voice.fight', text: '(Draw.)', effects: [{ set: 'sg_fight' }, { set: 'sg_camp_passed' }, { event: 'combat' }], exit: true }, { text: '(Back off.)', exit: true }] },
    wren: { text: '"Calloway." The woman lowers the gun a hand\'s width. "She let my brother out of a cage once, for nothing, and then told him never to come back. Track\'s open. For her."', options: [{ text: '(Go up.)', exit: true }] },
    hostile: { text: 'Nobody is talking.', again: 'Nobody is talking, and nobody is going to.', options: [{ text: '(Fight.)', exit: true }] },
  },
};

export const d_sg_gully: DialogueDef = {
  id: 'd_sg_gully', owner: 'narrator',
  start: [{ node: 'mouth' }],
  nodes: {
    mouth: {
      text: 'A crack in the rock, dry, a goat\'s width, climbing west of the terrace where the camp is. Loose stone all the way up. The camp is thirty yards off and facing the other way.',
      again: 'The crack in the rock, the loose stone, and the camp still thirty yards off with its back to you.',
      options: [
        { id: 'gully.climb', text: '(Go up quietly.)', check: { skill: 'stealth', dc: 40, mods: [{ if: { hour: { from: 22, to: 5 } }, dc: -10, why: 'dark' }, { if: { inParty: 'npc_rd_03' }, dc: -10, why: 'Wren picks the stones you don\'t step on' }] }, effects: [{ set: 'sg_camp_passed' }, { set: 'sg_sneaked' }, { decision: { id: 'sg_sneaked', text: 'I went up Signal Hill by the gully, past the Hollow without a word.' } }, { xp: 50 }, { time: 25 }], next: 'up', fail: 'stone' },
        { text: '(Not this way.)', exit: true },
      ],
    },
    up: { text: 'Twenty-five minutes of loose stone and no sound you didn\'t make yourself. The gully opens onto the second climb above the camp. Below, the fire; nobody looking up.', options: [{ text: '(Go on.)', exit: true }] },
    stone: { text: 'A stone goes, and then three more, and a shout from the terrace. You come back down faster than you went up.', effects: [{ set: 'sg_alert' }, { time: 10 }], options: [{ text: '(Down.)', exit: true }] },
  },
};

export const d_sg_tally: DialogueDef = {
  id: 'd_sg_tally', owner: 'npc_sg_01',
  start: [{ if: yielded({ flag: 'sg_fight' }, 'npc_sg_01'), node: 'yielded' }, { if: { flag: 'sg_fight' }, node: 'hostile' }, { if: { flag: 'sg_tally_met' }, node: 'again' }, { node: 'intro' }],
  nodes: {
    yielded: {
      text: [
        { if: { any: [{ dead: 'npc_sg_02' }, { dead: 'npc_sg_03' }] }, text: `"Say what you want and go," says Tally. "There used to be three of us."` },
        { text: `"All right," says Tally. "All right. It's only copper." She breathes out for a long time. "Nobody's dead, and I'd like to go on saying so. What do you want?"` },
      ],
      again: `"What?" says Tally. She keeps her voice down, as if somebody was asleep.`,
      options: [
        { id: 'tally.y.voice', text: 'The voice in the station.', if: { not: { knows: 'voice_three_weeks' } }, next: 'y_voice' },
        { id: 'tally.y.mask', text: 'An old man came this way three weeks ago. Hurt.', if: { all: [{ quest: 'q_ch1_name', status: 'done' }, { not: { knows: 'stranger_at_signal' } }] }, next: 'y_mask' },
        { id: 'tally.y.pay', text: '(Give her the toll for the track, now.) 15 Tolls', if: { item: 'tolls', count: 15 }, effects: [{ take: 'tolls', count: 15 }], next: 'y_pay', once: true },
        bye,
      ],
    },
    y_voice: { text: `"It started again three weeks ago. The same words every night, in the same order: a place, a name, a number." Tally looks up the hill. "We don't go in. I'd tell you why, but you'll go in whatever I say."`, effects: [{ learn: 'voice_three_weeks' }, { lead: 'l_voice_restarted' }], options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    y_mask: { text: `"He sat up there a whole day. He didn't pay and he didn't fight, and nobody had the heart to make him do either." She counts on her fingers. "Three weeks. He came down at night with his hand on the wall like a blind man, and went off down the road. That's when the voice started again."`, effects: [{ learn: 'stranger_at_signal' }, { lead: 'l_stranger_signal' }], options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    y_pay: { text: `She counts it, twice. "Fifteen," says Tally. "That was the price before. It would have come out a lot cheaper for everybody."`, options: [{ text: 'Something else.', next: 'yielded' }, bye] },
    intro: {
      text: '"Tally. We\'re the Hollow, which is three people and a word." She straightens up. "Copper buys water at the Tollhouse. Forty metres in that mast, if we can get it down without the light going out. It\'s gone out before. It came back."',
      effects: [{ set: 'sg_tally_met' }],
      options: [
        { id: 'tally.voice', text: 'The voice in the station.', next: 'voice', once: true },
        { id: 'tally.mask', text: 'An old man came this way three weeks ago. Hurt.', if: { quest: 'q_ch1_name', status: 'done' }, next: 'mask', once: true },
        { text: 'Trade.', effects: [{ event: 'barter' }], exit: true, repeat: true },
        bye,
      ],
    },
    again: { text: '"Still here. Still copper."', again: 'Tally folds her arms and waits. The copper isn\'t going anywhere, and neither is she.', options: [{ id: 'tally.voice.again', text: 'The voice.', if: { not: { seen: 'tally.voice' } }, next: 'voice' }, { id: 'tally.mask.again', text: 'The old man.', if: { all: [{ quest: 'q_ch1_name', status: 'done' }, { not: { seen: 'tally.mask' } }] }, next: 'mask' }, { text: 'Trade.', effects: [{ event: 'barter' }], exit: true, repeat: true }, bye] },
    voice: { text: '"Started again three weeks ago. Same words every night, same order — a place, a name, a number. Thanh says it\'s a man reading. I say it\'s a thing that learned a man." She looks up the hill. "We don\'t go in. The copper\'s outside."', effects: [{ learn: 'voice_three_weeks' }, { lead: 'l_voice_restarted' }], options: [bye] },
    mask: { text: '"Sat up there a whole day. Didn\'t pay, didn\'t fight, just walked past Brick like he wasn\'t there, which Brick hasn\'t forgiven." She counts on her fingers. "Three weeks. Came down at night with his hand on the wall like a blind man, and went off down the road." A beat. "That\'s when it started again. The voice."', interject: [{ companion: ILYA, text: '"Didn\'t pay, didn\'t fight. Walked past." Ilya almost smiles. "Right. That\'s a man who\'d already decided where he was going."' }], effects: [{ learn: 'stranger_at_signal' }, { lead: 'l_stranger_signal' }], options: [bye] },
    hostile: { text: 'She is behind the crate with the zip gun.', again: 'Still behind the crate. The zip gun hasn\'t wavered.', options: [{ text: '(Fight.)', exit: true }] },
  },
};

export const d_sg_relay: DialogueDef = {
  id: 'd_sg_relay', owner: 'narrator',
  start: [{ if: { flag: 'relay_done' }, node: 'again' }, { node: 'look' }],
  nodes: {
    look: {
      text: 'A relay console older than the Burn, dust-grey, one green lamp alive on a panel of dead ones. The screen wakes when you touch the frame: RELAY 7 — LINK UP — UPSTREAM: ACK. A cursor, waiting for something it has waited ninety years for.',
      again: 'RELAY 7 — LINK UP — UPSTREAM: ACK. The one green lamp, and the cursor, still waiting.',
      passives: [
        { skill: 'science', dc: 25, text: 'Upstream is west. The link is live: this station is still part of something that answers.', effects: [{ learn: 'relay_answers_city' }, { lead: 'l_relay_city' }] },
      ],
      options: [
        { id: 'relay.log', text: '(Read the traffic log.)', if: { not: { knows: 'relay_log_read' } }, check: { skill: 'science', dc: 35, mods: [{ if: { origin: 'archive_clerk' }, dc: -15, why: 'record formats are your trade' }] }, next: 'log', fail: 'log_no' },
        { id: 'relay.link', text: '(Listen through the link. Drift +5)', if: LINK, effects: [LINK_USED], next: 'grid' },
        { id: 'relay.ident', text: '(Type at the cursor.)', next: 'ident' },
        { text: '(Leave it.)', exit: true },
      ],
    },
    log: {
      text: 'Inbound, nightly, from upstream: a bulletin, twelve lines, the same twelve each night, relayed to the speaker and to a second line that runs — you trace it on the panel — back down. Into the Sallow. To a pump station marked DW-4. Outbound, one entry, three weeks old: a request for the bulletin to stop. DENIED.',
      effects: [{ learn: 'relay_answers_city' }, { learn: 'relay_log_read' }, { lead: 'l_relay_city' }, { lead: 'l_relay_west_line' }, { lead: 'l_relay_denied' }, { xp: 50 }],
      options: [{ id: 'relay.ident2', text: '(Type at the cursor.)', next: 'ident' }, { id: 'relay.link2', text: '(Listen through the link. Drift +5)', if: LINK, effects: [LINK_USED], next: 'grid' }, { text: '(Leave it.)', exit: true }],
    },
    log_no: { text: 'The log is a format you cannot read fast enough: the screen times out and the cursor comes back, patient.', effects: [{ time: 30 }], options: [{ id: 'relay.ident3', text: '(Type at the cursor.)', next: 'ident' }, { text: '(Leave it.)', exit: true }] },
    grid: {
      text: 'The link in your skull finds the relay before you have decided to let it. Not a voice: a weight of attention, a long way west, enormous and tidy, that notices you the way a clerk notices a line. It reads you — your link\'s serial, your position, the hour — and files it. Then, politely, it waits.',
      effects: [{ learn: 'relay_grid_heard' }, { learn: 'relay_answers_city' }, { lead: 'l_relay_grid' }, { set: 'relay_done' }, { set: 'relay_grid_filed' }, { decision: { id: 'relay_grid', text: 'I listened to Signal Hill\'s relay through my grid link, and something far up the line filed me.' } }, { xp: 60 }],
      options: [{ text: '(Pull out.)', exit: true }],
    },
    ident: {
      text: 'IDENT? says the screen. Whatever you type goes upstream, to whatever is there, and comes back as a line in somebody\'s book.',
      options: [
        { id: 'relay.name', text: '(Type your name.)', effects: [{ set: 'relay_done' }, { set: 'relay_named', value: 'true' }, { decision: { id: 'relay_named_true', text: 'I gave Signal Hill\'s relay my real name.' } }, { lead: 'l_relay_name' }], next: 'named' },
        { id: 'relay.false', text: '(Type a name that isn\'t yours.)', effects: [{ set: 'relay_done' }, { set: 'relay_named', value: 'false' }, { decision: { id: 'relay_named_false', text: 'I gave Signal Hill\'s relay a false name.' } }, { lead: 'l_relay_name' }], next: 'named' },
        { id: 'relay.none', text: '(Type nothing. Leave the cursor.)', effects: [{ set: 'relay_done' }, { set: 'relay_named', value: 'none' }, { decision: { id: 'relay_declined', text: 'I left Signal Hill\'s relay waiting for a name.' } }], next: 'declined' },
      ],
    },
    named: { text: 'The cursor eats it. UPSTREAM: ACK. The green lamp blinks once, and then, for the first time, a second lamp beside it comes on and stays on.', effects: [{ learn: 'relay_answers_city' }, { lead: 'l_relay_city' }], options: [{ text: '(Step back.)', exit: true }] },
    declined: { text: 'The cursor waits. It is good at it.', options: [{ id: 'relay.sit', text: '(Sit down on the floor and wait as well.)', if: { not: { knows: 'relay_answers_city' } }, effects: [{ until: 23 }, { time: 40 }], next: 'sit' }, { text: '(Step back.)', exit: true }] },
    sit: {
      text: 'It takes until eleven that night. Your legs have gone, and you have read every word stamped on the panel several times, and none of it was meant for you. Then the lamp that was green goes white. Twelve lines come down the screen, one under another, at the speed that somebody writes. They come from the west. There is a brass arrow on the panel to say so, with a word cut beside it that somebody\'s sleeve has worn nearly flat, and what you can still read of it with a fingertip is CITY. When the twelfth line is in, the cursor goes back to its corner. IDENT? it says again. It has asked that of an empty room every night, and it is going to go on.',
      effects: [{ learn: 'relay_answers_city' }, { lead: 'l_relay_city' }],
      options: [{ text: '(Get up, slowly.)', exit: true }],
    },
    again: { text: 'RELAY 7 — LINK UP — UPSTREAM: ACK. The cursor, and the lamps.', again: 'The cursor and the lamps. Whatever is upstream has not written back.', options: [{ id: 'relay.sit.again', text: '(Sit down on the floor and wait to see what comes.)', if: { not: { knows: 'relay_answers_city' } }, effects: [{ until: 23 }, { time: 40 }], next: 'sit' }, { id: 'relay.log.again', text: '(Read the traffic log.)', if: { not: { knows: 'relay_log_read' } }, check: { skill: 'science', dc: 35 }, next: 'log', fail: 'log_no' }, { text: '(Leave it.)', exit: true }] },
  },
};

/** The looping voice: a bulletin, read aloud every night, that names the next pin on the map. */
export const d_sg_speaker: DialogueDef = {
  id: 'd_sg_speaker', owner: 'narrator',
  start: [{ if: { flag: 'broadcast_silenced' }, node: 'silent' }, { if: { flag: 'broadcast_amplified' }, node: 'loud' }, { if: { knows: 'name2_heard' }, node: 'again' }, { node: 'hear' }],
  nodes: {
    hear: {
      text: 'A horn speaker on a bracket, wire to the relay rack, and a voice in it: calm, male, not quite a man. "— the overpass. Kessler. Day forty-five. Killed, by the hand of Kade. The overpass. Kessler. Day forty-five —" It does not stop. It is reading a list, and it has reached this line.',
      interject: [
        { companion: WREN, if: { not: { dead: 'npc_rd_01' } }, text: '"Kade." Wren says it the way you touch a burn to see if it still hurts. "Not Kessler. Not him." Then, lower: "Forty-five days from when?"' },
        { companion: ILYA, text: '"By the hand of Kade." Ilya has stopped counting. He says the name again under his breath, as if checking it is the same one. "Right."' },
        { companion: TAMSIN, text: '"It reads it like the fridge reads the ration list," Tamsin says, very quietly. "Name, number, next."' },
      ],
      effects: [{ learn: 'name2_heard' }, { learn: 'name2_decoded' }, { lead: 'l_broadcast_kessler' }, { quest: 'q_a1_broadcast', start: true }, { xp: 40 }],
      passives: [{ skill: 'science', dc: 30, text: 'The voice is synthesised from a sample. Under it, the carrier hums at the same pitch as the relay\'s green lamp flickers.', effects: [{ learn: 'voice_synthetic' }] }],
      options: [
        { id: 'spk.cut', text: '(Cut the speaker wire.)', check: { skill: 'mechanics', dc: 30 }, next: 'cut', fail: 'cut_no' },
        { id: 'spk.amp', text: '(Patch the speaker line into the mast feed. Let the Sallow hear it.)', check: { skill: 'science', dc: 45, mods: [{ if: { knows: 'relay_log_read' }, dc: -10, why: 'you have seen how the lines are routed' }, { if: { skill: 'mechanics', gte: 40 }, dc: -10, why: 'you know a feed from an earth' }] }, next: 'amp', fail: 'amp_no' },
        { text: '(Leave it reading.)', exit: true },
      ],
    },
    again: {
      text: '"— the overpass. Kessler. Day forty-five —"',
      again: 'The voice reaches the end of its list and begins it again. The overpass. Kessler. Day forty-five.',
      options: [
        { id: 'spk.cut.again', text: '(Cut the speaker wire.)', check: { skill: 'mechanics', dc: 30 }, next: 'cut', fail: 'cut_no' },
        { id: 'spk.amp.again', text: '(Patch the speaker line into the mast feed.)', check: { skill: 'science', dc: 45, mods: [{ if: { knows: 'relay_log_read' }, dc: -10, why: 'you have seen how the lines are routed' }, { if: { skill: 'mechanics', gte: 40 }, dc: -10, why: 'you know a feed from an earth' }] }, next: 'amp', fail: 'amp_no' },
        { text: '(Leave it reading.)', exit: true },
      ],
    },
    cut: { text: 'The voice stops in the middle of a word. The relay\'s green lamp does not care. Somewhere west, a line in a book says the bulletin was delivered.', effects: [{ set: 'broadcast_silenced' }, { decision: { id: 'broadcast_silenced', text: 'I cut the speaker at Signal Hill and silenced the voice.' } }, { xp: 40 }], options: [{ text: '(Done.)', exit: true }] },
    cut_no: { text: 'The bracket is rusted to the wall and the wire is armoured. You bleed on it and it keeps reading.', effects: [{ time: 15 }], options: [{ text: '(Leave it.)', exit: true }] },
    amp: { text: 'The mast takes the line like it has been waiting for it. The red light steadies. Out there, in the Sallow, every dead radio with a working speaker says the same five words, and will, every night, until somebody stops it.', effects: [{ set: 'broadcast_amplified' }, { decision: { id: 'broadcast_amplified', text: 'I put Signal Hill\'s voice on the mast: the whole Sallow hears the forecast about Kessler.' } }, { news: { tag: 'broadcast_kessler', text: 'a voice from Signal Hill names Kessler and a day he dies', valence: -15, size: 9, at: 'rustdogs' } }, { news: { tag: 'broadcast_kessler', text: 'a voice on the dead radios names the Rust Dogs\' chief and a day', valence: -5, size: 7, at: 'shale' } }, { memory: { npc: 'npc_rd_01', tag: 'named_on_air', valence: -20, strength: 90 } }, { memory: { npc: 'npc_rd_02', tag: 'named_on_air', valence: -30, strength: 90 } }, { xp: 60 }], options: [{ text: '(Done.)', exit: true }] },
    amp_no: { text: 'You get the feed wrong twice; the second time the mast light goes out for a full minute and the Hollow, below, start shouting. It comes back. So does the voice.', effects: [{ time: 30 }, { learn: 'mast_light_out' }], options: [{ text: '(Leave it.)', exit: true }] },
    silent: { text: 'The speaker hangs cut on its bracket. The quiet in here is not empty.', again: 'The cut wire, the bracket, the quiet. Nothing reads.', options: [{ text: '(Leave it.)', exit: true }] },
    loud: { text: 'The speaker is quiet now; the mast is not. You can hear the mast through the wall.', again: 'Through the wall the mast carries the list out over the Sallow, and hasn\'t stopped.', options: [{ text: '(Leave it.)', exit: true }] },
  },
};

export const d_sg_mast: DialogueDef = {
  id: 'd_sg_mast', owner: 'narrator',
  start: [{ node: 'look' }],
  nodes: {
    look: {
      text: 'Forty metres of lattice, guyed with cable the Hollow have been cutting from the bottom up, a red lamp at the top that blinks slow as a pulse. At the base, a feed cabinet with the station\'s line going in and nothing you can read going out.',
      again: 'The mast, the slow red lamp, the guy cables cut away from the bottom up.',
      passives: [{ skill: 'mechanics', dc: 30, text: 'The lamp runs off the relay\'s power, not a battery. Something is still paying for this.', effects: [{ learn: 'mast_powered' }] }],
      effects: [{ learn: 'seen_mast' }],
      // (the view's reward is had once: a second climb sees the same Sallow for nothing)
      options: [
        { id: 'mast.climb', text: '(Climb it, to see the Sallow.)', if: { not: { knows: 'seen_smudge_east' } }, check: { attr: 'brawn', dc: 6 }, next: 'view', fail: 'fall' },
        { id: 'mast.climb.again', text: '(Climb it again.)', if: { knows: 'seen_smudge_east' }, next: 'view_again' },
        { text: '(Leave it.)', exit: true },
      ],
    },
    view: { text: 'Halfway up, hands black with old grease, the Sallow lays itself out: the highway like a scar, the salt pans white, the windpumps to the south-east in a dead line, and west, past the glass, a smudge on the sky that might be smoke and might be a city.', interject: [{ companion: TAMSIN, text: '"Rust it," Tamsin breathes, somewhere below your boots. "It just keeps going."' }], effects: [{ learn: 'loc_lm_sallow_02' }, { learn: 'loc_drywells' }, { lead: 'l_windpumps' }, { learn: 'seen_smudge_east' }, { xp: 30 }], options: [{ text: '(Come down.)', exit: true }] },
    view_again: { text: 'The same rungs, the same grease. The Sallow lies where you left it: the highway, the white pans, the dead windpumps in their line, and the smudge in the west that will not decide what it is.', options: [{ text: '(Come down.)', exit: true }] },
    fall: { text: 'Ten metres up a rung lets go. You hit the cabinet, not the rock, which is the difference between a bruise and the Hollow finding you in the morning.', effects: [{ time: 20 }], options: [{ text: '(Come down.)', exit: true }] },
  },
};

export const d_sg_cot: DialogueDef = {
  id: 'd_sg_cot', owner: 'narrator',
  start: [{ node: 'look' }],
  nodes: { look: { text: 'A cot somebody has slept on recently, the blanket folded with a care that doesn\'t belong up here. Under it, scratched into the frame with a nail: the half-sun sign, and a tally of days — twenty-six.', again: 'The folded blanket, and twenty-six scratches in the frame under it.', effects: [{ learn: 'stranger_slept_here' }, { lead: 'l_stranger_signal' }], options: [{ text: '(Leave it.)', exit: true }] } },
};
