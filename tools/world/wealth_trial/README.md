# Wealth study (docs/OPEN_WORLD.md §2l)

What a building looks like follows from the means of the people in it: wooden houses put up by hand, the buildings of our own time in
four states of decay, and the calm glass, bronze and gardens of the rich. Four pictures: all levels side by side, a wooden quarter, a worn
street, a rich square; and one place built as a place (§2m), a square seen wide (61 m, which the game never shows), and as g20, g26, gtilt through the game's real camera (28 degrees; 20 and 26 m away; tilted by hand). A study, not the game's graphics: nothing here goes into the build. The people are pegs.

First the building study (`../building_trial`: fetch.py and atlas.py) and the second sheet of `../shape_trial` (atlas2.py), all with the same OUT; then

    export OUT=/the/same/folder
    python3 atlas3.py     # a third sheet of 54 pieces, eight plants, a pale sky (takes the second sheet's place)
    python3 soft_ground.py # calmer earth
    python3 build.py      # puts kinds.js and scenes.js into the viewer
    node ../shape_trial/shoot.cjs $PWD/jobs.json     # all pictures; prints triangles and height of each kind
    python3 ../shape_trial/post.py rungs:.25:1.05 skirts:.25:1.05 old:.25:1.05 rich:.25:1.05 square:.25:1.05 square_far:.25:1.05
