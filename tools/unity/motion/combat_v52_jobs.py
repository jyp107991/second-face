"""Combat set v5.2 (docs/COMBAT_ANIMATION_STANDARD.md S10, S19): a long gun's own heavy hits from the front, and the men's throw behind it. numpy, no bpy.

    python3 -I -B tools/unity/motion/combat_v52_jobs.py plan <plan.json>
    blender ... combat_v4.py -- <plan.json> <out dir> hit_front_torso_long_u_built hit_front_head_long_u_built throw_long_m_cmu

Why: every hit from the front stood on the unarmed guards' takes; with a long gun in hand the feet closed from 36.8 cm to 27.9 (median of 79
people, combat:hit:rifle), under the limit on all 25 women, and the gun arm went into the trunk. These two put the same built flinch (op hit)
on the long gun's own ready (CMU 79_96 0.05-1.60 s, rifle_ready_u_built's take and frame) with both hands held on the gun (op hold's
LongGunReady, combat_v4: a hit's `hold`), so the feet stay where the ready has them.
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

FRAME = {'yaw': 3.088679833707477, 'origin': [-0.02640468016975299, 0.3189114717226743], 'ref': 'rifle_ready_u_built',
         'note': "origin: rifle_ready_u_built's first-key centre of mass; +Z: rifle_aim_cmu's gun line", 'take': 'CMU 79_96',
         'front': {'by': 'gun line', 'clip': 'rifle_aim_cmu'}}


def job(zone):
    return {'db': 'cmu', 'src': '79_96', 'range': [0.05, 1.6], 'loop': None, 'face': 'mean', 'set': 'both', 'name': f'hit_front_{zone}_long_u_built',
            'build': {'op': 'hit', 'dir': 'front', 'zone': zone, 'hold': 'LongGunReady', 'model': 'rifle_auto'}, 'built': True, 'state': 'S10', 'gate': 'hit',
            'kind': f"hit from the front, {zone}, a long gun in hand (the set's built flinch layered on the long gun's own ready stance)", 'weapon': 'long', 'chain': 'long_u',
            'replaces': [], 'frame': FRAME, 'src_fps': 60.0, 'stature_est_m': 1.666, 'timing': 'hit_onset', 'events': 'hit'}


JOBS = [job('torso'), job('head')]


# The men's throw behind a long gun (2026-12-22): combat_v45's throw_full_m_cmu, its recovery ended on the long gun's ready. His own last pose stands the hips 9.7 (thighs
# hung from the spine) or 12.2 degrees off that ready; the capture holds no throw that ends on it. AUTHORED: 10.85 degrees more turn to the right, eased over keys 97-121 and
# taken by his two captured recovery steps in their own swings (turn_steps, combat_v4); everything before key 97, and every step, height and time after it, is the capture's.
import combat_v45_jobs as V45

THROW = dict(next(d for d in V45.JOBS if d['name'] == 'throw_full_m_cmu'))
THROW.update(name='throw_long_m_cmu', replaces=['throw_full_m_cmu (with a rifle or shotgun)'], built=True, mirror_rest=False, src_fps=60.0, stature_est_m=1.506, sex='m',
             sex_source="the take's own file names its subject Male1 (H:\\Male1\\...\\Male1.ASF); CMU's title records no sex",
             events_frames={"release": [73]}, timing_measured={"onset_s": 1.0, "beat_s": 2.433, "span_s": 4.4, "peak_mps": 3.63},
             kind=THROW['kind'] + ", his two recovery steps carrying 10.85 deg more turn to the right (authored) into the long gun's ready",
             turn_steps=dict(deg=10.85, keys=[97, 121], swings=dict(Left=[102, 113], Right=[119, 127]), about=[121, 131],
                             share=dict(Spine=.765, Chest=.455, UpperChest=.300, Neck=.242, Head=.207)))
JOBS.append(THROW)

if __name__ == '__main__':
    if len(sys.argv) != 3 or sys.argv[1] != 'plan': sys.exit(__doc__)
    with open(sys.argv[2], 'w') as f: json.dump(JOBS, f, indent=1)
    print(len(JOBS), 'jobs')
