"""B66 (2026-12-18), H1's source fix: a CMU take's head re-based on the actor's own relaxed stance in the same take, in the
build, as the calibration does it (tools/qa/calibration/combat_states.per_frame, docs/qa/motion_calibration.md §7-§8).

CMU's head segment carries a per-subject offset: the actor's quiet stance reads 17-26° down and turned on the chest. The
calibration measures every CMU head against the actor's relaxed stance in the same take: rel = UpperChest^T Head, B = the
nearest rotation to the sum of rel over the rest frames (SVD), Head' = Head B^T (the head then reads square to the chest
there). The build never did it, so the game's CMU clips carry the offset (CMU 79_96: rest -17.7°, aim -25.1°; re-based -1.5°).
Here B is computed the same way on the whole take (skel.load_amc: world-aligned rest frames, as the converters' rows) and the
head's local rotation in every row is multiplied by B^T on the right: Head' = Thorax L_lowerneck L_upperneck (L_head B^T).
No other bone changes; the head joint does not move (only its own end, the head's top).

The rest (ruled by main, 2026-12-18): the offset is one constant per CMU subject (its ASF's head segment), removed per
subject; the head's real posture at rest, which varies between takes, is kept.
  1. A take with the calibration's own window keeps it (combat_states.BASE; and 80_03's end, WINDOW): the gate's limits
     were computed on those windows.
  2. Every other take uses its SUBJECT's offset: the rotation mean (SVD) of every rest window in all the subject's takes on
     disk (the BASE windows included; for the other takes their start and end rests, `start_window`, `end_window`), each
     first passing the rest criterion (`criterion`).
  3. A subject with no passing rest gets no re-base (recorded, never the take's own rest instead).
The rest criterion. The calibration has no coded test (BASE is set by hand); its words are "the actor's own relaxed stance
at the take's start ... the head then reads level and square to the chest there", its quiet stances "20-26 deg down and
17-31 deg turned on the chest", and it lists 13_17, 80_03, 79_01, 80_71 and 124_07 as having none. Coded here: the window
is `standing` throughout (upright: hips at 0.95 of the take's standing height or more, the trunk within 15 deg; both soles
down; both hands under the hips' height + 25 cm; the head slower than 0.6 m/s) and the head turned no more than YAW_MAX
(31 deg, the calibration's range) on the chest. It keeps all eight BASE windows' kind of stance and rejects 13_17 (hips,
hands), 80_03 and 80_71 (the head turned 48 and 42 deg), 124_07 (trunk 25 deg, hands); it would accept 79_01's start (-22.4/-6.9,
within 1 deg of the same actor's 79_96 BASE), which the calibration lists as none: the calibration's explicit calls
stand (CAL_NONE), the criterion only fills the gaps it left.
"Level" (ruled by main, 2026-12-18: the calibration's words are "level AND square to the chest"; the coding had only
"square"): the window's head-on-chest pitch (its SVD mean, as `offset`) within the range of the calibration's own windows'
pitches (every combat_states.BASE window and 80_03's hand-set one, raw), widened by PITCH_TOL (4 deg) on each side
(`level_range`: -37.6..+5.3, so -41.6..+9.3 deg). The spread of the offsets between subjects lies inside it.
numpy only (skel); runs in Blender's Python and under python3 -I.

    python3 -I head_rebase.py scan <cmu dir> <trial> [<trial> ...]       # every take's windows and its offset
"""
import json, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', 'qa', 'calibration')); sys.path.insert(0, HERE)
import skel, measures as M, combat_states as CS

