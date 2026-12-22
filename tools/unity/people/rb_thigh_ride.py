"""Rule T in source form (ruled 2026-12-20, from the B85 study): the thighs ride the pelvis.

Rocketbox's 3ds Max Biped hangs both thighs from Bip01 Spine, 12 cm above the hip joints, so the humanoid's spine bend swings the hip
joints. This re-parents each upper leg under the bone mapped as Hips, in a Rocketbox body's binary FBX and its .fbx.meta, and changes
nothing else:
- the FBX: the two parent links (Connections 'OO' thigh -> Spine becomes thigh -> Pelvis, the same 8 bytes rewritten) and each
  thigh's Lcl Translation / Lcl Rotation / Lcl Scaling (the same 3 doubles each, rewritten in place: the file keeps its size and
  every other byte). The new local is the old chain composed (Spine's local, then the thigh's), so every bone's world bind is the
  same; the skin's clusters (Transform, TransformLink), the BindPose, the mesh, weights, materials, names and order are untouched.
- the .fbx.meta (the avatar Unity builds from humanDescription): each thigh's skeleton entry gets parentName = the Hips bone, and its
  T-pose local position = the new FBX local position (Unity units: x mirrored, m), as Unity's own configuration keeps every bone's
  T-pose position equal to the model's; its T-pose rotation = the Spine's T-pose rotation then the thigh's (the same world turn; the
  text is left as it is where the Spine's T-pose turn is the identity, as on every Rocketbox body). The human mapping is untouched.
  userData 'ground <SHA-256 of the FBX>' (PeopleImportPostprocessor's stamp) is moved to the new file's hash, so the import keeps
  this grounded configuration instead of mapping the bones afresh; refused if the meta is not grounded for the file it is given.
Deterministic: the output depends only on the input bytes. Idempotent: a body whose thighs already hang from the Hips is left alone.
rb_install.py rides every body it installs through ride_bytes (so a reinstall never brings back the Spine-hung thighs).
Usage: python3 -I rb_thigh_ride.py <body.fbx> [<body.fbx> ...] (--out <dir> | --in-place | --dry)   (reads <body.fbx>.meta beside it)
       prints one line per body: the moves, the new stamp, and the T-pose shift of the hip joints (cm, pelvis frame)."""
import argparse, decimal, hashlib, math, os, re, struct, sys

# ------------------------------------------------------------------ binary FBX (7.x), values kept with their byte offsets
class Node:
    __slots__ = ('name', 'props', 'kids')
    def __init__(s, name, props, kids): s.name, s.props, s.kids = name, props, kids
    def one(s, name):
        for k in s.kids:
            if k.name == name: return k
        return None

def _prop(b, o):
    t = b[o:o + 1]; o += 1
    fixed = {b'Y': ('<h', 2), b'C': ('<?', 1), b'I': ('<i', 4), b'F': ('<f', 4), b'D': ('<d', 8), b'L': ('<q', 8)}
    if t in fixed:
        f, n = fixed[t]; return t, struct.unpack_from(f, b, o)[0], o, o + n
    if t in (b'S', b'R'):
        n = struct.unpack_from('<I', b, o)[0]; return t, bytes(b[o + 4:o + 4 + n]), o + 4, o + 4 + n
    if t in (b'f', b'd', b'l', b'i', b'b'):
        n, enc, clen = struct.unpack_from('<III', b, o); return t, (n, enc, clen), o, o + 12 + clen
    raise ValueError('FBX: bad property type %r at %d' % (t, o - 1))

def parse(b):
    if b[:21] != b'Kaydara FBX Binary  \x00': raise ValueError('not a binary FBX')
    ver = struct.unpack_from('<I', b, 23)[0]
    hf, hs = ('<QQQ', 24) if ver >= 7500 else ('<III', 12)
    def node(o):
        end, np_, _ = struct.unpack_from(hf, b, o); nl = b[o + hs]
        if end == 0: return None, o + hs + 1 + nl
        name = b[o + hs + 1:o + hs + 1 + nl].decode('ascii'); p = o + hs + 1 + nl; props = []
        for _ in range(np_):
            t, v, vo, p = _prop(b, p); props.append((t, v, vo))
        kids = []
        while p < end:
            k, p = node(p)
            if k is None: break
            kids.append(k)
        return Node(name, props, kids), end
    top, o = [], 27
    while o < len(b):
        n, o = node(o)
        if n is None: break
        top.append(n)
    return ver, {n.name: n for n in top}

