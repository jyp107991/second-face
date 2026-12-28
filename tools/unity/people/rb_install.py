"""Install the game's Rocketbox people into the Unity project (L3): for every usable person of data/rb_bodies.json, its FBX
and textures into unity/Assets/SecondFace/People/Rocketbox/<id>/, named by the FBX's material slots: the head and hair as
photographed (or as opened, people_final), the body's colour as the outfit bake left it (neutral cloth) with its normal
map and dye mask (rb_outfit.py), colour at 1024, normal maps and dye masks at 512 (the phone's budget: a person is about 2 MB on disk, the textures ASTC in the
build). Every FBX goes in with its thighs riding the pelvis (rule T in source form: rb_thigh_ride.py), so an install, a
reinstall or `--fbx` never brings back the Spine-hung thighs: where the person's .meta is grounded for the source's bytes (a body
installed before rule T) the .meta is ridden with it; where it is grounded for the ridden bytes (a reinstall) it is kept as it is;
anywhere else (a new body, or one whose source changed) the import configures the ridden file afresh, as for any new file.
Then Second Face/Build Rocketbox people makes the prefabs and the catalogue.
Usage: python rb_install.py <scratch dir (rblib/, people_final/)> <outfit bake dir> [--only id,id] [--dry]"""
import argparse, hashlib, json, os, re, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)   # (rb_thigh_ride.py beside this file; python -I leaves the script's folder off the path)
import rb_thigh_ride
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
DEST = os.path.join(ROOT, 'unity', 'Assets', 'SecondFace', 'People', 'Rocketbox')
ap = argparse.ArgumentParser()
ap.add_argument('scratch'); ap.add_argument('bake'); ap.add_argument('--only', default=None); ap.add_argument('--dry', action='store_true')
ap.add_argument('--size', type=int, default=1024)
ap.add_argument('--masks', action='store_true', help='redo only the dye masks and hair opacity textures')
ap.add_argument('--fbx', action='store_true', help='redo only the FBX (the sculpt export where there is one)')
A = ap.parse_args()
cat = json.load(open(os.path.join(HERE, 'data', 'rb_bodies.json')))
only = set(A.only.split(',')) if A.only else None


def write_if_changed(path, data):
    """Writes data (bytes) to path through a temporary file, only when the file does not already hold exactly these bytes."""
    if os.path.exists(path) and open(path, 'rb').read() == data: return False
    with open(path + '.tmp', 'wb') as w: w.write(data)
    os.replace(path + '.tmp', path)
    return True


def put_fbx(src, dst):
    """The person's FBX from src to dst, its thighs riding the pelvis (rb_thigh_ride.ride_bytes). Deterministic: dst's bytes (and
    its .meta's) depend only on src's bytes and the .meta found beside dst; installing twice changes nothing. Returns a report."""
    raw = open(src, 'rb').read().replace(b'Bip02', b'Bip01')   # (the library's children hang on a Bip02, everybody else on a Bip01)
    meta_path = dst + '.meta'
    meta = open(meta_path, encoding='utf-8', newline='').read() if os.path.exists(meta_path) else None
    m = re.search(r'\n  userData: ground ([0-9a-f]{64})\n', meta) if meta is not None else None
    stamp = m.group(1) if m else None
    if stamp is not None and stamp == hashlib.sha256(raw).hexdigest():
        # a body installed before rule T: its .meta is grounded for the source's bytes, and is ridden with them
        r = rb_thigh_ride.ride_bytes(raw, meta, edit_meta=True, meta_name=meta_path)
        data = r.fbx if r.fbx is not None else raw
        write_if_changed(dst, data)
        if r.meta is not None: write_if_changed(meta_path, r.meta.encode('utf-8'))
        return 'ridden with its .meta' if r.fbx is not None else 'already riding'
    r = rb_thigh_ride.ride_bytes(raw, meta, edit_meta=False)
    data = r.fbx if r.fbx is not None else raw
    write_if_changed(dst, data)
    if stamp is not None and stamp == hashlib.sha256(data).hexdigest(): return 'riding, its .meta kept (grounded for these bytes)'
    return 'riding, configured afresh by the import' + ('' if meta is not None else ' (no .meta yet)')


