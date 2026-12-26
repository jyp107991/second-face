"""swcap_l8.py (KM, LAND8, 2026-12-22): the new clips' stance blocks by the build's own route (StanceWidthBuild.cs l.21-37: Capture, then
the tree's tools/unity/motion/stance_sidecar.py block and place, then Reimport), as swcap_l7.py did it in LAND7 (chain_land7.sh SW),
with the seed named by a label instead of 'LAND7'. This one file runs in three places, byte for byte: mkbranch_l8.py (seed), the
GitHub generate job (make: the workflow writes this file from its own copy and records its sha256) and place_l8.py (make again,
offline, on the artifact's capture: the runner's sidecars must be what this makes). The block and the sidecar text are made by the
tree's own stance_sidecar.py (imported from the tree; its sha256 checked: SS_SHA), so a block here is byte for byte what that tool
writes; only which sidecars get one differs (the seeded ones: the tool alone rewrites every block the capture covers).

  python3 -I -B swcap_l8.py seed <label> <lane sidecar> <out> <root>
      the lane's sidecar with a seed block appended as stance_sidecar.py places a block (SEED: two keys, weight 0, its source naming
      it a seed of <label>); refuses a lane that already carries a block
  python3 -I -B swcap_l8.py make <root> <capture> <made.sha256> [--out <dir>]
      every sidecar under <root>/unity/Assets/SecondFace/Combat/Motion whose block is a seed (any label): its block from the capture,
      placed by the tree's stance_sidecar.py; written in place (atomically) or, with --out, to <dir>/<name>.json; <made.sha256> lists
      them ('<sha256>  <path>', path order). With --manifest <file> (mancheck_l3.py's form; after --out), the .fbx and .meta bytes
      are those the manifest records (place_l8.py: the runner's record of its tree at the capture), not read from <root>. The capture must hold every clip with a block, each once, from the tree's own .fbx and
      .meta bytes. Refuses (writing nothing): no seeded sidecar, a seeded clip not in the capture, a block that is not the capture's,
      a sidecar changed beside its block. Last line 'SWCAP L8 MADE: ...' (exit 0) or 'SWCAP L8 FAIL: ...' (exit 1)
  python3 -I -B swcap_l8.py controls <root> <capture> <out dir> <ctrl1,ctrl2>
      swcap_l7.py's controls (a): the two named landed clips' blocks (made by StanceWidthBuild.Capture) made from this capture into
      <out dir> only and compared with the landed sidecars byte for byte; the other landed blocks reported. Last line
      'SWCAP L8 CONTROLS OK: ...' or 'SWCAP L8 FAIL: ...'
"""
import hashlib, importlib.util, json, os, re, sys

SS_REL = 'tools/unity/motion/stance_sidecar.py'
SS_SHA = 'ad09c6325b46173bd999adb13e9b84e778eb6116c13985dd46b2a32eeda1bc11'   # LAND6's, landed with it (swcap_l7.py l.28)
MO = 'unity/Assets/SecondFace/Combat/Motion/'
SRC0 = 'own-actor playback (StanceWidthBuild.Capture, Unity '
SEED_SRC = "seed ({label}): puts the clip in StanceWidthBuild.Capture's scope; replaced from the capture in the same run"
SEED_RX = re.compile(r"^seed \(([A-Za-z0-9_-]+)\): puts the clip in StanceWidthBuild\.Capture's scope; replaced from the capture in the same run$")


def seed_block(label):
    if not re.fullmatch(r'[A-Za-z0-9_-]+', label): raise ValueError(f'a seed label is letters, digits, _ and - only: {label!r}')
    return {'schema': 'b107.stance.v1', 'source': SEED_SRC.format(label=label), 'humanScale_own': 1.0, 'tn': [0.0, 1.0],
            'wL': [0.0, 0.0], 'wR': [0.0, 0.0], 'w': [0.0, 0.0]}


def is_seed(b):
    if not isinstance(b, dict): return False
    m = SEED_RX.match(str(b.get('source', '')))
    return bool(m) and b == seed_block(m.group(1))


def sha(b): return hashlib.sha256(b).hexdigest()
def shf(p): return sha(open(p, 'rb').read())
def rd(p): return open(p, encoding='utf-8', newline='').read()


def wr(p, t):
    os.makedirs(os.path.dirname(p) or '.', exist_ok=True)
    with open(p + '.tmp', 'w', encoding='utf-8', newline='') as f: f.write(t)
    os.replace(p + '.tmp', p)


