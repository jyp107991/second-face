"""The regions' kit (Acts 2 and 3): what the rail towns, the shore, the Teeth, the Wet and the Ashlands have that the
frontier has not: railway stock and a handcar, a signal, boats and a barge, a cable car, a mine cage and a digger, a
winch, a saw bench, logs, solar racks, server racks, a dormant machine on four legs, a kite on its trolley; and a quay
crane, a tram, a lift's landing, a hitching rail. Library
materials only. Long things lie along x; the front (where a person stands or boards) faces -y (the engine's -z at yaw 0).

    blender -b --python-use-system-env --python tools/unity/kits/regions.py -- unity/Assets/SecondFace/Kits/Regions
"""
import bpy, bmesh, json, math, os, sys
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(__file__))
import kitlib as K

OUT = sys.argv[sys.argv.index('--') + 1]
REL = 'Assets/SecondFace/Kits/Regions'
SIZES = {}


def rot(bm, verts, deg, axis='Z', cent=(0, 0, 0)):
    bmesh.ops.rotate(bm, cent=cent, matrix=Matrix.Rotation(math.radians(deg), 3, axis), verts=verts)


def move(bm, verts, by):
    bmesh.ops.translate(bm, vec=by, verts=verts)


def rod(bm, a, b, r, mat_index, segments=6):
    """A round bar from a to b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    vs = K.cylinder(bm, r, d.length, (0, 0, 0), segments, mat_index)
    q = Vector((0, 0, 1)).rotation_difference(d.normalized())
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=q.to_matrix(), verts=vs)
    move(bm, vs, (a + b) / 2)
    return vs


def bar(bm, a, b, w, h, mat_index):
    """A square bar from a to b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    vs = K.box(bm, (w, h, d.length), (0, 0, 0), mat_index)
    q = Vector((0, 0, 1)).rotation_difference(d.normalized())
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=q.to_matrix(), verts=vs)
    move(bm, vs, (a + b) / 2)
    return vs


def sweep(bm, rings, mat_index, close=True, caps=True):
    """A skin over a run of rings (lists of points, all as long)."""
    vv = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(rings[0])
    faces = []
    for a, b in zip(vv, vv[1:]):
        for k in range(n if close else n - 1):
            m = (k + 1) % n
            faces.append(bm.faces.new((a[k], a[m], b[m], b[k])))
    if caps and close:
        faces.append(bm.faces.new(list(reversed(vv[0])))); faces.append(bm.faces.new(vv[-1]))
    for f in faces: f.material_index = mat_index
    return faces


def piece(name, build, **kw):
    K.reset(); K._mats.clear()
    bm = bmesh.new()
    mats = build(bm)
    K.finish(bm); K.box_uv(bm)
    lo = [min(v.co[i] for v in bm.verts) for i in range(3)]; hi = [max(v.co[i] for v in bm.verts) for i in range(3)]
    ob = K.new_object(name, bm, [K.mat(m) for m in mats], **kw)
    dep = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = dep.to_mesh(); me.calc_loop_triangles()
    SIZES[name] = {'min': [round(v, 2) for v in lo], 'max': [round(v, 2) for v in hi], 'tris': len(me.loop_triangles)}
    path = os.path.join(OUT, name + '.fbx'); K.export_fbx(path); K.write_model_meta(path, REL + '/' + name + '.fbx')
    print('piece', name, SIZES[name])


# --- the railway -------------------------------------------------------------------------------------------------------
GAUGE = 0.72    # half the track's gauge, to the wheel's middle
RAIL = 0.17     # the rail's top over the ground


def wheels(bm, xs, r, m):
    for x in xs:
        rod(bm, (x, -GAUGE, RAIL + r), (x, GAUGE, RAIL + r), 0.05, m)
        for s in (-1, 1):
            K.cylinder(bm, r, 0.1, (x, s * GAUGE, RAIL + r), 18, m, axis='Y')
            K.cylinder(bm, r + 0.035, 0.03, (x, s * (GAUGE - 0.06), RAIL + r), 18, m, axis='Y')


def under(bm, length, m_frame, m_wheel, bogie):
    """A wagon's underside: two bogies, sole bars, buffer beams with buffers and a coupling."""
    for s in (-1, 1):
        c = s * bogie
        wheels(bm, (c - 0.75, c + 0.75), 0.4, m_wheel)
        for y in (-0.92, 0.92):
            K.box(bm, (2.3, 0.09, 0.22), (c, y, 0.6), m_wheel)
            for x in (c - 0.75, c + 0.75): K.box(bm, (0.26, 0.14, 0.26), (x, y, 0.58), m_wheel)
        K.box(bm, (0.3, 1.9, 0.2), (c, 0, 0.78), m_frame)
        x = s * (length / 2)
        K.box(bm, (0.14, 2.5, 0.34), (x, 0, 0.98), m_frame)
        for y in (-0.8, 0.8):
            K.cylinder(bm, 0.07, 0.36, (x + s * 0.2, y, 0.98), 10, m_wheel, axis='X')
            K.cylinder(bm, 0.2, 0.05, (x + s * 0.4, y, 0.98), 14, m_wheel, axis='X')
        K.box(bm, (0.4, 0.12, 0.12), (x + s * 0.2, 0, 0.92), m_wheel)
    for y in (-0.55, 0.55): K.box(bm, (length, 0.12, 0.26), (0, y, 0.92), m_frame)
    K.box(bm, (length, 2.55, 0.1), (0, 0, 1.1), m_frame)


def arched(half, eave, rise, n=8):
    """A coach roof's outline across y, from one eave over to the other."""
    return [(-half + 2 * half * k / n, eave + rise * math.sin(math.pi * k / n)) for k in range(n + 1)]


def roof(bm, length, half, eave, rise, m, over=0.12):
    top = arched(half + over, eave, rise); low = [(y, z - 0.06) for y, z in reversed(top)]
    sweep(bm, [[(x, y, z) for y, z in top + low] for x in (-length / 2, length / 2)], m)


