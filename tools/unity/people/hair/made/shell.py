"""shell.py <out npz> [seed]: long loose hair, laid the way hair artists build it: first the outside shape as one calm surface over a true skull (how far it stands off at each height, how wide it falls, where it ends), then the locks along
that surface, from the parting down, in three depths: a dense one near the skin, a middle one, the outer one; then a few single ones. LOOSE = json (lengths in mm, heights over the eyes). layers.py stays for short, choppy cuts.
(owner, 2026-12-30: "study proportions ... before just attempting to brute force it": the shape is held against the numbers in grey before a hair is drawn.)"""
import os,sys,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from hairline import *
from scipy.spatial import cKDTree
WORK=os.environ['HAIR_WORK']+'/'; G=dict(meet=179,part=20,whorl=122,open=60,reach=62,off=13,root=3.5,side=2,jaw=2,low=-9,backlow=-17,front=-122,back=-165,ragged=12,wave=4.5,length=78,loose=.35,step=(17,16,15),wide=(32,28,25),seg=(30,24,21),strays=10,tuck=0,frame=4,rim=10,uneven=1.2,lift=42,tile=.085,cap=26,capend=-62,hair=5.,face=11,top=26,topend=-40,over=2.4,under=52,fore=-7,curtain=0,sway=-.12,cend=10,behind=7.,rows=14,blunt=0.,ridge=0.,gap=.9,rimw=0.,lining=0.,layer=0.,drape=0.,baby=0,zig=0.,fly=0,round=0.,sink=0.,deep=0.,lie=0.,slip=0.,hang=.72,clear=3.); G.update(json.loads(os.environ.get('LOOSE','{}'))); assert not G['slip'] or G['slip']<=-40,'slip: hair that lies on the skull goes with the skull (its nape showed as a dark slab, run 52890477057)'; g=type('G',(),G)
rng=np.random.default_rng(int(sys.argv[2]) if len(sys.argv)>2 else 5); nrm=lambda v:v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9); sm=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1)); mix=lambda a,b,t:a+(b-a)*t; AX=75.
D_=np.load(WORK+'head.npz'); body=np.where(D_['mi']==0)[0]; bp=D_['P'][D_['T'][body]]; body=body[(bp[:,:,2].min(1)>-330)&(np.abs(bp[:,:,0]).max(1)<230)]
def cloud(P_,T_,n):      # points on a skin, with the way it faces
    a,b,c=[P_[T_[:,i]] for i in range(3)]; no=np.cross(b-a,c-a); ar=np.linalg.norm(no,axis=1); r=np.random.default_rng(1); i=r.choice(len(T_),n,p=ar/ar.sum()); u=np.sqrt(r.random((n,1))); v=r.random((n,1)); return a[i]*(1-u)+b[i]*u*(1-v)+c[i]*u*v,nrm(no)[i]
bq,bn=cloud(D_['P'],D_['T'][body],60000); hq,hn=cloud(P,T[H&~hair],60000); SQ,SN=np.r_[bq,hq],np.r_[bn,hn]; out_=lambda:(SN*nrm((SQ-[0,AX,0])*[1,1,0])).sum(1)
if np.median(out_())<0: SN=-SN
ly_=np.r_[np.ones(len(bq),bool),np.zeros(len(hq),bool)]&((out_()>.1)|(SN[:,2]>.25)); LQ,LN=SQ[ly_],SN[ly_]; kl=cKDTree(LQ)      # what long hair can lie on: the tops of the shoulders too
up_=out_()>.15; SQ,SN=SQ[up_],SN[up_]; kb=cKDTree(SQ)      # (only skin that faces outward: a scrap that looks inward threw the locks 5 cm off the cheek)
def clear(p,gap):      # out of the skin and off it, level and away from the axis
    for _ in range(6):
        d,i=kb.query(p,distance_upper_bound=26); ok=np.isfinite(d); h=np.full(len(p),99.); h[ok]=((p[ok]-SQ[i[ok]])*SN[i[ok]]).sum(1); w=nrm((p-[0,AX,0])*[1,1,0]); p=p+w*np.clip(gap-h,0,9)[:,None]
    return p
def rest(x):      # how far a point stands off the clothes, and the way they face there
    d,i=kl.query(x,k=10); n=nrm(LN[i].mean(-2)); return ((x-LQ[i].mean(-2))*n).sum(-1),n
