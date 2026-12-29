"""brown.py <head's json> <head texture>...: brown eyes on a head whose photograph has light ones, for people in whom those hardly occur (retone.py's own iris step, by itself)"""
import sys,json,numpy as np
sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/pf/tools/unity/people')
from PIL import Image
import cv2
def lab(a): return cv2.cvtColor(a.astype(np.float32)/255,cv2.COLOR_RGB2LAB)
def rgb(l): return np.clip(cv2.cvtColor(l.astype(np.float32),cv2.COLOR_LAB2RGB)*255+.5,0,255).astype(np.uint8)
J=json.load(open(sys.argv[1])); B=(24.,10.,13.)
for p in sys.argv[2:]:
    a=np.asarray(Image.open(p).convert('RGB')); H,W=a.shape[:2]; L=lab(a); n=0
    for box in {(round(e['uv_min'][0],3),round(e['uv_min'][1],3),round(e['uv_max'][0],3),round(e['uv_max'][1],3)) for e in J['eyeballs'].values()}:
        x0,x1=box[0]*W,box[2]*W; y0,y1=(1-box[3])*H,(1-box[1])*H; cx,cy,R=(x0+x1)/2,(y0+y1)/2,(x1-x0)/2; ys,xs=np.mgrid[max(0,int(y0)):min(H,int(y1)+1),max(0,int(x0)):min(W,int(x1)+1)]
        rr=np.hypot(xs-cx,ys-cy)/R; e=L[ys,xs]; z=(rr>.075)&(rr<.305)
        if not z.any(): continue
        f=np.clip((rr-.075)/.02,0,1)*np.clip((.305-rr)/.02,0,1); catch=(e[...,0]>70)&(np.hypot(e[...,1],e[...,2])<10); m=np.median(e[z],0)
        t=np.stack([B[0]*np.clip(e[...,0]/max(m[0],1),.3,2.5),B[1]+(e[...,1]-m[1])*.3,B[2]+(e[...,2]-m[2])*.3],-1); w=(f*~catch)[...,None]; L[ys,xs]=e*(1-w)+t*w; n+=int(z.sum())
    Image.fromarray(rgb(L)).save(p,quality=95,subsampling=0); print(p.split('/')[-2],'iris points',n)
