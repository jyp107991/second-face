"""feet_zero.py: the two foot bones' zero of a CMU take, from the take's own standing keys. A CMU foot segment carries a per-subject offset (its ASF's rest), as the head's does
(head_rebase.py): standing still with both soles down the foot reads pitched, and every key after it with it. Here T, the foot's world turn without its heading, is averaged (SVD) over the
standing keys (head_rebase.standing from the clip's first key on: the builder's own test of a rest, its cap and its least length) and taken off every key: Foot' = Foot T^-1, so the
foot stands flat where the actor stood. The toes keep their own turn on the foot. No other bone changes. A job asks for it with feet_zero=True (combat2fbx.cmu_take)."""
import math, json, os, sys
import numpy as np
from mathutils import Matrix, Quaternion, Vector

def yaw_free(q):
    f = q @ Vector((0, 0, 1)); return Quaternion((0, 1, 0), -math.atan2(f.x, f.z)) @ q

def mean(qs):
    U, _, Vt = np.linalg.svd(sum(np.array(q.to_matrix()) for q in qs)); D = np.diag([1, 1, np.sign(np.linalg.det(U @ Vt))]); return Matrix((U @ D @ Vt).tolist()).to_quaternion()

def euler(q):
    f = q @ Vector((0, 0, 1)); r = q @ Vector((1, 0, 0)); return dict(pitch=round(math.degrees(math.asin(max(-1, min(1, f.y)))), 2), roll=round(math.degrees(math.asin(max(-1, min(1, r.y)))), 2))

def window(asf, amc, fps, f0, f1):
    """The clip's standing keys (source frames a..b), from its first key on."""
    import head_rebase as HR
    ok = HR.standing(HR.load(asf, amc, fps)); j = f0
    while j < f1 and ok[j] and j - f0 < int(round(HR.CAP_S * fps)): j += 1
    return (f0, j) if j - f0 >= int(round(HR.MIN_S * fps)) else None

def zero(C, bones, rows, win, f0):
    """rows' foot rotations with the standing keys' offset off, in place; the record."""
    rec = {}
    for s, fo, to in (('Left', 'lfoot', 'ltoes'), ('Right', 'rfoot', 'rtoes')):
        W = [C.world_pose(bones, r['loc'], r['pos']) for r in rows[win[0] - f0:win[1] - f0]]
        T = mean([yaw_free(w[fo][0]) for w in W]); Ti = T.inverted()
        sp = [math.degrees((yaw_free(w[fo][0]).rotation_difference(T)).angle) for w in W]
        toe = mean([w[fo][0].inverted() @ w[to][0] for w in W])
        for r in rows: r['loc'][fo] = (r['loc'][fo] @ Ti).normalized()
        rec[s] = dict(taken_off_deg=round(math.degrees(2 * math.acos(min(1, abs(T.w)))), 2), **euler(T), spread_max_deg=round(max(sp), 2), toes_on_foot=dict(deg=round(math.degrees(2 * math.acos(min(1, abs(toe.w)))), 2), **euler(toe)))
    return rec
