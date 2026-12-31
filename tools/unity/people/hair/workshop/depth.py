import numpy as np,glob,sys
X=np.arange(-56,57,2.); Z=np.arange(-104,31,2.); O={}
for f in sorted(glob.glob('*.npz')):
    if f=='depth_all.npz': continue
    d=np.load(f); P=d['P'].copy(); T=d['T']; m=[str(q) for q in d['mats']]; ok=np.array([('head' in m[i].lower()) for i in d['mi']]); T=T[ok]; y=P[T][:,:,1]; T=T[(P[T][:,:,2].max(1)>-120)&(P[T][:,:,2].min(1)<45)&(np.abs(P[T][:,:,0]).min(1)<62)&(y.min(1)<70)]
    D=np.full((len(Z),len(X)),np.nan)
    for t in P[T]:
        x0,x1,z0,z1=t[:,0].min(),t[:,0].max(),t[:,2].min(),t[:,2].max(); ix=np.where((X>=x0)&(X<=x1))[0]; iz=np.where((Z>=z0)&(Z<=z1))[0]
        if not len(ix) or not len(iz): continue
        a,b,c=t; dt=(b[2]-c[2])*(a[0]-c[0])+(c[0]-b[0])*(a[2]-c[2])
        if abs(dt)<1e-6: continue
        xx,zz=np.meshgrid(X[ix],Z[iz]); u=((b[2]-c[2])*(xx-c[0])+(c[0]-b[0])*(zz-c[2]))/dt; v=((c[2]-a[2])*(xx-c[0])+(a[0]-c[0])*(zz-c[2]))/dt; w=1-u-v; q=(u>=-1e-6)&(v>=-1e-6)&(w>=-1e-6); yy=u*a[1]+v*b[1]+w*c[1]; s=D[np.ix_(iz,ix)]; D[np.ix_(iz,ix)]=np.where(q,np.fmin(s,yy),s)
    O[f[:-4]]=D
np.savez_compressed('depth_all.npz',**O); n=list(O)
def dist(a,b):
    w=np.isfinite(a)&np.isfinite(b); w&=~((np.abs(np.abs(X)[None]-31)<17)&(np.abs(Z)[:,None]<11)); e=(a-b)[w]; e=e-np.median(e); return np.sqrt((np.clip(e,-12,12)**2).mean())
print('mm apart (root mean square, face without the eyes)'); key=['F1','L4','F8','A06']
for k in key:
    if k in O: r=sorted((round(float(dist(O[k],O[j])),1),j) for j in n if j!=k); print(k,' '.join(f'{j}:{v}' for v,j in r))
A=[(round(float(dist(O[a],O[b])),1),a,b) for i,a in enumerate(n) for b in n[i+1:]]; print('nearest pairs',sorted(A)[:14]); print('median',np.median([q[0] for q in A]))
