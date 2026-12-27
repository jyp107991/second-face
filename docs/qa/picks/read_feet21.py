"""read_feet21.py <folder with FeetNineteen1 to 3's results> <folder with FeetTwenty1 to 3's>: feet pick 21's rules 1 to 5 (feet21.txt). Written 2026-12-27, before any count of either was opened."""
import sys,glob,csv,json,collections,subprocess,os,statistics as st
def cells(folder,stem):
    D=collections.defaultdict(dict)
    for f in sorted(set(glob.glob(folder+f'/**/motion_gate_{stem}_[123]_*.json',recursive=True))):
        arm=f.split('/')[-1][:-5].split('_')[-1]
        if arm not in('EM','EML','EMLU'): continue
        for r in json.load(open(f)):
            if 'measure' in r: D[arm][r['person'],r['state'],r['measure']]=r
    return D
def frames(folder,stem,arm):
    fr=collections.defaultdict(list)
    for f in sorted(set(glob.glob(folder+f'/**/{stem}_[123]_frames.csv',recursive=True))):
        for r in csv.DictReader(open(f)):
            if r['arm']==arm and r['state'].startswith('combat:cover:'): fr[r['person'],r['state']].append(r)
    return fr
N,T=cells(sys.argv[1],'feet19'),cells(sys.argv[2],'feet20'); need=[(N,'EM'),(N,'EML'),(T,'EML'),(T,'EMLU')]
if any(len({k[0] for k in d[a]})!=25 for d,a in need): sys.exit('not whole: '+str([len({k[0] for k in d[a]}) for d,a in need])+' women: no reading')
bad=lambda r: not r['pass']; fall=lambda k: k[1].startswith('combat:rise'); feet=('F1','F2','F3w','F4','K1','Kb')
# the arm both launches hold must be the same in both, else nothing is compared across them
x,y=N['EML'],T['EML']; differ=[k for k in set(x)|set(y) if not fall(k) and (k not in x or k not in y or bad(x[k])!=bad(y[k]))]
print('EML in the two launches:',len(x),'and',len(y),'cells, passing in one and failing in the other (the falls aside)',len(differ))
if differ: sys.exit(f'NOT READ: {sorted(differ)[:5]}: EM and EMLU have to be measured in one launch')
A,S=N['EM'],T['EMLU']; ks=[k for k in A if k in S]; print(len(ks),'cells in both arms, failing',sum(bad(A[k]) for k in ks),'->',sum(bad(S[k]) for k in ks))
cov=[k for k in ks if k[1].startswith('combat:cover:') and k[2]=='F3w']; mid={w:tuple(round(st.median(o[k]['p2'] for k in cov if k[1]==w),1) for o in(A,S)) for w in sorted({k[1] for k in cov})}
f=[sum(bad(o[k]) for k in cov) for o in(A,S)]; print('1. F3w in cover fails',f[0],'->',f[1],'middle',mid,'HOLDS' if cov and f[1]==0 and all(b>=a-.5 for a,b in mid.values()) else 'FAILS')
def extra(rows):   # (the way down with four weapons: the long gun's is recorded as combat:crouch:rifle and has no frames) whether a foot goes up again within two seconds of both having landed (read_feet19.py's)
    t=[float(r['t']) for r in rows]; up=[r['how_l'] in '23' or r['how_r'] in '23' for r in rows]; ev=[i for i in range(1,len(up)) if up[i]!=up[i-1]]; land=[i for i in ev if not up[i] and t[i]-t[0]<=.7]
    return bool(land) and any(up[i] and 0<t[i]-t[land[-1]]<=2. for i in ev)
fa,fs=frames(sys.argv[1],'feet19','EM'),frames(sys.argv[2],'feet20','EMLU'); ea,es=({k for k,v in q.items() if extra(v)} for q in(fa,fs))
print('2. extra step in',len(ea),'of',len(fa),'ways into cover ->',len(es),'of',len(fs),'; gone',len(ea-es),'new',len(es-ea),'HOLDS' if ea and len(fa)==len(fs)==100 and len(ea-es)>=.75*len(ea) and len(es)<=.25*len(ea) else 'FAILS')
c=[k for k in ks if bad(A[k]) and not bad(S[k])]; o=[k for k in ks if bad(S[k]) and not bad(A[k])]; cf,of=([k for k in q if k[2] in feet] for q in(c,o)); per=collections.Counter(k[1:] for k in of)
print('3. feet and knees close',len(cf),'open',len(of),per.most_common(4),'HOLDS' if len(of)<=len(cf) and max(per.values(),default=0)<=2 else 'FAILS')
oo=[k for k in o if k[2] not in feet and not fall(k)]; print('4. others open',len(oo),oo[:6],'close',len([k for k in c if k[2] not in feet and not fall(k)]),'; in the falls open',sum(map(fall,o)),'close',sum(map(fall,c)),'HOLDS' if len(oo)<=5 else 'FAILS')
r=subprocess.run([sys.executable,'-I',os.path.join(os.path.dirname(os.path.abspath(__file__)),'read_feet20.py'),sys.argv[2]],capture_output=True,text=True)
print('5. (one push, as read_feet20.py reads it)',*[l for l in (r.stdout+r.stderr).splitlines() if l.startswith(('   ','1.','NOT'))],sep='\n')
