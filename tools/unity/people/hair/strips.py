"""The strands' textures, worked out from what the hair is: a three-strand braid, a two-strand twist, a loc and a cornrow as lengths that
repeat, and coils for the short cuts' edge. Colour with its own light and shade, alpha for the edge. All strips repeat every 256 px."""
import numpy as np, cv2
rng=np.random.default_rng(7)
def noise(h,w,sy,sx,seed):
    r=np.random.default_rng(seed); a=r.standard_normal((h*3,w*3)).astype(np.float32)
    b=np.tile(r.standard_normal((h,w)).astype(np.float32),(3,3)); b=cv2.GaussianBlur(b,(0,0),sigmaX=max(sx,.01),sigmaY=max(sy,.01)); b=b[h:2*h,w:2*w]; return (b-b.mean())/b.std()
def plait(kind,W=128,H=256,ss=3):
    """height, which strand, across it, for every texel"""
    w,h=W*ss,H*ss; y,x=np.mgrid[0:h,0:w]; X=(x+.5)/w*2-1; t=(y+.5)/h
    n=3 if kind in('braid','cornrow') else 2
    if kind=='braid': a,b,r=.50,.26,.42
    elif kind=='cornrow': a,b,r=.44,.24,.40
    else: a,b,r=.40,.40,.52
    best=np.full(X.shape,-9.); U=np.zeros_like(X); K=np.zeros(X.shape,int); S=np.zeros_like(X)
    for k in range(n):
        ph=2*np.pi*(t+k/n)
        if n==3: cx=a*np.sin(ph); cz=b*np.sin(2*ph); dx=a*np.cos(ph)*2*np.pi
        else: cx=a*np.sin(ph); cz=b*np.cos(ph); dx=a*np.cos(ph)*2*np.pi
        sl=dx*(W/2)/H; c=1/np.sqrt(1+sl**2)               # the strand's lean across the strip
        u=(X-cx)*c/r; z=np.where(np.abs(u)<1,cz+r*.9*np.sqrt(np.clip(1-u*u,0,1)),-9)
        m=z>best; best[m]=z[m]; U[m]=u[m]; K[m]=k; S[m]=np.arctan(sl)[m]
    return X,t,best,U,K,S
def shade(kind,base=(24,17,14),lit=(112,86,70),W=128,H=256,ss=3,fuzz=.5):
    if kind=='loc':
        w,h=W*ss,H*ss; y,x=np.mgrid[0:h,0:w]; X=(x+.5)/w*2-1; edge=.80+.07*noise(h,1,14*ss,.01,3)[:,:1]
        u=X/edge; z=np.sqrt(np.clip(1-u*u,0,1)); lump=noise(h,w,7*ss,9*ss,4)*.10+noise(h,w,2.2*ss,2.2*ss,5)*.05
        fib=noise(h,w,3.2*ss,.8*ss,6)*.6+noise(h,w,1.1*ss,1.1*ss,8)*.6
        Z=z+lump*(z>0); inside=np.abs(u)<1
    else:
        X,t,Z,u,K,Sl=plait(kind,W,H,ss); h,w=X.shape; inside=Z>-5
        fib=np.zeros_like(X)
        for k in range(3):
            m=K==k; f=noise(h,512,46*ss,1.5,20+k); q=((u*.5+.5)*330+90).astype(int)%512; g=noise(h,512,18*ss,.8,40+k)
            yy=np.mgrid[0:h,0:w][0]; fib[m]=(f[yy,q]*.6+g[yy,q]*.6)[m]
    Zs=np.where(inside,Z,-.6)
    Zt=np.tile(Zs.astype(np.float32),(3,1)); gy,gx=[g[h:2*h] for g in np.gradient(cv2.GaussianBlur(Zt,(0,0),1.2*ss))]; gx*=w/2; gy*=w/2
    n=np.stack([-gx,-gy,np.ones_like(gx)*1.0],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)
    L=np.array([-.25,-.55,.8]); L=L/np.linalg.norm(L); dif=np.clip(n@L,0,1)
    zr=(Zs-Zs[inside].min())/(Zs[inside].max()-Zs[inside].min()); ao=np.clip(zr*1.35,0,1)**.8
    v=(.12+.55*dif*ao+.22*ao)*(1+.30*np.clip(fib,-2,2)); hi=np.clip(dif,0,1)**10*ao*(.55+.35*np.clip(fib,-1,2.2))
    v=np.clip(v*.62+hi*.55,0,1.15)[...,None]
    col=np.array(base)*(.35+.9*v)+(np.array(lit)-np.array(base))*np.clip(v-.30,0,1)**1.25*1.15
    al=(inside*1.0).astype(np.float32)
    # stray hairs past the edge
    st=np.zeros((h*3,w),np.float32); r=np.random.default_rng(11)
    for i in range(int(90*fuzz*(2.2 if kind=='loc' else 1))):
        s=r.choice([-1,1]); y0=r.uniform(h,2*h); x0=(w/2)*(1+s*r.uniform(.55,.8)); L_=r.uniform(8,26)*ss; an=r.uniform(-.9,.9); cur=r.uniform(-.12,.12)/ss
        p=[(x0,y0)]; a_=an
        for j in range(14): a_+=cur*L_/6; p.append((p[-1][0]+s*np.cos(a_)*L_/14,p[-1][1]+np.sin(a_)*L_/14+.4*L_/14))
        cv2.polylines(st,[np.array(p,np.float32).round().astype(np.int32)],False,float(r.uniform(.5,1)),1,cv2.LINE_AA)
    st=st[:h]+st[h:2*h]+st[2*h:]; al=np.maximum(al,np.clip(st,0,1)*.9)
    col=np.where(inside[...,None],col,np.array(base)*1.15)
    col=cv2.resize(np.clip(col,0,255).astype(np.float32),(W,H),interpolation=cv2.INTER_AREA); al=cv2.resize(al.astype(np.float32),(W,H),interpolation=cv2.INTER_AREA)
    return col,al
