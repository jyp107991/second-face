"""ap.py 'words' [rows]: radio aporee field recordings on archive.org with a public domain or CC0 mark: id | title | creator | subject | description"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
def q(words,rows=25,extra=''):
    s='collection:radio-aporee-maps AND licenseurl:*publicdomain* AND (%s)%s'%(words,extra)
    u='https://archive.org/advancedsearch.php?'+urllib.parse.urlencode({'q':s,'rows':rows,'page':1,'output':'json','sort[]':'downloads desc'})+''.join('&fl[]='+f for f in('identifier','title','creator','description','licenseurl'))
    time.sleep(1); return json.load(urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=60))['response']
if __name__=='__main__':
    for w in sys.argv[2:]:
        r=q(w,int(sys.argv[1])); print('=== %s (%d)'%(w,r['numFound']))
        for d in r['docs']:
            de=re.sub(r'<[^>]+>|\s+',' ',str(d.get('description','')))
            print(' %s | %s | %s | %s'%(d['identifier'].replace('aporee_',''),d.get('title','')[:70],str(d.get('creator',''))[:24],de[:170]))
