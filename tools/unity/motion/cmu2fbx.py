"""Captured motion for Unity's Humanoid: CMU ASF/AMC trials -> one FBX per clip with a Mecanim-named skeleton.

    blender -b --python tools/unity/motion/cmu2fbx.py -- <cmu dir> <out dir> [clip,clip]

The CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu) is free for all uses; credit in CREDITS.md. Each
trial is read (ASF skeleton, AMC frames), gaits are cut to one stride by the legs' rhythm and loops are seam-blended
(the same rules as the web pipeline's tools/assets/motion/cmu.mjs), then written as BVH, imported into Blender,
the bones renamed to Mecanim names, and exported as FBX with the animation baked at 30 fps. Unity imports each as a
Humanoid clip that retargets to every person. Walks play in place (the steady travel removed, the stride's own surge
and sway kept in the pose); falls keep root motion.

Gaits (motion v6): a walk's loop ends closed (its stride resampled to whole keys, its last key its first: v4's convention), a
jog's or a run's open (v5's), and every gait's stance feet are planted by leg IK (plant.py: the contact point, heel then
ball, held still on the ground; the json's `speed` from the planted stride, `speed_root` the travel of the trial's root,
`plant` the record). SF_NO_PLANT=1 makes the unplanted loops (comparison only).

Each clip's json names its source person as the database records them (`sex`: m, f, or u for not recorded; CMU records
sex only in a subject's title), the set it is for (`set`: m, f or both; LocomotionBuild picks by the person's sex) and the
frame rate the trial was read at (`src_fps`, docs/qa/motion_calibration.md). Women's captures from ACCAD (BVH) are made by
the sibling accad2fbx.py, which reuses this file's cutting and export.
"""
import bpy, math, os, sys
from mathutils import Quaternion, Vector, Euler, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'kits'))
import kitlib as K
import plant as PL
import collar   # B68: the shoulder girdle per source (SF_COLLAR_*)

CMU = OUT = ONLY = None
HEAD_REBASE = None   # B66: B^T of the take being read (a Quaternion), set by set_head_rebase; None: as captured
HEAD_RECORD = None
REL = 'Assets/SecondFace/Motion'
UNIT = 0.0254 / 0.45
SRC_FPS, OUT_FPS = 120, 30
# the frame rate CMU lists for each subject captured at another than 120 fps (the database's index, "framerate"): read at
# 120, subject 77's standing idle played at twice its speed in the game (2026-11-17); set per clip below
RATES = {'77': 60}
# how the loop is chosen (refine_cycle, refine_seam): 'off' the legs' rhythm alone (gait_cycle) and the range's own end;
# 'near' the best-matching ends within a tenth of a stride of it; 'wide' within half a stride. Each clip keeps the choice
# whose loop passes clip_qa.py best (the clip's json says which: `cycle`), all of them the actor's own strides
REFINE = os.environ.get('SF_REFINE', 'near')
# a gait loop's seam as a share of its stride (blended with an eased weight); 0.12 unless a clip's best loop needs longer
SEAM = float(os.environ.get('SF_SEAM', '0.12'))
# loops end open (motion v5, as v1): no closing key. A closed loop (its last key its first, v3-v4) with Unity's Loop Pose popped
# the stance foot once a stride in game (jog_test, 2026-11-17: the open cut reads W6 0, every closed one lifted it 4-9 cm).
# SF_CLOSED_LOOP=1 makes v4's closed loops (for comparison only)
OPEN = not os.environ.get('SF_CLOSED_LOOP')
# motion v6: every gait's stance feet planted by leg IK (plant.py: the contact point rolling heel to ball held still on the
# ground, the speed from the planted stride). SF_NO_PLANT=1 makes v5's unplanted loops (for comparison only)
PLANT = not os.environ.get('SF_NO_PLANT')
# motion v6: a walk's loop ends closed (v4's convention: the stride resampled to a whole number of keys, its last key its first,
# so Unity's Loop Pose has nothing to spread), a jog's or a run's open (v5's). In game (editor, 2026-11-17, a 14-person pick):
# v5's open walks regressed against v4's closed ones (W1 6-7 % of frames on 3 of 7 women on walk_f_b, W6 2.7-3.1 cm on two
# men), while v5's open jogs and runs passed W1 and W6 where v4's closed ones lifted a stance foot. A walk is a gait whose
# stride is under WALK_MAX m/s; SF_CLOSED_LOOP=1 / SF_OPEN_LOOP=1 make every gait one or the other (trials)
WALK_MAX = 2.0


def closed_loop(d, speed):
    if os.environ.get('SF_CLOSED_LOOP'): return True
    if os.environ.get('SF_OPEN_LOOP'): return False
    return d.get('closed', speed < WALK_MAX)
PL.DEBUG = bool(os.environ.get('SF_PLANT_DEBUG'))
# listed at 120 but captured at 60: their own jumps fit gravity at 56-61 fps (141/106: jumps 04-06; 143: 05-06) and their runs
# read at 120 would be 335-354 steps a minute (clip_qa.py, docs/qa/motion_calibration.md); 106 ("Female General Subject") is
# byte for byte 141
RATES.update({'141': 60, '106': 60, '143': 60})
# the source person's sex as CMU records it (only in a subject's title): 104 "neutral Male walk"; 106/141 "Female General
# Subject"; 111/114 a woman pregnant, 113 the same woman after. Others: not recorded (u)
SEX = {'104': 'm', '106': 'f', '141': 'f', '111': 'f', '113': 'f', '114': 'f'}

