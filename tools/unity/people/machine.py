"""machine.py: what the machines among the people are made of (V125: a few of the cast are written as machines, grey plating and a lens where a face would be, and were
drawn as men in office clothes). Plating made over one body of the library from its own surface: shells that each ride one bone, a cased head, a neck of rings, plated
hands; and the sheath under them, that body itself drawn a little thinner, without its head and its collar. Game/Play/MachineShell.cs puts it on.
    python3 tools/unity/people/machine.py            writes Game/Resources/Machine.bytes and says what is in it
In:  tools/unity/people/machine_body.npz: the body Male_Adult_11 as Unity imports it (points, normals, triangles, the four bones and weights of each point, the bones'
     names and bind poses, 2026-12-27).
Frame: x to the body's left hand is minus, y up, z ahead (m), the body as it was bound; triangles turned as Unity's are. Nothing in it is random."""
import gzip,os,struct,sys
import numpy as np
GREY=np.array([.235,.24,.245]); DARK=np.array([.075,.078,.082]); RUB=np.array([.024,.025,.027]); BRASS=np.array([.78,.57,.25]); GLASS=np.array([.012,.016,.02]); STEEL=np.array([.5,.5,.5]); PAINT=np.array([.42,.27,.055]); PRIMER=np.array([.13,.047,.032]); BOX=np.array([.05,.075,.05]); PAPER=np.array([.62,.56,.42]); HIDE=np.array([.085,.045,.025])
class Shell:
    def __init__(s): s.P=[];s.N=[];s.C=[];s.E=[];s.M=[];s.B=[];s.T=[];s.n=0
    def add(s,P,N,T,bone,col,edge=0,metal=.35,smooth=.42,glow=0):
        P=np.asarray(P,float).reshape(-1,3); N=np.asarray(N,float).reshape(-1,3); T=np.asarray(T,int).reshape(-1,3); k=len(P); ones=np.ones(k)
        s.P.append(P); s.N.append(N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)); s.C.append(np.broadcast_to(col,(k,3)).copy()); s.E.append(ones*edge)
        s.M.append(np.c_[ones*metal,ones*smooth,ones*glow]); s.B+= [bone]*k if isinstance(bone,str) else list(bone); s.T.append(T+s.n); s.n+=k
    def done(s): return np.concatenate(s.P),np.concatenate(s.N),np.concatenate(s.C),np.concatenate(s.E),np.concatenate(s.M),s.B,np.concatenate(s.T)
def norms(P,T):
    n=np.zeros_like(P); f=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]])
    for k in range(3): np.add.at(n,T[:,k],f)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
def grid(nu,nv,closed=False):
    T=[]
    for a in range(nu if closed else nu-1):
        for b in range(nv-1):
            p,q=a*nv+b,((a+1)%nu)*nv+b; T+=[(p,q,q+1),(p,q+1,p+1)]
    return np.array(T)
def outward(P,T,away):
    """the triangles turned so that they face away from the points `away` (one per vertex or one)"""
    f=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); c=P[T].mean(1); a=np.broadcast_to(away,P.shape)[T].mean(1)
    T=T.copy(); k=((c-a)*f).sum(1)<0; T[k]=T[k][:,[0,2,1]]; return T
def plate(sh,surf,bone,axis,lift=.006,nu=13,nv=15,corner=5.,col=GREY,rim=.0035,skirt=.012,metal=.35,smooth=.42,seams=()):
    """a shell over surf(u,v,off)->points, u and v in -1..1: a superellipse of an outline, a rolled rim and a skirt going in under it; axis(P)-> the points it stands away from"""
    # rings of the outline: the grid's own lines, the last two close together (the rolled edge)
    def lines(n): x=np.linspace(-1,1,n-2); return np.unique(np.r_[x,-.965,.965])
    U,V=np.meshgrid(lines(nu),lines(nv),indexing='ij'); m=np.maximum(np.abs(U),np.abs(V)); r=(np.abs(U)**corner+np.abs(V)**corner)**(1/corner); k=np.where(r>1e-9,m/np.maximum(r,1e-9),1); u,v=U*k,V*k
    off=np.where(m>.999,lift-rim,lift)
    for (kind,at,w,d) in seams: x=u if kind=='u' else v; off=off-d*np.exp(-((x-at)/w)**2)
    P=surf(u.ravel(),v.ravel(),off.ravel()); T=outward(P,grid(*U.shape),axis(P)); N=norms(P,T); e=(m.ravel()>.999).astype(float)*.8
    c=np.where((np.zeros(len(P),bool)|False)[:,None],DARK,col); 
    sh.add(P,N,T,bone,c,0,metal,smooth); sh.E[-1]=np.maximum(e,0)
    # the skirt: its own points, a hard edge
    nu_,nv_=U.shape; idx=np.arange(nu_*nv_).reshape(nu_,nv_); ring=np.r_[idx[:,0],idx[-1,1:],idx[::-1,-1][1:],idx[0,::-1][1:-1]]
    a=P[ring]; b=surf(u.ravel()[ring],v.ravel()[ring],np.full(len(ring),lift-rim-skirt)); Q=np.concatenate([a,b]); n=len(ring); TT=[]
    for i in range(n): j=(i+1)%n; TT+=[(i,j,n+j),(i,n+j,n+i)]
    TT=outward(Q,np.array(TT),P.mean(0)); sh.add(Q,norms(Q,TT),TT,bone,DARK,0,.3,.3)
