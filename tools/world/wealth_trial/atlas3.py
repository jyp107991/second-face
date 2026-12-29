# third sheet: what the rich build, what is left of our own time, what people nailed together (8 x 8 pieces of 256 px)
import os,json,numpy as np
HERE=os.path.dirname(os.path.abspath(__file__))+'/../'
src=open(HERE+'building_trial/atlas.py').read(); exec(src[:src.index('# 0 concrete housing')].replace("default_rng(5)","default_rng(23)"))
s2=open(HERE+'shape_trial/atlas2.py').read(); i=s2.index("yy,xx=np.mgrid"); j=s2.index("WM=(1,.66,.34)"); from PIL import ImageDraw as ID
exec(s2[i:j].replace("O=os.environ","O_=os.environ")); one=np.ones((N,N),np.float32)
W1=(1.,.87,.70)
def interior(k=1.):
    a=room(W1,.75*k); a+= (np.exp(-((yy-.12)/.035)**2)*.9*k)[...,None]*rgb(1,.85,.62); f=(yy>.60)&(np.sin(xx*19+R.uniform(0,6))>.1); a[f]*=.35; b=(xx>.62)&(xx<.80)&(yy>.2)&(yy<.62); a[b]*=.55; return a.astype(np.float32)
# --- wealth: large clear panes, white stone-like skin, bronze, timber
def gl(lit=False,n=2,sp=.965,top=(.40,.50,.55),bot=(.56,.64,.66)):
    c=C(sky(top,bot),.05,.88)
    if lit: mix(c,one,(.10,.09,.08),r=.10,mt=.35,e=interior())
    for q in range(n): mix(c,(abs(xx-q/n)<.006).astype(np.float32),(.16,.17,.18),.03,.4,.6,(0,0,0))
    mix(c,(yy>sp).astype(np.float32),(.22,.23,.24),.02,.35,.6,(0,0,0)); return c
put('f_gl',gl()); put('f_gll',gl(True)); put('f_lob',gl(True,3)); put('f_glb',gl(False,2,.965,(.22,.30,.32),(.34,.42,.43)))
def wh(): c=C(flat((.86,.85,.82),.05,40),.32,.0); mix(c,(abs(yy-.5)<.004).astype(np.float32),(.55,.55,.53),-.02); mix(c,(abs(xx-.5)<.003).astype(np.float32),(.6,.6,.58),-.02); return c
put('f_whc',wh())
def brz(l=False):
    c=gl(l)
    for q in range(5): mix(c,(abs(xx-(q+.5)/5)<.030).astype(np.float32),(.42,.29,.17),.22,.28,.85,(0,0,0))
    return c
put('f_brz',brz()); put('f_brzl',brz(True))
c=C(PLK*rgb(1.55,1.10,.72),.55); [mix(c,(abs(xx-q/12)<.010).astype(np.float32),(.10,.06,.04),-.12) for q in range(13)]; put('f_tsf',c)
c=C(flat((.74,.70,.63),.14,30),.55); [mix(c,(abs(yy-q)<.005).astype(np.float32),(.45,.42,.38),-.03) for q in(.0,.33,.66)]; mix(c,(abs(xx-.5)<.004).astype(np.float32),(.45,.42,.38),-.03); put('f_stn',c)
c=C(flat((.03,.05,.10),.2),.12,.6); [mix(c,(abs(xx-q/6)<.004).astype(np.float32),(.12,.15,.2),0,.3,.6) for q in range(7)]; [mix(c,(abs(yy-q/6)<.004).astype(np.float32),(.12,.15,.2),0,.3,.6) for q in range(7)]; put('f_pvg',c)
c=C(flat((.66,.63,.58),.16,18),.6); [mix(c,(abs(yy-q/4)<.006).astype(np.float32),(.40,.38,.35),-.02) for q in range(5)]; [mix(c,((abs(xx-(q+.5*(r%2))/3)<.006)&(yy>r/4)&(yy<(r+1)/4)).astype(np.float32),(.40,.38,.35),-.02) for r in range(4) for q in range(4)]; put('f_pave',c)
# --- our own time: panels, thin brick, siding, aluminium windows, shop glass; and what the years did to them
def wear(c,k):
    if k: c.dirt(.12+.14*k); c.streak(0,1,.0,.10+.10*k); c.a*=(1-(.10+.10*k)*np.clip((yy-.75)*4,0,1)*noise(6))[...,None]
    return c
