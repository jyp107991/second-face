"""skin.py <person dir> <person fbx> <body dir> <swapped fbx> <out dir> [top,legs,accent hex]: the textures of a person seated on another body.
Their head's texture is carried on down the neck the body lends; the body's bare hands and arms (and a throat its clothes leave open) take the person's own skin;
the clothes stay as the game has them. With three dyes, a dyed copy is written for looking at."""
import sys,os,glob,numpy as np,cv2
from scipy import ndimage
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(H,'..','tools','unity','people'))
import fbx_mesh as F, rb_outfit_map_np as MP
pd,pf,bd,sf,out=sys.argv[1:6]; dyes=sys.argv[6].split(',') if len(sys.argv)>6 else None; os.makedirs(out,exist_ok=True)
rd=lambda p,fl=1:cv2.imread(p,fl); lab=lambda a:cv2.cvtColor(a.astype(np.float32)/255,cv2.COLOR_BGR2LAB); bgr=lambda L:np.clip(cv2.cvtColor(L.astype(np.float32),cv2.COLOR_LAB2BGR)*255+.5,0,255).astype(np.uint8)
def cover(path,end,N):      # the texels the material's faces lie on
    im=np.zeros((N,N),np.uint8)
    for m in F.meshes(path):
        for k,n in enumerate(m['mats']):
            if n.split('.')[0].endswith(end):
                q=m['UV'][m['TUV'][m['M']==k]]%1.0000001; q=np.stack([q[...,0]*N,(1-q[...,1])*N],-1); [cv2.fillConvexPoly(im,t.astype(np.int32),1) for t in q.astype(np.float32)]
    return im>0
hp=next(p for p in glob.glob(pd+'/*_head_color.jpg') if 'ffhq' not in p); hc=rd(hp); N=hc.shape[0]; own=cover(pf,'_head',N); yy,xx=np.mgrid[0:N,0:N]/N; own&=~(ndimage.binary_opening(hc.max(-1)<12,iterations=2)&(yy>.42)&~((xx<.38)&(yy>.55))); all_=cover(sf,'_head',N); own=ndimage.binary_erosion(own,iterations=3); need=ndimage.binary_dilation(all_,iterations=10)&~own
bn=glob.glob(bd+'/*_body_color.jpg')[0]; mat=os.path.basename(bn)[:-10]
# the person's skin low on the neck, spread outward from the nearest of it and softened
i=ndimage.distance_transform_edt(~own,return_distances=False,return_indices=True); sp=hc[i[0],i[1]].astype(np.float32); so=cv2.GaussianBlur(sp,(0,0),14); hf=hc.astype(np.float32)-cv2.GaussianBlur(hc.astype(np.float32),(0,0),6)
D=ndimage.distance_transform_edt(~own); k=np.clip(D/12,0,1)[...,None]; fill=sp*(1-k)+so*k; h2=np.where(need[...,None],fill,hc).astype(np.uint8); cv2.imwrite(f'{out}/{os.path.basename(hp)}',h2,[1,95]); print('SKIN neck lent, share of the layout',round(float(need.mean()),4))
nm=hp.replace('_color','_normal')
if os.path.exists(nm):
    n=rd(nm); q=cv2.resize(need.astype(np.uint8),n.shape[1::-1])>0; n[q]=(255,128,128); cv2.imwrite(f'{out}/{os.path.basename(nm)}',n,[1,95])
def body(path,name):
    MP.main(path,out+'/_m.npz',1024); z=np.load(out+'/_m.npz'); r=z['REG'].copy(),z['POS'].astype(np.float32).copy(); z.close(); os.unlink(out+'/_m.npz'); return r
