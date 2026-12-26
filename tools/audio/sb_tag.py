"""SoundBible tag listing: python3 sb_tag.py tag [maxpages]; prints url | licence | title | author | description"""
import sys,re,html,time,os
sys.path.insert(0,os.path.dirname(os.path.abspath(sys.argv[0])))
from ia import get
for tag in sys.argv[1].split(','):
    seen=set()
    for p in range(1,int(sys.argv[2])+1 if len(sys.argv)>2 else 5):
        u='https://soundbible.com/tags-%s%s.html'%(tag,'' if p==1 else '-%d'%p)
        try: s=get(u).decode('utf8','replace')
        except Exception as e: print('ERR',u,e); break
        time.sleep(2.2)
        it=re.findall(r"(?is)<h4>([^<]*)</h4>.*?<h3><a href='([^']+)'>(.*?)</a></h3>\s*<p>(.*?)</p>.*?<span>(.*?)</span>",s)
        n=0
        for lic,url,t,rest,au in it:
            if url in seen: continue
            seen.add(url); n+=1
            r=' '.join(html.unescape(re.sub('<[^>]+>',' ',rest)).split())[:130]+' | '+au
            print(url,'|',lic.strip(),'|',html.unescape(re.sub('<[^>]+>','',t)).strip(),'|',r)
        if n==0:
            if p==1: print('none parsed',u,len(s)); open('raw/dbg.html','w').write(s)
            break
