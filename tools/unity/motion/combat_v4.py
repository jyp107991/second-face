"""Combat clip set v4 (docs/COMBAT_ANIMATION_STANDARD.md §4): every job of combat_v4_jobs.py made through the motion converters'
fixed pipeline, one FBX + .fbx.meta + json per clip, for Unity's Humanoid.

    blender -b --factory-startup --python tools/unity/motion/combat_v4.py -- <plan.json> <out dir> [name,name]

The pipeline, for every clip (captured or built):
  1. the source take at its true rate (CMU's C3D header rates, ACCAD's and 100STYLE's BVH frame times), each joint's
     quaternions given one sign, solver flips repaired (cmu2fbx.repair_flips), cut, turned to its facing, in place or with
     its travel (combat2fbx.build); gaits cut to one stride and planted (cmu2fbx / accad2fbx, plant.py);
  2. the weight-bearing feet planted (G4): each stance foot's contact point, the heel and then the ball once it is down,
     held still on the ground by two-bone leg IK, the foot's captured turn kept (a pivot on the ball turns about the held
     ball), the hold eased out over 3 keys after toe-off; clips G4 exempts (falls, get-ups, crawls, lying) are left as captured;
  3. the weapon's hands by IK where the state holds one (G4: WG1 the weapon on the main hand, WG2 the off hand on grip_off):
     the weapon's frame from the clip (the mimed hands' line, the shoulder pocket, a ready hold made for the actor's own
     arms as Core's CombatMotion.PlaceHold makes it for every body) and the reference weapon's points (staged weapon
     sidecars); both hands' palms put on their grips with the grips' palm frames (Core CombatMotion.Grip);
  4. a built clip's layers (reload hand paths, a directional hit's flinch, raised hands, a strike's blade line along the
     captured blow's own arc, a crouched gait lowered by leg IK), bounded by the evidence its json cites;
  5. a left-handed capture mirrored to the right hand where the job says so;
  6. the T-pose bind at frame 0 (cmu2fbx.t_pose_key), in-between bones under convention D (cmu2fbx.straighten_inbetweens:
     Neck2 and 100STYLE's Chest3 held at their rest bend, the wrist twist's turn put into the Hand), FBX at 30 fps, a
     .fbx.meta that stores no avatar configuration (kitlib.write_model_meta, as motion v6.1's), the json with the explicit
     Humanoid mapping (the Hand is LeftHand/RightHand, the twist bones in-between), the events, the IK targets per key and
     the runtime layers' parameters; the written FBX and .meta checked (cmu2fbx.verify_inbetweens).
Licences: CMU (free for all uses, may not be resold as data); ACCAD Open Motion Project (CC BY 3.0); 100STYLE (CC BY 4.0,
"The 100STYLE Dataset - Ian Mason"). Credits: the v4 README.
"""
import bpy, json, math, os, sys
from mathutils import Matrix, Quaternion, Vector
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, '..', 'kits'))
sys.path.insert(0, os.path.join(HERE, '..', '..', 'qa', 'calibration'))
import numpy as np
import cmu2fbx as C
import accad2fbx as A
import combat2fbx as CF
import plant as PL
import style100 as S
import collar as CO   # B68: the shoulder girdle per source (SF_COLLAR_L0 / _ANCHOR / _RHYTHM; collar.py)
import kitlib as K
import combat_v4_jobs as J

REL = 'Assets/SecondFace/Combat/Motion'
# the game's own weapon sidecars, in the repo beside this script; the old staging set only where the repo's is missing and it exists
WEAPONS, _STAGED = os.path.normpath(os.path.join(HERE, '..', '..', '..', 'unity', 'Assets', 'SecondFace', 'Combat', 'Weapons')), '/home/user/second-face-staging/combat/weapons'
if not os.path.isdir(WEAPONS) and os.path.isdir(_STAGED): WEAPONS = _STAGED
UP, FWD, LEFT = Vector((0.0, 0.0, 1.0)), Vector((0.0, -1.0, 0.0)), Vector((1.0, 0.0, 0.0))   # Blender's world after the BVH import
# the front the build's world-fixed choices take (a knee's pole, the pistol's line): FWD, the file's +Z, for a clip Unity
# re-bases on its first key; for a clip written in its take's frame (combat v4.6), the frame's front, the file's -Z
# (stance_continuity.TAKE_FRONT: what Unity's Original basis puts on the root's +Z). Set per clip by make().
FRONT = FWD.copy()
RIGHT = -LEFT
NB, AB = Vector((0.0, 0.0, -1.0)), Vector((0.0, -1.0, 0.0))   # the palm's normal and across (little to index) at the T-pose bind
PALM_F, PALM_N = 0.075, 0.02     # the palm's centre from the wrist joint: along the fingers, toward the palm (m)
# B71 (main, 2026-12-19, P1): with the rhythm on, the reference solve that carries the arm's roll path (put_palm) takes a soft
# reach: the standard soft-IK compression of the shoulder-to-target distance d over the last SOFT_REACH of the arm's reach r,
#   d' = d                                   for d <= r - s
#   d' = (r - s) + s * (1 - exp(-(d - (r - s)) / s))   for d > r - s,   s = SOFT_REACH * r,
# C1 at r - s and never reaching r, so the reference arm never snaps from straight (clamped beyond reach) to bent. Near full
# extension r - d' ~ a b theta^2 / (2 r) (theta the elbow's bend from straight), so within the soft zone d theta / dd = -theta / (2 s),
# at most theta_s / (2 s) with theta_s = sqrt(2 r s / (a b)): for s = 3 % (a ~ b) about 28 deg and 8.5 deg per cm of target
# distance, against no bound under the hard clamp (club_overhead_cmu L, k35->36: 16 deg for 0.72 cm)
SOFT_REACH = 0.03


def soft_reach(d, r, s):
    """The standard soft-IK distance (see SOFT_REACH)."""
    ds = r - s
    return d if d <= ds else ds + s * (1.0 - math.exp(-(d - ds) / s))
CF.RATE60 |= {'33', '34'}        # CMU 33/34: 60 fps by their C3D headers and the index
A.MECANIM['Chest3'] = 'Chest3'   # 100STYLE's third spine joint, an in-between bone (style100.py)
STYLE_RENAME = {'Chest': 'ToSpine', 'Chest2': 'Spine', 'Chest4': 'Spine1', 'LeftCollar': 'LeftShoulder', 'LeftShoulder': 'LeftArm',
                'LeftElbow': 'LeftForeArm', 'LeftWrist': 'LeftHand', 'LeftHip': 'LeftUpLeg', 'LeftKnee': 'LeftLeg', 'LeftAnkle': 'LeftFoot',
                'LeftToe': 'LeftToeBase', 'RightCollar': 'RightShoulder', 'RightShoulder': 'RightArm', 'RightElbow': 'RightForeArm',
                'RightWrist': 'RightHand', 'RightHip': 'RightUpLeg', 'RightKnee': 'RightLeg', 'RightAnkle': 'RightFoot', 'RightToe': 'RightToeBase'}
GRIPS = {   # Core CombatMotion.Grip: the palm's (across, normal) as directions of the weapon's frame (r right, u up, f forward)
    'PistolGrip': ('u', '-r'), 'HammerGrip': ('f', '-r'), 'ForeEnd': ('f', 'u'), 'OffHammer': ('f', 'r'), 'PistolSupport': ('u', 'r')}
LONG = ('rifle_auto', 'rifle_bolt', 'shotgun_sawn')
HOLDS = {   # Core CombatMotion's ready holds: (pitch°, across°, grip in shares of the main arm's reach: right, up, ahead)
    'LongGunReady': (40.0, 65.0, (-0.34, -0.36, 0.34)), 'LongGunCrouched': (25.0, 60.0, (-0.34, -0.30, 0.42)),
    'ClubReady': (-60.0, -20.0, (-0.25, -0.48, 0.40)),
    # the pistol at the compressed ready (S1b: two hands, the gun in at the chest, the muzzle a little down; elbows down)
    'PistolReady': (15.0, 0.0, (-0.26, -0.30, 0.36)),
    # a reload's hold: the gun brought up and in toward the eyes (S5)
    'LongGunReload': (10.0, 35.0, (-0.30, -0.26, 0.42)), 'PistolReload': (20.0, 12.0, (-0.26, -0.20, 0.34))}
PISTOL_SUPPORT_AT = (-0.032, -0.018, -0.012)   # Core CombatMotion.PistolSupportAt (weapon frame, m)
# B67 (main's ruling 2026-12-19: root-cause fixes in the one-shot plant; SF_PLANT_P1=0 / SF_PLANT_P2=0: the control, as the
# repo's builder before them)
#   P1 (P1', main's ruling 2026-12-19: fidelity to the capture's own pivot), the capture's own pivot: a stance that starts
#      flat (ball down, heel not off) holds the point of the sole's heel-ball line, heel + u (ball - heel), u in [0, 1] by 0.05,
#      that the capture itself keeps stillest over the stance (the least horizontal reach from its place at the stance's first
#      key; u = 1, the ball, as before); the held point hands over to the ball when the heel comes off (plant.ROLL_CM). u* per
#      stance in the json's plant record. Before: a flat foot always held its ball, so a captured pivot nearer the heel (toes
#      turned out in a crouch) swung the heel and the ankle in (Female1_A07: 20.9 -> 12.4 cm); P1 with heel-or-ball only
#      overshot (24.7: the capture's pivot lies between them) and was replaced by P1'.
#   P2, the captured knee as the leg IK's pole: every leg re-solve in plant() and pin_feet() takes its pole from the knee as
#      captured at that key (recorded on the rows after the mirror), FRONT added only as a tie-break while the captured knee
#      is near straight (full under 10 deg of flexion, none over 20). Before: the pole was the current knee plus 5 cm of FRONT
#      on every pass, which compounded (Female1_A07's knees 71 -> 58 cm across over the three passes, 55 after pin_feet).
#      B73 (main's ruling, 2026-12-19) removed two defects and nothing else: (D1) the bend was stored unsigned, so a capture's
#      knee bent backward (subject 79's fit, up to 44 deg) was followed as if forward: the signed flexion by the source's own
#      knee DOF (CMU tibia rx; BVH the hinge rule) now sends a backward one to the body's front; (D2) the tie-break's FRONT was
#      world-fixed and pointed behind a turned body (turn_180_f_accad): it is the body's front carried by the pelvis. And (b)
#      every key whose knee still bends backward over 0.5 deg (legs the plant never solves) is solved once more at the end,
#      hip, ankle and bend kept, toward the body's front (unbend_backward). Knees were bent backward on 10 clips (r74 kneesign).
#   P1b (P1'b, approved 2026-12-19), the roll-off: in a P1' stance that ends before the clip does (a lift-off), from the last
#      key at which both sole ends are within ROLLOFF_CM of their heights at the stance's first key, the hold hands over to
#      the end lower at the stance's last key (the ball when the heel rises, the heel when the toes rise; a heel so taken
#      stays the heel). ROLLOFF_CM = 0.82: the p98 of a flat-held foot's sole-end height against its first key in the
#      captures (bl67 plant_rules.txt), fixed before any build.
#   PLAN, the capture's plan: u* and the roll-off are read once, from the capture (the first plant pass of each set of three),
#      and kept for the stances of the later passes that overlap the capture's (the stance overlapping most), never chosen
#      afresh on the builder's own planted motion (which no longer shows the capture's rise).
#   (PNEAR, a turn about the heel out of reach, was tried and dropped, main 2026-12-19: it raised the toes 3-5 cm against the
#   capture's 0.1-0.5 on 7 clips. What a real foot does when the leg cannot reach the held point is an open item.)
P1 = os.environ.get('SF_PLANT_P1', '1') != '0'
P2 = os.environ.get('SF_PLANT_P2', '1') != '0'
P1B = P1 and os.environ.get('SF_PLANT_P1B', '1') != '0'
PLAN = P1 and os.environ.get('SF_PLANT_PLAN', '1') != '0'
# B89 (the plant every shipped combat clip was built with; SF_B89_PA=0 / SF_B89_PB=0: without): P-A, the held point's height as
# captured at each key (its floor place alone is held); P-B, the reach tested against the leg as captured: a leg the take holds
# straighter than 0.998 of its length is not bent for the limit
B89_PA = os.environ.get('SF_B89_PA', '1') != '0'
B89_PB = os.environ.get('SF_B89_PB', '1') != '0'
P1_ENV, P1B_ENV, PLAN_ENV = P1, P1B, PLAN     # (the build's own flags; make() sets P1, P1B and PLAN per clip from these)
# B67 (main's rulings (ii) and A, 2026-12-19): the clips planted with P2 alone (P1', P1'b and PLAN off), so that a default build
# reproduces the delivery. A clip is here when it failed clip QA under P1'+P1'b+PLAN with cause C4, C5 or C6, or when on any
# stance its heel-minus-ball departed from the capture's own value by more than 1 cm further than the control's (the
# out-of-reach foot, an open item). None of them is a chain reference. Causes and open items: bl67's MANIFEST_combat.json.
PLANT_P2_ONLY = frozenset({
    'step_back_m_m2e2turnar',                                                    # C4 (slide)
    'fist_cross_c_f_built', 'melee_forehand_f2_built', 'melee_thrust_f2_built',  # C5 (the 144_21 lead-ins)
    'step_turnL90_m_m2e2turnar2_mir',                                            # C6 (an owner question)
    'fist_combo_f_cmu',                                                          # C3 and the toes
    'sidestep_l_f_accad', 'step_pivot_u_swatfw', 'step_pivot_u_swatfw_mir',     # the toes
    'step_right_f_11128b', 'step_right_f_11128b_mir'})
ROLLOFF_CM = 0.82
COLLAR = {}     # B68: the clip's collar state while it builds (the bind's chest frame; CMU's standing lines and 'follow' while the rhythm is on)
PLANSTATE = {'n': 0, 'plan': None}     # (PLAN: the pass within a set of three, and the capture's plan from its first)


def weapon(model):
    j = json.load(open(os.path.join(WEAPONS, model, model + '.json')))
    pts = {k: tuple(v) for k, v in j['points_unity'].items()}
    # where the hands hold, if not on the nulls of those names (`hands`: a two-handed club, the main hand toward the head and the
    # off hand at the butt): every point from the main hand's place and grip_off the off hand's, exactly as the game reads the
    # sidecar (Editor/Build/CombatAnimatorBuild.cs Weapons); before, the builder put the off hand 9 cm on the other side
    h = j.get('hands')
    if h and h.get('main'):
        m = h['main']; pts = {k: tuple(a - b for a, b in zip(v, m)) for k, v in pts.items()}
        if h.get('off'): pts['grip_off'] = tuple(a - b for a, b in zip(h['off'], m))
    return pts


def main_grip(model): return 'PistolGrip' if model in ('pistol', 'revolver') or model in LONG else 'HammerGrip'


def off_grip(model): return 'ForeEnd' if model in LONG else ('PistolSupport' if model in ('pistol', 'revolver') else 'OffHammer')


# ------------------------------------------------------------------------------------------------------------------- sources
def load_style(path):
    """A 100STYLE BVH read as accad2fbx reads ACCAD's, its joints renamed to ACCAD's (Chest3 kept: an in-between bone)."""
    joints, order, frames, fps = A.load(path)
    ren = lambda n: STYLE_RENAME.get(n, n)
    J2 = {}
    for n, jd in joints.items():
        jd = dict(jd); jd['name'] = ren(n); jd['parent'] = ren(jd['parent']) if jd['parent'] else None
        jd['children'] = [ren(c) for c in jd['children']]; J2[ren(n)] = jd
    order = [ren(n) for n in order]
    for fr in frames: fr['loc'] = {ren(k): q for k, q in fr['loc'].items()}
    return J2, order, frames, fps


def style_take(d):
    path = os.path.join(J.STYLE_DIR, d['src'] + '.bvh')
    joints, order, frames, fps = load_style(path)
    frames = A._continuous(frames)
    C.repair_flips(frames, fps, d['_flips'])
    C.SRC_FPS = fps
    f0, f1 = CF._cut(len(frames), fps, d.get('range'))
    rows, pts = [], []
    for fr in frames[f0:f1]:
        W, P = A._fk(joints, order, fr)
        _, _, rq, key = A.world_feet(joints, order, fr)
        loc = dict(fr['loc']); loc['root'] = loc.pop('Hips')
        rows.append({'loc': loc, 'pos': fr['pos'].copy(), 'rootq': rq, 'key': key})
        pts.append({'L': P['LeftHand'], 'R': P['RightHand'], 'chest': P['Spine1']})
    hip = sum(abs(joints[x]['offset'][1]) for x in ('LeftUpLeg', 'LeftLeg', 'LeftFoot')) * A.UNIT
    meta = dict(src='100STYLE ' + d['src'], src_fps=round(fps, 2), sex='u', sex_source='not recorded (100STYLE: one actor, 182 cm)',
                licence=S.LICENCE, source='https://www.ianxmason.com/100style/ (' + d['src'] + '.bvh)', resolved=False)
    write = lambda p, rows_: A.write_bvh(p, joints, order, rows_)
    return rows, pts, fps, hip, 0.0, meta, write, len(frames)


def take(d):
    d['_flips'] = {}
    if d['db'] == 'cmu':
        t0 = None
        if CO.L0:
            # B68 (main, 2026-12-19): the clip's facing (combat2fbx.facing_yaw: its 'strike' reads the hands against the chest)
            # is read on the unchanged source skeleton, as the control reads it: L0 changes the girdle only. Read first, so the
            # take read with L0 sets the converters' per-take state last, as before.
            CO.L0 = False
            try: t0 = CF.cmu_take(dict(d, _flips={}), J.CMU_DIRS)
            finally: CO.L0 = True
        t = CF.cmu_take(d, J.CMU_DIRS)
        if t and t0: t = (t[0], t0[1]) + tuple(t[2:])
        subj = d['src'].split('_')[0]
        if t and d.get('sex'): t[5]['sex'], t[5]['sex_source'] = d['sex'], d.get('sex_source')
        elif t and subj in J.LABEL: t[5]['sex'], t[5]['sex_source'] = J.LABEL[subj]
        return t
    if d['db'] == 'accad':
        return CF.accad_take(d, J.ACCAD_DIRS)
    return style_take(d)


def gait_rows(d):
    """A gait's loop: cut to one stride, in place, planted (cmu2fbx.build_clip / accad2fbx.build); returns rows, speed, hip,
    meta and the BVH writer."""
    d['_flips'] = {}
    C.REFINE = d.get('cycle', 'near'); C.SEAM = float(d.get('seam_share', 0.12))
    if d['db'] == 'cmu':
        subj = d['src'].split('_')[0]
        asf, amc = J.find_cmu(d['src'])
        C.CMU = os.path.dirname(os.path.dirname(amc))
        if not os.path.exists(os.path.join(C.CMU, subj, subj + '.asf')):
            raise SystemExit(f'{d["name"]}: the ASF must sit beside the AMC ({asf})')
        C.SRC_FPS = J.cmu_fps(d['src'])
        dd = dict(d); dd.pop('range', None) if not d.get('range') else None
        bones, rows, speed, hip = C.build_clip(dd)
        d.update({k: v for k, v in dd.items() if k.startswith('_')})
        sex, why = J.LABEL.get(subj, ('u', 'not recorded'))
        meta = dict(src='CMU ' + d['src'], src_fps=C.SRC_FPS, sex=sex, sex_source=why, licence=CF.LIC_CMU,
                    source=f"http://mocap.cs.cmu.edu/search.php?subjectnumber={int(subj)} (trial {d['src']})")
        return rows, speed, hip, meta, (lambda p, r: C.write_bvh(p, bones, r)), C.SRC_FPS
    if d['db'] == 'accad':
        path = J.find_bvh(d['src']); subject = d['src'].split('_')[0]
        if subject.startswith('Male'):
            joints, order, frames, fps = A.load_resolved(path, J.find_bvh(subject + '_A1_Stand'))
        else:
            joints, order, frames, fps = A.load(path)
        meta = dict(src='ACCAD ' + d['src'], src_fps=round(fps, 2), sex='f' if subject.startswith('Female') else 'm',
                    sex_source='ACCAD names its subjects by sex (' + subject + ')', licence=CF.LIC_ACCAD,
                    source='https://accad.osu.edu/research/motion-lab/mocap-system-and-data (' + subject + '_bvh.zip: ' + d['src'] + '.bvh)')
    else:
        joints, order, frames, fps = load_style(os.path.join(J.STYLE_DIR, d['src'] + '.bvh'))
        meta = dict(src='100STYLE ' + d['src'], src_fps=round(fps, 2), sex='u', sex_source='not recorded (100STYLE: one actor, 182 cm)',
                    licence=S.LICENCE, source='https://www.ianxmason.com/100style/ (' + d['src'] + '.bvh)')
    frames = A._continuous(frames)
    C.repair_flips(frames, fps, d['_flips'])
    dd = dict(d)
    if not d.get('range'): dd.pop('range', None)
    rows, speed, hip = A.build(dd, joints, order, frames, fps)
    d.update({k: v for k, v in dd.items() if k.startswith('_')})
    return rows, speed, hip, meta, (lambda p, r: A.write_bvh(p, joints, order, r)), fps


