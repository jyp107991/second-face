"""eyewear.py: the glasses and goggles some of the cast are written with (V154, 2026-12-27: the talks speak of two women's glasses and two women's goggles, and nobody wore any).
Wire frames before the eyes, and goggles pushed up on the forehead with their strap round the head (a face is never hidden: CLAUDE.md, "faces never hidden"), each fitted to
the very head that wears it. Game/Play/Eyewear.cs hangs them on the head's bone. And a dust mask pulled down at one man's throat (2026-12-28), on the bone of his neck, and
one woman's goggles pulled down to hers (2026-12-30: with both women's on the brow the owner took them for twins).
    python3 tools/unity/people/eyewear.py            writes Game/Resources/Eyewear.bytes and says what is in it, and how it lies on each head
In:  tools/unity/people/eyewear_heads.npz: the four heads (points, normals, triangles) as Unity imports them, from between their eyes (eyewear_head.py takes one out of an FBX).
Frame: from between the eyes; x to the body's left hand is minus, y up, z ahead (m). Nothing in it is random."""
import gzip,os,struct,sys
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from machine import Shell,norms,outward,lathe,grid,STEEL
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'../../../unity/Assets/SecondFace/Game/Resources/Eyewear.bytes')
WIRE=np.array([.30,.27,.22]); RUBBER=np.array([.045,.043,.04]); WEB=np.array([.085,.08,.06]); CUP=np.array([.13,.125,.115])
LENS={'own_W6':np.array([.060,.036,.010]),'own_W5':np.array([.008,.040,.044])}   # smoked amber, and a sheet of blue-green screen glass
WHO=[('own_F3','glasses'),('own_F10','glasses'),('own_W6','goggles_hung'),('own_W5','goggles'),('Construction_Male_06','mask')]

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
def tube(sh,L,r,col,closed=False,n=7,joint='head',**kw):
    """a wire along the points L"""
    L=np.asarray(L,float); m=len(L); d=np.roll(L,-1,0)-np.roll(L,1,0) if closed else np.gradient(L,axis=0); d/=np.linalg.norm(d,axis=1,keepdims=True)
    u=np.cross(d,[0,0,1.]); b=np.linalg.norm(u,axis=1)<.2; u[b]=np.cross(d[b],[0,1.,0]); u/=np.linalg.norm(u,axis=1,keepdims=True)
    for k in range(1,m):   # (no twist from one point to the next)
        w=u[k-1]-d[k]*(u[k-1]@d[k]); u[k]=w/np.linalg.norm(w)
    v=np.cross(d,u); a=np.linspace(0,2*np.pi,n,endpoint=False); N=(u[:,None]*np.cos(a)[None,:,None]+v[:,None]*np.sin(a)[None,:,None]); P=L[:,None]+N*r; T=[]
    for i in range(m if closed else m-1):
        j=(i+1)%m
        for k in range(n): q=(k+1)%n; T+=[(i*n+k,j*n+k,j*n+q),(i*n+k,j*n+q,i*n+q)]
    P=P.reshape(-1,3); T=outward(P,np.array(T),np.repeat(L,n,0)); sh.add(P,N.reshape(-1,3),T,joint,col,0,**kw)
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
ON=.015      # hair lies on the head up to so far from the skin (m); what stands off farther hangs over the strap
def goggles(P,T,own,lens):
    """cups on the brow and a strap pulled taut round the head: the hull of the head where it runs"""
    skin=T
    if own:   # (the head itself with the hair that lies on it, not a tail or a braid hanging off it: the strap runs under those)
        q=parts(T,len(P)); skin=T[q[T[:,0]]==own_piece(P,T,q)]
    sh=Shell(); yf,yb,zf,zb=.058,.012,.0,-.19; tilt=np.arctan2(yf-yb,zf-zb); up=np.array([0,np.cos(tilt),-np.sin(tilt)]); ah=np.array([0,np.sin(tilt),np.cos(tilt)]); si=np.array([1.,0,0]); c=np.array([0,(yf+yb)/2,(zf+zb)/2])
    n=72; a=np.linspace(0,2*np.pi,n,endpoint=False); D=np.sin(a)[:,None]*si+np.cos(a)[:,None]*ah; half=.0085; ring={}
    for h in(-half,-half/2,0,half/2,half):
        o=np.repeat((c+up*h)[None],n,0); t=rays(P,T,o,D); s=rays(P,skin,o,D) if own else t; r=np.array([x[x<=y.max()+ON].max() if len(y) else np.nan for x,y in zip(t,s)]); g=~np.isnan(r); r=np.interp(a,a[g],r[g],period=2*np.pi)
        # taut: each radius raised to every chord drawn over it (the hull of the ring)
        for _ in range(60):
            q=r.copy()
            for w in(1,2,4,8,16):
                l,m=np.roll(r,w),np.roll(r,-w); q=np.maximum(q,2*l*m*np.cos(w*2*np.pi/n)/(l+m))
            if np.abs(q-r).max()<1e-6: break
            r=q
        ring[h]=r
    lo,hi=ring[-half],ring[half]; lift=np.maximum.reduce([0*lo]+[ring[h]-(lo+(hi-lo)*(h+half)/(2*half)) for h in(-half/2,0,half/2)]); lo,hi=lo+lift+.0018,hi+lift+.0018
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
        cup(sh,o,ax,lens,'head')
    m=at(0.); tube(sh,[m+si*x+ah*(.0065-.35*abs(x)*.2)+up*.001 for x in np.linspace(-.0095,.0095,5)],.0032,CUP,n=8,metal=.7,smooth=.4)
    for s in(-1,1):   # a buckle at the temple
        th=s*1.25; d=np.sin(th)*si+np.cos(th)*ah; p=c+d*(np.interp(th,a,r,period=2*np.pi)+.0012); e=np.cos(th)*si-np.sin(th)*ah; q=[p+e*x+up*y for x,y in((-.006,-.0105),(.006,-.0105),(.006,.0105),(-.006,.0105))]
        tube(sh,np.array(q),.0011,STEEL*.7,True,n=6,metal=.85,smooth=.5)
    return sh,dict(strap_round_cm=round(float(np.linalg.norm(np.roll(pt(r,0),-1,0)-pt(r,0),axis=1).sum()*100),1))
