# Shape study (docs/OPEN_WORLD.md §2l)

**Overruled by the owner on 2026-12-29** ("futuristic does not just mean make it weird"): `../wealth_trial` stands in its place and uses its helpers; the odd towers here are not for the game.

What the buildings of our future look like when they are not boxes: fourteen kinds from four ages of our own history, a street on a
canal at dusk, the rich city, the skyline by day and by night; also a market and a poor town, which still look like toys and are
kept only as work in hand. A study, not the game's graphics: nothing here goes into the build. The people are pegs.

First the building study (`../building_trial`: fetch.py and atlas.py), with the same OUT; then

    export OUT=/the/same/folder
    python3 atlas2.py     # a second sheet of 48 pieces: coloured glass, solar skin, indoor farm, printed wall, glazed tile, copper
    python3 build.py      # puts shapes.js into the viewer
    node shoot.cjs        # jobs.json: six pictures; prints triangles and height of each kind
    python3 post.py canal_eve:.4:1.05 sky_eve:.45:1.05 sky:.08:.92 hal:.08:1
