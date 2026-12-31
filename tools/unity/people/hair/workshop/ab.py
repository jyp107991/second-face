# ab.py <new.jpg> <installed.jpg> <out stem>: two unlabelled sheets, the new above in the first and below in the second
import cv2,numpy as np,sys
g,i=cv2.imread(sys.argv[1]),cv2.imread(sys.argv[2]); assert g.shape==i.shape
for k,(t,b) in enumerate(((g,i),(i,g)),1):
    out=[]
    for n,x in (('A',t),('B',b)):
        x=x.copy(); cv2.putText(x,n,(12,44),cv2.FONT_HERSHEY_SIMPLEX,1.3,(255,255,255),3); out.append(x)
    assert cv2.imwrite(sys.argv[3]+'_%d.jpg'%k,np.vstack(out),[1,93])
