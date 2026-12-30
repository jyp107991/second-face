"""pack.py <cap npy> <tufts npy> <out png>: the cap's picture and the curls' in one sheet of 1024 (cap 704; four clumps 320 x 320; two tufts 320 x 192), toned apart by tone.py before"""
import sys,cv2,numpy as np
cap=cv2.imread(sys.argv[1],-1); tu=cv2.imread(sys.argv[2],-1); o=np.zeros((1024,1024,4),'u1'); assert cap.shape[0]==704 and tu.shape[0]==1280,(cap.shape,tu.shape)
o[...,:3]=cap[...,:3][cap[...,3]>200].mean(0); o[:704,:704]=cap
yy,xx=np.mgrid[:320,:320]-159.5; solid=np.clip((92-np.hypot(xx,yy))/8,0,1)[...,None]      # the thick middle of a clump is closed (hair in shadow behind the coils): the puff's core is made of it
for k,(x,y) in enumerate([(0,704),(320,704),(640,704),(704,0)]):
    c=tu[320:640,k*320:(k+1)*320].astype('f4'); a=c[...,3:]/255; dark=c[...,:3][c[...,3]>200].mean(0)*.62; al=a+(1-a)*solid; o[y:y+320,x:x+320]=np.dstack([(c[...,:3]*a+dark*(1-a)*solid)/np.maximum(al,1e-3)*(al>.02)+c[...,:3]*(al<=.02),al*255]).round().clip(0,255)
for k,(x,y) in enumerate([(704,320),(704,512)]): c=tu[640:960,k*320:(k+1)*320]; o[y:y+192,x:x+320]=c[128:320]
o[704:,960:]=0; cv2.imwrite(sys.argv[3],o)
