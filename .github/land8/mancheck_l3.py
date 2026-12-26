"""mancheck_l3.py (KM, LAND3, 2026-12-21): the tree's content checks for sh/chain_land3.sh. Read only on the repo; no Unity.
usage:
  python3 -I -B mancheck_l3.py record <repo root> <out file>
      every regular file under <root>/unity/Assets, '<sha256>  unity/Assets/...', in byte order of the path: K2's K0 manifest format
      (k2step.sh l.159 and l.165: find unity/Assets -type f | LC_ALL=C sort, then sha256 of each), written atomically
  python3 -I -B mancheck_l3.py compare <have> <want> [--apart <prefix>]
      the two manifests equal, path for path and sha for sha; with --apart, the paths under <prefix> (Materials/Library: a launch
      rewrites them, rest66.sh l.33-34 puts them back from HEAD) are compared and reported but do not fail
      last line 'MANCHECK OK: ...' (exit 0) or 'MANCHECK FAIL: ...' (exit 1)
  python3 -I -B mancheck_l3.py steps <repo root>
      every clip of tools/unity/motion/root_motion_steps.json: its fbx_sha256 = the sha256 of its .fbx in the tree
      (unity/Assets/SecondFace/Combat/Motion/<clip>.fbx, else .../Motion/<clip>.fbx; neither or both is a FAIL)
      last line 'STEPS L3 OK: ...' or 'STEPS L3 FAIL: ...'
  python3 -I -B mancheck_l3.py tree <repo root> <EXPECT_L3.sha256> <expect_out.txt>
      the final tree: unity/Assets = EXPECT_L3 exactly (Materials/Library included); outside unity/Assets, every path git names as
      changed or untracked against HEAD (git status --porcelain -uall) or changed against d6c (git diff --name-only fbc4cacf) is
      either in <expect_out.txt> ('<sha256>  <path>') with that sha256, or d6c's (git's blob id = fbc4cacf's; absent if d6c has none);
      and every <expect_out.txt> path holds its sha256. last line 'TREE L3 OK: ...' or 'TREE L3 FAIL: ...'"""
import hashlib, json, os, stat, subprocess, sys

D6C = 'fbc4cacf'


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
    return h.hexdigest()


def record(root):
    rows = []
    for d, dirs, files in os.walk(os.path.join(root, 'unity', 'Assets')):
        for n in files:
            p = os.path.join(d, n)
            if stat.S_ISREG(os.lstat(p).st_mode): rows.append(os.path.relpath(p, root))
    rows.sort(key=lambda s: s.encode())
    return [(sha(os.path.join(root, r)), r) for r in rows]


def read(p):
    m = {}
    for line in open(p, encoding='utf-8'):
        line = line.rstrip('\n')
        if not line: continue
        s, r = line.split('  ', 1); m[r] = s
    return m


def compare(have, want, apart):
    a, b = read(have), read(want)
    diff = sorted(r for r in set(a) | set(b) if a.get(r) != b.get(r))
    inap = [r for r in diff if apart and r.startswith(apart)]; out = [r for r in diff if r not in inap]
    for r in out[:20]: print(f"  {'missing' if r not in a else 'extra' if r not in b else 'differs'}: {r}")
    tail = f'; under {apart}: {len(inap)} differ (compared apart, reported)' if apart else ''
    if out:
        print(f"MANCHECK FAIL: {len(out)} paths differ ({sum(1 for r in out if r not in a)} missing, {sum(1 for r in out if r not in b)} extra, "
              f"{sum(1 for r in out if r in a and r in b)} other bytes): {', '.join(out[:3])}{tail}"); return 1
    print(f'MANCHECK OK: {len(a)} files = {os.path.basename(want)}, path for path{tail}'); return 0


