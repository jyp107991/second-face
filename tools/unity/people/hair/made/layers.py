"""layers.py <out npz> [seed]: straight or wavy hair cut in layers (a shag, a mullet), shape first. Locks grow from rings that follow her own hairline; each runs down the head away from the parting, over the ones below it, and hangs where the skull
turns under. How long a lock is depends on where it grows: that is the cut. Every length is in mm and comes from CUT (json, below). A lock is one card with a bend across it; what it shows is locksheet.py's."""
import os,sys,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from hairline import *
from scipy.spatial import cKDTree
WAVY=[float(v) for v in os.environ['WAVY'].split(',')] if os.environ.get('WAVY') else None
C_=dict(part=9,half=99,fringe=6,temple=0,nape=0,comb=1.,stray=22,front=104,crown=108,side=112,back=212,low=-178,lift=11.5,step=19,wide=25,flick=.55,ragged=.2,open=46,ear=-3,seg=19,sweep=0.,under=None,fine=0,split=0.); C_.update(json.loads(os.environ.get('CUT','{}'))); g_=type('G',(),C_)
rng=np.random.default_rng(int(sys.argv[2]) if len(sys.argv)>2 else 5); nrm=lambda v:v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9); sm=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1)); mix=lambda a,b,t:a+(b-a)*t
P=P.copy(); D_=np.load(WORK+'head.npz');      # (P: the head as hairline.py lays it. Until 2026-12-30 it was read again from pressed.npz here, and every layered cut stood on the front edge of the old moulded hairdo, a step of up to 5 mm at the brow)
body=np.where(D_['mi']==0)[0]; pt=D_['P'][D_['T'][body]]; body=body[(pt[:,:,2].min(1)>-330)&(np.abs(pt[:,:,0]).max(1)<230)]
def cloud(P_,T_,n):
    a,b_,c_=[P_[T_[:,i]] for i in range(3)]; nn=np.cross(b_-a,c_-a); ar=np.linalg.norm(nn,axis=1); k=rng.choice(len(T_),n,p=ar/ar.sum()); u=rng.random((n,2)); m=u.sum(1)>1; u[m]=1-u[m]; return a[k]+(b_-a)[k]*u[:,:1]+(c_-a)[k]*u[:,1:],nn[k]/np.maximum(ar[k],1e-9)[:,None]
q1,m1=cloud(P,D_['T'][body],60000); q2,m2=cloud(P,T[H&(c[:,2]<45)],50000); BQ,BM=np.r_[q1,q2],np.r_[m1,m2]; kb=cKDTree(BQ)
# where locks grow: rings from the crown out to the hairline, every other half a step on
th=np.radians(np.arange(-90,271,1.)); rim=cutline(th); roots=[]; NR=int(round(np.median(rim)*92/g_.step))
for k in range(NR):
    s=(k+(.55 if k else .22))/NR; d=ray(rim*s,th); q=d*f(d)[:,None]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; n=max(7 if k else 6,int(round(al[-1]/g_.step)))
    for b in range(n):
        t=np.interp(((b+.5*(k%2)+rng.uniform(-.22,.22))/n*al[-1])%al[-1],al,th); a=np.interp((t+np.pi/2)%(2*np.pi)-np.pi/2,th,rim)*np.clip(s+rng.uniform(-.25,.25)/NR,.02,.945); d=ray(np.array([a]),np.array([t]))[0]; roots.append((k,*d,s))
roots=np.array(roots); ring=roots[:,0].astype(int); Dn=roots[:,1:4]; R0=K.C+Dn*(f(Dn)+.3)[:,None]; nb=len(R0); depth=1-roots[:,4]                              # 1 at the crown, 0 at the hairline
earz=(np.abs(R0[:,0])>60)&(R0[:,2]<8)&(R0[:,1]<118); keep=~earz; ring,Dn,R0,depth=ring[keep],Dn[keep],R0[keep],depth[keep]; nb=len(R0)
px=lambda y:g_.part*np.clip((150-y)/70,0,1)
def length(p,dp):
    fr=sm((34-p[1])/42)*sm((p[2]-40)/25); bk=sm((p[1]-95)/45); up=sm((p[2]-62)/36); L=mix(mix(g_.side,g_.back,bk*(1-up*.75)),g_.crown,up*(1-.35*bk)); 
    if g_.nape: L=mix(L,mix(g_.temple,g_.nape,bk),1-sm((p[2]-mix(26,-8,bk))/mix(44,70,bk)))      # a crop: short at the temples and the nape, longer upward
    return mix(L,g_.front+22*sm((abs(p[0]-g_.part)-14)/34),fr)
