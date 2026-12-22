"""The old print's picture, as the game makes it (Game OldPrint): the towers far out of focus behind, the head some years on before them."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rend import *
S=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); mix=lambda a,b,t:a+(b-a)*t[...,None]
# middle, half width, top, nearness (0 far .. 1 near)
TOWERS=[(.05,.045,.60,0),(.155,.028,.74,0),(.30,.04,.52,0),(.40,.026,.68,0),(.61,.035,.60,0),(.70,.024,.80,0),(.80,.04,.56,0),(.965,.03,.70,0),(.225,.052,.90,.5),(.885,.05,.94,.5),(.075,.072,1.4,1),(.505,.06,1.4,.35)]
def towers(w=160,h=120):
    u,v=np.meshgrid((np.arange(w)+.5)/w,(np.arange(h)+.5)/h); c=mix(np.array([.83,.76,.655]),np.array([.545,.60,.655]),S(.25,1.,v)); haze=np.array([.80,.735,.635])
    for x,b,top,near in TOWERS:
        e=.010+.008*near; a=S(-e,e,b-np.abs(u-x))*S(-.012,.012,top-v); dark=S(-.12,.12,(u-x)/b-.1)
        t=mix(np.array([.70,.64,.55]),np.array([.36,.375,.40]),dark)*(1+.10*np.sin(v*(120+40*near)+x*9)*(.35+.65*near))[...,None]
        t=t+(haze-t)*((.62-.42*near)*(1-.35*v))[...,None]; c=mix(c,t,a)
    g=np.exp(-(((u-.735)/.055)**2+((v-.83)/.07)**2)); post=S(-.006,.006,.008-np.abs(u-.735))*S(0,.02,.80-v); c=mix(c,np.array([.17,.165,.16])*np.ones(3),post*.85); c=np.clip(c+g[...,None]*np.array([.45,.36,.20]),0,1); return c[::-1]
if __name__=='__main__':
    ids=sys.argv[2].split(','); ims=[]; b=np.asarray(Image.fromarray((towers()*255).astype(np.uint8)).resize((480,360),Image.BILINEAR),np.float32)/255
    for n in ids:
        r,ks=aged(n,19); k=draw(n,r,ks,yaw=14,W=480,H=360,lens=1.75,target=(0,0,-.03)); m=np.abs(k.astype(int)-k[0,0]).sum(-1)>4; from scipy.ndimage import gaussian_filter as G, binary_fill_holes as B
        m=G(B(m).astype(np.float32),.7)[...,None]; ims.append((b*255*(1-m)+k*m).astype(np.uint8))
    rows=[np.concatenate(ims[i:i+3],1) for i in range(0,len(ims),3)]; Image.fromarray(np.concatenate(rows,0)).save(A+'out/'+sys.argv[1],quality=90)
