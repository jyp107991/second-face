"""A throw's own limits from independent real stepping throws (docs/qa/motion_calibration.md §12; the owner, 2026-12-16: "throws get
their own limits, measured from real throwing captures"). PROVISIONAL: few takes; to be widened when more stepping throws turn up.
numpy only.

    python3 -I tools/qa/calibration/throw_states.py <cmu dir> <out.json>

<cmu dir> holds <subject>/<subject>.asf and <subject>/<trial>.amc from the CMU Graphics Lab Motion Capture Database
(http://mocap.cs.cmu.edu/subjects/<subject>/<file>; fetched 2026-12-16 and 2026-12-18).

The class rule (declared 2026-12-18 before any take was measured; the coordinator's ruling and amendment the same day, before any
band or cell): a FULL throw, the game's throw_full action, is an overhand throw at a distance with a step. It is judged on each take's
own MOTION (the CMU descriptions are wrong about the football takes), alike for every candidate:
  release   the throwing hand's fastest speed (within the cut where the take has one, else in the take), at least 3 m/s;
  overhand  the throwing wrist over its shoulder joint at the release frame (the peak-speed frame itself);
  step      either ankle at least 20 cm (horizontally) from where it was at the cut's start, within the cut (a crow-hop counts).
Anything else is a toss or lob and leaves this band. The game's own throws (CMU 143_20, the men's; 111_33, the women's) are never
calibrated on. One throw per take: the combat set v4 jobs' S19 cut where the take has one; else the game's own cut placed on the
take's release (143_20's 7.4-9.2 s about its release at 8.28 s: 0.88 s before, 0.92 s after). Each take at its C3D header's rate
(combat_v4_jobs.RATE60), every frame of its cut measured by combat_states.per_frame (the gate's own definitions; A1/A2 per frame
max(L, R)); a CMU head against the actor's own still start (where none is given: the first 0.3 s with the hips and both hands under
0.2 m/s; none, no head measures).
"""
import json, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_states as CS

BEFORE, AFTER = 0.88, 0.92
# (trial, C3D rate, throwing hand, v4 S19 cut (s) or None, head base (s) or None, what CMU calls it)
CANDIDATES = [('124_01', 120, 'Right', (2.2, 4.6), (0.3, 1.0), 'Baseball Pitch'),
              ('124_02', 120, 'Right', None, None, 'Baseball Pitch'),
              ('143_22', 60, 'Left', None, None, 'Catch And Throw Football (the men\'s game actor; another take)'),
              ('113_24', 120, 'Right', (1.9, 4.2), (0.0, 0.5), 'Throw (a woman)'),
              ('141_11', 60, 'Right', None, None, 'Throw and Catch'),
              ('141_28', 60, 'Right', None, None, 'Slap Hands, Throw it Back'),
              ('33_01', 60, 'Right', (3.8, 5.6), (0.0, 0.3), 'football - throw, catch'),
              ('33_02', 60, 'Right', None, None, 'football - throw, catch, jump around'),
              ('34_01', 60, 'Right', (5.9, 7.6), (0.2, 0.6), 'football - throw, catch (a second actor)'),
              ('34_02', 60, 'Right', None, None, 'football - throw, catch, jump around (a second actor)'),
              ('124_12', 120, 'Right', (0.6, 2.1), (0.0, 0.4), 'Underhand Toss')]
# tosses and lobs by what they are (not fetched): 124_04 free throw, 124_09 frisbee, 124_13 underhand fast pitch, 141_10 toss and
# catch, 22_22-25 / 23_22-25 keys and a wallet tossed to a partner; left out: 15_12 (its throw cannot be told from the basketball pass
# and lay-up in the same take); never: 143_20, 111_33 (the game's own)
KEYS = ('K1', 'Kmax', 'H1', 'H2', 'H3', 'F2h', 'F3w', 'A1', 'A2')


def stats(x):
    x = np.asarray(x, float); x = x[np.isfinite(x)]
    if len(x) < 5: return None
    return [round(float(np.percentile(x, q)), 1) for q in (2, 50, 98)] + [round(float(x.min()), 1), round(float(x.max()), 1), int(len(x))]


def speed(m, j): return np.linalg.norm(np.gradient(m.P[j], axis=0), axis=1) * m.fps


def judge(m, hand, cut, base):
    """The class rule on one take: (cut, release s, its speed, overhand cm, step cm, foot, base, full)."""
    sp = speed(m, hand + 'Hand')
    lo, hi = (0, m.n) if cut is None else (int(round(cut[0] * m.fps)), min(m.n, int(round(cut[1] * m.fps))))
    r = lo + int(np.argmax(sp[lo:hi]))
    if cut is None: cut = (round(r / m.fps - BEFORE, 2), round(r / m.fps + AFTER, 2))
    a, b = max(0, int(round(cut[0] * m.fps))), min(m.n, int(round(cut[1] * m.fps)))
    over = float(m.P[hand + 'Hand'][r, 1] - m.P[hand + 'UpperArm'][r, 1]) * 100   # at the release frame only (the declared rule)
    steps = {f: float(np.linalg.norm((m.P[f][a:b] - m.P[f][a])[:, [0, 2]], axis=1).max()) * 100 for f in ('LeftFoot', 'RightFoot')}
    foot = max(steps, key=steps.get)
    if base is None:
        still = (speed(m, 'Hips') < 0.2) & (speed(m, 'LeftHand') < 0.2) & (speed(m, 'RightHand') < 0.2); n = int(round(0.3 * m.fps))
        k = next((k for k in range(0, m.n - n) if still[k:k + n].all()), None)
        base = None if k is None else (round(k / m.fps, 2), round((k + n) / m.fps, 2))
    full = sp[r] >= 3.0 and over > 0.0 and steps[foot] >= 20.0
    return cut, round(r / m.fps, 2), round(float(sp[r]), 1), round(over, 1), round(steps[foot], 1), foot, base, bool(full)


def main():
    cmu, out = sys.argv[1], sys.argv[2]
    pool, rows = {k: [] for k in KEYS}, []
    for tid, fps, hand, cut, base, what in CANDIDATES:
        m = CS.load('cmu', tid, fps, [cmu], [])
        if m is None: rows.append({'trial': 'CMU ' + tid, 'missing': True}); continue
        cut, rel, v, over, step, foot, base, full = judge(m, hand, cut, base)
        r = {'trial': 'CMU ' + tid, 'what': what, 'fps': fps, 'hand': hand, 'cut': cut, 'release': rel, 'release_speed': v,
             'wrist_over_shoulder_at_release_cm': over, 'step_cm': step, 'step_foot': foot, 'head_base': base, 'class': 'full' if full else 'toss/lob'}
        if full:
            v_, _ = CS.per_frame(m, base, True)
            a, b = int(round(cut[0] * fps)), min(m.n, int(round(cut[1] * fps)))
            r['frames'] = b - a
            for k in KEYS:
                x = np.asarray(v_[k])[a:b]; pool[k].append(x); r[k] = stats(x)
        rows.append(r)
        print(f"{tid:7s} {r['class']:8s} release {rel}s {v} m/s, wrist over shoulder at release {over} cm, step {step} cm ({foot}), cut {cut}, base {base}")
    res = {k: stats(np.concatenate(pool[k])) if pool[k] else None for k in KEYS}
    json.dump({'about': 'PROVISIONAL throw band: p2 p50 p98 min max n per measure, full throws only; docs/qa/motion_calibration.md §12',
               'trials': rows, 'pooled': res}, open(out, 'w'), indent=1)
    for k in KEYS: print(f'{k:5s} {res[k]}')


if __name__ == '__main__':
    main()
