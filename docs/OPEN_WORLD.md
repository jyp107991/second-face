# The open world: alive, inviting, dynamic (DRAFT, second form after three adversarial reviews, 2026-12-29)
The owner: "the world needs to feel alive and invite exploration and feel dynamic"; first worked out here, "before we integrate into broader to do list for v1". So this is a proposal: nothing is decided or built, and the one list in
`PROGRESS.md` §0a is not changed by it. It stands over the paragraph on the open world in "Two judgements on the plan" there.

## 1. Where we stand, measured
`python3 tools/world/walk_roads.py <world folder>` on the game's branch: every road at the game's jog (3.2 m/s), a place or ruin counted when it lies within 40 m.
- 39 roads, 95.6 km. The middle one takes 11.8 minutes, the longest 38.8.
- 86 % of the way has no place and no ruin beside it. On the middle road the longest empty stretch is 6.1 minutes, on the worst 24.8. All 39 roads have one over 40 seconds. Trees, stones and scrub stand there (`WorldScatter`, `WorldDetails`); no people, no animals, nothing made by hands.
- The "470 m, two and a half minutes" said earlier the same day was the way to the nearest place or ruin of any kind, not the way between two places.
- Zoomed out as far as it goes (26 m) the screen is about 28 m wide and shows 8 to 18 m of ground ahead: 3 to 6 seconds of jogging.
- The 40 m counts more than is seen: the picture reaches some 14 m to each side. So the roads are emptier still.
- 18 of the 39 roads are longer than 2.5 km and hold 71 % of all the kilometres. The Sallow's ten have a middle length of 1,150 m, six minutes.
- Playtime (`PacingTests`, one of its simulated stories, 66 hours, assumed speeds): talk 23, travel 12, looking round places 11, jobs 8, ruins 7, meetings on the road 3, story fights 2 (10 of them). It takes a journey as 2.5 minutes; at a jog the middle road is 12, and the 250 or so journeys would be about 50 hours.
  Without travel there are about 54 hours. From now on empty walking counts as none: the 60 hours have to come from things to do.
- 78 road encounters exist, met only on a journey by the map. News already travels from place to place and is bent as it goes (`Frontier`). 67 world events. A place's `prosperity` is stored and read by nothing.

## 1a. Why the map is so large and so empty (the owner asked, 2026-12-29)
There was no good reason. (1) The size was carried over, not designed: the story's land is 700 x 500 km and was meant to be crossed on a map (`DESIGN.md` §13c). When the game became one continuous world it was shrunk evenly, 32 m to the kilometre (`tools/unity/world.py`), and nobody timed how long the walks would be.
(2) It was listed as a decision for the owner with "yes" assumed (`DESIGN_UNITY.md` §11.4, `BUILD_PLAN_V1.md` §9.4; the alternative named there, a smaller world with more montage, is close to what is agreed now). No answer to it was found. (3) What should have filled it was not built: `DESIGN.md` planned about 120 locations, there are 40 and
52 ruins, which came later; the travellers, caravans and patrols for the roads (`BUILD_PLAN_V1.md`, "5b") are still only planned.
**The rule from now on:** a distance one is meant to walk is set by the minutes it takes and what is met on it, never by the story's map. The size stays for now: shrinking fills nothing and means laying land, roads and rails again (§3). It is looked at again once the first region has been played.

## 2. What the leading games do
| Game | What it does | What went wrong there |
|---|---|---|
| GTA 6 | Things happen to others whether or not one joins in; much is found by overhearing people, by seeing a hideout, or because a companion points at a car, not by markers; people notice who listens in; three to four times the lines per person [1][2] | |
| Red Dead 2 | People notice whoever stands too close or lingers: wary, angry, or they leave [2] | |
| The Witcher 3 | Something to see about every 40 seconds [3]; gulls circle over hidden caches [4] | the caches also got map icons, by the dozen: its designer calls it a mistake [4] |
| Zelda: Breath of the Wild | Shapes of three sizes: large ones to steer by, middling ones that hide something, small ones for rhythm; sights that pull in several directions at once; sounds set at their places [5] | towers with events between them felt guided and linear to testers [5] |
| Baldur's Gate 3 | "More of a curated open world": small and full; "every building needs a story, a secret, a cellar" [6] | |
| Cyberpunk 2077 | | launched with a dense city and "braindead" people: detail alone does not make a place live [7] |
| Kingdom Come 2 | Routines the player can use (somebody drunk at night is easier to rob); people find the emptied chest [8] | |

Five things they share: (1) little empty time, with quiet on purpose; (2) life the player sees or hears of going on without them; (3) finding by noticing, above all by seeing far; (4) every stop is worth it; (5) the world shows what one did. And two the first form left out: a far goal one picks oneself, and
something to do with the land itself. On (1): a YouTuber's count of the time between distractions gave The Witcher 3 32 s, Breath of the Wild 42, New Vegas 49 and Red Dead 2 87 [9]; Zelda's producer: "it's OK if there's pocket of emptiness" [10]. On (2): a Bethesda designer says the better Skyrim's routines
ran, the less they were noticed [11]. On (3): players ask how far the next thing is and what they gain by it [12].

## 2a. What is common to all of them, and what belongs to one kind only (2026-12-29, second form)
The first form of this section took the best-known feature of one game each and called the list common. The owner: "these are different styles of games with different approaches and lineages, not common denominators". Right. Sorted by lineage, and each claim tried against all of them (our judgement, from knowledge of the games; sources where given):

