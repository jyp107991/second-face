"""B66: rebuild every CMU-derived combat clip of the project through the combat pipeline's own passes, in order (v4, v4.1,
v4.2, v4.3, v4.4, v4.5; v4.6's front is in the jobs' frames), with this copy of the builder. CMU jobs only: the ACCAD and
100STYLE takes are not on disk here, so their chains keep the frames their committed clips' jsons carry (they are not
rebuilt) and the clips fitted onto ACCAD holds are fitted onto the committed holds' dumps.

    python3 -I b66_build.py <mode: ctl | reb> <work root> [set ...]

mode ctl: SF_HEAD_REBASE=0 (the repo's builder, to show the copy reproduces the committed clips); reb: the head re-based
(head_rebase.py). Each set's passes write <root>/<mode>/<set>/{p1,p1d,p2,p2d,final,finald} and <root>/<mode>/plans.
"""
import copy, json, math, os, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_v4_jobs as J, combat_v41_jobs as V1, combat_v42_jobs as V2, combat_v43_jobs as V3, combat_v44_jobs as V4, combat_v45_jobs as V5
import b66_jobs as BJ

BL = os.environ.get('BLENDER', 'blender')   # the Blender binary (4.5); set BLENDER to its path
REPO_MOTION = BJ.PROJECT
MODE, ROOT = sys.argv[1], sys.argv[2]
ONLY_SETS = sys.argv[3:] or ['v4', 'v4_1', 'v4_2', 'v4_3', 'v4_4', 'v4_5']
W = os.path.join(ROOT, MODE)
PL = os.path.join(W, 'plans'); os.makedirs(PL, exist_ok=True)
ENV = dict(os.environ, SF_HEAD_REBASE='0' if MODE.startswith('ctl') else '1')
LATEST = BJ.latest(); PROJ = BJ.project_cmu()
NAMES = {}
for n in PROJ:
    NAMES.setdefault(LATEST[n][0], []).append(n)
LOG = open(os.path.join(W, 'build.log'), 'a')


def log(*a):
    s = ' '.join(str(x) for x in a); print(s, flush=True); LOG.write(s + '\n'); LOG.flush()


def blender(script, args):
    r = subprocess.run([BL, '-b', '--factory-startup', '--python', os.path.join(HERE, script), '--'] + args, env=ENV,
                       capture_output=True, text=True)
    out = r.stdout + r.stderr
    LOG.write(out); LOG.flush()
    bad = [l for l in out.splitlines() if l.startswith('FAILED') or 'Traceback' in l or l.startswith('combat v4:')]
    for l in bad: log('   ', l)
    if r.returncode != 0: raise SystemExit(f'blender {script} exit {r.returncode}')
    return out


def build(plan, out, names):
    p = os.path.join(PL, os.path.basename(os.path.dirname(out)) + '_' + os.path.basename(out) + '.json')
    json.dump(plan, open(p, 'w'), indent=1)
    blender('combat_v4.py', [p, out, ','.join(names)])
    miss = [n for n in names if not os.path.exists(os.path.join(out, n + '.fbx'))]
    if miss: raise SystemExit(f'not built: {miss}')


def dump(src, out, names):
    os.makedirs(out, exist_ok=True)
    blender('clip_qa.py', ['dump', out] + [os.path.join(src, n + '.fbx') for n in names])


def repo_frame(name):
    j = json.load(open(os.path.join(REPO_MOTION, name + '.json')))
    return j.get('frame') or dict(yaw=0.0, origin=[0.0, 0.0], ref='(not rebuilt here)')


def repo_dump(names):
    d = os.path.join(ROOT, 'repo_dump')
    need = [n for n in names if not os.path.exists(os.path.join(d, n + '.npz'))]
    if need: dump(REPO_MOTION, d, need)
    return d


def plan_of(mod, names, *args):
    """mod.plan(*args) over the CMU jobs named only (the ACCAD and 100STYLE jobs' frames and pins are not made here)."""
    keep = mod.JOBS
    try:
        mod.JOBS = [d for d in keep if d['name'] in names]
        return mod.plan(*args)
    finally:
        mod.JOBS = keep


def set_v4():
    names = sorted(NAMES['v4'])
    plan = [d for d in J.plan() if d['name'] in names]
    if len(plan) != len(names): raise SystemExit('v4: plan lacks ' + str(sorted(set(names) - {d['name'] for d in plan})))
    build(plan, os.path.join(W, 'v4', 'final'), names)


def set_v41():
    names = sorted(NAMES['v4_1']); s = os.path.join(W, 'v4_1')
    cmu_chains = {d['chain'] for d in V1.JOBS if d['name'] in names}
    p1 = plan_of(V1, names, None)
    build(p1, s + '/p1', names)
    keep = V1.CHAINS
    try:
        V1.CHAINS = {k: v for k, v in keep.items() if k in cmu_chains}
        dump(s + '/p1', s + '/p1d', sorted({V1.CHAINS[c]['ref'] for c in V1.CHAINS if not V1.CHAINS[c].get('same_as')}))
        fr = V1.frames_from(s + '/p1d', s + '/p1')
    finally:
        V1.CHAINS = keep
    for ch, c in keep.items():
        if ch not in fr: fr[ch] = repo_frame(c['ref'])        # ACCAD chains: not rebuilt here
    json.dump(fr, open(os.path.join(PL, 'v4_1_frames.json'), 'w'), indent=1)
    for k in cmu_chains: log('  v4.1 frame', k, f"yaw {math.degrees(fr[k]['yaw']):.3f}", [round(x, 4) for x in fr[k]['origin']])
    build(plan_of(V1, names, fr), s + '/final', names)


