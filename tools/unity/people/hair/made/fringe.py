"""fringe.py <the head's own picture> <the picture with another face laid on it: changed in place>
Keeps the head's own picture where its photographed fringe is printed on the forehead (dark, above the brows): a new face laid over it cuts a hole in the fringe."""
import sys,cv2,numpy as np
if 1:
    q0,p=sys.argv[1:3]; w,o=cv2.imread(q0).astype('f4'),cv2.imread(p).astype('f4'); N=w.shape[0]; q=N/1024
    L=cv2.cvtColor((w/255).astype('f4'),cv2.COLOR_BGR2LAB)[...,0]; m=np.median(L[int(325*q):int(375*q),int(594*q):int(649*q)]); y=np.mgrid[:N,:N][0]/q
    k=((L<m-16)&(y<236)).astype('u1'); k=cv2.morphologyEx(k,cv2.MORPH_OPEN,np.ones((3,3),'u1')); k=cv2.dilate(k,np.ones((9,9),'u1')).astype('f4'); k=cv2.GaussianBlur(k,(0,0),3*q)*np.clip((236-y)/14,0,1); k=np.maximum(k,np.clip((150-y)/30,0,1))[...,None]
    cv2.imwrite(p,np.clip(o*(1-k)+w*k,0,255).astype('u1'),[1,95]); print('FRINGE',p.split('/')[-1],'kept',round(float(k[int(150*q):int(236*q),int(360*q):int(660*q)].mean()),2))
