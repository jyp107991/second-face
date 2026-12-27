"""read_lower6.py <folders,> <lower pick 5's folders,> <lower pick 4's folders,>: lower pick 6's rules 1 to 8 (lower6.txt). Written 2026-12-27, before any run of the trial.
frames: $RUNS/<folder>/**/lower<n>_<part>_frames.csv; cells: motion_gate_lower<n>_<part>_<arm>.json"""
import sys,glob,csv,json,re,os,collections
D=os.environ.get('RUNS','runs')+'/'; new,five,four=(a.split(',') for a in sys.argv[1:4])
def frames(folders,n,arm):
    fr=collections.defaultdict(list)
    for d in folders:
        for f in sorted(set(glob.glob(D+d+f'/**/lower{n}_*frames.csv',recursive=True))):
            for x in csv.DictReader(open(f)):
                if x['arm']==arm: fr[x['person']].append((float(x['t']),x['state'],float(x['step_l']),float(x['step_r']),float(x['off_cm']),float(x['gun_pitch'])))
    return {p:sorted(set(v)) for p,v in fr.items()}
def cells(folders,n,arm):
    c={}
    for d in folders:
        for f in glob.glob(D+d+f'/**/motion_gate_lower{n}_*_{arm}.json',recursive=True):
            for r in json.load(open(f)):
                if 'measure' in r: c[r['person'],r['state'],r['measure']]=r
    return c
fA,fE,fF=frames(five,5,'Ar'),frames(five,5,'Er'),frames(new,6,'Er'); cA,cE,cF=cells(five,5,'Ar'),cells(five,5,'E'),cells(new,6,'Er'); FM,K,KM=cells(new,6,'EM'),cells(four,4,'K'),cells(four,4,'KM')
n={k:len({x[0] for x in c}) for k,c in dict(Ar=cA,E=cE,Fr=cF,FM=FM,K=K,KM=KM).items()}; print('people',n,'frames',len(fA),len(fE),len(fF),'cells',len(cA),len(cF),len(FM),len(KM))
if set(n.values())!={79} or not len(fA)==len(fE)==len(fF)==79 or set(cA)!=set(cF) or set(FM)!=set(KM) or set(FM)!=set(cE) or set(FM)!=set(K): sys.exit('not whole: no reading')
def runs(rows):   # every aim, lowering and first second of the ready after it, in order
    out=[]; cur=[]
    for r in rows:
        if cur and (r[0]-cur[-1][0]>.1 or (r[1]!='rifle_idle' and cur[-1][1]=='rifle_idle')): out.append(cur); cur=[]
        cur.append(r)
    out.append(cur); return [c for c in out if any(x[1]=='rifle_lower' for x in c)]
def low(fr):
    big=ten=n=0; worst=(0,''); dip=[]; off=[]
    for p in sorted(fr):
        for c in runs(fr[p]):
            lo=[x for x in c if x[1]=='rifle_lower']; re_=[x for x in c if x[1]=='rifle_idle' and x[0]>lo[-1][0]]; am=[x for x in c if x[1]=='rifle_aim' and x[0]<lo[0][0]]
            if not re_: continue
            n+=1
            for x in lo+[x for x in re_ if x[0]<=lo[-1][0]+.5]: s=max(x[2],x[3]); big+=s>15; ten+=s>10; worst=max(worst,(s,p))
            dip.append((round(min(x[5] for x in lo+re_)-re_[-1][5],1),p)); lim=max(2.,max((x[4] for x in am if x[0]>=lo[0][0]-.5),default=2.)); off.append((round(max(x[4] for x in lo)-lim,2),p))
    return n,big,ten,worst,min(dip),max(off)
a,f=low(fA),low(fF); print('lowerings, frames over 15, over 10, the most, the furthest dip, the off hand past its limit\n  Ar',a,'\n  Fr',f); say=lambda b:'HOLDS' if b else 'FAILS'
print('1.',say(f[0]>=79 and f[1]==0 and f[2]<=.1*a[2]),'\n2.',say(f[4][0]>=-3),'\n3.',say(f[5][0]<=0))
bad=lambda r:not r['pass']; fall=lambda k:k[1].startswith('combat:rise'); gun=lambda k:':rifle' in k[1]
def cmp(X,Y): ks=[k for k in X if not fall(k)]; return [k for k in ks if bad(X[k]) and not bad(Y[k])],[k for k in ks if bad(Y[k]) and not bad(X[k])]
def most(o): return max(collections.Counter(s for _,s in {(k[0],k[1]) for k in o}).values(),default=0)
c,o=cmp(cA,cF); lw=[k for k in cA if bad(cA[k]) and k[1]=='combat:lower:rifle' and k[2]=='C1']; lc=[k for k in c if k in lw]; print('4. close',len(c),'open',len(o),"; the lowering's clipping",len(lc),'of',len(lw),say(lw and 2*len(lc)>=len(lw) and most(o)<=2 and len(o)<=5),o[:5])
d=0.; m=0
for p in fF:
    x,y=fE.get(p,[]),fF[p]; m+=len(x)!=len(y); d=max([d]+[max(abs(u[2]-v[2]),abs(u[3]-v[3])) for u,v in zip(x,y)])
print('5. an upper arm\'s step differs from E\'s by at most',round(d,3),'degrees,',m,'people with another number of frames:',"E's pictures are F's: HOLDS" if d<=1 and m==0 else 'THE PICTURES ARE TAKEN AGAIN')
aim={k:[max(x[2],x[3]) for v in fr.values() for x in v if x[1]=='rifle_aim'] for k,fr in(('Ar',fA),('Fr',fF))}; b={k:(sum(s>15 for s in v),sum(s>10 for s in v),len(v)) for k,v in aim.items()}; print('6. over 15, over 10, of',b,'the most',max(aim['Fr']),say(b['Fr'][0]==0 and b['Fr'][1]<=.1*b['Ar'][1]))
def whole(X,Y,t):
    c,o=cmp(X,Y); c1c,c1o=([k for k in L if k[2]=='C1'] for L in(c,o)); ot=[k for k in o if k[2]!='C1']; print(t,sum(map(bad,X.values())),'->',sum(map(bad,Y.values())),'fail: C1 closes',len(c1c),'opens',len(c1o),'; others close',len(c)-len(c1c),'open',len(ot),'; most people opened in a state',most(o),say(len(c1c)>=len(c1o) and most(o)<=2 and len(ot)<=5),o[:8])
whole(KM,FM,'7.'); whole({k:cE[k] if gun(k) else K[k] for k in FM},FM,'8.')
u={k:EM5 for k,EM5 in cells(five,5,'EM').items()}; w={k:u[k] if gun(k) else KM[k] for k in FM}; print('for the record: cells that fail otherwise than E with a long gun and K with anything else, each with WM, have them:',[k for k in FM if not fall(k) and bad(FM[k])!=bad(w[k])][:8])