def liedown(p,gap,ae,ph):      # lie=<degrees from the face up to which hair falls before the shoulder; [her right, her left] when the two sides differ>: hair that comes down on a shoulder lies over it and falls on, before or behind her, as long as it was; without it such a lock ends at the collar
    h,_=rest(p); hit=np.where((p[:,2]<-85)&(h<gap))[0]
    if not len(hit) or hit[0]<4: return p
    j=hit[0]; left=np.linalg.norm(np.diff(p[j-1:],axis=0),axis=1).sum(); x=p[j-1].copy(); v=nrm(p[j-1]-p[j-4]); w=[*p[:j]]; s=-1. if abs(np.degrees(ae))<(g.lie if np.isscalar(g.lie) else g.lie[int(ae>0)]) else 1.; q=0.; on=1.
    while q<left:
        v=nrm(.6*v+.4*nrm(np.array([.8*g.wave*6.283/g.length*np.sin(ph+q*6.283/g.length),on*s*(.45+.75*sm((25-abs(abs(np.degrees(ae))-105))/18)),-1.]))); y=x+v*6
        for _ in range(3): h1,n1=rest(y[None]); y=y+n1[0]*max(0.,gap-h1[0])
        on=float(sm((gap+7-h1[0])/6)*sm((n1[0,2]-.12)/.35))      # (carried on only while it lies on something that slopes; then it hangs)
        v=nrm(y-x); q+=6; x=y; w.append(y)
    return np.array(w)
def flat(x):      # square to the skull's surface, not to its middle: near the forehead the two differ by 20 degrees and every lock's front edge stood 5 mm up
    d=nrm(x-K.C); t1=nrm(np.cross(d,[0,1.,.01])); t2=np.cross(d,t1); q=lambda e:e*f(e)[:,None]; n=np.cross(q(nrm(d+.09*t1))-q(nrm(d-.09*t1)),q(nrm(d+.09*t2))-q(nrm(d-.09*t2))); n=nrm(n); return n*np.sign((n*d).sum(1,keepdims=True))
skull=lambda d:f(d); az=lambda p:np.arctan2(p[...,0],-(p[...,1]-AX))      # 0 = the face, 180 = the back
aa=np.radians(np.arange(-180,181,3)); 
def level(a,z=0.):      # how far the skull stands from the axis at a height
    lo,hi=np.full(np.shape(a),20.),np.full(np.shape(a),150.)
    for _ in range(26): m=(lo+hi)/2; Y=np.stack([np.sin(a)*m,AX-np.cos(a)*m,np.full(np.shape(a),float(z))],-1)-K.C; r=np.linalg.norm(Y,axis=-1); i=r<f((Y/r[...,None]).reshape(-1,3)).reshape(r.shape); lo=np.where(i,m,lo); hi=np.where(i,hi,m)
    return lo
R0=level(aa,8.); R0=np.maximum(R0,np.interp(np.abs(np.degrees(aa)),[0,55,80,180],[70,78,76,70]))
def fall(a,z,dep):      # the surface below the ears: distance from the axis; dep 1 = outer, 0 = near the skin
    b=sm((np.abs(np.degrees(a))-85)/70); s=np.interp(-z,[-20,10,45,90,150,190],[0,0,g.side,g.jaw,g.low,g.low-3]); k=np.interp(-z,[-20,10,60,150,190],[0,0,-4,g.backlow,g.backlow-3])+np.interp(-z,[118,150,200,260],[0,.35*g.drape,g.drape,1.25*g.drape]);      # (drape: hair past the collar rests on the back, which stands that much farther out than the neck)
    inner=np.interp(-z,[0,60,120,190],[4,11,17,15]); return np.interp(a,aa,R0)+g.off+mix(s,k,b)-(1-dep)*inner
wh=np.array([4.,g.whorl]); fr=None
def rootdir(x,y):      # the place on the skull over (x,y)
    lo,hi=0.,160.
    for _ in range(30): m=(lo+hi)/2; Y=np.array([x,y,m+22])-K.C; r=np.linalg.norm(Y); lo,hi=(m,hi) if r<f((Y/r)[None])[0] else (lo,m)
    return nrm(np.array([x,y,lo+22])-K.C)
