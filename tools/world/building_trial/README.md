# Building study (docs/OPEN_WORLD.md §2j)

Seven families of buildings for the big city and one for the rich one, drawn outside Unity to judge their look, their mix and their
scale against a person of 1.75 m. A study, not the game's graphics: nothing here goes into the build.

    export OUT=/some/empty/folder TREE=<repo>/public/assets/world/impostors/broadleaf.webp
    python3 fetch.py        # CC0 surfaces from polyhaven.com
    python3 atlas.py        # one sheet of 56 wall pieces: colour, normals, roughness, light
    node shoot.cjs          # jobs.json: eight pictures; prints the triangles of each family
    PTS="367,759 434,759 557,759 718,759 879,759 1050,759 1189,759" DIM="868,519,621 942,439,621 942,298,439" python3 sheets.py
    CONTENT=<unity/Assets/StreamingAssets/content of the game's branch> python3 sizes.py   # how large today's rooms are

Needs numpy, scipy, Pillow, three (node_modules) and Playwright's Chromium.
