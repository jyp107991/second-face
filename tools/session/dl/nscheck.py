"""nscheck.py <tree> <file.cs ...>: names of the project's own top-level types used in a file whose namespace it does not import (no compiler here)."""
import re,sys,os,glob,subprocess
tree=os.path.abspath(sys.argv[1]); since=next((a[6:] for a in sys.argv[2:] if a.startswith('since=')),'origin/main'); files=[a for a in sys.argv[2:] if not a.startswith('since=')]
if not files:
    g=lambda *a: subprocess.run(['git','-C',tree,*a],capture_output=True,text=True).stdout.split()
    files=[os.path.join(tree,f) for f in sorted(set(g('diff','--name-only',since+'...HEAD','--','*.cs')+g('diff','--name-only','HEAD','--','*.cs'))) if os.path.exists(os.path.join(tree,f))]
    assert files,'no changed .cs file found in '+tree
idx={}
src=subprocess.run(['git','-C','/tmp/claude-0/s/249632833858/scratchpad/v1','ls-files','unity/Assets/SecondFace/**/*.cs'],capture_output=True,text=True).stdout.split()
base='/tmp/claude-0/s/249632833858/scratchpad/v1/'
paths={base+p for p in src if os.path.exists(base+p)}|set(glob.glob(tree+'/unity/Assets/SecondFace/**/*.cs',recursive=True))
def bare(s):
    s=re.sub(r'//[^\n]*|/\*.*?\*/','',s,flags=re.S)
    return re.sub(r'@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"','""',s)
for p in paths:
    s=bare(open(p,encoding='utf-8-sig').read()); ns=re.search(r'^namespace ([\w.]+)',s,re.M); ns=ns[1] if ns else ''
    for m in re.finditer(r'^    (?:\[[^\n]*\]\s*)?(?:(?:public|internal|sealed|static|abstract|partial|readonly) )*(?:class|struct|enum|interface|record) (\w+)',s,re.M): idx.setdefault(m[1],set()).add(ns)
def look(raw,name):
    out=[]; s=bare(raw)
    use=set(re.findall(r'^using (?:static )?([\w.]+);',s,re.M)); alias=set(re.findall(r'^using (\w+) =',s,re.M))
    m=re.search(r'^namespace ([\w.]+)',s,re.M)
    if not m: return out
    parts=m[1].split('.'); use|={'.'.join(parts[:i+1]) for i in range(len(parts))}
    own=set(re.findall(r'(?:class|struct|enum|interface|record) (\w+)',s))|alias
    for m in re.finditer(r'(?<![\w.])([A-Z]\w+)\b(?=\s*[.<>(\s,;\)\[])',s):
        n=m[1]
        if n in idx and n not in own and not (idx[n]&use):
            ctx=s[m.start():m.end()+14].replace('\n',' ')
            if not re.match(r'\w+\s*(=(?!=)|:)',ctx): out.append((n,f"{name} ~{s[:m.start()].count(chr(10))+1}: {n} is in {sorted(idx[n])}: ...{ctx}"))
    return out
bad=0
for f in files:
    rel=os.path.relpath(f,tree); r=subprocess.run(['git','-C',tree,'show',f'{since}:{rel}'],capture_output=True,text=True) if not rel.startswith('..') else None
    was={n for n,_ in look(r.stdout,'')} if r and r.returncode==0 else set()   # a name the file already used so when it last compiled is its own
    for n,l in look(open(f,encoding='utf-8-sig').read(),os.path.basename(f)):
        if n not in was: print(l); bad+=1
print(bad,'to look at in',len(files),'files since',since)