# ------------------------------------------------------------------------------------------------------------- the armature
class Rig:
    """The imported armature, posed key by key from rows of matrix_basis (the action detached), in Blender's world."""

    def __init__(self, arm):
        self.arm = arm; self.M = arm.matrix_world.copy(); self.Mi = self.M.inverted()
        self.pb = arm.pose.bones
        self.bind = {b.name: (self.M @ b.matrix_local).to_quaternion() for b in arm.data.bones}
        self.order = [b.name for b in arm.data.bones]   # parents before children

    def has(self, n): return n in self.pb

    def update(self): bpy.context.view_layer.update()

    def pose(self, row):
        self._last = row     # (B67 P2: the row's captured knee, '_knee', carried to capture())
        for pb in self.pb:
            loc, q = row[pb.name]
            pb.matrix_basis = Matrix.Translation(loc) @ q.to_matrix().to_4x4()
        self.update()

    def capture(self):
        out = {pb.name: (pb.matrix_basis.to_translation(), pb.matrix_basis.to_quaternion().normalized()) for pb in self.pb}
        last = getattr(self, '_last', None)
        if P2 and last is not None and '_knee' in last: out['_knee'] = last['_knee']
        if last is not None and '_knee_front' in last: out['_knee_front'] = last['_knee_front']     # (B73: the log's mark)
        return out

    def head(self, n): return self.M @ self.pb[n].head
    def wrot(self, n): return (self.M @ self.pb[n].matrix).to_quaternion()
    def rel(self, n): return self.wrot(n) @ self.bind[n].inverted()

    def turn(self, n, q, pivot):
        pb = self.pb[n]; W = self.M @ pb.matrix
        pb.matrix = self.Mi @ (Matrix.Translation(pivot) @ q.to_matrix().to_4x4() @ Matrix.Translation(-pivot) @ W)
        self.update()

    def set_wrot(self, n, R):
        pb = self.pb[n]; h = self.M @ pb.head
        pb.matrix = self.Mi @ (Matrix.Translation(h) @ R.to_matrix().to_4x4())
        self.update()

    def wrist(self, side): return side + 'WristTwist' if self.has(side + 'WristTwist') else side + 'Hand'

    def palm(self, side):
        fb = Vector((1.0, 0.0, 0.0)) if side == 'Left' else Vector((-1.0, 0.0, 0.0))
        return self.head(self.wrist(side)) + self.rel(side + 'Hand') @ (fb * PALM_F + NB * PALM_N)

    def palm_frame(self, side):
        R = self.rel(side + 'Hand'); return R @ NB, R @ AB

    def reach(self, side):
        a = (self.head(side + 'LowerArm') - self.head(side + 'UpperArm')).length
        b = (self.head(self.wrist(side)) - self.head(side + 'LowerArm')).length
        return a + b + PALM_F

    def two_bone(self, up, lo, end, T, pole=None):
        """Put joint `end` at T: `up` swung so the middle joint lies in the plane of the pole (default: where it is), then
        `lo` turned onto T. Returns how far T lies beyond reach (m, 0 when reached)."""
        S_, E, W = self.head(up), self.head(lo), self.head(end)
        a, b = (E - S_).length, (W - E).length
        d0 = (T - S_).length
        d = min(max(d0, abs(a - b) + 1e-4), a + b - 1e-4)
        u = (T - S_).normalized()
        pv = (pole if pole is not None else (E - S_))
        w = pv - u * pv.dot(u)
        if w.length < 1e-6: w = (E - S_) - u * (E - S_).dot(u)
        if w.length < 1e-6: w = u.orthogonal()
        v = w.normalized()
        ca = max(-1.0, min(1.0, (a * a + d * d - b * b) / (2 * a * d)))
        E2 = S_ + a * (ca * u + math.sqrt(max(0.0, 1 - ca * ca)) * v)
        self.turn(up, (E - S_).rotation_difference(E2 - S_), S_)
        E, W = self.head(lo), self.head(end)
        self.turn(lo, (W - E).rotation_difference(S_ + u * d - E), E)
        return max(0.0, d0 - (a + b))

    def hand_rot(self, side, n, a):
        """The Hand bone's world rotation that gives its palm the normal n and the across a."""
        n = n.normalized(); a = (a - n * a.dot(n)).normalized()
        Mt = Matrix((n, a, n.cross(a))).transposed(); Mb = Matrix((NB, AB, NB.cross(AB))).transposed()
        return (Mt @ Mb.transposed()).to_quaternion() @ self.bind[side + 'Hand']

    def wrist_for(self, side, P, n, a):
        """Where the wrist joint must be for the palm's centre on P with the palm frame (n, a)."""
        Rrel = self.hand_rot(side, n, a) @ self.bind[side + 'Hand'].inverted()
        fb = Vector((1.0, 0.0, 0.0)) if side == 'Left' else Vector((-1.0, 0.0, 0.0))
        return P - Rrel @ (fb * PALM_F + NB * PALM_N)

    def arm_len(self, side):
        return (self.head(side + 'LowerArm') - self.head(side + 'UpperArm')).length + (self.head(self.wrist(side)) - self.head(side + 'LowerArm')).length

    def soft_reference(self, side, T, pole):
        """B71 (P1): the reference solve with a soft reach (SOFT_REACH), from the arm as it stands before the reference solve;
        returns its UpperArm and LowerArm world rotations and lines, and leaves the arm as it found it; None where the target
        lies short of the soft zone (the hard reference is then the same solve)."""
        ua, la, wr = side + 'UpperArm', side + 'LowerArm', self.wrist(side)
        S_ = self.head(ua); a_ = (self.head(la) - S_).length; b_ = (self.head(wr) - self.head(la)).length; r = a_ + b_
        d0 = (T - S_).length
        if d0 <= r * (1.0 - SOFT_REACH): return None
        keep = {bn: self.pb[bn].matrix_basis.copy() for bn in (ua, la)}
        self.two_bone(ua, la, wr, S_ + (T - S_) * (soft_reach(d0, r, SOFT_REACH * r) / d0), pole)
        out = (self.wrot(ua), self.wrot(la), self.head(la) - self.head(ua), self.head(wr) - self.head(la))
        for bn, mb in keep.items(): self.pb[bn].matrix_basis = mb
        self.update()
        return out

    def put_palm(self, side, P, n, a, pole=None, w=1.0, warm=False):
        """The palm's centre on P with the palm frame (n, a), by the arm (two-bone IK) and the hand; w < 1 blends from the pose.
        warm: an arm the IK drives wholly starts from its own solution at the key before (the minimal turns then stay small
        from key to key: started from a hanging arm each key, a forearm that had to turn round 155° twisted either way)."""
        if not hasattr(self, 'warm'): self.warm = {}
        if warm and side in self.warm:
            for bn, mb in self.warm[side].items(): self.pb[bn].matrix_basis = mb
            self.update()
        fol = COLLAR.get('follow')
        if fol:
            # B69 (main, 2026-12-19): with the rhythm on, the first solve runs on the key's standing shoulder (g = 0: the arm as
            # the anchor-only build solves it), the warm start stores that pre-follow arm, and the follow and one re-solve come
            # after: each key is that arm plus one minimal swing for its own shoulder move, nothing carried to the next key (a
            # warm start from the previous key's followed arm left the upper arm's roll drifting key by key, up to 8.9 deg)
            st = COLLAR['stand'][side]; CO.set_line(self, side, CO.axes(self, COLLAR['bind']), st[0], st[1])
        R = self.hand_rot(side, n, a)
        Rrel = R @ self.bind[side + 'Hand'].inverted()
        fb = Vector((1.0, 0.0, 0.0)) if side == 'Left' else Vector((-1.0, 0.0, 0.0))
        if w < 1.0:
            P = self.palm(side).lerp(P, w)
            R = self.wrot(side + 'Hand').slerp(R, w) if self.wrot(side + 'Hand').dot(R) >= 0 else self.wrot(side + 'Hand').slerp(-R, w)
            Rrel = R @ self.bind[side + 'Hand'].inverted()
        T = P - Rrel @ (fb * PALM_F + NB * PALM_N)
        ref = self.soft_reference(side, T, pole) if fol else None
        miss = self.two_bone(side + 'UpperArm', side + 'LowerArm', self.wrist(side), T, pole)
        self.set_wrot(side + 'Hand', R)
        # (B68: with the rhythm on, the Shoulder is part of the arm's state: the warm start restores it with the arm, or the
        # UpperArm's local lands on another Shoulder and the minimal turns leave the difference as a twist. B69: stored before
        # the follow, at the standing shoulder the next key's first solve starts from)
        if warm: self.warm[side] = {bn: self.pb[bn].matrix_basis.copy() for bn in ((side + 'Shoulder',) if fol else ()) + (side + 'UpperArm', side + 'LowerArm')}
        if fol:
            # B68 (SF_COLLAR_RHYTHM, CMU): the clavicle follows the humerus as solved, then the arm solved again from this key's
            # own first solution. B69: each segment is then that first solution turned by the least rotation onto its new line
            # (the two-bone's swings in sequence carry the upper arm's swing into the forearm as a roll about its own axis)
            ua, la, wr = side + 'UpperArm', side + 'LowerArm', self.wrist(side)
            Qu, Ql = self.wrot(ua), self.wrot(la); vu, vl = self.head(la) - self.head(ua), self.head(wr) - self.head(la)
            # (B71, P1: the roll path from the soft reference where the target lies within the soft zone; the hard reference
            # keeps every position: its upper arm gives the follow's HT, the warm start and the elbow plane, as before)
            if ref is not None: Qu, Ql, vu, vl = ref
            CO.follow(self, COLLAR['bind'], COLLAR['stand'], sides=(side,))
            miss = self.two_bone(ua, la, wr, T, pole)
            nu, nl = self.head(la) - self.head(ua), self.head(wr) - self.head(la)
            self.set_wrot(ua, vu.rotation_difference(nu) @ Qu)
            self.set_wrot(la, vl.rotation_difference(nl) @ Ql)
            self.set_wrot(side + 'Hand', R)
        return miss

    def put_palm_local(self, side, P, local, pole=None, passes=3):
        """The palm on P with the hand held at `local` (its rotation relative to the forearm's, from the bind): the wrist
        kept as the forearm carries it, re-solved as the forearm moves."""
        miss = 0.0
        for _ in range(passes):
            R = (self.rel(side + 'LowerArm') @ local) @ self.bind[side + 'Hand']
            Rrel = R @ self.bind[side + 'Hand'].inverted()
            miss = self.put_palm(side, P, Rrel @ NB, Rrel @ AB, pole, warm=True)
        return miss

    def hand_local(self, side, R=None):
        """The hand's rotation relative to the forearm's (both from the bind): its world rotation R (default: as posed)."""
        R = R if R is not None else self.wrot(side + 'Hand')
        return self.rel(side + 'LowerArm').inverted() @ (R @ self.bind[side + 'Hand'].inverted())

    def body_frame(self):
        """The shoulders' frame (Core CombatMotion.ReadyHold): origin the main (right) shoulder joint, right along the
        shoulders to the main side, up, ahead (Blender's world vectors)."""
        sr, sl = self.head('RightUpperArm'), self.head('LeftUpperArm')
        right = sr - sl; right = (right - UP * right.dot(UP)).normalized()
        ahead = UP.cross(right).normalized()
        return sr, sl, right, UP.copy(), ahead


def wvec(frame, v):
    """A (right, up, ahead) triple of components to Blender's world, in a frame (origin, right, up, ahead)."""
    o, r, u, a = frame
    return r * v[0] + u * v[1] + a * v[2]


def hold_turn(pitch, across, v):
    """Core CombatMotion.HoldTurn: a weapon-frame direction (right, up, ahead) turned into the shoulders' frame."""
    p, a = math.radians(pitch), -math.radians(across)
    y1 = math.cos(p) * v[1] - math.sin(p) * v[2]; z1 = math.sin(p) * v[1] + math.cos(p) * v[2]
    return (math.cos(a) * v[0] + math.sin(a) * z1, y1, -math.sin(a) * v[0] + math.cos(a) * z1)


def wpoint(W, p):
    """A weapon point (Unity weapon frame: right, up, forward) to the world, W = (origin, f, u)."""
    o, f, u = W; r = f.cross(u)
    return o + r * p[0] + u * p[1] + f * p[2]


def grip_frame(W, grip):
    o, f, u = W; r = f.cross(u)
    d = {'f': f, 'u': u, 'r': r, '-r': -r}
    a, n = GRIPS[grip]
    return d[n], d[a]


# ----------------------------------------------------------------------------------------------------------------- the ops
def sample(arm, n):
    sc = bpy.context.scene; rows = []
    for f in range(1, n + 1):
        sc.frame_set(f)
        rows.append({pb.name: (pb.matrix_basis.to_translation(), pb.matrix_basis.to_quaternion().normalized()) for pb in arm.pose.bones})
    arm.animation_data.action = None
    return rows


def write_action(arm, rows, name):
    act = bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action = act
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
    prev = {}
    for i, r in enumerate(rows):
        for pb in arm.pose.bones:
            loc, q = r[pb.name]
            if pb.name in prev and prev[pb.name].dot(q) < 0: q = -q
            prev[pb.name] = q
            pb.location = loc; pb.rotation_quaternion = q
            pb.keyframe_insert('location', frame=i + 1); pb.keyframe_insert('rotation_quaternion', frame=i + 1)
    for fc in act.fcurves:
        for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'


def to_file(v): return np.array([v.x, v.z, -v.y])
def from_file(a): return Vector((float(a[0]), float(-a[2]), float(a[1])))
def rot_file(q):
    B2F = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)
    return B2F @ np.array(q.to_matrix(), float) @ B2F.T


STILL_CM, STILL_MS = 2.5, 0.30   # a weight-bearing key: the lower sole point within 2.5 cm of its floor and the contact point slower than 0.3 m/s


def still_stances(heel, ball, fps, fl, min_keys=3):
    """A one-shot's weight-bearing stances: runs of at least `min_keys` keys whose lower sole point is on the ground (within
    STILL_CM of its floor) and whose contact point (the lower of heel and ball) moves under STILL_MS over the ground. A foot
    gliding low and fast (a boxer's step-in, a slide into a crouch) is stepping, not bearing weight (G4: a stance change
    steps); gaits keep plant.stances (their feet reach the floor still moving)."""
    h = np.minimum(heel[:, 1] - fl[0], ball[:, 1] - fl[1]) * 100
    lowball = (ball[:, 1] - fl[1]) < (heel[:, 1] - fl[0])
    v = np.zeros(len(h))
    for k in range(1, len(h)):
        p = ball if lowball[k] else heel
        v[k] = np.linalg.norm((p[k] - p[k - 1])[[0, 2]]) * fps
    v[0] = v[1] if len(v) > 1 else 0.0
    on = (h < STILL_CM) & (v < STILL_MS)
    out, i, n = [], 0, len(h)
    while i < n:
        if not on[i]: i += 1; continue
        j = i
        while j < n and on[j]: j += 1
        if j - i >= min_keys: out.append((i, j - 1))
        i = j
    return out


UNBEND_DEG = 0.5     # B73 (b): a knee bent backward by more than this is solved again (clip QA's kneesign limit)
KPOLE = {}     # B73: the clip's front in the Hips' bind frame (record_knees), for knee_pole and unbend_backward


def kpole_front(rig):
    """B73 (main's ruling D2, 2026-12-19): the body's own front at this key: the bind's front (KPOLE['front'], in the Hips' bind
    frame) carried by the pelvis as it now stands. It replaces the world-fixed FRONT in the knee's pole only."""
    return (rig.wrot('Hips') @ KPOLE['front']).normalized()


def set_front(rig):
    """B73: KPOLE['front'] for this clip's rig: the bind's front (up x the hip line from the left hip to the right) in the Hips'
    bind frame. Returns the bind's front in the world."""
    bn = rig.arm.data.bones
    fb = UP.cross((rig.M @ bn['RightUpperLeg'].head_local) - (rig.M @ bn['LeftUpperLeg'].head_local)).normalized()
    KPOLE['front'] = rig.bind['Hips'].inverted() @ fb
    return fb


def knee_pole(rig, s, row):
    """The leg IK's pole for side s at this row. B67 P2: the knee as captured (hip to knee, recorded by record_knees), the
    body's front added only as a tie-break while the captured knee is near straight (full under 10 deg of bend, none over
    20). B73 (main's ruling, 2026-12-19), the two defects removed and nothing else: (D1) a captured knee bent backward (its
    signed flexion by the source's own knee DOF under 0: CMU tibia rx, BVH the hinge rule) is not followed: the pole is the
    body's front; (D2) the tie-break's front is the body's own, carried by the pelvis (kpole_front), not the world-fixed FRONT,
    which pointed behind a turned body. Else (P2 off, or no record) the current knee plus 5 cm of FRONT, as before."""
    if P2 and '_knee' in row:
        v, flex, bend = row['_knee'][s]
        f = kpole_front(rig)
        if flex < 0:     # (D1; the key marked, for the log: '_knee_front')
            row['_knee_front'] = sorted(set(row.get('_knee_front', ())) | {s})
            return f
        v = rig.wrot('Hips') @ v     # the captured knee, carried by the pelvis as it now stands
        w = min(1.0, max(0.0, (20.0 - bend) / 10.0))
        return v + f * (0.05 * w)     # (D2)
    return rig.head(s + 'LowerLeg') - rig.head(s + 'UpperLeg') + FRONT * 0.05


def cmu_knee_rx(d, out):
    """B73: a CMU take's own knee DOF at each output row: the AMC tibia rx (deg; + flexion, the ASF convention, checked
    on 07_01 and 141_14 in r74), the ASF's only knee DOF. Read back from each row's tibia rotation, C Rx(rx) C^-1
    (cmu2fbx.local_rotations), as its angle about the tibia's axis C x; a resampled row is a slerp of two such rotations, so
    still one about that axis (the off-axis residual is returned for the log). Returns ([{'Left': rx, 'Right': rx}], residual)
    or (None, why)."""
    subj = d['src'].split('_')[0]
    asf = CF._find(J.CMU_DIRS, subj, subj + '.asf')
    if asf is None: return None, 'no ASF'
    ax, cur, sec = {}, None, ''
    for line in open(asf).read().splitlines():
        p = line.split()
        if not p: continue
        if p[0].startswith(':'): sec = p[0]; continue
        if sec != ':bonedata': continue
        if p[0] == 'begin': cur = {}
        elif p[0] == 'end' and cur is not None:
            if cur.get('name') in ('ltibia', 'rtibia'): ax[cur['name']] = cur
            cur = None
        elif cur is not None: cur[p[0]] = p[1] if p[0] == 'name' else [x.lower() for x in p[1:]]
    if set(ax) != {'ltibia', 'rtibia'}: return None, 'no tibia in the ASF'
    A_ = {}
    for nm, b in ax.items():
        if b.get('dof') != ['rx']: return None, f'{nm} dof {b.get("dof")}'
        A_[nm] = (C.q_euler(*[float(x) for x in b['axis'][:3]]) @ Vector((1.0, 0.0, 0.0))).normalized()
    res = 0.0; rx = []
    for r in out:
        k = {}
        for s, nm in (('Left', 'ltibia'), ('Right', 'rtibia')):
            if nm not in r['loc']: return None, f'row without {nm}'
            q = r['loc'][nm]; a = A_[nm]; v = Vector((q.x, q.y, q.z)); c = v.dot(a)
            res = max(res, (v - a * c).length)
            k[s] = (math.degrees(2.0 * math.atan2(c, q.w)) + 180.0) % 360.0 - 180.0
        rx.append(k)
    return rx, res


def knee_hinge_sign(rig, s):
    """B73: the rig's own flexion sign for the knee's local-X hinge, from its rest pose (r74 kneesign.py): a turn of the
    shin by +x moves the ankle by x_axis x (ankle - knee); toward the toes, +x is a hyperextension, else a flexion. Returns
    (sign, |q|), q the cosine that decides it."""
    bn = rig.arm.data.bones; toes = s + 'Toes'
    a = rig.bind[s + 'LowerLeg'] @ Vector((1.0, 0.0, 0.0))
    K_, A_, T_ = (rig.M @ bn[x].head_local for x in (s + 'LowerLeg', s + 'Foot', toes))
    q = a.normalized().cross((A_ - K_).normalized()).dot((T_ - A_).normalized())
    return (-1.0 if q > 0 else 1.0), abs(q)


def knee_hinge(row, s, sign):
    """B73: the knee's signed flexion by the hinge rule (deg): the shin's turn from its rest (matrix_basis), as a rotation
    vector, on the bone's local X, signed by knee_hinge_sign."""
    q = row[s + 'LowerLeg'][1].copy()
    if q.w < 0: q.negate()
    axis, ang = q.to_axis_angle()
    return math.degrees(ang * axis.x) * sign


def record_knees(rig, rows, src_rx=None, name=''):
    """B67 P2, B73: each row's captured knee, carried on the row as '_knee': per side (hip to knee in the pelvis's frame, the
    knee's signed flexion (deg) by the source's own knee DOF, its unsigned bend (deg) as B67 measured it). The signed flexion:
    src_rx (a CMU take's tibia rx per row, cmu_knee_rx, sides already swapped for a mirrored clip), else the hinge rule on the
    imported armature (knee_hinge). Its sign alone is new (D1); the tie-break's weight keeps B67's unsigned bend. Also sets
    KPOLE['front']: the bind's front (up x the hip line from the left hip to the right, as the bind stands) in the Hips' bind
    frame."""
    fb = set_front(rig)
    sg = {s: knee_hinge_sign(rig, s) for s in ('Left', 'Right')}
    st = {'n': len(rows), 'src': 'rx' if src_rx else 'hinge', 'bind_front_vs_FWD_deg': round(math.degrees(fb.angle(FWD)), 2),
          'hinge_q': {s[0]: round(sg[s][1], 3) for s in sg}, 'back': 0, 'back_max': 0.0, 'rx_hinge_sign_disagree': 0,
          'flex_min': {}, 'bend_min': {}, 'front_vs_FRONT_max_deg': 0.0}
    if src_rx is not None and len(src_rx) != len(rows): raise SystemExit(f'{name}: {len(src_rx)} rx rows for {len(rows)} rows')
    for k, r in enumerate(rows):
        rig.pose(r); kn = {}; Ri = rig.wrot('Hips').inverted()
        f = kpole_front(rig); fh = Vector((f.x, f.y, 0.0))
        if fh.length > 1e-6: st['front_vs_FRONT_max_deg'] = max(st['front_vs_FRONT_max_deg'], round(math.degrees(fh.angle(FRONT)), 2))
        for s in ('Left', 'Right'):
            H, Kn, An = rig.head(s + 'UpperLeg'), rig.head(s + 'LowerLeg'), rig.head(s + 'Foot')
            hg = knee_hinge(r, s, sg[s][0])
            fl = src_rx[k][s] if src_rx is not None else hg
            bend = math.degrees((Kn - H).angle(An - Kn)) if (Kn - H).length > 1e-6 and (An - Kn).length > 1e-6 else 0.0
            kn[s] = (Ri @ (Kn - H), fl, bend)
            if src_rx is not None and abs(fl) > 1.0 and (fl > 0) != (hg > 0): st['rx_hinge_sign_disagree'] += 1
            if fl < 0: st['back'] += 1; st['back_max'] = max(st['back_max'], round(-fl, 2))
            st['flex_min'][s[0]] = round(min(st['flex_min'].get(s[0], 999.0), fl), 2); st['bend_min'][s[0]] = round(min(st['bend_min'].get(s[0], 999.0), bend), 2)
        r['_knee'] = kn
    print('B73 knee', name, json.dumps(st))


def unbend_backward(rig, rows, name=''):
    """B73 (main's ruling (b), 2026-12-19): every key of the clip, planted or not, whose knee bends backward by more than
    UNBEND_DEG (the build's own knee, by the hinge rule) has that leg solved again: hip and ankle kept, the bend kept (the
    hip-ankle distance as it is, without two_bone's reach margin), the knee in the plane of the body's front (kpole_front),
    the foot's world turn kept. A knee locked back is never humanly bent backward this far (r74). Returns the record."""
    set_front(rig)
    sg = {s: knee_hinge_sign(rig, s)[0] for s in ('Left', 'Right')}
    ub = {'Left': [], 'Right': []}
    rec = {'keys': 0, 'legs': 0, 'max_back_deg': 0.0, 'max_ankle_move_cm': 0.0, 'max_bend_change_deg': 0.0}
    for k, r in enumerate(rows):
        bad = [s for s in ('Left', 'Right') if knee_hinge(r, s, sg[s]) < -UNBEND_DEG]
        if not bad: continue
        rig.pose(r); rec['keys'] += 1
        for s in bad:
            ub[s].append(k)
            rec['max_back_deg'] = max(rec['max_back_deg'], round(-knee_hinge(r, s, sg[s]), 3))
            up, lo, end = s + 'UpperLeg', s + 'LowerLeg', s + 'Foot'
            S_, E, W = rig.head(up), rig.head(lo), rig.head(end); R0 = rig.wrot(end)
            a, b = (E - S_).length, (W - E).length; d = (W - S_).length; b0 = math.degrees((E - S_).angle(W - E))
            u = (W - S_).normalized(); pv = kpole_front(rig); wv = pv - u * pv.dot(u)
            if wv.length < 1e-6: wv = u.orthogonal()
            v = wv.normalized(); ca = max(-1.0, min(1.0, (a * a + d * d - b * b) / (2 * a * d)))
            E2 = S_ + a * (ca * u + math.sqrt(max(0.0, 1 - ca * ca)) * v)
            rig.turn(up, (E - S_).rotation_difference(E2 - S_), S_)
            E, W2 = rig.head(lo), rig.head(end)
            rig.turn(lo, (W2 - E).rotation_difference(W - E), E)
            rig.set_wrot(end, R0)
            E, W2 = rig.head(lo), rig.head(end)
            rec['max_ankle_move_cm'] = max(rec['max_ankle_move_cm'], round((W2 - W).length * 100, 5))
            rec['max_bend_change_deg'] = max(rec['max_bend_change_deg'], round(abs(math.degrees((E - S_).angle(W2 - E)) - b0), 5))
            rec['legs'] += 1
        rows[k] = rig.capture()
    fk = {s: [k for k, r in enumerate(rows) if s in r.get('_knee_front', ())] for s in ('Left', 'Right')}
    print('B73 front_keys', name, json.dumps({s[0]: fk[s] for s in fk}), json.dumps({s[0]: ub[s] for s in ub}))
    rec['left_backward_after'] = sum(1 for r in rows for s in ('Left', 'Right') if knee_hinge(r, s, sg[s]) < -UNBEND_DEG)
    print('B73 unbend', name, json.dumps(rec))
    return rec


