"""A head's own photograph some years on, the same sums as the game's shader: its colour times the exponent of the shared detail, its normal
map's slopes with the detail's added, its hair, brows and beard towards white by the greying function."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *; import json
WHITE=np.array([.24,.21,.178],np.float32)
SS=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
LUMS=json.load(open(A+'work/hairlum.json'))
def grey(age): return float(SS(55,77,age))
def greyed(a0,a1): return 0. if a1<=a0 else (grey(a1)-grey(a0))/max(1e-3,1-grey(a0))
LATE={'west_african':15,'caribbean':15,'east_asian':8,'southeast_asian':8,'south_asian':8}
def load(people,age): a=max(0,age-LATE.get(people,0)-22)/38; return min(1.25*a**1.15,1.9)
def skinyears(people,a0,a1): return 1.9*(1-float(np.exp(-.94*max(0,load(people,a1)-load(people,a0)))))
def shape(years): return min(1,years/38)
def hairmask(n): 
    return np.asarray(Image.open(A+f'ship/{n}.png'),np.float32)/255
def up(a,k): return np.asarray(Image.fromarray(a).resize((k,k),Image.BILINEAR),np.float32)
def whiten(c,m,g,hl):
    if g<=0: return c
    r=np.clip(lum(c)/max(hl,.004),.08,6)[...,None]; w=np.clip(g+(np.clip(np.sqrt(r),0,2)-1)*1.4*g*(1-g),0,1); t=WHITE*np.clip(r**.55,.3,1.3)
    t=np.maximum(t,lum(c)[...,None]*np.array([1.03,1,.93],np.float32)); return c+(t-c)*(w*m[...,None])
DET={s:np.asarray(Image.open(A+f'ship/{s}.png'),np.float32)/255-128/255 for s in 'mf'}; TINT={'m':(.93,1.01,1.06),'f':(.88,1.02,1.10)}
def shipped(sex):
    """The shared map as the game has it: its place in the 1024 layout, the lines' light and dark in the colour they take."""
    from pack import X0,Y0,W,H
    a=np.zeros((1024,1024,3),np.float32); a[Y0:Y0+H,X0:X0+W]=DET[sex]
    return {'c':a[...,:1]*np.array(TINT[sex],np.float32),'s':a[...,1:]}
ENDS={'eye-height2':('decr','incr'),'nose-point':('down','up'),'mouth-angles':('down','up'),'mouth-laugh-lines':('in','out'),'eyebrows-trans':('down','up')}
YR=json.load(open(A+'work/years.json')) if os.path.exists(A+'work/years.json') else {}
def keys(n,years):
    """The shapes a head wears after these years (Core Ageing.Old and Ageing.Face; what the game's own clamp takes off besides is a hair)."""
    a=shape(years); return {k:v*a for k,v in YR.get(n,{'aged':1}).items()}
def bake(n,years,D,kc=1.,ks=1.,out=None):
    p=P[n]; a0=p['age']; a1=a0+years; k=skinyears(p['people'],a0,a1); g=greyed(a0,a1); hm=hairmask(n); h=up(hm[...,0],1024)
    c=lin(tex(n)); c=c*np.exp(k*kc*D['c']*(1-h)[...,None]); c=whiten(c,h,g,LUMS[n])
    t=tex(n,'head_normal')*2-1; q=t.shape[0]; z=np.maximum(t[...,2],.15); s=np.stack([t[...,0]/z,t[...,1]/z],-1); d=np.stack([up((D['s']*(1-h)[...,None])[...,i],q) for i in (0,1)],-1)
    s=s+k*ks*d; l=np.sqrt(1+(s**2).sum(-1)); nn=np.stack([s[...,0]/l,s[...,1]/l,1/l],-1)
    r={'col':srgb(c),'nrm':nn*.5+.5,'k':k,'g':g,'shape':shape(years)}
    f=file(n,'opacity_color')
    if f:
        o=np.asarray(Image.open(f).convert('RGBA'),np.float32)/255; co=lin(o[...,:3]); r['card']=np.concatenate([srgb(whiten(co,np.asarray(Image.fromarray(hm[...,1]).resize(o.shape[1::-1],Image.BILINEAR),np.float32),g,LUMS[n+':cards'])),o[...,3:]],-1)
    if out:
        Image.fromarray((r['col']*255+.5).astype(np.uint8)).save(out+'_col.png'); Image.fromarray((np.clip(r['nrm'],0,1)*255+.5).astype(np.uint8)).save(out+'_nrm.png')
        if 'card' in r: Image.fromarray((r['card']*255+.5).astype(np.uint8)).save(out+'_card.png')
    return r
