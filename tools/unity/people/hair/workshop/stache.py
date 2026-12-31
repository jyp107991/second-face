# stache.py <in> <out> [share] : the moustache of the first man (paler, greyer) brought to the tone of the beard below it, its own hairs kept; the lips and the skin beside it stay
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1]).astype('f4')/255; sh=float(sys.argv[3]) if len(sys.argv)>3 else 1; L=cv2.cvtColor(a,cv2.COLOR_BGR2LAB); y,x=np.mgrid[0:1024,0:1024].astype('f4'); G=lambda i,q:cv2.GaussianBlur(i.astype('f4'),(0,0),q)
beard=np.median(L[462:500,470:560].reshape(-1,3),0); st=np.median(L[372:388,470:556].reshape(-1,3),0); print('beard',beard.round(1),'moustache',st.round(1))
lips=G(((L[...,1]>st[1]+4)&(np.hypot((x-514)/72,(y-409)/24)<1)).astype('f4'),1.5); e=np.hypot((x-514)/96,(y-402)/46); w=np.clip((1.05-e)/.25,0,1); w*=np.clip((y-360)/10,0,1); w=G(w,4)*(1-np.clip(lips*1.6,0,1)); 
low=G(L[...,0],9); need=np.clip(low-(beard[0]+2),0,30); L[...,0]-=w*sh*need; L[...,1]+=w*sh*.5*(beard[1]-G(L[...,1],9)); L[...,2]+=w*sh*.5*(beard[2]-G(L[...,2],9))
cv2.imwrite(sys.argv[2],(cv2.cvtColor(L,cv2.COLOR_LAB2BGR)*255).clip(0,255).round().astype('u1'),[1,96])
