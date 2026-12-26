"""Fetch archive.org item file lists into raw/cat/<id>.tsv: name, format, size, length"""
import sys,json,time,os
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from ia import get
base=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','raw','cat')
for i in sys.argv[1:]:
    p=os.path.join(base,i+'.tsv')
    if os.path.exists(p): continue
    d=json.loads(get('https://archive.org/metadata/'+i)); m=d.get('metadata',{})
    with open(p,'w') as f:
        f.write('#\t%s\t%s\t%s\t%s\n'%(m.get('title'),m.get('creator'),m.get('licenseurl'),m.get('uploader')))
        for x in d.get('files',[]):
            n=x['name']
            if x.get('source')=='original' and n.lower().endswith(('.wav','.mp3','.flac','.aif','.aiff','.ogg','.m4a')):
                f.write('%s\t%s\t%s\t%s\n'%(n,x.get('format'),x.get('size'),x.get('length')))
    print(i,sum(1 for _ in open(p))-1); time.sleep(1)
