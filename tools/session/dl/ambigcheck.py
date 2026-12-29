"""names of types declared in more than one namespace, used unqualified in a changed file whose usings hold both. usage: ambigcheck.py <tree> <since rev> [--was: read the files at HEAD]"""
import re,subprocess,sys,collections
R=sys.argv[1]; since=sys.argv[2]; was='--was' in sys.argv
def sh(*a): return subprocess.run(a,cwd=R,capture_output=True,text=True).stdout
D=collections.defaultdict(set); cur={}
for l in sh('git','grep','-nE',r'^namespace |^\s*(public|internal)?\s*(static |sealed |abstract |partial |readonly )*(class|struct|enum|interface|record)\s+\w+','HEAD','--','unity/Assets/SecondFace').splitlines():
    p=l.split(':',3)
    if not p[1].endswith('.cs'): continue
    t=p[3]
    m=re.match(r'namespace\s+([\w.]+)',t)
    if m: cur[p[1]]=m[1]; continue
    m=re.match(r'(\s*)(?:public |internal )?(?:static |sealed |abstract |partial |readonly )*(?:class|struct|enum|interface|record)\s+(\w+)',t)
    if m and len(m[1])<=4: D[m[2]].add(cur.get(p[1]))
dup={k:v for k,v in D.items() if len(v-{None})>1}
print(len(dup),"names in two namespaces",{k:sorted(x for x in v if x) for k,v in dup.items()})
n=0
for f in sh('git','diff','--name-only',since,'--').split():
    if not f.endswith('.cs'): continue
    t=sh('git','show','HEAD:'+f) if was else open(f'{R}/{f}',encoding='utf-8').read()
    m=re.search(r'^namespace\s+([\w.]+)',t,re.M)
    if not m: continue
    own=m[1]; us=set(re.findall(r'^\s*using\s+([\w.]+);',t,re.M)); code=re.sub(r'"(?:[^"\\\n]|\\.)*"','""',re.sub(r'//.*','',t))
    for k,v in dup.items():
        hit=v&us
        if len(hit)<2 or any(own==x or own.startswith(x+'.') for x in v) or re.search(r'using\s+'+k+r'\s*=',t): continue
        for u in re.finditer(r'(?<![\w.])'+k+r'(?!\w)',code): print(f,code[:u.start()].count('\n')+1,k,sorted(hit)); n+=1
print(n,'to look at')