def p70(obj):
    out = {}
    pp = obj.one('Properties70')
    for P in (pp.kids if pp is not None else []):
        if P.name == 'P': out[P.props[0][1].decode('utf-8', 'replace')] = P.props[4:]
    return out

# ------------------------------------------------------------------ the FBX transform (no pivots, pre/post rotation: asserted)
def matmul(A, B): return [[sum(A[i][k] * B[k][j] for k in range(4)) for j in range(4)] for i in range(4)]
def euler_xyz(e):
    x, y, z = (math.radians(v) for v in e)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    # FBX eEulerXYZ: about X, then Y, then Z (column vectors: Rz Ry Rx)
    return [[cy * cz, cz * sx * sy - cx * sz, cx * cz * sy + sx * sz],
            [cy * sz, cx * cz + sx * sy * sz, cx * sy * sz - cz * sx],
            [-sy, cy * sx, cx * cy]]
def to_euler_xyz(R):
    sy = max(-1.0, min(1.0, -R[2][0]))
    if abs(sy) < 1 - 1e-12: return [math.degrees(math.atan2(R[2][1], R[2][2])), math.degrees(math.asin(sy)), math.degrees(math.atan2(R[1][0], R[0][0]))]
    return [math.degrees(math.atan2(R[0][1] * sy, R[1][1])), 90.0 * sy, 0.0]
def trs(t, e, s):
    R = euler_xyz(e); return [[R[i][0] * s[0], R[i][1] * s[1], R[i][2] * s[2], t[i]] for i in range(3)] + [[0.0, 0.0, 0.0, 1.0]]
def decompose(M):
    s = [math.sqrt(sum(M[i][j] ** 2 for i in range(3))) for j in range(3)]
    R = [[M[i][j] / s[j] for j in range(3)] for i in range(3)]
    det = (R[0][0] * (R[1][1] * R[2][2] - R[1][2] * R[2][1]) - R[0][1] * (R[1][0] * R[2][2] - R[1][2] * R[2][0]) + R[0][2] * (R[1][0] * R[2][1] - R[1][1] * R[2][0]))
    if det < 0.999999: raise ValueError('a reflected or sheared thigh: not a TRS')
    shear = max(abs(sum(R[k][i] * R[k][j] for k in range(3)) - (1.0 if i == j else 0.0)) for i in range(3) for j in range(3))
    return [M[0][3], M[1][3], M[2][3]], to_euler_xyz(R), s, shear