e0=edge(np.radians(-90.)) if callable(globals().get('edge')) else .9; ys=np.linspace(-6,60,67); fy=next((y for y in ys if rootdir(g.part,y)[2]*f(rootdir(g.part,y)[None])[0]+K.C[2]<=200 and rootdir(g.part,y)[2]*f(rootdir(g.part,y)[None])[0]+K.C[2]>=72),6.)
_t=np.radians(np.linspace(-140,-40,201)); _d=ray(edge(_t),_t); _l=K.C+_d*f(_d)[:,None]; fy=float(_l[np.abs(_l[:,0]-g.part).argmin(),1])+g.behind      # the parting begins behind her own hairline
V=[];F=[];U=[];N=[];n0=0; count=0; pa=lambda y:g.part+(wh[0]-g.part)*sm((y-fy)/(wh[1]-fy))+g.zig*(np.sin(y*.42)+.6*np.sin(y*.93+1))*sm((y-fy)/9)*sm((wh[1]-y)/25)      # the parting runs from the brow to the whorl
def lock(s,sd,dep,wide,seg,k,zend,jit=0.,r0=None,ae=None,back=.34,rise=None,only=False,und=None):      # s: 0 at the brow, 1 at the whorl and round it
    global n0,count
    if r0 is not None: pass
    elif s<=1: y=mix(fy+2,wh[1],s); r0=rootdir(pa(y)+sd*(mix(-g.gap,-1.2,sm((s-.10)/.30)) if only else .4 if dep>.9 else 5+6*(1-dep)),y)
    else: r0=rootdir(wh[0]+sd*6*np.cos((s-1)*1.5)*(1-2*(s-1) if only and dep>.9 else 1),wh[1]+3+5*(s-1))
    free=ae is None; ae=ae if ae is not None else sd*np.radians(mix(g.open+(4 if dep<.5 else 0),179,np.clip(s/1.5,0,1)**.92)+jit); ae=sd*max(abs(ae),np.radians(g.open+9)) if g.top and free and dep<1.1 else ae; zt=10.; Rt=fall(np.array([ae]),np.array([zt]),dep)[0]; e=np.array([np.sin(ae)*Rt,AX-np.cos(ae)*Rt,zt]); u1=nrm(e-K.C); uc=nrm(nrm(r0+u1)+np.array([0,back*(1-np.clip(s,0,1)),.20])); uc=nrm(uc+.42*sm((s-.75)/.5)*nrm(np.cross(r0,u1-r0))) if g.curtain and s>.75 else uc      # (hair leaves the whorl in a turn, not as the spokes of a star)
    t=np.linspace(0,1,40)[:,None]; d=nrm(nrm(r0)*(1-t)**2+2*uc*t*(1-t)+u1*t**2); arc=np.r_[0,np.cumsum(np.arccos(np.clip((d[1:]*d[:-1]).sum(1),-1,1)))*95]; r_=g.root*mix(.4,1,dep)+(.5*(count%3) if dep>.9 else 0) if rise is None else rise; up=r_+(g.off*mix(.25,1,dep)+0-r_)*sm(arc/g.lift)+(0 if only else rng.normal(0,g.uneven))*(dep>.9)*sm((arc-35)/70); p=K.C+d*(f(d)+up)[:,None]
    w=sm((38-p[:,2])/28)[:,None]*sm(t*2.2-.6); a_=az(p); Ra=fall(a_,p[:,2],dep); q=np.stack([np.sin(a_)*Ra,AX-np.cos(a_)*Ra,p[:,2]],1); p=p*(1-w)+q*w
    zz=np.arange(p[-1,2]-6,zend,-6.); 
    if len(zz): az_=np.unwrap(np.r_[a_[-1],np.full(len(zz),ae)])[1:]; cur=np.radians(g.tuck)*sm((zz[0]-zz)/120)*-sd; Rz=fall(ae+cur*0,zz,dep); p=np.r_[p,np.stack([np.sin(ae+cur)*Rz,AX-np.cos(ae+cur)*Rz,zz],1)]
    al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; ln=al[-1]
    tt=nrm(np.gradient(p,axis=0)); oo=nrm(np.where(p[:,2:3]<25,(p-[0,AX,0])*[1,1,.0],p-K.C)); sdv=nrm(np.cross(tt,oo)); ph=ae*2.1+(0 if only else rng.normal(0,g.loose))+dep*1.3; am=((.7 if g.curtain else .3) if only else 1)*g.wave*mix(.6,1,dep)*sm((al-60)/110)*rng.uniform(.75,1.2); th_=6.283*al/(g.length*rng.uniform(.94,1.08))+ph
    p=p+sdv*(am*np.sin(th_))[:,None]+oo*(am*(.62 if only or not g.curtain else .40-.10*(1-dep))*np.sin(th_+1.35))[:,None]-(0 if only or not g.curtain else 1.)*oo*((2.2+1.5*g.sink+(max(0,g.uneven-1.6) if g.sink else 0))*sm((p[:,2]-g.topend-6)/20))[:,None]; p=p if only or not g.deep else p-oo*(g.deep*max(0,1-dep)*sm((40-p[:,2])/25)*sm((al-20)/30))[:,None]; bel=p[:,2]<62; bel&=al>30; b4=p.copy(); p[bel]=clear(p[bel],2.2+5.5*dep); p=liedown(p,g.clear+5.*dep,ae,ph) if g.lie else p; b4=p.copy() if g.lie else b4; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))] if g.lie else al; off9=np.where((np.linalg.norm(p-b4,axis=1)>(26 if g.drape and np.abs(p[np.argmin(p[:,2]),0])<84 and p[np.argmin(p[:,2]),1]>120 else 8))&(p[:,2]<-100))[0]; p=p[:max(8,off9[0])] if len(off9) and not only else p; al=al[:len(p)]      # (a lock the shoulder stands in the way of ends there: pushed on, its tip stood out sideways by 4 cm)
    p[:,:]=np.where((al>12)[:,None],np.stack([np.convolve(np.pad(p[:,j],2,'edge'),[.1,.2,.4,.2,.1],'valid') for j in range(3)],1),p); al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; ln=al[-1]
    if only: return p
    Q=max(4,int(round(ln/seg)))+1; gg=np.linspace(0,ln,Q); x=np.stack([np.interp(gg,al,p[:,j]) for j in range(3)],1); tx=nrm(np.gradient(x,axis=0)); hz=sm((x[:,2:3]-15)/35); o=nrm(nrm((x-[0,AX,0])*[1,1,.0])*(1-hz)+flat(x)*hz); hl,nl=rest(x) if g.lie else (0,0); wl=(sm((24-hl)/12)*sm((-80-x[:,2])/22))[:,None] if g.lie else 0; o=nrm(o*(1-wl)+nl*wl) if g.lie else o; o=nrm(o-tx*(o*tx).sum(1,keepdims=True)); a=np.cross(tx,o); tw=-sd*g.tile*sm(gg/45.)*(1-.6*sm((gg-90)/90.))+(rng.normal(0,.10)+rng.normal(0,.20)*(gg/ln)**2)*sm((gg-20)/80.);      # laid like tiles, each front edge under the lock before it: they never cross on the crown
    tw=tw[:,None]; a=a*np.cos(tw)+o*np.sin(tw); o=nrm(np.cross(a,tx)); W=wide*rng.uniform(.85,1.12)*mix(1,.74,(gg/ln)**1.6)*mix(.86,1,sm(gg/28.))/2
    und=g.under if und is None else und
    if g.top and dep<1.1: x=x-o*(3.4*sm((x[:,2]-und+42)/36.))[:,None]      # single locks come out from under the joined crown; above its edge they are not built: they would only cut through it
    c=np.linspace(-1,1,3); vv=(x[:,None]+a[:,None]*(c[None,:,None]*W[:,None,None])-o[:,None]*((c**2)[None,:,None]*W[:,None,None]*np.maximum(W/190.,.32*sm((gg-55)/100.))[:,None,None])).reshape(-1,3); i_=np.array([[r*3+q for q in range(2)] for r in range(Q-1)]).ravel(); fa=np.r_[np.c_[i_,i_+1,i_+4],np.c_[i_,i_+4,i_+3]]; m=np.cross(vv[fa[0,1]]-vv[fa[0,0]],vv[fa[0,2]]-vv[fa[0,0]])@o[0]; fa=fa if m>0 else fa[:,::-1]
    fa=fa[vv[:,2][fa].max(1)<(und if dep<1.1 else g.under+6)] if g.top and (dep<1.1 or dep>1.2) else fa      # (loose strands too: high on the crown they stood off it, and light came through between)
   
    uv=np.stack([np.broadcast_to((k+.5+c*.49)/6,(Q,3)),np.broadcast_to((1-gg/ln*(1-g.blunt*(k<4)))[:,None],(Q,3))],-1).reshape(-1,2); nn=nrm(np.repeat(nrm(x-K.C),3,0)*.45+np.repeat(o,3,0)*.65+np.tile(c,Q)[:,None]*np.repeat(a,3,0)*.34); V.append(vv); F.append(fa+n0); U.append(uv); N.append(nn); n0+=len(vv); count+=1
    lo=np.repeat(x[:,2],3)[fa].max(1)<24      # seen from inside too, below the temples, where one looks under the hair beside the face
    if dep<.9 or abs(np.degrees(ae))<100:
        if lo.any(): V.append(vv-np.repeat(o,3,0)*.25); F.append(fa[lo][:,::-1]+n0); U.append(uv); N.append(-nn); n0+=len(vv)