WH=K.C+D0*150+[g_.part*.6,0,0]; ZE=[-200,-110,-60,0,45,80,112]; RX=[80,84,91,g_.half,g_.half,g_.half-9,62]; RY=[92,100,108,116,116,104,74]      # the crown's whorl, and the outline the hair keeps within: it draws in under the skull
# the parting: a row of locks close on either side of it, lying low, from the hairline to the whorl; and the whorl itself, whose locks start across one another so that no scalp shows
def onhead(x,y):
    z=np.linspace(60,130,141); q=np.c_[np.full(141,x),np.full(141,y),z]-K.C; r=np.linalg.norm(q,axis=1); u=q/r[:,None]; i=np.abs(r-f(u)).argmin(); return u[i]
wy=WH[1]; yf=min(R0[(np.abs(R0[:,0]-g_.part)<16)&(R0[:,2]>50)][:,1]); away_=np.abs(R0[:,0]-np.array([px(y) for y in R0[:,1]])); gone=((away_<9)&(R0[:,1]<wy)&(R0[:,2]>50))|(np.hypot(R0[:,0]-WH[0],R0[:,1]-wy)<15)&(R0[:,2]>50)
new=[]
for sd in (-1,1):
    for y in np.r_[yf-5.5,yf-2.5,yf+.5,np.arange(yf+4,wy-4,6.5)]: y_=y+rng.uniform(-2,2)+(4 if sd>0 else 0); new.append((onhead(px(y_)-sd*rng.uniform(-.2,1.9),y_),.45,sd))
for w_ in np.linspace(-.62,np.pi+.62,10): new.append((onhead(WH[0]-10*np.cos(w_),wy-10*np.sin(w_)),.6,0,np.array([np.cos(w_),np.sin(w_),0])))
for r_ in (5,17):      # and two more rounds beyond them
    for w_ in np.linspace(-.5,np.pi+.5,9 if r_<9 else 11)+rng.uniform(-.1,.1): new.append((onhead(WH[0]+r_*np.cos(w_),wy+r_*np.sin(w_)),.55,0,np.array([np.cos(w_),np.sin(w_),0])))
# and a few that fall forward over the end of the parting, so that no bare notch stands in the hairline
if g_.back>150:      # long behind: some fall straight from under the whorl, so that the hair does not open down the middle of the back
    for x_ in (-20,-10,0,10,20):
        for z_ in (64,40,12): new.append((nrm(np.array([WH[0]*.6+x_+rng.uniform(-4,4),84.,z_-22.+rng.uniform(-6,6)])),.5,0,nrm(np.array([x_*.006,.25,-.95]))))
rq=ray(rim,th); rq=K.C+rq*f(rq)[:,None]; fr0=np.where((rq[:,1]<60)&(rq[:,2]>40))[0]; rx=lambda x,s_:(lambda i:ray(np.array([rim[i]*s_]),np.array([th[i]]))[0])(fr0[np.abs(rq[fr0][:,0]-x).argmin()])
for dx,s_,w_ in ((14,.985,(.8,-.45,0)),(19,.98,(.85,-.4,0)),(24,.985,(.9,-.3,0)),(-12,.985,(-.6,-.8,0)),(-7,.99,(-.45,-.9,0)),(-2,.985,(-.15,-.95,0)),(3,.99,(.25,-.95,0)),(8,.985,(.6,-.75,0)),(0,.95,(-.3,-.9,0)),(5,.95,(.35,-.9,0))): new.append((rx(g_.part+dx,s_),.3,0,nrm(np.array(w_))))
if g_.sweep: gone=np.zeros(nb,bool); new=[(nrm(np.array([0,60.,70.])),.6,0,np.array([0,1.,0]))]      # combed back there is no parting and no notch to cover
Dn=np.r_[Dn[~gone],[n_[0] for n_ in new]]; depth=np.r_[depth[~gone],[n_[1] for n_ in new]]; low_=np.r_[np.zeros((~gone).sum()),[n_[2]!=0 for n_ in new]]; spin=[None]*int((~gone).sum())+[n_[3] if len(n_)>3 else None for n_ in new]; ring=np.r_[ring[~gone],np.zeros(len(new),int)]; R0=K.C+Dn*(f(Dn)+.3)[:,None]; nb=len(R0)
fr_=np.where((low_<1)&(R0[:,1]<40)&(R0[:,2]>58)&(np.abs(R0[:,0]-g_.part)<38))[0]; short=set(rng.permutation(fr_)[:g_.fringe]); rng_w=rng.uniform(.90,1.06,nb); cards=[]
nb0=nb; rounds=0; b=-1
def thin():      # where on the scalp no lock lies: grown a little further up, so that it falls over the place
    A,TH=np.meshgrid(np.linspace(.10,.90,26),th[::4]); w=ray((A*np.interp(TH,th,rim)).ravel(),TH.ravel()); q=K.C+w*f(w)[:,None]; q=q[((q[:,2]>34)|((g_.nape>0)&(q[:,2]>-66)&(q[:,1]>94)))&(np.abs(q[:,0]-np.array([px(y) for y in q[:,1]]))>7)]; pts_=np.concatenate([x_[0][::2] for x_ in cards]); v=pts_-K.C; u=v/np.linalg.norm(v,axis=1,keepdims=True); on=K.C+u*f(u)[:,None]; d=cKDTree(on).query(q)[0]; out=[]
    for i in np.argsort(-d):
        if d[i]<.40*g_.wide or len(out)>=24: break
        if all(np.linalg.norm(q[i]-o)>.9*g_.wide for o in out): out.append(q[i])
    return out
