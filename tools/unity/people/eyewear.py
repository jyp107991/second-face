"""eyewear.py: the glasses and goggles some of the cast are written with (V154, 2026-12-27: the talks speak of two women's glasses and two women's goggles, and nobody wore any).
Wire frames before the eyes, and goggles pushed up on the forehead with their strap round the head (a face is never hidden: CLAUDE.md, "faces never hidden"), each fitted to
the very head that wears it. Game/Play/Eyewear.cs hangs them on the head's bone.
    python3 tools/unity/people/eyewear.py            writes Game/Resources/Eyewear.bytes and says what is in it, and how it lies on each head
In:  tools/unity/people/eyewear_heads.npz: the four heads (points, normals, triangles) as Unity imports them, from between their eyes.
Frame: from between the eyes; x to the body's left hand is minus, y up, z ahead (m). Nothing in it is random."""
import gzip,os,struct,sys
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from machine import Shell,norms,outward,lathe,STEEL
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../../../unity/Assets/SecondFace/Game/Resources/Eyewear.bytes')
WIRE=np.array([.30,.27,.22]); RUBBER=np.array([.045,.043,.04]); WEB=np.array([.085,.08,.06]); CUP=np.array([.13,.125,.115])
LENS={'Female_Adult_11':np.array([.060,.036,.010]),'Female_Adult_03':np.array([.008,.040,.044])}   # smoked amber, and a sheet of blue-green screen glass
WHO=[('Female_Adult_08','glasses'),('Female_Adult_14','glasses'),('Female_Adult_11','goggles'),('Female_Adult_03','goggles')]

def parts(T,n):
    """which piece of the mesh each point belongs to"""
    a=np.arange(n)
    while True:
        b=a.copy(); m=a[T].min(1)
        for k in range(3): np.minimum.at(b,T[:,k],m)
        b=b[b]
        if (b==a).all(): return a
        a=b
def rays(P,T,o,d):
    """how far along each ray (o, d: k x 3) the surface lies, every hit: list of arrays"""
    A,B,C=P[T[:,0]],P[T[:,1]],P[T[:,2]]; e,f=B-A,C-A; out=[]
    for oo,dd in zip(o,d):
        h=np.cross(dd,f); a=(e*h).sum(1); ok=np.abs(a)>1e-12; i=np.where(ok,1/np.where(ok,a,1),0); s=oo-A; u=i*(s*h).sum(1); q=np.cross(s,e); v=i*(q@dd); t=i*(f*q).sum(1)
        out.append(t[ok&(u>=-1e-6)&(v>=-1e-6)&(u+v<=1+1e-6)&(t>0)])
    return out
def tube(sh,L,r,col,closed=False,n=7,**kw):
    """a wire along the points L"""
    L=np.asarray(L,float); m=len(L); d=np.roll(L,-1,0)-np.roll(L,1,0) if closed else np.gradient(L,axis=0); d/=np.linalg.norm(d,axis=1,keepdims=True)
    u=np.cross(d,[0,0,1.]); b=np.linalg.norm(u,axis=1)<.2; u[b]=np.cross(d[b],[0,1.,0]); u/=np.linalg.norm(u,axis=1,keepdims=True)
    for k in range(1,m):   # (no twist from one point to the next)
        w=u[k-1]-d[k]*(u[k-1]@d[k]); u[k]=w/np.linalg.norm(w)
    v=np.cross(d,u); a=np.linspace(0,2*np.pi,n,endpoint=False); N=(u[:,None]*np.cos(a)[None,:,None]+v[:,None]*np.sin(a)[None,:,None]); P=L[:,None]+N*r; T=[]
    for i in range(m if closed else m-1):
        j=(i+1)%m
        for k in range(n): q=(k+1)%n; T+=[(i*n+k,j*n+k,j*n+q),(i*n+k,j*n+q,i*n+q)]
    P=P.reshape(-1,3); T=outward(P,np.array(T),np.repeat(L,n,0)); sh.add(P,N.reshape(-1,3),T,'head',col,0,**kw)
def rim(cx,cy,z,hw,hh,p=3.2,n=30,wrap=.10):
    a=np.linspace(0,2*np.pi,n,endpoint=False); c,s=np.cos(a),np.sin(a); x=np.sign(c)*np.abs(c)**(2/p)*hw; y=np.sign(s)*np.abs(s)**(2/p)*hh
    return np.c_[cx+x,cy+y,z-wrap*np.sign(cx)*x]
