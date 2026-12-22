"""Which of a head's texels are hair (0..1), from its own photograph: darker and less red than its own skin, judged by place in the
shared layout (scalp and hair shells by colour; on the face only the brows and, on men, the beard's ground; never the eyes, lips,
nostrils, the mouth's inside, the eyeballs, or what is tied in the hair), and which of its cut-out cards are (all but the lashes).
work/hair_<head>.png (512: red the head's, green the cards'), and sheets of them laid red over the photographs."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *; from detail import ell,seg,xx,yy; from scipy.ndimage import gaussian_filter as G, maximum_filter; from PIL import ImageDraw
BEARD={'cap_DM01s','cap_PM02m','cap_Police_Male_01n','Gardener_Male_01','Male_Adult_04','Male_Adult_05','Police_Male_07','rel_MA15s','rel_MA19k','Medical_Male_03'}
LIGHT={'Female_Adult_01','Female_Adult_04','Business_Male_07','cap_Security_Male_01n','Male_Adult_03'}; HIGH={'Construction_Male_05','Male_Adult_13','Male_Adult_14','Construction_Male_03'}; DARK={'Construction_Male_03','Male_Adult_12','Business_Female_01','cap_DM01s','cap_Police_Male_01n'}; GREYB={'Gardener_Male_01','Male_Adult_05','cap_PM02m'}
OVER={'Construction_Male_06','Construction_Male_05','Male_Adult_13','Male_Adult_04','cap_Police_Male_01n'}   # men with a lock over or behind the ear
END={'cap_DM01s':(590,612),'Male_Adult_04':(580,612),'rel_MA15s':(555,592),'cap_Police_Male_01n':(552,572),'Police_Male_07':(518,572),'rel_MA19k':(518,572)}   # where a beard ends under the chin (y)
SS=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
m1=lambda f:np.maximum(f(1),f(-1)); X=lambda m,x:512+m*(x-512)
inner=ell(512,395,168,150,.10)                                      # the face's bare skin: below the hairline, inside the ears
brow=m1(lambda m:np.maximum(seg(X(m,398),278,X(m,432),251,15,8),seg(X(m,432),251,X(m,492),261,15,8)))
eye=m1(lambda m:ell(X(m,444),291,42,15,.25)); lips=ell(512,419,58,18,.25); nostril=m1(lambda m:ell(X(m,496),362,17,11,.3))
beard=np.clip(ell(512,470,175,150,.15)*SS(370,378,yy),0,1); under=np.clip(np.maximum(beard,ell(512,500,195,130,.12)*SS(440,470,yy)),0,1); stubble=beard*(1-SS(490,515,yy))
earm=[ell(X(m,250),372,42,75,.15) for m in (1,-1)]
def islands(n):
    """The head's pieces in the texture: the face, scalp and neck in one; the eyeballs and the mouth's inside, by where they always lie; the
    other pieces (hair shells, what is tied in it), each a mask."""
    h=np.load(A+f'heads/{n}.npz'); uv=h['huv']; key=np.round(uv.reshape(-1,2)*4096).astype(int); _,ix=np.unique(key,axis=0,return_inverse=True); t=ix.reshape(-1,3); par=np.arange(ix.max()+1)
    def f(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for a,b,c in t: par[f(a)]=f(b); par[f(b)]=f(c)
    r=np.array([f(a) for a in t[:,0]]); main=np.zeros((1024,1024),np.float32); other=np.zeros((1024,1024),np.float32)
    big=None
    for k in np.unique(r):
        u=uv[r==k]; im=Image.new('L',(1024,1024)); d=ImageDraw.Draw(im)
        for q in u: d.polygon([(a*1024,(1-b)*1024) for a,b in q],fill=255,outline=255)
        c=np.array([u[...,0].mean()*1024,(1-u[...,1].mean())*1024]); m=np.asarray(im,np.float32)/255
        if (c[0]<205 and c[1]>625) or (205<c[0]<425 and c[1]>860 and m.sum()<48000 and np.ptp(u[...,0])*1024<235 and lab(tex(n))[...,1][m>0].mean()>14): continue
        if m[372,512]>0 or m[520,512]>0: main=np.maximum(main,m)
        else: other=np.maximum(other,m)
    return main,other*(1-main)
def mask(n):
    raw=tex(n); c=np.stack([G(raw[...,k],1.0) for k in range(3)],-1); L=lab(c); male=P[n]['male']; main,other=islands(n)
    cheek=(ell(420,372,40,28,.1)>.9)|(ell(604,372,40,28,.1)>.9)|(ell(512,235,50,22,.1)>.9)|(ell(512,345,16,30,.1)>.9)
    s=L[cheek]; Ls,As,Bs=np.median(s,0)
    dark=SS(.10,.42,(Ls-L[...,0])/max(Ls,20)); grey=SS(.25,.62,1-L[...,1]/np.maximum(As*np.clip(L[...,0]/Ls,.35,1),2.5))
    if n in DARK and male: dark=SS(.42,.72,(Ls-L[...,0])/max(Ls,20)); grey=grey*dark
    # (a high forehead's own shade is not hair: more is asked of it there)
    top=(1-SS(95,140,abs(xx-512)))*SS(40,70,yy)*(1-SS(250,270,yy)); dark=dark*(1-top)+top*SS(.26,.52,(Ls-L[...,0])/max(Ls,20))*(0 if n in HIGH else 1)
    h=np.maximum(dark*(.35+.65*SS(-.1,.35,1-L[...,1]/max(As,4))),grey*SS(.1,.5,grey+dark*.5))
    if n in LIGHT: h=np.maximum(h,SS(.22,.45,1-L[...,1]/As)); h=G(h,2.0)
    ears=np.zeros_like(xx)
    for e in earm:
        if np.median(L[...,0][e>.9])>.5*Ls: ears=np.maximum(ears,e)            # (an ear the hair hides is hair)
    low=1-SS(545,600,yy)*(1-SS(215,300,abs(xx-512))*(1-SS(600,690,yy)))        # the neck and chest are skin; hair hangs only at its sides
    low=low*(1-SS(470,510,yy)*(1-SS(190,260,abs(xx-512))))
    if male: low=low*(1-SS(500,560,yy))
    if n in DARK: low=low*(1-SS(425,455,yy)*(1-SS(330,400,abs(xx-512))))      # (their neck's own shade is as dark as hair)
    if not male or n in OVER: ears=ears*(1-SS(.60,.78,(Ls-L[...,0])/Ls))              # (a lock over the ear)
    out=h*(1-inner)*(1-ears*.9)*low*main
    if other.any(): out=np.maximum(out,other*np.maximum(h,.0 if n in LIGHT else 0))
    # what is tied in the hair (a band, a scrunchie, a bead) is not hair: far from the hair's own colour
    sure=(out>.8)
    if sure.sum()>2000:
        hs=np.median(L[sure],0); sd=L[...,0][sure].std()+4; ch=np.hypot(L[...,1]-hs[1],L[...,2]-hs[2]); out*=1-G(maximum_filter(SS(22,34,ch),7),2)*(0 if n in LIGHT else 1)
        if n in LIGHT: out*=1-SS(16,8,L[...,0])*(L[...,0]<16)
    loc=G(L[...,0],22); br=SS(.05,.22,(loc-L[...,0])/np.maximum(loc,12))*brow*(1-eye)
    out=np.maximum(out,br*(.5 if n in DARK else .75))                     # (a brow is few hairs over skin)
    if male:
        zone=under*.85*(1-SS(*END.get(n,(488,512)),yy)) if n in BEARD else stubble*(.4 if Ls>38 else 0)
        if n=='cap_Police_Male_01n': zone=zone*np.clip(1-SS(.8,1.2,((xx-512)/82)**4+((yy-468)/88)**4),.1,1)      # (a goatee; the jaw beside it only shaded)
        if n in ('Police_Male_07','rel_MA19k'): b=G(L[...,0],5); zone=zone*(.3+.7*SS(-.03,.10,(b-L[...,0])/np.maximum(b,12)))   # (stubble: the hairs go, not the skin between)
        z=zone*(1-lips)*(1-nostril)*(1-eye); d=SS(*((.3,.6) if n in DARK else (.12,.45)),(Ls-L[...,0])/max(Ls,20))
        if n=='rel_MA15s': d=d*(1-SS(485,505,yy)*(1-SS(.34,.55,(Ls-L[...,0])/Ls)))   # (the shade under his jaw is skin)
        if n in GREYB: d=np.maximum(d,SS(.35,.7,1-L[...,1]/As))
        out=np.maximum(out*(1-(under if n in BEARD else beard)),z*d)
    out=out*{'Business_Male_07':.3,'cap_Security_Male_01n':.7}.get(n,1)     # (white already: what is left to go)
    if n.startswith('cap_'): out=np.where((yy>830)&(xx<700),0,out)
    if n=='Female_Adult_12': out=np.where(((yy>780)&(xx<480))|((yy>520)&(yy<700)),0,out)      # (a pendant and its chain)
    return np.clip(out*(1-lips)*(1-nostril)*(1-eye)*(1-ell(265,955,78,78,.05)),0,1)
def cards(n):
    h=np.load(A+f'heads/{n}.npz')
    if not len(h['ot']) or file(n,'opacity_color') is None: return np.zeros((512,512),np.float32),None
    V=h['V'][h['ot']]; ce=V.mean(1); near=np.minimum(np.linalg.norm(ce-h['eL'],axis=1),np.linalg.norm(ce-h['eR'],axis=1))<.027
    im=Image.new('L',(512,512),255); d=ImageDraw.Draw(im)
    for uv in h['ouv'][near]:
        if np.ptp(uv[:,0])<.2: d.polygon([(a*512,(1-b)*512) for a,b in uv],fill=0,outline=0)
    m=np.asarray(im,np.float32)/255; from scipy.ndimage import minimum_filter; return minimum_filter(m,5),near.sum()
def hairlum(n,m):
    c=lum(lin(tex(n))); w=m>.6; return float(min(np.median(c[w]),2.5*np.percentile(c[w],20))) if w.sum()>500 else .02
if __name__=='__main__':
    import json
    W=230; S=Image.new('RGB',(W*8,(W+12)*7),'white'); d=ImageDraw.Draw(S); lums={}
    for i,n in enumerate(SELECT+[]):
        m=mask(n); g,_=cards(n); r=np.asarray(Image.fromarray((m*255).astype(np.uint8)).resize((512,512),Image.BOX)); Image.fromarray(np.stack([r,(g*255).astype(np.uint8),r*0],-1)).save(A+f'work/hair_{n}.png')
        lums[n]=hairlum(n,m)
        f=file(n,'opacity_color')
        if f:
            o=np.asarray(Image.open(f).convert('RGBA'),np.float32)/255; w=(o[...,3]>.6)&(np.asarray(Image.fromarray(g).resize(o.shape[1::-1]))>.9); lums[n+':cards']=float(np.median(lum(lin(o[...,:3]))[w])) if w.any() else lums[n]
        c=tex(n); o=c*(1-.75*m[...,None])+np.array([1,.05,.05])*.75*m[...,None]
        x,y=W*(i%8),(W+12)*(i//8); S.paste(Image.fromarray((o*255).astype(np.uint8)).resize((W-2,W-2),Image.LANCZOS),(x,y+12)); d.text((x+2,y),n,fill='black')
    S.save(A+'out/masks.jpg',quality=86); json.dump(lums,open(A+'work/hairlum.json','w'),indent=1)
    # the library's own white and grey: the hair of its older men, linear (only what is hair, by its lack of colour)
    for n in ('Male_Adult_03','cap_Security_Male_01n','Business_Male_07','Gardener_Male_01','cap_PM02m'):
        c=lin(tex(n)); L=lab(tex(n)); w=(np.hypot(L[...,1],L[...,2])<11)&(L[...,0]>38)&(yy<620)&(yy>60)&(ell(512,312,150,30,.1)<=0); l=lum(c[w]) if w.any() else np.zeros(1); print(n,'texels',int(w.sum()),'mean',c[w].mean(0).round(3),'lum p10/50/90',np.percentile(l,[10,50,90]).round(3))
