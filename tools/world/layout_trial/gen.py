import os
import json,math,random,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from scipy.ndimage import gaussian_filter as gf, distance_transform_edt as edt
OUT=os.environ['OUT'].rstrip('/')+'/'; Q=4; PX=14
def smooth(p,n=10):
    p=[np.array(a,float) for a in p]; p=[2*p[0]-p[1]]+p+[2*p[-1]-p[-2]]; o=[]
    for i in range(1,len(p)-2):
        a,b,c,d=p[i-1:i+3]
        for k in range(n):
            t=k/n; o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return np.array(o+[p[-2]])
class Site:
    def __init__(s,name,W,D,seed):
        s.name,s.W,s.D=name,W,D; s.r=random.Random(seed); s.n=np.random.default_rng(seed); s.b=[]; s.p=[]; s.ways=[]; s.occ=Image.new('L',(W*Q,D*Q),0); s.areas=[]; s.h=np.zeros((D+1,W+1)); s.base=(150,132,104)
    def noise(s,k,shape): a=gf(s.n.standard_normal(shape),k,mode='wrap'); return a/(np.abs(a).max()+1e-9)
    def y(s,x,z): return float(s.h[int(np.clip(round(z),0,s.D)),int(np.clip(round(x),0,s.W))])
    def way(s,pts,w,kind,side=0,bend=True):
        c=smooth(pts) if bend else np.array(pts,float); s.ways.append((c,w,kind,side)); d=ImageDraw.Draw(s.occ); d.line([tuple(q*Q) for q in c],fill=255,width=int((w+2*side)*Q),joint='curve')
        for q in c: r=(w/2+side)*Q; d.ellipse([q[0]*Q-r,q[1]*Q-r,q[0]*Q+r,q[1]*Q+r],fill=255)
        return c
    def area(s,poly,kind,block=True):
        s.areas.append((poly,kind)); 
        if block: ImageDraw.Draw(s.occ).polygon([(x*Q,z*Q) for x,z in poly],fill=255)
    def quad(s,x,z,w,d,a,grow=0):
        c,n=math.cos(a),math.sin(a); return [((x+c*i-n*j)*Q,(z+n*i+c*j)*Q) for i,j in((-w/2-grow,-d/2-grow),(w/2+grow,-d/2-grow),(w/2+grow,d/2+grow),(-w/2-grow,d/2+grow))]
    def free(s,x,z,w,d,a,grow=0,edge=1):
        q=s.quad(x,z,w,d,a,grow)
        if any(not(edge*Q<=u<=(s.W-edge)*Q and edge*Q<=v<=(s.D-edge)*Q) for u,v in q): return False
        x0,x1=int(min(u for u,_ in q)),int(max(u for u,_ in q))+1; z0,z1=int(min(v for _,v in q)),int(max(v for _,v in q))+1
        m=Image.new('L',(x1-x0,z1-z0),0); ImageDraw.Draw(m).polygon([(u-x0,v-z0) for u,v in q],fill=255); return not((np.array(m)>0)&(np.array(s.occ.crop((x0,z0,x1,z1)))>0)).any()
    def build(s,x,z,w,d,a,h,kind,front=0,**k):
        ImageDraw.Draw(s.occ).polygon(s.quad(x,z,w,d,a),fill=255); s.b.append(dict(x=x,z=z,w=w,d=d,a=a,h=h,k=kind,y=s.y(x,z),f=front,s=s.r.random(),**k))
    def prop(s,k,x,z,a=0,sc=1,c=0,mark=0):
        s.p.append(dict(k=k,x=x,z=z,a=a,s=sc,c=c or s.r.random(),y=s.y(x,z)))
        if mark: ImageDraw.Draw(s.occ).ellipse([(x-mark)*Q,(z-mark)*Q,(x+mark)*Q,(z+mark)*Q],fill=255)
    def walk(s,c):
        L=np.r_[0,np.cumsum(np.hypot(*np.diff(c,axis=0).T))]
        def at(t): x,z=np.interp(t,L,c[:,0]),np.interp(t,L,c[:,1]); x2,z2=np.interp(min(t+1,L[-1]),L,c[:,0]),np.interp(min(t+1,L[-1]),L,c[:,1]); x1,z1=np.interp(max(t-1,0),L,c[:,0]),np.interp(max(t-1,0),L,c[:,1]); return x,z,math.atan2(z2-z1,x2-x1)
        return L[-1],at
    def front(s,c,off,w,d,h,kind,gap=.1,gaps=(1.6,2.6),jit=0,sides=(1,-1),t0=0,t1=1e9,back=(0,0),**k):
        L,at=s.walk(c)
        for sd in sides:
            t=t0
            while t<min(L,t1):
                ww=s.r.uniform(*w); x,z,a=at(min(t+ww/2,L)); sb=s.r.uniform(*back); ok=False
                for f in(1,.75,.55):
                    dd=s.r.uniform(*d)*f; e=off+sb+dd/2+.05; X,Z=x-math.sin(a)*sd*e,z+math.cos(a)*sd*e; A=a+(math.pi if sd<0 else 0)+s.r.uniform(-jit,jit)
                    if s.free(X,Z,ww-.1,dd-.1,A,-.15): s.build(X,Z,ww-.05,dd,A,s.r.choice(h) if isinstance(h,list) else s.r.uniform(*h),kind,1,**k); ok=True; break
                t+=ww+(s.r.uniform(*gaps) if s.r.random()<gap else 0) if ok else 1.2
    def infill(s,n,w,d,h,kind,grow=.8,**k):
        for _ in range(n):
            x,z=s.r.uniform(2,s.W-2),s.r.uniform(2,s.D-2); q=min(s.b,key=lambda b:(b['x']-x)**2+(b['z']-z)**2); a=q['a']+s.r.choice((0,math.pi/2)); ww,dd=s.r.uniform(*w),s.r.uniform(*d)
            if s.free(x,z,ww,dd,a,grow): s.build(x,z,ww,dd,a,s.r.uniform(*h),kind,**k)
    def along(s,c,off,step,k,sides=(1,-1),jit=0,sc=(1,1),clear=0,t0=0,t1=1e9,turn=0,keep=1):
        L,at=s.walk(c)
        for sd in sides:
            t=t0
            while t<min(L,t1):
                x,z,a=at(t); X,Z=x-math.sin(a)*sd*off+s.r.uniform(-jit,jit),z+math.cos(a)*sd*off+s.r.uniform(-jit,jit)
                if 1<X<s.W-1 and 1<Z<s.D-1 and s.r.random()<keep and (not clear or s.free(X,Z,clear,clear,a)): s.prop(k,X,Z,a+(math.pi if sd<0 else 0)+turn,s.r.uniform(*sc),mark=clear/2)
                t+=step
    def paint(s):
        w,d=s.W*PX,s.D*PX; big,mid,fine=(s.noise(k,(d//2,w//2)) for k in(40,9,1.2)); up=lambda a:np.kron(a,np.ones((2,2),np.float32))[:d,:w].astype(np.float32); big,mid,fine=up(big),up(mid),up(fine)
        C={'dirt':(158,132,98),'sand':(186,162,122),'grass':(104,116,66),'lawn':(96,132,62),'asphalt':(74,74,76),'cobble':(118,110,102),'walk':(142,138,130),'pale':(206,200,188),'marble':(226,221,210),'path':(176,150,112),'gravel':(168,160,146),'water':(52,84,86),'mud':(112,92,70),'square':(134,122,108),'soil':(96,74,54),'rubble':(140,130,116),'floor':(150,142,130)}
        I=np.array(s.base,np.float32)*(1+.10*big[...,None]+.10*mid[...,None]+.07*fine[...,None]); 
        def lay(m,col,soft,rough):
            nonlocal I
            if not m.any(): return
            r,c=np.where(m.any(1))[0],np.where(m.any(0))[0]; e=int(max(soft,.14)*PX*3)+2; q=(slice(max(r[0]-e,0),r[-1]+e),slice(max(c[0]-e,0),c[-1]+e)); M,F,G=mid[q],fine[q],big[q]
            a=gf(m[q].astype(np.float32),max(soft,.11)*PX,truncate=2.5)+rough*(M*.6+F*.4); a=np.clip((a-.5)*(3.6 if soft<.2 else 3)+.5,0,1)[...,None]; I[q]=I[q]*(1-a)+a*np.array(col,np.float32)*(1+.05*G+.07*M+.06*F)[...,None]
        def mask(f): im=Image.new('L',(w,d),0); f(ImageDraw.Draw(im)); return np.array(im,np.float32)/255>.5
        def line(g,c,wd): 
            g.line([tuple(q*PX) for q in c],fill=255,width=max(1,int(wd*PX)),joint='curve')
            for q in (c[0],c[-1]): r=wd*PX/2; g.ellipse([q[0]*PX-r,q[1]*PX-r,q[0]*PX+r,q[1]*PX+r],fill=255)
        nat=('dirt','path','sand','grass','mud','gravel','soil')
        for poly,k in s.areas: lay(mask(lambda g:g.polygon([(x*PX,z*PX) for x,z in poly],fill=255)),C[k],.5 if k in nat else .08,.35 if k in nat else .04)
        if s.b and s.name in('shale_new','wild_new'):  # trodden ground round every house
            lay(mask(lambda g:[g.polygon([(u/Q*PX,v/Q*PX) for u,v in s.quad(b['x'],b['z'],b['w'],b['d'],b['a'],1.1)],fill=255) for b in s.b]),C['dirt'],.9,.4)
        for c,wd,k,sd in s.ways:
            if sd: lay(mask(lambda g:line(g,c,wd+2*sd)),C['marble'] if k=='pale' else C['walk'],.06,.02)
        for c,wd,k,sd in sorted(s.ways,key=lambda w:w[2] not in('cobble','mud','path')):
            m=mask(lambda g:line(g,c,wd)); lay(m,C[k],(.45 if wd<3 else .7) if k in nat else .06,.45 if k in nat else .05)
            if k in('dirt','mud') and wd>3:
                L,at=s.walk(c)
                for o in(-.8,.8): lay(mask(lambda g:line(g,np.array([(lambda q:(q[0]-math.sin(q[2])*o,q[1]+math.cos(q[2])*o))(at(t)) for t in np.arange(0,L,2)]),.35)),C['mud'],.12,.5)
            if k=='asphalt' and wd>7:
                L,at=s.walk(c)
                for t in np.arange(2,L-2,5): lay(mask(lambda g:line(g,np.array([at(t)[:2],at(t+2.2)[:2]]),.14)),(176,164,120),.02,.3)
        built=np.zeros((d,w),bool)
        built=mask(lambda g:[g.polygon([(u/Q*PX,v/Q*PX) for u,v in s.quad(b['x'],b['z'],b['w'],b['d'],b['a'])],fill=255) for b in s.b]); ao=np.exp(-edt(~built)/PX/1.1)[...,None]; I*=1-.42*ao   # grime and shade at the foot of walls
        Image.fromarray(np.clip(I,0,255).astype('uint8')).save(OUT+s.name+'.png'); json.dump(dict(name=s.name,W=s.W,D=s.D,b=s.b,p=s.p,h=[[round(float(v),2) for v in r] for r in s.h[::2,::2]]),open(OUT+s.name+'.json','w'))
        print(s.name,'houses',len(s.b),'built %.0f%%'%(built.mean()*100),'things',len(s.p),'ways %.0f m'%sum(s.walk(c)[0] for c,*_ in s.ways))
rot=lambda x,z,a,u,v:(x+math.cos(a)*u-math.sin(a)*v,z+math.sin(a)*u+math.cos(a)*v)
# ---- 1. Old Market: a poor, crowded trading quarter
def market():
    s=Site('market_new',150,112,4); s.base=(112,106,98)
    A=s.way([(0,66),(28,60),(52,66),(84,58),(116,64),(150,54)],6,'asphalt',1.5)
    B=s.way([(40,0),(43,18),(36,36),(41,62)],3.4,'cobble',.7); C=s.way([(104,112),(98,92),(103,76),(100,61)],3.4,'cobble',.7); E=s.way([(112,0),(106,16),(114,34),(108,62)],3.4,'cobble',.7)
    sq=[(58,29),(78,25),(85,36),(79,47),(62,47),(56,38)]; s.area(sq,'square')
    L=[s.way(p,2.6,'cobble') for p in ([(43,18),(56,21),(70,12),(92,15),(107,17)],[(39,38),(47,35),(55,36)],[(86,36),(96,32),(113,33)],[(70,49),(72,58)],[(0,26),(16,30),(26,24),(38,30)],[(16,112),(20,94),(14,78),(17,62)],[(18,92),(38,96),(54,88),(76,94),(98,92)],[(56,88),(60,76),(56,66)],[(112,40),(130,38),(150,24)],[(101,82),(120,86),(134,80),(150,86)],[(128,60),(131,72),(126,84)])]
    al=[s.way(p,1.4,'mud') for p in ([(22,26),(20,12),(26,0)],[(70,12),(68,0)],[(76,94),(80,112)],[(38,96),(40,112)],[(80,94),(82,78),(78,62)],[(130,38),(128,22),(134,0)],[(38,96),(36,80),(38,66)],[(120,86),(118,112)],[(134,80),(140,66),(138,58)],[(92,15),(94,32)])]
    s.build(70,37,11,11,.35,25,'tower'); 
    st=[6.4,9.6,9.6,12.8,16,19.2]; s.front(A,4.6,(7,13),(9,13),st+[22.4],'city',.12); s.front(np.array(sq+[sq[0]],float),.1,(6,10),(7,11),st,'city',.12,sides=(-1,))
    for c in(B,C,E): s.front(c,2.5,(6,10),(7,11),st,'city',.12)
    for c in L: s.front(c,1.35,(5,9),(6,9),[6.4,6.4,9.6,12.8],'city',.15)
    for c in al: s.front(c,.75,(4,7),(4,8),[3.2,6.4,9.6],'city',.2)
    s.infill(1500,(3.5,7),(3.5,6),(2.8,6.4),'shed',.35)
    for i,(rx,rz) in enumerate(((60,30),(64,29),(76,28),(80,33),(59,35),(59,40),(62,45),(67,46.5),(73,46.5),(79,44),(82,39))): s.prop('stall',rx,rz,.35+s.r.uniform(-.15,.15)+(math.pi/2 if i in(4,5,10) else 0),1)
    s.along(A,3.7,4.2,'stall',(1,),t0=44,t1=102,keep=.7,sc=(.6,.7)); s.along(A,4.1,3.6,'junk',(-1,),keep=.4,sc=(.6,.9)); s.along(A,3.3,17,'lamp'); s.along(B,2.1,5,'junk',keep=.4,sc=(.6,.9)); s.along(E,2.1,5,'junk',keep=.4,sc=(.6,.9)); s.along(C,1.9,6,'stall',(1,),sc=(.5,.55),keep=.4); s.along(B,2.2,13,'lamp',(1,)); s.along(E,2.2,13,'lamp',(1,)); s.along(C,2.2,13,'lamp',(1,))
    for c in L: s.along(c,1,5,'junk',keep=.45,sc=(.6,.9))
    for c in L[:7]: s.along(c,0,9,'wire',(1,),keep=.8)
    s.along(A,0,14,'wire',(1,)); s.along(B,0,8,'wire',(1,))
    for x,z,a in((20,63.5,-.2),(60,63,-.05),(94,59.3,.1),(132,61,-.25)): s.prop('car',x,z,a)
    s.paint()
# ---- 2. Halcyon: a wealthy quarter: an axis, a crescent, a park, houses on one side and trade on the other
def rich():
    s=Site('rich_new',150,112,7); s.base=(98,130,66); cx,cz=75,42
    ring=[(cx+27*math.cos(t),cz+19*math.sin(t)) for t in np.linspace(0,2*math.pi,49)]
    s.area([(cx+24*math.cos(t),cz+16*math.sin(t)) for t in np.linspace(0,2*math.pi,40)],'lawn'); R=s.way(ring,4.4,'pale',1.5,False)
    bl=s.way([(75,62),(75,112)],12,'marble',0,False); s.way([(72.2,62),(72.2,112)],2.6,'pale',0,False); s.way([(77.8,62),(77.8,112)],2.6,'pale',0,False); s.area([(73.9,66),(76.1,66),(76.1,110),(73.9,110)],'lawn')
    X=s.way([(0,86),(69,86)],4,'pale',1.2,False); Y=s.way([(81,86),(150,86)],4,'pale',1.6,False); W1=s.way([(0,46),(20,42),(47,42)],4,'pale',1.2); E1=s.way([(103,42),(130,42),(150,46)],4,'pale',1.6); N=s.way([(30,42),(26,64),(28,86)],4,'pale',1.2); M=s.way([(122,42),(122,86)],4,'pale',1.6,False)
    for p in ([(cx-24,cz),(cx+24,cz)],[(cx,cz-16),(cx,cz+16)]): s.way(p,2.4,'gravel',0,False)
    s.way([(cx+13*math.cos(t),cz+9*math.sin(t)) for t in np.linspace(0,2*math.pi,33)],1.8,'gravel',0,False)
    s.build(75,8.5,54,13,0,17,'grand',1); s.prop('dome',75,8.5); s.area([(46,16),(104,16),(104,21),(46,21)],'marble',True)
    s.prop('pool',cx,cz,0,1); s.prop('statue',cx,cz)
    arc=np.array(ring); s.front(arc[2:16],3.9,(7.4,7.8),(10,10.5),[12.8],'terrace',0,sides=(-1,)); s.front(arc[9:23],3.9,(7.4,7.8),(10,10.5),[12.8],'terrace',0,sides=(-1,))
    s.front(bl,6.2,(13,15),(12,13),[16,16,19.2],'palace',.0,t0=3,t1=18); s.front(bl,6.2,(13,15),(11,12),[16,19.2],'palace',.0,t0=31)
    s.front(E1,3.7,(9,12),(11,13),[9.6,12.8],'arcade',.05); s.front(M,3.7,(9,12),(11,13),[9.6,12.8],'arcade',.05); s.front(Y,3.7,(9,12),(11,13),[9.6,12.8,12.8],'arcade',.05)
    for c in(W1,X,N): s.front(c,3.3,(10,13),(8,10),[6.4,7.4],'villa',1,(3.5,5),back=(3.4,4.2))
    for t in np.linspace(0,2*math.pi,33)[:-1]: s.prop('tree',cx+21*math.cos(t),cz+13.6*math.sin(t),0,.8)
    s.along(bl,4.9,6,'tree',sc=(.6,.65)); s.along(bl,0,4,'hedge',(1,),t0=5); s.along(bl,5.6,12,'lamp'); 
    for c,o in((X,2.7),(W1,2.7),(E1,3),(M,3),(Y,3),(N,2.7)): s.along(c,o,8,'tree',sc=(.55,.65)); s.along(c,o,16,'lamp',t0=4)
    for b in [b for b in s.b if b['k']=='villa']:
        a=b['a']
        for u in np.arange(-b['w']/2-2,b['w']/2+2.1,2):
            if abs(u)>1.2: s.prop('hedge',*rot(b['x'],b['z'],a,u,-(b['d']/2+3.6)),a)
        for u,v in((-b['w']/2-1.5,-b['d']/2-1.4),(b['w']/2+1.5,b['d']/2+1.5)): s.prop('tree',*rot(b['x'],b['z'],a,u,v),0,s.r.uniform(.6,.85))
    s.along(np.array([(48,18.5),(102,18.5)],float),0,6,'hedge',(1,)); s.along(arc,3.1,5,'bench',(1,),keep=.5); s.paint()
# ---- 3. Shale: a poor town that grew round its well
def shale():
    s=Site('shale_new',140,108,11); s.base=(176,152,114); g=np.mgrid[0:109,0:141]; s.h=2.2*np.sin(g[1]/31+.6)*np.cos(g[0]/27)+.5*s.noise(6,(109,141))
    wash=smooth([(0,92),(26,84),(48,92),(74,86),(98,96),(140,88)]); dist=np.min(np.hypot(g[1][...,None]-wash[:,0],g[0][...,None]-wash[:,1]),-1); s.h-=2.4*np.exp(-(dist/4.5)**2)
    s.way([tuple(q) for q in wash[::6]],7,'sand')
    A=s.way([(0,40),(24,46),(46,40),(66,50),(92,44),(116,30),(140,28)],5,'dirt'); B=s.way([(66,50),(60,66),(66,86),(60,108)],3.6,'dirt'); C=s.way([(46,40),(44,22),(54,8),(52,0)],3.2,'dirt')
    s.area([(58,40),(72,38),(80,46),(76,56),(62,58),(55,50)],'dirt')
    F=[s.way(p,1.1,'path') for p in ([(24,46),(28,60),(44,64),(60,66)],[(44,22),(58,26),(72,38)],[(80,50),(92,62),(86,76),(66,80)],[(92,44),(100,58),(92,62)],[(100,58),(118,60),(126,46),(120,31)],[(28,60),(18,70),(24,82)],[(54,10),(76,14),(90,24),(98,40)],[(12,43),(14,24),(28,16),(44,22)],[(66,50),(56,34),(58,26)],[(118,60),(116,76),(96,92)])]
    s.build(68,48,4.2,4.2,.2,9.5,'tank'); 
    s.front(A,2.7,(6,10),(5.5,7.5),(3,4.6),'shack',.45,(.8,2.6),.09,t0=36,t1=92,back=(0,.9)); s.front(B,2,(5,8),(5,7),(2.7,3.6),'shack',.9,(2,5),.14,t1=26,back=(.2,1.5)); s.front(C,1.9,(5,8),(4.5,6.5),(2.7,3.6),'shack',.9,(2,6),.16,t1=30,back=(.3,2))
    for c in F: s.front(c,.9,(4,6.5),(4,5.5),(2.4,3.2),'shack',1,(2.6,8),.35,back=(.4,2.2))
    s.front(A,2.8,(5,7),(5,6),(2.5,3.2),'shack',1,(9,18),.2,back=(1,4)); 
    for b in list(s.b):
        if b['k']!='shack' or s.r.random()<.35: continue
        x,z=rot(b['x'],b['z'],b['a'],s.r.uniform(-1.5,1.5),b['d']/2+2.6)
        if s.free(x,z,5,4,b['a'],-.2): s.prop('garden' if s.r.random()<.5 else 'yard',x,z,b['a'],1,mark=2)
    s.infill(260,(2,3.2),(2,2.8),(2,2.5),'shed',.8)
    for _ in range(170):
        x,z=s.r.uniform(2,138),s.r.uniform(2,106)
        if s.free(x,z,1,1,0,.3): s.prop(s.r.choice(('bush','bush','bush','rock','rock','drytree') if min(x,140-x,z,108-z)<24 else ('junk','bush')),x,z,s.r.uniform(0,6),s.r.uniform(.5,1.2),mark=.8)
    for q in wash[::3]: s.prop('rock',q[0]+s.r.uniform(-4,4),q[1]+s.r.choice((-1,1))*s.r.uniform(3,4.6),s.r.uniform(0,6),s.r.uniform(.3,.9))
    s.prop('bridge',64.6,87.3,math.pi/2); s.along(A,3.1,15,'pole',(1,)); s.along(A,3.2,6,'junk',t0=40,t1=92,keep=.5); 
    for x,z,a in((72,53,.4),(62,54,1.1),(76,43,-.3)): s.prop('stall',x,z,a,.8)
    s.paint()
# ---- 4. Open country: a path up a creek to one house
def wild():
    s=Site('wild_new',130,100,3); s.base=(134,124,82); g=np.mgrid[0:101,0:131]; creek=smooth([(0,70),(20,62),(34,68),(52,54),(70,58),(84,42),(104,40),(130,22)]); d=np.min(np.hypot(g[1][...,None]-creek[:,0],g[0][...,None]-creek[:,1]),-1)
    s.h=7*(1-np.exp(-(d/26)**2))*(.75+.35*np.sin(g[1]/19)+.25*np.cos(g[0]/15))+.7*s.noise(4,(101,131))-1.4*np.exp(-(d/2.6)**2)
    ImageDraw.Draw(s.occ).line([tuple(q*Q) for q in creek],fill=255,width=int(5*Q)); 
    s.area([(q[0]+(5+2*math.sin(i/3))*k*.3,q[1]+(6+2.5*math.sin(i/4))*k) for k in(1,-1) for i,q in list(enumerate(creek))[::k]],'grass',False); s.way([tuple(q) for q in creek[::5]],3.2,'gravel'); s.way([tuple(q) for q in creek[::5]],1.7,'water')
    P=s.way([(0,84),(16,76),(26,78),(40,64),(46,50),(60,46),(74,50),(80,60),(94,54),(108,56),(130,44)],1.7,'path'); s.way([(60,46),(58,32),(68,20),(64,0)],1,'path'); s.way([(94,54),(100,68),(96,76)],1.2,'path')
    s.area([(88,72),(104,70),(108,82),(96,88),(86,82)],'dirt',False); s.build(97,79.5,8,6,.35,3.2,'shack',1); s.build(105,75,3,3,.9,2.3,'shed'); s.prop('garden',90,77,.35,1,mark=2.4)
    f=s.noise(7,(101,131)); 
    for _ in range(2600):
        x,z=s.r.uniform(1,129),s.r.uniform(1,99); near=d[int(z),int(x)]; k=f[int(z),int(x)]; pr=.9*math.exp(-((near-6)/5)**2)*(k>-.25)+.5*(k>.32)
        if s.r.random()<pr and s.free(x,z,1.6,1.6,0,.2): s.prop('pine' if near>13 else 'tree',x,z,s.r.uniform(0,6),s.r.uniform(.55,1.15),mark=1.1)
        elif s.r.random()<.22 and s.free(x,z,1,1,0,.1): s.prop('rock' if k<-.35 else 'bush',x,z,s.r.uniform(0,6),s.r.uniform(.35,1.25) if k<-.35 else s.r.uniform(.4,.8),mark=.7)
    s.prop('log',47,57.5,1.2); s.prop('fire',78,55,0); s.paint()
# ---- today's maps in the same plain style
def today(mid,name,city):
    R=os.environ['CONTENT'].rstrip('/')+'/'; J=lambda n:json.load(open(R+n+'.json',encoding='utf8')); m=J('maps').get(mid) or J('ruins')['maps'][mid]; L=m['layout']; lg=m['legend']; H,W=len(L),max(map(len,L)); s=Site(name,W*2,H*2,5)
    col={'sand':'sand','dirt':'dirt','rubble':'rubble','concrete':'walk','asphalt':'asphalt','metal':'cobble','tile':'floor','wood':'dirt','grate':'cobble','grass':'grass','water':'water'}; D=lambda c:lg.get(c) if isinstance(lg.get(c),dict) else {}
    wall=np.array([[bool(D(c).get('wall')) for c in r.ljust(W)] for r in L]); rim=np.array([[D(c).get('wall')=='rock' for c in r.ljust(W)] for r in L])
    for y,r in enumerate(L):
        x=0
        while x<len(r):
            e=x
            while e<len(r) and r[e]==r[x]: e+=1
            f=D(r[x]).get('floor') or r[x]; s.areas.append(([(x*2,y*2),(e*2,y*2),(e*2,y*2+2),(x*2,y*2+2)],col.get(f,'water' if 'water' in json.dumps(lg.get(r[x],'')) else 'walk' if city else 'dirt'))); x=e
    F=~wall; Pd=np.pad(wall,1,constant_values=True); nar=F&((Pd[1:-1,:-2]&Pd[1:-1,2:])|(Pd[:-2,1:-1]&Pd[2:,1:-1])); G=F&~nar; seen=np.zeros_like(G); regs=[]
    for y in range(H):
        for x in range(W):
            if G[y,x] and not seen[y,x]:
                st=[(y,x)]; seen[y,x]=True; reg=[]
                while st:
                    a,b=st.pop(); reg.append((a,b))
                    for i,j in((a+1,b),(a-1,b),(a,b+1),(a,b-1)):
                        if 0<=i<H and 0<=j<W and G[i,j] and not seen[i,j]: seen[i,j]=True; st.append((i,j))
                regs.append(reg)
    regs.sort(key=len,reverse=True); done=np.zeros_like(wall)
    for r in regs[1:]:
        if len(r)<4 or len(r)>420: continue
        y0,y1,x0,x1=min(a for a,_ in r)-1,max(a for a,_ in r)+1,min(b for _,b in r)-1,max(b for _,b in r)+1
        if done[max(y0,0):y1+1,max(x0,0):x1+1].mean()>.3: continue
        done[max(y0,0):y1+1,max(x0,0):x1+1]=True; s.build(x0+x1+1,y0+y1+1,(x1-x0+1)*2,(y1-y0+1)*2,0,9.6 if city==1 else 6.4 if city else 3,'city' if city==1 else 'terrace' if city else 'shack')
    for y in range(H):
        for x in range(W):
            if wall[y,x] and not done[y,x] and not rim[y,x] and 0<y<H-1 and 0<x<W-1: s.build(x*2+1,y*2+1,2,2,0,D(L[y][x]).get('wallHeight',2.6) if D(L[y][x]).get('wallHeight',2.6)>1.4 else 1,'wall')
    for p in m['props']: s.prop({'tree':'tree','lamp':'lamp','stall':'stall','tent':'stall','planter':'hedge','rock':'rock'}.get(p['kind'],'junk'),p['x']*2+1,p['y']*2+1,(p.get('rot') or 0)*math.pi/2,1)
    for l in m.get('lights') or []: s.prop('lamp',l['x']*2+1,l['y']*2+1)
    s.paint()
J={'market':market,'rich':rich,'shale':shale,'wild':wild,'n1':lambda:today('md_market','market_now',1),'n2':lambda:today('hc_terrace','rich_now',2),'n3':lambda:today('shale','shale_now',0),'n4':lambda:today('ruin_sl_03','wild_now',0)}
for k in sys.argv[1:]: J[k]()
