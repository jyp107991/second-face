"""tone.py <name>...: the skin step on reshaped heads (own photograph, a small shift), with the ancestry label it needs"""
import json,sys,subprocess,os
from concurrent.futures import ThreadPoolExecutor
S='/tmp/claude-0/s/249632833858/scratchpad/pf/'; L={'indigenous_american':'Hispanic','north_european':'White','west_african':'Black','east_african':'Black','east_asian':'Asian','southeast_asian':'Asian','south_asian':'MENA','latin_american':'Hispanic','mediterranean':'MENA'}
J={j['name']:j for f in('jobs_more.json','jobs_men.json','jobs_some.json') if os.path.exists(S+f) for j in json.load(open(S+f))['jobs']}
def one(n):
    j=J[n]; o=f'{S}hq/{n}'; p=f'{o}/{n}.json'; d=json.load(open(p)); d['source']=L[j['people']]; json.dump(d,open(p,'w')); e=dict(os.environ,SF_SCRATCH=S.rstrip('/'),RT_KEEP_HAIR='1')
    r=subprocess.run([sys.executable,S+'tools/unity/people/retone.py',f'{S}rblib/{j["base"]}',p,o,j['hair'],str(j['tone_shift']),'own','0','own','0'],capture_output=True,text=True,env=e); return n,(r.stdout.strip().split('\n')[0] or r.stderr[-200:])[:140],len(os.listdir(o))
with ThreadPoolExecutor(3) as ex:
    for r in ex.map(one,sys.argv[1:]): print(*r)