def tool(root):
    p = os.path.join(root, SS_REL)
    if not os.path.isfile(p) or shf(p) != SS_SHA: raise ValueError(f'{SS_REL} is not {SS_SHA[:16]} (the landed tool)')
    s = importlib.util.spec_from_file_location('stance_sidecar_tree', p); m = importlib.util.module_from_spec(s); s.loader.exec_module(m)
    return m


def blocked(root, S):
    d = os.path.join(root, MO)
    return sorted(f[:-5] for f in os.listdir(d) if f.endswith('.json') and S.KEY in json.loads(rd(os.path.join(d, f))))


def capture(root, cap, names, man=None):
    C = json.load(open(cap, encoding='utf-8'))
    if C.get('schema') != 'stance_capture.v1': raise ValueError(f'{cap} is not a stance_capture.v1 capture')
    clips = C['clips']; got = [os.path.basename(c['path'])[:-4] for c in clips]
    if len(set(got)) != len(got): raise ValueError('a clip twice in the capture')
    if sorted(got) != sorted(names): raise ValueError(f'the capture holds {len(got)} clips, the tree {len(names)} with a block '
                                                      f'(only in the capture: {sorted(set(got) - set(names))[:3]}; only in the tree: {sorted(set(names) - set(got))[:3]})')
    bad = []
    for c in clips:
        f = os.path.join(root, 'unity', c['path']); q = 'unity/' + c['path']
        if not c['path'].startswith('Assets/SecondFace/Combat/Motion/') or not (q in man if man else os.path.isfile(f)): bad.append(f'{c["path"]}: not a fight clip of the tree')
        elif ((man.get(q), man.get(q + '.meta')) if man else (shf(f), shf(f + '.meta'))) != (c['fbx_sha256'], c['meta_sha256']): bad.append(f'{c["path"]}: captured from other bytes than the tree\'s')
    if bad: raise ValueError('; '.join(bad)[:500])
    return C, {os.path.basename(c['path'])[:-4]: c for c in clips}


def seed(label, lane, out, root):
    S = tool(root); t = rd(lane)
    if S.KEY in json.loads(t): raise ValueError(f'{lane} already carries a block')
    wr(out, S.place(t, seed_block(label)))
    print(f'SWCAP L8 SEED: {out} {shf(out)[:16]}'); return 0


def manifest(p):
    return {l.rstrip('\n').split('  ', 1)[1]: l.split('  ', 1)[0] for l in open(p, encoding='utf-8') if l.strip()} if p else None


def make(root, cap, madef, outd=None, manp=None):
    S = tool(root); names = blocked(root, S); C, by = capture(root, cap, names, manifest(manp)); unity = C.get('unity', '?')
    seeded = [n for n in names if is_seed(json.loads(rd(os.path.join(root, MO + n + '.json')))[S.KEY])]
    if not seeded: print('SWCAP L8 FAIL: no sidecar carries a seed'); return 1
    made, bad = {}, []
    for n in seeded:
        p = MO + n + '.json'; t = rd(os.path.join(root, p)); old = json.loads(t)
        blk = S.block(by[n], S.source_of(by[n], unity)); m = S.place(t, blk); got = json.loads(m)
        if {k: v for k, v in got.items() if k != S.KEY} != {k: v for k, v in old.items() if k != S.KEY}: bad.append(f'{n}: the sidecar changed beside its block'); continue
        if not got[S.KEY]['source'].startswith(SRC0) or len(got[S.KEY]['tn']) != int(by[n]['n']) or is_seed(got[S.KEY]): bad.append(f'{n}: the block is not the capture\'s'); continue
        made[p] = m
    if bad: print('SWCAP L8 FAIL: ' + '; '.join(bad)[:500]); return 1
    for p, m in made.items(): wr(os.path.join(outd, os.path.basename(p)) if outd else os.path.join(root, p), m)
    wr(madef, ''.join(f'{sha(m.encode())}  {p}\n' for p, m in sorted(made.items())))
    print(f'SWCAP L8 MADE: {len(made)} seeded sidecars with their blocks from the capture of {len(by)} clips (Unity {unity}): '
          + ', '.join(f'{os.path.basename(p)[:-5]} {int(by[os.path.basename(p)[:-5]]["n"])} keys {sha(m.encode())[:16]}' for p, m in sorted(made.items()))); return 0


