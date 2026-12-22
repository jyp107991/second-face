"""Combat set v4.8: the men's melee at its sources (S1e, S6a, S6b). A delta over v4.7. numpy only (no bpy).

    python3 -I -B combat_v48_jobs.py plan <plan.json>

- melee_guard_m_built: a man's one-handed guard. ACCAD Male2_D4_ReadyToRelax's elbow stands at 97 deg, under a real guard's
  112.8 (p2): the same actor's still guard before his jab (Male2_E2_JabRight 0-0.57 s, right foot leading, elbow 117) instead,
  forward and back, eased at the turns, as guard_m_built.
- melee_thrust_e15_built: a man's one-handed thrust. Male2_E4_CrossRight is a left-foot-leading cross in a right-foot-leading set
  (the guard, the slash, the block and the slips): its hips turn to -73 deg and its chest to -100 off the target. The same actor's
  right-lead straight (Male2_E15_BodyJabRight) instead.
- club_chop_b_cmu: a two-handed chop. CMU 79_01's upper arm rises to 130 deg on the actor himself (limit 122.5): another chop of
  CMU 80_71 (his third, 3.87-5.05 s, upper arm 94), mirrored: his index sides point to his left hand, so his left hand is the one
  nearer the head, and the game's main hand (the one toward the head) is the right.
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_v4_jobs as J

# (`frame`: combat_v4 plays a job forward and back only in a frame; without one combat2fbx.build wrote it once through, 17 keys that did not
# close, and Unity's Loop Pose turned the root 0.578 deg, limit 0.5: LAND7's first controller rebuild, 2026-12-22. The frame is where Unity
# stood that clip at its first key, by its own capture, so he stands where he stood.)
E2 = dict(db='accad', src='Male2_E2_JabRight', range=(0.0, 0.57), loop='pingpong_ease', face='mean', set='m', chain='guard_e2_m',
          frame=dict(yaw=2.1613867, origin=[0.285083, 1.068802], ref='melee_guard_m_built',
                     note='origin: its first-key centre of mass on the ground; +Z its body orientation there (Unity)', front={'by': 'body', 'clip': 'melee_guard_m_built'}))
E15 = dict(db='accad', src='Male2_E15_BodyJabRight', range=(0.1, 1.7), face='mean', set='m')

JOBS = [
    J.B('melee_guard_m_built', E2, {}, state='S1e', gate='guard', weapon=J.BLADE,
        kind="one-handed weapon's guard, held (a man; built on ACCAD Male2_E2_JabRight's still guard before the jab: forward and back, eased at the turns)",
        replaces=['fist_guard_accad']),
    J.B('melee_thrust_e15_built', E15, dict(op='arc', model='knife', cut='thrust'), state='S6a', gate='strike', weapon=J.BLADE,
        kind='one-handed thrust (built on the captured right-lead body jab, the lead of the guard and the slash)', events='strike:R', timing='punch',
        replaces=['melee_thrust_built']),
    J.J('club_chop_b_cmu', 'cmu', '80_71', range=(3.87, 5.05), face='mean', state='S6b', gate='strike', weapon=J.CLUB, mirror=True,
        kind='two-handed overhead chop (chopping wood, his third; mirrored: his left hand held the haft nearer the head)', events='chop:R', timing='kendo',
        ik=dict(mode='OffHand', model='bat'), replaces=['club_overhead_cmu']),
]


def plan():
    keep = J.JOBS; J.JOBS = JOBS
    try: return J.plan()
    finally: J.JOBS = keep


if __name__ == '__main__':
    p = plan(); f = sys.argv[2]
    with open(f + '.tmp', 'w') as h: json.dump(p, h, indent=1)
    os.replace(f + '.tmp', f); print(len(p), 'jobs; missing:', [d['name'] for d in p if d.get('missing')])