MIN_S = 0.4     # s: the shortest rest (the calibration's windows: 0.6-1.5 s)
CAP_S = 1.0     # s: the longest (the calibration's: 0.6-1.0 s but 79_96's 1.5)
ENABLED = os.environ.get('SF_HEAD_REBASE', '1') != '0'      # SF_HEAD_REBASE=0: the control build, as the repo's builder
YAW_MAX = 31.0     # deg: the head turned on the chest at a rest, at most (the calibration's quiet stances: 17-31 deg)
# the takes the calibration lists as having no rest (motion_calibration.md section 8: 'CMU 80_03, 79_01, 80_71 and 124_07 have
# none'; section 7: 13_17): its explicit call stands, so none of their windows enters a subject's pool (ruled by main,
# 2026-12-18; 80_03 keeps the hand-set end below, as ruled). The coded criterion only fills the gaps the calibration left.
CAL_NONE = {'13_17': 'section 7', '79_01': 'section 8', '80_71': 'section 8', '124_07': 'section 8'}
# a window set by hand where the calibration rejects the take's start (trial: (t0, t1, why)): a BASE-kind window
WINDOW = {
    '80_03': (10.0, 11.0, "the take's own rest at its end: at its start the head is turned 48 deg on the chest (the "
                          "calibration finds no rest there, motion_calibration.md section 8); the end stands square (0.2 deg)"),
}
PITCH_TOL = 4.0   # deg: the widening of the BASE windows' pitch range ("level"; main, 2026-12-18)
_cache = {}
_level = {}


def _speed(x, fps): return np.linalg.norm(np.gradient(x, axis=0), axis=1) * fps


def standing(m):
    """Per frame: the actor standing upright at rest as the calibration's windows have it (combat_states.BASE: each take's
    first 0.6-1.5 s, before the action; there the hands still drift up to 1.4 m/s and a foot may shift): the hips at 0.95 of
    the take's standing height or more, the trunk within 15° of upright, both soles within 5 cm of the floor, the hands
    under the hips' height + 25 cm (never in a guard or raised), the head slower than 0.6 m/s."""
    so, _ = M.soles(m)
    sole = np.maximum(np.minimum(so['Left']['hh'], so['Left']['bh']), np.minimum(so['Right']['hh'], so['Right']['bh']))
    hip = m.P['Hips'][:, 1]; h0 = np.percentile(hip, 90)
    ch = m.R['UpperChest'] @ np.array([0, 1.0, 0]); TL = np.degrees(np.arccos(np.clip(ch[:, 1], -1, 1)))
    hand_y = np.maximum(m.P['LeftHand'][:, 1], m.P['RightHand'][:, 1]) - hip
    return (hip >= 0.95 * h0) & (TL < 15.0) & (sole < 5.0) & (hand_y < 0.25) & (_speed(m.P['Head'], m.fps) < 0.6)


def start_window(m, cap_s=CAP_S, min_s=MIN_S):
    """The take's own rest at its start (as the calibration's): from the first key while `standing` holds, at most cap_s."""
    ok = standing(m); j = 0
    while j < m.n and ok[j] and j < int(round(cap_s * m.fps)): j += 1
    return (0, j) if j >= int(round(min_s * m.fps)) else None


def end_window(m, cap_s=CAP_S, min_s=MIN_S):
    """The take's own rest at its end, when it does not start at rest: back from the last key while `standing` holds."""
    ok = standing(m); i = m.n
    while i > 0 and ok[i - 1] and m.n - i < int(round(cap_s * m.fps)): i -= 1
    return (i, m.n) if m.n - i >= int(round(min_s * m.fps)) else None


def offset(m, w):
    """B (3x3) over the window (frames a..b) and the head-on-chest angles there (pitch, yaw, roll in degrees, the chest's
    frame: the head's forward pitched down is negative)."""
    a, b = w
    rel = np.einsum('nji,njk->nik', m.R['UpperChest'], m.R['Head'])
    U, _, Vt = np.linalg.svd(rel[a:b].sum(0)); B = U @ Vt
    f = B @ np.array([0, 0, 1.0]); r = B @ np.array([1.0, 0, 0])
    ang = (math.degrees(math.asin(np.clip(f[1], -1, 1))), math.degrees(math.atan2(f[0], f[2])), math.degrees(math.asin(np.clip(r[1], -1, 1))))
    return B, ang


def load(asf, amc, fps):
    k = (amc, fps)
    if k not in _cache: _cache[k] = skel.load_amc(asf, amc, fps)
    return _cache[k]


def _angle(A, B): return math.degrees(math.acos(np.clip((np.trace(A.T @ B) - 1) / 2, -1, 1)))


