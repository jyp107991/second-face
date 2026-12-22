"""Combat set v4.7 (docs/COMBAT_ANIMATION_STANDARD.md G13, S20): a woman's hands up on her guard's own stance. A delta over
v4.6. numpy only (no bpy).

    python3 -I tools/unity/motion/combat_v47_jobs.py plan <plan.json> <v4.6 chain frames.json>
    python3 -I tools/unity/motion/combat_v47_jobs.py mapping <v4.6 mapping.json> <out mapping.json>

Why: v4.2 moved a woman's guard (fists, a one-handed weapon, a throw: unarmed_idle and melee_idle) to CMU 144_21
(guard_f2_built, chain guard_f) and v4.4 set her duck on it (duck_f_built), but her hands up stayed v4's, built on her stand
(CMU 144_13 0.03-0.52 s, chain stand_f): each foot of hers stands 35-39 cm from where her yield puts it, so every yield from her
guard or her duck was a re-stance of both feet inside the 0.15 s fade (the runtime's catch-up steps, one of them hurried).
v4.1 gave the long gun and the men's club their yields on their own rests (chains long_u, club_u) for the same reason; this
does it for her guard. The pair is built on guard_f2_built's own rows (the same window, played the same way: forward and
back, eased at the turns, twice as slow), so its feet are her guard's key for key, and the hands go up by IK as v4's
(op hands_up; the enter raised over 1.4 s from her guard's own hang; its json says loop false by combat_v4.make's rule, an
enter is a one-shot whatever its base's loop). Written in chain guard_f's frame (v4.6's, the front
on the file's -Z: stance_continuity.TAKE_FRONT), imported based upon Original (root_basis take) as her guard.
Her pistol and her club keep v4's yield on her stand (their idles stand there).
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_v4_jobs as J
import combat_v42_jobs as V2

GUARD = dict(V2.G144, stretch=2.0)     # guard_f2_built's own rows: CMU 144_21 13.62-13.85 s, pingpong_ease, twice as slow

# Y1 rev 4 (DIAG_Y1R4 F2): her guard's rear (R) heel stands raised (2.4-2.55 cm over the ball), over the yield's F2 limit; the
# pair sets that foot down on its ball as her settled yield stood (combat_v4.heel_down). The reference is the old yield's own
# R foot, surrender_enter_f_built's own-actor dump (Y1D diag4, sha256 5d406d322b923e0c...), key 21 (its median sole pitch): its
# world turn from rest with its heading removed and its toe segment's direction at rest, in the file's axes (Y up), and its
# toe joint's height over its clip's floor (the median over its keys, 0.346 cm). The enter eases in over its first 3 keys
# (key 0 is her guard's own, the matched entry); the hold is down on every key.
HEEL = dict(side='Right', toe_over_floor_cm=0.346,
            rel=[[0.981762, -0.179698, 0.062061], [0.182548, 0.982223, -0.043753], [-0.053095, 0.054284, 0.997113]],
            toe_dir=[0.011965, 0.032869, 0.999388])

JOBS = [
    J.B('surrender_enter_guard_f_built', GUARD, dict(op='hands_up', enter=1.4, heel_down=dict(HEEL, in_keys=3)), state='S20', gate='yield', weapon=J.ANY,
        timing='surrender', chain='guard_f',
        kind="raising the hands into the hold from her guard (woman; built on CMU 144_21's guard, guard_f2_built's own rows)"),
    J.B('surrender_hold_guard_f_built', GUARD, dict(op='hands_up', heel_down=dict(HEEL, in_keys=0)), state='S20', gate='yield', weapon=J.ANY, chain='guard_f',
        kind="hands up, open, palms forward, held, on her guard's stance (woman; built on CMU 144_21's guard)"),
]


def plan(frames):
    """The jobs in chain guard_f's frame (v4.6's frames file, keyed by chain, as combat_v42_jobs.plan reads it)."""
    f = frames.get('guard_f')
    if not f or f.get('ref') != 'guard_f2_built':
        raise SystemExit("the frames file has no chain guard_f anchored on guard_f2_built")
    res = []
    for d in JOBS:
        d = dict(d); d['frame'] = dict(f)
        m = J.load(d['db'], d['src'])
        if m is None: d['missing'] = True; res.append(d); continue
        d['range'] = [float(d['range'][0]), float(d['range'][1])]
        subj = d['src'].split('_')[0]
        if subj in J.LABEL and 'sex' not in d: d['sex'], d['sex_source'] = J.LABEL[subj]
        ev, tm = J.events(m, d.get('events'), d['range'], d.get('mirror'))
        if ev: d['events_frames'] = ev
        if tm: d['timing_measured'] = tm
        d['src_fps'] = round(m.fps, 3); d['stature_est_m'] = m.meta.get('stature_est')
        res.append(d)
    return res


# the states v4.7 proposes (stance_continuity.STATES' form: men's clip, women's, from, cut, loop; women only, as Core
# CombatMotion's yield_enter_guard and yield_hold_guard, only: "f") and the routing: a woman's yield from her guard (fists,
# a one-handed weapon, a throw) or from her duck plays these; her pistol's and her club's stay yield_enter (her stand)
MAPPING = {
    'yield_enter_guard': [None, 'surrender_enter_guard_f_built', 0.0, 0.95, False],
    'yield_hold_guard': [None, 'surrender_hold_guard_f_built', 0.0, 1.0, True],
}
ROUTED = {
    'remove_sex': [('unarmed_idle', 'yield_enter', 'f'), ('melee_idle', 'yield_enter', 'f')],
    'add': [('unarmed_idle', 'yield_enter_guard', 'same', 'OnYield from her guard (women: on its own stance)', 'f'),
            ('melee_idle', 'yield_enter_guard', 'same', 'OnYield from her guard with a one-handed weapon or a throw (women)', 'f'),
            ('miss_duck', 'yield_enter_guard', 'same', 'OnYield over her duck (women: the duck is on her guard)', 'f'),
            ('yield_enter_guard', 'yield_hold_guard', 'same', 'hands up into the hold (women, her guard)', 'f')],
}


def mapping(prev):
    st = dict(prev['states']); st.update(MAPPING)
    rt = prev['routed']
    return {'states': st, 'routed': {'remove': list(rt['remove']), 'add': list(rt['add']) + [list(x) for x in ROUTED['add']],
                                     'remove_sex': list(rt.get('remove_sex', [])) + [list(x) for x in ROUTED['remove_sex']]}}


def _write(p, obj):
    with open(p + '.tmp', 'w') as f: json.dump(obj, f, indent=1)
    os.replace(p + '.tmp', p)


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'plan':
        p = plan(json.load(open(a[2]))); _write(a[1], p)
        print(f"{len(p)} jobs, frame chain guard_f; missing: {[d['name'] for d in p if d.get('missing')]}")
    elif a[0] == 'mapping':
        mp = mapping(json.load(open(a[1]))); _write(a[2], mp); print('mapping written:', len(mp['states']), 'states')
