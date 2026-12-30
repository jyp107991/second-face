"""brows.py <in> <out> <x0,y0,x1,y1 in px of 1024>;... <strength>: fuller brows out of the photograph's own brow hairs (each dark hair a pixel wider), for a head photographed with plucked ones. own_F4: 378,232,496,274;532,232,622,274 .85"""
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1]).astype('f4'); n=a.shape[0]; s=n/1024; g=float(sys.argv[4]); o=a.copy()
for b in sys.argv[3].split(';'):
    x0,y0,x1,y1=[int(float(v)*s) for v in b.split(',')]; box=np.zeros((n,n),'f4'); box[y0:y1,x0:x1]=1; box=cv2.GaussianBlur(box,(0,0),3*s)[...,None]; w=cv2.erode(o,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(3,5))); lo=cv2.GaussianBlur(o,(0,0),12*s); d=np.clip((lo.mean(2)-w.mean(2))/lo.mean(2)*4-.25,0,1)[...,None]; o=o+(cv2.GaussianBlur(w,(0,0),.6)-o)*box*d*g
cv2.imwrite(sys.argv[2],o.clip(0,255).round().astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,96])