def diff(old, new):
    if old is None: return 'no landed block'
    if set(old) != set(new): return f'keys {sorted(set(old) ^ set(new))}'
    w = [k for k in old if k not in ('tn', 'wL', 'wR', 'w') and old[k] != new[k]]
    if len(old['tn']) != len(new['tn']): return f'{len(old["tn"])} keys -> {len(new["tn"])}' + (f'; {w}' if w else '')
    d = {k: max(abs(a - b) for a, b in zip(old[k], new[k])) for k in ('tn', 'wL', 'wR', 'w')}
    return f'max |d| tn {d["tn"]:.2g} wL {d["wL"]:.2g} wR {d["wR"]:.2g} w {d["w"]:.2g}' + (f'; differ: {w}' if w else '')


def controls(root, cap, outd, ctrl, manp=None):
    S = tool(root); names = blocked(root, S); C, by = capture(root, cap, names, manifest(manp)); unity = C.get('unity', '?')
    ctl = [c for c in ctrl.split(',') if c]
    if len(ctl) != 2 or len(set(ctl)) != 2: raise ValueError(f'the controls are not two distinct clips: {ctrl}')
    seeded = {n for n in names if is_seed(json.loads(rd(os.path.join(root, MO + n + '.json')))[S.KEY])}
    res = []; ok = 0
    for n in ctl:
        if n in seeded: raise ValueError(f'control {n} is a new (seeded) clip')
        t = rd(os.path.join(root, MO + n + '.json')); old = json.loads(t).get(S.KEY)
        if not old or not old.get('source', '').startswith(SRC0): raise ValueError(f'control {n}: its landed block was not made by StanceWidthBuild.Capture')
        blk = S.block(by[n], S.source_of(by[n], unity)); m = S.place(t, blk); wr(os.path.join(outd, n + '.json'), m)
        same = m == t; ok += same
        res.append(f'{n} {"reproduced byte for byte" if same else "DIFFERS: " + diff(old, blk)} ({len(blk["tn"])} keys; landed {sha(t.encode())[:16]}, made {sha(m.encode())[:16]})')
    others = [n for n in sorted(by) if n not in seeded and n not in ctl]; same_o, diff_o = [], []
    for n in others:
        t = rd(os.path.join(root, MO + n + '.json')); old = json.loads(t).get(S.KEY)
        blk = S.block(by[n], S.source_of(by[n], unity)); m = S.place(t, blk)
        (same_o if m == t else diff_o).append(n if m == t else f'{n} ({"made by " + old["source"].split(" ")[0] if old and not old.get("source", "").startswith(SRC0) else diff(old, blk)})')
    for l in res: print('control ' + l)
    print(f'reported, not judged: {len(same_o)} of the other {len(others)} landed blocks reproduced byte for byte; not: ' + ('; '.join(diff_o)[:900] or 'none'))
    if ok != 2: print('SWCAP L8 FAIL: (a) the controls do not both reproduce their landed blocks: ' + '; '.join(r for r in res if 'DIFFERS' in r)[:500]); return 1
    print(f'SWCAP L8 CONTROLS OK: {ctl[0]} and {ctl[1]} reproduce their landed sidecars byte for byte from this capture (Unity {unity}; '
          f'{len(by)} clips captured); {len(same_o)} of the other {len(others)} landed blocks too'); return 0


if __name__ == '__main__':
    a = sys.argv[1:]
    try:
        if a[:1] == ['seed'] and len(a) == 5: sys.exit(seed(*a[1:]))
        if a[:1] == ['make'] and len(a) == 4: sys.exit(make(*a[1:]))
        if a[:1] == ['make'] and len(a) == 6 and a[4] == '--out': sys.exit(make(a[1], a[2], a[3], a[5]))
        if a[:1] == ['make'] and len(a) == 8 and a[4] == '--out' and a[6] == '--manifest': sys.exit(make(a[1], a[2], a[3], a[5], a[7]))
        if a[:1] == ['controls'] and len(a) == 5: sys.exit(controls(*a[1:]))
        if a[:1] == ['controls'] and len(a) == 7 and a[5] == '--manifest': sys.exit(controls(*a[1:5], a[6]))
    except (OSError, ValueError, KeyError) as e: print(f'SWCAP L8 FAIL: {e}'); sys.exit(1)
    print(__doc__); sys.exit(2)
