"""lift.py <person npz> <hair npz> <hair textures folder> <hair map> <reference npz> <out folder> [--volume k] [--hair r,g,b] [--own-beard]
A head of hair lifted whole off one head of the library and fitted onto another, across the sexes too (their faces are laid out differently, so borrow.py cannot go there):
the shell the hair is painted on, cut out along the photograph's own soft hairline (its see-through edge comes from how much hair the photograph shows), and the loose
strands. Each point keeps its height over the scalp. The scalp under a full head of hair is not modelled: a close-cropped head of the same sex (the reference) tells it.
Writes hair.npz and hair_color.png (shell above, strands below) for graft.py."""
import sys,os,numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import importlib.util
a=sys.argv[1:]; opt=lambda k,d=None:(a[a.index(k)+1] if k in a else d); pn,hn,hd,hm,rn,out=a[:6]; os.makedirs(out,exist_ok=True); N=1024; vol=float(opt('--volume','1')); T_,H,R_=np.load(pn),np.load(hn),np.load(rn)
mats=lambda h:[str(x).split('.')[0] for x in h['mats']]; sl=lambda h,e:next((i for i,m in enumerate(mats(h)) if m.endswith(e)),None)
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'borrow.py')).read(); g={'np':np,'nd':nd,'N':N,'Image':Image,'lum':lambda c:c@[.2126,.7152,.0722]}
for f in ('def raster(','def matte('): i=src.index(f); j=i+min(k for k in (src.find('\n'+c,i+5)-i for c in ('PF,','red=','AF,','lb,','if ','def ','F,H=')) if k>0); exec(src[i:j],g)
raster,matte=g['raster'],g['matte']; hi,oi=sl(H,'_head'),sl(H,'_opacity'); name=mats(H)[hi]; s=H['mi']==hi; X=dict(P=H['P'],T=H['T'][s],U=H['UV'][s]%1.0000001)
col=np.asarray(Image.open(f'{hd}/{name}_color.jpg').convert('RGB').resize((N,N),1),float); mp=np.asarray(Image.open(hm).convert('RGB').resize((N,N),Image.BICUBIC),float)[...,0]/255
PH,_=raster(X); A,sk,hr=matte(col,mp,PH); y,z=np.nan_to_num(PH[...,1],nan=999),np.nan_to_num(PH[...,2],nan=99)
if '--own-beard' in a: A=np.where((y<78)&(z<-16),0,A)
lb,k_=nd.label(A>.3); sz=nd.sum(A>.3,lb,range(1,k_+1)); A=A*np.isin(lb,[i+1 for i,q in enumerate(sz) if q>.04*max(sz)]+[0]); fl=nd.binary_fill_holes(nd.binary_closing(np.pad(A>.5,40),iterations=10)[40:-40,40:-40])&((y>14)|(z>60)); A=np.maximum(A,nd.gaussian_filter(fl*1.,1.)*(np.linalg.norm(col-sk,axis=2)>48))
# how much hair the photograph itself shows: well inside the hair all of it, toward the edge only what is truly hair (the map alone let a rim of the other head's skin through)
ax=hr-sk; tp=np.clip((((col-sk)@ax)/(ax@ax)-.45)/.35,0,1); inner=nd.gaussian_filter((nd.distance_transform_edt(np.pad(A>.6,60,constant_values=False)|np.pad(~np.isfinite(PH[...,0]),60,constant_values=True))[60:-60,60:-60]>float(opt('--soft','22')))*1.,2); keepA=A; A=A*np.maximum(tp,inner)
# the hair's own colour under the soft edge, so no skin of the other head shows in it
w=((A>.8)&(tp>.8)).astype(float); near=np.stack([nd.gaussian_filter(col[...,c]*w,5) for c in range(3)],2)/np.maximum(nd.gaussian_filter(w,5),1e-3)[...,None]; pure=np.where(((tp>.8)|(inner>.9))[...,None],col,np.where((nd.gaussian_filter(w,5)>.01)[...,None],near,hr))
want=opt('--hair')
def dye(c,ref):
    if not want: return c
    v=np.array([float(q) for q in want.split(',')]); l=(c@[.2126,.7152,.0722])/max(float(ref@[.2126,.7152,.0722]),4); return v*np.clip(l,.3,2.)[...,None]
