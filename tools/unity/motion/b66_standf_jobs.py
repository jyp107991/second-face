"""B66 item 2 (ruled by main, 2026-12-18): the women's standing chain (stand_f) re-based from ACCAD Female1_A01_Stand onto
CMU 144, the women's guard's actor, with the head re-based (head_rebase.py). A delta over combat v4.6. numpy only (no bpy).

    python3 -I b66_standf_jobs.py plan <plan.json> [<frames.json>]          # without frames: pass 1, the take's raw frame
    python3 -I b66_standf_jobs.py frames <pass-1 dump dir> <pass-1 json dir> <frames.json>

Why: Female1_A01_Stand stands with the ankles 14-15 cm apart across the body. The gate's women's pistol aim (F3w 23.4-44.7),
pistol ready and two-handed club ready (guard's legs, F3w 21.2-70.4) fail on that one number, 14.2-14.5 cm, the same for
every woman (verdict 2026-11-28). Subject 144 stands 29-31 cm wide before her guard.
The base: CMU 144_13, 0.03-0.52 s. This is subject 144 standing still at the take's start (inside the calibration's own
BASE window, 0-0.7 s): F3w 29.1 cm, knees 23.1/27.5 deg, heel lift 0.3 cm, trunk 4.6 deg, hands hanging. It is the
stance her guard-in step (step_guardin_f_14413, 0.45-1.61 s of the same take) leaves from. 0.48 s is too short to loop on
its own seam, so the loops play it forward and back with eased turns, at half speed (pingpong_ease, stretch 2.0), as
guard_f2_built plays her guard. The one-shots (reloads, raising the hands) extend it back and forth, as v4.1 did with
long_u's rest.
Chain stand_f: as v4.1/v4.6 build it, the origin at pistol_ready_f_built's first-key centre of mass, +Z its body
orientation (+ TAKE_FRONT). club_ready_f_built gets the same base, because its failure has the same cause (F3w 14.2 cm,
the same stand), and it joins the chain. v4 built it unchained, but the unchained path loops only on a seam, and 0.48 s
holds none. The chain also puts the women's club ready on the stance and frame of the yield it is routed into (club2_idle
-> yield_enter, 'same', women), as the men's club_u chain does. Its json therefore says root_basis take, and the importer
sets the basis from that.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_v4_jobs as J
import combat_v41_jobs as V1

CMU_EXTRA = ['/home/user/second-face-staging/motion/raw/cmu']
STAND_F144 = dict(db='cmu', src='144_13', range=(0.03, 0.52), loop='pingpong_ease', stretch=2.0, face='mean', set='f')
TAKE = 'CMU 144_13'
NAMES = ['pistol_ready_f_built', 'pistol_aim_c_built', 'reload_pistol_f_built', 'reload_revolver_f_built',
         'surrender_enter_f_built', 'surrender_hold_f_built', 'club_ready_f_built']
KIND = {
    'pistol_ready_f_built': "pistol at the compressed ready (woman; built on CMU 144_13's standing stance, the stance her guard-in step leaves from)",
    'pistol_aim_c_built': 'pistol aim, isosceles (woman; built on her captured stance, CMU 144_13)',
    'reload_pistol_f_built': 'reload, pistol magazine (woman; built on CMU 144_13\'s standing stance)',
    'reload_revolver_f_built': 'reload, revolver (woman; built on CMU 144_13\'s standing stance)',
    'surrender_enter_f_built': 'raising the hands into the hold (woman; built on CMU 144_13\'s standing stance)',
    'surrender_hold_f_built': 'hands up, held (woman; built on CMU 144_13\'s standing stance)',
    'club_ready_f_built': 'two-handed club at the ready (woman; built on CMU 144_13\'s standing stance)',
}
CHAINS = {'stand_f': dict(take=TAKE, ref='pistol_ready_f_built', line=None,
                          note="origin and +Z: pistol_ready_f_built's first-key centre of mass and body orientation")}


def _job(name):
    d = next((x for x in V1.JOBS if x['name'] == name), None) or next(x for x in J.JOBS if x['name'] == name)
    d = dict(d)
    for k in ('db', 'src', 'range', 'loop', 'seam', 'stretch', 'face', 'set'): d.pop(k, None)
    one_shot = d.get('build', {}).get('op') == 'reload' or (d.get('build', {}).get('enter') is not None)
    d.update(STAND_F144)
    if one_shot: d['loop'] = None; d.pop('stretch', None)
    d['kind'] = KIND[name]
    d['replaces_base'] = 'ACCAD Female1_A01_Stand 0.1-3.0 s (B66 item 2)'
    d['chain'] = 'stand_f'
    if d['build'].get('op') in ('hold', 'reload'):
        # her smaller trunk against the compressed holds: the gun moved ahead of the chest until clear (C1, clip QA's trunk)
        d['build'] = dict(d['build'], clear=True)
    return d


JOBS = [_job(n) for n in NAMES]


def frames_from(dump_dir, json_dir):
    keep = V1.CHAINS
    try:
        V1.CHAINS = CHAINS
        return V1.frames_from(dump_dir, json_dir)
    finally:
        V1.CHAINS = keep


def plan(frames=None):
    J.CMU_DIRS[:] = list(dict.fromkeys(J.CMU_DIRS + CMU_EXTRA))
    res = []
    for d in JOBS:
        d = dict(d)
        if d.get('chain'):
            d['frame'] = dict(frames[d['chain']]) if frames else dict(yaw=0.0, origin=[0.0, 0.0], ref="pass 1: the take's raw frame")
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


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'plan':
        fr = json.load(open(a[2])) if len(a) > 2 else None
        p = plan(fr); json.dump(p, open(a[1], 'w'), indent=1)
        print(f"{len(p)} jobs, {'final frames' if fr else 'pass 1 (raw frames)'}; missing: {[d['name'] for d in p if d.get('missing')]}")
    elif a[0] == 'frames':
        fr = frames_from(a[1], a[2]); json.dump(fr, open(a[3], 'w'), indent=1)
        for k, v in fr.items(): print(k, f"yaw {math.degrees(v['yaw']):.2f} deg", 'origin', [round(x, 4) for x in v['origin']])
