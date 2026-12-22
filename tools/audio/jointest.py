"""jointest.py : how well does check.py's join measure tell a made join from a plain cut? 20 random plain cuts per bed and loop, seed 5"""
import sys,os,glob,contextlib,io,re; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
s=open(os.path.join(os.path.dirname(OUT.rstrip('/')),'check.py')).read(); ns={}; a=s.index('def db('); b=s.index('rows={'); exec('import numpy as np\nSR=44100\n'+s[a:b],ns); J=ns['join']; R=np.random.default_rng(5); al=[]
for p in sorted(glob.glob(OUT+'/bed_*.ogg')+glob.glob(OUT+'/loop_*.ogg')):
    x=load(p,2 if '/bed_' in p else 1); x=x if x.ndim>1 else x[:,None]; r=J(x)[0]; c=[]
    for k in range(20):
        n=int(R.uniform(.55,.95)*len(x)); m=int(R.uniform(0,len(x)-n)); q=J(x[m:m+n]); c.append(q[0])
    c=np.array(c); al.append((r,np.median(c),(c>1.0).mean())); print('%-20s ours %.2f | plain cuts: median %.2f, caught %3.0f%%'%(os.path.basename(p)[:-4],r,np.median(c),100*(c>1.0).mean()))
al=np.array(al); print('ours max %.2f; plain cuts caught overall %.0f%%'%(al[:,0].max(),100*al[:,2].mean()))
