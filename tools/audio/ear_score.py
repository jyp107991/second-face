"""ear_score.py : both models' outputs for a list of files, cached; and the scores of ear_rule.py from them."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, ear, hashlib
from ear_kinds import KINDS,STEPS
from ear_rule import *
TPL=('%s','the sound of %s')
GUNS=dict(pistol='a pistol shot|a handgun being fired',revolver='a big revolver shot',rifle='a rifle shot',shotgun='a shotgun blast',machinegun='a burst of machine gun fire|automatic gunfire',heavy='a heavy sniper rifle shot|a cannon being fired')
def bank(d):
    """phrases of each key -> list of unit vectors (one per phrase, the mean of its templates)"""
    r={}; ear.texts([t%p for ps in d.values() for p in ps.split('|') for t in TPL])
    for k,ps in d.items():
        r[k]=[]
        for p in ps.split('|'): v=ear.texts([t%p for t in TPL]).mean(0); r[k].append(v/np.linalg.norm(v))
        r[k]=np.stack(r[k])
    return r
def outputs(paths,cache):
    """name -> (527 tag scores, 512 embedding); each file once, by its content"""
    c=dict(np.load(cache)) if os.path.exists(cache) else {}; ced=clap=None; r={}; new=0
    for p in paths:
        h=hashlib.sha256(open(p,'rb').read()).hexdigest()[:24]
        if h not in c:
            if ced is None: ced=ear.Ced(); clap=ear.Clap()
            x=ear.decode(p,44100); g=1/max(1e-6,np.abs(x).max())*.7
            c[h]=np.concatenate([ced.probs(ear.decode(p,16000)*g),clap.embed(ear.decode(p,48000)*g)]).astype(np.float32); new+=1
            if new%25==0: np.savez(cache,**c); print('...',new,flush=True)
        r[p]=(c[h][:527],c[h][527:])
    if new: np.savez(cache,**c)
    return r
NAMES=[r for r in __import__('csv').DictReader(open(os.path.join(ear.M,'ced/labels.csv')))]; NAMES=[r['display_name'] for r in NAMES]; IX={n:i for i,n in enumerate(NAMES)}
_B=None
def scores(out):
    """(tag score, text score) of every kind"""
    global _B
    if _B is None: _B=bank({k:'|'.join(v['say']) for k,v in KINDS.items()})
    q,e=out; g=[i for i,n in enumerate(NAMES) if n not in GENERIC]; top=q[g].max()
    t={k:float(np.log10(max(q[IX[n]] for n in v['tags'])+1e-6)-np.log10(top+1e-6)) for k,v in KINDS.items()}
    c={k:float((b@e).max()) for k,b in _B.items()}; a=np.array(list(c.values()))*SCALE; z=np.log(np.exp(a-a.max()).sum())+a.max()
    return t,{k:v*SCALE-z for k,v in c.items()}
def toptags(q,n=5): return ', '.join('%s %.2f'%(NAMES[i],q[i]) for i in np.argsort(-q)[:n])
def topkinds(s,n=3): return ', '.join('%s %.1f'%(k,s[k]) for k in sorted(s,key=lambda k:-s[k])[:n])
