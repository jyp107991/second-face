"""A PAPER SKETCH, not the game's data: the Reach redrawn on the land of the American West (Northern California with Nevada behind it),
with every town, road and railway where the game has it now. Hidden places are left out. For the owner to judge before anything is built.
Use: python3 sketch_map.py <folder with places.json and roads.json> <picture to write>"""
import json,math,os,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter,zoom
from scipy.interpolate import splprep,splev
W,O=sys.argv[1:3]; J=lambda n:json.load(open(os.path.join(W,n),encoding='utf8'))
K=75; w,h=24*K,16*K; yy,xx=np.mgrid[0:h,0:w]; X=xx/K; Y=(h-yy)/K; rng=np.random.default_rng(7)
def noise(cell):
    n=rng.random((int(16/cell)+4,int(24/cell)+4)); z=zoom(n,(h/(n.shape[0]-3),w/(n.shape[1]-3)),order=3)[:h,:w]; return (z-z.mean())/z.std()
N1,N2,N3=noise(2.2),noise(.8),noise(.28); N=.6*N1+.3*N2+.15*N3
def curve(p,n=160):
    p=np.array(p,float); t,_=splprep(p.T,s=0,k=min(3,len(p)-1)); return np.array(splev(np.linspace(0,1,n),t)).T
def dist(p):
    d=np.full((h,w),99.)
    for a,b in zip(p[:-1],p[1:]):
        v=b-a; t=np.clip(((X-a[0])*v[0]+(Y-a[1])*v[1])/(v@v+1e-9),0,1); d=np.minimum(d,np.hypot(X-a[0]-t*v[0],Y-a[1]-t*v[1]))
    return d
ridge=lambda p,a,s:a*np.exp(-(dist(curve(p,40))/s)**2)*(1+.35*N2+.22*N3)
# --- the land -------------------------------------------------------------------------------------------------------------
soft=lambda p,a,s:a*np.exp(-(dist(curve(p,40))/s)**2)*(1+.12*N2+.05*N3)
DIV=[(19.6,7.3),(18.4,6.75),(16.8,7.75),(15.2,7.15),(13.4,6.95),(11.7,7.95),(9.9,7.05),(8.3,7.85),(6.6,7.1)]
sierra=soft([(22.6,16.2),(22.9,13.5),(23.0,11),(22.3,8.8),(21.6,7.4)],1.0,1.9)+soft([(20.4,16),(20.6,13.6),(20.3,10.6),(19.7,8.3)],.42,1.5)
coastS=ridge([(6.1,7.0),(6.5,5.6),(6.4,3.8),(6.9,2),(6.8,-.3)],.38,.62); coastN=ridge([(3.7,9.6),(3.2,11.4),(3.5,13.6),(3.1,16.2)],.36,.8)
north=ridge([(7.6,15.9),(11,15.4),(15,15.2),(19,14.9)],.34,1.2); divide=ridge(DIV,.2,.42)
basin=ridge([(18.5,6.4),(18.2,4.9),(18.5,4.1)],.28,.4)+ridge([(18.5,2.9),(18.2,1.5),(18.6,-.2)],.3,.42)+ridge([(14.0,3.4),(13.7,1.9),(14.2,.2)],.17,.33)
H=sierra+coastS+coastN+north+divide+basin+.035*N+.05
for cx,cy,r in [(20.6,5.2,.55),(21.9,3.9,.75),(20.9,2.3,.45),(22.6,1.6,.6),(20.1,1.2,.35),(22.9,5.6,.4),(21.6,.6,.3)]:
    d=np.hypot(X-cx,Y-cy)/r; H+=np.where(d<1,-.16*(1-d**2),.13*np.exp(-((d-1)/.28)**2))
