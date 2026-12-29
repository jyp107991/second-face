import sys,glob,re,xml.etree.ElementTree as E
for d in sys.argv[1:]:
    n={};bad=[]
    for f in glob.glob(d+'/**/*.xml',recursive=True):
        try: r=E.parse(f).getroot()
        except Exception as e: print(d,'xml',e); continue
        for c in r.iter('test-case'):
            n[c.get('result')]=n.get(c.get('result'),0)+1
            if c.get('result')=='Failed':
                m=c.find('.//message'); bad.append((c.get('fullname').replace('SecondFace.Tests.',''),re.sub(r'\s+',' ',(m.text or '') if m is not None else '')[:230]))
    print('==',d.split('/')[-1],n); [print('  ',a,'|',b) for a,b in bad]
