# years.py <head picture> <m|f> <share> <out>: a share of the older face's lines (Ageing/lines_m or _f, what the game itself draws on a face for its years, AgedFace.shader) laid into a person's
# own photograph, for whoever reads younger than they are written where the game draws nothing: under six years of difference, or a people whose skin lines later (Ageing.Later). It cannot make anybody younger: under 0 it drew pale lines on three men's foreheads.
# The map's faint mottling is left out (t_): on young skin a reader took it for dirt
import sys,os,cv2,numpy as np
a=sys.argv; im=cv2.imread(a[1]).astype(np.float64); H=im.shape[0]; k=H/1024; k3=float(a[3]); assert k3>0; top=os.path.abspath(__file__).split('tools/unity')[0]
m=cv2.imread(top+'unity/Assets/SecondFace/Game/Resources/Ageing/lines_%s.png'%a[2],-1)[...,2].astype(np.float64)/255; x,y,w,h=[int(round(v*k)) for v in (288,1024-444-400,448,400)]
l=(cv2.resize(m,(w,h),interpolation=cv2.INTER_CUBIC)-128/255); t_=.03; l=np.sign(l)*np.maximum(np.abs(cv2.GaussianBlur(l,(0,0),.8*k))-t_,0); e=np.minimum.outer(np.minimum(np.arange(h),np.arange(h)[::-1]),np.full(w,1e9)); l*=np.clip(e/(12*k),0,1)
tint=np.array([.93,1.01,1.06] if a[2]=='m' else [.88,1.02,1.1])[::-1]; c=(im[y:y+h,x:x+w]/255)**2.2; im[y:y+h,x:x+w]=np.clip(c*np.exp(l[...,None]*tint*k3),0,1)**(1/2.2)*255
cv2.imwrite(a[4],im.round().astype(np.uint8),[1,96]); print('years laid on, share',k3,'darkest line',round(float(np.exp(l.min()*k3)),2))
