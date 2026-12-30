"""unpaint.py <head in> <head out> [share off the eyes .5] [share off the lips .4]: takes make-up off a photographed face: the dark ring and shadow round the eyes goes towards the skin beside it, the lips towards
their own skin's red, and both keep their photographed detail. The 1024 layout of the library's women; what lies inside the eye's hole, the lashes' line itself, brows and nostrils stay. own_F8: .5 .4"""
import sys
import numpy as np, cv2
p,o=sys.argv[1:3]; eye,lip=[float(v) for v in (sys.argv[3:5]+['.5','.4'][len(sys.argv[3:5]):])]; a=cv2.imread(p); n=a.shape[0]; assert n==1024; L=cv2.cvtColor(a.astype('f4')/255,cv2.COLOR_BGR2LAB); G=lambda v,s:cv2.GaussianBlur(v.astype('f4'),(0,0),s); sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); yy,xx=np.mgrid[0:n,0:n].astype('f4')
B=L.copy()
# the eyes: the hole is dark red and flat; the paint is what is darker than the skin farther off, within some 26 texels of it
for x0,x1 in ((385,500),(525,640)):
    box=np.zeros((n,n),bool); box[262:325,x0:x1]=1; red=(L[...,1]>18)&(L[...,0]<50)&(L[...,0]>14)&box; red=cv2.morphologyEx(red.astype('u1'),cv2.MORPH_OPEN,np.ones((5,5))); k,l,st,c=cv2.connectedComponentsWithStats(red); hole=(l==1+np.argmax(st[1:,4])).astype('u1'); h_=cv2.convexHull(cv2.findNonZero(hole)); hole=cv2.fillConvexPoly(np.zeros((n,n),'u1'),h_,1); hole=cv2.dilate(hole,np.ones((3,3)))
    d=cv2.distanceTransform(1-hole,cv2.DIST_L2,5); q=((d>27)&(d<44)&(yy>c[1+np.argmax(st[1:,4])][1]-4)).astype('f4'); s=np.array([np.median(L[...,i][q>0]) for i in range(3)]); w=sm(0,3,d)*(1-sm(17,27,d))*sm(3,16,s[0]-G(L[...,0],1.2))*eye; w*=1-.5*(1-sm(1,4,d))      # (the lashes' own line keeps half)
    soft=G(L[...,0]*(d>1),3)/np.maximum(G((d>1).astype('f4'),3),1e-3); up=(s[0]-soft)*w; B[...,0]+=up; B[...,1]+=(s[1]-L[...,1])*w; B[...,2]+=(s[2]-L[...,2])*w; print('UNPAINT eye',x0,'skin',s.round(1),'ring lightened by',up[w>.1].mean().round(1))
# the lips: redder than the cheek
c=np.median(L[325:375,375:430].reshape(-1,3),0); m=np.zeros((n,n),'f4'); m[380:470,430:595]=1; r=G(L[...,1],1.5)-c[1]; w=sm(4,10,r)*G(m,4)*lip; r2=np.median(L[...,:][(w>lip*.8)],0); B[...,1]+=(c[1]+5-r2[1])*w*.9; B[...,2]+=(c[2]-5-r2[2])*w*.6; B[...,0]+=(min(r2[0]-2,c[0]-9)-r2[0])*w*.3
y=L[...,0]-G(L[...,0],2.2); B[...,0]+=y*w*.5; print('UNPAINT lips',r2.round(1),'cheek',c.round(1))      # (and their own fine lines a little plainer)
cv2.imwrite(o,(cv2.cvtColor(B,cv2.COLOR_LAB2BGR)*255).round().clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95])