CLIPS = [
    # men's set (the old names): captures whose subjects' sex CMU does not record, and CMU 104 ("neutral Male walk").
    # walk_slow from 07_03 (1.02 m/s, 97 steps/min), not 07_04 (83 steps/min, a walk ratio past real people's); 104's walks
    # at their natural cadence (104_35's 74 steps/min out); carry from 70_10 (12.5 lb, 94 steps/min), not 70_01 (75)
    {'name': 'walk', 'src': '07_01', 'loop': 'gait', 'set': 'm', 'cycle': 'wide', 'seam_share': 0.25}, {'name': 'walk_b', 'src': '08_01', 'loop': 'gait', 'set': 'm', 'cycle': 'near', 'seam_share': 0.25}, {'name': 'walk_slow', 'src': '07_03', 'loop': 'gait', 'set': 'm', 'cycle': 'wide', 'seam_share': 0.12},
    {'name': 'walk_brisk', 'src': '07_12', 'loop': 'gait', 'set': 'm'}, {'name': 'jog', 'src': '35_17', 'loop': 'gait', 'set': 'm', 'cycle': 'near', 'seam_share': 0.25}, {'name': 'jog_b', 'src': '16_35', 'loop': 'gait', 'set': 'm', 'cycle': 'off', 'seam_share': 0.12},
    {'name': 'run', 'src': '09_01', 'loop': 'gait', 'set': 'm', 'cycle': 'near', 'seam_share': 0.25}, {'name': 'carry', 'src': '70_10', 'loop': 'gait', 'set': 'both', 'cycle': 'wide', 'seam_share': 0.12, 'sex': 'm', 'sex_source': "the take's own file names its subject Male1 (\\\\sashay\\E\\Suitcase\\...\\Male1.ASF); CMU's title records no sex", 'stature_est_m': 1.67}, {'name': 'sneak', 'src': '136_09', 'loop': 'gait', 'set': 'both', 'cycle': 'near', 'seam_share': 0.25, 'sex': 'm', 'sex_source': "the take's own file names its subject male (G:\\JayActor3\\...\\male.ASF); CMU's title records no sex", 'stature_est_m': 1.68},
    {'name': 'walk_c', 'src': '104_19', 'loop': 'gait', 'set': 'm'}, {'name': 'walk_slow_b', 'src': '104_02', 'loop': 'gait', 'set': 'm', 'cycle': 'wide', 'seam_share': 0.12},
    {'name': 'jog_c', 'src': '104_01', 'loop': 'gait', 'set': 'm'}, {'name': 'run_b', 'src': '104_37', 'loop': 'gait', 'set': 'm'},
    # the standing idle at its real speed (77 at 60 fps: the same frames as before, now 11.2 s, not 5.6). Both fail the
    # clips' K1 (the actors' own knees bent 11-22°) and 77_02 holds the head 35-42° down (H1): the men's idle is now ACCAD
    # Male2's Stand (accad2fbx.py, idle_m); these stay for reference
    {'name': 'idle', 'src': '77_02', 'loop': 'seam', 'range': (1.0, 14.6), 'seam': 2.4, 'set': 'm'}, {'name': 'idle_b', 'src': '82_08', 'loop': 'seam', 'range': (0.5, 6), 'seam': 1.2, 'set': 'm'},
    # women's captures (CMU 111/113/114: one woman, pregnant and after; 141 = 106 "Female General Subject", 60 fps): women only
    {'name': 'idle_c', 'src': '111_28', 'loop': 'seam', 'range': (2, 10), 'seam': 1.2, 'set': 'f'}, {'name': 'idle_d', 'src': '113_21', 'loop': 'seam', 'range': (2, 10), 'seam': 1.2, 'set': 'f'},
    {'name': 'walk_f_c', 'src': '113_25', 'loop': 'gait', 'set': 'f', 'cycle': 'near', 'seam_share': 0.12}, {'name': 'jog_f', 'src': '141_02', 'loop': 'gait', 'set': 'f', 'cycle': 'off', 'seam_share': 0.25}, {'name': 'jog_f_b', 'src': '141_03', 'loop': 'gait', 'set': 'f', 'cycle': 'wide', 'seam_share': 0.12},
    {'name': 'stretch', 'src': '141_13', 'loop': False, 'range': (0, 6), 'set': 'f'},
    # the men's stretch and yawn: CMU 143 "Stretch And Yawn" (60 fps, listed 120: its C3D header and its jumps say 60). Its own
    # file labels its subject Male1; its skeleton puts him at about 1.51 m (short for a man: CMU 141, a woman, 1.55; 104 and 07,
    # men, 1.67 and 1.64): back in the men's set on the label (2026-11-17). carry and sneak: their files label men too
    {'name': 'stretch_m', 'src': '143_30', 'loop': False, 'range': (0.3, 6.1), 'set': 'm', 'sex': 'm', 'sex_source': "the take's own file names its subject Male1 (H:\\Male1\\Project 1\\Capture day 1\\Session 1\\Male1.ASF); CMU's title records no sex", 'stature_est_m': 1.51}, {'name': 'yawn', 'src': '111_32', 'loop': False, 'range': (0, 6.2), 'set': 'f'},
    {'name': 'yawn_b', 'src': '113_23', 'loop': False, 'range': (0, 8.4), 'set': 'f'}, {'name': 'sit', 'src': '114_05', 'loop': 'seam', 'range': (4, 14), 'seam': 1.2, 'set': 'f'},
    # everyone (sex not recorded; gestures and work): to be split by sex when captures of both are found
    {'name': 'sit_stool', 'src': '13_04', 'loop': 'seam', 'range': (3, 9), 'seam': 1.0}, {'name': 'sit_ground', 'src': '82_05', 'loop': 'seam', 'range': (4, 14), 'seam': 1.2, 'max_rate': 600.0},
    {'name': 'talk', 'src': '18_08', 'loop': 'seam', 'range': (2, 14), 'seam': 1.0}, {'name': 'talk_b', 'src': '19_08', 'loop': 'seam', 'range': (2, 14), 'seam': 1.0},
    {'name': 'argue', 'src': '18_10', 'loop': 'seam', 'range': (2, 12), 'seam': 1.0}, {'name': 'drink', 'src': '13_09', 'loop': False, 'range': (0, 8)},
    {'name': 'wave', 'src': '13_26', 'loop': False, 'range': (1, 6)}, {'name': 'sweep', 'src': '13_23', 'loop': 'seam', 'range': (12, 20), 'seam': 1.2},
    {'name': 'guard', 'src': '13_17', 'loop': 'seam', 'range': (2, 8), 'seam': 0.8}, {'name': 'fall', 'src': '90_16', 'loop': False, 'root': True},
    # (sweep: 12-20 s of the take, its cleanest loop: 0.5 cm/s of slide past the capture's, where 2-10 s gave 3.4)
    {'name': 'pickup', 'src': '26_09', 'loop': False, 'range': (0, 6)},
]

MECANIM = {
    'root': 'Hips', 'lowerback': 'Spine', 'upperback': 'Chest', 'thorax': 'UpperChest', 'lowerneck': 'Neck', 'upperneck': 'Neck2', 'head': 'Head',
    'lclavicle': 'LeftShoulder', 'lhumerus': 'LeftUpperArm', 'lradius': 'LeftLowerArm', 'lwrist': 'LeftWristTwist', 'lhand': 'LeftHand', 'lfingers': 'LeftIndexProximal', 'lthumb': 'LeftThumbProximal',
    'rclavicle': 'RightShoulder', 'rhumerus': 'RightUpperArm', 'rradius': 'RightLowerArm', 'rwrist': 'RightWristTwist', 'rhand': 'RightHand', 'rfingers': 'RightIndexProximal', 'rthumb': 'RightThumbProximal',
    'lhipjoint': 'LeftHipJoint', 'lfemur': 'LeftUpperLeg', 'ltibia': 'LeftLowerLeg', 'lfoot': 'LeftFoot', 'ltoes': 'LeftToes',
    'rhipjoint': 'RightHipJoint', 'rfemur': 'RightUpperLeg', 'rtibia': 'RightLowerLeg', 'rfoot': 'RightFoot', 'rtoes': 'RightToes',
}

