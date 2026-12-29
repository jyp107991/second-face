import json,os,statistics as st
R=os.environ['CONTENT'].rstrip('/')+'/'; M=json.load(open(R+'maps.json',encoding='utf8')); M=M if isinstance(M,dict) else {m['id']:m for m in M}
allb=[]; per={}
for k,m in M.items():
    L=m['layout']; lg=m['legend']; H,W=len(L),max(map(len,L)); D=lambda c:lg.get(c) if isinstance(lg.get(c),dict) else {}
    wall=[[bool(D(c).get('wall')) for c in r.ljust(W)] for r in L]; w=lambda y,x:not(0<=y<H and 0<=x<W) or wall[y][x]
    nar=[[not wall[y][x] and ((w(y,x-1) and w(y,x+1)) or (w(y-1,x) and w(y+1,x))) for x in range(W)] for y in range(H)]
    lab=[[-1]*W for _ in range(H)]; S=[]
    for y in range(H):
        for x in range(W):
            if wall[y][x] or nar[y][x] or lab[y][x]>=0: continue
            i=len(S); s=[(y,x)]; lab[y][x]=i; c=[]
            while s:
                a,b=s.pop(); c.append((a,b))
                for p,q in((a+1,b),(a-1,b),(a,b+1),(a,b-1)):
                    if 0<=p<H and 0<=q<W and not wall[p][q] and not nar[p][q] and lab[p][q]<0: lab[p][q]=i; s.append((p,q))
            S.append(c)
    if not S: continue
    big=max(range(len(S)),key=lambda i:len(S[i]))
    b=[(2*(max(p for p,_ in c)-min(p for p,_ in c)+1),2*(max(q for _,q in c)-min(q for _,q in c)+1)) for i,c in enumerate(S) if i!=big and 3<=len(c)<=160]
    per[k]=b; allb+=b
sh=sorted(min(x) for x in allb); lo=sorted(max(x) for x in allb); q=lambda a,p:a[int(p*(len(a)-1))]
print(len(allb),'rooms inside; short side m',[q(sh,p) for p in(.1,.5,.9)],'long side',[q(lo,p) for p in(.1,.5,.9)],'area',[q(sorted(a*b for a,b in allb),p) for p in(.1,.5,.9)])
for k in('md_market','md_precinct','md_crown','md_stacks','md_lantern','hc_terrace','hc_board'):
    b=per.get(k,[]); print(k,len(b),[f'{a}x{c}' for a,c in b][:14])
