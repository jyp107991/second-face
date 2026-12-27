"""read_club9.py <folder with the four parts>: club pick 9's rules 1 to 4 (S against K) and 6 (SG against S). Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; ARMS=('K','S','SG'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club9_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club9_[1-4][ab]_(K|S|SG)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club9_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)
for v in fr.values(): v.sort(key=lambda r:int(r['frame']))
def walk(rows):   # from one frame to the next within a state: how far the off and the main upper arm turn in the chest's frame (degrees), and whether the off arm's depth jumps to or from more than 2 cm past the margin with its elbow all but still
    t=[]; jumps=0; last=None
    for r in rows:
        v={}
        for arm,s,e in (('off','sh_','el_'),('main','msh_','mel_')):
            q=[float(r[e+c])-float(r[s+c]) for c in 'xyz']; n=math.sqrt(sum(x*x for x in q)) or 1.; v[arm]=[x/n for x in q]
        el=[float(r['el_'+c]) for c in 'xyz']; d=float(r['excess_cm']) if r.get('excess_cm') and float(r['clear'])<.5 else 0.; whole=float(r['hold'])>=.999
        if last and int(r['frame'])-last[0]==1 and r['state']==last[1]:
            for arm in v: t.append(math.degrees(math.acos(max(-1.,min(1.,sum(a*b for a,b in zip(v[arm],last[2][arm])))))))
            jumps+=abs(d-last[4])>2. and max(d,last[4])>2. and math.dist(el,last[3])<.01 and whole and last[5]
        last=(int(r['frame']),r['state'],v,el,d,whole)
    return t,jumps
W={k:walk(v) for k,v in fr.items()}
who={a:{k[0] for k in cells[a]} for a in ARMS}; seen={a:{k[1] for k in fr if k[0]==a} for a in ARMS}
if any(len(who[a])!=79 or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
P=sorted(who['K']); num=lambda k,c:[float(r[c]) for r in fr[k] if r.get(c)]
if any(not num(k,'off_error') or not num(k,'out_cm') for k in fr): sys.exit("no reading of the off hand or of the club's way out: no reading")
bad=lambda r: not r['pass']; ok={}
def rule(n,good,*say): ok[n]=bool(good); print(f'{n}.',*say,'holds' if good else 'FAILS')
def change(a,b):   # C1 closed, C1 opened, others closed, others opened
    X,Y=cells[a],cells[b]; ks=[k for k in X if k in Y]; c=[k for k in ks if bad(X[k]) and not bad(Y[k])]; o=[k for k in ks if bad(Y[k]) and not bad(X[k])]
    return [k for k in c if k[2]=='C1'],[k for k in o if k[2]=='C1'],[k for k in c if k[2]!='C1'],[k for k in o if k[2]!='C1']
HOLDS=('ready','after_throw','throw_more','cover_up'); hold=lambda k: k[1].split(':')[1] in HOLDS
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),collections.Counter((k[1][7:],k[2]) for k,r in cells[a].items() if bad(r)).most_common(8))
at=sum(bad(r) for k,r in cells['K'].items() if k[2]=='C1' and hold(k))
if at<20: sys.exit(f"K has only {at} contacts in the holds: not the tree this was written for: no reading")
cc,oc,co,oo=change('K','S'); inh=[k for k in cc if hold(k)]
rule(1,len(inh)>=12 and len(oc)<=2,f'of {at} contacts in the holds S closes',len(inh),collections.Counter(k[1][7:] for k in inh).most_common(),'; elsewhere',len(cc)-len(inh),'; opens',len(oc),oc)
rule(2,len(oo)<=2 and not any(k[2] in('WG1','WG2') for k in oo),'others open',oo,'close',len(co))
out={a:{p:max(num((a,p),'out_cm')) for p in P} for a in ARMS}; far={a:{p:max(100*x for x in num((a,p),'off_error')) for p in P} for a in ARMS}
fast=max(abs(float(b['out_cm'])-float(a['out_cm']))/(float(b['t'])-float(a['t'])) for p in P for a,b in zip(fr['S',p],fr['S',p][1:]) if 1e-6<float(b['t'])-float(a['t'])<.1 and a['state']==b['state'])
off=[(p,round(far['S'][p],1),round(far['K'][p],1)) for p in P if far['S'][p]>max(2.,far['K'][p])]
print('   the club stands out on',sum(v>.05 for v in out['S'].values()),sorted(((round(v,1),p) for p,v in out['S'].items() if v>.05),reverse=True))
rule(3,max(out['S'].values())<=6.05 and fast<=10.5 and not off and max(out['K'].values())==0,f"furthest out {max(out['S'].values()):.1f} cm, fastest {fast:.1f} cm/s; off hand off its grip",off)
n={a:{l:sum(d>l for p in P for d in W[a,p][0]) for l in (15,20)} for a in ARMS}
rule(4,n['S'][15]<=1.05*n['K'][15] and n['S'][20]<=1.05*n['K'][20],'steps of either upper arm over 15 and 20 degrees a frame',n)
cc,oc,co,oo=change('S','SG'); j={a:sum(W[a,p][1] for p in P) for a in ARMS}
rule(6,len(cc)+len(co)>=len(oc)+len(oo) and len(oo)<=2 and j['SG']<j['S'] and n['SG'][15]<=1.05*n['S'][15],'SG closes',cc+co,'opens',oc+oo,'; jumps of the depth under a still elbow',j)
s=all(ok[k] for k in (1,2,3,4)); print('S: RULES 1 TO 4','HOLD' if s else 'FAIL: S IS OUT','| G: RULE 6','HOLDS' if ok[6] else 'FAILS: G IS OUT')
