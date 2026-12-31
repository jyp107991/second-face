"""greying.py: which part of a face made for the story (own_*) is hair, so that the years turn it grey as they do everybody else's (Core Ageing, Game AgedFace): the painted scalp,
the brows, a man's beard, told on the head's own finished texture by how much darker than its skin they are, in the places they can be. The hair of ours (the slot _hair) is hair
throughout (AgedFace's _Ours), and the cut-out cards such a head keeps are its lashes: never grey. A head that kept the library's hair has its library head's map. Writes Game/Resources/Ageing/<id>.png (256: red the head's, green the cards') with its import
settings, and Core/Npc/AgeingOwnData.cs (the middle brightness of each one's hair, which the greying keeps the strands' light and dark about).
    python3 -I tools/unity/people/hair/greying.py [sheet.jpg] [--only=own_W6,own_W7]     (--only: just these; everybody else's line stays as it is)"""
import glob, hashlib, json, os, re, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import binary_closing, binary_opening, gaussian_filter as G, grey_closing
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..')); SF = 'unity/Assets/SecondFace/'; OUT = SF + 'Game/Resources/Ageing/'
CAPS = {'Delivery_Male_01': [(0, 377), (153, 380), (220, 363), (287, 327), (347, 247), (380, 223), (513, 181), (643, 223), (673, 253), (733, 327), (793, 363), (867, 380), (1024, 383)]}      # the lower edge of a knitted cap on the head's picture (x, y of 1024)

def base(p):                                      # (a file of the library's maps, from the checkout or from git where the checkout leaves it out)
    return open(os.path.join(ROOT, p), 'rb').read() if os.path.exists(os.path.join(ROOT, p)) else subprocess.run(['git', '-C', ROOT, 'show', 'HEAD:' + p], capture_output=True).stdout
def put(p, b):
    p = os.path.join(ROOT, p); os.makedirs(os.path.dirname(p), exist_ok=True)
    if not os.path.exists(p) or open(p, 'rb').read() != b: open(p + '.tmp', 'wb').write(b); os.replace(p + '.tmp', p)
yy, xx = np.mgrid[0:1024, 0:1024].astype(np.float32)
SS = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
ell = lambda cx, cy, rx, ry, s: 1 - SS(1 - s, 1 + s, np.hypot((xx - cx) / rx, (yy - cy) / ry))
both = lambda f: np.maximum(f(1), f(-1)); X = lambda m, x: 512 + m * (x - 512)
def seg(ax, ay, bx, by, w, s):
    dx, dy = bx - ax, by - ay; t = np.clip(((xx - ax) * dx + (yy - ay) * dy) / (dx * dx + dy * dy), 0, 1); return 1 - SS(w - s, w + s, np.hypot(xx - ax - t * dx, yy - ay - t * dy))
brow = both(lambda m: np.maximum(seg(X(m, 384), 282, X(m, 432), 250, 19, 8), seg(X(m, 432), 250, X(m, 494), 262, 19, 8))) * (1 - both(lambda m: ell(X(m, 440), 293, 66, 23, .16)))   # (never the lids)
face = ell(512, 400, 190, 190, .06); ears = both(lambda m: ell(X(m, 250), 372, 46, 80, .12)); lips = ell(512, 419, 62, 22, .2); nostril = both(lambda m: ell(X(m, 496), 362, 19, 13, .25))
beard = ell(512, 470, 178, 150, .12) * SS(372, 384, yy) * (1 - lips) * (1 - nostril); scalp = (1 - face) * (1 - ears) * (1 - SS(455, 500, yy)); top = SS(0, 1, (150 - yy) / 40 + .5) * (1 - ears)
jaw = SS(330, 352, yy) * (1 - SS(500, 540, yy)) * both(lambda m: SS(272, 288, (xx if m > 0 else 1024 - xx)) * (xx < 512 if m > 0 else xx >= 512)); jaw = np.maximum(jaw, SS(436, 452, yy) * (1 - SS(500, 540, yy)) * both(lambda m: SS(214, 230, (xx if m > 0 else 1024 - xx)) * (xx < 512 if m > 0 else xx >= 512)))
lum = lambda a: ((a / 255.) ** 2.2) @ np.array([.2126, .7152, .0722])
def brows(l):
    """the brows alone, told against the skin right above and below them: against the cheeks' skin the shade under a dark brow ridge was taken for brow, and an old woman's white
    brows spread over her lids (seen 2026-12-29)"""
    about = G(grey_closing(l, size=(46, 9)), 4); k = np.maximum(about - l, 0) / np.maximum(about, .002); most = float(np.percentile(k[brow > .5], 96)); return brow * SS(.32, .75, k / max(most, .12))