def steps(root):
    j = json.load(open(os.path.join(root, 'tools/unity/motion/root_motion_steps.json')))
    clips = j['clips']; bad = []
    for c, row in clips.items():
        ps = [p for p in (f'{root}/unity/Assets/SecondFace/Combat/Motion/{c}.fbx', f'{root}/unity/Assets/SecondFace/Motion/{c}.fbx') if os.path.isfile(p)]
        if len(ps) != 1: bad.append(f'{c}: {len(ps)} .fbx in the tree')
        elif sha(ps[0]) != row.get('fbx_sha256'): bad.append(f'{c}: fbx_sha256 {str(row.get("fbx_sha256"))[:12]} is not the tree\'s {sha(ps[0])[:12]}')
    for b in bad[:20]: print('  ' + b)
    if bad: print(f'STEPS L3 FAIL: {len(bad)} of {len(clips)} rows: {bad[0]}'); return 1
    print(f"STEPS L3 OK: {len(clips)} rows of root_motion_steps.json, each fbx_sha256 = the tree's .fbx"); return 0


def git(root, *a): return subprocess.run(['git', '-C', root, *a], capture_output=True, text=True, check=True).stdout


def tree(root, exp1, expout):
    bad = []
    a = dict((r, s) for s, r in record(root)); b = read(exp1)
    d = sorted(r for r in set(a) | set(b) if a.get(r) != b.get(r))
    if d: bad.append(f'unity/Assets: {len(d)} paths not EXPECT_L3 ({", ".join(d[:3])})')
    want = read(expout)
    for r, s in want.items():
        p = os.path.join(root, r)
        if not os.path.isfile(p) or sha(p) != s: bad.append(f'{r}: not {s[:16]}')
    paths = set()
    for line in git(root, 'status', '--porcelain', '-uall').splitlines():
        r = line[3:]
        if ' -> ' in r: bad.append(f'a rename in git status: {r}'); continue
        paths.add(r.strip('"'))
    paths |= set(git(root, 'diff', '--name-only', D6C).splitlines())
    n = 0
    for r in sorted(paths):
        if r.startswith('unity/Assets/') or r in want: continue
        n += 1; p = os.path.join(root, r)
        blob = subprocess.run(['git', '-C', root, 'rev-parse', '-q', '--verify', f'{D6C}:{r}'], capture_output=True, text=True).stdout.strip()
        have = git(root, 'hash-object', r).strip() if os.path.isfile(p) else ''
        if have != blob: bad.append(f'{r}: neither listed nor d6c\'s ({"absent" if not have else have[:12]} vs d6c {blob[:12] or "none"})')
    for x in bad[:20]: print('  ' + x)
    if bad: print(f'TREE L3 FAIL: {len(bad)}: ' + '; '.join(bad[:4])); return 1
    print(f'TREE L3 OK: unity/Assets = EXPECT_L3 ({len(a)} files, Materials/Library included); the {len(want)} listed paths outside it hold '
          f'their sha256; the other {n} paths git names outside unity/Assets are d6c\'s'); return 0


def main():
    a = sys.argv[1:]
    try:
        if a[:1] == ['record'] and len(a) == 3:
            rows = record(a[1]); tmp = a[2] + '.tmp'
            with open(tmp, 'w') as f: f.writelines(f'{s}  {r}\n' for s, r in rows)
            os.replace(tmp, a[2]); print(f'RECORD {len(rows)} files -> {a[2]}'); return 0
        if a[:1] == ['compare'] and len(a) in (3, 5): return compare(a[1], a[2], a[4] if len(a) == 5 and a[3] == '--apart' else None)
        if a[:1] == ['steps'] and len(a) == 2: return steps(a[1])
        if a[:1] == ['tree'] and len(a) == 4: return tree(a[1], a[2], a[3])
    except (OSError, ValueError, KeyError, subprocess.CalledProcessError) as e:
        print(f'MANCHECK FAIL: unreadable input: {e}'); return 1
    print(__doc__); return 2


if __name__ == '__main__': sys.exit(main())
