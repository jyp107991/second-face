# second sheet: what the charter years built, what the Ledger builds, and colour (8 x 8 pieces of 256 px)
import os,numpy as np
HERE=os.path.dirname(os.path.abspath(__file__))+'/'
src=open(HERE+'../building_trial/atlas.py').read(); head=src[:src.index('# 0 concrete housing')]; exec(head.replace("R=np.random.default_rng(5)","R=np.random.default_rng(11)"))
O=os.environ['OUT'].rstrip('/')+'/'; from PIL import ImageDraw as ID
yy,xx=np.mgrid[0:N,0:N]/N; rgb=lambda *c:np.array(c,np.float32); flat=lambda c,k=.10,s=14:(np.ones((N,N,3),np.float32)*rgb(*c)*(1-k/2+k*noise(s))[...,None]).astype(np.float32)
def mask(f,s=4): im=Image.new('L',(N*s,N*s)); f(ID.Draw(im),N*s); return np.asarray(im.resize((N,N),Image.LANCZOS),np.float32)/255
def mix(c,m,col=None,h=None,r=None,mt=None,e=None):
    k=m[...,None]
    if col is not None: c.a=c.a*(1-k)+(col if isinstance(col,np.ndarray) and col.ndim==3 else rgb(*col))*k
    for n,v in(('h',h),('r',r),('m',mt)):
        if v is not None: setattr(c,n,getattr(c,n)*(1-m)+v*m)
    if e is not None: c.e=c.e*(1-k)+(e if isinstance(e,np.ndarray) and e.ndim==3 else rgb(*e))*k
sky=lambda top,bot:(rgb(*top)*(1-yy[...,None])+rgb(*bot)*yy[...,None]).astype(np.float32)
room=lambda c,k=1:(rgb(*c)*(1.2-.8*yy)[...,None]*(.6+.8*noise(9))[...,None]*k).astype(np.float32)
def glass(top,bot,lit=None,mull=3,frame=(.45,.47,.48),sp=.80,metal=.55,rough=.10):
    c=C(sky(top,bot),rough,metal); 
    if lit: 
        for i in range(mull):
            if R.random()<lit[1]: mix(c,((xx>i/mull)&(xx<(i+1)/mull)&(yy<sp)).astype(np.float32),(.25,.2,.15),r=.35,mt=0,e=room(lit[0],R.uniform(.5,1.1)))
    for i in range(mull): mix(c,(abs(xx-i/mull)<.008).astype(np.float32),frame,.05,.4,.6,(0,0,0))
    mix(c,(yy>sp).astype(np.float32),rgb(*top)*.55,.03,.3,.5,(0,0,0)); mix(c,(abs(yy-sp)<.010).astype(np.float32),frame,.09,.35,.7,(0,0,0)); return c
WM=(1,.66,.34); CL=(.60,.85,.95); PK=(1,.40,.55)
for n,t,b in(('teal',(.10,.34,.36),(.30,.55,.54)),('gold',(.42,.25,.10),(.72,.50,.24)),('blue',(.08,.17,.34),(.24,.40,.62)),('rose',(.36,.16,.20),(.62,.36,.36))):
    put('f_'+n,glass(t,b)); put('f_'+n+'_l',glass(t,b,(WM,.75)))