def put_image(src, dst, size, keep_alpha=False, png=False):
    im = Image.open(src)
    im = im.convert('RGBA' if keep_alpha else 'RGB')
    if max(im.size) > size:
        # channel by channel: PIL resizes RGBA premultiplied, which zeroes the colour wherever alpha is 0 (the dye mask's
        # alpha is wear, not coverage: a premultiplied resize undyes all unworn cloth)
        im = Image.merge(im.mode, [c.resize((size, size), Image.LANCZOS) for c in im.split()]) if keep_alpha else im.resize((size, size), Image.LANCZOS)
    if png: im.save(dst, optimize=True)
    else: im.save(dst, quality=90)


n = 0; total = 0
for p in cat['people'] + cat.get('children', []):
    if p.get('out') or not p.get('roles') or not p.get('body_mat'): continue
    if only and p['id'] not in only: continue
    src = os.path.join(A.scratch, p['source'])
    name = os.path.basename(p['source'])
    fbx = os.path.join(src, name + '.fbx')
    bake = os.path.join(A.bake, p['id'])
    if not os.path.exists(fbx) or not os.path.exists(os.path.join(bake, 'outfit.json')):
        print('skip', p['id'], '(no fbx or no bake)'); continue
    bm = p['body_mat']; hm = bm.replace('_body', '_head'); om = bm.replace('_body', '_opacity')
    d = os.path.join(DEST, p['id'])
    if A.dry: print('would install', p['id'], 'from', src); continue
    os.makedirs(d, exist_ok=True)
    if A.masks:
        put_image(os.path.join(bake, bm + '_dye.png'), os.path.join(d, bm + '_dye.png'), A.size // 2, keep_alpha=True, png=True)
        op = os.path.join(src, om + '_color.png')
        if os.path.exists(op): put_image(op, os.path.join(d, om + '_color.png'), A.size, keep_alpha=True, png=True)
        n += 1; continue
    # the calibration's sculpt export where there is one: the same rig, mesh and slots with the face sculptor's shape keys
    # (the player's face is sculpted on a Rocketbox head; the opened faces' own exports carry them already)
    sculpt = os.path.join(src, name + '_sculpt.fbx')
    print(p['id'], put_fbx(os.path.realpath(sculpt if os.path.exists(sculpt) else fbx), os.path.join(d, p['id'] + '.fbx')))
    if A.fbx: n += 1; continue
    put_image(os.path.join(src, hm + '_color.jpg'), os.path.join(d, hm + '_color.jpg'), A.size)
    if os.path.exists(os.path.join(src, hm + '_normal.jpg')):
        put_image(os.path.join(src, hm + '_normal.jpg'), os.path.join(d, hm + '_normal.jpg'), A.size // 2)
    put_image(os.path.join(bake, bm + '_color.jpg'), os.path.join(d, bm + '_color.jpg'), A.size)
    put_image(os.path.join(src, bm + '_normal.jpg'), os.path.join(d, bm + '_normal.jpg'), A.size // 2)
    put_image(os.path.join(bake, bm + '_dye.png'), os.path.join(d, bm + '_dye.png'), A.size // 2, keep_alpha=True, png=True)
    op = os.path.join(src, om + '_color.png')
    if os.path.exists(op): put_image(op, os.path.join(d, om + '_color.png'), A.size, keep_alpha=True, png=True)
    sz = sum(os.path.getsize(os.path.join(d, f)) for f in os.listdir(d) if not f.endswith('.meta'))
    total += sz; n += 1
print('installed', n, 'people,', round(total / 1e6, 1), 'MB')
