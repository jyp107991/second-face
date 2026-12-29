"""intcheck.py <tree>: members declared internal in one assembly and named (Class.Member) from another; there is no InternalsVisibleTo in the game."""
import re,sys,os,glob
R=sys.argv[1]+'/unity/Assets/SecondFace/'; asm=lambda f:(lambda p:p[0] if p[0]!='Tests' else 'Tests/'+p[1])(os.path.relpath(f,R).split('/'))
F={f:open(f,encoding='utf-8',errors='replace').read() for f in glob.glob(R+'**/*.cs',recursive=True)}
if any('InternalsVisibleTo' in t for t in F.values()): print('InternalsVisibleTo is used: read by hand')
M={}; T={}
for f,t in F.items():
    cls=None
    for l in t.split('\n'):
        m=re.match(r'\s*(?:\[.*?\]\s*)?(?:(public|internal|private|protected)\s+)?(?:static |sealed |abstract |partial |readonly |unsafe )*(?:class|struct|enum|interface)\s+(\w+)',l)
        if m:
            cls=m[2]
            if m[1]=='internal' or (m[1] is None and re.match(r' {4}\S',l)): T.setdefault(m[2],set()).add(asm(f))
            continue
        m=re.match(r'\s*(?:\[.*?\]\s*)?internal\s+(?:static |const |readonly |override |sealed |unsafe |event |async )*[\w<>\[\],.?() ]+?\s(\w+)\s*(?:[=;({]|=>|$)',l)
        if m: 
            for c in set(re.findall(r'\b(?:class|struct)\s+(\w+)',t)): M.setdefault((c,m[1]),set()).add(asm(f))
n=0
for f,t in F.items():
    a=asm(f)
    for m in re.finditer(r'\b(\w+)\.(\w+)\b',t):
        o=M.get((m[1],m[2]))
        if o and a not in o: n+=1; print('  ',os.path.basename(f),t.count('\n',0,m.start())+1,m[0],'is internal to',*o)
    for c,o in T.items():
        if c=='State' or a in o or not re.search(r'\b%s\.'%c,t): continue
        if any(re.search(r'\bpublic\b[^\n]*\b(class|struct|enum|interface)\s+%s\b'%c,x) for x in F.values()): continue
        m=re.search(r'\b%s\.'%c,t); n+=1; print('  ',os.path.basename(f),t.count('\n',0,m.start())+1,c,'is a type internal to',*o)
print(os.path.basename(sys.argv[1].rstrip('/')),len(F),'files,',len(M),'internal members,',n,'named from outside')
