"""SoundBible: read the item's own page (licence, author, title, description), download wav (fallback mp3) -> raw/soundbible/<id>.*; prints events"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
import html,glob
D=os.path.join(RAW,'soundbible')
def page(slug):
    """slug '2120-9mm-Gunshot' -> dict from the item page, cached in raw/soundbible/meta.json"""
    os.makedirs(D,exist_ok=True); mp=os.path.join(D,'meta.json'); m=json.load(open(mp)) if os.path.exists(mp) else {}
    i=slug.split('-')[0]
    if i in m: return m[i]
    u='https://soundbible.com/%s.html'%slug; s=open(fetch(u,os.path.join(D,i+'.html'),2.2),encoding='utf8',errors='replace').read()
    t=re.search(r'(?is)<title>(.*?)</title>',s).group(1); 
    lic=re.search(r'(?is)License</h5>\s*(?:<[^>]+>\s*)*([^<]+)',s); lic=lic.group(1).strip() if lic else '?'
    body=re.sub(r'(?is)<(script|style)[^>]*>.*?</\1>',' ',s); body=re.sub('<[^>]+>','\n',body); L=[html.unescape(l).strip() for l in body.split('\n') if l.strip()]
    k=L.index('License') if 'License' in L else 0; m=json.load(open(mp)) if os.path.exists(mp) else {}
    m[i]=dict(slug=slug,title=html.unescape(t).split(' Sounds |')[0].split(' |')[0].strip(),author=L[k-1] if k else '?',lic=lic,desc=' '.join(L[1:6])[:300],page=u,date=time.strftime('%Y-%m-%d',time.gmtime()))
    json.dump(m,open(mp,'w'),indent=1); os.remove(os.path.join(D,i+'.html')); return m[i]
def get_sb(slug):
    p=page(slug); i=slug.split('-')[0]
    if p['lic'] not in('Attribution 3.0','Public Domain'): raise SystemExit('licence refused: %s %s'%(slug,p['lic']))
    f=os.path.join(D,i+'.wav')
    if not os.path.exists(f):
        fetch('https://soundbible.com/grab.php?id=%s&type=wav'%i,f,2.2)
        if open(f,'rb').read(4)!=b'RIFF':
            print('not wav',open(f,'rb').read(16)); os.remove(f); fetch('https://soundbible.com/grab.php?id=%s&type=mp3'%i,f,2.2)
    return f,p
def src_sb(slug):
    p=page(slug); pd=p['lic']=='Public Domain'
    return dict(title=p['title'],author=p['author'] if p['author'] not in('','?','License') else 'unnamed (SoundBible)',page=p['page'],lic='Public domain' if pd else 'CC BY 3.0',licurl=PDM if pd else 'https://creativecommons.org/licenses/by/3.0/',date=p['date'])
if __name__=='__main__':
    for a in sys.argv[1:]:
        s,*r=a.split('|'); prom=float(r[0]) if r else 12; dist=float(r[1]) if len(r)>1 else .12
        f,p=get_sb(s); x=load(f); ev,fl=events(x,prom,dist)
        print('## %s | %s | %s | %s'%(s,p['lic'],p['author'],p['desc'][:160])); print('   %.1fs peak %.1f floor %.1f roll %.0f'%(len(x)/SR,db(np.abs(x).max()),fl,rolloff(x)))
        print('  '+' '.join('%.2f-%.2f(%.0f,s%.0f,c%.1f)'%(a,b,k,s,c/1000) for a,b,k,s,c in ev[:40]))
