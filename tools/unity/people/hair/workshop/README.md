# The working folder's scripts, as they stood when the work was stopped (2026-12-31)

Copies of the small scripts and settings the faces and hair were made with, kept because the container they lived in does not last. They are working tools, not part of the game or its build. They expect a scratch folder `S` with this
layout: `S/hw/<head>/` (one folder a head, its finished files in `out/`), `S/hw/gr/`, `S/hw/geo/`, `S/pf/`, `S/dl/`, `S/r1/`, a checkout of this branch at `S/n4`, Blender 4.5 at `S/blender`, a Python with cv2, numpy, scipy and PIL at `S/rbx/venv`,
and a clone of the Rocketbox library at `S/rbx/lib`. The path of `S` is written out in them and has to be changed. The finished tools are one folder up (`../made/`); what each step is for is in `../README.md`.

- **Look at a head:** `look.sh <head> <out.jpg> <distance:height:pitch:turn>...`; the game's stance is `ARMS=42 TURN=0,-30,0,-10`. `line.py` a lettered line-up for a reader, `ab.py` an unlabelled pair.
- **Start from what is installed:** `kk.sh <id>...` makes `K<id>/out`; `lay_np.sh` lays another head out and measures it. **Install:** `../install.py own_X=<folder>`, then `tolook.py`, `../greying.py`, `../switches.py`.
- **Cuts:** `fc.sh` (loose), `cut.sh` (layered), `bd.sh` (braids); each head's settings are the `*.env` files.
- **Faces:** `mix2.sh` (two photographs and two shapes), `sof.sh` (shape alone), `stache.py`, `browfull.py`, `yr.sh` (years).
- **Dealing:** `../../deal_women.py`; for men `men.py`, `men1.py`, `swap1.py`; `freew.py` lists the women's faces with room, `samem.py` and `same.py` find one photograph under two names.
- **After a data build:** `bring.py <artifact zip>` (a dry run), then `bring.py <artifact zip> write set layers` (`layers` whenever the clothes' code or the import changed). `go15.sh` starts the build, `pic9.sh` the pictures with the clothes' test,
  `coretest.sh <run>` prints a Core run's failed tests, `look18.py` and `own19.py` draw the comparison sheets.
