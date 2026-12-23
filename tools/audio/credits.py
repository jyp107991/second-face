"""credits.py : write CREDITS_AUDIO.md from manifest.csv. Run: python3 -I tools/credits.py"""
import csv,os,re
from collections import OrderedDict
H=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); R=list(csv.DictReader(open(os.path.join(H,'manifest.csv'),newline='')))
def rows(f): return sorted((r for r in R if f(r)),key=lambda r:r['file'])
def group(rs,key):
    g=OrderedDict()
    for r in rs: g.setdefault(key(r),[]).append(r['file'][:-4])
    return g
def names(l):
    g=OrderedDict()
    for n in l:
        m=re.match(r'(.*)_(\d+)$',n); g.setdefault(m[1] if m else n,[]).append(m[2] if m else '')
    return ', '.join(k+('_'+'/'.join(v) if v[0] else '') for k,v in g.items())
o=['# Audio credits','','Written by `tools/credits.py` from `manifest.csv`, which holds the source page, licence page, date and every change for each file.','',
'## 1. Attribution required (show this in the game\'s credits)','',
'All works in this section were changed for this game: cut, faded, filtered and levelled, some layered or combined, and encoded as Ogg Vorbis. The authors do not endorse the game.','',
'### Music: Scott Buckley','','Creative Commons Attribution 4.0 International, https://creativecommons.org/licenses/by/4.0/','']
for (t,p),n in group(rows(lambda r:r['author']=='Scott Buckley'),lambda r:(r['source_title'],r['source_page'])).items(): o.append("- '%s' by Scott Buckley - released under CC-BY 4.0. www.scottbuckley.com.au  \n  Source: %s (used as %s)"%(t,p,names(n)))
o+=['','### Music: Kevin MacLeod','']
for (t,p),n in group(rows(lambda r:r['author'].startswith('Kevin MacLeod')),lambda r:(r['source_title'],r['source_page'])).items(): o.append('- "%s" Kevin MacLeod (incompetech.com)  \n  Licensed under Creative Commons: By Attribution 4.0 License  \n  http://creativecommons.org/licenses/by/4.0/  \n  Source: %s (used as %s)'%(t,p,names(n)))
o+=['','### Music: Jason Shaw','','Music by audionautix.com. Creative Commons Attribution 4.0 International, https://creativecommons.org/licenses/by/4.0/','']
for (t,p),n in group(rows(lambda r:r['author'].startswith('Jason Shaw')),lambda r:(r['source_title'],r['source_page'].split(' ; ')[0])).items(): o.append('- "%s" by Jason Shaw, audionautix.com  \n  Source: %s (used as %s)'%(t,p,names(n)))
o+=['','### Sound effects: Mike Koenig','','From SoundBible.com, Creative Commons Attribution 3.0, https://creativecommons.org/licenses/by/3.0/','']
g=OrderedDict()
for r in rows(lambda r:r['author']=='Mike Koenig'):
    for t,p in zip(r['source_title'].split(' + '),r['source_page'].split(' ; ')): g.setdefault((t,p),[]).append(r['file'][:-4])
for (t,p),n in g.items(): o.append('- "%s" by Mike Koenig, CC BY 3.0  \n  Source: %s (used in %s)'%(t,p,names(n)))
o+=['','### Sound effects: recordists of the FSD50K dataset','','Taken from FSD50K (E. Fonseca, X. Favory, J. Pons, F. Font, X. Serra, 2020, https://doi.org/10.5281/zenodo.4060432), a published dataset of Freesound recordings in which each keeps the licence its recordist gave it. Creative Commons Attribution 3.0, https://creativecommons.org/licenses/by/3.0/','']
for (t,a,p),n in group(rows(lambda r:'freesound.org' in r['source_page'] and 'CC BY' in r['licence']),lambda r:(r['source_title'].split(' + ')[0],r['author'],r['source_page'].split(' ; ')[0])).items(): o.append('- "%s" by %s, CC BY 3.0  \n  Source: %s (used in %s)'%(t,a,p,names(n)))
o+=['','## 2. With thanks (no attribution required)','','### Field recordings from radio aporee ::: maps (Public Domain Mark 1.0, via archive.org)','']
for r in rows(lambda r:'aporee' in r['source_page']):
    o.append('- %s: "%s"  \n  %s (%s)'%(r['author'].split(' ; ')[0],r['source_title'].split(' + ')[0],r['source_page'].split(' ; ')[0],r['file'][:-4]))
o+=['','### Yellowstone sound library (public domain; the park asks for a credit where appropriate)','']
for (a,t,p),n in group(rows(lambda r:'nps.gov' in r['source_page']),lambda r:(r['author'],r['source_title'],r['source_page'])).items(): o.append('- National Park Service. %s: "%s"  \n  %s (%s)'%(a,t,p,names(n)))
o+=['','### SoundBible.com, public domain','']
for (a,t,p),n in group(rows(lambda r:r['author'] in('Ghost Rider','Kibblesbob')),lambda r:(r['author'],r['source_title'],r['source_page'])).items(): o.append('- %s: "%s"  \n  %s (%s)'%(a,t,p,names(n)))
o+=['','### FSD50K, recordings given to the public domain (CC0 1.0)','']
for (a,t,p),n in group(rows(lambda r:'freesound.org' in r['source_page'] and 'CC0' in r['licence']),lambda r:(r['author'],r['source_title'],r['source_page'])).items(): o.append('- %s: "%s"  \n  %s (%s)'%(a,t,p,names(n)))
o+=['','### CC0 1.0 libraries on archive.org','']
g=OrderedDict()
for r in rows(lambda r:'CC0' in r['licence']):
    for p in r['source_page'].split(' ; '):
        if 'aporee' in p or 'freesound.org' in p: continue
        a="Nicholas A. Judy, The Designer's Choice" if 'designers' in p else 'Ayetherah' if 'ayetherah' in p or 'wood-hit' in p else 'USC School of Cinematic Arts and the Sunset Editorial collection, given to the Internet Archive'
        g.setdefault(a,OrderedDict()).setdefault(p,[]).append(r['file'][:-4])
for a,ps in g.items():
    o.append('- '+a)
    for p,n in sorted(ps.items()): o.append('  - %s (%s)'%(p,names(n)))
ours=rows(lambda r:r['licence'].startswith('ours')); o+=['','## 3. Made for this game','']+['- %s: synthesised by `%s`'%(r['file'][:-4],r['source_page']) for r in ours]+['']
open(os.path.join(H,'CREDITS_AUDIO.md'),'w').write('\n'.join(o)); s='\n'.join(o)
miss=[r['file'] for r in R if not re.search(r'\b'+re.escape(re.sub(r'_\d+$','',r['file'][:-4])),s)]; print(len(o),'lines; files not named:',miss,'; e-mail signs:',s.count('@'))
