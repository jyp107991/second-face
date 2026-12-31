"""deeper.py <L of the cheek wanted, on the library's photographs> <b wanted> <head in> <head out> [<body in> <body out>]: a person's own photographed skin a step deeper, face, neck and hands together.
For a head whose photograph is fairer than her people: the measured cheeks of docs/PEOPLE_REALISM.md give the step (north European 61.0, Latin American 55.7), the library's own faces the scale (own_F1's cheek is 64).
Lightness and yellow go by the ratio, red stays (less of it and she turns olive), each texel by how much it is skin, so every mark of the photograph stays; eyes, teeth, hair and clothes are not touched. The hands go to the same cheek, 4 darker, as hands are;
HANDS=<first,last row> says where they lie on the body's picture (of 1024; the women's at the top, 0,150; own_N13's at the bottom, 860,1010).
BEARD=1: whatever the skin encloses goes down with it, stubble, brows and lips, and a finger's breadth into the hair: by colour alone own_N11's stubble stayed behind as a pale patch under the chin."""
import os,sys
import numpy as np, cv2
L0,b0=float(sys.argv[1]),float(sys.argv[2]); hi,ho=sys.argv[3:5]; lab=lambda p:cv2.cvtColor(cv2.imread(p).astype('f4')/255,cv2.COLOR_BGR2LAB); sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def skin(A,c,one):
    d=np.sqrt(((A[...,0]-c[0])/34)**2+((A[...,1]-c[1])/15)**2+((A[...,2]-c[2])/16)**2); m=(d<1.25).astype('u1'); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),'u1')); n,l,s,_=cv2.connectedComponentsWithStats(m); k=A.shape[0]/1024
    keep=(l==l[int(350*k),int(400*k)]) if one else np.isin(l,[i for i in range(1,n) if s[i,4]>1500*k*k]); r=int(9*k)|1; keep=cv2.morphologyEx(keep.astype('u1'),cv2.MORPH_CLOSE,cv2.getStructuringElement(2,(r,r)))
    if one and os.environ.get('BEARD'):
        n,l,s,_=cv2.connectedComponentsWithStats((keep==0).astype('u1')); h,w=keep.shape; rim=np.unique(np.r_[l[0],l[-1],l[:,0],l[:,-1]]); keep=((keep>0)|((l>0)&~np.isin(l,rim))).astype('u1')
        r=int(27*k)|1; return cv2.GaussianBlur(cv2.dilate(keep,cv2.getStructuringElement(2,(r,r))).astype('f4'),(0,0),5*k)[...,None]
    return cv2.GaussianBlur((keep*(1-sm(1.25,2.2,d))).astype('f4'),(0,0),1.6*k)[...,None]
def go(p,o,c,t,one):
    A=lab(p); w=skin(A,c,one); B=A.copy(); B[...,0]*=t[0]/c[0]; B[...,1]*=t[1]/c[1]; B[...,2]*=t[2]/c[2]; q=cv2.cvtColor(A*(1-w)+B*w,cv2.COLOR_LAB2BGR); cv2.imwrite(o,(q*255).round().clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); return w
A=lab(hi); k=A.shape[0]/1024; I=lambda y0,y1,x0,x1:A[int(y0*k):int(y1*k),int(x0*k):int(x1*k)].reshape(-1,3); c=np.median(np.r_[I(325,375,375,430),I(325,375,594,649)],0); t=np.array([L0,c[1],b0]); go(hi,ho,c,t,True); print('DEEPER face',c.round(),'to',t.round(),end=' ')
if len(sys.argv)>5:
    B=lab(sys.argv[5]); y0,y1=[int(v)*B.shape[0]//1024 for v in os.environ.get('HANDS','0,150').split(',')]; h=B[y0:y1].reshape(-1,3); h=h[(h[:,0]>50)&(h[:,1]>5)&(h[:,1]<32)&(h[:,2]>8)&(h[:,2]<42)]; assert len(h)>500,'no hands found there: HANDS'; ch=np.median(h,0); w=go(sys.argv[5],sys.argv[6],ch,np.array([L0-4,(ch[1]+t[1])/2,(ch[2]+t[2])/2]),False); print('hands',ch.round(),'share of the body picture',round(float((w>.5).mean()),3),end='')
print()