# the hair over the crown as one joined sheet a side, from the hairline to the whorl: under the locks nothing gapes and no edge of a card shows at the parting
tq=np.radians(np.linspace(-90-g.reach,-90+g.reach,241)); dq=ray(edge(tq)+(g.hair-(g.hair+1.5)*np.clip(np.abs(tq+np.pi/2)/np.radians(g.reach),0,1)**2)/MM,tq); lq=K.C+dq*f(dq)[:,None]; tl=pa(fy)
TOPS=[]
def sheet(sd,dep,cols,end,rise,over,col,mm,rows,shift):
    global n0
    j=np.where((lq[:,0]-tl)*sd>.5)[0]; j=j[np.argsort(-np.abs(lq[j,0]-tl))]; al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(lq[j],axis=0),axis=1))]; nf_=0 if (g.top and not over) or g.curtain else 9; col_=[]      # (under a joined crown no columns off the forehead: they came out in front of it as dark chips)
    for q_ in np.linspace(0,1 if g.top else .97,nf_): a_=int(np.abs(lq[:,0]-tl).argmin()) if g.top and q_>.99 else j[min(len(j)-1,int(np.searchsorted(al_,q_*al_[-1])))]; col_.append(lock(0.,sd,dep,0,0,0,end,r0=dq[a_],ae=sd*np.radians(g.open-3+shift+q_*13),back=.62*(.45+.55*q_),rise=rise*.5,only=True))
    for s in 1.5*np.linspace(0,1,cols)**1.35 if g.curtain and over else ():      # curtain: her loose hair falls from the parting over the corners of the forehead and past the cheek, so the front edge runs along the strands and not across them, and her hairline shows by the parting alone
        k_=sm(s/.30); col_.append(lock(s,sd,mix(.62,dep,sm(s/.22)),0,0,0,mix(g.front+g.cend,end+(14*np.sin(s*17+sd)+9*np.sin(s*41+2*sd)),k_),ae=sd*np.radians(mix(g.curtain,g.meet,np.clip(s/1.5,0,1)**.92)),back=mix(g.sway,.34,sm(s/.45)),rise=rise,only=True))
    for s in () if g.curtain and over else np.linspace(.0,1.5,cols): col_.append(lock(s,sd,dep,0,0,0,end+(10*np.sin(s*17+sd) if over else 0),ae=sd*np.radians(max(g.open+11+shift,mix(g.open,179,np.clip(s/1.5,0,1)**.92))),rise=rise,only=True))
    R_=rows; X=[]
    for p in col_: a_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; X.append(np.stack([np.interp(np.linspace(0,1,R_)**1.0*a_[-1],a_,p[:,q]) for q in range(3)],1))
    X=np.array(X); C_=len(X); w_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(X[:,R_//2],axis=0),axis=1))]/mm; tri_=np.abs((w_%2)-1); u_=np.clip((col+.5+(tri_-.5)*.62)/6,0,1)
    if over:      # no fold where the part that comes off the forehead meets the part that comes off the parting
        for _ in range(4): X[1:-1]=mix(X[1:-1],X[:-2]*.25+X[1:-1]*.5+X[2:]*.25,sm(np.linspace(0,1,R_)*7)[None,:,None])
    if over:
        al_=np.linspace(0,1,R_)[None,:,None]; ii=np.arange(C_)[:,None,None]; X=X+nrm(X-K.C)*over*mix(.55 if not g.ridge else .15,1,sm(al_*4))+nrm(X-K.C)*g.ridge*sm(al_*5)*(np.sin(ii*1.9+sd+2.2*al_)+.6*np.sin(ii*3.1+2*sd-1.7*al_))      # (ridge: locks lie higher and lower beside one another; a crown without them is a cap)
        TOPS.append(X.copy())
    i_=(np.arange(C_-1)[:,None]*R_+np.arange(R_-1)).ravel(); fa=np.r_[np.c_[i_,i_+1,i_+R_+1],np.c_[i_,i_+R_+1,i_+R_]]; vv=X.reshape(-1,3); fn=np.cross(vv[fa[:,1]]-vv[fa[:,0]],vv[fa[:,2]]-vv[fa[:,0]]); fa=fa if (fn*(vv[fa[:,0]]-K.C)).sum()>0 else fa[:,::-1]
    nn=np.zeros_like(vv); fn=np.cross(vv[fa[:,1]]-vv[fa[:,0]],vv[fa[:,2]]-vv[fa[:,0]]); [np.add.at(nn,fa[:,q],fn) for q in range(3)]; nn=nrm(nrm(nn)*.6+nrm(vv-K.C)*.4)
    if over:      # strip beside strip, each from another lock of the sheet and another height: mirrored, the picture made eyes like wood grain; a seam between two strips is one more strand
        cu=[0]; [cu.append(q) for q in range(1,C_) if w_[q]-w_[cu[-1]]>=1 or q==C_-1]; ks=[3,0,2]; g_=np.arange(C_*R_).reshape(C_,R_)
        for q,(a_,b_) in enumerate(zip(cu[:-1],cu[1:])):
            c_=np.arange(a_,b_+1); ix=g_[c_].ravel(); t_=(w_[c_]-w_[a_])/max(w_[b_]-w_[a_],1e-6); rd_=2*t_-1; r_=np.linspace(0,1,R_); fr_=a_<nf_-2; k=3 if fr_ else ks[(q+(sd>0))%3]; vt=.999 if fr_ else (.915 if k!=3 else .985)-rng.uniform(0,.05 if float(os.environ.get('CURL','0').split(',')[0])==0 else .012); t_=t_-.5; t_=np.where(t_<0,t_*1.24,t_*.70) if g.curtain and a_==0 else t_*.70;      # (only the dense middle of the lock: its sides are loose strands, and light came through between two strips along the outline of the head)
            uv=np.stack([np.repeat((k+.5+t_*.80*sd)/6,R_),np.tile(vt*(1-r_*rng.uniform(.93,.98)),len(c_))],1)
            f_=(np.arange(len(c_)-1)[:,None]*R_+np.arange(R_-1)).ravel(); f_=np.r_[np.c_[f_,f_+1,f_+R_+1],np.c_[f_,f_+R_+1,f_+R_]]; v_=vv[ix]; m_=np.cross(v_[f_[:,1]]-v_[f_[:,0]],v_[f_[:,2]]-v_[f_[:,0]]); f_=f_ if (m_*(v_[f_[:,0]]-K.C)).sum()>0 else f_[:,::-1]; V.append(v_); F.append(f_+n0); U.append(uv); n8=nn[ix]
            if g.round:      # each strip is lit as a round lock and its two edges lie a little lower: one smooth surface with stripes painted on it is a helmet, whatever the picture on it (four readers)
                la=nrm(np.gradient(X,axis=0))[c_].reshape(-1,3); kk=np.repeat(rd_,R_)*np.tile(sm(r_*7),len(c_)); q5=np.random.default_rng(500+q+(sd>0)*50).uniform(.65,1.2); n8=nrm(n8+la*(kk*g.round*q5)[:,None]); V[-1]=v_-nn[ix]*(g.sink*q5*kk**2)[:,None]
            N.append(n8); n0+=len(v_)
        if g.rimw and g.curtain:      # single strands before the front edge, on the way from the edge down to the skin: cut off along a dense lock the edge is the rim of a hood
            for off,lift_,k in ((0.,.35,4),(.45,-.9,5)):
                e0_,e1_=X[0],X[2]; fw=nrm(e0_-e1_); ou=nrm(e0_-K.C); w2=g.rimw*np.clip(np.linspace(0,1,R_)*9+.35,0,1)[:,None]; a0=e0_-fw*w2*(.55-off)+ou*lift_; a1=e0_+fw*w2*(.45+off)-ou*(1.6+off)*1.; am_=(a0+a1)/2+ou*.5; vt=.97; r_=np.linspace(0,1,R_); v_=np.stack([a0,am_,a1],1).reshape(-1,3); uu_=np.array([.06,.5,.94]) if sd>0 else np.array([.94,.5,.06]); uv=np.stack([np.tile((k+uu_)/6,R_),np.repeat(vt*(1-r_*.96),3)],1); i3=np.array([[r*3+q for q in range(2)] for r in range(R_-1)]).ravel(); f_=np.r_[np.c_[i3,i3+1,i3+4],np.c_[i3,i3+4,i3+3]]; m_=np.cross(v_[f_[:,1]]-v_[f_[:,0]],v_[f_[:,2]]-v_[f_[:,0]]); f_=f_ if (m_*(v_[f_[:,0]]-K.C)).sum()>0 else f_[:,::-1]; V.append(v_); F.append(f_+n0); U.append(uv); N.append(np.repeat(nn[:R_],3,0)); n0+=len(v_)
        if g.lining and g.curtain:      # the underside of her hair: from the front edge back to the skin behind it, facing the face; without it the backdrop showed between forehead and hair on the parting's near side
            m_c=int(np.abs(w_*mm-g.lining).argmin()); q_=X[m_c]; dd_=nrm(q_-K.C); b0=K.C+dd_*(f(dd_)+.6)[:,None]; ok_=(X[0][:,2]>-6)&(np.linalg.norm(q_-b0,axis=1)<34); n_=int(np.argmin(ok_)) if not ok_.all() else R_
            if n_>3:
                m_a=max(1,int(np.abs(w_*mm-4.5).argmin())); a0=X[m_a][:n_]-nrm(X[m_a][:n_]-K.C)*.8; tp_=sm((n_-1-np.arange(n_))/4.)[:,None]; b0=mix(X[m_c][:n_]-nrm(X[m_c][:n_]-K.C)*2.,b0[:n_],tp_); a0=mix(b0,a0,sm((n_-1-np.arange(n_))/3.)[:,None]); v_=np.stack([a0,(a0+b0)/2,b0],1).reshape(-1,3); r_=np.linspace(0,1,R_)[:n_]; uv=np.stack([np.tile((1+np.array([.04,.30,.60]))/6,n_),np.repeat(.90*(1-r_*.6),3)],1); i3=np.array([[r*3+q for q in range(2)] for r in range(n_-1)]).ravel(); f_=np.r_[np.c_[i3,i3+1,i3+4],np.c_[i3,i3+4,i3+3]]; m_=np.cross(v_[f_[:,1]]-v_[f_[:,0]],v_[f_[:,2]]-v_[f_[:,0]]); fw=nrm(X[0][:n_]-X[2][:n_]); f_=f_ if (m_*np.tile(np.repeat(fw[:-1],2,0),(2,1))).sum()>0 else f_[:,::-1]; no_=np.repeat(nrm(fw+nrm(X[0][:n_]-K.C)),3,0); V.append(v_); F.append(f_+n0); U.append(uv); N.append(no_); n0+=len(v_)
                q8=min(n_,9)*3; bk_=f_[f_.max(1)<q8][:,::-1]; V.append(v_[:q8]-no_[:q8]*1.2); F.append(bk_+n0); U.append(uv[:q8]); N.append(-no_[:q8]); n0+=q8      # (its top is seen from both sides; 1.2 mm behind: two faces in one place are merged into one, and either is lost)
        return
    V.append(vv); F.append(fa+n0); U.append(np.stack([np.repeat(u_,R_),(((np.where(np.arange(C_)<nf_,1.,.93) if not over else .95+.03*np.sin(np.arange(C_)*1.7))[:,None]*(1-np.linspace(0,1,R_)*(1 if not over else .97))[None])).ravel()],1)); N.append(nn); n0+=len(vv)
for sd in (-1,1) if g.cap else (): sheet(sd,.60 if g.top else .72,g.cap,g.capend,.4 if g.top else 1.,0,2,15.,11,9 if g.top else 0)      # (under a joined crown it begins further back and lies lower, or its front edge comes out before the crown's)
for L_,dep in enumerate((0.,.55,1.)):
    arc_=2*np.pi*98*(180-g.open)/180/2; n=int(round(arc_/g.step[L_]))
    for sd in (-1,1):
        for i in range(n)[::-1]:      # from the back to the front: each front edge ends under the lock before it
            s=1.5*np.clip((i+.5*(L_%2)+rng.uniform(-.18,.18))/(n-1),0,1); ze=mix(g.front,g.back,sm(s/1.1))+rng.uniform(-1,.6)*g.ragged+(14 if dep==0 else 0)+(g.layer*dep*rng.uniform(.45,1.) if g.layer else 0); k=int(rng.choice([0,3,2])) if dep==1. else 1 if dep==0 else int(rng.choice([1,2])); lock(s,sd,dep,g.wide[L_],g.seg[L_],k,ze)
# the crown on top as one joined sheet a side, its feathered ends over the locks below: side by side on the crown, single locks cut through one another and show as light and dark chips
for sd in (-1,1) if g.top else (): sheet(sd,1.,int(g.top),g.topend,2.,g.over,3,23.,int(g.rows),g.fore)
# the front row: thin locks that root on her own hairline, go back off the forehead and fall with the rest (without it the hair begins as a slab over a strip of old scalp)
tq=np.radians(np.linspace(-90-g.reach,-90+g.reach,241)); dq=ray(edge(tq)+(g.hair-(g.hair+1.5)*np.clip(np.abs(tq+np.pi/2)/np.radians(g.reach),0,1)**2)/MM,tq); lq=K.C+dq*f(dq)[:,None]; tl=pa(fy)
for sd in (-1,1):
    j=np.where((lq[:,0]-tl)*sd>1)[0]; j=j[np.argsort(np.abs(lq[j,0]-tl))]; al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(lq[j],axis=0),axis=1))]
    for i in range(g.rim): q_=(i+rng.uniform(.25,.75))/g.rim; q_=.30+.42*q_ if g.top else q_; a_=j[min(len(j)-1,int(np.searchsorted(al_,q_*al_[-1])))]; lock(0.,sd,rng.uniform(.86,.98),rng.uniform(14,18),19,int(rng.choice([0,2,3])),g.front+rng.uniform(-10,34),r0=dq[a_],ae=sd*np.radians(g.open-2+rng.uniform(0,9)+(1-q_)*16),back=.62*(1-.55*q_),rise=.1 if g.top else .8,und=999)
