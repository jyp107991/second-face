"""tone.py <exr> <png> <px> <mean lum>: the sheet's colour set to the person's own hair, its light and dark kept; colour carried out under the clear parts"""
import os,sys; os.environ['OPENCV_IO_ENABLE_OPENEXR']='1'
import cv2,numpy as np
x=np.load(sys.argv[1]).astype('f4')[...,[2,1,0,3]]; n=int(sys.argv[3]); a=np.clip(x[...,3],0,1); c=x[...,:3]; a2=cv2.resize(a,(n,n),interpolation=cv2.INTER_AREA); c2=cv2.resize(c,(n,n),interpolation=cv2.INTER_AREA)/np.maximum(a2,1e-3)[...,None]
w=(a2>.35).astype('f4'); L=c2@np.array([.0722,.7152,.2126],'f4'); m=L[a2>.9].mean(); curly=len(sys.argv)>5 or 'CURLY' in os.environ; g=np.clip(L/m,0,5 if curly else 4)**(1.35 if curly else 1.15); hue=np.array([.90,.97,1.08],'f4')
if not curly:      # smoothed hair is not one sheet: it gathers in bands that run in to the tie, each with its own lie and light, and coily hair keeps a fine ripple under the brush
    rg=np.random.default_rng(3); c_=(np.arange(n)+.5)/n*2-1; X_,Y_=np.meshgrid(c_,-c_); am=95*np.radians(float(os.environ.get('AM','138'))); r_=np.hypot(X_,Y_)*am; t_=np.arctan2(Y_,X_)/(2*np.pi)
    def band(k,seed): v=np.random.default_rng(seed).normal(size=k); x=(t_+.5+.0025*np.sin(r_/19+seed))*k; i=np.floor(x).astype(int); u=x-i; u=u*u*(3-2*u); return v[i%k]*(1-u)+v[(i+1)%k]*u
    far=np.clip((r_-16)/30,0,1); ridge=.20*band(46,1)*far+.17*band(118,2)*np.clip((r_-26)/40,0,1)+.10*band(260,4)*np.clip((r_-55)/40,0,1); rip=.075*np.sin(r_/.62+5*band(90,5))*np.clip((r_-20)/30,0,1); g=g*np.exp(np.clip(ridge+rip,-.55,.55)).astype('f4')
out=np.clip(float(sys.argv[4])*g[...,None]*hue,0,1)
f=out*w[...,None]; ws=w.copy()
for s in (3,9,25,61): b=cv2.GaussianBlur(f,(0,0),s); k=cv2.GaussianBlur(ws,(0,0),s); fill=b/np.maximum(k,1e-4)[...,None]; q=(ws<.5)&(k>.02); f[q]=fill[q]; ws[q]=1
f[ws<.5]=float(sys.argv[4]); s=np.where(f<=.0031308,f*12.92,1.055*np.clip(f,1e-6,1)**(1/2.4)-.055); inside=np.zeros((n,n),'u1'); line=os.environ.get('EDGE')
if line: q_=np.load(line); cv2.fillPoly(inside,[np.stack([(q_[:,0]+1)*n/2,(1-q_[:,1])*n/2],1).round().astype('i4')],1)      # her hairline itself, not what the strands happen to cover
D=cv2.distanceTransform(inside,cv2.DIST_L2,5)*(2*95*np.radians(float(os.environ.get('AM','138')))/n); u=np.clip((D-2.5)/4.5 if curly else (D-4.5)/11,0,1); u=u*u*(3-2*u)*(len(sys.argv)<6)   # what lies under the hair: hair in shadow, solid 7 mm in from the edge under curls, 15 under smoothed hair, where the strands alone draw the line
if len(sys.argv)>5: yy=(np.arange(n)/n)[:,None,None]; sh=np.where((yy>.5)&(yy<.75),.92+.08*np.clip(1-(yy-.5)/.25,0,1),1.); s=s*sh**(1/2.4)   # the foot of a tuft lies in the ball's shadow
lin=np.where(s<=.04045,s/12.92,((np.clip(s,0,1)+.055)/1.055)**2.4); al=a2+(1-a2)*u; lin=(lin*a2[...,None]+float(sys.argv[4])*.42*hue*((1-a2)*u)[...,None])/np.maximum(al,1e-3)[...,None]*(al>.02)[...,None]+lin*(al<=.02)[...,None]; s=np.where(lin<=.0031308,lin*12.92,1.055*np.clip(lin,1e-6,1)**(1/2.4)-.055); a2=al
cv2.imwrite(sys.argv[2],np.dstack([s*255,a2*255]).round().clip(0,255).astype('u1')); print('covered',(a2>.95).mean().round(2),'mean',m.round(4))
