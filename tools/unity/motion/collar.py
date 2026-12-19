"""The shoulder girdle's calibration per source (B68; main's ruling 2026-12-19: Lever 0, then C). Three steps, one flag each
(environment, default on; the control sets all three to 0 and the converters then write what they wrote before):

  SF_COLLAR_L0      CMU only. Unity's avatar setup turns a clip T-pose's clavicle that lies more than ~20 deg off the lateral
                    back to ~18-19 deg (measured on every CMU clip: its meta T-pose against the FBX bind), and since the AMC's
                    clavicle never moves, that turn played as a constant Shoulder raise in every frame (up to +16/+22 deg).
                    Fix at the source: each clavicle's ASF direction turned toward the lateral (horizontal, from the hip
                    joints) by max(0, angle - 15 deg), the minimal rotation (parse_asf). ASF frames are world-aligned, so the
                    humerus keeps its world rotation in every frame and in the default pose; only its offset moves. 15 deg
                    keeps >= 2.9 deg below the lowest clamped result seen (17.9 in this measure).
  SF_COLLAR_ANCHOR  Every source. The target's standing collar is the Rocketbox mesh's own (its bind: joint line -12.8 men /
                    -13.4 women Down-Up, -0.7 / -2.6 Front-Back, against the level T-pose that is Unity's muscle zero; it sits
                    on real standing: ANSUR II acromion over the jugular notch z -1.5 / -0.7; skin line men 5.1-6.2 against
                    Ludewig et al. 2009's 5.9). Each source names its own standing from its own data (collar_anchor.json,
                    collar_anchor.py): per key and side the Shoulder is turned about its joint so the line changes by R - S
                    (Down-Up and Front-Back), the UpperArm's world rotation kept (the arm's direction as captured).
                    CMU has no girdle channel: S = 0 after L0, so its offset is R.
  SF_COLLAR_RHYTHM  CMU only (no girdle motion of its own): the clavicle follows the humerus by bone-pin data, Ludewig et al.
                    2009 (J Bone Joint Surg Am 91(2):378-389, PMC2657311): elevation 11 -> 17 deg over humerothoracic
                    elevation 15 -> 120 deg, the within-trial slope: g = 6/105 * max(0, HT - 15), the line raised by g in
                    its vertical plane about the Shoulder joint, the UpperArm's world rotation kept. Set, not added: CMU's
                    standing line is the bind's own plus R (no girdle channel; S = 0), so each key's line is put at that
                    standing line + g(HT) from its own HT, with no state carried in the rows (combat_v4: after the
                    mirror, inside Rig.put_palm after the arm's solve, and once more after the ops). B68's first build
                    carried the applied g in each row; op_reload and op_hands_up(enter) play the stance back and forth
                    with the same row objects, and the in-place update left those keys at another key's g (surrender_enter
                    up to 3.65 deg under the rule, reload_bolt_u_built 0.63); replaced by this form before delivery.
ACCAD and 100STYLE keep their own girdle motion above the anchor (captured timing and direction; its skin-marker magnitude,
about 2x bone, is a known limitation, not rescaled).

The measure (validated against Unity's own Shoulder muscle within 0.5 deg on 15 clips x 2 sides): the joint line Shoulder
head -> UpperArm head in the chest frame: world-aligned at the bind (up; left from the thighs; forward toward the toes),
carried by UpperChest's turn from its bind; elevation asin(up), forward atan2(fwd, |lateral|)."""
import json, math, os
from mathutils import Matrix, Quaternion, Vector

L0 = os.environ.get('SF_COLLAR_L0', '1') != '0'
ANCHOR = os.environ.get('SF_COLLAR_ANCHOR', '1') != '0'
RHYTHM = os.environ.get('SF_COLLAR_RHYTHM', '1') != '0'
ANY = L0 or ANCHOR or RHYTHM
L0_LIMIT_DEG = 15.0
R_TARGET = {'m': (-12.8, -0.7), 'f': (-13.4, -2.6)}
R_TARGET['both'] = R_TARGET['u'] = (-13.1, -1.65)
RHYTHM_K, RHYTHM_HT0 = 6.0 / 105.0, 15.0
ANCHOR_HT_MAX = 25.0
ANCHOR_JSON = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'collar_anchor.json')
UP = Vector((0.0, 0.0, 1.0))
SIDES = ('Left', 'Right')
L0_RECORD = None      # set by l0_bones for the CMU skeleton last read (cmu2fbx.parse_asf); the exporters write it