class Fbx:
    PIVOTS = ('PreRotation', 'PostRotation', 'RotationOffset', 'RotationPivot', 'ScalingOffset', 'ScalingPivot',
              'GeometricTranslation', 'GeometricRotation')
    def __init__(self, raw):
        self.raw = raw; self.ver, T = parse(raw)
        self.obj = {o.props[0][1]: o for o in T['Objects'].kids}
        self.models = {i: o for i, o in self.obj.items() if o.name == 'Model'}
        self.name = {i: o.props[1][1].split(b'\x00\x01')[0].decode('utf-8', 'replace') for i, o in self.models.items()}
        self.conn = [c for c in T['Connections'].kids if c.name == 'C' and c.props[0][1] == b'OO']
        self.parent = {}
        for c in self.conn:
            ch, pa = c.props[1][1], c.props[2][1]
            if ch in self.models and (pa == 0 or pa in self.models): self.parent[ch] = pa
        self.tpl = {}
        for ot in T['Definitions'].kids:
            if ot.name == 'ObjectType' and ot.props[0][1] == b'Model' and ot.one('PropertyTemplate') is not None: self.tpl = p70(ot.one('PropertyTemplate'))
    def ids(self, name):
        r = [i for i, n in self.name.items() if n == name]
        if len(r) != 1: raise ValueError(f'FBX: {len(r)} models named {name!r}')
        return r[0]
    def vals(self, i, k, dflt):
        P = p70(self.models[i]); v = P.get(k, self.tpl.get(k))
        return [x[1] for x in v] if v is not None else dflt
    def local(self, i):
        for k in self.PIVOTS:
            if any(abs(x) > 0 for x in self.vals(i, k, [0.0, 0.0, 0.0])): raise ValueError(f'FBX: {self.name[i]} has {k}: not handled')
        if any(abs(x - 1) > 0 for x in self.vals(i, 'GeometricScaling', [1.0, 1.0, 1.0])): raise ValueError(f'FBX: {self.name[i]} has GeometricScaling')
        if self.vals(i, 'RotationOrder', [0])[0] != 0 or self.vals(i, 'InheritType', [1])[0] != 1: raise ValueError(f'FBX: {self.name[i]}: rotation order or inherit type not handled')
        return trs(self.vals(i, 'Lcl Translation', [0.0] * 3), self.vals(i, 'Lcl Rotation', [0.0] * 3), self.vals(i, 'Lcl Scaling', [1.0] * 3))

# ------------------------------------------------------------------ the .fbx.meta (Unity YAML, edited as text, line by line)
SK = re.compile(r"(    - name: (.*)\n      parentName: )(.*)(\n      position: )\{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}(\n      rotation: )\{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}(\n      scale: )\{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}\n")
def ffmt(x):
    """a float32 as Unity writes one: the shortest text that reads back as the same float32."""
    f = struct.unpack('<f', struct.pack('<f', x))[0]
    if f == 0: return '-0' if math.copysign(1, f) < 0 else '0'
    for p in range(1, 18):
        s = '%.*g' % (p, f)
        if struct.unpack('<f', struct.pack('<f', float(s)))[0] == f: break
    if 'e' in s and 1e-9 <= abs(f) < 1: s = format(decimal.Decimal(s), 'f')   # (Unity: 0.0000000047132938, but 9.152643e-10)
    return s.replace('e-0', 'e-').replace('e+0', 'e+')
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)

# ------------------------------------------------------------------ the ride: on bytes (rb_install.py), and on files (the command line)
# Rocketbox's 3ds Max Biped: the bones every body maps as Hips and as the two upper legs. An installed body's .meta says so in its
# human mapping, which is read where there is one; a body not yet imported has no .meta and is ridden by these names.
BIPED = ('Bip01 Pelvis', ('Bip01 L Thigh', 'Bip01 R Thigh'))

class Ridden:
    """What a ride made: the FBX bytes (None when both thighs already hang from the hips), the .meta text to go with them (None when
    no meta was edited), the report, the number of values rewritten, and the FBX's SHA-256 before and after."""
    __slots__ = ('fbx', 'meta', 'report', 'values', 'old', 'new')
    def __init__(s, fbx, meta, report, values, old, new): s.fbx, s.meta, s.report, s.values, s.old, s.new = fbx, meta, report, values, old, new

