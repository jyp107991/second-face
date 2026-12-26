"""lt.py 'item|substr' ... : level, spread, voiced share, centroid per 2 s (to pick a loop)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *; from scan import find
for a in sys.argv[1:]:
    i,s=a.split('|')[:2]
    try:
        n=find(i,s)[0]; x=load(ia(i,n),1); R=[]
        for k in range(0,len(x)-2*SR+1,2*SR):
            q=x[k:k+2*SR]; e,_=env(q,.02,.01); R.append('%.0f/%.0f/%.1fk'%(lufs(q),np.percentile(e,95)-np.percentile(e,5),centroid(q)/1000))
        print('## %s | %.0fs clip %.4f voiced %.2f sp %.2f/%.2f\n  '%(n[-80:],len(x)/SR,(np.abs(x)>.98).mean(),voiced(x),*speechmod(x)),' '.join(R[:32]))
    except (Exception,SystemExit) as e: print('FAIL',a,repr(e)[:150])