coast=1.35+.28*np.sin(Y*1.1)+.22*np.sin(Y*2.3+1)+.12*N2; bay=((X-3.1-.25*(Y-7.45))/1.15)**2+((Y-7.45-.18*np.sin(X*2.6))/.72)**2+.2*N2+.13*N3; mouth=(np.abs(Y-7.05-.1*np.sin(X*3))<.2)&(X<2.6)
sea=(X<coast)|(bay<1)|mouth
# --- what grows there: rain comes from the west and the north and stops at the ranges ----------------------------------------
S=lambda v,a,b:np.clip((v-a)/(b-a),0,1)
wet=S(Y+.45*N1+.25*N2,9.9,11.9); dv=curve(DIV[::-1]); desert=S(np.interp(X,dv[:,0],dv[:,1])-Y+.1*N2,-.12,.25)*S(X-6.35+.15*N2,0,.5); shore=(1-S(X-5.4+.35*N1,0,.9))*(1-wet)
c=lambda *v:np.array(v,float); mix=lambda a,b,t:a*(1-t[...,None])+b*t[...,None]
im=np.ones((h,w,3))*c(191,178,104); im=mix(im,c(116,143,112),shore); im=mix(im,c(66,103,62),wet)
im=mix(im,c(206,172,118),desert); im=mix(im,c(224,214,186),desert*(1-S(X-12.2+.6*N1,0,1.6))*S(N2+.7,0,1.4))      # glass lies in sheets, not over a square
im=mix(im,c(98,86,82),desert*S(X-18.6+.35*N2,0,1.0)); im=mix(im,c(122,132,84),S(sierra,.16,.34)*(1-desert*.75)); im=mix(im,c(72,98,66),S(sierra,.32,.5)); im=mix(im,c(140,136,130),S(sierra,.58,.72)); im=mix(im,c(243,246,249),S(sierra+.02*N3,.74,.9))
for cx,cy,rx,ry in [(17.0,2.15,.95,.5),(12.35,2.75,.6,.4)]: im=mix(im,c(243,240,230),1-S(np.sqrt(((X-cx)/rx)**2+((Y-cy)/ry)**2)+.14*N2,.8,1.05))
R={'main':[(20.9,14.6),(18.6,14.3),(16,13.7),(13.2,13.9),(10.5,13.25)],'valley':[(21.2,10.5),(19.4,10.35),(17.2,9.85),(14.6,10.05),(12,9.7),(9.6,10.15),(7.4,9.5),(5.6,9.0),(4.75,8.45)],'feeder':[(20.9,12.6),(19.2,12.3),(17.4,11.4),(15.8,10.6),(14.6,10.05)]}
G=J('roads.json'); old=np.array(G['rivers'][0]['points'],float)/1000; old=old if old[0][1]>old[-1][1] else old[::-1]; old=old[old[:,1]>7.9]
rivers=[np.vstack([curve(R['main']),old,curve([old[-1],(4.45,8.1),(4.0,7.8)],20)]),curve(R['valley']),curve(R['feeder'])]
dry=[curve([(20.4,8.1),(19.2,7.0),(17.7,6.6),(16.9,5.6),(16.4,4.4),(17.35,3.4),(17.1,2.4)]),curve([(6.9,6.3),(8.6,6.75),(10.2,6.2),(11.05,6.4),(12.1,5.3),(12.5,4.1),(12.35,3.0)])]
green=np.minimum.reduce([dist(r[::8]) for r in rivers]); im=mix(im,c(112,140,78),(1-S(green+.12*N2,.12,.6))*(1-S(sierra,.45,.6))*(1-wet)*.85)
gy,gx=np.gradient(gaussian_filter(H,1.2)); im*=np.clip(1+(gx*-1+gy)*13,.5,1.35)[...,None]*(1+.03*N3)[...,None]
im[sea]=c(66,104,138); edge=gaussian_filter(sea.astype(float),7); im=np.where((sea&(edge<.8))[...,None],c(104,146,166),im)
img=Image.fromarray(np.clip(im,0,255).astype('uint8')); d=ImageDraw.Draw(img); P=lambda p:(p[0]*K,h-p[1]*K); line=lambda p,**k:d.line([P(q) for q in p],joint='curve',**k)
# --- fields on the American square grid, and the city's drowned suburbs --------------------------------------------------------
def fields(cx,cy,rx,ry,cols):
    for i in np.arange(cx-rx,cx+rx,.2):
        for j in np.arange(cy-ry,cy+ry,.2):
            q=((i+.1-cx)/rx)**2+((j+.1-cy)/ry)**2
            if q<1 and rng.random()>q*.75 and not sea[int(np.clip(h-(j+.1)*K,0,h-1)),int((i+.1)*K)]: a,b=P((i,j+.2)); d.rectangle([a,b,a+13,b+13],fill=cols[rng.integers(len(cols))])
