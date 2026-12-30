"""rowsheet.py <seed> <out npz>: the strands of the cornrows' sheet, flat, in mm (300 x 300): six rows side by side (hair combed off its parting, back and in, taken up by a three-strand braid),
then four free braids with their loose ends. Down the sheet is back along the head; the hairline is at the top. Seen from above by sheet.py, colored by rowtone.py."""
import sys,numpy as np
rng=np.random.default_rng(int(sys.argv[1])); HW=12.4; PW=28.125; BW=11.71875; TOP=147.6; P=[];N=[];R=[]
def add(X,Y,Z,r): m=X.shape[1]; P.append(np.stack([X,Y,Z],-1).reshape(-1,3).astype('f4')); N.append(np.full(len(X),m)); R.append(np.broadcast_to(r,X.shape).astype('f4').ravel())
sm=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
def walk(n,m,k): a=rng.normal(size=(n,k)); x=np.linspace(0,k-1.001,m); i=x.astype(int); g=sm(x-i)[None]; return a[:,i]*(1-g)+a[:,i+1]*g
def plait(xc,A,rad,per,y0,y1,grow,tip,n):          # grow: thin at the hairline; tip: the end left loose
    y=np.arange(y0,y1,1.5); m=len(y); ph=rng.uniform(0,6.28); w=2*np.pi*(y+.8*np.sin(y/23+ph))/per; size=np.ones(m)
    if grow: size=.34+.66*sm((y+4)/46)
    for i in range(3):
        a=w+2*np.pi*i/3; cx=A*np.sin(a); cz=.62*A*np.sin(2*a); q=rng.uniform(0,2*np.pi,(n,1)); r=rad*np.sqrt(rng.uniform(0,1,(n,1))); tw=q+y[None]*.10
        dx=r*np.cos(tw)+walk(n,m,m//5)*.16; dz=r*np.sin(tw)*.9; s0=1+15*rng.uniform(0,1,(n,1))**.8 if grow else np.full((n,1),-9.)      # (single hairs begin the row, over a centimeter)
        fr=np.zeros(m); 
        if tip: fr=np.clip((y-(y1-17))/17,0,1)
        sx=size*(1-.55*fr**2); X=xc+(cx*sx)[None]+dx*size*(1-.35*fr)+walk(n,m,m//4)*.8*fr; Z=2.2+(cz*size)[None]+dz*size+.0
        rr=.062*np.where(y[None]>s0,1,0)*np.ones((n,1)); 
        if tip: rr=rr*(y[None]<y1-rng.uniform(0,1,(n,1))**1.6*13)
        add(X,np.broadcast_to(TOP-y,X.shape),Z,rr)
    k=int(1.3*(y1-y0)); s=np.linspace(0,1,7)[None]; yy=rng.uniform(y0+8,y1-10,(k,1)); L=rng.uniform(2.5,6.5,(k,1)); sg=rng.choice([-1,1],(k,1)); add(xc+sg*(rng.uniform(1,A+rad*.8,(k,1))+s*L*.32*rng.uniform(.2,1,(k,1))),TOP-yy-s*L+walk(k,7,3)*.3,4.6+0*s*L,.03*(1.1-s))      # short hairs that have worked loose
for j in range(6):
    xc=-150+(j+.5)*PW; n=11000; s=np.linspace(0,1,11)[None]
    y0=rng.uniform(-1.5,296,(n,1)); front=np.clip((y0+1.5)/10,0,1); keep=rng.random((n,1))<.42+.58*front; sg=rng.choice([-1,1],(n,1)); rt=rng.uniform(0,1,(n,1))**1.5; edge_=HW-.45+.22*np.sin(y0*.9+j)+.14*np.sin(y0*2.3+2*j)
    x0=edge_+(4.0-edge_)*rt*.93; run=rng.uniform(9,14,(n,1))*(1-.45*rt); lobe=5.8; y1=y0+run; y1=y1+(np.round((y1-(sg>0)*lobe/2)/lobe)*lobe+(sg>0)*lobe/2-y1)*.55         # taken up lobe by lobe: the hair gathers to each crossing
    X=x0+(3.4-x0)*s**1.25; Y=y0+(y1-y0)*(s**.85)+walk(n,11,4)*.12; Z=.15+1.5*s**1.5+rng.uniform(0,.35,(n,1)); r=.060*(.62+.38*np.clip(s*5,0,1))*keep*np.where(y0<6,.8,1.)
    add(xc+sg*X,TOP-Y,Z,r); plait(xc,2.75,2.35,17.4,-1,296,True,False,230)
for j in range(4): plait(-150+576/1024*300+(j+.5)*BW,2.6,2.3,16.+j*.5,0,294,False,True,230)
P=np.concatenate(P);N=np.concatenate(N);R=np.concatenate(R); np.savez(sys.argv[2],P=P,N=N,R=R,half=150.); print('strands',len(N),'points',len(P))
