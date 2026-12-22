import sys,json,re
sys.path.insert(0,__file__.rsplit('/',1)[0])
from ia import get
import time
for i in sys.argv[1:]:
    d=json.loads(get('https://archive.org/metadata/'+i)); m=d['metadata']
    desc=m.get('description'); desc=' '.join(desc) if isinstance(desc,list) else str(desc)
    desc=re.sub('<[^>]+>',' ',desc)
    print('##',i,'|',m.get('title'),'|',m.get('creator'),'|',m.get('uploader'),'|',m.get('licenseurl'),'|',m.get('date'),'|',m.get('publicdate')); print('   ',desc[:900]); print('    files',len(d['files']))
    time.sleep(1)
