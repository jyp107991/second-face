import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pieces import *
b2=re.compile(r'humor|bouncy|ren faire|medieval|calming|uplift',re.I)
i2=re.compile(r'kazoo|ukulele|accordion|choir|vocal|voice|tuba|clavinet|brass|trumpet|sax|harpsichord|banjo|calliope|bagpipe|sleigh|celest',re.I)
print('== combat'); f(r'perc|drum|taiko|tom','driv|action|intense|suspens',78,125,b2,i2)
print('== stings')
for p in P:
    m=re.findall(r'\d+',p['length']); s=int(m[0])*3600+int(m[1])*60+int(m[2])
    if s<=32: print(p['title'],'|',s,'|',str(p['instruments'])[:60],'|',str(p['feel'])[:50],'|',re.sub(r'\s+',' ',str(p['description']))[:110])