# --- ASF / AMC (port of cmu.mjs) ------------------------------------------------------------------------------------
def q_euler(x, y, z):
    """ASF euler (degrees, static XYZ) -> quaternion."""
    return Quaternion((0, 0, 1), math.radians(z)) @ Quaternion((0, 1, 0), math.radians(y)) @ Quaternion((1, 0, 0), math.radians(x))

def parse_asf(text):
    lines = [l.strip() for l in text.splitlines()]
    lines = [l for l in lines if l and not l.startswith('#')]
    bones = {'root': {'name': 'root', 'direction': Vector((0, 0, 0)), 'length': 0.0, 'axis': (0, 0, 0), 'dof': ['tx', 'ty', 'tz', 'rx', 'ry', 'rz'], 'parent': None, 'children': []}}
    i, section = 0, ''
    while i < len(lines):
        l = lines[i]
        if l.startswith(':'): section = l.split()[0]; i += 1; continue
        if section == ':root':
            p = l.split()
            if p[0] == 'order': bones['root']['dof'] = [s.lower() for s in p[1:]]
            i += 1; continue
        if section == ':bonedata':
            if l == 'begin':
                b = {'direction': Vector((0, 0, 0)), 'length': 0.0, 'axis': (0, 0, 0), 'dof': [], 'children': [], 'parent': None}
                i += 1
                while lines[i] != 'end':
                    p = lines[i].split()
                    if p[0] == 'name': b['name'] = p[1]
                    elif p[0] == 'direction': b['direction'] = Vector([float(x) for x in p[1:4]])
                    elif p[0] == 'length': b['length'] = float(p[1])
                    elif p[0] == 'axis': b['axis'] = tuple(float(x) for x in p[1:4])
                    elif p[0] == 'dof': b['dof'] = [s.lower() for s in p[1:]]
                    i += 1
                bones[b['name']] = b
            i += 1; continue
        if section == ':hierarchy':
            if l not in ('begin', 'end'):
                p = l.split()
                for c in p[1:]: bones[c]['parent'] = p[0]; bones[p[0]]['children'].append(c)
            i += 1; continue
        i += 1
    for b in bones.values():
        b['C'] = q_euler(*b['axis']); b['Cinv'] = b['C'].inverted()
    collar.l0_bones(bones)     # B68 (SF_COLLAR_L0): each clavicle within 15 deg of the lateral, so Unity's setup leaves it
    return bones

def parse_amc(text):
    frames, cur = [], None
    for raw in text.splitlines():
        l = raw.strip()
        if not l or l.startswith('#') or l.startswith(':'): continue
        if l.isdigit(): cur = {}; frames.append(cur); continue
        p = l.split(); cur[p[0]] = [float(x) for x in p[1:]]
    return frames

def set_head_rebase(trial, asf, amc, fps):
    """B66: the take's head re-base (head_rebase.rebase: the take's own calibration BASE window where it has one, else its
    subject's offset, the mean of the subject's rests; main's ruling, 2026-12-18), or none when SF_HEAD_REBASE=0. Sets
    HEAD_REBASE for local_rotations and returns the record for the clip's json."""
    global HEAD_REBASE, HEAD_RECORD
    import head_rebase as HR
    Bm, rec = HR.rebase(trial, asf, amc, fps)
    HEAD_REBASE = None if Bm is None else Matrix([list(r) for r in Bm.T]).to_quaternion().normalized()
    HEAD_RECORD = rec
    return rec


def local_rotations(bones, frame):
    """Per bone: the rotation relative to its parent's frame (all rest frames are world-aligned in ASF), and the root position."""
    out, root_pos = {}, Vector((0, 0, 0))
    for name, b in bones.items():
        vals = frame.get(name, [])
        rx = ry = rz = tx = ty = tz = 0.0
        for k, d in enumerate(b['dof']):
            v = vals[k] if k < len(vals) else 0.0
            if d == 'rx': rx = v
            elif d == 'ry': ry = v
            elif d == 'rz': rz = v
            elif d == 'tx': tx = v
            elif d == 'ty': ty = v
            elif d == 'tz': tz = v
        out[name] = (b['C'] @ q_euler(rx, ry, rz) @ b['Cinv']).normalized()
        if name == 'root': root_pos = Vector((tx, ty, tz)) * UNIT
    if HEAD_REBASE is not None and 'head' in out:
        # B66 (H1's source fix): the head re-based on its BASE window or its subject's rests (head_rebase.py):
        # Head' = Head B^T, i.e. the head's local rotation times B^T on the right; no other bone changes
        out['head'] = (out['head'] @ HEAD_REBASE).normalized()
    return out, root_pos

def world_pose(bones, locals_, root_pos):
    """World rotation and tail position per bone."""
    out = {}
    def visit(name, parent_q, head):
        b = bones[name]
        q = (parent_q @ locals_[name]).normalized()
        d = q @ b['direction']
        tail = head + d * (b['length'] * UNIT)
        out[name] = (q, head, tail)
        for c in b['children']: visit(c, q, tail)
    visit('root', Quaternion(), root_pos)
    return out

class Legs:
    """The legs of a CMU skeleton for plant.py: each side's hip, knee, ankle and ball joints and the world rotations of the
    thigh's parent, the thigh, the shin and the foot (world_pose: a bone's rotation places its tail), written back as local
    rotations."""
    SIDES = ('Left', 'Right')
    BONES = {'Left': ('lhipjoint', 'lfemur', 'ltibia', 'lfoot'), 'Right': ('rhipjoint', 'rfemur', 'rtibia', 'rfoot')}
    JOINTS = ('lfemur', 'ltibia', 'lfoot', 'rfemur', 'rtibia', 'rfoot')
    CHAIN = {'Left': ('lfemur', 'ltibia', 'lfoot'), 'Right': ('rfemur', 'rtibia', 'rfoot')}

    def __init__(self, bones): self.bones = bones

    def fk(self, row):
        wp = world_pose(self.bones, row['loc'], row['pos'])
        out = {}
        for s, (hj, fe, ti, fo) in self.BONES.items():
            out[s] = {'H': wp[fe][1], 'K': wp[fe][2], 'A': wp[ti][2], 'B': wp[fo][2], 'Wp': wp[hj][0], 'Wt': wp[fe][0], 'Ws': wp[ti][0], 'Wf': wp[fo][0]}
        return out

    def set(self, row, s, Wt, Ws, Wf, Wp):
        hj, fe, ti, fo = self.BONES[s]
        row['loc'][fe] = (Wp.inverted() @ Wt).normalized()
        row['loc'][ti] = (Wt.inverted() @ Ws).normalized()
        row['loc'][fo] = (Ws.inverted() @ Wf).normalized()


def hip_height(bones):
    hj, fe, ti, fo = bones['lhipjoint'], bones['lfemur'], bones['ltibia'], bones['lfoot']
    return (-hj['direction'].y * hj['length'] + fe['length'] + ti['length'] + max(0.0, -fo['direction'].y * fo['length'])) * UNIT