atlas=np.zeros((N,N,4)); shell=np.dstack([dye(pure,hr),np.clip(A*1.25,0,1)*255]); im=np.asarray(Image.open(f'{hd}/{mats(H)[oi]}_color.png').convert('RGBA').resize((N,N),1),float) if oi is not None else np.zeros((N,N,4))
if oi is not None: q=im[...,3]>100; im=np.dstack([dye(im[...,:3],np.median(im[...,:3][q],0)),im[...,3]])
if oi is not None:      # the strands' photograph is often darker than the shell's: laid flat against it they would show as lines
    q=im[...,3]>150; L_=lambda c:c@[.2126,.7152,.0722]; k=np.median(L_(shell[...,:3][A>.9]))/max(np.median(L_(im[...,:3][q])),3); print('LIFT strands lit by %.2f'%k); im[...,:3]=(im[...,:3]*np.clip(k,.6,2.6)).clip(0,255)
half=lambda x:np.dstack([np.asarray(Image.fromarray(x[...,c].clip(0,255).astype(np.uint8)).resize((N,N//2),Image.LANCZOS)) for c in range(4)]); atlas=np.vstack([half(shell),half(im)]); Image.fromarray(atlas.astype(np.uint8)).save(out+'/hair_color.png')
# the faces that carry it
Px=lambda u:(np.clip(((1-u[...,1]%1.0000001)*(N-1)).round().astype(int),0,N-1),np.clip((u[...,0]%1.0000001*(N-1)).round().astype(int),0,N-1))
Am=nd.maximum_filter(keepA,9); P=H['P'].astype(float); fs=[i for i in np.where(H['mi']==hi)[0] if Am[Px(H['UV'][i])].max()>.25 or Am[Px(H['UV'][i].mean(0))]>.25]
lash=lambda c:abs(c[0])<62 and -26<c[2]<30 and c[1]<22; fo=[i for i in (np.where(H['mi']==oi)[0] if oi is not None else []) if not lash(P[H['T'][i]].mean(0))]
# scalp against scalp: in every direction from the skull's middle, how far this person's lies from the reference's
C=np.array([0,85,12.]); sph=lambda p:(p-C)/np.linalg.norm(p-C,axis=1,keepdims=True)
def scalp(h):
    v=h['P'][np.unique(h['T'][h['mi']==sl(h,'_head')])].astype(float); d=sph(v); r=np.linalg.norm(v-C,axis=1); ok=(d[:,2]>-.55)&(r>70)&~((np.abs(d[:,0])>.72)&(np.abs(d[:,2])<.32)&(r>84)); return v[ok],d[ok],r[ok]
def far(h,d,k=6): v,e,r=scalp(h); q,i=cKDTree(e).query(d,k=k); w=1/(q+.01); return (r[i]*w).sum(1)/w.sum(1)
thick=float(opt('--ref-hair','4')); v,d,r=scalp(R_); disp=(far(T_,d)-(r-thick))[:,None]*d; keep=(d[:,2]>-.35); kd=cKDTree(v[keep]); D=disp[keep]
if opt('--nape'): low=float(opt('--nape')); fs=[i for i in fs if P[H['T'][i]][:,2].max()>low]; fo=[i for i in fo if P[H['T'][i]][:,2].max()>low]      # (short hair ends at the nape, above any collar)
used=np.unique(np.concatenate([H['T'][fs].ravel(),H['T'][fo].ravel() if fo else np.zeros(0,int)]).astype(int)); Q=P[used]; q,i=kd.query(Q,k=32); w=np.exp(-(q/(q[:,:1]*.6+18))**2)+1e-9; w/=w.sum(1,keepdims=True); Q=Q+(D[i]*w[...,None]).sum(1)
til=np.radians(float(opt('--tilt','0'))); Cq=Q-C; yy,zz=Cq[:,1].copy(),Cq[:,2].copy(); f=np.clip((zz+70)/60,0,1); th=til*f; Cq[:,1]=yy*np.cos(th)-zz*np.sin(th); Cq[:,2]=zz*np.cos(th)+yy*np.sin(th); Q=C+Cq      # (forward and down over the brow, as a hairline sits lower on one head than on another; what hangs below stays)
dq=sph(Q); rq=np.linalg.norm(Q-C,axis=1); rt=far(T_,dq); up=np.clip((dq[:,2]+.45)/.3,0,1); hgt=rq-rt; hgt=np.where(up>0,np.where(hgt>0,hgt*(1-(1-vol)*up),hgt),hgt); tp_=float(opt('--taper','0'))
if tp_:      # short hair starts flat at its hairline and stands up behind it, instead of overhanging the brow like a brim
    ed=[]
    for i in fs:
        for x,u in zip(H['T'][i],H['UV'][i]):
            if A[Px(u)]<.35: ed.append(int(x))
    ed=np.unique(ed); e_=ed[P[ed][:,2]>-45]; dd=cKDTree(dq[np.searchsorted(used,e_)]*100).query(dq*100)[0];      # (measured along the scalp, not up the side of the hair)
    k=np.clip(dd/tp_,0,1); k=np.sin(k*np.pi/2); hgt=np.where(up>0,np.minimum(hgt,2.5+np.maximum(hgt-2.5,0)*k),hgt)
clear=1.6+.0*hgt; hgt=np.where(up>.5,np.maximum(hgt,clear),hgt); Q=C+dq*(rt+hgt)[:,None]
# long hair rests on the clothes, not in them
bi=sl(T_,'_body'); bt=T_['T'][T_['mi']==bi]; bp=T_['P'][bt].astype(float); bn=np.cross(bp[:,1]-bp[:,0],bp[:,2]-bp[:,0]); bn/=np.maximum(np.linalg.norm(bn,axis=1,keepdims=True),1e-9); bc=bp.mean(1); sel=bc[:,2]>-330; bk=cKDTree(bc[sel]); bn,bc=bn[sel],bc[sel]
for _ in range(3): e,i=bk.query(Q,k=4); s_=((Q[:,None]-bc[i])*bn[i]).sum(2); lift=np.where((e<60),6-s_,0).max(1); lo=(Q[:,2]<-85)&(not opt('--nape'))&(lift>0)&(lift<40); Q[lo]+=(bn[i[:,0]]*lift[:,None])[lo]
ix={int(u):k for k,u in enumerate(used)}; NP,NF,NU,NN=[],[],[],[]; seen={}
F=[(i,0) for i in fs]+[(i,1) for i in fo]; vn=np.zeros_like(Q)
for i in fs: t=[ix[int(x)] for x in H['T'][i]]; n=np.cross(Q[t[1]]-Q[t[0]],Q[t[2]]-Q[t[0]]); vn[t]+=n
# (the library's surface is split along its texture's seams: points at one place share one shading, or every seam shows as a crease)
wk=np.unique(np.round(Q/.4).astype(int),axis=0,return_inverse=True)[1].ravel(); sm=np.zeros((wk.max()+1,3)); np.add.at(sm,wk,vn); vn=sm[wk]
vn/=np.maximum(np.linalg.norm(vn,axis=1,keepdims=True),1e-9); on=sph(Q)
for i,c in F:
    f=[]
    # every strand is there twice, back to back in one place, and whichever is drawn last may be the one seen from behind, its light turned inside out: each is set a hair's breadth out on its own side
    if c: t=[ix[int(x)] for x in H['T'][i]]; fn=np.cross(Q[t[1]]-Q[t[0]],Q[t[2]]-Q[t[0]]); fn=fn/max(np.linalg.norm(fn),1e-9)*.25
    for x,u in zip(H['T'][i],H['UV'][i]):
        k=(int(x),round(float(u[0]),5),round(float(u[1]),5),i if c else -1)
        if k not in seen: p=ix[int(x)]; seen[k]=len(NP); NP.append(Q[p]+(fn if c else 0)); uu=(u[0]%1.0000001,u[1]%1.0000001); NU.append((uu[0],.5+uu[1]/2) if c==0 else (uu[0],uu[1]/2)); m=vn[p] if c==0 else on[p]; q_=float(opt('--round','.4')); m=m*(1-q_)+on[p]*q_; NN.append(m/np.linalg.norm(m))
        f.append(seen[k])
    NF.append(f)
np.savez(out+'/hair.npz',P=np.array(NP),F=np.array(NF),UV=np.array(NU),Nn=np.array(NN),R=T_['R'],mid=T_['mid']); print('LIFT shell',len(fs),'strands',len(fo),'moved mm med %.1f most %.1f'%(np.median(np.linalg.norm(Q-P[used],axis=1)),np.linalg.norm(Q-P[used],axis=1).max()))
