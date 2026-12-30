"""mesh.py <cap npz> <ball npz> <out npz>: the cap and the puff as one hair, the cap's picture in the sheet's top left 704"""
import sys,numpy as np
z=dict(np.load(sys.argv[1])); b=np.load(sys.argv[2]); uv=z['uv']; uv=np.stack([uv[:,0]*704/1024,1-(1-uv[:,1])*704/1024],1); V=z['V']; F=z['F']; N=np.zeros_like(V); n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); [np.add.at(N,F[:,i],n) for i in range(3)]
_,i=np.unique(np.round(V/.05).astype(int),axis=0,return_inverse=True); i=i.ravel(); W=np.zeros((i.max()+1,3)); np.add.at(W,i,N); N=W[i]; N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
import os
E=os.environ.get('HAIR_WORK','')+'/pressed.npz'
if os.path.exists(E):      # a deep ear reaches in under the hair: what of the cap then lies over the hollow of the ear, with nothing of the ear outside it, is taken out (dark specks in the ear)
    h=np.load(E); H=h['P'][h['T'][(h['mi']==h['k'])&~h['hair']]]; c_=H.mean(1); n_=np.cross(H[:,1]-H[:,0],H[:,2]-H[:,0]); H=H[(np.abs(c_[:,0])>66)&(c_[:,1]>76)&(c_[:,1]<112)&(c_[:,2]>-26)&(c_[:,2]<12)&(n_[:,0]*c_[:,0]>0)]; q=V[F].mean(1); on=np.zeros(len(F),bool)
    for j in np.where((np.abs(q[:,0])>66)&(q[:,1]>80)&(q[:,1]<108)&(q[:,2]>-22)&(q[:,2]<8))[0]:
        h_=H[H[:,0,0]*q[j,0]>0]; a_,b_,c2=[h_[:,i,1:] for i in range(3)]; w=lambda s,t,p: (s[:,0]-p[0])*(t[:,1]-p[1])-(s[:,1]-p[1])*(t[:,0]-p[0]); A,B,C=w(b_,c2,q[j,1:]),w(c2,a_,q[j,1:]),w(a_,b_,q[j,1:]); S_=A+B+C; i_=np.where((A*S_>=0)&(B*S_>=0)&(C*S_>=0)&(np.abs(S_)>1e-6))[0]
        if len(i_): x=np.abs((A[i_]*h_[i_,0,0]+B[i_]*h_[i_,1,0]+C[i_]*h_[i_,2,0])/S_[i_]); on[j]=x.max()<abs(q[j,0])+.4 and x.max()>abs(q[j,0])-3
    F=F[~on]; print('out of the hollow of the ear: triangles',int(on.sum()))
np.savez(sys.argv[3],V=np.r_[V,b['V']],F=np.r_[F,b['F']+len(V)],uv=np.r_[uv,b['uv']],N=np.r_[N,b['N']],cap=len(V)); print('hair triangles',len(F)+len(b['F']))