def pan(k=1,base=(.80,.79,.76)):
    c=C(flat(base,.08,30),.75); [mix(c,(abs(yy-q)<.006).astype(np.float32),(.32,.31,.30),-.05) for q in(.5,)]; [mix(c,(abs(xx-q)<.005).astype(np.float32),(.32,.31,.30),-.05) for q in(.0,.5)]; mix(c,(yy>.985).astype(np.float32),(.30,.29,.28),-.05); return wear(c,k)
AL=(.52,.53,.53)
def al(c,x0,y0,x1,y1,l=None,nx=2,**k): c.win(x0,y0,x1,y1,nx,1,l,fr=AL,deep=.14,t=.011,tone=(.10,.13,.15),**k); return c
put('f_pn',pan()); put('f_pnw',al(pan(),.18,.20,.82,.72)); put('f_pnl',al(pan(),.18,.20,.82,.72,WARM))
def ply(c,x0,y0,x1,y1,t=1.): 
    m=mask(lambda d,s:d.polygon([(x0*s,y0*s),(x1*s,(y0+.015)*s),((x1-.01)*s,y1*s),((x0+.01)*s,(y1-.015)*s)],fill=255)); g=.85+.3*np.sin(yy*60+4*noise(10))*.35; mix(c,m,(rgb(.52,.40,.26)*g[...,None]*t).astype(np.float32),.03,.9,0,(0,0,0)); return c
c=al(pan(2),.18,.20,.82,.72); ply(c,.16,.22,.80,.70,.8); c.streak(.2,.8,.7,.5); put('f_pnb',c)
def sheath(c,k,seed):
    g=(rgb(.44,.38,.28)*(.75+.5*noise(5))[...,None]).astype(np.float32); g[(yy*4%1)<.025]*=.45; g[(xx*2.7%1)<.02]*=.6
    for (x0,y0) in ([(0,.5),(.5,.5)] if seed==1 else [(.5,0),(0,.5)]): mix(c,((xx>x0+.004)&(xx<x0+.496)&(yy>y0+.004)&(yy<y0+.49)).astype(np.float32),g,-.12,1,0)
    return c
c=sheath(al(pan(2),.18,.20,.82,.72),.56,1); c.rect(.19,.21,.50,.71,(.02,.02,.02),-.3,1); put('f_pnm',c); put('f_pnn',sheath(pan(2),.52,2))
c=pan(2); c.rect(.10,.12,.90,.99,(.015,.013,.012),-.35,1); c.a*=(1-.8*np.clip(1.25-abs(xx-.5)*2.2,0,1)*np.clip(1-yy*1.1,0,1))[...,None]; put('f_pnh',c)
def lap(l=False,w=True):
    c=C(flat((.78,.77,.73),.12,22),.85); t=(yy*14)%1; c.a*=(.78+.26*t)[...,None]; c.h=c.h+(t*.05).astype(np.float32); wear(c,1); return al(c,.30,.20,.70,.72,WARM if l else None,1) if w else c
put('f_lap',lap()); put('f_lapl',lap(True)); put('f_lapb',lap(w=False))
def br(l=None,w=True):
    c=C(BRI*rgb(1.25,1.0,.92),.9); wear(c,1); return al(c,.14,.18,.86,.74,l,3) if w else c
put('f_brw',br()); put('f_brl',br(WARM)); put('f_brb',br(w=False))
def gd(l=None): c=pan(); c.win(.10,.10,.90,.97,2,1,l,fr=AL,deep=.16,sill=False,t=.012,blind=.5,tone=(.10,.13,.15)); return c
put('f_gd',gd()); put('f_gdl',gd(WARM))
def sf(k,l=None,sg=(.30,.31,.32)):
    c=C(flat((.44,.43,.41),.2),.8); c.rect(0,.06,1,.24,flat(sg,.25),.10,.7,.1); c.win(.03,.28,.64,.90,2,1,l,fr=AL,deep=.2,sill=False,blind=.0,tone=(.10,.12,.13)); c.win(.70,.34,.95,1.,1,1,l,fr=AL,deep=.2,sill=False,blind=0,tone=(.08,.10,.11)); c.rect(.03,.90,.64,1,(.33,.32,.30),0,.8); wear(c,k); return c