# the pieces that frame the face: cut shorter, looser, over the outer ones
for sd in (-1,1):
    j=np.where((lq[:,0]-tl)*sd>1)[0]; j=j[np.argsort(np.abs(lq[j,0]-tl))]; al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(lq[j],axis=0),axis=1))]
    for i in range(g.frame):      # with a joined crown they root at the temple, where such hair grows; from the parting they would be cut off by it
        kw=dict(r0=dq[j[min(len(j)-1,int(np.searchsorted(al_,(.42+.30*(i+rng.uniform(.2,.8))/g.frame)*al_[-1])))]],back=.40,rise=.1,und=999) if g.top else {}
        if g.curtain: kw=dict(back=g.sway,rise=.2,und=999)      # they lie under the joined sheet all the way, look out before its front edge and hang on below it: over it or through it they show as chips
        lock(.02+.07*i+rng.uniform(0,.04),sd,.34+.05*i if g.curtain else .93+.02*i if g.top else 1.02+.05*i,rng.uniform(17,23),20,(5,4,0)[i%3] if g.curtain else 4 if i%2 else 0,g.front+(rng.uniform(-26,34) if g.curtain else rng.uniform(14,44)),ae=sd*np.radians((g.curtain-4+i*9 if g.curtain else g.open-g.face+i*6)+rng.uniform(-2,2)),**kw)