def lathe(sh,prof,at,ax,bone,n=24,col=GREY,arc=None,**kw):
    """a turned piece: profile [(radius, along)] about ax from `at`; every step of the profile with an edge of its own"""
    ax=np.array(ax,float); ax/=np.linalg.norm(ax); r=np.cross(ax,[0,1,0] if abs(ax[1])<.9 else [1,0,0]); r/=np.linalg.norm(r); w=np.cross(ax,r); a=np.linspace(0,2*np.pi,n,endpoint=False) if arc is None else np.linspace(*arc,n); d=np.outer(np.cos(a),r)+np.outer(np.sin(a),w)
    for k,((r0,h0),(r1,h1)) in enumerate(zip(prof[:-1],prof[1:])):
        A=np.array(at)+d*r0+ax*h0; B=np.array(at)+d*r1+ax*h1; Q=np.concatenate([A,B]); nr=(h1-h0)*d-(r1-r0)*ax; nr=np.concatenate([nr,nr]); T=[]
        for i in range(n if arc is None else n-1): j=(i+1)%n; T+=[(i,j,n+j),(i,n+j,n+i)]
        T=np.array(T); f=np.cross(Q[T[:,1]]-Q[T[:,0]],Q[T[:,2]]-Q[T[:,0]]); s=(f*nr[T].mean(1)).sum(1)<0; T[s]=T[s][:,[0,2,1]]; good=np.linalg.norm(f,axis=1)>1e-12
        c=col[k] if isinstance(col,list) else col; sh.add(Q,nr,T[good],bone,c,**{q:(v[k] if isinstance(v,list) else v) for q,v in kw.items()})
def block(sh,at,X,Y,Z,half,bone,col=GREY,bev=.25,**kw):
    """a box with bevelled edges: axes X Y Z (unit), half sizes; its under side is left off"""
    X,Y,Z=[np.array(q,float)/np.linalg.norm(q) for q in(X,Y,Z)]; hx,hy,hz=half; b=min(half)*bev*2; at=np.array(at)
    def ring(x,y,z): return [at+X*sx*x+Y*sy*y+Z*z for sx,sy in((-1,-1),(1,-1),(1,1),(-1,1))]
    lo,mid,top=ring(hx,hy,-hz),ring(hx,hy,hz-b),ring(hx-b,hy-b,hz)
    def quad(q,n): P=np.array(q); T=np.array([(0,1,2),(0,2,3)]); f=np.cross(P[1]-P[0],P[2]-P[0]); T=T if f@n>0 else T[:,[0,2,1]]; sh.add(P,np.tile(n,(4,1)),T,bone,col,**kw)
    quad(top,Z); S=[-Y,X,Y,-X]
    for i in range(4): j=(i+1)%4; quad([lo[i],lo[j],mid[j],mid[i]],S[i]); quad([mid[i],mid[j],top[j],top[i]],S[i]+Z)
def around(P,a,b,r0,z=(0,0,1)):
    """points of a limb about the line a-b: how far along (0..1), the angle from `z` (ahead), the radius"""
    ax=(b-a)/np.linalg.norm(b-a); e=np.array(z,float); e=e-ax*(e@ax); e/=np.linalg.norm(e); f=np.cross(ax,e); d=P-a; s=d@ax/np.linalg.norm(b-a); return s,np.arctan2(d@f,d@e),np.hypot(d@e,d@f),ax,e,f
def radius(s,t,r,ns=24,nt=32,s0=-.1,s1=1.1,round_=.5,sm=(1.6,2.2),q=70):
    """a smooth radius over (along, angle), read from the points and drawn towards a round section"""
    G=np.full((ns,nt),np.nan); si=((s-s0)/(s1-s0)*(ns-1)).round().astype(int); ti=((t+np.pi)/(2*np.pi)*nt).round().astype(int)%nt
    for i in range(ns):
        for j in range(nt):
            k=(abs(si-i)<=1)&((abs(ti-j)<=1)|(abs(ti-j)>=nt-1))
            if k.sum()>1: G[i,j]=np.percentile(r[k],q)
    W=(~np.isnan(G)).astype(float); G=np.nan_to_num(G)
    def blur(A,sg,axis,wrap):
        n=int(3*sg)+1; k=np.exp(-.5*(np.arange(-n,n+1)/sg)**2); k/=k.sum(); A=np.pad(A,[(n,n) if a==axis else (0,0) for a in(0,1)],mode='wrap' if wrap else 'edge'); return np.apply_along_axis(lambda x:np.convolve(x,k,'valid'),axis,A)
    g=lambda A: blur(blur(A,sm[0],0,False),sm[1],1,True)
    R=g(G*W)/np.maximum(g(W),1e-6); R=(1-round_)*R+round_*R.mean(1,keepdims=True)
    def f(S,A):
        x=np.clip((S-s0)/(s1-s0)*(ns-1),0,ns-1.001); y=((A+np.pi)/(2*np.pi)*nt)%nt; i=x.astype(int); j=y.astype(int)%nt; p,o=x-i,y-y.astype(int); j1=(j+1)%nt
        return (1-p)*((1-o)*R[i,j]+o*R[i,j1])+p*((1-o)*R[i+1,j]+o*R[i+1,j1])
    return f
