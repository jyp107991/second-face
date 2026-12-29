import sys,glob,xml.etree.ElementTree as E,collections
for f in glob.glob(sys.argv[1]+'/**/*.xml',recursive=True):
    c=collections.Counter(); bad=[]
    for t in E.parse(f).iter('test-case'):
        c[t.get('result')]+=1
        if t.get('result')=='Failed': bad.append((t.get('classname','').split('.')[-1]+'.'+t.get('methodname',t.get('name')),t.get('duration')))
    print(dict(c)); [print('  FAILED',*b) for b in bad]
