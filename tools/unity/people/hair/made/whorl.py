# whorl.py <hair npz> <new npz> [json]: closes the crown of loose hair. The two halves shell.py builds end at the whorl with nothing beneath them, a hole of 5 to 10 mm: from the game's camera a chip of
# sky stood on the outline of the head; below it the seam down the back stood open as a black slit. A small round of hair is laid over it, its strands running outward with a slight turn as a whorl's do, its rim going under the sheets all round,
# as light or dark as the hair it meets there; a strip of hair lies just under the seam.
import sys,json,numpy as np
g=dict(x=3,y=126,r=(4,8,12,17),n=12,turn=28,lift=.5,rim=-1.6,col=3,cols=6,run=210,seam=(172,186),wide=9,under=.9,down=-4); g.update(json.loads(sys.argv[3]) if len(sys.argv)>3 else {})
C=np.array([0,86,22.]); nrm=lambda v:v/np.linalg.norm(v,axis=-1,keepdims=True); z=np.load(sys.argv[1]); T=z['V'].astype(float)[z['F']]; UV=z['uv'][z['F']]; k=T[:,:,2].max(1)>-40; T,UV=T[k],UV[k]
def top(d,tex=False):      # the farthest sheet along d from the skull's middle, and where its picture is there
    a=T[:,0]; e1=T[:,1]-a; e2=T[:,2]-a; p=np.cross(d,e2); det=(e1*p).sum(1); ok=np.abs(det)>1e-9; k=np.where(ok,1/np.where(ok,det,1),0); s=C-a; u=(s*p).sum(1)*k; q=np.cross(s,e1); v=(q@d)*k; t=(e2*q).sum(1)*k; m=np.flatnonzero(ok&(u>=-1e-6)&(v>=-1e-6)&(u+v<=1+1e-6)&(t>40))
    if not len(m): return (np.nan,np.nan) if tex else np.nan
    i=m[np.argmax(t[m])]; return (t[i],UV[i,0,1]*(1-u[i]-v[i])+UV[i,1,1]*u[i]+UV[i,2,1]*v[i]) if tex else t[i]
ax=nrm(np.array([g['x'],g['y'],100.])-C); e=nrm(np.cross([1,0,0],ax)); f=np.cross(ax,e); far=100.
at=lambda x,y:nrm(ax*far+e*x+f*y); q=np.array([(x,y) for x in range(-30,31,3) for y in range(-30,31,3) if x*x+y*y<=900]); h=np.array([top(at(*p)) for p in q]); ok=np.isfinite(h); shut=int((~ok).sum()); B=lambda p:np.c_[np.ones(len(p)),p,p**2,p[:,:1]*p[:,1:]]; w=np.linalg.lstsq(B(q[ok]/30.),h[ok],rcond=None)[0]
P=[(0,0)]+[(r*np.cos(t),r*np.sin(t)) for r in g['r'] for t in np.arange(g['n'])*2*np.pi/g['n']+np.radians(g['turn'])*r/g['r'][-1]]; P=np.array(P); ring=np.r_[0,np.repeat(np.arange(len(g['r']))+1,g['n'])]; last=ring==len(g['r'])
near=lambda p:np.nanmax([top(at(p[0]+a,p[1]+b)) for a,b in ((0,0),(2,0),(-2,0),(0,2),(0,-2))]+[-1]); H=np.maximum(B(P/30.)@w,np.array([near(p) for p in P]))+g['lift']; low=np.array([top(at(*p)) for p in P]); H[last]=np.where(np.isfinite(low[last]),low[last],H[last])+g['rim']
V=np.array([C+at(*p)*r for p,r in zip(P,H)]); n=g['n']; F=[(0,1+i,1+(i+1)%n) for i in range(n)]
for k in range(len(g['r'])-1):
    for i in range(n): a,b=1+k*n+i,1+k*n+(i+1)%n; F+=[(a,a+n,b+n),(a,b+n,b)]
F=np.array(F); fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); flip=(fn*(V[F].mean(1)-C)).sum(1)<0; F[flip]=F[flip][:,::-1]; N=np.zeros_like(V); np.add.at(N,F.ravel(),np.repeat(np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]),3,0)); N=nrm(N)
half=n//4; wave=np.abs(((np.arange(n)/half)%2)-1); u=(g['col']+.06+.88*np.r_[.5,np.tile(wave,len(g['r']))])/g['cols']; rv=np.nanmedian([top(at(*p),True)[1] for p in P[last]]); uv=np.c_[u,np.minimum(rv+(g['r'][-1]-np.r_[0,np.repeat(g['r'],n)])/g['run'],.95)]
# the seam down the back: where a ray finds no hair, or finds it far deeper than beside it
dr=lambda el,az:np.array([np.cos(el)*np.sin(az),np.cos(el)*np.cos(az),np.sin(el)])*[1,1,1]; els=np.radians(np.arange(64,g['down']-1,-4.)); mids=[]; base=[]; slit=0
for el in els:
    az=np.radians(np.arange(g['seam'][0]-14,g['seam'][1]+15,1.))-np.pi; t=np.array([top(dr(el,a)) for a in az]); m=np.nanmedian(t); o=(~np.isfinite(t)|(t<m-3.5))&(np.degrees(az)+180>=g['seam'][0]-8)&(np.degrees(az)+180<=g['seam'][1]+8); slit+=int(o.sum()); mids.append(np.mean(az[o]) if o.any() else np.nan); base.append(m)
mids=np.array(mids); k=np.isfinite(mids)
if k.sum()>=2:
    w=np.polyfit(els[k],mids[k],1 if k.sum()<5 else 2); mids=np.polyval(w,np.clip(els,els[k].min(),els[k].max())); s0=len(V); SV=[]; SU=[]; SN=[]; X=(-1,0,1)
    for j,(el,a) in enumerate(zip(els,mids)):
        for x in X:
            d=dr(el,a+x*g['wide']/(base[j]*np.cos(el))); side=[top(dr(el,a+y*g['wide']/(base[j]*np.cos(el)))) for y in (-1.4,-.7,.7,1.4)]; SV.append(C+d*(np.nanmedian(side)-g['under']-(.8 if x else 0))); SN.append(d); SU.append([(g['col']+.5+.4*x)/g['cols'],min(rv,.95)-(g['r'][-1]+j*4*np.pi/180*base[j])/g['run']])
    SF=[]; c=len(X)
    for j in range(len(els)-1):
        for i in range(c-1): p0=s0+j*c+i; SF+=[(p0,p0+1,p0+c+1),(p0,p0+c+1,p0+c)]
    V=np.r_[V,SV]; N=np.r_[N,SN]; uv=np.r_[uv,SU]; SF=np.array(SF); fn=np.cross(V[SF[:,1]]-V[SF[:,0]],V[SF[:,2]]-V[SF[:,0]]); fl=(fn*(V[SF].mean(1)-C)).sum(1)<0; SF[fl]=SF[fl][:,::-1]; F=np.r_[F,SF]
np.savez(sys.argv[2],V=V,F=F,uv=np.clip(uv,.03,.97),N=N); print('SEAM open at',slit,'rays |',end=' '); print('WHORL',len(F),'triangles over',shut,'open places of',len(q),'on a 3 mm net; stands at most',round(float(np.nanmax((H-low)[~last])),1),'mm over the sheet beneath')
