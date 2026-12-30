"""strip.py <head npz> <head picture> <out>: the photographed edge of the old hair is grey against her skin: same light and dark, colour of thin dark hair over her own skin"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np,cv2

im=cv2.imread(sys.argv[2]); h=im.shape[0]; z=np.load(sys.argv[1]); P,T,UV,H=z['P'],z['T'],z['UV'],z['H']; sys.argv=['x']; from fit import pol
e=np.load(WORK+'edge.npz'); a,t=pol(P[T].reshape(-1,3)); s=np.arcsin(np.sin(t)); D=((np.interp(s,e['g'],e['e'])-a)*95).reshape(-1,3); M=np.zeros(im.shape[:2],'f4'); c=P[T].mean(1)
for k in np.where(H&(D.max(1)>-30)&(c[:,2]>-10)&((np.abs(c[:,0])<62)|(c[:,1]<34)))[0]:
    q=UV[k]*[h,-h]+[0,h]; m=np.clip((D[k].mean()+22)/12,0,1); cv2.fillConvexPoly(M,np.round(q*16).astype('i4'),float(m),shift=4,lineType=cv2.LINE_AA)
M=cv2.GaussianBlur(M,(0,0),h/300)
# the old roll was photographed far into her right temple: there the clean left temple's picture stands in, turned round (the photograph is laid out the same on both sides), its tone matched
F_=np.zeros(im.shape[:2],'f4'); own_=np.zeros(im.shape[:2],'f4')
for k in np.where(H&(c[:,0]<-2)&(UV[:,:,1].mean(1)>.53)&(UV[:,:,0].mean(1)<.505))[0]:
    q=np.round((UV[k]*[h,-h]+[0,h])*16).astype('i4'); lobe=c[k][0]<-60 and 50<c[k][1]<110 and -52<c[k][2]<24; cv2.fillConvexPoly(F_,q,1. if lobe else float(np.clip((D[k].mean()+30)/14,0,1)),shift=4)      # (and her ear with its lobe); cv2.fillConvexPoly(own_,q,float((-60<D[k].mean()<-30) and c[k][2]>0),shift=4)
F_=cv2.GaussianBlur(F_,(0,0),h/170)[...,None]; tw=im[:,::-1].astype('f4'); s_=own_>.5; gain=np.median(im[s_],0)/np.median(tw[s_],0) if s_.sum()>200 else np.ones(3); print('right temple from the left: tone',gain.round(2),'on',(F_>.1).mean().round(3)); im=(im*(1-F_)+np.clip(tw*gain,0,255)*F_)
x=(im/255.)**2.2; L=x@[.0722,.7152,.2126]; fh=P[T].mean(1); f=H&(np.abs(fh[:,0])<25)&(fh[:,2]>35)&(fh[:,2]<55)&(fh[:,1]<0); uv=(UV[f].reshape(-1,2)*[h,-h]+[0,h]).astype(int).clip(0,h-1); sk=np.median(x[uv[:,1],uv[:,0]],0); Ls=sk@[.0722,.7152,.2126]
k=np.clip(L/Ls,0,1); hr=np.array([.0125,.012,.0118]); tgt=hr+(sk-hr)*(k**1.0)[...,None]*1.0; tgt=np.where((L>Ls)[...,None],x,tgt); y=x+(tgt-x)*M[...,None]*.85; print('skin',(sk**(1/2.2)*255).round(),'changed',(M>.1).mean().round(3)); cv2.imwrite(OUT:=__import__('os').environ['OUT'],(y.clip(0,1)**(1/2.2)*255).round().astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95])
