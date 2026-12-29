"""q.py [top] <ref> <Class.Test[;Class.Test...]>: puts a line on the queue; looks in the pushed branch whether each test is there and whether it is Heavy or Explicit (such a line goes out with HEAVY:)"""
import sys,subprocess,re,os
a=sys.argv[1:]; top=a[0]=='top'; a=a[1:] if top else a; ref,tests=a; R='/home/user/second-face'
G=lambda *x:subprocess.run(['git','-C',R,*x],capture_output=True,text=True)
G('fetch','-q','origin',ref); T='unity/Assets/SecondFace/Tests'; kinds={}
for t in tests.split(';'):
    c,_,m=t.partition('.'); f=G('grep','-l','class '+c+r'\b','FETCH_HEAD','--',T).stdout.split()
    if not f: sys.exit('no class '+c+' on '+ref)
    s=''.join(G('show',x).stdout for x in f); body=[]
    ms=[x for x in re.finditer(r'((?:^[ \t]*\[[^\n]*\][ \t]*\n)*)([^\n]*\b(?:void|IEnumerator)\s+(\w+)\s*\()',s,re.M)]
    if m and not any(x[3]==m for x in ms): sys.exit('no test '+t+' on '+ref)
    cl=re.search(r'((?:^[ \t]*\[[^\n]*\][ \t]*\n)*)[^\n]*class '+c+r'\b',s,re.M); all_=lambda x:re.search(r'Explicit|Category\("Heavy"\)',x)
    h=[bool(all_(x[1]+x[2]) or all_(cl[1])) for x in ms if (x[3]==m if m else re.search(r'\[(Unity)?Test',x[1]+x[2]))]
    kinds[t]=h
heavy=any(any(h) for h in kinds.values())
if heavy and not all(all(h) for h in kinds.values()): print('note: heavy and light tests in one line; the whole goes out with HEAVY')
line=f"{ref}|{'HEAVY:' if heavy else ''}{';'.join('SecondFace.Tests.'+t for t in tests.split(';'))}|\n"
q='/tmp/claude-0/s/249632833858/scratchpad/dl/queue.txt'; s=open(q).read(); s=line+s if top else s+line; open(q+'.tmp','w').write(s); os.replace(q+'.tmp',q); print('queued',line.strip()[:150])
