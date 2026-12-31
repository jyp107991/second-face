"""straight.py <the head's own picture> <mix.jpg of two_in_one.py> <out.jpg>
Blends a mixed face straight into the picture of the head whose own photograph is the first of the two, over the middle of the face only.
For such a head never lay the mix back with skin_of.py: laying a photograph on itself again smears an eye (own_P35)."""
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1]).astype('f4'); N=a.shape[0]; b=cv2.resize(cv2.imread(sys.argv[2]),(N,N),interpolation=cv2.INTER_CUBIC).astype('f4')
y,x=np.mgrid[:N,:N].astype('f4')*1024/N; r=(np.abs((x-512)/172)**2.6+np.abs((y-385)/np.where(y<385,190,330))**2.6)**(1/2.6); m=np.clip((1.12-r)/.24,0,1); m=(m*m*(3-2*m))[...,None]
cv2.imwrite(sys.argv[3],np.clip(a*(1-m)+b*m,0,255).astype('u1'),[1,95]); print('STRAIGHT',sys.argv[3].split('/')[-1],N)