# the short fine hairs of the hairline: they grow out of the skin before the edge of the hair and lie along it; without them the edge is the rim of a cap (every fresh reader, all loose hair)
bab=0
for sd in (-1,1) if g.baby else ():
    j=np.where((lq[:,0]-tl)*sd>-2)[0]; j=j[np.argsort(np.abs(lq[j,0]-tl))]; al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(lq[j],axis=0),axis=1))]; r9=np.random.default_rng(90+sd)
    for i in range(int(g.baby)):
        q_=(i+r9.uniform(.1,.9))/g.baby; a_=min(len(j)-4,int(np.searchsorted(al_,q_*al_[-1]))); d=dq[j[a_]].copy(); th=nrm(lq[j[a_+3]]-lq[j[a_]]); ln=r9.uniform(13,27); wd_=r9.uniform(7.,11.); up=nrm(np.array([4.,g.whorl,95.])-lq[j[a_]]); go=nrm(th*r9.uniform(.55,1.)+up*r9.uniform(.18,.75)); p=[]; o9=[]
        d=nrm(d*f(d[None])[0]-up*r9.uniform(0,2.6))      # (some a little before the line: no line in life is one)
        for s9,h9 in ((0,-.5),(.3,.7),(.65,1.3),(1.,1.)):
            e=nrm(d*f(d[None])[0]+go*ln*s9+up*2.5*s9*s9); p.append(K.C+e*(f(e[None])[0]+h9)); o9.append(e)
        p,o9=np.array(p),np.array(o9); sdw=nrm(np.cross(nrm(np.gradient(p,axis=0)),o9)); taper=np.array([.8,1.,.95,.75])[:,None]*wd_/2; vv=np.stack([p-sdw*taper,p+sdw*taper],1).reshape(-1,3); v0=r9.uniform(.42,.62); uv=np.stack([np.tile((5+np.array([.06,.94])[::(1 if i%2 else -1)])/6,4),np.repeat(v0+(.06-v0)*np.array([0,.3,.65,1.]),2)],1); fa=np.array([[2*r,2*r+1,2*r+3] for r in range(3)]+[[2*r,2*r+3,2*r+2] for r in range(3)]); m_=np.cross(vv[fa[:,1]]-vv[fa[:,0]],vv[fa[:,2]]-vv[fa[:,0]]); fa=fa if (m_*o9[0]).sum()>0 else fa[:,::-1]
        V.append(vv); F.append(fa+n0); U.append(uv); N.append(np.repeat(o9,2,0)); n0+=8; bab+=1
