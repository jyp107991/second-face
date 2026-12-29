"""shade.py <head picture of the library> <hair map> <out> <skin lightness wanted, or -> <hair: 1, or how much light it keeps> [hair cards in] [hair cards out]
a small shift of a person's colouring, on their own photograph. The WHOLE photograph is darkened together (as melanin does: blue most, red least), never the skin alone: darkening only the skin
left a pale line where the hair starts and pale brows, which reads as a wig (2026-12-29). Hair is dyed darker or lighter through the soft map of where it is; at the roots the change runs out as slowly as the hair does."""
import sys,numpy as np,cv2
f,hm,out,want,hk=sys.argv[1:6]; hk=float(hk); C=cv2.imread(f).astype(np.float32)/255; N=C.shape[0]; lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); srgb=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.clip(c,1e-6,None)**(1/2.4)-.055)
patch=lambda a:np.concatenate([a[int(.30*N):int(.36*N),int(x*N):int((x+.05)*N)].reshape(-1,3) for x in (.38,.57)])
L=lambda a:float(np.median(cv2.cvtColor(np.clip(patch(a),0,1).astype(np.float32)[None],cv2.COLOR_BGR2LAB)[0,:,0])); G=np.ones(3,np.float32); was=L(C); X=lin(C)
if want!='-':
    lo,hi=.1,3.
    for _ in range(24):
        t=(lo*hi)**.5; g=np.array([t**1.18,t,t**.80],np.float32); lo,hi=(t,hi) if L(srgb(np.clip(X*g,0,1)))<float(want) else (lo,t)
    G=g
r=cv2.imread(hm)[...,2].astype(np.float32)/255; r=np.maximum(r,np.clip(cv2.GaussianBlur(r,(0,0),r.shape[0]/90)*1.5-.35,0,1)); w=cv2.GaussianBlur(cv2.resize(r,(N,N),interpolation=cv2.INTER_CUBIC),(0,0),N/256).clip(0,1)
keep=np.zeros((N,N),np.float32); keep[int(.6*N):,:int(.36*N)]=1; keep=cv2.GaussianBlur(keep,(0,0),N/300)[...,None]      # (eyes, teeth and tongue lie in this corner of every head's sheet)
Y=X*G*(1+(hk-1)*w[...,None]); o=np.clip(srgb(np.clip(X*keep+Y*(1-keep),0,1)),0,1); cv2.imwrite(out,(o*255+.5).astype(np.uint8),[1,95])
if len(sys.argv)>7:      # the loose strands on their own sheet: all hair
    c=cv2.imread(sys.argv[6],-1); q=c[...,:3].astype(np.float32)/255; c[...,:3]=(np.clip(srgb(np.clip(lin(q)*G*hk,0,1)),0,1)*255+.5).astype(np.uint8); cv2.imwrite(sys.argv[7],c)
print('SHADE',out.split('/')[-2],'skin %.0f -> %.0f, hair x%.2f'%(was,L(o),hk))
