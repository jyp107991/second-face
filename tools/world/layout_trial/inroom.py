import os
# how much of every map stands in a room (and would move with it), how much on open ground
import json,collections
R=os.environ['CONTENT'].rstrip('/')+'/'
M=json.load(open(R+'maps.json',encoding='utf8')); M=M if isinstance(M,dict) else {m['id']:m for m in M}
tot=collections.Counter(); rooms=0; keys=collections.Counter(); per=[]
for k,m in M.items():
    L=m['layout']; lg=m['legend']; H,W=len(L),max(map(len,L)); D=lambda c:lg.get(c) if isinstance(lg.get(c),dict) else {}
    wall=[[bool(D(c).get('wall')) for c in r.ljust(W)] for r in L]; w=lambda y,x:not(0<=y<H and 0<=x<W) or wall[y][x]
    nar=[[not wall[y][x] and ((w(y,x-1) and w(y,x+1)) or (w(y-1,x) and w(y+1,x))) for x in range(W)] for y in range(H)]
    lab=[[-1]*W for _ in range(H)]; sizes=[]
    for y in range(H):
        for x in range(W):
            if wall[y][x] or nar[y][x] or lab[y][x]>=0: continue
            i=len(sizes); st=[(y,x)]; lab[y][x]=i; n=0
            while st:
                a,b=st.pop(); n+=1
                for p,q in((a+1,b),(a-1,b),(a,b+1),(a,b-1)):
                    if 0<=p<H and 0<=q<W and not wall[p][q] and not nar[p][q] and lab[p][q]<0: lab[p][q]=i; st.append((p,q))
            sizes.append(n)
    big=max(range(len(sizes)),key=lambda i:sizes[i]) if sizes else -1
    rm={i for i,n in enumerate(sizes) if i!=big and 3<=n<=160}; rooms+=len(rm)
    for kind,v in m.items():
        if isinstance(v,list):
            for e in v:
                if isinstance(e,dict) and isinstance(e.get('x'),(int,float)) and isinstance(e.get('y'),(int,float)):
                    y,x=int(e['y']),int(e['x']); ins=0<=y<H and 0<=x<W and lab[y][x] in rm; tot[(kind,ins)]+=1
print(len(M),'maps',rooms,'rooms'); ks=sorted({k for k,_ in tot},key=lambda k:-(tot[(k,1)]+tot[(k,0)]))
for k in ks: print(k,'in rooms',tot[(k,True)],'outside',tot[(k,False)])
a=sum(v for (k,i),v in tot.items() if i); b=sum(tot.values()); print('all',a,'of',b,round(a/b*100),'%')
