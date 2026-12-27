"""mark_patches.py <Rocketbox folder> [--write]: marks the patches sewn over a worn knee or elbow in the bodies' dye masks (rb_outfit.py baked them; it marks its own now)

A patch lies in the third dye and says nothing of the garment under it, so the shader could not leave it out where clothes are not worn: the megacity's
rich stood about in patched trousers (V109, 2026-12-27), and they alone are clean (CLAUDE.md, the wardrobe rule). The mark: the garment's own dye at 0.4 beside
the patch's 1, a sum of 1.4 that no other cloth has (the most is 1.11, on a few points). Person.shader takes it off again for everybody else.
"""
import glob, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

MARK = 0.4

def patches(a):
    """(points of the patch with its soft edge, the garment's channel) for each patch of a mask (0..255); one already marked is not found again"""
    label, n = nd.label(a[..., 2] > 127)
    for i in range(1, n + 1):
        m = label == i
        if not 60 <= m.sum() <= 700: continue
        core = nd.binary_erosion(m, iterations=3)
        # (the bake writes a patch's wear as 0.2, flat; other cloth's runs)
        if core.sum() < 8 or np.median(a[..., 3][core]) != 51 or a[..., 3][core].std() > 3 or a[..., :2][core].max() > 12: continue
        ring = nd.binary_dilation(m, iterations=5) & ~nd.binary_dilation(m, iterations=2)
        own = [a[..., k][ring].mean() for k in (0, 1)]
        if max(own) < 20: continue   # (a patch at the edge of its piece of cloth has little of it round it)
        # (whole cloth all round alone: the garments' builder takes a point for skin where the three dyes come to under 0.15 together, and no mean over a marked point may cross that)
        yield nd.binary_dilation(m, iterations=2) & (nd.minimum_filter(a[..., :3].sum(-1), 3) >= 230), int(np.argmax(own))

def main():
    write = '--write' in sys.argv[2:]; bodies = marked = 0
    for f in sorted(glob.glob(os.path.join(sys.argv[1], '*', '*_body_dye.png'))):
        a = np.asarray(Image.open(f)).astype(int); out = a.copy(); found = list(patches(a)); bodies += 1
        for at, own in found: out[..., own][at] = np.minimum(255, a[..., own][at] + np.round(MARK * a[..., 2][at]).astype(int))
        marked += len(found)
        if write and found:
            Image.fromarray(out.astype(np.uint8), 'RGBA').save(f + '.tmp', format='PNG', optimize=True); os.replace(f + '.tmp', f)
    print(bodies, 'bodies,', marked, 'patches', 'marked' if write else 'to mark')

if __name__ == '__main__': main()
