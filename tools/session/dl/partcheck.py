"""partcheck.py <tree>...: a method of the same name and kinds of arguments declared twice in one partial class, across its files"""
import re,glob,collections,sys
for t in sys.argv[1:]:
    D=collections.defaultdict(list); n=0
    for f in glob.glob(t+'/unity/Assets/SecondFace/**/*.cs',recursive=True):
        s=open(f,encoding='utf8').read(); m=re.search(r'^    (?:public |internal |sealed |static |abstract )*partial class (\w+)',s,re.M)
        if not m: continue
        n+=1; ns=(re.search(r'^namespace ([\w.]+)',s,re.M) or [0,''])[1]
        for k in re.finditer(r'^        (?:public|private|internal|protected)[^=;\n(]*?\b(\w+)(?:<[^>(]*>)?\(([^)]*)\)',s,re.M):
            a=[re.sub(r'\s+\w+\s*(=.*)?$','',re.sub(r'^(?:\[[^\]]*\]\s*)?(?:ref|out|in|params|this)\s+','',x.strip())) for x in re.split(r',(?![^<(]*[>)])',k[2]) if x.strip()]
            D[ns,m[1],k[1],','.join(a)].append(f.split('/')[-1])
    bad={k:v for k,v in D.items() if len(v)>1}; print(t.split('/')[-1],n,'files of partial classes,',len(bad),'twice',list(bad.items())[:6])
