"""The fight's stance blocks (RF; unity/Assets/SecondFace/Editor/Build/StanceWidthBuild.cs, step 2 of 3): each covered clip's
sidecar (unity/Assets/SecondFace/Combat/Motion/<clip>.json) gets its "stance_width" block from the build's own playback, read by
StanceWidthBuild.Capture into unity/test-results/stance_capture.json. Run with the editor closed, after the capture and before
StanceWidthBuild.Reimport:

  python3 -I -B tools/unity/motion/stance_sidecar.py [--root <repo>] [--capture <file>] [--check] [--report <file>]

The block, per clip (B79's definition, docs/COMBAT.md RF; the playback's n keys, key k at k/(n-1) of the clip):
  e   = the hip joints' line, flat: (LeftUpperLeg - RightUpperLeg) with its height dropped, made unit;
  M   = the hip joints' middle;
  wL  = ((LeftFoot - M) . e) / humanScale, wR likewise: each ankle across the actor's own level hip line from the hips' middle,
        over the actor's own humanScale (the runtime multiplies by each body's own: StanceWidth);
  w   = the rule's weight from the actor's own hips height: hipsN = 100 Hips.y / humanScale, w = (hipsN - ZERO) / (FULL - ZERO)
        clamped to [0, 1] (B79 ruling (1): FULL and ZERO below);
  tn  = k / (n - 1).
Rounded as the first blocks were (tn, wL, wR to 7 places, w to 6), positions in the actor's root frame (metres, y up), all in
float64 from the capture's float32 values. The block is {schema, source, humanScale_own, tn, wL, wR, w}; humanScale_own is the
humanScale divided by, source names the capture's clip and bytes.

Each sidecar keeps every byte but its block: an old block (the last key, as this tool writes it) is replaced from its first byte
to the end, a sidecar without one gets it appended before its last brace; whatever else the sidecar holds (its plant record and
any later correction of it) is untouched. Refuses, writing nothing: a capture of other bytes than the tree's (each clip's .fbx and
.meta sha256), a capture clip without a sidecar, a sidecar with a block the capture does not cover, a block that is not the last
key. Writes each changed sidecar atomically (a temporary file, then a rename) and only if it changed; --check writes nothing and
exits 1 if any sidecar would change. --report writes the per-clip differences against the old blocks (outside the repo's assets).
"""
import argparse, hashlib, json, os, sys
import numpy as np

# B79 ruling (1), the weight's band on the actor's own hips height over its humanScale (x100): 1 at and above the lowest upright
# key B79 named (crouch_down_f_accad key 105), 0 at and below its highest down key (getup_f_cmu key 82); the values as B79's own
# playback read them (keys79.csv, sha256 ed26e08e1b0cc813942ed4e33daadbbeb2bbeb0a0b93b850614010414f092c0f), fixed for the rule.
FULL = 35.3017906572796
ZERO = 30.568655819183846
SCHEMA = 'b107.stance.v1'
KEY = 'stance_width'
SEP = ',\n "stance_width": '
CAPTURE_SCHEMA = 'stance_capture.v1'
WEIGHT_NOTE = 'weight: own hipsN, B79 (1) band'


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
    return h.hexdigest()


def block(clip, source):
    """The block for one captured clip (a dict of the capture's arrays: Hips, LeftUpperLeg, RightUpperLeg, LeftFoot, RightFoot as
    [n][3], n, humanScale)."""
    P = {k: np.asarray(clip[k], dtype=np.float64) for k in ('Hips', 'LeftUpperLeg', 'RightUpperLeg', 'LeftFoot', 'RightFoot')}
    n = int(clip['n']); hs = float(clip['humanScale'])
    if n < 2 or any(v.shape != (n, 3) for v in P.values()) or not np.all(np.isfinite(np.stack(list(P.values())))) or not hs > 0:
        raise ValueError(f'{clip["name"]}: a capture of {n} keys with arrays {[v.shape for v in P.values()]} and humanScale {hs}')
    e = P['LeftUpperLeg'] - P['RightUpperLeg']; e[:, 1] = 0.0; e /= np.linalg.norm(e, axis=1, keepdims=True)
    M = 0.5 * (P['LeftUpperLeg'] + P['RightUpperLeg'])
    wL = ((P['LeftFoot'] - M) * e).sum(1) / hs; wR = ((P['RightFoot'] - M) * e).sum(1) / hs
    hipsN = [float(x) for x in 100 * P['Hips'][:, 1] / hs]
    return {'schema': SCHEMA, 'source': f'{source}; {WEIGHT_NOTE}', 'humanScale_own': hs,
            'tn': [round(k / (n - 1), 7) for k in range(n)], 'wL': [round(float(x), 7) for x in wL], 'wR': [round(float(x), 7) for x in wR],
            'w': [round(min(1.0, max(0.0, (h - ZERO) / (FULL - ZERO))), 6) for h in hipsN]}


def place(text, blk):
    """The sidecar's text with the block in place (replacing an old one from its first byte, else before the last brace)."""
    old = json.loads(text)
    tail = SEP + json.dumps(blk, separators=(', ', ': ')) + '\n}\n'
    if KEY in old:
        if text.count(SEP) != 1: raise ValueError('the old block is not where this tool writes it')
        head = text[:text.index(SEP)]
        if list(old)[-1] != KEY or json.loads(head + '\n}\n') != {k: v for k, v in old.items() if k != KEY}:
            raise ValueError('the old block is not the sidecar\'s last key')
    else:
        if SEP in text or not text.rstrip().endswith('}'): raise ValueError('a sidecar this tool cannot extend')
        head = text.rstrip()[:-1].rstrip()
    new = head + tail
    got = json.loads(new)
    if got[KEY] != blk or {k: v for k, v in got.items() if k != KEY} != {k: v for k, v in old.items() if k != KEY}:
        raise ValueError('the new sidecar does not read back as the old one plus the block')
    return new