def build(P,F,B,names,dom,T):
    sh=Shell(); mine=Shell(); J=lambda k: np.array(B['Bip01 '+k],float); side=np.sign(P[:,0])
    q=6; W=np.array([(i,j,q-i-j) for i in range(q+1) for j in range(q+1-i)],float)/q; Pd=np.einsum('wk,tkc->twc',W,P[T]); FT=F[T]; cx=P[T][:,:,0].mean(1)   # the surface itself, not its corners alone
    def on(fam,s=0,extra=None): k=np.isin(FT,fam).any(1)&((s==0)|(np.sign(cx)==s)); return Pd[k].reshape(-1,3)
    # ---- the head: a casing of its own (the head under it is not drawn)
    H='Bip01 Head'; c=np.array([0,1.688,.022]); h=np.array([.0835,.118,.108])
    a=np.linspace(-np.pi,np.pi,41)[:-1]; b=np.linspace(-np.pi/2,np.pi/2,27); A,Bb=np.meshgrid(a,b,indexing='ij'); pw=lambda x,p: np.sign(x)*np.abs(x)**p
    q=np.stack([pw(np.cos(Bb),.62)*pw(np.sin(A),.62),pw(np.sin(Bb),.62),pw(np.cos(Bb),.62)*pw(np.cos(A),.62)],-1).reshape(-1,3)
    y=q[:,1]; q=q*h; q[:,0]*=1-.13*np.clip(-y,0,1)**1.5-.05*np.clip(y,0,1)**2; q[:,2]*=1-.10*np.clip(-y,0,1)**2; q[:,2]+=.012*np.clip(-y,0,1); q[:,1]+=-.012*np.clip(q[:,2]/h[2],0,1)*np.clip(y,0,1)
    HP=q+c; HT=outward(HP,grid(40,27,True),c); f=np.cross(HP[HT[:,1]]-HP[HT[:,0]],HP[HT[:,2]]-HP[HT[:,0]]); HT=HT[np.linalg.norm(f,axis=1)>1e-10]
    HN=norms(HP,HT); HN[np.abs(q[:,1])>h[1]*.995]=np.array([0,1,0])*np.sign(q[np.abs(q[:,1])>h[1]*.995][:,1:2])
    sh.add(HP,HN,HT,H,GREY,0,.35,.46)
    def face(x,yy):   # the casing's front at (x, y)
        k=np.argmin(((HP[:,:2]-np.array([x,yy]))**2).sum(1)+(HP[:,2]<c[2])*9); return HP[k,2]
    # the eye: a barrel, its ring, the glass sunk in it
    ex,ey=0.0,1.706; ez=face(ex,ey)
    lathe(sh,[(.050,-.02),(.050,.006),(.046,.010),(.040,.010),(.040,.022),(.037,.025),(.031,.025),(.031,.012)],(ex,ey,ez),(0,-.03,1),H,32,[DARK,DARK,DARK,STEEL*.55,STEEL*.7,STEEL*.7,RUB],metal=[.4,.4,.4,.8,.8,.8,.1],smooth=[.4,.4,.4,.55,.6,.6,.3],edge=[0,.7,0,0,.8,0,0])
    n=32; a=np.linspace(0,2*np.pi,n,endpoint=False); rr=[.031,.024,.015,.007]; pts=[np.array([ex,ey,ez+.0195])]; 
    for r in rr[::-1]: pts+=[np.array([ex+r*np.cos(t),ey+r*np.sin(t),ez+.012+.0075*(1-(r/.031)**2)]) for t in a]
    G=np.array(pts); GT=[(0,1+i,1+(i+1)%n) for i in range(n)]
    for k in range(3): GT+=[t for i in range(n) for t in((1+k*n+i,1+(k+1)*n+i,1+(k+1)*n+(i+1)%n),(1+k*n+i,1+(k+1)*n+(i+1)%n,1+k*n+(i+1)%n))]
    GT=outward(G,np.array(GT),np.array([ex,ey,ez-.2])); sh.add(G,norms(G,GT),GT,H,GLASS,0,0,.95,1.)
    for i in range(6):
        t=i*np.pi/3; q0,q1=[np.array([ex+R_*np.cos(t+d_),ey+R_*np.sin(t+d_),0]) for R_,d_ in((.0095,0),(.026,.95))]
        for q in(q0,q1): q[2]=ez+.0208-.0075*((q[0]-ex)**2+(q[1]-ey)**2)/.031**2
        w_=np.cross(q1-q0,[0,0,1.]); w_=w_/np.linalg.norm(w_)*.0006; QQ=np.array([q0-w_,q1-w_,q1+w_,q0+w_]); sh.add(QQ,np.tile([0,0,1.],(4,1)),outward(QQ,np.array([(0,1,2),(0,2,3)]),np.array([ex,ey,ez-.2])),H,np.array([.05,.06,.07]),0,0,.6,1.)
    # a hood over it, small eyes beside it, the grille it speaks through, discs at the sides, vents behind, a seam's band round the casing
    for prof in([(.0560,-.03),(.0560,.034),(.0525,.034),(.0525,-.03)],):
        ax=np.array([0,-.03,1.]); rr_=np.cross(ax/np.linalg.norm(ax),[0,1,0]); lathe(sh,prof,(ex,ey+.001,ez),ax,H,25,GREY,arc=(np.pi+np.radians(12),2*np.pi-np.radians(12)),metal=.35,smooth=.42,edge=[0,.8,0])
    HG=HP.reshape(40,27,3); NG=HN.reshape(40,27,3)
    for j in(10,30):   # the casing's seam, over the crown from side to side
        for lo,hi in((2,25),):
            A=HG[j,lo:hi]; Dv=(HG[(j+1)%40,lo:hi]-HG[(j-1)%40,lo:hi]); Dv/=np.maximum(np.linalg.norm(Dv,axis=1,keepdims=True),1e-9); n_=NG[j,lo:hi]; Q=np.concatenate([A-Dv*.0011+n_*.0005,A+Dv*.0011+n_*.0005]); k=hi-lo; TT=[]
            for i in range(k-1): TT+=[(i,i+1,k+i+1),(i,k+i+1,k+i)]
            sh.add(Q,np.concatenate([n_,n_]),outward(Q,np.array(TT),c),H,RUB,0,.1,.2)
    for x,yy,r in((-.056,1.664,.0075),(-.056,1.644,.005),(.056,1.664,.005)): lathe(sh,[(r+.003,-.01),(r+.003,.003),(r,.003),(r,-.002),(0,-.001)],(x,yy,face(x,yy)),(np.sign(x)*.35,0,1),H,14,[DARK,DARK,RUB,GLASS],metal=.2,smooth=[.4,.4,.3,.9])
    for i in range(5):
        yy=1.628-i*.0095; block(sh,(0,yy,face(0,yy)+.0005),(1,0,0),(0,1,0),(0,0,1),(.030-.002*i,.0026,.0030),H,RUB,metal=.1,smooth=.25)
    for s in(-1,1):
        lathe(sh,[(.040,-.012),(.040,.006),(.035,.011),(.022,.011),(.020,.007),(0,.007)],(s*(h[0]-.003),1.690,.012),(s,0,0),H,28,[DARK,DARK,GREY,DARK,DARK],metal=.45,smooth=.45,edge=[0,.7,0,.4,0])
    for i in range(4): yy=1.725-i*.016; block(sh,(0,yy,c[2]-h[2]*.985),(1,0,0),(0,1,0),(0,0,-1),(.034,.0035,.003),H,RUB,metal=.1,smooth=.25)
    # ---- the neck: rings
    n0,n1=J('Neck')+[0,-.075,.002],J('Head')+[0,.012,.006]
    for i in range(9):
        t=i/8; at=n0*(1-t)+n1*t; r=.066-.008*t; lathe(sh,[(r-.012,-.0085),(r,-.0045),(r,.0045),(r-.012,.0085)],at,n1-n0,'Bip01 Head' if t>.6 else 'Bip01 Neck',26,RUB if i%2 else RUB*1.9,metal=.1,smooth=.34)
    # ---- the trunk
    zc=lambda y: np.interp(y,[.85,1.0,1.2,1.35,1.5],[.012,.016,.012,.004,-.008]); Pt=on(['Torso','Shoulder']); d=Pt-np.c_[np.zeros(len(Pt)),Pt[:,1],zc(Pt[:,1])]
    th,r=np.arctan2(d[:,0],d[:,2]),np.hypot(d[:,0],d[:,2]); y0,y1=.80,1.52; Rt=radius((Pt[:,1]-y0)/(y1-y0),th,r,ns=30,nt=40,s0=0,s1=1,round_=.12,sm=(1.6,1.6),q=80)
    def trunk(t0,wt,ya,yb,taper=0):
        def s(u,v,off):
            y=(ya+yb)/2+v*(yb-ya)/2; t=t0+u*wt*(1+taper*v); r=Rt((y-y0)/(y1-y0),t)+off; return np.c_[r*np.sin(t),y,zc(y)+r*np.cos(t)]
        return s
    axis=lambda Q: np.c_[np.zeros(len(Q)),Q[:,1],zc(Q[:,1])]
    S2,S1,S0,PV=['Bip01 '+k for k in('Spine2','Spine1','Spine','Pelvis')]; dg=np.radians
    for s in(-1,1):
        plate(sh,trunk(s*dg(37),dg(34),1.265,1.462,-.10),S2,axis,.010,15,15,6,seams=[('v',-.35,.035,.003)])              # the chest, either side of the plate's line
        plate(sh,trunk(np.pi-s*dg(38),dg(35),1.235,1.470,-.06),S2,axis,.009,15,17,6,seams=[('v',.1,.035,.003)])           # the shoulder blades
        plate(sh,trunk(s*dg(90),dg(17),1.21,1.335,0),S2,axis,.006,9,9,4,DARK)                                            # under the arms
    plate(sh,trunk(0,dg(24),1.170,1.262,.15),S1,axis,.009,13,9,5); 
    for s in(-1,1): plate(sh,trunk(s*dg(58),dg(30),1.140,1.222,0),S1,axis,.007,13,9,5,DARK); plate(sh,trunk(s*dg(128),dg(34),1.120,1.215,0),S1,axis,.007,13,9,5)
    for k,(ya,yb) in enumerate(((1.105,1.160),(1.045,1.098))): plate(sh,trunk(0,dg(44),ya,yb,0),S0,axis,.007,15,7,5,GREY if k==0 else DARK)
    for s in(-1,1): plate(sh,trunk(np.pi-s*dg(50),dg(40),1.035,1.108,0),S0,axis,.007,15,9,5,DARK)
    plate(sh,trunk(0,dg(40),.930,1.030,.10),PV,axis,.009,15,11,5); plate(sh,trunk(np.pi,dg(52),.905,1.022,-.05),PV,axis,.009,17,13,5)
    for s in(-1,1): plate(sh,trunk(s*dg(84),dg(33),.945,1.028,0),PV,axis,.010,13,11,5,DARK)
    # the assessor's plate, brass, on the left breast
    x0=-.072; pt=trunk(np.arctan2(x0,.12),0,1.37,1.372)(np.zeros(1),np.zeros(1),np.array([.0125]))[0]; nn=np.array([-.38,.12,1]); nn/=np.linalg.norm(nn); yy=np.array([0,1,-.12]); yy-=nn*(yy@nn)
    block(sh,pt,np.cross(yy,nn),yy,nn,(.030,.020,.0022),S2,BRASS,edge=.0,metal=1.,smooth=.62); 
    for i in range(3): block(sh,pt+nn*.0022+yy/np.linalg.norm(yy)*(.010-.010*i),np.cross(yy,nn),yy,nn,(.021-.006*(i==2),.0016,.0006),S2,BRASS*.25,metal=.6,smooth=.3)
    # what the assessor who travels has of its own: a door in its chest for its papers, one shoulder in a city's old yellow, one forearm of another make, a case of files bolted to its back
    plate(mine,trunk(dg(35),dg(20),1.292,1.432,0),S2,axis,.0150,13,13,9,BOX*1.6,seams=[('v',.80,.03,.0025)])
    def spot(t,y,off): return trunk(t,0,y-.001,y+.001)(np.zeros(1),np.zeros(1),np.array([off]))[0],np.array([np.sin(t),.10,np.cos(t)])/np.hypot(1,.1)
    def fit(t,y,off,half,col,up=(0,1,0),**k): o_,n_=spot(t,y,off); u_=np.array(up,float); u_-=n_*(u_@n_); u_/=np.linalg.norm(u_); block(mine,o_,np.cross(u_,n_),u_,n_,half,S2,col,**k)
    for y in(1.330,1.392): fit(dg(54.5),y,.0155,(.006,.013,.0055),STEEL*.5,edge=.5,metal=.8,smooth=.5)      # hinges
    fit(dg(18),1.360,.0165,(.0075,.012,.0045),BRASS,edge=.3,metal=1.,smooth=.6); fit(dg(35),1.4285,.0120,(.030,.006,.0060),RUB,metal=.1,smooth=.2)   # the latch, the slot
    for k,(t,y,a_) in enumerate(((31,1.441,.05),(35.5,1.446,-.04),(39,1.438,.09))): fit(dg(t),y,.0100+.0022*k,(.019,.013,.0006),PAPER*(1-.12*k),up=(a_,1,0),metal=0,smooth=.1)
    yb_=np.linspace(1.19,1.43,9); zb=min((trunk(np.pi+dg(q_),0,y-.001,y+.001)(np.zeros(1),np.zeros(1),np.array([.0115]))[0][2]) for y in yb_ for q_ in(-24,-12,0,12,24)); half=np.array([.098,.122,.031]); o_=np.array([0,1.312,zb-half[2]-.006]); X_,Y_,Z_=np.array([-1.,0,0]),np.array([0,1.,0]),np.array([0,0,-1.])
    block(mine,o_,X_,Y_,Z_,tuple(half),S2,BOX,edge=.5,metal=.3,smooth=.35); block(mine,o_+[0,.052,0],X_,Y_,Z_,(half[0]+.0015,.0025,half[2]+.0015),S2,RUB,metal=.1,smooth=.2)
    for s in(-1,1):
        block(mine,o_+[s*.052,0,0],X_,Y_,Z_,(.011,half[1]+.003,half[2]+.003),S2,HIDE,metal=0,smooth=.3); block(mine,o_+[s*.052,.030,-half[2]-.004],X_,Y_,Z_,(.014,.010,.002),S2,BRASS*.8,edge=.3,metal=1.,smooth=.55)
        block(mine,o_+[s*.060,-.03,half[2]+.004],X_,Y_,Z_,(.012,.05,.012),S2,DARK,edge=.3,metal=.5,smooth=.4)
        for u_ in(-1,1): block(mine,o_+[s*(half[0]-.010),u_*(half[1]-.010),0],X_,Y_,Z_,(.0125,.0125,half[2]+.002),S2,STEEL*.35,edge=.6,metal=.8,smooth=.45)
    na=np.array([0,0,-.004]); n=40; a=np.linspace(0,2*np.pi,n,endpoint=False); Q=on(['Torso','Shoulder','UpperArm','Neck']); qd=Q-na; qa,qr=np.arctan2(qd[:,0],qd[:,2]),np.hypot(qd[:,0],qd[:,2])
    def top(r0):   # how high the shoulders stand at this distance from the neck, all round
        y=np.empty(n)
        for i,t in enumerate(a): k=(np.abs((qa-t+np.pi)%(2*np.pi)-np.pi)<.16)&(np.abs(qr-r0)<.010)&(Q[:,1]<1.535); y[i]=np.percentile(Q[k,1],92) if k.any() else np.nan
        y=np.interp(a,np.r_[a[~np.isnan(y)]-2*np.pi,a[~np.isnan(y)],a[~np.isnan(y)]+2*np.pi],np.tile(y[~np.isnan(y)],3)); g=np.exp(-.5*(np.arange(-6,7)/2.)**2); return np.convolve(np.r_[y[-6:],y,y[:6]],g/g.sum(),'valid')
    ya,yb=top(.114),top(.098); yb=np.maximum(yb,ya); R=[(.116,ya-.010),(.114,ya+.006),(.108,.6*ya+.4*yb+.011),(.096,yb+.015),(.085,yb+.017),(.080,yb+.010),(.077,yb-.045),(.004,yb-.050)]
    ring=[np.c_[r*np.sin(a),y,na[2]+r*np.cos(a)] for r,y in R]
    for k,(A_,B_) in enumerate(zip(ring[:-1],ring[1:])):
        Qr=np.concatenate([A_,B_]); TT=[]
        for i in range(n): j=(i+1)%n; TT+=[(i,j,n+j),(i,n+j,n+i)]
        TT=np.array(TT); fn=np.cross(Qr[TT[:,1]]-Qr[TT[:,0]],Qr[TT[:,2]]-Qr[TT[:,0]]); want=np.array([np.sin(a),0*a,np.cos(a)]).T*(1 if k<4 else -1)+[0,.8 if k<6 else 9,0]; want=np.concatenate([want,want]); w_=(fn*want[TT].mean(1)).sum(1)<0; TT[w_]=TT[w_][:,[0,2,1]]
        sh.add(Qr,norms(Qr,TT),TT,S2,[DARK,GREY,GREY,GREY,DARK,RUB,RUB*.6][k],[0,.4,0,0,.3,0,0][k],.35,.42)
    for t0 in(0,np.pi): plate(sh,trunk(t0,dg(92),.835,.915,0),PV,axis,.014,25,7,40,RUB*1.7,smooth=.3,metal=.1)
    # ---- the limbs: a shell each on its own bone, whole round but for a gap behind
    def limb(fam,a,b,bone,s,cuts,ahead=(0,0,1),rd=.6,qu=70,into=None):
        sa,ta,ra,ax,e,f=around(on(fam,s),a,b,0,ahead); R=radius(sa,ta,ra,round_=rd,q=qu); L=np.linalg.norm(b-a)
        for (t0,wt,s0,s1,col,l,kw) in cuts:
            def surf(u,v,off,t0=t0,wt=wt,s0=s0,s1=s1):
                S=(s0+s1)/2+v*(s1-s0)/2; t=t0+u*wt; r=R(S,t)+off; return a+np.outer(S*L,ax)+(r*np.cos(t))[:,None]*e+(r*np.sin(t))[:,None]*f
            plate(into or sh,surf,bone,lambda Q: a+np.outer((Q-a)@ax,ax),l,**{'nu':15,'nv':15,'col':col,**kw})
        return R,ax,e,f,L
    for s,S in((-1,'L'),(1,'R')):
        ua,fa,ha=J(S+' UpperArm'),J(S+' Forearm'),J(S+' Hand'); out=np.array([s*.7,.7,0]); q=[dg(x) for x in(0,88,180,85,66,60)]
        R,ax,e,f,L=limb(['UpperArm'],ua,fa,f'Bip01 {S} UpperArm',s,[(q[0],q[1],.30,.86,GREY,.006,dict(seams=[('v',.62,.05,.0025)])),(q[2],q[3],.36,.82,DARK,.005,{})],out)
        # the shoulder: a dome over the joint
        Rd=.083
        def dome(u,v,off,ua=ua,ax=ax,e=e,f=f): t=u*dg(80); w=v*dg(50)+dg(18); r=(Rd-.006+off); n=(np.cos(w)*np.cos(t))[:,None]*e+(np.cos(w)*np.sin(t))[:,None]*f*1.05-np.sin(w)[:,None]*ax*-1; return ua-ax*.004-e*.012+n*r[:,None]
        plate(sh,dome,f'Bip01 {S} UpperArm',lambda Q,ua=ua:ua,.008,17,15,4,seams=[('v',.45,.05,.0025)])
        if s==-1: plate(mine,dome,f'Bip01 {S} UpperArm',lambda Q,ua=ua:ua,.0105,17,15,4,PAINT,seams=[('v',.45,.05,.0025)],metal=.15,smooth=.33)
        limb(['Forearm'],fa,ha,f'Bip01 {S} Forearm',s,[(0,dg(92),.17,.90,GREY,.006,dict(seams=[('v',-.6,.045,.0025),('v',.7,.045,.0025)])),(np.pi,dg(80),.24,.88,DARK,.005,{})],out)
        if s==1: limb(['Forearm'],fa,ha,f'Bip01 {S} Forearm',s,[(0,dg(92),.17,.90,PRIMER,.0085,dict(metal=.12,smooth=.24,seams=[('v',-.6,.045,.0025),('v',.7,.045,.0025)]))],out,into=mine)
        el=lambda u,v,off,fa=fa: fa+( (np.cos(v*dg(52))*np.cos(u*dg(62)))[:,None]*out/np.linalg.norm(out)*1.0+(np.cos(v*dg(52))*np.sin(u*dg(62)))[:,None]*np.array([0,0,1.])+np.sin(v*dg(52))[:,None]*((ha-fa)/np.linalg.norm(ha-fa)))*(.049+off)[:,None]-np.array([0,0,.012])
        plate(sh,el,f'Bip01 {S} Forearm',lambda Q,fa=fa:fa,.004,11,11,3.5,DARK)
        th_,ca,fo=J(S+' Thigh'),J(S+' Calf'),J(S+' Foot'); ahead=np.array([s*.25,0,1])
        limb(['Thigh','Shin'],th_,ca,f'Bip01 {S} Thigh',s,[(0,dg(80),.22,.83,GREY,.007,dict(nv=19,seams=[('v',.70,.035,.003),('u',0,.03,.0018)])),(np.pi,dg(78),.30,.80,DARK,.006,{})],ahead,.10,90)
        limb(['Shin','Thigh'],ca,fo,f'Bip01 {S} Calf',s,[(0,dg(84),.17,.86,GREY,.007,dict(nv=19,seams=[('v',-.72,.035,.003)])),(np.pi,dg(82),.18,.80,DARK,.007,{})],ahead,.25,88)
        kq=on(['Thigh','Shin'],s); ah=ahead/np.linalg.norm(ahead); kd=kq-ca; kr=np.percentile((kd@ah)[(np.abs(kd[:,1])<.03)&(np.abs(kd@np.cross([0,1,0],ah))<.03)],90)+.002
        kn=lambda u,v,off,ca=ca,kr=kr: ca+np.array([0,.004,.006])+((np.cos(v*dg(56))*np.cos(u*dg(66)))[:,None]*ahead/np.linalg.norm(ahead)+(np.cos(v*dg(56))*np.sin(u*dg(66)))[:,None]*np.array([1,0,-s*.25])/np.hypot(1,.25)+np.sin(v*dg(56))[:,None]*np.array([0,1.,0]))*(np.array(kr)+off)[:,None]
        plate(sh,kn,f'Bip01 {S} Calf',lambda Q,ca=ca:ca,.006,13,13,3.5,GREY)
        # the feet: a cap over the toes, a plate over the instep, a cup round the heel, shaped from the shoe's own section
        foot=(F=='Foot')&(side==s); Pf=on(['Foot'],s); toe=J(S+' Toe0'); yaw=np.arctan2(toe[0]-fo[0],toe[2]-fo[2]); fz=np.array([np.sin(yaw),0,np.cos(yaw)]); fx=np.array([np.cos(yaw),0,-np.sin(yaw)]); o=np.array([fo[0],0,fo[2]]); lx,lz,ly=(Pf-o)@fx,(Pf-o)@fz,Pf[:,1]
        zs=np.linspace(lz.min()+.006,lz.max()-.004,18); near=[np.abs(lz-z)<.016 for z in zs]; sm=lambda a: np.convolve(np.pad(a,2,mode='edge'),[.1,.2,.4,.2,.1],'valid')
        x0_,x1_,hi=[sm(np.array([np.percentile(v[k],p) for k in near])) for v,p in((lx,3),(lx,97),(ly,96))]; hi=np.minimum(hi,.105); zt=np.hypot(toe[0]-fo[0],toe[2]-fo[2])
        def shoe(z0,z1,wu=78,tip=0.):
            def g(u,v,off):
                z=(z0+z1)/2+v*(z1-z0)/2; a0,a1,h_=np.interp(z,zs,x0_),np.interp(z,zs,x1_),np.interp(z,zs,hi); t=u*dg(wu); return o+np.outer((a0+a1)/2+((a1-a0)/2+off)*np.sin(t)**1,fx)+np.outer(z+tip*off*np.maximum(v,0),fz)+np.outer(.022+(h_-.022+off)*np.maximum(np.cos(t),0)**.62,[0,1,0])
            return g
        mid=lambda Q: np.c_[np.full(len(Q),(o+fx*np.mean((x0_+x1_)/2))[0]),np.zeros(len(Q)),Q[:,2]]
        plate(sh,shoe(zt+.012,zs[-1]+.002,80,1.),f'Bip01 {S} Toe0',mid,.005,13,11,5,GREY)
        plate(sh,shoe(.052,zt+.002,74),f'Bip01 {S} Foot',mid,.005,13,9,5,DARK)
        hz=lz.min()+.045; hc=o+fz*hz+fx*np.interp(hz,zs,(x0_+x1_)/2); hw=(np.interp(hz,zs,x1_)-np.interp(hz,zs,x0_))/2
        def heel(u,v,off): t=np.pi+u*dg(98); y=.052+v*.030; return hc+np.outer((hw+off)*np.sin(t),fx)+np.outer((.045+off)*np.cos(t),fz)+np.outer(y,[0,1,0])
        plate(sh,heel,f'Bip01 {S} Foot',lambda Q,hc=hc: np.c_[np.full(len(Q),hc[0]),Q[:,1],np.full(len(Q),hc[2])],.004,15,7,5,GREY)
        # ---- the hands: a plate on the back, a small one on every joint
        kn1=[J(f'{S} Finger{i}') for i in range(1,5)]; mc=np.mean(kn1,0); al=mc-ha; al/=np.linalg.norm(al); ac=kn1[0]-kn1[3]; ac-=al*(ac@al); ac/=np.linalg.norm(ac); up=np.cross(al,ac); up*=np.sign(up@np.array([s*.6,1,0]))
        hk=np.isin(F,['Hand'])&(side==s); hd=(P[hk]-mc)@up; block(sh,(ha*.42+mc*.58)+up*(np.percentile(hd,88)+.002),ac,al,up,(.033,.036,.004),f'Bip01 {S} Hand',GREY,edge=.12)
        for i in range(5):
            js=[J(f'{S} Finger{i}'),J(f'{S} Finger{i}1'),J(f'{S} Finger{i}2')]; tip=js[2]+(js[2]-js[1])*.8
            for k,(p0,p1) in enumerate(zip(js,js[1:]+[tip])):
                if i==0 and k==0: continue
                d=p1-p0; l=np.linalg.norm(d); d/=l; bone=f'Bip01 {S} Finger{i}'+('' if k==0 else str(k)); u2=up if i else np.cross(d,np.cross(ac*.8+up*.6,d)); u2=u2-d*(u2@d); u2/=np.linalg.norm(u2); w=.0075-.0008*k+(.002 if i==0 else 0)
                block(sh,(p0+p1)/2+u2*(.0078-.0006*k),np.cross(d,u2),d,u2,(w,l*.40,.0028),bone,GREY if k!=1 else DARK,edge=.12)
    X=extras(HP,HN,c,h,(ex,ey,ez)); X['files']=mine.done(); return sh.done(),X
