# The layout trial (2026-12-29; `docs/OPEN_WORLD.md` §2i)
Plain blocks, to compare layouts and what they cost. Not the game's graphics, not the game's code.

    export OUT=/some/empty/folder CONTENT=<unity/Assets/StreamingAssets/content of the game's branch>
    python3 -I gen.py market rich shale wild n1 n2 n3 n4   # four trial places, four of today's maps (seeds are fixed)
    python3 -I jobs.py && for j in 1 2 3 4; do node shoot.cjs $OUT/j$j.json; done   # plans and views from the game's camera, with draws and triangles
    python3 -I meas.py      # built share, open run, widest open circle, bare views, walls off the grid
    python3 -I inroom.py    # what of the 64 maps stands in rooms
    python3 -I final.py     # the two labelled sheets
