# aged.py <W> <slot> <white 0..1>: <W>g = the head as the game shows it with that share of its hair gone white (AgedFace.shader's rule), for look.sh
import sys,os,cv2,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad/hw/'; W,s,w0=sys.argv[1],sys.argv[2],float(sys.argv[3]); o=S+W+'/out/'; g=S+W+'g/out/'; os.makedirs(g,exist_ok=True); L=np.array([.0722,.7152,.2126])
def white(c,hair,h):
    c=(c/255.)**2.2; l=c@L; n=max(1,c.shape[0]//128); sm=cv2.resize(l,(c.shape[1]//n,c.shape[0]//n),interpolation=cv2.INTER_AREA); about=np.maximum(cv2.resize(sm,(c.shape[1],c.shape[0]),interpolation=cv2.INTER_LINEAR),1e-4)
    d=np.clip(l/about,.3,2.4); tone=np.maximum(np.array([.167,.197,.225])*(np.clip(about/h,.4,3)**.3)[...,None],about[...,None]*np.array([.93,1,1.03])); to=tone*(d**.65)[...,None]; w=np.clip(w0+(np.minimum(np.sqrt(d),1.6)-1)*1.6*w0*(1-w0),0,1)*hair; return (np.clip(c*(1-w[...,None])+to*w[...,None],0,1)**(1/2.2)*255).astype('u1')
a=cv2.imread(o+s+'_hair_color.png',-1); k=a[...,3]>90; h=np.median(((a[...,:3][k]/255.)**2.2)@L); a[...,:3]=white(a[...,:3].astype(float),np.ones(a.shape[:2]),h)
b=cv2.imread(o+s+'_head_color.jpg').astype(float); l=((b/255.)**2.2)@L; sk=np.median(l[325:375,375:430]); m=np.clip((.62-l/sk)/.25,0,1); m[232:300,360:664]*=0; m[300:640,330:694]=0; yy=np.arange(1024); m*=(yy<640)[:,None]
br=np.zeros((1024,1024)); br[238:290,380:644]=1; bm=np.clip((.75-cv2.GaussianBlur(l,(0,0),2)/sk)/.3,0,1)*cv2.GaussianBlur(br,(0,0),6)*.6; m=np.maximum(cv2.GaussianBlur(m,(0,0),1.5),bm)
b=white(b,m,max(h,.004))
for f in os.listdir(o):
    t=g+f; os.path.lexists(t) and os.unlink(t); os.symlink(os.path.realpath(o+f),t)
for f,x in((s+'_hair_color.png',a),(s+'_head_color.jpg',b)): os.unlink(g+f); cv2.imwrite(g+f,x)
