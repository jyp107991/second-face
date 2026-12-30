"""boxtone.py <npy> <png> <px> <mean lum> <skin r,g,b of her forehead> [cord r,g,b]: the box braids' sheet in her own colours: her scalp in the partings, the hair over it, copper wire round the last braid."""
import sys,cv2,numpy as np
x=np.load(sys.argv[1]).astype('f4')[...,[2,1,0,3]]; n=int(sys.argv[3]); lum=float(sys.argv[4]); lin=lambda s:np.where(s<=.04045,s/12.92,((s+.055)/1.055)**2.4); srgb=lambda l:np.where(l<=.0031308,l*12.92,1.055*np.clip(l,1e-6,1)**(1/2.4)-.055)
a=np.clip(cv2.resize(np.clip(x[...,3],0,1),(n,n),interpolation=cv2.INTER_AREA),0,1); c=cv2.resize(x[...,:3],(n,n),interpolation=cv2.INTER_AREA)/np.maximum(a,1e-3)[...,None]; L=c@np.array([.0722,.7152,.2126],'f4'); m=L[a>.9].mean(); hair=np.clip(lum*np.clip(L/m,0,5)[...,None]**1.25*np.array([.90,.97,1.08],'f4'),0,1)
skin=lin(np.array([float(v) for v in sys.argv[5].split(',')][::-1],'f4')/255)*.62; g=skin@np.array([.0722,.7152,.2126],'f4'); skin=skin*.85+g*.15; rng=np.random.default_rng(1); sp=cv2.GaussianBlur(rng.normal(size=(n,n)).astype('f4'),(0,0),1.1); sp=1+.10*sp/sp.std()
mm=300/n; X=np.arange(n)*mm; Y=np.arange(n)*mm; w6=576; T=96; under=np.zeros((n,n),'f4'); base=np.zeros((n,n,3),'f4'); base[...]=lum*.35
px=np.abs((X[:w6]%28.125)-14.0625)[None]*np.ones((2*T,1)); py=((Y[:2*T]%28.125)-14.0625)[:,None]*np.ones((1,w6)); front=(np.arange(2*T)>=T)[:,None]; near=np.clip((13.75-np.maximum(px,np.where(front,-py,np.abs(py))))/1.1,0,1)[...,None]      # shadow of the hair over its scalp, away from the partings
base[:2*T,:w6]=(skin*sp[:2*T,:w6,None])*(1-near)+near*lum*.40; fade=np.clip((11.5-py)/13,0,1)**1.5; under[:2*T,:w6]=np.where(front,fade,1.); under[:,w6:w6+280]=(Y<288)[:,None]*1.
ed=np.clip(a,0,1); al=ed+(1-ed)*under; out=(hair*ed[...,None]+base*((1-ed)*under)[...,None])/np.maximum(al,1e-3)[...,None]
ws=(al>.35).astype('f4'); f=out*ws[...,None]; w=ws.copy()
for s in (2,6,18): b=cv2.GaussianBlur(f,(0,0),s); k=cv2.GaussianBlur(w,(0,0),s); q=(w<.5)&(k>.02); f[q]=(b/np.maximum(k,1e-4)[...,None])[q]; w[q]=1
f[w<.5]=lum
import os
if os.environ.get('DYE'):      # DYE=<r,g,b>,<mm from the scalp>,<mm it fades over>: an old dye, grown out: her own colour at the root, the dye below it, no two strands from the same place
    q=[float(v) for v in os.environ['DYE'].split(',')]; dy=lin(np.array(q[:3][::-1],'f4')/255); cx=np.arange(n-w6); st=q[3]+7*np.interp(cx,np.arange(0,n-w6+40,40),rng.normal(size=len(np.arange(0,n-w6+40,40))))+2.5*cv2.GaussianBlur(rng.normal(size=(1,n-w6)).astype('f4'),(0,0),1.5)[0]*3
    k=np.clip((Y[:,None]-st[None])/q[4],0,1); k=(k*k*(3-2*k))[...,None]; e=f[:,w6:]@np.array([.0722,.7152,.2126],'f4'); e=(e/max(np.median(e[al[:,w6:]>.9]),1e-5)).clip(0,2.4)[...,None]**.6; f[:,w6:]=f[:,w6:]*(1-k)+k*dy*e
# the wire: salvaged copper, wound close, three lengths of it
x0=w6+6*40; xx=((np.arange(40)+.5-20)*mm)[None]; hw=5.2
for y0,y1 in ((26,52),(150,186),(236,250)):
    yy=(np.arange(int(y0/mm),int(y1/mm))*mm)[:,None]; t=((yy+.30*xx+.12*np.sin(yy*.8))/1.55)%1; d=np.abs(t-.5)*2; on=(d<.74)&(np.abs(xx)<hw); r=np.clip(1-(d/.74)**2,0,1)**.5; sh=.35+.65*np.sqrt(np.clip(1-(xx/hw)**2,0,1)); w=int(y0/mm); g=lin(np.array([62,112,178],'f4')/255)*.55; v=(.28+.72*r)*sh*(1+.18*np.sin(yy*2.1+3))
    f[w:w+len(yy),x0:x0+40]=np.where(on[...,None],g*v[...,None],f[w:w+len(yy),x0:x0+40]*.8); al[w:w+len(yy),x0:x0+40]=np.maximum(al[w:w+len(yy),x0:x0+40],on)
# the cord: worn cotton, wound six times
cord=lin(np.array([float(v) for v in (sys.argv[6] if len(sys.argv)>6 else '126,74,52').split(',')][::-1],'f4')/255); r0,r1,c0,c1=n-60,n-4,16,264; yy=(np.arange(r1-r0)/(r1-r0)*6)[:,None]; xx=np.arange(c1-c0)[None]; t=np.abs((yy+.10*np.sin(xx/37))%1-.5)*2; tw=.5+.5*np.sin(xx*.9+np.floor(yy)*2.1+t*3); f[r0:r1,c0:c1]=cord*((.30+.70*np.clip(1-t**2.2,0,1))*(.72+.28*tw))[...,None]*sp[r0:r1,c0:c1,None]; al[r0:r1,c0:c1]=1
cv2.imwrite(sys.argv[2],np.dstack([srgb(np.clip(f,0,1))*255,al*255]).round().clip(0,255).astype('u1')); print('hair mean',m.round(4),'covered by strands in the boxes',(a[:192,:w6]>.9).mean().round(2))