def poly(*pts):                                    # (points as read on the picture at 600 px)
    m = Image.new('L', (1024, 1024)); ImageDraw.Draw(m).polygon([(x * 1024 / 600, y * 1024 / 600) for x, y in pts], fill=1); return np.asarray(m) > 0
def left_out(head, a):
    """hair on the picture of four of the library's heads that the map told by darkness leaves out (seen 2026-12-30): the back of a mass of curls or locs, or a bun, painted in the picture's lower half. Lit as skin
    it shone like panes of glass on the back of a head, and never greyed. None for the heads whose map is whole"""
    r, g, b = [G(a[..., i], 3) for i in range(3)]; l = (r + g + b) / 3; warm = b / np.maximum(r, 1)
    if head == 'Female_Party_02': z = (yy > 478) & ~((xx < 330) & (yy > 620) & ((xx < 130) | (yy > 880))) & (l < 95) & (warm < .75) & ~((yy < 560) & (xx > 250) & (xx < 770) & (l > 70))
    elif head == 'Sports_Male_03': z = (yy > 610) & (xx > 130) & ~((xx < 330) & (yy > 860)) & (l > 3) & (l < 70)
    elif head == 'Sports_Female_01': z = ((yy > 660) & (xx > 520) & (l > 12) & (l < 150) & ~((yy < 720) & (xx < 780))) | ((yy < 90) & (warm < .62))
    elif head == 'Female_Party_01':                # (straw on skin of nearly its own colour: by its outline)
        skin = poly((0, 310), (88, 300), (112, 255), (133, 195), (135, 165), (152, 148), (180, 108), (205, 90), (222, 74), (232, 66), (355, 66), (375, 90), (400, 115), (425, 150), (440, 178), (442, 225), (490, 250), (515, 278), (545, 300), (600, 300), (600, 310))
        z = ((yy < 520) & ~skin & ~poly((0, 240), (90, 240), (90, 312), (0, 312))) | poly((128, 492), (150, 480), (235, 480), (320, 502), (345, 487), (420, 442), (460, 412), (520, 397), (600, 387), (600, 600), (207, 600), (202, 560), (192, 520), (165, 515), (140, 515))
        return G(z.astype(np.float32), 3)
    else: return None
    return G(binary_opening(binary_closing(z, iterations=9), iterations=5).astype(np.float32), 2)

