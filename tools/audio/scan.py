"""scan.py <item> <substring> [prom] [dist]: download matching files and print their transient events"""
import sys; sys.path.insert(0,__file__.rsplit('/',1)[0])
from lib import *
import csv
def find(item,sub):
    r=[]
    for l in open(os.path.join(RAW,'cat',item+'.tsv')):
        n=l.split('\t')[0]
        if sub.lower() in n.lower(): r.append(n)
    return r
if __name__=='__main__':
    item,sub=sys.argv[1:3]; prom=float(sys.argv[3]) if len(sys.argv)>3 else 10; dist=float(sys.argv[4]) if len(sys.argv)>4 else .12
    for n in find(item,sub)[:6]:
        p=ia(item,n); x=load(p,1); ev,fl=events(x,prom,dist)
        print('## %s | %.1fs peak %.1f floor %.1f roll %.0f voiced %.2f speech %.2f/%.2f'%(n,len(x)/SR,db(np.abs(x).max()),fl,rolloff(x),voiced(x),*speechmod(x)))
        print('  '+' '.join('%.2f-%.2f(%.0f,s%.0f,c%.1f)'%(a,b,k,s,c/1000) for a,b,k,s,c in ev[:45]))
