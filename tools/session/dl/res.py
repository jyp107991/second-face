import sys,xml.etree.ElementTree as E,glob,os
for d in sys.argv[1:]:
    for x in glob.glob(d+'/**/playmode-results*.xml',recursive=True):
        c={}; print('==',os.path.basename(d))
        for t in E.parse(x).iter('test-case'):
            r=t.get('result'); c[r]=c.get(r,0)+1
            if r=='Failed':
                m=t.find('failure/message'); print('  FAILED',t.get('fullname').replace('SecondFace.Tests.',''),'|',((m.text or '') if m is not None else '')[:420].replace('\n',' '))
        print('  ',c)