def ride_bytes(raw, meta=None, edit_meta=True, meta_name='the .meta'):
    """Rule T on a body's bytes. With its .meta (text) and edit_meta, the .meta is edited to match (refused, ValueError, when it is
    not grounded for raw or has no human mapping); with edit_meta False the .meta is only read for the bone names (the Biped's where
    it maps none); with none, the Biped's names are used and only the FBX is ridden (its first import then configures the avatar
    from the file, thighs under the hips as it has them).
    Pure: the result depends only on the inputs."""
    human = dict((m.group(2).strip(), m.group(1).strip()) for m in re.finditer(r"    - boneName: (.*)\n      humanName: (.*)\n", meta)) if meta is not None else {}
    edit = meta is not None and edit_meta
    if all(k in human for k in ('Hips', 'LeftUpperLeg', 'RightUpperLeg')): hips, legs = human['Hips'], (human['LeftUpperLeg'], human['RightUpperLeg'])
    elif edit: raise ValueError(f'{meta_name}: no human mapping of Hips and the upper legs: nothing written')
    else: hips, legs = BIPED
    f = Fbx(raw); H = f.ids(hips); old = hashlib.sha256(raw).hexdigest()
    if edit and not re.search(r'\n  userData: ground ' + old + r'\n', meta): raise ValueError(f'{meta_name}: not grounded for these bytes (userData is not "ground {old}"): nothing written')
    patch = []   # (offset, new bytes)
    T = {m.group(2).strip(): m for m in SK.finditer(meta, meta.index('    skeleton:'))} if edit else {}
    medit = []   # (span, new text) on the meta
    report = []
    for leg in legs:
        i = f.ids(leg); p = f.parent[i]
        if p == H: report.append(f'{leg}: already hangs from {hips}'); continue
        chain = []
        q = p
        while q != H:
            if q == 0: raise ValueError(f'FBX: {leg} does not hang below {hips}')
            chain.append(q); q = f.parent[q]
        M = f.local(i)
        for q in chain: M = matmul(f.local(q), M)
        t, e, s, shear = decompose(M)
        if shear > 1e-6: raise ValueError(f'FBX: {leg} under {hips} would need a shear {shear:.2e}: not a TRS')
        # the parent link: the 'OO' connection's parent id, rewritten in place
        cs = [c for c in f.conn if c.props[1][1] == i and c.props[2][1] == p]
        if len(cs) != 1: raise ValueError(f'FBX: {len(cs)} links {leg} -> {f.name[p]}')
        patch.append((cs[0].props[2][2], struct.pack('<q', H)))
        P = p70(f.models[i])
        for k, v in (('Lcl Translation', t), ('Lcl Rotation', e), ('Lcl Scaling', s)):
            if k == 'Lcl Scaling' and k not in P and max(abs(x - 1) for x in v) <= 1e-6:
                # (6 of the 79: a thigh with no scaling of its own, under a Spine scaled 1 - 6e-8 on one axis, a float32 step: the
                # default 1 is kept; the thigh's world scale moves by that 6e-8, its leg's bones by under 1e-5 cm)
                report.append(f'{leg}: no Lcl Scaling, the default kept (composed scale off 1 by {max(abs(x - 1) for x in v):.1e})'); continue
            if k not in P or len(P[k]) != 3 or any(x[0] != b'D' for x in P[k]): raise ValueError(f'FBX: {leg} has no {k} of 3 doubles to rewrite in place')
            for (_, _, vo), x in zip(P[k], v): patch.append((vo, struct.pack('<d', x)))
        names = [f.name[q] for q in chain]
        if not edit: report.append(f'{leg}: {names[0]} -> {hips}'); continue
        # the meta: the T-pose entry (local to the new parent)
        mt = T[leg]
        if mt.group(3).strip() != names[0]: raise ValueError(f'meta: {leg} parentName {mt.group(3).strip()!r}, the FBX says {names[0]!r}')
        rot = tuple(float(mt.group(k)) for k in (9, 10, 11, 12)); txt_rot = mt.group(9, 10, 11, 12); tq = (0.0, 0.0, 0.0, 1.0)
        for n in names:
            m2 = T[n]; tq = qmul(tuple(float(m2.group(k)) for k in (9, 10, 11, 12)), tq)
            if any(abs(float(m2.group(k)) - 1) > 1e-6 for k in (14, 15, 16)): raise ValueError(f'meta: {n} has a T-pose scale')
        if tq != (0.0, 0.0, 0.0, 1.0): txt_rot = tuple(ffmt(c) for c in qmul(tq, rot))
        pos = (-t[0] * 0.01, t[1] * 0.01, t[2] * 0.01)   # FBX (cm, right-handed) -> Unity (m, x mirrored); UnitScaleFactor asserted below
        new = (mt.group(1) + hips + mt.group(4) + '{x: %s, y: %s, z: %s}' % tuple(ffmt(c) for c in pos) + mt.group(8)
               + '{x: %s, y: %s, z: %s, w: %s}' % txt_rot + mt.group(13) + '{x: %s, y: %s, z: %s}' % mt.group(14, 15, 16) + '\n')
        medit.append((mt.span(), new))
        # the T-pose hip joint's move in the pelvis frame (what the source form does against a twin composed through the T-pose chain)
        oldT = [float(mt.group(k)) for k in (5, 6, 7)]
        rq = (0.0, 0.0, 0.0, 1.0); tt = list(oldT)
        for n in names:
            m2 = T[n]; q2 = tuple(float(m2.group(k)) for k in (9, 10, 11, 12)); v = qmul(qmul(q2, (tt[0], tt[1], tt[2], 0.0)), (-q2[0], -q2[1], -q2[2], q2[3]))
            tt = [v[0] + float(m2.group(5)), v[1] + float(m2.group(6)), v[2] + float(m2.group(7))]
        report.append(f'{leg}: {f.name[p]} -> {hips}; T-pose hip joint moves ' + ' '.join('%+.3f' % ((a - b) * 100) for a, b in zip(pos, tt)) + ' cm (pelvis frame)')
    if not patch: return Ridden(None, None, report, 0, old, old)
    us = [x[1] for x in p70(parse(raw)[1]['GlobalSettings']).get('UnitScaleFactor', [(b'D', 1.0, 0)])]
    if abs(us[0] - 1.0) > 1e-12: raise ValueError(f'FBX: UnitScaleFactor {us[0]} (the meta positions assume centimetres)')
    out = bytearray(raw)
    for o, b in sorted(patch): out[o:o + len(b)] = b
    out = bytes(out); assert len(out) == len(raw)
    new_hash = hashlib.sha256(out).hexdigest()
    if not edit: return Ridden(out, None, report, len(patch), old, new_hash)
    m = meta
    for (a, b), txt in sorted(medit, reverse=True): m = m[:a] + txt + m[b:]
    m = m.replace('\n  userData: ground ' + old + '\n', '\n  userData: ground ' + new_hash + '\n', 1)
    return Ridden(out, m, report, len(patch), old, new_hash)

