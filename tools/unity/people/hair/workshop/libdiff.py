import zipfile,json,hashlib,subprocess,re,collections,difflib
S='/tmp/claude-0/s/249632833858/scratchpad'; z=zipfile.ZipFile(S+'/r1/gen.zip'); B='unity/Assets/SecondFace/People/Rocketbox/'
ids={r['id'] for r in json.load(open(S+'/n4/tools/unity/people/data/principals.json'))['principals']}
tree={}
for l in subprocess.run(['git','ls-files','-s','--',B],capture_output=True,text=True,check=True).stdout.split('\n'):
    if l: m,h=l.split('\t'); tree[h]=m.split()[1]
c=collections.Counter(); diff=[]
for i in z.infolist():
    n=i.filename[6:]
    if not n.startswith(B) or i.filename.endswith('/'): continue
    w=n[len(B):].split('/')[0].replace('.meta',''); k=('own' if w in ids else 'lib',re.sub(r'.*?(_layers\.bytes|_skin\.bytes|\.[a-z0-9.]+)$',r'\1',n.split('/')[-1]))
    b=z.read(i); h=hashlib.sha1(b'blob %d\0'%len(b)+b).hexdigest()
    s='new' if n not in tree else 'same' if tree[n]==h else 'changed'; c[k+(s,)]+=1
    if s!='same' and not n.endswith('.bytes'): diff.append((n,s,b))
for k in sorted(c): print(k,c[k])
seen=set()
for n,s,b in diff:
    e=n.rsplit('.',1)[1]; w=n[len(B):].split('/')[0]
    if s=='new' or (e,w in ids) in seen: 
        if s=='new': print('NEW',n[len(B):])
        continue
    seen.add((e,w in ids)); a=subprocess.run(['git','show','HEAD:'+n],capture_output=True,check=True).stdout.decode().split('\n')
    d=[l for l in difflib.unified_diff(a,b.decode().split('\n'),lineterm='',n=0) if l[:3] not in('+++','---','@@ ') and not l.startswith('@@')]; print('---',n[len(B):],len(d)); print('\n'.join(x[:150] for x in d[:12]))
