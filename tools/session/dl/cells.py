# cells.py <gate json A> <gate json B>: failing cells by measure and state, what B closes and opens against A, and the largest worsening of passing cells
import json,sys,collections
def load(p): return {(r['Measure'],r['State'],r['Person']) if 'Measure' in r else (r['measure'],r['state'],r['person']):r for r in json.load(open(p))}
def bad(r): return not (r.get('Pass',r.get('pass')))
a,b=load(sys.argv[1]),load(sys.argv[2])
if len(sys.argv)>3: print(list(json.load(open(sys.argv[1]))[0].items()))
fa={k for k,r in a.items() if bad(r)}; fb={k for k,r in b.items() if bad(r)}
print('cells',len(a),len(b),'failing',len(fa),len(fb),'only in one',len(set(a)^set(b)))
def tab(s): return ', '.join(f'{m} {st} {n}' for (m,st),n in sorted(collections.Counter((k[0],k[1]) for k in s).items()))
print('CLOSED',len(fa-fb),tab(fa-fb)); print('OPENED',len(fb-fa),tab(fb-fa))
for k in sorted(fb-fa): print('   opened',k)