def coils(W,H,n,size=(5,11),base=(22,16,13),lit=(104,80,65),seed=3,depth=None,tile=True,ss=2):
    """tight coils seen from outside: n little springs laid over one another, the deep ones dark"""
    r=np.random.default_rng(seed); w,h=W*ss,H*ss; im=np.zeros((h,w,3),np.float32)+np.array(base)*.35; al=np.zeros((h,w),np.float32)
    order=np.sort(r.uniform(0,1,n))
    for d in order:
        x,y=r.uniform(0,w),r.uniform(0,h); R=r.uniform(*size)*ss*.5; el=r.uniform(.45,1); an=r.uniform(0,180); a0=r.uniform(0,360); turns=r.uniform(200,420)
        dr=r.uniform(-1,1,2)*R*1.4; m=26; tt=np.linspace(0,1,m); ang=np.radians(a0+turns*tt); ca,sa=np.cos(np.radians(an)),np.sin(np.radians(an))
        ex,ey=np.cos(ang)*R,np.sin(ang)*R*el; px=x+ex*ca-ey*sa+dr[0]*tt; py=y+ex*sa+ey*ca+dr[1]*tt
        lum=(.18+.82*d**1.6)*(.45+.55*np.clip(np.sin(ang-1.2),0,1)); c=np.array(base)*(.5+.6*d)
        for ox in ((0,-w,w) if tile else (0,)):
            for oy in ((0,-h,h) if tile else (0,)):
                if px.max()+ox<0 or px.min()+ox>w or py.max()+oy<0 or py.min()+oy>h: continue
                pts=np.stack([px+ox,py+oy],-1); 
                for j in range(m-1):
                    cc=c+(np.array(lit)-c)*lum[j]*.55; cv2.line(im,tuple(int(v) for v in pts[j]),tuple(int(v) for v in pts[j+1]),tuple(float(v) for v in cc),max(1,ss//2+ (1 if d>.6 else 0)),cv2.LINE_AA)
                cv2.polylines(al,[pts.round().astype(np.int32)],False,1.,max(1,ss),cv2.LINE_AA)
    return cv2.resize(im,(W,H),interpolation=cv2.INTER_AREA),cv2.resize(al,(W,H),interpolation=cv2.INTER_AREA)
def fringe(W=320,H=384,seed=5,base=(22,16,13),lit=(104,80,65),ss=2,n=2100,size=(9,20)):
    """a card of coils standing off the scalp: thick at its foot, open at its top (the card's v: foot below)"""
    r=np.random.default_rng(seed); w,h=W*ss,H*ss; im=np.zeros((h,w,3),np.float32)+np.array(base)*.6; al=np.zeros((h,w),np.float32); top=noise(1,w,.01,26*ss,seed)[0]*.05*h
    it=[]
    for i in range(n):
        x=r.uniform(.04,.96)*w; e=min(x,w-x)/w; hh=(h*.80+top[int(x)])*np.clip(e*7,0,1)**.5; y=h-r.uniform(0,1)**.75*hh; it.append((r.uniform(),x,y,(h-y)/max(hh,1)))
    for d,x,y,q in sorted(it):
        R=r.uniform(*size)*ss*.5*(1-.25*q); el=r.uniform(.4,1); an=r.uniform(0,180); a0=r.uniform(0,360); turns=r.uniform(260,620); up=r.uniform(.2,1.5)*R; sd=r.uniform(-.8,.8)*R
        tt=np.linspace(0,1,34); ang=np.radians(a0+turns*tt); ca,sa=np.cos(np.radians(an)),np.sin(np.radians(an)); ex,ey=np.cos(ang)*R*(1-.35*tt),np.sin(ang)*R*el*(1-.35*tt)
        pts=np.stack([x+ex*ca-ey*sa+sd*tt,y+ex*sa+ey*ca-up*tt],-1); lum=(.15+.85*d**1.4)*(.4+.6*np.clip(np.sin(ang-1.2),0,1)); c=np.array(base)*(.55+.6*d)
        for j in range(33):
            cc=c+(np.array(lit)-c)*lum[j]*.55; cv2.line(im,tuple(int(v) for v in pts[j]),tuple(int(v) for v in pts[j+1]),tuple(float(v) for v in cc),ss,cv2.LINE_AA)
        cv2.polylines(al,[pts.round().astype(np.int32)],False,1.,ss,cv2.LINE_AA)
    under=np.tile(coils(320,192,3800,size=(9,20),seed=seed+40)[0],(2,1,1)); under=cv2.resize(under,(w,h)); im=np.where(al[...,None]>.05,im*1.0,under)
    return cv2.resize(im,(W,H),interpolation=cv2.INTER_AREA),cv2.resize(al,(W,H),interpolation=cv2.INTER_AREA)
if __name__=='__main__':
    out=[]
    for k in('braid','twist','loc','cornrow'):
        c,a=shade(k); bg=np.full_like(c,150); q=c*a[...,None]+bg*(1-a[...,None]); out.append(np.tile(q,(2,1,1)))
    c,a=coils(256,256,2600); out.append(np.tile(c,(2,2,1))[:512,:400]); c,a=fringe(); q=c*a[...,None]+150*(1-a[...,None]); out.append(cv2.copyMakeBorder(q,0,512-384,0,0,cv2.BORDER_CONSTANT,value=(150,150,150)))
    im=np.concatenate(out,1); cv2.imwrite('strips.png',cv2.resize(im[...,::-1],None,fx=1.2,fy=1.2))
