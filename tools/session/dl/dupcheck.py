"""dupcheck.py <tree…>: methods declared twice with the same parameter types in one class's file (CS0111), and pattern: every .cs changed since main"""
import sys,re,subprocess,collections
def types(ps):
    out=[]; d=0; cur=''
    for c in ps:
        if c in '<([': d+=1
        if c in '>)]': d-=1
        if c==',' and d==0: out.append(cur); cur=''
        else: cur+=c
    if cur.strip(): out.append(cur)
    r=[]
    for p in out:
        p=re.sub(r'=.*$','',p,flags=re.S).strip(); p=re.sub(r'^\s*(this|params|in|ref|out)\s+','',p); p=re.sub(r'\s+\w+$','',p); r.append(re.sub(r'\s|(?<=[\w\]])\s+\w+(?=[,)])','',p))
    return tuple(r)
for t in sys.argv[1:]:
    g=lambda *a:subprocess.run(['git','-C',t,*a],capture_output=True,text=True).stdout
    files=[f for f in g('diff','--name-only','origin/main...HEAD').split('\n') if f.endswith('.cs')]; bad=0
    for f in files:
        s=g('show','HEAD:'+f); seen=collections.Counter(); depth=0; cls=[]
        s=re.sub(r'//[^\n]*','',s)
        heads=[h.start() for h in re.finditer(r'(?m)^    (?:\[[^\n]*\]\s*)*(?:\w+ )*(?:class|struct) ',s)]
        for m in re.finditer(r'(?m)^        (?:\[[^\n]*?\]\s*)*(?:(?:public|private|internal|protected|static|override|sealed|readonly|async|unsafe|virtual|abstract|partial) )+[\w<>\[\],.()? ]+? (\w+)\(([^{;=]*?)\)\s*(?:=>|\{|where|\n)',s):
            seen[sum(h<m.start() for h in heads),m[1],types(m[2])]+=1
        for k,c in seen.items():
            if c>1: print(t.split('/')[-1],f.split('/')[-1],k,c); bad+=1
    print(t.split('/')[-1],len(files),'files,',bad,'declared twice')