| Lineage | Why one explores | How it deals with the way between |
|---|---|---|
| The living city (GTA, Red Dead 2) | to see what happens | driving and riding are the fun |
| The story RPG in a large land (The Witcher 3, Cyberpunk, Kingdom Come 2) | the quests | a mount or car, and quests on the way |
| The wanderer's sandbox (Skyrim, Fallout 3 and 4) | "what is that over there?" | places close together |
| The adventure (Breath of the Wild, Elden Ring) | mastery and wonder | climbing, gliding, a horse |
| The map of tasks (Assassin's Creed, Far Cry) | to clear it | climbing, vehicles, things colliding [18] |
| The mystery (Outer Wilds, Tunic) | to understand [14][19] | small worlds |
| The overhead sandbox (Kenshi) | to survive on one's own terms | time can be sped up |
| **The party RPG from above (Baldur's Gate 3, Divinity, Fallout 1 and 2, Pillars)** | **people, secrets, and problems with several answers** | **small and full, or skipped on a map with encounters** |

**What holds in all of them:** (1) one always knows of somewhere to go, and picks it oneself; (2) what one finds feeds what that game is about, and cannot quite be foretold; (3) places differ, and each makes sense as a place; (4) dead time is dealt with, by each in its own manner.
**What does not, and was wrongly called common:** something on the skyline every 30 seconds [13], a map that only hints [16], systems that collide [18], a world that remembers, moving as a pleasure in itself. Each belongs to some lineages and is missing from good games of others.

**Our lineage is the last.** Larian calls BG3 "more of a curated open world": "every building needs a story, a secret, a cellar" [6]. The director of Pillars of Eternity II prefers the exploring of Fallout 1 and 2, a world map one crosses in any direction; the first Pillars' wilderness areas left players divided [20].
| What holds in all | Today | With this plan |
|---|---|---|
| 1. Somewhere to go, picked oneself | half: quests, but of 268 clues and 60 conclusions none was found that leads to one of the 52 ruins | yes, with win 1 |
| 2. Finds that feed the game (fights, talk, how one builds the character) | weak: ruins draw on 12 kinds of tenants and 33 finds | yes (4b, `ITEMS.md`) |
| 3. Places that differ and make sense | the towns yes, the ruins hardly | yes, with win 2 |
| 4. Dead time | **no: the middle road is 12 minutes at a jog** | **the first plan tried to fill it all, as no game of our lineage does** |

**What follows: density, not distance.** 39 of the 52 ruins lie within five minutes' jog of a town or landmark (8 of them in the Sallow), and 43 of the 95.6 km of road lie more than 600 m from any. So:
- **Full country round the places** (about five minutes' walk): all the work goes here.
- **The long hauls** are crossed on the map, with encounters, as in Fallout 1 and 2: this is built (`Journey`). The land stays one, without loading, for whoever wants to walk it; it is kept good to look at, but not filled. **Agreed by the owner** (2026-12-29, "sure").

**Borrowed on purpose from the wanderer's sandbox**, because the owner asked for it: one sees a place far off and can walk there. **Not borrowed:** riding or driving as a pleasure (the train and the motorbike of the first form are withdrawn as a need), climbing and gliding, chaos for its own sake.

**Quick wins, sorted again:**
1. **Rumours that send one somewhere** (S to M): talk, letters and notes tell of real ruins nearby, in words. The oldest device of our lineage.
2. **The near ruins become the places of 4b** (L, but instead of building forty new ones): each gets a story, a secret and two ways in.
3. **Every discovery earns something** (S): today only with one certain perk (`Discoveries.Found`).
4. **What one only sees by turning the camera** (S): doors, ladders and stashes behind walls.
5. **The 42 road encounters with people in them, met on foot too** (M), in the full country.
Later, if there is time: birds and smoke as signs, clear sight lines, marking the map by photograph.

## 2b. Do the places look, feel and play differently, and does the land hold up? (the owner asked, 2026-12-29)
Looked at: the pictures of 55 maps from the run of `main` on 2026-12-28 (run 52226254222: clear noon, the game's own height, nobody in them), the world's data, the code. Nobody has played it for this.

**On paper varied:** eight regions (dry scrub, fused desert, dry grassland, drowned coast, megacity, snowy mountains, craters, wet forest), about a dozen kinds of settlement (shelter, well town, toll fort, raider and nomad camps, commune, trade town, salvage camp, rail halt, stilt village, two great cities) and seven city districts. Ground, plants, weather, sounds and building stuffs are set by region.
**On the screen mostly alike.** The middle colour of the outdoor pictures of four of the eight regions (Sallow, Glass Flats, Rail Corridor, Teeth) lies within 2.3 steps of each other (CIELAB, where about 2 is only just seen), while pictures inside one region differ by 5 to 7: a desert and a snowy mountain look the same. Nearly everywhere the same pale cracked yard, the same
stalls, planters and wrecked cars. The megacity's districts read as yards with stalls, not as a city (its towers stand round them as a backdrop, which the view from above does not show). What does stand out: the rooms and tunnels with their lamps, the harbour, the garden, the moss of the Wet. The cause is not traced yet.
**They hardly play differently.** By region change: how hard and how rich the ruins are, how much game there is, the road encounters, travel speed on the map. Weather is seen and heard and some talks ask for it; no rule of fighting, sneaking or walking reads it. No ground gives radiation, in the Ashlands either. The 12 kinds of people in ruins are the same in every region.
**The land: right in outline, wrong in the drawing** (`docs/evidence/world/map_as_built.jpg`, `tools/world/draw_map.py`). Right: sea in the west, wet in the north, dry in the south, snow in the east. Desert behind a foggy coast and beside snowy mountains is real: California (§2c). Wrong: (1) the borders are the map's rectangles, only wobbled; two still run dead straight and the city is a square.
(2) One river, which rises in a plain; the snowy mountains feed none, where real ones send rivers that cross the desert or die in it [21]. (3) Snow, craters and scrub meet with hardly any foothills. (4) Places come in clumps: 162 of the 384 squares of 1 km lie more than 2 km from any place or ruin. That matters less now that long stretches are crossed on the map.

**What to do, in this order:**
1. **The land is redrawn on paper first** (M): rivers from the Teeth, one to the sea and dry beds that end in the Sallow's salt pans; borders that follow ridges, rivers and the coast; foothills. The places stay where they are. Before anything is filled, because roads and places stand on it.
2. **Each region gets its own face** (M for the first, then S to M each): ground, light, plants, one building stuff, its own clutter. Test: somebody shown ten pictures without names puts at least nine in the right region.
3. **Each region gets one rule that changes play, and that the player can use** (M each; §3, "a rule for each region"). To choose from: Sallow, dust storms hide everybody; Glass Flats, glass is loud underfoot; Rail Corridor, trains to ride, rob or hide behind; Drowned Shore, the tide opens and shuts ways; Meridian, each district's own law; Teeth, height, and tracks in snow;
Ashlands, hot ground that keeps others out too; Northern Wet, rain that covers noise. One can always rest until it turns, so nothing runs out.
4. **The megacity reads as a city** (L): height, crowding, streets like canyons, light.

## 2c. How large maps set out their cities, towns and country (the owner asked, 2026-12-29)
Five games, the same questions of each. Marked [n] where a source says it; the rest is our knowledge of the games.
| | The land it condenses | The great city, and why it is there | The rungs below | What sets the regions apart |
|---|---|---|---|---|
| GTA V | Southern California; field trips, and road nets from maps of Los Angeles; made so as to have no open, empty stretches [22] | one, on the coast | a desert town, a farming village, a northern coast town, single farms | shore, hills, desert, farmland, forest, a mountain between |
| Red Dead 2 | America from the snow to the bayou, in five states; a composite, not a copy [23] | one, a port in the swamp, after New Orleans [23] | a cattle town, a coal town, a plantation town, then ranches and cabins | snow, plains, swamp, desert |
| The Witcher 3 | Slavic, Celtic and Scandinavian lands; Velen after Polish villages [24][25] | one, a walled port: poor and dirty at the rim, richer and cleaner to the middle [24] | a university town, then dozens of villages, their people counted in the planning [24] | a starving war country against islands of clans |
| Cyberpunk 2077 | a Californian coast city, with harbours and warehouses by the shore and cheap housing where nobody wants to live [27] | the map is the city | camps, oil fields and scrapyards in the desert round it | every district a leading idea, four styles of building, one "rule of contrast" [27] |
| Skyrim | the far north | nine holds, each with a capital: five larger, four rural [28] | mills, farms, mines, inns | climate from south to north; building by capital |

**Shared by all five:** (1) a real land, condensed; (2) a steep ladder: few large places, many tiny ones (Skyrim's is the flattest); (3) a town lives on the land round it, and one sees on what; (4) a city thins out through works, farms and single houses into the wild; (5) a difference goes through everything at once: ground, light, buildings, people, work, sound.

**Ours by the same five.** (1) No model named. (2) **No ladder:** apart from the great city every settlement is 0.7 to 1.9 hectares; a hamlet of six people covers 1.1, the home town of 57 covers 1.3. The cause: each was made from a board of the old web game, and the boards were all about one size. (3) On paper only (types, `traffic`, `prosperity`, which nothing reads). (4) No: a town ends where its board ends.
(5) Hardly (§2b). The great city is eight joined boards, some 870 by 330 m, with towers as a backdrop that the view from above does not show.

**The model: the American West** (the owner, 2026-12-29: "our game takes place in an area of the usa in the future"; nothing had been written down, and a first answer had wrongly proposed South America). Our layout already lies like Northern California with Nevada behind it, so no town has to move. Which part of the USA is the author's proposal, not yet the owner's word. Sketch: `docs/evidence/world/map_sketch_1.jpg`, drawn by `tools/world/sketch_map.py`; not built, heights at the towns not checked.
| Ours | The real land | What it gives |
|---|---|---|
| Drowned Shore, Meridian | San Francisco Bay and the delta behind it; many of the delta's islands lie below sea level behind levees [29] | the city on a headland south of a bay; suburbs under water |
| Rail Corridor | the Central Valley; railroad towns: tracks, depot, one main street, a stop every 6 to 10 miles [30] | fields on the square American grid, freight yards, silos |
| The Teeth | the Sierra Nevada, whose crest stops the rain [31] | rivers, foothills, pine, mines |
| The Sallow | Owens Valley: snowmelt runs into a lake with no way out, now a dry bed that blows dust [31] | the dry river, the salt lake at Dry Wells, the dust storms |
| Glass Flats | the Mojave | freeway stops, motels; the dry river under Ninebridge that ends at the Sump |
| Ashlands | the Nevada test site | the craters |
| Northern Wet | the redwood coast and Oregon | felled forest, dams |

A low range between shore and desert is new: it is why the desert is dry. The ruins are a future America's (data centers, tract homes, charging stops), with older ones among them. The players' text uses British words (in sentences: grey 475, colour 85, mum 42, lorry 13): to be made American (S).

**What to do** (goes into the drawing of §2b, step 1):
1. **A ladder** (S to M): one great city; the small, tall, closed one on the mountain with its poor at the foot; four or five real towns; the rest cut down to three to six houses; single houses and works between.
2. **Each town's trade is seen before the town** (M each): water and gardens (Shale), tolls and stalls (the bridge town), freight yards (the Junction), felled forest and rafts (the timber town), nets, boats and drying racks (the stilt village).
3. **Towns thin out** instead of ending at an edge (part of 2): works, plots, single houses, then the wild.
4. **The great city from its poor rim to its rich middle** (L), seen on the way in: each district with a trade, a class and a way of building of its own.

## 2d. How full the world is, beside others (the owner asked, 2026-12-29)
Ours counted from the game's data (branch 054463a2). Theirs are guides', fans' and forum counts, not the makers'; a "quest" is not the same size in every game.
| | Map, km² | Places | Quests | Named people | Places per 10 km² | Quests per 10 km² |
|---|---|---|---|---|---|---|
| **Ours** | 384 (361 land) | 92 (52 of them ruins) | 126 (22 main, 104 side) | 566 (423 with talk of their own) and 457 in the crowd | **2.5** | **3.5** |
| Fallout: New Vegas | 8.5 [32] | 187 [33] | about 85 [32] | not found | 220 | 100 |
| Skyrim | 37 [34] | over 300 [35] | over 270 [36] | about 1,000 with add-ons [35] | 81 | 73 |
| Cyberpunk 2077 | about 50, disputed [37] | not found | 183 to 208 (30 main, 67 to 92 side, 86 gigs) [37] | not found | | 39 |
| The Witcher 3 | 135 [38] | not found | 268 (57 main) [39] | not found | | 20 |
| Red Dead 2 | 75 [40] | not found | 130 to 135 (104 story, 26 to 31 strangers) [40] | not found | | 18 |
| Baldur's Gate 3 | not found | not found | not found | 1,888 characters with dialogue [41] | | |

Also ours: 23 settlements and seven more city districts, 18 job boards, 78 road encounters, 67 world events. People: 16 to 10 km² of land where Skyrim has about 270.
**What it says.** (1) The content is that of a mid-sized RPG; the map is not. At Red Dead's or The Witcher's quests per km² ours would fill 65 to 70 km², at Skyrim's 17. (2) Places to see are our shortest count, also without regard to size: half of New Vegas, under a third of Skyrim. (3) Within 600 m of the towns and landmarks (41 km²) we have 59 places, 14 to 10 km²: still a sixth of Skyrim.
**Decided** (the owner, 2026-12-29): "it is far too sparse"; the world is shrunk "to some extent", reusing what is built, and what is missing is added at the same time. How: §2e.

## 2e. Smaller and fuller at once: the plan (2026-12-29)
**How others did it.** Divinity: Original Sin 2, our own kind of game, planned one map with all its places and several more for other peoples; it had to cut them, and because the origin stories had their ground on those maps, they were rewritten, which delayed the rest [42]. Baldur's Gate 3 dropped whole regions too [43].
Avowed gave up one large world for smaller zones, for the pacing [44]. New Vegas scaled real land down until walking felt right, then repaired what had become too small: one could jump over the Colorado [45]. A world designer's rule: the speed of travel sets the size, and a game on foot can be smaller [46]. Breath of the Wild set its size by walking it [47]. The Witcher 3 filled Skellige's sea with caches; the designer regrets it [48].
**What we take from it.** The size is fixed once, before new content is written. We shrink the empty land and cut no place, so no story is rewritten. The size comes from walking time. After scaling, what became wrong is repaired by hand. No filling with copies.

**Sizes tried** (`tools/world/try_sizes.py`; and the world's own generator run on a scratch copy at 50 and 40 %, nothing changed in the game):
| Width and depth | km | Land, km² | Middle road between towns | Places per 10 km² | Quests per 10 km² | Road per place | Towns to move |
|---|---|---|---|---|---|---|---|
| 100 % (now) | 24 x 16 | 361 | 11.8 min | 3 | 3 | 5.4 min | |
| 50 % | 12 x 8 | 90 | 5.9 | 10 | 14 | 2.7 | 6 |
| **40 %** | **9.6 x 6.4** | **58** | **4.7** | **16** | **22** | **2.2** | **6, by up to 102 m** |
| 33 % | 8 x 5.3 | 39 | 3.9 | 23 | 32 | 1.8 | 10, by up to 129 m |

**Chosen: 40 %** (instead of the half proposed first): the first size at which quests per km² reach Red Dead 2 and The Witcher 3; everything is walked; each region keeps about 7 km² where a hold of Skyrim has 4; at a third more towns run together and the railway gets steeper still. The Northern Wet, the emptiest, is cut further by hand.

**What is reused.** The scale is one number (`M_PER_KM` in `tools/unity/world.py`), with the world's width and depth there and in `WorldMap.cs`. Untouched: every town, interior and ruin (built on its own small map), people, talk, quests, items, fights. Made again by the script: land, roads, railway, river, where the ruins stand. All 52 ruins fit at both sizes, five of them off the road at 40 %, which is wanted anyway.
**What must be repaired.** (1) The railway's last stretch climbs 12 % at 40 % (4.4 now; its rule allows 7): lower mountains there, a longer way up, or both. (2) Six towns or groups moved. (3) Widths that must not shrink: river, bay, roads. (4) The blends between regions, and the tests that name places by metres. The story's distances stay on the travel map.

**What is added at the same time** (a place is built on its own map, so this need not wait for the land):
1. **Forty of the 52 ruins become real places** (§4b): a story, a secret, two ways in. About six hours of play. (L)
2. **About 55 small places in between**, from the building kits we have: houses and hamlets with people in them, works, camps. A future America's, not the 1950s': charging stops, server halls, drone yards, tract homes, irrigation works. With them about 147 places, 25 to 10 km². They are also the missing rungs of the ladder (§2c). (L)
3. **The 42 encounters with people in them are met on foot** and not only on the travel map. (M)
4. **People**: the 207 without a daily round get one; travellers on the roads (§4d); about 100 small parts for the new places, on bodies the people's gate already measures. (M)
5. **Quests**: 126 are enough in number. The new places carry short stories of their own, and the 268 leads point to them; none points to a ruin today. (M)

**Each new place has one reason of its own to go there, or it is not built.** Playing time: the simulated 66 hours held 11.8 of travel, most of which goes; what stays is about 54 hours, and 1 and 2 must bring it back over 60 with real play.
**Order.** First the size, the land and the six repairs in one go, walked with a clock while still rough. Then region by region, the Sallow first: its face, its rule, its new places and its people together, played before the next is begun. It should come before the first hour, the loot and the balance are worked on, since all three depend on where things stand.

## 2f. The right size for a phone, and room to grow (the owner asked, 2026-12-29)
The owner: "this game will incrementally add content over time".
**On a phone** the size is set by the sitting, not by the machine. The land costs almost nothing in the app: the whole 24 x 16 km is under 2 MB of data, from which the ground is made as one walks. But half of all mobile games are played 5 to 6 minutes at a time; the best in the genres played longest, role-playing among them, reach 13 to 22 [49].
At 40 % the next town is under 5 minutes off and the nearest other place about a minute (middle: 219 m; now 547 m, three minutes). So one sitting holds: leave town, find something, finish it. **40 % stays.** A mobile game has no standard size; this is our reasoning, to be proven by playing.
**Room is left at the edges, never as emptiness inside.** Games that grew added whole new land: Genshin Impact opened with two regions and added one after another [50]; The Witcher 3's last expansion has a map of its own, by a fan's estimate about 6 km² [51], the size of one of our regions at 40 %.
**The owner's answer** (2026-12-29): they are the only player of v1 and need no acclaim for it, so what others would think on the first day is no ground for a size. What is left is whether a smaller map leaves room, measured with `tools/world/room_left.py` on the generated trial worlds (upper bounds: flat dry land, roads and railway not taken off):
| Size | Land built on | Room for more towns, 300 m clear all round | Room for more small places, 150 m clear all round |
|---|---|---|---|
| 24 x 16 km | 0.2 % of 360 km² | about 1,330 | about 4,900 |
| 12 x 8 | 0.7 % of 89 | about 300 | about 1,400 |
| **9.6 x 6.4** | **1.1 % of 57** | **about 170** | **about 830** |

So the small map is no limit: §2e adds 55 small places. Only Meridian's own land is full (no room for a town at 40 %): the city grows inwards, or its land is drawn wider. 12 x 8 is the choice if more distance is wanted for its own sake.
Three kinds of room: (1) **round the edge**: south towards Los Angeles, east into the Great Basin, north into Oregon, the sea and its islands in the west; at each edge something believable that can open one day (a blocked tunnel, a pass under snow, a broken bridge), and new land joins without a loading screen; (2) **downwards and inwards**: tunnels, more districts of the great city, more of Halcyon; (3) **in places already known**: new people and work, so that old ground stays worth a visit.
**To be done with the shrinking, before the owner has saves of their own:** the world's grid starts at 0 in its south-west corner and refuses anything below (`WorldGrid` in `WorldMap.cs`: `InWorld`, `ValidChunk`, `ChunkAt`), so land could be added only in the north and east. It must take numbers below 0 as well, with its bounds read from the data and not fixed in the code; then nothing built or saved has to move when land is added.

## 2g. The plan after its reviews (2026-12-29; in the v1 list as its step C; it stands over the amounts in §2e and the order in §6)
The owner asked for the best way to shrink the map and fill it at the same time, and for a hostile review of it. Three reviewers (a producer who read the code, a player, a content director; all AI, none has played) attacked the draft of §2e.

**The owner's answer to its first form** (2026-12-29): "no i need to be able to play full game. not just sallow." So nothing waits for them to play one region: they are handed the whole game, and every region is filled to the same measure. The text below is already changed for it.

**What they broke**
1. *The hours.* `PacingTests.cs` already counts 26 ruins at 14 minutes (6.8 h) and 39 meetings inside the simulated 66 h. Rewriting ruins adds nothing to them. Nothing here claims 60 h; the simulation is run again once the block is done, and no place is added to reach a number.
2. *Too many, too alike.* 95 places by one recipe read as one mould. Now 40, five a region, and the checker finds faults and repeats only.
3. *Dots, not depth.* Most of the rise per km² is division by less land. What is added goes first into towns, into what people say of a place before and after, and into seeing far.
4. *Built before anybody plays.* The reviewers wanted the owner to play one region first; the owner wants the whole game. Each new kind of thing is tried once before it is repeated.
5. *Planned twice.* E, H and much of I in the v1 list are the same work: merged.
6. *Land and places are tied:* a place's build depends on its position (`PlaceBuilder.cs:140`), so places are built after the land is frozen; only the writing runs beside it.
**What held:** 9.6 x 6.4 km, no town cut, the 126 quests kept, the land done before anything else in it.

**Tested on the scratch copy after the reviews (no Unity):**
| Doubt | Result at 40 % |
|---|---|
| Borders run straight within 700 m of a town: 49 % of the land instead of 12 | Scaled with the map (280 and 640 m; the borders' wander x 0.4): 12 % again |
| The mountains flatten | No: base height up to 300 m (297 now), once blend (640 m) and rise (2,000 m) are scaled too |
| The railway is too steep (12 %, my straight-line sum) | `railway.py` finds a line at 7.2 % (its check allows 8). One cutting is 13.7 m deep, 13 allowed. The leg winds 6.6 km to get 1.7 km: to be looked at |
| Towns crowd each other | Two pairs of places overlap, 32 pairs stand under 160 m apart; eight towns among them have to move |
| More places loaded at once | Within 600 m of where one stands in a place: 6.1 others on average (now 2.5), 15 at most (now 9). At 300 m for small places 2.5 again |

**The amounts for v1**
- 40 written places, five in each of the eight regions: about three ruins rewritten and two new. About 108 places, 19 per 10 km². (The reviewers' smallest version, 26 with 12 of them in the Sallow, left seven regions thin.) They are written as maps of their own, not rolled like the ruins, so that a rumour can be true.
- The other 28 ruins stay short stops with more kinds of finds; the dullest are cut as their region is worked.
- Every town and district gets up to three things on the map it has: a house worth getting into, a quarrel or a secret, somebody who changes with what the player did. Poker, cage and judge stand in towns.
- Every written place: two people speak of it before, a companion says something there, somebody knows afterwards.
- The 42 road meetings with people happen on foot, once each, avoidable, about five a region.
- About 40 daily rounds that can be used (followed, robbed, met), 30 small roles, 8 travellers. Not 207 and 100.
- Some of the 80 side quests of Act 2 are offered earlier where the story allows (Chapter One has 2, Act 1 has 11).
**Against sameness:** 60 one-line premises are written first and half thrown away; no two places of a region share both what one does there and how it ends; lengths from 2 to 40 minutes; some have nobody in them, some no prize; a reader who knows nothing gets ten with the names off, and two that read alike are written again. Each starts from who uses the place now and what they want.

**The order.** The owner (2026-12-29): "this is a broader class of important edits to build in immersion and craft the open world that should be done together not spaced". So it is one block of work over all eight regions, after enemy AI and the joined branches, before balance and loot, which are then set once, on the finished world. It goes in layers, each over the whole map:
1. **The land:** 40 %, set inside the present 24 x 16 km grid (no numbers below 0, room on every side); the scaled constants; railway and cutting; the eight towns; at least 160 m between levelled grounds; loading by a place's size. Then the table of positions is frozen, and the whole is walked with a clock.
2. **How places are made (§2i):** one street and one corner of a town tried in the engine, then every map laid out again from ways and plots; and **the look:** each region's own ground, plants, light, weather and sound, its one rule of play (§2b), and seeing far (§4a).
3. **The places:** the two great cities first (§2h), the 40 written ones, the 28 short stops, the towns' edges and up to three new things in each town.
4. **The people:** rounds, travellers, the 42 road meetings on foot, people who talk to each other as one walks by, what they say of places before and after, companions' remarks, animals. All new crowd people and rounds go in as one batch with one whole-cast verdict, since they touch files the motion gate measures.
5. **Things to do:** poker, the six named quarry, cage fighting, the towns' quarrels, some Act 2 side quests offered earlier. Prizes carry only a grade from 1 to 5 until loot is settled.
6. **The whole:** the first hour made clear; the machine walks and plays every region; a reader who knows nothing can tell a region's five places apart; what is alike or dull is changed.
The writing for 3 to 5 is done beside 1 and 2. **Each new kind of thing is made once and tried before it is repeated** (one written place, one meeting on foot, one thing remembered): a habit of work, not a stage. Every step leaves the game playable from start to end. No new place while a serious fault is open. Content after v1 comes in updates.
**The price of it:** no person plays before the whole is there, so whether it is fun is learnt late; what the owner finds then is mended after their first run through it.
**Not known:** how long one written place takes with its tests (the first one tells); the app's size with them; frame rates on the phone.

## 2h. Do the two great cities feel like cities? (the owner asked, 2026-12-29)
**No.** Measured on the game's branch (054463a2) and looked at in the pictures of 27 December (`docs/evidence/world/cities_as_built.jpg`; they are taken without people, at the game's own camera, one or two spots a district):
| | Meridian (ten open districts) | Halcyon's terrace | The Skirts | Shale |
|---|---|---|---|---|
| Ground | 15.7 ha | 1.6 | 1.9 | 1.3 |
| People per ha | **24** | 25 | 30 | **43** |
| Houses to enter per ha | **4** (68) | 6 (10) | 13 (25) | **12** (16) |
| Traders | 20 (1.3 per ha) | 0 | 3 | 6 (4.5 per ha) |
| Open ground, share of the map | 57 to 84 % | 49 % | 56 % | 66 % |

The city is larger than Shale and thinner in everything. Its districts have no streets: half the open ground is 12 m wide or more, a quarter 16 to 40 m, with stalls strewn over it. The kit does give each district its own buildings and towers of 25 to 160 m, but the towers stand behind the edge, where the view from above never shows them. The ground is the same sandy concrete as in Shale. The Crown, the Spire and Halcyon share one set of planters, sofas and lamps, and Halcyon has cracked paving and dead leaves. Only the night lamps set the city apart. The plan in §2g gave both cities the five places of any other region: wrong, mended here.

**What makes a city, and what is to be built**
1. **Mass.** Half to two thirds of the ground built over; streets of 4 to 8 m between walls, one square a district for fights and markets. The kit raises whatever blocks a map has, so this is done in the districts' maps (`tools/maps/gen_md_*.py`).
2. **One city, not eight yards.** The gaps between and round the districts filled with blocks one cannot enter, streets running through, about 1.5 km across (dropped, §2k). Its land at 40 % is 1.4 km² and 0.16 is used; the city is not shrunk with the map, so it grows against everything else.
3. **Height one can feel.** Three levels on one another: the Sink below, the streets, walkways and roofs above; towers inside the city and not only round it; with the tilted camera the skyline stands on the horizon from far outside.
4. **Crowds.** 100 people a ha and more in Old Market, Lantern Row and the Stacks, 60 on average, few on purpose in the Crown (that is five on the screen: counted by the picture now, §2k). This is the part a phone may refuse: tried in one street first.
5. **What only a city has** (agglomeration): traders by the street, each with one trade; surgeons, courts, auctions, better work; wages, rents and prices above the country's, and goods that are cheap in one place and dear in the other.
6. **Coming nearer.** Glow and smoke from afar, roads that widen and fill, sheds, dead towers, the Wall, the gate, the noise.
7. **Rich against poor, in sight of each other.** The Crown over the Sink, Halcyon over the Skirts. **Halcyon is the opposite of Meridian**, not a smaller one: whole pale stone, glass, water and gardens in straight lines, quiet, nobody who looks old, no litter, no cracks, no stalls, watched; its own set of things that stands nowhere else.
**When it is good:** more people, houses and traders per hectare than Shale in every busy district; somebody shown ten pictures without names tells Meridian, Halcyon and a town apart every time; the frame rate holds on the phone in the fullest street.
**Its place:** inside the one block of §2g: the wider city land with layer 1, the rest first in layers 2 to 4. It is the largest single piece of the block.

## 2i. A new way of making places, for a phone (the owner, 2026-12-29)
**The owner:** "all of your spaces/areas look like blank rectangular floors [with] some random assortment of objects [strewn across] the ground. they do not look like real locations"; and: "we need to be clever [about] what we make to max immersion in a graphically cost efficient way given it is a mobile game so simply stuffing more and more visually demanding objects is not efficient and poses [quality of life] risks".

**Why it is so.** Every place is a grid of 2 m tiles, filled by a script (`tools/maps/gen_*.py`) with nothing but upright rectangles: a rim, a floor, some boxes. The grid comes from the web game's boards. What was left empty was then dressed by a rule (`PlaceDress`: "in the open, off the ways, islands of things that belong together"). So the ways are what is left over between boxes, and the things are there to hide that. No amount of things mends it.

**What studios do** (sources [52] to [61])
- *Ways first, in ranks.* Mafia III's city begins with rules for main streets, side streets, and alleys as short cuts; small ways run into larger ones, and a great way never ends dead [52]. A city planner who works on games: paths, edges, districts, crossings, landmarks; and before any of it what the place does: trade, make, house, move, govern [53].
- *Rank shows in the ground plan.* Novigrad: each district has a history and houses one layer of society, dirty alleys at the outer rim, richer and cleaner towards the middle; then grey boxes; then every street and corner composed for itself [54]. Revachol: colonial planning, then Parisian squares and townhouses, then building without any plan, one over the other [55].
- *Grey boxes before art.* A plain layout is walked and changed (more than 30 times for Mafia III's city) before anything is made fine [52] [56].
- *Repetition is broken on the surface,* not with more models: painted wear, dirt where wall meets ground, edge damage, and empty stretches left for the eye [57].
- *On a phone:* spend on outline and large shapes, not on small parts; put fine detail in the picture on the surface; many things on one sheet of pictures; few see-through layers; no light computed that can be painted [58] [59] [60]. Sky, a phone game: limits set first, detail on the player's path, the background only outline and depth [61].

**The trial** (`tools/world/layout_trial/`, `docs/evidence/world/layout_trial.jpg`, `layout_trial_camera.jpg`): four places laid out from ways, plots and use, and today's maps redrawn with the same plain blocks. No Unity, no phone; not the game's graphics; the rule's strewn things are left out of today's side.
| | Built over | Open ground, how far one looks along it (middle) | Widest open circle | Views of 28 x 18 m with less than 15 % walls | Walls off the square grid |
|---|---|---|---|---|---|
| Old Market today / trial | 12 / **43 %** | 19.5 / **4.5 m** | 42 / **16 m** | 66 / **0 %** | 0 / 94 % |
| Halcyon's terrace today / trial | 20 / 29 % | 24 / 13.5 m | 70 / 50 m (the park) | 61 / 27 % | 0 / 29 % |
| Shale today / trial | 28 / 19 % | 12.5 / 8.5 m | 37 / 27 m | 27 / 23 % | 0 / 91 % |

Shale shows that the share built over is not what counts there: many small houses at their own angles, yards and trodden paths do more than a few great boxes.
**What it costs,** same camera, one view: 11 to 15 draws where today's layout takes 9 to 11, 16,000 to 21,000 triangles where it takes 10,000; with the sun's shadows 36 to 49 draws against 29 to 33, and 30,000 to 49,000 triangles against 15,000. A whole street front is one draw, because every wall takes its pieces from one sheet. The budget is 150 draws and 1.0 M triangles a view; the game's dearest view of a place has 137 draws and its middle one 87,000 triangles (`PERF.md`). **So shape is affordable and draws are the scarce thing:** what is added has to share its material, and strewn things give up the draws. With people, 41 of 184 looks passed 150 on one of the two emulated phones and 14 on both (a count that reads too high, `PERF.md`), so draws are freed first.
**What the first attempt got wrong:** with streets as wide as real ones (12 m) the picture was an empty floor again, because the game's camera shows about 29 m across. Widths are set for our camera, not for a real map.

**The method, for every place**
1. *Why it is here and who pays for it:* one line, before any drawing (a well, a crossing, a gate, a mine).
2. *The land:* slope, water, rock, what the wind does. It bends the ways.
3. *The ways, in ranks,* drawn as lines and not as tiles, each with a width, a surface and a state; paths where people cut the corner.
4. *Plots along the ways,* narrow where land is dear, wide where it is not; the front to the street, the yard behind.
5. *Houses by use and by money,* on their plots, at the plots' angles. **The 298 rooms we have are kept whole,** with everybody and everything in them, and set into the new houses.
6. *One square, one landmark, one edge* in each quarter, and one view kept open on purpose.
7. *Wear:* painted where feet, wheels, water and smoke go.
8. *Things last, each with an owner:* a thing stands where somebody uses it (at a door, a counter, a pump), or it goes. The rule that strews islands in the open is switched off.

**The kinds of place** (widths between walls; the state of things is part of the kind)
| Kind | Ways | Houses | Open ground | Ground and light |
|---|---|---|---|---|
| Megacity, trade (Old Market, Lantern Row) | street 7 to 9 m, lanes 3 to 5, alleys from 1.8; bent, dead ends | shops below, 2 to 6 storeys, wall to wall, sheds on roofs | one crowded square | patched asphalt, puddles; lamps, signs, smoke |
| Megacity, housing (Stacks) | one straight way, stairs, walkways above | great blocks close together | the well between them | concrete, washing lines; a strip of light |
| Megacity, slum (Sink) | planks and pipes, 2 to 3 m, on levels | leaned on everything else | none | wet, dark, coloured by leaks of light |
| Megacity, rich and rule (Crown, Precinct) | avenue 12 m, whole kerbs, guarded gates | few, great, set back, steps up to them | forecourts, almost nobody | clean stone, even light |
| Halcyon | an avenue on an axis, a crescent, garden streets | terraces and villas behind hedges on one side, arcades and trade on the other | a public park, water | pale stone, lawns, bright, no wear |
| The Skirts | one road to the gate, tracks 2 to 4 m | shacks that thin out from the gate | where the carts stop | mud, dust, haze, fires |
| Poor desert town (Shale) | one dirt road with wheel ruts, footpaths of 1 to 2 m | small, single, crooked, yards and vegetable beds | round the well | sand trodden bare between doors |
| Farm hamlet | one track | 3 to 8 houses, barns | fields right up to the walls | green in rows |
| Rail yard, works | straight, by the tracks | long sheds side by side | between the tracks | oil, gravel, rust |
| Wild land | one winding path that follows water or slope | none, or one house with its reason | what lies between stands of trees | the region's own (§2b) |

**Where the phone's strength goes**
| Cheap, and it carries the place: do | Dear, or in the player's way: do little |
|---|---|
| outline: bends, storeys, rooflines, slopes, a landmark | many different small models, each with its own material |
| one painted ground: ruts, kerbs, stains, dirt at the foot of walls | anything one can bump into on a way |
| one sheet of wall pieces for each kind of place, tinted house by house | a model or a picture set made for one house |
| the hour's sun, haze and colour for each kind of place; shade painted at walls | many real lamps, second shadows |
| full detail at ground floor, doors, corners and roofs, which this camera sees most | detail on backs and high walls |
| what is only hinted at: lit windows, silhouettes, sounds behind walls, smoke | crowds behind glass, moving traffic |
| a few things that move in the wind by shader: cloth, wires, reeds | see-through layers over each other: smoke, dense leaves, glass |
A view over its budget loses something before anything is added.

**What could spoil the playing, and the answer**
- *Houses hide the player:* what stands between the eye and the party is cut down to its ground floor, all round, since the player turns the camera. (Corrected in §2k: cut lower; the see-through of today is a small hole round the leader.) Tried in the narrowest lane first.
- *Alleys too narrow for a thumb:* at the widest view a metre is about 5 mm on a phone. No way under 1.8 m; doors and people take the tap before the ground does.
- *The party of four and fights:* they are to follow in a line through lanes (they cannot yet, §2k); fights are given squares, yards and crossings of 8 m and more, with cover from what stands there anyway.
- *Getting lost:* small ways run into larger ones, every quarter has a landmark that shows over the roofs, street names on the map.
- *People stuck:* two can pass in every way that people use; the walk through every place (`PlacesPlayTests`) runs on all of them.

**What it means for the work.** 64 written maps are laid out again (the ruins' 16 plans too). Of 5,912 things and people with a fixed spot in the 64 maps, 1,719 (29 %) stand in rooms and move with them; 4,193 stand on open ground and get a new one, by what they belong to and not by number (at the pump, behind the counter). Quests, talk, people and rooms stay. New are: a place drawn as lines and plots; houses at any angle (walls, cutaway, ways, cover); the wall sheets; the painted wear. The houses at an angle are the risk: the whole builder thinks in square tiles.
**First of all, once each before anything is repeated:** one street of Old Market and one corner of Shale in the engine, with people, tried for draws, tapping, the camera, a fight. If a street with its crowd does not hold the frame rate, the crowd is thinned and not the street.
**When it is good** (beside §2h): in a city's busy quarters at least 40 % built over and no view without walls outside its square; the middle run over open ground at most 6 m there, 10 in a town; no way under 1.8 m; at most 150 draws with the people; somebody shown ten pictures without names and people tells the ten kinds apart; every loose thing has an owner.
**Not proven:** anything on a phone; that the wall sheets hold up close beside the game's scanned surfaces; how long one place takes.

## 2j. The buildings: of this world, grown-up, to the scale of people (the owner, 2026-12-29)

The owner: "buildings need to look lore consistent, not childish - a big city should have a mix of skyscrapers, luxury buildings, futuristic buildings, and also poorer run down buildings as cities contain rich and poor, a rich only suburban city should be more homogeneous"; "buildings need to be scaled appropriately to characters too like in bg3".

**Where we stand.** The blocks of the layout trial (§2i) were toys: plain colours, no depth, no wear. The game's own kit (`CityKit`) is better than they were, and has three faults of its own: each district has *one* style, so rich and poor never stand side by side; houses end at five storeys and every tower stands beyond the edge of the map; every floor of every house is 3.1 to 3.2 m high, shop, flat and palace alike.

**What studios do.** CD PROJEKT RED gave Night City four styles from four periods, laid over each other, because "no city has just one period, one architectural style", and used a "rule of contrast" in architecture, stories and views; they also say that some places lacked negative space and well-composed detail [62]. On scale, a former Naughty Dog designer: with a realistic scale "because of the camera, everything looks tiny"; doors and rooms are made larger for the camera, for bodies and for moving about [63]. The usual advice is to put a figure of the player's size into every place and to judge by eye [64]. No published measures of Baldur's Gate 3 were found; ours come from real buildings, made a little larger where people pass.

**The study** (`tools/world/building_trial`; `docs/evidence/world/buildings_mix.jpg`, `buildings_scale.jpg`): eight families in scanned surfaces from one shared sheet of 56 wall pieces. Not the game's graphics, no people, one light.

**The families of Meridian, and why each stands there** (triangles as drawn in the study)
| Family | Its reason in our world | Looks like | Height | Triangles |
|---|---|---|---|---|
| Old office tower | from before the Burn; its lifts and pumps work up to where somebody pays for them | grey curtain wall: whole floors, dark floors, holes, tin over broken glass; a wide foot with shops and shacks | 90 to 140 m | 3,900 |
| Rich head on an old tower | the Tenured bought the top, with the clean air and the lift | the same tower, and above the dead floors pale stone, bronze, whole glass, gardens | the upper third | in the above |
| Tenured terrace house | new money cannot build one, old contracts keep them | stepped back floor by floor, planted, nothing hung on it, guarded lobby | 50 to 80 m | 5,200 |
| Hall of the Ledger (court, clinic, water house) | built by a machine for its purpose, still kept up by it | smooth dark plates pushed out over the street, thin bands of white light, no signs, no dirt | 25 to 75 m | 1,500 |
| The Archive Spire | the Ledger's seat | one dark ribbed blade, hardly a window; seen from everywhere | about 260 m | 2,500 |
| Concrete housing block | put up for the workers of the chip plants, thousands to a block now | patched concrete, balconies closed in with tin, washing, gardens and shacks on the roof | 30 to 60 m | 5,200 |
| Brick house | the oldest streets, divided and divided again | shops below, fire stairs, water tank, each house its own faded tint | 13 to 20 m | 1,400 |
| Shack | whoever found a wall to lean on | tin and planks against a tower's foot, in yards, on roofs, under bridges | 3 m | 60 |

**The mixing rule.** Every district keeps one ruling family, one that supports it and one that contradicts it, always with both money and need in one view: WORLD.md has it that "in both cities the richest and poorest live within sight of each other". Shares of the street fronts, to begin with and to be judged by eye:
| District | rules | supports | contradicts |
|---|---|---|---|
| Precinct | Ledger halls and old towers, 65 % | concrete blocks | a lane of brick and shacks behind the court |
| Old Market | brick, 55 % | tower feet, sheds | one Ledger water house, spotless, with a queue |
| Lantern Row | brick, painted dark, 50 % | old towers with lit floors | a Tenured salon behind guards |
| Stacks | concrete blocks, 70 % | shacks on roofs | one Ledger air tower none of them may enter |
| Round the Spire, Crown above | towers with rich heads and terrace houses, 75 % | Ledger halls | the same towers' feet: tin, steam, the people who serve upstairs |
| Bridgeward | burnt concrete and dead towers, 60 % | brick | one rebuilt house in loud paint, the gang's |
| Sink | the undersides of everything above, shacks 70 % | old foundations | a clean pipe with a guard on it |
Towers stand *inside* the districts, on plots, with doors, and not only round them.

**Halcyon is the opposite, and that is its horror.** One family: white stone, pale wood, one band of glass, one roofline, the same hedge at the same distance. Three plans, mirrored. No wear, no signs, no clutter, nothing older than anything else. What differs is small and means something: one house with its blinds down. The poor are not among them; they are outside the gate, where the Skirts are built of what Halcyon threw away: the same white panels, broken (proposed, not yet in WORLD.md).

**Scale: people first**
| Thing | Today | Rule |
|---|---|---|
| Person | men 1.75 m, women 1.62 m on average, tallest 1.94 m | the measure of all below |
| House door | 1.3 x 2.1 m | 1.3 x 2.3 m clear |
| Shop, hall, public door | the same as a house | double, 2.0 x 2.5 m; the great halls 3 x 4 m |
| Floor to floor | 3.1 to 3.2 m everywhere | flats 3.1 to 3.3; offices 3.6; the Tenured 3.8; shops 4.2; public halls 5 to 6 |
| House plan | rooms 10 x 12 m in the middle, eight in ten between 6 x 8 and 16 x 24 | kept |
| Counter and rail, window sill, step | not checked | 1.1 m; 0.9 m; 0.17 m |
| Way | §2i | §2i: never under 1.8 m |
Kept true by a test over every place (each door against the tallest person with a rifle on the back, each floor by its use) and by a post of 1.75 m in every picture taken for review.

**What makes a house grown-up and not a toy.** Windows set 20 cm back, so that they have shade; ledges, rails and pipes that throw real shadows; colours from the surface itself, washed out, with strong colour only on cloth, signs and light; dirt where water runs, under sills and at the foot; no two neighbours of one height; lit windows few and uneven; repairs that show what broke. Light by the hour and haze in depth do the rest.

**What this camera sees, and so what is worth building.** From above, in play, one sees the foot and two to four floors: that is where detail goes. A tower is felt by its foot, by its shadow over the street, and whole when the player tilts the camera or comes nearer from outside.

**What it costs a phone.** All families share one sheet and one material, so a cell of houses is still one or two draws. Triangles are not scarce (§2i), but the study draws its whole district, 470,000 of them and twice that with shadows, which is too much: full detail within some 60 m, plain walls with the same sheet to 150 m, beyond it a box with a picture of its lit windows (under 200 triangles, not made yet). Fire stairs and balcony rails are the dearest parts; they become pictures of rails.

**What it means for the work.** It belongs to §2i's laying out and to §2h, and is not a step of its own: `CityKit` gets families in place of district styles, a mix for each district, floor heights by use, towers on plots, Halcyon's one family. The 298 rooms keep their insides; doors and floor heights change with the kit.

**When it is good.** Ten pictures without names or people: somebody tells the poor street, the rich one, the Ledger's and Halcyon's apart, and in Meridian finds rich and poor in the same picture; nobody asked calls a house a toy; no door lower than 1.15 times the tallest person; at most 150 draws with the people.

**Not proven.** That it looks as good in the game beside its people and in its own light; the frame rate on a phone; Ledger halls and Halcyon seen up close; the shares of the mix. The study's streets are too clean and too empty: things, weather and people come with §2i's steps 7 and 8.

## 2k. Is it enough? A hostile review of §2e to §2j together (the owner asked, 2026-12-29; it stands over them where they differ)

The owner: "adversarial review of proposed open world edits and whether they suffice in delivering the type of world that we credibly want to present". Two reviewers who had not written the plan (a technical director with the code, a player and art director with the plan and the pictures; both AI, neither has played), and the plan's own numbers worked through at the game's camera. The claims that weigh most were checked in the code.

**Verdict: no, not as it was written.** It cures the blank rectangles. It would not have given a city, nor a living one: its best things (towers, rich heads, far streets) stand above or beyond what the player sees, its crowd was five people, and two of its answers fail in the code. With the changes below it can credibly give small, dense places, each unlike the others, seen from above like Divinity's. It cannot give Night City's crowds or Baldur's Gate's hand-made detail, on this phone and with these means, and nothing should be promised that says so.

**What was asked for, and what the plan gave**
| The owner's words | As written | What was missing |
|---|---|---|
| ways of all sizes, twists and turns, winding paths, dirt paths | yes | |
| scaled to people | yes | |
| not a floor with objects on it | half | the cut-away houses made a new blank floor: 30 % of the study's own Meridian play picture is black roof, and it half hides somebody |
| high density of buildings | half | doors that open: §2h's own test would need about 188 houses to enter where there are 68 |
| high density of people | **no** | 100 people a hectare are **5** in a view of 28 x 18 m; the city's average of 60 is 3 |
| skyscrapers, luxury, futuristic beside run-down | half | true from afar and with the camera tilted; from above, in play, one sees a brick street |
| of this world | half | the study's Meridian is an old New York side street. `WORLD.md` had the answer and §2h to §2j never used it: Old Market is a bazaar in a dead mall, Lantern Row lies on a canal under neon, the Sink is a flooded street under elevated roads |
| a rich city with green spaces, grand buildings, homes apart from trade | half | §2i laid it out; §2j gave it one kind of house |
| alive, dynamic | mostly words | nothing said what a town is like at dusk or at night |
| cheap for a phone | method yes, proof no | no phone has run any of it |

**Changes**
1. **Houses in front of the camera.** They are cut to about 1.2 m and not to the ground floor (4.2 m of shop hide a chest up to 2.4 m behind it at 50 degrees, which is a whole lane). What is cut shows its room: the real one where there is one, else a floor with furniture painted on the shared sheet. Open round all four of the party. The game frames the party in the lower third of the picture: in the study that alone takes the black from 30 to between 11 and 19 % (`docs/evidence/world/framing_test.jpg`). §2i was wrong that the see-through starts at 6 m: today it is a hole of 1.2 to 2.6 m round the leader (`PlaceReveal`). A job of its own, M to L, and the first thing tried.
2. **People are counted by the picture, not by the hectare:** 20 and more in a district's square, 8 to 12 in a busy street, 3 to 5 in a quiet one, none where that says something. They stand in knots with a reason: a queue, a counter, a fire, a quarrel. The motion budget is made for 12 close figures and fails its test at present (`PeopleCostTests`), so the rest need a cheaper body: the same people and clips, played from a baked sheet and drawn together (Unity showed 800 that way in some 50 draws where 250 of the usual kind took 1,100 [65]; not on a phone). They pass the people's gate like everybody. If that fails, 12 is the ceiling and the squares are drawn smaller.
3. **Each district is built round the one thing that only it has:** Old Market, the dead mall with its roof half gone, stalls on dead escalators; Lantern Row, the canal with footbridges, boats, neon in the water; the Stacks, the well between the blocks, walkways and washing over it; the Precinct, the court's steps and its queue; Bridgeward, the broken bridge itself; the Sink, water in the street, planks, the road overhead; the Docks, barges and the Line's last platform; the Crown, gardens with the whole city below. Signs, cables, wet ground and light sit between the first and the fourth floor, where the camera looks, and every district is judged by day *and* by night.
4. **An American city, broken.** Not houses at odd angles, which look like a medieval village: a street grid with wide avenues, later filled with sheds and stalls until lanes were left; it bends where the canal, the bridge, a fallen tower or the Wall force it. Small towns: a main road or a railway and what grew along it. "Walls off the grid" is no longer a measure.
5. **Money beside need at eye level:** the guarded lobby next to the shack, the Ledger's spotless water house with its queue, the Tenured's lift door in a wall of tin. The rich heads stay as skyline.
6. **The city smaller and all of it real.** The filler of 1.5 km that nobody can enter (§2h.2) is dropped: the ten districts are moved together until they touch, and what lies round them is skyline only. Doors: one-room shops open to the street, without an interior of their own, so that every view of a trading street has at least two places to do something; a door that opens is always lit or ajar, a dead one never.
7. **Halcyon** keeps one stone and one roofline, and gets what the owner named: a great hall, a shopping arcade, a glasshouse and the park, homes on one side and trade on the other.
8. **Every town has a day, a dusk and a night** with the same people: who works, where they eat, who is out late, what is lit, what is shut. 359 of 566 people keep hours already.
9. **The 40 written places are not dealt out five to a region.** One region may have one huge one, another nine small ones, according to what the land is. No quota of finds or remarks a place.
10. **Turned houses are a job of their own (L), not a detail.** The code takes every building as an upright box: which roof opens, which room one stands in, theft, seats, daily rounds (`PlaceBuilding`, `PlaceInteriors`, three shaders). Each house keeps its own upright plan and is set down with a place and a turn; nothing inside is rewritten. Better than was feared: walking, cover, lines of fire and movement in fights do not use the tiles and take any angle.
11. **Lanes:** 2.4 m at least where people pass or fights happen, 1.8 only for a dead end or a short cut. The party does not walk in a line yet, as §2i said it does; it has to learn to (M).
12. **The tilted camera** has nothing that keeps it out of a wall (`OrbitRig`): to be written, with low views in the tests of draws, people in them. The far city is drawn by whole sectors.
13. **"Untouched" was too much (§2e):** 16 maps stand at offsets sought for the full-size land (`PlaceCells`); by the reviewer's sum two of them come nearer than the 130 m allowed. They are sought again before positions are frozen.

**Cut, because nobody would notice:** detail above the fourth floor; the filler city; redrawing the land beyond one river, one ridge and the foothills; laying out the 28 short-stop ruins again.

**The gate before anything is repeated.** One street and the hall of Old Market, in the engine, by day and by night. It passes when: no more than a tenth of the picture is blank; the party is never hidden; 20 people in the hall and 8 in the street; at most 150 draws in the measuring tour with them; a fight and a tap in the narrowest lane work; a reader shown it beside Lantern Row and the Stacks names the difference. The frame rate is only known on the owner's phone. If it fails, things give way in this order: shadows of small things, clutter, people down to 12, the camera's farthest zoom. The street plan and the houses are not what gives.

**Sizes of §2g's layers:** the land M; turned houses L, houses cut away M to L, party in a line M, then laying out all maps L; the two cities L, 40 places L, towns M; people and hours L; things to do L; the whole tested L. It is more engine work than was said, and less building of what cannot be entered.

**What held:** ways, then plots, then things with an owner; doors and floors by people's size; one sheet of walls; Halcyon's sameness; long stretches on the map; rumours that lead to real places; each new thing tried once.
**Still not known:** the frame rate on a phone, how long a place takes, whether it is fun. No reviewer replaces the owner walking through it.

## 2l. The look: a building shows the means of the people in it (the owner, 2026-12-29; it stands over §2j where they differ)

**First words**, on §2j's pictures: "your pictures look very 1970s and drab and boring and monotonous. you dont seem to be accounting for the futuristic element, nor reflecting architectural diversity that you really find in cities. everything is blocky". **Then**, on the first answer to that (twisted towers, legs, capsules on masts, printed-earth huts, in every view and for everybody): "futuristic does not just mean make it weird. think of lore consistency - sure wealthier residential and commercial buildings have futuristic shapes/designs (inspired by real modern and conceptual architecture) but for poorer areas, they may resemble modern day architecture with varying levels of dilapidation, or for really poor areas you may get very basic buildings made out of wood where these were structures erected by individuals in the aftermath of various catastrophes/destruction".

So wealth decides, and the future is a thing one can or cannot afford. This is also the shortest way to tell the player where they are: before anybody speaks, the walls say who lives there.

| Means | What stands there | Why, in our history |
|---|---|---|
| **The rich**, homes and trade | Calm futuristic buildings after the best of today's and the drawing board's. One idea each: a frame outside the glass that is structure and ornament at once (a real tower in Miami is held up by its curved outer frame [68]); long terraces with gardens; a tall storey left open and planted every ten or so; a light roof on timber branches over a market hall. Clear glass, pale panels, bronze, timber, water, big trees. Nothing broken, nothing nailed on. | The charter firms built new only for those who paid; the Tenured and the Concern still have the hands, the parts and the water to keep it so |
| **The middle** | Today's office blocks and flats, kept in order: whole glass, lit shops, street trees; here and there one newer building | The Precinct lives by its order |
| **The poor** | **American buildings of our own time**: flats of four floors over a floor of shops (what is built all over America now: a timber frame on one storey of concrete, big, plain, up to the pavement [69]), brick and board row houses, strip malls, office blocks, parking decks, warehouses, motels. In four states: *kept*; *worn* (stained, some boards for glass, washing and plants on balconies closed in with planks, a cabin on the roof); *failing* (panels gone, dark holes, a stepped end where floors have fallen, rubble at its foot, still lived in); *only the foot left* (the timber floors are gone, the concrete storey stands and carries wooden houses) | Outside the charters the same cheap way of building went on until the Burn. What has people in it is patched every year; what has none fell long ago |
| **The poorest** | **Plain wooden houses put up by the people who live in them**: one room of some 4 by 4 m, boards of many old colours pulled from other houses, a roof of tin, shingle or planks, a porch on posts, a stove pipe; added to when a child comes, so no two are alike. A hall, a water tank, fences, mud. | After the Burn those who had lost everything built with what lay about. It has happened: after San Francisco's fire of 1906 5,610 one-room redwood cottages housed over 16,000 people, who later hauled them to lots of their own and joined two or more into a house [70] |

**Where**
| Place | Leads | Beside it |
|---|---|---|
| The Crown; Halcyon | the rich | Halcyon is all of one kind (§2j); the Crown has five or six towers with a face, the rest quiet |
| The Precinct | the middle | a few new fronts on its best street |
| Old Market, Lantern Row, the Docks | the poor: worn | wood on roofs, in yards and on decks; the light of Lantern Row's signs hangs on ordinary brick and panel |
| The Stacks | the poor, tall: worn to failing | cabins on every roof |
| Bridgeward | the poor: failing | parking decks lived in |
| The Sink, the Dead Ring | only feet and frames left | wood on stilts, wood inside the frames |
| The Skirts under Halcyon | the poorest | nothing else: white terraces above, boards and mud below |
| Small towns | an old main street, worn, one or two houses kept | wood round it, more of it the poorer the town; frontier camps are all wood |

**Rules**
1. Means first, then shape. A futuristic shape in a poor street is a mistake unless it is a dead ruin or a tower seen from afar.
2. Rich buildings are quiet: one idea each, never two odd shapes in one view, none a copy of a known building. The one strange thing in Meridian is the Ledger's dark blade, because nobody designed it for people.
3. Two states of decay in every poor street, and the state has a reason one can see (who lives there, what hit it). Decay runs from the top and the weather side down; people start from the ground up.
4. Handmade is wood, cloth and tin, and is found where nobody has money, also on and in the bigger buildings. It never copies itself.
5. The border between two means is a sight of its own: a wall, a canal, a flight of stairs with glass above and boards below.
6. Colour by day comes from stuff (old paint, brick, dyed cloth, plants, bronze) and is faded; full colour is for light after dark, in one leading colour a district.
7. Every place is judged by day and at dusk, from the player's camera, before it is accepted.

**Out:** the twisted, bundled, two-legged, capsule, wavy and torn-net towers of the first form, coloured mirror glass, and walls of printed earth. Indoor farms stay, as plain works buildings.

**Pictures** (`docs/evidence/world/`): `wealth_rungs.jpg` (all levels side by side, true to scale), `wealth_skirts.jpg`, `wealth_street.jpg`, `wealth_crown.jpg`; `look_halcyon.jpg` still holds. Pegs stand for people.
**What they are not.** They are not the game. The wooden quarter comes nearest to what is wanted. The worn street still has bare tarmac and too few people and things; the rich square is clean but empty at the feet of its towers, and its lit rooms are smudges. Trees are flat cards. No sources were found for the order in which such buildings fall apart: the four states are my judgement. That the cheap way of building went on outside the charters is my addition to `WORLD.md`, not in it yet. §2k's gate on the Old Market street stays the first test.

**Cost** (triangles as drawn): wooden house 360, hall 250, row of five houses 500, office block 1,100, block of flats 2,500, lived-in parking deck 2,700, terraces 10,600, tall tower 11,600 to 13,400. The wooden quarter is 45,000 in all (104,000 with shadows), the worn street 28,000 (73,000), the rich square 121,000 (286,000); the budget is a million. **The poor world is the cheap one**, and most of the map is poor. One sheet of wall pieces for all of it. Not run on a phone.
**Size:** some twelve building kinds for Unity's kit, as before, but simpler ones (M): three of wood, six of today with their states, three or four of the rich; inside "turned houses" and "the two cities" of §2g and §2k. Ours already are the timber and tin pieces and the brick ones.

## 2m. A place, not things on a floor: held against real pictures of other games (the owner, 2026-12-29; it stands with §2i and over §2l's pictures)
**The owner:** "lore consistency and cross references to actual visuals from worlds like cyberpunk and fallout and bg3 (for spread, themes, diversity, not for actual aesthetic of each [graphical] object ...) for how they build plausible and immersive environments that feel alive rather than a collection of graphical objects lumped on to a rectangle"; "check games with worse graphics but still immersive worlds like disco elysium and runescape etc too so we dont overanchor on comparisons to triple A pc games"; "we need to clearly surpass fallout 2 which is decades old, and ATOM which is known for shitty graphics".

**What was looked at.** 224 store pictures of 17 games as small sheets, and 30 of them large: Cyberpunk 2077, Fallout 2 and 4, Baldur's Gate 3, Wasteland 3, Divinity: Original Sin 2; and with modest means Disco Elysium, Old School RuneScape, two Shadowruns, UnderRail, Project Zomboid, Stardew Valley, ATOM RPG. Beside them eight arrival pictures of our own game, of seven places, from the runs of 28 December. Store pictures are chosen to sell; ours were taken by a test. They are for study only and are not kept in this repository.

**Where we stand: not above ATOM yet.** Counted by eye:
| In view | Ours, 8 pictures | ATOM RPG, 6 pictures |
|---|---|---|
| People, the player among them | 1 to 2 | 1 to 11, about 5 in the middle |
| A house wall or roof | 2 of 8 (a caravan, containers) | 4 of 6 |
| A tree | none | 5 of 6 |
| A curb, or a way with an edge | none | 3 of 6 |

Our light, materials and screens are the better ones. As a place ATOM's wins: a yard between huts with a market stall and a preacher, a park with benches and a statue, a stream. Ours is a bare yard with things set round it. Fallout 2's village is as bare as ours. So better graphics alone will not carry us past either [75]; how a place is put together will.

**What the good ones share, rich or poor in graphics**
1. *One cause arranges everything.* Disco Elysium's roundabout is full because lorries are stuck in a jam round a monument; Shadowrun's market has grown round a parked tram; Wasteland 3's camp faces its fires. Take the cause away and nothing would stand where it stands.
2. *Something older is underneath.* Fallout 4's town is a ballpark and its wall is the town's wall [76]; Cyberpunk sets a diner under an elevated road, with towers of a later age behind [72]; Revachol is one age built over another [73].
3. *The ground is drawn first.* In Disco Elysium's square hardly anything stands about: mosaic, a crack, wheel tracks and thin snow make the picture. RuneScape, made to run in a browser on weak computers [74], has almost no texture at all, yet its paths bend, widen and have edges.
4. *The floor may be wide, but it is closed.* Baldur's Gate 3's city was moved from straight blocks to alleys, temples and docks packed together [71], but its gate square is mostly open stone. Each side of it ends in a gate, stairs, a market against the wall, a shop front. The near edge is closed too, by roofs one looks over (Shadowrun, Disco Elysium).
5. *Things lean on something and belong to somebody.* Stalls stand against a wall, crates behind a counter, chairs face a fire. The middle is empty because people walk there.
6. *People stand round a use.* RuneScape's bank is a plain checkered floor and still the liveliest picture of all: dozens of people round one counter.
7. *Light has an owner.* UnderRail and Shadowrun give each shop its own colour and leave dark between them.
8. *Three depths.* A place in front, homes and roofs behind, one great thing far off (Cyberpunk by day, Fallout 4, Baldur's Gate 3).

**What does not show in a picture.** RuneScape's places are remembered because one goes there for something; Disco Elysium's because nearly every object answers in words. (My judgement from the games, no source.) Both cost a phone nothing, and words are our strongest side.

**The card: written for each place before anything is laid out**
- *Cause:* one sentence, why people are here and not a mile further on.
- *Before:* what it was, and what of that is still used for something else.
- *Last thing that happened here*, and its mark on the ground or a wall.
- *Focus* everybody steers by, and the *far sight*.
- *Ground:* three kinds or more, each border made by feet, wheels, water or paving.
- *Edges:* what closes each side, the near one too; one change of level.
- *Uses:* four or more things people do here, who does them, at what hour; two of them open to the player.
- *Answers:* six things or more that say something when tapped.
- *Lights:* whose is each.
- *Means* (§2l) and one leading colour.

| Place (`WORLD.md`) | Cause | Before, still in use | Focus |
|---|---|---|---|
| Old Market | everyone meets where the roads and the dead mall's doors meet | the mall; a picture house | the picture house's front |
| Lantern Row | pleasure comes by boat | a canal with loading doors, now bar fronts | the water, lit from both banks |
| The Stacks | cheap floors, thousands to a block | megablocks; each landing a kitchen and a court | the lift hall |
| Bridgeward | nobody crosses without paying | a broken bridge and its ramps | the gap and the queue before it |
| The Sink | nowhere else to go; the water rises every spring | first floors as ground, freeway above | the water line on every wall |
| The Docks | goods change from water to rail | cranes, the one that still moves | that crane |
| The Precinct | rules: one waits here | offices, still offices | the hearing hall's line |
| The Skirts | day work at the gate of Halcyon | nothing: boards and mud | the gate |

The rest get theirs after the street and the land (§2n).

**Three tests, for every place, from the player's camera**
1. *Move it.* Pick ten loose things and shift each by five meters. If nothing looks wrong, they were strewn: lay the place out again.
2. *Empty it.* Hide every loose thing and every person. One must still see what kind of place it is.
3. *The floor.* Ten pictures from random standing points of ours against the store pictures of ATOM and Fallout 2, screens cut off, shown in pairs to three fresh reviewers who are not told which is which. Ours wins nine of ten or the place is not done. It is a hard test on purpose: their best against our average. The reviewers are AI; the owner has the last word.

**Three marks.** Floor: clearly above ATOM and Fallout 2. Goal for v1: places as composed as Wasteland 3's, which shares our camera and kind, with Disco Elysium's care for the ground. Aspiration: Baldur's Gate 3. This is about how places look; Fallout 2's real strength is how much it lets one do and how it answers, and that is measured in `CAST.md` and `PLAYSTYLES.md`.

**Not taken from them:** no ballpark town, no tram shop, no holograms over the street, no fifties America. Ours are the charters and the Spread between them, ninety years of mending, water and heat, boats and rail.

**Tried on one place** (`docs/evidence/world/place_square.jpg`, `place_square_up.jpg`): a square on the edge of Old Market. A street and a lower street met at a retaining wall; now shops lean on the wall, the stairs are the way through, a line waits at the water tank, kitchens stand on the old road, and a picture house gives the square its name. From above it is a place; with the camera tilted up one sees wood on the roofs, worn offices, and the towers of the rich in the haze.
**Corrected the same day: those two pictures are not what the player sees.** They show 61 m across; the game's camera shows 23 m at its farthest (26 m away, 28 degree lens), 29 m on a long phone screen. The other sketches of §2l are as wide or wider (52 to 149 m). `place_square_game_camera.jpg` is the same square through the real camera, at its usual distance, its farthest, and tilted down by hand. **In play it fails:** from above it is stalls, stairs and bare earth, and the picture house, the focus of it all, is seen only with the camera tilted. A score reviewer found it.
**So the measure of a place is the window of 28 by 17 m, not its plan:**
- Every window of that size holds a focus of its own at the height of people (a counter, a fire, a pump, stairs), two closed sides at least, and no more than a tenth of it blank. A focus thirty meters off is not one.
- Squares are 15 to 20 m, not 40; streets 4 to 8 m. What is wide is wide for a reason and has something in its middle.
- The great building comes down to the ground: its steps, its awning, its light on the paving are what is seen; the front above is for the tilted camera.
- It is looked at from the closest, the usual and the farthest zoom (§4a), and has to hold at all three; the window above is the usual one.
- Every study and every picture for the owner is made with the game's camera (28 degrees, 6.5 to 45 m, pitch 35 to 62) or says that it is not.
**What else is weak in it.** The front third is still bare earth. The stalls are four alike in a row. Its ground has soft patches where there should be tracks, drains and broken edges. The broken freeway I built behind it does not show from either view. No picture of ours has a person in it, only pegs. And it takes 279 draws with shadows where a phone may have 150 (98,000 triangles of its own, which is fine): the many small materials must be joined first.

**Size:** the cards are S for all places together and change no amounts; they come before the ways of §2i. The answers (M) are writing. What it replaces: the rule that fills empty ground with islands of things (`PlaceDress`).
**Seen on the way** (small faults for the list, step H): the text on arrival says people bend to the soil at nine in the evening; it stops in the middle of a sentence before "Tap for more"; it covers a sixth of the picture just when the place should be seen.

## 2n. Two more hostile reviews of the whole plan, and what follows (the owner asked, 2026-12-29; it stands over §2g to §2m where they differ)
The owner: "with updated action plan for creating immersive open world what do adversarial reviewers say on a) feasibility, b) separate reviewer: what this will do to the scores for the game". Two reviewers who had not written the plan and did not see each other or the builder's scores: a technical director with the code, a critic with the plan and the pictures. Both AI, neither has played.

**Feasibility: no as written, yes if changed.** Their confidence that a part arrives at the quality described (guesses): land shrunk 85 %, cards 90, road meetings and rounds 75, houses cut away 60, buildings by wealth 55, tilted camera 50, ways and plots 45, ground 45, 40 written places 35, turned houses 35, a crowd of 20 and more 15.
What would sink it: (1) the builder cannot judge looks reliably: every place passed its checks on 27 December and the owner called them blank floors two days later, and the square of §2m was drawn at 61 m; (2) people cost too much for a crowd: with people, 41 of 184 views went over 150 draws on one of two emulated phones, and the cheap baked crowd saves only where people share bodies; (3) five engine jobs come before any place is laid out, and then the whole story is proven again.

**Scores** (10 is the best on any platform; every future number is a guess)
| | Today | As written | As such plans usually arrive (half) |
|---|---|---|---|
| Open world, exploration | 2.5 | 5.5 | 4 |
| How places look and feel | 2.5 | 6 | 4 |
| Feeling alive | 2.5 | 5.5 | 3.5 |
| Graphics | 3.5 | 5 | 4 |
| Quests, side content | 5 | 6 | 5.5 |
| First hour | 3 | 4.5 | 3.5 |
| Combat | 4 | 4 | 3.5 |
| Story, choice | 6.5 | 6.5 | 6.5 |
| Polish, phone | 3.5 | 3.5 | 2.5 |
| **Whole game** | **4** | **5.5** | **4.5** |

Against isometric and phone RPGs only: 4.5 today, 6.5 as written, 5 at half; ATOM about 6, Fallout 2 8.5. In looks we would pass Fallout 2 clearly and ATOM probably; as a world to be in, ATOM probably and Fallout 2 not: that is decided by characters, ways of playing and quests (`CAST.md`, `PLAYSTYLES.md`).

**What is changed**
1. **One street first, before the land and before the other maps:** Old Market's, on today's grid, with real people, through the game's camera at three zooms. The owner is shown it (marked with the gate's state) and says whether it beats what was there. If not, the method is changed, not repeated.
2. **The square grid stays.** Houses that open stand at quarter turns; only buildings nobody enters stand at free angles. Turned houses (§2k change 10, an L) fall away: an American town has a grid. Ways bend by what was built into them.
3. **At most 12 people near the camera, each at a use;** more only further off, where people are drawn more simply, and only as far as measured. 20 and more (§2k change 2) is no longer promised.
4. **All 64 maps get clean ways, closed edges and nothing strewn; about 18 get full care:** Meridian's districts, Halcyon, the Skirts, Shale, one in each other region. What the rest get later comes in updates (§2f).
5. **16 written places for v1, not 40,** each with a prize worth having that is designed with it, not after it. The first is timed; more only if there is room. 15 road meetings, 40 rounds.
6. **Six kinds of building first** (§2l): two of wood, three of today, one rich; towers only as the skyline that exists.
7. **The test against ATOM** (§2m) stays, with the owner as the judge who counts. Fallout 2's old picture gives itself away, so against it only our own two tests hold.
8. *Contradictions settled:* the order is street, land, cards, places. The 28 ruins are not laid out again and are only cleared of what is strewn. The hours are those the simulation counts; §4b's six are struck. The card's four uses and six answers hold for the 18; the rest have two and three. When the camera is tilted low, houses stand whole and fade only where they hide the party.
**Not scored:** this smaller version. The builder's guess is that it lands between the two right-hand columns, nearer the left one if the street passes.
**Would tell most, soonest:** the frame rate on the owner's phone. It needs a test build while the gate is red, which only the owner can allow.

## 3. The reviews (a player, a producer who read the code, a researcher; all three are AI and have played nothing) and what was decided
| First form | What they found | Decided |
|---|---|---|
| Signs in place of a horizon | contradicted by the evidence and by the owner ("you should be able to see things in distance if you rotate camera view") | **the horizon comes first**; signs help it |
| 3a a third of the size, before all else | no source for "a third"; large, with towns running into each other and the railway too steep; fills nothing | **not now**, was the decision; **overruled by the owner on 2026-12-29: shrunk and filled at once (§2e)**, to 40 % and not a third, with the towns kept apart and the railway repaired |
| Something every 30 seconds, never over 40 | an average misread as a limit; Red Dead 2 would fail it; it makes a queue of small things | **a rhythm, in the full country round the places only (§2a):** something to meet about every minute, quiet allowed while a goal is in sight |
| 3b 40 travellers on real routes | the idea holds; from above forty walkers are forty hats; nobody notices a simulation nobody points out | **8 in the Sallow first**, each known by outline, cart or dog, and voice; the second meeting is steered; where they are follows from the clock |
| 3c 40 kinds of scene | used up in an evening; several need movements the people's gate does not measure | **about 15 that leave something behind**, from talk, quarrel, trade and waiting; besides them, meetings nobody wrote (raiders, a storm and a traveller in one spot) |
| 3d the notebook fills itself in | the towers again | the player marks what they have seen; signs mean more than one thing (smoke: a camp, a trap, a house on fire) and are seen as well as heard (many play without sound) |
| 3e every stop is worth it | right, but makes all stops alike | kept; with a few duds and a few enormous finds |
| 3f a rule for each region | the player's favourite and the producer's warning: eight systems; hated where it makes one wait | the Sallow's first. A rule has to be a tool in the player's hand too, and one can always rest until it turns |
| 3g three states a place | a hidden goodness meter, slow and unseen | **one large change a place, from one deed**, seen on coming back |
| 3h animals | birds serve as signs and give away an ambush; the rest is decoration | birds only in v1 |

## 4. The design, second form
**4a. See far, with one camera that is the player's.** The owner: "it should be like how runescape is on mobile where you can drag and pinch to change angles". One finger drags the camera round and tilts it, from steep above down to the skyline; two fingers pinch it nearer and farther; it stays where it is left, and is the same camera
exploring, in fights and in conversations. (The first idea, that it eases back up by itself and tilts only while exploring, is dropped.) The game opens with the view from above and frames fights and talks from above as now; a drag changes that too. A double tap on the player brings the usual view back (today it only brings the
camera back over them). Indoors the tilt stops where walls would fill the picture; a hill or a wall never swallows the camera. The gestures are built (`TouchInput`: drag, pinch); what holds them back is `OrbitRig` (35 to 62 degrees, 8 to 26 m).
**How far one can zoom** (the owner, 2026-12-29: "you should be able to zoom the [camera] in and out to some reasonable best practice extent"), on a phone held sideways, the picture some 68 mm high:
| | Away | Across | Somebody is |
|---|---|---|---|
| Closest | 6.5 m (today 8) | 7 m | 31 mm high: face, clothes, what they hold |
| Usual, outdoors | 26 m (today 20) | 29 m | 8 mm |
| Farthest, outdoors | 45 m (today 26) | 50 m | 4.5 mm: who stands where, the whole square |
| Farthest in a fight | 35 m | 39 m | 6 mm |
| Farthest indoors | 26 m | 29 m | 8 mm |

It is smooth, stays where it is left, and a double tap brings back the usual view. Below 9 mm somebody is smaller than a fingertip [77], so a tap takes the nearest thing within 9 mm, and names and marks keep their size. Beyond 45 m people are specks and the map does it better. No game's own numbers were found: players of Baldur's Gate 3 ask for more than it gives and use mods for it [78], RuneScape on phones has a zoom slider [79]; the numbers here are worked out from the screen and are tried on the owner's phone.
**Its price:** 45 m shows three times the ground of 26 m. In the sketch of the square the draws rise from 198 to 248. So beyond 26 m small things and their shadows are left out and people are drawn simply; if the frame rate does not hold, that phone's farthest comes in to 35 m. The closest view goes into the people's reviews of pictures. `docs/evidence/world/zoom_range.jpg` shows the three.
To add: the wider limits, kept apart from the ones the fight and conversation views are tested against, so that no test is loosened; towns and ruins as silhouettes with lit windows and smoke (today they appear at 600 m, their lamps at 32); one coarse far land; thinner haze. Sky,
haze and about 1 km of ground are drawn already. The draws of open country are measured first: nobody has yet. **Less with distance** (the owner asked for it, 2026-12-29), in the order of what it gains: (1) fewer things drawn: beyond a few hundred metres a town is one simple
shape and a wood a few flat pictures, not hundreds of props; (2) simpler shapes (people, trees and rocks have coarser forms already; towns have none); (3) smaller textures. Smaller copies are made for the textures already and the graphics chip takes the one that fits, which also stops far ground from shimmering. But the loading of only
the sizes in view is switched off in the project (`streamingMipmapsActive: 0` on both tiers, though the people's, nature's and library textures are marked for it), so every size is held in memory: switch it on, measure memory, and look for blur as the camera is swung round quickly. Changes are hidden by the haze and faded, never popped. **What it costs besides:** people, clothes and places will be seen from the side and from low down, so the reviews of pictures take in those views too; the nearest distance goes from 8 to 6.5 m, so people are seen a quarter larger than today.
**4b. The unit of exploration:** a place seen from afar, off the road, with at least two ways in that ask for different skills, and something inside that changes how one plays. Some 8 to 10 minutes each, one sitting on a phone. Eight in the Sallow, about forty in all, made out of the ruins that stand near the places already (§2a). Nothing on the skyline is painted: all of it can be reached.
**4c. Something to do with the land.** Ways across by each playstyle, outside of fights: force a gate, blow a blocked cutting, bring a dead lift back to life, talk one's way past, find the hidden way round. What one opens stays open and is a shorter way for good. First those that need no new movement of the body; climbing and jumping only once they pass the people's gate.
**4d. People on the road** and **4e scenes**: as decided above; the 78 encounters are met on foot too (`RoadStops` already sets their people on the real road).
**4f. Danger and mystery.** Within the first hours something far too strong stands in sight: fear now, a goal later. A few things are seen in every region and explained nowhere for a long time.
**4g. The map** takes one only along ways already walked, and an interruption sets one down where it happened.

## 5. When it is good (tests)
W1 from any high point three things tempt, two of them off the road. W2 a walk in the full country round a place: about a minute between things met; a longer quiet only with a goal in sight. W3 ten hours in one region without a scene coming twice. W4 a traveller met is met again elsewhere and speaks of the first time. W5 on coming back
to a place one sees what one did there. W6 the way back is worth walking too. W7 the frame rate of open country, on the phone. W8 somebody who plays it leaves the road of their own accord and can say why. People use only the ways of standing and moving the people's gate measures.

## 6. Order
0. The world shrunk to 40 % and the land redrawn in one go, with the ladder of places (§2b, §2c, §2e; M). 1. See far (M). 2. The Sallow whole, with its own face and rule (§2b), its new places and people (§2e): the quick wins of §2a, eight places off the road, encounters on foot, eight travellers, scenes, its rule, one change a place (L). 3. Played for hours, the ways back too; if it is not fun it is changed here. 4. The long hauls: crossed on the map with encounters, not filled (§2a; agreed by the owner, 2026-12-29). 5. The other regions one by one (L).
No score is given before 3.

## Sources
[1] https://www.vice.com/en/article/gta-6-review/ [2] https://www.gamesradar.com/games/grand-theft-auto/rockstar-lead-says-gta-6-takes-npc-interactions-much-further-than-red-dead-redemption-2-and-its-system-is-returning-and-evolved/
[3] https://www.tweaktown.com/news/59420/witcher-3s-40-second-rule-kept-players-engaged/index.html (read only as a search summary) [4] https://www.nintendolife.com/news/2022/07/witcher-3-dev-admits-he-overcrowded-one-map-with-too-many-points-of-interest
[5] https://gist.github.com/idbrii/e39fe96279aa1670319bfa521d907399 (a translation of reports on Nintendo's CEDEC 2017 talks) [6] https://www.pcgamer.com/games/baldurs-gate/baldurs-gate-3-dev-spills-the-secret-sauce-players-love-finding-a-place-then-ending-up-2-hours-and-3-puzzles-later-in-a-sacrificial-chamber-of-a-cult-that-murders-giraffes
[7] https://www.pcgamer.com/as-cdpr-resurrected-cyberpunk-2077-it-focused-on-one-word-believability [8] https://wccftech.com/kingdom-come-deliverance-2-dev-talks-about-dynamic-npc-routines-and-emergent-storytelling-for-side-quests/ (read only as a search summary)
[9] https://dtf.ru/games/70450 [10] https://mynintendonews.com/2016/06/16/aonuma-says-that-its-ok-if-theres-a-pocket-of-emptiness-in-zelda-breath-of-the-wild/ [11] https://frvr.com/blog/news/elder-scrolls-designer-explains-that-radiant-ai-is-an-enormous-investment-for-bethesda-but-every-improvement-actually-makes-it-less-noticeable-to-players/
[12] https://80.lv/articles/former-gta-6-dev-on-exploration-anxiety-in-open-world-games (9 to 12 read by the research reviewer)
[13] https://gamedeveloper.com/design/a-taxonomy-of-weenies-the-landmarks-that-define-i-ghost-of-tsushima-i- (on Parker Hamilton's GDC 2021 talk) [14] https://sbekumod.github.io/Assets/OWtesi.pdf (search summary) [15] https://repository.tudelft.nl/record/uuid:987f5a6c-3e37-403a-8c1c-13f99aa3ba59 (abstract)
[16] https://blog.playstation.com/2022/01/28/an-interview-with-fromsoftwares-hidetaka-miyazki/ and https://pcgamer.com/elden-rings-open-world-took-a-lot-more-effort-than-previous-souls-games (search summary) [17] https://eprints.whiterose.ac.uk/id/eprint/229069/1/manuscript_Designing_for_Curiosity.pdf (abstract)
[18] https://frvr.com/blog/far-cry-2-mastered-ubisofts-goal-of-an-open-world-anecdote-factory-says-designer-as-everything-was-dialled-towards-chaos/ (search summary) [19] https://blog.unity.com/games/smoke-mirrors-and-scrolling-textures-behind-the-scenes-of-tunic (search summary)
[20] https://gameinformer.com/b/features/archive/2018/02/06/pillars-ii-director-interview
[21] https://www.wikipedia.org/wiki/Atacama and https://climate.gov/print/585740 (search summary)
[22] https://www.gamespot.com/articles/rockstar-on-gtav-weve-considered-the-placement-of-every-tree/1100-6412953 and https://www.wikiwand.com/en/articles/Development_of_Grand_Theft_Auto_V (search summary) [23] https://gamesradar.com/red-dead-redemption-2-real-life-locations and https://screenrant.com/red-dead-redemption-2-states-america-real-places/ (search summary)
[24] https://80.lv/articles/world-building-of-witcher-3/ [25] https://www.vice.com/en/article/designing-the-world-of-the-witcher-3-wild-hunt
[27] https://80.lv/articles/interview-how-cyberpunk-2077-s-night-city-was-built-almost-entirely-by-hand/ [28] https://giantbomb.com/wiki/Games/The_Elder_Scrolls_V_Skyrim (search summary)
Sources of §2c's model and §2d, all read as search summaries: [29] https://www.npr.org/2008/01/08/17929496/california-delta-at-risk and https://pbssocal.org/redefine/rising-seas-and-the-delta-part-2-disaster-looms [30] https://www.let.rug.nl/usa/essays/1801-1900/the-iron-horse/towns-shapes.php and https://en.wikipedia.com/wiki/Railway_town
[31] https://en.wikipedia.com/wiki/Owens_Valley and https://science.nasa.gov/earth/earth-observatory/a-surge-of-floodwater-for-owens-lake-151157/ [32] https://steamcommunity.com/app/22380/discussions/0/2561864094348475078 and other forum counts [33] https://fallout-archive.fandom.com/wiki/Dead_Money_locations
[34] https://forums.nexusmods.com/topic/3674435-skyrims-real-life-size [35] https://steamcommunity.com/app/489830/discussions/0/1484359403777880200 and https://gamerant.com/every-major-city-skyrim-many-npcs-live/ [36] https://steamcommunity.com/app/489830/discussions/0/7342617747177505994
[37] https://twinfinite.net/features/heres-how-big-cyberpunk-2077s-map-is-measured/ and https://primagames.com/tips/list-all-missions-cyberpunk-2077 [38] https://gamerant.com/biggest-video-game-worlds-bigger-than-witcher-3 [39] https://forums.nexusmods.com/topic/6101233-i-just-bought-the-gameand-have-some-questions and https://primagames.com/eguides/the-witcher-3-wild-hunt-eguide/how-to-use-the-quest-guide/available-quests
[40] https://cyberpost.co/how-big-is-rdr2-map/, https://pushsquare.com/guides/red-dead-redemption-2-how-many-chapters-are-there and https://reddead.fandom.com/wiki/Strangers [41] https://www.pcgamer.com/baldurs-gate-3-tool-discovers-theres-around-1888-characters-with-dialogue-in-the-gamethough-justice-for-karlach-was-actually-the-main-reason-it-was-made
Sources of §2e, read directly unless marked: [42] https://pcgamer.com/divinity-original-sin-2s-locations-were-initially-all-part-of-one-big-map [43] https://www.pcgamer.com/games/rpg/at-pax-west-perennial-mad-lad-swen-vincke-once-again-said-baldurs-gate-3-was-somehow-going-to-be-even-bigger-in-our-heads-we-were-going-to-have-so-many-more-regions-to-make
[44] https://pcgamer.com/games/rpg/by-opting-out-of-an-open-world-for-avowed-obsidian-says-it-can-give-players-more-interesting-choices-to-make-pacing-is-really-tough-in-open-world-games [45] https://gamedeveloper.com/design/mountains-to-molerathills-squeezing-the-mojave-desert-into-i-fallout-new-vegas-i-
[46] https://80.lv/articles/veteran-game-world-designer-explains-why-bigger-game-worlds-aren-t-always-better [47] https://www.gamesradar.com/breath-of-the-wild-map-started-life-as-a-scale-version-of-kyoto (search summary) [48] https://www.nintendolife.com/news/2022/07/witcher-3-dev-admits-he-overcrowded-one-map-with-too-many-points-of-interest
Sources of §2f, search summaries: [49] https://gamedevreports.substack.com/p/gameanalytics-mobile-gaming-benchmarks and https://investgame.net/wp-content/uploads/2025/02/2025-GameAnalytics-Mobile-Gaming-Benchmarks.pdf [50] https://win.gg/news/how-big-is-genshin-impacts-map-leaked-world-map-reveals-all/ and https://gamerguides.com/genshin-impact/guide/regions [51] https://segmentnext.com/witcher-3-blood-wine and https://gamepressure.com/thewitcher3bloodandwine/about-the-guide/z78a68
Sources of §2i, read directly: [52] https://80.lv/articles/hidden-design-decisions-behind-believable-open-world-cities [53] https://80.lv/articles/planning-of-video-game-cities/ [54] https://80.lv/articles/world-building-of-witcher-3/ [55] https://filmstories.co.uk/features/disco-elysium-designing-the-city-of-revachol/ [56] https://80.lv/articles/how-isometric-environments-are-made/ [57] https://80.lv/articles/concrete-evergreen-making-a-modular-scene-less-repetitive [58] https://developer.android.com/games/optimize/geometry [59] https://developer.android.com/games/optimize/textures [60] https://developer.android.com/games/optimize/materials [61] https://80.lv/articles/how-to-design-emotional-game-environments-for-sky-children-of-the-light/
Sources of §2j, read directly: [62] https://80.lv/articles/interview-how-cyberpunk-2077-s-night-city-was-built-almost-entirely-by-hand/ [63] https://www.gamesradar.com/why-are-the-doors-so-big-in-video-games-some-developers-explain [64] https://worldofleveldesign.com/categories/ue5/guide-to-scale-dimensions-proportions.php
Source of §2k (a search summary): [65] https://blog.unity.com/engine-platform/animation-instancing-for-skinnedmeshrenderer
Sources of §2l (search summaries, pages not read): [66], [67] fell away with the first form. [68] https://www.archdaily.com/934407/one-thousand-museum-zaha-hadid-architects [69] https://www.michiganpublic.org/post/why-so-many-modern-ticky-tacky-apartments-look-just-same and https://gvwire.com/2020/01/14/why-americas-new-apartment-buildings-all-look-the-same/ [70] https://www.atlasobscura.com/articles/san-francisco-earthquake-shacks, https://digitalsf.org/record/63216/files/islandora_216347.pdf and https://www.nps.gov/prsf/learn/historyculture/1906-earthquake-relief-efforts-living-accommodations.htm

Sources of §2m (search summaries, pages not read; the store pictures through Steam's public product pages): [71] https://www.pcgamer.com/baldurs-gate-3-dev-diary-city-reveal-pcgs-2023 (three joined districts, a denser layout of alleys, temples, docks) [72] https://wccftech.com/cyberpunk-2077-features-extra-believability-thanks-to-the-layered-design-of-night-city/ and https://domusweb.it/en/architecture/gallery/2020/12/21/night-city-how-the-cyberpunk-2077s-megalopolis-was-built.html (styles tied to eras and class) [73] https://filmstories.co.uk/features/disco-elysium-designing-the-city-of-revachol/ and https://www.gamesradar.com/disco-elysium-comes-to-life-once-the-talking-stops-zaum-details-its-approach-to-creating-a-truly-expressive-rpg [74] https://www.pcgamer.com/touring-old-school-runescape-where-2007-never-ended (made for browsers and weak computers) [75] https://rpgamer.com/?p=104755 (better looks do not by themselves make a game more immersive) [76] https://fallout.fandom.com/wiki/Diamond_City

Sources of the zoom (search summaries, pages not read): [77] https://support.google.com/accessibility/android/answer/7101858?hl=en (touch targets of 48 dp, about 9 mm) [78] https://steamcommunity.com/app/1086940/discussions/1/3766732914508666954 and https://github.com/ssltg/BG3Cam [79] https://oldschool.runescape.wiki/w/Mobile_client