def railcar(bm):
    """A coach a crew lives in: boarded and patched sides, windows under a waist rail, a door each end of the near side,
    an arched tin roof with a stove pipe."""
    L, W = 8.6, 2.6
    under(bm, L, 0, 1, 2.7)
    z0, z1 = 1.15, 3.2
    for y, s in ((-W / 2, -1), (W / 2, 1)):
        doors = [(-3.75, 0.78), (3.75, 0.78)] if s < 0 else []
        wins = [(-2.4 + 1.2 * k, 0.72) for k in range(5)]
        cuts = sorted([(x - w / 2, x + w / 2, z0, 3.05, 'd') for x, w in doors] + [(x - w / 2, x + w / 2, 2.05, 2.85, 'w') for x, w in wins])
        cur = -L / 2
        for a, b, lo, hi, kind in cuts:
            if a - cur > 0.01: K.box(bm, (a - cur, 0.06, z1 - z0), ((a + cur) / 2, y, (z0 + z1) / 2), 2)
            if lo > z0 + 0.01: K.box(bm, (b - a, 0.06, lo - z0), ((a + b) / 2, y, (lo + z0) / 2), 2)
            K.box(bm, (b - a, 0.06, z1 - hi), ((a + b) / 2, y, (hi + z1) / 2), 2)
            K.box(bm, (b - a, 0.03, hi - lo), ((a + b) / 2, y - s * 0.05, (lo + hi) / 2), 4 if kind == 'w' else 3)
            for x in (a, b): K.box(bm, (0.05, 0.1, hi - lo + 0.1), (x, y, (lo + hi) / 2), 3)
            cur = b
        K.box(bm, (L / 2 - cur, 0.06, z1 - z0), ((L / 2 + cur) / 2, y, (z0 + z1) / 2), 2)
        for z in (1.25, 1.95): K.box(bm, (L, 0.1, 0.07), (0, y + s * 0.02, z), 3)
        if s < 0:
            for x, w in doors:
                for k in range(3): K.box(bm, (0.7, 0.24, 0.04), (x, y - 0.14 - 0.02 * k, 0.35 + 0.28 * k), 0)
    for x in (-L / 2, L / 2):
        K.box(bm, (0.07, W, z1 - z0), (x, 0, (z0 + z1) / 2), 2)
        sweep(bm, [[(x - 0.03, y, z) for y, z in arched(W / 2, z1, 0.34)], [(x + 0.03, y, z) for y, z in arched(W / 2, z1, 0.34)]], 2, close=True)
    roof(bm, L + 0.3, W / 2, z1, 0.36, 5)
    K.cylinder(bm, 0.07, 0.8, (1.6, 0.5, 3.8), 10, 1); K.cylinder(bm, 0.13, 0.06, (1.6, 0.5, 4.2), 10, 1)
    for x in (-2.2, 0.0): K.cylinder(bm, 0.14, 0.18, (x, 0, 3.6), 10, 1)
    return ['steel_painted', 'rust', 'planks', 'wood_floor', 'metal_plate', 'tin']


def stock_car(bm):
    """A slatted stock wagon: gaps between its boards, a sliding door half open on the near side, a tin roof."""
    L, W = 7.2, 2.5
    under(bm, L, 0, 1, 2.1)
    for y, s in ((-W / 2, -1), (W / 2, 1)):
        for z in [1.3 + 0.3 * k for k in range(7)]:
            if s < 0:
                for x0, x1 in ((-L / 2, -0.8), (0.8, L / 2)): K.box(bm, (x1 - x0, 0.04, 0.2), ((x0 + x1) / 2, y, z), 2)
            else: K.box(bm, (L, 0.04, 0.2), (0, y, z), 2)
        for k in range(7):
            x = -L / 2 + k * L / 6
            K.box(bm, (0.09, 0.08, 2.15), (x, y + s * 0.05, 2.2), 0)
        for x0 in (-L / 2, L / 2 - 1.2): bar(bm, (x0, y + s * 0.06, 1.2), (x0 + 1.2, y + s * 0.06, 3.2), 0.05, 0.05, 0)
    for k in range(6): K.box(bm, (0.24, 0.04, 2.0), (0.95 + 0.27 * k, -W / 2 - 0.12, 2.2), 2)      # the door, slid along
    K.box(bm, (3.6, 0.06, 0.08), (0.9, -W / 2 - 0.1, 3.24), 1)
    for x in (-L / 2, L / 2):
        for z in [1.3 + 0.3 * k for k in range(7)]: K.box(bm, (0.04, W, 0.2), (x, 0, z), 2)
    K.box(bm, (L, W + 0.1, 0.08), (0, 0, 3.28), 0)
    roof(bm, L + 0.2, W / 2, 3.3, 0.3, 3)
    return ['steel_painted', 'rust', 'planks', 'tin']


def engine(bm):
    """A shunting engine kept running by hand: a long hood with louvred doors and a cab behind, a stack, handrails, sand
    boxes, a headlamp."""
    L = 7.4
    wheels(bm, (-2.1, -0.4, 1.3), 0.52, 1)
    for y in (-0.95, 0.95):
        K.box(bm, (5.6, 0.1, 0.3), (-0.4, y, 0.78), 1)
        bar(bm, (-2.1, y * 1.08, 0.6), (1.3, y * 1.08, 0.6), 0.07, 0.12, 1)
    K.box(bm, (L, 2.5, 0.16), (0, 0, 1.24), 0)
    for s in (-1, 1):
        K.box(bm, (0.16, 2.6, 0.5), (s * L / 2, 0, 1.05), 0)
        for y in (-0.8, 0.8):
            K.cylinder(bm, 0.07, 0.3, (s * (L / 2 + 0.2), y, 1.0), 10, 1, axis='X'); K.cylinder(bm, 0.2, 0.05, (s * (L / 2 + 0.36), y, 1.0), 14, 1, axis='X')
    K.box(bm, (4.2, 1.5, 1.5), (1.2, 0, 2.07), 2)                    # the hood
    K.box(bm, (4.24, 1.2, 0.14), (1.2, 0, 2.88), 2)
    for y, s in ((-0.76, -1), (0.76, 1)):
        for k in range(5):
            K.box(bm, (0.72, 0.03, 1.2), (-0.5 + 0.84 * k, y, 2.05), 3)
            for j in range(5): K.box(bm, (0.56, 0.05, 0.04), (-0.5 + 0.84 * k, y + s * 0.02, 1.7 + 0.18 * j), 1)
        rod(bm, (-0.9, s * 1.18, 2.1), (3.5, s * 1.18, 2.1), 0.02, 1)
        for x in (-0.9, 0.6, 2.1, 3.5): rod(bm, (x, s * 1.18, 1.3), (x, s * 1.18, 2.1), 0.02, 1)
    K.box(bm, (1.9, 2.4, 0.9), (-2.2, 0, 1.77), 2)                   # the cab: panels, posts, glass, roof
    for x in (-3.1, -1.3):
        for y in (-1.15, 1.15): K.box(bm, (0.1, 0.1, 1.1), (x, y, 2.75), 2)
    for y in (-1.15, 1.15): K.box(bm, (1.7, 0.03, 0.8), (-2.2, y, 2.65), 4)
    for x in (-3.12, -1.28): K.box(bm, (0.03, 2.1, 0.8), (x, 0, 2.65), 4)
    K.box(bm, (2.3, 2.7, 0.1), (-2.2, 0, 3.35), 5)
    K.cylinder(bm, 0.16, 0.7, (2.6, 0, 3.25), 14, 1); K.cylinder(bm, 0.12, 0.3, (0.4, 0, 3.05), 12, 1)
    K.cylinder(bm, 0.17, 0.16, (3.38, 0, 2.6), 14, 1, axis='X'); K.cylinder(bm, 0.14, 0.04, (3.47, 0, 2.6), 14, 4, axis='X')
    for s in (-1, 1):
        for k in range(2): K.box(bm, (0.5, 0.24, 0.05), (-3.3, s * 1.3, 0.5 + 0.36 * k), 1)
    return ['rust', 'metal_plate', 'steel_painted', 'painted', 'tiles', 'tin']


def handcar(bm):
    """A pump trolley on the rails: a plank deck on four wheels, the walking beam on its frame, a toolbox."""
    wheels(bm, (-0.6, 0.6), 0.25, 1)
    for y in (-0.55, 0.55): K.box(bm, (1.9, 0.1, 0.12), (0, y, 0.6), 0)
    for k in range(7): K.box(bm, (0.26, 1.5, 0.05), (-0.84 + 0.28 * k, 0, 0.69), 0)
    for y in (-0.16, 0.16):
        bar(bm, (-0.34, y, 0.7), (0, y, 1.45), 0.05, 0.05, 1); bar(bm, (0.34, y, 0.7), (0, y, 1.45), 0.05, 0.05, 1)
    bar(bm, (-0.85, 0, 1.32), (0.85, 0, 1.62), 0.07, 0.09, 1)
    for x, z in ((-0.85, 1.32), (0.85, 1.62)): rod(bm, (x, -0.42, z), (x, 0.42, z), 0.022, 1)
    rod(bm, (0.35, 0, 1.52), (0.45, 0, 0.45), 0.02, 1)
    K.box(bm, (0.5, 0.3, 0.24), (-0.6, 0.55, 0.84), 1)
    return ['planks', 'rust']


