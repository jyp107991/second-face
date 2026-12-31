"""capdye.py <head picture> <out> <L,a,b>: dyes the knitted cap of Delivery_Male_01's head (own_P46, own_N15) another colour; the knit's own light and dark stay."""
import cv2,numpy as np,sys
src,out=sys.argv[1:3]; dye=[float(v) for v in sys.argv[3].split(',')]
E=[(0, 377), (153, 380), (220, 363), (287, 327), (347, 247), (380, 223), (513, 181), (643, 223), (673, 253), (733, 327), (793, 363), (867, 380), (1024, 383)]
a=cv2.imread(src); h,w=a.shape[:2]; k=w/1024; x,y=zip(*E); e=np.interp(np.arange(w)/k,x,y)*k
m=np.clip((e[None]-np.arange(h)[:,None])/(2*k)+.5,0,1); L=cv2.cvtColor(a.astype('f4')/255,cv2.COLOR_BGR2LAB); on=(m>.9)&(L[...,0]>4)
mid=np.median(L[on],0); print('cap was',mid.round(1)); n=L.copy(); n[...,0]=np.clip(dye[0]+(L[...,0]-mid[0])*1.15,0,100); n[...,1]=dye[1]+(L[...,1]-mid[1])*.8; n[...,2]=dye[2]+(L[...,2]-mid[2])*.8
r=np.clip(cv2.cvtColor(n,cv2.COLOR_LAB2BGR)*255,0,255); m=m*np.clip(L[...,0]/4,0,1); o=a*(1-m[...,None])+r*m[...,None]; cv2.imwrite(out,o.round().astype('u1'),[1,92])
