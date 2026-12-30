# mod.py <workshop person's folder> <out folder> <recipe json> : the person's own photographed hair dyed (roots grown out) and/or shaved at the sides
import sys,json,os,glob,shutil,numpy as np,cv2
src,out,rec=sys.argv[1],sys.argv[2],json.loads(sys.argv[3]); os.makedirs(out,exist_ok=True)
d=np.load(out+'/h.npz',allow_pickle=True); P,T,UV,mi,mats=d['P'],d['T'],d['UV'],d['mi'],[str(m).split('.')[0] for m in d['mats']]
hm=next(i for i,m in enumerate(mats) if m.endswith('_head')); om=next((i for i,m in enumerate(mats) if m.endswith('_opacity')),None)
lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); srgb=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.clip(c,0,None)**(1/2.4)-.055)
def posmap(m,n):
    A=np.zeros((n,n,3),np.float32); W=np.zeros((n,n),np.float32); k=0
    for t,u in zip(T[mi==m],UV[mi==m]):
        q=np.stack([u[:,0]%1.0001,1-u[:,1]%1.0001],1)*n; x0,y0=np.floor(q.min(0)).astype(int); x1,y1=np.ceil(q.max(0)).astype(int)+1; x0,y0=max(x0,0),max(y0,0); x1,y1=min(x1,n),min(y1,n)
        if x1<=x0 or y1<=y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5); a,b,c=q; D=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(D)<1e-9: continue
        w0=((b[1]-c[1])*(X-c[0])+(c[0]-b[0])*(Y-c[1]))/D; w1=((c[1]-a[1])*(X-c[0])+(a[0]-c[0])*(Y-c[1]))/D; w2=1-w0-w1; k=(w0>-.02)&(w1>-.02)&(w2>-.02)
        v=P[t]; p=w0[...,None]*v[0]+w1[...,None]*v[1]+w2[...,None]*v[2]; A[y0:y1,x0:x1][k]+=p[k]; W[y0:y1,x0:x1][k]+=1
    ok=W>0; A[ok]/=W[ok][:,None]
    if not ok.all():
        _,lab=cv2.distanceTransformWithLabels((~ok).astype(np.uint8),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); ys,xs=np.nonzero(ok); L=np.zeros(lab.max()+1,int); L[lab[ys,xs]]=np.arange(len(ys)); j=L[lab]; A=A[ys[j],xs[j]]
    return A
ss=lambda a,b,x:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1))
def dye(c,A,w,mean):
    if 'dye' not in rec: return c
    n=c.shape[0]; L=lin(c); lum=(L*[.2126,.7152,.0722]).sum(-1); det=np.clip(lum/max(mean,1e-4),.15,3)**rec.get('det',.55)
    tgt=lin(np.array(rec['dye'],float)/255); col=tgt*det[...,None]
    if 'dye2' in rec:                         # the other side in another colour
        s=ss(-12,12,A[...,0]*rec.get('side',1)); col=col*(1-s[...,None])+lin(np.array(rec['dye2'],float)/255)*det[...,None]*s[...,None]
    # (the roots grow out strand by strand: how far each has come is read from the photograph's own light and dark, never from a noise of ours; worn dye keeps part of the hair's own colour, more on the lit strands)
    r=np.linalg.norm(A-np.array(rec.get('crown',[0,95,105])),axis=-1); a,b=rec.get('roots',[45,95]); fine=np.log(np.clip(lum,1e-4,1)); fine=fine-cv2.GaussianBlur(fine.astype(np.float32),(0,0),n/90)
    t=ss(a,b,r+np.clip(fine,-1,1)*rec.get('strand',22))*rec.get('mix',.9); own=L*(rec.get('lift',1.6)); f=rec.get('fade',.3)*np.clip(.6+.8*np.clip(fine,-.5,1),0,1.4)[...,None]; col=col*(1-np.clip(f,0,1))+own*np.clip(f,0,1)
    w=(w*t)[...,None]; return srgb(np.clip(L*(1-w)+col*w,0,1))