def hands(L,R): q=np.isin(R,(4,)); return np.median(L[q],0),L[q]
pb=next(p for p in glob.glob(pd+'/*_body_color.jpg')+glob.glob(pd+'/*_body_color_*.jpg')); LP=lab(cv2.resize(rd(pb),(1024,1024),interpolation=3)); RP,_=body(pf,'p'); face=lab(cv2.resize(h2,(1024,1024),interpolation=3))[420:560,380:640].reshape(-1,3)
bc=rd(bn); LB=lab(bc); RB,PO=body(glob.glob(bd+'/*.fbx')[0],'b'); dye=cv2.imread(bn.replace('_color.jpg','_dye.png'),-1); dye=cv2.resize(dye,(1024,1024)); dm=dye[...,:3].max(-1)/255.
bare=(dm<.25)&np.isin(RB,(4,3,2,1,0)); hb=bare&(RB==4); skinny=lambda L:(L[...,1]>4)&(L[...,2]>6)&(np.hypot(L[...,1],L[...,2])>12)
share=float((skinny(LB)&hb).sum()/max((RB==4).sum(),1)); hp_=(RP==4)&skinny(LP); print('SKIN hands bare, share',round(share,2),'the person\'s own',round(float(hp_.sum()/max((RP==4).sum(),1)),2))
if True:      # the person's own hands are gloved: their cheeks' skin, a little darker, as hands are beside a face
    ch=lab(cv2.resize(h2,(1024,1024),interpolation=3)); ch=np.r_[ch[335:385,385:430].reshape(-1,3),ch[335:385,594:640].reshape(-1,3)]; ch=ch[np.abs(ch[:,0]-np.median(ch[:,0]))<14]; print('SKIN cheeks',np.median(ch,0).round())
if share>.35:
    sb=LB[hb&skinny(LB)]; mb,sdb=np.median(sb,0),sb.std(0); sp_=LP[hp_] if hp_.sum()>500 else ch-np.array([4,0,0]); mp,sdp=np.median(sp_,0),np.maximum(sp_.std(0),[4,2,2.5]); ck=np.median(ch,0)-np.array([4,0,0]); mp=(mp+ck)/2 if mp[0]>ck[0]+3 else mp      # (never hands lighter than the face)
    e=(LB-mb)/np.array([26,9,11]); m=bare&((e**2).sum(-1)<1.9**2)&(LB[...,0]>18); m=ndimage.binary_opening(m,iterations=1); m|=hb&ndimage.binary_closing(m,iterations=4); w=cv2.GaussianBlur(m.astype(np.float32),(0,0),1.2)[...,None]
    g=np.clip(sdp/np.maximum(sdb,1e-3),.5,1.15); LN=(LB-mb)*g+mp; bc=(bgr(LN)*w+bc*(1-w)).astype(np.uint8); print('SKIN body skin',mb.round(),'->',mp.round(),'texels',int(m.sum()),'arms',int((m&np.isin(RB,(2,3))).sum()),'throat',int((m&np.isin(RB,(0,1))).sum()))
L=lab(bc); left=(dm<.25)&~hb&(np.hypot(L[...,1],L[...,2])>16)&(L[...,2]<2)|((dm<.25)&np.isin(RB,(7,8,6,5))&(np.hypot(L[...,1],L[...,2])>24)); left=ndimage.binary_dilation(left,iterations=2)&(dm<.6)&~hb      # strong colours the clothes' bake left behind (a blue hem, a stripe)
w=cv2.GaussianBlur(left.astype(np.float32),(0,0),1.)[...,None]; G=L.copy(); G[...,1:]=G[...,1:]*.1+np.array([1.,4.])*.9; bc=(bgr(G)*w+bc*(1-w)).astype(np.uint8); print('SKIN strong colours left on the clothes taken off, texels',int(left.sum()))
cv2.imwrite(f'{out}/{mat}_color.jpg',bc,[1,95])
import shutil
shutil.copy(bn.replace('_color','_normal'),out); shutil.copy(bn.replace('_color.jpg','_dye.png'),out)
if dyes:
    lin=lambda c:np.where(c>.04045,((c+.055)/1.055)**2.4,c/12.92); enc=lambda c:np.where(c>.0031308,1.055*np.clip(c,0,None)**(1/2.4)-.055,12.92*c); x=lin(bc/255.); o=x.copy(); W=dye[...,[2,1,0]]/255.
    for j,h in enumerate(dyes):
        c=lin(np.array([int(h[4:6],16),int(h[2:4],16),int(h[:2],16)])/255.); o+=W[...,j:j+1]*(x*c/.184-x)
    os.makedirs(out+'/look',exist_ok=True); cv2.imwrite(f'{out}/look/{mat}_color.jpg',(np.clip(enc(o),0,1)*255+.5).astype(np.uint8),[1,95])
for p in glob.glob(pd+'/*_opacity_color.png'): shutil.copy(p,out)
