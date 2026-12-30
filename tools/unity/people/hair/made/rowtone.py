"""rowtone.py <npy> <png> <px> <mean lum> <skin r,g,b of her forehead> [cord r,g,b]: the rows' sheet in her own colours. The parting is her scalp (her skin, paler and duller than her face), the hair over it."""
import sys,cv2,numpy as np
x=np.load(sys.argv[1]).astype('f4')[...,[2,1,0,3]]; n=int(sys.argv[3]); lum=float(sys.argv[4]); lin=lambda s:np.where(s<=.04045,s/12.92,((s+.055)/1.055)**2.4); srgb=lambda l:np.where(l<=.0031308,l*12.92,1.055*np.clip(l,1e-6,1)**(1/2.4)-.055)
a=np.clip(cv2.resize(np.clip(x[...,3],0,1),(n,n),interpolation=cv2.INTER_AREA),0,1); c=cv2.resize(x[...,:3],(n,n),interpolation=cv2.INTER_AREA)/np.maximum(a,1e-3)[...,None]; L=c@np.array([.0722,.7152,.2126],'f4'); m=L[a>.9].mean(); hair=np.clip(lum*np.clip(L/m,0,5)[...,None]**1.25*np.array([.90,.97,1.08],'f4'),0,1)
skin=lin(np.array([float(v) for v in sys.argv[5].split(',')][::-1],'f4')/255)*.62; g=skin@np.array([.0722,.7152,.2126],'f4'); skin=skin*.85+g*.15; rng=np.random.default_rng(1); sp=cv2.GaussianBlur(rng.normal(size=(n,n)).astype('f4'),(0,0),1.1); sp=1+.10*sp/sp.std()
mm=300/n; X=np.arange(n)*mm; Y=np.arange(n)*mm-2.4; w6=576; under=np.zeros((n,n),'f4'); base=np.zeros((n,n,3),'f4'); col=np.zeros((n,n),'f4')
xc=((X%28.125)-28.125/2); near=np.clip((12.4-.9-np.abs(xc))/1.6,0,1)[None]*np.ones((n,1),'f4')                         # shadow of the hair over its scalp, away from the parting
under[:,:w6]=(np.clip((Y-3)/11,0,1)[:,None]*np.ones((1,w6)))**1.2; base[...]=(skin*sp[...,None])*(1-near[...,None])+near[...,None]*lum*.40
under[:,w6:w6+160]=(Y<288)[:,None]*1.; bx=((X[w6:w6+160]-X[w6])%11.71875)-11.71875/2; base[:,w6:w6+160]=lum*.35
ed=np.clip(a,0,1)*np.where(np.arange(n)<w6,np.clip((Y[:,None]+2.6)/2,0,1),1); al=ed+(1-ed)*under; out=(hair*ed[...,None]+base*((1-ed)*under)[...,None])/np.maximum(al,1e-3)[...,None]
ws=(al>.35).astype('f4'); f=out*ws[...,None]; w=ws.copy()
for s in (2,6,18): b=cv2.GaussianBlur(f,(0,0),s); k=cv2.GaussianBlur(w,(0,0),s); q=(w<.5)&(k>.02); f[q]=(b/np.maximum(k,1e-4)[...,None])[q]; w[q]=1
f[w<.5]=lum
# the cord: worn cotton, wound six times
cord=lin(np.array([float(v) for v in (sys.argv[6] if len(sys.argv)>6 else '126,74,52').split(',')][::-1],'f4')/255); r0,r1,c0,c1=n-60,n-4,772,1020; yy=(np.arange(r1-r0)/(r1-r0)*6)[:,None]; xx=np.arange(c1-c0)[None]; t=np.abs((yy+.10*np.sin(xx/37))%1-.5)*2; tw=.5+.5*np.sin(xx*.9+np.floor(yy)*2.1+t*3); f[r0:r1,c0:c1]=cord*((.30+.70*np.clip(1-t**2.2,0,1))*(.72+.28*tw))[...,None]*sp[r0:r1,c0:c1,None]; al[r0:r1,c0:c1]=1
cv2.imwrite(sys.argv[2],np.dstack([srgb(np.clip(f,0,1))*255,al*255]).round().clip(0,255).astype('u1')); print('hair mean',m.round(4),'covered by strands in the rows',(a[20:,:w6]>.9).mean().round(2))