crop=[(142,152,72),(120,142,66),(186,168,84),(158,134,82)]
for f in [(9.76,5.12,.8,.6),(12.9,9.35,1.5,.55),(9.9,9.6,1.2,.45),(7.5,9.0,.9,.45),(16.6,9.45,1.2,.4),(15.2,4.35,.55,.4)]: fields(*f,crop)
fields(4.0,4.6,1.75,1.75,[(150,146,146),(132,128,132),(168,160,152),(120,122,128)])
def dash(p,**k):
    for i in range(0,len(p)-3,6): line(p[i:i+4],**k)
for r in rivers: line(r,fill=(38,84,140),width=7)
for r in dry: dash(r,fill=(92,126,150),width=5)
PL=J('places.json')['places']; PL=[p for p in (PL.values() if isinstance(PL,dict) else PL) if not p['hidden']]
seen=lambda q:min(max(0,math.dist(q,p['centre'])-max(p['size'])/2) for p in PL)<400; km=lambda a:np.array(a,float)/1000
for r in G['roads']:
    if seen(r['points'][0]) and seen(r['points'][-1]): line(km(r['points']),fill=(108,58,40),width=3)
for r in G['rails']: line(km(r['points']),fill=(24,24,24),width=6); dash(km(r['points']),fill=(230,230,230),width=2)
size={'Meridian':17,'Halcyon':13,'Four Ways':12,'Ninebridge':12,'Shale':12,'Openfield':10,'Sawtown':10}
for p in PL:
    if p['kind']=='ruin': continue
    x,y=P(km(p['centre'])); s=size.get(p.get('name'),6); d.ellipse([x-s,y-s,x+s,y+s],fill=(196,38,38),outline='white',width=2)
F=lambda n,s:ImageFont.truetype(f'/usr/share/fonts/truetype/dejavu/DejaVuSans{n}.ttf',s); B,L,T=F('-Bold',31),F('',21),F('-Bold',21)
def region(x,y,n,s): a=P((x,y)); d.text(a,n,font=B,fill='white',stroke_width=4,stroke_fill=(20,20,20)); d.text((a[0],a[1]+38),s,font=L,fill='white',stroke_width=3,stroke_fill=(20,20,20))
region(12.6,15.4,'Northern Wet','as the redwood coast and Oregon'); region(12.3,11.55,'Rail Corridor','as the Central Valley'); region(19.0,15.75,'The Teeth','as the Sierra Nevada')
region(.2,1.95,'Drowned Shore','as San Francisco Bay\nand its delta, flooded'); region(7.6,2.0,'Glass Flats','as the Mojave'); region(14.45,1.75,'The Sallow','as Owens Valley, dry lake and all'); region(19.5,6.45,'Ashlands',"as Nevada's bomb-test craters")
for x,y,n in [(1.6,5.75,'Meridian'),(21.65,12.4,'Halcyon'),(12.5,8.4,'The Junction'),(11.3,6.75,'Ninebridge'),(9.0,4.45,'Openfield'),(13.9,4.75,'Shale'),(10.7,13.0,'Timber town'),(7.35,14.4,'The Dam'),(12.7,3.95,'The Sump'),(17.1,3.55,'Dry Wells')]: d.text(P((x,y)),n,font=T,fill=(255,236,190),stroke_width=3,stroke_fill=(30,20,20))
d.rectangle([0,h-40,w,h],fill=(20,20,20)); d.text((14,h-34),'SKETCH, NOT BUILT.   Blue: river.   Dashed blue: dry river, floods after storms.   White patches: salt flats.   Squares: fields, and suburbs round the city.',font=L,fill='white')
img.save(O,quality=90)