while True:
    b+=1
    if b>=nb:
        new_=thin() if rounds<2 else []; rounds+=1
        if not new_: break
        print('thin places filled',len(new_)); up_=np.array([o+nrm((WH-o)*[1,1,.2])*13 for o in new_]); un=nrm(up_-K.C); Dn=np.r_[Dn,un]; R0=np.r_[R0,K.C+un*(f(un)+.3)[:,None]]; depth=np.r_[depth,np.full(len(new_),.5)]; low_=np.r_[low_,np.zeros(len(new_))]; spin+=[None]*len(new_); rng_w=np.r_[rng_w,rng.uniform(.9,1.06,len(new_))]; ring=np.r_[ring,np.zeros(len(new_),int)]; nb=len(R0)
    p=R0[b].copy(); L=length(p,depth[b])*(1+rng.normal(0,g_.ragged)*.8); side=1. if p[0]>=px(p[1]) else -1.; hind=sm((p[1]-72)/38); wv=nrm((p-WH)*[1,1,.0]) if not g_.sweep else nrm(np.array([p[0]*.010,1.,0])); front=p[1]<48 and p[2]>40; ff=float(sm((74-p[1])/62)*sm((p[2]-32)/22)); hh=3.2+g_.lift*(.28+.72*sm(depth[b]*1.5))*(rng.uniform(.8,1.15) if not g_.sweep or not g_.split else rng.uniform(.93,1.05)); hh=hh*(1-.62*(1-sm((p[2]-10)/60))) if g_.nape else hh; dp_=abs(p[0]-px(p[1])); hh=(hh*.78 if low_[b] else hh*(1-.30*np.exp(-(dp_/16)**2))); d=nrm(Dn[b]*(.9 if depth[b]>.25 else .55)+(1-hind)*np.array([side*.5,.1-.35*ff,0])+hind*wv*.6); d=d if spin[b] is None else nrm(spin[b]*.9+Dn[b]*.25); hh=hh if spin[b] is None or not g_.nape else hh*.62; d=nrm(np.array([side*.85,.15-.35*ff,.12])) if low_[b] else d; d=nrm(mix(d,nrm(Dn[b]*(.75 if front else .5)+[side*.12,1.,.1]),g_.sweep*(1-hind))) if g_.sweep else d; close_=float(1-sm((p[2]-mix(20,-5,hind))/45)) if g_.nape else 0.; tn=np.array([0,.35*(1-hind)*g_.comb,-1.]); tn=tn-Dn[b]*(tn@Dn[b]); d=nrm(mix(d,nrm(tn)+Dn[b]*.12,close_)); hh=mix(hh,2.6,close_); pts=[p.copy()]; st=3.; s=0.; wob=rng.normal(0,.05,3); fl=rng.choice([1,1,1,-1])*g_.flick*rng.uniform(.4,1.2)
    while s<L:
        v=p-K.C; r=np.linalg.norm(v); u=v/r; r_=f(u[None])[0]; over=r-r_; grav=np.array([0,0,-1.]); away=(1-hind)*np.array([side*np.exp(-(s/62)**2)*(.9+.45*ff),(.35*g_.comb-1.1*ff if s<34 else .35*g_.comb+.2*ff)*np.exp(-(s/85)**2),0])*(np.array([.38,1.5,1]) if b in short else 1)+hind*wv*1.1*np.exp(-(s/70)**2)*(1-.92*close_*float(p[2]<-10)); want=grav+away; want=mix(want,np.array([side*.10*ff,2.6*np.exp(-(s/150)**2),-.55-.35*float(p[2]<30)]),g_.sweep*(1-hind)) if g_.sweep else want      # (swept: combed straight back off the face)
        # (at the nape it hangs straight down, not out to the sides)
        if (u[2]>.02 or close_>.3) and over<hh+9: want=want-u*(want@u)*(1+.25*close_*(over>hh)); want=nrm(want)
        else: want=nrm(want+np.array([0,0,0]))
        e=(L-s)/L; want=want+(1-close_)*fl*sm((.30-e)/.30)*nrm(u*[1,1,0])*.9+wob; d=nrm(d+.30*nrm(want)); p=p+d*st; s+=st; v=p-K.C; r=np.linalg.norm(v); u=v/r; r_=f(u[None])[0]; need=r_+hh*sm((s+4)/(17 if low_[b] else 26))-r; need=min(need,3.2) if s<30 else need
        if need>0 and p[2]>(-60 if close_<.3 else -92): p=p+u*need
        if p[2]>66:      # over the top nothing stands off further than the cut lifts it
            v=p-K.C; r=np.linalg.norm(v); u=v/r; r_=f(u[None])[0]; p=K.C+u*min(r,r_+hh+2.5)
        if g_.nape and 56<abs(p[0]) and 40<p[1]<104 and p[2]<g_.ear and L<150: pts=pts[:-1] if len(pts)>4 else pts; break      # a short lock ends above the ear, not across it, save where the head's own ear has no top because hair always lay on it: `ear` lower
        ds,ii=kb.query(p,distance_upper_bound=28)
        if np.isfinite(ds):
            hg=(p-BQ[ii])@BM[ii]; n_=3.+3.5*depth[b]-hg
            if n_>0: p=p+BM[ii]*min(n_,5)
        e_=np.hypot(p[0]/np.interp(p[2],ZE,RX),(p[1]-78)/np.interp(p[2],ZE,RY)); w_=rng_w[b]; p[:2]=p[:2] if e_<w_ else np.array([0,78])+(p[:2]-[0,78])*(1+(w_/e_-1)*.35)
        if p[1]<26 and p[2]<34 and abs(p[0])<g_.open and b not in short: p[0]+=np.sign(p[0]-g_.part+1e-3)*min(g_.open-abs(p[0]),2.2)                      # parted over the eyes
        pts.append(p.copy())
        if p[2]<g_.low+rng.uniform(-14,20)*(.4+g_.ragged) : break
    if b in short: pts=pts[:int(rng.uniform(56,84)/st)]
    if nb0-7<=b<nb0: n_7=int(rng.uniform(30,52)/st); pts=pts if g_.sweep else pts[:n_7]      # (the last of the few over the parting's end; combed back there are none, and it cut seven locks of the brow short)
    if p[2]>40 and s>40 and np.linalg.norm(pts[-1]-pts[0])<.66*s: continue      # a lock that curls back on itself over the crown
    g3=nrm(np.diff(np.array(pts[::4]),axis=0)) if len(pts)>12 else np.zeros((1,3))
    if len(g3)>2 and pts[0][2]>40 and (g3[2:]*g3[:-2]).sum(1).min()<-.1: continue      # nor one that is crumpled
    c_=np.array(pts); c_[1:-1]=.25*c_[:-2]+.5*c_[1:-1]+.25*c_[2:]; c_[1:-1]=.25*c_[:-2]+.5*c_[1:-1]+.25*c_[2:]; cards.append((c_,depth[b],front,bool(low_[b]) or spin[b] is not None))