def cup(sh,o,ax,lens,joint):
    lathe(sh,[(.0285,-.010),(.0285,.003),(.0262,.006)],o,ax,joint,n=28,col=RUBBER,metal=.02,smooth=.25)
    lathe(sh,[(.0262,.006),(.0262,.014),(.0250,.0165),(.0222,.0165),(.0215,.0135)],o,ax,joint,n=28,col=[CUP,CUP,CUP*1.3,CUP*.6],edge=[0,.7,.6,0],metal=.6,smooth=.4)
    lathe(sh,[(.0216,.0136),(.0150,.0150),(.0075,.0158),(.0,.0160)],o,ax,joint,n=28,col=lens,metal=.1,smooth=.93)
CLOTH=.013   # a coat of the game's stands off the body it was made on by about so much
def hung(P,T,skin,lens,y0=1.368,lean=27.,x0=.0345):
    """the goggles pulled down: the cups lie at the foot of the throat, over the opening of the coat, and the strap goes from their outer sides up round the neck, inside the hood.
    P: that body at rest (x, up, ahead, from the feet); skin: which triangles are her own neck and not cloth. On the neck's bone, as the mask is"""
    sh=Shell(); t=np.radians(lean); n=np.array([0,np.sin(t),np.cos(t)]); up=np.array([0,np.cos(t),-np.sin(t)]); si=np.array([1.,0,0]); a=np.linspace(0,2*np.pi,24,endpoint=False); base=np.array([0,y0,0.]); hi=[]
    # as deep as the first thing either cup touches lets them lie: skin, or the cloth over it
    for sd in(-1,1):
        o=np.concatenate([base+si*(sd*x0+q*.0285*np.cos(a)[:,None])+up*q*.0285*np.sin(a)[:,None] for q in(.55,1.)])+n*.3
        for K,off in((T[skin],.001),(T[~skin],CLOTH)): hi+=[.3-x.min()+off for x in rays(P,K,o,np.repeat(-n[None],len(o),0)) if len(x)]
    d=max(hi)+.010; C=[]
    for sd in(-1,1): ax=n*.985+si*sd*.17; ax/=np.linalg.norm(ax); o=base+si*sd*x0+n*d; cup(sh,o,ax,lens,'neck'); C.append((o,ax))
    b=np.linspace(-1,1,7); tube(sh,base+n*(d+.008)+si*(b*(x0-.0262))[:,None]+n*(.003*(1-b*b))[:,None],.0032,CUP,n=8,metal=.7,smooth=.4,joint='neck')
    # the strap: the plane through both cups and the nape; at every angle outside the neck, and over the coat's edge as far as that lies near
    F=base+n*(d+.001); B=np.array([0,1.492,-.10]); c=(F+B)/2; ah=(F-B)/np.linalg.norm(F-B); u=np.cross(ah,si); u*=np.sign(u[1]); m=72; q=np.linspace(0,2*np.pi,m,endpoint=False); D=np.sin(q)[:,None]*si+np.cos(q)[:,None]*ah; half=.0085; w=np.minimum(q,2*np.pi-q); R=[]
    for h in(-half,0,half):
        o=np.repeat((c+u*h)[None],m,0); k=np.array([x.max()+.003 if len(x) else 0 for x in rays(P,T[skin],o,D)]); g=np.array([x[x<.115].max()+CLOTH if (x<.115).any() else 0 for x in rays(P,T[~skin],o,D)]); R.append(np.maximum(np.where(k<.115,k,0),np.where(w<1.35,g,0)))
    r=np.max(R,0); e=[]
    for (o,ax) in C: v=o+si*np.sign(o[0])*.0268+ax*.002-c; e.append((np.arctan2(v@si,v@ah)%(2*np.pi),np.hypot(v@si,v@ah)))
    lo_,hi_=sorted(e); on=(q>lo_[0])&(q<hi_[0]); A=np.r_[lo_[0],q[on],hi_[0]]; r=np.r_[lo_[1],np.maximum(r[on],.02),hi_[1]]
    for _ in range(200):      # (taut: every point raised to the chords over it)
        z=r.copy()
        for j in(1,2,4,8):
            for i in range(j,len(A)-j):
                l,g=A[i]-A[i-j],A[i+j]-A[i]
                if l+g<3.0: z[i]=max(z[i],r[i-j]*r[i+j]*np.sin(l+g)/max(r[i-j]*np.sin(l)+r[i+j]*np.sin(g),1e-6))
        if np.abs(z-r).max()<1e-6: break
        r=z
    for _ in range(12): r[1:-1]=np.maximum(r[1:-1],(r[:-2]+2*r[1:-1]+r[2:])/4)      # (and webbing takes no sharp corner)
    for _ in range(3): r[1:-1]=(r[:-2]+2*r[1:-1]+r[2:])/4
    dd=np.sin(A)[:,None]*si+np.cos(A)[:,None]*ah; pt=lambda x,h: c+u*h+dd*x[:,None]; k=len(A); rows=[pt(r-.005,half),pt(r,half*.92),pt(r,-half*.92),pt(r-.005,-half)]
    for j,(X,Y) in enumerate(zip(rows[:-1],rows[1:])):
        Q=np.concatenate([X,Y]); TT=[]
        for i in range(k-1): TT+=[(i,i+1,k+i+1),(i,k+i+1,k+i)]
        TT=outward(Q,np.array(TT),np.tile(c+(0 if j==1 else u*(-.03 if j==0 else .03)),(2*k,1))); sh.add(Q,norms(Q,TT),TT,'neck',WEB if j==1 else WEB*.6,.15 if j!=1 else 0,metal=.02,smooth=.12)
    return sh,dict(before_the_feet_m=np.round(F,3).tolist(),strap_round_cm=round(float(np.linalg.norm(np.diff(pt(r,0),axis=0),axis=1).sum()*100),1),farthest_from_the_neck_cm=round(float(r.max()*100),1))