def l0_bones(bones):
    """CMU ASF bones (cmu2fbx.parse_asf): each clavicle's direction within L0_LIMIT_DEG of the lateral. Returns {L, R} deg."""
    global L0_RECORD
    L0_RECORD = None
    if not L0 or 'lclavicle' not in bones or 'rclavicle' not in bones: return None
    pos = {}

    def walk(n, head):
        b = bones[n]; tail = head + b['direction'] * b['length']; pos[n] = (head, tail)
        for c in b['children']: walk(c, tail)
    walk('root', Vector((0.0, 0.0, 0.0)))
    up = Vector((0.0, 1.0, 0.0))                          # ASF: Y up
    left = pos['lfemur'][0] - pos['rfemur'][0]; left = (left - up * left.dot(up)).normalized()
    rec = {}
    for s, n in (('L', 'lclavicle'), ('R', 'rclavicle')):
        b = bones[n]; d = b['direction'].normalized(); lat = left if s == 'L' else -left
        ang = math.degrees(d.angle(lat)); turn = max(0.0, ang - L0_LIMIT_DEG)
        if turn > 0.0:
            b['direction'] = (Quaternion(d.cross(lat).normalized(), math.radians(turn)) @ d).normalized()
        rec[s] = {'before_deg': round(ang, 3), 'turned_deg': round(turn, 3)}
    L0_RECORD = rec
    return rec


# ------------------------------------------------------------------------------------------------ the measure on a posed rig
class Bind:
    """The chest frame at the bind (Blender world) and UpperChest's bind rotation, from an armature's rest."""
    def __init__(self, arm):
        M = arm.matrix_world; B = arm.data.bones
        h = lambda n: M @ B[n].head_local
        left = h('LeftUpperLeg') - h('RightUpperLeg'); left = (left - UP * left.dot(UP)).normalized()
        fw = UP.cross(left)
        if 'LeftToes' in B and 'RightToes' in B and fw.dot(0.5 * (h('LeftToes') + h('RightToes')) - h('Hips')) < 0: fw = -fw
        self.left, self.up, self.fw = left, UP.copy(), fw
        self.uc = (M @ B['UpperChest'].matrix_local).to_quaternion()
        self.rest = {s: rest_line(arm, s, self) for s in SIDES}     # the line at the bind (the clip avatar's T-pose)


def axes(rig, bind):
    rel = rig.wrot('UpperChest') @ bind.uc.inverted()
    return rel @ bind.left, rel @ bind.up, rel @ bind.fw


def line(rig, side, ax):
    v = rig.head(side + 'UpperArm') - rig.head(side + 'Shoulder'); n = max(v.length, 1e-9)
    l, u, f = v.dot(ax[0]) / n, v.dot(ax[1]) / n, v.dot(ax[2]) / n
    return math.degrees(math.asin(max(-1.0, min(1.0, u)))), math.degrees(math.atan2(f, abs(l)))


def rest_line(arm, side, bind):
    """The line at the armature's rest (the bind, which t_pose_key keeps for the arms: the clip avatar's T-pose)."""
    M = arm.matrix_world; B = arm.data.bones
    v = (M @ B[side + 'UpperArm'].head_local) - (M @ B[side + 'Shoulder'].head_local); n = max(v.length, 1e-9)
    l, u, f = v.dot(bind.left) / n, v.dot(bind.up) / n, v.dot(bind.fw) / n
    return math.degrees(math.asin(max(-1.0, min(1.0, u)))), math.degrees(math.atan2(f, abs(l)))


def ht(rig, side, ax):
    a = (rig.head(side + 'LowerArm') - rig.head(side + 'UpperArm')).normalized()
    return math.degrees(math.acos(max(-1.0, min(1.0, -a.dot(ax[1])))))


def set_line(rig, side, ax, E, F):
    """The Shoulder turned about its joint (minimal rotation) so its line reads (E, F); the UpperArm's world rotation kept."""
    E, F = math.radians(E), math.radians(F)
    lat = ax[0] if side == 'Left' else -ax[0]
    t = lat * (math.cos(E) * math.cos(F)) + ax[1] * math.sin(E) + ax[2] * (math.cos(E) * math.sin(F))
    v = rig.head(side + 'UpperArm') - rig.head(side + 'Shoulder')
    q = v.normalized().rotation_difference(t.normalized())
    Rua = rig.wrot(side + 'UpperArm')
    rig.turn(side + 'Shoulder', q, rig.head(side + 'Shoulder'))
    rig.set_wrot(side + 'UpperArm', Rua)


# ----------------------------------------------------------------------------------------------------------- the anchor
_TABLE = None


def table():
    global _TABLE
    if _TABLE is None: _TABLE = json.load(open(ANCHOR_JSON))
    return _TABLE