def glasses(P,T):
    """two rims before the eyes, as far from them as a face wears them, a bridge over the nose, and arms that go back to the ears, under the hair where it lies over them"""
    sh=Shell(); hw,hh,cy=.0225,.0155,-.004; f=lambda x,y: max([0]+[t.max()-.1 for t in rays(P,T,np.array([[x,y,-.1]]),np.array([[0,0,1.]])) if len(t)])
    # the rims' plane: no point of a rim nearer than 2 mm to the face, nor the lens nearer than 12 mm to the eyes
    R=np.concatenate([rim(s*.0325,cy,0,hw,hh) for s in(-1,1)]); z=max(.018,max(f(x,y)-dz+.002 for x,y,dz in R))
    for s in(-1,1): tube(sh,rim(s*.0325,cy,z,hw,hh),.00105,WIRE,True,metal=.8,smooth=.55)
    b=np.linspace(-1,1,9); tube(sh,np.c_[b*.0105,cy+.0045+.0035*(1-b*b),z+.001+.0022*(1-b*b)],.00105,WIRE,metal=.8,smooth=.55)
    for s in(-1,1):
        x0,z0=s*(.0325+hw),z-.10*hw; near=(P[:,1]>-.022)&(P[:,1]<.02)&(np.sign(P[:,0])==s)
        # (straight back, as a wire arm is, and as wide as it must be to pass the temple; no wider than an ear: hair further out than that lies over it)
        zz=np.linspace(z0,-.085,14); wide=.0
        for q in zz[2:]:
            k=near&(np.abs(P[:,2]-q)<.010)&(np.abs(P[:,0])<.074)
            if k.any(): wide=max(wide,(np.abs(P[k,0]).max()+.0018-abs(x0))/(z0-q))
        X=np.minimum(.077,abs(x0)+wide*(z0-zz)); y=np.interp(zz,[-.085,z0],[.004,cy+.006]); L=np.c_[s*X,y,zz]
        L=np.r_[L,[[s*X[-1],-.006,-.094],[s*(X[-1]-.002),-.018,-.099]]]; tube(sh,L,.001,WIRE,metal=.8,smooth=.5)
        tube(sh,np.c_[s*np.linspace(.0105,.0085,4),np.linspace(cy-.002,-.012,4),np.linspace(z,z-.006,4)],.0007,WIRE,n=5,metal=.8,smooth=.5)
    return sh,dict(before_the_eyes_mm=round(z*1000,1))
