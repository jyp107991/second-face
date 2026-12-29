"""borrow.py <face npz> <face textures folder> <face hair map> <hair npz> <hair textures folder> <hair map> <out folder> [--hair r,g,b] [--tone k]
A person's own face on a library head that brings its own photographed hair: every head of one sex shares the face's layout, so the hair's head
takes the person's places (and the hair moves along with the scalp under it) and, inside its hairline, the person's own photograph."""
import sys,os,glob,json,numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
a=sys.argv[1:]; opt=lambda k,d=None:(a[a.index(k)+1] if k in a else d); fn,fd,fm,hn,hd,hm,out=a[:7]; os.makedirs(out,exist_ok=True); N=int(opt('--size','1024'))
def load(f):
    h=np.load(f); m=[str(x).split('.')[0] for x in h['mats']]; i=next(k for k,x in enumerate(m) if x.endswith('_head')); s=h['mi']==i; return dict(P=h['P'],T=h['T'][s],U=h['UV'][s]%1.0000001,name=m[i],mats=m,ipd=float(h['ipd']),all=h)
F,H=load(fn),load(hn)
def tex(d,n,k):
    p=[q for q in (f'{d}/{n}_{k}.jpg',f'{d}/{n}_{k}.png') if os.path.exists(q)]
    if not p and k=='normal': return np.zeros((N,N,3))+[128,128,255.]
    return np.asarray(Image.open(p[0]).convert('RGB').resize((N,N),Image.LANCZOS),float)
