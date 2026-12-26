"""Files out of the fighters' zip on the web, by ranges, so that 260 MB are fetched and not 9.9 GB (figshare file 24601187, CC0: karate.py names
the source). Names are checked before anything is written.

    python3 -I tools/qa/calibration/karate_fetch.py list <regex>
    python3 -I tools/qa/calibration/karate_fetch.py get "S01-E0[12]-T0[12]" <an empty folder>
"""
import sys,re,os,struct,zlib,urllib.request,subprocess
from concurrent.futures import ThreadPoolExecutor
URL='https://ndownloader.figshare.com/files/24601187'; SIZE=9865898389
def rng(a,b):
    r=subprocess.run(['curl','-sS','-L','-m','300','--retry','4','-r',f'{a}-{b}',URL],capture_output=True); assert len(r.stdout)==b-a+1,(len(r.stdout),r.stderr[:200]); return r.stdout
def directory():
    t=rng(SIZE-70000,SIZE-1); i=t.rfind(b'PK\x05\x06'); n,sz,off=struct.unpack('<HII',t[i+10:i+20])
    if off==0xffffffff or n==0xffff or sz==0xffffffff:
        j=t.rfind(b'PK\x06\x06'); n,sz,off=struct.unpack('<QQQ',t[j+32:j+56])
    d=rng(off,off+sz-1); p=0; out=[]
    while p<len(d) and d[p:p+4]==b'PK\x01\x02':
        m,cs,us=struct.unpack('<H',d[p+10:p+12])[0],*struct.unpack('<II',d[p+20:p+28]); nl,el,cl=struct.unpack('<HHH',d[p+28:p+34]); lo=struct.unpack('<I',d[p+42:p+46])[0]
        name=d[p+46:p+46+nl].decode('utf-8','replace'); e=d[p+46+nl:p+46+nl+el]; q=0
        while q+4<=len(e):
            h,l=struct.unpack('<HH',e[q:q+4]); b=e[q+4:q+4+l]; q+=4+l
            if h==1:
                k=0
                if us==0xffffffff: us=struct.unpack('<Q',b[k:k+8])[0]; k+=8
                if cs==0xffffffff: cs=struct.unpack('<Q',b[k:k+8])[0]; k+=8
                if lo==0xffffffff: lo=struct.unpack('<Q',b[k:k+8])[0]; k+=8
        out.append((name,m,cs,us,lo)); p+=46+nl+el+cl
    return out
def get(e,out):
    name,m,cs,us,lo=e; base=os.path.basename(name); assert re.fullmatch(r'[\w.\-]+',base),base
    h=rng(lo,lo+29); nl,el=struct.unpack('<HH',h[26:30]); b=rng(lo+30+nl+el,lo+30+nl+el+cs-1); b=zlib.decompress(b,-15) if m==8 else b; assert len(b)==us
    p=os.path.join(out,base); open(p+'.tmp','wb').write(b); os.replace(p+'.tmp',p); return base,us
D=directory(); L=[e for e in D if re.search(sys.argv[2],e[0])]
if sys.argv[1]=='list':
    print(len(D),'in the zip,',len(L),'match,',sum(e[2] for e in L)//1000000,'MB'); [print(e[0],e[3]) for e in L[:int(sys.argv[3]) if len(sys.argv)>3 else 60]]
else:
    with ThreadPoolExecutor(6) as x: [print(*r) for r in x.map(lambda e:get(e,sys.argv[3]),L)]
