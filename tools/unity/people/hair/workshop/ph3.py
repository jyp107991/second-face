import cv2,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad/'; Y,X=np.mgrid[:1024,:1024].astype(np.float32); D=np.abs(X-512); sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); rd=lambda f:cv2.resize(cv2.imread(f),(1024,1024),interpolation=cv2.INTER_AREA).astype(np.float32)
lab=lambda a:cv2.cvtColor(np.clip(a,0,255).astype(np.float32)/255,cv2.COLOR_BGR2LAB); bgr=lambda l:np.clip(cv2.cvtColor(l.astype(np.float32),cv2.COLOR_LAB2BGR)*255+.5,0,255); mouth=np.hypot((X-512)/62,(Y-409)/24)
def cheek(l): return np.median(np.r_[l[325:375,375:430].reshape(-1,3),l[325:375,594:649].reshape(-1,3)],0)
def tone(a,T): l=lab(a); c=cheek(l); s=sm(26,44,l[...,0])*(1-sm(4,10,cv2.GaussianBlur(l[...,1],(0,0),1.5)-c[1])*sm(1.15,.8,mouth)); o=bgr(l+(np.array(T)-c)*s[...,None]); print('cheek',c.round(),'->',cheek(lab(o)).round()); return o
def join(a,f,m,q=34):      # f where m is 1, its light and tone brought to a's wherever both show skin
    a,f=lab(a),lab(f); w=((a[...,0]>50)&(f[...,0]>50)&(np.abs(a[...,0]-f[...,0])<22)&(m>.02)&(mouth>1.2)&(np.abs(m-.5)<.5)).astype(np.float32); w=cv2.dilate(w,np.ones((9,9)))*((a[...,0]>50)&(f[...,0]>50)&(np.abs(a[...,0]-f[...,0])<22)); G=lambda i:cv2.GaussianBlur(i,(0,0),q); n=G(w)+1e-4; d=np.dstack([G((a[...,i]-f[...,i])*w)/n for i in range(3)]); d*=sm(.0005,.02,n)[...,None]
    return bgr(a*(1-m[...,None])+(f+d*sm(30,48,f[...,0])[...,None])*m[...,None])
a=rd('WS/src_was.jpg'); f=rd(S+'pf/rblib/Female_Adult_11/f011_head_color.jpg'); edge=218+sm(112,135,D)*110+sm(135,175,D)*150; edge=np.where(X<480,np.maximum(edge,np.interp(X,[330,395,412,440,480],[330,266,251,241,232])),edge); m=sm(12,-10,Y-edge); cv2.imwrite('WS/src.jpg',tone(join(a,f,m),[72,12,18]).astype(np.uint8),[1,97])
A=cv2.imread('WS/mask_was.png',-1); B=cv2.imread(S+'n4/unity/Assets/SecondFace/Game/Resources/Ageing/Female_Adult_11.png',-1); k=cv2.resize(m,(A.shape[1],A.shape[0]),interpolation=cv2.INTER_AREA)[...,None]; cv2.imwrite('WS/mask.png',np.clip(A*(1-k)+cv2.resize(B,(A.shape[1],A.shape[0]))*k,0,255).astype(np.uint8))
top_=rd('WT/only201.jpg'); e=rd('WT/only003.jpg'); low=top_; g=np.roll(e[:,::-1],1,1); h=sm(524,492,X); e=join(e,g,h)      # her right eye and brow from the side no fringe fell over
m=sm(222,238,Y+8*sm(60,110,D)-6)*sm(150,122,D)*sm(470,445,Y); cv2.imwrite('WT/src.jpg',tone(join(low,e,m),[64,17,24]).astype(np.uint8),[1,97])
# lids without their colour, ear lobes from the photograph
b=rd('WT/src.jpg'); l=lab(b); c=cheek(l); z=np.maximum(sm(1.1,.75,np.hypot((X-438)/50,(Y-272)/24)),sm(1.1,.75,np.hypot((X-586)/50,(Y-272)/24)))*sm(24,40,l[...,0]); l[...,1]+=(c[1]*.98-l[...,1])*z; l[...,2]+=(c[2]*.9-l[...,2])*z; l[...,0]+=(np.minimum(l[...,0],c[0]-3)-l[...,0])*z; b=bgr(l)
f=rd(S+'pf/rblib/Female_Adult_11/f011_head_color.jpg'); m=sm(168,186,D)*sm(330,345,Y)*sm(470,452,Y); b=join(b,f,m,20); cv2.imwrite('WT/src.jpg',np.clip(b,0,255).astype(np.uint8),[1,97])
