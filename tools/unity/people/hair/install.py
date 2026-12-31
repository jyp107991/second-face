"""install.py: a finished person of the story's own (seat.sh's folder: p.fbx and its textures) into the game: unity/Assets/SecondFace/People/Rocketbox/<id>/.
As rb_install.py does it: the FBX with its thighs riding the pelvis, colours at 1024, normal maps and dye masks at 512; the style's own texture (<slot>_hair_color.png) at 1024.
Then the row (data/principals.json, rb_principals.py, rb_gen_core.py), the cast's table (cast_faces.py) and the data build (Second Face/Build Rocketbox people).
    python -I tools/unity/people/hair/install.py <id>=<folder> [...]"""
import glob, json, os, re, sys
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import rb_thigh_ride
DEST = os.path.join(HERE, '../../../../unity/Assets/SecondFace/People/Rocketbox')


def put(data, path):
    if os.path.exists(path) and open(path, 'rb').read() == data: return
    with open(path + '.tmp', 'wb') as w: w.write(data)
    os.replace(path + '.tmp', path)


def image(src, dst, size):
    im = Image.open(src); im = im.convert('RGBA' if dst.endswith('.png') else 'RGB')
    if max(im.size) > size: im = Image.merge(im.mode, [c.resize((size, size), Image.LANCZOS) for c in im.split()])   # (channel by channel: the colour under alpha 0 stays)
    im.save(dst + '.tmp', 'PNG' if dst.endswith('.png') else 'JPEG', **(dict(optimize=True) if dst.endswith('.png') else dict(quality=90))); os.replace(dst + '.tmp', dst)


rows = {r['id']: r for r in json.load(open(os.path.join(HERE, '../data/rb_bodies.json')))['principals']}
for a in sys.argv[1:]:
    i, src = a.split('=', 1); d = os.path.join(DEST, i); os.makedirs(d, exist_ok=True); body = rows[i]['body_mat']
    meta = os.path.join(d, i + '.fbx.meta'); raw = open(os.path.join(src, 'p.fbx'), 'rb').read()
    r = rb_thigh_ride.ride_bytes(raw, open(meta, encoding='utf-8', newline='').read() if os.path.exists(meta) else None, edit_meta=False)
    put(r.fbx if r.fbx is not None else raw, os.path.join(d, i + '.fbx'))
    head = next(os.path.basename(f)[:-10] for f in glob.glob(src + '/*_head_color.jpg') if os.path.basename(f) != 'head_color.jpg')   # (sm021_head)
    for n, ext, size in ((body + '_color', 'jpg', 1024), (body + '_normal', 'jpg', 512), (body + '_dye', 'png', 512), (head + '_color', 'jpg', 1024), (head + '_normal', 'jpg', 512),
                         (head[:-5] + '_hair_color', 'png', 1024), (head[:-5] + '_opacity_color', 'png', 1024)):
        f = f'{src}/{n}.{ext}'
        if os.path.exists(f):
            if os.path.realpath(f) != os.path.realpath(f'{d}/{n}.{ext}'): image(f, f'{d}/{n}.{ext}', size)      # (a body that stays is a link to the game's own file: never packed twice)
        elif not n.endswith(('_opacity_color', '_hair_color')) and not os.path.exists(f'{d}/{n}.{ext}'): sys.exit(f'{i}: no {f}')      # (a head that keeps the hair it has brings no _hair)
    keep = {head[:-5] + '_head', head[:-5] + '_opacity', body} | ({head[:-5] + '_hair'} if os.path.exists(f'{src}/{head[:-5]}_hair_color.png') else set()); used = set()
    if not os.path.exists(f'{src}/{head[:-5]}_opacity_color.png'):
        if os.path.exists(f'{d}/{head[:-5]}_opacity_color.png') and not os.environ.get('NOLASHES'): sys.exit(f'{i}: the same head had {head[:-5]}_opacity_color.png (its lashes) and the new folder has not: lay it beside the rest, or NOLASHES=1')
        keep.discard(head[:-5] + '_opacity')
    for f in sorted(os.listdir(d)):      # what the head before this one wore, its textures, materials and their settings, goes
        m = re.match(r'(.+_(?:head|opacity|hair|body))(?:_(?:color|normal|dye)\.(?:jpg|png)|\.mat)(?:\.meta)?$', f)
        if m and m.group(1) not in keep: os.remove(os.path.join(d, f)); used.add(m.group(1))
    if used: print(i, 'gone:', *sorted(used))
    if os.path.exists(src + '/grey.png'): put(open(src + '/grey.png', 'rb').read(), os.path.join(DEST, '../../Game/Resources/Ageing', i + '.png'))      # (greying.py goes on from it)
    print(i, 'thighs', 'ridden' if r.fbx is not None else 'riding already', sorted((f, os.path.getsize(f'{d}/{f}') // 1000) for f in os.listdir(d) if not f.endswith('.meta')))
