"""Combat set v4.9 (docs/COMBAT_ANIMATION_STANDARD.md G13, S20): a man's hands up where his slip leaves him. A delta over v4.8.
numpy only (no bpy).

    python3 -I -B tools/unity/motion/combat_v49_jobs.py p1 <pass-1 plan.json>
    blender ... combat_v4.py -- <pass-1 plan.json> <p1 dir> dodge_l_accad;  blender ... clip_qa.py -- dump <p1 dump dir> <p1 dir>/dodge_l_accad.fbx
    python3 -I -B tools/unity/motion/combat_v49_jobs.py plan <plan.json> <p1 dump dir> <p1 dir>
    python3 -I -B tools/unity/motion/combat_v49_jobs.py mapping <v4.7 mapping.json> <out mapping.json>

Why: a man who yields over his slip (miss_left, dodge_l_accad; miss_right, dodge_r_accad) ends it 48 cm wide, his feet never
having left the floor through the whole take, and yield_enter (surrender_enter_built, his stand) wants them 28 cm wide: each foot
stood 12 and 19 cm from where the yield puts it, so both re-stanced inside the 0.15 s fade and after it (yield:unarmed F4, every
man: two catch-up steps). v4.1 gave the long gun and the men's club their yields on their own rests and v4.7 a woman her guard's,
for the same reason; this does it for his slip. The pair is built on the slip's own last keys (ACCAD Male2_E19_DodgeLeft
2.30-2.53 s, both ankles still within 1 cm), played forward and back, eased at the turns, twice as slow, so his feet stay where
they are, and the hands go up by IK as v4's (op hands_up; the enter raised over 1.4 s from the slip's own arms). Written where
the slip's applied root motion leaves the root at its cut (1.0), +Z the slip's first-key body orientation (combat_v42_jobs'
rule 'after', as the cover holds stand after their crouch-down), imported based upon Original (root_basis take).
The frame is read from pass 1, the slip in the take's raw axes, as combat_v42_jobs' (never from the shipped dodge_l_accad, which its
build has turned 49.7 deg to its mean facing: a first build read from it stood the pair that far round, its feet 23 and 39 cm off).
Over the slip to the right (dodge_r_accad at its cut, 0.85) his feet stand 2.7 and 3.9 cm off this pair's: one short replant.
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_v4_jobs as J
import combat_v42_jobs as V2

CHAINS = {
    'slip_m': dict(take='ACCAD Male2_E19_DodgeLeft', rule='after', ref='dodge_l_accad', cut=1.0,
                   note="origin: dodge_l_accad's centre of mass at its cut (1.0), where its applied root motion leaves the root; "
                        "+Z: its first key's body orientation (its turn is baked there)"),
}

SLIP = dict(db='accad', src='Male2_E19_DodgeLeft', range=(2.30, 2.53), loop='pingpong_ease', stretch=2.0, face='mean', set='m')

JOBS = [
    J.B('surrender_enter_slip_m_built', SLIP, dict(op='hands_up', enter=1.4), state='S20', gate='yield', weapon=J.ANY,
        timing='surrender', chain='slip_m', after='dodge_l_accad',
        kind="raising the hands into the hold from his slip (man; built on the slip's own end stance, ACCAD Male2_E19_DodgeLeft)"),
    J.B('surrender_hold_slip_m_built', SLIP, dict(op='hands_up'), state='S20', gate='yield', weapon=J.ANY, chain='slip_m', after='dodge_l_accad',
        kind="hands up, open, palms forward, held, where his slip left him (man; built on ACCAD Male2_E19_DodgeLeft's end stance)"),
]


def frames(dump_dir, json_dir):
    keep = V2.CHAINS; V2.CHAINS = CHAINS
    try:
        j = json.load(open(os.path.join(json_dir, 'dodge_l_accad.json')))
        if not str((j.get('frame') or {}).get('ref', '')).startswith('pass 1'): raise SystemExit('dodge_l_accad there is not the pass-1 build (raw frame)')
        return V2.frames_from(dump_dir, json_dir)
    finally: V2.CHAINS = keep


def pass1():
    """dodge_l_accad's own job in the take's raw frame (measured only, never placed)."""
    d = dict(next(x for x in J.plan() if x['name'] == 'dodge_l_accad'))
    d['frame'] = {'yaw': 0.0, 'origin': [0.0, 0.0], 'ref': "pass 1: the take's raw frame"}
    return [d]


def plan(fr):
    res = []
    for d in JOBS:
        d = dict(d); d['frame'] = dict(fr[d['chain']])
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


# the states v4.9 proposes (stance_continuity.STATES' form; men only, as Core CombatMotion's, only: "m") and the routing
MAPPING = {
    'yield_enter_slip': ['surrender_enter_slip_m_built', None, 0.0, 0.95, False],
    'yield_hold_slip': ['surrender_hold_slip_m_built', None, 0.0, 1.0, True],
}
ROUTED = {'add': [('miss_left', 'yield_enter_slip', 'same', 'OnYield over his slip (men: where it leaves him)', 'm'),
                  ('yield_enter_slip', 'yield_hold_slip', 'same', 'hands up into the hold (men, after the slip)', 'm')]}


def mapping(prev):
    st = dict(prev['states']); st.update(MAPPING); rt = prev['routed']
    return {'states': st, 'routed': dict(rt, add=list(rt['add']) + [list(x) for x in ROUTED['add']])}


def _write(p, obj):
    with open(p + '.tmp', 'w') as f: json.dump(obj, f, indent=1)
    os.replace(p + '.tmp', p)


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'p1': _write(a[1], pass1())
    elif a[0] == 'plan':
        fr = frames(a[2], a[3]); p = plan(fr); _write(a[1], p)
        print(json.dumps(fr)); print(f"{len(p)} jobs, chain slip_m; missing: {[d['name'] for d in p if d.get('missing')]}")
    elif a[0] == 'mapping':
        mp = mapping(json.load(open(a[1]))); _write(a[2], mp); print('mapping written:', len(mp['states']), 'states')