def extras(HP,HN,c,h,eye):
    """what one of them has and another not: the lens cracked across, a hairline in it, a cap"""
    ex,ey,ez=eye; H='Bip01 Head'; out={}
    def crack(lines,w,col):
        sh=Shell()
        for L in lines:
            L=np.array(L,float); z=ez+.0202-.0075*((L**2).sum(1)/.031**2); Q=np.c_[L[:,0]+ex,L[:,1]+ey,z]; D=np.gradient(L,axis=0); D/=np.linalg.norm(D,axis=1,keepdims=True); nrm=np.c_[-D[:,1],D[:,0],0*z]*(w*np.linspace(1,.45,len(L)))[:,None]
            k=len(L); P=np.concatenate([Q-nrm,Q+nrm]); T=[]
            for i in range(k-1): T+=[(i,i+1,k+i+1),(i,k+i+1,k+i)]
            sh.add(P,np.tile([0,0,1.],(2*k,1)),outward(P,np.array(T),np.array([ex,ey,ez-.2])),H,col,0,0,.35,0)
        return sh.done()
    m=1e-3; out['cracked']=crack([[(-28*m,9*m),(-19*m,5*m),(-11*m,6*m),(-3*m,1*m),(6*m,2*m),(15*m,-6*m),(27*m,-9*m)],[(-3*m,1*m),(-6*m,-9*m),(-4*m,-17*m),(-9*m,-26*m)],[(6*m,2*m),(9*m,12*m),(16*m,18*m),(18*m,23*m)],[(-11*m,6*m),(-13*m,15*m),(-10*m,24*m)],[(-6*m,-9*m),(3*m,-15*m),(6*m,-24*m)]],.00055,np.array([.55,.58,.6]))
    out['hairline']=crack([[(-20*m,20*m),(-12*m,12*m),(-6*m,8*m),(2*m,-2*m),(5*m,-9*m),(12*m,-16*m)]],.0004,np.array([.4,.43,.45]))
    sh=Shell(); CAP=np.array([.105,.108,.112]); n=40; a=np.linspace(0,2*np.pi,n,endpoint=False); y0=1.768
    # the band follows the casing at that height; the crown stands a little over it and sags behind
    def ring(y,off): 
        k=np.abs(HP[:,1]-y)<.012; t=np.arctan2(HP[k,0],HP[k,2]-c[2]); r=np.hypot(HP[k,0],HP[k,2]-c[2]); o=np.argsort(t); return np.interp(a,(t[o])%(2*np.pi) if 0 else np.r_[t[o]-2*np.pi,t[o],t[o]+2*np.pi],np.r_[r[o],r[o],r[o]])+off
    R0=ring(y0,.007); rows=[(y0-.004,R0-.002),(y0,R0+.002),(y0+.022,R0+.003),(y0+.026,R0+.013),(y0+.040,R0+.014),(y0+.054,R0*.93),(y0+.060,R0*.72),(y0+.0615,R0*.36),(y0+.062,R0*.02)]
    P=[]
    for y,r in rows: P.append(np.c_[r*np.sin(a),y-.010*(1-np.cos(a))/2*(y>y0+.024)+.0010*np.sin(5*a+y*90)*(y>y0+.024),c[2]+r*np.cos(a)])
    P=np.concatenate(P); T=[]
    for q in range(len(rows)-1):
        for i in range(n): j=(i+1)%n; T+=[(q*n+i,q*n+j,(q+1)*n+j),(q*n+i,(q+1)*n+j,(q+1)*n+i)]
    T=outward(P,np.array(T),c+[0,.05,0]); sh.add(P,norms(P,T),T,H,CAP,0,0,.12)
    # the peak
    u=np.linspace(-1,1,17); v=np.linspace(0,1,6); U,V=np.meshgrid(u,v,indexing='ij'); t=U*np.radians(58); rr=np.interp(t%(2*np.pi),np.r_[a,2*np.pi],np.r_[R0,R0[0]])+.002+V*.046*np.sqrt(np.maximum(1-(np.abs(U)**2.6),0)); y=y0+.006-.030*V*np.sqrt(np.maximum(1-U**2,0))*.55-.004*U**2
    Q=np.stack([rr*np.sin(t),y,c[2]+rr*np.cos(t)],-1).reshape(-1,3); G=grid(17,6)
    for d,s in((0,1),(-.003,-1)):
        q=Q+[0,d,0]; TT=outward(q,G,np.array([0,-s*9.,c[2]])); f=np.cross(q[TT[:,1]]-q[TT[:,0]],q[TT[:,2]]-q[TT[:,0]]); TT=TT[np.linalg.norm(f,axis=1)>1e-10]; sh.add(q,norms(q,TT),TT,H,CAP*.8,0,0,.2)
    out['cap']=sh.done(); return out