def heel_down(rig, rows, hd, name=''):
    """Y1 rev 4 (DIAG_Y1R4 F2; Y1D's PREREG_T2 B0): a clip built on a stance whose rear foot stands on its raised heel (her
    guard, CMU 144_21: the R heel 2.4-2.55 cm over the ball) gets that foot set down on its ball, as a settled stance stands
    (the old yield's own R foot, surrender_enter_f_built's key 21, given by the job in the file's axes, Y up: `rel` its
    yaw-free world turn from rest, `toe_dir` its toe segment's direction at rest, `toe_over_floor_cm` its toe joint over its
    clip's floor). Per key, with w = smooth(k / in_keys) (1 everywhere when in_keys is 0; a key with w 0 is left as it is):
    the hips lowered by w * D, D the least constant drop over the keys with w 1 that keeps that leg's hip-ankle distance (the
    knee no straighter than the clip had it); the other leg solved again to its own ankle, its knee in its own plane and its
    foot's world turn kept; this foot turned to slerp(own, target, w), the target the reference's yaw-free turn under the
    foot's own heading at that key, its toe joint kept along the hips' forward, its height eased to the floor +
    toe_over_floor_cm, and across the hips where the ankle keeps its own place (the stance's width unchanged); the leg
    solved to that ankle (two_bone, knee_pole), the toes turned towards the target's toe direction by w. Nothing else is
    moved. Returns the record (the drop, the IK misses, the knees)."""
    s = hd.get('side', 'Right'); o = 'Left' if s == 'Right' else 'Right'
    B2F = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)
    rel = np.array(hd['rel'], float); u_ref = np.array(hd['toe_dir'], float); h_toe = float(hd['toe_over_floor_cm']) / 100.0
    nin = int(hd.get('in_keys', 0))
    def Ry(t):
        c, s_ = math.cos(t), math.sin(t); return np.array([[c, 0, s_], [0, 1, 0], [-s_, 0, c]])
    def tip(n): return rig.M @ rig.pb[n].tail
    def inner(side_):
        S_, E, A_ = rig.head(side_ + 'UpperLeg'), rig.head(side_ + 'LowerLeg'), rig.head(side_ + 'Foot')
        return math.degrees((S_ - E).angle(A_ - E))
    fl = float('inf')
    for r in rows:
        rig.pose(r)
        for x in ('Left', 'Right'): fl = min(fl, rig.head(x + 'Toes').z, tip(x + 'Toes').z)
    W = [1.0 if nin <= 0 else smooth(k / float(nin)) for k in range(len(rows))]
    def target(k):
        """This key's own foot (before any change) and its targets: (q_own, q, toe joint T_t, ankle A_t, toe dir own, toe dir w)."""
        w = W[k]
        A0, T0 = rig.head(s + 'Foot'), rig.head(s + 'Toes')
        fv = to_file(T0 - A0); psi = math.atan2(fv[0], fv[2])
        Rt = B2F.T @ (Ry(psi) @ rel) @ B2F
        q_own = rig.rel(s + 'Foot'); qt = Matrix(Rt.tolist()).to_quaternion()
        if q_own.dot(qt) < 0: qt = -qt
        q = q_own.slerp(qt, w)
        v_rest = q_own.inverted() @ (T0 - A0)
        # (AMEND_T2_4 rule B) the toe joint keeps its place along the hips' forward f and eases to its height; across the hips
        # (e, the hip line flattened) it goes where the ANKLE keeps its own place, which is what the stance block reads
        e = rig.head('LeftUpperLeg') - rig.head('RightUpperLeg'); e.z = 0.0; e.normalize(); f = UP.cross(e).normalized()
        T_t = e * (A0.dot(e) + (q @ v_rest).dot(e)) + f * T0.dot(f) + UP * ((1.0 - w) * T0.z + w * (fl + h_toe))
        A_t = T_t - q @ v_rest
        u_own = (tip(s + 'Toes') - T0).normalized()
        u_t = from_file(Ry(psi) @ rel @ u_ref).normalized()
        dq = u_own.rotation_difference(u_t)
        u_w = Quaternion().slerp(dq, w) @ u_own
        return q_own, q, T_t, A_t, u_own, u_w
    need = []
    for k, r in enumerate(rows):
        if W[k] < 1.0: continue
        rig.pose(r)
        H, A0 = rig.head(s + 'UpperLeg'), rig.head(s + 'Foot')
        A_t = target(k)[3]
        L_own = (A0 - H).length; dxz = math.hypot(H.x - A_t.x, H.y - A_t.y); dy = H.z - A_t.z
        need.append(dy - math.sqrt(max(L_own * L_own - dxz * dxz, 0.0)))
    D = max(0.0, max(need)) if need else 0.0
    rec = {'side': s, 'in_keys': nin, 'floor_m': round(fl, 6), 'D_cm': round(D * 100, 4), 'need_cm': [round(min(need) * 100, 4), round(max(need) * 100, 4)] if need else None,
           'keys': 0, 'miss_cm': {s: 0.0, o: 0.0}, 'knee_inner_deg': {s: [], o: []}, 'knee_inner_own_deg': {s: [], o: []}, 'toe_joint_over_floor_cm': [], 'ankle_over_floor_cm': []}
    for k, r in enumerate(rows):
        w = W[k]
        if w <= 0.0: continue
        rig.pose(r)
        for x in (s, o): rec['knee_inner_own_deg'][x].append(round(inner(x), 3))
        PL, RL = rig.head(o + 'Foot'), rig.wrot(o + 'Foot')
        q_own, q, T_t, A_t, u_own, u_w = target(k)
        pb = rig.pb['Hips']; pb.matrix = rig.Mi @ (Matrix.Translation(-UP * (w * D)) @ (rig.M @ pb.matrix)); rig.update()
        m_o = rig.two_bone(o + 'UpperLeg', o + 'LowerLeg', o + 'Foot', PL)
        rig.set_wrot(o + 'Foot', RL)
        m_s = rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', A_t, knee_pole(rig, s, r))
        rig.set_wrot(s + 'Foot', q @ rig.bind[s + 'Foot'])
        T1 = rig.head(s + 'Toes'); v = tip(s + 'Toes') - T1
        rig.turn(s + 'Toes', v.rotation_difference(u_w), T1)
        rec['miss_cm'][o] = max(rec['miss_cm'][o], round(m_o * 100, 5)); rec['miss_cm'][s] = max(rec['miss_cm'][s], round(m_s * 100, 5))
        rec['miss_cm'][s + '_toe_joint'] = max(rec['miss_cm'].get(s + '_toe_joint', 0.0), round((rig.head(s + 'Toes') - T_t).length * 100, 5))
        rec['miss_cm'][o + '_ankle'] = max(rec['miss_cm'].get(o + '_ankle', 0.0), round((rig.head(o + 'Foot') - PL).length * 100, 5))
        for x in (s, o): rec['knee_inner_deg'][x].append(round(inner(x), 3))
        rec['toe_joint_over_floor_cm'].append(round((rig.head(s + 'Toes').z - fl) * 100, 4))
        rec['ankle_over_floor_cm'].append(round((rig.head(s + 'Foot').z - fl) * 100, 4))
        rows[k] = rig.capture(); rec['keys'] += 1
    for x in (s, o):
        a_, b_ = rec['knee_inner_deg'][x], rec['knee_inner_own_deg'][x]
        rec['knee_inner_deg'][x] = [min(a_), max(a_)] if a_ else None
        rec['knee_inner_own_deg'][x] = [min(b_), max(b_)] if b_ else None
        rec.setdefault('straighter_than_own_deg', {})[x] = round(max((p - q_) for p, q_ in zip(a_, b_)), 4) if a_ else None
    for key in ('toe_joint_over_floor_cm', 'ankle_over_floor_cm'):
        v_ = rec[key]; rec[key] = [min(v_), max(v_)] if v_ else None
    print('Y1R4 heel_down', name, json.dumps(rec))
    return rec


def _reach_spot(dev, A_, HJ, LL, rng):
    """Where a foot's standing stands so that its leg holds it: the horizontal shift of its spot (m). dev: key -> the ankle's target on the captured spot.
    The least shift with which the leg reaches every key with the captured foot turn, within the captured point's own range `rng`."""
    ks = sorted(dev); T0 = np.array([dev[k] for k in ks]); H = HJ[ks]; L = LL[ks]
    exc = lambda d: np.linalg.norm(T0 + d - H, axis=1) - L
    g = np.arange(-rng, rng + 5e-4, 1e-3); best = ((round(float(max(0.0, exc(np.zeros(3)).max())), 5), 0.0), 0.0, 0.0)
    for x in g:
        for z in g:
            r = math.hypot(x, z)
            if r > rng: continue
            q = float(max(0.0, exc(np.array([x, 0.0, z])).max())); key = (round(q, 5), r)
            if key < best[0]: best = (key, x, z)
    d = np.array([best[1], 0.0, best[2]])
    return d, {'form': 'reach', 'shift_cm': round(float(np.linalg.norm(d)) * 100, 2), 'worst_excess_cm': [round(float(exc(np.zeros(3)).max()) * 100, 2), round(float(exc(d).max()) * 100, 2)],
               'keys_out_of_reach': [int((exc(np.zeros(3)) > 0).sum()), int((exc(d) > 0).sum())], 'range_cm': round(rng * 100, 2)}


REACH_LEAD = 8     # (plant_reach: the most keys of a swing its landing's shift is carried in over)


def plant(rig, rows, fps, skip=None, reach=False):
    """G4: each weight-bearing foot's contact point held still (module docstring, step 2). reach (a job's plant_reach): a foot set down where its leg
    cannot hold it with the captured foot turn is set down where it can, instead of turning on its ball. Returns the record."""
    n = len(rows)
    an = {s: [] for s in ('Left', 'Right')}; ba = {s: [] for s in an}; Rf = {s: [] for s in an}; hipj = {s: [] for s in an}; legl = {s: [] for s in an}
    for r in rows:
        rig.pose(r)
        for s in an:
            hipj[s].append(to_file(rig.head(s + 'UpperLeg'))); legl[s].append(((rig.head(s + 'LowerLeg') - rig.head(s + 'UpperLeg')).length + (rig.head(s + 'Foot') - rig.head(s + 'LowerLeg')).length) * 0.998)
            an[s].append(to_file(rig.head(s + 'Foot'))); ba[s].append(to_file(rig.head(s + 'Toes'))); Rf[s].append(rot_file(rig.wrot(s + 'Foot')))
    tgt = {s: [None] * n for s in an}; piv = {s: [None] * n for s in an}
    first = PLANSTATE['n'] == 0; PLANSTATE['n'] += 1     # (PLAN: the first pass of a set reads the capture's plan)
    if first: PLANSTATE['plan'] = {}
    if first:     # (B89 P-B: the leg as captured, the hip-ankle distance of the rows the set's first pass receives)
        dc = {s: [] for s in an}
        for r in rows:
            rig.pose(r)
            for s in dc:
                dc[s].append((rig.head(s + 'Foot') - rig.head(s + 'UpperLeg')).length)
        PLANSTATE['dcap'] = dc
    rec = {'stances': {}, 'held_keys': 0, 'max_shift_cm': 0.0, 'out_of_reach_keys': 0, 'foot_pitched_keys': 0, 'foot_pitched_max_deg': 0.0}
    for s in an:
        A_, B_, R_ = np.array(an[s]), np.array(ba[s]), np.array(Rf[s])
        heel, ball, hl, bl = PL.sole_points(A_, B_, R_, fps)
        fl = PL.sole_floors(heel, ball)
        st = still_stances(heel, ball, fps, fl)
        rec['stances'][s] = [list(map(int, x)) for x in st]
        # key by key, the foot's horizontal offset from its capture carried through (no jump at a stance's end): in a stance
        # the contact point held where the foot stands (captured place plus the carried offset), then between stances the
        # offset let go, at most 6 cm/s while the foot stays on the ground (a slide a real foot does not make) and quickly
        # once it lifts (the swing takes it up)
        stance_of = {}
        for k0, k1 in st:
            if k1 - k0 >= 2:
                for k in range(k0, k1 + 1): stance_of[k] = (k0, k1)
        hoff = lambda k: ((heel[k, 1] - fl[0]) - (ball[k, 1] - fl[1])) * 100 > PL.ROLL_CM     # the heel off (plant.py's rule)
        pivot = {}     # B67 P1': per stance, u* of the heel-ball line's point the capture keeps stillest (reach from the first key)
        for k0, k1 in st:
            if k1 - k0 >= 2:
                h_, b_ = heel[k0:k1 + 1], ball[k0:k1 + 1]; best = None
                for i in range(21):
                    u = i * 0.05; q = h_ + u * (b_ - h_)
                    r = float(np.max(np.linalg.norm((q - q[0])[:, [0, 2]], axis=1)))
                    if best is None or r < best[1] - 1e-9: best = (u, r)
                pivot[(k0, k1)] = best
        roll = {}     # B67 P1'b: per stance that ends before the clip, the roll-off key and the end the hold hands over to
        if P1B:
            for k0, k1 in st:
                if k1 - k0 < 2 or k1 >= n - 1: continue
                HH = (heel[k0:k1 + 1, 1] - heel[k0, 1]) * 100; BB = (ball[k0:k1 + 1, 1] - ball[k0, 1]) * 100
                down = np.where((HH <= ROLLOFF_CM) & (BB <= ROLLOFF_CM))[0]
                ks = k0 + (int(down[-1]) if len(down) else 0)
                if ks < k1: roll[(k0, k1)] = (ks, 'ball' if (ball[k1, 1] - fl[1]) <= (heel[k1, 1] - fl[0]) else 'heel')
        carried = set()
        if PLAN and not first and s in (PLANSTATE['plan'] or {}):
            # B67 PLAN: a stance overlapping one of the capture's keeps the capture's u* and roll-off (the hand-over at this
            # stance's first key if the capture's falls before it, none if after its last)
            cp = PLANSTATE['plan'][s]
            for k0, k1 in st:
                if k1 - k0 < 2: continue
                ov = [(min(k1, b) - max(k0, a) + 1, (a, b)) for (a, b) in cp['u'] if min(k1, b) >= max(k0, a)]
                if not ov: continue
                src = max(ov)[1]; carried.add((k0, k1))
                pivot[(k0, k1)] = (cp['u'][src], pivot[(k0, k1)][1]); roll.pop((k0, k1), None)
                r_ = cp['roll'].get(src)
                if r_ is not None and r_[0] < k1: roll[(k0, k1)] = (max(k0, r_[0]), r_[1])
        if PLAN and first: PLANSTATE['plan'][s] = {'u': {kk: v[0] for kk, v in pivot.items()}, 'roll': dict(roll)}
        if P1: rec.setdefault('pivots', {})[s] = {f'{a}-{b}': dict({'u': round(v[0], 2), 'reach_cm': round(v[1] * 100, 2)},
                                                                   **({'rolloff_key': roll[(a, b)][0], 'rolloff_to': roll[(a, b)][1]} if (a, b) in roll else {}),
                                                                   **({'from_capture': True} if (a, b) in carried else {}))
                                                  for (a, b), v in pivot.items()}
        off = np.zeros(3); held, mode, cur = None, None, None; dev, spots, start = {}, {}, {}
        HJ = np.array(hipj[s]); LL = np.array(legl[s])
        if B89_PB: LL = np.maximum(LL, PLANSTATE['dcap'][s])
        hgt = np.minimum(heel[:, 1] - fl[0], ball[:, 1] - fl[1]) * 100
        stand = {}; last = None     # (stances of one standing, the foot not lifted between them (at most 2 keys, under STILL_CM), share the first one's spot)
        for x in sorted(set(stance_of.values())):
            if last is not None and x[0] - last[1] <= 3 and hgt[last[1]:x[0] + 1].max() < STILL_CM: stand[x] = stand[last]
            else: stand[x] = [x, x[1]]
            stand[x][1] = x[1]; last = x
        k = -1
        while k + 1 < n:
            k += 1
            if k in stance_of and not (skip and k in skip):
                if stance_of[k] != cur:
                    cur = stance_of[k]; held, mode = None, None
                    if cur not in start: start[cur] = off.copy()     # (the offset the stance begins with)
                bdown = (ball[k, 1] - fl[1]) * 100 < PL.ROLL_CM or (ball[k, 1] - fl[1]) <= (heel[k, 1] - fl[0])
                if mode is None:
                    mode = 'ball' if bdown else 'heel'
                    if P1 and bdown and not hoff(k) and cur in pivot and pivot[cur][0] < 1.0:   # a flat start: the capture's pivot
                        mode = 'pt'; pl = hl + pivot[cur][0] * (bl - hl)
                if mode == 'pt' and bdown and hoff(k):     # the heel comes off: the held point hands over to the ball
                    held = (held + R_[k] @ (bl - pl)) if held is not None else None
                    mode = 'ball'
                if mode == 'pt' and cur in roll and k >= roll[cur][0]:     # (B67 P1'b: the roll-off; its heel stays the heel)
                    held = (held + R_[k] @ ((bl if roll[cur][1] == 'ball' else hl) - pl)) if held is not None else None
                    mode = 'ball' if roll[cur][1] == 'ball' else 'rheel'
                if mode == 'heel' and bdown:
                    held = (held + R_[k] @ (bl - hl)) if held is not None else None
                    mode = 'ball'
                if held is None: held = (heel[k] if mode in ('heel', 'rheel') else ball[k] if mode == 'ball' else heel[k] + pivot[cur][0] * (ball[k] - heel[k])) + off
                _c = (hl if mode in ('heel', 'rheel') else bl if mode == 'ball' else pl)
                hk = held + spots[cur] if stand[cur][0] == cur and cur in spots else held
                if B89_PA: hk = hk.copy(); hk[1] = (A_[k] + R_[k] @ _c)[1]     # (B89 P-A: the held point's height as captured at this key)
                tgt[s][k] = hk - R_[k] @ _c
                if reach and stand[cur][0] not in spots:
                    # its swing is carried to the new spot (smoothstep over its last keys, at most REACH_LEAD); none within the range: it stays as captured
                    dev[k] = tgt[s][k].copy(); f0 = stand[cur][0]
                    if k == stand[cur][1]:
                        sh, info_ = _reach_spot(dev, A_, HJ, LL, max(pivot[x][1] for x in stand if stand[x][0] == f0)); dev = {}
                        if info_['worst_excess_cm'][1] > 0.1: info_['left'] = True; sh = np.zeros(3)
                        spots[f0] = sh; rec.setdefault('hold', {}).setdefault(s, []).append(dict(info_, stance=[int(f0[0]), int(cur[1])]))
                        if sh.any():
                            a = f0[0]; j = a - 1; m = 0
                            while j >= 0 and j not in stance_of and m < REACH_LEAD: j -= 1; m += 1
                            for i in range(1, m + 1):
                                w = 1.0 - i / (m + 1.0); w = w * w * (3.0 - 2.0 * w); q = a - i
                                tgt[s][q] = (tgt[s][q] if tgt[s][q] is not None else A_[q].copy()) + sh * w
                            off = start[f0].copy(); k = a - 1; cur = None; continue     # the standing once more, on that spot
                if mode == 'pt': piv[s][k] = (hk + R_[k] @ (bl - pl), 'ball')     # (P1': out of reach, the foot rises on its ball)
                else: piv[s][k] = (hk.copy(), 'heel' if mode == 'rheel' else mode)
                off = tgt[s][k] - A_[k]; off[1] = 0.0
            else:
                cur = None
                step = (0.06 if hgt[k] < STILL_CM else 1.5) / fps
                mag = float(np.linalg.norm(off))
                if mag > 1e-5:
                    off = off * (max(0.0, mag - step) / mag)
                    tgt[s][k] = A_[k] + off
    for k in range(n):
        if tgt['Left'][k] is None and tgt['Right'][k] is None: continue
        rig.pose(rows[k])
        for s in ('Left', 'Right'):
            if tgt[s][k] is None: continue
            R0 = rig.wrot(s + 'Foot'); T = from_file(tgt[s][k])
            shift = (T - rig.head(s + 'Foot')).length
            rec['max_shift_cm'] = max(rec['max_shift_cm'], round(shift * 100, 2))
            H = rig.head(s + 'UpperLeg')
            L = ((rig.head(s + 'LowerLeg') - H).length + (rig.head(s + 'Foot') - rig.head(s + 'LowerLeg')).length) * 0.998
            if B89_PB: L = max(L, PLANSTATE['dcap'][s][k])     # (B89 P-B: never bend a leg the capture holds straighter)
            if (T - H).length > L and piv[s][k] is not None:
                # out of the leg's reach (a lunge, a strike's drive): the foot turned about its held point, the heel rising
                # off a held ball (to 35°) or the toes off a held heel (to 20°), just enough to bring the ankle in (plant.py's
                # pitch, as a real foot rolls)
                P = from_file(piv[s][k][0]); lim = 35.0 if piv[s][k][1] == 'ball' else 20.0
                axis = (T - P).cross(H - P)
                if axis.length > 1e-8:
                    axis.normalize(); lo_, hi_ = 0.0, math.radians(lim)
                    if (Quaternion(axis, hi_) @ (T - P) + P - H).length <= L:
                        for _ in range(24):
                            mid = 0.5 * (lo_ + hi_)
                            if (Quaternion(axis, mid) @ (T - P) + P - H).length <= L: hi_ = mid
                            else: lo_ = mid
                    q = Quaternion(axis, hi_); T = q @ (T - P) + P; R0 = q @ R0
                    rec['foot_pitched_keys'] += 1; rec['foot_pitched_max_deg'] = max(rec['foot_pitched_max_deg'], round(math.degrees(hi_), 1))
            miss = rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', T, knee_pole(rig, s, rows[k]))     # (B67 P2)
            if miss > 0.002: rec['out_of_reach_keys'] += 1
            rig.set_wrot(s + 'Foot', R0)
            rec['held_keys'] += 1
        rows[k] = rig.capture()
    return rec