# --- clip cutting (gait cycle, seam loops) ----------------------------------------------------------------------------
def gait_cycle(feet_z):
    n = len(feet_z); mean = sum(feet_z) / n; s = [v - mean for v in feet_z]
    lag0, lag1 = round(0.5 * SRC_FPS), min(n - 1, round(2.2 * SRC_FPS))
    corr = []
    for lag in range(lag0, lag1 + 1):
        c = m = 0
        for i in range(n - lag): c += s[i] * s[i + lag]; m += 1
        corr.append(c / max(1, m))
    best = max(corr); P = lag0 + corr.index(best)
    for k in range(1, len(corr) - 1):
        if corr[k] > corr[k - 1] and corr[k] >= corr[k + 1] and corr[k] > best * 0.55: P = lag0 + k; break
    seam = round(P * SEAM)
    margin = max(0, min(round(0.4 * SRC_FPS), (n - P - seam - 1) // 2))
    start, top = margin, -1e9
    for i in range(margin, n - margin - P - seam):
        if s[i] > top: top = s[i]; start = i
    if start + P + seam >= n: raise SystemExit(f'trial too short for a cycle: {n} frames, period {P}')
    return P, start, seam

def slerp(a, b, t):
    """The shortest-path slerp: mathutils' slerp takes q and -q (the same rotation) as different ends and swung the long
    way round between frames whose signs differed, a hand or a foot turning up to 180° in one frame (idle_c, jog_c, run_b,
    sit_ground, 2026-11-17)."""
    if a.dot(b) < 0.0: b = Quaternion((-b.w, -b.x, -b.y, -b.z))
    return a.slerp(b, t)

MAX_RATE = 2000.0    # deg/s: no joint of these clips turns faster (a thrown arm's peak); a capture's faster step is its solver's flip

def repair_flips(rows, fps, log=None, max_rate=None, skip=()):
    """A capture's solver now and then turns a joint over for a few frames and back (a foot or a hand flipped up to 180°
    and back within 2-3 frames at 30 fps: jog_c, run_b, sit_ground, 2026-11-17): for each joint, a step faster than
    MAX_RATE opens a flip, and the first later frame that a joint moving at MAX_RATE could reach from the frame before it
    closes it, within half a second; the frames between are slerped across. A flip that does not come back stays as it
    is (reported)."""
    import math
    thr = math.radians((max_rate or MAX_RATE) / fps)   # (a clip at rest may set a lower rate: sit_ground's hand, 600°/s)
    span = max(2, round(0.5 * fps))
    fixed = {}
    keys = list(rows[0]['loc'].keys())
    for k in keys:
        if k in skip: continue
        n = len(rows); i = 0
        while i < n - 1:
            a = rows[i]['loc'][k]; b = rows[i + 1]['loc'][k]
            if a.rotation_difference(b).angle > thr and a.rotation_difference(Quaternion((-b.w, -b.x, -b.y, -b.z))).angle > thr:
                j = None
                for jj in range(i + 2, min(n, i + 1 + span)):
                    if a.rotation_difference(rows[jj]['loc'][k]).angle <= thr * (jj - i):
                        j = jj; break
                if j is None:
                    fixed.setdefault(k, []).append(f'unrepaired at {i}'); i += 1; continue
                for t in range(i + 1, j):
                    rows[t]['loc'][k] = slerp(a, rows[j]['loc'][k], (t - i) / (j - i))
                fixed.setdefault(k, []).append([i + 1, j - 1])
                i = j
            else:
                i += 1
    if log is not None: log.update(fixed)
    return rows

def continuous(rows):
    """Each joint's quaternions given one sign along the take (q and -q are one rotation; a sign that changes between
    frames, where a capture's Euler angle wraps past 180°, made the blends and the resampling swing the long way)."""
    prev = {}
    for r in rows:
        for k, q in r['loc'].items():
            p = prev.get(k)
            if p is not None and p.dot(q) < 0.0:
                q = Quaternion((-q.w, -q.x, -q.y, -q.z)); r['loc'][k] = q
            prev[k] = q
    return rows

def build_rows(bones, frames, f0, f1):
    rows = []
    for f in range(f0, f1):
        loc, rp = local_rotations(bones, frames[f])
        wp = world_pose(bones, loc, rp)
        rows.append({'loc': loc, 'pos': rp, 'feet': (wp['lfoot'][2], wp['rfoot'][2]), 'rootq': wp['root'][0],
                     'key': pose_key(rp, [wp['lfoot'][2], wp['rfoot'][2], wp['lhand'][1], wp['rhand'][1], wp['head'][2]])})
    return rows

def pose_key(root, points):
    """A frame's pose for matching two moments of a take: the feet, the hands and the head relative to the root (capture
    frame, metres)."""
    return [c for p in points for c in (p - root)]

def refine_cycle(keys, P, start, seam):
    """The stride's own best loop near the one the legs' rhythm found: of the periods P-3..P+3 frames and the starts within
    a tenth of a stride of the heel strike gait_cycle chose (a loop point moved to toe-off put the toes' flick across the
    seam: walk_b, 12 cm), the pair whose two ends match best (the feet, hands and head relative to the root, and their velocity
    over 0.1 s), so the seam blends two nearly equal moments (a mismatch slides the planted foot through the blend and pops
    at the loop, docs/qa/motion_calibration.md, 2026-11-17)."""
    import numpy as np
    mode = REFINE
    if mode == 'off': return P, start
    K = np.asarray(keys, float); n = len(K); v = round(0.1 * SRC_FPS)
    best = (float('inf'), P, start)
    reach = P // 2 if mode == 'wide' else P // 10
    for Pp in range(max(2, P - 3), P + 4):
        for st in range(max(0, start - reach), start + reach + 1):
            if st + Pp + seam >= n or st + Pp + v >= n: continue
            dp = K[st] - K[st + Pp]; dv = (K[st + v] - K[st]) - (K[st + Pp + v] - K[st + Pp])
            c = float(dp @ dp + dv @ dv)
            if c < best[0]: best = (c, Pp, st)
    return best[1], best[2]

def refine_seam(keys, P, seam, back):
    """A seam loop's best end: of the ends P-back..P frames, the one whose blend window (seam frames after it) matches the
    loop's first seam frames best."""
    import numpy as np
    if REFINE == 'off': return P
    K = np.asarray(keys, float)
    best = (float('inf'), P)
    for Pp in range(max(seam + 1, P - back), P + 1):
        d = K[Pp:Pp + seam] - K[0:seam]
        c = float((d * d).sum()) / seam
        if c < best[0]: best = (c, Pp)
    return best[1]

def resample_loop(rows, fps):
    """A loop resampled to a whole number of frames that spans it exactly (the last frame runs into the first): a loop of P
    source frames cut into keys at a fixed step dropped up to one step at the seam (a stutter of half a frame's motion at a
    jog) and played up to a frame shorter than its stride took, so the game's pace slid the planted foot (2026-11-17)."""
    n = len(rows); N = max(2, round(n * fps / SRC_FPS)); out = []
    for k in range(N):
        t = k * n / N; i = int(t); f = t - i
        a = rows[i]; b = rows[(i + 1) % n]
        out.append({'loc': {q: slerp(a['loc'][q], b['loc'][q], f) for q in a['loc']}, 'pos': a['pos'].lerp(b['pos'], f)})
    # closed: the first frame again at the end, so the take spans the loop's whole time and its last key is its first, as
    # Unity's looping clip expects (its Loop Pose otherwise closed the one-frame gap by bending the whole clip, and played the
    # stride a frame short of the pace the json gives)
    out.append({'loc': dict(out[0]['loc']), 'pos': out[0]['pos'].copy()})
    return out

def canonical(rows, travel):
    """Turn the subject to face +Z (travel direction for gaits, mean facing otherwise); positions relative to the first frame."""
    if travel:
        a, b = rows[0]['pos'], rows[-1]['pos']; vx, vz = b.x - a.x, b.z - a.z
    else:
        vx = vz = 0.0
        for r in rows:
            f = r['rootq'] @ Vector((0, 0, 1)); vx += f.x; vz += f.z
    yaw = -math.atan2(vx, vz)
    Y = Quaternion((0, 1, 0), yaw)
    o = rows[0]['pos']
    for r in rows:
        p = Y @ Vector((r['pos'].x - o.x, 0, r['pos'].z - o.z))
        r['pos'] = Vector((p.x, r['pos'].y, p.z))
        r['loc']['root'] = (Y @ r['loc']['root']).normalized()
    return rows

def cut_loop(rows, start, P, seam):
    """One loop of P frames from `start`: its first `seam` frames blend from the frames after its end into its own, with
    an eased weight (3t^2 - 2t^3): a straight ramp put a kink of mismatch / seam in every joint's speed at both ends of the
    blend (a hand 60 cm from where it began swerved by 2 cm a frame at the loop, argue, 2026-11-17)."""
    out = []
    for i in range(P):
        a = rows[start + i]
        if i < seam:
            b = rows[start + P + i]; t = (i + 1) / (seam + 1); t = t * t * (3.0 - 2.0 * t)
            out.append({'loc': {k: slerp(b['loc'][k], a['loc'][k], t) for k in a['loc']}, 'pos': b['pos'].lerp(a['pos'], t)})
        else:
            out.append({'loc': a['loc'], 'pos': a['pos']})
    return out

def resample(rows, fps):
    step = SRC_FPS / fps; out = []; t = 0.0
    while t < len(rows) - 1e-6:
        i = int(t); f = t - i; a = rows[i]; b = rows[min(len(rows) - 1, i + 1)]
        out.append({'loc': {k: slerp(a['loc'][k], b['loc'][k], f) for k in a['loc']}, 'pos': a['pos'].lerp(b['pos'], f)})
        t += step
    return out

def build_clip(d):
    subj = d['src'].split('_')[0]
    bones = parse_asf(open(os.path.join(CMU, subj, subj + '.asf')).read())
    frames = parse_amc(open(os.path.join(CMU, subj, d['src'] + '.amc')).read())
    set_head_rebase(d['src'], os.path.join(CMU, subj, subj + '.asf'), os.path.join(CMU, subj, d['src'] + '.amc'), SRC_FPS)   # B66
    n = len(frames)
    f0 = min(n - 2, round(d['range'][0] * SRC_FPS)) if d.get('range') else 0
    f1 = min(n, round(d['range'][1] * SRC_FPS)) if d.get('range') else n
    d['_flips'] = {}
    # (SF_NO_TOE_REPAIR: test cuts that leave the toes' solver flips as captured, docs: staging motion/jog_test)
    skip = ('ltoes', 'rtoes') if os.environ.get('SF_NO_TOE_REPAIR') else ()
    rows = repair_flips(continuous(build_rows(bones, frames, f0, f1)), SRC_FPS, d['_flips'], d.get('max_rate', MAX_RATE), skip)
    if d['_flips']: print(f"  {d['name']}: solver flips repaired: {d['_flips']}")
    # the direction of travel in the capture's own frame (the feet are measured in it: canonical turns only the root)
    a0, b0 = rows[0]['pos'], rows[-1]['pos']
    travel = Vector((b0.x - a0.x, 0.0, b0.z - a0.z))
    travel = travel.normalized() if travel.length > 1e-6 else Vector((0.0, 0.0, 1.0))
    rows = canonical(rows, d.get('loop') == 'gait' or d.get('root'))
    hip = hip_height(bones)
    speed = 0.0
    if d.get('loop') == 'gait':
        # one foot ahead of the other along the travel (not along the capture room's z: a subject walking across the
        # room showed only the stance width, and the stride was cut at half its length, 2026-11-06)
        feet_z = [(r['feet'][0] - r['feet'][1]).dot(travel) for r in rows]
        P, start, seam = gait_cycle(feet_z)
        P, start = refine_cycle([r['key'] for r in rows], P, start, seam)
        a, b = rows[start]['pos'].copy(), rows[start + P]['pos'].copy()
        dv = Vector((b.x - a.x, 0.0, b.z - a.z))
        speed = dv.length / (P / SRC_FPS)
        # the stride's own heading (the trial's start-to-end line can be off it: the sneak's subject curved, and its body
        # faced away from its travel and slid sideways through each loop, 2026-11-06)
        Y2 = Quaternion((0, 1, 0), -math.atan2(dv.x, dv.z))
        for r in rows:
            p = Y2 @ Vector((r['pos'].x - a.x, 0.0, r['pos'].z - a.z))
            r['pos'] = Vector((p.x, r['pos'].y, p.z))
            r['loc']['root'] = (Y2 @ r['loc']['root']).normalized()
        # in place, but only the steady travel taken out: the stride's own surge and sway stay in the pose (a pelvis held
        # still while the game moved the body at a constant pace slid every stance foot by the stride's changes of speed,
        # W1/W2/W6, 2026-11-06); Unity bakes them into the pose (MotionImportPostprocessor: gaits)
        for j, r in enumerate(rows):
            r['pos'] = Vector((r['pos'].x, r['pos'].y, r['pos'].z - speed * (j - start) / SRC_FPS))
        cyc = cut_loop(rows, start, P, seam)
        mx = sum(r['pos'].x for r in cyc) / len(cyc); mz = sum(r['pos'].z for r in cyc) / len(cyc)
        for r in cyc: r['pos'] = Vector((r['pos'].x - mx, r['pos'].y, r['pos'].z - mz))
        surge = max(r['pos'].z for r in cyc) - min(r['pos'].z for r in cyc); sway = max(r['pos'].x for r in cyc) - min(r['pos'].x for r in cyc)
        if not closed_loop(d, dv.length / (P / SRC_FPS)):   # v1's open loop, fixed-step keys; the speed the stance foot runs back at
            out = resample(cyc, OUT_FPS); speed = dv.length / (P / SRC_FPS); d['_open'] = True
        else:   # (a walk, v4) the stride resampled to whole keys, closed
            out = resample_loop(cyc, OUT_FPS)
            speed = dv.length / ((len(out) - 1) / OUT_FPS)     # the pace at which the loop as played lays one stride
        if PLANT:   # motion v6: the stance feet planted, the speed from the planted stride (plant.py)
            d['_speed_root'] = speed
            out, speed, d['_plant'] = PL.plant_loop(out, Legs(bones), speed, OUT_FPS, P / SRC_FPS, d['name'])
        print(f'  {d["name"]}: stride {dv.length:.2f} m over {P / SRC_FPS:.3f} s ({len(out) - 1} frames at {OUT_FPS}, {"open" if d.get("_open") else "closed"}), off the trial line by {math.degrees(math.atan2(dv.x, dv.z)):.1f} deg, surge {surge * 100:.1f} cm, sway {sway * 100:.1f} cm')
    elif d.get('loop') == 'seam':
        seam = round(d.get('seam', 1.0) * SRC_FPS); P = len(rows) - seam
        P = refine_seam([r['key'] for r in rows], P, seam, round(1.0 * SRC_FPS))
        cyc = cut_loop(rows, 0, P, seam)
        mx = sum(r['pos'].x for r in cyc) / len(cyc); mz = sum(r['pos'].z for r in cyc) / len(cyc)
        for r in cyc: r['pos'] = Vector((r['pos'].x - mx, r['pos'].y, r['pos'].z - mz))
        if OPEN: out = resample(cyc, OUT_FPS); d['_open'] = True
        else: out = resample_loop(cyc, OUT_FPS)
    else:
        if not d.get('root'):
            # the hips' own sway kept about its mean, as the idles keep it (pinned in place, the hips held still while the
            # actor shifted weight in a wave or a stretch, and the planted feet slid by the sway instead: wave, 2026-11-17)
            mx = sum(r['pos'].x for r in rows) / len(rows); mz = sum(r['pos'].z for r in rows) / len(rows)
            for r in rows: r['pos'] = Vector((r['pos'].x - mx, r['pos'].y, r['pos'].z - mz))
        out = resample(rows, OUT_FPS)
    return bones, out, speed, hip

# --- BVH out, Blender in, FBX out ---------------------------------------------------------------------------------
# The capture's single finger and thumb bones are left out: mapped to the index and thumb they curled one finger of a
# full hand into a claw. Unanimated, Humanoid fingers rest relaxed (P4.8).
DROP = {'lfingers', 'lthumb', 'rfingers', 'rthumb'}

def write_bvh(path, bones, rows):
    lines = ['HIERARCHY']
    def joint(name, depth, is_root):
        b = bones[name]; ind = '  ' * depth
        parent = bones[b['parent']] if b['parent'] else None
        off = (parent['direction'] * parent['length'] * UNIT) if parent else Vector((0, 0, 0))
        lines.append(f'{ind}{"ROOT" if is_root else "JOINT"} {MECANIM.get(name, name)}')
        lines.append(f'{ind}{{')
        lines.append(f'{ind}  OFFSET {off.x:.6f} {off.y:.6f} {off.z:.6f}')
        lines.append(f'{ind}  CHANNELS {"6 Xposition Yposition Zposition " if is_root else "3 "}Zrotation Xrotation Yrotation')
        kids = [c for c in b['children'] if c not in DROP]
        if kids:
            for c in kids: joint(c, depth + 1, False)
        else:
            end = b['direction'] * b['length'] * UNIT
            lines.append(f'{ind}  End Site'); lines.append(f'{ind}  {{'); lines.append(f'{ind}    OFFSET {end.x:.6f} {end.y:.6f} {end.z:.6f}'); lines.append(f'{ind}  }}')
        lines.append(f'{ind}}}')
    joint('root', 0, True)
    order = []
    def visit(n):
        order.append(n)
        for c in bones[n]['children']:
            if c not in DROP: visit(c)
    visit('root')
    lines.append('MOTION'); lines.append(f'Frames: {len(rows)}'); lines.append(f'Frame Time: {1.0 / OUT_FPS:.6f}')
    prev = {}
    for r in rows:
        vals = [f'{r["pos"].x:.5f} {r["pos"].y:.5f} {r["pos"].z:.5f}']
        for n in order:
            # BVH channels "Z X Y" are intrinsic: M = Rz·Rx·Ry, which is Blender's (extrinsic) 'YXZ'. Decomposing as
            # Blender's 'ZXY' (M = Ry·Rx·Rz) scrambled every large rotation: arms that hang from the capture's T-pose
            # came out reaching forward (P4.8). Each frame's angles the nearest to the last frame's (no wrap past 180°)
            e = r['loc'][n].to_euler('YXZ', prev[n]) if n in prev else r['loc'][n].to_euler('YXZ')
            prev[n] = e
            vals.append(f'{math.degrees(e.z):.4f} {math.degrees(e.x):.4f} {math.degrees(e.y):.4f}')
        lines.append(' '.join(vals))
    with open(path, 'w') as f: f.write('\n'.join(lines) + '\n')

def t_pose_key(arm, sc):
    """The FBX's default skeleton (each bone's Lcl transform) is the pose at the scene's current frame, and Unity builds
    the clip's Humanoid avatar from it: it must be a true T-pose, not the first frame of the motion (a walk's first
    frame put a striding leg into the reference, P4.8). Unity's own avatar setup levels the arms but not the legs, and
    the capture's base pose stands with its legs 20° apart: keyed at frame 0 (outside the baked range 1..N, the scene
    left there) is the capture's base pose with the legs turned straight down, the feet kept pointing ahead."""
    # keys first (changing frame re-applies the action over unkeyed values), each adjusted bone keyed again at once
    def key(pb): pb.keyframe_insert('rotation_quaternion', frame=0); pb.keyframe_insert('location', frame=0)
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0); pb.location = (0.0, 0.0, 0.0)
        key(pb)
    sc.frame_set(0)
    down = (arm.matrix_world.inverted().to_3x3() @ Vector((0.0, 0.0, -1.0))).normalized()   # world down, armature space
    for side in ('Left', 'Right'):
        thigh = arm.pose.bones.get(side + 'UpperLeg')
        if thigh is None: continue
        d = (thigh.tail - thigh.head).normalized()
        q = d.rotation_difference(down)
        thigh.matrix = Matrix.Translation(thigh.head) @ (q @ thigh.matrix.to_quaternion()).to_matrix().to_4x4()
        key(thigh); sc.frame_set(0)
        foot = arm.pose.bones.get(side + 'Foot')
        if foot is not None:
            foot.matrix = Matrix.Translation(foot.head) @ foot.bone.matrix_local.to_quaternion().to_matrix().to_4x4()
            key(foot); sc.frame_set(0)

# Unity's Humanoid bones by their Mecanim names; any other bone between two of them is an in-between bone, which the
# avatar holds at its bind rotation whatever the take does (CMU's upperneck -> Neck2, lwrist -> Left/RightWristTwist,
# lhipjoint -> Left/RightHipJoint)
HUMAN = {'Hips', 'Spine', 'Chest', 'UpperChest', 'Neck', 'Head', 'Jaw', 'LeftEye', 'RightEye'} | {
    s + b for s in ('Left', 'Right') for b in ('Shoulder', 'UpperArm', 'LowerArm', 'Hand', 'UpperLeg', 'LowerLeg', 'Foot', 'Toes')} | {
    s + f + p for s in ('Left', 'Right') for f in ('Thumb', 'Index', 'Middle', 'Ring', 'Little') for p in ('Proximal', 'Intermediate', 'Distal')}

def straighten_inbetweens(arm, last):
    """Every in-between bone straight along its chain, in the bind pose and in every frame of the take (frames 0..last):
    its local rotation identity, as the people's rigs hold theirs. Unity's Humanoid cannot animate an in-between bone: it
    holds it at the bind rotation, so a take that turns it lost that turn on import ("Inbetween bone rotation in
    configuration does not match rotation in animation file: 'Neck2' : rotation error = 24.5 deg", walk_slow_b,
    2026-11-17: the capture's base pose bends upperneck 24° against lowerneck; the takes bend it back). Straightening the
    bind alone leaves the take's own turn of the bone as the error (Neck2 up to 28°, the wrists' twist up to 36°), so the
    turn is carried over to the bone's human neighbours instead: the human parent is swung (least rotation) to point the
    straight chain at the captured joint of the human child, and the child keeps its captured world rotation. The head and
    the hands turn exactly as captured; the Neck points from the neck's base at the head's joint (a pure twist, the
    wrists', leaves the forearm as it was and goes into the hand, where the avatar reads it as the forearm's twist); the
    child's joint moves only by the chain's straightening (along the same line, a few millimetres). A bone the capture
    never turns (lhipjoint) is the same in the bind and the take and stays as it is."""
    act = arm.animation_data.action
    rec = {}
    # the convention for an in-between bone with a swing (Neck2), SF_INBETWEEN (test sets, staging motion/neck_test):
    # 'straight' (v4: identity in the bind and the take, the parent aimed, the child's world kept), 'none' (as captured, v1-v3),
    # 'rest' (held at its rest bend in the bind and the take, the parent aimed, the child's world kept), 'head' (held at its
    # rest bend, the child takes the turn, the parent as captured), 'share' (the parent and it each take half of their turn,
    # the child as captured). A pure twist (the wrists') goes into the hand in every mode but 'none'.
    # 'rest' since motion v5: the one Unity imports with neither a Rig Error nor the turn discarded (neck_test, 2026-11-17)
    mode = os.environ.get('SF_INBETWEEN', 'rest')
    if mode == 'none': return {'mode': 'none'}

    def curves(name):
        fcs = [act.fcurves.find(f'pose.bones["{name}"].rotation_quaternion', index=i) for i in range(4)]
        return fcs if all(fcs) else None

    def keys(fcs):
        m = {}
        for i, fc in enumerate(fcs):
            for kp in fc.keyframe_points: m.setdefault(int(round(kp.co[0])), [None] * 4)[i] = kp
        return m

    def read(fcs, km, f):
        return Quaternion([km[f][i].co[1] if f in km and km[f][i] is not None else fcs[i].evaluate(f) for i in range(4)]).normalized()

    def write(fcs, km, f, q):
        for i in range(4):
            kp = km.get(f, [None] * 4)[i]
            if kp is None: fcs[i].keyframe_points.insert(f, q[i], options={'REPLACE', 'FAST'})
            else:
                kp.co[1] = q[i]; kp.handle_left[1] = q[i]; kp.handle_right[1] = q[i]

    def rest_local(bone):
        M = bone.parent.matrix_local.inverted() @ bone.matrix_local
        return M.to_quaternion(), M.to_translation()

    for b in arm.data.bones:
        if b.name in HUMAN or b.parent is None or b.parent.name not in HUMAN: continue
        kids = [c for c in b.children if c.name in HUMAN]
        if len(kids) != 1: continue
        if b.parent.parent is None:   # under the root (lhipjoint): the capture never turns it, it stays at its rest
            rec[b.name] = {'rest_lcl_quat': [round(v, 7) for v in rest_local(b)[0]], 'kept': 'under the root, never turned: at its rest in the bind and the take'}
            continue
        P, H = b.parent, kids[0]
        cP, cb, cH = curves(P.name), curves(b.name), curves(H.name)
        if not (cP and cb and cH): continue
        kP, kb, kH = keys(cP), keys(cb), keys(cH)
        qbs = [read(cb, kb, f) for f in range(0, last + 1)]
        rrP, _ = rest_local(P); rrb, ob = rest_local(b); rrH, oH = rest_local(H)
        # its rest rotation in the FBX's own terms (Lcl Rotation, Euler XYZ), for clip_qa.py's rule: every frame at rest
        rest = {'rest_lcl_quat': [round(v, 7) for v in rrb]}
        if max(math.degrees(q.angle) for q in qbs) < 0.01:
            rec[b.name] = dict(rest, kept='never turned by the take: its bind and take rotations are one')
            continue
        twist = 'Wrist' in b.name
        m = 'straight' if twist else mode
        qb_new = Quaternion() if m in ('rest', 'head') else rrb.inverted()
        straight = ob + (rrb @ qb_new) @ oH
        turned, moved = 0.0, 0.0
        prev = {}
        for f in range(0, last + 1):
            qP, qb, qH = read(cP, kP, f), qbs[f], read(cH, kH, f)
            gP = rrP @ qP
            gb = gP @ rrb @ qb
            t = gP @ ob + gb @ oH                                   # the captured child joint, from the parent's joint
            if m == 'share':
                X = qP @ rrb @ qb @ rrb.inverted(); half = Quaternion().slerp(X if X.w >= 0 else -X, 0.5)
                S = Quaternion()
                new = {P.name: half, b.name: rrb.inverted() @ half @ rrb, H.name: qH}
            elif m == 'head':
                S = Quaternion(); gP2 = gP
                new = {P.name: qP, b.name: qb_new, H.name: rrH.inverted() @ (gP @ rrb @ qb_new).inverted() @ gb @ rrH @ qH}
            else:
                S = (gP @ straight).rotation_difference(t)
                gP2 = S @ gP
                new = {P.name: rrP.inverted() @ gP2, b.name: qb_new, H.name: rrH.inverted() @ (gP2 @ rrb @ qb_new).inverted() @ gb @ rrH @ qH}
            for n, q in new.items():
                q = q.normalized()
                if n in prev and prev[n].dot(q) < 0.0: q = Quaternion((-q.w, -q.x, -q.y, -q.z))
                prev[n] = q
            write(cP, kP, f, prev[P.name]); write(cb, kb, f, prev[b.name]); write(cH, kH, f, prev[H.name])
            turned = max(turned, math.degrees(min(S.angle, 2 * math.pi - S.angle))); moved = max(moved, abs(t.length - straight.length)) if m not in ('share', 'head') else moved
        for fc in cP + cb + cH: fc.update()
        rec[b.name] = {**rest, 'mode': m, 'into': [P.name, H.name], 'parent_swung_max_deg': round(turned, 2), 'child_joint_moved_max_mm': round(moved * 1000.0, 2)}
    bpy.context.scene.frame_set(0)    # the FBX's default skeleton is the pose at the current frame: the new bind
    return rec

def export_clip(d, bones, rows, speed, hip):
    K.reset()
    bvh = os.path.join(OUT, '_tmp', d['name'] + '.bvh'); os.makedirs(os.path.dirname(bvh), exist_ok=True)
    write_bvh(bvh, bones, rows)
    bpy.ops.import_anim.bvh(filepath=bvh, axis_forward='-Z', axis_up='Y', global_scale=1.0, frame_start=1, use_fps_scale=False, update_scene_fps=False, update_scene_duration=True, rotate_mode='QUATERNION')
    sc = bpy.context.scene
    sc.render.fps = OUT_FPS; sc.render.fps_base = 1.0
    sc.frame_start = 1; sc.frame_end = len(rows)     # the FBX exporter bakes the scene range
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    arm.name = d['name']
    if arm.animation_data and arm.animation_data.action: arm.animation_data.action.name = d['name']
    # B68 (SF_COLLAR_ANCHOR, SF_COLLAR_RHYTHM): the standing collar on the Rocketbox's, the clavicle following the humerus
    d['_collar'] = collar.apply_action(arm, sc, len(rows), collar.plan('cmu', d['src'], d.get('set', 'both'), d.get('mirror')))
    t_pose_key(arm, sc)
    d['_inbetween'] = straighten_inbetweens(arm, len(rows))
    path = os.path.join(OUT, d['name'] + '.fbx')
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', object_types={'ARMATURE'},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP')
    K.write_model_meta(path, f'{REL}/{d["name"]}.fbx')
    with open(os.path.join(OUT, d['name'] + '.json'), 'w') as f:
        import json
        subj = d['src'].split('_')[0]
        json.dump({'name': d['name'], 'src': d.get('src_label', 'CMU ' + d['src']), 'loop': bool(d.get('loop')), 'speed': round(speed, 3), 'root': bool(d.get('root')), 'hip': round(hip, 4),
                   'fps': OUT_FPS, 'frames': len(rows), 'src_fps': d.get('src_fps', SRC_FPS), 'sex': d.get('sex', SEX.get(subj, 'u')), 'set': d.get('set', 'both'),
                   'licence': d.get('licence', 'CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu): free for all uses'), 'cycle': REFINE, 'seam_share': SEAM if d.get('loop') == 'gait' else None, 'closed': bool(d.get('loop')) and not d.get('_open'),
                   'flips_repaired': d.get('_flips') or None, 'inbetween': d.get('_inbetween') or None,
                   'speed_root': round(d['_speed_root'], 3) if d.get('_speed_root') else None, 'plant': PL.summary(d.get('_plant')),
                   'sex_source': d.get('sex_source'), 'stature_est_m': d.get('stature_est_m'),
                   'range': list(d['range']) if d.get('range') else None,
                   **({'head_rebase': HEAD_RECORD} if HEAD_RECORD else {}),
                   **({'collar': d['_collar']} if d.get('_collar') else {})}, f)   # B68: the collar's record (none in a control)   # B66: the head re-base's record (none in a control)
    verify_inbetweens(path)
    print(f'clip {d["name"]}: {len(rows)} frames, speed {speed:.2f} m/s')


