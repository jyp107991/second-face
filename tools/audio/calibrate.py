"""calibrate.py DIR CACHE [OUT.json] : how well the ear tells each kind of sound, on labelled clips named <kind>__<source>_<id>.ogg
(FSD50K and ESC-50 recordings, cut to the length the game's own files of that kind have). Writes the thresholds of ear_rule.py."""
import sys,os,glob,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from ear_score import *
def auc(p,n): p=np.asarray(p)[:,None]; n=np.asarray(n)[None]; return float(((p>n)+.5*(p==n)).mean())
def main(d,cache,out=None):
    P=sorted(glob.glob(d+'/*.ogg')); O=outputs(P,cache); K=[os.path.basename(p).split('__')[0] for p in P]; S=[scores(O[p]) for p in P]; R={}
    print('%-11s %3s | area under the curve: tags, text, both | told of its own kind when the use has 1, 2, 3 kinds | most often taken for'%('kind','n'))
    base=lambda q:'step' if q.startswith('step_') else q
    for k in KINDS:
        pos=[i for i,q in enumerate(K) if base(q)==k]; neg=[i for i,q in enumerate(K) if not near(k,base(q))]; v=[np.array([s[j][k] for s in S]) for j in(0,1)]
        T=dict(n=len(pos),m0=float(v[0][neg].mean()),s0=float(v[0][neg].std()),m1=float(v[1][neg].mean()),s1=float(v[1][neg].std())); R[k]=T
        z=np.array([total(s,k,R) for s in S]); T['thr']=[round(float(np.quantile(z[neg],1-FALSE/m)),3) for m in(1,2,3)]; T['told']=[round(float((z[pos]>=t).mean()),2) for t in T['thr']]
        T['auc']=[round(auc(x[pos],x[neg]),2) for x in(v[0],v[1],z)]; first={}
        for i in pos: b=max(KINDS,key=lambda q:S[i][1][q]); first[b]=first.get(b,0)+1
        print('%-11s %3d | %.2f %.2f %.2f | %.2f %.2f %.2f %s| %s'%(k,len(pos),*T['auc'],*T['told'],'         ' if T['told'][0]>=TELL else 'NOT TOLD ',' '.join('%s %d'%x for x in sorted(first.items(),key=lambda x:-x[1])[:4])))
    # the ground under a step
    B=bank({g:v[1] for g,v in STEPS.items()}); G=list(STEPS); M=np.zeros((9,9),int)
    for p,k in zip(P,K):
        if k.startswith('step_'): e=O[p][1]; M[G.index(k[5:]),int(np.argmax([(B[g]@e).max() for g in G]))]+=1
    print('ground under a step, named by the text model (rows: the truth):'); print('           '+' '.join('%5s'%g[:5] for g in G))
    for g,m in zip(G,M): print('%-10s '%g+' '.join('%5d'%v for v in m))
    R['_ground']={g:round(float(m[i]/max(1,m.sum())),2) for i,(g,m) in enumerate(zip(G,M))}
    if out: json.dump(R,open(out,'w'),indent=0,sort_keys=True)
if __name__=='__main__': main(*sys.argv[1:])
