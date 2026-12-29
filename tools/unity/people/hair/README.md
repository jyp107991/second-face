# Hair grown from a head's own scalp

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
