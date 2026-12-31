# The hair of the faces made for the game

**Hair stays on the head it was photographed on (owner, 2026-12-29).** On hair moved from one head to another the owner said: "it is not realistic or harmonious with the faces", "skin near the hair makes it look like you scalped someone and stuck it
gruesomely on the wrong head". So nobody wears another head's hair any more:

1. A person who matters is **one whole head**: `whole.sh <own_id> <head>` seats a library head, face and hair as photographed, on the person's own body, and blends the neck's skin into the body's. `whole.txt` says who is which head. Nobody else in the game
   wears that head (`cast_faces.py`, `TAKEN`; `tests/faces.test.ts`).
2. A face the owner kept has the hair it was kept with. On the kept men that hair ended in one hard line, as if cut out with a razor: `edge.py` gives it the edge short hair has, thinning out over about a centimetre through stubble in the man's own skin. It carries the
   photograph's own hair and skin over the line and draws nothing.
3. The towns' faces are library heads **reshaped** (`crowd.txt`: sliders and a small change of tone), each with its own hair. `town.txt` says which. Tone is changed over the **whole photograph at once** (`shade.py`: skin, brows, lips and the fine hairs at
   the hairline together, as more melanin does it, and the hair for itself through the soft hair map). Skin darkened alone left a pale line at the hairline and pale brows: a wig. No head that brings a cap, a helmet or a visor of its trade
   (a prayer cap, a pilot's cap and two face shields had got in), and few low necklines, whose bare chest belongs to another body.
4. Hair maps, where the game has none: `maps/` (`map.py`; only the head's upper half counts).
5. Then `install.py`, `cast_faces.py --kept --again`, `greying.py`, the data build, `switches.py`, and the game's own pictures, which alone decide.

`hands.py` compares the hands' skin with the face's on the finished person, by the texels the hands are drawn from: two men and a woman had hands 14 to 22 darker than their faces (of 100), where the library's own people have 0 to 10.

`whole.sh` empties the person's folder first: two heads in one folder once gave a man another man's skin.

What is missing: the library has one Black woman's hairstyle, and no braids, cornrows, puffs or twists. It is not to be filled with drawn or moved hair.

# Superseded: hair moved from another head

**The hair a person wears is photographed hair (2026-12-29).** The owner on the hair this folder used to grow: "hair is fucking ridiculous". It was hundreds of flat strips
with drawn lines, solid right up to the skin: carved wood, or a wig. The library's own hair looks real because it is a photograph on one smooth shape, with see-through strands
at its edge. So a person's own face goes onto a head of the library that brings its own hair, hairline and scalp:

1. `borrow.py` finds the skin the two heads share (all the library's women share one face layout, so do its men), takes the person's own photograph and their places inside
   the new hairline, and gives the skin round it their tone. At the hairline a texel is part hair, part skin: only the skin's part takes the person's tone (left undone, it
   showed as an orange seam on dark faces). `--hair r,g,b` recolours, `--volume k` cuts the same hair shorter, `--own-beard` keeps the jaw the person's own.
2. `place.py` moves the head and its hair to the person's places; `swap.py` with `HAIRV` seats it on the person's own body. `--rings-off` takes off earrings that came along.
3. `borrow.sh <own_id> <library head>` does it all, with pictures; `borrow_all.sh borrowed.txt` does everybody. `borrowed.txt` says who wears whose hair, `maps/` holds the hair
   maps of heads the game has none for (`map.py`).
4. `install.py`, then `greying.py`, then the data build.

Donors keep to the person's ancestry (CLAUDE.md, section 2): Black people wear the library's own locs, afro, natural curls, crop and fade. The library has no photographed box braids or
cornrows.

**Across the sexes: `lift.sh`.** Women's faces and men's are laid out differently in their textures, so `borrow.py` cannot give a woman the locs or the afro that only men of the library
have. `lift.py` takes the hair whole instead: the shell it is painted on, cut out along the photograph's own soft hairline, and the loose strands, each point keeping its height over the
scalp; `graft.py` puts it on in place of the grown hair (the slot `_hair`). `--tilt` seats the hairline lower or higher, `--volume` cuts it shorter, `--taper` lets short hair start flat at
the hairline (without it an afro overhangs the brow like the brim of a hat), `--nape` ends it above the collar. The two sides of each strand are set a quarter of a millimetre
apart: in one place, the side seen from behind may be drawn last with its light turned inside out, which showed as dark lines. `lifted.txt` says who wears what: own_W5 (locs) and own_W7
(a short natural afro), and eight of the town. Nobody wears hair grown as described below any more; it is kept for the record.

`even.py` takes a stain out of the middle of a forehead: two of the library's men were photographed with soot on it (own_P46, own_P53), which stood out under another's clean hairline.

Pictures (`shot.py`): every strand is in the library twice, back to back in one place. Cycles steps past the twin and loses half of the hair, which looked like bare shells
and gaps; one of the two is taken out before the picture is made. The verdict is always the game's own picture.

# The older way: hair grown from a head's own scalp

Black hair in the styles people really wear today (owner, 2026-12-29: "black hair needs work", "modern styles are absolutely not reflected").
All of it is ours: no hair model is taken from anywhere.

1. `dump.py` reads a person's head (Blender) into `head.npz`, in the frame of the eyes, in mm.
2. `style.py <head.npz> <head texture> <style.json> <out>` finds the hairdo moulded into the library's head, fits a scalp under it that starts
   from the person's own skin at the hairline, and grows the style. It writes `hair.npz`, one 2048 texture for the hair and the head's own texture and
   normal map with skin where the old hairdo was painted. Lips a scan left parted are closed.
3. `put.py <person.fbx> <hair.npz> <out.fbx>` presses the old hairdo onto the scalp, takes off its loose wisps, and joins the new hair on, held by the head
   and, low down, by the neck and upper back.
4. `on.sh <style folder> <person> <base>` does all of it and takes pictures (`SF_SCRATCH` holds Blender, the Python and the library people).

Kinds: `fallen` (box braids, locs, twists that hang), `tied` (drawn to a tie, or a bun), `rows` (cornrows, ends hanging or in a bun), `knots` (Bantu knots),
`puffs` (one or two), `crop` (tapered natural, fades, short twists, waves, buzz). `fade` and `taper` thin the sides; `hairline` lifts or recedes it.
Cost: about 1,100 triangles for a cut close to the head, 2,500 to 7,000 for most, 10,000 to 15,000 for long braids and tied locs (to come down).

The people's own styles are in `../data/owner_kept.json`, further ones in `more_styles.json`. Never copy a picture or file onto a link to a person's own
texture: it writes through the link (it happened on 2026-12-29 and showed as a patch on her forehead).

## The story's own people

- `more.py` reshapes a head of the library into one person's own (proportions of a real individual, a small shift of tone), so the plain face can stay with the crowd.
- `seat.sh` (the owner's kept faces, `eleven.txt`) and `seat2.sh` (the others, `dress.txt`) put a head on its body (`swap.py`), carry its skin over the neck and the
  hands (`skin.py`), grow the hair (`women.txt`, `men.txt`; a head not named there keeps the hair it has) and take pictures (`shot.py`).
- `install.py <id>=<folder>` puts the finished person into the game. Then `../data/principals.json`, `rb_principals.py`, `rb_gen_core.py`, `cast_faces.py`, a depth
  in `Sitting.cs`, the clothes in `RbWritten.cs`, glasses or goggles by `../eyewear_head.py` and `../eyewear.py`, and the data build, twice: the second takes the
  skeletons as Unity has imported them.
- Further kinds: `strand: lock` with `fallen` and `tied` is straight or wavy hair; `cut` is a short one. Every card is drawn once for each side, with its own light:
  the game's shader turns the light round on the back of a card, and hair drawn once came out flecked with it (seen in the game on 2026-12-29).

## The town's faces (own_P1 to own_P56, without own_P36)

`crowd.txt` (name, the head it is made from, sex, people, the photograph's age, the shift of tone: up is darker, 0.3 to 1 is a small one, over 2 a deep one), `crowd_dress.txt`
(the body and its dyes) and `crowd_hair.txt` (the hair) are the recipes, in the order of the ids. After `tone.py`, `brows.py` draws the brows as dark against the new skin as they
were against the photograph's, and `brown.py` gives brown eyes where light ones hardly occur. `greying.py` maps where a head's hair is, so that it goes grey with the
years (only from 55). `../cast_faces.py --again` deals the faces; `tests/faces.test.ts` holds the rule (five to a face, never two in one town, whoever matters alone).

- own_F1's library head has its curls moulded round the neck: take her library head from git (272350d6) into a folder and grow from there, `SRC=<folder> MAP=<her map of that commit>
  FLAP="--hull <that map> -40" regrow.sh own_F1 regrown/own_F1.json 150`: that hull goes first, all that stands off the neck with it. The scalp painted on the head under the cap is plain, never combed.
  own_P34 the same from where she stands, with `--hull <her map> -62 --press` (a lock moulded out in front of the ears is laid along the head).
- `brow_tail` in `style.py` keeps the whole of both brows when the temples are cleaned: without it 22 men lost the outer third (put back on 2026-12-29 from each head's own
  earlier picture or the library's, at the same place).
  Tight waves in fair hair read as corrugated straw (seen in the workshop): fair hair takes long waves (`wl` over 100) and a small step from `base` to `lit`.
- `temple.py` evens out the pale band that an older, thicker head of hair leaves on a toned skin at the temples (one man so far); `mouth.py` shades the inside of a mouth by the face's own skin.
- `regrown/<id>.json` stands over the recipe of the same person in the lists above: `regrow.sh <id> regrown/<id>.json` takes the person as the game has them, removes the hair and grows it
  anew, `setin.py <id>` puts them back; then `greying.py`. Short cuts are `"fine": true`: narrow flat strips, strewn and not in rows, lit by the head's own round (laid in rows they read as
  roof shingles). A wave wants five points or more to its length (`points`), or it is a zigzag; `splay` is how much a lock's strips turn from the head's light. `mouth.py` over every head after that.
- The scripts work in a folder of their own, named by the variable `SF_WORK` (Blender, the library's heads and the checkout `n4` lie in it).
- own_P36 is gone: the fringe of the library's Business_Female_02 is the skin of her forehead, and no hair grown over it hides it.
- A row's age is the photograph's, never the wearer's: the game draws the years between them onto the face.
- Heads whose moulded hair hangs over the brow or stands out at the ears take no new hair cleanly (Female_Adult_08, _14, _15, Business_Female_02, Female_Party_02): give them hair that
  covers it, or another head. Masks, belts, lamps and holsters come off in `swap.py`; a cap's peak does not: take a bareheaded man.
- The bodies Female_Adult_08 and _15 have open pieces at the collar that show with another's neck in them.
- own_P1, 2, 3, 5, 6, 32 (women) and own_P23, 50, 51 (men) stand on Ava-256 scans (CC BY-NC 4.0), as the kept faces W5 to W7, M6, M8, M10 and M11 do: for a game that is not sold.

### A third man out of two photographs (`made/two_in_one.py`, 2026-12-31)

One reader on a sheet of all 54 townsmen found that five of them were important people over again: own_P29 and own_P56 were Ash (own_N3), own_P49 and own_P81 Emmett (own_N7), own_P39 own_N8. All had been reshaped
from the very head that person wears, and reshaping leaves the photograph, by which a man is known. Now:

- **own_P56** is Military_Male_04 (own_P28's photograph) and Male_Adult_07 (own_P53's), half and half; **own_P29** Male_Adult_07 and rel_MA19k (own_P44's), half and half; **own_P49** Business_Male_02 with .6 of
  Male_Adult_09 (own_P30's), under the cut he had. own_P39 wears Construction_Male_01 whole (grey beard, nobody else has him; his face shield off by `visor_off.py`). own_P81 rests.
- The way: `soften.py FACE=1` takes the shape to the first head's library base (share 1), then the same share as the photograph's toward the second's; `WHOLE=1 made/skin_of.py` lays the second photograph on the first;
  `two_in_one.py` mixes them, to the tone of the photograph the head had, so that hands and neck fit.
- What went wrong on the way: brows stood double until the second photograph was moved onto the first by its flow, and the flow led astray round a beard (lips double), so it holds for brows and lids alone. Lips averaged
  stand puffy and pale: they are the first man's, like the lids. A tone laid on black hair turns it orange: hair takes it by its light. A full moustache with a bare lip leaves a ghost of a mouth (own_P27 with own_P79's): not to be mixed.
- Seen: twelve heads side by side in the workshop (the four, Ash, Emmett, own_N8 and the five they are made from), by a reader who knew nothing: no two the same man, own_P49 and Emmett, own_P56 and own_P28 "brothers". After that reading
  own_P56 and own_P29 got their lips back whole; nobody has read them since, and none of the four has been seen in the game.
- **own_P30, own_P52, own_P80** (all Male_Adult_09's photograph) could be taken for women: faint grey brows and a red mouth. Brows twice as dark, lips halfway to the skin's tone (`lips_lids.py` 45 to 52,21,22; at 17,17 they stood
  grey), and own_P52 half own_P28's shape and photograph with nothing of his round the mouth (`BARE=1`). A third reader takes all three for men, and for one and the same man: they wear different hair and are never in one place, but
  the library has three East Asian men in all, and Emmett and Lio wear two of them.
- **own_P48 rests**: Lio's photograph (own_N6). With .55 of Emmett's man, and with .6 of own_P28 in shape and photograph, he was still "the same person" to a reader each time. More of a second man than that is that second man.
- Still doubles among the town's own, no important person among them: M6 and P23, M8 and M11, P50 and P51, P27 and P55.

### Townswomen who were an important woman over again (2026-12-31)

A reader on a sheet of thirty women as they stand in the game, names hidden, took these for one woman: own_F15 with own_P34, P59, P66; own_F14 with P19, P77 (and P76); own_F10 with P35, P38; own_F12 with P67. As with the men, they
share a photograph, and most wore the important woman's library haircut too.

- **Eight rest** (`"out"` in `data/principals.json`): P34 P35 P38 P59 P66 P67 P19 P77. Mixes with a second photograph were made of seven of them and held together as faces, but P19 was still "the same person" as own_F14 to a reader, P77 her
  "sister"; and the rough cuts of their own made to part them (`layers.py`) got 2.5 to 3 of 5 where the library's hair on the same sheet got 3.5 to 4, or kept slabs of the moulded hair by ear and temple (P34 P35 P38 P59 P67). None of those cuts went in.
- **own_P76** half Female_Adult_15 (shape and photograph), her hair as it was. Nobody on the sheet was taken for her; beside own_F9, whose photograph she keeps, she still looks like a sister, so no one with her face shares a place with own_F9.
- **own_P17 and own_P60 are back**, no longer men: own_P17 is Female_Adult_05 and .7 of Female_Adult_04, own_P60 Female_Adult_14 and .6 of Female_Adult_15 (`two_in_one.py`), on Business_Female_03's head with the library's own hair again. A reader
  took both for women (then under their made cuts, which got 2.5 and are out). own_P14, mixed the same way, was "unclear": she rests on.
- **`made/fringe.py`**: Business_Female_03 has part of her fringe printed on the forehead, and a new face cuts a hole in it; the script keeps the head's own picture there. **`made/straight.py`**: for a head whose own photograph is the first of the two.
- Their 32 wearers and two more who shared a place with an important woman of their photograph (own_P13's beside own_F14, own_P76's beside own_F9) were dealt by **`deal_women.py`**, all at once: people of one photograph in one place 9 to 6, beside
  somebody who matters 7 to 3. The three left are Black women: the library has one photograph of a Black woman, and all fourteen made heads wear it.
- The man of the first town who wore own_P78 (Dace's photograph, reshaped, and Dace lives there) wears own_P39 now.
- Seen in the game (run 52916788632). own_P17 is read as a woman (one reader, 85 %). **own_P60 is not**: 55 %, and 55 % again in the workshop from the game's low angle, with and without a softer shape
  (soften.py toward Female_Adult_13 .7). The workshop's level view had flattered her: a face is now judged from below as well (`.60:-.03:-14:-24`). She rests; 20 women were dealt again so that nobody is over five.
- **own_P39 was own_P42 over again**: Construction_Male_01 and Male_Adult_05 are one photograph, so ten townsmen had it. He is now a third man, that photograph and Male_Adult_04's, .9 of his face and picture
  (`mix2.sh P39 Construction_Male_01 Male_Adult_04 .9`, then `made/stache.py`: the first man's paler moustache brought to the beard's tone). At .55 a reader still took him for own_P42 (80 %), at .9 not (5 %). Male_Adult_04 is the photograph own_N12 is made from, who matters: side by side readers take the two
  for different people (93 %); one of the five who wear own_P39 is in the first town, where he turns up too.

### The nape came out through the collar (2026-12-31)

With the head held as people hold it in the game (the neck about 20 degrees back; `TURN=0,-30,0,-10`) the skin of the nape came out through the back of shirt collars: the library's collars hang on the chest and the
shoulders alone (a neck's share of 0 to .3 where the skin inside them has .4 to 1). A scarf cut as a bib had lain over it; with the scarf tucked in it showed (own_N7, own_P42; own_N8 without a scarf too). The model's import
now lets the cloth close over the neck's skin go with that skin (`RocketboxImportPostprocessor.CollarWithTheNeck`, everybody's bodies; the trial in Blender is `../clothes/collar_trial.py <in.fbx> <out.fbx>`). Looked at
in the workshop on eight bodies (own_N3 N7 N9 N13 P17 P42 P56 F13), N7 and P42 also with the head turned: whole or unchanged behind, unchanged in front.

## After a head is in: `switches.py`

The game has to be told what on a head is hair. `python3 -I switches.py` writes it into the materials of everybody made for the game: the painted hair and its mask (from
`greying.py`), and how loose strips are lit: the long afro's curls, and other curly hair and locs as one mass. Without it the scalp is lit as skin and shows as a smooth black cap: the workshop's pictures do not tell, only the game's do
(V222). `tests/hair_switches.test.ts` fails on a head without it.

`even.py --cheeks` gives a forehead that came with another's hairline the tone of the person's own cheeks (own_N9, own_P28, own_P55).

`ridges.py` brings out the ridges of the library's locs, whose photograph is too dark to show them in the game's light (own_M6, own_M2, own_P24, own_W5, own_P3, own_P32); run
`greying.py` after it.

## Modern hair and smooth outlines (owner, 2026-12-29: Cyberpunk, Fallout and modern hair are the benchmark; "look jagged")
**The dye was shown to the owner on 2026-12-30 and is not the answer** ("middle aged suburban haircuts, not modern or young or cyberpunk/postapocalypse"): the cuts themselves must change. `dye.py` may still colour a new cut; `round.py` stands.
- `dye.py <person's folder> <out> <recipe>`: worn dye with grown-out roots on the person's own photographed hair (needs `<out>/h.npz` by `dump.py`). Its colour takes the photograph's light and dark; the roots end strand by strand, by the photograph, never by a noise;
  a third of the hair's own colour stays; where hair is darker than skin the photograph says which pixel is hair (the soft map takes in skin before the ear). Bright, even colour reads as plastic: keep it dark and faded.
- `dye.py`'s `shave` is OUT: sides shaved by paint read as a patch stuck on the head (Ilya's own cut is better). Only heads photographed shorn are shorn.
- `round.py -- <p.fbx> <out.fbx>`: the head's skin (never the loose strips: an afro and a ponytail came apart) with every edge halved and set on the curve of its normals, so the outline has no corners. A body goes from about 4,500 points to 9,000 (its head from 3,100 triangles to 12,300; the cost on a phone is still to be measured).
  Put in for all 120 on 2026-12-30 by `round_all.sh`; each compared with the file before it: the same materials, bones, size and weights of the body.
- `greying.py`: the ten women reshaped from the kept Black women's heads, those three among them, had no hair on the map for the back of the head (the lower half of the picture): it shone, and on an old woman stayed black while the rest went white. They take that half from the library's own map.
- `greying.py`, the map's green (which of the loose strands are hair, for the greying): those ten women had none, and on white hair the strands stayed black, in zigzags. It comes from the library's map as well, and the strands' own brightness is measured for everybody.
- `swap.py`: a point of the head's skin is never sent more than 2 cm to meet the body's neck. Beside a tall collar one under the jaw had gone 5.6 cm, down to the neck's foot: a spike from chin to collar (own_P26; the other 119 looked through, none like it).
- `greying.py`, `left_out`: four more heads keep hair in the lower half of their picture (the back of Paloma's and Desmond's, Tamsin's nearly whole, one townswoman's bun) and the map did not have it: it was lit as skin and shone like panes of glass.

## Who wears a neat office cut

The owner, 2026-12-30: the library's neat cuts are for the rich, the old and people in formal, well-off work, not for everyone. `cast_faces.py` had never looked at the hair. `NEAT_M` and `WILD_F` there say whose cut is neat (looked at head by head), `cause` who
has reason for one (gilded, corp, medic, a trader from 40, anybody from 50), and `--hair` deals again to whoever wears the wrong kind. Nobody goes further from their own people for a haircut. The rich may wear either and keep their clothes. Of the men 37 wore a neat cut without cause, now 15.
Of the women 112, now 104: only four of the library's women's heads have any other hair, so theirs waits for cuts we make ourselves by the method below (nothing is bought: owner, 2026-12-30).

## How a new haircut is made (owner, 2026-12-30: "study proportions and best practices ... before just attempting to brute force it")

Read before this was written: how game artists build hair (80.lv: Tips and Tricks on Hair for Games, Creating Hair for Real-Time Characters, Techniques for Game Character Hair, Real-Time Afro in FiberShop; Games Artist, long
hairstyle; the Cyberpunk 2077 modding wiki's hair tutorial) and the Code My Crown guide on Black hair (in Darke and others, "More Than Killmonger Locs", par.nsf.gov 10637184). They agree on one order. No step starts before the one above it holds.

1. **References first**: real people and Cyberpunk/Fallout heads with the same cut, front, side and back. Roots and hairline above all.
2. **A true skull.** Hair is built on the skull and never on the old hairdo. A Black woman's head is 148 mm wide (138 to 159) and 193 mm long (181 to 207) (ANSUR II, 656 women). A skull narrower or wider than that is wrong, whatever is built on it.
3. **The shape alone, in grey, on that skull, from every side**, held against the references and the numbers before a single hair is drawn. Pulled-back hair lies 1 mm off the skin at its edge and 3 to 6 mm over the crown: the head with the hair
   on is about 160 mm wide. (The library's Business_Female_01 is 202 mm: her roll stands 2 to 4 cm off the skull. That is what looked like a helmet on Kes, Wren and Nkechi.) A puff is as wide as the head or a little less, and sits on its tie.
4. **The hairline.** The middle of the front stands 56 to 64 mm above the brows (published mean 61 mm, men), nearly level, with a corner at each temple, then down to a sideburn. It is never a drawn edge: single hairs start on the skin
   over about 10 mm. Baby hair is thin and belongs to the style; there is no one kind for all.
5. **Dense hair first**: an underlayer nothing of the skull is seen through, every hair running the way the style pulls it (to the tie, to the parting). Then the layer that breaks the outline. Then stray hairs, last and few.
   Layers thicken a hairdo: the outline is measured again after each.
6. **Braids, twists and locs**: the partings are laid out first, from the nape up; each braid grows from the middle of its own square, thick at the root and thin at the end, and none floats over the scalp. A fade is short hair on the skin, not a shape.
7. **In the game**, at the game's own cameras, by the five tests below.

### The tools, in that order (`made/`)

`BLENDER=... PYTHON=... bash made/braids.sh rows|boxes <id> <slot> <folder>` and `bash made/curls.sh puff|afro <id> <slot> <folder>` run the whole of it in under a minute; then `install.py <id>=<folder>/out`,
`greying.py --only=<id>` (the map of what is hair, made anew: the old one tells of the old hairdo), the data build, `switches.py`, the game's pictures.

- `press.py`: the moulded hairdo pressed to a skull of true size; her right temple, ear and sideburn from her clean left side, in her own right side's photograph. The edge of her own skin is laid flush on it (a step of a millimeter there drew a hair-thin dark line by the brow).
- `hairline.py`: her own photographed hairline as a line round the head, and the old scalp laid under what is made.
- `rows.py` (cornrows to a tie), `boxes.py` (box braids, the upper half tied back), `cap.py` + `ball.py` (a high puff), `afro.py` (a short natural): the shape. `grey.py` shows it alone. In `boxes.py` how the braids hang is worked out, each a chain with weight and stiffness that keeps off skull,
  ears, neck, clothes and the other braids. The solver stretches a chain, so each braid is cut at its own height; the way to the tie is held taut, or the front braids bow apart over a bare patch; no braid grows from under an ear.
- `boxes.py` by environment: `LOOSE=<x of the parting, mm>` ties nothing back and lets all fall from a parting, with uneven ends (a straight line at the jaw is a bob); `LOW` how far down, `BRAID` the radius, `BOX` the size of a box, `WIRE=0` no copper, `STRAND=twist` two strands wound
  instead of three plaited. A braid grows out of its box thin and sunk into the scalp, or it looks stuck on. A tube of five sides wears half the braid's picture on each side (folded evenly, its middle side has no width and shows as bars).
- `rowsheet.py`, `boxsheet.py`, `tufts.py`: the strands, in millimeters. A parting is 1.5 to 2 mm wide, not more. `rowtone.py`, `boxtone.py`, `tone.py`: her own colors (`SKIN`, `LUM`), the tie, the copper wire. Smoothed hair needs its bands and ripple, or it reads as a swimming cap.
- `on.py`, `edge_tone.py`, `model.py`: on her head, the tone at the edge, and the game's own model. The low ends of long braids go partly with the neck.
- `afro.py` by environment: `TOP` and `SIDE`, how far it stands out on the crown and at the sides, mm (23 and 9); it clears the ears and thins to nothing at the nape. A head that already wears made hair is refused: put the head as it was before into the work folder first.
- **The game draws a face of hair from its front alone.** `shot.py` does the same for `*_hair`, so what is dark or open in its pictures is so in the game. A shell therefore gets an inner side along the hairline (`model.py`), in plain dark hair, or the background shows between hair and skin over the
  ears; it ends 5 mm short of the hairline, or it shades the forehead in a band. The middle of a clump of curls is closed for the same reason (`pack.py`), and tufts are wide at the root with a rounded end (two rows of five points), or they stand out as thorns.
- The hairline is read off her photograph with a median along the line: one stray dark patch made two points on a forehead that nobody has. Look at the line of every new head from the front before anything else.
- What looks like a hole in a picture may be an earring that mirrors the background: put a loud color behind her and look at the spot itself.
- A layered cut (shag, crop, mullet) on a head whose own hair is combed close: `bash made/layers.sh <id> <slot> <folder> [seed]`, every length in mm by `CUT`. `close.py` keeps her head as it is, `under.py` takes the scalp's picture down to dark hair behind the hairline, `layers.py` lays the locks:
  rings from the hairline up, a row on each side of the parting from the hairline itself, a whorl whose locks cross, and beneath them a layer that rises with them at the crown (laid flat it let the background through under every arched lock). A lock may not stand off the head within 3 cm of its root.
  A crop is parted low at the side: a parting near the middle left a bare spot over the forehead from every angle tried.
- Fair hair is no darker than the skin, so its hairline cannot be read by darkness: give `MAP=<the game's map of her hair>` (Game/Resources/Ageing/<id>.png). Without it only the dark strands were taken for hair, and a blonde came out brown with bare temples. `ROOT=r,g,b` gives grown-out roots along the
  parting and the whorl alone (on every lock they stood in blotches all over the head), `SOFT` takes the streaks down: what passes in black hair looks like straw in fair hair. The layer beneath runs the way the locks above it lie, or it shows between them as bars.
- `baby.py` draws the single hairs of the hairline on the skin. The strip under the front edge (`hairline.py`, moulded heads only) is her own scalp again, half a millimeter below: without it a pinhole in the skin showed as a dark wedge. Find the exact pixel and what the ray hits there before changing anything:
  that wedge was put down in turn to skin tone, picture coordinates, shadow and normals, and was none of them.
- `press.py` may cut the skin only at her temple. Cut as far as the midline, the fill ran over the whole right side of the face (3,600 faces lying double).
- A head with new hair that wears goggles: `eyewear_head.py` for the head, then `eyewear.py`, or the strap lies buried where the old hairdo was. The game sizes and tilts what is worn by the bones of the eyes and the nose; `eyewear_head.py` now measures in that same frame (Kes's strap was 8 % too small and sank into her hair, though a preview without that rule showed it right). Hair up to 15 mm off the skin counts as lying on the head; what stands off farther hangs over the strap.
- Hair smoothed back to a puff (`cap.py`) did not pass in the game: from the side it reads as a knitted cap, however fine its strands. Cornrows wound into a bun of their own braids (`rows.py`, `BUN`, `TIE`) took its place on Nkechi: partings, braids and scalp give the eye what a smooth shell lacks.
- Braids and twists worn loose (`boxes.py`, `LOOSE`): look from the side as well as the front. The first ones hung across the eye from the side; pushed behind it (`FACE`, 42 mm behind the eyes) they slid down and lay along the hairline like a rope. Hair grips hair: what lies on the head is held to the way it was laid, and the front ones are swept back.
- A short natural on a head whose photographed hair is coiled already but shows as a smooth dome (Jide, own_N14): `curls.sh afro own_N14 m007 <folder> 35` with `HEAD=close DIP=0 TOP=3 SIDE=1.5 LUM=.0125 CURL=.0145`. The library's head is as wide as the hair, so the curls lie on it instead of standing off it, and his photograph stays as it is, hairline and sideburns.
- `SUN=<energy>` in `shot.py` lights her with one hard sun, as the game does. Dark slashes between curls show only so. `switches.py` lights made curls as one mass (`MADE`, `_Curls` 0.3).

**Men, and what the men taught (2026-12-30).** The library's men wear hairdos that stand 3 to 5 cm off the head like a helmet, and their own skin tells nothing of the skull under them. `MOULD=<breadth,length,top above the eyes, mm>` (`close.py`) sets the skull by real men's measures (154, 195, 114: ANSUR II), presses the whole hairdo onto it, runs the nape down to the person's own neck in one line, and brings in what lay on top of the ear. Then the cut is laid over it by `layers.py` as for the women. Seen and mended at the source, for every cut:
- a bare notch at the front end of a parting: ten locks grow on the hairline itself there and fall to either side;
- locks at the nape that fanned out sideways like a shelf: below the skull they hang straight down;
- long hair that opened down the middle of the back: some locks fall straight from under the whorl;
- a lock standing over the crown, curled back on itself or crumpled: held to the height of the cut, or left out;
- thin places: the tool looks for scalp no lock lies on and grows a lock there, twice over;
- bumps of the old head coming through from below (own_F9): what stands over the skull in front is pressed too, not only behind;
- black hair whose few lights are orange in the photograph: `SAT` draws them in.
- a flap of the old hairdo on the rim of the ear (own_N6): what no skin shares there goes in behind the ear. A short lock ends above the ear; on a head whose ear has no top, because hair always lay on it, `ear` lets the locks fall over it;
- a square end showing on the side of the neck (own_N9): a low lock is kept only where it comes out from under another;
- a man's sideburn is left as photographed (`under.py`): darkened with the scalp it reads as a pasted patch.
**Hair combed back (own_N5, 2026-12-30):** `sweep` 1 runs every lock one way, off the face and down behind, with no parting and no whorl. Its hairline is a row of fine short hairs lying back, turned round so that their thin ends are the edge, four rows deep at the temples; a lock starts as a narrow furrow, never as a square end. `BURN=<from,over>` (mm above the eyes) says where the photographed sideburn gives way to the darkened scalp.
**An undercut (own_N2, 2026-12-30):** `under` is the height above the eyes at which the long hair starts; below it nothing is made or darkened, so the short sides are the photograph's own. It needs a head whose sides were photographed short.
**A pale whorl** in the photograph is not taken for hair, and its points stood 26 mm off the skull and broke through the new hair: on a man's head everything above and behind the ears is laid down (`close.py`).
**A parted cut's front (2026-12-30):** in the game's pictures bare skin stood as a hole at the front of the parting (own_N6, own_F2) and the first locks began as square ends (own_F7, own_F9). `fine` 1 mends the three causes: the scalp there is dark from the hairline itself, not from 5 mm behind it; a row of fine short hairs crosses the parting and lines the temples, never out over the forehead; and a lock on top begins at half its width. `SCALP` keeps a fair head's scalp dark where `ROOT` makes the locks' roots lighter: a scalp as light as skin is not found by `greying.py`.
**Finer at the brow (2026-12-30):** beside Cyberpunk's and Fallout 4's hair the brow had too few ends, each too broad. `split` 1 makes every lock there two narrow ones, each with its own length and way (twice the ends for the same triangles; the parting's own locks stay whole, or skin opens between them), and lets some fourteen single strands fall out of line over them. The strand picture was never the fault.

**A square sideburn (own_N6):** it was not a lock but the head's own photograph, a long side lock before the ear. `TRIM=<from,over>` (`under.py`) thins it out strand by strand below `from` (mm above the eyes). Only its tip: taken off higher it reads as shaved by paint, which is out.
**Not wood (2026-12-30):** in the game's pictures of run 52720404527 the crowns of the swept cuts read as parquet. Three causes, each removed at its source for all nine straight cuts: (1) the layer under the locks still lay the way a parted cut falls, so on hair combed back its blocks ran crosswise; (2) the locks' roots were cut square: a root now comes to an uneven point (`locksheet.py`); (3) the photograph's whole range from light to dark was laid between neighbouring strands, though most of it is the light on a whole head: `SOFT` in `locktone.py` is now .24 if not set (.34 on fair hair).
**The skin under the hair (`shade.py`, 2026-12-30):** a photographed face has neither the shadow of locks that were never there nor the short hairs that grow before them, so our dark hair met clean skin along a hard edge, and that edge is most of what reads as a wig. Both are now laid into the head's picture from where that head's hair really lies: a soft warm shadow over some 7 mm, and fine hairs along the head's own hairline only (down the forehead with a fringe they read as painted bars: tried). It costs the phone nothing. The dark of the scalp (`under.py`) ends before the edge where the head's mesh meets the neck.
**The step at the brow (found 2026-12-30, by tracing the pixels of the bright line to the faces they show):** `hairline.py` lays the old moulded hairdo's front edge flat, but `layers.py` then read the head again from `pressed.npz`, so every layered cut until then stood on that edge: a step of up to 5 mm at the brow, seen as a lump of cut-off roots on own_N2 and own_N5 and as a block at the temple on the rest. It keeps the flattened head now, and on hair combed back the scalp sinks under the locks over 3 cm. Coils, rows and twists never had the fault.
**A collar is not a neck:** a piece that lies more than 8 mm off the head's edge is left alone (own_N9's shirt was torn by it, found in the workshop).
**The nape of a man's head (own_P23, own_P24):** `close.py` lays the nape on the line of his own neck, but the skull of `fit.py` ran on inward under it, so the neck's skin stood out through the hair as a triangle, and the lowest points of the head were pulled off the body's neck and tore. The skull now follows the neck there, and what lies near the edge where the head's mesh ends is not moved. The head's edge, which floated up to 8 mm over the neck that runs up under it (a ledge and a black line across the nape), is laid onto that neck, and the line from skull to neck is smoothed. The neck is looked for in the head's own material first: what the body has there may be a collar (own_P50). Where two skins lie over each other the hair follows the outer one. Under locs the drawn scalp ends with the lowest row; his own photographed short hair goes on below it.
**After a change to `close.py` run it again** (`CLOSE=1` in the workshop): own_N5's head had been laid down by an older one, and three of its points stood 14 mm out of the crown as a pale triangle.
**The phone's cost:** `seg` is the length in mm of a lock's segment. At 27 instead of 19, own_F9 has 10,088 triangles of hair for 13,184 and own_F2 9,784 for 12,852; side by side at the talk page's distance the two cannot be told apart.
**The head turned:** `TURN=<left,down,to the shoulder>` for `shot.py` turns neck and head. own_P1's braids, own_F9's mullet and own_N9's cut were looked at turned 55 degrees left, 55 right and 18 down, and tipped back 22: the hair stays on and clears the collars. In the game itself this has not been looked at.

## What a new haircut must pass

The owner, 2026-12-30: "new haircuts must be of comparable quality to the existing cuts and to external benchmarks and must be seamless and racially consistent with faces/heads". Judged in the game's own pictures, on the person who will wear it; one
"no" and it does not go in, and the person keeps the hair they have.

1. Beside the library's own hair (Business_Female_01, Female_Party_02, Male_Adult_04, Sports_Male_03), same camera, light and size: as fine in its strands, as soft at its ends, no glassier, no flatter.
2. Beside the same kind of cut in Cyberpunk 2077, Fallout 4 and other modern games: the cut reads as the same thing at the talk page's size and in the overhead view.
3. No seam: hairline, temples, round the ears and nape, from five sides and at the nearest zoom: no edge, step, gap, cap of skin or patch; it stays on when the head turns and clears the collar.
4. The person's own: curl, density and hairline of their people; colour that belongs with their brows, beard and skin; grey only by their years.
5. The phone: no more triangles than a head's budget (some 10,000 for the hair) and one material.
6. **A man or a woman, told at a glance**, from the whole face and not from the hair alone (owner, 2026-12-30, on own_P13: "is this a man or woman wtf"). own_P13, P17 and P60 wear Business_Female_03, whose photograph has the fringe painted into the brows and dark hair down both cheeks: in the game heavy brows and sideburns; and our own reshaping (more.py keeps the mix farthest from every other face) made the lower face longer and heavier than the library woman's: "she has a very masculine face". No cut mends that: the head goes. Every reshaped woman is measured against the head she was made from (chin, jaw), and `soften.py` gives her that woman's lower face back; it was enough for own_P10 in the workshop, not for own_P14. A head from the library is first held against the faces worn already: many are one woman under several names (Female_Adult_09 is Medical_Female_03, Yusra's; Military_Female_01 is Sports_Female_01). A short crop on a strong face (own_P14, P64, P10) fails here too.

The hard part is known beforehand: the library has no woman with a bare or shorn head, so what lies under a new cut must be made good first. Cuts that carry their own hairline (puffs, locs, a mullet with a fringe) come before undercuts.

### Verdicts on the twenty cuts of run 52711047157 (2026-12-30; looked at: one front, one side and one back picture of each, at rest)

- **Braids, rows and twists** (own_W5, own_W6, own_W7, own_P1, own_P2, own_P3, own_P6, own_P70): as good as the library's best (own_F8, own_N11, own_N12 in the same run); no seam seen. own_P70: the scalp shows between the braids low on the back of the head: to be filled.
- **Coils and short crops** (own_N14, own_P4, own_P5, own_P7, own_P32, own_P69): as good as the library's from the front and the side; from behind an even dark cap, plainer than own_N12's. own_P69's face is some thirty years younger than the woman of 61 who wears it: another face for her.
- **Straight cuts** (own_N1, own_N6, own_N9, own_F2, own_F7, own_F9): the shapes are modern and sit on the skull, but beside Cyberpunk's undercut and Fallout 4's swept hair the locks are too few and too broad at the brow and their ends too blunt. own_N6 (bare skin at the parting) and own_F7 (a step at the temple) failed outright; both recut since, with own_F2 and own_F9, not yet seen in the game. **None of the six has passed test 2.**
- Not tested on any of them: the head turned in the game, the overhead view, the phone's cost.

### Verdicts on the seven cuts changed since (run 52720404527, 2026-12-30; looked at: one front, one side and one back picture of each, at rest)

- own_N2, own_N5 and own_P49 for the first time: they sit right, the hairline and the short sides hold, no seam from the side or behind. Not good enough on top: the front edge is toothed and the crown reads as wood blocks. Recut (above).
- own_F2, own_F7, own_F9, own_N6: the holes at the parting are closed. Beside Cyberpunk 2077 and Fallout 4 the locks at the brow are still too few and too blunt. Recut twice since (`split`, then the three causes above).
- None of them has passed. The head turned in the game, the view from above and the phone's cost are not tested.

### Verdicts on the eleven heads recut (run 52729686631 of 1096f58b, 2026-12-30; looked at: one front, one side and one back picture of each, at rest)

- own_P23 (coils) and own_P24 (short locs): hold from front, side and back; not laid beside the library's best or the other games this time (tests 1 and 2 still to do).
- own_P49 (undercut): holds. own_N9 and own_F7: near; the edge at the temple is still hard.
- own_N1, own_N2, own_N5, own_N6, own_F2, own_F9: not good enough. The wood grain is gone, but the hair ends in a solid block at the temple or the forehead against bare skin (own_N2, own_N5: a lump at the brow; own_F9: the crown reads as clumps). Mended since with `shade.py`, not yet seen in the game.
- None has passed all five tests: the head turned in the game, the view from above and the phone's cost are not tested.

### Verdicts on the fourteen heads of run 52741005274 (of 6b830dca, 2026-12-30; looked at: one front, one side and one back picture of each, at rest, and close-ups of necks and napes; not laid beside the library's best or other games yet; not turned, not from above)

- **The five townsmen P23, P24, P25, P50, P51** hold from the front. From behind and beside, three had faults, mended since: P51's cropped sides were a flat grey plate with a hard edge, and P25 had the same plate behind the ear (the kept faces' picture has a one-colour cap painted where the hair was: `made/fade.py`, `CROP=1`, now grows cropped hair there from the man's own photographed nape); P25's rows broke into scraps at the nape, where the head's own mesh and the neck's lie over each other (`rows.py` lifts a man's rows 1.5 mm there). P23 has a few loose curls at the nape side: left.
- **The nine straight cuts** (N1, N2, N5, N6, N9, P49, F2, F7, F9) are better than the round before at the hairline (the shadow and fine hairs of `shade.py` show in the game), but stood on a step at the brow and temples: mended after this run (above). A lock that goes under the skin of the neck now ends there (`layers.py`); round the ears that rule bared the scalp, so it holds only below them.
- Not hair: N9 a red strip at the back of the collar, F2 patches in the scarf, P50 the strap pads (wardrobe, listed below).

### Verdicts on all twenty-eight cuts (run 52750857863 of 928e7044, 2026-12-30)

Looked at, of each of the 28: the talk page's face at rest, and the ten pictures of `HairFromAboveAndTurned` (head turned down one way and up the other from the front, the side and behind; from above at 48 degrees, near, and at a phone's size at 9 and 8 m), beside the same pictures of the library's own_F1, own_F8, own_N11, own_N12. The faces at rest were also laid beside four heads from the makers' own store pictures (three Cyberpunk 2077, one Fallout 4) at one size: ours stand near Fallout 4's, Cyberpunk's are finer at the edges; not the same kind of cut each time, and not from above. The at-rest pictures of the other 92 people of this run were not looked at. The phone's frame cost (test 5) is not measured for any: **so none has passed all five yet.**

- **Look right in every picture (14):** own_W5, W6, W7, N1, N9, N14, F2, F7, P3, P6, P24, P32, P50, P70. (W5 has some 12,000 triangles of hair, N9 11,700, N1 11,036: over the 10,000 of the budget, to be thinned.)
- **Not yet (14):** a front edge that is straight and solid from above, like the rim of a cap: own_N2, N5, P49 (combed back), P4, P5, P7 (coils). Scalp showing: P1 (a patch at the crown from behind), P2 (a small one), P69 (wide, and grey scalp looks like woven cloth). At the back: P23 (a crease across the head), P25 (scraps at the nape above the collar), P51 (the lowest ring of partings ends in a zigzag over the cropped side), F9 (gaps at the neck), N6 (a pale sliver on the top of an ear).

## Seen in the game's pictures of 2026-12-30 (run 52650836437, all 120, front, side and back), still to mend

All were there before the heads were rounded; they come from how head, hair and clothes meet.

- Hair cut by the coat it lies on: P11, P31, P74 (a tail in black ribbons), P58 (the collar shows through), F11 (dark scraps by the collar). Under a coat the hair is laid 5 mm off the body's own clothes, but the coat worn over them stands a centimetre and more out.
- A bright square in long hair: P15, faintly P58.
- Flat strips on the crown: N2 (new cut since), P42, and lying loose across it on P13, P17 and P60, who share one haircut.
- Blotches along the hairline at the temple: P22.
- A small gap or a dark triangle where hair, nape and collar meet: F13, P67.
- Eighteen of the women still wear a ponytail (seen 2026-12-30 in small pictures of run 52750857863, front, side and back): F5, P8, P9, P10, P12, P14, P16, P18, P21, P33, P37, P61, P62, P64, P68, P71, P72, P73.
- The scarf's colour in patches through what is worn over it: P24, P73, F2.
- The nape between collar and neck: P25, P44, P51, P75 (a ring of collar standing free, a dark scrap); P53 (a point of hair).

## The front edge, mended (2026-12-30, seen in the workshop's pictures, not yet in the game's)

Seen from above, the brow of six cuts read as the rim of a cap. Two different causes:

- **Combed back (own_N2, own_N5, own_P49, `layers.py`):** the row of fine hairs lay up to 1 mm under the real skin on half the brow, so a bare painted band showed and then the straight cut edge of the layer beneath; a rule meant for parted hair cut seven locks at the brow short; and the painted line was solid. Every lock at the brow now keeps clear of the real skin, two dense wandering rows grow in the first centimetre, the under-layer begins on uneven roots, and the painted line thins out over some 12 mm (`shade.py`, on by itself for these cuts; `FRONT=soft` forces it).
- **Coils (own_P4, own_P5, own_P7, own_N14, own_P23, own_P50, `afro.py`):** the clumps stopped 15 mm short of the hairline. Small clumps now run up to the line and a little over it; on hair cut close they also fill the nape, and its tufts lie over instead of standing up (from behind a row of them read as a crease). Tufts leaning out of the hairline were tried and are out: they read as thorns.
- **Studs (`close.py`):** a point of the head's own mesh left standing among points laid down (up to 15.6 mm behind Ilya's ears, 11.3 mm behind Jide's) shows as a pale smear or a flat piece. No hair of the head's mesh stands off the skull there any more (`STUD=1` where there is no `MOULD`).
- **Specks in the ear (`mesh.py`):** a deep ear reaches in under the cap; what of the cap lies over its hollow is taken out.
- **Points along a cropped side (own_P51, `boxes.py`):** whole boxes of parted scalp left a row of points over the cropped hair. They are cut off on one line now. His bone behind the ear runs into what is laid down beside it (`BEHIND=1`).
- **A grey scrap on the ear (own_N6, `under.py`, `EAR=1`):** hair photographed over the top of his ear stayed on it when the hair was cut otherwise. There the ear has the skin of its own lower half.
- **The neck through long hair (own_F9, `layers.py`, `"curtain":<z>`):** a thick inner layer hangs from the nape, so that it does not show between the locks when the head turns. 12,088 triangles: over the budget of 10,000, to be thinned.
- **Bare places at the crown (own_P1, own_P2):** boxes of 25 and 22 mm left too much scalp between the braids where they fall away from the crown: now 20 and 19 mm, 110 and 106 braids instead of some 70 to 80, both near 10,000 triangles.
- **own_P69** has no locs any more but a short natural afro: she is worn by two women of 52 and 61 in formal work, the grey scalp between the locs read as woven cloth, and her photographed hair shows a ruled dome from behind.

### The round of run 52767672359, and what it changed (2026-12-30)
28 new cuts judged in the game's pictures (face, side, back, from above; the head at rest, turned, up and down): 21 look right, 7 did not. Test 5, the phone, is not measured on any.
- **Hair combed straight back off a bare forehead (own_N2, N5, P49)** ends in a row of teeth from above, however it is broken up. No parted or falling cut has it. All three are parted and fall forward now. Do not use `"sweep":1.0` on a bare forehead.
- **A nape under the collar (own_P23):** the photograph's hairline ran 138 mm below the eyes and came out over the collar when he looked up. `NAPE=<z>` (`hairline.py`, `afro.py`) ends the cut there; the stubble under it stays on the skin.
- **Flakes at the nape (own_P25):** gone with `fit.py`'s mended nape, nothing else changed.
- **Bare sides under locs (own_P51)** showed the head's flat faces, each catching the light by itself. He wears them loose now. `AWAY=<n>` (`boxes.py`) pulls a lock rooted on the parting aside at the brow, where it ran back along it like a ridge.
- **A pale ring at the brow of grey hair (own_P69):** `greying.py` filled the skin between dark roots as if it were fair hair. It fills only fair hair now (hair against skin: own_F9 .29, every dark head .11 or less; the line is .18).
- **`nape` must be set** on hair that reaches the collar, or the back opens at the parting (own_N5).

### Seven more ponytails, and whole necks (2026-12-30, seen in the workshop's pictures, not yet in the game's)
own_P8, P10, P12, P16, P18, P62 and P64. own_P37 and own_P61 keep their ponytails: the library's two best, and beside all the new cuts they are variety again. Women who share a head get clearly different lengths (P14, P18, P62; P9, P16, P64; P8, P10, P72). What had to be mended in `close.py`, all of it at the nape of a slim neck (`TAIL=<n>,<z>`):
- **The neck went away with the tail.** The steps before the fold take the tail behind a neck for its surface and draw the neck out to it by 3 cm; folded with the tail, it left a hole one saw into the collar through (own_P18). The neck is now told on the head as it was, by height and by angle; where the nearest surface jumps back by more than 9 mm in 6 (15 at the side) the neck has ended. On a broad neck (`TAIL=1`, own_P52 and own_P80) the rule put grey patches back at the nape: slim necks only.
- **Long faces from the nape to the shoulders, and a black spike down the neck** (own_P12): a face of the tail that still holds on to the neck by a corner is left out.
- own_P9, P14 and P33 were recut on whole necks.
- **Where the hair parts at the back over a collar** (own_P16): a side part of more than 24 lays the back to one side and closes it.
- **A crop on this neck ends on clean skin** when the fold ends higher (own_P64: `TAIL=47,-62`).

### Eight women who all wore one ponytail (2026-12-30, seen in the workshop's pictures, not yet in the game's)
own_P9, P14, P21, P33, P68, P71, P72 and P73. Settings in `made/layers.sh`. A slim neck needs its own numbers (`TAIL=<mm the neck stands behind y 84>,<z where the tail's fold ends>`: 47,-84). A longer `seg` is the cheap way to fewer triangles: 42 took own_P71 from 13,816 to 10,892. Short sides (`under`) on hair photographed slicked back read as a helmet: not on own_P14.

### Seven more of the town (2026-12-30, seen in the workshop's pictures, not yet in the game's)
own_P26, P47, P48, P52, P54, P80 and P81 wore office or 1970s cuts, and P30, P52 and P80 were one head with one ponytail (P30 keeps it). Their settings stand in `made/layers.sh`. What had to be mended on the way:
- **Hair over the top of the ear (`OVER=<z>`, `close.py`):** taken for ear, it stood out as a shiny lump. Darker than skin and above z it is hair and is laid down. Side locks reach over it (`"ear":-20`), because the ear below has no top of its own in the photograph.
- **A tail in the head's own mesh (`TAIL=1`, `close.py`, with MOULD):** folded onto the line from the skull to the neck.
- **A neck that slopes backward (`fit.py`):** a line from the middle of the skull meets it twice, and own_P47's nape was drawn 5 cm down. Only the nearer skin counts now.
- **Combing back** needs a forehead and ears the photograph shows: it did not hold on own_P48 (ears hidden) or own_P26 (forehead hidden). They have hair that falls forward.

### The round of run 52781201919 (of 1c46acb4, 2026-12-30), and what it changed
All 43 heads looked at in six views each (front, side, back, near from above, small, turned both ways), beside the round before. By my own judgement 37 look right in the game's pictures; nobody has passed the whole bar, and the cost on a phone is not measured. Not yet right, and what was done (seen in the workshop's pictures, not yet in the game's):
- **own_P52:** the front edge a row of teeth, as all hair combed straight back off a bare forehead. A new cut that falls forward, parted in the middle.
- **own_P52, P80, a dark spike at the collar:** one point of the old tail's tip stood just outside the fold, and faces of the head ran 10 cm down to it. `close.py` leaves such faces out on broad necks too.
- **own_P25, flakes at the nape and a dark line across the neck:** the rows now end higher (`NAPE=-86`). On the heads shaped after the men the owner kept the head and the neck are two sheets that overlap; the neck's edge stood outside. `seam.py` tucks it under. Heads whose mesh is whole come back as they were. own_P51 and N6 have the same line and were not recut.
- **own_P21, P68, dark hair under the grey:** what is left of a tail in the lower half of the head's picture was not in the hair's mask. `greying.py` adds it on light skin; about thirty masks changed.
- **own_P9, a slit at the nape:** recut in 104a4df1.

### Three women who all wore one moulded hairdo (own_P13, P17, P60; 2026-12-30, seen in the workshop's pictures, not yet in the game's)
Their photographed hair stands off the head and hides forehead and ears, so they go through `press.py` (`PRESS=1`), and have three different lengths and two colours.
- **`BROW=<z>` (`hairline.py`):** the hairline read from such a photograph lies on the brow; this is as low as it may come in the middle.
- **Lit locks (`press.py`):** the brightest hair passed for skin, was not pressed and stood out as lumps (own_P60). High on the head and behind, all of it is hair.
- **Hidden ears (`press.py`):** the old hair's edge round them came through as dark specks. It is drawn in where the photograph shows no ear; the new hair has to cover the place, since what lies there is dark.
- **Her own jaw and temple** stay just under the edge of the mirrored piece, or dark dots show along the jaw.
- A side parting past 24 closes the back, but throws a lock over the eye unless the front is short (own_P60: 88 at a parting of 46).

### Hair to the shoulders (own_P11, P31, P74 and own_P15, P58; 2026-12-30, seen in the workshop's pictures, not yet in the game's)
Three women wore one side-swept lob with a crack through it, two wore one smooth mane. Five different cuts now; own_P15 and P58 are browns.
- **`LOB=1` (`lob.py`, called by `press.py` and by `close.py`):** such hair hangs as a shell round a whole neck. A face of the head with another face of the head inside it goes (seen by rays); a single layer is laid onto the skull or the line from skull to neck. A coarse rule by distance alone cut two holes into own_P15's neck: beside the neck only the rays decide.
- Under own_P15's and P58's mane there are real lobes and cheeks, but no upper ears: the side hair has to reach over them.

## The 22 who matter, as the owner saw them (2026-12-30)
Pictures of run 52795315663. The owner's words: Tamsin (F1) "looks terrible - like a mix of straight and afro hair"; Leila (F4) "looks like a teenage boy"; Paloma (F8) "has a white face and afro hair"; Sun-hee (F7) "looks like a child boy with a terrible greasy haircut"; Kes and Wren (W5, W6) "look like twins". All five had been passed here before.
- A library head is not right because it is whole: F1's and F8's own face and own hair do not belong together. F4, F5, F6 and F8 look more north European than the people they are.
- F4 was reshaped like P13: measured in grey, the jaw is 5 mm wider and the lowest point of the chin 7 mm lower than on Female_Adult_15 as shipped.
- A second reader, given numbers without names (it had seen the owner's five remarks, so not fully blind), put F1 last, then F3 (grey wig on a face under 40), F7, F8, F2 (stiff strips with holes behind the ear). Also: N3 and N13 read as brothers, N14's hair as sponge, N1's as wet. Hair out of 5 beside Cyberpunk 2077: loose cuts made here 2 to 3, braids and cornrows (W6, W7) 4. Nobody 5.
- F1's new cut is begun, not good and not installed: FAIR=<her hair mask> lets press.py find fair hair and leaves out what hangs before the ears; WAVY=<mm>,<wave length> in layers.py lets a lock swing. Left: lumps of the old hair over both temples, bare places at the whorl, straw-like ends, 14,704 triangles where 10,000 are the budget.

### Loose hair: `made/shell.py` (2026-12-30, the owner's word on own_F1: "loose")

The outside shape first, as one calm surface over a skull of real size; then the locks along it; then the strands. What was learned on the way, each seen in grey before it was mended:

- A lock is laid square to the skull's surface (`flat`), not to the middle of the head: near the forehead the two differ by 20 degrees, and every front edge stood 5 mm up.
- Locks lie like roof tiles, each front edge under the lock before it. Laid flat they cut through each other, and the crown read as torn paper.
- Over the crown lies one joined sheet a side, from the hairline to the whorl. Under it nothing gapes and no end of a lock shows at the parting.
- Fair hair needs darker strands underneath than its photograph has (`DEEP`, `COLS`), soft roots over a third of the length (`ROOTAT`, `ROOTLEN`), and little of the straight grain (`GRAIN`), or it reads as felt or as wood.
- A head without ears of its own is not mirrored (`MIRROR=1` turns it on): the mirrored temple left a crack over the brow.
- `model.py` did not write new picture coordinates of her own faces, only of added ones: it does now (`lent`).

- Seen beside the library's own photographed hair, evenly drawn strands read as brush strokes on felt. What was missing are the clumps: light and dark a few millimetres wide, with fine strands inside them. `clump.py` combs a stretch of the library's photographed hair straight (own_F11's side and back) and `locktone.py` lays it along each drawn lock (`CLUMP=<file>,<share>,<floor>`), in the wearer's own colour. It is strand material, as a hair artist's strand sheet is; the haircut on the head is still its own.
- On the crown, single locks side by side cut through one another and show as light and dark chips. Laying each lock on top of the ones before it was tried three ways and made the hair 2 cm too thick a side: out. What holds: one joined sheet a side on top (`top`, `topend`, `over`), strip beside strip from different locks of the strand sheet (mirrored, they made eyes like wood grain), with feathered ends; single locks begin below it (`under`).
- The skin press.py lends to the temples counts as hair for the hairline (`grows` in hairline.py), or the line jumps back above the ear and the corners of the forehead lie bare.

- The hairline is where a fresh reader put the worst faults of the first version, and each had one cause: a brown band (roots too dark over 5 cm: `ROOT` lighter, `ROOTLEN` .20), a straight cut edge (`RAG`: each strand of the picture has its own root over the first 3 to 5 mm), dark chips before the crown (the sheet underneath came out in front: with `top` it has no columns off the forehead), patches of skin (faces that carried the old hairdo's picture were given the picture of other skin, face by face: now under.py paints her own skin into their own place, by where they lie on the head, and the scalp's dark and the soft line `FRONT=soft` run on over them), a thin dark line at the temple (the open edge of an old sheet before her own skin: press.py dips it under).

- **`curtain`: loose hair falls from the parting, not back off the forehead.** Combed back, the whole hairline lies bare, and a bare hairline is the hardest thing there is to make: a second fresh reader still called it a bathing cap after all the mending above. With `curtain=<deg>` the joined crown starts along the parting alone and falls over the corners of the forehead and past the cheek (`sway`: how far forward it swings, `cend`: how far below the front ends it stops), so its front edge runs along the strands instead of across them, and her own hairline shows only beside the parting. The pieces that frame the face lie under it all the way and look out before its edge; laid over it, or coming up through it, they show as chips.

- Three smaller things a third reader named, once the fall was right (that reader put this hair first of three, before the library's photographed own_F11, and gave it 3 of 5 for a phone game, 5 being Cyberpunk 2077): streaks as strong as in the photograph read as ribbons (`EVEN` .66 brings lights and darks closer together); the joined crown must end below the ear and at uneven heights, or a shelf shows (`topend` -78); hair leaves the whorl in a turn, not as the spokes of a star.

own_F1, seed 5, about 7,700 triangles: `FAIR` and `MAP` = her hair mask, `MOULD=152,192,113 POLE=0,128,110 WAVE=2.0 SOFT=.30 GRAIN=.16 MELANIN=.5 SCALP=126,94,64 ROOT=156,123,86 ROOTALL=1 ROOTAT=.04 ROOTLEN=.20 RAG=.030 FRONT=soft SHADE=.15,.28 CLUMP=clump.npz,.60,.16 DEEP= SAT=.86 COLS=1.02,.64,.96,1.0,1.05,1.05 EVEN=.66 GAIN=1.0`, clump.npz = `clump.py f015_head_color.jpg clump.npz 806,110,985,462,330,3 62,215,205,488,350,3`, `LOOSE='{"part":20,"off":13,"root":1.6,"lift":62,"front":-128,"back":-166,"ragged":24,"wave":7.5,"length":128,"loose":0.75,"uneven":1.6,"step":[19,16,13.5],"wide":[34,29,26],"seg":[36,26,18],"side":4,"jaw":3,"low":-8,"frame":4,"reach":70,"rim":0,"hair":3,"curtain":46,"sway":-0.17,"open":54,"top":26,"topend":-78,"over":2.4}'`. Order: press, under, shell, locksheet, sheet, clump, locktone, shade, model. Seen in the workshop only, not yet in the game.

**own_F4 (Leila; the owner, 2026-12-30: "leila looks like a teenage boy").** What was found, in order:

- Her lower face brought back to the library woman's (`soften.py`, share 1) and hair to the collar made her a woman at a glance (a fresh reader: 95 %), but with brown eyes and dark hair on the same photograph she still read as British or Irish and 32: **colour does not change where a face comes from; the photograph does.** She now has the whole head of Female_Party_02, worn until now by own_F8 alone, who gets a new, older face. A second fresh reader: a woman, 96 %, "nothing real against it", 27, Mediterranean or Middle Eastern.
- That reader called her and own_F1 sisters, though the two photographs are of different women: the same cut at the same length does it. Two people who matter never get the same outline (length, parting, how far it stands out) in two colours.
- **A hood and a hair-do differ at three places**, all in `shell.py` now: the front edge ends in single strands on the skin (`rimw`, mm: two thin strips before the edge, on the way down to the skin); the parting shows as a line at the brow and closes toward the crest (`gap` below 0 = open; open all the way, sky shows through it) and begins at her hairline (`behind`, mm behind it; 7 left a stubble of painted scalp under the peak); neighbouring strips of the crown lie higher and lower (`ridge`, mm). `rows` rounds the crown's outline, `blunt` keeps that share of the lock's thin tips off.
- Sky showed as white dashes along the crown's outline: rays through the holes between painted strands. `SOLID=<half width>,<share of length>` in `locktone.py` fills them with darker hair, inside each lock's own outline only.
- Loose waves need both: the strand sheet winds (`CURL=<mm>,<turns>`) and so do the cards (`wave`, `length`), with neighbours nearly in step (`loose` .5; .9 looked like fish scales, in grey already).
- Painted scalp is reckoned pixel by pixel over the forehead (`under.py`): from the corners of the head's 15 mm triangles it smeared a centimetre out in front of the line. Skin is repainted only where her photograph is not her clean forehead.
- `press.py` drops hair of the old hairdo that lies out on the shoulders; a lock the shoulder stands in the way of ends there.

`made/loose.sh own_F4 f022 <folder>` builds her from `made/looks/own_F4.env` (9,900 triangles of hair, at the budget's edge). The last form (waves, front strands, open parting) has been judged by my eye only; nothing of it has been in the game yet, and nothing has been laid beside other games. own_F1 has the same front edge and parting now: `made/loose.sh own_F1 f010 <folder>` from `made/looks/own_F1.env` (8,500 triangles of hair), which stands over the settings printed above.
- Fair hair shows what dark hair hides: the filled holes of `SOLID`, half as bright as the hair, were leopard spots on her; its third number is how much darker the fill is (.52, fair hair .16).
- On the parting's near side the backdrop showed between forehead and hair, seen from the front on own_F1 and from the far three-quarter view on own_F4: the sheet stands off the skin there. `lining` (mm back from the front edge) closes it with the hair's underside, a strip from just inside the edge back to the scalp, down to the eyes only (lower, where the hair before it is thin, it is a slab), running out in a point. Look at every head from both front sides, 18 and -20 to -40 degrees: one side alone hid it.
- **Two fresh readers in a row called own_F1 and own_F4 sisters, with different faces, parting sides and colours: one length and one outline is enough.** own_F4 has thick waves now, 218 mm wide at the jaw where own_F1 has 179, parted nearly in the middle.
- A third reader said it again, with the new hair, and named nose, mouth and jaw. Measured (depth of the face in the eyes' frame, eyes left out): own_F1 and the new own_F4 were 3.5 mm apart, two important women on the median 4.7, and the nearest pairs of the library under 3: **its women are one sculpt, varied.** So her face goes 0.6 of the way further from own_F1's: `FACE=1 soften.py -- <own_F4> <own_F1> <out> -.6`, which makes what tells the two apart stronger and nothing else; eyes stay where they are.
- **The strand sheet, seen at full size, was burlap:** strands a pixel wide break up into light and dark dots, and on the head that is wood grain or a fingerprint (both readers' word). `COMB=<px>,<contrast>,<single hairs>,<patch>` in `locktone.py` averages the colour along the strands' own way (read off the picture itself), keeps what differs across them and adds lines one hair wide. The biggest single step of all of these. Always look at the sheet itself at full size, not only at the head.
- `TIPS` (.86 to .90, was .70): the small locks of one lock end near each other. Before, every end was a few long threads, "a torn curtain".
- Curls: `CURL=<mm>,<turns>,<start>`, 3.4 mm over 4 turns from a quarter of the length on (steeper is hatching), all locks nearly in step and neighbouring crown strips at one height, or the waves run against each other and swirl.
- **A head on another person's body brings pieces of its old neck along** (`whole.sh`): two skins within a millimetre show as dark cracks and would flicker. `neck_once.py` takes out what lies there twice (493 triangles on own_F8, 270 on own_F4, and own_F4's nineteen hidden beads, 3,600 triangles).
- **A drawn natural higher than some 33 mm is OUT.** Tapered and high in front (`FORE`, tried on own_W6 2026-12-30) a fresh reader gave it 1.5 of 5, "a felt cap", the worst of five, where braids and twists get 4: a cut that matters on a Black head is braided, twisted or locked, and told apart by length, parting and colour.
- **An old dye is dark, dusty and mostly grown out** (`DYE`): 146,70,36 from 82 mm was yarn on a doll; 84,44,31 from 112 mm is a person's hair.
- **Old skin kept under the mirrored temple only beside a slit that is really there** (`press.py`): where the patch closes it came through as dark scratches by the brow (own_W6, own_W7: 8 and 7 open edges, now none; own_P17 needs it and keeps it).
- **Four women with hair to the collar wear one haircut, whatever the colour and the parting** (a fresh reader on F1, F4, F7, F8, 2026-12-30). Length and outline must differ first.
- **Straight hair lies close**: `off` 7 and not 13 (169 mm across the cheeks, not 186). At 13 daylight showed between temple and hair from the front, which says wig before anything else does.
- **Hair past the collar rests on the back** (`drape`, mm farther out than the neck): without it the locks run on inside the clothes and the length is lost.
- **A photograph fitted to another head can scowl**: the inner ends of the brows come down and the relief keeps the crease beside them. `calm.py`, 3 points up; 5 and 9 made her look worried. What was left of the scowl was the mouth: `MOUTH=1.7 soften.py own own out 0` lifts its corners.
- **Skin is measured, not judged by eye**: two readers called own_F8 white, and her cheek was as light as own_F1's (L 65 against 64) though her people average 5 lower (`docs/PEOPLE_REALISM.md`: 55.7 against 61.0). `deeper.py` takes face, neck and hands down by that step on her own photograph; redness stays, or she turns olive.
- **Long hair lies on the shoulder and falls on** (`lie` in `shell.py`, 2026-12-30): a lock the shoulder stood in the way of used to end there, so no hair could be longer than the collar. Now it lies down on the clothes, goes on before or behind her as long as it was,
  and hangs again past the slope; its low part follows the chest (`chest` in `model.py`), not the head. `lie` = degrees from the face up to which hair falls to the front, `[her right, her left]` when the sides differ. In own_F2, own_F5, own_F6.
- **Beside the library's own hair** (test 1, one unlabelled reader, same camera and light, workshop): own_F2's waves 3 of 5, own_F11's library hair 2 ("clearly better", more modern, fits this world better). own_F11 has loose scraps at the collar that the reader marked down first; the comparison
  with a library head without them is still to be made. own_F5 and own_F6 got 2 (own_F6 2.5 the first time): cap-smooth crown, hard edge at the parting, even lower hem. No made hair has been held beside Cyberpunk or Fallout yet, so none has passed the bar.
- **Skin, lips, lids and eyes go together** (`lips_lids.py` after `deeper.py`): a deeper skin leaves the gloss, pink lids and light eyes of the fairer photograph behind. Cheeks on the library's scale: own_F5 74 to 58 (South Asian), own_F6 65 to 61, own_F2 68 to 62 (Mediterranean).
- **Ears that hair covers lie closer to the head** (`neck_once.py ... ears`: 78 mm from the middle, not 101). Locks pushed over a standing ear stick out as a hook; easing the push only makes the hook a bulge.
- A root colour much darker than the lengths (`ROOT`, `ROOTLEN`) shows wherever a lock begins, also halfway down: dark patches at the back. `ROOTLEN` .26 at most, and the difference small.
- **The relief map goes with the photograph.** own_F8 had another woman's brows in relief above her own painted ones: a pale smear over each eye. `NORMAL=` in `skin_of.py`.
- One length all round is a bob, and bobs are out: `layer=<mm>` ends the upper locks that much higher (62 on own_F8), so the hair tapers to the neck.
- Two faces in the same place are merged into one on the way into the file, whatever way they look: a back side needs points of its own, a millimetre off.
- **What long moulded hair hid may not be there at all** (own_F3, Odile): no ears, no skin down the back of the neck, a shirt open 9 cm behind and slits between neck and collar that show as black triangles. `YOKE=<height of the collar behind>` runs `yoke.py` on the finished head: slits closed ring by ring, skin and cloth laid along the edges that are really there (a generic fill folds), an inner side for the skin that stands over the shoulder. `cloth.py` takes the old hair's shadow out of the shirt's picture. Other black triangles at a collar may be the same slits.
- **`SCRAPS=1`** (`press.py`): loose bits of the old hair, its flap over the temple, and the row of faces beside the new hairline that still carry its picture. That row was a dark ribbon down her temple.
- New skin borrows its picture only from points with clear skin all round (14 texels): one at the edge of the old hair gave a brown strip by the collar.
- **The front edge needs hairs that grow before it** (`baby=<a side>`, 34 on own_F3): short single strands out of the skin, some a little before the line. Every reader so far called the bare edge the rim of a wig.
- **More relief is not more hair** (own_F1, 2026-12-30; five unlabelled sheets, each read by somebody new, installed version against trial, rows swapped). Fine details alone (`baby`, `fly`, `FEATHER`): "hardly" better, 2 against 2. Strips of the crown lit as round locks with sunk edges (`round`, `sink`) on the installed cut: "somewhat" better, 2 against 1.5. The same with a rough layered cut and wide waves (`layer` 88, `wave` 10.5, `uneven` 2.8, `ridge` 1.8): worse three times, 1.5 to 2 against 2 to 2.5: "painted straps", "clay". With calm waves and finer locks (`layer` 62, `wave` 5.5): still 2 against 2.5. So the installed cut stays, and `fly`, `round`, `sink`, `deep` stay off for everybody. Fine strands with a varied tone win over any drawn relief.
- What the readers name in every version, and what is to be mended next: strands that run together in a dark pinched dot at the whorl, a hard edge at the forehead and parting, and the front edge from temple to jaw as one flat curtain.
- **Seen in the game** (run 52854780187 of f9f39cdb): the made loose hair of own_F1, F4, F7, F8 is whole from every side and lies on collar and back; it is lighter and greyer than in the workshop. own_F8's face reads harder than in the workshop (low brows, broad nose, heavy chin). own_W6's goggles hung on the bone of her neck and stood a hand before her as soon as it leaned back: the cups now go with the chest and only the strap at the nape with the neck (`Game/Play/Eyewear.cs`; not run yet).
- **A photograph is fitted on the surface, not on the flat picture** (own_F8, `made/surf.py`). skin_of.py fits two photographs by eyes, nostrils and mouth alone; between those marks her arched brows became straight ones that fell towards the nose, their outer ends were lost and her eyes came out narrow: a scowl, and a man's look in the game's light. Raising the brows on the flat picture (calm.py) only hid it. Once the head has the other's very shape, every texel looks up the same place on the other's face (within 0.4 mm at eyes and brows). A fresh reader, told nothing: a woman, 95 %, 30 to 38, Latin American first (40 %); before: 92 %, "worried and wary". `made/unpaint.py` takes heavy make-up off a photograph. Look at the photograph beside the fitted picture, enlarged, before mending an expression.
- **`FEATHER=1`** (`locksheet.py`): a lock parts into about ten fine ends, not three or four broad ones: the broad ones read as torn ribbon.
- A parting drawn with a ruler is a seam: `zig=<mm>` lets it wander, and `gap` .1 closes it.
- **Glasses go under loose hair**: `SKIN=<id>` in `eyewear_head.py` leaves the hair out when the arms are fitted. Refit them whenever the hair changes.
- `shot.py` now draws skin and cloth from their outer side only, as the game does: with both sides drawn, the inside of a neck in a wide collar stood in every picture as torn orange skin.
- What two fresh readers said of her: a woman (97 %), about forty; the hair 2 of 5 both times, before and after the soft edge (the second saw the parting before it was closed). Below the bar still.

### Three men (own_N1 Dace, own_N13 Dario, own_N14 Jide; 2026-12-31, seen in the workshop's pictures, not yet in the game's)
Read by fresh readers who were told nothing; marks out of 5 beside Cyberpunk 2077. Below the bar's "as good as" all three, but each better than what he wore.
- **Dario: rows to a low tie** over his own photographed crop: 3.5 (read before the grey plate at the sides came off; not read again since). **Jide: thick rows tied high**: 3 with the tie low, where his old coils had 2; the high tie has not been read. **Dace: a rough short crop in his beard's colour**: 2.5, against 2 for the
  wet-looking cut he had and 2 for the library's own hair ("office or suburban"); since then the sides lie closer.
- **Tried and out:** loose curtained hair on a bearded man (own_N3) reads as a wig: 2; he keeps his photographed crop. Short locs on Jide: 2 (square ends, standing off the sides). His own crop grown over a true skull with no hair on it: 1.5, "paint on a bald head". A close crop needs something standing on it.
- **The grey plate goes** (`BARE=1`): `edge_tone.py` paints a flat blue-grey scalp under rows, and every reader named it. A head whose photograph has cropped hair shows that between the rows and at the sides; one with a smooth dome gets it grown from its own nape first (`GROW=1`). Partings in the person's own scalp tone, dark, not in the
  colour of the forehead (`SKIN`): that drew orange lines.
- **Measure the hairline before blaming the hair.** Jide read as bald from the front: his line stood 67 mm above the brow, a real one 61 (Dario's 59). `DOWN=8`.
- **An ear is not a stud:** `close.py` laid down whatever stood off behind the ears, on own_N1 25 mm of his own ear rim, and the ear looked torn. What hangs on to an ear by skin and stands off as far stays. The 34 recut heads were measured against their originals; eight men whose points had moved were looked at in the game's pictures: their ears are whole. The rest of what moved is the old hair of women on one library head, by its place, not looked at.
- **Hands make rows uneven** (`HAND`, `HANDSEED` in `rows.py` and `boxes.py`): with all rows alike a reader saw "a ribbed shell". `ENDS`, `ENDR`, `FAT`: length and thickness of the loose ends, thickness of the rows.
- **Two men with one idea are twins from above**, whatever their faces: one tie low and short, the other high and long.
- `ASIS=1` (`press.py`): a head shaved or cropped close has a true skull already; pressed, own_N3's eye corners tore. `HANDS=<rows>` (`deeper.py`): where on the body picture the hands lie; it stops if it finds none.
- **Read again as installed, by a harsher reader:** Jide 2.5 ("moulded cap", hard hairline), Dario 2.5 (tail ends cut like straws), **Dace 1.5 ("a cheap wig")**; no two of them taken for the same man or for brothers. The marks above were given by others, one reader each: they are good for saying which of two pictures is better, not for a grade.

### Three more (own_W7 Nkechi, own_N7 Emmett, own_N4 Ettore; 2026-12-31, seen in the workshop's pictures, not yet in the game's)
- **Nkechi**, her kept face untouched: beside what she wore, unlabelled, 2.5 each, "ship A" (the new one): woman 75 % from the front where she was 60. Uneven rows and dark partings instead of "evenly spaced orange stripes", and two thin braids left loose on each side (`FRAME` in `rows.py`). One alone before each ear reads as a sidelock: always two, from the corner of the
  forehead, of different lengths. They start 2 cm behind the hairline between two rows; begun at the line they showed a chopped end. `ROUND=9`: with six sides the bun showed its corners. Those two were mended after she was read.
- **Emmett: the best way yet to a man's cut.** `under` keeps his own photographed short sides and nape, on a true skull, and only the top is made: no seam, no edge at the ears, no helmet behind. Do this first for any head whose sides were photographed short. Not read by a fresh reader. His brows hardly showed: `browgain.py` makes the hairs he has darker; `brows.py` blots thin ones.
- **Ettore keeps the library's neat cut** (the owner: such cuts may stay on the rich) **but not its bulk**: `slim.py -- <own fbx> <pressed npz> <out fbx> .7 .2` takes the moulded hair behind and at the sides 70 % of the way to the true skull and leaves the front: 184 mm wide became 159. Same photograph, no triangle more, and the "smooth helmet" is gone. Next for everybody who keeps a moulded
  library cut. A made cut parted low fell into a bowl fringe, and hair swept back ends in teeth (above): both out for him.
- **With a hair map (`MAP`), `close.py` counted nothing just over an ear as hair:** those points stood still while the hair above went in, and a corner stuck out over the ear. They follow their neighbours now. Heads built with `MAP` before this may show it.
- `install.py` stops when the same head had lashes (`_opacity_color.png`) and the new folder has none: Emmett's were lost that way for a minute.

### Two men wear their own photographed crops (own_N2 Ilya, own_N5 Eamon; 2026-12-31): and what a second reader said
- **Three cuts of Eamon on one sheet, unlabelled:** his library head's own close crop 3.5 of 5 (the best mark a strict reader has given any head here: "a plain military crop, best for the rugged 40-year-old"), a rough top made on his own short sides 2.5 ("a separate toupee over shaved sides"), the grown-out cut he wore 1.5 ("clearly a wig"). He has his own head back as it was (ae1a9f09), to the last file.
- **A second reader, on Dace and Ilya, did not follow that:** Dace's made crop 2.5, his own photographed hair on a true skull 2 ("a smooth painted cap, wet"); Ilya's made undercut 2.5 ("a separate wig over shaved sides, boyish"), his own crop 2 ("suits a marksman", but "a hard geometric hairline"). One reader's marks swing by about 1, so this is no rule that the photograph wins. What holds: a dry crop with a soft photographed hairline is as good
  as anything we can make (Eamon); hair photographed wet is not (Dace keeps his made crop; flattening its shine made a rubber cap of it); try both on one sheet.
- **Ilya** had such a photograph too, a disconnected undercut hidden under a tall ridge and loose spikes. Now: `close.py` (MOULD=153,192,113 POLE=0,128,112 MAP=looks/own_N2_hair.png), `slim.py` with CARDS=45 and shares .75 .75 (.35 in front left the ledge that second reader saw; not read again since; the ridge comes down to a real head, the spikes go, lashes stay), and `fade.py` with PALE=62,14 CROPLUM=105 LIFT=.80 (only the pale splayed whorls at the back are covered with his own crop). No made hair, 300 triangles less than the library's. The made cuts tried
  before: he read as 23 to 25, in this crop as 26; the game draws his 41 years on top, which the workshop does not show.
- **Tried and out:** growing the crop over the whole crown (`ABOVE`) and drawing a softer hairline of single short hairs: painted hair, at once. The photograph's own front stays.
- The mask of a made cut must not be left behind: `greying.py --only=` after going back.
- **Lio (own_N6)** has his cut of before with the fine strand sheet and fuller ends (SOLID=.46,.84): the noodles and the strands that hung free behind him are gone. Not read by a fresh reader.
- `close.py`: what follows its neighbours over the ears must be hair in the picture too (an ear's top could go with it).
- **Long hair that lay on the shoulders sank into the coat in the game** (own_F5 Amity, own_F6 Yusra, run 52872630480; the workshop had shown nothing). Nobody in the game stands as the model does at rest: the neck leans ahead and the head back on it, which carries the head, and all hair hung on it, some 2 cm forward into the back. `shot.py` now stands them so: `ARMS=42 TURN=0,-12,0,20`; look at every head with long hair in that stance before installing it.
  The cure (`shell.py` chest, `model.py`): hair that lies on her goes with the very triangle under it, by that triangle's own weights, and passes over to the head between 4 and 12 cm under the eyes. Tried and not enough: the chest's bone alone; the six nearest points of the skin (a hole between the shoulder blades). own_F2, F5, F6 rebuilt; looked at in the workshop from four sides, F5 also with the head turned 20 degrees either way; not yet in the game.
- Open: Iskra's scarf (gaiter, 8 mm off the body) shows through her vest (10 mm) in red patches; it is the clothes' build, for everybody who wears both.
- **Every own head's cheek against its people's measured mean** (120 heads, 2026-12-31; mean of `docs/PEOPLE_REALISM.md` + 3 for the library's scale; a spread of some 6 either way is real people). Two stood far out: own_N11 Desmond (65, as fair as Tamsin; West African 41) and own_F13 (62; East African 41); four men who live out of doors were about 10 over: own_N1, N5, N6, N7. Taken down on their own photographs by `BEARD=1 deeper.py <L> <b>` with `HANDS`:
  N11 48,26 (860,1010) · F13 49,27 (0,270), then `lips_lids.py` 39,21,14 .7 · N1 64,26 (760,1010) · N5 67,26 (790,1010) · N6 65,33 (600,1010), then `eartop.py` 326 · N7 67,26 (860,1010). These act on the finished pictures: after a new cut of N1, N6 or N7 run them again. Seen in the workshop before and after; not yet in the game. Left as they are: own_P46 (45, Mediterranean 61: a dark man under that word), own_P10 (+7).
- **Points of the face that follow the neck** (`model.py` takes them off): at one corner of the mouth of the library's Female_Adult_11 and 12 seven points hang a tenth on the neck and stick out as a dark notch when she looks up. Of 202 heads: own_F7 (rebuilt, clean), own_P68, own_P73, own_P61 (to be mended at their next cut).
- own_F7's hair rests on her back by `drape`, and now goes with the cloth under it as `lie` does (`shell.py`).
- **The skin between boxed braids (`made/partings.py`, 0,0,576,186):** painted in the forehead's own colour it drew an orange net over own_W5's head in the game. Now .6 as light on own_W5, W6, P1, P2, P6, P70; seen in the workshop on own_W5. After a new sheet run it again. The rows (P3, P25, P32, P51) lie otherwise on their sheet: not touched.

### The masked man of the opening (own_N15; 2026-12-31, seen in the workshop's pictures, not yet in the game's)

He wore a fair face of thirty that two townsmen wear as well, and his mask had gone missing with an earlier dealing of the faces. He is written as a Mediterranean man of 63, broad.

- **Whose head:** `Delivery_Male_01` whole: weathered and dirty, full beard, a knitted cap; nobody else wears the library's own copy. The first try, `Male_Adult_05`, is the face of five bearded townsmen under three names, and dealing them others gave a bearded man of 58 a face of 30: taken back. Tried and left before that: `rel_MA19k` (Dace's man), `rel_MA21pk` (Dario's man), `Construction_Male_08` (a hard hat, too young).
- **How it is made:** `FACE=1 soften.py` lays the library's own shape on the body `Male_Adult_11` (share 1), `lips_lids.py` makes the iris brown (24,8,14). No hair is made: the cap and the beard are photographed. The mask fits as it is; its straps run in under the collar.
- **His years:** the photograph is of a man of about 35, and the game greys the beard and the brows and draws the lines of 63 on the skin. Previewed with the shader's own sums for the grey; the lines have not been seen on him yet.
- **Wool is not hair:** `greying.py` told the cap for hair, so it would have gone grey with him. `CAPS` holds the cap's lower edge on the head's picture; own_P46 is made from the same head and is mended with it.
- **own_P46 is a reshaped copy of this head** and five guards and townsmen wear it. Their cap is dyed rust (`made/capdye.py <in> <out> 25,12,16`), theirs is a dark beard at 35 and his a grey one at 63. Side by side they are still like brothers: listed for a face of their own. **Done the same day:** own_P46 now wears `Fire_Male_04` whole
  (nobody in the game had this man: compared with the 41 own men in the checkout, nearest .85 to own_N9, another man side by side): dark short hair as photographed, stubble, soot and old scratches, about 35. His face shield is modelled in the lashes'
  part: `visor_off.py -- <in> <out>` takes it off, then `whole.sh own_P46 <folder> Fire_Male_04`, `round.py`, `install.py`. He has no lashes of his own. Still unworn in the library and worth a look: the other firemen's heads, `Pilot_Male_02` (greying beard).
- `greying.py --only=` left a new person out of the table without a word: a new row is now added at its end.

### Three more women who were taken for men wear nobody any more (2026-12-31)

(Later that day own_P17 and own_P60 came back with new faces: "Townswomen who were an important woman over again" above.)

own_P14, own_P17 and own_P60. Bringing the face back to the library woman it was made from (`FACE=1 soften.py`, .85) changed next to nothing: Female_Adult_02 is as heavy in the jaw herself, and Business_Female_03's photograph has
a fringe painted into the brows and dark hair down the cheeks. So their twelve wearers were dealt eleven other faces by hand under `cast_faces.py`'s rules (nobody twice in a place, five to a face, two of one head not in one place),
and the three rest (`"out"` in `data/principals.json`: not in `RbPeopleData.cs`, so no passer-by wears them either) until they have another photograph and another shape, as own_P13 got. own_P64 (three South Asian women, no other face for them) still wants the same.

### The townswoman the owner took for a man (own_P13; 2026-12-31, seen in the workshop's pictures, not yet in the game's)

Five women of the town wear her. Her old head was Business_Female_03's photograph (a fringe painted into the brows, dark hair down both cheeks) on a face our own reshaping had made long and heavy in the jaw.

- **Now:** Female_Adult_17's photograph, taken to a Latin American woman's skin (58, 27) with brown eyes, and loose hair to the shoulder. Everything is in `made/looks/own_P13.env`.
- **She was nearly somebody's twin.** On the photographed woman's own shape she stood 1.0 mm from own_F14, who matters in the story (different women: about 4.7). With 65 % of Business_Female_03's shape she measures 2.97 from own_F14, the nearest of the 31 faces of those who matter and the library women they were measured with, bar Business_Female_03 itself (2.61) and own_F14's photograph (2.89). Measure this before a head goes in, not after.
- **`browfull.py`:** brows photographed plucked and drawn on are grown back along their own line in short slanting strokes; `browgain.py` only made the line blacker.
- **`shell.py`, `meet` (default 179):** the two halves of the joined sheet stopped a degree short of each other behind, a row of pinholes down from the whorl. 184 lets them overlap. Only own_P13 uses it.
- **A fresh reader, told nothing:** a woman, 95 %; about 35; southern European first, the Levant second; the hair 2 out of 5 beside Cyberpunk 2077, for the hard edge at the parting that all our loose hair has. The reader found the forehead huge: the hairline stands at about 61 mm, as on real women.

## Long hair behind: it hangs from the back of the head to the shoulders (`slip`, `hang`, `clear` in shell.py)

Seen in the game (run 52881267208): from behind, own_F5's and own_F6's long hair made a shelf at the collar, and own_F2's a line. The hair at the nape went with the head down to
112 mm under the eyes and with the clothes from 167 on, so when the head leans back the 5 cm between folded. Behind the neck long hair touches nothing: it hangs between the back
of the head and the shoulders. `slip=-50` begins that 50 mm under the eyes, `hang=.72` is the share it goes with the chest at the nape; `clear` (mm, 3) is how far it lies off the
cloth: 7 to 9 where the collar's edge showed through. own_F2, own_F5, own_F6 and own_F7 have it.

**The first form was wrong (`slip=15`, run 52890477057).** It began 15 mm over the eyes, on the skull. The skin of the nape goes wholly with the head down to about 70 mm under the
eyes; the hair over it already went half with the chest, swung about 4 cm forward of it, and the nape's dark painted skin stood out behind as a slab on all four women. Hair that lies on the
skull goes with the skull: shell.py now stops at a `slip` over -40.

**It was not seen in the workshop because the stance was wrong.** `TURN=0,-20,0,30` puts the neck ahead of the chest. In the game the chest leans ahead under a level face, so
the neck stands back over the chest. **The stance to look at is `ARMS=42 TURN=0,-30,0,-10`, then turned (`22,4,0,-10`), then down (`0,14,0,-10`).** Checked on own_F7 both ways: with it
the file of bab012f8 gives that run's picture (the chopped ends at the collar) and the file of b080a6fe gives this run's (the slab). It was matched by eye, not read from the game's bones.

## Do people look the age they are written? (2026-12-31)

The game draws years on a face only from six years over its photograph's age, and hardly any on East Asian and Black skin under 45 (`Ageing.Later`). So whoever's photograph looks younger than the
age it is entered with stays that young. Single pictures, each judged alone by fresh readers who were told nothing (ages read / written):

| who | read | written | done |
|---|---|---|---|
| own_F7 Sun-hee | 22, then 32 and 34 | 33 | `years.py f 1.05` |
| own_W7 Nkechi | 19, then 24 and 27 | 28 | `years.py f .8` |
| own_W5 Kes | 20 and 21; 28 at .75, with a smudge under the eyes | 26 | `years.py f .5` (this share not read) |
| own_N1 Dace | 32, 33 | 26 | nothing helps yet, see below |
| own_N14 Jide 40, 43 (40); own_N13 Dario 30, 29 (27); own_N11 Desmond 29, 30 (34); own_N2 Ilya 35, 38 (41); own_W6 Wren 27 (27); own_F4 Leila 26 (24); own_F6 Yusra 42 (39); own_N6 Lio 29 (29); own_N3 Ash 34 (38); own_N7 Emmett 30 (33) | | | left as they are |

The first ages came from one sheet of all 21 people and were wrong for several (Jide 50, Wren 22): an age is judged from one picture at a time.

**`made/years.py <head picture> <m|f> <share> <out>`** lays a share of the older face's lines, the map the game itself uses, into the person's own photograph, without the map's faint mottling (a reader took
it for dirt). It is run once, on the finished head picture; **after a new cut of own_F7, own_W7 or own_W5 it has to be run again.** Two of the faces the owner kept are among them
(W7, W5): their shape and photograph are the same, only the folds are a little deeper.

Out: the lines taken off instead of laid on (three men got pale lines across the forehead), and own_N1's stubble thinned by .45 and .65 (read 32 as before, and painted).

## Four trials that lost (2026-12-31)

Each was judged beside the hair in the game by a fresh reader on an unlabelled sheet from the workshop. All four are out; the code is not in the repository.

- Leila (own_F4) without the drawn single strands before her front edge (`rimw` 0) and with stronger lights and darks: 1.5 of 5 against 2. Without them the hairline ends in short stubs.
- Leila's crown smoothed and built twice as fine (its outline turns 15 to 33 degrees at a corner, in pieces 12 to 14 mm long): seen in grey only. It makes the bowl smoother, and the bowl is the fault: the crown is one sheet with a hem, and the locks begin under it.
- Amity (own_F5) with her own photographed hair drawn back and one thick three-strand plait over her shoulder, cut from her photographed ponytail: 1.5 against 2, and 2 against 3 on a second sheet to a second reader. The plait's strands were praised once; the library's crown reads as a painted helmet and the plait as stuck on.
- Yusra (own_F6) with stronger lights and darks (`EVEN` 1.61 for .95): 2 against 2, the one in the game preferred by a hair, because the streaks begin to look drawn. Measured on the side of the head in the game (run 52881267208), the 95th over the 5th percentile of brightness: own_F1 2.1, F5 and F2 1.9, F4 1.7, F6 and F8 1.5; the library's own hair on F10, F11 and F12 1.8 to 2.1. Colour is not what keeps loose hair at 2 of 5: the readers name flat cards, stringy ends and a hard parting.

What is left to try on loose hair is another way of building it, not another setting.

### Other ways of building it, tried the same day

Each on an unlabelled sheet beside the hair in the game, read by fresh readers (Cyberpunk 2077 = 5; new against installed). None is in the game; the code is not in the repository.

- Tamsin (own_F1) combed hair by hair and gathered into separate locks, nothing closed beneath: 1.5 against 2.5, and 2 against 3. Flat ribbons with hard edges, a patchy hairline.
- Tamsin with thin see-through locks over the hair she has, blunt at the root: 2.5 against 2.75, and 2 against 2.5. The same with frayed, sunken roots: 2.5 against 2.5, and 2.5 against 2, for 2,600 more triangles. A tie, not taken.
- Bare scalp painted along the parting and a few loose hairs at the front edge. On fair Tamsin it won narrowly in both orders (2.5 against 2.5, preferred; 2.75 against 2.5). On dark hair it lost all four readings, on Leila (own_F4) and Sun-hee (own_F7), in two forms: "a stitched seam", "a wig cap". Out for everybody.

What every reader named, in every version, is still there: a smooth closed dome at the crown and behind, ends all of one length and as thin as needles, broad painted streaks. Loose hair stands at 2 to 2.75 on these sheets.

### The crown and the back seam, closed: `made/whorl.sh <finished fbx> <out fbx>`

The two halves `shell.py` builds end at the whorl with nothing beneath them, on all nine heads that wear it. The scalp lies 5 mm and more lower there, so from the game's height a chip of sky stood on the outline of the
head, and behind the seam between the halves was open as a dark slit. `whorl.py` lays a small round of hair over the whorl, its rim under the sheets and its tone taken from the hair it meets, and a strip of hair just under the
seam: 152 triangles, the same pictures, everything else in the model unchanged (`lay_in.py`). Run it after `model.py` on every head cut with `shell.py`; not twice on the same model.
**Room for what they wear.** Hair that lies on the shoulders needs `clear` for the garments of `RbWritten.cs` too, which the workshop does not show: a bomber stands 9 mm off the body, a vest 10, straps 17, a cape 19. Iskra
(own_F2) wears a vest and had `clear` 7: in the game (run 52901206633) the ends of her hair sank into it and came out again as scraps. Now 16.

In own_F1 to F8 and own_P13. Looked at in the workshop from three sides each, near the crown; not judged by a reader and not seen in the game yet.

## Lio's hair is browned by the sun

A fresh reader of the 21 in the game (run 52881267208, unlabelled, shuffled) took own_N6 and own_N7 for brothers: the same black hair, much the same face. Lio works on a roof in the sun, and black hair
bleaches to brown there: `TINT=78,56,39` with near-black roots; own_N7's stays near black. A picture of the hair only: no data build is needed for it.