# B74 (main, 2026-12-19, SWING): a foot the plant record lifts but the capture drags along or through the floor is given a real
# swing. A drag: a record-lifted span (the clip's last plant pass) with a key whose lower sole point (heel or ball, plant.sole_points
# on their own floors; the toe tip left out: the captured toes do not bend at toe-off, so a rigid tip is under the floor in normal
# walking too) moves faster than SWING_MS while under SWING_UNDER_CM (main's criterion: 0 of the actors' 12 normal walking swings).
# A span turning more than SWING_PIVOT_DEG about the vertical with its ball within 2 cm is a pivot, left as captured.
SWING = os.environ.get('SF_SWING', '1') != '0'     # (SF_SWING=0: build7b's feet, for comparison)
SWING_MS, SWING_UNDER_CM, SWING_STILL_MS = 0.30, -0.5, 0.10
SWING_PIVOT_DEG, SWING_PIVOT_BALL_CM = 30.0, 2.0
SWING_CLEAR_CM = 1.1     # minimum toe clearance in swing, the sources' lower bound (Schulz 2011 1.11; Winter 1992 1.29; Moosabhoy 2006 1.9 cm)
SWING_PER_CM = 0.023     # the arc's peak per cm of the foot's path: the actors' own walking swings (pooled median, 12 swings)
SWING_PITCH_DEG_S = 487.0     # (main's ruling ii) the most the peel or landing turn changes per second: the p99 foot pitch rate of the
# same walking swings (183 key steps; p50 252, max 555 deg/s); a run too short to peel and land within it gets what it allows


def _rotm(a, t):
    a = a / max(np.linalg.norm(a), 1e-12); K_ = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + math.sin(t) * K_ + (1 - math.cos(t)) * (K_ @ K_)


def _pitch_to(heel, ball, piv_heel, target):
    """The turn (axis, angle) about the foot's lateral axis through the ball (or the heel) that sets heel_y - ball_y to target."""
    f = PL._flat(ball - heel); f /= max(np.linalg.norm(f), 1e-9); a = np.cross(np.array([0.0, 1.0, 0.0]), f)
    v = heel - ball; x, y = float(v @ f), float(v[1]); r = math.hypot(x, y); phi = math.atan2(y, x)
    s_ = math.asin(max(-1.0, min(1.0, target / max(r, 1e-9)))); best = None
    for t in (s_ - phi, math.pi - s_ - phi, phi - s_, phi - math.pi + s_):     # (both branches, both senses: the smallest turn that does it)
        t = (t + math.pi) % (2 * math.pi) - math.pi
        if abs((_rotm(a, t) @ v)[1] - target) < 1e-7 and (best is None or abs(t) < abs(best)): best = t
    return a, (best or 0.0)


def swing_drags(rig, rows, fps, rec, name=''):
    """B74: each drag span's motion runs that dip to or under the floor (k0 the last key at rest before the run, k1 its arrival;
    at rest = the lower sole point under SWING_STILL_MS, measures.soles' still rule) get a swing; k0, k1 and every other key
    stay as they are. Per run, u = (k - k0) / (k1 - k0):
      the horizontal path and timing are the capture's (the lift is vertical; a peel or landing turn keeps its pivot's place);
      lift-off: at k0 + 1 the heel at least ROLL_CM over the ball (the plant's heel-off rule), else the foot turned about the
      ball to it, eased out to mid-swing (the heel rises first, the ball leaves last);
      swing: the lower sole point at least P sin(pi u), P = max(SWING_CLEAR_CM, SWING_PER_CM x the ball's path in cm), the
      capture kept where it is higher;
      landing: at k1 - 1 ball first for a step backward of the body's front (heel ROLL_CM over the ball, turned about the
      ball), heel first forward (ball ROLL_CM over the heel, turned about the heel), lateral flat or ball first (the heel no
      more than ROLL_CM under the ball), eased in from mid-swing; the quadrant of the step's displacement against the front;
      the leg by two-bone IK to the new ankle with the knee pole (K-POLE), the foot's turn set; hips and the other foot untouched.
    Returns the record (None when no run changed)."""
    if not SWING or not rec or 'stances' not in rec: return None
    fin = rec.get('third_pass', rec)['stances']; n = len(rows); out = {}; R_CM = PL.ROLL_CM
    for s in ('Left', 'Right'):
        A_, B_, R_ = [], [], []
        for r in rows:
            rig.pose(r); A_.append(to_file(rig.head(s + 'Foot'))); B_.append(to_file(rig.head(s + 'Toes'))); R_.append(rot_file(rig.wrot(s + 'Foot')))
        A_, B_, R_ = np.array(A_), np.array(B_), np.array(R_)
        heel, ball, hl, bl = PL.sole_points(A_, B_, R_, fps); fl = PL.sole_floors(heel, ball)
        H = np.stack([(heel[:, 1] - fl[0]) * 100, (ball[:, 1] - fl[1]) * 100], 1); low = H.min(1); wh = H.argmin(1)
        PT = np.stack([heel, ball], 1); v = np.zeros(n)
        for k in range(1, n): v[k] = np.linalg.norm((PT[k, wh[k]] - PT[k - 1, wh[k]])[[0, 2]]) * fps
        if n > 1: v[0] = v[1]
        on = np.zeros(n, bool)
        for a_, b_ in fin[s]: on[a_:b_ + 1] = True
        spans, i = [], 0
        while i < n:
            if on[i]: i += 1; continue
            j = i
            while j < n and not on[j]: j += 1
            spans.append((i, j - 1)); i = j
        for a_, b_ in spans:
            ks = np.arange(a_, b_ + 1)
            if not np.any((v[ks] > SWING_MS) & (low[ks] < SWING_UNDER_CM)): continue
            kb = ks[H[ks, 1] <= SWING_PIVOT_BALL_CM]
            if len(kb) > 1:
                fv = (ball - heel)[kb]; yw = np.unwrap(np.arctan2(fv[:, 0], fv[:, 2])); yr = math.degrees(float(yw.max() - yw.min()))
                if yr > SWING_PIVOT_DEG: print('B74 pivot', name, s, a_, b_, round(yr, 1)); continue
            runs, k = [], a_
            while k <= b_:
                if v[k] < SWING_STILL_MS or k == 0: k += 1; continue
                j = k
                while j + 1 <= b_ and v[j + 1] >= SWING_STILL_MS: j += 1
                runs.append((k - 1, j)); k = j + 1
            for k0, k1 in runs:
                N = k1 - k0
                if N < 2: print('B74 no-interior', name, s, a_, b_, k0, k1); continue
                if low[k0 + 1:k1].min() > 0.0: continue
                path = float(np.sum(np.linalg.norm(np.diff(ball[k0:k1 + 1][:, [0, 2]], axis=0), axis=1))) * 100
                P = max(SWING_CLEAR_CM, SWING_PER_CM * path)
                rig.pose(rows[k1]); fr = to_file(kpole_front(rig) if KPOLE.get('front') is not None else FRONT); fr = PL._flat(fr)
                dp = PL._flat(ball[k1] - ball[k0]); c = float(dp @ fr) / max(1e-9, np.linalg.norm(dp) * np.linalg.norm(fr))
                way = 'lateral' if np.linalg.norm(dp) < 1e-3 else ('forward' if c >= math.cos(math.pi / 4) else ('backward' if c <= -math.cos(math.pi / 4) else 'lateral'))
                dfl = fl[0] - fl[1]
                # lift-off (at k0 + 1, about the ball) and landing (at k1 - 1, after the lift-off's share there) turns
                he, ba = heel[k0 + 1], ball[k0 + 1]
                pe = (None, 0.0) if (he[1] - ba[1]) - dfl >= R_CM / 100 else _pitch_to(he, ba, False, dfl + R_CM / 100)
                km = k0 + 0.5 * N
                we = lambda k: 1.0 - smooth((k - (k0 + 1)) / max(1.0, km - (k0 + 1)))
                wl = lambda k: 1.0 - smooth(((k1 - 1) - k) / max(1.0, (k1 - 1) - km))
                def capped(turn, w):     # (ruling ii: the turn's largest change per key, 0 at k0 and k1, within the cap)
                    if turn[0] is None: return turn
                    sq = [0.0] + [turn[1] * w(k) for k in range(k0 + 1, k1)] + [0.0]
                    st = max(abs(sq[i + 1] - sq[i]) for i in range(len(sq) - 1)) * fps
                    return (turn[0], turn[1] * min(1.0, math.radians(SWING_PITCH_DEG_S) / max(st, 1e-12)))
                pe = capped(pe, we)
                def turned(k, early):
                    Q = np.eye(3); he_, ba_ = heel[k].copy(), ball[k].copy(); an_ = A_[k].copy()
                    if pe[0] is not None and early:
                        Q1 = _rotm(pe[0], pe[1] * we(k)); he_ = Q1 @ (he_ - ba_) + ba_; an_ = Q1 @ (an_ - ba_) + ba_; Q = Q1
                    return Q, he_, ba_, an_
                _, he, ba, _ = turned(k1 - 1, True)
                d_ = (he[1] - ba[1]) - dfl
                if way == 'forward': pl = (None, 0.0) if -d_ >= R_CM / 100 else _pitch_to(he, ba, True, dfl - R_CM / 100)
                elif way == 'backward': pl = (None, 0.0) if d_ >= R_CM / 100 else _pitch_to(he, ba, False, dfl + R_CM / 100)
                else: pl = (None, 0.0) if d_ >= -R_CM / 100 else _pitch_to(he, ba, False, dfl - R_CM / 100)
                pl = capped(pl, wl)
                lmax, miss_n = 0.0, 0
                for k in range(k0 + 1, k1):
                    u = (k - k0) / N
                    Q, he, ba, an_ = turned(k, True)
                    if pl[0] is not None:
                        Q2 = _rotm(pl[0], pl[1] * wl(k)); pv = he if way == 'forward' else ba
                        he = Q2 @ (he - pv) + pv; ba = Q2 @ (ba - pv) + pv; an_ = Q2 @ (an_ - pv) + pv; Q = Q2 @ Q
                    lo = min((he[1] - fl[0]) * 100, (ba[1] - fl[1]) * 100)
                    lift = max(0.0, P * math.sin(math.pi * u) - lo) / 100
                    an_ = an_ + np.array([0.0, lift, 0.0]); lmax = max(lmax, lift * 100)
                    rig.pose(rows[k])
                    # (the file frame's turn carried into Blender's: rot_file's B2F^T Q B2F)
                    B2F = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float); Qb = B2F.T @ Q @ B2F
                    qb = Matrix(tuple(tuple(float(x) for x in row) for row in Qb)).to_quaternion()
                    R0 = qb @ rig.wrot(s + 'Foot')
                    miss = rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', from_file(an_), knee_pole(rig, s, rows[k]))
                    if miss > 0.002: miss_n += 1
                    rig.set_wrot(s + 'Foot', R0)
                    rows[k] = rig.capture()
                r_ = dict(span=[int(a_), int(b_)], run=[int(k0), int(k1)], way=way, path_cm=round(path, 2), peak_cm=round(P, 3),
                          lift_max_cm=round(lmax, 3), peel_deg=round(math.degrees(pe[1]), 2), land_deg=round(math.degrees(pl[1]), 2), out_of_reach_keys=miss_n)
                out.setdefault(s, []).append(r_); print('B74 swing', name, s, json.dumps(r_))
    return out or None


def velocity(P, fps):
    V = []
    for i in range(len(P)):
        a, b = P[max(0, i - 1)], P[min(len(P) - 1, i + 1)]
        V.append((b - a) * (fps / max(1, min(len(P) - 1, i + 1) - max(0, i - 1))))
    return V


class Track:
    """The weapon and the hands' targets per key, for the json (Unity axes, the clip's own space and the chest's frame)."""

    def __init__(self, model, mode, main, off):
        self.model, self.mode, self.main, self.off = model, mode, main, off
        self.keys = []

    def add(self, rig, W, w_main, w_off, off_target=None):
        o, f, u = W
        cq = rig.rel('UpperChest'); ch = rig.head('UpperChest'); ci = cq.inverted()
        U = lambda v: [round(-v.x, 4), round(v.z, 4), round(-v.y, 4)]          # Blender world -> Unity's axes
        k = {'grip_main': U(o), 'fwd': U(f), 'up': U(u), 'w_main': round(w_main, 3), 'w_off': round(w_off, 3),
             'grip_main_chest': U(ci @ (o - ch)), 'fwd_chest': U(ci @ f), 'up_chest': U(ci @ u)}
        if off_target is not None: k['grip_off'] = U(off_target); k['grip_off_chest'] = U(ci @ (off_target - ch))
        self.keys.append(k)

    def json(self):
        return {'mode': self.mode, 'model': self.model, 'main_grip': self.main, 'off_grip': self.off, 'keys': self.keys,
                'axes': "Unity's (+X the body's right, +Y up, +Z the clip's forward), metres; *_chest: in the UpperChest's frame "
                        "(its rotation from the T-pose bind), from its joint; w_main / w_off: the hand on its grip (1) or free (0)"}


def weapon_frame_from_hands(rig, model, u_prev=None, f_prev=None):
    """A two-handed weapon's frame from the clip's own hands: its line from the main palm to the off palm (the mimed grip),
    rolled as the main hand's grip says at the first key and carried from key to key after it (the roll transported along
    the line: a roll read afresh from a mimed hand each key flipped the grip over in a fast swing); None where the hands are
    under 4 cm apart."""
    pm, po = rig.palm('Right'), rig.palm('Left')
    n, a = rig.palm_frame('Right')
    if (po - pm).length < 0.06:
        # the hands together (a batter's): the line kept from the key before, or the main hand's own across
        if f_prev is None: return None
        f = f_prev.copy()
    else:
        # the line runs toward the weapon's head: from the main palm on to the off one (a long gun's fore-end lies ahead), or,
        # where the off hand holds the butt (grip_off behind the main grip), from the off palm on to the main one
        f = (pm - po).normalized() if weapon(model).get('grip_off', (0, 0, 1))[2] < 0 else (po - pm).normalized()
    u0 = u_prev if u_prev is not None else (a.cross(n) if main_grip(model) == 'HammerGrip' else a)
    u = u0 - f * u0.dot(f)
    if u.length < 1e-3: u = UP - f * UP.dot(f)
    return (pm, f, u.normalized())


def shoulder_frame(rig, model, aim_dir=None):
    """A long gun mounted in the main shoulder's pocket (S2): the butt in the pocket (the joint, a quarter of the way in toward
    the upper chest, 4 cm ahead, 2 cm down), the line toward the mimed off palm (or `aim_dir`), the top up."""
    pts = weapon(model)
    sr = rig.head('RightUpperArm'); ch = rig.head('UpperChest')
    _, _, right, up, ahead = rig.body_frame()
    pocket = sr + (ch - sr) * 0.25 + ahead * 0.04 - UP * 0.02
    if aim_dir is None:
        po = rig.palm('Left'); aim_dir = (po - pocket)
    f = aim_dir.normalized()
    u = (UP - f * UP.dot(f)).normalized()
    b = pts.get('butt', (0.0, 0.05, -0.29))
    r = f.cross(u)
    o = pocket - (r * b[0] + u * b[1] + f * b[2])
    return (o, f, u)


def fit_reach(rig, W, model, most=0.985):
    """A two-handed weapon whose grip_off lies beyond `most` of the off arm's reach (an actor's short arms, a long fore-end):
    the gun slid back along its line (the butt deeper into the pocket, the main hand with it) by up to 5 cm, then its line
    turned in toward the off shoulder by up to 8°, as a shooter with short arms blades and tucks the gun."""
    go = weapon(model).get('grip_off')
    if go is None: return W
    sl, reach = rig.head('LeftUpperArm'), most * rig.arm_len('Left')
    dist = lambda W_: (rig.wrist_for('Left', wpoint(W_, go), *grip_frame(W_, off_grip(model))) - sl).length
    o, f, u = W
    d = dist(W) - reach
    if d <= 0: return W
    o = o - f * min(0.08, d + 0.003); W = (o, f, u)
    if dist(W) <= reach: return W
    best = W
    # turned in toward the off side (to 15°), dropped (to 15°), canted (to 30°): the first, then the least, that brings it in
    # reach (a shooter leaning out of cover cants and drops the gun toward the off hand)
    for axis, top in ((UP.copy(), 15), (f.cross(UP).normalized() if f.cross(UP).length > 1e-6 else LEFT.copy(), 15), (f.copy(), 30)):
        for deg in range(1, top + 1):
            for sgn in (1.0, -1.0):
                q = Quaternion(axis, sgn * math.radians(deg)); f2 = (q @ best[1]).normalized(); u2 = (q @ best[2]).normalized()
                W2 = (o, f2, u2)
                if dist(W2) <= reach: return W2
        cand = [(o, (Quaternion(axis, sg * math.radians(top)) @ best[1]).normalized(), (Quaternion(axis, sg * math.radians(top)) @ best[2]).normalized()) for sg in (1.0, -1.0)]
        c = min(cand, key=dist)
        if dist(c) < dist(best): best = c
    return best


def hold_frame(rig, hold, model, reload_w=0.0, pitch_add=0.0):
    """Core CombatMotion.PlaceHold for this actor: the grip in shares of the main arm's reach in the shoulders' frame, the
    weapon's line turned by the hold, turned further across (5° at a time, to 15°) and then moved just enough to bring
    grip_off within 0.95 of the off arm's reach. reload_w blends toward the reload hold."""
    pitch, across, g = HOLDS[hold]
    if reload_w > 0:
        rp, ra, rg = HOLDS['PistolReload' if model in ('pistol', 'revolver') else 'LongGunReload']
        pitch += (rp - pitch) * reload_w; across += (ra - across) * reload_w; g = tuple(x + (y - x) * reload_w for x, y in zip(g, rg))
    pitch += pitch_add
    sr, sl, right, up, ahead = rig.body_frame()
    fr = (sr, right, up, ahead)
    reach, oreach = rig.reach('Right'), rig.reach('Left')
    grip = sr + wvec(fr, [x * reach for x in g])
    pts = weapon(model)
    go = pts.get('grip_off')
    if go is None and model in ('pistol', 'revolver'): go = PISTOL_SUPPORT_AT
    line = across
    most = 0.93 * rig.arm_len('Left')
    wr = lambda g_, f_, u_: rig.wrist_for('Left', wpoint((g_, f_, u_), go), *grip_frame((g_, f_.normalized(), u_.normalized()), off_grip(model)))
    for extra in (0, 5, 10, 15):
        line = across + extra
        f = wvec(fr, hold_turn(pitch, line, (0, 0, 1))); u = wvec(fr, hold_turn(pitch, line, (0, 1, 0)))
        if go is None or (wr(grip, f, u) - sl).length <= most: break
    if go is not None:
        gap = wr(grip, f, u) - sl
        if gap.length > most: grip = grip + gap * ((most - gap.length) / gap.length)
    return (grip, f.normalized(), u.normalized())


def hold_hands(rig, W, model, w_off=1.0, off_target=None, off_rot=None, pole_main=None, pole_off=None, warm=False):
    """Both hands on the weapon frame W: the main palm on grip_main, the off palm on grip_off (or the pistol's support)."""
    sr, sl, right, up, ahead = rig.body_frame()
    n, a = grip_frame(W, main_grip(model))
    miss_m = rig.put_palm('Right', W[0], n, a, pole_main if pole_main is not None else (-UP * 0.3 + right * 0.15 - ahead * 0.1), warm=warm)
    # the weapon rides the main hand (as the game attaches it to the palm): where the grip lay beyond the arm's reach, the
    # weapon is where the palm got to (the shortfall is recorded), and the off hand goes to grip_off from there
    if miss_m > 0.0: W = (rig.palm('Right'), W[1], W[2])
    hold_hands.last_W = W
    pts = weapon(model)
    go = pts.get('grip_off') or (PISTOL_SUPPORT_AT if model in ('pistol', 'revolver') else None)
    tgt = off_target if off_target is not None else (wpoint(W, go) if go is not None else None)
    miss_o = 0.0
    if tgt is not None and w_off > 0:
        on, oa = off_rot if off_rot is not None else grip_frame(W, off_grip(model))
        miss_o = rig.put_palm('Left', tgt, on, oa, pole_off if pole_off is not None else (-UP * 0.3 - right * 0.15), w_off, warm=warm)
    return tgt, miss_m, miss_o


def smooth(t):
    t = max(0.0, min(1.0, t)); return t * t * (3.0 - 2.0 * t)


# B70 (main, 2026-12-19, step-3 ruling 3 as amended after the truth check): the arm IK's elbow pole in op_grip is the NEAREST-
# ELBOW one: the capture's upper arm (E - S, the posed row before IK), whose part across the key's IK line S -> T sets the plane
# (for a target T the elbow can only lie on a circle about S -> T; its nearest point to the captured elbow lies along that part).
# Where that part is too short for its direction to be read (the captured upper arm nearly along S -> T), the previous key's
# plane is carried. The floor: a capture's joint centres carry about 1 cm of marker/joint noise; noise of ELBOW_NOISE_M across
# a part h turns the plane's direction by atan(noise / h); the plane is read only where that stays within ELBOW_PLANE_DEG
# (5 deg): h >= 0.01 / tan 5 deg = 11.4 cm.
# B70 (main, 2026-12-19, ruling 4.2): not a hard switch (it added ~3 deg of roll in one key where h crossed the floor): the carried
# plane is slerped onto the read plane with weight smoothstep over h from the floor (11.4 cm, plane noise 5 deg) to twice it
# (22.8 cm, 2.5 deg): the weight follows how far the read plane can be trusted; at and above 22.8 cm the read plane alone.
ELBOW_NOISE_M = 0.01
ELBOW_PLANE_DEG = 5.0
# B70 (main, 2026-12-19): op_arc's clearance turn eased over the keys within CLEAR_EASE_S of each key that needs it. A person keeps a
# blade off their own body by turning the wrist ahead of the moment it would touch and back after, not in one frame: over 0.2 s
# each side (smoothstep, peak slope 1.5 / 0.2 s) the clearance's own turning rate is at most 7.5 x its angle per second, 340
# deg/s for the 45 deg top (11 deg a key at 30 fps), well inside a voluntary wrist turn (the clip QA's ceiling ~1500 deg/s),
# and the lead is of the order of anticipatory grip and posture adjustments (0.1-0.2 s)
CLEAR_EASE_S = 0.2
# B70 (main, 2026-12-19, ruling 4.1): op_grip's C1 clearance eased the same way (it was switched per key, a retry turning the gun
# out for that key alone: the wrist rose 1.2-1.6 cm for one key). GRIP_C1_GAP: op_grip's own C1 check, the gap at which it turns
# the gun out (clear_body then clears to 2 cm); a key's floor under a neighbour's eased turn.
GRIP_C1_GAP = 0.005


def grip_gap(rig, W, model):
    return min(trunk_gap(rig, W[0], W[1], model, W[2]), head_gap(rig, W[0], W[1], model, W[2]))


