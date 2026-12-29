# one sheet of wall pieces, each 3.3 m wide and one storey high, made from CC0 scans: colour, normal, roughness/metal, light
import os,shutil
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter as gf
P=os.environ['OUT'].rstrip('/')+'/ph/'; O=os.environ['OUT'].rstrip('/')+'/'; N=256; R=np.random.default_rng(5)
def scan(k,reps,grey=1.,gain=1.):
    im=Image.open(P+k+'_d.jpg').convert('RGB').resize((N//reps,N//reps),Image.LANCZOS); a=np.asarray(im,np.float32)/255; g=a.mean(2,keepdims=True); a=a*(1-grey)+g*grey; a=a/a.mean()*gain; return np.tile(a,(reps,reps,1))[:N,:N]
CON=scan('concrete',1,.8,.62); BRI=scan('brick',2,.35,.55); PAI=scan('paint',1,.9,.72); PLA=scan('plaster',1,.8,.78); TIN=scan('tin',2,.6,.5); RUS=scan('rust',1,.2,.36); PLK=scan('planks',1,.5,.45); MET=scan('metal',1,.9,.5); FLO=scan('floor',1,.8,.55); GRA=scan('grass',1,.0,.4); FAB=np.full((N,N,3),.62,np.float32)
noise=lambda s:(lambda a:(a-a.min())/(a.max()-a.min()+1e-9))(gf(R.standard_normal((N,N)),s,mode='wrap'))
class C:
    def __init__(s,base,rough=.92,metal=0.): s.a=base.copy(); s.h=(base.mean(2)-base.mean())*.03; s.r=np.full((N,N),rough,np.float32); s.m=np.full((N,N),metal,np.float32); s.e=np.zeros((N,N,3),np.float32)
    def rect(s,x0,y0,x1,y1,col,h=None,r=None,m=None,e=None):
        q=(slice(int(y0*N),max(int(y1*N),int(y0*N)+1)),slice(int(x0*N),max(int(x1*N),int(x0*N)+1))); s.a[q]=col[q] if isinstance(col,np.ndarray) else np.array(col,np.float32)
        if h is not None: s.h[q]=h+(s.a[q].mean(2)-s.a[q].mean())*.02
        if r is not None: s.r[q]=r
        if m is not None: s.m[q]=m
        s.e[q]=0 if e is None else np.array(e,np.float32)
    def win(s,x0,y0,x1,y1,nx=2,ny=1,lit=None,fr=(.16,.15,.14),deep=.22,sill=True,t=.012,blind=.35,tone=(.05,.065,.075)):
        s.rect(x0-.012,y0-.012,x1+.012,y1+.012,(.10,.09,.08),-deep*.5)
        s.rect(x0,y0,x1,y1,tone,-deep,.12,.0)
        a,b,c,d=int(y0*N),int(y1*N),int(x0*N),int(x1*N); g=np.linspace(1.5,.6,b-a)[:,None,None]; s.a[a:b,c:d]*=g
        if lit is not None:
            L=np.array(lit,np.float32)*np.linspace(1.15,.45,b-a)[:,None,None]*(.65+.7*gf(R.random((b-a,d-c)),7)[...,None]); s.e[a:b,c:d]=L; s.r[a:b,c:d]=.4
        if R.random()<blind:
            k=y0+(y1-y0)*R.uniform(.25,.7); s.rect(x0,y0,x1,k,(.46,.42,.36) if lit is None else (.6,.5,.38),-deep+.01,.9,0,None if lit is None else [v*.45 for v in lit])
        for i in range(nx+1): u=x0+(x1-x0)*i/nx; s.rect(max(u-t,0),y0,min(u+t,1),y1,fr,-deep+.06,.6,.2)
        for i in range(ny+1): v=y0+(y1-y0)*i/ny; s.rect(x0,v-t,x1,v+t,fr,-deep+.06,.6,.2)
        if sill: s.rect(x0-.03,y1,x1+.03,min(y1+.035,1),(.42,.40,.37),.07,.9)
        s.streak(x0,x1,y1+.03)
    def streak(s,x0,x1,y0,k=.30):
        a=int(min(y0,.98)*N); c,d=int(max(x0-.02,0)*N),int(min(x1+.02,1)*N); w=gf(R.random((d-c)),1.5); w=np.clip((w-w.min())/(w.max()-w.min()+1e-6)*1.6-.5,0,1); f=np.exp(-np.linspace(0,3.2,N-a))[:,None]; s.a[a:,c:d]*=1-k*(w[None,:]*f)[...,None]
    def dirt(s,k=.18): s.a*=(1-k*np.clip(noise(26)*1.5-.35,0,1))[...,None]
    def done(s,keep=False):
        ao=np.clip(1-3.2*np.clip(gf(s.h,5)-s.h,0,.25),.38,1); s.a*=ao[...,None]; px=3.3/N; gx=np.gradient(s.h,axis=1)/px; gy=np.gradient(s.h,axis=0)/px; f=.33; n=np.stack([-gx*f,gy*f,np.ones_like(gx)],-1); n[...,:2]=np.clip(n[...,:2],-1.3,1.3); s.n=n/np.linalg.norm(n,axis=2,keepdims=True); return s
WARM=(1.0,.62,.30); COOL=(.62,.80,.92); AMB=(.95,.45,.16); DIM=(.42,.27,.14)
K={}
def put(name,c): K[name]=c.done()
# 0 concrete housing
def con(): c=C(CON); c.dirt(); c.rect(0,0,1,.05,CON*.86,.05); return c
put('c_blank',con())
for n,l in (('c_win',None),('c_lit',WARM),('c_dim',DIM)): c=con(); c.win(.12,.24,.46,.70,2,1,l); c.win(.58,.24,.88,.70,2,1,None if n!='c_lit' else DIM); put(n,c)
c=con(); c.win(.12,.24,.46,.70); c.rect(.54,.2,.92,.74,TIN*np.array([1.05,.9,.8],np.float32),.05,.7,.4); c.streak(.54,.92,.74,.45); put('c_patch',c)
c=con(); c.rect(.06,.30,.94,.98,TIN*np.array([.9,1.0,1.02],np.float32),.16,.7,.3); c.win(.12,.34,.88,.62,4,1,DIM,deep=.05,sill=False); put('c_balc',c)
c=con(); c.win(.2,.24,.62,.70); c.rect(.68,.52,.94,.72,(.55,.55,.52),.2,.6,.1); c.rect(.72,.55,.86,.69,(.16,.16,.16),.17,.7); c.streak(.68,.94,.72,.5); put('c_ac',c)
c=con(); c.rect(.1,.18,.88,.76,(.02,.02,.02),-.35,1); c.rect(.1,.70,.88,.78,CON*.7,-.02); c.rect(.3,.18,.33,.76,(.2,.13,.09),-.15,.8,.4); put('c_hole',c)
# 1 brick housing, shops (the shop pieces are 4.2 m high, so a door reads 2.3 m)
def bri(): c=C(BRI); c.dirt(.25); return c
put('b_blank',bri())
for n,l in (('b_win',None),('b_lit',WARM),('b_dim',DIM)): c=bri(); c.rect(.27,.18,.73,.23,(.5,.47,.42),.05); c.win(.30,.23,.70,.74,1,2,l,fr=(.34,.32,.28)); put(n,c)
c=bri(); c.win(.30,.23,.70,.74,1,2); c.rect(.28,.30,.72,.68,PLK,.02,.95); put('b_board',c)
F=lambda k:max(0,min(1,k))
def shop(l,shut=False,col=(.20,.19,.18)):
    c=C(CON*.8); c.dirt(.3); c.rect(0,.10,1,.27,col,.10,.7,.2)
    if shut: c.rect(.05,.30,.95,1,MET*.8,-.06,.6,.5); [c.rect(.05,.30+i*.035,.95,.30+i*.035+.010,(.14,.14,.14),-.09,.7,.4) for i in range(20)]
    else: c.win(.04,.33,.60,.84,2,1,l,deep=.3,sill=False,blind=0); c.rect(.04,.84,.60,1,(.17,.15,.13),-.05,.8); c.rect(.66,.44,.95,1,(.07,.065,.06),-.32,.6); c.win(.69,.47,.92,.80,1,1,l,deep=.28,sill=False,blind=0); 
    return c
put('b_shop',shop(WARM)); put('b_shop2',shop(COOL,col=(.13,.20,.21))); put('b_shut',shop(None,True))
# 2 old curtain wall, half of it mended
def cur(l=None,tone=(.055,.075,.085)): c=C(CON*.7); c.win(.0,.0,1,.72,3,1,l,fr=(.20,.20,.20),deep=.12,sill=False,t=.010,blind=.15,tone=tone); c.rect(0,.72,1,1,(.20,.215,.22),-.05,.45,.3); c.rect(0,.71,1,.735,(.26,.26,.25),.03,.6,.3); return c
put('g_dark',cur()); put('g_lit',cur(DIM)); put('g_lit2',cur(COOL and (.40,.44,.42))); put('g_dirty',cur(None,(.12,.12,.105)))
c=cur(); c.rect(.02,.02,.66,.72,TIN*np.array([1.,.86,.74],np.float32),.03,.75,.3); c.streak(.02,.66,.72,.4); put('g_tin',c)
c=cur(); c.rect(.33,.01,.99,.71,(.015,.015,.015),-.4,1); put('g_hole',c)
c=C(MET*.55); [c.rect(0,i*.07,1,i*.07+.035,(.09,.09,.09),-.12,.7,.4) for i in range(15)]; put('g_vent',c)
c=C(PLA*.62); c.rect(0,.93,1,1,PLA*.5,.05); put('p_stone',c)
# 3 the Tenured: pale stone, bronze, whole glass
BRZ=(.34,.23,.13)
def lux(l=None): c=C(PLA*.95,.7); c.win(.06,.0,.94,.90,2,1,l,fr=BRZ,deep=.25,sill=False,t=.010,blind=.25,tone=(.05,.075,.085)); c.rect(0,.90,1,1,PLA*.95,.04,.6); c.rect(0,0,.05,1,BRZ,.12,.35,.8); return c
put('l_glass',lux()); put('l_lit',lux((.85,.62,.36))); put('l_dim',lux((.42,.30,.17)))
c=C(PLA*.92,.65); [c.rect(0,y,1,y+.008,PLA*.5,-.03) for y in (.25,.5,.75)]; c.rect(.496,0,.504,.25,PLA*.5,-.03); c.rect(.0,.25,.008,.5,PLA*.5,-.03); c.rect(.496,.5,.504,.75,PLA*.5,-.03); c.rect(.0,.75,.008,1,PLA*.5,-.03); put('l_blank',c)
c=C(PLA*.92,.65); c.rect(.08,.16,.92,1,BRZ,-.2,.35,.8); c.win(.14,.22,.86,1,2,1,(.95,.70,.40),fr=BRZ,deep=.35,sill=False,blind=0); put('l_lobby',c)
# 4 the Spire and what is newest: dark ribs, few openings, thin lines of light
def rib(): c=C(MET*.42,.45,.55); [c.rect(x,0,x+.07,1,MET*.62,.22,.4,.6) for x in (.0,.25,.5,.75)]; return c
put('s_rib',rib()); c=rib(); c.rect(.34,.0,.40,1,(.5,.7,.75),-.02,.4,0,(.42,.72,.82)); put('s_line',c)
c=rib(); [c.rect(.08,.1+i*.1,.24,.14+i*.1,(.03,.03,.03),-.1,.7) for i in range(8)]; put('s_vent',c)
c=C((np.array([.115,.125,.14],np.float32)*(.9+.2*noise(20))[...,None]).astype(np.float32),.3,.35); c.rect(0,.0,1,.02,(.05,.05,.05),-.04); c.rect(0,0,.012,1,(.05,.05,.05),-.04); put('s_panel',c)
c=C((np.array([.115,.125,.14],np.float32)*(.9+.2*noise(20))[...,None]).astype(np.float32),.3,.35); c.win(0,.26,1,.70,3,1,(.80,.74,.60),fr=(.07,.075,.08),deep=.16,sill=False,blind=0); put('s_band',c)
# 5 Halcyon: one white skin, one band of glass, one pale wood; the same everywhere
W=PLA/PLA.mean()*.80*.35+.80*.65
def hal(): return C(W.astype(np.float32),.45)
put('h_blank',hal())
for n,l in (('h_band',None),('h_lit',(.62,.50,.34))): c=hal(); c.win(0,.16,1,.84,2,1,l,fr=(.62,.62,.60),deep=.18,sill=False,t=.006,blind=.4 if l is None else .1,tone=(.09,.13,.15)); put(n,c)
c=hal(); c.win(0,.06,1,1,2,1,None,fr=(.62,.62,.60),deep=.25,sill=False,t=.006,blind=.2,tone=(.09,.13,.15)); put('h_glass',c)
c=hal(); [c.rect(x/14,.0,x/14+.045,1,PLK*np.array([1.5,1.2,.92],np.float32),.05,.7) for x in range(14)]; put('h_wood',c)
c=hal(); [c.rect(x/14,.0,x/14+.045,1,PLK*np.array([1.5,1.2,.92],np.float32),.05,.7) for x in range(14)]; c.rect(.30,.30,.66,1,(.13,.17,.17),-.12,.4,.2); c.rect(.60,.6,.62,.72,(.7,.7,.66),-.05,.3,.8); put('h_door',c)
# 6 sheet, plank, cloth
put('t_tin',C(TIN,.7,.35)); c=C(TIN*np.array([1.,.9,.8],np.float32),.7,.3); c.win(.3,.3,.7,.64,2,1,DIM,deep=.08); put('t_win',c)
c=C(TIN,.7,.3); c.rect(.30,.30,.68,1,PLK*.8,-.05,.9); c.rect(.32,.32,.66,.98,PLK*.9,-.03,.9); put('t_door',c)
put('t_plank',C(PLK,.95)); put('t_rust',C(RUS,.85,.3)); put('t_cloth',C(FAB*(.85+.3*noise(9))[...,None],1)); put('t_paint',C(PAI*(1-.35*np.clip(noise(8)*2-1,0,1))[...,None],.9))
c=C(np.full((N,N,3),.02,np.float32),1); [c.rect(x/8,0,x/8+.03,1,(.24,.24,.23),.05,.6,.4) for x in range(8)]; [c.rect(0,y/6,1,y/6+.02,(.24,.24,.23),.05,.6,.4) for y in range(6)]; put('t_mesh',c)
# 7 roofs, solids, leaf
put('r_tar',C(FLO*.42,.95)); put('r_gravel',C(FLO*.75,1)); put('m_dark',C(MET*.32,.6,.4)); put('m_pale',C(MET*.9,.5,.3)); put('k_plain',C(CON*.95,.95)); put('h_roof',C(np.full((N,N,3),.66,np.float32)*(.95+.1*noise(12))[...,None],.8))
L=np.array([.15,.21,.09],np.float32)*(.35+1.3*noise(1.6))[...,None]*(.8+.4*noise(12))[...,None]; put('x_leaf',C(L,.95)); put('x_glow',(lambda c:(c.rect(0,0,1,1,(1,1,1),0,1,0,(1,1,1)),c)[1])(C(CON)))
names=list(K); assert len(names)<=64,len(names); A=np.zeros((2048,2048,3),np.float32); NN=A.copy(); M=A.copy(); E=A.copy()
for i,n in enumerate(names): y,x=(i//8)*N,(i%8)*N; q=(slice(y,y+N),slice(x,x+N)); c=K[n]; A[q]=c.a; NN[q]=c.n*.5+.5; M[q][...,1]=c.r; M[q][...,2]=c.m; M[q][...,0]=1; E[q]=c.e
S=lambda a,f,g=1:Image.fromarray((np.clip(a,0,1)**g*255).astype('uint8')).save(O+f,quality=93)
S(A,'a.jpg',.9); S(NN,'n.jpg'); S(M,'m.jpg'); S(E,'e.jpg'); import json; json.dump(names,open(O+'names.json','w')); print(len(names),'pieces')
f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',52); W2=['REPAIRS','ROOMS','HOT FOOD','PAWN','BATTERIES','CLINIC','WATER','NOODLES']; im=Image.new('RGB',(512,512)); d=ImageDraw.Draw(im)
for i,w in enumerate(W2): d.text((256,i*64+31),w,font=f,anchor='mm',fill=(255,255,255))
im.save(O+'sign.png')
for k in('asphalt','floor','dirt','grass'):
    for m in 'dn': shutil.copy(P+f'{k}_{m}.jpg',O+f'{k}_{m}.jpg')
Image.open(os.environ['TREE']).save(O+'tree.png')