if g_.nape:      # a low lock comes out from under another, or its root shows as a square end on the neck
    pa=np.concatenate([x[0] for x in cards]); wh=np.repeat(np.arange(len(cards)),[len(x[0]) for x in cards]); ka=cKDTree(pa); bare=[i for i,x in enumerate(cards) if x[0][0,2]<-34 and abs(x[0][0,0])>44 and not any(wh[j]!=i for j in ka.query_ball_point(x[0][0]+[0,0,7],8.5))]; cards=[x for i,x in enumerate(cards) if i not in set(bare)]; print('bare roots left out',len(bare))
if g_.sweep:      # the hairline of hair combed back: a row of fine short hairs lying back, whose thin ends are its edge
    r2=np.random.default_rng(7); h2=T[H&(c[:,2]>-10)]; a2,b2,c2=[P[h2[:,j]] for j in range(3)]; n2=np.cross(b2-a2,c2-a2); s2=np.linalg.norm(n2,axis=1); k2=r2.choice(len(h2),90000,p=s2/s2.sum()); u2_=r2.random((90000,2)); m_=u2_.sum(1)>1; u2_[m_]=1-u2_[m_]; SQ=a2[k2]+(b2-a2)[k2]*u2_[:,:1]+(c2-a2)[k2]*u2_[:,1:]; SM=n2[k2]/np.maximum(s2[k2],1e-9)[:,None]; SM=SM*np.sign(((SQ-K.C)*SM).sum(1))[:,None]; ks=cKDTree(SQ)
    _q=K.C+(lambda u:u*f(u)[:,None])(nrm(rq[(rq[:,1]<66)&(rq[:,2]>-2)]-K.C)); _j=ks.query(_q)[1]; print('the skin stands over the skull along the brow by mm (from his left round to his right)',((SQ[_j]-_q)*SM[_j]).sum(1)[::8].round(1))
    def clear(q,h): j=ks.query(q)[1]; return q+SM[j]*np.maximum(h-((q-SQ[j])*SM[j]).sum(1),0)[:,None]      # (over the skin itself, not over the skull it is modelled on: half of these hairs lay up to 1 mm under it, and one saw a bare painted band and the straight edge of the layer below)
    ed=np.where((rq[:,1]<66)&(rq[:,2]>-2))[0]; al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(rq[ed],axis=0),axis=1))]
    for row,(back_,L_,gap) in enumerate(((0.,34,4.5),(5.5,40,6.5),(10.,46,8.5),(17.,46,10.),(27.,50,11.))):      # (the second and third are thick enough to hide the skin: between the line and the first whole locks lie some 11 mm)
        for a_ in np.arange(1.,al_[-1],gap):
            i=ed[np.abs(al_-a_-r2.uniform(-1.5,1.5)).argmin()]; p=rq[i]+0.
            if row==0 and abs(rim[min(i+4,len(rim)-1)]-rim[max(i-4,0)])/(th[min(i+4,len(th)-1)]-th[max(i-4,0)])>.42: continue      # (where the line turns a corner a hair lying back would start out on the forehead)
            if row>2 and abs(p[0])<46: continue      # (the temples: further rows, down to the ear)
            q_=[]; h_=.5+.4*row; go=back_-r2.uniform(0,2.6)*(row<2)+(2.2*np.sin(a_*.23+1.)+1.5*np.sin(a_*.61)+r2.uniform(-1.5,1.5))*(row in (1,2))
            for s_ in np.arange(-3.,L_,3.):
                v=p-K.C; u=v/np.linalg.norm(v); d=np.array([.10*np.sign(p[0]),2.4,-.55 if p[2]<45 else .2]); d=nrm(d-u*(d@u)); p=p+d*(go if s_<0 else 3.); v=p-K.C; u=v/np.linalg.norm(v); p=K.C+u*(f(u[None])[0]+h_+2.6*sm((s_+3)/L_)); q_.append(p.copy())
            q_=np.array(q_); a_1,t_1=pol(q_); on_=(a_1-np.interp((t_1+np.pi/2)%(2*np.pi)-np.pi/2,th,rim))*MM<2.; i0=int(on_.argmax())      # none begins out on the forehead
            if on_.any() and len(q_)-i0>4: q_=clear(q_[i0:],.9+.35*row); cards.append((q_,3.,True,row in (1,2)))
