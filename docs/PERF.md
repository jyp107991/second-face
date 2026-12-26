# Performance: the Unity game

What the game costs a phone, what is measured where, and what is not measured yet. (The web game's log that stood here is in the
file's history; none of its numbers hold for this game.)

## The budget
| | Low | Mid | High |
|---|---|---|---|
| frames a second | 30 | 30 | 60 |
| the world's resolution against the screen's | 0.70 | 0.85 | 1.00 |
| the sun's shadows, m at the most (they reach as far as the camera's frame shows ground: `SunReach`; one map) | 36 | 45 | 70 |
| small growth: how much, how far (m) | 0.45, 90 | 0.75, 130 | 1.00, 150 |
| how soon things are drawn simpler (LOD bias) | 0.7 | 1.0 | 1.25 |

The grades are Core `Quality`; a phone begins with the one its graphics chip and memory carry, the player may choose another
(Settings), and `PaceKeeper` lowers the world's resolution in steps (0.9, 0.8, 0.7 of the grade's) when frames come late or the phone
grows hot. The words are always drawn at the screen's own resolution. Vulkan is asked for first; OpenGL ES is for phones without it
and always begins at Low.

A view of a place, on any grade: at most 150 draws, 1.0 M triangles, 4 lights beside the sun's.

## What is measured, and where
| what | by | where the numbers come out |
|---|---|---|
| draws, triangles, lights, file size, how long the ways take, every place by day and by night | `PlacesPlayTests` | `test-results/places.csv`, `places_ruins.csv`; the table below by `tools/qa/perf_places.py` |
| memory over hours of play, and what grows | `LongPlayTests` | `test-results/long_play.csv` |
| how long a start takes, and its longest frame | `StartsTests` | `test-results/starts.csv` |
| the app started and played on an emulated phone, its memory and its log | the branch `wip/phone` | the artifact `Phone-35` |
| milliseconds a frame (processor, graphics), draws, memory, on the phone itself | the debug overlay of a development build (three fingers) | the screen |

**Milliseconds from the tests say nothing about a phone**: they come from a server without a graphics chip. Draws, triangles, sizes
and memory are real. The frame rate, the heat and the battery are measured on a phone only, and have not been yet.

## The places
From the run of 2026-12-26 (51941955309 on 8c1465ff): every place, the lived-in ones and the ruins by the roads. The run before it (2026-12-22, 17 places, before the lights and the
yards were thinned) had its dearest view at 302 draws; none is over 150 now.

288 views of 91 places. Middle and dearest view: draws 74 and 137; setpass 41 and 54; triangles 86,816 and 260,438.
Views over the budget: draws 0, lights 37.

Lights: a view counts every lamp whose reach touches the picture, in rooms and behind walls too. On the phones' main path (Vulkan, Forward+) a pixel is lit only by the lamps that reach it, and on
the other (GLES) an object by four at most, so the number is a warning and not a cost. The fourteen places over it (up to 11 lamps) are to be timed on a real phone before any lamp is taken away.

The twenty dearest (the rest of the 91 are below them):

| place | draws, dearest view | triangles | lights | file, MB | ways ready, s |
|---|---|---|---|---|---|
| halcyon | 137 (arrival, noon) | 195,090 | 5 | 9.3 | 1.7 |
| site_md_spire | 129 (heart, night) | 186,376 | 4 | 6.6 | 0.3 |
| site_md_market | 128 (heart, night) | 205,714 | 3 | 5.8 | 4.8 |
| hamlet_shore | 125 (heart, night) | 189,383 | 2 | 5.4 | 0.4 |
| rigs | 120 (heart, night) | 131,237 | 4 | 3.0 | 0.3 |
| ninebridge | 119 (heart, night) | 179,879 | 11 | 2.5 | 0.7 |
| halt_e | 119 (heart, night) | 126,819 | 1 | 2.1 | 0.3 |
| site_md_stacks | 118 (arrival, noon) | 145,690 | 5 | 7.8 | 0.8 |
| skirts | 115 (heart, night) | 260,438 | 4 | 6.5 | 1.9 |
| site_md_bridgeward | 114 (arrival, night) | 167,970 | 4 | 4.4 | 2.9 |
| sump | 112 (heart, noon) | 143,437 | 5 | 3.0 | 0.9 |
| site_md_lantern | 112 (heart, night) | 159,430 | 9 | 6.4 | 5.1 |
| site_md_docks | 110 (heart, night) | 190,024 | 8 | 8.4 | 2.6 |
| timber | 110 (heart, night) | 176,171 | 5 | 3.9 | 0.7 |
| cistern9 | 108 (heart, noon) | 164,395 | 5 | 4.0 | 1.5 |
| meridian | 107 (heart, night) | 179,003 | 7 | 15.9 | 5.0 |
| mine_teeth | 107 (arrival, night) | 119,473 | 6 | 4.7 | 0.8 |
| halt_w | 107 (heart, night) | 138,472 | 3 | 2.4 | 0.4 |
| depot | 105 (heart, night) | 181,156 | 3 | 3.2 | 1.0 |
| riverdock | 104 (heart, night) | 170,610 | 3 | 3.4 | 0.8 |

