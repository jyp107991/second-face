"""cloth.py <body colour in> <out> <middle x,y> <half width,height> <shift px>: takes the shadow of the old long hair out of a shirt's picture (1024 px): the cloth that lies <shift> away goes over that oval,
its edge drawn into the cloth round it. own_F3: 512,385 92,108 -190."""
import sys,cv2,numpy as np
i,o,c,h,d=sys.argv[1:6]; im=cv2.imread(i); n=im.shape[0]; cx,cy=[int(float(x)*n/1024) for x in c.split(',')]; rx,ry=[int(float(x)*n/1024) for x in h.split(',')]; d=int(float(d)*n/1024)
y0,y1,x0,x1=cy-ry-4,cy+ry+4,cx-rx-4,cx+rx+4; src=im[y0+d:y1+d,x0:x1].copy(); m=np.zeros(src.shape[:2],'u1'); cv2.ellipse(m,(rx+4,ry+4),(rx,ry),0,0,360,255,-1)
q=cv2.seamlessClone(src,im,m,(cx,cy),cv2.NORMAL_CLONE); assert q.shape==im.shape; cv2.imwrite(o,q,[cv2.IMWRITE_JPEG_QUALITY,95]); print('CLOTH laid over',int((m>0).sum()),'px; mean there',im[y0:y1,x0:x1][m>0].mean(0).round(),'->',q[y0:y1,x0:x1][m>0].mean(0).round())