def source_of(clip, unity):
    """What the block says it was read from: the capture's own note for the clip if it carries one, else the clip's playback
    and the bytes it played (its .fbx and its .meta, the configuration it was played with)."""
    if clip.get('source'): return clip['source']
    return (f'own-actor playback (StanceWidthBuild.Capture, Unity {unity}): {clip["path"]}, .fbx {clip["fbx_sha256"][:16]}, '
            f'.meta {clip["meta_sha256"][:16]}, {clip["n"]} keys')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--root', default=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')))
    ap.add_argument('--capture'); ap.add_argument('--check', action='store_true'); ap.add_argument('--report')
    a = ap.parse_args()
    unity = os.path.join(a.root, 'unity')
    cap_path = a.capture or os.path.join(unity, 'test-results', 'stance_capture.json')
    CAP = json.load(open(cap_path, encoding='utf-8'))
    if CAP.get('schema') != CAPTURE_SCHEMA: sys.exit(f'refused: {cap_path} is not a {CAPTURE_SCHEMA} capture')
    clips = CAP['clips']; names = [c['path'] for c in clips]
    if len(set(names)) != len(names): sys.exit('refused: a clip twice in the capture')
    motion = os.path.join(unity, 'Assets', 'SecondFace', 'Combat', 'Motion')
    refuse = []; plans = []
    for c in clips:
        fbx = os.path.join(unity, c['path']); js = fbx[:-4] + '.json'
        if not c['path'].startswith('Assets/SecondFace/Combat/Motion/') or not os.path.isfile(fbx): refuse.append(f'{c["path"]}: not a fight clip of the tree'); continue
        if sha256(fbx) != c['fbx_sha256'] or sha256(fbx + '.meta') != c['meta_sha256']: refuse.append(f'{c["path"]}: captured from other bytes than the tree\'s (.fbx or .meta)'); continue
        if not os.path.isfile(js): refuse.append(f'{c["path"]}: no sidecar'); continue
        try:
            text = open(js, encoding='utf-8', newline='').read(); blk = block(c, source_of(c, CAP.get('unity', '?'))); new = place(text, blk)
        except ValueError as ex:
            refuse.append(f'{c["path"]}: {ex}'); continue
        plans.append((c, js, text, new, blk))
    covered = {os.path.normcase(p[1]) for p in plans}
    for f in sorted(os.listdir(motion)):
        if f.endswith('.json') and os.path.normcase(os.path.join(motion, f)) not in covered:
            if KEY in json.load(open(os.path.join(motion, f), encoding='utf-8')): refuse.append(f'{f}: a block the capture does not cover (a stale block)')
    if refuse:
        print('refused, nothing written:'); [print('  ' + r) for r in refuse]; return 2
    changed = [p for p in plans if p[3] != p[2]]
    rows = []
    for c, js, text, new, blk in plans:
        old = json.loads(text).get(KEY)
        if old is None: rows.append(f'{c["name"]}\tnew\t{c["n"]}\t\t\t\t\t'); continue
        same_n = len(old['tn']) == len(blk['tn'])
        dL = max(abs(x - y) for x, y in zip(old['wL'], blk['wL'])) if same_n else float('nan')
        dR = max(abs(x - y) for x, y in zip(old['wR'], blk['wR'])) if same_n else float('nan')
        dW = max(abs(x - y) for x, y in zip(old['w'], blk['w'])) if same_n else float('nan')
        rows.append(f'{c["name"]}\t{"same" if new == text else "changed"}\t{len(old["tn"])}->{len(blk["tn"])}\t{old["humanScale_own"]!r}->{blk["humanScale_own"]!r}\t'
                    f'{dL:.7f}\t{dR:.7f}\t{dW:.6f}\t{100 * blk["humanScale_own"] * max(dL, dR):.4f}')
    if a.report:
        with open(a.report + '.tmp', 'w', encoding='utf-8') as fo:
            fo.write(f'# stance_sidecar.py on {cap_path} (sha256 {sha256(cap_path)}); {len(plans)} clips, {len(changed)} changed\n')
            fo.write('clip\tblock\tkeys old->new\thumanScale old->new\tmax|dwL|\tmax|dwR|\tmax|dw|\tmax goal move cm (x own humanScale)\n')
            fo.write('\n'.join(rows) + '\n')
        os.replace(a.report + '.tmp', a.report)
    if a.check:
        print(f'check: {len(plans)} clips, {len(changed)} would change'); return 1 if changed else 0
    for c, js, text, new, blk in changed:
        with open(js + '.tmp', 'w', encoding='utf-8', newline='') as f: f.write(new)
        os.replace(js + '.tmp', js)
    print(f'stance_sidecar: {len(plans)} clips from {cap_path} (sha256 {sha256(cap_path)[:16]}); {len(changed)} sidecars written, {len(plans) - len(changed)} unchanged')
    return 0


if __name__ == '__main__':
    sys.exit(main())