THIN=.006   # how much thinner the sheath is than the body (m), so that no plate's edge meets it
def sheath(P,N,F,T,names,idx,w):
    """the body under the plating: without its head, its eyes and its collar, a little thinner, one dark stuff; the shoes a shade lighter"""
    hide=np.isin(F,['Head','Neck','None'])[T].any(1)|((P[T][:,:,1]>1.45)&(np.hypot(P[T][:,:,0],P[T][:,:,2]+.004)<.100)).all(1); T=T[~hide]; keep=np.unique(T); new=np.full(len(P),-1); new[keep]=np.arange(len(keep)); T=new[T]
    thin=np.where(np.isin(F,['Foot','Finger','Hand']),0,THIN)[:,None]; Q=(P-N*thin)[keep]; n=N[keep]; k=len(keep)
    return (Q,n,np.where(np.isin(F,['Foot'])[keep][:,None],DARK*.7,RUB*1.2),np.zeros(k),np.tile([0,.3,0],(k,1)),(idx[keep],w[keep]),T)
def bones(B,k,names):
    if isinstance(B,tuple): return B
    bi=np.zeros((k,4),int); bi[:,0]=[names.index(b) for b in B]; return bi,np.tile([1.,0,0,0],(k,1))
def whole(a,b,names):
    k=len(a[0]); A,Bb=bones(a[5],k,names),bones(b[5],len(b[0]),names); return tuple(np.concatenate([a[i],b[i]]) for i in range(5))+((np.concatenate([A[0],Bb[0]]),np.concatenate([A[1],Bb[1]])),np.concatenate([a[6],b[6]+k]))
