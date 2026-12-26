"""read_elbow2.py <folder holding elbow2_1 .. elbow2_4>: elbow pick 2 against its rules (elbow2.txt). Prints; decides nothing else."""
import sys, json, glob, os, re, csv, collections
D = sys.argv[1]; T = collections.defaultdict(dict); parts = set()
for f in glob.glob(os.path.join(D, 'elbow2_[1-4]', '**', 'motion_gate_elbow2_*.json'), recursive=True):
    m = re.search(r'motion_gate_elbow2_([1-4])\d+_(T|KB)\.json$', f)
    if not m: continue
    parts.add(m[1])
    for r in json.load(open(f)):
        if 'measure' in r: T[m[2]][(r['person'], r['state'], r['measure'])] = r
A, K = T['T'], T['KB']; keys = [k for k in A if k in K]
if not keys: sys.exit('NOTHING READ: no rule is judged')
woman = lambda p: re.search(r'Female|rel_F', p) is not None
print(f"parts {sorted(parts)}: {len({k[0] for k in keys})} people{'' if len({k[0] for k in keys}) == 79 else ' NOT ALL READ'}, {len(keys)} cells, failing {sum(not A[k]['pass'] for k in keys)} -> {sum(not K[k]['pass'] for k in keys)}")
cl = [k for k in keys if not A[k]['pass'] and K[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not K[k]['pass']]
print('closes', len(cl), collections.Counter((k[1][7:], k[2]) for k in cl).most_common(20))
for k in op: print('  opened', *k, round(A[k]['p98'] or 0, 2), '->', round(K[k]['p98'] or 0, 2), K[k]['why'][:80])
club = [k for k in keys if k[2] == 'C1' and k[1].endswith(':club2') and woman(k[0]) and not A[k]['pass']]; long_ = [k for k in keys if k[2] == 'C1' and k[1] in {'combat:' + s + ':rifle' for s in ('ready', 'cover_up', 'hit', 'after_throw')} and not A[k]['pass']]
c, r = sum(K[k]['pass'] for k in club), sum(K[k]['pass'] for k in long_)
print(f"1. the women's club C1 closed {c} of {len(club)}, the rifle's {r} of {len(long_)}:", 'holds' if c * 2 >= len(club) and r * 4 >= 3 * len(long_) else 'FAILS')
most = max(collections.Counter(k[1:] for k in op).values(), default=0); arm = [k for k in op if k[2] in ('A1', 'A2')]
print(f"2. {len(op)} opened for {len(cl)} closed, at most {most} people in one state and measure, {len(arm)} of A1 and A2:", 'holds' if len(op) * 8 <= len(cl) and most <= 2 and not arm else 'FAILS')
n = collections.Counter(); fast = collections.Counter(); hop = collections.Counter(); worst = collections.defaultdict(float)
for f in glob.glob(os.path.join(D, 'elbow2_[1-4]', '**', 'elbow2_*_swings.csv'), recursive=True):
    for x in csv.DictReader(open(f)): a = x['arm']; n[a] += int(x['n']); fast[a] += int(x['over1077']); hop[a] += int(x['planes15']); worst[a] = max(worst[a], float(x['plane_max']))
for a in ('T', 'KB'): print(f"   {a}: {n[a]} arm frames, {fast[a]} faster than 1077 degrees/s, the plane moved 15 degrees and more in one frame {hop[a]} times, at most {worst[a]}")
if n['KB']: print('3. fewer fast frames with KB:', 'holds' if fast['KB'] / n['KB'] < fast['T'] / max(1, n['T']) else 'FAILS')
