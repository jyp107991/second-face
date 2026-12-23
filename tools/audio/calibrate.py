"""calibrate.py DIR CACHE [OUT.json] : how well the ear tells each kind of sound, on labelled clips named <kind>__<source>_<id>.ogg
(FSD50K and ESC-50 recordings, cut to the length the game's own files of that kind have). Writes the thresholds of ear_rule.py."""
import sys,os,glob,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from ear_score import *
def auc(p,n): p=np.asarray(p)[:,None]; n=np.asarray(n)[None]; return float(((p>n)+.5*(p==n)).mean())
def main(d,cache,out=None):
    P=sorted(glob.glob(d+'/*.ogg')); O=outputs(P,cache); K=[os.path.basename(p).split('__')[0] for p in P]; S=[scores(O[p]) for p in P]; R={}
    print('%-11s %3s | tag AUC thr hit | text AUC thr hit | either: hit false | most often taken for'%('kind','n'))
    for k in KINDS:
        base=lambda q:'step' if q.startswith('step_') else q
        pos=[i for i,q in enumerate(K) if base(q)==k]; neg=[i for i,q in enumerate(K) if not near(k,base(q))]; r=[]
        for j in(0,1):
            p=np.array([S[i][j][k] for i in pos]); n=np.array([S[i][j][k] for i in neg]); t=float(np.quantile(n,1-FALSE)); r.append((auc(p,n),t,p>=t,n>=t))
        hit=(r[0][2]|r[1][2]).mean(); fa=(r[0][3]|r[1][3]).mean()
        first={}
        for i in pos: b=max(S[i][1],key=lambda q:S[i][1][q]); first[b]=first.get(b,0)+1
        ff=' '.join('%s %d'%x for x in sorted(first.items(),key=lambda x:-x[1])[:4])
        print('%-11s %3d | %.2f %6.2f %.2f | %.2f %6.2f %.2f | %.2f %.2f %s| %s'%(k,len(pos),r[0][0],r[0][1],r[0][2].mean(),r[1][0],r[1][1],r[1][2].mean(),hit,fa,'' if hit>=TELL else 'CANNOT TELL ',ff))
        R[k]=dict(n=len(pos),tag=round(r[0][1],3),text=round(r[1][1],3),hit=round(float(hit),2),false=round(float(fa),2),tag_hit=round(float(r[0][2].mean()),2),text_hit=round(float(r[1][2].mean()),2),tell=bool(hit>=TELL))
    # the ground under a step
    B=bank({g:v[1] for g,v in STEPS.items()}); G=list(STEPS); M=np.zeros((9,9),int)
    for p,k in zip(P,K):
        if k.startswith('step_'): e=O[p][1]; M[G.index(k[5:]),int(np.argmax([(B[g]@e).max() for g in G]))]+=1
    print('ground under a step, named by the text model (rows: the truth):'); print('           '+' '.join('%5s'%g[:5] for g in G))
    for g,m in zip(G,M): print('%-10s '%g+' '.join('%5d'%v for v in m))
    R['_ground']={g:round(float(m[i]/max(1,m.sum())),2) for i,(g,m) in enumerate(zip(G,M))}
    if out: json.dump(R,open(out,'w'),indent=0,sort_keys=True)
if __name__=='__main__': main(*sys.argv[1:])