## Memory
- In the editor, four rounds of the same play (`LongPlayTests`): 2,451, 2,457, 2,463, 2,464 MB. It settles; the editor itself is most of it.
- On the emulated phone (Android 15, OpenGL ES), the title with the world behind it, all of the app's memory as Android counts it (PSS):

  | Build | Settled | Highest |
  |---|---|---|
  | 2026-12-22, before the bundles shared their shaders | 1,994 MB | 2,385 MB |
  | 2026-12-23 (9305f8b1), after | 1,334 MB | 1,338 MB |

  Unity's own count at the same moment is 1,432 MB (graphics 460 MB, scripts 223 MB); it counts otherwise than Android and is for
  comparing builds only.
- Seventy-five starts one after another grew the editor by some 5 MB a start. Open: what is held is not known; `StartsTests` now writes
  what is left with the game gone after 4, 29, 54 and 74 starts (`test-results/starts_memory.txt`).
- A development build on a phone writes to its log once a minute what the memory holds, by kind and by its heaviest things
  (`DebugOverlay.Weigh`): the title's memory is to be read from it before anything more is made smaller.
- Read on 2026-12-26 (OpenGL ES, Android 15, a development build, five minutes in the first settlement; PSS 1,490 MB): textures 332 MB, meshes
  284, shaders 178, render textures 104, texts 37, scripts 229. The shaders stood unpacked whole (the engine's default): the project now packs
  them by 1 MB and keeps four such packs of each unpacked (Player settings, shader variant loading); what that saves is to be read on the next
  run. Of the meshes about 270 MB are the 79 people's bodies, all in memory from the start because the catalogue names them directly: to be
  loaded as they are met (a gate-hashed file: with a later batch).
- The same on Vulkan (Android 16, the emulator's software driver, 2026-12-26): 3,037 MB of textures for the 1,298 that are 335 MB on OpenGL ES. One
  picture of 1024 px, 0.6 MB as ASTC 6x6, is told as 5.9: what it takes unpacked (5.3) and its packed copy together, and the shared slices as
  35.9 against 3.6. So the engine unpacks them there, though the driver lists ASTC (`vkjson.txt`); why is not known. Phones' own chips read ASTC, so
  335 MB is what is expected of one, but Vulkan is what a phone runs: this line is to be read on the first real phone.
- The measuring tour round the whole country (`-tour-everywhere`, the emulated phone alone) writes tour.csv: every place by day and by night
  with its people, the memory at each, and Shale's before and after.
- Its first whole round (2026-12-26, the app of 987bac43, 91 places twice each, no crash on either phone): PSS (Vulkan) 1,233 MB before it, 1,763 after,
  the last quarter of an hour within 25 MB, so it settles. Shale at the end held 209 MB more than at the start by Unity's own count on Vulkan and 180 on
  OpenGL ES (graphics 253 and 134 of it). What is kept by design: every kind of prop once met with the pool of its copies (`ScatterSpawner`), the people's
  skin and soles (`BodySkin`, `SoleSkin`), the portraits. Not told apart yet: `DebugOverlay.Weigh` before and after would.
- Draws on that round, with the people: the middle view 103 (Vulkan, Mid) and 99 (OpenGL ES, Low); 41 of 184 looks over 150 on one of the two phones, 14 on
  both, the most 277. The same places without people are 137 at the most (`PlacesPlayTests`). The round's number was the mean of three to twenty frames after
  the hour had jumped, when the sky's cube is made anew (some ninety little calls a frame for a few frames), so it says too much; the tour now writes the
  least of a look's frames and how many people were in it (`draws_least`, `people`). To be read on the next round before anything is thinned.

## Starts
Seventy-five starts from the app's scene to a walk begun (`StartsTests`, 2026-12-22, a server without a graphics card): none stood still.
The longest single frame was 5.8 s, in the first start; the others stayed under 1.5 s. A start left standing takes about 2 s, one played
to the whole town 21 to 24 s (36 s for the first).

## The app
847 MB as an APK (2026-12-22, ARM64). Google Play takes the store's package with the game's data beside the app.
The app for the emulated phone (a PC's processor, development) weighed 848 MB on 12-22, 1,386 MB a day later and 595 MB with the bundles sharing their
shaders (`SharedContent.cs`, 9305f8b1): each of the 605 bundles had carried its own copy of what it is drawn with. Kinds of shader made for the
build: 81,908, then 258,990 (a second pipeline and one more kind of fog doubled each copy twice), then 10,010. The world's data: 490, 1,030, 200 MB.
Read from a build's log: the lines "Compiling shader" and the list of its largest files at the end.

## Open
1. Places over the draws' budget and the lights' (the table): the dressing brings them down.
2. The grades' numbers are chosen, not measured: to be set on a phone, with the resolution's upscaling and the contact shadows (SSAO).
3. The cost of the people's motion on a phone (LongGunStance, the feet, the clearance of the arms): measured on a server only.
4. The first sight of a thing may catch for a moment on a phone's first run (the driver makes each material's program and state when it is
   first drawn, and keeps it for later runs). `Game/Warm.cs` answers it: a development build on a phone writes down every state it draws
   (`warm_<interface>_<grade>.graphicsstate` in the app's own folder, `adb pull`); put into `Game/Resources/Warm`, a release makes them
   ready behind the title. The records are to be made from the emulated phone's play, and the gain measured there first.
