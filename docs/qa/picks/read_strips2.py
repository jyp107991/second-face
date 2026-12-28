# every hole of a shoulder strap over the band, in order of height: where it begins over the band and how long it is, and whether the vest has it too
import sys,os,collections,numpy as np
sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/look'); import sleeve1010
D=sys.argv[1]; sleeve1010.P=D+'/%s/%s_layers.bytes'
def line(T3,ax,at,along,lo,hi,step=.0025):
    a=T3[:,:,ax]-at; y=np.arange(lo,hi,step); c=np.zeros(len(y),bool)
    for k in range(len(T3)):
        s=a[k]; p=[]
        for i,j in((0,1),(1,2),(2,0)):
            if (s[i]<=0)!=(s[j]<=0): t=s[i]/(s[i]-s[j]); p.append(T3[k,i,along]+t*(T3[k,j,along]-T3[k,i,along]))
        if len(p)==2: c|=(y>=min(p)-1e-4)&(y<=max(p)+1e-4)
    return y,c
first=[];later=[]
for p in sorted(os.listdir(D)):
    if not os.path.exists(sleeve1010.P%(p,p)): continue
    B,L=sleeve1010.rd(p); V=L['vest'][0]; up,fr=2,1; s=L['straps'][0]; X=s[:,:3][L['straps'][2]]; VX=V[:,:3][L['vest'][2]]; w=s[:,up].min()+.025; zc=np.median(V[:,fr])
    for sx in(-1,1):
        for f in(-1,1):
            q,v=[x[(np.sign(x[:,:,fr].mean(1)-zc)==f)&(np.sign(x[:,:,0].mean(1))==sx)] for x in(X,VX)]; top=min(q[:,:,up].max(),v[:,:,up].max())-.02
            y,c=line(q,0,sx*.095,up,w,top); _,cv=line(v,0,sx*.095,up,w,top); h=~c&cv; i=0
            while i<len(y):
                if not h[i]: i+=1; continue
                k=i
                while k<len(y) and h[k]: k+=1
                n=(k-i)*.25; (first if y[i]-w<.075 else later).append((round(n,2),p,sx,f,round(100*(y[i]-w),1))); i=k
print('holes that begin at the band:',len(first),'cm least/median/most',np.round(np.percentile([x[0] for x in first],[0,50,100]),2) if first else ''); 
b=[x for x in later if x[0]>1]; print('holes further up:',len(later),'; over 1 cm:',len(b)); print(*sorted(b)[::-1][:8],sep='\n')