def goggles(P,T,own,lens):
    """cups on the brow and a strap pulled taut round the head: the hull of the head where it runs"""
    if own:   # (the head itself, not a tail of hair standing off it: the strap runs under that)
        q=parts(T,len(P)); T=T[q[T[:,0]]==own_piece(P,T,q)]
    sh=Shell(); yf,yb,zf,zb=.058,.012,.0,-.19; tilt=np.arctan2(yf-yb,zf-zb); up=np.array([0,np.cos(tilt),-np.sin(tilt)]); ah=np.array([0,np.sin(tilt),np.cos(tilt)]); si=np.array([1.,0,0]); c=np.array([0,(yf+yb)/2,(zf+zb)/2])
    n=72; a=np.linspace(0,2*np.pi,n,endpoint=False); D=np.sin(a)[:,None]*si+np.cos(a)[:,None]*ah; half=.0085; ring={}
    for h in(-half,0,half):
        t=rays(P,T,np.repeat((c+up*h)[None],n,0),D); r=np.array([x.max() if len(x) else np.nan for x in t]); g=~np.isnan(r); r=np.interp(a,a[g],r[g],period=2*np.pi)
        # taut: each radius raised to every chord drawn over it (the hull of the ring)
        for _ in range(60):
            q=r.copy()
            for w in(1,2,4,8,16):
                l,m=np.roll(r,w),np.roll(r,-w); q=np.maximum(q,2*l*m*np.cos(w*2*np.pi/n)/(l+m))
            if np.abs(q-r).max()<1e-6: break
            r=q
        ring[h]=r
    lo,hi=ring[-half],ring[half]; lift=np.maximum(0,ring[0]-(lo+hi)/2); lo,hi=lo+lift+.0018,hi+lift+.0018
    pt=lambda r,h: c+up*h+D*r[:,None]
    # the strap: its outer face, and both its edges going in to the head
    rows=[pt(hi-.006,half),pt(hi,half*.92),pt(lo,-half*.92),pt(lo-.006,-half)]
    for k,(A,B) in enumerate(zip(rows[:-1],rows[1:])):
        Q=np.concatenate([A,B]); TT=[]
        for i in range(n): j=(i+1)%n; TT+=[(i,j,n+j),(i,n+j,n+i)]
        TT=outward(Q,np.array(TT),np.tile(c,(2*n,1))) if k==1 else outward(Q,np.array(TT),np.tile(c+up*(-.03 if k==0 else .03),(2*n,1))); sh.add(Q,norms(Q,TT),TT,'head',WEB if k==1 else WEB*.6,.15 if k!=1 else 0,metal=.02,smooth=.12)
    r=(lo+hi)/2
    at=lambda x: c+(np.sin(x)*si+np.cos(x)*ah)*np.interp(x,a,r,period=2*np.pi)
    for s in(-1,1):
        th=s*np.arcsin(min(.95,.034/np.interp(s*.33,a,r,period=2*np.pi))); d=np.sin(th)*si+np.cos(th)*ah; p=at(th); ax=ah*.90+si*s*np.sin(abs(th))*.55+up*.16; ax/=np.linalg.norm(ax); o=p-ax*.004
        lathe(sh,[(.0285,-.010),(.0285,.003),(.0262,.006)],o,ax,'head',n=28,col=RUBBER,metal=.02,smooth=.25)
        lathe(sh,[(.0262,.006),(.0262,.014),(.0250,.0165),(.0222,.0165),(.0215,.0135)],o,ax,'head',n=28,col=[CUP,CUP,CUP*1.3,CUP*.6],edge=[0,.7,.6,0],metal=.6,smooth=.4)
        lathe(sh,[(.0216,.0136),(.0150,.0150),(.0075,.0158),(.0,.0160)],o,ax,'head',n=28,col=lens,metal=.1,smooth=.93)
    m=at(0.); tube(sh,[m+si*x+ah*(.0065-.35*abs(x)*.2)+up*.001 for x in np.linspace(-.0095,.0095,5)],.0032,CUP,n=8,metal=.7,smooth=.4)
    for s in(-1,1):   # a buckle at the temple
        th=s*1.25; d=np.sin(th)*si+np.cos(th)*ah; p=c+d*(np.interp(th,a,r,period=2*np.pi)+.0012); e=np.cos(th)*si-np.sin(th)*ah; q=[p+e*x+up*y for x,y in((-.006,-.0105),(.006,-.0105),(.006,.0105),(-.006,.0105))]
        tube(sh,np.array(q),.0011,STEEL*.7,True,n=6,metal=.85,smooth=.5)
    return sh,dict(strap_round_cm=round(float(np.linalg.norm(np.roll(pt(r,0),-1,0)-pt(r,0),axis=1).sum()*100),1))
def own_piece(P,T,q):
    """the piece of the mesh with the forehead on it"""
    t=np.argmin(np.linalg.norm(P[T].mean(1)-np.array([0,.045,.012]),axis=1)); return q[T[t,0]]
def make(Z):
    out=[]
    for who,kind in WHO:
        P,T=Z[who+'_P'].astype(float),Z[who+'_T']; sh,say=glasses(P,T) if kind=='glasses' else goggles(P,T,who=='Female_Adult_11',LENS[who]); out.append((who,kind,sh.done(),say))
    return out
def write(made,path):
    b=[b'EYE1',struct.pack('<i',len(made))]
    for who,kind,(P,N,C,E,M,B,T),_ in made:
        i=(who+':'+kind).encode(); b+=[struct.pack('<B',len(i)),i,struct.pack('<ii',len(P),T.size),P.astype('<f4').tobytes(),np.clip(np.round(N*127),-127,127).astype('i1').tobytes()]
        b+=[(np.c_[np.sqrt(np.clip(C,0,1)),np.clip(E,0,1)]*255).round().astype('u1').tobytes(),(np.clip(M,0,1)*255).round().astype('u1').tobytes(),T.astype('<u2').tobytes()]
    z=gzip.compress(b''.join(b),9,mtime=0); t=path+'.tmp'; open(t,'wb').write(z); os.replace(t,path); return len(z)
if __name__=='__main__':
    made=make(np.load(os.path.join(HERE,'eyewear_heads.npz')))
    for who,kind,m,say in made: print(who,kind,len(m[0]),'points',len(m[6]),'triangles',say)
    print(os.path.relpath(OUT,os.path.join(HERE,'../../..')),write(made,OUT),'bytes')