def frame_turn(W, W2):
    """The turn (axis, angle) that takes W's line frame (f, u) onto W2's (op_arc's turn_of)."""
    fq = lambda f_, u_: Matrix((f_, u_, f_.cross(u_))).transposed().to_quaternion()
    q = fq(W2[1], W2[2]) @ fq(W[1], W[2]).inverted()
    if q.w < 0: q = -q
    return (q.axis.copy(), q.angle) if q.angle > 1e-9 else (None, 0.0)


def frame_eased(W, e):
    """W turned about its grip by the turn e (op_arc's eased)."""
    if e[0] is None: return W
    q = Quaternion(e[0], e[1]); return (W[0], (q @ W[1]).normalized(), (q @ W[2]).normalized())


def chest_elbows(rig):
    """(B70 trace) both elbows (LowerArm joints) from the UpperChest joint in the UpperChest's frame (its turn from the bind),
    in the dump's file axes (m)."""
    Ci = rig.rel('UpperChest').inverted(); o = rig.head('UpperChest')
    return {s: [round(float(x), 5) for x in to_file(Ci @ (rig.head(s + 'LowerArm') - o))] for s in ('Left', 'Right')}


def elbow_poles(rig, rows, targets):
    """Per side, per key: the IK pole: the captured upper arm E - S (the posed rows, before any IK) where its part across S -> T
    (T: the key's wrist target, `targets[side][k]`) is at least the floor (ELBOW_NOISE_M / tan ELBOW_PLANE_DEG); under it, the
    last readable key's E - S carried in the upper chest's frame (before the first readable key: the first readable key's,
    carried back the same way; an arm never readable: its own E - S). Returns ({side: [pole]}, {side: {keys, carried,
    carried_back, readable, part_min_cm, carried_keys}})."""
    n = len(rows); raw = {'Left': [], 'Right': []}
    h_min = ELBOW_NOISE_M / math.tan(math.radians(ELBOW_PLANE_DEG)); h_hi = 2.0 * h_min
    for k in range(n):
        rig.pose(rows[k]); Cq = rig.wrot('UpperChest')
        for s in raw:
            S_, E = rig.head(s + 'UpperArm'), rig.head(s + 'LowerArm')
            u = targets[s][k] - S_
            part = (E - S_) - u.normalized() * (E - S_).dot(u.normalized()) if u.length > 1e-9 else (E - S_)
            raw[s].append((E - S_, part.length, Cq.copy()))
        if os.environ.get('B70_TRACE'): print('B70E', getattr(rig, '_b70_name', ''), k, json.dumps(chest_elbows(rig)))
    poles, info = {}, {}
    for s, L in raw.items():
        good = [k for k, (_, h, _) in enumerate(L) if h >= h_min]
        poles[s] = []; carried = []; band = []; nb = 0
        if not good:
            poles[s] = [o.copy() for (o, _, _) in L]
        else:
            # (ruling 4.2: each key's pole is the previous key's pole carried in the upper chest's frame, slerped onto the key's
            # own reading by w = smoothstep((h - floor) / floor); before the first key at the floor, that key's reading carried back)
            prev = L[good[0]][2].inverted() @ L[good[0]][0].normalized()
            for k, (o, h, Cq) in enumerate(L):
                w = smooth((h - h_min) / (h_hi - h_min)) if h >= h_min else 0.0
                if w >= 1.0:
                    p = o.copy()
                else:
                    c = Cq @ prev
                    if w <= 0.0:
                        p = c; carried.append(k)
                        if k < good[0]: nb += 1
                    else:
                        try: p = c.slerp(o.normalized(), w)
                        except ValueError: p = o.normalized() if w >= 0.5 else c
                        band.append([k, round(h * 100, 2), round(w, 3)])
                poles[s].append(p); prev = Cq.inverted() @ p.normalized()
        info[s] = {'keys': n, 'carried': len(carried) if good else 0, 'carried_back': nb, 'readable': len(good),
                   'read_full': sum(1 for x in L if x[1] >= h_hi) if good else 0, 'band': len(band),
                   'part_min_cm': round(min(x[1] for x in L) * 100, 2) if L else None, 'carried_keys': carried if good else [],
                   'band_keys': band}
    return poles, info


def op_grip(rig, rows, d, fps):
    """Captured two-handed clips: the weapon on the mimed hands (OffHand), or mounted in the shoulder (Shoulder: S2)."""
    ik = d['ik']; model = ik['model']; n = len(rows)
    tr = Track(model, ik['mode'], main_grip(model), off_grip(model)); miss = []; moved = []; u_prev = None; f_prev = None
    # B70: each key's weapon frame first (it reads only the posed row and the frame before: no IK), so that the elbow poles
    # (elbow_poles) know every key's wrist targets before the hands are placed
    Ws_ = []; targets = {'Left': [], 'Right': []}
    go = weapon(model).get('grip_off') or (PISTOL_SUPPORT_AT if model in ('pistol', 'revolver') else None)
    for k in range(n):
        rig.pose(rows[k]); t = k / fps
        Wh = weapon_frame_from_hands(rig, model, u_prev, f_prev)
        if ik['mode'] == 'Shoulder':
            Ws = shoulder_frame(rig, model)
            w = 1.0
            if ik.get('from_s') is not None: w = smooth((t - (ik['from_s'] - 0.3)) / 0.3)
            if ik.get('to_s') is not None: w = 1.0 - smooth((t - ik['to_s']) / 0.3)
            if Wh is None or ik.get('from_s') is not None or ik.get('to_s') is not None:
                Wh = hold_frame(rig, 'LongGunReady', model)     # a raise from (a lower to) the low ready, not the mimed hands
            if w >= 1.0: W = Ws
            elif w <= 0.0: W = clear_body(rig, Wh, model)
            else:
                f = Wh[1].slerp(Ws[1], w) if hasattr(Wh[1], 'slerp') else (Wh[1].lerp(Ws[1], w)).normalized()
                f = f.normalized(); u = Wh[2].lerp(Ws[2], w); u = (u - f * u.dot(f)).normalized()
                W = clear_body(rig, (Wh[0].lerp(Ws[0], w), f, u), model)
        else:
            # the captured two-handed swing: the haft on the actor's own two hands; nothing moved to clear the body: a
            # capture whose line passes through it fails the clip QA
            W = Wh if Wh is not None else hold_frame(rig, 'ClubReady', model)
        if ik['mode'] != 'OffHand':
            W = fit_reach(rig, W, model)
        # the last resort: the gun (B70, main 2026-12-19: in OffHand mode too, the haft) moved just into both arms' reach (grip_off
        # sits at the model's fixed place on the haft, which a mimed off hand need not reach: club_overhead's WG2), as Shoulder
        # mode and op_arc's club do
        W, _ = fit_two_hands(rig, W, model, most=0.985)
        u_prev = W[2].copy(); f_prev = W[1].copy()
        Ws_.append(W)
    # B70 (main, 2026-12-19, ruling 4.1): the C1 clearance (the gun turned out of the trunk or head about its grip, where the line
    # passes within GRIP_C1_GAP) eased in and out exactly as op_arc's: each key's own clearance turn spread over the keys within
    # CLEAR_EASE_S with weight 1 - smoothstep(|dt| / CLEAR_EASE_S), a key taking the largest weighted turn; where a neighbour's
    # turn would bring a key's line under its floor (GRIP_C1_GAP where its own clearance reaches it, else the C1 standard: not
    # inside the body), the largest share in 5 % steps that does not, with no share the key's own. OffHand mode never clears.
    cl = {'need_keys': 0, 'need_max_deg': 0.0, 'limited': [], 'resid_at': []}
    if ik['mode'] != 'OffHand':
        need, g_own = [], []
        for k in range(n):
            rig.pose(rows[k]); W = Ws_[k]
            Wc = W if grip_gap(rig, W, model) >= GRIP_C1_GAP else clear_body(rig, W, model)
            need.append(frame_turn(W, Wc)); g_ = grip_gap(rig, Wc, model)
            g_own.append((GRIP_C1_GAP if g_ >= GRIP_C1_GAP else min(0.0, g_)) - 1e-6)
        cl['need_keys'] = sum(1 for x in need if x[1] > 0); cl['need_max_deg'] = round(math.degrees(max((x[1] for x in need), default=0.0)), 2)
        ease = [(None, 0.0)] * n
        for k in range(n):
            best = (None, 0.0)
            for j in range(n):
                dt = abs(k - j) / fps
                if dt >= CLEAR_EASE_S or need[j][1] <= 0.0: continue
                a_ = need[j][1] * (1.0 - smooth(dt / CLEAR_EASE_S))
                if a_ > best[1]: best = (need[j][0], a_)
            if best[0] is not None and best[1] > need[k][1] + 1e-9:
                rig.pose(rows[k])
                if grip_gap(rig, frame_eased(Ws_[k], best), model) < g_own[k]:
                    for st_ in range(19, -1, -1):
                        e_ = (best[0], best[1] * st_ / 20.0)
                        if st_ == 0 or grip_gap(rig, frame_eased(Ws_[k], e_), model) >= g_own[k]: break
                    cl['limited'].append([k, round(st_ / 20.0, 2)])
                    best = e_ if st_ > 0 else need[k]
            ease[k] = best
        Ws_ = [frame_eased(W, e) for W, e in zip(Ws_, ease)]
    for k in range(n):
        W = Ws_[k]
        targets['Right'].append(rig.wrist_for('Right', W[0], *grip_frame(W, main_grip(model))))
        if go is not None: targets['Left'].append(rig.wrist_for('Left', wpoint(W, go), *grip_frame(W, off_grip(model))))
        else: rig.pose(rows[k]); targets['Left'].append(rig.head(rig.wrist('Left')))
    rig._b70_name = d['name']; poles, pinfo = elbow_poles(rig, rows, targets)
    if os.environ.get('B70_TRACE'): print('B70P', d['name'], json.dumps(pinfo))
    for k in range(n):
        rig.pose(rows[k]); W = Ws_[k]
        for _try in range(3):
            # (B70: the poles are the captured upper arms (elbow_poles), read once per key before any IK, not the arm as the
            # previous try left it)
            tgt, mm, mo = hold_hands(rig, W, model, pole_main=poles['Right'][k], pole_off=poles['Left'][k], warm=(ik['mode'] == 'Shoulder'))
            W = hold_hands.last_W
            if ik['mode'] == 'OffHand' or (trunk_gap(rig, W[0], W[1], model, W[2]) >= GRIP_C1_GAP and head_gap(rig, W[0], W[1], model, W[2]) >= GRIP_C1_GAP): break
            # (a guard, B70 ruling 4.1: the eased frame placed still within GRIP_C1_GAP, e.g. a palm short of its grip moved the gun:
            # turned out again here (C1); not expected, counted)
            W = clear_body(rig, W, model); cl['resid_at'].append([k, _try])
            if os.environ.get('B70_TRACE'): print('B70T', d['name'], k, _try)
        miss.append(max(mm, mo))
        tr.add(rig, W, 1.0, 1.0, tgt)
        if os.environ.get('B70_TRACE'): print('B70F', d['name'], k, json.dumps(chest_elbows(rig)))
        rows[k] = rig.capture()
    if os.environ.get('B70_TRACE'): print('B70G', d['name'], json.dumps(cl))
    return tr, {'beyond_reach_cm_max': round(max(miss) * 100, 2) if miss else 0.0,
                'main_grip_moved_cm_max': round(max(moved) * 100, 2) if moved else 0.0}


def op_hold(rig, rows, d, fps):
    b = d['build']; model = b['model']; n = len(rows)
    tr = Track(model, 'Hold', main_grip(model), off_grip(model)); miss = []
    for k in range(n):
        rig.pose(rows[k])
        hold = b['hold']
        if b.get('hold_to'):
            # (v4.4) a rise: the hold carried from one to the other between two shares of the clip (`blend`), smoothstep
            w = smooth((k / max(1, n - 1) - b['blend'][0]) / max(1e-6, b['blend'][1] - b['blend'][0]))
            (p0, a0, g0), (p1, a1, g1) = HOLDS[b['hold']], HOLDS[b['hold_to']]
            HOLDS['_mix'] = (p0 + (p1 - p0) * w, a0 + (a1 - a0) * w, tuple(x + (y - x) * w for x, y in zip(g0, g1))); hold = '_mix'
        W = hold_frame(rig, hold, model)
        if b.get('clear'): W = clear_push(rig, W, model)     # B66 (flag clear): the hold moved ahead of the body (C1)
        tgt, mm, mo = hold_hands(rig, W, model, warm=True)
        W = hold_hands.last_W
        for _try in range(3 if b.get('clear') else 0):
            if trunk_gap(rig, W[0], W[1], model, W[2]) >= 0.005 and head_gap(rig, W[0], W[1], model, W[2]) >= 0.005: break
            W = clear_push(rig, W, model)
            tgt, mm, mo = hold_hands(rig, W, model, warm=True); W = hold_hands.last_W
        miss.append(max(mm, mo)); tr.add(rig, W, 1.0, 1.0, tgt)
        rows[k] = rig.capture()
    HOLDS.pop('_mix', None)
    info = {'hold': b['hold'], 'hold_values': HOLDS[b['hold']], 'beyond_reach_cm_max': round(max(miss) * 100, 2)}
    if b.get('hold_to'): info.update(hold_to=b['hold_to'], hold_to_values=HOLDS[b['hold_to']], blend=list(b['blend']))
    return tr, info


def op_aim(rig, rows, d, fps):
    """A long gun aimed from a captured body that holds none (a crouch, a lean): mounted in the shoulder, the line level
    along the body's facing at the eye's height."""
    b = d['build']; model = b['model']; n = len(rows)
    tr = Track(model, 'Shoulder', main_grip(model), off_grip(model)); miss = []
    for k in range(n):
        rig.pose(rows[k])
        cf = rig.rel('UpperChest') @ FWD; cf = Vector((cf.x, cf.y, 0.0)).normalized()     # the chest's facing, level
        W = fit_reach(rig, shoulder_frame(rig, model, aim_dir=cf), model)
        W, _ = fit_two_hands(rig, W, model, most=0.985)
        W = clear_body(rig, W, model)
        for _try in range(3):
            tgt, mm, mo = hold_hands(rig, W, model, warm=True)
            W = hold_hands.last_W
            if trunk_gap(rig, W[0], W[1], model, W[2]) >= 0.005 and head_gap(rig, W[0], W[1], model, W[2]) >= 0.005: break
            W = clear_body(rig, W, model)
        miss.append(max(mm, mo)); tr.add(rig, W, 1.0, 1.0, tgt)
        rows[k] = rig.capture()
    return tr, {'line': 'level along the facing', 'beyond_reach_cm_max': round(max(miss) * 100, 2)}


def op_pistol_aim(rig, rows, d, fps):
    """S3: isosceles: the pistol on the line from the dominant eye along the facing, at 0.96 of the main arm's reach (both
    elbows near straight [R8]), its sights at the eye; both hands by IK (the support hand wrapping the grip)."""
    b = d['build']; model = b['model']; n = len(rows)
    pts = weapon(model); sight = 0.075
    tr = Track(model, 'PistolAim', 'PistolGrip', 'PistolSupport'); miss = []
    for k in range(n):
        rig.pose(rows[k])
        sr, sl, right, up, ahead = rig.body_frame()
        hq = rig.rel('Head'); eye = rig.head('Head') + hq @ Vector((0.0, -0.09, 0.07)) + right * 0.03
        f = FRONT.copy(); u = UP.copy()     # (the clip's front: v4.6, a take frame's is the file's -Z)
        L = 0.96 * rig.reach('Right'); e = eye - u * sight - sr
        ef = e.dot(f); disc = ef * ef - (e.dot(e) - L * L)
        D = -ef + math.sqrt(max(0.0, disc))
        W = (eye - u * sight + f * D, f, u)
        tgt, mm, mo = hold_hands(rig, W, model, pole_main=-UP * 0.4 + right * 0.2, pole_off=-UP * 0.4 - right * 0.2, warm=True)
        W = hold_hands.last_W
        miss.append(max(mm, mo)); tr.add(rig, W, 1.0, 1.0, tgt)
        rows[k] = rig.capture()
    return tr, {'stance': 'isosceles', 'reach_share': 0.96, 'beyond_reach_cm_max': round(max(miss) * 100, 2)}


# a reload's off-hand path: (time s, where, point, grip) — where: 'grip' (its grip on the weapon), 'weapon' (a weapon point,
# m), 'hips' (right, up, ahead of the hips' joint, m); the events at their times; the weapon's pitch added (deg) by time
RELOADS = {
    'magazine': dict(path=[(0.0, 'grip', None), (0.40, 'weapon', 'mag-3'), (0.60, 'weapon', 'mag-14'), (1.05, 'hips', (-0.13, 0.05, 0.13)),
                           (1.35, 'hips', (-0.13, 0.03, 0.13)), (1.85, 'weapon', 'mag-12'), (2.05, 'weapon', 'mag-2'), (2.35, 'weapon', (0.035, 0.06, 0.10)),
                           (2.45, 'weapon', (0.035, 0.06, 0.02)), (3.0, 'grip', None)],
                     events={'mag_out': 0.55, 'mag_in': 2.05, 'charge': 2.42}, pitch=[]),
    'pistol': dict(path=[(0.0, 'grip', None), (0.30, 'weapon', 'mag-4'), (0.75, 'hips', (-0.10, 0.06, 0.12)), (1.00, 'hips', (-0.10, 0.04, 0.12)),
                         (1.45, 'weapon', 'mag-10'), (1.60, 'weapon', 'mag-1'), (1.90, 'weapon', (0.0, 0.055, -0.02)), (2.00, 'weapon', (0.0, 0.055, -0.07)),
                         (2.4, 'grip', None)], events={'mag_out': 0.30, 'mag_in': 1.60, 'slide': 1.95}, pitch=[]),
    'revolver': dict(path=[(0.0, 'grip', None), (0.40, 'weapon', (-0.03, 0.05, 0.04)), (0.90, 'weapon', (0.0, 0.06, 0.14)), (1.40, 'hips', (-0.11, 0.05, 0.13)),
                           (1.80, 'hips', (-0.11, 0.03, 0.13)), (2.50, 'weapon', (-0.03, 0.05, 0.04)), (3.10, 'weapon', (-0.03, 0.05, 0.04)),
                           (3.70, 'grip', None), (4.4, 'grip', None)],
                     events={'open': 0.45, 'eject': 1.05, 'load': 2.6, 'close': 3.2}, pitch=[(0.0, 0.0), (0.7, -55.0), (1.3, -55.0), (1.7, 40.0), (3.0, 40.0), (3.5, 0.0)]),
    'break': dict(path=[(0.0, 'grip', None), (0.50, 'grip', None), (0.95, 'weapon', (0.0, 0.03, 0.10)), (1.40, 'hips', (-0.10, 0.04, 0.14)),
                        (1.70, 'hips', (-0.10, 0.03, 0.14)), (2.20, 'weapon', (0.0, 0.03, 0.10)), (2.65, 'hips', (-0.10, 0.04, 0.14)),
                        (2.95, 'hips', (-0.10, 0.03, 0.14)), (3.45, 'weapon', (0.0, 0.03, 0.10)), (3.95, 'grip', None), (4.5, 'grip', None)],
                  events={'open': 0.55, 'extract': 1.0, 'load': 2.25, 'load_2': 3.5, 'close': 4.0}, pitch=[(0.0, 0.0), (0.5, 45.0), (3.8, 45.0), (4.1, 0.0)]),
    'bolt': dict(path=[(0.0, 'grip', None), (0.45, 'weapon', (0.045, 0.02, 0.06)), (0.70, 'weapon', (0.045, 0.04, -0.03)), (1.20, 'hips', (-0.12, 0.05, 0.13)),
                       (1.50, 'hips', (-0.12, 0.03, 0.13)), (2.00, 'weapon', (0.0, 0.06, 0.05)), (2.45, 'hips', (-0.12, 0.05, 0.13)),
                       (2.75, 'hips', (-0.12, 0.03, 0.13)), (3.25, 'weapon', (0.0, 0.06, 0.05)), (3.65, 'weapon', (0.045, 0.04, -0.03)),
                       (3.90, 'weapon', (0.045, 0.02, 0.06)), (4.6, 'grip', None)],
                 events={'bolt_open': 0.55, 'round': 2.05, 'round_2': 3.3, 'bolt_close': 3.9}, pitch=[]),
}


def op_reload(rig, rows, d, fps):
    """S5: the gun held at the ready on the captured stance, brought up and in toward the eyes, the main hand on its grip,
    the off hand along the mechanism's path (RELOADS), timed inside the evidence (`timing`)."""
    b = d['build']; model = b['model']; spec = RELOADS[b['mech']]; T = float(b['seconds'])
    n = int(round(T * fps)) + 1
    base = rows
    while len(base) < n: base = base + rows[::-1]     # the stance's loop played back and forth to the reload's length
    rows[:] = base[:n]
    pts = weapon(model)
    go = pts.get('grip_off') or (PISTOL_SUPPORT_AT if model in ('pistol', 'revolver') else None)
    tr = Track(model, 'Free', main_grip(model), off_grip(model)); miss = []

    def pitch_at(t):
        P = spec['pitch']
        if not P: return 0.0
        for (t0, p0), (t1, p1) in zip(P, P[1:]):
            if t0 <= t <= t1: return p0 + (p1 - p0) * smooth((t - t0) / max(1e-6, t1 - t0))
        return P[-1][1] if t > P[-1][0] else P[0][1]

    def point(W, where, p, hips):
        if where == 'grip': return wpoint(W, go)
        if where == 'weapon':
            if isinstance(p, str):    # 'mag-<cm>': the magazine point, so many cm below it
                return wpoint(W, pts['mag']) - W[2] * (float(p.split('-')[1]) / 100.0)
            return wpoint(W, p)
        o, r, u, a = hips
        return o + r * p[0] + u * p[1] + a * p[2]

    neutral = Quaternion()     # the hand straight on its forearm, as at the bind
    for k in range(n):
        rig.pose(rows[k]); t = k / fps
        wr = smooth(t / 0.35) * (1.0 - smooth((t - (T - 0.45)) / 0.45))
        W = hold_frame(rig, b['hold'], model, reload_w=wr, pitch_add=pitch_at(t))
        if b.get('clear'): W = clear_push(rig, W, model)     # B66 (flag clear): the gun moved ahead of the body (C1)
        sr, sl, right, up, ahead = rig.body_frame()
        hips = (rig.head('Hips'), right, UP, ahead)
        path = spec['path']
        i = max(j for j in range(len(path)) if path[j][0] <= t + 1e-9)
        j = min(i + 1, len(path) - 1)
        t0, w0, p0 = path[i]; t1, w1, p1 = path[j]
        s_ = smooth((t - t0) / max(1e-6, t1 - t0)) if j != i else 0.0
        P = point(W, w0, p0, hips).lerp(point(W, w1, p1, hips), s_)
        # the palm's frame: its grip's on the weapon; reaching (the magazine, the pouch, the bolt) palm in and fingers down
        gn, ga = grip_frame(W, off_grip(model))
        on_grip = lambda w: 1.0 if w == 'grip' else 0.0
        g = on_grip(w0) + (on_grip(w1) - on_grip(w0)) * s_
        # reaching (the magazine, the pouch, the bolt): the wrist straight, the hand in line with the forearm as it points
        # at the place (no wrist bent to a palm frame: a hand turned against its forearm read 94° Euler jumps)
        _, mm, _ = hold_hands(rig, W, model, w_off=0.0, warm=True)
        W = hold_hands.last_W
        gl = rig.hand_local('Left', rig.hand_rot('Left', gn, ga))
        if gl.dot(neutral) < 0: gl = -gl
        mo = rig.put_palm_local('Left', P, neutral.slerp(gl, g), -UP * 0.3 - right * 0.15)
        miss.append(max(mm, mo))
        tr.add(rig, W, 1.0, g, P)
        rows[k] = rig.capture()
    ev = {k: [int(round(v * fps))] for k, v in spec['events'].items()}
    return tr, {'mechanism': b['mech'], 'seconds': T, 'path': [[p[0], p[1], p[2]] for p in spec['path']], 'pitch_added': spec['pitch'],
                'beyond_reach_cm_max': round(max(miss) * 100, 2), '_events': ev}