put('f_sf',sf(1)); put('f_sfl',sf(1,W1)); c=sf(2); ply(c,.02,.27,.36,.91); ply(c,.35,.30,.66,.88,.75); put('f_sfb',c)
c=sf(2); c.rect(.03,.26,.97,1,MET*.95,-.04,.5,.5); [c.rect(.03,.26+q*.034,.97,.268+q*.034,(.16,.16,.16),-.08,.7,.4) for q in range(22)]; c.rect(.25,.5,.8,.75,(.42,.30,.24),-.04,.8); c.streak(0,1,.3,.5); put('f_sfs',c)
def cw(k,l=None):
    c=C(sky((.24,.33,.37),(.36,.44,.47)),.12,.75); 
    if l: mix(c,one,(.10,.09,.08),r=.3,mt=.1,e=interior(.8))
    mix(c,(yy>.74).astype(np.float32),(.24,.28,.30),.0,.35,.4,(0,0,0)); [mix(c,(abs(xx-q/2)<.014).astype(np.float32),AL,.07,.45,.6,(0,0,0)) for q in(0,1,2)]; mix(c,(abs(yy-.74)<.012).astype(np.float32),AL,.07,.45,.6,(0,0,0)); wear(c,k); return c
put('f_cw',cw(1)); put('f_cwl',cw(1,1)); c=cw(2); c.rect(.02,.02,.49,.72,(.02,.02,.02),-.3,1); put('f_cwh',c); c=cw(2); ply(c,.51,.02,.99,.72); put('f_cwb',c)
c=C(CON*1.15,.92); wear(c,2); put('f_cnc',c); c=C(CON*1.15,.92); c.rect(0,.20,1,.72,(.02,.02,.02),-.4,1); c.streak(0,1,.72,.4); put('f_gar',c)
c=C(flat((.27,.265,.26),.35,9),.95); c.a*=(1-.22*np.clip(noise(18)*2-.8,0,1))[...,None]; mix(c,(abs(xx-.5+.02*np.sin(yy*30))<.012).astype(np.float32),(.17,.165,.16),.03); put('f_tar',c)
# --- nailed together: boards that still carry the paint of the houses they came from
OLD=[(.50,.46,.40),(.44,.38,.31),(.56,.52,.46),(.38,.31,.24),(.66,.65,.58),(.42,.50,.46),(.60,.38,.28),(.62,.54,.34),(.36,.44,.52)]
def boards(vert=True,nb=13,paint=.32,seed=0):
    r=np.random.default_rng(seed); c=C(PLK*0+.5,.95); u=xx if vert else yy; v=yy if vert else xx; e=np.sort(np.concatenate([[0,1],(np.arange(1,nb)+r.uniform(-.28,.28,nb-1))/nb])); P=scan('planks',1,.9,.5); g=P.mean(2); g=g/g.mean(); g=g if not vert else g.T
    for a,b in zip(e[:-1],e[1:]):
        cut=r.choice([None,None,r.uniform(.25,.8)])
        for lo,hi in(((0,1),) if cut is None else ((0,cut),(cut+.006,1))):
            m=(u>=a+.0045)&(u<b-.0045)&(v>=lo)&(v<hi); i=r.integers(4,9) if r.random()<paint else r.integers(0,4); col=rgb(*OLD[i])*r.uniform(.72,1.18); t=np.roll(g,r.integers(0,N),0)*(.86+.3*noise(5)); q=col[None,None,:]*t[...,None]
            if i>3: w=np.clip(noise(4)*2.4-.95,0,1)[...,None]; q=q*(1-w)+rgb(.46,.42,.36)*t[...,None]*w
            c.a[m]=q[m]; c.h[m]=r.uniform(.0,.05)
    gap=np.ones((N,N),bool)
    for a,b in zip(e[:-1],e[1:]): gap&=~((u>=a+.0045)&(u<b-.0045))
    c.a[gap]=(.03,.025,.02); c.h[gap]=-.08; c.a*=(1-.35*np.clip((yy-.80)*5,0,1)*noise(8))[...,None]; return c