if g_.fine and not g_.sweep:      # a parted cut: the same fine hairs where the first locks leave skin between them, at the front of the parting (away from it) and at the temples (back and down)
    for zone,rows in ((0,((0.,26,3.6),(5.,30,4.),(11.,34,5.))),(1,((0.,30,6.),(7.,36,8.)))):
        x_=rq[:,0]-g_.part; ed=np.where((np.abs(x_)<20)&(rq[:,1]<40)&(rq[:,2]>45) if zone==0 else (np.abs(x_)>=20)&(rq[:,1]<62)&(rq[:,2]>14))[0]; run=np.split(ed,np.where(np.diff(ed)>1)[0]+1)
        for ed in run:
            if len(ed)<4: continue
            al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(rq[ed],axis=0),axis=1))]
            for row,(back_,L_,gap) in enumerate(rows):
                for a_ in np.arange(1.,al_[-1],gap):
                    i=ed[np.abs(al_-a_-rng.uniform(-1.5,1.5)).argmin()]; p=rq[i]+0.; q_=[]; h_=.5+.4*row; sd=np.sign(p[0]-g_.part) or 1.; v=p-K.C; u=v/np.linalg.norm(v); b_=WH-p; b_=nrm(b_-u*(b_@u)); p=p+b_*(back_-rng.uniform(0,2.)*(row<1)); p[0]-=sd*(9. if zone==0 and abs(p[0]-g_.part)<11 else 0.); dr=np.array([sd*1.,-.30+rng.uniform(-.2,.2),-.1]) if zone==0 else np.array([.15*sd,1.4,-.9+rng.uniform(-.2,.2)])
                    for s_ in np.arange(0.,L_,3.):
                        v=p-K.C; u=v/np.linalg.norm(v); p=K.C+u*(f(u[None])[0]+h_+2.2*sm(s_/L_)); q_.append(p.copy()); d=nrm(dr-u*(dr@u)); p=p+d*3.; a_1,t_1=pol(p[None]); 
                        if a_1[0]>np.interp((t_1[0]+np.pi/2)%(2*np.pi)-np.pi/2,th,rim)+(.02 if zone==0 else .035): break      # not out over the forehead
                    if len(q_)>4: cards.append((np.array(q_),3.,True,False))
