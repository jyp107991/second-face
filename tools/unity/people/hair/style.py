"""A hairstyle grown from a head's own scalp: style.py <head.npz> <head texture> <style json> <out dir>. Writes hair.npz (points in the eyes'
frame, faces, uv, the share of each point that follows the neck) and the hair's one texture (2048): the scalp seen from above in its corner,
the strands' lengths beside it, the coils' cards below. The hairdo moulded into the head is named for hair_put.py to take off."""
from scipy.ndimage import gaussian_filter
import sys, os, json, numpy as np, cv2
from PIL import Image
from scipy.spatial import cKDTree
from scipy.interpolate import CubicSpline
import scalp as SC, strips as ST, locks as LK
C=SC.C; N=2048; CAP=1280; TH=2.62; KAX=np.radians(14)
AX=np.array([0,np.sin(KAX),np.cos(KAX)]); XA=np.array([1.,0,0]); YA=np.cross(AX,XA)      # up through the crown; left; back
def dirs(th,ph): return np.cos(th)[...,None]*AX+np.sin(th)[...,None]*(np.sin(ph)[...,None]*XA-np.cos(ph)[...,None]*YA)
def angs(d): return np.arccos(np.clip(d@AX,-1,1)),np.arctan2(d@XA,-(d@YA))
STRIP={'braid':(1288,1416),'twist':(1424,1552),'loc':(1560,1688),'cornrow':(1696,1824),'coil':(1832,2040),'band':(2042,2047),'plait':(1860,2032)}
def hairline(E,sex,hl):
    """the hair's edge all round, from the forehead to the nape, as an angle from the crown for every turn about it (mm in the eyes' frame)"""
    ex=abs(E[0][0]+(-E[1][0]))/2; ey=(E[0][1]+E[1][1])/2; ez=(E[0][2]+E[1][2])/2; f=hl.get('front',61.); r=hl.get('recede',0.)
    L=[(0,-24,f),(16,-23,f),(32,-17,f-1+r*.3),(47,-6,f-7+r),(57,8,f-20+r),(63,20,f-33+r*.6),(66,30,f-40),(68,40,ez+34),(70,ey-32,ez+14),(71,ey-25,ez+4+hl.get('burn',0)),(71,ey-19,ez+22),(70,ey-8,ez+33),
       (70,ey+6,ez+33),(69,ey+19,ez+22),(66,ey+26,ez+2),(60,ey+32,ez-18),(50,ey+40,ez-36),(38,ey+46,ez-47),(18,ey+52,ez-52),(0,ey+53,ez-53)]
    if hl.get('round'):       # a woman's: one curve from the middle of the forehead to the temple, no corners
        L=[(0,-24,f),(14,-23,f-.5),(27,-19,f-3.5),(39,-11,f-9),(49,0,f-17),(57,12,f-28),(62,22,f-39),(65,28,ez+20),(68,28,ez+10),(70,ey-30,ez+3+hl.get('burn',0)),(71,ey-24,ez-1+hl.get('burn',0)),(71,ey-17,ez+16)]+L[11:]
    P=np.array(L,float); d=P-C; d/=np.linalg.norm(d,axis=1)[:,None]; t,p=angs(d); p=np.abs(p); p[0]=0; p[-1]=np.pi
    o=np.argsort(p); p,t=p[o],t[o]; k=np.r_[True,np.diff(p)>1e-3]; p,t=p[k],t[k]
    pp=np.r_[-p[::-1][:-1],p,2*np.pi-p[::-1][1:]]; tt=np.r_[t[::-1][:-1],t,t[::-1][1:]]
    from scipy.interpolate import PchipInterpolator
    F=PchipInterpolator(pp,tt); return lambda ph:F((np.asarray(ph)+np.pi)%(2*np.pi)-np.pi)
def rayhit(P,T,d):
    """the farthest place each ray from C meets the faces"""
    a,b,c=P[T[:,0]]-C,P[T[:,1]]-C,P[T[:,2]]-C; e1,e2=b-a,c-a; out=np.full(len(d),np.nan)
    for i,q in enumerate(d):
        h=np.cross(q,e2); det=(e1*h).sum(1); ok=np.abs(det)>1e-9; f=np.where(ok,1/np.where(ok,det,1),0); s=-a; u=f*(s*h).sum(1); g=np.cross(s,e1); v=f*(g@q); t=f*(e2*g).sum(1)
        m=ok&(u>=-1e-4)&(v>=-1e-4)&(u+v<=1.0001)&(t>40)
        if m.any(): out[i]=t[m].max()
    return out
class Head:
    def __init__(s,npz,tex,st):
        s.h=np.load(npz); s.P,s.T=s.h['P'],s.h['T']; bald=np.load('skull.npz'); s.shell,s.hm,_=SC.shell_faces(s.h,os.environ.get('SHELL_TEX','../rblib/Business_Female_01/f014_head_color.jpg')) if st.get('shell','own')=='own' else (None,)*3
        c=s.P[s.T].mean(1); s.shell|=(s.h['mi']==s.hm)&(c[:,1]>150)&(c[:,2]>-125)
        SC.LENGTH=st.get('length',184.); s.K,s.E,_,_=SC.skull(s.h,bald,s.shell,s.hm); s.E=[np.array(q,float)-[0,0,24.] for q in s.E]; s.F=hairline(s.E,'f',st.get('hairline',{})); s.tex=tex; s.st=st
        s.clear(); s.skinT=s.T[(s.h['mi']==s.hm)&~s.shell]; s.bodyT=s.T[(s.h['mi']!=s.hm)&(s.P[s.T].mean(1)[:,2]>-420)&(np.array([not str(m).endswith('_opacity') for m in s.h['mats']])[s.h['mi']])]
    def r(s,d):
        q=SC.radius(s.K,d)
        if not hasattr(s,'dl'): return q
        t,p=angs(d); f=s.F(p); return q+np.interp(p,s.dph,s.dl)*np.exp(-np.clip((f-t)*95,0,None)/34.)
    def meet(s):
        """how far her own skin stands off the fitted skull just outside the hair, turn by turn: the scalp is made to start from it"""
        e=np.array(s.E); h=(s.h['mi']==s.hm)&~s.shell; c=s.P[s.T].mean(1); T=s.T[h&(np.min([np.linalg.norm((c-q)/[1,.62,1.],axis=1) for q in e],0)>30)]; ph=np.linspace(-np.pi,np.pi,73); O=[]
        for mm in(3.,6.,10.):
            D=dirs(s.F(ph)+mm/95,ph); hit=rayhit(s.P,T,D); x=hit-SC.radius(s.K,D); x[np.abs(x)>14]=np.nan; O.append(x)
        import warnings; warnings.simplefilter('ignore'); m=np.nanmedian(O,0); k=np.isfinite(m); m=np.interp(ph,ph[k],m[k]); m=(m+m[::-1])/2; m=np.convolve(np.r_[m[-4:-1],m,m[1:4]],[.1,.25,.3,.25,.1],'same')[3:-3]; s.dph,s.dl=ph,m; print('her skin off the skull at the hairline, mm:',m[::6].round(1).tolist())
    def at(s,d,up=0.): return C+d*(s.r(d)+up)[:,None]
    def clear(s):
        """the flaps left of the old hairdo, and where the hole's edge runs, turn by turn"""
        if not s.st.get('clear',True): s.O=lambda ph:np.asarray(ph)*0; return
        h=s.h['mi']==s.hm; c=s.P[s.T].mean(1); d,r=SC.polar(c); t,p=angs(d); e=np.array(s.E); off=np.min([np.linalg.norm((c-q)/[1,.62,1.],axis=1) for q in e],0)
        s.shell|=h&((s.F(p)-t)*r>1.5)&(off>36)&(c[:,1]>-15)&(c[:,2]>-100)
        s.shell|=h&(np.abs(r-s.r(d))>7)&(c[:,2]>-60)&(c[:,1]>20)&(off>36)&((s.F(p)-t)*r>-14)
        uv=s.h['UV'].mean(1)%1; im=np.asarray(Image.open(s.tex).convert('L'),float); lum=im[((1-uv[:,1])*(im.shape[0]-1)).astype(int),(uv[:,0]*(im.shape[1]-1)).astype(int)]; sk=np.median(lum[h&(c[:,1]<10)&(c[:,2]>25)&(c[:,2]<48)&(np.abs(c[:,0])<30)])
        s.shell|=h&(lum<sk*.45)&(c[:,1]>15)&(c[:,2]>-100)&(off<=36)&((c[:,2]>e[0][2]+31)|(c[:,1]>e[0][1]+15))
        lm=np.array([im[np.clip(((1-u[:,1]%1)*(im.shape[0]-1)).astype(int),0,im.shape[0]-1),np.clip(((u[:,0]%1)*(im.shape[1]-1)).astype(int),0,im.shape[1]-1)].min() for u in np.concatenate([s.h['UV'],s.h['UV'].mean(1,keepdims=True)],1)]) if s.h['UV'].ndim==3 else lum
        brow=(c[:,1]<16)&(c[:,2]<40); em=(s.F(p)-t)*r; s.shell|=h&((lum<sk*.62)|(lm<sk*.42))&(em>-34)&~brow&(c[:,2]>e[0][2]+20)&((off>36)|(np.abs(r-s.r(d))>4)&(c[:,2]>e[0][2]+31))
        s.meet(); key={}; ix=np.array([key.setdefault(tuple(q),len(key)) for q in np.round(s.P,1)]); kept=set(ix[s.T[h&~s.shell]].ravel()); v=np.unique(s.T[h]); shs=set(ix[s.T[s.shell]].ravel()); own=np.array([ix[i] in kept for i in v]); lip=np.array([ix[i] in shs for i in v])&own; d,r=SC.polar(s.P[v]); o=np.min([np.linalg.norm((s.P[v]-q)/[1,.62,1.],axis=1) for q in e],0); E_=edge_mm(s,d)
        ref=s.r(d); w=np.where(own,smooth(E_,-6,1)*np.where(o<37,r<ref+4.5,1.),1.)*(s.P[v][:,2]>-125)
        g=own&~lip&(o>37)&(E_<3); tr=cKDTree(d[g]); dd,ii=tr.query(d,k=6); loc=np.median((r[g]-ref[g])[ii],1); w=np.where(lip&(o>33)&(s.P[v][:,2]>-55)&(np.abs(r-ref-loc)>1.5),1.,w); zz=s.P[v][:,2]; w=w*np.where((zz<-28)&(s.P[v][:,1]<92),0.,1.); w=w*np.where((zz<-52)&(np.abs(r-ref)<9)&(np.abs(r-ref-loc)<9),0.,1.); m_=smooth(E_,-2,7)      # beyond the hair it lies as the skin beside it does
        to=ref+loc*(1-m_)-2.6*smooth(E_,-2,5)-7.*np.exp(-(o/24.)**2)*~own; w=np.where((zz<-45)&(to>r+1.),0,w); k=w>0; v,d,w,to,r=v[k],d[k],w[k],to[k],r[k]
        s.new=C+d*(r*(1-w)+to*w)[:,None]; s.P2=s.P.copy(); s.P2[v]=s.new
        # from the skull down to the neck the outline behind the ears runs straight: a point the old hair's foot held out beyond it comes in (one either side of Business_Female_01 stood 18 mm proud, a fold of skin behind the ear)
        u=np.unique(s.T[h]); hx=s.h['head'][:2]; q=s.P2[u]; az=np.arctan2(q[:,0]-hx[0],q[:,1]-hx[1]); ro=np.hypot(*(q[:,:2]-hx).T); z_=q[:,2]; free=np.min([np.linalg.norm((q-x)/[1,.62,1.],axis=1) for x in e],0)>26
        def out(k,a): W=np.exp(-((a[:,None]-az[k][None])/.22)**2)+1e-9; return (W*ro[k][None]).sum(1)/W.sum(1)
        lo=out((z_<-74)&(z_>-100)&free,az); hi=out((z_>-52)&(z_<-20)&free&np.isin(u,v),az); f_=np.clip((z_+80)/50,0,1); line=lo+(hi-lo)*f_; k=free&(z_<-34)&(z_>-76)&(np.abs(az)<1.65)&(ro>np.maximum(lo,hi)+6)
        print('held out behind the ears, brought in:',int(k.sum()),'points, most',round(float((ro-line)[k].max()),1) if k.any() else 0,'mm'); s.P2[u[k],:2]=hx+(q[k,:2]-hx)*(line[k]/ro[k])[:,None]; v=np.unique(np.r_[v,u[k]]); s.new=s.P2[v].copy(); s.old=s.P[v].copy(); near=np.min([np.linalg.norm((c-q)/[1,.62,1.],axis=1) for q in e],0)<30; s.under=s.T[h&(s.shell|~near)]
