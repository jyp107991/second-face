"""judge.py THR.json CACHE NUMBERS.txt OUT.csv FILE... : every file against ear_rule.py. PASS / SUSPECT / NOT JUDGED, and the numbers' faults."""
import sys,os,csv,json,re; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from ear_score import *
def verdict(name,out,T):
    kind,ks=use(name); q,e=out
    if ks==['music']:
        ok=q[IX['Music']]>=.5 and q[IX['Speech']]<.3; return dict(use=kind,kinds='music',best='music',margin=round(float(q[IX['Music']])-.5,2),verdict='PASS' if ok else 'SUSPECT')
    s=scores(out); m=min(len(ks),3)-1; r=sorted(((round(total(s,k,T)-T[k]['thr'][m],2),k) for k in ks),reverse=True); told=all(T[k]['told'][m]>=TELL for k in ks)
    return dict(use=kind,kinds=' '.join(ks),best=r[0][1],margin=r[0][0],verdict='PASS' if r[0][0]>=0 else 'SUSPECT' if told else 'NOT JUDGED')
def faults(n,N,med):
    f=[]; long=n.startswith(('bed_','loop_')); mus=n.startswith(('mus_','sting_'))
    if not long and not mus and N['head_ms']>30 and not n.startswith(('spot_gust','spot_coyote')): f.append('%.0f ms before the sound'%N['head_ms'])
    if not long and not mus and N['end_db']>-20: f.append('ends at %.0f dB'%N['end_db'])
    if N['clip_run']>=4 and not long: f.append('%d samples flat at the peak'%N['clip_run'])
    if long and N.get('seam',0)>1: f.append('join %.2f'%N['seam'])
    if N.get('hum_db',0)>10 and not n.startswith(('loop_engine','loop_neon','loop_generator','mus_','spot_train','spot_bell')): f.append('hum %.0f dB'%N['hum_db'])
    d=N['lufs']-med
    if abs(d)>6 and not mus: f.append('%+.0f LU from its family'%d)
    return f
def group(n):
    """files heard in one place, compared for loudness"""
    return re.sub(r'(_\d+)?$','',n) if not n.startswith(('shot_','reload','step_','dog_')) else n.split('_')[0]
def main(thr,cache,num,out,*P):
    T=json.load(open(thr)); O=outputs(P,cache); N={}
    for l in open(num): a=l.split(None,1); N[a[0]]={k:float(v) for k,v in re.findall(r'(\w+) (-?[\d.e+-]+);',a[1])}
    names=[os.path.basename(p)[:-4] for p in P]; med={}
    for n in names: med.setdefault(group(n),[]).append(N[n]['lufs'])
    R=[]
    for p,n in zip(P,names):
        v=verdict(n,O[p],T); s=scores(O[p]); f=faults(n,N[n],float(np.median(med[group(n)])))
        R.append(dict(file=n,family=family(n),**v,sounds_like=topkinds(s[1]),tags=toptags(O[p][0]),faults='; '.join(f)))
    with open(out,'w',newline='') as h: w=csv.DictWriter(h,list(R[0])); w.writeheader(); w.writerows(R)
    F={}
    for r in R: F.setdefault(r['family'],[]).append(r)
    for f,rs in F.items(): print('%-26s %3d files: %3d pass, %2d suspect, %2d not judged; %d with a fault in the numbers'%(f,len(rs),*[sum(r['verdict']==v for r in rs) for v in('PASS','SUSPECT','NOT JUDGED')],sum(bool(r['faults']) for r in rs)))
    print('%-26s %3d files: %3d pass, %2d suspect, %2d not judged'%('ALL',len(R),*[sum(r['verdict']==v for r in R) for v in('PASS','SUSPECT','NOT JUDGED')]))
if __name__=='__main__': main(*sys.argv[1:])
