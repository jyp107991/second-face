"""fieldcheck.py <tree...>: a field declared twice in one class, over every part of a partial class (CS0102), in the .cs changed since main; the working copy is read where it is on disk"""
import sys,re,subprocess,os,collections
MOD=r'(?:(?:public|private|internal|protected|static|readonly|const|volatile|new)\s+)+'
def strip(s):
    s=re.sub(r'//[^\n]*','',s); s=re.sub(r'/\*.*?\*/','',s,flags=re.S); return re.sub(r'\$?@?"(?:[^"\\\n]|\\.)*"','""',s)
def fields(s):
    s=strip(s)
    ns=re.search(r'namespace [\w.]+',s); ns=ns[0] if ns else ''
    out=[]; i=0; stack=[]; n=len(s); start=0; par=0
    while i<n:
        c=s[i]
        if c in '([': par+=1
        elif c in ')]': par-=1
        elif c=='{' and par==0:
            head=s[start:i].strip(); m=re.search(r'\b(class|struct|interface|namespace|enum)\s+([\w.]+)',head)
            if m and '=' not in head.split(m[0])[0]: stack.append((m[1],m[2])); start=i+1
            else:
                d=1; i+=1
                while i<n and d:
                    d+=(s[i]=='{')-(s[i]=='}'); i+=1
                rest=s[i:i+60].lstrip()
                if not (rest[:1] in ';,=.' and rest): start=i   # a body ends; an initializer goes on
                continue
        elif c=='}' and par==0:
            if stack: stack.pop()
            start=i+1
        elif c==';' and par==0:
            st=s[start:i].strip(); start=i+1
            if stack and stack[-1][0] in('class','struct'):
                st=re.sub(r'^(\[[^\]]*\]\s*)+','',st)
                m=re.match(MOD+r'(?!class|event)([\w.]+(?:<[^;={]*?>)?\??(?:\[[,\s]*\])*\??|\([^)]*\)(?:\[\])?)\s+(\w+\s*(?:=|,|$).*)',st,re.S)
                if m:
                    d=0; cur=''; parts=[]
                    for ch in m[2]:
                        d+=(ch in '([{<')-(ch in ')]}>' and d>0)
                        if ch==',' and d==0: parts.append(cur); cur=''
                        else: cur+=ch
                    parts.append(cur)
                    for p in parts:
                        w=re.match(r'\s*(\w+)\s*(=|$)',p)
                        if w: out.append(('.'.join(x[1] for x in stack),w[1]))
        i+=1
    return out
for t in sys.argv[1:]:
    g=lambda *a:subprocess.run(['git','-C',t,*a],capture_output=True,text=True).stdout
    ch=[f for f in set(g('diff','--name-only','origin/main').split('\n')) if f.endswith('.cs')]
    dirs={os.path.dirname(f) for f in ch}; allf=[f for f in g('ls-files','unity/Assets/SecondFace').split('\n') if f.endswith('.cs') and os.path.dirname(f) in dirs]
    seen=collections.defaultdict(list); tot=0
    for f in allf:
        p=os.path.join(t,f); s=open(p,encoding='utf-8').read() if os.path.exists(p) else g('show','HEAD:'+f)
        for k in fields(s): seen[(os.path.dirname(f),)+k].append(os.path.basename(f)); tot+=1
    bad=[(k,v) for k,v in seen.items() if len(v)>1]
    for k,v in bad[:20]: print(t.split('/')[-1],k[1],k[2],v)
    print(t.split('/')[-1],len(allf),'files,',tot,'fields,',len(bad),'declared twice')
