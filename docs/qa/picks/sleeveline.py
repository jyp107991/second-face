# whose arm points change their mark when the line is read on the clothed point, kept 3 mm off (sleeve pick 1): all 79 people as the gate dresses them
import sys; sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/look'); from sg2 import *; from who_sleeve import W as DR
TH=dict(cargo=6,boots=4,gaiter=8,bomber=9,vest=10,straps=17,cape=19,belt=11,wraps=4,shins=15)
import collections
A=[];tot=0
for who in sorted(DR,key=str.lower):
    worn=DR[who][2]
    try: r=run(who,next((l for l in worn if l in('bomber','cape','gaiter','vest','cargo','boots')),'cargo'))
    except Exception as e: print(who,'not read',type(e).__name__,e); continue
    names,V,W,T,B,Q,M,k=r; P,N,mk,pt=world(*r); out={}
    for side,(g,h) in(('L',(3,4)),('R',(6,7))):
        ups=[Q[j][0][0][0] for j in range(len(P)) if pt[j][0]==g]; los=[Q[j][0][0][0] for j in range(len(P)) if pt[j][0]==h]
        u=max(set(ups),key=ups.count); lo=max(set(los),key=los.count); a=np.linalg.inv(B[u].T)[:3,3]; b=np.linalg.inv(B[lo].T)[:3,3]; ab=b-a; f=lambda q:float(np.dot(q-a,ab)/np.dot(ab,ab))
        for j in range(len(P)):
            if pt[j][0]!=g: continue
            w=[l for i,(l,_) in enumerate(names) if mk[j]>>i&1 and l in worn]; off=max([TH[l] for l in w],default=0)/1000
            if f(P[j])<.65<=f(P[j]+N[j]*(off+.003)) and off>0: out.setdefault(side,[]).append((round(f(P[j]),3),round(f(P[j]+N[j]*off),3),max(w,key=TH.get)))
    if out: A.append(who); print(who,'man' if DR[who][0] else 'woman',{s:[(x[0],x[1],x[2]) for x in v] for s,v in out.items()})
print(len(A),'people:',' '.join(A))