def ride(fbx_path, out_dir=None, in_place=False, log=print, dry=False):
    """Rule T on a body's files: <fbx_path> and <fbx_path>.meta (which must be grounded for the FBX), written in place, to out_dir,
    or not at all (dry). Returns the path written, or None."""
    raw = open(fbx_path, 'rb').read(); meta_path = fbx_path + '.meta'; meta = open(meta_path, encoding='utf-8', newline='').read()
    r = ride_bytes(raw, meta, edit_meta=True, meta_name=meta_path)
    if r.fbx is None: log(f'{os.path.basename(fbx_path)}: ' + '; '.join(r.report)); return None
    if dry:
        log(f'{os.path.basename(fbx_path)}: ' + '; '.join(r.report) + f'; {r.values} values to rewrite; stamp ground {r.old} -> {r.new} (dry: nothing written)')
        return None
    if in_place: dst = fbx_path
    else:
        os.makedirs(out_dir, exist_ok=True); dst = os.path.join(out_dir, os.path.basename(fbx_path))
    with open(dst, 'wb') as w: w.write(r.fbx)
    with open(dst + '.meta', 'w', encoding='utf-8', newline='') as w: w.write(r.meta)
    log(f'{os.path.basename(fbx_path)}: ' + '; '.join(r.report) + f'; {r.values} values rewritten; stamp ground {r.old[:12]} -> {r.new[:12]}')
    return dst

if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('fbx', nargs='+'); ap.add_argument('--out'); ap.add_argument('--in-place', action='store_true'); ap.add_argument('--dry', action='store_true')
    a = ap.parse_args()
    if not a.in_place and not a.out and not a.dry: ap.error('--out <dir>, --in-place or --dry')
    bad = 0
    for p in a.fbx:
        try: ride(p, a.out, a.in_place, dry=a.dry)
        except ValueError as e: print('REFUSED', p, e); bad += 1
    sys.exit(1 if bad else 0)