def edge_skin(H,im):
    """the colour of the person's own skin just outside the hair, all round"""
    Tt=H.skinT; uv=H.h['UV'][(H.h['mi']==H.hm)&~H.shell]; c=H.P[Tt].mean(1); d,r=SC.polar(c); t,p=angs(d); q=uv.mean(1)%1; col=im[((1-q[:,1])*(im.shape[0]-1)).astype(int),(q[:,0]*(im.shape[1]-1)).astype(int)]; o=(t-H.F(p))*r; lum=col@[.3,.6,.1]; k=(o>1)&(o<38)&(np.abs(d[:,0]*r)<84); k&=lum>np.median(lum[k])*.62
    ph=np.linspace(-np.pi,np.pi,73); W=np.exp(-((np.angle(np.exp(1j*(ph[:,None]-p[k][None]))))/.28)**2)+1e-6; cc=(W[:,:,None]*col[k][None]).sum(1)/W.sum(1)[:,None]
    # the light of the skin by the hair, in the face's own hue: the ears and the hollow behind the jaw are photographed redder than anybody's neck is
    lab=lambda x:cv2.cvtColor(np.asarray(x,np.float32).reshape(1,-1,3)/255,cv2.COLOR_RGB2LAB)[0]; rgb=lambda x:cv2.cvtColor(np.asarray(x,np.float32).reshape(1,-1,3),cv2.COLOR_LAB2RGB)[0]*255
    q0=(np.abs(c[:,0])<44)&(c[:,1]<30)&(c[:,2]<-8)&(c[:,2]>-34)&(lum>np.percentile(lum[(np.abs(c[:,0])<44)&(c[:,1]<30)],35)); fc=lab(np.median(col[q0] if q0.sum()>8 else col[k],0))[0]; l_=lab(cc); l_[:,0]=np.clip(l_[:,0],fc[0]*.72,fc[0]*1.08); l_[:,1:]=.2*l_[:,1:]+.8*fc[1:]*(l_[:,:1]/fc[0])**.7; cc=rgb(l_).astype(float)
    nk=(np.abs(c[:,0])<42)&(c[:,1]<62)&(c[:,2]<-96)&(c[:,2]>-128); H.neck=rgb(lab(np.median(col[nk],0))*[[1,1,1]])[0].astype(float) if nk.sum()>8 else None
    def at(p,q,base):
        out=np.stack([np.interp(p,ph,cc[:,i]) for i in range(3)],-1); w=np.clip((q-.45)/.45,0,1)[...,None]; return out*w+np.array(base)[None,None]*(1-w)
    return at
def brow_tail(z,have,P,L,ref):
    """the whole of both brows, 0 to 1: what is darker than the skin round it and hangs together with the brow over the middle of the eye, out to its end (the
    cleaning of the temples took the outer third off 20 men's brows, found in the game's photographs on 2026-12-29)"""
    band=(P[:,2]>7)&(P[:,2]<36)&(P[:,1]<44)&(np.abs(P[:,0])<64); a=z.astype(np.float32); a[have]=np.where(band,L,0); b=z.astype(np.float32); b[have]=band
    loc=cv2.GaussianBlur(a,(0,0),15)/np.maximum(cv2.GaussianBlur(b,(0,0),15),1e-3); m=z.copy(); m[have]=band&(L<loc[have]*.955); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8)); n_,lb=cv2.connectedComponents(m)
    core=np.zeros(m.shape,bool); core[have]=band&(np.abs(P[:,0])>18)&(np.abs(P[:,0])<42)&(P[:,2]>12); keep=np.zeros(n_,bool)
    for i in range(1,n_): keep[i]=(core&(lb==i)).sum()>60
    return np.clip(cv2.GaussianBlur(cv2.dilate((keep[lb]&(m>0)).astype(np.float32),np.ones((9,9),np.uint8)),(0,0),2),0,1)[have]
def bake_skin(H,im,skin,out,capc=None,capa=None):
    """the skin under the hair: everywhere the old hairdo was painted, and its stray edge on the forehead, temples, neck and behind the ears"""
    n=1024; pos=np.full((n,n,3),np.nan,np.float32); she=np.zeros((n,n),bool); back=np.zeros((n,n),bool); hs=s_=np.where(H.h['mi']==H.hm)[0]
    for i in hs:
        q=H.h['UV'][i]%1; q=np.stack([q[:,0]*n-.5,(1-q[:,1])*n-.5],1); lo=np.floor(q.min(0)).astype(int)-1; hi=np.ceil(q.max(0)).astype(int)+2; lo=np.maximum(lo,0); hi=np.minimum(hi,n)
        if (hi-lo).max()>500: continue
        x,y=np.meshgrid(np.arange(lo[0],hi[0]),np.arange(lo[1],hi[1])); d=(q[1,1]-q[2,1])*(q[0,0]-q[2,0])+(q[2,0]-q[1,0])*(q[0,1]-q[2,1])
        if abs(d)<1e-9: continue
        a=((q[1,1]-q[2,1])*(x-q[2,0])+(q[2,0]-q[1,0])*(y-q[2,1]))/d; b=((q[2,1]-q[0,1])*(x-q[2,0])+(q[0,0]-q[2,0])*(y-q[2,1]))/d; c=1-a-b; k=(a>-.02)&(b>-.02)&(c>-.02); t=H.P[H.T[i]]; pos[y[k],x[k]]=a[k][:,None]*t[0]+b[k][:,None]*t[1]+c[k][:,None]*t[2]; she[y[k],x[k]]=H.shell[i]; nn=np.cross(t[1]-t[0],t[2]-t[0]); back[y[k],x[k]]=False
    have=np.isfinite(pos[...,0]); P=pos[have].astype(float); D=(P-C)/np.linalg.norm(P-C,axis=1,keepdims=True); t,p=angs(D); s=edge_mm(H,D); e=np.array(H.E); off=np.min([np.linalg.norm((P-q)/[1,.62,1.],axis=1) for q in e],0)
    tgt=H.skin_at(p[None],(t/np.maximum(H.F(p),.1))[None],skin)[0]; fn=smooth(-P[:,2],52,100)[:,None] if getattr(H,'neck',None) is not None else 0.; tgt=tgt*(1-fn)+(H.neck if getattr(H,'neck',None) is not None else 0.)*fn      # down the neck: the colour of its own front
    low=cv2.resize(im.astype(np.float32),(n,n),interpolation=cv2.INTER_AREA)[have]; L=low@[.3,.6,.1]; ref=tgt@[.3,.6,.1]; dark=smooth(ref*.86-L,0,ref*.16)
    face=(P[:,1]<14)&(P[:,2]<34)&(np.abs(P[:,0])<59); w=np.where(she[have],1.,np.where(off>34,np.maximum(smooth(s,-4,0),dark*smooth(s,-26,-16))*(~face),smooth(ref*.50-L,0,ref*.12)*((P[:,1]>e[0][1]+9)|(P[:,2]>e[0][2]+31)))); w=np.where((P[:,1]>60)&(P[:,2]<-60)&(P[:,2]>-150),np.maximum(w,dark),w)
    # hair painted across the forehead: every dark patch that reaches above the brows goes, the brows stay
    im_=np.zeros((n,n),np.uint8); im_[have]=((L<ref*.74)&(P[:,2]>12)&(P[:,1]<48)&(np.abs(P[:,0])<66)&(w<.6)); nl_,lb=cv2.connectedComponents(cv2.morphologyEx(im_,cv2.MORPH_OPEN,np.ones((3,3),np.uint8))); lz=lb[have]; away=np.zeros(nl_,bool)
    for i in range(1,nl_): q_=lz==i; away[i]=q_.sum()>25 and P[q_,2].max()>36
    if away.any(): m_=np.zeros((n,n),np.float32); m_[have]=away[lz]&(lz>0); m_=np.clip(cv2.GaussianBlur(cv2.dilate(m_,np.ones((13,13),np.uint8)),(0,0),2.5),0,1); w=np.maximum(w,m_[have]*(P[:,2]>19)); print('painted hair off the forehead',int(away.sum()))
    tm_=smooth(np.abs(P[:,0]),46,54)*smooth(P[:,2],-12,2)*(P[:,1]<44)+smooth(P[:,2],33,38)*(P[:,1]<44); tm_=np.clip(tm_,0,1)*(1-brow_tail(im_*0,have,P,L,ref)); w=np.maximum(w,dark*tm_)       # wisps drawn at the temples, but never the outer end of a brow
    g=ST.noise(n,n,1.2,1.2,5)[have]; g2=ST.noise(n,n,14,14,6)[have]; tgt=tgt*(1+.03*g+.012*g2)[:,None]
    # beyond the hair the skin is mended from the skin beside it, so no patch shows
    ok=np.zeros((n,n),np.float32); ok[have]=(w<.03)&(off>30)&(P[:,2]>-20)&(P[:,1]<60)&(L>ref*.8); lw=cv2.resize(im.astype(np.float32),(n,n),interpolation=cv2.INTER_AREA); nb=cv2.GaussianBlur(lw*ok[...,None],(0,0),16)/np.maximum(cv2.GaussianBlur(ok,(0,0),16),1e-4)[...,None]; cn=cv2.GaussianBlur(ok,(0,0),16)[have]; q=smooth(cn,.04,.15)*(1-smooth(s,-3,2)); tgt=tgt*(1-q[:,None])+nb[have]*(1+.03*g+.01*g2)[:,None]*q[:,None]
    ck=(np.abs(P[:,0])>38)&(np.abs(P[:,0])<66)&(P[:,1]>8)&(P[:,1]<48)&(P[:,2]<-8)&(P[:,2]>-50); cc=np.median(low[ck],0); hue=cc/(cc@[.3,.6,.1])      # behind the jaw: the cheek's own hue at each place's own light
    q=smooth(P[:,1],38,58)*(P[:,2]>-190); own=np.clip(low@[.3,.6,.1],.30*(cc@[.3,.6,.1]),1.08*(cc@[.3,.6,.1]))[:,None]*hue*(1+.03*g)[:,None]; q=q*(1-w); tot=np.maximum(w+q-w*q,1e-6); tgt=(tgt*w[:,None]+own*(q*(1-w))[:,None])/tot[:,None]; tgt=np.where((tot<1e-3)[:,None],low,tgt); w=w+q-w*q
    Li=np.zeros((n,n),np.float32); Li[have]=L; hv=have.astype(np.float32); bl=(cv2.GaussianBlur(Li,(0,0),11)/np.maximum(cv2.GaussianBlur(hv,(0,0),11),1e-3))[have]; bc=np.zeros((n,n,3),np.float32); bc[have]=low; bc=(cv2.GaussianBlur(bc,(0,0),9)/np.maximum(cv2.GaussianBlur(hv,(0,0),9),1e-3)[...,None])[have]
    cr=smooth(np.abs(P[:,0]),23,26)*(1-smooth(np.abs(P[:,0]),36,41))*smooth(P[:,2],-84,-79)*(1-smooth(P[:,2],-60,-55))*(P[:,1]<20); cr=cr*smooth(bl*.93-L,0,bl*.12)*.8; tgt=np.where((cr>w)[:,None],bc*1.06,tgt); w=np.maximum(w,cr)       # a crease drawn at the corners of the mouth
    if capa is not None:        # the hair itself, drawn on the skin too: where the two surfaces cross nothing shows
        u=np.clip((CAP/2+t/TH*(CAP/2-6)*np.sin(p)).astype(int),0,CAP-1); v=np.clip((CAP/2-t/TH*(CAP/2-6)*np.cos(p)).astype(int),0,CAP-1); a_=capa[v,u]*(t<TH)*np.where(off>34,1,(P[:,2]>e[0][2]+31)|(P[:,1]>e[0][1]+16)); tgt=tgt*(1-a_[:,None])+capc[v,u]*a_[:,None]; w=np.maximum(w,a_)
    Wm=np.zeros((n,n),np.float32); Tm=np.zeros((n,n,3),np.float32); Wm[have]=w; Tm[have]=tgt; _,lab=cv2.distanceTransformWithLabels((~have).astype(np.uint8),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); idx=np.zeros(lab.max()+1,int); idx[lab[have]]=np.flatnonzero(have.ravel()); src=idx[lab]; Wm=Wm.ravel()[src]; Tm=Tm.reshape(-1,3)[src]
    h_,w_=im.shape[:2]; Wm=np.clip(cv2.GaussianBlur(cv2.resize(Wm,(w_,h_),interpolation=cv2.INTER_LINEAR),(0,0),1.2),0,1)[...,None]; Tm=cv2.resize(Tm,(w_,h_),interpolation=cv2.INTER_LINEAR); Image.fromarray(np.clip(im*(1-Wm)+Tm*Wm,0,255).astype(np.uint8)).save(out,quality=93)
    nf=H.tex.replace('_color','_normal')
    if os.path.exists(nf): N_=np.asarray(Image.open(nf).convert('RGB'),float); W2=cv2.resize(Wm,(N_.shape[1],N_.shape[0]))[...,None]; Image.fromarray(np.clip(N_*(1-W2)+np.array([128,128,255.])*W2,0,255).astype(np.uint8)).save(out.replace('_color','_normal'),quality=93)