LEATHER=np.array([.115,.062,.034]); EDGE=np.array([.070,.038,.022]); TIN=np.array([.40,.39,.36]); PAINT=np.array([.62,.50,.30]); HOLE=np.array([.02,.02,.02])
def mask(at=(0.,1.497,.078),down=10.):
    """a dust mask pulled down to the throat of Construction_Male_06 (until 2026-12-31 of Male_Adult_04, 4 mm further back: his face had been dealt again and the mask had not gone with it) as that body stands at rest (x, up, ahead; from the feet): a cup of leather, a tin filter at each side, a tin bridge, the
    sign on its brow, and its straps in under the jacket's collar"""
    sh=Shell(); at=np.array(at); t=np.radians(down); ah=np.array([0,-np.sin(t),np.cos(t)]); up=np.array([0,np.cos(t),np.sin(t)]); si=np.array([1.,0,0]); a,b,D=.056,.050,.047
    def surf(s,th,off=0.):
        x=a*s*np.cos(th); y=b*s*np.sin(th); hi=np.clip(y/b,0,1); x=x*(1-.30*hi**1.3); z=D*np.maximum(0,1-s**2.6)**.62*(1-.18*np.clip(-y/b,0,1))+.006*hi*(1-s)-.030*(x/a)**2
        p=at+np.multiply.outer(x,si)+np.multiply.outer(y,up)+np.multiply.outer(z,ah)
        return p if np.isscalar(off) and off==0 else p+off*nor(s,th)
    def nor(s,th,e=1e-3):
        c=np.maximum(s,.02); A=surf(np.minimum(c+e,1),th)-surf(c-e,th); B=surf(c,th+e)-surf(c,th-e); n=np.cross(A,B); n/=np.maximum(np.linalg.norm(n,axis=-1,keepdims=True),1e-12); return n*np.sign((n@ah+1e-9))[...,None]
    ns,nt=12,40; ss=np.linspace(0,1,ns)**.8; th=np.linspace(0,2*np.pi,nt,endpoint=False); TH,SS=np.meshgrid(th,ss,indexing='ij'); Q=surf(SS.ravel(),TH.ravel()); TT=outward(Q,grid(nt,ns,True),np.tile(at-ah*.05,(len(Q),1)))
    N=norms(Q,TT); w=np.arange(nt)*ns; N[w]=N[w].mean(0)/np.linalg.norm(N[w].mean(0)); v=.5+.5*np.sin(TH.ravel()*7+SS.ravel()*9); sh.add(Q,N,TT,'neck',LEATHER*(.86+.28*v)[:,None],np.where(SS.ravel()>.97,.5,.12*v),.02,.34)
    rim=surf(np.ones(56),np.linspace(0,2*np.pi,56,endpoint=False)); tube(sh,rim,.0034,EDGE,True,metal=.02,smooth=.3); 
    # inside, seen from over it: the same cup a little smaller, dark
    I=surf(SS.ravel(),TH.ravel())-ah*.0025; TI=outward(I,grid(nt,ns,True),np.tile(at-ah*.05,(len(I),1)))[:,[0,2,1]]; sh.add(I,-N,TI,'neck',EDGE*.6,0,.02,.2)
    # a seam down the middle
    for q in (.0,): tube(sh,surf(np.linspace(1,.04,14),np.full(14,-np.pi/2),.0006),.0011,EDGE,n=5,metal=.02,smooth=.3)
    # the filters
    for s in(-1,1):
        tt=np.array(-np.pi/2+s*1.02); p=surf(np.array(.66),tt); n=nor(np.array(.66),tt); n=n+si*s*.35; n/=np.linalg.norm(n); o=p-n*.006
        lathe(sh,[(.0190,.0),(.0190,.0125),(.0178,.0140),(.0150,.0140),(.0142,.0125)],o,n,'neck',n=26,col=[TIN,TIN*1.05,TIN*.9,TIN*.5],edge=[.35,.9,.6,0],metal=.75,smooth=.42)
        lathe(sh,[(.0143,.0126),(.0,.0126)],o,n,'neck',n=26,col=HOLE,metal=.3,smooth=.3)
        u=np.cross(n,up); u/=np.linalg.norm(u); w=np.cross(n,u)
        for k in(-.0072,0,.0072):
            l=np.sqrt(.0142**2-k*k); tube(sh,np.array([o+n*.0131+w*k+u*x for x in np.linspace(-l,l,5)]),.0010,TIN*.8,n=5,metal=.75,smooth=.4)
    # the bridge: a bent strip of tin along the brow's edge
    x=np.linspace(-.62,.62,13); th0=np.pi/2-x; A=surf(np.full(13,.93),th0,.0012); B=surf(np.full(13,.80),th0,.0012); C=np.r_[A,B]; TB=[]
    for i in range(12): TB+=[(i,i+1,14+i),(i,14+i,13+i)]
    TB=outward(C,np.array(TB),np.tile(at-ah*.05,(26,1))); sh.add(C,norms(C,TB),TB,'neck',TIN,.5,.75,.4)
    # the sign on the brow: half a sun and its rays, in a paint gone the colour of sand
    c0=np.array([0.,.0105]); 
    def on(xy,off=.0009):   # a point of the cup under a flat drawing before it
        o=at+si*xy[0]+up*xy[1]+ah*.12; h=rays(Q,TT,o[None],-ah[None])[0]; return o-ah*(h.min()-off)
    r=.0086; f=np.linspace(0,np.pi,13); L=[on(c0+[0,0])]+[on(c0+r*np.array([np.cos(q),np.sin(q)])) for q in f]; Z=np.array(L); TZ=outward(Z,np.array([(0,i,i+1) for i in range(1,13)]),np.tile(at-ah*.05,(len(Z),1))); sh.add(Z,np.tile(ah,(len(Z),1)),TZ,'neck',PAINT,0,.0,.2)
    for q in np.linspace(.12,np.pi-.12,6):
        d=np.array([np.cos(q),np.sin(q)]); e=np.array([-d[1],d[0]])*.0010; k=[on(c0+d*.0106+e),on(c0+d*.0106-e),on(c0+d*.0152-e*.5),on(c0+d*.0152+e*.5)]; K=np.array(k); TK=outward(K,np.array([(0,1,2),(0,2,3)]),np.tile(at-ah*.05,(4,1))); sh.add(K,np.tile(ah,(4,1)),TK,'neck',PAINT,0,.0,.2)
    # the straps: from each side of the cup back round the neck, in under the jacket's collar (what lies behind it is not seen and is not made)
    for sd,q in((1,0.),(-1,np.pi)):
        e=surf(np.array(.97),np.array(q)); g=np.array([sd*.092,1.512,.012]); m=7; u=np.linspace(0,1,m)[:,None]; L=e+(g-e)*u+np.array([sd*.006,0,.006])*np.sin(np.pi*u); h=np.array([0,.0052,0]); W=np.r_[L+h,L-h]; TW=[]
        for i in range(m-1): TW+=[(i,i+1,m+i+1),(i,m+i+1,m+i)]
        TW=outward(W,np.array(TW),np.tile([0,1.51,-.03],(2*m,1))); sh.add(W,norms(W,TW),TW,'neck',EDGE*1.3,.25,.02,.3)
        lathe(sh,[(.0042,.0),(.0042,.0014),(.0,.0020)],surf(np.array(.93),np.array(q+sd*.0)),(L[1]-e)*0+np.array([sd*.8,0,.6]),'neck',n=12,col=TIN,metal=.75,smooth=.45)
    return sh
def own_piece(P,T,q):
    """the piece of the mesh with the forehead on it"""
    t=np.argmin(np.linalg.norm(P[T].mean(1)-np.array([0,.045,.012]),axis=1)); return q[T[t,0]]
def make(Z):
    out=[]
    for who,kind in WHO:
        if kind=='mask': sh=mask(); out.append((who,kind,sh.done(),dict(over_the_feet_m=1.497))); continue
        if kind=='goggles_hung': sh,say=hung(Z[who+'_B'].astype(float),Z[who+'_BT'],Z[who+'_BS'],LENS[who]); out.append((who,kind,sh.done(),say)); continue
        P,T=Z[who+'_P'].astype(float),Z[who+'_T']; sh,say=glasses(P,T) if kind=='glasses' else goggles(P,T,who.startswith('own_'),LENS[who]); out.append((who,kind,sh.done(),say))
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
