"""ownercheck.py <trees> (against /home/user/second-face, which compiles: only what is new is told): Type.Name where the type is ours and declares no such name in its own braces (partials joined, bases followed): what callcheck does not see"""
import sys,re,os,subprocess,collections
BLANK=re.compile(r'//[^\n]*|/\*.*?\*/|\$?@?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\])\'',re.S)
KNOWN=None
for t in ['/home/user/second-face']+sys.argv[1:]:
    fs=[f for f in subprocess.run(['git','-C',t,'ls-files','unity/Assets/SecondFace/**/*.cs','unity/Assets/SecondFace/*.cs'],capture_output=True,text=True).stdout.split() if os.path.exists(t+'/'+f)]
    src={f:BLANK.sub(lambda m:' '*len(m[0]) if '\n' not in m[0] else re.sub(r'[^\n]',' ',m[0]),open(t+'/'+f,encoding='utf-8-sig').read()) for f in fs}
    body=collections.defaultdict(str); base=collections.defaultdict(set); kinds=collections.defaultdict(set)
    for f,s in src.items():
        for m in re.finditer(r'\b(class|struct|enum|interface)\s+([A-Z]\w*)(?:<[^>{]*>)?\s*(?::\s*([^{]*?))?\s*(?:where[^{]*)?\{',s):
            i=m.end(); d=1
            while d and i<len(s): d+=(s[i]=='{')-(s[i]=='}'); i+=1
            body[m[2]]+=s[m.end():i]; kinds[m[2]].add(m[1])
            if m[3]: base[m[2]]|={x.strip().split('<')[0].split('.')[-1] for x in m[3].split(',')}
    def has(c,n,seen=()):
        if c not in body: return True   # not ours: cannot say
        return bool(re.search(r'\b'+n+r'\b',body[c])) or any(b not in seen and has(b,n,(*seen,c)) for b in base[c] if not re.match(r'I[A-Z]',b))
    bad={}
    for f,s in src.items():
        for m in re.finditer(r'(?<![\w.])((?:[A-Z]\w*\.)*[A-Z]\w*)\.([A-Z]\w*)',s):
            c=m[1].split('.')[-1]
            if c in body and not has(c,m[2]): bad.setdefault((f.split('/')[-1],c+'.'+m[2]),s[:m.start()].count('\n')+1)
    if KNOWN is None: KNOWN=set(bad); continue
    bad={k:v for k,v in bad.items() if k not in KNOWN}
    print(t.split('/')[-1],len(fs),'files,',len(bad),'not declared by their owner')
    for (a,b),l in sorted(bad.items())[:25]: print('  ',a,b,'line',l)
