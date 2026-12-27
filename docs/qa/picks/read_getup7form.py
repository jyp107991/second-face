"""read_getup7form.py <folder with GetUpStands1, 2 and StandsGate>: get-up pick 7's four rules. Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,collections,math
D=sys.argv[1]; F=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/getup7form_[12]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): F[r['arm'],r['person'],r['state']].append(r)
arms={a:{k[1:] for k in F if k[0]==a} for a in('A','AS')}
C={}; G={}
for a in('A','AS'):
    C[a]={}; G[a]={}
    for f in glob.glob(D+f'/**/motion_gate_getup7form_[12]_{a}.json',recursive=True):
        for r in json.load(open(f)):
            if 'measure' in r: C[a][r['person'],r['state'],r['measure']]=r
    for f in glob.glob(D+f'/**/motion_gate_stands_1_{a}.json',recursive=True):
        for r in json.load(open(f)):
            if 'measure' in r: G[a][r['person'],r['state'],r['measure']]=r
if any(len(arms[a])!=160 for a in arms) or len({k[0] for k in arms['AS']})!=20 or len({k[0] for k in G['AS']})!=10 or set(G['A'])!=set(G['AS']):
    sys.exit(f"not whole: falls {[len(arms[a]) for a in arms]}, people of the gate {[len({k[0] for k in G[a]}) for a in G]}: no reading")
P=lambda r,s,j:[float(r[f'{s}_{j}_{c}'])/1000 for c in 'xyz']
def moved(a,b): return math.dist(a,b)
first=collections.Counter(); drawn=collections.Counter(); worst=collections.defaultdict(float); vmax=collections.defaultdict(float)
for (a,who,st),v in F.items():
    f=d=False
    for p,q in zip(v,v[1:]):
        if q['blending']=='1' or p['blending']=='1': continue
        dt=float(q['t'])-float(p['t'])
        if dt<=0: continue
        for s in('Left','Right'):
            for j in('LowerLeg','Foot'):
                n=s+j; u=s+'UpperLeg'
                # (what the first two rules do to the joint, seen from its own hip joint: the whole body's turn moves both)
                c=[[(P(r,1,n)[i]-P(r,1,u)[i])-(P(r,0,n)[i]-P(r,0,u)[i]) for i in range(3)] for r in(p,q)]; m=moved(*c); worst[a]=max(worst[a],m); f|=m>.05
            w=moved(P(p,5,s+'LowerLeg'),P(q,5,s+'LowerLeg'))/dt; vmax[a]=max(vmax[a],w); d|=w>9
    first[a]+=f; drawn[a]+=d
ok=lambda x:'holds' if x else 'FAILS'
print('1. falls in which the first rules move a leg by over 5 cm in a frame: A',first['A'],'AS',first['AS'],'; the most, cm: A %.1f AS %.1f'%(100*worst['A'],100*worst['AS']),ok(first['AS']==0))
print('2. falls with a knee over 9 m/s after the going over: A',drawn['A'],'AS',drawn['AS'],'; the fastest: A %.1f AS %.1f'%(vmax['A'],vmax['AS']),ok(drawn['AS']==0))
c={a:sorted(k[:2] for k,r in C[a].items() if k[2]=='C1' and 'rise' in k[1] and not r['pass']) for a in C}
print('3. falls failing C1: A',len(c['A']),'AS',len(c['AS']),ok(len(c['AS'])<=len(c['A'])))
o=[k for k in G['A'] if G['A'][k]['pass'] and not G['AS'][k]['pass'] and 'combat:rise' not in k[1]]; z=[k for k in G['A'] if not G['A'][k]['pass'] and G['AS'][k]['pass']]
print('4. the gate on the ten: open outside the rise',len(o),o[:4],'close',len(z),z[:4],ok(len(o)<=2 and not any(k[2] in('F1','F2','F3w','F4') for k in o)),'; cells whose figure moved outside the rise:',sum(1 for k in G['A'] if 'combat:rise' not in k[1] and abs((G['A'][k].get('p98') or 0)-(G['AS'][k].get('p98') or 0))>1e-4),'of',len(G['A']))