if getattr(g_,'curtain',0):      # "curtain":<z where it ends>: under long hair a thick inner layer hangs from the nape, or the neck shows between the locks once the head turns
    r3=np.random.default_rng(12); ed=np.where((rq[:,1]>100)&(rq[:,2]<-18))[0]; al_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(rq[ed],axis=0),axis=1))]; n_c=0
    for back_,off in ((7.,0.),(19.,.5)):
        for a_ in np.arange(4.+off*16,al_[-1]-3,16.):
            i=ed[np.abs(al_-a_).argmin()]; p=rq[i]+0.; v=p-K.C; u=v/np.linalg.norm(v); up_=np.array([0,0,1.]); up_=nrm(up_-u*(up_@u)); p=p+up_*back_; q_=[]; end=g_.curtain+r3.uniform(-10,14); dx=r3.uniform(-.05,.05)-.06*np.sign(p[0])*(abs(p[0])>40)
            while p[2]>end:
                v=p-K.C; u=v/np.linalg.norm(v); s_=len(q_)*6.; o_=f(u[None])[0]+1.4+.05*back_+2.*sm(s_/40)
                if p[2]>-40: p=K.C+u*max(o_,0.); d=np.array([0,0,-1.]); d=nrm(d-u*(d@u))
                else: d=nrm(np.array([dx,.16 if p[2]>-90 else .10,-1.]))
                q_.append(p.copy()); p=p+d*6.
            if len(q_)>5: cards.append((np.array(q_),1.45,False,False)); n_c+=1
    print('inner locks hung from the nape',n_c)
np.savez(WORK+'guides.npz',**{f'g{i}':x[0] for i,x in enumerate(cards)})
# the cards
V=[];F=[];U=[];N=[];n0=0; NS=6
for i in [i for i in rng.permutation(len(cards)) if cards[i][0][0,2]<84 and cards[i][0][:,2].max()<92][:g_.stray]: c_,dp,front,_=cards[i]; q=c_+nrm(c_-K.C)*np.linspace(.4,3.2,len(c_))[:,None]+np.linspace(0,1,len(c_))[:,None]**1.5*rng.normal(0,7,3)*[1,1,.3]; cards.append((q,2.,front,False))       # loose strands over the rest
half=[0.]*len(cards)
if g_.split:      # at the brow a lock is two narrow ones, each with its own length and its own way: twice the ends, the same triangles
    out=[]; half=[]; brow=[x for x in cards if (x[2] or g_.sweep and x[0][0,2]>60 and x[0][0,1]>34) and x[1]<1.5 and len(x[0])>12]
    for c_,dp,front,root_ in cards:
        if not ((front or g_.sweep and c_[0,2]>44) and dp<1.5 and len(c_)>9) or (root_ and not g_.sweep) or not g_.sweep and (abs(c_[0,0]-px(c_[0,1]))<17 and c_[0,1]<yf+24): out.append((c_,dp,front,root_)); half.append(0.); continue
        W_=g_.wide*.82*rng.uniform(.8,1.15); g=np.linspace(0,1,len(c_)); sd_=nrm(np.cross(nrm(np.gradient(c_,axis=0)),nrm(c_-K.C))); cutb=rng.choice([-1,1])
        for h in (-1,1):
            q=c_+sd_*(h*W_*.25*mix(1,.72,g**1.5)+h*g**2*rng.uniform(-1.,1.)*g_.split*7)[:,None]; q=q-nrm(c_-K.C)*(W_*.055 if g_.sweep else 0); e=rng.uniform(.70,.92) if h==cutb else rng.uniform(.94,1.); out.append((q[:max(9,int(len(q)*e))],dp,front,root_)); half.append(h*W_)
    for j in rng.permutation(len(brow))[:int(round(14*g_.split))]:      # and single strands that fall out of line over them
        c_=brow[j][0]; g=np.linspace(0,1,len(c_)); sd_=nrm(np.cross(nrm(np.gradient(c_,axis=0)),nrm(c_-K.C))); q=c_+nrm(c_-K.C)*(.8+2.4*np.sin(np.pi*g*.8))[:,None]+sd_*(g**1.6*rng.normal(0,9))[:,None]; out.append((q,2.,True,False)); half.append(0.)
    cards=out
