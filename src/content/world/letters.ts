import type { LetterDef } from '../../engine/world/letters';
import { A3_LETTERS } from './a3_letters';

/** Letters the player can write (camp / a rented room in a town with caravan traffic). */
export const LETTERS: Record<string, LetterDef> = Object.fromEntries(([
  {
    id: 'let_ines_shale', to: 'npc_c9_01', topic: 'What Shale is like', if: { flag: 'visited_shale' }, days: 4, once: true,
    text: 'Elder — you didn\'t ask me to write. He was in Shale three weeks before he reached your door, and already shot. The riders who burned our post-house wear the same badge as the man who sells water by the measure across the street from where I am sitting. Maud\'s leg is broken. You heard it happen, through the Grille. I thought that you should have it in writing as well.',
    effects: [{ memory: { npc: 'npc_c9_01', tag: 'player_wrote_shale', valence: 10, strength: 80 } }, { trust: { npc: 'npc_c9_01', by: 5 } }],
    reply: { text: 'I heard it. It is entered in the log, with the reason that I gave, and the reason has not improved with keeping. Pell has sent instructions for the leg out through the Grille and tells me he is obeyed about one time in three. MOTHER says variance is unchanged, and has asked, twice, whether you were counted where you are. I said yes. Write again. — I.H.', effects: [{ learn: 'ines_replied_shale' }, { set: 'c9_knows_shale' }] },
  },
  {
    id: 'let_tamsin_inside', to: 'npc_c9_03', topic: 'For Tamsin', if: { all: [{ flag: 'c9_tamsin_inside' }, { flag: 'visited_shale' }, { not: { flag: 'tam_out' } }] }, days: 4, once: true,
    text: 'Tam — the sky in Shale is white at noon and the colour of rust at both ends of the day. You\'d hate the noon. There is a bar here with your kind of people in it: they talk. Is Maud shouting yet? If she\'s stopped, that\'s when I\'ll worry.',
    effects: [{ approval: { companion: 'npc_c9_03', by: 10 } }],
    reply: { text: 'Rust it, she\'s shouting. She does it down the vent now, because she can\'t get to the Grille, and the whole ring knows what she thinks of Dace\'s shelf. Ines read your letter out to everybody and Teague cried, don\'t tell her I told you. The fridge asked about you. You get a sky and I get the algae count. Come back, or I\'m coming out. — T', effects: [{ approval: { companion: 'npc_c9_03', by: 5 } }, { learn: 'tamsin_replied' }] },
  },
  // To Maud, on the leg she broke when Knock burned: as promised at her bedside, or unasked.
  {
    id: 'let_maud_shale', to: 'npc_kn_maud', topic: 'What you promised to write', if: { all: [{ flag: 'visited_shale' }, { flag: 'kn_promised_write' }] }, days: 2, once: true,
    text: 'Maud — I\'m in Shale. I\'m eating. The old man was here before he was with us, and I think that somebody here sold him. How is the leg? Tell me the truth, and not the one you tell Dace.',
    effects: [{ memory: { npc: 'npc_kn_maud', tag: 'player_wrote_home', valence: 15, strength: 90 } }, { trust: { npc: 'npc_kn_maud', by: 5 } }],
    reply: { text: 'It hurts, thank you for asking. That\'s the truth and now you\'ve had it. I\'ve read this to Binta four times and she wants the voices. Dace is building the shelf again, worse than the last one. You said that you\'d write and you wrote, and there\'s nowhere to file it yet, so it\'s under my pillow with the wool book. Eat something green. — M.' },
  },
  {
    id: 'let_maud_unasked', to: 'npc_kn_maud', topic: 'Home', if: { all: [{ flag: 'visited_shale' }, { flag: 'kn_posthouse_burned' }, { not: { flag: 'kn_promised_write' } }] }, days: 2, once: true,
    text: 'Maud — I know I never said that I\'d write. I\'m in Shale. I\'m eating. The old man was here before he was with us, and I think that somebody here sold him. How is the leg?',
    effects: [{ memory: { npc: 'npc_kn_maud', tag: 'player_wrote_home', valence: 15, strength: 90 } }, { trust: { npc: 'npc_kn_maud', by: 5 } }],
    reply: { text: 'So you wrote. Dace owes me a Toll. The leg is the leg. I\'ve read this to Binta four times and she wants the voices. There\'s nowhere to file it yet, so it\'s under my pillow with the wool book. Write or don\'t, I\'m not counting. Eat something green. — M.' },
  },
  {
    id: 'let_ines_truth', to: 'npc_c9_01', topic: 'What I have learned about him', if: { all: [{ flag: 'visited_shale' }, { any: [{ lead: 'l_hollis_city' }, { concluded: 'c_from_a_city' }] }] }, days: 5, once: true,
    text: 'Elder — he came from a city, a real one, with power and hospitals. People here have been there. He was running from something in it, or carrying something out of it. I think both. Keep the door shut until I write again.',
    effects: [{ memory: { npc: 'npc_c9_01', tag: 'player_wrote_city', valence: 5, strength: 90 } }, { set: 'c9_told_city' }],
    reply: { text: 'I have read your letter four times and burned it, which you will understand one day. The door stays shut. Pell asks whether the hospitals keep records. Bram asks nothing, which worries me more. — I.H.', effects: [{ learn: 'ines_burned_letter' }, { lead: 'l_ines_burned' }] },
  },
  // Act 3 (B6c): the muster and the copy of MOTHER's replies sent home: a3_letters.ts
  ...A3_LETTERS,
] as LetterDef[]).map((l) => [l.id, l]));