def verify_inbetweens(path, limit=0.5):
    """Neck convention D checked on the FBX and .meta as written, the last step of every clip (motion v6.1, 2026-11-17):
    each in-between bone (Neck2, the wrists' twist bones, the hip joints) (1) at the rest rotation the converter recorded for
    it, in the bind and every frame of the file's own curves (clip_qa.inbetween_rest), and (2) at the rotation of the avatar
    configuration Unity imports the clip against, in every frame (clip_qa.inbetween_configuration: Unity's own rule, read from
    the written .meta, which stores no configuration, so Unity builds it from the file), each within `limit` deg; the export
    stops otherwise. (v6's Neck2 Rig Error came from neither: the project's metas stored an older configuration.)"""
    import json
    import clip_qa as Q
    meta = json.load(open(os.path.splitext(path)[0] + '.json'))
    bad = {k: v for k, v in Q.inbetween_rest(path, meta).items() if v is None or v > limit}
    if bad: raise SystemExit(f'{os.path.basename(path)}: in-between bones off their recorded rest in the written FBX: {bad}')
    bad = {k: v for k, (v, _) in Q.inbetween_configuration(path, path + '.meta').items() if v is None or v > limit}
    if bad: raise SystemExit(f'{os.path.basename(path)}: in-between bones off the avatar configuration of the written .meta: {bad}')
    return True

