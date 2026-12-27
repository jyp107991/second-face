"""read_feet22.py <folder with the three parts>: feet pick 22's rules 1 to 5 (EM for A and EMLS for S). Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,collections,statistics as st
D=sys.argv[1]; cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_feet22_[123]_EM*.json',recursive=True))):
    arm={'EM':'A','EMLS':'S'}.get(f.split('/')[-1][:-5].split('_')[-1])
    if arm is None: continue
    for r in json.load(open(f)):
        if 'measure' in r: cells[arm][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/feet22_[123]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[{'EM':'A','EMLS':'S'}[r['arm']],r['person'],r['state']].append(r)
who={a:{k[0] for k in cells[a]} for a in 'AS'}
if len(who['A'])!=25 or who['A']!=who['S'] or len({k[1] for k in fr if k[0]=='S'})!=25: sys.exit(f"not whole: {len(who['A'])}, {len(who['S'])} women, frames of {len({k[1] for k in fr})}: no reading")
A,S=cells['A'],cells['S']; ks=[k for k in A if k in S]; odd=len(set(A)^set(S)); bad=lambda o,k: not o[k]['pass']
print(len(ks),'cells (',odd,'in one arm only ), failing',sum(bad(A,k) for k in ks),'->',sum(bad(S,k) for k in ks))
cov=[k for k in ks if k[1].startswith('combat:cover:') and k[2]=='F3w']; w=sorted({k[1] for k in cov}); mid={x:tuple(round(st.median(o[k]['p2'] for k in cov if k[1]==x),1) for o in(A,S)) for x in w}
f=[sum(bad(o,k) for k in cov) for o in(A,S)]; print('1. F3w in cover fails',f[0],'->',f[1],'middle',mid,'holds' if cov and f[1]==0 and all(b>=a-.5 for a,b in mid.values()) else 'FAILS')
def extra(rows):   # whether a foot goes up again within two seconds of both having landed
    t=[float(r['t']) for r in rows]; up=[r['how_l'] in '23' or r['how_r'] in '23' for r in rows]; last=None; seen=0
    ev=[i for i in range(1,len(up)) if up[i]!=up[i-1]]
    # (the way in: the right foot and then the left, landed by 0.7 s; anything that lifts after that and within two seconds of it)
    land=[i for i in ev if not up[i] and t[i]-t[0]<=.7]
    if not land: return None
    return any(up[i] and 0<t[i]-t[land[-1]]<=2. for i in ev)
e={a:{k[1:] for k,v in fr.items() if k[0]==a and k[2].startswith('combat:cover:') and extra(v)} for a in 'AS'}; n=sum(1 for k in fr if k[0]=='A' and k[2].startswith('combat:cover:'))
print('2. extra step in',len(e['A']),'of',n,'ways into cover ->',len(e['S']),'; gone',len(e['A']-e['S']),'new',len(e['S']-e['A']),'holds' if e['A'] and len(e['A']-e['S'])>=.75*len(e['A']) and len(e['S'])<=.25*len(e['A']) else 'FAILS')
c=[k for k in ks if bad(A,k) and not bad(S,k)]; o=[k for k in ks if bad(S,k) and not bad(A,k)]; feet=('F1','F2','F3w','F4','K1','Kb')
cf,of=([k for k in x if k[2] in feet] for x in(c,o)); per=collections.Counter(k[1:] for k in of)
print('3. feet and knees close',len(cf),'open',len(of),per.most_common(4),'holds' if len(of)<=len(cf) and max(per.values(),default=0)<=2 else 'FAILS')
fall=lambda k: k[1].startswith('combat:rise'); print('told: in the falls, where the pick does nothing and no two are alike, open',sum(map(fall,o)),'close',sum(map(fall,c))); o=[k for k in o if not fall(k)]; c=[k for k in c if not fall(k)]; cf=[k for k in c if k[2] in feet]; oo=[k for k in o if k[2] not in feet]; print('4. others open',len(oo),oo[:6],'close',len(c)-len(cf),'holds' if len(oo)<=3 else 'FAILS')
def turned(rows):
    r=[x for x in rows if x['how_l']=='1']; return abs((float(r[-1]['head_l'])-float(r[0]['head_l'])+180)%360-180) if r else 0
print('told, not a rule: the left foot turned between its first and last frame down, middle',{a:round(st.median(turned(v) for k,v in fr.items() if k[0]==a and k[2].startswith('combat:cover:')),1) for a in 'AS'})
# rule 5: the way up, every way of it, each foot: how often it goes up
def ups(rows,side):
    u=[r['how_'+side] in '23' for r in rows]; return sum(u[i] and not u[i-1] for i in range(1,len(u)))+(1 if u and u[0] else 0)
way={a:{(k[1],k[2],s):ups(sorted(v,key=lambda r:float(r['t'])),s) for k,v in fr.items() if k[0]==a and k[2].startswith('combat:cover_up') for s in 'lr'} for a in 'AS'}
more=[(k,way['A'][k],way['S'][k]) for k in way['A'] if way['S'].get(k,99)>way['A'][k]]
print('5. feet on the way up',len(way['A']),'and',len(way['S']),'; go up',dict(sorted(collections.Counter(way['A'].values()).items())),'->',dict(sorted(collections.Counter(way['S'].values()).items())),'; oftener than without',len(more),more[:4],'HOLDS' if len(way['A'])==len(way['S'])==250 and len(more)<=5 else 'FAILS')
