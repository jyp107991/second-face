"""Is the aged head still that person? Each head against its own aged self and against every other head the player can choose, three ways:
the face's surface point for point (mm RMS after the best rigid fit, through the textures' shared layout), the photograph's own
marks and colours over the face (L*a*b* RMS, blurred to 1.5 mm), and the front view as drawn (gradient directions, 1 - correlation)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rend import *; from scipy.ndimage import gaussian_filter as G; from detail import ell
K=128; g=(np.arange(K)+.5)/K; reg=(np.asarray(Image.fromarray(ell(512,370,165,165,.05)).resize((K,K),Image.BOX))>.6)
def posmap(n,ks):
    h=np.load(A+'heads/'+n+'.npz'); V=h['V'].astype(float).copy()
    for k,w in (ks or {}).items(): V+=w*h['key_'+k] if 'key_'+k in h.files else 0
    o=np.full((K,K,3),np.nan)
    for t,uv in zip(h['ht'],h['huv']):
        p=np.c_[uv[:,0]*K-.5,(1-uv[:,1])*K-.5]; x0,y0=np.ceil(p.min(0)).astype(int); x1,y1=np.floor(p.max(0)).astype(int); x0,y0=max(x0,0),max(y0,0); x1,y1=min(x1,K-1),min(y1,K-1)
        if x1<x0 or y1<y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); d=(p[1]-p[0]); e=(p[2]-p[0]); D=d[0]*e[1]-e[0]*d[1]
        if abs(D)<1e-9: continue
        b=((X-p[0,0])*e[1]-e[0]*(Y-p[0,1]))/D; c=(d[0]*(Y-p[0,1])-(X-p[0,0])*d[1])/D; w=(b>=-1e-6)&(c>=-1e-6)&(b+c<=1+1e-6)
        o[Y[w],X[w]]=V[t[0]]+b[w][:,None]*(V[t[1]]-V[t[0]])+c[w][:,None]*(V[t[2]]-V[t[0]])
    return o
def fit(a,b):
    w=reg&np.isfinite(a[...,0])&np.isfinite(b[...,0]); p,q=a[w],b[w]; p=p-p.mean(0); q=q-q.mean(0); u,s,v=np.linalg.svd(p.T@q); R=(u*[1,1,np.sign(np.linalg.det(u@v))])@v; return 1000*np.sqrt((((p@R)-q)**2).sum(1).mean())
def paint(c,n):
    """The skin alone (the hair's going grey is not the person's changing), as differences from the face's own mean colour and as it is."""
    L=lab(c); sk=1-np.clip(np.asarray(Image.fromarray(hairmask(n)[...,0]).resize((K,K),Image.BOX))*3,0,1); return np.stack([np.asarray(Image.fromarray(G(L[...,k],3.)).resize((K,K),Image.BOX)) for k in range(3)],-1)[reg],sk[reg]
def pd(a,b):
    w=a[1]*b[1]; return float(np.sqrt(((((a[0]-b[0])**2).sum(-1))*w).sum()/w.sum()))
def hog(im,blur):
    f=lum(lin(im.astype(np.float32)/255)); f=np.log(f+.02); f=G(f,blur); gy,gx=np.gradient(f); m=np.hypot(gx,gy); a=np.mod(np.arctan2(gy,gx),np.pi)/np.pi*9; H,W=f.shape; y0,y1,x0,x1=int(H*.22),int(H*.72),int(W*.27),int(W*.73); o=[]
    for y in np.linspace(y0,y1,13)[:-1].astype(int):
        for x in np.linspace(x0,x1,11)[:-1].astype(int):
            s=slice(y,y+(y1-y0)//12+2),slice(x,x+(x1-x0)//10+2); h=np.bincount(np.minimum(a[s].ravel().astype(int),8),m[s].ravel(),9); o.append(h/(np.linalg.norm(h)+.02))
    o=np.concatenate(o); return (o-o.mean())/np.linalg.norm(o-o.mean())
if __name__=='__main__':
    D={}
    for n in SELECT:
        for y in (0,19,41):
            r,ks=(None,None) if y==0 else aged(n,y); im=draw(n,r,ks,W=250,H=300); D[n,y]=(posmap(n,ks),paint(r['col'] if r else tex(n),n),hog(im,2.6),hog(im,1.2))
    N=('shape mm','skin dE','view','view fine'); f=[lambda a,b:fit(a[0],b[0]),lambda a,b:pd(a[1],b[1]),lambda a,b:float(1-a[2]@b[2]),lambda a,b:float(1-a[3]@b[3])]
    pair={(a,b):[g(D[a,0],D[b,0]) for g in f] for a in SELECT for b in SELECT if a!=b and P[a]['male']==P[b]['male']}
    twin={k for k,v in pair.items() if v[0]<.5 or (v[0]<1.4 and v[2]<.12)}
    print('the same scan twice in the library:',sorted({tuple(sorted(k)) for k in twin}))
    R=[]; hit={(y,k):0 for y in (19,41) for k in range(4)}
    for n in SELECT:
        oth=[m for m in SELECT if m!=n and P[m]['male']==P[n]['male'] and (n,m) not in twin]; line=[]; rr=[]
        for k in range(4):
            s={y:f[k](D[n,0],D[n,y]) for y in (19,41)}; mn=min((pair[n,m][k],m) for m in oth); rr+=[mn[0]/s[19],mn[0]/s[41]]; line.append(f'{N[k]} {s[19]:.2f} {s[41]:.2f} / {mn[0]:.2f} ({mn[1]})')
            for y in (19,41): hit[y,k]+=int(min(f[k](D[m,0],D[n,y]) for m in oth)>f[k](D[n,0],D[n,y]))
        R.append(rr); print(n+':  '+';  '.join(line),flush=True)
    R=np.array(R); print('of',len(SELECT),'aged faces, nearest to their own young head of all:',{f'+{y} {N[k]}':v for (y,k),v in hit.items()})
    for k in range(4): print(N[k],'nearest other over own aged self: +19 median %.2f min %.2f below 1: %d;  +41 median %.2f min %.2f below 1: %d'%(np.median(R[:,2*k]),R[:,2*k].min(),(R[:,2*k]<1).sum(),np.median(R[:,2*k+1]),R[:,2*k+1].min(),(R[:,2*k+1]<1).sum()), [SELECT[i] for i in np.where(R[:,2*k+1]<1)[0]])