def main():
    global CMU, OUT, ONLY, SRC_FPS, CLIPS, REFINE, SEAM
    args = sys.argv[sys.argv.index('--') + 1:]
    if os.environ.get('SF_CLIPS_JSON'):   # a trial list in place of CLIPS (for trying ranges and seams), same fields
        import json
        CLIPS = [dict(c, range=tuple(c['range'])) if c.get('range') else c for c in json.load(open(os.environ['SF_CLIPS_JSON']))]
    CMU, OUT = args[0], args[1]
    ONLY = set(args[2].split(',')) if len(args) > 2 else None
    os.makedirs(OUT, exist_ok=True); K.write_folder_meta(OUT, REL)
    for d in CLIPS:
        if ONLY and d['name'] not in ONLY: continue
        subj = d['src'].split('_')[0]
        if not os.path.exists(os.path.join(CMU, subj, d['src'] + '.amc')): print('  skip', d['name'], '(no amc)'); continue
        SRC_FPS = RATES.get(subj, 120)
        # the loop cut each clip keeps (its json's `cycle`, `seam_share`: the choice whose loop passed clip_qa.py best); the
        # environment's SF_REFINE / SF_SEAM override it for trials
        REFINE = os.environ.get('SF_REFINE') or d.get('cycle', 'near')
        SEAM = float(os.environ.get('SF_SEAM') or d.get('seam_share', 0.12))
        bones, rows, speed, hip = build_clip(d)
        export_clip(d, bones, rows, speed, hip)
    print('motion: done')


if __name__ == '__main__':
    main()
