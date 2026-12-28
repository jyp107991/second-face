"""read_feet18.py <folder with the three parts>: feet pick 18's rules 1 to 3. Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,collections,statistics as st
D=sys.argv[1]; cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_upkeeps_[123]_[AE].json',recursive=True))):
    for r in json.load(open(f)):
        if 'measure' in r: cells[f[-6]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/upkeeps_[123]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'],r['state']].append(r)
who={a:{k[0] for k in cells[a]} for a in 'AE'}
if len(who['A'])!=25 or who['A']!=who['E'] or len({k[1] for k in fr if k[0]=='E'})!=25: sys.exit(f"not whole: {len(who['A'])}, {len(who['E'])} women, frames of {len({k[1] for k in fr})}: no reading")
A,S=cells['A'],cells['E']; ks=[k for k in A if k in S]; odd=len(set(A)^set(S)); bad=lambda o,k: not o[k]['pass']
print(len(ks),'cells (',odd,'in one arm only ), failing',sum(bad(A,k) for k in ks),'->',sum(bad(S,k) for k in ks))
cov=[k for k in ks if k[1].startswith('combat:cover_up:') and k[2]=='F4' and bad(A,k)]; cl=sum(not bad(S,k) for k in cov)
print('1. F4 on the way up: closes',cl,'of',len(cov),'(by weapon',dict(collections.Counter(k[1].split(':')[-1] for k in cov)),', left',dict(collections.Counter(k[1].split(':')[-1] for k in cov if bad(S,k))),')','holds' if cov and cl>=.75*len(cov) else 'FAILS')
c=[k for k in ks if bad(A,k) and not bad(S,k)]; o=[k for k in ks if bad(S,k) and not bad(A,k)]; feet=('F1','F2','F3w','F4','K1','Kb')
cf,of=([k for k in x if k[2] in feet] for x in(c,o)); per=collections.Counter(k[1:] for k in of)
print('2. feet and knees close',len(cf),'open',len(of),per.most_common(4),'holds' if len(of)*8<=len(cf) and max(per.values(),default=0)<=2 else 'FAILS')
oo=[k for k in o if k[2] not in feet]; print('3. others open',len(oo),oo[:6],'close',len(c)-len(cf),'holds' if len(oo)<=5 else 'FAILS')
def turned(rows):   # how far the right foot turned while it stood, in the second before its first step out of the way up
    i=next((i for i,x in enumerate(rows) if x['now'].endswith('_idle')),None)
    if i is None: return None
    r=[]
    for x in rows[i-1:]:
        if x['how_r']!='1': break
        r.append(float(x['head_r']))
    return max(abs((x-r[0]+180)%360-180) for x in r) if r else None
for w in('pistol','club2','rifle','melee','unarmed'): print('told: the right foot turned on the floor on the way into the ready,',w,{a:round(st.median(t),1) if t else None for a in 'AE' for t in [[x for k,v in fr.items() if k[0]==a and k[2]=='combat:cover_up:'+w for x in [turned(v)] if x is not None]]})
