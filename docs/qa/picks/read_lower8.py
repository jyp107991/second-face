"""read_lower8.py <folder>...: lower pick 8's five rules from motion_gate_lower8_<ten>_<A|B>.json and lower8_<ten>_<A|B>_frames.csv"""
import sys,glob,json,csv,collections,os
P={}; Fr=collections.defaultdict(list)
for d in sys.argv[1:]:
    for f in glob.glob(d+'/**/motion_gate_lower8_*_*.json',recursive=True):
        k,a=os.path.basename(f)[:-5].split('_')[-2:]
        J=json.load(open(f)); J=J if isinstance(J,list) else J.get('table') or J.get('rows')
        for r in J:
            if isinstance(r,dict) and 'measure' in r: P[a,r['person'],r['state'],r['measure']]=r
    for f in glob.glob(d+'/**/lower8_*_*_frames.csv',recursive=True):
        for r in csv.DictReader(open(f)): Fr[r['arm'],r['person'].removeprefix('gate_')].append(r)
A={k[1:]:r for k,r in P.items() if k[0]=='A'}; O={k[1:]:r for k,r in P.items() if k[0]=='B'}
who={a:{k[1] for k in P if k[0]==a} for a in 'AB'}; print('people',{a:len(w) for a,w in who.items()},'cells',len(A),len(O),'the same cells',set(A)==set(O))
bad=lambda r:not r['pass']
cl=[k for k in A if k in O and bad(A[k]) and not bad(O[k])]; op=[k for k in A if k in O and not bad(A[k]) and bad(O[k])]
S='combat:lower:rifle'; a1=[k for k in A if k[1]==S and k[2]=='C1' and bad(A[k])]
print('1. A fails',[(k[0],round(A[k]['p98'],3),round(O[k]['p98'],3)) for k in a1],'| closed',sum(k in cl for k in a1),'opened there',[k for k in op if k[1]==S and k[2]=='C1'])
r1=len(a1)>0 and 2*sum(k in cl for k in a1)>=len(a1) and not [k for k in op if k[1]==S and k[2]=='C1']
c=[k for k in cl if k[2]=='C1']; o=[k for k in op if k[2]=='C1']; x=[k for k in op if k[2]!='C1']; per=collections.Counter(k[1] for k in o)
print('2. C1 closed',len(c),'opened',[(k,round(A[k]['p98'],3),round(O[k]['p98'],3)) for k in o],'others opened',[(k,A[k]['p98'],O[k]['p98']) for k in x],'others closed',len(cl)-len(c)); r2=len(o)<=len(c) and max(per.values(),default=0)<=1 and len(x)<=2
def after(rows):
    out=[]; low=False
    for r in rows:
        if r['state']=='rifle_lower': low=True
        elif r['state'] in('rifle_raise','rifle_aim'): low=False
        if low: out.append(r)
    return out
r3=r4=r5=True; worst=[];off=[];back=[];st=[];outmost=[]
for p in sorted(who['A']|who['B']):
    a,b=after(Fr['A',p]),after(Fr['B',p])
    if not a or not b: print('no frames',p); r3=r4=r5=False; continue
    t=lambda R:max(max(float(r['step_l']),float(r['step_r'])) for r in R); worst.append((t(b),t(b)-t(a),p))
    g=lambda R:max(float(r['off_cm']) for r in R if r['state']=='rifle_lower'); off.append((g(b),g(a),p))
    end=[r for r in b if r['state']=='rifle_idle']; ea=[r for r in a if r['state']=='rifle_idle']; back.append((float(end[-1]['wayout_cm']) if end else 99,p)); st.append((abs(float(end[-1]['standoff_cm'])-float(ea[-1]['standoff_cm'])) if end and ea else 99,p))
    outmost.append((max(float(r['wayout_cm']) for r in b),p))
print('3. greatest turn',max(worst)[0::2] if worst else None,'most over A',max((w[1],w[2]) for w in worst)); r3=r3 and max(worst)[0]<=15 and max(w[1] for w in worst)<=2
o4=[(round(b,2),round(a,2),p) for b,a,p in off if b>max(2,a)]; print('4. off hand past its limit',o4,'| most',max(off)); r4=r4 and not o4
print('5. not back',[x for x in back if x[0]>0.001],'| standoff changed over 0.5',[x for x in st if x[0]>0.5]); r5=r5 and not [x for x in back if x[0]>0.001] and not [x for x in st if x[0]>0.5]
print('the way out: people with any',sum(x[0]>0 for x in outmost),'most',sorted(outmost)[-5:])
full=who['A']==who['B'] and len(who['A'])==79
print('RULES',dict(zip('12345',[r1,r2,r3,r4,r5])),'whole cast' if full else 'NOT THE WHOLE CAST: no result')