def raster(X,n=N):              # each texel's place on the head (mm), its normal, and whether a face covers it
    o=np.full((n,n,3),np.nan); nn=np.zeros((n,n,3)); P=X['P'][X['T']]; g=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9)
    for p,u,q in zip(P,X['U'],g):
        x=u[:,0]*(n-1); y=(1-u[:,1])*(n-1); x0,x1=int(max(0,np.floor(x.min())-1)),int(min(n-1,np.ceil(x.max())+1)); y0,y1=int(max(0,np.floor(y.min())-1)),int(min(n-1,np.ceil(y.max())+1))
        if x1-x0>n*.4 or y1-y0>n*.4: continue
        gx,gy=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); d=(y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
        if abs(d)<1e-9: continue
        l0=((y[1]-y[2])*(gx-x[2])+(x[2]-x[1])*(gy-y[2]))/d; l1=((y[2]-y[0])*(gx-x[2])+(x[0]-x[2])*(gy-y[2]))/d; l2=1-l0-l1; m=(l0>-.06)&(l1>-.06)&(l2>-.06)
        o[gy[m],gx[m]]=l0[m][:,None]*p[0]+l1[m][:,None]*p[1]+l2[m][:,None]*p[2]; nn[gy[m],gx[m]]=q
    return o,nn
PF,NF=raster(F); PH,NH=raster(H); d=np.linalg.norm(PF-PH,axis=2); same=np.isfinite(d)&(np.nan_to_num(d,nan=99)<float(opt('--near','15')))&((NF*NH).sum(2)>.45)
red=lambda p:np.asarray(Image.open(p).convert('RGB').resize((N,N),Image.BICUBIC),float)[...,0]/255
CF,CH=tex(fd,F['name'],'color'),tex(hd,H['name'],'color'); lum=lambda c:c@[.2126,.7152,.0722]
def matte(C,m,P):               # how much of each texel is hair: the map says where, the photograph how much
    z=np.nan_to_num(P[...,2],nan=-999); y=np.nan_to_num(P[...,1],nan=999); x=np.abs(np.nan_to_num(P[...,0],nan=0)); cheek=(z<-14)&(z>-45)&(x>28)&(x<55)&(y<25); sk=np.median(C[cheek],0); L=lum(C); core=m>.8; hr=np.median(C[core],0) if core.any() else sk*.3
    ax=hr-sk; t=np.clip(((C-sk)@ax)/(ax@ax),0,1.3); near=nd.maximum_filter(m,int(N*.035)); w=np.clip(near*1.4-.05,0,1); t=np.clip((t-.22)/.5,0,1)*w; return np.maximum(t,np.clip(m*1.5-.55,0,1)),sk,hr
AF,sF,hF=matte(CF,red(fm),PF); AH,sH,hH=matte(CH,red(hm),PH); Fz=(np.nan_to_num(PF[...,1],nan=99)<38)&(np.nan_to_num(PF[...,2],nan=99)<34); AF=np.where(Fz,0,AF)      # (a beard and brows are the person's own)
if '--own-beard' in a:           # the jaw is the person's own too: what beard the hair's head wears there does not come along
    Bz=(np.nan_to_num(PH[...,1],nan=999)<78)&(np.nan_to_num(PH[...,2],nan=99)<-16); AH=np.where(Bz,0,AH); Bf=(np.nan_to_num(PF[...,1],nan=999)<78)&(np.nan_to_num(PF[...,2],nan=99)<-16); AF=np.where(Bf,0,AF)
lb,k_=nd.label(AH>.3); sz=nd.sum(AH>.3,lb,range(1,k_+1)); AH=AH*np.isin(lb,[i+1 for i,q in enumerate(sz) if q>.04*max(sz)]+[0])      # (brows are no hair of the head)
print('skin',sF.round(),sH.round(),'hair',hF.round(),hH.round())
blur=lambda x,s:nd.gaussian_filter(x,(s,s)+(0,)*(x.ndim-2))
face=np.isfinite(PH[...,0]); e=lambda r:int(max(1,N*r/1024))
hz=np.nan_to_num(PH[...,2],nan=-999); hy=np.nan_to_num(PH[...,1],nan=999)
odd=np.linalg.norm(CH-sH,axis=2)>48; fl=nd.binary_fill_holes(nd.binary_closing(np.pad(AH>.5,40),iterations=e(14))[40:-40,40:-40])&odd&((hy>14)|(hz>60)); AH=np.maximum(AH,np.clip(blur(fl*1.,1.2)*1.4,0,1))      # (dark roots, partings and locks beside the face are hair too; ears are not)
okF=same&(nd.maximum_filter(AF,e(15))<.12)&~((hz>28)&(nd.maximum_filter(AF,e(64))>.3))&(hy<125)&~((hy>30)&(hz>20));      # (near the person's old hairline the forehead has drawn hair on it: there the new head's own forehead, in their tone)
inH=nd.maximum_filter(AH,e(5))<.10
core=okF&inH; D=nd.distance_transform_edt(core); M=np.clip((D-e(2))/e(20),0,1); M=M*M*(3-2*M)
# the light and tone of her head's skin brought to his face's own, slowly varying, over what both have
sm=e(26); w=(core).astype(float); W=blur(w,sm)[...,None]; g=np.full(CF.shape,1.); num=blur(CF*w[...,None],sm); den=blur(CH*w[...,None],sm); med=np.median(CF[core],0)/np.median(CH[core],0); c=np.clip(W/.08,0,1); g=np.where(W>1e-4,num/np.maximum(den,1e-3),1)*c+med*(1-c); g=np.clip(g,.45,2.2)
skin=CF*M[...,None]+(CH*g)*(1-M[...,None])
want=opt('--hair'); hg=np.ones(3) if not want else np.array([float(q) for q in want.split(',')])/np.maximum(hH,6); keep=float(opt('--range','1')); tone=np.clip(lum(CH)/max(lum(hH),4),.3,1.9)[...,None]; pure=np.clip((AH-.6)/.4,0,1)[...,None]; hair=np.clip(hH*hg*(1+(tone-1)*pure*keep),0,255) if want else CH
# a texel at the hairline is part hair, part skin: each part goes its own way
al=AH[...,None]; local=blur(CH*(AH<.05)[...,None]*face[...,None],e(14))/np.maximum(blur(((AH<.05)&face)*1.,e(14)),1e-3)[...,None]; local=np.where(blur(((AH<.05)&face)*1.,e(14))[...,None]>.01,local,sH); ax=hH-local; h_=np.clip(((CH-local)*ax).sum(2)/np.maximum((ax*ax).sum(2),1),0,1)[...,None]      # (how much hair the photograph itself shows here: only the skin between the hairs takes the person's tone)
mix=np.where(al>0,local*g*(1-al)+hair*al if want else CH-np.minimum(local,CH/np.maximum(1-h_,.05))*(1-h_)*(1-g),skin); C=skin*(1-np.clip(al*3,0,1))+mix*np.clip(al*3,0,1); C=np.clip(C,0,255)
Image.fromarray(C.astype(np.uint8)).save(f"{out}/{H['name']}_color.jpg",quality=95,subsampling=0)
nf,nh=tex(fd,F['name'],'normal'),tex(hd,H['name'],'normal'); Image.fromarray((nf*M[...,None]+nh*(1-M[...,None])).clip(0,255).astype(np.uint8)).save(f"{out}/{H['name']}_normal.jpg",quality=95,subsampling=0)
Image.fromarray((np.stack([AH,M,same*1.],2)*255).astype(np.uint8)).save(out+'/masks.png')
op=next((m for m in H['mats'] if m.endswith('_opacity')),None)
if op:                          # the loose strands in the same colour (brows and lashes among them stay as they are)
    im=np.asarray(Image.open(f'{hd}/{op}_color.png').convert('RGBA'),float); s=im.shape[0]/N
    if want:
        from PIL import ImageDraw
        q=im[...,3]>100; o_=np.median(im[...,:3][q],0); n_=im.shape[0]; I=Image.new('L',(n_,n_)); dr=ImageDraw.Draw(I); z_=H['all']; oi=H['mats'].index(op)
        for t,u in zip(z_['T'][z_['mi']==oi],z_['UV'][z_['mi']==oi]):
            c=z_['P'][t].mean(0)
            if abs(c[0])<57 and -26<c[2]<30 and c[1]<12: dr.polygon([(x[0]%1*n_,(1-x[1]%1)*n_) for x in u],fill=255,outline=255)
        own=np.zeros((n_,n_,1),bool);      # (lashes are dark in any colour: their own light and dark is kept)
        im=im.copy(); im[...,:3]=np.where(own,im[...,:3],np.clip(np.array([float(x) for x in want.split(',')])*np.clip(lum(im[...,:3])/max(lum(o_),4),.3,2.)[...,None],0,255))
    Image.fromarray(im.astype(np.uint8)).save(f'{out}/{op}_color.png')
# the places: skin that both share goes to the person's; the rest follows its neighbours
V=np.unique(H['T']); uv={}; [uv.setdefault(int(v),u) for t,q in zip(H['T'],H['U']) for v,u in zip(t,q)]; U=np.array([uv[int(v)] for v in V]); ix=np.clip(((1-U[:,1])*(N-1)).round().astype(int),0,N-1),np.clip((U[:,0]*(N-1)).round().astype(int),0,N-1)
Pm=H['P'][V]; ok=(same&okF)[ix]&(AH[ix]<.35); q=PF[ix]; ok&=np.isfinite(q[:,0]); dis=np.where(ok[:,None],q-Pm,0); ok&=np.linalg.norm(dis,axis=1)<14
z=Pm[:,2]; low=np.clip((z+150)/45,0,1)         # the neck below stays the hair's own: the body's neck takes over there
kd=cKDTree(Pm[ok]); dd,ii=kd.query(Pm,k=24); s=np.maximum(dd[:,:1],4)*1.2+8; k=np.exp(-(dd/s)**2); k/=k.sum(1,keepdims=True); near=(dis[ok][ii]*k[...,None]).sum(1); far=np.exp(-(dd[:,0]/70.)**2)
T=np.where(ok[:,None],dis,near*far[:,None])*low[:,None]
al=H['all']; ref=cKDTree(Pm); P=al['P']; j,i=ref.query(P,k=8); kk=np.exp(-(j/12)**2)+1e-9; kk/=kk.sum(1,keepdims=True); mv=(T[i]*kk[...,None]).sum(1)*np.exp(-(j[:,:1]/60)**2); mv[V]=T; mv*=(np.clip((P[:,2]+150)/45,0,1))[:,None]
hv=np.zeros(len(P),bool); hv[V]=AH[ix]>.45; oi=[k for k,m in enumerate(H['mats']) if m.endswith('_opacity')]
if oi:
    for v in np.unique(al['T'][al['mi']==oi[0]]): hv[v]=not(abs(P[v,0])<62 and -26<P[v,2]<30 and P[v,1]<22)
vol=float(opt('--volume','1'))
if vol!=1:                      # the same hair cut shorter: its height over the skull, scaled (the skull: an ellipsoid through her own forehead, temples and nape)
    Q=P+mv; C0=np.array([0,88,14.]); q=Q-C0; r=np.linalg.norm(q,axis=1); d_=q/np.maximum(r,1e-6)[:,None]; ax=np.array([76,97,104.]); rs=1/np.sqrt(((d_/ax)**2).sum(1)); w=nd.gaussian_filter(AH,e(8)); wv=np.zeros(len(P)); wv[V]=np.clip(w[ix]*1.5-.25,0,1); 
    if oi: c_=np.unique(al['T'][al['mi']==oi[0]]); c_=c_[hv[c_]]; dj,jj=cKDTree(P[V]).query(P[c_],k=6); kj=1/(dj+.5); wv[c_]=(wv[V][jj]*kj).sum(1)/kj.sum(1)      # (a strand goes with the hair it is rooted in: no gap opens between them)
    over=np.maximum(r-rs,0)*(1-vol)*wv; mv=mv-d_*over[:,None]; print('volume',vol,'taken off mm most %.0f'%over.max())
np.savez(out+'/move.npz',hair=hv,old=P,new=P+mv,R=al['R'],mid=al['mid'],fR=F['all']['R'],fmid=F['all']['mid']); print('face shared',round(float((same&face).sum()/face.sum()),2),'own photograph',round(float((M>.5).sum()/face.sum()),2),'verts placed',int(ok.sum()),'of',len(V),'moved mm med %.1f most %.1f'%(np.median(np.linalg.norm(T,axis=1)),np.linalg.norm(T,axis=1).max()))
# where the years will show (greying.py): red, the hair on the head's own texture; green, the hair among the loose strands (never lashes or brows)
from PIL import ImageDraw
gI=Image.new('L',(1024,1024)); gd=ImageDraw.Draw(gI)
if oi:
    for t,u in zip(al['T'][al['mi']==oi[0]],al['UV'][al['mi']==oi[0]]):
        if hv[t].all(): gd.polygon([(x[0]%1.0000001*1023,(1-x[1]%1.0000001)*1023) for x in u],fill=255,outline=255)
rI=Image.fromarray((np.clip(AH,0,1)*255).astype(np.uint8)).resize((1024,1024)); Image.merge('RGB',(rI,gI,Image.new('L',(1024,1024)))).resize((256,256),Image.BOX).save(out+'/grey.png')
json.dump(dict(face=F['name'],hair=H['name']),open(out+'/names.json','w'))