def flat_brow(H,im,b):
    """a fringe moulded over one side of a forehead: that side is given the other's shape and skin (b: side 1 or -1, from and to (mm over the eyes), how far in the middle, how much it may stand off)"""
    g,z0,z1,x0,tol=b[:5]; m=H.h['mi']==H.hm; T=H.T[m]; uv=H.h['UV'][m]; c=H.P[T].mean(1); src=T[(c[:,0]*g<6)&(c[:,1]<60)&(c[:,2]>z0-25)]; suv=uv[(c[:,0]*g<6)&(c[:,1]<60)&(c[:,2]>z0-25)]; v=np.unique(T); q=H.P[v]; k=(q[:,0]*g>x0)&(q[:,2]>z0)&(q[:,2]<z1)&(q[:,1]<(b[5] if len(b)>5 else 46)); v=v[k]; d=q[k]-C; r=np.linalg.norm(d,axis=1); d/=r[:,None]; e=d*[-1,1,1]; rm=rayhit(H.P,src,e)
    hit=np.isfinite(rm); f=smooth(q[k][:,0]*g,x0,x0+8)*smooth(q[k][:,2],z0,z0+6)*(1-smooth(q[k][:,2],z1-6,z1)); f=np.where(hit&(np.abs(r-rm)>tol),f,0); new=C+d*(r+np.where(hit,(rm-r),0)*f)[:,None]; h_,w_=im.shape[:2]; pt=lambda u:np.stack([(u[...,0]%1)*(w_-1),(1-u[...,1]%1)*(h_-1)],-1)
    from scipy.spatial import cKDTree as KD
    sc=H.P[src].mean(1)*[-1,1,1]; col=im[pt(suv.mean(1))[:,1].astype(int),pt(suv.mean(1))[:,0].astype(int)]; tr=KD(sc); tc=c; kk=(tc[:,0]*g>x0)&(tc[:,2]>z0)&(tc[:,2]<z1+14)&(tc[:,1]<52); w=np.zeros((h_,w_),np.float32); P_=im.copy()
    for i in np.where(kk)[0]:
        a=pt(uv[i]).round().astype(int); _,j=tr.query(tc[i],k=5); cv2.fillConvexPoly(P_,a,tuple(np.median(col[j],0))); cv2.fillConvexPoly(w,a,1.)
    P_=cv2.GaussianBlur(P_,(0,0),w_/128.)+(im-cv2.GaussianBlur(im,(0,0),w_/300.))*.35; w=cv2.GaussianBlur(cv2.erode(w,np.ones((3,3),np.uint8)),(0,0),w_/220.)[...,None]; im[:]=im*(1-w)+np.clip(P_,0,255)*w; kk=f>.01; print('fringe laid down:',int(kk.sum()),'points, most',round(float(np.abs(r-rm)[kk].max()),1) if kk.any() else 0,'mm'); H.P2[v[kk]]=new[kk]; return q[k][kk],new[kk]
def close_mouth(H):
    """a scan taken with parted lips: the two lips are brought together, the chin and the cheeks following softly"""
    T=H.h['T'][H.h['mi']==H.hm]; P=H.P; a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]; xs=np.arange(-30,30.1,2.); zs=np.arange(-54,-80,-.4); up=np.full(len(xs),np.nan); lo=up.copy()
    for i,x in enumerate(xs):
        y=[]
        for z in zs:
            d=(b[:,2]-c[:,2])*(a[:,0]-c[:,0])+(c[:,0]-b[:,0])*(a[:,2]-c[:,2]); d=np.where(np.abs(d)<1e-9,1e9,d); u=((b[:,2]-c[:,2])*(x-c[:,0])+(c[:,0]-b[:,0])*(z-c[:,2]))/d; v=((c[:,2]-a[:,2])*(x-c[:,0])+(a[:,0]-c[:,0])*(z-c[:,2]))/d; k=(u>=0)&(v>=0)&(u+v<=1); q=(u*a[:,1]+v*b[:,1]+(1-u-v)*c[:,1])[k]; y.append(q.min() if len(q) else 99.)
        y=np.array(y); deep=np.where(y>np.median(y)+7)[0]
        if len(deep): run=max(np.split(deep,np.where(np.diff(deep)>1)[0]+1),key=len); up[i],lo[i]=zs[run[0]],zs[run[-1]]
    g=np.nan_to_num(up-lo+.4); g[np.abs(xs)>22]=0; mid=len(xs)//2
    if g[mid-2:mid+3].max()<1.6: return np.zeros((0,3)),np.zeros((0,3))
    g=np.convolve(np.r_[0,0,g,0,0],[.15,.2,.3,.2,.15],'same')[2:-2]+0; g=np.where(g>0,g*1.12,0); k=np.isfinite(up); m=np.interp(xs,xs[k],((up+lo)/2)[k]); v=np.unique(T); q=P[v]; k=(np.abs(q[:,0])<34)&(q[:,2]<-48)&(q[:,2]>-108)&(q[:,1]<12); v=v[k]; q=q[k]; G=np.interp(q[:,0],xs,g); M=np.interp(q[:,0],xs,m); e=q[:,2]-M; dz=np.where(e<0,.62*G*np.exp(-(np.clip(-e-G/2,0,None)/17)**2),-.38*G*np.exp(-(np.clip(e-G/2,0,None)/9)**2)); n=q.copy(); n[:,2]+=dz; print('lips closed by, mm:',g.max().round(1)); k=np.abs(dz)>.05; return q[k],n[k]
def cap(H,rings=12,seg=48,lift=1.0):
    ph=np.linspace(-np.pi,np.pi,seg+1)[:-1]; tm=H.F(ph); mar=.035
    V=[AX[None]]; q=np.linspace(0,1,rings+1)[1:]**.93
    for a in q: V.append(dirs(a*(tm+mar),ph))
    D=np.concatenate(V); r=H.r(D)+lift; hit=rayhit(H.P2,H.under,D)
    k=np.isfinite(hit)&(np.abs(hit-r)<12); q_=np.r_[0,np.repeat(q,seg)][k]; r[k]=np.where(q_>.85,hit[k]+.8,np.maximum(r[k]-.4,hit[k]+.8))
    up=H.raise_(D) if hasattr(H,'raise_') else np.zeros(len(D)); fd=H.st.get('fade')
    if fd: ez=(H.E[0][2]+H.E[1][2])/2; z=(C+D*r[:,None])[:,2]-fd.get('dip',0)*np.clip(((C+D*r[:,None])[:,1]-90)/60,0,1); in_=smooth(z,ez+fd['lo']-2,ez+fd['lo']+.45*(fd['hi']-fd['lo'])); up=up*np.clip(in_*1.5,0,1)-(1-in_)*4.5*(z<ez+fd['hi'])      # where the fade is down to the skin the cap runs under it: no edge, no shadow of one
    P=C+D*(r+up)[:,None]; F=[]; ix=lambda i,j:1+(i-1)*seg+j%seg
    for j in range(seg): F.append((0,ix(1,j),ix(1,j+1)))
    for i in range(1,rings):
        for j in range(seg): F+= [(ix(i,j),ix(i+1,j),ix(i+1,j+1)),(ix(i,j),ix(i+1,j+1),ix(i,j+1))]
    t,p=angs(D); uv=capuv(t,p); F=np.array(F); fn=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]); vn=np.zeros_like(P); [np.add.at(vn,F[:,i],fn) for i in range(3)]; vn*=np.sign((vn*D).sum(1,keepdims=True)); vn/=np.maximum(np.linalg.norm(vn,axis=1,keepdims=True),1e-9); return P,F,uv,vn
