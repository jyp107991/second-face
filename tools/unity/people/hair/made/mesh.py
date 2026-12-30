"""mesh.py <cap npz> <ball npz> <out npz>: the cap and the puff as one hair, the cap's picture in the sheet's top left 704"""
import sys,numpy as np
z=dict(np.load(sys.argv[1])); b=np.load(sys.argv[2]); uv=z['uv']; uv=np.stack([uv[:,0]*704/1024,1-(1-uv[:,1])*704/1024],1); V=z['V']; F=z['F']; N=np.zeros_like(V); n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); [np.add.at(N,F[:,i],n) for i in range(3)]
_,i=np.unique(np.round(V/.05).astype(int),axis=0,return_inverse=True); i=i.ravel(); W=np.zeros((i.max()+1,3)); np.add.at(W,i,N); N=W[i]; N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
np.savez(sys.argv[3],V=np.r_[V,b['V']],F=np.r_[F,b['F']+len(V)],uv=np.r_[uv,b['uv']],N=np.r_[N,b['N']],cap=len(V)); print('hair triangles',len(F)+len(b['F']))
