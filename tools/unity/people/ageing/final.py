"""The two shared maps of the years (one for each sex): Rocketbox's own older face's detail less the young's mean, kept to bare skin and
within bounds. work/final_<sex>.npz: c log colour (1024), s slopes (512). Looked at in out/final.jpg."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *; from detail import hp,slopes,ell,seg,xx,yy; from scipy.ndimage import gaussian_filter as G
SS=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
m1=lambda f:np.maximum(f(1),f(-1)); X=lambda m,x:512+m*(x-512)
def skin(sex):
    face=np.maximum(ell(512,392,186 if sex=='m' else 150,172,.16),ell(512,262,130,72,.2)*(sex=='m'))*(1-SS(520,575,yy))
    no=m1(lambda m:ell(X(m,444),290,37,15,.35)); no=np.maximum(no,m1(lambda m:np.maximum(seg(X(m,398),278,X(m,432),251,14,7),seg(X(m,432),251,X(m,492),261,14,7))))
    if sex=='f': no=np.maximum(no,m1(lambda m:ell(X(m,444),280,46,20,.3)))          # (her painted lids are hers)
    no=np.maximum(no,m1(lambda m:ell(X(m,496),363,20,12,.4))); no=np.maximum(no,ell(512,419,64,22,.3))
    return G(np.clip(face*(1-no),0,1),2.5)
def bound(a,m): return m*np.tanh(a/m)
def one(d,Y,sex):
    m=skin(sex); c=hp(d)-Y['c']; g=c.mean(-1,keepdims=True)
    g=g-G(g[...,0],12)[...,None]*.35                                     # (the broadest of the shading is the light it was photographed in)
    c=g+.5*(c-c.mean(-1,keepdims=True))
    beard=(ell(512,470,185,150,.15)*SS(375,410,yy))[...,None] if P[d]['male'] else 0
    fine=G(c.mean(-1),1.6)[...,None]; c=c*(1-beard)+beard*(fine*.8+0*c)  # (an unshaven chin's stubble is his own: only its folds are taken)
    if d=='Business_Female_02': m=m*SS(236,262,yy)                      # (her hair falls over her forehead)
    c=bound(c,.38)*m[...,None]; s=bound(slopes(d)-Y['n'],.35)*m[::2,::2,None]
    return c.astype(np.float32),s.astype(np.float32)
if __name__=='__main__':
    Ym,Yf=np.load(A+'work/young_m.npz'),np.load(A+'work/young_f.npz')
    cm,sm=one('Business_Male_07',Ym,'m'); np.savez_compressed(A+'work/final_m.npz',c=cm.astype(np.float16),s=sm.astype(np.float16))
    cf,sf=one('Business_Female_02',Yf,'f'); np.savez_compressed(A+'work/final_f.npz',c=cf.astype(np.float16),s=sf.astype(np.float16))
    c2,s2=one('Business_Male_07',Ym,'f'); np.savez_compressed(A+'work/lines_f.npz',c=c2.astype(np.float16),s=s2.astype(np.float16))
    ims=[]
    for c,s in ((cm,sm),(cf,sf),(c2,s2)):
        print('rms',float(np.sqrt((c.mean(-1)[skin('m')>.5]**2).mean())),float(np.sqrt((s**2).mean())))
        a=np.clip(.5+c*1.3,0,1)[190:620,290:734]; b=np.clip(.5+np.concatenate([s,s[...,:1]*0],-1)*1.6,0,1)[95:310,145:367].repeat(2,0).repeat(2,1); ims.append(np.concatenate([a,b],0))
    Image.fromarray((np.concatenate(ims,1)*255).astype(np.uint8)).save(A+'out/final.jpg',quality=90)