def cock_profile(cut, t, t_on, t_imp, t_end):
    """The blade's lag behind the arm's line (deg; positive: trailing the blow): cocked through the wind-up, snapping
    through at the impact, a short follow-through, back toward the ready."""
    cw, ci, cf, cr = {'slash': (70.0, -10.0, -25.0, 35.0), 'chop': (95.0, -5.0, -20.0, 35.0), 'thrust': (15.0, 0.0, 0.0, 10.0)}[cut]
    if t <= t_on: return cr + (cw - cr) * smooth(t / max(1e-6, t_on))
    if t <= t_imp: return cw + (ci - cw) * smooth((t - t_on) / max(1e-6, t_imp - t_on))
    if t <= t_imp + 0.15: return ci + (cf - ci) * smooth((t - t_imp) / 0.15)
    return cf + (cr - cf) * smooth((t - t_imp - 0.15) / max(1e-6, t_end - t_imp - 0.15))


def weapon_line(model):
    """The weapon's line as the clip QA samples it (combat_v4_qa.clearance): from its butt (a long gun's first 10 cm left out:
    the butt sits in the pocket) or a pommel 8 cm behind the grip, to its muzzle or tip, in its own frame (right, up, forward)."""
    pts = weapon(model); long = 'butt' in pts
    a = Vector(pts['butt']) if long else Vector((0.0, 0.0, -0.08))
    b = Vector(pts.get('muzzle', pts.get('tip', (0.0, 0.0, 0.3)))); L = (b - a).length
    return [a + (b - a) * (i / 15.0) for i in range(16) if not (long and (i / 15.0) * L < 0.10)]


def _wpts(o, f, u, model):
    r = f.cross(u)
    return [o + r * p.x + u * p.y + f * p.z for p in weapon_line(model)]


def trunk_gap(rig, o, f, model, u=None):
    """The least gap (m) between the weapon's line and the trunk (an elliptic cylinder from the hips to the neck, 15 cm across,
    11 cm deep: combat_v4_qa.clearance's)."""
    if u is None: u = (UP - f * UP.dot(f)).normalized()
    hip, nk = rig.head('Hips'), rig.head('Neck'); ax = nk - hip; al = ax.dot(ax)
    R = rig.rel('UpperChest'); lat, fw = R @ Vector((1.0, 0, 0)), R @ FWD
    best = 9.0
    for p in _wpts(o, f, u, model):
        t = (p - hip).dot(ax) / al
        if 0.0 <= t <= 1.0:
            dv = p - (hip + ax * t)
            e = math.sqrt((dv.dot(lat) / 0.15) ** 2 + (dv.dot(fw) / 0.11) ** 2)
            best = min(best, (e - 1.0) * 0.11)
    return best


def head_gap(rig, o, f, model, u=None):
    """The least gap (m) between the weapon's line and the head (a 9 cm sphere 9 cm over the head joint)."""
    if u is None: u = (UP - f * UP.dot(f)).normalized()
    c = rig.head('Head') + UP * 0.09
    return min((p - c).length - 0.09 for p in _wpts(o, f, u, model))


def clear_body(rig, W, model, nrm=None, need=0.02, top=45):
    """A weapon whose line would pass into the trunk or the head turned out of them about its grip, 3° at a time up to `top`
    (45°; a v4.2 blade held at a boxer's chin up to 90°), about the swing's normal (or the axis across the line and the
    vertical), whichever way clears both first (C1)."""
    o, f, u = W
    ok = lambda f_, u_=None: trunk_gap(rig, o, f_, model, u_) >= need and head_gap(rig, o, f_, model, u_) >= need
    if ok(f, u): return W
    axes = [a_ for a_ in (nrm, f.cross(UP), f.cross(FWD)) if a_ is not None and a_.length > 1e-6]
    for deg in range(3, int(top) + 1, 3):
        for ax_ in axes:
            for sg in (1.0, -1.0):
                q = Quaternion(ax_.normalized(), math.radians(sg * deg)); f2 = (q @ f).normalized(); u2 = (q @ u).normalized()
                if ok(f2, u2): return (o, f2, u2)
    return W


def clear_push(rig, W, model, need=0.02):
    """B66 (the jobs' build flag clear): a held weapon whose line passes within need (m) of the trunk or the head moved
    straight ahead of the chest (level), the line kept, just far enough to clear both: continuous from key to key (a turn
    chosen per key, as clear_body's, can jump between axes)."""
    o, f, u = W
    fw = rig.rel('UpperChest') @ FWD; fw = Vector((fw.x, fw.y, 0.0)).normalized()
    for _ in range(12):
        g = min(trunk_gap(rig, o, f, model, u), head_gap(rig, o, f, model, u))
        if g >= need: break
        o = o + fw * (need - g + 0.001)
    return (o, f, u)


def fit_two_hands(rig, W, model, most=0.97):
    """A two-handed weapon brought within both arms' reach: its grip moved (the line kept) by alternating projections of
    the main grip onto the main arm's reach and grip_off onto the off arm's; returns the frame and how far it moved (m)."""
    go = weapon(model).get('grip_off')
    if go is None: return W, 0.0
    o, f, u = W; o0 = o.copy()
    sr, sl = rig.head('RightUpperArm'), rig.head('LeftUpperArm')
    mr, ml = most * rig.arm_len('Right'), most * rig.arm_len('Left')
    gn, ga = grip_frame(W, main_grip(model)); on, oa = grip_frame(W, off_grip(model))
    for _ in range(8):
        wl = rig.wrist_for('Left', wpoint((o, f, u), go), on, oa)
        if (wl - sl).length > ml: o = o + (wl - sl) * ((ml - (wl - sl).length) / (wl - sl).length)
        wr_ = rig.wrist_for('Right', o, gn, ga)
        if (wr_ - sr).length > mr: o = o + (wr_ - sr) * ((mr - (wr_ - sr).length) / (wr_ - sr).length)
    return (o, f, u), (o - o0).length


def op_arc(rig, rows, d, fps, club=False):
    """S6a (and S6b for women): the captured blow's own hand path kept; the blade or club's line the arm's line (shoulder to
    palm) cocked behind the blow through the wind-up and snapping through at the impact (cock_profile), its edge (or face)
    leading along the blow; the main hand's grip turned to it; club: the off hand on the haft's grip_off by IK; a block: the
    blade across the line of the blow, edge out, at the block's contact."""
    b = d['build']; model = b['model']; cut = b.get('cut', 'slash'); n = len(rows)
    ev = d.get('events_frames') or {}
    imp = (ev.get('impact') or ev.get('release') or ev.get('contact') or [n // 2])[0]
    imp = max(1, min(n - 2, imp))
    tm = d.get('timing_measured') or {}
    t_imp = imp / fps; t_on = max(0.05, min(t_imp - 0.12, float(tm.get('onset_s', t_imp - 0.3))))
    S_, P_ = [], []
    for r in rows:
        rig.pose(r); S_.append(rig.head('RightUpperArm')); P_.append(rig.palm('Right'))
    V = velocity(P_, fps)
    vi = V[imp]; fi = (P_[imp] - S_[imp]).normalized()
    nrm = fi.cross(vi)
    if nrm.length < 1e-6: nrm = fi.cross(UP)
    nrm.normalize()
    test = Quaternion(nrm, math.radians(10.0)) @ fi
    sgn = 1.0 if test.dot(vi) < fi.dot(vi) else -1.0
    esg = 1.0 if nrm.cross(fi).dot(vi) > 0 else -1.0    # the edge leads: along nrm x f, toward the blow at the impact
    tr = Track(model, 'Arc' if not club else 'OffHand', 'HammerGrip', 'OffHammer' if club else None); miss = []; u_blk = None

    def cocked(k):
        """The blade (club) frame (f, u) at key k before any clearance (the rig posed at rows[k], the hand as captured)."""
        t = k / fps; ahead = rig.body_frame()[4]
        arm = (rig.palm('Right') - rig.head('RightUpperArm')).normalized()
        c = cock_profile('chop' if (club and cut != 'thrust') else cut, t, t_on, t_imp, (n - 1) / fps)
        f = (Quaternion(nrm, sgn * math.radians(c)) @ arm).normalized()
        u = -esg * nrm.cross(f)           # the spine trails, the edge (or the club's face) leads in the swing's plane
        if u.length < 1e-4: u = UP - f * UP.dot(f)
        u.normalize()
        if cut == 'thrust':
            u = UP - f * UP.dot(f); u = u.normalized() if u.length > 1e-4 else ahead.copy()
        return f, u

    def clear_placed(f, u):
        """B70 (main, 2026-12-19, step-3 ruling 6): the hand turned to the grip FIRST (HammerGrip: across f, palm normal -r = u x f),
        then the line cleared of the body at the palm so placed (the weapon's origin, W[0]); a clearing turn turns the hand
        with it and the clearance is read again at the palm it then sits on (up to 3 passes). (Cleared at the pre-grip palm,
        the line cleared a point up to 7.6 cm from where the weapon then sat.)"""
        rig.set_wrot('RightHand', rig.hand_rot('Right', u.cross(f), f))
        for _pass in range(3):
            f2, u2 = clear_body(rig, (rig.palm('Right'), f, u), model, nrm, top=b.get('clear_to', 45))[1:]
            if (f2 - f).length < 1e-12 and (u2 - u).length < 1e-12: break
            f, u = f2, u2
            rig.set_wrot('RightHand', rig.hand_rot('Right', u.cross(f), f))
        return f, u

    # B70 (main, 2026-12-19): the clearance turn eased in and out over the neighbouring keys instead of switched per key (switched,
    # it turned forehand_f's hand 51 deg in one key). Each key's own clearance (the turn clear_placed finds from the cocked frame)
    # is spread with weight 1 - smoothstep(|dt| / CLEAR_EASE_S); a key takes the largest weighted turn of any key within
    # CLEAR_EASE_S (its own in full where it is the largest), then clear_placed once more for what that leaves (counted)
    # (a key's floor: 2 cm where its own clearance reaches 2 cm; where no turn within `top` reaches 2 cm (clear_body leaves the
    # line as it is), the C1 standard itself, the line not inside the body (0, or the key's own gap if that is already inside).
    # Where a neighbour's eased turn would take a key's line under its floor at the placed palm, the key takes the largest share
    # of that turn, in steps of 5 %, that does not: the weight eased in is never more than the key can take; with no share, the
    # key's own clearance)
    frameq = lambda f_, u_: Matrix((f_, u_, f_.cross(u_))).transposed().to_quaternion()

    def turn_of(f, u, f2, u2):
        q = frameq(f2, u2) @ frameq(f, u).inverted()
        if q.w < 0: q = -q
        return (q.axis.copy(), q.angle) if q.angle > 1e-9 else (None, 0.0)

    def eased(f, u, e):
        if e[0] is None: return f, u
        q = Quaternion(e[0], e[1]); return (q @ f).normalized(), (q @ u).normalized()

    def gap(f, u):
        rig.set_wrot('RightHand', rig.hand_rot('Right', u.cross(f), f)); o = rig.palm('Right')
        return min(trunk_gap(rig, o, f, model, u), head_gap(rig, o, f, model, u))

    ease = [(None, 0.0)] * n; need_keys = 0; need_max = 0.0; need = []; limited = []; g_own = []
    if cut != 'block':
        for k in range(n):
            rig.pose(rows[k]); f, u = cocked(k); f2, u2 = clear_placed(f, u); need.append(turn_of(f, u, f2, u2))
            g_ = gap(f2, u2); g_own.append((0.02 if g_ >= 0.02 else min(0.0, g_)) - 1e-6)
        need_keys = sum(1 for x in need if x[1] > 0); need_max = max((x[1] for x in need), default=0.0)
        for k in range(n):
            best = (None, 0.0)
            for j in range(n):
                dt = abs(k - j) / fps
                if dt >= CLEAR_EASE_S or need[j][1] <= 0.0: continue
                a_ = need[j][1] * (1.0 - smooth(dt / CLEAR_EASE_S))
                if a_ > best[1]: best = (need[j][0], a_)
            if best[0] is not None and best[1] > need[k][1] + 1e-9:
                rig.pose(rows[k]); fc, uc = cocked(k)
                if gap(*eased(fc, uc, best)) < g_own[k]:
                    for st_ in range(19, -1, -1):
                        e_ = (best[0], best[1] * st_ / 20.0)
                        if st_ == 0 or gap(*eased(fc, uc, e_)) >= g_own[k]: break
                    limited.append([k, round(st_ / 20.0, 2)])
                    best = e_ if st_ > 0 else need[k]
            ease[k] = best
    resid = 0; resid_at = []
    for k in range(n):
        rig.pose(rows[k]); t = k / fps
        sr, sl, right, up, ahead = rig.body_frame()
        arm = (rig.palm('Right') - rig.head('RightUpperArm')).normalized()
        if cut == 'block':
            # the blade across the line of the blow at the contact (horizontal, before the face, edge out and up), from the
            # arm's own line before it and after
            fb = (LEFT * 0.85 + UP * 0.15).normalized(); ub = (ahead * 0.7 + UP * 0.3); ub = (ub - fb * ub.dot(fb)).normalized()
            w = smooth((t - (t_imp - 0.25)) / 0.25) * (1.0 - smooth((t - (t_imp + 0.35)) / 0.3))
            f0 = (Quaternion(nrm, sgn * math.radians(35.0)) @ arm).normalized()
            u0 = (u_blk - f0 * u_blk.dot(f0)) if u_blk is not None else (UP - f0 * UP.dot(f0))
            u0 = u0.normalized() if u0.length > 1e-6 else (UP - f0 * UP.dot(f0)).normalized(); u_blk = u0.copy()
            # the blade's frame turned from the arm's line to across the blow by the shortest turn (frames, not vectors,
            # blended: a lerp of the edge's direction flipped it over)
            q0 = Matrix((f0, u0, f0.cross(u0))).transposed().to_quaternion(); q1 = Matrix((fb, ub, fb.cross(ub))).transposed().to_quaternion()
            if q0.dot(q1) < 0: q1 = -q1
            qw = q0.slerp(q1, w).to_matrix()
            f, u = qw.col[0].normalized(), qw.col[1].normalized()
            rig.set_wrot('RightHand', rig.hand_rot('Right', u.cross(f), f))
        else:
            f, u = eased(*cocked(k), ease[k])
            if gap(f, u) < g_own[k]:
                # (a guard: the eased frame left nearer the body than the key's own clearance; not expected, counted)
                f0 = f.copy(); f, u = clear_placed(f, u); resid += 1; resid_at.append([k, round(math.degrees(f0.angle(f)), 1)])
            rig.set_wrot('RightHand', rig.hand_rot('Right', u.cross(f), f))
        gn, ga = (u.cross(f), f)
        W = (rig.palm('Right'), f, u)
        tgt = None
        if club:
            # both hands on the haft: where the off arm cannot reach grip_off, the haft (and the main hand on it) comes in
            # toward the off shoulder just far enough (the throw's body cocks the hand behind the head, past a woman's reach
            # across): the main hand then follows by IK
            go = weapon(model)['grip_off']; on, oa = grip_frame(W, 'OffHammer')
            W, mv = fit_two_hands(rig, W, model)
            for _ in range(2):
                W = clear_body(rig, W, model, nrm); W, _ = fit_two_hands(rig, W, model)
            f, u = W[1], W[2]; gn, ga = grip_frame(W, 'HammerGrip'); on, oa = grip_frame(W, 'OffHammer'); tgt = wpoint(W, go)
            mm = rig.put_palm('Right', W[0], gn, ga, rig.head('RightLowerArm') - rig.head('RightUpperArm'), warm=True)
            if mm > 0: W = (rig.palm('Right'), f, u); tgt = wpoint(W, go)        # the haft rides the main hand
            miss.append(rig.put_palm('Left', tgt, on, oa, rig.head('LeftLowerArm') - rig.head('LeftUpperArm'), warm=True))
        elif b.get('release_off'):
            # the off hand off the haft: up in a guard before the chest (a fist, palm in)
            g = sl + ahead * 0.30 - UP * 0.16 + right * 0.08
            miss.append(rig.put_palm('Left', g, right.copy(), UP.copy(), -UP * 0.3 - right * 0.1))
        tr.add(rig, W, 1.0, 1.0 if club else 0.0, tgt)
        rows[k] = rig.capture()
    if os.environ.get('B70_TRACE'): print('B70C', d['name'], json.dumps({'keys': n, 'need_keys': need_keys, 'need_max_deg': round(math.degrees(need_max), 2), 'limited': limited, 'residual_keys': resid,
                                                                           'need': [[k, round(math.degrees(a_), 1), [round(x, 3) for x in ax_]] for k, (ax_, a_) in enumerate(need) if a_ > 0] if cut != 'block' else [],
                                                                           'eased': [[k, round(math.degrees(a_), 1)] for k, (ax_, a_) in enumerate(ease) if a_ > 0], 'residual_at': resid_at}))
    return tr, {'cut': cut, 'impact_frame': imp, 'onset_s': round(t_on, 3), 'swing_plane_normal_unity': [round(-nrm.x, 3), round(nrm.z, 3), round(-nrm.y, 3)],
                'cock_deg': {'slash': [70, -10, -25, 35], 'chop': [95, -5, -20, 35], 'thrust': [15, 0, 0, 10], 'block': 'across the line at contact'}['chop' if club else cut],
                'beyond_reach_cm_max': round(max(miss) * 100, 2) if miss else 0.0}


def op_hands_up(rig, rows, d, fps):
    """S20: both hands up and open, palms forward, a little above the head and out from it, elbows bent; `enter`: raised
    from the stance's own hang over that many seconds."""
    b = d['build']; n = len(rows); enter = b.get('enter')
    if enter:
        m = int(round((enter + 0.6) * fps)) + 1
        base = rows
        while len(base) < m: base = base + rows[::-1]
        rows[:] = base[:m]; n = m
    miss = []; tr = Track(None, 'Free', None, None)
    rig.pose(rows[0]); sr0, sl0, _, _, _ = rig.body_frame()
    start = {x: (rig.palm(x) - (sr0 if x == 'Right' else sl0), rig.wrot(x + 'Hand')) for x in ('Left', 'Right')}
    start_local = {x: rig.hand_local(x) for x in ('Left', 'Right')}; hold_local = {}
    if enter:
        # the hold's own hand turn on its forearm, from the hold itself (the last key, the hands up)
        rig.pose(rows[-1]); sr1, sl1, right1, _, ahead1 = rig.body_frame()
        for side, sh, out in (('Right', sr1, right1), ('Left', sl1, -right1)):
            rig.put_palm(side, sh + UP * 0.28 + out * 0.12 + ahead1 * 0.06, ahead1.copy(), -out, -UP * 0.3 + out * 0.35)
            hold_local[side] = rig.hand_local(side)
        rig.warm = {}
    for k in range(n):
        rig.pose(rows[k]); t = k / fps
        w = smooth(t / enter) if enter else 1.0
        sr, sl, right, up, ahead = rig.body_frame()
        for side, sh, out in (('Right', sr, right), ('Left', sl, -right)):
            P = sh + UP * 0.28 + out * 0.12 + ahead * 0.06
            a = -out    # the index toward the midline
            if w < 1.0:
                # from the stance's own hang at the clip's start, up and forward along an arc before the chest (a quadratic
                # path through a point 35 cm before the shoulder at its height) into the hold; the hand turned through the
                # arm's raise as a raised arm turns it (fingers forward, palm to the midline, at half way), so no turn of
                # the hand is ever near a half turn (a single slerp from the hang flipped over)
                P0 = sh + start[side][0]; C_ = sh + ahead * 0.35 + out * 0.05
                Pw = P0 * ((1 - w) ** 2) + C_ * (2 * w * (1 - w)) + P * (w * w)
                R0 = start[side][1]; Rm = rig.hand_rot(side, -out, UP.copy()); R1 = rig.hand_rot(side, ahead.copy(), a)
                if R0.dot(Rm) < 0: Rm = -Rm
                if Rm.dot(R1) < 0: R1 = -R1
                Rw = R0.slerp(Rm, min(1.0, 2 * w)) if w < 0.5 else Rm.slerp(R1, 2 * w - 1)
                Rrel = Rw @ rig.bind[side + 'Hand'].inverted()
                miss.append(rig.put_palm(side, Pw, Rrel @ NB, Rrel @ AB, -UP * 0.3 + out * 0.35, 1.0, warm=True))
            else:
                miss.append(rig.put_palm(side, P, ahead.copy(), a, -UP * 0.3 + out * 0.35, 1.0, warm=True))
        rows[k] = rig.capture()
    return None, {'hands': 'up, open, palms forward', 'enter_s': enter, 'beyond_reach_cm_max': round(max(miss) * 100, 2)}


HIT = {   # amplitudes (deg) and times (s) of the built flinch: onset, peak, back by
    'head': dict(head=20.0, neck=8.0, chest=5.0, spine=2.0, yaw=0.0, t_on=0.05, t_pk=0.13, t_end=0.62),
    'torso': dict(head=-4.0, neck=-2.0, chest=9.0, spine=5.0, yaw=6.0, t_on=0.05, t_pk=0.19, t_end=0.70),
    'leg': dict(drop=0.045, roll=6.0, chest=3.0, t_on=0.04, t_pk=0.15, t_end=0.75),
    'arm': dict(arm=24.0, fore=12.0, yaw=7.0, chest=2.0, t_on=0.05, t_pk=0.17, t_end=0.65),
}


def op_hit(rig, rows, d, fps):
    """S10: a flinch layered on a captured stance: the struck part moves away first (the head snaps for the head, the chest
    caves for the torso, a knee buckles for a leg, the arm swings back for an arm), the trunk follows, the head comes back;
    onset at 0.05 s (startle-driven neck activity within ~0.1 s [R21][R22]), back by 0.62-0.75 s (design in 0.4-1.0 s); the
    feet stay planted (step 2 runs after); no flight (G9)."""
    b = d['build']; zone = b['zone']; z = zone.split('_')[0]; side = {'l': 'Left', 'r': 'Right'}.get(zone.split('_')[-1]) if '_' in zone else None
    p = HIT[z]; n = int(round(0.9 * fps)) + 1
    rows[:] = rows[:n]
    push = {'front': -FWD, 'back': FWD, 'left': RIGHT, 'right': LEFT}[b['dir']]
    if side: push = -FWD
    axis = UP.cross(push).normalized()

    def prof(t, t_on, t_pk, t_end):
        if t < t_on: return 0.0
        if t < t_pk: return smooth((t - t_on) / (t_pk - t_on))
        return 1.0 - smooth((t - t_pk) / (t_end - t_pk))

    for k in range(n):
        rig.pose(rows[k]); t = k / fps
        feet = {x: (rig.head(x + 'Foot'), rig.wrot(x + 'Foot')) for x in ('Left', 'Right')}
        fast = prof(t, p['t_on'], p['t_pk'], p['t_end']); slow = prof(t, p['t_on'] + 0.03, p['t_pk'] + 0.05, p['t_end'])
        if z in ('head', 'torso'):
            for bone, amp, pr in (('Spine', p['spine'], slow), ('Chest', p['chest'] * 0.5, fast if z == 'torso' else slow), ('UpperChest', p['chest'] * 0.5, fast if z == 'torso' else slow),
                                  ('Neck', p['neck'], fast if z == 'head' else slow), ('Head', p['head'], fast if z == 'head' else slow)):
                if rig.has(bone) and amp: rig.turn(bone, Quaternion(axis, math.radians(amp * pr)), rig.head(bone))
            if p['yaw'] and b['dir'] in ('left', 'right'):
                s_ = 1.0 if b['dir'] == 'left' else -1.0
                rig.turn('UpperChest', Quaternion(UP, math.radians(s_ * p['yaw'] * fast)), rig.head('UpperChest'))
        elif z == 'leg':
            # the struck leg gives: the hips drop and roll toward it; the trunk leans with it a little
            s_ = 1.0 if side == 'Left' else -1.0
            hb = rig.pb['Hips']; loc, q = rows[k]['Hips']
            M = rig.M @ hb.matrix
            hb.matrix = rig.Mi @ (Matrix.Translation(-UP * p['drop'] * fast) @ M); rig.update()
            rig.turn('Hips', Quaternion(-FWD, math.radians(s_ * p['roll'] * fast)), rig.head('Hips'))
            rig.turn('UpperChest', Quaternion(-FWD, math.radians(s_ * p['chest'] * slow)), rig.head('UpperChest'))
        elif z == 'arm':
            # the struck arm swings back and out, the forearm drops; the chest turns that shoulder back
            s_ = 1.0 if side == 'Left' else -1.0
            sh = rig.head(side + 'UpperArm')
            rig.turn('UpperChest', Quaternion(UP, math.radians(s_ * p['yaw'] * fast)), rig.head('UpperChest'))
            rig.turn(side + 'UpperArm', Quaternion(LEFT, math.radians(p['arm'] * fast)), rig.head(side + 'UpperArm'))
            rig.turn(side + 'LowerArm', Quaternion(LEFT, math.radians(p['fore'] * fast)), rig.head(side + 'LowerArm'))
        for x, (A_, R0) in feet.items():      # the feet where they stood
            rig.two_bone(x + 'UpperLeg', x + 'LowerLeg', x + 'Foot', A_, rig.head(x + 'LowerLeg') - rig.head(x + 'UpperLeg') + FWD * 0.05)
            rig.set_wrot(x + 'Foot', R0)
        rows[k] = rig.capture()
    layer = dict(zone=zone, dir=b['dir'], push_unity=[round(-push.x, 3), round(push.z, 3), round(-push.y, 3)], **{k: v for k, v in p.items()})
    return None, {'layer_hit': layer, '_events': {'impact': [0], 'recovered': [int(round(p['t_end'] * fps))]}}


def op_crouch_gait(rig, rows, d, fps):
    """S16 for women: her captured walk lowered into a crouched gait: the hips dropped by `drop` of the leg's height, the
    trunk bent forward by `lean` (the head kept level), the steps shortened to `stride` of her own at her own cadence. The
    shortening keeps each planted foot still: every key's foot is moved along the travel by (stride - 1) times the
    along-travel place of a ground point that stands still under it (its stance's footprint, which the in-place loop carries
    back at the walk's speed), and through a swing from the last footprint's to the next's; the foot's turn and height as
    captured; the legs by IK. The loop's speed becomes stride times its own."""
    b = d['build']; n = len(rows); N = n - 1 if d.get('_closed_rows', True) else n
    rig.pose(rows[0]); leg = (rig.head('LeftUpperLeg') - rig.head('LeftFoot')).length
    drop = b['drop'] * leg; lean = b['lean']; s = b['stride']
    v = float(d.get('_speed_gait') or 0.0)
    A = {x: [] for x in ('Left', 'Right')}; Rf = {x: [] for x in A}
    for r in rows:
        rig.pose(r)
        for x in A: A[x].append(rig.head(x + 'Foot')); Rf[x].append(rig.wrot(x + 'Foot'))
    along = lambda p: p.dot(FWD)
    # each foot's along-travel place per key: in its stance (plant.py's planted keys, from two keys before them) the
    # captured place moved by (stride - 1) times the footprint's (a ground point the in-place loop carries back at v), so
    # the planted foot stays planted at the new speed stride * v, rolling as captured; the swing between two footprints
    # follows the captured swing's own progress over the ground, arriving two keys early (the foot comes down onto its
    # footprint, as the captured one does onto its own)
    D = {x: [0.0] * n for x in A}; Tov = {x: [None] * n for x in A}
    for x in A:
        st = [tuple(z['planted']) for z in (d.get('_plant') or {}).get('stances', {}).get(x, [])]
        an = np.array([to_file(p) for p in A[x]]); Rfl = np.array([rot_file(q) for q in Rf[x]])
        bal = []
        for r in rows:
            rig.pose(r); bal.append(to_file(rig.head(x + 'Toes')))
        _, _, hl, _ = PL.sole_points(an, np.array(bal), Rfl, fps)
        off_heel = lambda k: from_file(Rfl[k % N] @ hl) - Vector((0.0, 0.0, 0.0)) if False else Vector((float((Rfl[k % N] @ hl)[0]), float(-(Rfl[k % N] @ hl)[2]), float((Rfl[k % N] @ hl)[1])))
        Aal = [along(p) for p in A[x]]
        if not st or N < 4:
            for k in range(n): D[x][k] = (s - 1.0) * Aal[k]
            continue
        k0, k1 = st[0]
        if k1 < k0: k1 += N
        Ac = lambda k: Aal[k % N]
        q = lambda k, kk0: Ac(kk0) - v * (k - kk0) / fps
        stance_val = lambda k, kk0: Ac(k) + (s - 1.0) * q(k, kk0)
        G = lambda k, val: val + s * v * k / fps
        gc = lambda k: Ac(k) + v * k / fps
        T = [None] * N
        for k in range(k0 - 2, k1 + 1):
            val = stance_val(k0, k0) + s * v * (k0 - k) / fps if k < k0 else stance_val(k, k0)
            T[k % N] = val
        a_, b_ = k1, k0 + N - 2
        Ga = G(a_, stance_val(a_, k0)); Gb = G(b_, stance_val(k0 + N, k0 + N) + s * v * 2 / fps)
        full = gc(k0 + N) - gc(a_); pe = (gc(b_) - gc(a_)) / full if abs(full) > 1e-6 else 1.0
        for k in range(a_ + 1, b_):
            ph = max(0.0, min(1.0, ((gc(k) - gc(a_)) / full) / pe)) if abs(full) > 1e-6 and pe > 1e-6 else (k - a_) / (b_ - a_)
            T[k % N] = Ga + (Gb - Ga) * ph - s * v * k / fps
        for k in range(n):
            t_ = T[k % N] if T[k % N] is not None else Aal[k] * s
            D[x][k] = t_ - Aal[k]
        # the two keys before the footprint: the heel set down where it will stand (its place over the ground held, the
        # foot turning about it as captured, its height as captured)
        H0 = A[x][k0 % N] + FWD * D[x][k0 % N] + off_heel(k0)
        for k in (k0 - 2, k0 - 1):
            Hk = H0 + FWD * (s * v * (k0 - k) / fps)
            Ak = Hk - off_heel(k)
            Tov[x][k % N] = Vector((Ak.x, Ak.y, A[x][k % N].z))
        if Tov[x][0] is not None and n > N: Tov[x][N] = Tov[x][0]
    ax = UP.cross(FWD).normalized()
    for k in range(n):
        rig.pose(rows[k])
        hb = rig.pb['Hips']; M = rig.M @ hb.matrix
        hb.matrix = rig.Mi @ (Matrix.Translation(-UP * drop) @ M); rig.update()
        rig.turn('Spine', Quaternion(ax, math.radians(lean * 0.5)), rig.head('Spine'))
        rig.turn('Chest', Quaternion(ax, math.radians(lean * 0.5)), rig.head('Chest'))
        if rig.has('Neck'): rig.turn('Neck', Quaternion(ax, math.radians(-lean * 0.7)), rig.head('Neck'))
        for x in ('Left', 'Right'):
            T = Tov[x][k] if Tov[x][k] is not None else A[x][k] + FWD * D[x][k]
            rig.two_bone(x + 'UpperLeg', x + 'LowerLeg', x + 'Foot', T, FWD * 0.3)
            rig.set_wrot(x + 'Foot', Rf[x][k])
        rows[k] = rig.capture()
    return None, {'drop_m': round(drop, 3), 'lean_deg': lean, 'stride_share': s, 'speed_before': round(v, 3)}


def mirror_rest(rig):
    """The rest skeleton reflected through the body's mid-plane: every joint where its twin's was, reflected, so each side has
    the other's lengths (an actor's two legs are not one length: CMU 80's 3.4 cm apart, 34's 5.4). Each bone keeps its roll."""
    arm = rig.arm; sw = lambda nm: nm.replace('Left', '#').replace('Right', 'Left').replace('#', 'Right')
    S_ = rig.Mi @ Matrix.Diagonal((-1.0, 1.0, 1.0, 1.0)) @ rig.M
    at = {b.name: (S_ @ b.head_local, S_ @ b.tail_local) for b in arm.data.bones}
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for nm in rig.order:
        eb = arm.data.edit_bones[nm]; roll = eb.roll
        eb.head, eb.tail = at[sw(nm) if sw(nm) in at else nm]; eb.roll = roll
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.__init__(arm)     # its binds, lengths and pose bones are the reflected skeleton's from here on


def mirror_rows(rig, rows, reflect=True):
    """Left and right swapped and the body reflected through its mid-plane (a left-handed capture made right-handed): each
    bone takes its mirror twin's turn from the bind, reflected (x -> -x in the clip's frame), on the reflected skeleton
    (mirror_rest): a mirrored pose on the take's own lengths stands on the wrong legs."""
    Mx = Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1)))
    sw = lambda nm: nm.replace('Left', '#').replace('Right', 'Left').replace('#', 'Right')
    took = []
    for r in rows:
        rig.pose(r)
        took.append(({nm: rig.rel(nm).to_matrix() for nm in rig.order}, rig.head('Hips')))
    if reflect: mirror_rest(rig)     # (`mirror_rest`: false in a job: the clip is a twin of one shipped before this step)
    rest = {nm: (Vector((0.0, 0.0, 0.0)), Quaternion()) for nm in rig.order}
    for k, (rel, hips) in enumerate(took):
        rig.pose(rest)
        for nm in rig.order:
            src = sw(nm) if sw(nm) in rel else nm
            R = (Mx @ rel[src] @ Mx).to_quaternion() @ rig.bind[nm]
            if nm == 'Hips':
                pb = rig.pb[nm]
                pb.matrix = rig.Mi @ (Matrix.Translation(Vector((-hips.x, hips.y, hips.z))) @ R.to_matrix().to_4x4()); rig.update()
            else:
                rig.set_wrot(nm, R)
        rows[k] = rig.capture()