def pv(dead=False):
    c=C(flat((.035,.07,.20) if not dead else (.12,.13,.15),.2),.18,.35)
    m=mask(lambda d,s:[d.line([(x*s/4-(s/8 if r%2 else 0),y0*s/4),(x*s/4+s/8-(s/8 if r%2 else 0),y0*s/4+s/4)],fill=255,width=s//110) or d.line([(x*s/4-(s/8 if r%2 else 0),y0*s/4),(x*s/4-s/8-(s/8 if r%2 else 0),y0*s/4+s/4)],fill=255,width=s//110) for r,y0 in enumerate(range(4)) for x in range(6)]); mix(c,m,(.42,.52,.66),.02,.3,.7)
    mix(c,(yy>.95).astype(np.float32),(.5,.52,.54),.07,.4,.6)
    if dead: mix(c,(noise(7)>.66).astype(np.float32),(.02,.02,.02),-.2,1,0)
    return c
put('f_pv',pv()); put('f_pvd',pv(True))
def farm(e,leaf=(.10,.26,.08)):
    c=C(flat((.03,.04,.04)),.25,.1)
    for k in range(3):
        y0=.10+k*.27; L=np.clip(noise(3)*1.6-.25,0,1)*((yy>y0+.06)&(yy<y0+.21)); mix(c,L.astype(np.float32),leaf,0,.8,0); g=np.exp(-((yy-y0)/.085)**2)*(yy>y0-.01)
        if e: c.e=np.maximum(c.e,(g[...,None]*rgb(*e)*1.1+L[...,None]*rgb(*e)*rgb(.5,.6,.5)*.7).astype(np.float32))
        mix(c,(abs(yy-y0-.225)<.012).astype(np.float32),(.6,.6,.6),.06,.5,.2)
    for i in range(3): mix(c,(abs(xx-i/3)<.007).astype(np.float32),(.65,.67,.67),.08,.4,.5,(0,0,0))
    mix(c,(yy>.93).astype(np.float32),(.72,.73,.72),.12,.5,.1,(0,0,0)); return c
put('f_farm',farm((.95,.30,.80))); put('f_farm2',farm((.75,.95,.55))); put('f_farmd',farm(None,(.25,.19,.09)))
W=(.80,.78,.74)
def shell(col=W): c=C(flat(col,.10),.38,.05); mix(c,(yy>.992).astype(np.float32),rgb(*col)*.55,-.03); mix(c,(abs(xx-.5)<.003).astype(np.float32),rgb(*col)*.6,-.03); return c
def pill(c,x0,y0,x1,y1,rad,lit=None,tone=(.05,.08,.10),rimc=(.30,.30,.30)):
    m1=mask(lambda d,s:d.rounded_rectangle((x0*s-.02*s,y0*s-.02*s,x1*s+.02*s,y1*s+.02*s),rad*s+.02*s,fill=255)); mix(c,m1,rimc,.05,.5,.3); m=mask(lambda d,s:d.rounded_rectangle((x0*s,y0*s,x1*s,y1*s),rad*s,fill=255)); mix(c,m,sky(tone,rgb(*tone)*2.2) if lit else sky((.30,.40,.46),(.46,.55,.58)),-.22,.07,.3 if lit else .75,room(lit) if lit else (0,0,0))
c=shell(); put('f_white',c)
for n,l in(('f_wwin',None),('f_wlit',WM)): c=shell(); pill(c,.10,.22,.90,.66,.20,l,rimc=(.62,.60,.56)); put(n,c)
def prt(col=(.74,.55,.40)):
    c=C(flat(col,.22,20),.95); s=.5+.5*np.sin(yy*N/256*2*np.pi*22+.6*noise(12)*6); c.a*=(.80+.24*s)[...,None]; c.h=c.h+(s*.035).astype(np.float32); return c
put('f_print',prt())
for n,l in(('f_prwin',None),('f_prlit',WM)): c=prt(); pill(c,.22,.22,.78,.74,.27,l,rimc=(.50,.36,.27)); c.streak(.2,.8,.78,.2); put(n,c)
c=prt(); pill(c,.30,.36,.70,1.2,.20,WM,rimc=(.20,.34,.34)); mix(c,mask(lambda d,s:d.rounded_rectangle((.33*s,.40*s,.67*s,1.2*s),.17*s,fill=255)),(.12,.36,.36),-.12,.5,.1,(0,0,0)); mix(c,mask(lambda d,s:d.ellipse((.42*s,.48*s,.58*s,.64*s),fill=255)),(.9,.7,.4),-.1,.3,0,room(WM)); put('f_prdoor',c)
def terra(l=None):
    c=C(flat((.74,.62,.48),.16),.30); 
    for x in(.0,.28,.72,1.): mix(c,(abs(xx-x)<.055).astype(np.float32),(.80,.69,.54),.16,.28); mix(c,(abs(xx-x)<.012).astype(np.float32),(.42,.50,.42),.18,.25)
    for a,b in((.34,.49),(.51,.66)): c.win(a,.12,b,.70,1,2,l if R.random()<.8 else None,fr=(.10,.20,.18),sill=False,t=.010)
    z=((yy>.74)&(yy<.97)&(xx>.34)&(xx<.66)); tri=(abs(((xx-.34)*9)%1-.5)*2>((yy-.74)/.23)); mix(c,(z&tri).astype(np.float32),(.16,.40,.36),.03,.25); mix(c,(z&~tri).astype(np.float32),(.66,.42,.22),.05,.25); return c
put('f_terra',terra()); put('f_terral',terra(WM))
c=C(flat((.28,.50,.43),.3,8),.55,.35); [mix(c,(abs(xx-x)<.018).astype(np.float32),(.22,.42,.36),.12) for x in(.1,.35,.6,.85)]; put('f_copper',c)
def tim(l=None): 
    c=C(sky((.05,.07,.07),(.12,.14,.13)),.15,.3)
    if l: c.e=room(l,.9)
    for i in range(7): mix(c,(abs(xx-(i+.5)/7)<.036).astype(np.float32),PLK*rgb(1.7,1.12,.66),.20,.7,0,(0,0,0))
    mix(c,(yy>.90).astype(np.float32),PLK*rgb(1.45,.95,.56),.10,.7,0,(0,0,0)); return c
put('f_tim',tim()); put('f_timl',tim(WM))
def fin(l=None):
    c=C(flat((.045,.075,.095)),.28,.7)
    for i in range(6): mix(c,(abs(xx-(i+.5)/6)<.030).astype(np.float32),(.17,.25,.29),.30,.25,.8)
    if l:
        g=np.zeros((N,N),np.float32)
        for i in range(6): g=np.maximum(g,np.exp(-((xx-(i+1)/6)/.018)**2)); 
        c.e=(g[...,None]*rgb(*l)*(.55+.6*(1-yy))[...,None]).astype(np.float32)
    return c
put('f_fin',fin()); put('f_finl',fin((.45,.95,.90)))
def dia(bg):
    c=bg; m=mask(lambda d,s:(d.line([(0,0),(s,s)],fill=255,width=s//11),d.line([(s,0),(0,s)],fill=255,width=s//11))); mix(c,m,(.80,.80,.77),.25,.4,.2,(0,0,0)); return c
put('f_diah',dia(C(flat((.012,.014,.016)),1))); put('f_diag',dia(glass((.08,.28,.32),(.26,.50,.52),mull=1,sp=2)))
c=C(flat((.82,.79,.73),.22,24),.9); [mix(c,(abs(xx-x)<.05).astype(np.float32),(.86,.83,.77),.14) for x in(.0,.5,1.)]; c.streak(.05,.95,.0,.25); put('f_rib',c)
for n,l in(('f_pod',None),('f_podl',WM)):
    c=C(flat((.10,.10,.11)),.8); m=mask(lambda d,s:d.rounded_rectangle((.04*s,.05*s,.96*s,.95*s),.17*s,fill=255)); mix(c,m,flat((.80,.80,.77),.2),.25,.45,.05); pill(c,.27,.24,.73,.70,.23,l,rimc=(.35,.35,.35)); c.streak(.2,.8,.74,.25); put(n,c)
put('f_stuc',C(flat((.80,.78,.75),.16,30),.92))
for n,l in(('f_stwin',None),('f_stlit',WM)): c=C(flat((.80,.78,.75),.16,30),.92); c.win(.36,.20,.64,.76,2,2,l,fr=(.75,.73,.68)); c.rect(.22,.19,.345,.77,(.20,.36,.37),.06,.7); c.rect(.655,.19,.78,.77,(.20,.36,.37),.06,.7); put(n,c)
def shopf(col,l,arch=False):
    c=C(flat(col,.14),.45,.1)
    if arch: pill(c,.05,.34,.60,1.3,.25,l,rimc=rgb(*col)*.5); pill(c,.68,.44,.95,1.3,.13,l,rimc=rgb(*col)*.5)
    else: pill(c,.04,.34,.62,.84,.06,l,rimc=rgb(*col)*.5); pill(c,.68,.44,.95,1.2,.03,l,rimc=rgb(*col)*.5)
    m=mask(lambda d,s:d.rounded_rectangle((.05*s,.09*s,.95*s,.25*s),.08*s,fill=255)); mix(c,m,rgb(*l)*.7,.1,.4,0,rgb(*l)*1.0); return c
put('f_sh1',shopf((.12,.33,.34),(1,.55,.32),True)); put('f_sh2',shopf((.55,.24,.18),(.45,.95,.85))); put('f_sh3',shopf((.80,.76,.68),(1,.42,.52),True)); put('f_sh4',shopf((.16,.17,.24),(1,.80,.42)))
def mural(s):
    r=np.random.default_rng(s); c=C(flat((.80,.74,.62),.12),.9); P3=[(.85,.38,.26),(.13,.44,.46),(.93,.68,.28),(.16,.20,.34),(.88,.80,.66)]
    for k in range(9): a,b,q0=r.uniform(-.1,1.1),r.uniform(-.1,1.1),r.uniform(.12,.42); m=mask(lambda d,z:d.pieslice(((a-q0)*z,(b-q0)*z,(a+q0)*z,(b+q0)*z),r.integers(0,4)*90,r.integers(4,8)*90,fill=255)); mix(c,m,P3[r.integers(0,5)])
    c.a*=(1-.45*np.clip(noise(5)*2-1.2,0,1))[...,None]; return c
put('f_mur1',mural(3)); put('f_mur2',mural(8))
c=C(flat((.62,.63,.60)),.6,.05); [mix(c,(abs(xx-x)<.02).astype(np.float32),(.3,.3,.3),.05) for x in(.25,.75)]; put('f_deck',c)
c=C(sky((.30,.42,.42),(.42,.54,.52)),.15,.3); [mix(c,(abs(xx-i/3)<.014).astype(np.float32),(.82,.82,.78),.12,.4,.3) for i in range(4)]; [mix(c,(abs(yy-i/3)<.010).astype(np.float32),(.82,.82,.78),.1,.4,.3) for i in range(4)]; c.e=room((1,.62,.32),.55); mix(c,((noise(13)>.60)).astype(np.float32),(.03,.03,.03),-.3,1,0,(0,0,0)); put('f_vault',c)
put('f_glow',(lambda c:(c.rect(0,0,1,1,(1,1,1),0,1,0,(1,1,1)),c)[1])(C(CON))); put('f_plain',C(flat((.8,.8,.8),.06),.7)); put('f_shine',C(flat((.75,.75,.76),.05),.18,.9)); put('f_leaf',C(np.clip(rgb(.16,.27,.09)*(.3+1.4*noise(1.7))[...,None]*(.8+.4*noise(11))[...,None],0,1).astype(np.float32),.95)); put('f_bloom',(lambda c:(mix(c,(noise(2)>.62).astype(np.float32),(.85,.30,.38)),c)[1])(C(np.clip(rgb(.18,.28,.10)*(.4+1.2*noise(1.8))[...,None],0,1).astype(np.float32),.95)))
names=[k for k in K if k.startswith('f_')]; assert len(names)<=64,len(names); A=np.zeros((2048,2048,3),np.float32); NN=A.copy(); M=A.copy(); E=A.copy()
for i,n in enumerate(names): y,x=(i//8)*N,(i%8)*N; qq=(slice(y,y+N),slice(x,x+N)); c=K[n]; A[qq]=c.a; NN[qq]=c.n*.5+.5; M[qq][...,1]=c.r; M[qq][...,2]=c.m; M[qq][...,0]=1; E[qq]=c.e
SV=lambda a,f,g=1:Image.fromarray((np.clip(a,0,1)**g*255).astype('uint8')).save(O+f,quality=93)
SV(A,'a2.jpg',.85); SV(NN,'n2.jpg'); SV(M,'m2.jpg'); SV(E,'e2.jpg',.9); import json; json.dump(names,open(O+'names2.json','w')); print(len(names),'pieces')
# tube signs: marks, not words
im=Image.new('RGB',(1024,512)); d=ID.Draw(im); w=9
def cell2(i): return (i%4)*256,(i//4)*256
def arc(i,b,a0,a1): x,y=cell2(i); d.arc((x+b[0],y+b[1],x+b[2],y+b[3]),a0,a1,fill=(255,)*3,width=w)
def ln(i,p): x,y=cell2(i); d.line([(x+a,y+b) for a,b in p],fill=(255,)*3,width=w,joint='curve')
arc(0,(48,70,208,230),0,180); ln(0,[(40,150),(216,150)]); [arc(0,(80+k*34,50,110+k*34,100),90,270) or arc(0,(66+k*34,92,96+k*34,140),270,90) for k in range(3)]
arc(1,(28,70,228,190),20,160); arc(1,(28,66,228,186),200,340); arc(1,(98,96,158,156),0,360)
arc(2,(68,110,188,230),-20,200); ln(2,[(72,150),(128,30),(184,150)])
arc(3,(40,40,216,216),0,360); arc(3,(76,76,180,180),0,360); ln(3,[(128,40),(128,76)]); ln(3,[(40,128),(76,128)]); ln(3,[(180,128),(216,128)]); ln(3,[(128,180),(128,216)])
ln(4,[(70,220),(70,120)]); [ln(4,[(98+k*28,130),(98+k*28,46+abs(k-1)*14)]) for k in range(4)]; arc(4,(68,110,196,234),0,180); ln(4,[(196,172),(196,120)])
arc(5,(60,36,196,172),90,300); arc(5,(96,40,212,150),110,280); ln(5,[(60,220),(200,220)])
ln(6,[(40,60),(128,200),(216,60),(40,60)]); arc(6,(96,80,160,144),0,360)
[arc(7,(28+k*24,28+k*24,228-k*24,228-k*24),-60+k*30,220) for k in range(4)]
from PIL import ImageFilter as IF
g=im.filter(IF.GaussianBlur(9)); a=np.asarray(im,np.float32)+np.asarray(g,np.float32)*1.3; Image.fromarray(np.clip(a,0,255).astype('uint8')).save(O+'marks.png')
# soft spot, and two skies with clouds
q0=np.hypot(*(np.mgrid[0:128,0:128]-63.5))/63.5; Image.fromarray((np.clip(1-q0,0,1)**2*255).astype('uint8')).save(O+'spot.png')
def fbm(seed):
    r=np.random.default_rng(seed); z=np.zeros((512,1024))
    for s,k in((60,1),(28,.6),(13,.36),(6,.2),(3,.1)): n=gf(r.standard_normal((512,1024)),(s*.55,s),mode=('nearest','wrap')); z+=k*n/n.std()
    return (z-z.min())/(z.max()-z.min())
def skyim(f,stops,cl,sh,cov,seed,sun=None):
    v=np.linspace(0,1,512); g=np.stack([np.interp(v,[s[0] for s in stops],[s[1][i] for s in stops]) for i in range(3)],-1)[:,None,:]*np.ones((1,1024,1)); n=fbm(seed); m=np.clip((n-cov)*4.2,0,1)*np.clip((.50-v)*7,0,1)[:,None]*np.clip(v*5,0,1)[:,None]; sd=np.clip((np.roll(n,-9,0)-n)*9+.5,0,1)[...,None]; g=g*(1-m[...,None]*.9)+(np.array(cl)*(1-sd)+np.array(sh)*sd)*m[...,None]*.9; Image.fromarray((np.clip(g,0,1)*255).astype('uint8')).save(O+f)
skyim('sky_day.png',[(0,(.16,.38,.68)),(.30,(.36,.60,.83)),(.46,(.70,.83,.90)),(.5,(.84,.89,.90)),(.52,(.62,.66,.66)),(1,(.34,.34,.32))],(1,.98,.95),(.66,.72,.80),.50,4)
skyim('sky_eve.png',[(0,(.05,.09,.22)),(.24,(.12,.20,.40)),(.38,(.36,.34,.52)),(.45,(.78,.46,.46)),(.495,(1,.66,.40)),(.52,(.30,.24,.30)),(1,(.07,.08,.12))],(1,.60,.48),(.24,.22,.38),.50,4)