def signal(bm):
    """A semaphore on a lattice mast, a ladder up its back, a lamp at the arm: the near side is the side it is read from."""
    H = 6.2
    for x in (-0.16, 0.16):
        for y in (-0.16, 0.16): bar(bm, (x, y, 0), (x * 0.7, y * 0.7, H), 0.05, 0.05, 0)
    for k in range(10):
        z = 0.3 + k * 0.58; s = 1 if k % 2 else -1; f = 1 - 0.3 * z / H
        for y in (-0.16, 0.16): bar(bm, (-0.16 * f * s, y * f, z), (0.16 * f * s, y * f, z + 0.5), 0.025, 0.025, 0)
        for x in (-0.16, 0.16): bar(bm, (x * f, -0.16 * f * s, z), (x * f, 0.16 * f * s, z + 0.5), 0.025, 0.025, 0)
    K.box(bm, (0.7, 0.7, 0.3), (0, 0, 0.1), 3)
    for x in (-0.16, 0.16): rod(bm, (x, 0.42, 0.2), (x, 0.3, H - 0.6), 0.018, 0)
    for k in range(18): rod(bm, (-0.16, 0.42 - 0.0068 * k, 0.5 + 0.3 * k), (0.16, 0.42 - 0.0068 * k, 0.5 + 0.3 * k), 0.013, 0)
    v = K.box(bm, (1.25, 0.03, 0.24), (0.72, -0.2, H - 0.55), 1); rot(bm, v, 0, 'Y', (0, 0, H - 0.55))
    v = K.box(bm, (0.14, 0.035, 0.25), (1.1, -0.2, H - 0.55), 2)
    v = K.box(bm, (0.95, 0.03, 0.2), (0.55, -0.2, H - 1.75), 2); rot(bm, v, 38, 'Y', (0, 0, H - 1.75))
    K.box(bm, (0.2, 0.2, 0.3), (-0.24, -0.2, H - 0.55), 0); K.cylinder(bm, 0.08, 0.05, (-0.24, -0.32, H - 0.52), 12, 1, axis='Y')
    K.cylinder(bm, 0.02, 0.5, (0, 0, H + 0.2), 6, 0)
    return ['rust', 'painted', 'tiles', 'concrete']


def buffer_stop(bm):
    """The end of a siding: two raked timbers and a beam across the rails, sleepers stacked behind."""
    for y in (-GAUGE, GAUGE):
        bar(bm, (0.0, y, 0.1), (0.0, y, 1.35), 0.24, 0.24, 0); bar(bm, (1.5, y, 0.1), (0.05, y, 1.2), 0.2, 0.2, 0)
    K.box(bm, (0.26, 2.5, 0.34), (-0.16, 0, 1.12), 0)
    for y in (-0.8, 0.8): K.cylinder(bm, 0.2, 0.06, (-0.34, y, 1.1), 14, 1, axis='X')
    for k in range(3): K.box(bm, (0.24, 2.2, 0.16), (0.7 + 0.28 * k, 0, 0.12), 0)
    return ['planks', 'rust']


# --- the water ---------------------------------------------------------------------------------------------------------
def hull(bm, stations, m_out, m_in, thick=0.05):
    """A planked open hull from stations (x, half beam, keel z, sheer z, flare): outer skin, inner skin, gunwale."""
    def ring(x, b, k, s, f, d):
        return [(x, -(b - d), s - (0 if d == 0 else 0.03)), (x, -(b - d) * f, (k + s) / 2), (x, -(b - d) * 0.35, k + 0.06 + d), (x, 0, k + d),
                (x, (b - d) * 0.35, k + 0.06 + d), (x, (b - d) * f, (k + s) / 2), (x, b - d, s - (0 if d == 0 else 0.03))]
    out = [ring(*st, 0) for st in stations]
    inn = [ring(st[0] * 0.985, st[1], st[2], st[3], st[4], min(thick, st[1] * 0.6)) for st in stations]
    sweep(bm, out, m_out, close=False, caps=False)
    sweep(bm, [list(reversed(r)) for r in inn], m_in, close=False, caps=False)
    for s in (0, -1):
        for a, b, c, d in zip(out, out[1:], inn, inn[1:]):
            q = (a[s], b[s], d[s], c[s]) if s == 0 else (c[s], d[s], b[s], a[s])
            f = bm.faces.new([bm.verts.new(p) for p in q]); f.material_index = m_out


def skiff(bm):
    """An open working boat along x (bow at -x), floating with its waterline at z = 0: thwarts, oars shipped, a crate and
    a net in the bottom."""
    st = [(-2.45, 0.05, 0.12, 0.72, 0.8), (-2.0, 0.42, -0.1, 0.6, 0.85), (-1.2, 0.74, -0.2, 0.5, 0.92), (0, 0.86, -0.24, 0.45, 0.95), (1.2, 0.8, -0.2, 0.47, 0.94), (2.1, 0.62, -0.1, 0.52, 0.94)]
    hull(bm, st, 0, 1)
    K.box(bm, (0.05, 1.2, 0.56), (2.1, 0, 0.22), 0)
    for x in (-1.2, 0.1, 1.4): K.box(bm, (0.26, 1.46, 0.04), (x, 0, 0.24), 1)
    K.box(bm, (3.4, 0.6, 0.03), (0, 0, -0.1), 1)
    for s in (-1, 1):
        rod(bm, (-1.6, s * 0.35, 0.3), (1.7, s * 0.42, 0.34), 0.022, 1)
        v = K.box(bm, (0.6, 0.13, 0.02), (1.9, s * 0.43, 0.34), 1)
    K.box(bm, (0.5, 0.42, 0.34), (0.72, 0.1, 0.08), 1)
    v = K.cylinder(bm, 0.36, 0.2, (-0.55, -0.1, 0.02), 9, 2)
    rod(bm, (-2.3, 0, 0.7), (-2.5, 0, 0.95), 0.03, 3)
    return ['planks', 'wood_floor', 'canvas', 'rust']


