"""block.py <head npz> <head texture> <out npz>: the moulded hairdo pressed to a skull of real size; zones only, no hair texture"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import skull as K
from PIL import Image
from scipy.spatial import cKDTree
h=np.load(sys.argv[1]); P,T,UV,mi=h['P'],h['T'],h['UV'],h['mi']; k=K.head_ids(h); im=np.asarray(Image.open(sys.argv[2]).convert('RGB').resize((1024,1024)),float)/255
w=np.array([[1/3]*3,[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]]); q=np.einsum('kj,fjc->fkc',w,UV)%1; col=im[((1-q[...,1])*1023).astype(int),(q[...,0]*1023).astype(int)].mean(1); lum=col@[.2126,.7152,.0722]; cen=P[T].mean(1); H=mi==k
FAIR=os.environ.get('FAIR')      # fair hair is no darker than skin: her hair mask (Resources/Ageing/<id>.png, red = hair on the head's picture) says what is hair
if FAIR: mk=np.asarray(Image.open(FAIR).convert('RGB').resize((1024,1024)),float)/255; lum=np.where(mk[((1-q[...,1])*1023).astype(int),(q[...,0]*1023).astype(int)][...,0].mean(1)>.4,.05,.5); lum=np.where((cen[:,1]<32)&(cen[:,2]<58)&(np.abs(cen[:,0])<60),.5,lum)      # (a stray spot of the mask on the forehead is no hair: it left a hole)
if os.environ.get('ASIS'):      # ASIS=1: a head cropped or shaved close (own_N3): its skull is true as it is, nothing is pressed (the press, meant for a moulded hairdo, drew the skin at the outer corners of his eyes 8 mm inward and tore them open)
    np.savez(sys.argv[3],drop=np.zeros(len(T),bool),P=P,P0=P,T=T,UV=UV,mi=mi,hair=H&(lum<.17)&((cen[:,2]>20)|(cen[:,1]>60))&(cen[:,2]>-125),k=k,lent=np.zeros(len(T),bool),reuv=np.zeros(len(T),bool)); print('cropped head, left as it is'); sys.exit()
low=q[...,1].mean(1)<.40                                                              # (the lower part of the picture: mouth, eyes, tie, bun)
inside=(cen[:,1]<62)&(cen[:,2]<12)&(np.abs(cen[:,0])<64)
hair=H&~inside&(((lum<.17)&((cen[:,2]>20)|(cen[:,1]>70)))|(low&(cen[:,1]>95))|((lum<.2)&(np.abs(cen[:,0])>84)&(cen[:,1]>36)&(cen[:,2]>-2))|((lum<.13)&(np.abs(cen[:,0])>56)&(cen[:,2]>4)))&(cen[:,2]>-125)
mir=np.array([-1.,1,1]); left=H&~hair&~inside&(cen[:,0]>40); Lp=cen[left]*mir; dm=cKDTree(Lp).query(cen)[0]
hair|=H&~inside&(cen[:,0]<-50)&(cen[:,1]>25)&(cen[:,2]>-4)&(cen[:,2]<60)&(lum<.2)&(dm>3)
high=H&~hair&~inside&(((cen[:,1]>42)&(cen[:,2]>62))|((cen[:,1]>112)&(cen[:,2]>-40))); print('bright patches high on the head and behind, hair all the same: faces',int(high.sum()),'by light',lum[high].min().round(3) if high.any() else 0,lum[high].max().round(3) if high.any() else 0); hair|=high      # (a lit lock was brighter than hair may be, was taken for skin and stood out of the new hair as a lump: own_P60)
skin=H&~hair&~inside; sv=np.unique(T[skin]); hv=np.setdiff1d(np.unique(T[hair]),sv)
# a point sits in the mesh several times (picture seams): what is skin anywhere is skin
t=cKDTree(P[sv]); d,_=t.query(P[hv]); hv=hv[d>.05]
b=np.load(HAIR+'skull.npz'); Q=K.bald(b); BR,LN,TOP=[float(x) for x in (sys.argv[4].split(',') if len(sys.argv)>4 else (150,190,112))]
gl=-h['P'][sv][(np.abs(P[sv][:,0])<5)&(P[sv][:,2]>12)&(P[sv][:,2]<30),1].min(); s=np.array([BR/168,1,TOP/117]); y0=Q[(np.abs(Q[:,0])<6)&(Q[:,2]>12)&(Q[:,2]<30)][:,1].min(); y1=np.percentile(Q[Q[:,2]>0][:,1],99.7); Q=Q*s; Q[:,1]=-gl+(Q[:,1]-y0)*LN/(y1-y0)
f=K.fit(Q); u=(P-K.C); r=np.linalg.norm(u,axis=1); u=u/r[:,None]; base=f(u)
if FAIR:      # points of the old hairdo that the mask calls skin (a face half on, half off it) stood 3 cm off the head and drew the skull out to them: own_F1
    c_=np.unique(T[H&~inside]); far=c_[(r[c_]-base[c_]>6)&(P[c_][:,2]>20)&((P[c_][:,1]>24)|(P[c_][:,2]>74)|(np.abs(P[c_][:,0])>76))]; hv=np.union1d(hv,far); sv=np.setdiff1d(sv,far); print('old hair taken for skin, pressed too: points',len(far))
# her own skin near the hairline draws the skull to it, over 2 cm
S_=sv[((P[sv][:,2]>5)&(P[sv][:,1]<75)|(P[sv][:,1]>105)&(P[sv][:,2]>-90))&(P[sv][:,0]>-48)]; Sm=S_[P[S_][:,0]>48]; ref=np.r_[P[S_],P[Sm]*mir]; e=np.clip(np.r_[r[S_]-base[S_],r[Sm]-base[Sm]],-9,9); tr=cKDTree(ref); X=K.C+u[hv]*base[hv][:,None]
for _ in range(3): d,i=tr.query(X,k=12); g=np.exp(-(d/12)**2)+1e-6; own=(g*e[i]).sum(1)/g.sum(1)*np.exp(-(d[:,0]/22)**2); X=K.C+u[hv]*(base[hv]+own)[:,None]
d,i=tr.query(X,k=12); 
lift=.6+4.9*np.clip(d[:,0]/30,0,1)                                                    # pulled-back hair: 2.5 mm at its edge, 5.5 over the crown
new=P.copy(); new[hv]=K.C+u[hv]*(base[hv]+own+lift)[:,None]; m=hv[(P[hv][:,2]<-60)]     # below the skull: onto the nape
shell=np.zeros(len(T),bool)
if FAIR: w_=np.unique(T[H]); w_=w_[(np.abs(new[w_][:,0])>64.5)&(new[w_][:,1]<36)&(new[w_][:,2]>-45)&(new[w_][:,2]<48)]; new[w_,0]=np.sign(new[w_,0])*(64.5-.10*np.clip(36-new[w_][:,1],0,60)); w_=np.unique(T[H&~inside]); w_=w_[(np.abs(new[w_][:,0])>36)&(new[w_][:,1]<80)&(new[w_][:,2]>14)&(new[w_][:,2]<86)]; r_=np.linalg.norm(new[w_]-K.C,axis=1); u_=(new[w_]-K.C)/r_[:,None]; b_=f(u_); o_=np.clip(r_-b_,-2.5,2.5); q9=new[w_].copy()
if FAIR:      # the temples as one smooth skin over the skull: what the old hairdo left stands off it by up to 2 cm, and pressed point by point it left a crease in the skin before it
    g_=[np.array([])]; t9=cKDTree(K.C+u_*b_[:,None]); d9,i9=t9.query(K.C+u_*b_[:,None],k=min(60,len(w_))); g9=np.exp(-(d9/7.)**2)*np.where(np.abs(r_-b_)<4,1.,.05)[i9]; sm9=(g9*o_[i9]).sum(1)/g9.sum(1); k9=np.clip((np.abs(q9[:,0])-38)/9,0,1)*np.clip((q9[:,2]-14)/12,0,1); new[w_]=K.C+u_*(r_+(b_+sm9-r_)*k9)[:,None]; print('temples laid smooth over the skull: points',len(w_),'moved by up to',np.abs((b_+sm9-r_)*k9).max().round(1))
if FAIR: ax_=np.abs(new[T][:,:,0]).max(1); shell=H&(((lum<.17)&((cen[:,2]<-60)|((np.abs(cen[:,0])>58)&(cen[:,2]<18)&(cen[:,1]<118))))|((ax_>79)&(cen[:,2]>-125))|((np.abs(cen[:,0])>75)&(cen[:,2]<-120))); print('hanging hair left out, ears and neck lie behind it: faces',int(shell.sum()))      # (nothing of a head without ears is wider than 158 mm: what is, is the old hairdo)
if os.environ.get('LOB'): from lob import lift; shell,w_,to_=lift(P,T,H,cen,lum,inside,f,np.unique(T[skin&(cen[:,1]<70)])); new[w_]=to_
MIRROR=not (FAIR and not os.environ.get('MIRROR')); lock=shell.copy(); lent=np.zeros(len(T),bool); bright=np.zeros(len(T),bool); vs=np.zeros(0,int)      # loose hair covers both ears: her two sides stay her own (own_F1: the mirrored temple left a crack over the brow)
if not MIRROR: np.save(WORK+'patch_src.npy',vs)
if MIRROR:
    # her right ear, temple and sideburn come from the clean left side, mirrored; the skin round them is drawn to meet the patch
    UV=UV.copy(); mi=mi.copy()
    def box(c,s,g): x0=50-13*np.clip((c[:,2]-26)/18,0,1); return H&(c[:,0]*s>x0-g)&(c[:,1]>38-70*np.clip((c[:,2]-6)/16,0,1)-g)&(c[:,1]<114+g)&(c[:,2]>-44-g)&(c[:,2]<92+g)
    cn=new[T].mean(1); g_=box(cn,-1,-2); dv=K.sample(new,T[g_],60000); LF=np.where(H&(cn[:,0]>4)&((cKDTree(dv).query(cn*mir)[0]<np.where(cn[:,2]>24,38,13))|(cKDTree(dv).query(new[T].reshape(-1,3)*mir)[0].reshape(-1,3).min(1)<7))&~(inside&(np.abs(cn[:,0])<50)))[0]; Q2=K.sample(new,T[H&(cn[:,0]>20)],200000)*mir; R=np.unique(T[H]); R=R[new[R][:,0]<-22]; X=new[R]
    o=np.maximum.reduce([X[:,0]+50-13*np.clip((X[:,2]-26)/18,0,1),38-70*np.clip((X[:,2]-6)/16,0,1)-X[:,1],X[:,1]-114,-44-X[:,2],X[:,2]-92]); d2,i2=cKDTree(Q2).query(X); w2=(np.clip(2-o/14,0,1)*(d2<20))[:,None]; new[R]=X*(1-w2)+Q2[i2]*w2
    gone=box(cn,-1,-2); vs=np.unique(T[LF]); mp=np.full(len(P),-1); mp[vs]=np.arange(len(vs))+len(new); Pm=new[vs]*mir; q_=new[vs]; oo=cKDTree(dv).query(Pm)[0]; v_=Pm-K.C; v_/=np.linalg.norm(v_,axis=1,keepdims=True); Pm=Pm-v_*(.12*np.clip((oo-1)/3,0,1)+.45*np.clip((oo-6)/8,0,1))[:,None];   # its rim lies a hair under the skin round it
    new=np.r_[new,Pm]; P=np.r_[P,Pm]; T=np.r_[T,mp[T[LF]][:,::-1]]; uL=UV[LF][:,::-1].copy(); up_=uL[...,1].mean(1)>.53; uL[up_,:,0]=1-uL[up_,:,0]; UV=np.r_[UV,uL]      # the shape is her left side's, the picture her own right side's: the photograph is laid out the same on both sides, so it meets the skin round it
    np.save(WORK+'patch_src.npy',vs); hair=np.r_[hair,hair[LF]]; col=np.r_[col,col[LF]]; lum=np.r_[lum,lum[LF]]; cen=np.r_[cen,cen[LF]*mir]; mi=np.r_[mi,mi[LF]]; H=mi==k; gone=np.r_[gone,np.zeros(len(LF),bool)]; print('side patch',len(LF),'faces for',gone.sum())
    nL=len(LF); c1=new[T].mean(1); lc=lum[-nL:]; kt=cKDTree(c1[-nL:]); cv=cKDTree(K.sample(new,T[-nL:],120000)); near=np.where(H&~gone&(c1[:,0]<-20)&(np.arange(len(T))<len(T)-nL))[0]; q_=np.concatenate([c1[near][:,None],new[T[near]]],1); cov=cv.query(q_.reshape(-1,3))[0].reshape(-1,4).max(1)<3.5; lp=lc[kt.query(c1[near],k=3)[1]].mean(1)
    bad=near[cov&(((c1[near][:,1]>8)&(c1[near][:,2]>-5)&(c1[near][:,2]<32)&(lum[near]<.85*lp))|(hair[near]&(c1[near][:,2]>66)&(c1[near][:,1]<30)))]; gone[bad]=True; print('scraps of the old roll dropped',len(bad)); lock=gone
    bright=hair&(col.max(1)>.2)&(cen[:,1]>120); g0=np.where(hair&(lum>.02)&(lum<.06)&(cen[:,1]>120))[0]; 0
    if bright.any() and not FAIR: UV[bright]=UV[g0[cKDTree(cen[g0]).query(cen[bright])[1]]]
    # one skin: the hole is cut along edges that the mesh has on both sides, the patch is exactly the faces inside that line, and the points of the line are the same points (two skins over each other drew thin dark lines on the forehead and the cheek)
    N0=len(T)-nL; wo=np.unique(np.round(P[:len(P)-len(vs)]/.01).astype(int),axis=0,return_inverse=True)[1].ravel(); T0=T[:N0]; c0=new[T0].mean(1); W0=wo[T0]; Lf=np.where((mi[:N0]==k)&(cen[:N0,0]>1.5))[0]; Rf=(mi[:N0]==k)&(cen[:N0,0]<-1.5)
    mu=UV[Lf].copy(); up_=mu[...,1].mean(1)>.53; mu[up_,:,0]=1-mu[up_,:,0]; tw={}; ri=np.where(Rf)[0]; du,iu=cKDTree(mu.reshape(-1,2)).query(UV[ri].reshape(-1,2),k=4); lw=W0[Lf].ravel()[iu]; pw=np.zeros((wo.max()+1,3)); pw[wo]=new[:len(wo)]; rw=W0[ri].ravel(); off=np.linalg.norm(pw[lw]*mir-pw[rw][:,None],axis=2); cost=np.where((du<2.5/1024)&(off<9),off+du*1024,1e9); bj=cost.argmin(1); bc=cost.min(1)
    for a_,b_,c_ in zip(rw,lw[np.arange(len(rw)),bj],bc):
        if c_<1e8 and (a_ not in tw or c_<tw[a_][1]): tw[a_]=(b_,c_)
    tw={a_:b_[0] for a_,b_ in tw.items()}; ek=lambda F:np.sort(F[:,[[0,1],[1,2],[2,0]]].reshape(-1,2),1); EL={tuple(e_) for e_ in ek(W0[Lf])}; seen=lambda c_:(c_[...,1]<78)&(c_[...,2]<88)&(c_[...,2]>-90)
    def line(gone_):               # edges with a face of hers on one side and the hole on the other
        a_=np.where(Rf&~gone_[:N0])[0]; b_=np.where(Rf&gone_[:N0])[0]; ea=ek(W0[a_]); hb={tuple(e_) for e_ in ek(W0[b_])}; m_=np.array([tuple(e_) in hb for e_ in ea]); return ea[m_],np.repeat(a_,3)[m_]
    for it in range(60):
        e_,f_=line(gone); un=np.array([not((a_ in tw) and (b_ in tw) and tuple(sorted((tw[a_],tw[b_]))) in EL) for a_,b_ in e_])&seen(pw[e_].mean(1))
        if not un.any(): break
        gone[f_[un]]=True
    e_,f_=line(gone); vis=seen(pw[e_].mean(1)); wall={tuple(sorted((tw[a_],tw[b_]))) for a_,b_ in e_[vis] if a_ in tw and b_ in tw}
    # fill: from the middle of the patch outward, never over the line
    cl=c0[Lf]*mir; lf_=set(LF.tolist()); kept=cKDTree(c0[Rf&~gone[:N0]]); hole=cKDTree(K.sample(new,T0[Rf&gone[:N0]],60000)); dk=kept.query(cl)[0]; sd=(dk>7)&(hole.query(cl)[0]<3); by={}
    for n_,f in enumerate(Lf):
        for a_ in (0,1,2): by.setdefault(tuple(sorted((W0[f][a_],W0[f][(a_+1)%3]))),[]).append(n_)
    inn=sd.copy(); st=list(np.where(sd)[0]); vs_=seen(cl)
    while st:
        n_=st.pop(); f=Lf[n_]
        for a_ in (0,1,2):
            q=tuple(sorted((W0[f][a_],W0[f][(a_+1)%3])))
            if q in wall: continue
            for m_ in by[q]:
                if not inn[m_] and (vs_[m_] and vs_[n_] or (not vs_[m_] and Lf[m_] in lf_)): inn[m_]=True; st.append(m_)
    add=Lf[inn]; print('hole',int((Rf&gone[:N0]).sum()),'faces, line',int(vis.sum()),'edges on the face after',it,'rounds, without a twin',int(un.sum()),'| patch',len(add),'faces (it was',nL,')')
    # the patch again, from those faces: her left side mirrored, its rim set on her own points
    old=np.arange(len(T))<N0; vs=np.unique(T0[add]); mp=np.full(len(wo),-1); mp[vs]=np.arange(len(vs))+len(wo); Pm=new[vs]*mir; back={b_:a_ for a_,b_ in tw.items() if a_ in set(e_[vis].ravel().tolist())}; rim=np.array([wo[v] in back for v in vs]); to=np.array([pw[back[wo[v]]] if wo[v] in back else [0,0,0] for v in vs],float); mv=to[rim]-Pm[rim]; print('rim points',int(rim.sum()),'moved mm: middle, most',np.median(np.linalg.norm(mv,axis=1)).round(2),np.linalg.norm(mv,axis=1).max().round(2))
    dn,jn=cKDTree(Pm[rim]).query(Pm,k=8); wt=1/np.maximum(dn,.05)**2; fall=np.clip(1-dn[:,0]/22,0,1); fall=fall*fall*(3-2*fall); Pm=Pm+((wt[...,None]*mv[jn]).sum(1)/wt.sum(1)[:,None])*fall[:,None]; Pm[rim]=to[rim]
    hid=~seen(Pm); g=kept.query(Pm)[0]; v_=Pm-K.C; v_/=np.linalg.norm(v_,axis=1,keepdims=True); Pm-=v_*(.45*hid*np.clip(1-g/8,0,1))[:,None]*(~rim)[:,None]      # under the hair, where the two still overlap, it lies a little lower
    uL=UV[add][:,::-1].copy(); up_=uL[...,1].mean(1)>.53; uL[up_,:,0]=1-uL[up_,:,0]; new=np.r_[new[:len(wo)],Pm]; P=np.r_[P[:len(wo)],Pm]; T=np.r_[T0,mp[T0[add]][:,::-1]]; UV=np.r_[UV[:N0],uL]; hair=np.r_[hair[:N0],hair[add]]; mi=np.r_[mi[:N0],mi[add]]; gone=np.r_[gone[:N0],np.zeros(len(add),bool)]; bright=np.r_[bright[:N0],bright[add]]; np.save(WORK+'patch_src.npy',vs); lock=gone
    lob=np.zeros(len(T),bool); lob[:N0]=shell[:N0]; lob[N0:N0+len(add)]=shell[add]; lock=lock|lob[:len(lock)]
    print('lock faces',lock.sum(),'bright',bright.sum())
    # her own jaw and temple are kept just under the edge of the mirrored piece, which does not meet it point for point: through the slits one saw dark dots along the jaw (own_P13, P17)
    _R=np.unique(new.round(2),axis=0,return_inverse=True)[1].ravel(); _k=np.zeros(_R.max()+1,bool); _on=np.zeros(len(T),bool); _on[:len(lock)]=lock; _k[_R[np.unique(T[~_on])]]=True; _c=new[T].mean(1); _jaw=_on&~lob&~hair[:len(T)]&(((_c[:,2]<-52)&(_c[:,2]>-120)&(_c[:,1]<84))|((_c[:,2]<46)&(_c[:,2]>-60)&(_c[:,1]<56))); _e=np.sort(_R[T[~_on&(mi==k)]][:,[[0,1],[1,2],[2,0]]].reshape(-1,2),1); _q=np.zeros((_R.max()+1,3)); _q[_R]=new; _e,_ne=np.unique(_e,axis=0,return_counts=True); _e=_e[_ne==1]; _m=_q[_e].mean(1); _gap=_m[(np.linalg.norm(_q[_e[:,0]]-_q[_e[:,1]],axis=1)>.3)&(_m[:,0]<-20)&(_m[:,2]>-125)&(_m[:,2]<50)&(_m[:,1]<88)]
    if len(_gap): _jaw&=cKDTree(_gap).query(_c)[0]<14
    else: _jaw[:]=False      # (only beside a slit that is really there: where the patch closes, the old skin came through the new one as dark scratches by the brow, own_W6)
    _in=~_k[_R]; _u=np.unique(T[_jaw]); _u=_u[_in[_u]]
    _n=np.cross(new[T[:,1]]-new[T[:,0]],new[T[:,2]]-new[T[:,0]]); _N=np.zeros_like(new); [np.add.at(_N,T[_jaw][:,q],_n[_jaw]) for q in range(3)]; _N/=np.maximum(np.linalg.norm(_N,axis=1),1e-6)[:,None]; _s=np.sign(((new[_u]-np.array([0.,50.,-40.]))*_N[_u]).sum(1)); new=new.copy(); new[_u]-=1.1*(_N[_u]*_s[:,None]); lock=_on&~_jaw; print('jaw and temple kept under the edge: faces',int(_jaw.sum()),'points sunk',len(_u))
if FAIR:      # at the temples the old hairdo's own picture lies on what is now skin: those faces are marked (`lent`), and under.py paints her own skin into their own place on the picture (own_F1; given the picture of other skin of hers, face by face, they stood there as patches, and nothing could be painted across them)
    c_=new[T].mean(1); on_=(mi==k)&~lock; nrm_=lambda v:v/np.maximum(np.linalg.norm(v,axis=1),1e-9)[:,None]; z_=on_&(np.abs(c_[:,0])>np.where((c_[:,1]<36)&(c_[:,2]>52),38,44))&(c_[:,1]<74)&(c_[:,2]>-70)&(c_[:,2]<np.where((np.abs(c_[:,0])>38)&(c_[:,1]<36),86,np.where(np.abs(c_[:,0])>48,68,52))); q_=UV.mean(1)%1; px_=im[((1-q_[:,1])*1023).astype(int),(q_[:,0]*1023).astype(int)]; mk_=mk[((1-(UV[...,1]%1))*1023).astype(int),((UV[...,0]%1)*1023).astype(int)][...,0].max(1)>.25
    ck=on_&(np.abs(c_[:,0])>36)&(np.abs(c_[:,0])<62)&(c_[:,1]<44)&(c_[:,2]>-60)&(c_[:,2]<10)&~mk_; tone=np.median(px_[ck],0); odd=np.abs(np.log(np.maximum(px_,.02)/tone)).max(1)>.30; lit_=px_.sum(1)>1.16*tone.sum(); bad_=z_&(((c_[:,2]>40)&(mk_|lit_)&(np.abs(c_[:,0])>40))|((np.abs(c_[:,0])>58)&(c_[:,1]>14)&(mk_|odd))); good_=np.where(on_&~bad_&~mk_&~odd&(np.abs(c_[:,0])>30)&(c_[:,1]<74)&(c_[:,2]>-80)&(c_[:,2]<60))[0]
    good_=good_[(px_[good_].min(1)/tone.min()>.80)&~((c_[good_][:,2]>2)&(c_[good_][:,2]<30)&(np.abs(c_[good_][:,0])<60))]      # (not from the end of her brow, nor the shade beside the eye)
    if len(good_)>8: hair[np.where(bad_)[0]]=False; lent=bad_
    n_=np.cross(new[T[:,1]]-new[T[:,0]],new[T[:,2]]-new[T[:,0]]); n_/=np.maximum(np.linalg.norm(n_,axis=1),1e-9)[:,None]; fl_=on_&(np.abs(c_[:,0])>38)&(c_[:,1]<46)&(c_[:,2]>-40)&(c_[:,2]<86)&((n_*nrm_(c_-K.C)).sum(1)<-.1)
    for _ in range(6):      # a flap of the old hairdo that looks inward, and what hangs on by it alone: a face with two open edges beside it goes too
        lock=lock|fl_; w4=np.unique((new/.05).round(),axis=0,return_inverse=True)[1].ravel(); o4=np.where((mi==k)&~lock)[0]; e4=np.sort(np.stack([w4[T[o4]][:,[0,1]],w4[T[o4]][:,[1,2]],w4[T[o4]][:,[2,0]]],1).reshape(-1,2),1); _,i4,k4=np.unique(e4,axis=0,return_inverse=True,return_counts=True); two=(k4[i4.ravel()]==1).reshape(-1,3).sum(1)>=2; g4=o4[two]; g4=g4[(np.abs(c_[g4][:,0])>50)&(c_[g4][:,1]<46)&(c_[g4][:,2]>-40)&(c_[g4][:,2]<48)]
        if not len(g4): break
        fl_=np.zeros(len(T),bool); fl_[g4]=True
    q4=np.where((mi==k)&~lock&(np.abs(c_[:,0])>46)&(c_[:,1]<48)&(c_[:,2]>-24)&(c_[:,2]<74))[0]; A4=new[T[q4]]; m4=np.cross(A4[:,1]-A4[:,0],A4[:,2]-A4[:,0]); m4/=np.maximum(np.linalg.norm(m4,axis=1),1e-9)[:,None]; dbl=np.zeros(len(q4),bool)      # a second skin in front of the first: what stands 1 to 11 mm off another face of hers that looks the same way goes (it threw a shadow beside the brow)
    for i4_ in range(len(q4)):
        o_=A4[i4_].mean(0); d_4=-m4[i4_]; e1,e2=A4[:,1]-A4[:,0],A4[:,2]-A4[:,0]; pv=np.cross(d_4,e2); dt=(e1*pv).sum(1); iv=1/np.where(np.abs(dt)<1e-6,1e9,dt); tv=o_-A4[:,0]; u_4=(tv*pv).sum(1)*iv; qv=np.cross(tv,e1); w_4=(qv@d_4)*iv; t_4=(e2*qv).sum(1)*iv; h4=(u_4>=0)&(w_4>=0)&(u_4+w_4<=1)&(t_4>1)&(t_4<11)&((m4@m4[i4_])>.3); dbl[i4_]=h4.any()
    lock[q4[dbl]]=True; print('second skin dropped at the temples: faces',int(dbl.sum()))
    w5=np.unique((new/.05).round(),axis=0,return_inverse=True)[1].ravel(); o5=np.where((mi==k)&~lock)[0]; e5=np.stack([T[o5][:,[0,1]],T[o5][:,[1,2]],T[o5][:,[2,0]]],1).reshape(-1,2); _,i5,k5=np.unique(np.sort(w5[e5],1),axis=0,return_inverse=True,return_counts=True); m5=new[e5].mean(1); q5=np.unique(w5[e5[(k5[i5.ravel()]==1)&(np.abs(m5[:,0])>38)&(m5[:,1]<56)&(m5[:,2]>-24)&(m5[:,2]<78)]]); A5=new[T[o5]]; n5=np.cross(A5[:,1]-A5[:,0],A5[:,2]-A5[:,0]); n5/=np.maximum(np.linalg.norm(n5,axis=1),1e-9)[:,None]; sunk=0; go={}      # where that sheet ends in front of her own skin its open edge threw a thin dark line: the edge dips under the skin behind it
    for g5 in q5:
        v5=np.where(w5==g5)[0]; p5=new[v5[0]]; d5=-nrm_((p5-K.C)[None])[0]; e1,e2=A5[:,1]-A5[:,0],A5[:,2]-A5[:,0]; pv=np.cross(d5,e2); dt=(e1*pv).sum(1); iv=1/np.where(np.abs(dt)<1e-6,1e9,dt); tv=p5-A5[:,0]; u5=(tv*pv).sum(1)*iv; qv=np.cross(tv,e1); y5=(qv@d5)*iv; t5=(e2*qv).sum(1)*iv; h5=(u5>=-.02)&(y5>=-.02)&(u5+y5<=1.02)&(t5>.05)&(t5<9)&((n5@d5)<-.2)&~(w5[T[o5]]==g5).any(1)
        if h5.any(): go[g5]=(v5,p5+d5*(t5[h5].min()+1.3)); sunk+=1
    for v5,p5 in go.values(): new[v5]=p5
    print('open edge dipped under her skin: places',sunk,'of',len(q5))
    print('flaps of the old hair dropped at the temples: faces',int((lock&on_).sum()))
    print('old hair on the temples given her own skin: faces',int(bad_.sum()),'from',len(good_))
# ears the photographed hair hides: what still stands wider than 82 mm there is the old hair's edge, and it came through the new hair as dark specks (own_P60)
_h=(mi==k)&~lock; _c=new[T].mean(1); _z=_h&(np.abs(_c[:,0])>60)&(_c[:,1]>70)&(_c[:,1]<125)&(_c[:,2]>-60)&(_c[:,2]<35); _q=UV.mean(1)%1; _l=im[((1-_q[:,1])*1023).astype(int),(_q[:,0]*1023).astype(int)]@[.2126,.7152,.0722]
if _z.any() and np.median(_l[_z])<.17: _e=np.unique(T[_z]); _e=_e[np.abs(new[_e][:,0])>82]; new[_e,0]=np.sign(new[_e,0])*81; print('hidden ears: points drawn in',len(_e))
if FAIR:      # small holes that the side patch leaves on the forehead: the points of a few open edges that hang together are closed over from their middle, pictured from the skin round them (own_F1: two pinholes; their edges make no clean ring)
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; from scipy.spatial import ConvexHull
    pl_=np.unique((new/.05).round(),axis=0,return_inverse=True)[1].ravel(); on_=np.where((mi==k)&~lock)[0]; t_=pl_[T[on_]]; e_=np.sort(np.r_[t_[:,[0,1]],t_[:,[1,2]],t_[:,[2,0]]],1); fi=np.r_[on_,on_,on_]; ci=np.repeat([0,1,2],len(on_)); _,iv,nn_=np.unique(e_,axis=0,return_inverse=True,return_counts=True); X_=new[T[fi,ci]]
    op=np.where((nn_[iv.ravel()]==1)&(X_[:,1]<34)&(X_[:,2]>20)&(X_[:,2]<88)&(np.abs(X_[:,0])<62))[0]; lab=connected_components(coo_matrix((np.ones(len(op)),(e_[op,0],e_[op,1])),(pl_.max()+1,)*2),directed=False)[1][e_[op,0]]; nT,nU,nP=[],[],[]
    for g_ in np.unique(lab):
        q_=op[lab==g_]; vi=np.unique(np.r_[T[fi[q_],ci[q_]],T[fi[q_],(ci[q_]+1)%3]]); X=new[vi]
        if len(q_)>16 or np.ptp(X,0).max()>30 or np.ptp(X,0).max()<.6: continue
        o_=X.mean(0)-K.C; o_/=np.linalg.norm(o_); a_=np.cross(o_,[0,0,1.]); a_/=np.linalg.norm(a_); b_=np.cross(o_,a_); Y=np.c_[X@a_,X@b_]
        try: hu=ConvexHull(Y).vertices
        except Exception: continue
        uv_=np.median(np.array([UV[f_,c_] for f_,c_ in zip(fi[q_],ci[q_])]),0); Z=np.r_[X[hu],X.mean(0)[None]]-o_*.12; n_=len(new)+sum(map(len,nP)); nP.append(Z); m_=len(hu)
        for r_ in range(m_):
            t3=[n_+m_,n_+r_,n_+(r_+1)%m_]; w3=np.cross(Z[r_]-Z[m_],Z[(r_+1)%m_]-Z[m_])@o_; nT.append(t3 if w3>0 else t3[::-1]); nU.append([uv_]*3)
    print('pinholes on the forehead closed:',len(nP),'with faces',len(nT))
    if nT: q9=np.concatenate(nP); new=np.r_[new,q9]; P=np.r_[P,q9]; T=np.r_[T,np.array(nT)]; UV=np.r_[UV,np.array(nU)]; mi=np.r_[mi,np.full(len(nT),k)]; hair=np.r_[hair,np.zeros(len(nT),bool)]; lock=np.r_[lock,np.zeros(len(nT),bool)]
reuv=np.zeros(len(T),bool)
if os.environ.get('SCRAPS'):      # SCRAPS=1: what long moulded hair leaves behind once it is gone (own_F3): loose dark bits of a few triangles by the brow and on the shoulders, and dark edges on the neck by the collar; a pinhole closed with dark hair's picture gets her skin's
    q9=~lock&(mi==np.bincount(mi[hair],minlength=4).argmax()); at9={}; up9_=np.arange(len(T))
    def ro9(i):
        while up9_[i]!=i: up9_[i]=up9_[up9_[i]]; i=up9_[i]
        return i
    for i in np.where(q9)[0]:
        for v in T[i]: up9_[ro9(i)]=ro9(at9.setdefault(tuple(new[v].round(1)),i))
    g9=np.array([ro9(i) if q9[i] else -1 for i in range(len(T))]); id9,n9=np.unique(g9[q9],return_counts=True); c9=new[T].mean(1); u9=UV.mean(1)%1; im9=np.asarray(Image.open(sys.argv[2]).convert('L').resize((1024,1024)),float); b9=im9[((1-u9[:,1])*1023).astype(int),(u9[:,0]*1023).astype(int)]
    w9=np.array([[1/3]*3,[.8,.1,.1],[.1,.8,.1],[.1,.1,.8]]); v9=np.einsum('kj,fjc->fkc',w9,UV)%1; m9=im9[((1-v9[...,1])*1023).astype(int),(v9[...,0]*1023).astype(int)].min(1)
    own9=(T>=len(h['P'])).any(1); small=np.isin(g9,id9[n9<13])&~own9; low9=q9&~hair&~small&(((b9<75)&((c9[:,2]<-85)|own9))|((m9<80)&(c9[:,2]<-120))); ok_=q9&~hair&~small&~own9&(b9>105)&((np.abs(c9[:,2])<200)&((c9[:,2]<-60)|(c9[:,2]>34))); lock=lock|small
    if low9.any() and ok_.any(): from scipy.spatial import cKDTree as t9; j9=np.where(ok_)[0]; UV[low9]=UV[j9[t9(c9[ok_]).query(c9[low9])[1]]]; reuv=low9
    print('scraps left out',int(small.sum()),'dark edges on the neck given her skin',int(low9.sum()))
    flap9=q9&~lock&~hair&~own9&(v9[...,1].max(1)<.14)&(m9<72)&(c9[:,1]<45)&(c9[:,2]>-20)&(c9[:,2]<90)&(np.abs(c9[:,0])>24)&((np.abs(c9[:,0])>50)|(c9[:,2]>28))      # (not her irises, which lie at the foot of the picture too) a flap of the old hair over the temple, pictured from the strands at the foot of the picture: her skin lies whole 3 mm under it (own_F3: two dark specks by the brow)
    lock=lock|flap9; print('flap of the old hair over the temples dropped',int(flap9.sum()))
    g8=np.median(im9[((1-v9[...,1])*1023).astype(int),(v9[...,0]*1023).astype(int)],1)      # a row of faces before the marked ones that still carries the old hairdo's picture: a dark ribbon down the temple between skin and skin
    tem9=(q9&~lock&~hair&~own9&(g8<95)&(np.abs(c9[:,0])>50)&(np.abs(c9[:,0])<72)&(c9[:,1]>6)&(c9[:,1]<45)&(c9[:,2]>-12)&(c9[:,2]<48))[:len(lent)]; print('faces at the temples still dark with the old hair, marked too',int((tem9&~lent).sum())); lent=lent|tem9
np.savez(sys.argv[3],drop=lock,P=new,P0=P,T=T,UV=UV,mi=mi,hair=hair,k=k,lent=np.r_[lent,np.zeros(len(T)-len(lent),bool)],reuv=reuv)
z=new[hv]; print('hair points',len(hv),'pressed by mm: median',np.median(r[hv]-np.linalg.norm(new[hv]-K.C,axis=1)).round(1),'| breadth',np.ptp(z[z[:,2]>25][:,0]).round(),'length',(z[z[:,2]>0][:,1].max()+gl).round(),'top',z[:,2].max().round())
if len(sys.argv)>5:
    m=H&(c1[:,0]<-70)&(c1[:,1]<95)&(c1[:,1]>30)&(c1[:,2]>-8)&(c1[:,2]<50); Lall=cen[H&(cen[:,0]>40)]*mir; dd=cKDTree(Lall).query(c1)[0]
    for i in np.where(m)[0]: print(cen[i].round(0),c1[i].round(0),'hair' if hair[i] else 'SKIN','lum',lum[i].round(2),'dm',dm[i].round(1),'inside' if inside[i] else '')
