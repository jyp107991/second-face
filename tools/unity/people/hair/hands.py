"""hands.py <finished person's folder>... [--look]: the hands' skin against the face's, measured on the person: the texels their hands are drawn from, and the cheeks. The library's own hands are from as light as the face to
ten darker; only where they are further off (twenty, on two men; 2026-12-29) is the body's bare skin carried to the face's tone: a smaller step would show at an open neck. Gloves are left alone. Run again it changes nothing."""
import sys,glob,os,numpy as np,cv2
from scipy import ndimage as nd
H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[os.path.dirname(H),os.environ.get('SF_SCRATCH','')+'/pf/tools/unity/people']; import fbx_mesh as F
lab=lambda a:cv2.cvtColor(a.astype(np.float32)/255,cv2.COLOR_BGR2LAB); bgr=lambda L:np.clip(cv2.cvtColor(L.astype(np.float32),cv2.COLOR_LAB2BGR)*255+.5,0,255).astype(np.uint8)
for d in [a for a in sys.argv[1:] if a[:2]!='--']:
    i=os.path.basename(d.rstrip('/')); c=lab(cv2.resize(cv2.imread(glob.glob(d+'/*_head_color.jpg')[0]),(1024,1024),interpolation=3)); c=np.r_[c[335:385,385:430].reshape(-1,3),c[335:385,594:640].reshape(-1,3)]; c=np.median(c[np.abs(c[:,0]-np.median(c[:,0]))<14],0)
    P=[];U=[]; fbx=glob.glob(d+'/p.fbx') or glob.glob(d+'/*.fbx')
    for m in F.meshes(fbx[0]):
        for k,q in enumerate(m['mats']):
            if q.split('.')[0].endswith('_body'): t=m['M']==k; P.append(m['V'][m['T'][t]]); U.append(m['UV'][m['TUV'][t]])
    q=np.concatenate(P).mean(1); U=np.concatenate(U)%1.0000001; x=np.abs(q[:,0]-np.median(q[:,0])); far=x>x.max()*.86; f=glob.glob(d+'/*_body_color.jpg')[0]; C=cv2.imread(f); L=lab(C); h,w=L.shape[:2]; u=U[far].mean(1)
    s=np.median(L[np.clip(((1-u[:,1])*h).astype(int),0,h-1),np.clip((u[:,0]*w).astype(int),0,w-1)],0); want=c-np.array([4,0,2]); by=want-s
    if np.hypot(*s[1:])<9: print('HANDS',i,'gloves'); continue
    if (-6<=by[0]<=8 and np.hypot(*by[1:])<=9) or '--look' in sys.argv: print('HANDS',i,'face',*c.astype(int),'hands',*s.astype(int),'as it is'); continue
    dy=f.replace('_color.jpg','_dye.png'); dm=cv2.resize(cv2.imread(dy,-1),(w,h))[...,:3].max(-1)/255. if os.path.exists(dy) else np.zeros((h,w))
    e=(L-s)/np.array([24,9,11]); m=(dm<.25)&((e**2).sum(-1)<1.9**2)&(np.hypot(L[...,1],L[...,2])>7); m=nd.binary_closing(nd.binary_opening(m,iterations=1),iterations=3)&(dm<.4); W=cv2.GaussianBlur(m.astype(np.float32),(0,0),1.2)[...,None]
    o=L.copy(); o[...,0]=np.where(L[...,0]>0,(L[...,0]-s[0])*np.clip(want[0]/max(s[0],1),.7,1.3)+want[0],0); o[...,1:]+=by[1:]; cv2.imwrite(f,(bgr(o)*W+C*(1-W)).astype(np.uint8),[1,95]); print('HANDS',i,'face',*c.astype(int),'hands',*s.astype(int),'->',*want.astype(int),'skin %.3f'%m.mean())
