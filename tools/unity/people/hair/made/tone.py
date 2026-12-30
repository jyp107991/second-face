"""tone.py <exr> <png> <px> <mean lum>: the sheet's colour set to the person's own hair, its light and dark kept; colour carried out under the clear parts"""
import os,sys; os.environ['OPENCV_IO_ENABLE_OPENEXR']='1'
import cv2,numpy as np
x=np.load(sys.argv[1]).astype('f4')[...,[2,1,0,3]]; n=int(sys.argv[3]); a=np.clip(x[...,3],0,1); c=x[...,:3]; a2=cv2.resize(a,(n,n),interpolation=cv2.INTER_AREA); c2=cv2.resize(c,(n,n),interpolation=cv2.INTER_AREA)/np.maximum(a2,1e-3)[...,None]
w=(a2>.35).astype('f4'); L=c2@np.array([.0722,.7152,.2126],'f4'); m=L[a2>.9].mean(); g=(np.clip(L/m,0,4 if len(sys.argv)<6 else 5)**(1.15 if len(sys.argv)<6 else 1.35)); hue=np.array([.90,.97,1.08],'f4'); out=np.clip(float(sys.argv[4])*g[...,None]*hue,0,1)
f=out*w[...,None]; ws=w.copy()
for s in (3,9,25,61): b=cv2.GaussianBlur(f,(0,0),s); k=cv2.GaussianBlur(ws,(0,0),s); fill=b/np.maximum(k,1e-4)[...,None]; q=(ws<.5)&(k>.02); f[q]=fill[q]; ws[q]=1
f[ws<.5]=float(sys.argv[4]); s=np.where(f<=.0031308,f*12.92,1.055*np.clip(f,1e-6,1)**(1/2.4)-.055); D=cv2.distanceTransform((cv2.morphologyEx((a2>.5).astype('u1'),cv2.MORPH_CLOSE,np.ones((25,25),'u1'))),cv2.DIST_L2,5)*(2*95*np.radians(float(__import__('os').environ.get('AM','138')))/n); u=np.clip((D-5)/7,0,1); u=u*u*(3-2*u)*(len(sys.argv)<6)   # what lies under the hair: hair in shadow, solid 12 mm in from the edge
if len(sys.argv)>5: yy=(np.arange(n)/n)[:,None,None]; sh=np.where((yy>.5)&(yy<.75),.38+.62*np.clip(1-(yy-.5)/.25,0,1)**.7,1.); s=s*sh**(1/2.4)   # the foot of a tuft lies in the ball's shadow
lin=np.where(s<=.04045,s/12.92,((np.clip(s,0,1)+.055)/1.055)**2.4); al=a2+(1-a2)*u; lin=(lin*a2[...,None]+float(sys.argv[4])*.42*hue*((1-a2)*u)[...,None])/np.maximum(al,1e-3)[...,None]*(al>.02)[...,None]+lin*(al<=.02)[...,None]; s=np.where(lin<=.0031308,lin*12.92,1.055*np.clip(lin,1e-6,1)**(1/2.4)-.055); a2=al
cv2.imwrite(sys.argv[2],np.dstack([s*255,a2*255]).round().clip(0,255).astype('u1')); print('covered',(a2>.95).mean().round(2),'mean',m.round(4))