put('f_wv',boards(True,13,.30,1)); put('f_wv2',boards(True,11,.12,2)); put('f_wh',boards(False,12,.55,3))
def ww(l,s,v=True):
    c=boards(v,12,.3,s); c.rect(.28,.22,.72,.27,(.40,.35,.28),.08); c.rect(.28,.67,.72,.71,(.40,.35,.28),.08); c.rect(.26,.22,.31,.71,(.42,.37,.30),.08); c.rect(.69,.22,.74,.71,(.42,.37,.30),.08); c.win(.32,.28,.68,.66,2,2,l,fr=(.48,.45,.40),deep=.14,sill=False,t=.012,blind=.3,tone=(.10,.12,.12)); return c
put('f_ww',ww(None,4)); put('f_wwl',ww(WARM,5)); put('f_wwh',ww(None,6,False))
c=boards(True,12,.25,7); c.rect(.28,.16,.74,1,PLK*rgb(.9,.72,.5),.03); [c.rect(.28,y,.74,y+.05,PLK*rgb(.7,.55,.4),.07) for y in(.24,.55,.86)]; c.rect(.26,.13,.29,1,(.30,.25,.20),.08); c.rect(.73,.13,.76,1,(.30,.25,.20),.08); c.rect(.26,.12,.76,.16,(.30,.25,.20),.08); c.rect(.66,.56,.69,.60,(.2,.2,.2),.12,.4,.7); put('f_wd',c)
c=boards(True,13,.2,8); ply(c,.06,.10,.62,.56); m=mask(lambda d,s:d.polygon([(.45*s,.50*s),(.95*s,.47*s),(.97*s,.92*s),(.47*s,.95*s)],fill=255)); mix(c,m,TIN*rgb(1.2,1.05,.92),.04,.6,.4); put('f_wp',c)
c=C(CON*0+.4,.95); r=np.random.default_rng(9)
for y in range(16):
    x=-r.uniform(0,.08)
    while x<1: w=r.uniform(.05,.10); c.rect(max(x,0),y/16,min(x+w-.004,1),(y+1)/16-.003,tuple(rgb(.40,.33,.26)*r.uniform(.55,1.25)),r.uniform(.02,.05)); x+=w