hc=glob.glob(f'{src}/{mats[hm]}_color.*')[0]; H=cv2.imread(hc)[...,::-1]/255.; n=H.shape[0]; M=cv2.imread(rec['map'],-1)[...,2].astype(np.float32)/255; M=cv2.resize(M,(n,n)); AH=posmap(hm,n)
yy,xx=np.mgrid[0:n,0:n]/n; face=(((xx-.5)/.24)**2+((1-yy-.55)/.31)**2); top=ss(.95,1.1,face) if rec.get('beard') else ss(.9,1.15,((xx-.5)/.13)**2+((1-yy-.68)/.13)**2); 
LH=lin(H); lh=(LH*[.2126,.7152,.0722]).sum(-1); W=M*top
# (a map drawn soft takes in the skin before an ear and forgets a knot at the nape: where hair is darker than skin, the photograph itself says which is which)
sk=float(np.median(lh[(M<.05)&(face<.5)])); hr=float(np.median(lh[W>.9])); lb=cv2.GaussianBlur(lh.astype(np.float32),(0,0),n/400)
if hr<.55*sk:
    g=1-ss(.38,.72,np.log(np.clip(lb,1e-4,1)/hr)/np.log(sk/hr)); back=ss(70,95,AH[...,1])*ss(-95,-70,AH[...,2]); W=np.maximum(W,back*top)*g
print('skin',round(sk,4),'hair',round(hr,4)); mean=(lh*W).sum()/max(W.sum(),1); print('head hair mean',round(float(mean),4),'span',P[T[mi==hm]].reshape(-1,3).min(0).round(),P[T[mi==hm]].reshape(-1,3).max(0).round())
H2=dye(H,AH,W,mean)
gone=np.zeros(len(T),bool)
if 'shave' in rec:
    k=rec['shave']; sx=k.get('side',0); zt=k.get('top',55.); sl=k.get('slope',.0)      # below this height (mm over the eyes) at the sides and the back: shorn
    side=lambda A:(np.abs(A[...,0]) if sx==0 else A[...,0]*sx)
    m=ss(k.get('x0',30),k.get('x0',30)+10,side(AH))*(1-ss(zt-6,zt+6,AH[...,2]+sl*AH[...,1])); m=np.maximum(m,k.get('back',0)*ss(120,140,AH[...,1])*(1-ss(zt-6,zt+6,AH[...,2])))
    skin=np.median(H[(M<.05)&(face<.6)],0); st=H*0+skin; hair=np.median(H[W>.8],0) if (W>.8).any() else skin*.4
    fine=H-cv2.GaussianBlur(H,(0,0),6); lean=k.get('stub',.42); short=st*(1-lean)+hair*lean+fine*k.get('grain',.55); a=(W*m)[...,None]; H2=np.clip(H2*(1-a)+short*a,0,1)
    if om is not None:
        c=P[T].mean(1); inn=(mi==om)&(side(c)>k.get('x0',30))&((c[:,2]+sl*c[:,1])<zt); gone=inn
cv2.imwrite(f'{out}/{mats[hm]}_color.jpg',(np.clip(H2,0,1)[...,::-1]*255+.5).astype(np.uint8),[1,95])
if om is not None:
    f=glob.glob(f'{src}/{mats[om]}_color.png')[0]; O=cv2.imread(f,-1); c=O[...,2::-1]/255.; al=O[...,3]/255.; AO=posmap(om,O.shape[0]); lo=(lin(c)*[.2126,.7152,.0722]).sum(-1); mo=(lo*al).sum()/max(al.sum(),1)
    print('strips mean',round(float(mo),4)); c2=dye(c,AO,np.ones_like(al),mo); O=O.copy(); O[...,2::-1]=(np.clip(c2,0,1)*255+.5).astype(np.uint8); cv2.imwrite(f'{out}/{mats[om]}_color.png',O)
np.save(out+'/gone.npy',np.nonzero(gone)[0]); print('strips cut',int(gone.sum()),'of',int((mi==om).sum()))
for f in glob.glob(src+'/*'):
    b=os.path.basename(f)
    if ('body' in b or 'normal' in b) and not os.path.exists(f'{out}/{b}'): os.symlink(f,f'{out}/{b}')
