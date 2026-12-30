"""calm.py <colour in> <colour out> <relief in> <relief out> "<x,y>;<x,y>" <px up> <share>: takes a scowl off a face whose photograph was fitted to another head (skin_of.py): the inner ends of the brows,
given as they lie on the 1024 picture, go up by so many points (nothing at the middle of the brow, nothing at the eye), on the photograph and the relief alike, and the creases beside them on the relief
are eased by the share given. The rest of the face is not touched."""
import sys
import numpy as np, cv2
ci,co,ni,no,at,up,share=sys.argv[1:8]; up=float(up); share=float(share); A=[tuple(map(float,a.split(','))) for a in at.split(';')]; sm=lambda e0,e1,x:(lambda t:t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
y,x=np.mgrid[0:1024,0:1024].astype('f4'); mid=sum(a[0] for a in A)/2; d=np.zeros((1024,1024),'f4'); g=np.zeros((1024,1024),'f4')
for cx,cy in A:
    s=1 if cx>mid else -1; o=(x-cx)*s; r=abs(cx-mid)                       # o: outward from the brow's inner end
    d+=(np.where(o>0,1-sm(4,58,o),1-sm(0,r+2,-o))*sm(-46,-14,y-cy)*(1-sm(8,34,y-cy))).astype('f4'); g=np.maximum(g,np.exp(-((o+2)/17.)**2-((y-cy-10)/24.)**2).astype('f4'))
def warp(p):
    a=cv2.imread(p); h=a.shape[0]; k=h/1024; mx,my=cv2.resize(x,(h,h))*k,cv2.resize(y+up*d,(h,h))*k; return cv2.remap(a,mx.astype('f4'),my.astype('f4'),cv2.INTER_CUBIC),h
a,_=warp(ci); cv2.imwrite(co,a,[cv2.IMWRITE_JPEG_QUALITY,95])
b,h=warp(ni); w=cv2.resize(np.maximum(g,.8*np.clip(d,0,1)*(1-sm(14,46,np.abs(x-mid)))),(h,h))[...,None]*share; f=cv2.GaussianBlur(b,(0,0),h/1024*26); b=b*(1-w)+f*w
v=b[...,::-1].astype(float)/127.5-1; v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),1e-6); cv2.imwrite(no,((v+1)*127.5).round().clip(0,255).astype('u1')[...,::-1],[cv2.IMWRITE_JPEG_QUALITY,95]); print('CALM brows up by',up,'relief eased',round(float(w.max()),2))
