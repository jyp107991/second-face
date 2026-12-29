# The open world: alive, inviting, dynamic (DRAFT, 2026-12-29)
The owner: "the world needs to feel alive and invite exploration and feel dynamic"; first worked out here, "before we integrate into broader to do list for v1". So this is a proposal: nothing is decided or built, and the one list in
`PROGRESS.md` §0a is not changed by it. It stands over the paragraph on the open world in "Two judgements on the plan" there.

## 1. Where we stand, measured
`python3 tools/world/walk_roads.py <world folder>` on the game's branch: every road at the game's jog (3.2 m/s), a place or ruin counted when it lies within 40 m.
- 39 roads, 95.6 km. The middle one takes 11.8 minutes, the longest 38.8.
- 86 % of the way has no place and no ruin beside it. On the middle road the longest empty stretch is 6.1 minutes, on the worst 24.8. All 39 roads have one over 40 seconds. Trees, stones and scrub stand there (`WorldScatter`, `WorldDetails`); no people, no animals, nothing made by hands.
- The "470 m, two and a half minutes" said earlier the same day was the way to the nearest place or ruin of any kind, not the way between two places.
- Zoomed out as far as it goes (26 m) the screen is about 28 m wide and shows 8 to 18 m of ground ahead: 3 to 6 seconds of jogging.
- 78 road encounters exist, met only on a journey by the map. News already travels from place to place and is bent as it goes (`Frontier`). 67 world events. A place's `prosperity` is stored and read by nothing.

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

Five things they share: (1) little empty time; (2) life that goes on without the player; (3) finding by noticing; (4) every stop is worth it; (5) the world shows what one did. We fail 1, 2 and 3, half do 4, and have the parts of 5 without showing them.
What does not carry over: the horizon (our camera looks down) and the crowd (a phone). So: few people, but the same ones again; and signs that reach in from beyond the screen's edge.

## 3. The design
**3a. A third of the size.** The ways between places to about a third: the middle road from 12 minutes to about 4, all roads from 96 km to about 32. One landscape without loading, as now. "About half", proposed earlier, still leaves six minutes. At one thing every 30 seconds the roads
as they are need about 1,000 things, at a third about 330; the 52 ruins and 78 encounters are the first 130. It has to be laid out again, not only scaled: the ruins stand close to places already.
**3b. Travellers who are somebody.** About 40 people and crews with a name, a load and a route, who really go from place to place: seen on the road, then at the next town's market, then on the road again. They carry the news, true or bent. Help one, rob one or lie to one, and the next town knows,
because that person walked there. This is the heart of it, and it is ours: in this world faces and stories are what people have for papers (`WORLD.md` §6).
**3c. Small scenes that are under way when one comes.** People busy with each other, not waiting for the player: a cart with a broken axle and a quarrel over whose fault it is, water being haggled over, a burial, two salvagers with one find. One may watch, help, take a side, use it, or walk on. About 40 kinds,
varied by region, load and who is in them; none twice within an hour. What matters never runs out while one is away (no time limits): small things play on, large ones wait.
**3d. Signs in place of a horizon.** Smoke, circling birds, a lamp at night, a sound from its own side, wheel ruts, blood, dropped cargo: seen or heard before the thing itself, and leading to it. Companions notice by who they are (a tracker the ruts, a mechanic an engine). What people say is a lead. No icon until one
has seen it or been told. On the road the camera eases out, within its overhead angles. High points to climb: the view rises over the land and the notebook draws what is there, without a list of things to tick off.
**3e. Every stop is worth it.** Each has at least one of: a person, a secret, a choice, something of use, a shorter way, a piece of what happened here. A box alone is not a stop. Larger ones have two ways in (`PLAYSTYLES.md`).
**3f. Each region plays by a rule of its own.** The Sallow: after a dust storm the ground shows what it had buried, and hides other things. The Glass Flats: the crust cracks underfoot, everybody hears; go by night, or on the old freeway. The Rail Corridor: the train; one hears it, rides it, and markets open when it comes in.
The Drowned Shore: the tide opens ways and shuts them, twice a day. Meridian: it knows your face; which streets see you and which do not. The Teeth: snow keeps tracks, yours too. The Ashlands: kites hunt under open sky; go from cover to cover. The Northern Wet: the rivers carry people, and whatever the flood has torn loose.
All of them come round again: nobody misses anything for good.
**3g. Places and roads that change by what one did.** Each larger place in three states one can see (worse, as it was, better): stalls, lamps, guards, who has left and who has come. The road beside it too: a way made safe gets traders, one let go gets tolls and barricades.
**3h. Animals, few:** birds first (they are signs too), dogs, one herd animal. Only with bodies and movement that hold up from the game's camera and a licence that allows it.

## 4. When it is good (tests)
W1 no road has more than 40 seconds without anything to see, meet, hear or take, and the middle gap is 30 or less. W2 at least half of what is found is announced by a sign first. W3 in half an hour's walk no scene comes twice. W4 a traveller met is met again, elsewhere, and knows of the first time. W5 each larger place shows its three states
from the game's camera. W6 told apart without names: pictures and rules of the eight regions. W7 frame rate as in the places. W8 somebody who plays it leaves the road of their own accord, and can say why. People on the road use only the ways of standing and moving the people's gate already measures.

## 5. Order
1. The new layout, measured by the walk before anything is dressed (L). It moves every road, so it comes before all else here; journeys' times, encounters, the story's ways and the 60 hours are counted again after it.
2. **One region whole, the Sallow** (the first hours): travellers, scenes, signs, its rule, its places' states (L).
3. Played and judged as a player. If it is not fun, the design is changed here, before the other seven.
4. The other regions, one by one (L). 5. Animals (M).

## Sources
[1] https://www.vice.com/en/article/gta-6-review/ [2] https://www.gamesradar.com/games/grand-theft-auto/rockstar-lead-says-gta-6-takes-npc-interactions-much-further-than-red-dead-redemption-2-and-its-system-is-returning-and-evolved/
[3] https://www.tweaktown.com/news/59420/witcher-3s-40-second-rule-kept-players-engaged/index.html (read only as a search summary) [4] https://www.nintendolife.com/news/2022/07/witcher-3-dev-admits-he-overcrowded-one-map-with-too-many-points-of-interest
[5] https://gist.github.com/idbrii/e39fe96279aa1670319bfa521d907399 (a translation of reports on Nintendo's CEDEC 2017 talks) [6] https://www.pcgamer.com/games/baldurs-gate/baldurs-gate-3-dev-spills-the-secret-sauce-players-love-finding-a-place-then-ending-up-2-hours-and-3-puzzles-later-in-a-sacrificial-chamber-of-a-cult-that-murders-giraffes
[7] https://www.pcgamer.com/as-cdpr-resurrected-cyberpunk-2077-it-focused-on-one-word-believability [8] https://wccftech.com/kingdom-come-deliverance-2-dev-talks-about-dynamic-npc-routines-and-emergent-storytelling-for-side-quests/ (read only as a search summary)