c.h+=((yy*16)%1*.05).astype(np.float32); c.a*=(.7+.3*((yy*16)%1))[...,None]; put('f_shg',c)
def tinr(s): r=np.random.default_rng(s); c=C(TIN*rgb(1.35,1.32,1.28),.55,.45); m=np.clip(noise(14)*2.2-r.uniform(.6,1.),0,1); mix(c,m.astype(np.float32),RUS*rgb(1.5,1.1,.9),None,.95,.1); c.h=c.h+(.5+.5*np.sin(xx*2*np.pi*24)).astype(np.float32)*.035; mix(c,(abs(yy-.52)<.006).astype(np.float32),(.10,.08,.07),-.03); return c
put('f_tn1',tinr(1)); put('f_tn2',tinr(4)); c=boards(False,16,.0,10); put('f_bw',c)
def ear(): c=C(flat((.34,.27,.20),.5,7),.98); mix(c,(noise(4)>.72).astype(np.float32),(.42,.36,.29),.03); mix(c,(noise(10)>.74).astype(np.float32),(.20,.16,.12),-.04,.35); return c
put('f_mud',ear()); put('f_glow',(lambda c:(c.rect(0,0,1,1,(1,1,1),0,1,0,(1,1,1)),c)[1])(C(CON))); put('f_plain',C(flat((.8,.8,.8),.10,5),.9)); put('f_shine',C(flat((.75,.75,.76),.05),.18,.9)); put('f_iron',C(RUS*rgb(1.1,.9,.8),.85,.3))
names=[k for k in K if k.startswith('f_')]; assert len(names)<=64,len(names); A=np.zeros((2048,2048,3),np.float32); NN=A.copy(); M=A.copy(); E=A.copy()
for i,n in enumerate(names): y,x=(i//8)*N,(i%8)*N; qq=(slice(y,y+N),slice(x,x+N)); c=K[n]; A[qq]=c.a; NN[qq]=c.n*.5+.5; M[qq][...,1]=c.r; M[qq][...,2]=c.m; M[qq][...,0]=1; E[qq]=c.e
OUT=os.environ['OUT'].rstrip('/')+'/'; SV=lambda a,f,g=1:Image.fromarray((np.clip(a,0,1)**g*255).astype('uint8')).save(OUT+f,quality=93)
SV(A,'a2.jpg',.80); SV(NN,'n2.jpg'); SV(M,'m2.jpg'); SV(E,'e2.jpg',.9); json.dump(names,open(OUT+'names2.json','w')); print(len(names),'pieces')
# growing things, seen from the side: four broad trees, a pine, two shrubs, a tuft (4 x 2 cells of 512)
im=Image.new('RGBA',(2048,1024),(0,0,0,0)); d=ID.Draw(im); r=np.random.default_rng(6)
def leaves(x0,y0,cl,n,sz,cols):
    pts=[]
    for cx,cy,rx,ry in cl:
        for _ in range(n): a=r.uniform(0,6.283); q=r.uniform(0,1)**.5; dx,dy=np.cos(a)*q,np.sin(a)*q; pts.append((cx+dx*rx,cy+dy*ry,.52+.40*(-dy*.75-dx*.45)+r.normal(0,.10)))
    r.shuffle(pts)
    for x,y,l in sorted(pts,key=lambda p:p[2]+r.normal(0,.25)):
        c=cols[r.integers(len(cols))]; l=np.clip(l,.18,1.15); s=sz*r.uniform(.6,1.4); d.ellipse((x0+x-s,y0+y-s*.7,x0+x+s,y0+y+s*.7),fill=tuple(int(min(255,v*l)) for v in c)+(255,))
def limb(x0,y0,a,b,w): d.line([(x0+a[0],y0+a[1]),(x0+b[0],y0+b[1])],fill=(74,60,46,255),width=int(w))
G1=[(128,150,72),(108,138,66),(146,160,84),(96,122,58)]; G2=[(110,140,92),(92,126,84),(132,156,104)]; G3=[(150,150,78),(168,150,70),(128,136,66)]; PN=[(74,104,66),(60,90,58),(88,116,74)]
for k,(cols,cw,ch) in enumerate(((G1,190,130),(G2,150,170),(G3,175,120),(G1,165,150))):
    x0,y0=k*512,0; limb(x0,y0,(256,508),(252,300),20); cl=[]
    for q in range(17): a=r.uniform(0,6.283); u=r.uniform(.25,1); cx,cy=256+np.cos(a)*cw*u*.86,200+np.sin(a)*ch*u*.80; cl.append((cx,cy,r.uniform(48,80),r.uniform(36,56))); limb(x0,y0,(253,330),(cx,cy),5)
    leaves(x0,y0,cl,150,6.5,cols)
x0,y0=0,512; limb(x0,y0,(256,508),(256,60),12); leaves(x0,y0,[(256+r.uniform(-1,1)*(12+q*7),60+q*24,22+q*8.5,15) for q in range(17) for _ in(0,1)],70,6,PN)
for k,cols in((1,G2),(2,G1)): leaves(k*512,512,[(256+r.uniform(-120,120),400+r.uniform(-70,40),r.uniform(60,95),r.uniform(50,75)) for _ in range(9)],190,8,cols)
for _ in range(60): x,y=r.uniform(1160,1400),r.uniform(810,960); d.ellipse((x-7,y-6,x+7,y+6),fill=(214,196,170,255))
for _ in range(240): x=1792+r.normal(0,70); h=r.uniform(90,330); q=r.normal(0,50); c=G3[r.integers(3)]; l=r.uniform(.6,1.1); d.line([(x,1020),(x+q*.4,1020-h*.6),(x+q,1020-h)],fill=tuple(int(min(255,v*l)) for v in c)+(255,),width=5)
im.resize((1024,512),Image.LANCZOS).save(OUT+'flora.png')
# a pale, dry sky; below the horizon the colour of the ground, so that glass has something to mirror
src=OUT+'sky_first.png'
if not os.path.exists(src): Image.open(OUT+'sky_day.png').convert('RGB').save(src)
a=np.asarray(Image.open(src).convert('RGB'),np.float32)/255; g=a.mean(2,keepdims=True); a=(g+(a-g)*.55)*np.array([1.05,1.,.95]); hz=np.array([.824,.827,.804])
for y,l in enumerate(np.linspace(0,1,a.shape[0])):
    if l>=.56: a[y]=hz*.62*np.array([1,.96,.9])
    elif l>.5: a[y]=hz
    elif l>.4: a[y]=a[y]*(1-(l-.4)*10)+hz*(l-.4)*10
Image.fromarray((np.clip(a,0,1)*255).astype('uint8')).save(OUT+'sky_day.png')
