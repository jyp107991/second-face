import type { ItemDef } from '../../engine/inventory/items';

/** What the side quests of the road's second half put in the player's hands (../quests/sides.ts). */
export const SIDE_ITEMS: ItemDef[] = [
  { id: 'k_sq_board', icon: 'scrap', name: 'Half-burned board end', category: 'key', weight: 0.2, value: 0, desc: 'Square, light, a faint green to the grain. An oval stamp on it: GROUND CONTACT — TREATED — DO NOT BURN.' },
  { id: 'k_sq_hawser', icon: 'scrap', name: 'Yard of towing hawser', category: 'key', weight: 0.8, value: 0, desc: 'Thick as an arm. One end broke, and there is dust where the hemp should be. The other was cut, in a hurry, with a short knife.' },
  { id: 'k_sq_tags', icon: 'tag', name: 'Eleven brass checks', category: 'key', weight: 0.2, value: 0, desc: 'On one cord. LINE RESTORATION — GANG No. 1, and eleven numbers, and no names.' },
  { id: 'k_sq_paybook', icon: 'book', name: 'Gang No. 1, pay-book', category: 'key', weight: 0.5, value: 0, desc: 'Forty-four numbers, and against each a name and what the man could do: CARRIES. COOKS, BADLY. ALSO MENDS BOOTS. Behind the last page, a receipt for nine carbines, and nine signatures.' },
  { id: 'k_sq_fern', icon: 'scrap', name: 'Fern in coal', category: 'key', weight: 0.1, value: 0, desc: 'A flat piece of coal from the roof of Level Two, and in it a whole fern, every leaf, finer than a drawing. It is from down the bottom. There is a forest.' },
  { id: 'k_sq_wire', icon: 'scrap', name: 'Flat of a winding rope', category: 'key', weight: 0.3, value: 0, desc: 'Four inches of wire rope, worn flat on one side and bright as a coin. Eleven wires stand up out of it. A tag on a string: TILL SUNDAY.' },
  { id: 'k_sq_ticket', icon: 'card', name: 'Tram ticket, single', category: 'key', weight: 0, value: 0, desc: 'Buff card. CLOVER 2 — CARRICK QUAY, and a row of stops down the edge in small print. It has been punched, neatly, past the end of the list.' },
  { id: 'k_sq_shells', icon: 'casings', name: 'Two shotgun shells', category: 'key', weight: 0.1, value: 0, desc: 'Old red card, gone soft from handling. One has a dent in the cap, and is empty. The other has been carried eight winters, and has not been fired.' },
];
