"""whole.py <own folder in the game> <head npz (dump.py)> <head folder> <hair map> <out>: a library person's head exactly as photographed, for the body of one of the story's people.
Nothing of another head goes into it: skin, hairline and hair stay one photograph. Writes move.npz (nothing moves; which points are hair), the head's own textures untouched,
grey.png for greying.py, and the body's bare skin (hands, arms, throat) carried to this head's tone."""
import sys,os,glob,shutil,json,numpy as np,cv2
from PIL import Image,ImageDraw
from scipy import ndimage as nd
gd_,hn,hd,hm,out=sys.argv[1:6]; os.makedirs(out,exist_ok=True); h=np.load(hn); mats=[str(x).split('.')[0] for x in h['mats']]; hi=next(k for k,x in enumerate(mats) if x.endswith('_head')); oi=next((k for k,x in enumerate(mats) if x.endswith('_opacity')),None); P,T,U,mi=h['P'],h['T'],h['UV']%1.0000001,h['mi']; name=mats[hi]
red=np.asarray(Image.open(hm).convert('RGB').resize((1024,1024),Image.BICUBIC),float)[...,0]/255; hv=np.zeros(len(P),bool)
for t,u in zip(T[mi==hi],U[mi==hi]): hv[t]=red[np.clip(((1-u[:,1])*1023).round().astype(int),0,1023),np.clip((u[:,0]*1023).round().astype(int),0,1023)]>.45
g=Image.new('L',(1024,1024)); d=ImageDraw.Draw(g)
if oi is not None:
    for v in np.unique(T[mi==oi]): hv[v]=not(abs(P[v,0])<62 and -26<P[v,2]<30 and P[v,1]<22)
    for t,u in zip(T[mi==oi],U[mi==oi]):
        if hv[t].all(): d.polygon([(x[0]*1023,(1-x[1])*1023) for x in u],fill=255,outline=255)
np.savez(out+'/move.npz',hair=hv,old=P,new=P,R=h['R'],mid=h['mid'],fR=h['R'],fmid=h['mid'])
Image.merge('RGB',(Image.fromarray((np.clip(red,0,1)*255).astype(np.uint8)),g,Image.new('L',(1024,1024)))).resize((256,256),Image.BOX).save(out+'/grey.png'); json.dump(dict(face=name,hair=name),open(out+'/names.json','w'))
for f in glob.glob(f'{hd}/{name}_color.jpg')+glob.glob(f'{hd}/{name}_normal.jpg')+(glob.glob(f'{hd}/{mats[oi]}_color.png') if oi is not None else []): shutil.copyfile(os.path.realpath(f),f'{out}/{os.path.basename(f)}')
lab=lambda a:cv2.cvtColor(a.astype(np.float32)/255,cv2.COLOR_BGR2LAB); bgr=lambda L:np.clip(cv2.cvtColor(L.astype(np.float32),cv2.COLOR_LAB2BGR)*255+.5,0,255).astype(np.uint8)
def cheeks(p): c=lab(cv2.resize(cv2.imread(p),(1024,1024),interpolation=3)); c=np.r_[c[335:385,385:430].reshape(-1,3),c[335:385,594:640].reshape(-1,3)]; return np.median(c[np.abs(c[:,0]-np.median(c[:,0]))<14],0)
old=cheeks(glob.glob(gd_+'/*_head_color.jpg')[0]); new=cheeks(f'{out}/{name}_color.jpg'); b=next(f for f in glob.glob(gd_+'/*_body_color.jpg')); bc=cv2.imread(b); L=lab(bc); dy=b.replace('_color.jpg','_dye.png'); dm=cv2.resize(cv2.imread(dy,-1),(bc.shape[1],bc.shape[0]))[...,:3].max(-1)/255. if os.path.exists(dy) else np.zeros(bc.shape[:2])
hand=old-np.array([4,0,0]); e=(L-hand)/np.array([24,9,11]); m=(dm<.25)&((e**2).sum(-1)<1.9**2)&(L[...,0]>12)&(np.hypot(L[...,1],L[...,2])>9); m=nd.binary_opening(m,iterations=1); m=nd.binary_closing(m,iterations=3)&(dm<.4); w=cv2.GaussianBlur(m.astype(np.float32),(0,0),1.2)[...,None]
o=(bgr(L+(new-old))*w+bc*(1-w)).astype(np.uint8); cv2.imwrite(out+'/'+os.path.basename(b),o,[1,95]); n=b.replace('_color','_normal'); os.path.exists(n) and shutil.copyfile(n,out+'/'+os.path.basename(n)); os.path.exists(dy) and shutil.copyfile(dy,out+'/'+os.path.basename(dy))
print('WHOLE',name,'hair points',int(hv.sum()),'cheeks',old.round(),'->',new.round(),'bare skin texels',int(m.sum()))

if len(sys.argv)>7:        # the second pass: the throat the body lends is drawn from places of this picture where its own person had a collar or hair: there, and only there, the skin of this neck goes on
    H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[os.path.dirname(H),os.environ.get('SF_SCRATCH','')+'/pf/tools/unity/people']; import fbx_mesh as F
    def cover(p):
        im=np.zeros((1024,1024),np.uint8)
        for m in F.meshes(p):
            for k,q in enumerate(m['mats']):
                if q.split('.')[0].endswith('_head'): [cv2.fillConvexPoly(im,t.astype(np.int32),1) for t in (np.stack([(m['UV'][m['TUV'][m['M']==k]]%1.0000001)[...,0],1-(m['UV'][m['TUV'][m['M']==k]]%1.0000001)[...,1]],-1)*1024).astype(np.float32)]
        return im>0
    f=f'{out}/{name}_color.jpg'; C=cv2.imread(f); N=C.shape[0]; own=cv2.resize(cover(sys.argv[6]).astype(np.uint8),(N,N),interpolation=0)>0; al=cv2.resize(cover(sys.argv[7]).astype(np.uint8),(N,N),interpolation=0)>0
    L=lab(C); R=cv2.resize(red.astype(np.float32),(N,N)); ok=nd.binary_erosion(own,iterations=2)&(R<.08)&(np.abs(L[...,0]-new[0])<26)&(np.hypot(L[...,1]-new[1],L[...,2]-new[2])<16); need=nd.binary_dilation(nd.binary_opening(al&~nd.binary_dilation(own,iterations=2),iterations=1),iterations=6)&~own      # (never the narrow gaps between the hair's own pieces)
    i=nd.distance_transform_edt(~ok,return_distances=False,return_indices=True); sp=C[i[0],i[1]].astype(np.float32); so=cv2.GaussianBlur(sp,(0,0),12); k=np.clip(nd.distance_transform_edt(~ok)/12,0,1)[...,None]; w=cv2.GaussianBlur(need.astype(np.float32),(0,0),1.5)[...,None]*(~own)[...,None]
    cv2.imwrite(f,(C*(1-w)+(sp*(1-k)+so*k)*w).astype(np.uint8),[1,95]); n=f.replace('_color','_normal')
    if os.path.exists(n): q=cv2.imread(n); z=cv2.resize(need.astype(np.uint8),(q.shape[1],q.shape[0]),interpolation=0)>0; q[z]=(255,128,128); cv2.imwrite(n,q,[1,95])
    print('WHOLE neck lent, share',round(float((need).mean()),4))