def launch(bm):
    """A work boat with a wheelhouse (bow at -x), waterline at z = 0: steel hull, a cabin, a boom, tyres for fenders."""
    st = [(-3.4, 0.08, 0.3, 1.3, 0.75), (-2.7, 0.75, -0.2, 1.1, 0.85), (-1.4, 1.15, -0.45, 0.92, 0.95), (0.4, 1.25, -0.5, 0.84, 0.97), (2.2, 1.2, -0.45, 0.84, 0.97), (3.2, 1.0, -0.3, 0.88, 0.97)]
    hull(bm, st, 0, 1, 0.06)
    K.box(bm, (0.06, 2.0, 1.15), (3.2, 0, 0.3), 0)
    K.box(bm, (5.6, 1.9, 0.05), (0.2, 0, 0.42), 2)
    K.box(bm, (1.7, 1.6, 0.95), (-0.7, 0, 0.9), 0)
    for x in (-1.5, 0.1):
        for y in (-0.74, 0.74): K.box(bm, (0.08, 0.08, 0.8), (x, y, 1.75), 0)
    for y in (-0.76, 0.76): K.box(bm, (1.5, 0.02, 0.6), (-0.7, y, 1.7), 3)
    for x in (-1.52, 0.12): K.box(bm, (0.02, 1.44, 0.6), (x, 0, 1.7), 3)
    K.box(bm, (2.0, 1.9, 0.07), (-0.7, 0, 2.16), 4)
    rod(bm, (0.5, 0, 0.5), (0.5, 0, 3.2), 0.05, 5); rod(bm, (0.5, 0, 1.2), (2.7, 0, 2.6), 0.035, 5); rod(bm, (0.5, 0, 3.15), (2.7, 0, 2.6), 0.012, 5)
    K.cylinder(bm, 0.24, 0.6, (1.7, 0.5, 0.7), 12, 5); K.box(bm, (0.7, 0.6, 0.5), (1.9, -0.45, 0.68), 2)
    for x in (-1.9, -0.2, 1.5):
        for y in (-1.27, 1.27): K.cylinder(bm, 0.24, 0.12, (x, y, 0.5), 12, 5, axis='Y')
    return ['steel_painted', 'rust', 'planks', 'tiles', 'tin', 'rust']


def barge(bm):
    """A river lighter along x, waterline at z = 0: square ends, a hold under canvas, a deck house aft, a sweep."""
    L, W = 9.6, 3.6
    prof = [(-L / 2, 0.55), (-L / 2 + 1.1, -0.55), (L / 2 - 1.1, -0.55), (L / 2, 0.55), (L / 2, 0.95), (-L / 2, 0.95)]
    sweep(bm, [[(x, y, z) for x, z in prof] for y in (-W / 2, W / 2)], 0)
    for y in (-W / 2, W / 2): K.box(bm, (L, 0.12, 0.2), (0, y, 1.0), 1)
    for s in (-1, 1): K.box(bm, (0.14, W, 0.2), (s * L / 2, 0, 1.0), 1)
    n = 6
    pts = [(-1.3 + 2.6 * k / n, 1.05 + 0.8 * math.sin(math.pi * k / n)) for k in range(n + 1)]
    sweep(bm, [[(x, y, z) for y, z in pts + [(1.3, 0.96), (-1.3, 0.96)]] for x in (-3.6, 1.4)], 2)
    for x in (-3.6, -1.9, -0.3, 1.4): K.box(bm, (0.1, 2.8, 0.1), (x, 0, 1.0), 1)
    K.box(bm, (1.9, 2.4, 1.5), (3.2, 0, 1.7), 3); K.box(bm, (2.2, 2.7, 0.08), (3.2, 0, 2.5), 4)
    K.box(bm, (0.7, 0.04, 1.3), (2.9, -1.22, 1.62), 1); K.box(bm, (0.6, 0.04, 0.45), (3.7, -1.22, 1.9), 5)
    K.cylinder(bm, 0.07, 0.8, (3.8, 0.6, 2.85), 10, 6)
    rod(bm, (4.4, 0.0, 1.5), (6.2, 0.3, 0.2), 0.045, 1)
    for x in (-4.3, 4.45):
        for y in (-1.3, 1.3): K.cylinder(bm, 0.09, 0.3, (x, y, 1.1), 10, 6)
    return ['steel_painted', 'planks', 'canvas', 'planks', 'tin', 'tiles', 'rust']


def net_rack(bm):
    """Nets hung to dry between poles, floats along the foot."""
    for x in (-1.5, 0, 1.5):
        rod(bm, (x, -0.3, 0), (x, 0, 2.1), 0.035, 0); rod(bm, (x, 0.5, 0), (x, 0, 1.9), 0.03, 0)
    rod(bm, (-1.7, 0, 2.05), (1.7, 0, 2.05), 0.03, 0)
    n = 12
    for s, reach in ((-1, 0.36), (1, 0.42)):
        a = [bm.verts.new((-1.6 + 3.2 * k / n, 0.02 * s, 2.06 - 0.03 * (k % 2))) for k in range(n + 1)]
        b = [bm.verts.new((-1.6 + 3.2 * k / n, s * (0.16 + 0.05 * math.sin(k * 1.7)), 1.25)) for k in range(n + 1)]
        c = [bm.verts.new((-1.55 + 3.1 * k / n, s * (reach + 0.09 * math.sin(k * 2.3 + s)), 0.42 + 0.12 * math.sin(k * 1.1 + s))) for k in range(n + 1)]
        for u, v in ((a, b), (b, c)):
            for k in range(n):
                for q in ((u[k], u[k + 1], v[k + 1], v[k]),):
                    f = bm.faces.new(q); f.material_index = 1
    for k in range(8): K.cylinder(bm, 0.07, 0.12, (-1.4 + 0.4 * k, -0.46, 0.36 + 0.08 * math.sin(k)), 8, 2, axis='X')
    return ['planks', 'canvas', 'rust']


# --- the Teeth ---------------------------------------------------------------------------------------------------------
def cable_car(bm):
    """A cable car at its dock along x: a cabin with glazed sides on an A hanger, the grip and a length of rope over it."""
    L, W = 3.6, 2.2
    K.box(bm, (L, W, 0.12), (0, 0, 0.36), 1)
    K.box(bm, (L - 0.4, 0.3, 0.2), (0, 0, 0.2), 1)
    for y, s in ((-W / 2, -1), (W / 2, 1)):
        parts = ((-L / 2, -0.55), (0.55, L / 2)) if s < 0 else ((-L / 2, L / 2),)
        for a, b in parts:
            K.box(bm, (b - a, 0.06, 0.8), ((a + b) / 2, y, 0.8), 0); K.box(bm, (b - a - 0.1, 0.02, 0.85), ((a + b) / 2, y, 1.64), 2)
        for x in (-L / 2, -0.55, 0.55, L / 2): K.box(bm, (0.08, 0.09, 1.75), (x, y, 1.28), 0)
        K.box(bm, (L, 0.08, 0.14), (0, y, 2.14), 0)
        K.box(bm, (L, 0.03, 0.1), (0, y + s * 0.04, 1.02), 3)
    K.box(bm, (0.5, 0.05, 1.68), (-0.8, -W / 2 - 0.06, 1.24), 3)          # the door, slid open
    for x in (-L / 2, L / 2):
        K.box(bm, (0.06, W, 0.8), (x, 0, 0.8), 0); K.box(bm, (0.02, W - 0.1, 0.85), (x, 0, 1.64), 2); K.box(bm, (0.08, W, 0.14), (x, 0, 2.14), 0)
    top = arched(W / 2 + 0.06, 2.2, 0.2, 6)
    sweep(bm, [[(x, y, z) for y, z in top + [(-y, 2.14) for y, _ in ()] + [(W / 2 + 0.06, 2.16), (-W / 2 - 0.06, 2.16)]] for x in (-L / 2 - 0.05, L / 2 + 0.05)], 0)
    for x in (-0.9, 0.9): bar(bm, (x, 0, 2.3), (0, 0, 4.2), 0.12, 0.14, 1)
    K.box(bm, (0.5, 0.3, 0.34), (0, 0, 4.3), 1)
    K.box(bm, (1.8, 0.12, 0.2), (0, 0, 4.62), 1)
    for x in (-0.75, -0.25, 0.25, 0.75): K.cylinder(bm, 0.16, 0.08, (x, 0, 4.72), 14, 1, axis='Y')
    rod(bm, (-3.2, 0, 4.96), (3.2, 0, 4.96), 0.045, 1); rod(bm, (-3.2, 0, 4.42), (3.2, 0, 4.42), 0.022, 1)
    for y in (-0.7, 0.7): K.box(bm, (2.8, 0.34, 0.06), (0, y, 0.82), 4)
    return ['painted', 'rust', 'tiles', 'steel_painted', 'planks']


