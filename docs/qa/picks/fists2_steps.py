"""fists2_steps.py <tracks.json>: frames of a recorded step the gate reads as a planted foot sliding, beside the game's own step (docs/qa/picks/fists2.txt)"""
import math
P,TT,LIFT=0.15,0.3,0.05
def arc(t,t0,t1,offs,ons,L=LIFT):
    if t<=t0 or t>=t1: return 0.
    u=(t-t0)/(t1-t0); x=math.sin(math.pi*u); return L*((x) if (offs if u<.5 else ons) else x*x)
def travel(t):
    u=min(1,max(0,(t-P)/(1-2*P))); return u**3*(10-15*u+6*u*u)
def count(D,phase,heelfirst=False,T=TT,k=1.,rest=0.):
    fps=60; F=[]
    for i in range(-10,60):
        t=min(1,max(0,((i+phase)/fps)/T)); x=D*travel(t)
        h=arc(t,0,1-P if heelfirst else 1,False,heelfirst,LIFT*k); b=arc(t,P,1 if heelfirst else 1-P,True,not heelfirst,LIFT*k)
        F.append((x,h,b))
    n=len(F); low=[min(h,b)+rest for _,h,b in F]; sp=[abs(F[min(n-1,i+1)][0]-F[max(0,i-1)][0])/(min(n-1,i+1)-max(0,i-1))*fps for i in range(n)]
    on=[low[i]<.025 and sp[i]<1 for i in range(n)]
    c=0; pk=0
    for i in range(1,n):
        v=(F[i][0]-F[i-1][0])*fps*100
        if on[i] and v>10: c+=1; pk=max(pk,v)
    return c,pk
import json,sys,math,numpy as np
synth=count
def R(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
fl=lambda v: v*np.array([1,0,1.])
def planted(low,sp):
    on=(low<.025)&(sp<1); spans=[];i=0;n=len(on)
    while i<n:
        if on[i]:
            j=i
            while j<n and on[j]: j+=1
            if spans and i-spans[-1][1]<=2: spans[-1][1]=j
            else: spans.append([i,j])
            i=j
        else: i+=1
    k=np.zeros(n,bool); sp2=[]
    for a,b in spans:
        if b-a>=3: k[a:b]=True; sp2.append((a,b))
    return k,sp2
def steps(name,d):
    out=[]; T=d['T']; fps=60
    lows=[]; feet={}
    for s in('Left','Right'):
        an=np.array(T[s+'Foot']['p']); to=np.array(T[s+'Toes']['p']); Q=[R(q) for q in T[s+'Foot']['q']]
        v=np.linalg.norm(np.gradient(fl(an),axis=0),axis=-1)*fps; still=v<.1
        if still.sum()<5: still=v<=np.percentile(v,20)
        pit=np.degrees(np.arctan2((to-an)[:,1],np.linalg.norm(fl(to-an),axis=-1))); idx=np.where(still)[0]; ref=idx[np.argsort(pit[idx])[len(idx)//2]]
        fw=fl(to[ref]-an[ref]); fw/=np.linalg.norm(fw); hw=np.array([an[ref][0],to[ref][1],an[ref][2]])-.04*fw; bw=to[ref]
        lh=Q[ref].T@(hw-an[ref]); lb=Q[ref].T@(bw-an[ref]); H=np.array([an[i]+Q[i]@lh for i in range(len(an))]); B=np.array([an[i]+Q[i]@lb for i in range(len(an))])
        feet[s]=(an,H,B,v,still); lows.append(np.percentile(np.minimum(H[:,1],B[:,1])[still],20))
    fl0=min(lows)
    for s,(an,H,B,v,still) in feet.items():
        h=H[:,1]-fl0; b=B[:,1]-fl0; k,sp=planted(np.minimum(h,b),v)
        hv=np.r_[0,np.linalg.norm(np.diff(fl(H),axis=0),axis=-1)*fps*100]; bv=np.r_[0,np.linalg.norm(np.diff(fl(B),axis=0),axis=-1)*fps*100]
        bd=(b<=b.min()+.02)&(b<=h+.02); hd=(h<=h.min()+.02)&(h<=b+.02); sl=np.where(bd,bv,np.where(hd,hv,0)); over=k&(sl>10)
        for (a0,a1),(b0,b1) in zip(sp,sp[1:]):
            D=np.linalg.norm(fl(an[min(b0+4,len(an)-1)]-an[max(a1-6,0)]))
            if D<.05: continue
            # frames over 10 cm/s about this swing: the lift's last 12 planted and the landing's first 12
            lo=over[max(a0,a1-12):a1].sum(); la=over[b0:min(b1,b0+12)].sum(); out.append((name,s,D,(b0-a1)/fps,int(lo),int(la),max(np.minimum(h,b)[a1:b0].max() if b0>a1 else 0,0),v[a1-1:b0+1].max()))
    return out
if __name__=='__main__':
    d=json.load(open(sys.argv[1])); A=[]
    for n in d:
        if n.endswith('_mir'): continue
        A+=steps(n,d[n])
    print(len(A),'swings of 5 cm or more in',len({a[0] for a in A}),'takes')
    for lo,hi in((.05,.1),(.1,.15),(.15,.25),(.25,.4),(.4,2)):
        x=[a for a in A if lo<=a[2]<hi]
        if not x: continue
        c=[a[4]+a[5] for a in x]; Dm=float(np.median([a[2] for a in x])); sy=[synth(Dm,p/10)[0] for p in range(10)]
        print('%.2f-%.2f m: n %d; sliding frames a step, recorded: mean %.1f median %.1f (lift %.1f, landing %.1f); the game\'s step of %.2f m: %.1f | swing time %.2f s, sole up %.1f cm, ankle peak %.1f m/s'%(lo,hi,len(x),np.mean(c),np.median(c),np.mean([a[4] for a in x]),np.mean([a[5] for a in x]),Dm,np.mean(sy),np.median([a[3] for a in x]),100*np.median([a[6] for a in x]),np.median([a[7] for a in x])))