def plan(db, src, clip_set, mirrored):
    """What the clip gets: the source, its subject, R, S and the offset per clip side (a mirrored clip's left is the take's
    right). db: 'cmu' | 'accad' | 'style'; src: the take's name; clip_set: 'm' | 'f' | 'both' | 'u'."""
    if not ANY: return None
    R = R_TARGET.get(clip_set, R_TARGET['both'])
    p = {'db': db, 'set': clip_set, 'R': list(R), 'mirrored': bool(mirrored), 'flags': {'L0': L0, 'anchor': ANCHOR, 'rhythm': RHYTHM}}
    if db == 'cmu':
        p.update(subject='CMU ' + src.split('_')[0], take=None, S={'Left': [0.0, 0.0], 'Right': [0.0, 0.0]},
                 note='no girdle channel: S = 0 after L0')
        p['l0'] = L0_RECORD
        p['rhythm'] = {'k_deg_per_deg': round(RHYTHM_K, 6), 'ht0_deg': RHYTHM_HT0, 'source': 'Ludewig et al. 2009, JBJS Am 91(2):378-389'} if RHYTHM else None
    else:
        subj = '100STYLE' if db == 'style' else src.split('_')[0]
        a = table()['anchors'][subj]
        p.update(subject=subj, take=a['take'], S={s: a['S'][s] for s in SIDES})
    off = {}
    for s in SIDES:
        S = p['S'][s if not mirrored else ('Right' if s == 'Left' else 'Left')]
        off[s] = [round(R[0] - S[0], 3), round(R[1] - S[1], 3)]
    p['offset'] = off
    p['anchor_applied'] = ANCHOR
    return p


def anchor_pose(rig, bind, p):
    """One posed key: each side's line moved by its offset."""
    ax = axes(rig, bind)
    for s in SIDES:
        E, F = line(rig, s, ax)
        set_line(rig, s, ax, E + p['offset'][s][0], F + p['offset'][s][1])


def standing(bind, p):
    """CMU's standing line per side (no girdle channel: the take's line is the bind's in every key, S = 0): the bind's rest
    line, plus R when the anchor is on."""
    return {s: (bind.rest[s][0] + (p['offset'][s][0] if ANCHOR else 0.0), bind.rest[s][1] + (p['offset'][s][1] if ANCHOR else 0.0))
            for s in SIDES}


def follow(rig, bind, stand, ax=None, sides=SIDES):
    """The rhythm on one posed key (CMU): each side's line set to its standing line raised by g = K * max(0, HT - 15) from
    this key's own HT; nothing is read from or written to the rows. Returns the hand's shift per side (m), which a caller
    that keeps the hand on a target re-solves, and g per side (deg)."""
    ax = ax or axes(rig, bind)
    moved = {'Left': 0.0, 'Right': 0.0}; gs = {}
    for s in sides:
        g = RHYTHM_K * max(0.0, ht(rig, s, ax) - RHYTHM_HT0); gs[s] = g
        h0 = rig.head(s + 'Hand')
        set_line(rig, s, ax, stand[s][0] + g, stand[s][1])
        moved[s] = (rig.head(s + 'Hand') - h0).length
    return moved, gs


class FrameRig:
    """A rig over an imported armature's action, frame by frame (the everyday converters): head, wrot, turn, set_wrot."""
    def __init__(self, arm):
        import bpy
        self.bpy = bpy; self.arm = arm; self.M = arm.matrix_world.copy(); self.Mi = self.M.inverted(); self.pb = arm.pose.bones

    def update(self): self.bpy.context.view_layer.update()
    def head(self, n): return self.M @ self.pb[n].head
    def wrot(self, n): return (self.M @ self.pb[n].matrix).to_quaternion()

    def turn(self, n, q, pivot):
        pb = self.pb[n]; W = self.M @ pb.matrix
        pb.matrix = self.Mi @ (Matrix.Translation(pivot) @ q.to_matrix().to_4x4() @ Matrix.Translation(-pivot) @ W)
        self.update()

    def set_wrot(self, n, R):
        pb = self.pb[n]; h = self.M @ pb.head
        pb.matrix = self.Mi @ (Matrix.Translation(h) @ R.to_matrix().to_4x4())
        self.update()


def apply_action(arm, sc, n_frames, p):
    """The everyday converters: anchor and (CMU) rhythm on every frame 1..n of the imported action, before t_pose_key; the
    Shoulder and UpperArm keyed again. Returns the record's rhythm summary."""
    if p is None or not (ANCHOR or (RHYTHM and p['db'] == 'cmu')): return p
    rig = FrameRig(arm); bind = Bind(arm); gs = {s: [] for s in SIDES}; stand = standing(bind, p)
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
    for f in range(1, n_frames + 1):
        sc.frame_set(f)
        if ANCHOR: anchor_pose(rig, bind, p)
        if RHYTHM and p['db'] == 'cmu':
            _, g = follow(rig, bind, stand)
            for s in SIDES: gs[s].append(g[s])
        for s in SIDES:
            for n in (s + 'Shoulder', s + 'UpperArm'):
                arm.pose.bones[n].keyframe_insert('rotation_quaternion', frame=f)
    if RHYTHM and p['db'] == 'cmu': p['rhythm_g'] = summary(gs)
    return p


def summary(gs):
    out = {}
    for s, v in gs.items():
        v = sorted(v)
        if v: out[s] = {'p50': round(v[len(v) // 2], 3), 'p98': round(v[min(len(v) - 1, int(0.98 * len(v)))], 3)}
    return out
