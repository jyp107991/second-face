# P13 side quests — working notes (SECRET, story spoilers)

Side quests of the road's second half, written to make one playthrough 60+ hours. Data: `src/content/quests/sides.ts`,
`src/content/dialogue/side_*.ts` (each file also *lays* its lines over other people's trees through `side_lib.ts`),
`src/content/npcs/sides.ts`, `src/content/items/sides.ts`. Walked by every end in `tests/sides.test.ts`.
Rules kept: no time limits, every quest starts from a person or a place that is always there, no end needs a companion.

## The Northern Wet
- **q_nw_houses, Warm Houses** (Sawtown; Tamsin). Marthe Rosvold's splinters: eleven houses with numb feet. It is the
  pre-Burn arsenic-treated timber Halvard Nygaard gives the Row to burn, because the mill stopped its hands' cordwood and
  sells it to the guild's tugs. He *wondered* for five winters. Marthe is ill of it too. Ends `nw_houses` = told | owned
  (he goes door to door) | quiet (the wood swapped by night; the bad boards go to Bao Tran's stove, whom the player can tell).
- **q_nw_inquest, Penhallow's Last Tow** (Low Landing). The river has a stranger say how a man died. Jory Penhallow ran
  debtors off the guild's paper in the tug's bunker (31) and drowned cutting Lindani Dube out of the hawser. Ends
  `nw_inquest` = drink (journal differs if the player knew) | hawser (guild pays 340) | truth (the route is shut).

## The Rail Corridor
- **q_rc_shares, Winter Shares** (Yard Nine; Odile). Perrine Vauclair's savings tin has no thief: the quarter on top was
  the halts' own length money, which stopped; she has run a Ponzi scheme in perfect innocence. Owes 1,140, holds 480. Ends
  `rc_shares` = shared | filled (660) | guild | run (she goes to East Halt with the empty tin) | left.
- **q_rc_ballast, Number Two Road** (West Halt; Ash). Gang No. 1 of the Reknitting, unpaid, sat down on the Line in Year
  44; the halt's own nine-man watch shot eleven of them with guild carbines and ate the bread. Eamon's grandfather had the
  watch; Brodsky's mother buried them; Halina's register says SECTION CLEAR; Nuno's father is No. 24. Ends `rc_ballast` =
  named (`sq_halt_split` if badly told) | quiet | guild.

## The Drowned Shore
- **q_ds_bell, Port Ellery's Bell** (Gull Stilts; Nine, Ilya, Tamsin). Mele Tui is going blind (the middle of her sight) and
  wants the drowned custom-house bell on the Jesty to steer by; Corrie Straker has called the marks "as a joke" for two
  years. Lift `sq_bell_by` = tide | drums (peace of a kind with Hum) | barge (strips the drowned town). Ends `ds_bell` =
  kept | two (Corrie in clear weather, Mele in fog; Oona adds "or ears" to page seven) | book (told, put off the tiller).
  Nine confesses its dark left lens (`sq_nine_lens`).
- **q_ds_ear, Goodnight, Tray Nine** (the Rigs, the Skirts; Kes). Ondine Weir's hearing is a dead worker's Concern ear: it
  receives the Window's roll-call and transmits where it is. Arlo Finch was not lost, he turned twelve. The roll's voice is
  Kes's, recorded at seventeen (`sq_kes_voice`). Ends `ds_ear` = dark | turned (the Skirts get the roll) | returned; failed
  only if the player empties the Rigs (`ds_hamid` = left).