def main():
    only = [a[7:].split(',') for a in sys.argv if a.startswith('--only=')]; only = only[0] if only else None; sys.argv = [a for a in sys.argv if not a.startswith('--only=')]
    J = json.load(open(os.path.join(ROOT, 'tools/unity/people/data/principals.json'), encoding='utf-8'))['principals']; meta = base(OUT + 'Business_Female_01.png.meta').decode(); rows = []; show = []
    for r in J:
        if only and r['id'] not in only: continue
        i = r['id']; d = os.path.join(ROOT, SF, 'People/Rocketbox', i); h = glob.glob(d + '/*_head_color.jpg')
        if not h: print('not installed:', i); continue
        a = np.asarray(Image.open(h[0]).convert('RGB').resize((1024, 1024), 1), np.float32); l = G(lum(a), 1.2); own = glob.glob(d + '/*_hair_color.png'); lib = None if own or r.get('hair') else base(OUT + (r.get('head') or 'none') + '.png')
        if lib:
            from io import BytesIO
            m = np.asarray(Image.open(BytesIO(lib)).convert('RGB').resize((256, 256), 1))
        else:
            skin = float(np.median(np.concatenate([l[345:395, 400:440].ravel(), l[345:395, 584:624].ravel(), l[215:240, 480:544].ravel()]))); k = (skin - l) / skin
            z = np.maximum(np.maximum(scalp, top) * SS(.35, .62, k), brows(l))
            if r.get('hair'):      # hair borrowed from a head of the library (borrow.py): where it is was told as it was put on (install.py lays the map there): the brows and the beard are the person's own
                from io import BytesIO
                gm = np.asarray(Image.open(os.path.join(ROOT, OUT, i + '.png')).convert('RGB')); z = brows(l)
            if own: hz = SS(.35, .62, k) * np.maximum(scalp, top); dark = float(np.median(l[hz > .5])) / skin if (hz > .5).any() else 1.; os.environ.get('SHOW') and print(i, 'hair against skin %.2f' % dark, 'share %.2f' % hz.mean()); z = np.maximum(z, G(grey_closing(hz, size=(41, 41)), 4) * np.maximum(scalp, top) * (hz.mean() > .1) * (dark > .18))      # (fair hair whose lights are as light as skin leaves holes: filled. On black hair there are none, and the filling took the skin between the roots at the brow for hair: a pale ring there once it was grey, own_P69, seen 2026-12-30)
            if own and skin > .12 and not os.path.basename(h[0]).startswith('f014'): z = np.maximum(z, G(binary_opening((yy > 560) & (xx > 330) & (k > .66), iterations=6).astype(np.float32), 2))      # (what is left of a tail or a bun under the new cut has its picture in the lower half: left out, it stayed dark under grey locks (own_P21, P68, seen 2026-12-30). Not on dark skin, whose shaded neck lies there too: those heads have the library's map or none of it)
            if own and r['sex'] == 'f': z = z * (1 - jaw)      # (her cheek and jaw before the ear: in shade on dark skin they were told for hair, and went grey with it: own_P32, seen 2026-12-30)
            if r['sex'] == 'm':
                bd = SS(.3, .62, k); was = base(OUT + (r.get('head') or 'none') + '.png') if own else None
                if was:            # (made hair on a head of the library: his beard, or none, is as the library's own map has it; told by darkness a shaved dark chin is hair)
                    from io import BytesIO
                    bd = np.asarray(Image.open(BytesIO(was)).convert('RGB').resize((1024, 1024), 1), np.float32)[..., 0] / 255
                z = np.maximum(z, beard * bd)
            g = Image.fromarray((np.stack([z, 0 * z, 0 * z], -1) * 255 + .5).astype(np.uint8)); m = np.asarray(g.resize((256, 256), Image.BOX)); m = np.maximum(m, gm) if r.get('hair') else m      # (added to the map at its own size: run twice, it changes nothing)
        if os.path.basename(h[0]).startswith('f014'):      # (every woman with this head's hair, ours reshaped from it too: the back of it lies in the picture's lower half, and the library's own map of the head has it)
            from io import BytesIO
            w = np.asarray(Image.open(BytesIO(base(OUT + 'Business_Female_01.png'))).convert('RGB').resize((256, 256), 1)); m = m.copy(); m[140:, :, 0] = np.maximum(m[140:, :, 0], w[140:, :, 0]); m[..., 1] = np.maximum(m[..., 1], w[..., 1])   # (and her loose strands: without them they stayed black on white hair)
        z = left_out(r.get('head'), a)
        if z is not None:          # (of Female_Party_01's own only the brows are kept: her temple and cheek were told for hair too, as dark beside so fair a skin)
            fair = r['head'] == 'Female_Party_01'; z = np.maximum(z, brows(l)) if fair else z
            w = np.asarray(Image.fromarray((np.clip(z, 0, 1) * 255 + .5).astype(np.uint8)).resize((256, 256), Image.BOX)); m = m.copy(); m[..., 0] = w if fair else np.maximum(m[..., 0], w)
        if r.get('head') in CAPS:      # (wool is not hair: a cap went grey with its wearer's years)
            x_, y_ = zip(*CAPS[r['head']]); edge_ = np.interp(np.arange(256) * 4 + 2, x_, y_) / 4; m = m.copy(); m[..., 0] = (m[..., 0] * np.clip(np.arange(256)[:, None] - edge_[None] - .5, 0, 1)).astype(np.uint8)
        q = np.asarray(Image.fromarray(m).resize((1024, 1024), 1), np.float32)[..., 0] / 255; at = (q > .6) & ((yy < 560) | (not own) | os.path.basename(h[0]).startswith('f014')); head = float(np.median(lum(a)[at])) if at.sum() > 400 else .01; cards = head
        ops = glob.glob(d + '/*_opacity_color.png')
        if ops:
            c = np.asarray(Image.open(ops[0]).convert('RGBA').resize((1024, 1024)), np.float32); on = (c[..., 3] > 128) & (np.asarray(Image.fromarray(m).resize((1024, 1024), 1))[..., 1] > 128); cards = float(np.median(lum(c[..., :3])[on])) if on.sum() > 400 else head
        if own:
            c = np.asarray(Image.open(own[0]).convert('RGBA'), np.float32); on = c[..., 3] > 128; cards = float(np.median(lum(c[..., :3])[on]))
        import io; b = io.BytesIO(); Image.fromarray(m).save(b, 'PNG', optimize=True); put(OUT + i + '.png', b.getvalue())
        put(OUT + i + '.png.meta', re.sub(r'guid: \w+', 'guid: ' + hashlib.md5(('second-face ageing ' + i + '.png').encode()).hexdigest(), meta, count=1).encode()); rows.append((i, float(np.clip(head, .0012, .6)), float(np.clip(cards, .0012, .6))))
        t = a.copy(); w = q[..., None] * .75; show.append((i, Image.fromarray((t * (1 - w) + np.array([255, 40, 40]) * w).astype(np.uint8)).resize((190, 190), 1)))
    if only:      # (the others' lines from the file as it is)
        new = {x[0]: x for x in rows}; assert set(new) == set(only), 'not found: %s' % (set(only) - set(new)); old = [new.get(i, (i, float(a), float(b))) for i, a, b in re.findall(r'\["(\w+)"\] = \(([\d.]+)f, ([\d.]+)f\)', base(SF + 'Core/Npc/AgeingOwnData.cs').decode())]; rows = old + [x for i, x in new.items() if i not in {o[0] for o in old}]      # (somebody new goes at the end)
    put(SF + 'Core/Npc/AgeingOwnData.cs', ('''// Generated by tools/unity/people/hair/greying.py. Do not edit.
using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>The middle brightness (linear) of the hair of the faces made for the story (<see cref="RbPeople.Principals"/>), on the head's texture and on its cards, beside
    /// their maps in Game/Resources/Ageing: what <see cref="AgeingData.Hair"/> is for the library's.</summary>
    public static class AgeingOwnData
    {
        public static readonly IReadOnlyDictionary<string, (float Head, float Cards)> Hair = new Dictionary<string, (float, float)>
        {
''' + ''.join(f'            ["{i}"] = ({a:.4f}f, {b:.4f}f),\n' for i, a, b in rows) + '''        };
    }
}
''').encode()); print(len(rows), 'maps')
    if len(sys.argv) > 1:
        n = 10; s = Image.new('RGB', (190 * n, 190 * -(-len(show) // n)))
        for k, (i, im) in enumerate(show): s.paste(im, (190 * (k % n), 190 * (k // n)))
        s.save(sys.argv[1], quality=85)
main()
