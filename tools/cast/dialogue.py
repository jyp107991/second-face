"""How our dialogue is written, in numbers (docs/DIALOGUE.md section 5): lengths, share of narration, questions to the player, variants, voices.
Run: python3 -I tools/cast/dialogue.py unity/Assets/StreamingAssets/content   (prints groups and numbers only, no names and no text)."""
import io,contextlib,sys,runpy,re,random,os,tempfile,collections as C
D=sys.argv[1]; tmp=tempfile.TemporaryDirectory(); sys.argv=['census',D,os.path.join(tmp.name,'census.csv')]  # (the census writes a table: not kept)
with contextlib.redirect_stdout(io.StringIO()): g=runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)),'census.py'))
N,T,talk,grp=[g[k] for k in('N','T','talk','grp')]
def tx(o): return [o] if isinstance(o,str) else [y for x in o for y in tx(x)] if isinstance(o,list) else tx(o.get('text','')) if isinstance(o,dict) else []
Q=re.compile(r'"([^"]+)"'); W=lambda s:re.findall(r"[a-z']+",s.lower()); nw=lambda s:len(s.split())
A=[i for i in N if talk(i)]; nodes=C.defaultdict(list); say=C.defaultdict(list); var=C.Counter(); cnt=C.Counter()
for t in T.values():
    for n in t['nodes'].values():
        cnt[t['owner']]+=1; var[t['owner']]+=isinstance(n['text'],list)
        for x in tx(n['text']):
            nodes[t['owner']].append(x)
            if (n.get('speaker') or t['owner'])==t['owner']: say[t['owner']]+=Q.findall(x)
ASK=re.compile(r"\b(you|your)\b[^.?!]*\?"); FEEL=re.compile(r"\b(I feel|I felt|I'm (afraid|scared|sorry|sad|angry|happy|lonely|ashamed|proud)|I love|I was (afraid|scared|ashamed)|I miss|I trust you|I hate)\b")
print('people',len(A),'texts',sum(len(nodes[i]) for i in A),'words',sum(nw(y) for i in A for y in nodes[i]))
for name,G in(('all',None),('companions, loved',('1a',)),('companions, other',('1b',)),('main opponents',('2a',)),('main story',('3',)),('quest people',('4a','4b')),('traders, residents',('5','6a'))):
    I=[i for i in A if G is None or grp(i) in G]; x=[y for i in I for y in nodes[i]]; L=sorted(nw(y) for y in x); s=[y for i in I for y in say[i]]; q=sum(nw(z) for y in x for z in Q.findall(y)); p=lambda a,b:'%3d%%'%round(100*a/b)
    end=sum(nw(re.split(r'(?<=[.!?])\s+',y.strip())[-1])<=5 for y in x)
    print('%-20s people %3d texts %4d median %2d | over 60 %s over 100 %s over 200 %d | narration %s | asks about the player %d of %d | names a feeling %.1f%% | changes %s | ends short %s'%(name,len(I),len(x),L[len(L)//2],p(sum(k>60 for k in L),len(L)),p(sum(k>100 for k in L),len(L)),sum(k>200 for k in L),p(sum(L)-q,sum(L)),sum(bool(ASK.search(y)) for y in s),len(s),100*sum(bool(FEEL.search(y)) for y in s)/len(s),p(sum(var[i] for i in I),sum(cnt[i] for i in I)),p(end,len(x))))
def voices(I,label):
    P=[i for i in I if sum(len(W(x)) for x in say[i])>=600]; top=[w for w,_ in C.Counter(w for i in P for x in say[i] for w in W(x)).most_common(120)]; ok=tot=0; random.seed(1)
    for _ in range(20):
        a,b={},{}
        for i in P:
            l=say[i][:]; random.shuffle(l)
            for d,h in((a,l[::2]),(b,l[1::2])): c=C.Counter(w for x in h for w in W(x)); d[i]=[c[w]/sum(c.values()) for w in top]
        R=range(len(top)); mu=[sum(a[i][k] for i in P)/len(P) for k in R]; sd=[(sum((a[i][k]-mu[k])**2 for i in P)/len(P))**.5 or 1 for k in R]
        for i in P: d={j:sum(abs(b[i][k]-a[j][k])/sd[k] for k in R) for j in P}; ok+=min(d,key=d.get)==i; tot+=1
    print('voices told apart by common words:',label,len(P),'people, %.0f%% (chance %.0f%%)'%(100*ok/tot,100/len(P)))
voices([i for i in A if grp(i) in('1a','1b')],'companions'); voices([i for i in A if grp(i) in('1a','1b','2a','3')],'everybody of weight')