# single hairs that stand a few millimetres off the crown and the sides: without them the outline is the outline of a helmet
r9=np.random.default_rng(77); flown=0
for i in range(int(g.fly) if TOPS else 0):
    X9=TOPS[i%len(TOPS)]; C9,R9=X9.shape[:2]; c9=int(r9.integers(1,C9-1)); n9=6; a9=int(r9.integers(1,max(2,R9-n9-2))); t9=np.linspace(0,1,n9)[:,None]; to=X9[c9+(1 if r9.random()<.5 else -1),a9:a9+n9]; p=X9[c9,a9:a9+n9]; p=p+(to-p)*t9*r9.uniform(0,.7); o9=nrm(np.where(p[:,2:3]<15,(p-[0,AX,0])*[1,1,0.],p-K.C)); p=p+o9*(-.7+r9.uniform(2.2,5.6)*sm(t9*1.3)*(1-.35*t9))
    sdw=nrm(np.cross(nrm(np.gradient(p,axis=0)),o9)); hw9=r9.uniform(4.,7.); vv=np.stack([p-sdw*hw9,p+sdw*hw9],1).reshape(-1,3); v0=.985; uv=np.stack([np.tile((5+np.array([.06,.94])[::(1 if i%3 else -1)])/6,n9),np.repeat(v0+(r9.uniform(.05,.35)-v0)*t9[:,0],2)],1); fa=np.array([[2*q,2*q+1,2*q+3] for q in range(n9-1)]+[[2*q,2*q+3,2*q+2] for q in range(n9-1)]); m_=np.cross(vv[fa[:,1]]-vv[fa[:,0]],vv[fa[:,2]]-vv[fa[:,0]]); fa=fa if (m_*o9[0]).sum()>0 else fa[:,::-1]
    V.append(vv); F.append(fa+n0); U.append(uv); N.append(np.repeat(o9,2,0)); n0+=len(vv); flown+=1