def mine_cage(bm):
    """A mine cage at the bank: a two-deck steel frame with mesh sides, a gate folded back, its rope and safety gear."""
    for x in (-0.95, 0.95):
        for y in (-0.95, 0.95): K.box(bm, (0.1, 0.1, 2.7), (x, y, 1.35), 0)
    for z in (0.06, 2.6):
        for y in (-0.95, 0.95): K.box(bm, (2.0, 0.1, 0.14), (0, y, z), 0)
        for x in (-0.95, 0.95): K.box(bm, (0.1, 1.9, 0.14), (x, 0, z), 0)
    K.box(bm, (1.9, 1.9, 0.05), (0, 0, 0.12), 1)
    K.box(bm, (1.9, 1.9, 0.05), (0, 0, 2.68), 2)
    for k in range(9):
        t = -0.84 + 0.21 * k
        K.box(bm, (0.02, 0.02, 2.4), (-0.95, t, 1.35), 0); K.box(bm, (0.02, 0.02, 2.4), (0.95, t, 1.35), 0); K.box(bm, (0.02, 0.02, 2.4), (t, 0.95, 1.35), 0)
    for z in (0.7, 1.35, 2.0):
        for x in (-0.95, 0.95): K.box(bm, (0.03, 1.9, 0.04), (x, 0, z), 0)
        K.box(bm, (1.9, 0.03, 0.04), (0, 0.95, z), 0)
    for k in range(6): K.box(bm, (0.03, 0.03, 2.2), (-0.92 + 0.07 * k, -1.02 - 0.05 * (k % 2), 1.25), 0)
    for s in (-1, 1): bar(bm, (s * 0.8, 0, 2.7), (0, 0, 3.4), 0.06, 0.06, 0)
    K.box(bm, (0.3, 0.2, 0.24), (0, 0, 3.45), 0); K.cylinder(bm, 0.03, 1.6, (0, 0, 4.3), 8, 0)
    return ['rust', 'metal_plate', 'steel_painted']


def digger(bm):
    """A tunnelling machine left where it stopped: tracks, a low hull, a boom with a ribbed cutting drum at -x."""
    for y in (-0.85, 0.85):
        K.box(bm, (2.8, 0.42, 0.34), (0.4, y, 0.36), 1)
        for x in (-1.0, 1.8): K.cylinder(bm, 0.34, 0.42, (x, y, 0.36), 16, 1, axis='Y')
        for k in range(13): K.box(bm, (0.12, 0.48, 0.05), (-0.95 + 0.225 * k, y, 0.72), 0)
    K.box(bm, (3.0, 1.3, 0.8), (0.6, 0, 0.95), 2); K.box(bm, (1.1, 1.5, 0.35), (1.5, 0, 1.45), 2)
    K.box(bm, (0.9, 0.7, 0.6), (0.3, -0.3, 1.6), 0)
    for s in (-1, 1): bar(bm, (-0.7, s * 0.42, 1.1), (-2.3, s * 0.42, 1.55), 0.2, 0.26, 2)
    K.cylinder(bm, 0.42, 1.7, (-2.5, 0, 1.6), 18, 0, axis='Y')
    for j in range(6):
        for k in range(8):
            a = k * math.pi / 4 + j * 0.35
            v = K.box(bm, (0.12, 0.07, 0.07), (-2.5 + 0.46 * math.cos(a), -0.7 + 0.28 * j, 1.6 + 0.46 * math.sin(a)), 1)
    rod(bm, (0.2, 0.5, 1.3), (-1.7, 0.5, 1.35), 0.05, 1)
    for x in (0.8, 1.2): K.cylinder(bm, 0.07, 0.4, (x, 0.45, 1.8), 10, 1)
    return ['rust', 'metal_plate', 'steel_painted']


def winch(bm):
    """A cable winch on a timber bed: a drum with its rope, flanges, a gear, a motor under a tin cover, a brake lever."""
    for y in (-0.7, 0.7): K.box(bm, (2.3, 0.24, 0.22), (0, y, 0.11), 0)
    for y in (-0.62, 0.62): bar(bm, (-0.75, y, 0.2), (-0.35, y, 0.95), 0.1, 0.1, 1); bar(bm, (0.05, y, 0.2), (-0.35, y, 0.95), 0.1, 0.1, 1)
    K.cylinder(bm, 0.06, 1.7, (-0.35, 0, 0.92), 10, 1, axis='Y'); K.cylinder(bm, 0.34, 1.0, (-0.35, 0, 0.92), 20, 2, axis='Y')
    for k in range(10): K.cylinder(bm, 0.36, 0.05, (-0.35, -0.45 + 0.1 * k, 0.92), 18, 2, axis='Y')
    for y in (-0.53, 0.53): K.cylinder(bm, 0.54, 0.05, (-0.35, y, 0.92), 24, 1, axis='Y')
    K.cylinder(bm, 0.48, 0.09, (-0.35, 0.8, 0.92), 24, 1, axis='Y'); K.cylinder(bm, 0.16, 0.12, (0.28, 0.8, 0.8), 14, 1, axis='Y')
    K.box(bm, (0.85, 0.8, 0.6), (0.62, 0.1, 0.55), 3); K.box(bm, (1.0, 0.95, 0.06), (0.62, 0.1, 0.9), 4)
    rod(bm, (0.2, -0.75, 0.2), (0.35, -0.75, 1.3), 0.025, 1)
    rod(bm, (-0.6, -0.2, 1.2), (-1.9, -0.2, 1.7), 0.018, 1)
    return ['planks', 'rust', 'metal_plate', 'steel_painted', 'tin']


# --- the Wet -----------------------------------------------------------------------------------------------------------
def saw_bench(bm):
    """A sawmill's bench along x: a carriage on rails with a log on it, a blade standing through the table, belts to a shaft."""
    for y in (-0.55, 0.55):
        K.box(bm, (5.4, 0.14, 0.14), (0, y, 0.72), 0)
        for x in (-2.5, -0.85, 0.85, 2.5): K.box(bm, (0.14, 0.14, 0.7), (x, y, 0.35), 0)
    for x in (-2.5, 0, 2.5): K.box(bm, (0.12, 1.2, 0.12), (x, 0, 0.5), 0)
    K.box(bm, (3.0, 1.0, 0.06), (-1.0, 0, 0.84), 1)
    v = K.cylinder(bm, 0.27, 3.4, (-1.3, 0.12, 1.14), 14, 0, axis='X')
    K.box(bm, (3.4, 0.03, 0.36), (-1.3, -0.17, 1.12), 1)                  # the face just cut
    K.cylinder(bm, 0.62, 0.02, (0.75, -0.2, 0.98), 30, 3, axis='Y')
    for k in range(30):
        a = k * math.pi / 15
        v = K.box(bm, (0.07, 0.02, 0.05), (0.75 + 0.63 * math.cos(a), -0.2, 0.98 + 0.63 * math.sin(a)), 3)
    K.cylinder(bm, 0.04, 1.8, (0.75, 0.5, 0.98), 10, 2, axis='Y'); K.cylinder(bm, 0.24, 0.16, (0.75, 1.3, 0.98), 16, 2, axis='Y')
    K.cylinder(bm, 0.34, 0.16, (2.2, 1.3, 0.5), 18, 2, axis='Y')
    for z0, z1 in ((1.22, 0.84), (0.74, 0.16)): bar(bm, (0.75, 1.3, z0), (2.2, 1.3, z1), 0.14, 0.02, 4)
    for k in range(4): K.box(bm, (2.2, 0.3, 0.05), (2.0, -1.25 + 0.03 * k, 0.05 + 0.06 * k), 1)
    v = K.cylinder(bm, 0.7, 0.3, (0.9, -0.95, 0.12), 12, 1)
    return ['planks', 'wood_floor', 'rust', 'metal_plate', 'canvas']


