"""The long gun's facing limits (FY1 pelvis, FY2 chest; docs/qa/motion_calibration.md section 11), aim and ready, along the line the
game lays the gun on: the main shoulder's pocket (Fighter.Pocket) to the supporting PALM (Hand.Centre). facing.py's captures, frames,
reading and percentiles; only the target's line is the gun's. Also the line the clip builder stands the long gun's frame on
(combat_v41_jobs.palm_yaw), so the clips and the limits share one definition.

    python3 -I -B tools/qa/calibration/long_gun_facing.py <cmu dir> <100STYLE dir> [out.json]

Sources: CMU Graphics Lab Motion Capture Database 79_96, 80_03 (60 fps); 100STYLE Swat_ID (CC BY 4.0). numpy only.
"""
import json, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, os.path.join(HERE, '..', '..', 'unity', 'motion')):
    if p not in sys.path: sys.path.insert(0, p)
import measures as M   # noqa: E402

UP = np.array([0.0, 1.0, 0.0])
AIM = [('cmu', '79_96', (4.1, 6.9)), ('cmu', '80_03', (4.3, 6.6)), ('style', 'Swat_ID', (9.0, 14.0))]   # facing.py's
POCKET_AHEAD, HIP_REF = 0.08, 0.935     # Fighter.PocketAhead; its reference hip height
PALM_ALONG, PALM_OUT = 0.55, 0.33       # CombatMotion.PalmAlong, PalmOut: shares of the wrist-to-middle-knuckle length
HAND = 0.1049                           # that length over the hip height: the 79 Rocketbox bodies' mean (0.1014 .. 0.1066)


def flat_yaw(v): return np.arctan2(v[..., 0], v[..., 2])


def hip_height(m):
    _, floor = M.soles(m)
    return float(np.percentile(m.P['Hips'][:, 1], 90)) - floor


def lines(m):
    """The line's heading at every frame, ended at the palm and (for the record: the limits of 2026-12-21) at the wrist joint."""
    sr, sl, wrist = m.P['RightUpperArm'], m.P['LeftUpperArm'], m.P['LeftHand']
    right = sr - sl; right[:, 1] = 0.0; right /= np.linalg.norm(right, axis=1, keepdims=True)
    hh = hip_height(m); pocket = sr + np.cross(UP, right) * (POCKET_AHEAD * hh / HIP_REF)
    palm = wrist + m.R['LeftHand'] @ (np.array([PALM_ALONG, -PALM_OUT, 0.0]) * HAND * hh)   # (the left hand's own frame: +X the fingers, -Y the palm)
    return {'palm': flat_yaw(palm - pocket), 'wrist': flat_yaw(wrist - pocket)}


def facing(m):
    out = {}
    for k, (l, r) in {'FY1': ('LeftUpperLeg', 'RightUpperLeg'), 'FY2': ('LeftUpperArm', 'RightUpperArm')}.items():
        v = m.P[l] - m.P[r]; out[k] = np.arctan2(-v[:, 2], v[:, 0])
    return out


def cw(target, heading): return -np.degrees((heading - target + np.pi) % (2 * np.pi) - np.pi)


def derive(load):
    pool = {}
    for db, tid, rng in AIM:
        m = load(db, tid); f = facing(m); a, b = int(round(rng[0] * m.fps)), min(m.n, int(round(rng[1] * m.fps)))
        up = np.nonzero(m.P['LeftHand'][:, 1] > m.P['LeftHand'][0, 1] + 0.10)[0]; e = int(up[0]) if len(up) else 0
        for ln, g in lines(m).items():
            for k in f:
                pool.setdefault((ln, 'aim', k), []).append(cw(g[a:b], f[k][a:b]))
                # (the ready against its own take's later mean line; 100STYLE's actor walks into his aim: no ready)
                if e >= 5 and db != 'style':
                    pool.setdefault((ln, 'ready', k), []).append(cw(np.full(e, float(np.angle(np.mean(np.exp(1j * g[a:b]))))), f[k][:e]))
    out = {}
    for (ln, s, k), v in pool.items():
        x = np.concatenate(v)
        out.setdefault(ln, {}).setdefault(s, {})[k] = [round(float(q), 1) for q in (np.percentile(x, 2), np.percentile(x, 98), x.min(), x.max())]
    return out


if __name__ == '__main__':
    import skel, style100
    cmu, sty = sys.argv[1:3]

    def load(db, tid):
        if db == 'style': return style100.load(os.path.join(sty, tid + '.bvh'))
        s = tid.split('_')[0]
        return skel.load_amc(os.path.join(cmu, s, s + '.asf'), os.path.join(cmu, s, tid + '.amc'), 60)
    res = derive(load)
    for ln in ('palm', 'wrist'):
        for s in ('aim', 'ready'): print(ln, s, {k: 'p2 %.1f p98 %.1f (min %.1f max %.1f)' % tuple(v) for k, v in res[ln][s].items()})
    if len(sys.argv) > 3: json.dump(res, open(sys.argv[3], 'w'), indent=1)