def capuv(t,p): R=t/TH*(CAP/2-6); return np.stack([(CAP/2+R*np.sin(p))/N,1-(CAP/2+R*-np.cos(p))/N],-1)
def paint_cap(H,parts,kind,skin,seed=1):
    y,x=np.mgrid[0:CAP,0:CAP]; dx,dy=(x+.5-CAP/2),(y+.5-CAP/2); R=np.hypot(dx,dy); t=R/(CAP/2-6)*TH; p=np.arctan2(dx,-dy); D=dirs(t.ravel(),p.ravel()); 
    sm=slice(None); lo=cv2.resize(H.r(D.reshape(CAP,CAP,3)[::8,::8].reshape(-1,3)).reshape(CAP//8,CAP//8).astype(np.float32),(CAP,CAP),interpolation=cv2.INTER_CUBIC); P=C+D*lo.ravel()[:,None]; P=P.reshape(CAP,CAP,3)
    f=H.F(p); df=(H.F(p+.01)-H.F(p-.01))/.02; s=(f-t)*lo/np.sqrt(1+(df/np.maximum(np.sin(np.minimum(t,2.6)),.2))**2)        # mm inside the edge
    ppm=(CAP/2-6)/TH/95.; coil,_=ST.coils(320,320,5200,size=(1.4*ppm*1.6,2.6*ppm*1.6),seed=seed,**kink(H.st)); C3=np.tile(coil,(4,4,1))*.80; nz=ST.noise(320,320,1.4,1.4,31+seed); nz=np.tile(nz,(4,4)); nl=np.tile(ST.noise(320,320,16,16,33),(4,4))
    den=np.clip((s+1.0+nz*1.0+nl*.8)/2.6,0,1)                                        # sparse at its edge, by single hairs
    den*=np.clip((s+3)/6,.0,1)**.4
    fine=ST.noise(320,320,1.0,1.0,77); fine=np.tile(fine,(4,4)); skinc=H.skin_at(p,t/np.maximum(f,.1),skin)*(1+.03*fine[...,None]+.015*nl[...,None])
    if H.st.get('close'):       # shaved some days ago: stubble, the scalp through it
        s1=np.tile(ST.noise(320,320,.9,1.6,101),(4,4)); s2=np.tile(ST.noise(320,320,1.6,.9,102),(4,4)); st_=np.clip(.5+.55*np.where(nl>0,s1,s2),0,1); den*=np.clip(H.st['close']*(.45+1.0*st_)+nl*.03,0,1); C3=np.array(H.st.get('base',(38,26,19)))*(.7+.7*st_[...,None])
    fd=H.st.get('fade')
    if fd: ez=(H.E[0][2]+H.E[1][2])/2; zz=P[...,2]-fd.get('dip',0)*np.clip((P[...,1]-90)/60,0,1); den*=np.clip(smooth(zz,ez+fd['lo'],ez+fd['hi'])+nz*.10*smooth(zz,ez+fd['lo']-4,ez+fd['lo']+8),0,1)
    tp=H.st.get('taper')
    if tp: ez=(H.E[0][2]+H.E[1][2])/2; low=1-smooth(P[...,2],ez+30,ez+62); den*=1-low*(1-np.clip(smooth(s,0,tp)+nz*.12,0,1))
    if parts is not None:
        w=parts(P,D.reshape(CAP,CAP,3)); den*=1-np.clip(1-(w-H.st.get('gap',.55))/H.st.get('soft',.9)+nz*.18,0,1)*H.st.get('partw',1.)*np.clip((s+.5)/1.5,0,1)
    if H.st.get('strand')=='lock':
        fl_=LK.flow(H,H.st); C3=fl_(P,D.reshape(CAP,CAP,3))
        if not H.st.get('close'):       # each hair begins at a place of its own: no drawn edge
            hs=fl_.hair(P,D.reshape(CAP,CAP,3)); soft=H.st.get('hairs',7.); den=np.minimum(den,np.clip((s-.4+hs*soft*.30-soft*.12)/(soft*.55),0,1)**.8)
    elif hasattr(H,'comb'): cb=H.comb(P,D.reshape(CAP,CAP,3)); C3=C3*(1-.85*cb[1][...,None])+(np.array([11,8,7])+np.array([78,62,52])*np.clip(cb[0],0,1)[...,None])*.85*cb[1][...,None]
    da=cv2.GaussianBlur(den.astype(np.float32),(0,0),7); skinc=skinc*(1-H.st.get('shade',.24)*smooth(s,2,9)*np.clip(da*2.5,0,1))[...,None]      # the skin is shaded where hair stands over it
    col=skinc*(1-den[...,None])+C3*1.05*den[...,None]
    grow=np.clip(np.where(s>3.5,1,(s+.6+nz*1.1+nl*.7)/1.4),0,1); grow=np.where(da<.012,0,grow); return np.clip(col,0,255),grow      # where a fade has come down to the skin the head's own shows, not the cap
def mats_for(points,H): return points
# ---- strands
LK_={}
def kink(st): return dict(base=tuple(st['base']),lit=tuple(st['lit'])) if st.get('base') and st.get('strand')!='lock' else {}
def m_short(L): return L.shape[1]<6
def frame(L):
    t=np.gradient(L,axis=1); return t/np.maximum(np.linalg.norm(t,axis=2,keepdims=True),1e-6)
def tubes(L,w,strip,out,flat=.72,per=None,taper=None,sides=4,vjit=True,seed=0):
    """L: strands x points x 3; w: width (mm) per strand; out: which way each point looks. Four sides, rounded by their normals"""
    if strip=='lock': return LK.ribbons(L,LK_['width'],out,None if m_short(L) else None,seed,wave=LK_.get('wave',0.),wl=LK_.get('wl',80.),st=LK_)
    n,m,_=L.shape; T=frame(L); O=out-(out*T).sum(2,keepdims=True)*T; O/=np.maximum(np.linalg.norm(O,axis=2,keepdims=True),1e-6); B=np.cross(T,O)
    a=2*np.pi*(np.arange(sides)+.0)/sides; W=np.asarray(w).reshape(n,1)*(taper if taper is not None else np.ones(m))[None]
    P=(L[:,:,None]+(np.sin(a)[None,None,:,None]*B[:,:,None]*W[:,:,None,None]/2+np.cos(a)[None,None,:,None]*O[:,:,None]*W[:,:,None,None]/2*flat))
    ln=np.r_['1',np.zeros((n,1)),np.cumsum(np.linalg.norm(np.diff(L,axis=1),axis=2),1)]; x0,x1=STRIP[strip]; g=np.random.default_rng(seed); v0=g.uniform(0,1,n) if vjit else np.zeros(n)
    per=per or 2.0; v=v0[:,None]+ln/(np.asarray(w).reshape(n,1)*per)/8.           # eight lengths of the pattern up the strip
    # across: the front half and the back half each show the strip whole; the seam points are doubled
    idx=np.arange(n*m*(sides+2)).reshape(n,m,sides+2); s_=[0,1,2,2,3,0]; um=[.5,1.,.5,.5,0.,.5] if sides==4 else None
    PP=P[:,:,[0,1,2,2,3,0]]; UU=np.array([.5,.98,.5,.5,.02,.5]); uv=np.stack([np.broadcast_to((x0+UU*(x1-x0))/N,(n,m,6)),np.broadcast_to(v[:,:,None],(n,m,6))],-1)
    F=[]
    for k in(0,1,3,4):
        i=idx[:,:-1,k].ravel(); j=idx[:,:-1,k+1].ravel(); i2=idx[:,1:,k].ravel(); j2=idx[:,1:,k+1].ravel(); F.append(np.stack([i,j,j2],1)); F.append(np.stack([i,j2,i2],1))
    for e,rev in((0,False),(m-1,True)):
        q=idx[:,e]; f=np.r_[np.stack([q[:,0],q[:,4],q[:,1]],1),np.stack([q[:,1],q[:,4],q[:,2]],1)]; F.append(f[:,::-1] if rev else f)
    NN=(np.sin(a)[None,None,:,None]*B[:,:,None]+np.cos(a)[None,None,:,None]*O[:,:,None])[:,:,[0,1,2,2,3,0]]; return PP.reshape(-1,3),np.concatenate(F),uv.reshape(-1,2),NN.reshape(-1,3)
def laid(H,R0,D0,length,m,hw,lay,style):
    """each strand's way as it lies: along the scalp, away from the part and down, at its own layer's height, then straight down from the widest place"""
    n=len(R0); seg=np.asarray(length)/(m-1); X=np.zeros((n,m,3)); X[:,0]=R0-(D0*4. if style.get('strand')=='lock' else 0); sub=6; x=R0.copy(); d=D0.copy(); x0=style.get('part',0.); side=np.sign(R0[:,0]-x0+1e-3); vel=np.zeros((n,3)); arc=np.zeros(n); sb,bb=style.get('sweep',(1.3,.5)); free=np.zeros(n,bool)
    for i in range(1,m):
        for _ in range(sub):
            h=seg/sub; d=(x-C)/np.linalg.norm(x-C,axis=1,keepdims=True); up=np.clip(d[:,2],0,1); fr=np.clip(-d[:,1],0,1)
            bk=np.clip((x[:,1]-70)/60,0,1); fw=np.clip((50-np.abs(x[:,0]))/16,0,1)*np.clip((35-x[:,1])/20,0,1)*(x[:,2]>25); g=np.stack([side*(sb*up**1.5*(1-.93*bk)+.35*fr+.8*fw),bb*(fr+.35*up)+1.2*bk*up+.5*fw,-(1-.97*fw)],1); g=g if style.get('flow','part')=='part' else LK.lie(x,d,side,style); t=g-(g*d).sum(1,keepdims=True)*d; t/=np.maximum(np.linalg.norm(t,axis=1,keepdims=True),1e-6)
            free|=(d[:,2]<style.get('leave',.12)); dn=np.array([0,0,-1.])[None]; w=np.where(free,1.,0.)[:,None]; t=t*(1-w)+dn*w; vel=vel*.55+t*.45; vel/=np.linalg.norm(vel,axis=1,keepdims=True); x=x+vel*h[:,None]; arc+=h
            d=(x-C)/np.linalg.norm(x-C,axis=1,keepdims=True); r=np.linalg.norm(x-C,axis=1); need=H_r(H,d)+hw+lay*(1-np.exp(-arc/style.get('rise',45.))); k=(~free)|(r<need); k&=x[:,2]>-85; need=need-(style.get('sink',3.2)*np.exp(-arc/7.) if style.get('strand')=='lock' else 0); x=np.where(k[:,None],C+d*np.where(free,np.maximum(r,need),need)[:,None],x)
        X[:,i]=x
    return X
def hang(H,R0,dir0,length,m,wid,lay,style,iters=90):
    """strands let fall from their roots: over the skull at their own layer's height, clear of the face, onto the shoulders"""
    n=len(R0); seg=(np.asarray(length).reshape(-1,1)/(m-1)); s=np.arange(m)[None]*seg; 
    hw0=np.asarray(wid)/2; X=laid(H,R0,(R0-C)/np.linalg.norm(R0-C,axis=1,keepdims=True),length,m,hw0,lay,style); dir0=(X[:,1]-X[:,0])/np.linalg.norm(X[:,1]-X[:,0],axis=1,keepdims=True); LAID=X.copy(); Y=X.copy(); bp=H.P[H.bodyT]; w=np.random.default_rng(3).dirichlet([1,1,1],size=(len(bp),6)); BP=np.einsum('fkc,fcx->fkx',w,bp).reshape(-1,3); bn=np.cross(bp[:,1]-bp[:,0],bp[:,2]-bp[:,0]); bn/=np.maximum(np.linalg.norm(bn,axis=1),1e-9)[:,None]; BN=np.repeat(bn,6,0); tree=cKDTree(BP)
    # the body's faces look outward
    G=np.array([0,0,-1.])*2.2; hw=np.asarray(wid).reshape(-1,1)/2
    for it in range(iters):
        V=(X-Y)*.80; Y=X.copy(); X=X+V+G*.35; top=np.clip((X[:,:,2:]-5)/25,0,1)*.6; X=X*(1-top)+LAID*top; X[:,0]=R0; X[:,1]=R0+dir0*seg
        for _ in range(4):
            d=X[:,1:]-X[:,:-1]; l=np.linalg.norm(d,axis=2,keepdims=True); c=d*(1-seg[:,:,None]/np.maximum(l,1e-6))*.5; X[:,1:-1]+=c[:,1:]-c[:,:-1]; X[:,-1]-=c[:,-1]; X[:,0]=R0; X[:,1]=R0+dir0*seg
            b=X[:,2:]-X[:,:-2]; lb=np.linalg.norm(b,axis=2,keepdims=True); mn=1.55*seg[:,:,None]; k=np.clip(mn-lb,0,None)/np.maximum(lb,1e-6)*b*.25; X[:,2:]+=k; X[:,:-2]-=k
            v=X-C; r=np.linalg.norm(v,axis=2); dd=v/r[:,:,None]; low=X[:,:,2]>-78; need=H_r(H,dd)+hw+lay[:,None]*(1-np.exp(-s/style.get('rise',45.)))*.9; push=np.clip(need-r,0,None)*low; X=X+dd*push[:,:,None]
            z=X[:,:,2]; f=(X[:,:,1]<style.get('face_y',30))&(z<style.get('face_z',52)); mx=style.get('face_x',67.); X[:,:,1]=np.where(f&(z<30),X[:,:,1]+(style.get('hang_y',22)-X[:,:,1]).clip(0)*.3,X[:,:,1]); q=np.abs(X[:,:,0]); sg=np.sign(X[:,:,0]+1e-3*np.sign(R0[:,0:1]+1e-3)); X[:,:,0]=np.where(f&(q<mx),sg*(q+(mx-q)*.5),X[:,:,0])
        if it%3==0:
            j=X[:,2:].reshape(-1,3); dist,i=tree.query(j,distance_upper_bound=45); g=np.isfinite(dist); 
            if g.any():
                pn=((j[g]-BP[i[g]])*BN[i[g]]).sum(1); mv=np.clip(hw.repeat(m-2,1).ravel()[g]+3-pn,0,18); j[g]+=BN[i[g]]*mv[:,None]; X[:,2:]=j.reshape(n,m-2,3)
            # neighbours keep apart
            j=X[:,2:].reshape(-1,3); own=np.repeat(np.arange(n),m-2); tr=cKDTree(j); pr=tr.query_pairs(float(np.mean(wid))*.95,output_type='ndarray')
            if len(pr):
                pr=pr[own[pr[:,0]]!=own[pr[:,1]]]; dl=j[pr[:,0]]-j[pr[:,1]]; ll=np.linalg.norm(dl,axis=1); mv=(np.mean(wid)*.95-ll)*.25; dl=dl/np.maximum(ll,1e-6)[:,None]*mv[:,None]; np.add.at(j,pr[:,0],dl); np.add.at(j,pr[:,1],-dl); X[:,2:]=j.reshape(n,m-2,3)
    return X
def H_r(H,dd):
    sh=dd.shape[:-1]; q=dd.reshape(-1,3); t,p=angs(q); g=H.grid; i=np.clip(t/np.pi*(g.shape[0]-1),0,g.shape[0]-1.001); j=((p+np.pi)/(2*np.pi)*(g.shape[1]-1))
    i0=i.astype(int); j0=np.clip(j.astype(int),0,g.shape[1]-2); a=i-i0; b=j-j0; return ((g[i0,j0]*(1-a)+g[i0+1,j0]*a)*(1-b)+(g[i0,j0+1]*(1-a)+g[i0+1,j0+1]*a)*b).reshape(sh)
def grid(H):
    t=np.linspace(0,np.pi,60); p=np.linspace(-np.pi,np.pi,121); a,b=np.meshgrid(t,p,indexing='ij'); d=dirs(a.ravel(),b.ravel()); H.grid=H.r(d).reshape(a.shape)
class Bricks:
    pass
def roots(H,space,edge=5.,seed=2,part=None):
    """places on the scalp in rows laid like bricks, a set space apart, none nearer the edge than a few mm"""
    out=[]; ring=0; t=space*.55/95; B=Bricks(); B.t=[];B.n=[];B.o=[];B.sp=space*.92/95
    while t<2.3:
        n=max(3,int(round(2*np.pi*np.sin(t)*92/space))); B.t.append(t);B.n.append(n);B.o.append(.5*(ring%2))
        for j in range(n):
            p=-np.pi+2*np.pi*(j+.5*(ring%2))/n; d=dirs(np.array([t]),np.array([p])); f=H.F(p); r=H.r(d)[0]
            if (f-t)*r>edge: out.append(d[0])
        t+=space*.92/95; ring+=1
    H.bricks=B; return np.array(out)
def merge(parts):
    P=[];F=[];U=[];Q=[];k=0
    for p,f,u,n in parts: P.append(p);F.append(f+k);U.append(u);Q.append(n);k+=len(p)
    return np.concatenate(P),np.concatenate(F),np.concatenate(U),np.concatenate(Q)
def fallen(H,st):
    w=st.get('thick',5.) if st['strand']=='lock' else st.get('width',7.5); sp=st.get('space',21.); D=st['D'] if 'D' in st else roots(H,sp,edge=st.get('edge',2.)); t_,p_=angs(D); hid=(t_/H.F(p_)>.60)&(H.at(D)[:,1]>95); k_=~hid|(np.cumsum(hid)%2==0) if st.get('thin',True) else np.ones(len(D),bool); D=D[k_]; r0=H.at(D,1.5); g=np.random.default_rng(st.get('seed',4))
    parts=voronoi(D,H)
    x0=st.get('part',0.); th,ph=angs(D); side=np.sign(r0[:,0]-x0+1e-3); back=np.clip((r0[:,1]-60)/60,0,1)
    v=np.stack([side*(1-back)*.9,back*1.0-.05*(1-back),np.zeros(len(D))],1); v-=(v*D).sum(1,keepdims=True)*D; v/=np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1e-6)
    dir0=D*.55+v*.85; dir0/=np.linalg.norm(dir0,axis=1,keepdims=True); f=H.F(ph); lay=np.clip(1-th/f,0,1)**.8*st.get('layer',9.)
    drop=st.get('to',-190.); L=np.clip((r0[:,2]-drop)*1.0+np.clip(1-np.abs(th)/1.2,0,1)*55,60,None)*g.uniform(.93,1.05,len(D)); m=st.get('points',11)
    X=hang(H,r0,dir0,L,m,np.full(len(D),w),lay,st); rt=st.get('root',1.55); t=np.ones(m); t[0]=rt*.8; t[1]=rt; t[2]=1+(rt-1)*.45; t[-1]=.45; t[-2]=.9
    o=X-np.array([0,75,0])[None,None]; o[:,:,2]*=.25; v=X-C; top=np.clip((X[:,:,2:]-20)/40,0,1); o=o/np.linalg.norm(o,axis=2,keepdims=True)*(1-top)+v/np.linalg.norm(v,axis=2,keepdims=True)*top
    return [tubes(X,np.full(len(D),w)*g.uniform(.92,1.08,len(D)),st['strand'],o,taper=t,seed=5)],parts,{'strands':len(D)}
def smooth(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def edge_mm(H,D):
    t,p=angs(D); f=H.F(p); df=(H.F(p+.01)-H.F(p-.01))/.02; return (f-t)*H.r(D)/np.sqrt(1+(df/np.maximum(np.sin(np.minimum(t,2.6)),.2))**2)
def voronoi(D,H=None):
    """how far, in mm, every place is from the nearest parting; and the hair combed from there to the braid's root"""
    B=H.bricks; Bt,Bn,Bo=np.array(B.t),np.array(B.n),np.array(B.o)
    def cell(Dg):
        t,p=angs(Dg); wob=.035*np.sin(p*5+t*7)+.02*np.sin(p*11); i=np.clip(np.round((t+wob*.5-Bt[0])/B.sp),0,len(Bt)-1).astype(int); dt=(t+wob*.5-Bt[i]); n,o=Bn[i],Bo[i]; q=(p+np.pi)/(2*np.pi)*n-o; j=np.round(q); dp=(q-j)*2*np.pi/n*np.sin(np.maximum(t,.12)); return i,j,dt,dp,n,t
    def parts(P,Dg):
        i,j,dt,dp,n,t=cell(Dg); a=(B.sp/2-np.abs(dt))*95; b=(np.pi/n*np.sin(np.maximum(t,.12))-np.abs(dp))*95; a=np.where((i==0)&(dt<0),99,a); return np.minimum(a,b)
    def comb(P,Dg):
        i,j,dt,dp,n,t=cell(Dg); a=np.arctan2(dp,dt); r=np.hypot(dt,dp)*95; k=(a/(2*np.pi)+.5)*(150.); w=np.sin(k*2.1+i*3+j*5)*.5+np.sin(k*4.7+j*2.3+r*.12)*.35+np.sin(k*9.1+i*7+r*.2)*.3; return .42+.42*w,smooth(r,2.,6.)
    H.comb=comb; return parts
def outward(X,top0=20.):
    o=X-np.array([0,75,0]); o[:,:,2]*=.25; v=X-C; top=np.clip((X[:,:,2:]-top0)/40,0,1); return o/np.linalg.norm(o,axis=2,keepdims=True)*(1-top)+v/np.linalg.norm(v,axis=2,keepdims=True)*top
def along(H,D0,D1,m,h0,h1,bow=0.):
    """the way over the scalp from one place to another, height by height"""
    a=np.arccos(np.clip((D0*D1).sum(1),-1,1))[:,None]; t=np.linspace(0,1,m)[None]; D=(np.sin((1-t)*a)[:,:,None]*D0[:,None]+np.sin(t*a)[:,:,None]*D1[:,None])/np.maximum(np.sin(a),1e-4)[:,:,None]; D/=np.linalg.norm(D,axis=2,keepdims=True)
    h=h0[:,None]*(1-t)+h1[:,None]*t+bow*np.sin(np.pi*t); return C+D*(H_r(H,D)+h)[:,:,None]
def tied(H,st):
    """strands drawn over the scalp to a tie, their lengths falling from it (or wound into a bun); the ones below a line may be left to fall"""
    w=st.get('thick',5.) if st['strand']=='lock' else st.get('width',8.5); D=roots(H,st.get('space',27.),edge=st.get('edge',1.)); g=np.random.default_rng(st.get('seed',4)); P0=H.at(D,1.5); up=P0[:,2]>st.get('above',-200.); up|=P0[:,1]<st.get('front_all',-99)
    lo_=st.get('loose',0); free=np.zeros(len(D),bool)
    if lo_:       # a few locks work loose at the temples and hang by the face
        em_=edge_mm(H,D)
        for sd in(-1,1):
            c_=np.where((P0[:,0]*sd>st.get('loose_from',40))&(P0[:,1]<26)&(P0[:,2]>14)&(em_<16))[0]; c_=c_[np.argsort(-P0[c_,2])][:lo_ if sd<0 else max(1,lo_-1)]; free[c_]=True
        up&=~free
    geo=[]; n=up.sum()
    tie=np.array(st.get('tie',[0,.75,.65]),float); tie/=np.linalg.norm(tie); ang=np.arccos(np.clip(D[up]@tie,-1,1)); o=np.argsort(ang); rank=np.empty(n); rank[o]=np.arange(n)/n
    tr=H.at(tie[None],0.)[0]; q=g.uniform(0,2*np.pi,n); bx=np.cross(tie,[1.,0,0]); bx/=np.linalg.norm(bx); by=np.cross(tie,bx); rr=st.get('knot',10.)*np.sqrt(g.uniform(0,1,n)); D1=(tr+bx*(rr*np.cos(q))[:,None]+by*(rr*np.sin(q))[:,None]-C); D1/=np.linalg.norm(D1,axis=1,keepdims=True)
    A=along(H,D[up],D1,st.get('m0',7),np.full(n,w*.35),w*.45+2+rank*st.get('pile',12.));
    if st['strand']=='lock': t_=np.linspace(0,1,A.shape[1])[None]; up_=-1.6+(2.2+rank[:,None]*st.get('pile',12.))*(1-np.exp(-t_*ang[:,None]*95/9.)); dd_=A-C; dd_/=np.linalg.norm(dd_,axis=2,keepdims=True); A=C+dd_*(H_r(H,dd_)+up_)[:,:,None]
    rt=st.get('root',1.45); t=np.ones(A.shape[1]); t[0]=rt*.75; t[1]=rt; t[2]=1+(rt-1)*.4; geo.append(tubes(A,np.full(n,w),st['strand'],A-C,taper=t,seed=6))
    E=A[:,-1]; L=st.get('tail',190.)*g.uniform(.85,1.05,n)
    if st.get('bun'):
        R=st['bun']; m=16; tt=np.linspace(0,1,m); B=[]
        for i in range(0,n,2):
            a0=g.uniform(0,2*np.pi); tl=g.uniform(-.9,.9); rad=R*g.uniform(.72,1.); ax=tie*np.cos(tl)+(bx*np.cos(a0)+by*np.sin(a0))*np.sin(tl); u=np.cross(ax,[.3,.4,.8]); u/=np.linalg.norm(u); v=np.cross(ax,u); th=g.uniform(0,6.3)+tt*g.uniform(3.4,5.6); B.append(tr+tie*(R*.72+w*.5)+(np.cos(th)[:,None]*u+np.sin(th)[:,None]*v)*rad)
        B=np.array(B); geo.append(tubes(B,np.full(len(B),w*1.1),st['strand'],B-(tr+tie*R*.72),seed=8)); s_=sphere(tr+tie*(R*.72+w*.5),R*.92,'coil'); geo.append(s_)
    else:
        keep=np.arange(n)%st.get('drop',10**6)!=1; E=E[keep]; L=L[keep]; q=q[keep]; n=len(E); m=st.get('m1',8); X=np.zeros((n,m,3)); X[:,0]=E; sg=L/(m-1); V=tie[None]*1.0+(bx*np.cos(q)[:,None]+by*np.sin(q)[:,None])*st.get('fan',.5)*g.uniform(.4,1,n)[:,None]; V/=np.linalg.norm(V,axis=1,keepdims=True)
        for i in range(1,m): V=V+np.array([0,0,-1.])*st.get('fall',.62); V/=np.linalg.norm(V,axis=1,keepdims=True); X[:,i]=X[:,i-1]+V*sg[:,None]
        Y=X.copy(); X=settle(H,X,sg,w,12.,60); t=np.ones(m); t[-1]=.45; geo.append(tubes(X,np.full(n,w),st['strand'],outward(X),taper=t,seed=7))
        if st.get('plait'):
            geo.pop(); pw=st['plait']; lp=st.get('tail',190.); k=30; z=np.zeros((1,k,3)); z[:,0]=tr+tie*(w*.2); d_=tie*1.0; sl=lp/(k-1)
            for i in range(1,k): d_=d_+np.array([st.get('aside',0.)*.12,0,-1.])*st.get('fall',.62); d_/=np.linalg.norm(d_); z[0,i]=z[0,i-1]+d_*sl
            z=settle(H,z,np.array([sl]),pw,3.,60)
            for _ in range(6): z[0,1:-1]=.5*z[0,1:-1]+.25*(z[0,:-2]+z[0,2:])
            tp=(1+.10*np.cos(np.arange(k)*np.pi))*np.linspace(1.05,.72,k); tp[0]=.8; tp[-2:]=[.5,.3]; geo.append(sphere(tr+tie*2.,st.get('knot',10.)*.95,'plait')); geo.append(tubes(z,np.array([pw]),'plait',outward(z),taper=tp,sides=4,per=1.35,seed=3))
        c=tr+tie*(w*.5+st.get('pile',12.)*.6); geo.append(ring(c,tie,st.get('knot',10.)+w*.9,7.))
    if free.any():
        s3=dict(st); s3.update(D=D[free],thin=False,layer=0,to=st.get('loose_to',-62.),points=9,thick=st.get('loose_w',3.2),width=st.get('loose_w',9.)); k_=dict(LK_); LK_['width']=st.get('loose_w',9.); LK_['wave']=st.get('loose_wave',5.); LK_['wl']=70.; g3,_,_=fallen(H,s3); geo+=g3; LK_.clear(); LK_.update(k_)
    dn=~up&~free
    if dn.any(): s2=dict(st); s2['D']=D[dn]; g2,_,_=fallen(H,s2); geo+=g2
    return geo,voronoi(D,H),{'strands':len(D),'tied':int(n)}
def ring(c,ax,R,w):
    """the band about a tie: a turn of the same hair"""
    u=np.cross(ax,[.3,.4,.8]); u/=np.linalg.norm(u); v=np.cross(ax,u); t=np.linspace(0,2*np.pi,15); X=np.array([[c+ax*k*w*.7+(np.cos(a)*u+np.sin(a)*v)*R for a in t] for k in(-.5,.5)]); return tubes(X,np.full(2,w),'twist' if not LK_ else 'band',X-c,seed=3)
def settle(H,X,seg,w,need_,it):
    bp=H.P[H.bodyT]; q=np.random.default_rng(3).dirichlet([1,1,1],size=(len(bp),6)); BP=np.einsum('fkc,fcx->fkx',q,bp).reshape(-1,3); bn=np.cross(bp[:,1]-bp[:,0],bp[:,2]-bp[:,0]); bn/=np.maximum(np.linalg.norm(bn,axis=1),1e-9)[:,None]; BN=np.repeat(bn,6,0); tree=cKDTree(BP); X=X.copy(); R0=X[:,0].copy(); R1=X[:,1].copy(); n,m,_=X.shape; seg=seg[:,None]
    for k in range(it):
        X=X+np.array([0,0,-.5]); 
        for _ in range(5):
            X[:,0]=R0; X[:,1]=R1; d=X[:,1:]-X[:,:-1]; l=np.linalg.norm(d,axis=2,keepdims=True); c=d*(1-seg[:,:,None]/np.maximum(l,1e-6))*.5; X[:,1:-1]+=c[:,1:]-c[:,:-1]; X[:,-1]-=c[:,-1]
            v=X-C; r=np.linalg.norm(v,axis=2); dd=v/r[:,:,None]; ne=H_r(H,dd)+w*.6; X=X+dd*(np.clip(ne-r,0,None)*(X[:,:,2]>-78))[:,:,None]
        j=X[:,2:].reshape(-1,3); dist,i=tree.query(j,distance_upper_bound=45); g=np.isfinite(dist)
        if g.any(): pn=((j[g]-BP[i[g]])*BN[i[g]]).sum(1); j[g]+=BN[i[g]]*np.clip(w*.5+3-pn,0,18)[:,None]; X[:,2:]=j.reshape(n,m-2,3)
        tr=cKDTree(j); pr=tr.query_pairs(w*.9,output_type='ndarray'); own=np.repeat(np.arange(n),m-2)
        if len(pr):
            pr=pr[own[pr[:,0]]!=own[pr[:,1]]]; dl=j[pr[:,0]]-j[pr[:,1]]; ll=np.linalg.norm(dl,axis=1); dl=dl/np.maximum(ll,1e-6)[:,None]*((w*.9-ll)*.2)[:,None]; np.add.at(j,pr[:,0],dl); np.add.at(j,pr[:,1],-dl); X[:,2:]=j.reshape(n,m-2,3)
    return X
def sphere(c,R,strip,nu=14,nv=9,lump=.05,sq=(1,1,1),seed=3):
    g=np.random.default_rng(seed); P=[];U=[];F=[]; x0,x1=STRIP[strip]
    for i in range(nv+1):
        for j in range(nu+1):
            a=np.pi*i/nv; b=2*np.pi*(j%nu)/nu; P.append(c+R*(1+lump*np.sin(3*b+i)*np.sin(a*2.3+j%nu))*np.array(sq)*np.array([np.sin(a)*np.cos(b),np.sin(a)*np.sin(b),np.cos(a)])); w=2.*np.pi*R/3/max(1,1); U.append(((x0+4+((j/nu*3)%1.0001 if j<nu else 1)*(x1-x0-8))/N if False else (x0+4+abs(((j/nu*4)%2)-1)*(x1-x0-8))/N,(i/nv)*np.pi*R*3./N*1.0))
    k=lambda i,j:i*(nu+1)+j
    for i in range(nv):
        for j in range(nu): F+=[(k(i,j),k(i+1,j),k(i+1,j+1)),(k(i,j),k(i+1,j+1),k(i,j+1))]
    P=np.array(P); return P,np.array(F),np.array(U),(P-c)/np.linalg.norm(P-c,axis=1,keepdims=True)
def fins(Q,Nn,size,seed=9,sink=.28):
    """small cards of coils standing on a surface, turned every way"""
    g=np.random.default_rng(seed); n=len(Q); a=g.uniform(0,2*np.pi,n); u=np.cross(Nn,g.normal(size=(n,3))); u/=np.linalg.norm(u,axis=1,keepdims=True); w=np.asarray(size[0])*g.uniform(.8,1.2,n); h=np.asarray(size[1])*g.uniform(.75,1.15,n); tilt=g.normal(size=(n,3))*.25; up=Nn+tilt; up/=np.linalg.norm(up,axis=1,keepdims=True)
    P=np.stack([Q-u*w[:,None]/2-up*(h*sink)[:,None],Q+u*w[:,None]/2-up*(h*sink)[:,None],Q+u*w[:,None]/2+up*(h*(1-sink))[:,None],Q-u*w[:,None]/2+up*(h*(1-sink))[:,None]],1)
    k=g.integers(0,4,n); x=(k*320+g.choice([10,160],n))/N; dx=150/N; y0=1-(CAP+380)/N; y1=1-(CAP+30)/N; U=np.stack([np.stack([x,np.full(n,y0)],1),np.stack([x+dx,np.full(n,y0)],1),np.stack([x+dx,np.full(n,y1)],1),np.stack([x,np.full(n,y1)],1)],1)
    i=np.arange(n)[:,None]*4; F=np.r_[i+[0,1,2],i+[0,2,3]]; P=P.reshape(-1,3); U=U.reshape(-1,2); Q_=np.repeat(Nn,4,0); return np.r_[P,P],np.r_[F,F[:,::-1]+4*n],np.r_[U,U],np.r_[Q_,Q_]      # a card for each side: lit alike from both
def crop(H,st):
    """short coils: the scalp's own cap raised to the hair's height, its outline broken by cards of coils; or short twists standing on it"""
    ez=(H.E[0][2]+H.E[1][2])/2; top,side=st.get('top',22.),st.get('side',6.); z0,z1=st.get('from',ez+44),st.get('full',ez+112)
    def height(D):
        p=C+D*H.r(D)[:,None]; s=edge_mm(H,D); g=smooth(p[:,2],z0,z1)**st.get('steep',1.5)*(1-.38*np.abs(D[:,0])**1.5); fr=st.get('fore',0.)*np.clip(-(p[:,1]-40)/60,0,1)*g; return (side+(top-side)*g+fr)*smooth(s,-1,st.get('round',30.))
    if st.get('waves'):
        def comb(P,Dg):
            t,p=angs(Dg); q=t*95/st['waves']*2*np.pi+1.1*np.sin(p*5+t*2)+.8*np.sin(p*9+1)+.5*np.sin(t*9+p*3); z=np.sin(q+.7*np.sin(p*23+t*31)); return .30+.26*np.clip(z,-.5,1)+.14*np.sin(p*170+t*40)+.08*np.sin(p*71-t*90),smooth(t,.05,.25)*.62
        H.comb=comb
    H.raise_=height; geo=[]; g=np.random.default_rng(3); q=g.normal(size=(9000,3)); q/=np.linalg.norm(q,axis=1,keepdims=True); s=edge_mm(H,q); h=height(q); q=q[(s>4)&(h>3.5)]
    if st.get('fade'): fz=(C+q*H.r(q)[:,None])[:,2]; q=q[smooth(fz,ez+st['fade']['lo'],ez+st['fade']['hi'])>.42]
    if st.get('twists'):
        D=roots(H,st['twists'],edge=6); hh=height(D); D=D[hh>5]; hh=hh[hh>5]; n=len(D); m=4; w=st.get('width',6.5); V=D+g.normal(size=(n,3))*.38+np.array([0,-.25,0]); V/=np.linalg.norm(V,axis=1,keepdims=True); H.raise_=lambda D:np.minimum(height(D)*.35,5.); X=np.zeros((n,m,3)); X[:,0]=H.at(D,1.); L=hh*g.uniform(.85,1.25,n)+4
        for i in range(1,m): V=V+g.normal(size=(n,3))*.30+np.array([0,0,-st.get('lean',.30)]); V/=np.linalg.norm(V,axis=1,keepdims=True); X[:,i]=X[:,i-1]+V*(L/(m-1))[:,None]
        geo.append(tubes(X,np.full(n,w),st.get('strand','twist'),g.normal(size=X.shape),taper=np.array([.9,1.05,1.,.7]),flat=.95,seed=5)); return geo,voronoi(D,H) if st.get('parted') else None,{'twists':n}
    if not st.get('fins',700): return [],None,{'cut':'close'}
    q=q[:int(st.get('fins',700))]; hq=height(q); Q=C+q*(H.r(q)+hq-.5)[:,None]; geo.append(fins(Q,q,(np.clip(hq*1.0,8,15),np.clip(hq*.55,4,9)),sink=.2)); return geo,None,{'cards':len(q)}
def knots(H,st):
    """Bantu knots: the hair of each square twisted and wound on itself"""
    D=roots(H,st.get('space',62.),edge=10.); geo=[]; w=st.get('width',9.5); X=[]
    for i,d in enumerate(D):
        b=H.at(d[None],0.)[0]; u=np.cross(d,[.2,.9,.3]); u/=np.linalg.norm(u); v=np.cross(d,u); t=np.linspace(0,1,20); a=t*2*np.pi*3.1+i; r=15.*(1-t)**.8+1.; h=4.+t*20; X.append(b+d*h[:,None]+(np.cos(a)[:,None]*u+np.sin(a)[:,None]*v)*r[:,None])
    X=np.array(X); t=np.ones(20); t[-1]=.4; ax=np.repeat(D[:,None],20,1); c=H.at(D,4.)[:,None]; o=X-c; geo.append(tubes(X,np.full(len(D),w),'twist',o,taper=t,flat=.9,seed=5)); return geo,voronoi(D,H),{'knots':len(D)}
def rows(H,st):
    """cornrows: braids sewn to the scalp from the hairline back, skin between them; their ends hang, or wind into a bun low behind"""
    k=st.get('rows',9); lam=np.linspace(-1,1,k)*st.get('spread',1.02); m=22; X=[];w=st.get('width',12.); wave=st.get('wave',0.)
    def d_(l,mu): return np.stack([np.sin(l)*np.ones_like(mu),-np.cos(l)*np.cos(mu),np.cos(l)*np.sin(mu)],-1)
    for l in lam:
        mu=np.linspace(-.2,3.9,400); D=d_(l+wave*np.sin(mu*4),mu); s=edge_mm(H,D); p=C+D*H.r(D)[:,None]; ok=(s>1.5)&(p[:,2]>st.get('until',-38.)); i=np.where(ok)[0]
        if len(i)<20: continue
        run=np.split(i,np.where(np.diff(i)>1)[0]+1); run=max(run,key=len); mm=np.linspace(mu[run[0]],mu[run[-1]],m); D=d_(l+wave*np.sin(mm*4),mm); X.append(C+D*(H.r(D)+1.2)[:,None])
    X=np.array(X); n=len(X); t=np.ones(m); t[:4]=[.35,.62,.84,.97]; geo=[tubes(X,np.full(n,w),'cornrow',X-C,flat=.62,taper=t,vjit=True,seed=3)]
    def parts(P,Dg):
        l=np.arcsin(np.clip(Dg[...,0],-1,1)); mu=np.arctan2(Dg[...,2],-Dg[...,1]); l=l-wave*np.sin(mu*4); st_=lam[1]-lam[0]; q=(l-lam[0])/st_; e=np.abs(q-np.round(q)); d=(.5-e)*st_*92*1.0; return np.where((q>-.5)&(q<k-.5),d,9.)
    if st.get('tail',0):
        E=X[:,-1]; g=np.random.default_rng(2); V=X[:,-1]-X[:,-2]; V/=np.linalg.norm(V,axis=1,keepdims=True); mm=9; T=np.zeros((n,mm,3)); T[:,0]=X[:,-2]; T[:,1]=E; L=st['tail']*g.uniform(.85,1.1,n); sg=L/(mm-1)
        for i in range(2,mm): V=V*.5+np.array([0,.05,-1.])*.5; V/=np.linalg.norm(V,axis=1,keepdims=True); T[:,i]=T[:,i-1]+V*sg[:,None]
        T=settle(H,T,sg,w*.7,3.,40); t=np.ones(mm)*.72; t[0]=.95; t[1]=.85; t[-1]=.3; geo.append(tubes(T,np.full(n,w),'braid',outward(T),taper=t,seed=9))
    if st.get('bun'):
        R=st['bun']; c=H.at(np.array([[0,.86,-.38]])/np.linalg.norm([0,.86,-.38]),R*.55)[0]; ax=np.array([0,.9,-.3]); u=np.array([1.,0,0]); v=np.cross(ax,u); v/=np.linalg.norm(v); B=[]
        for i in range(3): tt=np.linspace(0,1,22); a=tt*2*np.pi*1.05+i*2.1; r=R*(1-.27*i); B.append(c+ax*(i*4.5)+(np.cos(a)[:,None]*u+np.sin(a)[:,None]*v)*r)
        B=np.array(B); geo.append(tubes(B,np.array([13.,12,11]),'braid',np.repeat(ax[None,None],3,0)*1.+(B-c)*.05,seed=4))
        A=along(H,(X[:,-1]-C)/np.linalg.norm(X[:,-1]-C,axis=1,keepdims=True),np.repeat(((c-C)/np.linalg.norm(c-C))[None],n,0),6,np.full(n,1.5),np.full(n,R*.5)); geo.append(tubes(A,np.full(n,w*.85),'braid',A-C,flat=.7,seed=10))
    return geo,parts,{'rows':n}
def puffs(H,st):
    """hair drawn flat to a tie (or two) and let out in a loose puff of coils"""
    geo=[]; T=np.array(st.get('ties',[[0,.55,.85]]),float); T/=np.linalg.norm(T,axis=1,keepdims=True); R=st.get('size',58.)
    for i,t in enumerate(T):
        c=H.at(t[None],R*.60)[0]; g=np.random.default_rng(5+i); u=np.cross(t,[1.,0,.01]); u/=np.linalg.norm(u); v=np.cross(t,u); sq=lambda q:(q@t)[:,None]*t*.80+(q@u)[:,None]*u*1.04+(q@v)[:,None]*v*1.04; bump=lambda q:1+.07*np.sin(q@u*5+i)*np.cos(q@v*4)+.05*np.sin(q@t*7+q@u*3)
        P,F,U,_=sphere(np.zeros(3),1.,'coil',nu=18,nv=12,lump=.0); P/=np.maximum(np.linalg.norm(P,axis=1,keepdims=True),1e-9); U=U.copy(); U[:,1]*=R*.93; geo.append((c+sq(P)*(R*.90*bump(P))[:,None],F,U,P))
        q=g.normal(size=(int(st.get('fins',420)),3)); q/=np.linalg.norm(q,axis=1,keepdims=True); q=q[(q@t)>-.8]; geo.append(fins(c+sq(q)*(R*.90*bump(q)*g.uniform(.96,1.05,len(q)))[:,None],q,(17.,12.),seed=i,sink=.3)); geo.append(ring(H.at(t[None],2.)[0],t,R*.36,6.))
    def comb(P,Dg):
        a=np.stack([np.arccos(np.clip(Dg@t,-1,1)) for t in T],-1); k=a.argmin(-1); out=np.zeros(k.shape)
        for i,t in enumerate(T):
            u=np.cross(t,[1.,0,.01]); u/=np.linalg.norm(u); v=np.cross(t,u); f=np.arctan2(Dg@v,Dg@u); r=a[...,i]; z=np.sin(f*61+r*3)*.45+np.sin(f*133+r*7+1)*.35+np.sin(f*29+2+np.sin(r*5))*.35; out=np.where(k==i,z,out)
        return .34+.36*out,np.ones(k.shape)*.92
    H.comb=comb; return geo,(None if len(T)==1 else (lambda P,Dg:np.abs(P[...,0]))),{'puffs':len(T)}
_f=fallen
def fallen(H,st):
    B=getattr(H,'bricks',None); out=_f(H,st)
    if 'D' in st: H.bricks=B
    return out
def cut(H,st):
    """short straight hair, cut by hand and not evenly: locks laid close from the crown, longer on top; the sides may be shaved"""
    D=roots(H,st.get('space',15.),edge=st.get('edge',2.)); g=np.random.default_rng(st.get('seed',4))
    if st.get('fine'): D=D+g.normal(0,.42*st.get('space',15.)/95,(len(D),3)); D/=np.linalg.norm(D,axis=1,keepdims=True); D=D[edge_mm(H,D)>st.get('edge',0.)]      # no rows: roots strewn
    r0=H.at(D,1.); ez=(H.E[0][2]+H.E[1][2])/2; up=smooth(r0[:,2],ez+st.get('from',30),ez+st.get('full',95)); L=(st.get('side',26.)*(1-up)+st.get('top',62.)*up)*g.uniform(1-st.get('uneven',.28),1.12,len(D)); k=L>14 if not st.get('shaved') else up>.12; D,r0,L,up=D[k],r0[k],L[k],up[k]; m=(4 if st.get('top',62.)<75 else 6) if st.get('fine') else 5
    X=laid(H,r0,D,L,m,np.full(len(D),1.),st.get('layer',7.)*(.35+.65*up)*g.uniform(.5,1.25,len(D)),dict(st,rise=st.get('rise',22.),leave=-9)); lift=np.linspace(0,1,m)**2*st.get('lift',5.); v=X-C; v/=np.linalg.norm(v,axis=2,keepdims=True); X=X+v*(lift[None]*g.uniform(.3,1.3,len(D))[:,None])[:,:,None]
    if st.get('fine') and st.get('flow')=='crown' and st.get('top',62.)>18 and not st.get('shaved'):      # the whorl itself: a few locks from just before it lie across it
        w=np.array(st.get('whorl',[.18,.62,.76]),float); w/=np.linalg.norm(w); u=np.cross(w,[1.,0,.01]); u/=np.linalg.norm(u); q=np.cross(w,u); a_=g.uniform(0,2*np.pi,26); r_=g.uniform(.02,.17,26); D2=w+np.cos(a_)[:,None]*u*r_[:,None]+np.sin(a_)[:,None]*q*r_[:,None]; D2/=np.linalg.norm(D2,axis=1,keepdims=True); X2=laid(H,H.at(D2,1.),D2,g.uniform(.55,.9,26)*st.get('top',62.),m,np.full(26,1.),np.full(26,st.get('layer',7.)),dict(st,rise=22.,leave=-9,whorl=(w-.42*q+.16*u).tolist())); v2=X2-C; v2/=np.linalg.norm(v2,axis=2,keepdims=True); X2=X2+v2*(np.linspace(0,1,m)[None,:,None]**2*g.uniform(1,5,26)[:,None,None]); X=np.r_[X,X2]; v=np.r_[v,v2]; D=np.r_[D,D2]
    pt=st.get('part'); return [tubes(X,np.full(len(D),4.),'lock',v,seed=5)],(None if pt is None or st.get('flow','part')!='part' else parting(st)),{'locks':len(D)}
def parting(st):
    x0=st.get('part',0.); w=st.get('line',1.); return lambda P,Dg:np.where((P[...,1]<st.get('part_to',88.))&(P[...,2]>30),np.abs(P[...,0]-x0-2.2*np.sin(P[...,1]*.07)-.8*np.sin(P[...,1]*.31))*st.get('thin_part',1.8)+.15,99.)+(0. if w else 99.)
STYLES={'cut':cut,'fallen':fallen,'tied':tied,'crop':crop,'knots':knots,'rows':rows,'puffs':puffs}
def plain(c,a,w=16):
    """the cap's colour without its combed lines, for the head right under it: the same lines a hair's breadth off gave a plaid on fair hair (seen in the game on 2026-12-29)"""
    a=np.asarray(a,float); a=a[...,0] if a.ndim==3 else a; d=gaussian_filter(a,w)+1e-6; return np.stack([gaussian_filter(c[...,k]*a,w)/d for k in range(3)],-1)
def main(npz,tex,sj,out):
    st=json.load(open(sj)); H=Head(npz,tex,st); grid(H); im=np.asarray(Image.open(tex).convert('RGB'),float)
    # her own forehead's colour under the hair
    uv=H.h['UV'][(H.h['mi']==H.hm)&~H.shell].mean(1); c=H.P[H.skinT].mean(1); k=(np.abs(c[:,0])<30)&(c[:,2]>30)&(c[:,2]<52)&(c[:,1]<10); q=uv[k]%1; skin=np.median(im[((1-q[:,1])*(im.shape[0]-1)).astype(int),(q[:,0]*(im.shape[1]-1)).astype(int)],0)
    fo,fn_=flat_brow(H,im,st['brow']) if st.get('brow') else (np.zeros((0,3)),)*2
    H.skin_at=edge_skin(H,im); mo,mn=close_mouth(H); mo,mn=np.r_[mo,fo],np.r_[mn,fn_]; LK_.update(st if st.get('strand')=='lock' else {}); geo,parts,info=STYLES[st['kind']](H,st); parts=(parting(st) if st['kind']=='fallen' and st.get('flow','part')=='part' else (parts if st['kind']=='cut' else None)) if LK_ else parts; cp=cap(H); P,F,U,Q=merge([cp]+geo)
    A=np.zeros((N,N,4)); c,a=paint_cap(H,parts,st['kind'],skin*st.get('scalp',.97)); bake_skin(H,im,skin,f'{out}/head_color.jpg',plain(c,a),a); A[:CAP,:CAP,:3]=c; A[:CAP,:CAP,3]=a*255
    if LK_: c,a=ST.shade('braid',base=tuple(.95*x for x in st.get('base',(38,26,19))),lit=st.get('lit',(120,86,60)),W=172); LK.sheet(A,st); A[:,1852:2040,:3]=np.array(st.get('base',(38,26,19))); A[:,1860:2032,:3]=np.tile(c,(8,1,1)); A[:,1860:2032,3]=np.tile(a,(8,1))*255; A[:,2040:,:3]=np.array(st.get('band',(52,44,38))); A[:,2040:,3]=255
    for k,(x0,x1) in ({} if LK_ else STRIP).items():
        if k=='coil': c,_=ST.coils(x1-x0,256,2100,**kink(st)); a=np.ones(c.shape[:2])
        else: c,a=ST.shade(k,W=x1-x0,**kink(st))
        A[:,x0:x1,:3]=np.tile(c,(8,1,1)); A[:,x0:x1,3]=np.tile(a,(8,1))*255; A[:,x0-4:x0,:3]=A[:,x0:x0+1,:3]; A[:,x1:x1+4,:3]=A[:,x1-1:x1,:3]
    if st['kind'] in('crop','puffs'):
        for i in range(4): c,a=ST.fringe(W=320,H=384,seed=5+i,**kink(st)); m_=A[:CAP,:CAP,:3][(A[:CAP,:CAP,3]>250)&(A[:CAP,:CAP,:3].sum(2)<190)].mean(0); c=c*np.clip(m_/np.maximum(c[a>.4].mean(0),1),.5,2.2); A[CAP:CAP+384,i*320:(i+1)*320,:3]=c; A[CAP:CAP+384,i*320:(i+1)*320,3]=a*255
    Image.fromarray(np.clip(A,0,255).astype(np.uint8),'RGBA').save(f'{out}/hair_color.png',compress_level=1)
    fn=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]); nf=len(F); wr=(fn*Q[F].sum(1)).sum(1)<0; fin=st['kind'] in('crop','puffs') and not LK_
    if not fin: F=np.where(wr[:,None],F[:,::-1],F); print('turned outward',int(wr.sum()),'of',nf)
    np.savez(f'{out}/hair.npz',Nn=Q,P=P,F=F,UV=U,R=H.h['R'],mid=H.h['mid'],old=np.concatenate([H.old,mo]),new=np.concatenate([H.new,mn]),capn=len(cp[0]))
    print('hair: triangles',len(F),'cap',len(cp[1]),info,'skin',skin.round())
if __name__=='__main__': main(*sys.argv[1:5])