def pack(pieces,names,bind):
    """"MCH1", the bones' bind poses (column by column), then piece by piece its name, its points (place, normal, colour's square root and bare edge, metal, smoothness, glass,
    four bones and their weights in 255ths) and its triangles"""
    o=[b'MCH1',struct.pack('<i',len(bind)),np.asarray(bind,'<f4').tobytes(),struct.pack('<i',len(pieces))]
    for name,(P,N,C,E,M,B,T) in pieces:
        k=len(P)
        bi,bw=bones(B,k,names)
        w=np.round(bw/bw.sum(1,keepdims=True)*255).astype(int); w[np.arange(k),w.argmax(1)]+=255-w.sum(1); bi=np.where(w>0,bi,0)
        q=lambda a: np.clip(np.round(np.asarray(a)*255),0,255).astype(np.uint8)
        o+=[struct.pack('<B',len(name)),name.encode(),struct.pack('<ii',k,T.size),np.asarray(P,'<f4').tobytes(),np.clip(np.round(N*127),-127,127).astype(np.int8).tobytes(),np.c_[q(np.sqrt(C)),q(E)].tobytes(),q(M).tobytes(),bi.astype(np.uint8).tobytes(),w.astype(np.uint8).tobytes(),np.asarray(T,'<u2').tobytes()]
        assert k<65536
    return gzip.compress(b''.join(o),9,mtime=0)
def pieces(b):
    names=[str(x) for x in b['names']]; F=np.array([str(x) for x in b['part']]); B={k:v for k,v in zip([str(x) for x in b['bone_names']],b['bones'])}
    R,X=build(b['P'],F,B,names,None,b['T']); return names,[('body',whole(sheath(b['P'],b['N'],F,b['T'],names,b['idx'],b['w']),R,names))]+[(k,X[k]) for k in('cracked','hairline','cap','files')]
if __name__=='__main__':
    here=os.path.dirname(os.path.abspath(__file__)); b=np.load(os.path.join(here,'machine_body.npz')); names,ps=pieces(b); d=pack(ps,names,b['bind'])
    out=os.path.join(here,'../../../unity/Assets/SecondFace/Game/Resources/Machine.bytes'); open(out+'.tmp','wb').write(d); os.replace(out+'.tmp',out)
    print('Machine.bytes',len(d),'bytes;',', '.join(f'{n} {len(p[0])} points {len(p[6])} triangles' for n,p in ps))
