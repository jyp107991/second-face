"""ease.py <dump npz> <body id> <out npz>: what the game does to this body on import (flat shoes, slimmer sleeves), as a shift of each point, metres, y up"""
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','tools','unity','people')); sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'))
import body_slim as BS,flat_shoes as FS
z=np.load(sys.argv[1]); id_=sys.argv[2]; m=dict(body=True,P=z['P'],T=z['T'],idx=z['idx'],w=z['w'],names=[str(n) for n in z['names']],w2m=np.eye(4)); m['N']=np.zeros_like(m['P']); bones={str(n):p for n,p in zip(z['bn'],z['bp'])}; D=np.zeros_like(m['P'])
low=m['P'][:,1].min(); print('EASE lowest point cm',round(float(low)*100,2)); m['P'][:,1]-=low; bones={k:v-[0,low,0] for k,v in bones.items()}
if id_ in BS.BASES: D=BS.slim(m,bones); D=D+BS.flanks(m,bones,D)[0]
if id_ in FS.BASES:
    for s in 'LR': d,rep=FS.flatten(m,bones,s,FS.TOPS.get(id_)); D+=d; print('EASE shoe',s,rep)
q=np.linalg.norm(D,axis=1)*100; print('EASE',id_,'moved',int((q>.01).sum()),'most cm',round(float(q.max()),2)); B=np.c_[-D[:,0],-D[:,2],D[:,1]]; o=np.zeros((z['src'].max()+1,3)); o[z['src']]=B; np.savez(sys.argv[3],D=o)