def set_v42():
    names = sorted(NAMES['v4_2']); s = os.path.join(W, 'v4_2')
    cmu_chains = {d['chain'] for d in V2.JOBS if d['name'] in names}
    build(plan_of(V2, names, None), s + '/p1', names)
    keep = V2.CHAINS
    try:
        V2.CHAINS = {k: v for k, v in keep.items() if k in cmu_chains}
        dump(s + '/p1', s + '/p1d', sorted(c['ref'] for c in V2.CHAINS.values()))
        fr = V2.frames_from(s + '/p1d', s + '/p1')
    finally:
        V2.CHAINS = keep
    for ch, c in keep.items():
        if ch not in fr: fr[ch] = repo_frame(c['ref'])
    json.dump(fr, open(os.path.join(PL, 'v4_2_frames.json'), 'w'), indent=1)
    for k in cmu_chains: log('  v4.2 frame', k, f"yaw {math.degrees(fr[k]['yaw']):.3f}", [round(x, 4) for x in fr[k]['origin']])
    build(plan_of(V2, names, fr), s + '/p2', names)
    leads = sorted({d['lead'] for d in V2.JOBS if d.get('lead') and d['name'] in names})
    dump(s + '/p2', s + '/p2d', leads)
    keepj = V2.JOBS
    try:
        V2.JOBS = [d for d in keepj if d['name'] in names]
        pins = {'_leads': V2.leads_from(s + '/p2d', s + '/p2')}     # (pins_from: the ACCAD cover holds only)
    finally:
        V2.JOBS = keepj
    json.dump(pins, open(os.path.join(PL, 'v4_2_pins.json'), 'w'), indent=1)
    log('  v4.2 lead-ins', sorted(pins['_leads']))
    build(plan_of(V2, names, fr, pins), s + '/final', names)


class Frames(dict):
    def __missing__(self, k): return dict(yaw=0.0, origin=[0.0, 0.0], ref='(not on disk here)')


def set_v43():
    names = sorted(NAMES['v4_3']); s = os.path.join(W, 'v4_3')
    build(plan_of(V3, names, None), s + '/p1', names)
    keep = V3.STEPS
    try:
        V3.STEPS = [d for d in keep if d['name'] in names]
        dump(s + '/p1', s + '/p1d', [d['name'] for d in V3.STEPS])
        fr = Frames(V3.frames_from(s + '/p1d', s + '/p1'))
    finally:
        V3.STEPS = keep
    json.dump(fr, open(os.path.join(PL, 'v4_3_frames.json'), 'w'), indent=1)
    build(plan_of(V3, names, fr), s + '/final', names)


def set_v44():
    names = sorted(NAMES['v4_4']); s = os.path.join(W, 'v4_4')
    build(plan_of(V4, names, None), s + '/p1', names)
    mine = [d for d in V4.JOBS if d['name'] in names]
    own = [d['name'] for d in mine if d.get('own_frame')]; fits = [d for d in mine if d.get('fit')]
    dump(s + '/p1', s + '/p1d', own + [d['name'] for d in fits])
    # the fitted clips' references: guard_f2_built as rebuilt here (v4.2), the ACCAD holds as committed
    ref = os.path.join(s, 'refd'); os.makedirs(ref, exist_ok=True)
    for d in fits:
        f = d['fit']; dst = os.path.join(ref, f + '.npz')
        if os.path.exists(dst): continue
        here = os.path.join(W, 'v4_2', 'final', f + '.fbx')
        if os.path.exists(here): dump(os.path.join(W, 'v4_2', 'final'), ref, [f])
        else:
            rd = repo_dump([f]); import shutil; shutil.copy2(os.path.join(rd, f + '.npz'), dst)
    keep = V4.JOBS
    try:
        V4.JOBS = mine
        fr = Frames(V4.frames_from(s + '/p1d', s + '/p1', ref, REPO_MOTION))
    finally:
        V4.JOBS = keep
    json.dump(fr, open(os.path.join(PL, 'v4_4_frames.json'), 'w'), indent=1)
    for d in fits: log('  v4.4 fit', d['name'], 'on', d['fit'], 'residual cm', fr[d['name']].get('fit_residual_cm'))
    build(plan_of(V4, names, fr), s + '/final', names)


def set_v45():
    names = sorted(NAMES['v4_5']); s = os.path.join(W, 'v4_5')
    if any(d.get('fit') for d in V5.JOBS if d['name'] in names): raise SystemExit('v4.5: a fitted CMU clip (not handled)')
    build(plan_of(V5, names, None), s + '/final', names)


SETS = {'v4': set_v4, 'v4_1': set_v41, 'v4_2': set_v42, 'v4_3': set_v43, 'v4_4': set_v44, 'v4_5': set_v45}
for k in ONLY_SETS:
    log(f'== {MODE} {k}: {len(NAMES[k])} clips')
    SETS[k]()
    log(f'== {MODE} {k} done')
