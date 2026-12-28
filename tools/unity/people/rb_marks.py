"""Takes lettering, badges, flags, name tapes and prints off the people's clothes (V185; the wardrobe rule: no prints,
logos or uniform-as-such). The outfit bake (rb_outfit.py) painted most of them out; what it left was found by eye on all
79 bodies' textures, dyed as the game dyes them, and is listed here by hand.

A spot is filled from the cloth round it: the slow shading carried in from its edge, the weave taken from the calmest
piece of the same cloth beside it; the normal map likewise, so that nothing stays pressed into the cloth either. Where the
bake left a badge undyed (a hole in the dye mask), the hole is written as undyed canvas, or as dark leather on a belt. That
kept the badge's outline: a round blot on a sleeve still read as an emblem (cast pictures, 2026-12-28). So --masks closes the
holes that are not leather with the dye of the garment they lie in, and the colours are then written again from the baked ones.
The garments are built from the masks: --masks is run with a build of the garments, never alone.

Usage: python3 rb_marks.py --masks <people folder>   (in place), then
Usage: python3 rb_marks.py [<people folder> [<out folder> [<body>,...]]]   (writes in place without an out folder; a second run on its
own output changes the filled spots only by the JPEG's rounding, so it is run once, on the baked textures)"""
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

# coordinates in 1024ths of the texture: a polygon, or ('o', x, y, rx, ry); the third value says how a hole in the dye is written
CANVAS, LEATHER = (0.37, 0.34, 0.29), (0.17, 0.13, 0.10)
def box(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
MEDIC = [('the word on the back', box(402, 292, 612, 338), CANVAS), ('the badge on the chest', box(564, 494, 620, 558), CANVAS),
         ('the badge on the sleeve', box(852, 528, 900, 596), CANVAS)]
SLEEVES_A = [('the flag and the tape on one sleeve', [(150, 510), (212, 530), (203, 632), (136, 622)], CANVAS), ('the flag and the badge on the other', [(813, 531), (878, 514), (895, 618), (826, 632)], CANVAS)]
SLEEVES_B = [('the flag and the tape on one sleeve', [(150, 528), (212, 550), (203, 650), (134, 640)], CANVAS), ('the flag and the badge on the other', [(813, 548), (878, 532), (893, 632), (824, 648)], CANVAS)]
# (on a smooth shirt: shading alone, there is no calm piece of it as large as a shoulder board; what was taken had a pocket's flap in it)
PLAIN = {'the rank on one shoulder', 'the rank on the other'}
BOARDS = [('the rank on one shoulder', [(288, 486), (313, 484), (332, 467), (352, 480), (382, 510), (382, 548), (364, 582), (342, 584), (312, 612), (302, 580), (304, 546), (288, 536)], CANVAS),
          ('the rank on the other', [(738, 484), (711, 484), (692, 467), (672, 480), (642, 510), (642, 548), (660, 582), (682, 584), (712, 612), (722, 580), (720, 546), (738, 536)], CANVAS)]
# a printed number of which the bake left the outline alone: only that is filled, stroke by stroke, or half the chest would lose its folds
NUMBER = ('l', 9, [[(429, 621), (430, 609), (443, 593), (450, 592), (480, 592), (487, 598), (498, 612), (499, 620), (499, 640), (489, 648), (489, 651), (495, 653), (499, 660), (499, 688), (497, 694), (486, 711), (482, 718), (450, 718), (441, 716), (429, 702), (429, 678), (444, 678), (446, 690), (455, 701), (474, 701), (481, 693), (481, 662), (477, 656), (467, 656), (467, 641), (476, 640), (481, 635), (481, 616), (474, 610), (455, 610), (449, 612), (444, 622), (429, 622)],
                   [(526, 610), (537, 592), (576, 592), (590, 606), (590, 645), (594, 661), (593, 698), (578, 717), (537, 717), (521, 698), (521, 661), (530, 652), (525, 640), (525, 612)],
                   [(544, 609), (568, 609), (572, 615), (572, 636), (566, 642), (545, 641), (540, 634), (540, 616), (544, 609)], [(546, 655), (570, 655), (574, 661), (574, 690), (568, 700), (546, 700), (538, 690), (538, 662), (546, 655)]])
SPOTS = {
    'cap_Pilot_Male_03n': BOARDS, 'cap_Police_Male_05n': BOARDS,
    'Medical_Male_02': MEDIC, 'Medical_Female_03': MEDIC,
    'cap_Fire_Male_07n': [('the badge on one sleeve', box(138, 566, 196, 664), CANVAS), ('the badge on the other', box(838, 566, 910, 664), CANVAS)],
    'cap_Police_Male_01n': [('the flag on one sleeve', box(114, 511, 182, 560), CANVAS), ('the badge on the other', ('o', 870, 538, 33, 33), CANVAS)],
    'cap_Police_Male_03n': [('the name on the pocket', box(600, 564, 652, 592), CANVAS)],
    'cap_Security_Male_01n': [('the star on the sleeve', ('o', 157, 535, 33, 33), CANVAS)],
    'Male_Adult_16': [('the pattern on the chest', box(434, 538, 594, 754), CANVAS)],
    'Male_Adult_09': [('the picture on the chest', [(458, 548), (608, 548), (600, 610), (560, 650), (505, 684), (458, 650)], CANVAS), ('its corner at the hem', [(560, 850), (648, 780), (648, 850)], CANVAS)],
    'Female_Adult_12': [('the stitched badge on the chest', ('o', 572, 613, 41, 40), CANVAS), ('its end past the cord', ('o', 612, 603, 17, 17), CANVAS)],
    'Construction_Male_02': [('the tag at the pocket', box(655, 575, 672, 602), CANVAS)],
    'Police_Male_06': [('the badge at the belt', ('o', 178, 33, 15, 21), LEATHER)],
    'Police_Male_07': [('the badge at the belt', ('o', 202, 34, 15, 20), LEATHER)],
    'rel_MA19k': [('the badge at the belt', ('o', 202, 34, 15, 20), LEATHER)],
    'cap_DM01s': SLEEVES_A + [('the rank on the chest', box(492, 596, 526, 636), CANVAS)], 'cap_Military_Male_05n': SLEEVES_A + [('the rank on the chest', box(492, 596, 526, 636), CANVAS)],
    'cap_Military_Male_02n': SLEEVES_B, 'rel_MA15s': SLEEVES_B,
    'Male_Child_02': [('the number on the chest', NUMBER, CANVAS)], 'Male_Child_01': [('the round print under the collar', ('o', 509, 595, 33, 28), CANVAS)],
    'Female_Child_01': [('the label on the pocket', box(882, 658, 899, 676), CANVAS)],
    'cap_Military_Male_03n': [('the flag and the tape on one sleeve', [(142, 502), (222, 540), (186, 612), (112, 594)], CANVAS), ('the badge on the other', [(808, 556), (868, 530), (892, 594), (838, 612)], CANVAS)],
}


def shape(spot, w, soft):
    """The spot as a mask with a soft edge, w texels wide."""
    im = Image.new('L', (w * 2, w * 2)); d = ImageDraw.Draw(im); k = w * 2 / 1024
    if spot[0] == 'o': _, x, y, a, b = spot; d.ellipse([(x - a) * k, (y - b) * k, (x + a) * k, (y + b) * k], fill=255)
    elif spot[0] == 'l':
        for line in spot[2]:
            d.line([(x * k, y * k) for x, y in line], fill=255, width=int(spot[1] * k), joint='curve')
            for x, y in line: q = spot[1] / 2; d.ellipse([(x - q) * k, (y - q) * k, (x + q) * k, (y + q) * k], fill=255)
    else: d.polygon([(x * k, y * k) for x, y in spot], fill=255)
    return nd.gaussian_filter(np.asarray(im.resize((w, w), Image.BOX), float) / 255, soft)


def smooth(a, ok, s):
    """a smoothed over the texels that count, and carried into those that do not."""
    n = nd.gaussian_filter(ok.astype(float), s); return np.stack([nd.gaussian_filter(a[..., c] * ok, s) for c in range(a.shape[-1])], -1) / np.maximum(n, 1e-6)[..., None], n


def strokes(a, hard, cloth):
    """Thin strokes: the slow shading from both their sides, each texel's weave from the nearest whole cloth on its other side, as far
    past the edge as the texel lies within it, so that nothing is repeated where it shows."""
    ok = cloth & ~hard; v, _ = smooth(a, ok, 5); base = np.where(ok[..., None], a, v); fine = a - smooth(a, ok, 3)[0]
    _, (y, x) = nd.distance_transform_edt(~ok, return_indices=True); h, w = hard.shape; yy, xx = np.nonzero(hard)
    y1, x1 = 2 * y[yy, xx] - yy, 2 * x[yy, xx] - xx; good = (y1 >= 0) & (x1 >= 0) & (y1 < h) & (x1 < w); y1, x1 = np.clip(y1, 0, h - 1), np.clip(x1, 0, w - 1); good &= ok[y1, x1]
    out = base.copy(); out[yy[good], xx[good]] += fine[y1[good], x1[good]]; return np.where(hard[..., None], out, a), True


def fill(a, hard, cloth, spots, plain=False):
    """a with the texels of hard filled, worked out on the piece of the texture round the spot."""
    ys, xs = np.nonzero(hard); m = max(ys.max() - ys.min(), xs.max() - xs.min(), 40) * 2
    q = (slice(max(ys.min() - m, 0), ys.max() + m), slice(max(xs.min() - m, 0), xs.max() + m)); out = a.copy(); out[q], found = piece(a[q], hard[q], cloth[q] & ~spots[q], plain); return out, found


def piece(a, hard, cloth, plain=False):
    """Slow shading from round about, the weave of a piece of the same cloth near by that is as coarse as the cloth at the
    spot's edge, without a seam in it, and not the smear between the texture's islands (which varies in one direction only)."""
    ok = cloth & ~hard; slow = np.zeros_like(a); left = np.ones(hard.shape, bool)
    for s in (3, 6, 12, 24, 48, 96):                       # near the edge from the nearest cloth, further in from wider round
        v, n = smooth(a, ok, s); take = left & (n > 0.12); slow[take] = v[take]; left &= ~take
    slow = np.where(hard[..., None], np.stack([nd.gaussian_filter(np.where(hard, slow[..., c], a[..., c]), 5) for c in range(a.shape[-1])], -1), a)
    if plain: return slow, True
    fine = a - smooth(a, ok, 4)[0]; ys, xs = np.nonzero(hard); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; h, w = y1 - y0, x1 - x0
    best, at = 1e9, None; H, W = hard.shape; f = fine.mean(-1); e = np.abs(f)
    ring = nd.binary_dilation(hard, iterations=14) & ~nd.binary_dilation(hard, iterations=2) & ok; ref = float(np.median(nd.uniform_filter(e, 9)[ring])) if ring.any() else 0.01
    grain = [np.pad(np.abs(f[1:] - f[:-1]), ((0, 1), (0, 0))), np.pad(np.abs(f[:, 1:] - f[:, :-1]), ((0, 0), (0, 1))), np.pad(np.abs(f[1:, 1:] - f[:-1, :-1]), ((0, 1), (0, 1))), np.pad(np.abs(f[1:, :-1] - f[:-1, 1:]), ((0, 1), (0, 1)))]
    grain = [nd.uniform_filter(g, 7) for g in grain]; smear = np.minimum.reduce(grain) < 0.3 * np.maximum.reduce(grain) + 1e-4
    for dy in range(-2 * h, 2 * h + 1, max(2, h // 5)):
        for dx in range(-2 * w, 2 * w + 1, max(2, w // 5)):
            v0, u0 = y0 + dy, x0 + dx
            if v0 < 0 or u0 < 0 or v0 + h > H or u0 + w > W: continue
            q = (slice(v0, v0 + h), slice(u0, u0 + w))
            if ok[q].mean() < 0.995: continue
            m = float(e[q].mean()) + 1e-6; c = abs(np.log(m / max(ref, 1e-4))) + 0.5 * np.log(np.percentile(e[q], 99) / m) + 3 * float(smear[q].mean()) + 0.002 * (abs(dy) + abs(dx))
            if c < best: best, at = c, (v0, u0)
    out = slow.copy()
    if at: out[y0:y1, x0:x1] += np.where(hard[y0:y1, x0:x1, None], fine[at[0]:at[0] + h, at[1]:at[1] + w], 0)
    return out, at is not None


def masks(src):
    """The holes the badges left in the dye masks, closed with the dye of the garment they lie in (the alpha, V109's mark, as it is)."""
    for who, spots in SPOTS.items():
        if not os.path.isdir(os.path.join(src, who)): continue
        f = glob.glob(os.path.join(src, who, '*_body_dye.png'))[0]; im = Image.open(f); a = np.asarray(im).copy(); w = a.shape[0]; n = 0
        for _, spot, hole in spots:
            if hole == LEATHER: continue
            near = shape(spot, w, 1.0 * w / 1024) > 0.02; grp = int(np.argmax(a[near][:, :3].astype(int).sum(0)))
            holes = near & (a[..., :3].astype(int).sum(-1) < 230)
            if not holes.any(): continue
            a[holes, :3] = [255 if c == grp else 0 for c in range(3)]; n += int(holes.sum())
        if n: Image.fromarray(a, im.mode).save(f + '.tmp', 'PNG', optimize=True); os.replace(f + '.tmp', f); print(who, n, 'texels closed')


def main():
    if len(sys.argv) > 2 and sys.argv[1] == '--masks': return masks(sys.argv[2])
    src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), '../../../unity/Assets/SecondFace/People/Rocketbox')
    only = sys.argv[3].split(",") if len(sys.argv) > 3 else None
    for who, spots in SPOTS.items():
        if only and who not in only: continue
        if not os.path.isdir(os.path.join(src, who)): continue                                    # (the children come with their own branch)
        f = glob.glob(os.path.join(src, who, '*_body_color.jpg'))[0]; fn = f.replace('_color.jpg', '_normal.jpg')
        a = np.asarray(Image.open(f).convert('RGB'), float) / 255; b = np.asarray(Image.open(fn).convert('RGB'), float) / 255; m = Image.open(f.replace('_color.jpg', '_dye.png'))
        def dyed(w): return np.stack([np.asarray(m.getchannel(c).resize((w, w), Image.BILINEAR), float) / 255 for c in 'RGB'], -1)
        every = {w: np.maximum.reduce([shape(q, w, 1.0) for _, q, _ in spots]) > 0.02 for w in {a.shape[0], b.shape[0]}}
        for what, spot, hole in spots:
            for img in ('colour', 'normal'):
                t = a if img == 'colour' else b; w = t.shape[0]; d = dyed(w); s = shape(spot, w, 1.0 * w / 1024); hard = s > 0.02
                grp = int(np.argmax(d[hard].sum(0))); cloth = d[..., grp] > 0.9                                  # the garment the spot lies on
                v, found = strokes(t, hard, cloth) if spot[0] == 'l' else fill(t, hard, cloth, nd.binary_dilation(every[w], iterations=3), what in PLAIN)
                if img == 'colour':
                    v = np.repeat(v.mean(-1, keepdims=True), 3, -1); bare = 1 - np.clip(d.sum(-1, keepdims=True), 0, 1)     # neutral, as the bake writes dyed cloth
                    v = v * (1 - bare) + bare * np.array(hole) * (v / 0.46)
                else: n = v * 2 - 1; v = n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-6) * 0.5 + 0.5
                t = t * (1 - s[..., None]) + v * s[..., None]
                if img == 'colour': a = t
                else: b = t
                if not found: print('  no calm cloth beside', who, what, img)
        for t, p in ((a, f), (b, fn)):
            to = p if len(sys.argv) < 3 else os.path.join(sys.argv[2], who, os.path.basename(p)); os.makedirs(os.path.dirname(to), exist_ok=True)
            Image.fromarray((np.clip(t, 0, 1) * 255 + 0.5).astype('uint8')).save(to + '.tmp', 'JPEG', quality=95, subsampling=0); os.replace(to + '.tmp', to)
        if len(sys.argv) > 2: os.path.exists(p := os.path.join(sys.argv[2], who, os.path.basename(f).replace('_color.jpg', '_dye.png'))) or m.save(p)
    print(len(SPOTS), 'bodies,', sum(len(v) for v in SPOTS.values()), 'spots')


if __name__ == '__main__': main()
