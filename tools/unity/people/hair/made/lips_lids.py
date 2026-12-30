"""lips_lids.py <in> <out> <L,a,b of the lips> <redness of the lids kept 0..1> [<cx,cy,r of the iris> <L,a,b>]: after deeper.py. The step in skin tone leaves lip gloss, pink lids and light eyes as they were photographed on a fairer woman;
the lips go to one natural tone with their own creases kept and the gloss taken out, the lids to the skin beside them, the iris to a dark one. Places are those of the library's shared 1024 layout."""
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1]).astype('f4')/255; n=a.shape[0]; T=[float(v) for v in sys.argv[3].split(',')]; keep=float(sys.argv[4]); L=cv2.cvtColor(a,cv2.COLOR_BGR2LAB); s=n/1024; y,x=np.mgrid[0:n,0:n]/s; sm=lambda e0,e1,v:(lambda t:t*t*(3-2*t))(np.clip((v-e0)/(e1-e0),0,1)); G=lambda i,q:cv2.GaussianBlur(i.astype('f4'),(0,0),q*s)
sk=np.median(L[int(325*s):int(375*s),int(375*s):int(430*s)].reshape(-1,3),0); e=np.hypot((x-512)/58,(y-414)/21); red=sm(2.5,8,G(L[...,1]-sk[1]-.12*(L[...,2]-sk[2]),1.2)); gl=sm(4,12,G(L[...,0]-sk[0],1.2))*(e<.75); w=G(np.maximum(red,gl)*sm(1.0,.8,e),1.1)[...,None]
d=L[...,0]-G(L[...,0],3); t=np.stack([T[0]+np.clip(d,-14,3)+.25*np.clip(G(L[...,0],3)-T[0],-20,8),np.full((n,n),T[1]),np.full((n,n),T[2])],-1); t[...,0]-=5*sm(4,-6,y-413); L=L*(1-w)+t*w      # (the upper lip lies in its own shadow)
for cx in (442,581):
    e=np.hypot((x-cx)/52,(y-288)/34); w=G((e<.92)*sm(28,38,L[...,0]),4); ex=np.clip(L[...,1]-sk[1],0,60); L[...,1]-=w*ex*(1-keep); L[...,0]-=w*np.clip(L[...,0]-sk[0]-1,0,9)*.8
if len(sys.argv)>6:
    cx,cy,r=[float(v) for v in sys.argv[5].split(',')]; B=[float(v) for v in sys.argv[6].split(',')]; rr=np.hypot(x-cx,y-cy)/r; f=sm(.28,.42,rr)*sm(1.06,.94,rr); z=(rr>.4)&(rr<.95); m=np.median(L[z],0); hi=sm(62,78,L[...,0]); w=(f*(1-hi))[...,None]; t=np.stack([B[0]*np.clip(L[...,0]/max(m[0],1),.4,1.9),B[1]+(L[...,1]-m[1])*.3,B[2]+(L[...,2]-m[2])*.3],-1); L=L*(1-w)+t*w; print('LIPS iris',m.round(),'to',B)
o=cv2.cvtColor(L.astype('f4'),cv2.COLOR_LAB2BGR); g=float(__import__('os').environ.get('BROW','1'))      # BROW=.6: her brows as dark as her hair
if g<1:
    b=np.zeros((n,n),'f4'); [cv2.rectangle(b,(int(p*s),int(241*s)),(int(q*s),int(271*s)),1,-1) for p,q in ((392,492),(532,628))]; b=G(b,4); lo=G(o,13); d=np.clip((lo.mean(2)-o.mean(2))/lo.mean(2)*3.2,0,1)*b; o=o*(1-d[...,None]*(1-g*np.array([.86,.95,1.],'f4')))
cv2.imwrite(sys.argv[2],(o*255).clip(0,255).round().astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,96]); print('LIPS skin',sk.round(1),'lips to',T)