nend=0
for i,(c_,dp,front,root_) in enumerate(cards):
    al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c_,axis=0),axis=1))]; ln=al[-1]
    if dp<2.9 and ln<min(28,.55*(g_.nape or 99)): continue
    cu=np.linalg.norm(np.gradient(np.gradient(c_,axis=0),axis=0),axis=1); wt=np.cumsum(1/90+np.minimum(np.sqrt(cu)*.13,.05)); Q=int(np.clip(round(ln/g_.seg),5 if g_.seg<22 else 4 if dp!=3. else 3,10))+1; g=np.interp(np.linspace(wt[0],wt[-1],Q),wt,al); x=np.stack([np.interp(g,al,c_[:,j]) for j in range(3)],1)
    # a lock that goes under the skin of the neck or an ear ends there: laid in straight pieces it dipped in and came out again lower down, a stub of hair standing on bare skin
    gd=np.linspace(0,ln,60); xd=np.stack([np.interp(gd,g,x[:,j]) for j in range(3)],1); hk,ik=kb.query(xd,distance_upper_bound=14); ok_=np.isfinite(hk); hg=np.full(60,9.); hg[ok_]=((xd[ok_]-BQ[ik[ok_]])*BM[ik[ok_]]).sum(1)
    td=nrm(np.gradient(xd,axis=0)); od=nrm((xd-K.C)*np.where(xd[:,2:3]<10,[1,1,.15],1.)); ad=nrm(np.cross(td,nrm(od-td*(od*td).sum(1,keepdims=True)))); wd=(abs(half[i])*.24 if half[i] else 4.)      # (its edges too: a sliver of one edge is as bad)
    for sg in (-1,1): xe=xd+ad*sg*wd; hk,ik=kb.query(xe,distance_upper_bound=14); ok_=np.isfinite(hk); hg[ok_]=np.minimum(hg[ok_],((xe[ok_]-BQ[ik[ok_]])*BM[ik[ok_]]).sum(1)+.7)
    dip=np.where((hg<-.5)&(xd[:,2]<-20)&(gd>max(22,.4*ln)))[0]
    if len(dip):
        ge=min(gd[dip[0]]+1.5,ln); r_=int((g<ge-3).sum()); nend+=1
        if r_<2: continue
        g=np.r_[g[:r_],ge]; Q=len(g); x=np.stack([np.interp(g,al,c_[:,j]) for j in range(3)],1); ln=ge
    if WAVY and ln>45: t_=nrm(np.gradient(x,axis=0)); s_=nrm(np.cross(t_,x-K.C)); ph_=rng.uniform(0,6.28); x=x+s_*(WAVY[0]*rng.uniform(.6,1.25)*np.clip((g-22)/50,0,1)*np.sin(6.283*g/(WAVY[1]*rng.uniform(.85,1.2))+ph_))[:,None]      # hair that waves: the lock itself swings from side to side, more toward its end
    t=nrm(np.gradient(x,axis=0)); v=x-K.C; o=nrm(np.where((x[:,2:3]<10),v*[1,1,.15],v)); o=nrm(o-t*(o*t).sum(1,keepdims=True)); a=np.cross(t,o); tw=(rng.normal(0,.13)+rng.normal(0,.22)*(g/ln)**2)*(1 if not (g_.sweep and g_.split) else mix(.12,1,sm((60-x[:,2])/50))); a=a*np.cos(tw)[:,None]+o*np.sin(tw)[:,None]; o=nrm(np.cross(a,t)); W=g_.wide*rng.uniform(.8,1.15)*(.82 if front else 1)*mix(1,.72,(g/ln)**1.5)/2; W=W*mix(.22,1,sm(g/24.)) if g_.sweep and dp<1.5 and c_[0,1]<96 else W*mix(.5,1,sm(g/16.)) if g_.fine and dp<1.5 and c_[0,2]>45 else W      # (combed back: a lock starts as a narrow furrow)
    if half[i]: W=abs(half[i])*.27*mix(1,.62,(g/ln)**1.5)*(mix(.3,1,sm(g/20.)) if g_.sweep and c_[0,1]<96 else 1)
    w=np.linspace(-1,1,2 if half[i] else 3); C=len(w); p=x[:,None]+a[:,None]*(w[None,:,None]*W[:,None,None])-o[:,None]*((w**2)[None,:,None]*W[:,None,None]*.42); p=p.reshape(-1,3); at_b=(p[:,1]<75)&(p[:,2]>5) if g_.sweep else None; hb_=np.repeat(.5+.9*sm(g/20.),C)
    if g_.sweep and at_b.any(): p[at_b]=clear(p[at_b],hb_[at_b])
    k=5 if dp>1.5 else 4 if rng.random()<.16 or (c_[0,1]<yf+13 and abs(c_[0,0]-px(c_[0,1]))<9) else int(rng.integers(4)); k=k if not os.environ.get('ROOT') or k>3 else 3 if root_ else k%3; full_=g_.sweep and dp==3. and root_; k=4 if full_ else k; uv=np.stack([np.broadcast_to((k+.5+(w*.49 if not half[i] else np.sign(half[i])*.235+w*.25))/NS,(Q,C)),np.broadcast_to((1-(g/ln) if dp<2.9 else 1-.66*g/ln if full_ else .17+.55*g/ln)[:,None],(Q,C))],-1).reshape(-1,2); nn=nrm(np.repeat(nrm(v),C,0)*.62+np.repeat(o,C,0)*.5+np.tile(w,Q)[:,None]*np.repeat(a,C,0)*.32)
    i_=np.array([[r*C+q for q in range(C-1)] for r in range(Q-1)]).ravel(); f_=np.r_[np.c_[i_,i_+1,i_+C+1],np.c_[i_,i_+C+1,i_+C]]; m=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@o[0]; f_=f_ if m>0 else f_[:,::-1]; V.append(p); F.append(f_+n0); U.append(uv); N.append(nn); n0+=len(p)
    if dp!=3. and (front or x[-1,2]<-20): V.append(p-np.repeat(o,C,0)*.25); F.append(f_[:,::-1]+n0); U.append(uv); N.append(nrm(-np.repeat(o,C,0)*.5+np.repeat(nrm(v),C,0)*.4)); n0+=len(p)