def _mean(Bs):
    U, _, Vt = np.linalg.svd(np.sum(Bs, 0)); return U @ Vt


def _ang(B):
    f = B @ np.array([0, 0, 1.0]); r = B @ np.array([1.0, 0, 0])
    return (math.degrees(math.asin(np.clip(f[1], -1, 1))), math.degrees(math.atan2(f[0], f[2])), math.degrees(math.asin(np.clip(r[1], -1, 1))))


def own_window(trial, fps):
    """The calibration's own window for a take (BASE, or WINDOW's hand-set one): (a, b, why) in frames, or None."""
    if trial in CS.BASE:
        t0, t1 = CS.BASE[trial]
        return int(round(t0 * fps)), int(round(t1 * fps)), "the calibration's own window (combat_states.BASE)"
    if trial in WINDOW:
        t0, t1, why = WINDOW[trial]
        return int(round(t0 * fps)), int(round(t1 * fps)), why
    return None


def level_range(cmu_dir=None):
    """"Level": (lo, hi, windows) in deg, the raw head-on-chest pitch over every calibration window (combat_states.BASE and
    WINDOW), min..max widened by PITCH_TOL; windows lists each as 'trial a-b s: pitch'. cmu_dir: a CMU root (subject
    folders); default the combat jobs' CMU folders (combat_v4_jobs.find_cmu)."""
    if 'r' in _level: return _level['r']
    from combat_v4_jobs import find_cmu
    rows = []
    for t in list(CS.BASE) + list(WINDOW):
        s = t.split('_')[0]; fps = _fps(t)
        asf, amc = (os.path.join(cmu_dir, s, s + '.asf'), os.path.join(cmu_dir, s, t + '.amc')) if cmu_dir else find_cmu(t)
        if not (asf and amc): raise SystemExit(f'head re-base: the calibration window {t} is not on disk ("level" needs all of them)')
        m = load(asf, amc, fps)
        a, b, _ = own_window(t, fps)
        rows.append((t, a / fps, b / fps, offset(m, (a, b))[1][0]))
    p = [r[3] for r in rows]
    _level['r'] = (min(p) - PITCH_TOL, max(p) + PITCH_TOL, [f'{t} {a:g}-{b:g} s: {x:+.1f}' for t, a, b, x in rows])
    return _level['r']


def criterion(m, w):
    """The rest criterion on frames w = (a, b): standing, square and level (passes, why not)."""
    a, b = w
    st = standing(m)[a:b]
    _, ang = offset(m, w)
    lo, hi, _ = level_range()
    why = []
    if not st.all(): why.append(f'not standing at rest in {int((~st).sum())} of {b - a} frames')
    if abs(ang[1]) > YAW_MAX: why.append(f'the head turned {ang[1]:+.1f} deg on the chest (over {YAW_MAX:.0f})')
    if not lo <= ang[0] <= hi: why.append(f'the head pitched {ang[0]:+.1f} deg on the chest (not level: outside {lo:+.1f}..{hi:+.1f})')
    return not why, '; '.join(why)


def _fps(trial):
    from combat_v4_jobs import cmu_fps
    return cmu_fps(trial)


_subj = {}


def subject_rests(subj, cmu_subject_dir, asf):
    """Every rest window in the subject's takes on disk, each tested by `criterion`: (used, rejected), rows with the take,
    the kind (base, start, end), the seconds, B and the angles."""
    if subj in _subj: return _subj[subj]
    import glob
    used, rej = [], []
    for amc in sorted(glob.glob(os.path.join(cmu_subject_dir, subj + '_*.amc'))):
        t = os.path.basename(amc)[:-4]; fps = _fps(t)
        m = load(asf, amc, fps)
        ws = []
        ow = own_window(t, fps)
        if ow: ws.append(('base' if t in CS.BASE else 'hand-set', (ow[0], ow[1])))
        else:
            sw = start_window(m)
            if sw: ws.append(('start', sw))
        ew = end_window(m)
        if ew and not (ow and ew[0] < ow[1]): ws.append(('end', ew))
        for kind, w in ws:
            Bw, ang = offset(m, w)
            ok, why = (True, '') if kind in ('base', 'hand-set') else criterion(m, w)
            if t in CAL_NONE: ok, why = False, f'the calibration lists {t} as having no rest (motion_calibration.md {CAL_NONE[t]})'
            row = dict(trial=t, kind=kind, s=[round(w[0] / fps, 3), round(w[1] / fps, 3)], B=Bw, deg=[round(x, 1) for x in ang])
            if ok: used.append(row)
            else: rej.append(dict(row, why=why))
    _subj[subj] = (used, rej)
    return used, rej