# ----------------------------------------------------------------------------------------------------------------- the clips
HUMAN_ORDER = ['Hips', 'Spine', 'Chest', 'UpperChest', 'Neck', 'Head'] + [s + b for s in ('Left', 'Right') for b in
              ('Shoulder', 'UpperArm', 'LowerArm', 'Hand', 'UpperLeg', 'LowerLeg', 'Foot', 'Toes')]


def humanoid(arm):
    names = {b.name for b in arm.data.bones}
    mp = {h: h for h in HUMAN_ORDER if h in names}
    ib = sorted(n for n in names if n not in C.HUMAN)
    return {'mapping': mp, 'inbetween': ib,
            'rule': 'explicit: each Humanoid bone is the bone of its own name (LeftHand/RightHand are the hands); every other '
                    'bone is in-between (the wrist twist bones, Neck2, the hip joints, 100STYLE\'s Chest3), held at its rest '
                    'under convention D (docs/MOTION_ROOT_CAUSE.md §7, motion v6.1)'}


def evidence_for(d):
    ev = {'S1a': ['R31', 'R9', 'R10', 'cal'], 'S1b': ['R7', 'R8'], 'S1d': ['R17', 'R18', 'here: CMU 02_07 hands 9-27 cm apart'],
          'S2': ['R5', 'R6', 'R7', 'R8'], 'S3': ['R8'], 'S5': ['R12', 'R13'], 'S6a': ['R1', 'R2', 'R17'], 'S6b': ['R17', 'R18'],
          'S8': ['R1', 'R2'], 'S10': ['R19', 'R20', 'R21', 'R22', 'B11', 'B12', 'src B1 (XCOM 2 HurtFront/Back/Left/Right)'],
          'S16': ['cal', 'here: CMU 136_10 (a man), 100STYLE Crouched'], 'S17': ['cal'], 'S18': ['here: 100STYLE LeanLeft_ID'],
          'S20': ['design'], 'S21': ['R9', 'R10', 'R11']}
    return ev.get(d.get('state'), [])


def pin_feet(rig, rows, pin):
    """combat v4.2 (G13): a held stance's ankles set, every key, where the clip it follows leaves them (`pin`: Left/Right
    ankle positions in this clip's file frame, metres; `from`: that clip). For a hold cut from the same take as the clip
    before it, whose two plantings differ (the crouch-down's held contact points against the hold's own): the legs by
    two-bone IK, each foot's turn kept as captured. Returns the record (the largest move)."""
    worst = 0.0
    for k in range(len(rows)):
        rig.pose(rows[k])
        for s in ('Left', 'Right'):
            T = from_file(pin[s]); R0 = rig.wrot(s + 'Foot')
            worst = max(worst, (T - rig.head(s + 'Foot')).length)
            rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', T, knee_pole(rig, s, rows[k]))     # (B67 P2)
            rig.set_wrot(s + 'Foot', R0)
        rows[k] = rig.capture()
    return {'from': pin['from'], 'max_move_cm': round(worst * 100, 2)}


def turn_steps(rig, rows, sp):
    """An authored turn laid over captured steps (the men's throw with a long gun, 2026-12-22: his recovery ends 9.7 (thighs hung from the spine) or 12.2 deg short of
    the rifle's ready). `deg` to the body's right about the vertical through the pelvis's own middle, eased from key `keys[0]`
    to `keys[1]`; the trunk's bones take `share` of it (what each lacks against the state that follows), so the shoulders and
    the head do not swing past; each foot keeps its place and heading while it stands and takes the whole turn (its place about
    the pelvis's middle over the keys `about`) in its own captured swing (`swings`), the heights and the timing the capture's."""
    k0, k1 = sp['keys']; deg = float(sp['deg']); sw = sp['swings']; sh = sp['share']; n = len(rows); feet = ('Left', 'Right')
    c = Vector((0.0, 0.0, 0.0)); a, b = sp['about']
    for k in range(a, b + 1): rig.pose(rows[k]); c += rig.head('Hips') / float(b + 1 - a)
    q = lambda w: Quaternion((0.0, 0.0, 1.0), math.radians(-deg * w))     # (to the right: clockwise seen from above)
    part = lambda k, ab: smooth(min(1.0, max(0.0, (k - ab[0]) / float(ab[1] - ab[0]))))
    rec = {'deg_right': deg, 'keys': [k0, k1], 'swings': sw, 'share': sh, 'about_keys': [a, b], 'foot_moved_cm': {}, 'out_of_reach_keys': 0,
           'authored': "the turn is authored, laid over the capture's two recovery steps; every step, height and time is the capture's"}
    for k in range(min(k0, *[sw[s][0] for s in feet]) + 1, n):
        rig.pose(rows[k]); row = rows[k]; w = part(k, (k0, k1))
        A = {s: rig.head(s + 'Foot').copy() for s in feet}; F = {s: rig.wrot(s + 'Foot') for s in feet}
        names = [x for x in ('Spine', 'Chest', 'UpperChest', 'Neck', 'Head') if rig.has(x)]; R0 = {x: rig.wrot(x) for x in names}
        rig.set_wrot('Hips', q(w) @ rig.wrot('Hips'))
        for x in names: rig.set_wrot(x, q(w * sh[x]) @ R0[x])
        for s in feet:
            u = part(k, sw[s]); d = A[s] - c; T = q(u) @ Vector((d.x, d.y, 0.0)) + Vector((c.x, c.y, A[s].z))
            if k == n - 1: rec['foot_moved_cm'][s] = round((T - A[s]).length * 100, 2)
            if rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', T, knee_pole(rig, s, row)) > 0.002: rec['out_of_reach_keys'] += 1
            rig.set_wrot(s + 'Foot', q(u) @ F[s])
        rows[k] = rig.capture()
    return rec


def lead_in(rig, rows, pin, fps):
    """combat v4.2 (G13): a blow cut from the middle of a captured sequence starts where the sequence left the feet, not
    where the guard sets them (CMU 144_21's punches every half second: the rear foot still turned 5-8° from the punch
    before). Its first key's feet are set on the guard's (`pin`: each foot's ankle and toe joint in the shared frame, the
    guard's first key), blending into the capture's own footwork by `until_s` (the blow's cut: the rear foot pivots through
    it anyway, and the shift stays a slow one): the ankle by two-bone IK, the foot turned about up toward the guard's line.
    Returns the record."""
    T_end = float(pin['until_s']); worst, wturn = 0.0, 0.0
    for k in range(len(rows)):
        t = k / fps; w = 1.0 - smooth(t / max(1e-6, T_end))
        if w <= 0.0: break
        rig.pose(rows[k])
        for s in ('Left', 'Right'):
            A = rig.head(s + 'Foot'); To = rig.head(s + 'Toes')
            tA, tT = from_file(pin[s]['ankle']), from_file(pin[s]['toe'])
            cur = Vector((To.x - A.x, To.y - A.y, 0.0)); tgt = Vector((tT.x - tA.x, tT.y - tA.y, 0.0))
            ang = math.atan2(cur.x * tgt.y - cur.y * tgt.x, cur.dot(tgt))     # from the foot's line to the guard's, about up
            R0 = Quaternion(UP, ang * w) @ rig.wrot(s + 'Foot')
            T = A.lerp(tA, w)
            worst = max(worst, (T - A).length); wturn = max(wturn, abs(math.degrees(ang * w)))
            rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', T, rig.head(s + 'LowerLeg') - rig.head(s + 'UpperLeg') + FRONT * 0.05)
            rig.set_wrot(s + 'Foot', R0)
        rows[k] = rig.capture()
    return {'from': pin['from'], 'until_s': T_end, 'max_move_cm': round(worst * 100, 2), 'max_turn_deg': round(wturn, 1)}


def settle_in(rig, rows, pin, fps):
    """combat v4.4 (G13): a clip from another take that follows a hold (a rise from a crouched hold, a duck from a guard)
    starts on the hold's feet. Each foot is set where the hold has it (`pin`: each foot's ankle and toe joint in the shared
    frame, the hold's first key): the ankle by two-bone IK, the foot turned about up onto the hold's line, the captured
    motion kept relative to it, through the foot's first weight-bearing stance (still_stances, G4's rule); between that
    stance's end and the next one's start (the swing) it is carried onto the capture's own landing (smoothstep), so no
    planted foot slides. A foot that never leaves its first stance keeps the hold's place to the clip's end (its stance then
    the hold's). Run before planting (which then holds every stance's contact point). Returns the record."""
    n = len(rows); cap = {s: [] for s in ('Left', 'Right')}; an = {s: [] for s in cap}; ba = {s: [] for s in cap}; Rf = {s: [] for s in cap}
    for k in range(n):
        rig.pose(rows[k])
        for s in cap:
            cap[s].append((rig.head(s + 'Foot').copy(), rig.head(s + 'Toes').copy()))
            an[s].append(to_file(rig.head(s + 'Foot'))); ba[s].append(to_file(rig.head(s + 'Toes'))); Rf[s].append(rot_file(rig.wrot(s + 'Foot')))
    rec = {'from': pin['from']}; W = {}; K0 = {}
    carry = pin.get('swing') == 'carry'
    for s in cap:
        heel, ball, hl, bl = PL.sole_points(np.array(an[s]), np.array(ba[s]), np.array(Rf[s]), fps)
        st = still_stances(heel, ball, fps, PL.sole_floors(heel, ball))
        first = next((x for x in st if x[0] <= 2), None)
        k0 = first[1] if first else 0
        nxt = next((x for x in st if x[0] > k0), None)
        k1 = nxt[0] if nxt else n - 1
        if first and first[1] >= n - 1: k0 = k1 = None                  # never leaves its first stance
        if carry and k0 is not None: k1 = min(k1, k0 + int(round(0.4 * fps)))   # (v4.5: a run's strides: within its first swing)
        K0[s] = k0
        W[s] = [1.0 if k0 is None or k <= k0 else (0.0 if k >= k1 else 1.0 - smooth((k - k0) / max(1, k1 - k0))) for k in range(n)]
        rec[s] = {'stance_ends_s': round(k0 / fps, 3) if k0 is not None else None, 'next_stance_s': round(k1 / fps, 3) if k1 is not None else None}
    worst, wturn = 0.0, 0.0
    for k in range(n):
        rig.pose(rows[k])
        for s in ('Left', 'Right'):
            w = W[s][k]
            if w <= 0.0: continue
            A0, T0 = cap[s][0]; tA, tT = from_file(pin[s]['ankle']), from_file(pin[s]['toe'])
            cur = Vector((T0.x - A0.x, T0.y - A0.y, 0.0)); tgt = Vector((tT.x - tA.x, tT.y - tA.y, 0.0))
            ang = math.atan2(cur.x * tgt.y - cur.y * tgt.x, cur.dot(tgt))
            A = rig.head(s + 'Foot'); off = Vector((tA.x - A0.x, tA.y - A0.y, 0.0))
            if carry and K0[s] is not None and k > K0[s]:
                # (v4.5, `swing: carry`: a clip that travels) past its first stance the foot carries the shift it had at that
                # stance's end, let go over the swing, its captured path not turned (a turned path swings wide over a stride)
                Ak = cap[s][K0[s]][0]; rk = Quaternion(UP, ang) @ Vector((Ak.x - A0.x, Ak.y - A0.y, 0.0))
                D = Vector((A0.x + rk.x + off.x - Ak.x, A0.y + rk.y + off.y - Ak.y, 0.0))
                T = Vector((A.x + D.x * w, A.y + D.y * w, A.z))
            else:
                # the captured motion about the ankle's first place, turned with the foot onto the hold's line
                rel = Quaternion(UP, ang * w) @ Vector((A.x - A0.x, A.y - A0.y, 0.0))
                T = Vector((A0.x + rel.x + off.x * w, A0.y + rel.y + off.y * w, A.z))
            R0 = Quaternion(UP, ang * w) @ rig.wrot(s + 'Foot')
            worst = max(worst, (T - A).length); wturn = max(wturn, abs(math.degrees(ang * w)))
            rig.two_bone(s + 'UpperLeg', s + 'LowerLeg', s + 'Foot', T, rig.head(s + 'LowerLeg') - rig.head(s + 'UpperLeg') + FRONT * 0.05)
            rig.set_wrot(s + 'Foot', R0)
        rows[k] = rig.capture()
    rec.update(max_move_cm=round(worst * 100, 2), max_turn_deg=round(wturn, 1))
    return rec