# under the locks, more hair: a layer that follows the skull from behind the hairline up, and sinks at the parting so that the parting stays one
under=n0; KR=6; aside=g_.nape or abs(g_.part)>24      # parted low at the side: nothing sinks there
for k in range(KR):
    s0,s1=[mix(.004 if g_.sweep else .02,.95 if aside else .90,q/KR) for q in (k,k+1)]; d=ray(rim*(s0+s1)/2,th); q=d*f(d)[:,None]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; n=max(4,int(round(al[-1]/30)))
    for b in range(n):
        u=np.linspace(0,1,4 if n<9 else 3); t_=np.interp((b+u+(.5 if k%2 else 0))/n*al[-1]%al[-1],al,th); e_=np.interp((t_+np.pi/2)%(2*np.pi)-np.pi/2,th,rim); an=np.linspace(s0-.004,s1+.004,3)[:,None]*e_[None]; dd=ray(an,np.broadcast_to(t_,an.shape)); p=K.C+dd*f(dd.reshape(-1,3)).reshape(an.shape)[...,None]; dl=np.abs(p[...,0]-px(p[...,1])); sink=np.exp(-(dl/6)**2)*(p[...,1]<wy-8)*(p[...,2]>50); body_=.60*g_.lift*sm((1-an/np.maximum(e_[None],1e-3))*1.6)*(1-(.75 if aside else 1)*np.exp(-(dl/(9 if aside else 17))**2)*(p[...,1]<wy))*(1-np.exp(-(np.hypot(p[...,0]-WH[0],p[...,1]-wy)/20)**2)); p=p+dd*(2.3-(.9 if aside else 3.6)*sink+body_)[...,None]; brow_=bool(g_.sweep) and k==KR-1 and p[...,1].mean()<70 and p[...,2].mean()>10; p=clear(p.reshape(-1,3),.75).reshape(p.shape) if brow_ else p; m=len(u); i_=np.array([[r*m+q for q in range(m-1)] for r in range(2)]).ravel(); f_=np.r_[np.c_[i_,i_+1,i_+m+1],np.c_[i_,i_+m+1,i_+m]]; pp=p.reshape(-1,3); f_=f_ if np.cross(pp[f_[0,1]]-pp[f_[0,0]],pp[f_[0,2]]-pp[f_[0,0]])@dd[1,1]>0 else f_[:,::-1]; j=int(rng.integers(4)); j=j if not os.environ.get('ROOT') else 3 if (np.median(sink)>.35 or np.median(np.hypot(p[...,0]-WH[0],p[...,1]-wy))<12) else j%3; v0=rng.uniform(.10,.16)
        V.append(pp); F.append(f_+n0); cp=pp.mean(0); no=nrm(cp-K.C); hi=sm((cp[1]-72)/38); fl_=(1-hi)*np.array([np.sign(cp[0]-px(cp[1])+1e-6)*.8,.3*g_.comb,-.7])+hi*(nrm((cp-WH)*[1,1,0])*.8+[0,0,-.7]); fl_=fl_ if not g_.sweep else (1-hi)*np.array([cp[0]*.010,1.,-.1])+hi*np.array([0,.3,-1.]); fl_=nrm(fl_-no*(fl_@no)); ac=np.cross(fl_,no); at_=(pp-cp)@fl_; U.append(np.c_[(j+.5+np.clip((pp-cp)@ac/25*.8,-.44,.44))/NS,1-np.clip(v0+.09+at_/150,.06,.6) if not brow_ else 1-np.clip((at_-at_.min())/150,.004,.6)])      # (combed back, its front edge is the uneven roots of the lock's picture, not a straight cut)
        N.append(dd.reshape(-1,3)); n0+=len(pp)
print('under-layer triangles',sum(len(q) for q in F)-sum(len(q) for q in F if q.max()<under))
V=np.concatenate(V); F=np.concatenate(F); U=np.concatenate(U); N=np.concatenate(N); neck=.5*sm((-70-V[:,2])/80); np.savez(sys.argv[1],V=V,F=F,uv=U,N=N,cap=0,P=P,T=T,UV=UV,H=H,hair=hair,neck=neck)
print('locks',len(cards),'ended at the skin',nend,'rings',NR,'triangles',len(F),'| hair: breadth',np.ptp(V[:,0]).round(),'top',V[:,2].max().round(),'back',V[:,1].max().round(),'lowest',V[:,2].min().round())
