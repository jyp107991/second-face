"""rows.py <out npz> [rows]: cornrows from her own hairline back to one tie, on her true skull: every row a strip of its own (parting, combed side, braid, combed side, parting),
then the braids' free ends falling from the tie. Shape first (grey.py); the sheet is rowsheet.py's: strips across, millimeters along."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from hairline import *
rng=np.random.default_rng(5); N=int(sys.argv[2]) if len(sys.argv)>2 else 24
# ENDS=<shortest,longest mm>: how far the loose ends hang, ENDR=<mm>: how thick they are, FAT=<x>: how thick the rows (locs drawn back: fewer, thicker); BUN=<radius, mm>: the ends are wound into a bun on the tie (ROUND=9: the sides of each braid in it, 6 shows its corners); TIE=<x,y,z>: where the rows are gathered
ENDS=[float(v) for v in os.environ.get('ENDS','100,136').split(',')]; ENDR=float(os.environ.get('ENDR',5.4)); FAT=float(os.environ.get('FAT',1)); BUN=float(os.environ.get('BUN',0)); TIE2=np.array([float(v) for v in os.environ.get('TIE','0,186,24').split(',')]); Z0=(TIE2-K.C)/np.linalg.norm(TIE2-K.C); X2=np.array([1.,0,0]); Y2=np.cross(Z0,X2)          # Y2 points down: way -90 is up over the crown
def pol2(p): v=p-K.C; v=v/np.linalg.norm(v,axis=-1,keepdims=True); return np.arccos(np.clip(v@Z0,-1,1)),np.arctan2(v@Y2,v@X2)
def ray2(a,t): return np.cos(a)[...,None]*Z0+np.sin(a)[...,None]*(np.cos(t)[...,None]*X2+np.sin(t)[...,None]*Y2)
skin=lambda d:f(d.reshape(-1,3)).reshape(d.shape[:-1])
# her hairline, seen from this tie: the first way out of the hair along each ray
q=np.radians(np.arange(2,176,1.)); tq=np.radians(np.arange(-180,181,2.)); A_,T_=np.meshgrid(q,tq,indexing='ij'); a0,t0=pol((K.C+ray2(A_,T_)*90).reshape(-1,3)); inn=(edge(t0)-a0).reshape(A_.shape)*MM>0
e2=np.array([q[np.argmin(inn[:,j])-1] if not inn[:,j].all() else q[-1] for j in range(len(tq))]); e2=np.minimum(e2,e2[::-1][(np.arange(len(tq))+0)] if False else e2)
def edge2(t): return np.interp((t+np.pi)%(2*np.pi)-np.pi,tq,e2)
# her ears stand clear of the hair: a row that comes up to one goes in behind it
from scipy.spatial import cKDTree
cf=P[T].mean(1); rr=np.linalg.norm(cf-K.C,axis=1); ear=H&~hair&(np.abs(cf[:,0])>66)&(cf[:,1]>58)&(cf[:,1]<108)&(cf[:,2]<22)&(cf[:,2]>-42)&(rr>f((cf-K.C)/rr[:,None])+2.5); te=cKDTree(K.sample(P,T[ear],20000)); print('ear faces',int(ear.sum()))
hs_=np.unique(T[H&~hair]); hv_=np.setdiff1d(np.unique(T[H&hair]),hs_); hv_=hv_[cKDTree(P[hs_]).query(P[hv_])[0]>.05]; v_=P[hv_]-K.C; r_=np.linalg.norm(v_,axis=1); v_/=r_[:,None]; k_=np.clip(1-te.query(P[hv_])[0]/22,0,1)**.7; P[hv_]-=v_*(9*k_)[:,None]      # the old scalp round the ear goes deeper still
V=[];F=[];UV_=[];n0=0; W=[]
VAR=6; SW=96/1024; NOM=np.array([-12.7,-6.5,-4.9,-2.6,0,2.6,4.9,6.5,12.7])/300        # (six rows' pictures side by side, 28 mm each; the sheet's whole height is 300 mm)
cen=-np.pi/2+2*np.pi*np.arange(N)/N; half=np.pi/N; HALF=np.full(N,half); THICK=np.ones(N)
HAND=float(os.environ.get('HAND',0))      # HAND=<0..1>: parted by hand (own_N13): the rows differ in width and thickness and wander a little between hairline and tie (evenly spaced they read as a ribbed shell); 0 = every row alike
if HAND: q0=np.random.default_rng(int(os.environ.get('HANDSEED',3))); b_=cen-half+q0.uniform(-.42,.42,N)*HAND*half; b_[0]=cen[0]-half; b2=np.r_[b_[1:],b_[0]+2*np.pi]; cen=(b_+b2)/2; HALF=(b2-b_)/2; THICK=1+q0.uniform(-.16,.12,N)*HAND; ph=q0.uniform(0,6.28,4)
wander=lambda a,t,d:HAND*np.clip(d/34,0,1)*(.055*np.sin(2*t+4.3*a+ph[0])+.040*np.sin(3*t-7.1*a+ph[1])+.022*np.sin(5*t+11*a+ph[2])) if HAND else 0
for k,c0 in enumerate(cen):
    half=HALF[k]
    u=np.array([-1,-.62,-.5,-.25,0,.25,.5,.62,1.]); E=min(edge2(c0+x*half*.8) for x in (-1,0,1)); L=(E-np.radians(9))*MM
    if L<25: continue
    M=max(5,int(L/9.5)+1); s=np.linspace(0,1,M)[:,None]; tc=c0+half*u[None]*np.ones((M,1)); e_=edge2(tc); al=e_+1.5/MM+(np.radians(9)-e_-1.5/MM)*s; d_=(e_-al)*MM      # d_: mm from the hairline
    wide=half*np.sin(al[:,4:5])*MM+.45; rw=np.minimum((3.4+2.4*np.clip(d_[:,4:5]/45,0,1))*THICK[k]*FAT,wide*.80); foot=np.minimum(rw*1.12,wide*.93)                     # half widths: sector, braid, foot
    x=np.concatenate([-wide,-foot,-rw*.86,-rw*.45,0*rw,rw*.45,rw*.86,foot,wide],1); tt=c0+x/np.maximum(np.sin(al)*MM,4); tt=tt+wander(al,tt,d_); up=np.clip(d_/22,0,1); h=1.5+3.7*np.clip(d_[:,4:5]/55,0,1)**.8
    z=np.concatenate([.3+0*wide,.9+0*wide,h*.58+.6,h*.92+.6,h+.7,h*.92+.6,h*.58+.6,.9+0*wide,.3+0*wide],1)*(.2+.8*up); d=ray2(al,tt); q_=K.C+d*skin(d)[...,None]; z=z+(1.5*np.clip((-38-q_[...,2])/16,0,1)*np.clip((q_[...,1]-92)/12,0,1) if os.environ.get('MOULD') else 0); P_=K.C+d*(skin(d)+z)[...,None];      # (a man's nape: the head's own mesh and the neck's lie over each other there, and a row laid close dipped into them and came out in scraps)
    P_=P_-d*(5.5*np.clip(1-te.query(P_)[0]/9,0,1)**.7)[...,None]
    i=np.arange((M-1)*9).reshape(M-1,9)[:,:8].ravel(); f_=np.r_[np.c_[i,i+1,i+10],np.c_[i,i+10,i+9]]; p=P_.reshape(-1,3); m_=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@(p[f_[0,0]]-K.C); f_=f_ if m_>0 else f_[:,::-1]
    j=k%VAR; U=(j+.5)*SW+NOM[None]; V.append(p); F.append(f_+n0); UV_.append(np.stack([np.broadcast_to(U,al.shape),1-np.clip(d_,-2,296)/300-.008],-1).reshape(-1,2)); n0+=len(p); W.append((k,round(float(L)),round(float(wide.max()*2),1),round(float(rw.max()*2),1)))
cap=n0
# the free ends: braids from the tie, out over the back of the head and down
G=int(os.environ.get('ROUND',6)); Q=13; nb=17; ends=fib2=np.stack([np.sqrt((np.arange(nb)+.5)/nb)*np.cos(np.arange(nb)*2.39996),np.sqrt((np.arange(nb)+.5)/nb)*np.sin(np.arange(nb)*2.39996)],1)
O=K.C+Z0*(f(Z0[None])[0]+1); 
def rope(c_,r,v_,j):      # a braid laid along a line; the picture runs with its length, there and back
    global n0
    Q_=len(c_); t_=np.gradient(c_,axis=0); t_/=np.linalg.norm(t_,axis=1,keepdims=True); ou=c_-(O+Z0*BUN*.75); ou-=t_*(ou*t_).sum(1,keepdims=True); a_=ou/np.maximum(np.linalg.norm(ou,axis=1,keepdims=True),1e-6); b_=np.cross(t_,a_); w_=np.linspace(0,2*np.pi,G+1)[None]+np.pi/G; p=(c_[:,None]+(a_[:,None]*np.cos(w_)[...,None]+b_[:,None]*np.sin(w_)[...,None])*r[:,None,None]).reshape(-1,3)
    i=np.arange((Q_-1)*(G+1)).reshape(Q_-1,G+1)[:,:G].ravel(); f_=np.r_[np.c_[i,i+1,i+G+2],np.c_[i,i+G+2,i+G+1]]; m_=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@(p[f_[0,0]]-c_[0]); f_=f_ if m_>0 else f_[:,::-1]
    uu=np.broadcast_to(1-np.abs(1-2*np.linspace(0,1,G+1))[None],(Q_,G+1)); vv=np.broadcast_to((20+np.abs((v_+240)%480-240))[:,None],(Q_,G+1)); UV_.append(np.stack([(576+j*40+3+uu*34)/1024,1-vv/300-.008],-1).reshape(-1,2)); V.append(p); F.append(f_+n0); n0+=len(p)
def bun(R_):
    global n0
    # wound round and up like a rope, four turns and a half, the braids lying close; three more cross over the top
    turns=4.4; rr=R_*.235; m=int(turns*15); x=np.linspace(0,1,m); hz=[0,.18,.42,.66,.86,1.]; rad=np.interp(x,hz,[.80,.90,.86,.68,.42,.16])*R_; up=np.interp(x,hz,[.16,.34,.66,1.0,1.24,1.34])*R_; w=2*np.pi*turns*x+.6; wob=1+.045*np.sin(w*1.7+1)+.03*np.sin(w*3.1)
    c=O+Z0*up[:,None]+X2*(np.cos(w)*rad*wob)[:,None]+Y2*(np.sin(w)*rad*wob)[:,None]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c,axis=0),axis=1))]; rope(c,np.full(m,rr)*np.interp(x,[0,.03,.96,1],[.7,1,1,.5]),al,0)
    for k,(a0,sp) in enumerate([(.5,1.9),(2.4,-1.7),(4.5,1.5)]):
        x=np.linspace(0,1,15); w=a0+sp*x; e=np.interp(x,[0,.25,.55,.85,1],[.05,.45,.9,1.25,1.42])*1.; ra=np.interp(e,[0,.4,.8,1.1,1.35,1.5],[.93,1.06,1.0,.76,.42,.2])*R_; c=O+Z0*(e*R_)[:,None]+X2*(np.cos(w)*ra)[:,None]+Y2*(np.sin(w)*ra)[:,None]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c,axis=0),axis=1))]; rope(c,np.full(15,rr*.92)*np.interp(x,[0,.08,.92,1],[.4,1,1,.4]),al+37*k,1+k)
    # inside, dark hair: nothing is seen through between the turns
    q=9; h=np.array([.05,.4,.8,1.12,1.3]); rd=np.array([.72,.80,.66,.36,.02]); w=np.linspace(0,2*np.pi,q+1); p=np.array([[O+Z0*a_*R_+(X2*np.cos(y)+Y2*np.sin(y))*b_*R_ for y in w] for a_,b_ in zip(h,rd)]).reshape(-1,3); i=np.arange((len(h)-1)*(q+1)).reshape(-1,q+1)[:,:q].ravel(); f_=np.r_[np.c_[i,i+1,i+q+2],np.c_[i,i+q+2,i+q+1]]; m_=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@(p[f_[0,0]]-O-Z0*R_*.4); f_=f_ if m_>0 else f_[:,::-1]
    UV_.append(np.stack([np.broadcast_to((576+3+np.linspace(8,26,q+1)[None])/1024,(len(h),q+1)),np.broadcast_to(1-(100+np.arange(len(h))[:,None]*14)/300-.008,(len(h),q+1))],-1).reshape(-1,2)); V.append(p); F.append(f_+n0); n0+=len(p)
if BUN: bun(BUN)
for b in range(0 if BUN else nb):
    ex,ey=ends[b]; ln=rng.uniform(*ENDS); s=np.linspace(0,1,Q)[:,None]; p0=O+np.array([ex*13,-5,ey*13]); p1=O+np.array([ex*14,30+6*rng.random(),7+ey*10]); p2=O+np.array([ex*30+rng.normal(0,3),25+ey*15,-ln*.42]); p3=O+np.array([ex*31+rng.normal(0,4),15+ey*17+rng.normal(0,2),-ln])
    c_=(1-s)**3*p0+3*s*(1-s)**2*p1+3*s*s*(1-s)*p2+s**3*p3; t_=np.gradient(c_,axis=0); t_/=np.linalg.norm(t_,axis=1,keepdims=True); a_=np.cross(t_,[1.,0,0]); a_/=np.linalg.norm(a_,axis=1,keepdims=True); b_=np.cross(t_,a_)
    r=(ENDR*(1 if not HAND else 1+HAND*float(q0.uniform(-.22,.16)))*(1-.30*s**1.6)*np.clip(.8+s*3,0,1))*(1-.45*np.clip((s-.88)/.12,0,1)); w_=np.linspace(0,2*np.pi,G+1)[None]+rng.uniform(0,6); p=(c_[:,None]+(a_[:,None]*np.cos(w_)[...,None]+b_[:,None]*np.sin(w_)[...,None])*r[...,None]).reshape(-1,3)
    i=np.arange((Q-1)*(G+1)).reshape(Q-1,G+1)[:,:G].ravel(); f_=np.r_[np.c_[i,i+1,i+G+2],np.c_[i,i+G+2,i+G+1]]; m_=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@(p[f_[0,0]]-c_[0]); f_=f_ if m_>0 else f_[:,::-1]
    j=b%4; uu=np.broadcast_to(1-np.abs(1-2*np.linspace(0,1,G+1))[None],(Q,G+1)); vv=np.broadcast_to(294-ln+s*ln,(Q,G+1)); UV_.append(np.stack([(576+j*40+3+uu*34)/1024,1-vv/300-.008],-1).reshape(-1,2)); V.append(p); F.append(f_+n0); n0+=len(p)
# FRAME=<mm>,<degrees from the middle of the forehead>,<mm thick>[;...]: thin braids left loose on both sides, down along the cheek (own_W7; one alone before the ear reads as a sidelock)
if os.environ.get('FRAME'):
    face=K.sample(P,T[H&~hair],60000)
    for ln0,wy,fr,sd in [(*map(float,q_.split(',')),sd) for q_ in os.environ['FRAME'].split(';') for sd in (-1,1)]:
        t0_=np.radians(-90+sd*wy); a_0=edge(np.array([t0_]))[0]; d=ray(np.array([a_0-2.5/MM]),np.array([t0_]))[0]; p0=K.C+d*(skin(d[None])[0]+1.6); ln=ln0*(1+.07*sd*HAND*np.sign(wy-50)); wv=q0.uniform(0,6.28) if HAND else 0; n_=17; dn=np.linspace(0,ln,n_); y=p0[1]+np.cumsum(np.r_[0,np.diff(dn)]*np.interp(dn,[0,18,60,ln],[.45,.22,.02,-.06])); z=p0[2]-dn; x=np.zeros(n_)
        for i in range(n_):
            g=(np.abs(face[:,1]-y[i])<5)&(np.abs(face[:,2]-z[i])<5)&(face[:,0]*sd>20); x[i]=(face[g,0]*sd).max()+fr*.9 if g.any() else 0
        x[0]=max(p0[0]*sd,x[0]-fr*.5); x=np.maximum.accumulate(x); x=np.convolve(np.pad(x,2,'edge'),[.1,.2,.4,.2,.1],'valid'); x-=np.clip((dn-ln*.72)/(ln*.28),0,1)**1.5*2.5
        y=y+2.2*np.sin(dn/26+wv)*np.clip(dn/40,0,1); x=x+.9*(1+np.sin(dn/31+wv))*np.clip(dn/40,0,1); c_=np.stack([sd*x,y,z],1); b_=ray(a_0-np.array([19.,14.,9.,4.5])/MM,np.full(4,t0_)); c_=np.r_[K.C+b_*(skin(b_)+np.array([-2.5,.6,2.6,3.2]))[:,None],c_[1:]]; c_[1:-1]=c_[1:-1]*.5+(c_[:-2]+c_[2:])*.25; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c_,axis=0),axis=1))]      # it grows between two rows, 2 cm behind the hairline, and comes over it
        rope(c_,fr*np.r_[.6,.8,.9,1,np.interp(np.linspace(0,1,n_)[1:],[0,.8,.93,1],[1,.92,.8,.45])],al,1+(sd>0)); print('frame braid',sd,'from',p0.round(),'to',c_[-1].round())
# the cord round the tie: three turns, a strip of the sheet of its own
g_=12; w_=np.linspace(0,2*np.pi,g_+1); prof=[(-3,17.5),(1.,20.4),(5.,20.6),(9.,20.2),(12.5,17.)]; p=np.array([[O+Z0*(y+3)+X2*np.cos(x)*R_+Y2*np.sin(x)*R_ for x in w_] for y,R_ in prof]).reshape(-1,3); i=np.arange((len(prof)-1)*(g_+1)).reshape(-1,g_+1)[:,:g_].ravel(); f_=np.r_[np.c_[i,i+1,i+g_+2],np.c_[i,i+g_+2,i+g_+1]]
m_=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@(p[f_[0,0]]-O); f_=f_ if m_>0 else f_[:,::-1]; uu=np.broadcast_to(np.linspace(0,1,g_+1)[None],(len(prof),g_+1)); vv=np.broadcast_to(np.linspace(0,1,len(prof))[:,None],uu.shape); UV_.append(np.stack([(776+uu*240)/1024,(8+vv*48)/1024],-1).reshape(-1,2)); V.append(p); F.append(f_+n0); n0+=len(p)
V=np.concatenate(V); F=np.concatenate(F); UV_=np.concatenate(UV_); Nn=np.zeros_like(V); g_=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); [np.add.at(Nn,F[:,i],g_) for i in range(3)]
Nn/=np.maximum(np.linalg.norm(Nn,axis=1,keepdims=True),1e-9); np.savez(sys.argv[1],V=V,F=F,uv=UV_,N=Nn,cap=cap,rows=len(W),P=P,T=T,UV=UV,H=H,hair=hair)
sk=V[:cap]; print('rows',len(W),'triangles',len(F),'of them in the rows',int((F<cap).all(1).sum())); print('row, length, widest sector, braid mm:',W); print('head with the rows: breadth',np.ptp(sk[:,0]).round(),'length',np.ptp(sk[:,1]).round(),'top',sk[:,2].max().round(),'| free ends lowest',V[cap:,2].min().round(),'farthest back',V[cap:,1].max().round())
