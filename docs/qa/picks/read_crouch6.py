"""python3 -I read_crouch6.py <folder of runs>: crouch pick 6 read by docs/qa/picks/crouch6.txt (R against A, over all 79)"""
import json,glob,sys,csv,collections
D=sys.argv[1]; T={'A':{},'R':{}}; parts=collections.Counter(); H={'A':[0,0,0],'R':[0,0,0]}
for f in sorted(glob.glob(D+'/crouch6_*/**/motion_gate_crouch6_*_[AR].json',recursive=True)):
    arm=f[-6]; t=json.load(open(f)); parts[arm]+=1
    for r in t: T[arm][r['person'],r['state'],r['measure']]=r
for f in glob.glob(D+'/crouch6_*/**/crouch6_*_count.csv',recursive=True):
    for r in csv.DictReader(open(f)): h=H[r['arm']]; h[0]+=int(r['frames']); h[1]+=int(r['none_clear']); h[2]+=int(r['hops15'])
A,R=T['A'],T['R']; who={k[0] for k in A}
print('parts',dict(parts),'people',len(who),'' if len(who)==79 and set(A)==set(R) else 'NOT A VERDICT: people or cells missing')
arm=lambda s:not s.endswith(':unarmed')
cl=[k for k in A if k in R and not A[k]['pass'] and R[k]['pass']]; op=[k for k in A if k in R and A[k]['pass'] and not R[k]['pass']]
print('bare-handed (decide nothing): closed',[k for k in cl if not arm(k[1])],'opened',[k for k in op if not arm(k[1])])
cl=[k for k in cl if arm(k[1])]; op=[k for k in op if arm(k[1])]
fail=[k for k in R if k[1]=='combat:crouch:rifle' and k[2]=='C1' and not R[k]['pass']]; failA=[k[0] for k in A if k[1]=='combat:crouch:rifle' and k[2]=='C1' and not A[k]['pass']]
c=collections.Counter((k[2],k[1]) for k in op); bad=[k for k in op if k[1].startswith('combat:crouch') or k[1]=='combat:ready:rifle']
print('failing in A',failA,'in R',[k[0] for k in fail])
print('1.','holds' if not fail else 'FAILS')
print('2. closed',len(cl),'opened',len(op),dict(c),'in the ready or a crouch',bad,'holds' if cl and len(cl)>=5*len(op) and all(v<=1 for v in c.values()) and not bad else 'FAILS')
r=[100*H[a][2]/max(1,H[a][0]) for a in 'AR']; print(f'3. hops {r[1]:.3f} % against {r[0]:.3f} %; none clear',H,'holds' if r[1]<=1.1*r[0] else 'FAILS')
print('closed',cl); print('opened',op)
