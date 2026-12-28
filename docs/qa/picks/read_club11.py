"""read_club11.py <folder with the four parts>: club pick 11's rules 1 to 4, EU6 and E each against K. Written 2026-12-28, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; ARMS=('K','E','EU6'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club11_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club11_[1-4][ab]_(K|EU6|E)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club11_[1-4]_frames.csv',recursive=True))):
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
HOLDS=('ready','after_throw','throw_more','cover','cover_up'); hold=lambda k: k[1].split(':')[1] in HOLDS
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),collections.Counter((k[1][7:],k[2]) for k,r in cells[a].items() if bad(r)).most_common(8))
at=sum(bad(r) for k,r in cells['K'].items() if k[2]=='C1' and hold(k))
if at<14: sys.exit(f"K has only {at} contacts in the holds: not the tree this was written for: no reading")
out={a:{p:max(num((a,p),'out_cm')) for p in P} for a in ARMS}; far={a:{p:max(100*x for x in num((a,p),'off_error')) for p in P} for a in ARMS}
def steps(a,p,states):   # steps of either upper arm over 15 and over 20 degrees from one frame to the next, and how often a plane goes 10 degrees or more one way and back within a quarter of a second
    n=collections.Counter(); last=None; go={'plane':(0,-9.),'mplane':(0,-9.)}
    for r in fr[a,p]:
        if r['state'][7:].replace(':club2','') not in states: last=None; continue
        v={}
        for arm,s,e in (('plane','sh_','el_'),('mplane','msh_','mel_')):
            q=[float(r[e+c])-float(r[s+c]) for c in 'xyz']; m=math.sqrt(sum(x*x for x in q)) or 1.; v[arm]=[x/m for x in q]
        t=float(r['t']); pl={k:float(r[k] or 0) for k in v}
        if last and int(r['frame'])-last[0]==1 and r['state']==last[1]:
            for k in v:
                d=math.degrees(math.acos(max(-1.,min(1.,sum(x*y for x,y in zip(v[k],last[2][k])))))); n[15]+=d>15; n[20]+=d>20
                by=pl[k]-last[3][k]
                if abs(by)>=10:
                    if go[k][0]*by<0 and t-go[k][1]<=.25: n['fro']+=1
                    go[k]=(by,t)
        else: go={'plane':(0,-9.),'mplane':(0,-9.)}
        last=(int(r['frame']),r['state'],v,pl)
    return n
CR=('cover','cover_up'); EV=('ready','after_throw','throw_more','cover','cover_up','strike2','dodge_block')
LOW={a:sum((steps(a,p,CR) for p in P),collections.Counter()) for a in ARMS}; ALL={a:sum((steps(a,p,EV) for p in P),collections.Counter()) for a in ARMS}
if LOW['K']['fro']<60 or LOW['K'][20]<30: sys.exit(f"K flickers only so much: {dict(LOW['K'])}: not the tree this was written for: no reading")
held={}
for a in ('EU6','E'):
    print(f'--- {a} against K'); ok={}
    rule(1,LOW[a]['fro']<=LOW['K']['fro']/4 and LOW[a][20]<=LOW['K'][20]/4 and all(ALL[a][l]<=ALL['K'][l] for l in (15,20)),'into the crouch, in it and out of it',dict(LOW[a]),'where K has',dict(LOW['K']),'; in all the club\'s states',dict(ALL[a]),'where K has',dict(ALL['K']))
    cc,oc,co,oo=change('K',a); inh=[k for k in cc if hold(k)]
    rule(2,len(oc)<=2 and (a=='E' or len(inh)>=12),f'of {at} contacts in the holds {a} closes',len(inh),collections.Counter(k[1][7:] for k in inh).most_common(),'; elsewhere',len(cc)-len(inh),'; opens',len(oc),oc)
    rule(3,len(oo)<=2 and not any(k[2] in('WG1','WG2') for k in oo),'others open',oo,'close',len(co))
    fast=max(abs(float(y['out_cm'])-float(x['out_cm']))/(float(y['t'])-float(x['t'])) for p in P for x,y in zip(fr[a,p],fr[a,p][1:]) if 1e-6<float(y['t'])-float(x['t'])<.1 and x['state']==y['state'])
    off=[(p,round(far[a][p],1),round(far['K'][p],1)) for p in P if far[a][p]>max(2.,far['K'][p])]
    print('   the club stands out on',sum(v>.05 for v in out[a].values()),sorted(((round(v,1),p) for p,v in out[a].items() if v>.05),reverse=True))
    rule(4,max(out[a].values())<=(6.05 if a=='EU6' else 0) and fast<=10.5 and not off and max(out['K'].values())==0,f"furthest out {max(out[a].values()):.1f} cm, fastest {fast:.1f} cm/s; off hand off its grip",off)
    held[a]=all(ok[k] for k in (1,2,3,4)); print(f'{a}: RULES 1 TO 4','HOLD' if held[a] else 'FAIL: IT IS OUT')
print('GOES IN (if its pictures held):','EU6' if held['EU6'] else 'E' if held['E'] else 'NEITHER')
