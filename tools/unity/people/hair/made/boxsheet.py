"""boxsheet.py <seed> <out npz>: the strands of the box braids' sheet, flat, in mm (300 x 300): six boxes of the scalp and under them six of the hairline (hair combed in from the partings to
where the braid begins; toward the hairline is down), and seven braids with their loose ends on the right. Seen from above by sheet.py, colored by boxtone.py."""
import os,sys,numpy as np
TWIST=os.environ.get('STRAND')=='twist'      # two strands of coily hair wound round each other, where a braid has three
rng=np.random.default_rng(int(sys.argv[1])); PW=28.125; BW=11.71875; TOP=147.6; P=[];N=[];R=[]
def add(X,Y,Z,r): m=X.shape[1]; P.append(np.stack([X,Y,Z],-1).reshape(-1,3).astype('f4')); N.append(np.full(len(X),m)); R.append(np.broadcast_to(r,X.shape).astype('f4').ravel())
sm=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
def walk(n,m,k): a=rng.normal(size=(n,k)); x=np.linspace(0,k-1.001,m); i=x.astype(int); g=sm(x-i)[None]; return a[:,i]*(1-g)+a[:,i+1]*g
def plait(xc,A,rad,per,y0,y1,grow,tip,n):          # grow: thin at the hairline; tip: the end left loose
    y=np.arange(y0,y1,1.5); m=len(y); ph=rng.uniform(0,6.28); w=2*np.pi*(y+.8*np.sin(y/23+ph))/per; size=np.ones(m)
    if grow: size=.34+.66*sm((y+4)/46)
    for i in range(2 if TWIST else 3):
        a=w+2*np.pi*i/(2 if TWIST else 3); cx=A*np.sin(a); cz=.95*A*np.cos(a) if TWIST else .62*A*np.sin(2*a); q=rng.uniform(0,2*np.pi,(n,1)); r=rad*np.sqrt(rng.uniform(0,1,(n,1))); tw=q+y[None]*.10
        dx=r*np.cos(tw)+walk(n,m,m//5)*.16; dz=r*np.sin(tw)*.9; s0=1+15*rng.uniform(0,1,(n,1))**.8 if grow else np.full((n,1),-9.)      # (single hairs begin the row, over a centimeter)
        fr=np.zeros(m); 
        if tip: fr=np.clip((y-(y1-17))/17,0,1)
        sx=size*(1-.55*fr**2); X=xc+(cx*sx)[None]+dx*size*(1-.35*fr)+walk(n,m,m//4)*.8*fr; Z=2.2+(cz*size)[None]+dz*size+.0
        if TWIST: c_=2*np.pi*y[None]/rng.uniform(2.4,3.6,(n,1))+rng.uniform(0,6.28,(n,1)); X=X+.42*np.sin(c_); Z=Z+.42*np.cos(c_)      # every hair keeps its own coil
        rr=.062*np.where(y[None]>s0,1,0)*np.ones((n,1)); 
        if tip: rr=rr*(y[None]<y1-rng.uniform(0,1,(n,1))**1.6*13)
        add(X,np.broadcast_to(TOP-y,X.shape),Z,rr)
    k=int(1.3*(y1-y0)); s=np.linspace(0,1,7)[None]; yy=rng.uniform(y0+8,y1-10,(k,1)); L=rng.uniform(2.5,6.5,(k,1)); sg=rng.choice([-1,1],(k,1)); add(xc+sg*(rng.uniform(1,A+rad*.8,(k,1))+s*L*.32*rng.uniform(.2,1,(k,1))),TOP-yy-s*L+walk(k,7,3)*.3,4.6+0*s*L,.03*(1.1-s))      # short hairs that have worked loose
for row in range(2):
    for j in range(6):
        ox=-150+(j+.5)*PW; oy=150-(row+.5)*PW; gx,gy=rng.normal(0,.6),(-.70*PW/2 if row else rng.normal(0,.6)); n=3600; h=PW/2-.15; a=rng.uniform(-h,h,(n,1)); b=rng.uniform(-h,h,(n,1)); wob=.38+.24*np.sin(a*1.1+j)+.20*np.sin(b*1.7+2*j+row)      # the parting's edge is never ruled
        lim=h-wob; ok=(np.abs(a)<lim)&((b<lim)if row else(np.abs(b)<lim)); front=np.clip((b+h)/10.,0,1) if row else 1.; ok=ok&(rng.random((n,1))<front**1.9); s=np.linspace(0,1,12)[None]
        end=rng.uniform(0,2*np.pi,(n,1)); er=1.9*np.sqrt(rng.uniform(0,1,(n,1))); ex,ey=gx+er*np.cos(end),gy+er*np.sin(end); d=np.hypot(ex-a,ey-b); bow=rng.normal(0,.05,(n,1))*d; k=np.sin(np.pi*s)*bow
        X=a+(ex-a)*s-(ey-b)/np.maximum(d,.1)*k; Y=b+(ey-b)*s+(ex-a)/np.maximum(d,.1)*k; Z=.12+2.3*s**1.7*np.clip(1-d/40,.4,1)+rng.uniform(0,.35,(n,1)); add(ox+X,oy+Y,Z,.060*(.8+.2*np.clip(s*5,0,1))*ok)
        if row:                                   # the short soft hair before the hairline, laid every way
            m=230; a=rng.uniform(-h,h,(m,1)); L_=rng.uniform(2.,6.5,(m,1)); t0=rng.normal(np.pi/2,.55,(m,1))+.5*np.sign(a-gx)*-1; cv=rng.normal(0,.9,(m,1)); s=np.linspace(0,1,8)[None]; q=t0+cv*s; b=-h+rng.uniform(0,1.,(m,1))**1.5*4.; X=a+L_*np.cumsum(np.cos(q),1)/8; Y=b+L_*np.cumsum(np.sin(q),1)/8; add(ox+np.clip(X,-h,h),oy+Y,1.2+0*X,.030*(1.1-s))
for j in range(7): plait(-150+576/1024*300+(j+.5)*BW,2.35 if TWIST else 2.6,2.5 if TWIST else 2.3,(20. if TWIST else 15.5)+(j%4)*.6,0,294,False,True,300 if TWIST else 230)
P=np.concatenate(P);N=np.concatenate(N);R=np.concatenate(R); np.savez(sys.argv[2],P=P,N=N,R=R,half=150.); print('strands',len(N),'points',len(P))
