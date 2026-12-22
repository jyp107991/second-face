"""The standing anchors for collar.py (B68; main's ruling 2026-12-19): each source names its own quiet standing from its own
data. Per subject or actor its standing take is read through the converters' own loader (ACCAD's men re-resolved on their own
A1_Stand as combat2fbx.accad_take and accad2fbx do; Female1 by accad2fbx.load; 100STYLE by combat_v4.load_style), written and
imported as the converters do, and measured with collar.py's measure: the joint line Shoulder -> UpperArm against its bind
(the T-pose these skeletons keep: Unity's setup leaves them), median over the take's frames with both upper arms within
ANCHOR_HT_MAX of hanging. CMU needs none (no girdle channel: S = 0 after L0).
    blender -b --factory-startup -P collar_anchor.py -- <out.json> <accad dir>[,<accad dir>...] <100STYLE dir>"""
import bpy, hashlib, json, os, statistics, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import accad2fbx as A
import cmu2fbx as C
import combat_v4 as V
import collar as CO

ANCHORS = {'Male2': ('accad', 'Male2_A1_Stand'), 'Male1': ('accad', 'Male1_A1_Stand'), 'Female1': ('accad', 'Female1_A01_Stand'),
           '100STYLE': ('style', 'Neutral_ID')}


def find(dirs, name):
    for d in dirs:
        p = os.path.join(d, name)
        if os.path.exists(p): return p
    raise SystemExit('missing ' + name)


def main():
    args = sys.argv[sys.argv.index('--') + 1:]
    out, accad, style = args[0], args[1].split(','), args[2]
    res = {'method': __doc__.split('\n\n')[0].replace('\n', ' '), 'ht_max_deg': CO.ANCHOR_HT_MAX, 'anchors': {}}
    for subj, (db, take) in ANCHORS.items():
        if db == 'accad':
            path = find(accad, take + '.bvh')
            if subj.startswith('Male'): joints, order, frames, fps = A.load_resolved(path, find(accad, subj + '_A1_Stand.bvh'))
            else: joints, order, frames, fps = A.load(path)
        else:
            path = os.path.join(style, take + '.bvh'); joints, order, frames, fps = V.load_style(path)
        frames = A._continuous(frames); C.repair_flips(frames, fps, {})
        rows = []
        for fr in frames:
            loc = dict(fr['loc']); loc['root'] = loc.pop('Hips'); rows.append({'loc': loc, 'pos': fr['pos'].copy()})
        bpy.ops.wm.read_factory_settings(use_empty=True)
        tmp = os.path.join(os.path.dirname(os.path.abspath(out)), '_anchor_' + subj + '.bvh')
        A.write_bvh(tmp, joints, order, rows)
        bpy.ops.import_anim.bvh(filepath=tmp, axis_forward='-Z', axis_up='Y', global_scale=1.0, frame_start=1, use_fps_scale=False,
                                update_scene_fps=False, update_scene_duration=True, rotate_mode='QUATERNION')
        os.remove(tmp)
        arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); sc = bpy.context.scene
        rig = CO.FrameRig(arm); bind = CO.Bind(arm)
        rec = {s: [] for s in CO.SIDES}; n_all = 0
        for f in range(1, len(rows) + 1):
            sc.frame_set(f); ax = CO.axes(rig, bind); n_all += 1
            if all(CO.ht(rig, s, ax) <= CO.ANCHOR_HT_MAX for s in CO.SIDES):
                for s in CO.SIDES: rec[s].append(CO.line(rig, s, ax))
        rest = {s: CO.rest_line(arm, s, bind) for s in CO.SIDES}     # the T-pose these skeletons keep (Unity's setup leaves it)
        S = {s: [round(statistics.median(e for e, _ in rec[s]) - rest[s][0], 3), round(statistics.median(f for _, f in rec[s]) - rest[s][1], 3)]
             for s in CO.SIDES}
        res['anchors'][subj] = {'take': take + '.bvh', 'db': db, 'sha256': hashlib.sha256(open(path, 'rb').read()).hexdigest(),
                                'frames': n_all, 'frames_used': len(rec['Left']), 'S': S,
                                'rest_line': {s: [round(rest[s][0], 3), round(rest[s][1], 3)] for s in CO.SIDES},
                                'loader': ('accad2fbx.load_resolved on ' + subj + '_A1_Stand') if subj.startswith('Male') else
                                          ('accad2fbx.load' if db == 'accad' else 'combat_v4.load_style')}
        print('ANCHOR', subj, take, S, len(rec['Left']), '/', n_all)
    json.dump(res, open(out, 'w'), indent=1)


main()