def build_framed(d, take):
    """combat2fbx.build in a chain's shared frame (combat v4.1, docs/COMBAT_ANIMATION_STANDARD.md G13): every clip of one
    take's chain turned by the same yaw about the same origin (`frame`: yaw in radians about +Y, origin x, z in the take's
    own coordinates), never re-centred per clip (a seamed loop keeps the take's place), so the clips stand where the take
    stood them against each other. Imported based upon Original (the json's `root_basis: take`), the game places each clip
    in that frame; based upon the first key's centre of mass and body orientation (Unity's default as the importer sets
    it) each clip would stand where its own first key puts it, which a raise or an aim moves (G13)."""
    rows, pts, fps, hip, floor, meta, write, n = take
    fr = d['frame']
    Y = Quaternion((0.0, 1.0, 0.0), float(fr['yaw'])); o = Vector((float(fr['origin'][0]), 0.0, float(fr['origin'][1])))
    for r in rows:
        p = Y @ Vector((r['pos'].x - o.x, 0.0, r['pos'].z - o.z))
        r['pos'] = Vector((p.x, r['pos'].y - floor, p.z))
        r['loc']['root'] = (Y @ r['loc']['root']).normalized()
    if d.get('loop') == 'seam':
        seam = round(d.get('seam', 1.0) * fps); P = len(rows) - seam
        P = C.refine_seam([r['key'] for r in rows], P, seam, round(0.5 * fps)) if all('key' in r for r in rows) else P
        cyc = C.cut_loop(rows, 0, P, seam)
        out = C.resample_loop(cyc, C.OUT_FPS)
    elif d.get('loop') == 'pingpong':
        # a still stretch too short to loop on its own seam (CMU 79_96 stands 1.6 s before its raise: a seam loop chose a
        # 0.55 s cycle, under a breath): played forward and back, a closed loop of twice its length whose turns, on a stance
        # that barely moves, are under the capture's own sway
        out = C.resample_loop([{'loc': r['loc'], 'pos': r['pos']} for r in rows + rows[-2:0:-1]], C.OUT_FPS)
    elif d.get('loop') == 'pingpong_ease':
        # (v4.2) a guard held still between blows (0.2-0.7 s) whose hands still drift: forward and back as above, its time eased
        # at both turns (smoothstep) so it turns at rest, not with a jerk (the plain turn read 2-7 cm against the 0.5 limit)
        # (`stretch`: a window too short to turn at rest in its own time, 0.23 s, played that many times slower: a held guard)
        n = len(rows); fwd = []; N = max(2, int(round(n * float(d.get('stretch', 1.0)))))
        for i in range(N):
            t = (n - 1) * (lambda x: x * x * (3.0 - 2.0 * x))(i / max(1, N - 1)); a_ = int(min(n - 2, t)); f_ = t - a_
            ra, rb = rows[a_], rows[a_ + 1]
            fwd.append({'loc': {k: C.slerp(ra['loc'][k], rb['loc'][k], f_) for k in ra['loc']}, 'pos': ra['pos'].lerp(rb['pos'], f_)})
        out = C.resample_loop(fwd + fwd[-2:0:-1], C.OUT_FPS)
    else:
        out = C.resample([{'loc': r['loc'], 'pos': r['pos']} for r in rows], C.OUT_FPS)
    a, b = out[0]['pos'], out[-1]['pos']
    return out, (b.x - a.x, b.z - a.z), hip, meta, write, fps, n, floor


def make(d, out_dir):
    global FRONT, P1, P1B, PLAN
    name = d['name']; built = bool(d.get('built')); fps = C.OUT_FPS
    P1, P1B, PLAN = (False, False, False) if name in PLANT_P2_ONLY else (P1_ENV, P1B_ENV, PLAN_ENV)     # (B67: the P2-only clips)
    d = dict(d)
    fr_ = d.get('frame')
    FRONT = -FWD if fr_ and not str(fr_.get('ref', '')).startswith('pass 1') else FWD.copy()
    if d.get('mirror'): d['face'] = {'strike_R': 'strike_L', 'strike_L': 'strike_R'}.get(d.get('face'), d.get('face'))
    K.reset()
    C.HEAD_REBASE = None; C.HEAD_RECORD = None   # B66: set per take by the CMU readers (head_rebase.py)
    tmp = os.path.join(out_dir, '_tmp'); os.makedirs(tmp, exist_ok=True)
    bvh = os.path.join(tmp, name + '.bvh')
    speed = 0.0; travel = (0.0, 0.0); floor = 0.0
    if d.get('loop') == 'gait':
        out, speed, hip, meta, write, src_fps = gait_rows(d)
        n_src = None; d['_speed_gait'] = speed
    else:
        if d['db'] == 'cmu' and d.get('range'): d['range'] = tuple(d['range'])
        t = take(d)
        if t is None: print('  skip', name, '(no source)'); return None
        if not d.get('frame'):
            # B68: the facing as CF.build reads it (logged in every mode, for the check that the collar leaves it unchanged)
            d['_b68_facing'] = round(math.degrees(CF.facing_yaw(t[0], t[1], d.get('face', 'mean'))), 6); print('B68 facing', name, d['_b68_facing'])
            if str(d.get('face', '')).startswith('strike'):
                # (report only) the strike's reach peaks: the best and the runner-up local maximum, key and yaw
                hd = 'R' if d['face'].endswith('R') else 'L'
                rr = [math.hypot((p_[hd] - p_['chest']).x, (p_[hd] - p_['chest']).z) for p_ in t[1]]
                pk = sorted([k_ for k_ in range(len(rr)) if (k_ == 0 or rr[k_] >= rr[k_ - 1]) and (k_ == len(rr) - 1 or rr[k_] >= rr[k_ + 1])], key=lambda k_: -rr[k_])[:2]
                yw = lambda k_: round(math.degrees(-math.atan2((t[1][k_][hd] - t[1][k_]['chest']).x, (t[1][k_][hd] - t[1][k_]['chest']).z)), 2)
                print('B68 strike', name, json.dumps([[k_, round(rr[k_], 4), yw(k_)] for k_ in pk]))
        out, travel, hip, meta, write, src_fps, n_src, floor = build_framed(d, t) if d.get('frame') else CF.build(d, t)
    # B73: a CMU take's own knee DOF (tibia rx) per output row, for record_knees (BVH takes: the hinge rule there)
    src_rx, why = cmu_knee_rx(d, out) if d['db'] == 'cmu' else (None, 'not CMU')
    if d['db'] == 'cmu': print('B73 rx', name, 'rows' if src_rx is not None else 'NONE', round(why, 9) if src_rx is not None else why)
    write(bvh, out)
    bpy.ops.import_anim.bvh(filepath=bvh, axis_forward='-Z', axis_up='Y', global_scale=1.0, frame_start=1, use_fps_scale=False,
                            update_scene_fps=False, update_scene_duration=True, rotate_mode='QUATERNION')
    os.remove(bvh)
    sc = bpy.context.scene; sc.render.fps = fps; sc.render.fps_base = 1.0
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); arm.name = name
    rows = sample(arm, len(out))
    rig = Rig(arm)
    side = {}; track = None; ops = []
    # B68 (collar.py): the standing collar on the Rocketbox's, per source (before the mirror: the take's own sides) and, for
    # CMU, the clavicle following the humerus (after the mirror; inside put_palm; once more after the ops)
    COLLAR.clear()
    _sx = d.get('sex') or meta['sex']
    cp = CO.plan({'cmu': 'cmu', 'accad': 'accad'}.get(d['db'], 'style'), d['src'], d.get('set', {'f': 'f', 'm': 'm'}.get(_sx, 'both')), False)
    if cp is not None:
        COLLAR['bind'] = CO.Bind(arm)
        if CO.ANCHOR:
            for k in range(len(rows)):
                rig.pose(rows[k]); CO.anchor_pose(rig, COLLAR['bind'], cp); rows[k] = rig.capture()
    if d.get('mirror'):
        mirror_rows(rig, rows, d.get('mirror_rest', True)); ops.append('mirror')
        if cp is not None: COLLAR['bind'] = CO.Bind(arm)     # (the reflected skeleton's own)
    if cp is not None and CO.RHYTHM and cp['db'] == 'cmu':
        COLLAR['stand'] = CO.standing(COLLAR['bind'], cp)
        for k in range(len(rows)):
            rig.pose(rows[k]); CO.follow(rig, COLLAR['bind'], COLLAR['stand']); rows[k] = rig.capture()
        COLLAR['follow'] = True
    if src_rx is not None and d.get('mirror'): src_rx = [{'Left': x['Right'], 'Right': x['Left']} for x in src_rx]     # (B73: the twin's side)
    if P2: record_knees(rig, rows, src_rx, name)     # (B67 P2, B73: the capture's own knees, the leg IK's poles)
    b = d.get('build') or {}
    if b.get('op') == 'hit':
        _, info = op_hit(rig, rows, d, fps); side.update(info); ops.append('hit layer')
    if b.get('op') == 'crouch_gait':
        _, info = op_crouch_gait(rig, rows, d, fps); side['crouch_gait'] = info; speed *= b['stride']; ops.append('crouch gait by leg IK')
    if d.get('settle_in'):
        side['settle_in'] = settle_in(rig, rows, d['settle_in'], fps); ops.append("feet set on " + d['settle_in']['from'] + "'s, each carried to the capture's landing in its first swing")
    if d.get('turn_steps'):
        side['turn_steps'] = turn_steps(rig, rows, d['turn_steps']); ops.append("an authored turn of %.2f deg over his two recovery steps, into the long gun's ready" % d['turn_steps']['deg'])
    if d.get('plant', True) and d.get('loop') != 'gait' and not os.environ.get('SF_NO_PLANT'):   # (SF_NO_PLANT=1: unplanted, for comparison)
        PLANSTATE.update(n=0, plan=None)     # (B67 PLAN: a new set of three passes)
        side['plant_record'] = plant(rig, rows, fps, reach=d.get('plant_reach', False))
        side['plant_record']['second_pass'] = plant(rig, rows, fps, reach=d.get('plant_reach', False))     # the stances the planted clip shows, held too
        side['plant_record']['third_pass'] = plant(rig, rows, fps, reach=d.get('plant_reach', False))
        ops.append('feet planted')
    if d.get('pin_feet'):
        side['pin_feet'] = pin_feet(rig, rows, d['pin_feet']); ops.append('ankles set where ' + d['pin_feet']['from'] + ' leaves them')
    if d.get('lead_in'):
        side['lead_in'] = lead_in(rig, rows, d['lead_in'], fps); ops.append('first key\'s feet on ' + d['lead_in']['from'] + "'s, into the capture's by its cut")
    op = b.get('op')
    info = None
    if d.get('ik'): track, info = op_grip(rig, rows, d, fps); ops.append('weapon hands by IK (' + d['ik']['mode'] + ')')
    elif op == 'hold' or (op == 'hit' and b.get('hold')): track, info = op_hold(rig, rows, d, fps); ops.append('ready hold by IK')
    elif op == 'aim': track, info = op_aim(rig, rows, d, fps); ops.append('shoulder aim by IK')
    elif op == 'pistol_aim': track, info = op_pistol_aim(rig, rows, d, fps); ops.append('pistol aim by IK')
    elif op == 'reload': track, info = op_reload(rig, rows, d, fps); ops.append('reload hand path by IK')
    elif op == 'arc': track, info = op_arc(rig, rows, d, fps); ops.append('blade line on the captured blow')
    elif op == 'club2': track, info = op_arc(rig, rows, d, fps, club=True); ops.append('two-handed haft on the captured blow')
    elif op == 'hands_up': track, info = op_hands_up(rig, rows, d, fps); ops.append('hands up by IK')
    if info:
        ev = info.pop('_events', None)
        if ev: side['_events'] = ev
        side['ik_record'] = info
    if op == 'hit' and side.get('_events') is None: pass
    if op in ('reload', 'hands_up') and d.get('plant', True):
        PLANSTATE.update(n=0, plan=None)     # (B67 PLAN: a new set of three passes)
        side['plant_record'] = plant(rig, rows, fps, reach=d.get('plant_reach', False)); side['plant_record']['second_pass'] = plant(rig, rows, fps, reach=d.get('plant_reach', False))
        side['plant_record']['third_pass'] = plant(rig, rows, fps, reach=d.get('plant_reach', False))
        ops.append('feet planted (after the stance was lengthened)')
    if side.get('plant_record'):     # (B74: after the clip's last plant set; the record's last pass says which feet are lifted)
        sw = swing_drags(rig, rows, fps, side['plant_record'], name)
        if sw: side['plant_record']['swing'] = sw
    if COLLAR.get('follow'):
        # B68: the rhythm once more on the final arms (arms the ops moved without put_palm); the hand's residual shift recorded
        res = {'Left': [], 'Right': []}; gs = {'Left': [], 'Right': []}
        for k in range(len(rows)):
            rig.pose(rows[k]); mv, g = CO.follow(rig, COLLAR['bind'], COLLAR['stand']); rows[k] = rig.capture()
            for s_ in ('Left', 'Right'): res[s_].append(mv[s_] * 100.0); gs[s_].append(g[s_])
        cp['rhythm_g'] = CO.summary(gs); cp['rhythm_final_hand_shift_cm'] = CO.summary(res)
        if os.environ.get('B70_TRACE'): print('B70R', name, json.dumps({s_: [round(max(res[s_]), 4), round(sorted(res[s_])[min(len(res[s_]) - 1, int(0.98 * len(res[s_])))], 4)] for s_ in res}))
    COLLAR.clear()
    if b.get('heel_down'):     # (Y1 rev 4: the rear foot's heel set down, after the arms and the collar are final)
        side['heel_down'] = heel_down(rig, rows, b['heel_down'], name); ops.append('rear heel set down on its ball (Y1 rev 4)')
    unbend_backward(rig, rows, name)     # (B73 (b): no knee left bent backward)
    write_action(arm, rows, name)
    sc.frame_start = 1; sc.frame_end = len(rows)      # the FBX exporter bakes the scene's range
    C.t_pose_key(arm, sc)
    ib = C.straighten_inbetweens(arm, len(rows))
    path = os.path.join(out_dir, name + '.fbx')
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', object_types={'ARMATURE'},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP')
    K.write_model_meta(path, f'{REL}/{name}.fbx')
    # (v4.7) a hands-up enter is a one-shot whatever its base's loop: op_hands_up's `enter` raises the hands once over its
    # base (a looped stance, as v4.7's on her guard, guard_f2_built's own rows) and the state goes on to its hold
    loop = bool(d.get('loop')) and not (d.get('build') or {}).get('enter')
    tl = math.hypot(*travel)
    root = bool(d.get('root')) or ((not loop) and tl > 0.15)
    sex = d.get('sex') or meta['sex']
    events = dict(d.get('events_frames') or {}); events.update(side.pop('_events', {}) or {})
    timing = None
    if d.get('timing'):
        timing = dict(J.TIMING[d['timing']]); timing['ref'] = d['timing']
        if d.get('timing_measured'): timing['measured'] = d['timing_measured']
    js = dict(name=name, src=meta['src'], loop=loop, speed=round(float(speed), 3), root=bool(root), hip=round(float(hip), 4), fps=fps, frames=len(rows),
              src_fps=meta['src_fps'], sex=sex, sex_source=d.get('sex_source') or meta.get('sex_source'), set=d.get('set', {'f': 'f', 'm': 'm'}.get(sex, 'both')),
              licence=meta['licence'], source=meta['source'], state=d.get('state'), gate=d.get('gate'), kind=d.get('kind', ''), weapon=d.get('weapon', 'any'),
              two_hands=bool(track and track.off and any(k['w_off'] > 0 for k in track.keys)),
              source_kind='built' if built else 'captured',
              authoring=(f"built on capture {meta['src']} (" + '; '.join(ops) + ')') if built else ('captured (' + ('; '.join(ops) or 'as captured') + ')'),
              evidence=evidence_for(d) if built else None, range=list(d['range']) if d.get('range') else None, facing=d.get('face', 'mean'),
              travel_m=[round(travel[0], 3), round(travel[1], 3)], root_note=('travels %.2f m: apply as root motion' % tl) if root else 'in place',
              closed=(d.get('loop') == 'gait' and not d.get('_open')), cycle=C.REFINE if d.get('loop') == 'gait' else None, flips_repaired=d.get('_flips') or None,
              inbetween=ib or None, resolved=bool(meta.get('resolved')), floor_shift_m=-floor if floor else 0.0, mirrored=bool(d.get('mirror')),
              events=events or None, events_kind=d.get('events'), timing=timing, humanoid=humanoid(arm), replaces=d.get('replaces'), stature_est_m=d.get('stature_est_m'),
              speed_root=round(d['_speed_root'], 3) if d.get('_speed_root') else None, plant=PL.summary(d.get('_plant')) if d.get('_plant') else None)
    if d.get('frame'):
        # combat v4.1 (G13): the clip stands in its chain's shared frame; the importer places it there (Root Transform
        # Rotation and Position XZ baked, based upon Original) instead of at its own first key's centre of mass
        js['root_basis'] = 'take'
        js['chain'] = d.get('chain')
        js['frame'] = {'yaw_deg': round(math.degrees(float(d['frame']['yaw'])), 3), 'origin_m': [round(float(v), 4) for v in d['frame']['origin']],
                       'ref': d['frame'].get('ref'), 'note': d['frame'].get('note')}
        if d['frame'].get('front'): js['frame']['front'] = d['frame']['front']     # (v4.6: what sets the frame's front)
    if d.get('root_travel'):
        # combat v4.2 (G13): a clip whose root motion the game applies, and where its root stands at the cut the next state
        # is written (that state's `after`)
        js['root_travel'] = d['root_travel']
    if d.get('resolve_at') and events and events.get(d['resolve_at']):
        # combat v4.5: the key at which CombatMotion resolves the action (the projectile leaves, the next turn may start); the
        # rest of the clip is its recovery, which plays on and which the next order may blend out (README of the v4.5 stage)
        k = int(events[d['resolve_at']][0])
        js['resolve_at'] = {'event': d['resolve_at'], 'frame': k, 's': round(k / fps, 3), 'recovery_s': round((len(rows) - 1 - k) / fps, 3)}
    if d.get('step_arms'):
        # combat v4.4: a re-stance step whose hands leave or take up the fighting guard ('lower', 'raise'); the runtime picks
        # it only out of or into a guard (README of the v4.4 stage)
        js['step_arms'] = d['step_arms']
    if d.get('root_apply'):
        # combat v4.4: a clip whose horizontal root motion the game applies (Core CombatMotion: RootXZ.Apply), named here so the
        # stance audit places its pose against each key's own centre of mass
        js['root_apply'] = True
    if d.get('after'):
        js['after'] = {'clip': d['after'], 'note': "written with its origin where that clip's applied root motion leaves the root at its cut, "
                                                  "+Z that clip's first-key body orientation (root_basis: take)"}
    if d.get('loop') == 'gait':
        # the body's facing against its travel (+Z): 0 walking forward, 180 backward, +/-90 sideways (the editor turns the root)
        rig.pose(rows[len(rows) // 2]); acc = Vector((0.0, 0.0, 0.0))
        for r in rows[::3]:
            rig.pose(r); l = rig.head('LeftUpperLeg') - rig.head('RightUpperLeg'); acc += l.cross(UP)
        js['travel_vs_facing_deg'] = round(math.degrees(math.atan2(acc.x * FWD.y - acc.y * FWD.x, acc.x * FWD.x + acc.y * FWD.y)), 1)
    js.update(side)
    if cp is not None:
        if d.get('_b68_facing') is not None:
            cp['facing_yaw_deg'] = d['_b68_facing']; cp['facing_read_on'] = 'the source skeleton as the control reads it (no L0, no anchor, no rhythm)'
        js['collar'] = cp     # B68: the collar's record (none in a control)
    if C.HEAD_RECORD:
        js['head_rebase'] = C.HEAD_RECORD     # B66: the head re-based on its subject's offset or its BASE window (head_rebase.py)
    if d.get('feet_zero_record'): js['feet_zero'] = d['feet_zero_record']     # both feet's zero from the take's own standing keys (feet_zero.py)
    C.HEAD_REBASE = None; C.HEAD_RECORD = None
    if track: js['ik'] = track.json()
    if d.get('weapon') in ('long', 'pistol') and d.get('state') in ('S1a', 'S1b', 'S2', 'S3', 'S17', 'S18', 'S21'):
        js['layer_recoil'] = RECOIL['pistol' if d['weapon'] == 'pistol' else 'long']
    js = {k: v for k, v in js.items() if v is not None}
    with open(os.path.join(out_dir, name + '.json'), 'w') as f: json.dump(js, f, indent=1)
    C.verify_inbetweens(path)
    print(f"clip {name}: {len(rows)} frames @30 from {meta['src_fps']} fps, {'built' if built else 'captured'}, sex {sex}, ops: {', '.join(ops) or '-'}")
    return js


RECOIL = {   # the runtime recoil layer (S4; Fighter.Recoil): a kick that peaks within tens of milliseconds and settles in 0.1-0.3 s
    'long': dict(kick_chest_pitch_deg=2.6, shoulder_push_cm=1.5, rise_s=0.03, settle_tau_s=0.10, burst_climb_deg=0.6,
                 shotgun=dict(kick_chest_pitch_deg=5.0, shoulder_push_cm=3.0, settle_tau_s=0.25),
                 bolt_cycle=dict(main_hand_to_bolt_s=0.8, path='grip -> bolt handle up and back -> forward and down -> grip (design)'),
                 evidence=['R6 (bracing before a live round)', 'R26 (recoil momentum = the projectile\'s and the gas\'s)', 'design: settles as exp(-t/0.1 s), Fighter.Recoil']),
    'pistol': dict(muzzle_flip_deg=7.0, wrist_share=0.6, elbow_share=0.4, rise_s=0.025, settle_tau_s=0.12,
                   evidence=['R26', 'design: the wrists and elbows take the kick (standard S4)']),
}


def main():
    a = sys.argv[sys.argv.index('--') + 1:]
    plan, out_dir = json.load(open(a[0])), a[1]
    only = set(a[2].split(',')) if len(a) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    done, failed = [], []
    for d in plan:
        if only and d['name'] not in only: continue
        if d.get('missing'): failed.append((d['name'], 'missing source')); continue
        try:
            if make(d, out_dir): done.append(d['name'])
        except SystemExit as e:
            failed.append((d['name'], str(e))); print('FAILED', d['name'], e)
    tmp = os.path.join(out_dir, '_tmp')
    if os.path.isdir(tmp) and not os.listdir(tmp): os.rmdir(tmp)
    print(f'combat v4: {len(done)} clips; failed: {failed}')


if __name__ == '__main__':
    main()
