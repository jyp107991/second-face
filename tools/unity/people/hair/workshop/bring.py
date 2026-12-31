"""bring.py <artifact zip> [write]: what a data build made for the principals' bodies, put into the branch: their files, their rows in the catalogue and stamps, their skeletons' records in the fight's table."""
import zipfile,re,sys,os,subprocess,json
S='/tmp/claude-0/s/249632833858/scratchpad'; T=S+'/n4'; z=zipfile.ZipFile(sys.argv[1]); W='write' in sys.argv; B='unity/Assets/SecondFace/People/Rocketbox/'; F='files/'
show=lambda p: subprocess.run(['git','-C',T,'show','HEAD:'+p],capture_output=True,check=True).stdout
def put(p,b):
    q=T+'/'+p
    if W: os.makedirs(os.path.dirname(q),exist_ok=True); open(q+'.tmp','wb').write(b); os.replace(q+'.tmp',q)
d_=json.load(open(T+'/tools/unity/people/data/principals.json')); ids=[r['id'] for v in d_.values() if isinstance(v,list) for r in v if isinstance(r,dict) and 'id' in r]
own=[n for n in z.namelist() if n.startswith(F+B) and n[len(F+B):].split('/')[0].replace('.meta','') in ids]; put_=[]
if 'layers' in sys.argv: own+=[n for n in z.namelist() if n.startswith(F+B) and n.endswith(('_layers.bytes','_skin.bytes')) and n not in own]   # everybody's clothes (a change of RocketboxLayers.cs)
for n in own: put(n[len(F):],z.read(n)); put_.append(n[len(F):])
print('files of',len(ids),'bodies:',len(own))
# catalogue
HAS=[f for f in('RocketboxCatalog.asset','SkinStamps.json') if F+B+f in z.namelist()]; print('changed of the lists:',HAS)
for f in HAS:
    a=show(B+f).decode().split('\n'); b=z.read(F+B+f).decode().split('\n'); import difflib
    d=[l for l in difflib.unified_diff(a,b,lineterm='',n=0) if l[:1] in '+-' and l[:3] not in('+++','---')]
    rem=[l for l in d if l[0]=='-']; add=[l for l in d if l[0]=='+']; print(f,'removed',len(rem),'added',len(add)); print('\n'.join(x[:170] for x in rem[:8]))
    if f=='SkinStamps.json': SA,SB='\n'.join(a),'\n'.join(b)
    else: CB=z.read(F+B+f)
P='unity/Assets/SecondFace/Combat/CombatSet.asset'; old=show(P).decode().split('\n'); new=z.read(F+P).decode().split('\n')
def blocks(L):
    out=[];cur=[None,[]]
    for l in L:
        m=re.match(r'^    - Skeleton: (\w+)$',l)
        if m: out.append(cur); cur=[m.group(1),[l]]
        elif cur[0] is not None and not l.startswith('      '): out.append(cur); cur=[None,[l]]
        else: cur[1].append(l)
    out.append(cur); return out
A,C=blocks(old),blocks(new); ka={b[0] for b in A if b[0]}; kb={b[0] for b in C if b[0]}; KID=kb-ka; print('skeletons',len(ka),len(kb),'new',KID,'gone',ka-kb)
GONE=ka-kb; i=0;out=[];n_=0
for sk,ls in C:
    if sk in KID: out+=ls; n_+=1; continue
    if sk is None and not ls: continue
    while i<len(A) and A[i][0] is None and not A[i][1]: i+=1
    while A[i][0] in GONE: i+=1
    assert A[i][0]==sk,(i,A[i][0],sk); out+=A[i][1]; i+=1
while i<len(A) and (not A[i][1] or A[i][0] in GONE): i+=1
assert i==len(A),(i,len(A)); t='\n'.join(out)
for k in('TurnStamp','SeatStamp','Version'):
    x=[l for l in old if l.startswith('  '+k+': ')]; y=[l for l in new if l.startswith('  '+k+': ')]; print(k,x,y)
    if x and y and x!=y: assert t.count(x[0])==1; t=t.replace(x[0],y[0])
print('records put in',n_)
[put(B+f,z.read(F+B+f)) for f in HAS]; 'set' in sys.argv and put(P,t.encode())
open(S+'/pf/bring.lst','w').write('\n'.join(put_+[B+f for f in HAS]+([P] if 'set' in sys.argv else []))+'\n')