def logs(bm):
    """Three felled trunks lying along x, one on two, chocked."""
    for x, y, z, r, L, t in ((0.05, -0.28, 0.27, 0.27, 3.8, 1.5), (-0.1, 0.3, 0.25, 0.25, 3.6, -2), (0.0, 0.02, 0.7, 0.24, 3.7, 1)):
        for part, (a, b, rr) in enumerate(((-0.5, -0.16, 1.0), (-0.16, 0.18, 0.95), (0.18, 0.5, 0.9))):
            v = K.cylinder(bm, r * rr, L * (b - a), (L * (a + b) / 2, 0, 0), 11, 0, axis='X'); rot(bm, v, t, 'Z'); move(bm, v, (x, y, z))
        for s, rr in ((-1, 1.0), (1, 0.9)):
            v = K.cylinder(bm, r * rr * 0.93, 0.02, (s * L / 2, 0, 0), 11, 1, axis='X'); rot(bm, v, t, 'Z'); move(bm, v, (x, y, z))
    for x in (-1.0, 1.1):
        for y in (-0.6, 0.6): K.box(bm, (0.16, 0.14, 0.14), (x, y, 0.07), 1)
    return ['bark_pine', 'planks']


# --- the Ashlands and the machines ---------------------------------------------------------------------------------------
def solar_rack(bm):
    """Two metres of a solar field's row along x, tilted to the south (-y): dark glass in frames, a clamp rail, one post."""
    tilt = 28
    vs = []
    for k in range(2):
        x = -0.5 + k * 1.0
        vs += K.box(bm, (0.96, 1.62, 0.035), (x, 0, 0), 0)
        for xx in (x - 0.47, x, x + 0.47): vs += K.box(bm, (0.03, 1.64, 0.05), (xx, 0, 0.005), 1)
        for y in (-0.81, -0.27, 0.27, 0.81): vs += K.box(bm, (0.96, 0.03, 0.05), (x, y, 0.005), 1)
    for y in (-0.5, 0.5): vs += K.box(bm, (2.02, 0.06, 0.08), (0, y, -0.07), 2)
    rot(bm, vs, tilt, 'X'); move(bm, vs, (0, 0, 1.15))
    bar(bm, (0, 0.16, 0), (0, 0.1, 1.12), 0.09, 0.09, 2); bar(bm, (0, -0.6, 0.72), (0, 0.12, 0.7), 0.05, 0.05, 2)
    K.box(bm, (0.36, 0.36, 0.12), (0, 0.16, 0.04), 3)
    return ['glass', 'steel_painted', 'rust', 'concrete']


def hound(bm):
    """A border machine at rest: a plated body on four folded legs, its head low between them, a sensor bar gone dark.
    Head at -x."""
    st = [(-0.62, 0.16, 0.62, 0.2), (-0.35, 0.25, 0.7, 0.27), (0.1, 0.27, 0.72, 0.28), (0.45, 0.22, 0.68, 0.24), (0.66, 0.12, 0.62, 0.15)]
    sweep(bm, [[(x, b * math.cos(a), z + h * math.sin(a) * 0.8) for a in [math.pi / 8 + k * math.pi / 4 for k in range(8)]] for x, b, z, h in st], 0)
    for x in (-0.3, 0.02, 0.32): K.box(bm, (0.26, 0.4, 0.05), (x, 0, 0.93), 1)
    K.box(bm, (0.44, 0.2, 0.08), (0.05, 0, 1.0), 2)
    bar(bm, (-0.58, 0, 0.66), (-0.86, 0, 0.42), 0.13, 0.13, 2)
    v = K.box(bm, (0.36, 0.2, 0.16), (-1.0, 0, 0.36), 0); rot(bm, v, 18, 'Y', (-1.0, 0, 0.36))
    K.box(bm, (0.03, 0.17, 0.035), (-1.19, 0, 0.33), 3); K.box(bm, (0.2, 0.14, 0.05), (-1.02, 0, 0.22), 2)
    for x, d in ((-0.42, 1), (0.46, 1)):
        for s in (-1, 1):
            y = s * 0.31
            K.cylinder(bm, 0.1, 0.12, (x, y, 0.62), 12, 2, axis='Y')
            bar(bm, (x, y + s * 0.04, 0.62), (x + 0.34 * d, y + s * 0.08, 0.4), 0.1, 0.12, 0)
            K.cylinder(bm, 0.065, 0.12, (x + 0.34 * d, y + s * 0.08, 0.4), 10, 2, axis='Y')
            bar(bm, (x + 0.34 * d, y + s * 0.08, 0.4), (x - 0.12 * d, y + s * 0.1, 0.1), 0.06, 0.08, 2)
            K.box(bm, (0.2, 0.12, 0.06), (x - 0.16 * d, y + s * 0.1, 0.04), 1)
    for y in (-0.08, 0.08): rod(bm, (0.6, y, 0.78), (0.86, y * 0.6, 0.92), 0.015, 2)
    return ['steel_painted', 'metal_plate', 'rust', 'tiles']


def server_rack(bm):
    """Two old machine racks side by side, facing -y: slotted fronts, a door ajar, cable loops over the top."""
    for x in (-0.48, 0.48):
        K.box(bm, (0.92, 0.9, 2.1), (x, 0.05, 1.1), 0)
        K.box(bm, (0.8, 0.04, 1.96), (x, -0.41, 1.1), 1)
        for k in range(13):
            K.box(bm, (0.74, 0.04, 0.1), (x, -0.44, 0.24 + 0.145 * k), 2 if (k * 7 + int(x > 0) * 3) % 5 else 1)
            for j in range(3): K.box(bm, (0.03, 0.02, 0.03), (x - 0.3 + 0.08 * j, -0.47, 0.24 + 0.145 * k), 3)
    v = K.box(bm, (0.86, 0.03, 1.98), (0.92 - 0.43, -0.5, 1.1), 0); rot(bm, v, -72, 'Z', (0.93, -0.5, 0))
    for k in range(4): rod(bm, (-0.7 + 0.45 * k, 0.2, 2.15), (-0.7 + 0.45 * k + 0.2, 0.42, 2.62), 0.03, 4)
    K.box(bm, (2.1, 0.34, 0.08), (0, 0.42, 2.62), 4)
    return ['steel_painted', 'metal_plate', 'steel', 'tiles', 'rust']