def _row(r): return f"{r['trial']} {r['kind']} {r['s'][0]}-{r['s'][1]} s ({r['deg'][0]:+.1f}/{r['deg'][1]:+.1f}/{r['deg'][2]:+.1f} deg)" + (f": {r['why']}" if r.get('why') else '')


def rebase(trial, asf, amc, fps):
    """(B as a 3x3 in the world-aligned rest frames, record) for the take; (None, None) when disabled; (None, record) when
    its subject has no passing rest."""
    if not ENABLED: return None, None
    rule = "Head' = Head B^T, B the head on the UpperChest over the rest(s) (SVD mean), as combat_states.per_frame"
    ow = own_window(trial, fps)
    if ow:
        B, ang = offset(load(asf, amc, fps), (ow[0], ow[1]))
        rec = dict(applied=True, source='BASE', rests=[f'{trial} {round(ow[0] / fps, 3)}-{round(ow[1] / fps, 3)} s'], how=ow[2])
    else:
        subj = trial.split('_')[0]
        used, rej = subject_rests(subj, os.path.dirname(amc), asf)
        lo, hi, wins = level_range()
        common = dict(source='subject', subject=subj, rests=[_row(r) for r in used], rejected=[_row(r) for r in rej],
                      criterion=(f'standing at rest throughout (head_rebase.standing); square: the head turned at most {YAW_MAX:.0f} '
                                 f'deg on the chest; level: its pitch on the chest within {lo:+.1f}..{hi:+.1f} deg (the '
                                 f'calibration windows\' {lo + PITCH_TOL:+.1f}..{hi - PITCH_TOL:+.1f}, widened by {PITCH_TOL:g})'),
                      level={'range_deg': [round(lo, 1), round(hi, 1)], 'tolerance_deg': PITCH_TOL, 'windows': wins})
        if not used:
            return None, dict(applied=False, why=f'subject {subj}: no rest in its takes on disk passes the criterion', **common)
        B = _mean([r['B'] for r in used]); ang = _ang(B)
        rec = dict(applied=True, how=f"subject {subj}'s offset: the SVD mean of its {len(used)} passing rests", **common)
    rec.update(offset_on_chest_deg={'pitch': round(ang[0], 2), 'yaw': round(ang[1], 2), 'roll': round(ang[2], 2)}, rule=rule)
    return B, rec


def scan_main(cmu, trials):
    from combat_v4_jobs import cmu_fps
    out = {}
    for t in trials:
        s_ = t.split('_')[0]
        asf, amc = os.path.join(cmu, s_, s_ + '.asf'), os.path.join(cmu, s_, t + '.amc')
        if not os.path.exists(amc): continue
        fps = cmu_fps(t)
        m = load(asf, amc, fps)
        row = {'fps': fps, 'dur_s': round((m.n - 1) / fps, 2)}
        for k, w in (('calibration', (tuple(int(round(x * fps)) for x in CS.BASE[t]) if t in CS.BASE else None)),
                     ('start', start_window(m)), ('end', end_window(m))):
            if w is None: row[k] = None; continue
            _, ang = offset(m, w)
            row[k] = {'s': [round(w[0] / fps, 2), round(w[1] / fps, 2)], 'pitch': round(ang[0], 1), 'yaw': round(ang[1], 1), 'roll': round(ang[2], 1)}
        out[t] = row
        print(t, json.dumps(row))
    return out


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'scan':
        r = scan_main(a[1], a[2:])
