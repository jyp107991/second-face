# a type's member declared twice under one name where one of them is no method (the compiler refuses it): <tree>, files changed since origin/main
import re,subprocess,sys
R=sys.argv[1]
fs=subprocess.run(['git','-C',R,'diff','--name-only','origin/main','HEAD','--','*.cs'],capture_output=True,text=True).stdout.split()
bad=0
MOD=r'(?:(?:public|private|internal|protected|static|readonly|const|sealed|override|virtual|abstract|new|event|partial|unsafe|volatile)\s+)+'
for f in fs:
    try: t=open(R+'/'+f,encoding='utf-8').read()
    except OSError: continue
    t=re.sub(r'"(?:\\.|[^"\\\n])*"','""',t); t=re.sub(r"'(?:\\.|[^'\\\n])'","' '",t); t=re.sub(r'//[^\n]*','',t); t=re.sub(r'/\*.*?\*/','',t,flags=re.S)
    # walk the braces: members sit directly in a type's body
    stack=[]; types={}; seg=''; i=0; par=0
    for c in t:
        if c in '([': par+=1
        elif c in ')]': par-=1
        if c=='{' and par==0:
            m=re.search(r'\b(?:class|struct|interface|enum)\s+(\w+)[^;{}]*$',seg)
            if m: stack.append((m.group(1),'enum' in m.group(0).split(m.group(1))[0]))
            else:
                if stack and stack[-1] and not stack[-1][1]: types.setdefault((tuple(s[0] for s in stack if s),),[]).append(seg)
                stack.append(None)
            seg=''
        elif c=='}' and par==0:
            if stack: stack.pop()
            seg=''
        elif c==';' and par==0:
            if stack and stack[-1] and not stack[-1][1]: types.setdefault((tuple(s[0] for s in stack if s),),[]).append(seg)
            seg=''
        else: seg+=c
    for k,ms in types.items():
        names={}
        for s in ms:
            s=re.sub(r'\[[^\]]*\]\s*(?=(?:public|private|internal|protected|static|\[))','',s.strip()); m=re.match(MOD,s)
            if not m: continue
            r=s[m.end():]; r0=re.split(r'=>|=(?!=)',r)[0]; meth='(' in re.sub(r'^\([^()]*\)','T',r0)
            if meth: ns=re.findall(r'(\w+)\s*(?:<[^<>]*>)?\s*\(',re.sub(r'^\([^()]*\)','T ',r0))[:1]
            else:
                x=re.sub(r'<[^<>]*>','',re.sub(r'<[^<>]*<[^<>]*>[^<>]*>','',r)); ns=re.findall(r'^[\w.?\[\], ]*?\b(\w+)\s*(?==|$|,|=>)',x.strip()) if ',' not in x else [y.split('=')[0].split()[-1] for y in re.sub(r'\([^()]*\)','',x).split(',') if y.split('=')[0].split()]
            for nme in (q for q in ns if re.fullmatch(r'[A-Za-z_]\w*',q)): names.setdefault(nme,[]).append(meth)
        for nme,l in names.items():
            if len(l)>1 and not all(l): bad+=1; print('  ',f.split('/')[-1],'.'.join(k[0]),nme,len(l))
print('namecheck:',len(fs),'files,',bad,'names taken twice')