def kite(bm):
    """A flying machine's wing on a trolley: a cloth delta over spars, its frame, a motor and a wooden screw behind."""
    n = 8
    for s in (-1, 1):
        a = [(-1.5 + 1.9 * k / n, s * 2.4 * k / n, 1.5 - 0.02 * k) for k in range(n + 1)]
        b = [(0.95 + 0.12 * math.sin(k * math.pi / 2), s * 2.4 * k / n, 1.42 - 0.02 * k + 0.05 * (k % 2)) for k in range(n + 1)]
        va = [bm.verts.new(p) for p in a]; vb = [bm.verts.new(p) for p in b]; vm = [bm.verts.new(((p[0] + q[0]) / 2, p[1], p[2] + 0.12 - 0.05 * (k % 2))) for k, (p, q) in enumerate(zip(a, b))]
        for u, v in ((va, vm), (vm, vb)):
            for k in range(n):
                f = bm.faces.new((u[k], u[k + 1], v[k + 1], v[k])); f.material_index = 0
        rod(bm, a[0], a[-1], 0.03, 1)
    rod(bm, (-1.5, 0, 1.48), (1.2, 0, 1.42), 0.03, 1); rod(bm, (0.1, -1.2, 1.44), (0.1, 1.2, 1.44), 0.025, 1)
    for s in (-1, 1): rod(bm, (0.1, 0, 1.44), (-0.1, s * 0.35, 0.62), 0.02, 1)
    rod(bm, (-0.1, -0.35, 0.62), (-0.1, 0.35, 0.62), 0.02, 1)
    K.box(bm, (0.42, 0.3, 0.3), (0.85, 0, 1.18), 2); v = K.box(bm, (0.05, 1.3, 0.12), (1.12, 0, 1.18), 3); rot(bm, v, 25, 'X', (1.12, 0, 1.18))
    for y in (-0.5, 0.5): K.box(bm, (1.9, 0.08, 0.08), (0.1, y, 0.42), 2)
    for x in (-0.7, 0.9):
        K.box(bm, (0.08, 1.1, 0.08), (x, 0, 0.42), 2)
        for y in (-0.56, 0.56): K.cylinder(bm, 0.18, 0.07, (x, y, 0.18), 14, 2, axis='Y')
        for y in (-0.4, 0.4): bar(bm, (x, y, 0.44), (x * 0.4 + 0.1, 0, 1.4), 0.04, 0.04, 3)
    return ['canvas', 'steel', 'rust', 'planks']


def lift_rail(bm):
    """A dead escalator of a mall along x, climbing towards +x: steps, balustrades with a rubber rail, a truss under it."""
    run, rise = 4.6, 2.6
    for k in range(13):
        K.box(bm, (0.4, 1.0, 0.2), (-run / 2 + 0.2 + k * run / 13, 0, 0.1 + k * rise / 13), 0)
    for y in (-0.62, 0.62):
        bar(bm, (-run / 2 - 0.2, y, 0.45), (run / 2 + 0.2, y, 0.45 + rise * 1.02), 0.06, 0.8, 1)
        bar(bm, (-run / 2 - 0.3, y, 0.92), (run / 2 + 0.3, y, 0.94 + rise * 1.04), 0.12, 0.07, 2)
    bar(bm, (-run / 2 + 0.3, 0, -0.02), (run / 2, 0, rise - 0.25), 1.2, 0.16, 2)
    for x in (run / 2 - 0.2,):
        for y in (-0.5, 0.5): K.box(bm, (0.12, 0.12, rise - 0.2), (x, y, (rise - 0.2) / 2), 2)
    return ['metal_plate', 'steel_painted', 'rust']


def balloon(bm):
    """An observer's perch: a gimballed glass on a short mast with a guy each way and a box of batteries at its foot."""
    rod(bm, (0, 0, 0), (0, 0, 3.2), 0.05, 0, 10)
    for a in range(3):
        c, s = math.cos(a * 2.094), math.sin(a * 2.094)
        rod(bm, (0, 0, 2.6), (1.3 * c, 1.3 * s, 0.02), 0.012, 0); K.box(bm, (0.2, 0.2, 0.1), (1.3 * c, 1.3 * s, 0.05), 1)
    K.cylinder(bm, 0.2, 0.08, (0, 0, 3.25), 14, 2); K.box(bm, (0.5, 0.3, 0.34), (-0.05, 0, 3.5), 2)
    K.cylinder(bm, 0.12, 0.2, (-0.38, 0, 3.5), 14, 3, axis='X')
    K.box(bm, (0.7, 0.45, 0.4), (0.45, 0.3, 0.2), 2)
    return ['rust', 'concrete', 'steel_painted', 'tiles']


def tack_rail(bm):
    """A hitching rail in use: saddles over the bar, a trough of water, a hay net and a bucket."""
    for x in (-1.1, 1.1): K.cylinder(bm, 0.07, 1.15, (x, 0, 0.55), 9, 0)
    rod(bm, (-1.3, 0, 1.05), (1.3, 0, 1.05), 0.055, 0, 9)
    for x in (-0.55, 0.45):
        n = 8
        pts = [(math.cos(math.pi * k / n) * 0.34, 1.09 + 0.16 * math.sin(math.pi * k / n) - (0.26 if k in (0, n) else 0)) for k in range(n + 1)]
        low = [(y * 0.86, z - 0.05) for y, z in reversed(pts)]
        sweep(bm, [[(x - 0.27, y, z + 0.07) for y, z in pts + low], [(x, y, z) for y, z in pts + low], [(x + 0.27, y, z + 0.05) for y, z in pts + low]], 1)
        for s in (-1, 1): bar(bm, (x, s * 0.33, 0.95), (x + 0.02, s * 0.36, 0.5), 0.05, 0.015, 1); K.box(bm, (0.12, 0.08, 0.03), (x + 0.02, s * 0.36, 0.49), 2)
    K.box(bm, (1.5, 0.5, 0.06), (0, 0.85, 0.2), 0)
    for y in (0.6, 1.1): K.box(bm, (1.5, 0.06, 0.4), (0, y, 0.36), 0)
    for x in (-0.75, 0.75): K.box(bm, (0.06, 0.5, 0.4), (x, 0.85, 0.36), 0)
    K.box(bm, (1.4, 0.44, 0.02), (0, 0.85, 0.46), 3)
    v = K.cylinder(bm, 0.24, 0.5, (1.22, 0.05, 0.72), 9, 4); K.cylinder(bm, 0.16, 0.28, (-1.3, 0.5, 0.14), 12, 2)
    return ['planks', 'canvas', 'rust', 'tiles', 'burlap']


