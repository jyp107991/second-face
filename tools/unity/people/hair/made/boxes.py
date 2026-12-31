"""boxes.py <out npz> [seed]: box braids with the upper half tied back; with LOOSE=<x of the parting, mm> none is tied and all fall from a parting. The scalp is laid out first, in bricks: rings that follow her own hairline, each parted into boxes of one size, every
other ring set half a box on. One braid of one size grows from the middle of each box; the upper ones are drawn back to a tie, the rest hang. How they lie is worked out, not drawn: each braid
is a chain with its own weight and stiffness that keeps off the skull, the ears, the neck, the clothes and the other braids. Shape first (grey.py); the sheet is boxsheet.py's."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from hairline import *
from scipy.spatial import cKDTree
rng=np.random.default_rng(int(sys.argv[2]) if len(sys.argv)>2 else 4); SIZE=float(os.environ.get('BOX',25)); RB=float(os.environ.get('BRAID',4.5)); LOW=float(os.environ.get('LOW',-122)); TAIL=float(os.environ.get('TAIL',-168)); FACE=float(os.environ.get('FACE',42)); NR=6; TILE=96/1024; MMT=28.125; HAND=float(os.environ.get('HAND',0)); hq=np.random.default_rng(77)      # HAND=<0..1>: locs as they grow (own_N14): each of its own thickness, uneven along its length, the end drawn in round instead of cut square; 0 = braids all alike
nrm=lambda v:v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9); sm=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1)); skin=lambda d:f(d.reshape(-1,3)).reshape(d.shape[:-1])
# the old scalp round the ears goes deeper
cf=P[T].mean(1); rr=np.linalg.norm(cf-K.C,axis=1); ear=H&~hair&(np.abs(cf[:,0])>66)&(cf[:,1]>58)&(cf[:,1]<108)&(cf[:,2]<22)&(cf[:,2]>-42)&(rr>f((cf-K.C)/rr[:,None])+2.5); te=cKDTree(K.sample(P,T[ear],20000))
hs_=np.unique(T[H&~hair]); hv_=np.setdiff1d(np.unique(T[H&hair]),hs_); hv_=hv_[cKDTree(P[hs_]).query(P[hv_])[0]>.05]; v_=P[hv_]-K.C; r_=np.linalg.norm(v_,axis=1); v_/=r_[:,None]; k_=np.clip(1-te.query(P[hv_])[0]/22,0,1)**.7; P[hv_]-=v_*(9*k_)[:,None]
# the partings
th=np.radians(np.arange(-90,271,1.)); V=[];F=[];UV_=[];n0=0; roots=[]; rim=edge(th)+1.6/MM
def put(p,f_,uv,out):
    global n0
    m_=np.cross(p[f_[0,1]]-p[f_[0,0]],p[f_[0,2]]-p[f_[0,0]])@out; f_=f_ if m_>0 else f_[:,::-1]; V.append(p); F.append(f_+n0); UV_.append(uv.reshape(-1,2)); n0+=len(p)
UNDER=float(os.environ.get('UNDER',-999)); line=lambda q: UNDER+float(os.environ.get('UNDERBACK',0))*np.clip((q[...,1]-60)/90,0,1)
def above(box):      # over cropped sides the parted scalp ends on one line, as a barber cuts it: whole boxes left a row of points there. What of a box lies below the line is cut off
    p,f_,uv,out=box; uv=uv.reshape(-1,2); d_=p[:,2]-line(p)+9+1.3*np.sin(p[:,1]*.55+np.sign(p[:,0])); 
    if d_.min()>=0: return box
    A,B,G=[],[],[]
    for t_ in f_:
        w=[]
        for i,j in ((0,1),(1,2),(2,0)):
            a,b=t_[i],t_[j]
            if d_[a]>=0: w.append((p[a],uv[a]))
            if (d_[a]>=0)!=(d_[b]>=0): g=d_[a]/(d_[a]-d_[b]); w.append((p[a]+(p[b]-p[a])*g,uv[a]+(uv[b]-uv[a])*g))
        for i in range(1,len(w)-1): m=len(A); [ (A.append(w[j][0]),B.append(w[j][1])) for j in (0,i,i+1)]; G.append((m,m+1,m+2))
    return (np.array(A),np.array(G),np.array(B),out) if G else None
for k in range(NR):
    s0,s1=k/NR,(k+1)/NR; mid_=(s0+s1)/2; d=ray(rim*mid_,th); q=d*f(d)[:,None]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; n=max(3,int(round(al[-1]/SIZE)))
    if k==0: n=4
    for b in range(n):
        u=np.linspace(0,1,4); a_=(b+u+(.5 if k%2 else 0))/n*al[-1]; ov=.45/al[-1]*al[-1]; a_[0]-=ov; a_[-1]+=ov; t=np.interp(a_%al[-1],al,th); s=np.linspace(s0-(.45/MM if k else 0),s1+(.45/MM if k<NR-1 else 0),3); e_=np.interp((t+np.pi/2)%(2*np.pi)-np.pi/2,th,rim); an=np.maximum(s[:,None]*e_[None],.004); dd=ray(an,np.broadcast_to(t,an.shape))
        yy=np.linspace(-1,1,3)[:,None]; xx=(2*u-1)[None]; z_=(.95 if k==NR-1 else .5)+1.6*np.clip(1-xx**2,0,1)*np.clip(1-yy**2*.95,0,1); p=(K.C+dd*(skin(dd)+z_)[...,None]); p=p-dd*(5*np.clip(1-te.query(p)[0]/6,0,1))[...,None]
        i=np.array([[r*4+c_ for c_ in range(3)] for r in range(2)]).ravel(); f_=np.r_[np.c_[i,i+1,i+5],np.c_[i,i+5,i+4]]; v6=int(rng.integers(6)); row=1 if k==NR-1 else 0; uu=(v6+.5+.5*xx*.985)*TILE; vv=1-(row+.5+.5*yy*.985)*TILE*np.ones((1,4)); box_=(p.reshape(-1,3),f_,np.stack([np.broadcast_to(uu,(3,4)),vv],-1),dd[1,1])
        c0=(b+.5+(.5 if k%2 else 0))/n*al[-1]; tc=np.interp(c0%al[-1],al,th); ac=(mid_+(.36/NR if k==NR-1 else 0))*np.interp((tc+np.pi/2)%(2*np.pi)-np.pi/2,th,rim); dc=ray(np.array([ac]),np.array([tc]))[0]; r0=K.C+dc*(f(dc[None])[0]+1.2); low_=(bool(os.environ.get('LOOSE')) and r0[2]<=LOW+30) or r0[2]<=float(os.environ.get('UNDER',-999))+float(os.environ.get('UNDERBACK',0))*np.clip((r0[1]-60)/90,0,1); box_=above(box_) if UNDER>-900 else None if low_ else box_; box_ and put(*box_); te.query(r0)[0]>13 and not low_ and roots.append((k,dc,r0))      # (none grows from under an ear, nor so low on the neck that only a bead of it would be left: there the man's own short hair, as photographed, goes on under the ends of the others)
cap=n0; ntri=sum(map(len,F)); ring=np.array([r[0] for r in roots]); Dn=np.array([r[1] for r in roots]); R0=np.array([r[2] for r in roots]); nb=len(roots)
# which are tied back: all above the ears' tops, but for a few that are left out before them
up=R0[:,2]>26+.10*np.clip(R0[:,1]-60,0,200); fr_=(R0[:,1]<52)&(np.abs(R0[:,0])>50)&(R0[:,2]<66); left=np.where(fr_&(R0[:,0]>0))[0]; right=np.where(fr_&(R0[:,0]<0))[0]; up[left[np.argsort(R0[left,2])][:3]]=False; up[right[np.argsort(R0[right,2])][:2]]=False
if os.environ.get('UNDER'): up[:]=True      # over cropped sides every one of them is tied back
LOOSE=os.environ.get('LOOSE'); part=float(LOOSE) if LOOSE else 0.
if LOOSE: up[:]=False
n_=nrm(np.array([0,.80,.60])); T2=K.C+n_*(f(n_[None])[0]+11); X3=np.array([1.,0,0]); Y3=np.cross(n_,X3); Y3=Y3 if Y3[2]>0 else -Y3
M=30; stop=np.zeros(nb); X=np.zeros((nb,M,3)); L=np.zeros(nb); pin=np.zeros((nb,M),bool); tgt=np.zeros((nb,M,3)); ui=np.where(up)[0]; w_=np.arctan2((R0[ui]-T2)@Y3,(R0[ui]-T2)@X3); rad=np.zeros(len(ui)); o=np.argsort(w_); lay=np.array([.22,.93,.62,.93,.45,.93])[np.arange(len(ui))%6]; rad[o]=lay
TR=17.5; lies=np.zeros(nb)
for b in range(nb):
    if up[b]:
        j=np.where(ui==b)[0][0]; off=TR*rad[j]*(np.cos(w_[j])*X3+np.sin(w_[j])*Y3); t2=T2+off; d1=nrm(T2-n_*7+off*1.3-K.C); s=np.linspace(0,1,40)[:,None]; ang=np.arccos(np.clip(Dn[b]@d1,-1,1)); way=(np.sin((1-s)*ang)*Dn[b]+np.sin(s*ang)*d1)/np.sin(ang); h=6.3+1.4*(ring[b]%2)+6*s[:,0]*rad[j]; way=K.C+way*(f(nrm(way))+h)[:,None]; way[0]=R0[b]; way[-1]=t2
        ax=nrm(n_+[0,.1,-.35]); end=T2+off*1.25+ax*20; low=np.array([end[0]*1.5,end[1]+14+6*rng.random(),TAIL-rng.uniform(-11,11)+(26 if rad[j]<.5 else 0)]); fall=end+np.linspace(0,1,30)[:,None]*(low-end); fall[:,1]=end[1]+(low[1]-end[1])*np.linspace(0,1,30)**.5; c_=np.r_[way,(t2+off*.1+ax*8)[None],fall]
    elif LOOSE:      # (AWAY: at the brow a lock rooted on the parting ran back along it like a ridge, own_P51: so much more aside) down the head as it would run off it, swept away from the parting and back, the crown's outermost; where the skull turns under it hangs
        side=1. if R0[b][0]>=part*np.clip((130-R0[b][1])/90,0,1) else -1.; near_=1+float(os.environ.get('AWAY',0))*np.exp(-((R0[b][0]-part*np.clip((130-R0[b][1])/90,0,1))/15)**2)*np.clip((70-R0[b][1])/40,0,1); sw=np.array([side*near_*np.clip((135-R0[b][1])/65,-.25,1)*np.interp(R0[b][1],[25,60],[.62,1]),np.interp(R0[b][1],[25,45,90,130],[2.6,2.0,.8,.25]),0]); q_=Dn[b].copy(); pts=[]
        for k_ in range(90):
            g_=np.array([0,0,-1.])+sw*2.6*np.exp(-(k_*3/58.)**2); tg=g_-q_*(g_@q_); r_a=f(q_[None])[0]; hh=5.5+.80*RB*np.clip((k_*3-9)/19.,0,NR-1-ring[b]); pt=K.C+q_*(r_a+hh*min(1,k_/4)); pts.append(pt)
            if k_>3 and (q_[2]<.12 or pt[2]<22): break
            q_=nrm(q_+nrm(tg)*3/r_a)
        c_=np.array(pts); c_[0]=R0[b]; lies[b]=np.linalg.norm(np.diff(c_,axis=0),axis=1).sum(); low=c_[-1]+nrm(q_*[1,1,0])*4; low[2]=min(LOW+rng.uniform(-16,34)-(10 if R0[b][1]<60 else 0),c_[-1][2]-rng.uniform(12,20)); c_=np.r_[c_,c_[-1]+(low-c_[-1])*np.linspace(.04,1,30)[:,None]]
    else:
        o_=Dn[b]*[1,1,.2]; c_=R0[b]+np.linspace(0,1,8)[:,None]*(o_*14); low=c_[-1]+[0,0,0]; low[2]=LOW-rng.uniform(-7,7)-(16 if R0[b][1]<60 else 0)-(14 if R0[b][1]>125 else 0); c_=np.r_[c_,c_[-1]+(low-c_[-1])*np.linspace(.03,1,30)[:,None]]
    stop[b]=low[2]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c_,axis=0),axis=1))]; L[b]=al[-1]; g_=np.linspace(0,al[-1],M); al39=al[39] if up[b] else 0; X[b]=np.stack([np.interp(g_,al,c_[:,i]) for i in range(3)],1); pin[b,0]=True; tgt[b,0]=R0[b]
    if up[b]: jt=int(np.argmin(np.abs(g_-al39))); pin[b,jt:jt+2]=True; tgt[b,jt]=t2; tgt[b,jt+1]=t2+off*.18+ax*L[b]/(M-1)
D_=np.load(WORK+'head.npz'); body=np.where(D_['mi']==0)[0]; pt=D_['P'][D_['T'][body]]; body=body[(pt[:,:,2].min(1)>-330)&(np.abs(pt[:,:,0]).max(1)<230)]; tb=np.r_[D_['T'][body],T[H&(c[:,2]<40)&~hair]]; pb=np.r_[np.tile(D_['P'][:1],(0,1)),D_['P']]
def cloud(P_,T_,n):
    a,b_,c_=[P_[T_[:,i]] for i in range(3)]; nn=np.cross(b_-a,c_-a); ar=np.linalg.norm(nn,axis=1); k=rng.choice(len(T_),n,p=ar/ar.sum()); u=rng.random((n,2)); m=u.sum(1)>1; u[m]=1-u[m]; return a[k]+(b_-a)[k]*u[:,:1]+(c_-a)[k]*u[:,1:],nn[k]/np.maximum(ar[k],1e-9)[:,None]
q1,m1=cloud(D_['P'],D_['T'][body],60000); q2,m2=cloud(P,T[H&(c[:,2]<45)&(~hair)],40000); BQ,BM=np.r_[q1,q2],np.r_[m1,m2]; kb=cKDTree(BQ)
seg=L/(M-1); SEG=np.repeat(seg[:,None],M-1,1); PATH=X.copy(); hold=np.zeros((nb,M))
for b in ui: j_=np.where(pin[b])[0][1]; SEG[b,:j_]*=.965; hold[b,1:j_]=.10*np.clip(np.arange(1,j_)/2,.5,1)
if LOOSE:                                 # what lies on the head stays where it was laid (hair grips hair): without this the front ones slid down and lay along the hairline like a rope
    for b in range(nb): j_=int(lies[b]/seg[b]*.85); hold[b,1:j_]=.12*np.linspace(1,.3,max(j_-1,0))
idx=np.repeat(np.arange(nb),M); jj=np.tile(np.arange(M),nb); prof=np.clip(.5+np.linspace(0,1,M)[None]*L[:,None]/22,0,1); near=np.ones((nb,M)); jt_=np.array([np.where(pin[b])[0][1] if up[b] else -99 for b in range(nb)]); near=1-.32*np.exp(-(((np.arange(M)[None]-jt_[:,None])*seg[:,None])/20)**2)
RR=(RB*prof*near).ravel(); vel=np.zeros_like(X); inv=np.where(pin,0,1.); IT=300
for it in range(IT):
    vel*=.90 if it<IT-80 else .6; vel[...,2]-=.20; X0=X.copy(); X=X+np.clip(vel,-3,3)*inv[...,None]
    for sub in range(3):
        for a0 in (0,1):                      # length, even and odd links
            i=np.arange(a0,M-1,2); dv=X[:,i+1]-X[:,i]; dl=np.linalg.norm(dv,axis=2); wa,wb=inv[:,i],inv[:,i+1]; co=((dl-SEG[:,i])/np.maximum(dl,1e-6)/np.maximum(wa+wb,1e-6))[...,None]*dv; X[:,i]+=co*wa[...,None]; X[:,i+1]-=co*wb[...,None]
        X+=(PATH-X)*hold[...,None]; mid_=(X[:,:-2]+X[:,2:])/2; X[:,1:-1]+=(mid_-X[:,1:-1])*.10*inv[:,1:-1,None]       # stiffness
        x=X.reshape(-1,3); pr=kb.data.shape[0]
        if sub==2:
            pa=cKDTree(x).query_pairs(2*RB,output_type='ndarray'); pa=pa[(idx[pa[:,0]]!=idx[pa[:,1]])]; dv=x[pa[:,1]]-x[pa[:,0]]; dl=np.linalg.norm(dv,axis=1); need=(RR[pa[:,0]]+RR[pa[:,1]])*.97-dl; m=need>0; pa,dv,dl,need=pa[m],dv[m],dl[m],need[m]; wa,wb=inv.ravel()[pa[:,0]],inv.ravel()[pa[:,1]]; co=(need/np.maximum(dl,1e-6)/np.maximum(wa+wb,1e-6)*.45)[:,None]*dv; np.add.at(x,pa[:,0],-co*wa[:,None]); np.add.at(x,pa[:,1],co*wb[:,None])
            dd=x-K.C; r=np.linalg.norm(dd,axis=1); u=dd/r[:,None]; need=f(u)+RR+1.0-r; m=(need>0)&(inv.ravel()>0)&(x[:,2]>-45); x[m]+=u[m]*need[m][:,None]
            ds,ii=kb.query(x,distance_upper_bound=26); m=np.isfinite(ds)&(inv.ravel()>0); hgt=((x[m]-BQ[ii[m]])*BM[ii[m]]).sum(1); need=RR[m]+1.2-hgt; k_=np.where(m)[0][need>0]; x[k_]+=BM[ii[k_]]*np.minimum(need[need>0],4)[:,None]
            if LOOSE:                         # nobody ties hair out of her eyes and then wears it in them: it stands at the sides of the face
                m=(x[:,1]<22)&(x[:,2]<62)&(np.abs(x[:,0])<67)&(inv.ravel()>0); x[m,0]+=np.sign(x[m,0]+1e-3)*np.minimum(67-np.abs(x[m,0]),2.5)
                back=np.interp(x[:,2],[22,62],[FACE,8]); m=(x[:,1]<back)&(x[:,2]<62)&(inv.ravel()>0); x[m,1]+=np.minimum(back[m]-x[m,1],2.5)      # (and behind them: seen from the side her eye is free)
        X=x.reshape(nb,M,3); X[pin]=tgt[pin]
    vel=(X-X0)*.92
print('still moving mm: middle, most',np.median(np.linalg.norm(vel,axis=2)).round(3),np.linalg.norm(vel,axis=2).max().round(2))
x=X.reshape(-1,3); pa=cKDTree(x).query_pairs(2*RB,output_type='ndarray'); pa=pa[idx[pa[:,0]]!=idx[pa[:,1]]]; dl=np.linalg.norm(x[pa[:,1]]-x[pa[:,0]],axis=1); print('braids into each other mm: 95th, most',np.percentile(np.clip(RR[pa[:,0]]+RR[pa[:,1]]-dl,0,99),[95,100]).round(1))
# the braids themselves
from scipy.interpolate import CubicSpline
G=5; free=n0; hang=np.where(~up)[0]; wire=set(rng.permutation(hang[R0[hang,1]<95])[:3])|set(rng.permutation(ui)[:4]) if os.environ.get('WIRE','1')=='1' else set(); LN=np.zeros(nb)
for b in range(nb):
    x_=X[b].copy(); x_[1:-1]=.25*x_[:-2]+.5*x_[1:-1]+.25*x_[2:]; al=np.r_[0,np.cumsum(np.linalg.norm(np.diff(x_,axis=0),axis=1))]; cs=[CubicSpline(al,x_[:,i]) for i in range(3)]; fine=np.arange(0,al[-1],1.); y_=np.stack([q_(fine) for q_ in cs],1); al0=al[-1]
    e_=np.where((y_[:,2]<stop[b])&(fine>(26 if LOOSE else 60)))[0]; e_=e_[0] if len(e_) else len(fine); fine,y_=fine[:e_],y_[:e_]; ph=rng.uniform(0,6.28,4); am=2.0*sm((fine-(al0*.42 if up[b] else 18))/70); y_=y_+np.stack([am*np.sin(fine/rng.uniform(17,24)+ph[0]),am*.8*np.sin(fine/rng.uniform(17,24)+ph[1]),0*fine],1); cu=np.linalg.norm(np.gradient(np.gradient(y_,axis=0),axis=0),axis=1); cu=np.convolve(np.pad(cu,6,mode='edge'),np.ones(13)/13,'valid')          # cut at its own height: the solver stretches a chain a little
    wt=np.cumsum(1/75+.055*np.exp(-(fine/11)**2)+np.minimum(np.sqrt(cu)*.27,.09)); Q=max(7,int(wt[-1]-wt[0])+2); g_=np.interp(np.linspace(wt[0],wt[-1],Q),wt,fine); c_=np.stack([np.interp(g_,fine,y_[:,i]) for i in range(3)],1); jq=0
    if up[b]: at=al[np.where(pin[b])[0][1]]; jq=int(np.searchsorted(g_,at)); jq=min(max(jq,1),len(g_)-2); g_[jq]=at; g_=np.insert(g_,jq,at); c_=np.stack([np.interp(g_,fine,y_[:,i]) for i in range(3)],1); Q+=1
    s=(g_/g_[-1])[:,None]; al=g_; LN[b]=g_[-1]      # rings where it bends
    t_=np.stack([np.interp(g_,fine,np.gradient(y_[:,i])) for i in range(3)],1); t_=nrm(t_); a_=np.zeros_like(t_); a_[0]=nrm(np.cross(t_[0],[.31,.2,.93])); 
    for i in range(1,Q): a_[i]=nrm(a_[i-1]-t_[i]*(a_[i-1]@t_[i]))
    b_=np.cross(t_,a_); nr=np.interp(g_,np.linspace(0,al0,M),near[b])[:,None]; c_=c_-nrm(c_[:1]-K.C)*(1.6*np.clip(1-g_/12,0,1))[:,None]; r=RB*nr*(.24+.76*sm((g_+1)/19))[:,None]*(1-.18*s)*(1-.5*np.clip((s-.93)/.07,0,1)); r=r*(1 if not HAND else (1+HAND*(hq.uniform(-.26,.20)+.09*np.sin(g_/hq.uniform(4,7)+hq.uniform(0,6))+.06*np.sin(g_/2.6+hq.uniform(0,6))))[:,None]*(1-HAND*.62*np.clip(1-(g_[-1]-g_)/11,0,1)**1.7)[:,None]); w=np.linspace(0,2*np.pi,G+1)[None]+rng.uniform(0,6); p=(c_[:,None]+(a_[:,None]*np.cos(w)[...,None]+b_[:,None]*np.sin(w)[...,None])*r[...,None]).reshape(-1,3)
    i=np.arange((Q-1)*(G+1)).reshape(Q-1,G+1)[:,:G]; i=(np.delete(i,jq,0) if jq else i).ravel(); f_=np.r_[np.c_[i,i+1,i+G+2],np.c_[i,i+G+2,i+G+1]]; j=int(rng.integers(6)) if b not in wire else 6; fold=np.array([.06,.5,.94,.5,.06,.5]);      # five sides, each with half the braid's width on it (folded evenly, the middle side had no width at all and showed as bars)
    ln=al[-1]-(al[jq] if jq else 0); vm=294-ln+(g_-(al[jq] if jq else 0)); vm=np.where(np.arange(Q)<=jq,g_+1,vm) if jq else vm; vv=np.broadcast_to(np.maximum(vm,0)[:,None],(Q,G+1)); put(p,f_,np.stack([(576+j*40+3+(.5+(fold[None]-.5)*np.interp(vm,[278,293],[1,.55])[:,None])*34)/1024,1-vv/300-.008],-1),p[f_[0,0]]-c_[0])
# the tie
if not LOOSE:
    g_=12; w=np.linspace(0,2*np.pi,g_+1); O=T2+n_*0; pf=[(-9,TR*1.0),(-6.,TR*1.14),(-1.,TR*1.17),(3.5,TR*1.13),(5.5,TR*.96)]; p=np.array([[O+n_*y+X3*np.cos(x_)*R_+Y3*np.sin(x_)*R_ for x_ in w] for y,R_ in pf]).reshape(-1,3); i=np.arange((len(pf)-1)*(g_+1)).reshape(-1,g_+1)[:,:g_].ravel(); f_=np.r_[np.c_[i,i+1,i+g_+2],np.c_[i,i+g_+2,i+g_+1]]; uu=np.broadcast_to(np.linspace(0,1,g_+1)[None],(len(pf),g_+1)); vv=np.broadcast_to(np.linspace(0,1,len(pf))[:,None],uu.shape); put(p,f_,np.stack([(20+uu*240)/1024,(8+vv*48)/1024],-1),p[f_[0,0]]-O)
V=np.concatenate(V); F=np.concatenate(F); UV_=np.concatenate(UV_); Nn=np.zeros_like(V); g_=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); [np.add.at(Nn,F[:,i],g_) for i in range(3)]; Nn=nrm(Nn)
neck=np.where(np.arange(len(V))>=cap,.55*sm((-60-V[:,2])/90),0); np.savez(WORK+'chains.npz',X=X,root=R0,up=up,ring=ring); np.savez(sys.argv[1],V=V,F=F,uv=UV_,N=Nn,cap=cap,P=P,T=T,UV=UV,H=H,hair=hair,neck=neck)
print('boxes and braids',nb,'tied back',int(up.sum()),'by ring',np.bincount(ring),'longest mm',LN.max().round(),'triangles',len(F),'scalp',ntri); q=V[cap:]; print('hair: breadth',np.ptp(q[:,0]).round(),'back',q[:,1].max().round(),'top',V[:,2].max().round(),'lowest',q[:,2].min().round())