if bab or flown: print('short hairs at the hairline',bab,'single hairs off the crown',flown)
for i in range(g.strays): lock(rng.uniform(0,1.4),rng.choice([-1,1]),1.25,15,26,5,mix(g.front,g.back,rng.random())+rng.uniform(-8,14),rng.normal(0,4))
V,F,U,N=[np.concatenate(q) for q in (V,F,U,N)]; np.savez(sys.argv[1],V=V,F=F,uv=U,N=N,cap=0,P=P,T=T,UV=UV,H=H,hair=hair,neck=.5*sm((-70-V[:,2])/80)*(1-(sm((V[:,1]-90)/50) if g.slip else 0.)),chest=(lambda old: old if not g.slip else mix(old,g.hang*sm((float(g.slip)-V[:,2])/85)+(1-g.hang)*np.clip((float(g.slip)-85-V[:,2])/(80+float(g.slip)),0,1),sm((V[:,1]-90)/50)))(np.maximum(sm((-112-V[:,2])/55),sm((60-rest(V)[0])/44)*sm((-42-V[:,2])/74)) if g.lie or g.drape else np.zeros(len(V))),free=sm((V[:,1]-90)/50)*sm((140+V[:,2])/45) if g.slip else np.zeros(len(V)))      # (free, `slip`: behind the neck long hair touches nothing: from the back of the head to the shoulders it hangs between the two, and following the neck, which leans ahead, it folded into a shelf; own_F5 and own_F6 in run 52881267208) (chest: how far it goes with the clothes under it: where it lies on them, wholly)
wd=lambda a,b:(lambda q:round(float(np.ptp(np.percentile(q,[2,98])))) if len(q) else 0)(V[(V[:,2]>a)&(V[:,2]<b)][:,0]); _m=lq[np.abs(tq+np.pi/2).argmin()]; print('hairline in the middle',_m.round().tolist()); print('locks',count,'triangles',len(F),'| width at the crown',wd(60,90),'temples',wd(20,50),'cheeks',wd(-50,-20),'jaw',wd(-100,-70),'ends',wd(-150,-120),'| top',V[:,2].max().round(),'back',V[:,1].max().round(),'lowest',V[:,2].min().round(),'| front of the parting',round(fy))