def crane(bm):
    """A quay crane: a portal on four legs, a cab, a lattice jib out over the water (-y), its rope and hook."""
    H = 5.2
    for x in (-1.6, 1.6):
        for y in (-1.6, 1.6): bar(bm, (x, y, 0), (x * 0.7, y * 0.7, H), 0.22, 0.22, 0); K.box(bm, (0.5, 0.7, 0.3), (x, y, 0.1), 1)
        bar(bm, (x, -1.6, 0.4), (x * 0.75, 1.3, 4.2), 0.09, 0.09, 0)
    for y in (-1.45, 1.45): K.box(bm, (3.1, 0.16, 0.2), (0, y, 2.4), 0)
    K.box(bm, (2.8, 2.8, 0.24), (0, 0, H), 0); K.cylinder(bm, 0.9, 0.3, (0, 0, H + 0.25), 18, 1)
    K.box(bm, (1.9, 2.6, 1.5), (0, 0.5, H + 1.15), 0); K.box(bm, (2.1, 2.8, 0.1), (0, 0.5, H + 1.95), 2)
    K.box(bm, (1.7, 0.03, 0.7), (0, -0.82, H + 1.35), 3); K.box(bm, (1.6, 0.8, 0.9), (0, 1.9, H + 0.8), 1)
    a, b = Vector((0, -0.7, H + 0.9)), Vector((0, -7.4, H + 5.2))
    for x in (-0.4, 0.4):
        for z in (0, 0.6): bar(bm, a + Vector((x, 0, z)), b + Vector((x * 0.4, 0, z * 0.3)), 0.08, 0.08, 0)
    for k in range(9):
        t0, t1 = k / 9, (k + 1) / 9
        for x in (-0.4, 0.4):
            f0, f1 = 1 - 0.6 * t0, 1 - 0.6 * t1
            p, q = a.lerp(b, t0), a.lerp(b, t1)
            bar(bm, p + Vector((x * f0, 0, 0)), q + Vector((x * f1, 0, 0.6 * (1 - 0.7 * t1))), 0.04, 0.04, 0)
    rod(bm, (0, 1.2, H + 3.2), b + Vector((0, 0, 0.2)), 0.02, 1); bar(bm, (0, 0.6, H + 1.9), (0, 1.2, H + 3.2), 0.12, 0.12, 0)
    rod(bm, b, (0, -7.4, 3.6), 0.02, 1); K.box(bm, (0.24, 0.2, 0.4), (0, -7.4, 3.5), 1); rod(bm, (0, -7.4, 3.3), (0.12, -7.4, 3.05), 0.04, 1)
    for k in range(14): rod(bm, (-1.35, 1.62 - 0.028 * k, 0.4 + 0.33 * k), (-1.0, 1.62 - 0.028 * k, 0.4 + 0.33 * k), 0.016, 1)
    return ['steel_painted', 'rust', 'tin', 'tiles']


def tram(bm):
    """A street tram along x, laid up: a panelled body with tall windows, rounded ends, a pole on the roof."""
    L, W = 7.6, 2.2
    wheels(bm, (-2.3, -1.3, 1.3, 2.3), 0.3, 1)
    K.box(bm, (L - 0.6, 1.9, 0.24), (0, 0, 0.62), 1)
    def out(inset, z): return [(-L / 2 + 0.5, -W / 2 + inset, z), (L / 2 - 0.5, -W / 2 + inset, z), (L / 2 - inset, -W / 4, z), (L / 2 - inset, W / 4, z), (L / 2 - 0.5, W / 2 - inset, z), (-L / 2 + 0.5, W / 2 - inset, z), (-L / 2 + inset, W / 4, z), (-L / 2 + inset, -W / 4, z)]
    sweep(bm, [out(0.0, 0.7), out(0.0, 1.5)], 0); sweep(bm, [out(0.06, 1.5), out(0.06, 2.45)], 2); sweep(bm, [out(0.0, 2.45), out(0.0, 2.7), out(0.5, 2.95)], 0)
    for k in range(8):
        x = -L / 2 + 0.55 + k * (L - 1.1) / 7
        for y in (-W / 2, W / 2): K.box(bm, (0.1, 0.05, 1.0), (x, y, 1.98), 0)
    for x in (-2.6, 2.6): K.box(bm, (0.9, 0.05, 1.9), (x, -W / 2 - 0.02, 1.55), 3); K.box(bm, (1.0, 0.3, 0.05), (x, -W / 2 - 0.16, 0.5), 1)
    K.box(bm, (L - 1.0, 0.04, 0.1), (0, -W / 2 - 0.01, 1.42), 3)
    for s in (-1, 1): K.cylinder(bm, 0.11, 0.06, (s * (L / 2 + 0.02), 0, 1.1), 12, 2, axis='X'); K.box(bm, (0.14, 0.9, 0.12), (s * (L / 2 + 0.1), 0, 0.66), 1)
    K.box(bm, (0.8, 0.8, 0.1), (0, 0, 3.0), 1)
    for y in (-0.3, 0.3): bar(bm, (0, y, 3.02), (0.8, y, 3.45), 0.04, 0.04, 1); bar(bm, (0.8, y, 3.45), (0, y, 3.95), 0.04, 0.04, 1)
    K.box(bm, (0.08, 1.3, 0.05), (0, 0, 3.97), 1)
    return ['steel_painted', 'rust', 'tiles', 'metal_plate']


def lift(bm):
    """A lift's landing: a panelled frame with two steel leaves a hand open, the car lit behind them, a dial over it, a
    call plate beside it."""
    for x in (-0.95, 0.95): K.box(bm, (0.3, 0.7, 2.6), (x, 0.1, 1.3), 0)
    K.box(bm, (2.2, 0.7, 0.4), (0, 0.1, 2.75), 0); K.box(bm, (2.3, 0.8, 0.06), (0, 0.1, 2.98), 1)
    K.box(bm, (1.6, 0.1, 2.5), (0, 0.4, 1.3), 1); K.box(bm, (1.6, 0.7, 0.05), (0, 0.1, 0.025), 1)
    for x in (-0.46, 0.46):
        K.box(bm, (0.68, 0.05, 2.45), (x, -0.08, 1.28), 2)
        for z in (0.7, 1.8): K.box(bm, (0.5, 0.02, 0.8), (x, -0.11, z), 1)
    K.cylinder(bm, 0.17, 0.05, (0, -0.28, 2.75), 20, 1, axis='Y'); v = K.box(bm, (0.13, 0.02, 0.02), (0.05, -0.32, 2.77), 2); rot(bm, v, -35, 'Y', (0, 0, 2.75))
    K.box(bm, (0.12, 0.03, 0.24), (0.96, -0.26, 1.2), 2)
    for z in (1.16, 1.24): K.cylinder(bm, 0.022, 0.03, (0.96, -0.28, z), 10, 1, axis='Y')
    return ['painted', 'metal_plate', 'steel']


SM = {'smooth': True, 'split_angle': 35}
PIECES = {
    'railcar': (railcar, SM), 'stock_car': (stock_car, {}), 'engine': (engine, SM), 'handcar': (handcar, SM), 'signal': (signal, {}), 'buffer_stop': (buffer_stop, SM),
    'skiff': (skiff, SM), 'launch': (launch, SM), 'barge': (barge, SM), 'net_rack': (net_rack, SM),
    'cable_car': (cable_car, SM), 'mine_cage': (mine_cage, {}), 'digger': (digger, SM), 'winch': (winch, SM),
    'saw_bench': (saw_bench, SM), 'logs': (logs, SM),
    'solar_rack': (solar_rack, {}), 'hound': (hound, SM), 'server_rack': (server_rack, {}), 'kite': (kite, SM), 'escalator': (lift_rail, {}), 'perch': (balloon, SM),
    'tack_rail': (tack_rail, SM), 'crane': (crane, SM), 'tram': (tram, SM), 'lift': (lift, SM),
}
os.makedirs(OUT, exist_ok=True)
for name, (fn, kw) in PIECES.items(): piece(name, fn, **kw)
print('SIZES', json.dumps(SIZES))
print('regions kit:', len(PIECES), 'pieces ->', OUT)
