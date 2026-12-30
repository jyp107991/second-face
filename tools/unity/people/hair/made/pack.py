"""pack.py <cap npy> <tufts npy> <out png>: the cap's picture and the curls' in one sheet of 1024 (cap 704; four clumps 320 x 320; two tufts 320 x 192), toned apart by tone.py before"""
import sys,cv2,numpy as np
cap=cv2.imread(sys.argv[1],-1); tu=cv2.imread(sys.argv[2],-1); o=np.zeros((1024,1024,4),'u1'); assert cap.shape[0]==704 and tu.shape[0]==1280,(cap.shape,tu.shape)
o[...,:3]=cap[...,:3][cap[...,3]>200].mean(0); o[:704,:704]=cap
for k,(x,y) in enumerate([(0,704),(320,704),(640,704),(704,0)]): o[y:y+320,x:x+320]=tu[320:640,k*320:(k+1)*320]
for k,(x,y) in enumerate([(704,320),(704,512)]): c=tu[640:960,k*320:(k+1)*320]; o[y:y+192,x:x+320]=c[128:320]
o[704:,960:]=0; cv2.imwrite(sys.argv[3],o)
