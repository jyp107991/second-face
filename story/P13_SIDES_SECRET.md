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

## The Ashlands (Spindle)

**Present (`q_an_register`, end flag `an_register`: school | rose | store).** Stallard Primary's office (a pre-Burn school
office, still running behind the kitchen hatch) has called thirty-one names for ninety years and kept dinner. Mrs Pell took
the school down the road in twos on the fourteenth. Since November one of the four dead pickers' children has answered to a
dead girl's name and been fed. It knows; it marks what it is told. Told the truth, it rings the playtime bell thirty-two
times and closes the register, and needs a head: Parveen Rao (who taught Matei to read the board) or Sabela Quintero (who
cannot read, a page in front). Or forty grown pickers answer "Present, Miss" and nobody says so. Or the store is opened
(broken, or given up). Tamsin's quest at heart (what somebody might have said to MOTHER), and Nine's (the better book).
Heard again: Sabela, Tolly, the hatch, Parveen, Wick at Dry Wells.

**Twenty-Eight Years' Keep (`q_an_keep`, end flag `an_keep`: bill | walk | bought | fight).** The Concern has sent for Pidge:
the only hound of four thousand and eleven that does not do what it was last told, and a floor on the hill would like to see
what it does instead. Clause 9(c) owes a finder reasonable keep with no ceiling; Hester's weigh-book has twenty-eight years
of cells. Or the hound settles it herself: she cannot hear, she knows feet. Nine declares an interest. Assessor Garnet
loses her window for it and is happier at Provision (or is a notice edged in black). Heard again: Radu, Mercy at the Skirts.

## The Teeth (Number Four)

**Till Sunday (`q_tm_rope`, end flag `tm_rope`: turned | swapped | bought | cut).** Lubna Sarkis counts broken wires. The
rope is sound wherever anybody has looked; the last forty feet sat on the drum for fifteen winters and are only stood on
since Gaspard pumped the lower level. It went in one spring because the face crew have been riding up on top of the tin to
save twenty minutes. Eighteen winters ago at Cascade, in the Skirts, a foreman in a white hat told Lubna it would do till
Sunday; eleven died on the Saturday. The foreman is Gaspard Okoro, who never told Four why there is a rule. She has known
him for two winters. He says the same words again, about flour, and hears himself. Heard again: the bucket line's board,
Kofi at East Halt (each end), Gaspard, Emrys.

Spindle is now heard of at Batista's bar (Yard Nine) and on the wall at Cascade (the Skirts): half of all roads never led
there before.

## The Sallow and Shale, the road home (Act 3, all after `a3_open`)

**Nine Weeks (`q_a3_pay`, end flag `a3_pay`: theirs | order | burnt | fight).** Tollhouse 9 guards a sealed box of takings
and has not been paid. The clerk (Sayle) had the reply six weeks ago: the post is discontinued, no arrears. He was the clerk
at Post 6, where they read the letter out by the rules and by the Monday it was robbers. Read out in the yard, the garrison
keeps the gate as its own; or the clerk forges the letter that ought to have come (Ninebridge later notes "our order"); or
it is burned and they go on waiting; or three of them come for the box in their socks at two in the morning, and the player
is in the door (fight, `a3_pay_fight`), or stands aside, or talks them into a pay parade. Needs the gate unfought
(`th_fight` unset). Heard again: Ruth, Sayle, Brecht, Ferreira.

**Four Days (`q_a3_days`, end flag `a3_days`: led | passed | cord).** The Wheel's law is four days on a pan; it has been nine.
Sefa Oduya is losing her memory. Nobody says it. The old mare can lead with nobody saying why; or Sefa tells nine families
herself and hands on the stick (`sq_wheel_to` mirren | bisi); or she keeps it, and her grandson Tobi (ids keep `zuri`) keeps the count
(a cord with knots) and tells her each morning what day it is. Nothing in the endings contradicts: Sefa is alive in all
three. Tobi is a dead daughter's child; Segun was that daughter's brother (also gone), not used elsewhere.

**All Change (`q_a3_forty`, end flag `a3_forty`: pump | shale | stops).** Lorna Greaves, conductor of the quay tram
(Clover 2), was told to set forty people down at a halt where a lorry with no seats was waiting, and did not ring the bell.
She counts them every night and is one short: she has never counted herself. The pump at Field 2 draws on Shale's water
(asking Dov, or not: `sq_pump_unasked`); Shale takes them if three of five townspeople say so aloud; or each gets off at a
stop of their own from the cards on Ruth's board. Odile wrote "Premises required" for a warehouse. Hollis left the city on
the same car forty years ago, let ride by Lorna's mother. The lorry: contracts for the hill; never said for certain.

**Who Sits by Whom (`q_a3_table`, end flag `a3_table`: told | chair | lie | away).** Tansy, a Dog, is marrying Lew Doran of
Shale. Her father Hob shot his father (Tobin Doran) at the tithe eight winters ago, three years into Kessler's law; Kessler
made him carry the gun loaded ever since, so everyone says "Hob. Don't." Lew knows (the boots), and has told nobody. Hob
tells the widow himself; or a chair and a bowl for the dead man and nobody says how; or the player lies to her face and she
sends the man her husband's coat because he looks cold; or the two of them marry at the milestone and the parents are left
at either end of an empty table. Needs Hob alive and the Dogs not hostile.

**By Hand (`q_a3_letters`, end flag `a3_letters`: posted | aloud | buried).** Ezekiel Tarn, west carrier, died in a ditch
three miles from Shale two years ago, in sight of Ruth Avel's lamp, with the post under him. She had written to twenty-six
people that he robbed it. Four letters without covers: Hanne Berg's parents (left her with the Choir for "two days"),
Perpetua to Dun Mercer (she gave him to the Choir to keep a gun out of his hands), a farm to Mirren (the dying mare she
gave away had a filly), and Tarn to Ruth. Delivered, read out in the bar (hers with them, or kept back), or buried unread.
