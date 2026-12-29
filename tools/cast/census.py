"""Every person of the game in exactly one group, and how deep each group goes (docs/CAST.md section 1a).
Run: python3 -I tools/cast/census.py unity/Assets/StreamingAssets/content [out.csv]   (prints groups and numbers only, no names)."""
import json,collections as C,re,statistics as st,csv
import sys,os
D=sys.argv[1].rstrip('/')+'/'; SECRET=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../story/CAST_GROUPS_SECRET.json')))
L=lambda n: json.load(open(D+n+'.json'))
N={k:v for k,v in L('npcs').items() if not k.startswith('dev_')};T={k:v for k,v in L('dialogues').items() if not k.startswith('d_dev')};Q={k:v for k,v in L('quests').items() if not k.startswith('q_dev')};R=L('road_encounters');M=L('maps');LT=L('letters');W=L('world_events')
def txt(o):
    if isinstance(o,str): return len(o.split())
    if isinstance(o,list): return sum(txt(x) for x in o)
    if isinstance(o,dict): return txt(o.get('text',''))
    return 0
def walk(o):
    if isinstance(o,dict):
        yield o
        for b in o.values(): yield from walk(b)
    elif isinstance(o,list):
        for x in o: yield from walk(x)
P={i:C.Counter() for i in N}; reads=C.defaultdict(set); sets=C.defaultdict(set); starts=C.defaultdict(set); conv=C.defaultdict(set); entries=C.defaultdict(int); app=C.Counter(); ways=C.defaultdict(set)
tot=C.Counter()
for tid,t in T.items():
    ow=t['owner']; ns=t['nodes'].values() if isinstance(t['nodes'],dict) else t['nodes']
    if ow in P: entries[ow]+=len(t['start'])
    spk=set()
    for n in ns:
        s=n.get('speaker') or ow; w=txt(n['text'])+txt(n.get('again',''))
        tot['node']+=w
        if s in P: P[s]['said']+=w; P[s]['nodes']+=1; spk.add(s)
        else: tot['narr']+=w
        for x in n.get('interject',[]): 
            if x['companion'] in P: P[x['companion']]['said']+=txt(x); P[x['companion']]['interj']+=1
            tot['node']+=txt(x)
        who=s if s in P else ow if ow in P else None
        for o in n['options']:
            tot['opt']+=txt(o); tot['options']+=1
            if who:
                P[who]['options']+=1
                e=[x for x in walk(o.get('effects',[]))]
                if any('decision' in x for x in e): P[who]['decisions']+=1
                if 'check' in o: P[who]['checks']+=1
                if any(k in x for x in e for k in('set','decision','rep','approval','trust','start','give','take')): P[who]['consequence']+=1
        if who:
            for x in walk(n):
                for k in('flag','knows'):
                    if isinstance(x.get(k),str): reads[who].add(x[k])
                if isinstance(x.get('dead'),str): reads[who].add('dead:'+x['dead'])
                if isinstance(x.get('origin'),str): reads[who].add('origin')
                if isinstance(x.get('set'),str): sets[who].add(x['set'])
                if isinstance(x.get('learn'),str): sets[who].add(x['learn'])
                if x.get('start') is True and isinstance(x.get('quest'),str): starts[who].add(x['quest'])
                if isinstance(x.get('start'),str) and x['start'] in Q: starts[who].add(x['start'])
                if isinstance(x.get('event'),str): ways[who].add(x['event'])
                if 'enlist' in x: ways[who].add('enlist')
                if 'trust' in x: ways[who].add('trust')
                if 'memory' in x: ways[who].add('memory')
    if ow in P:
        for x in walk(t['start']):
            for k in('flag','knows'):
                if isinstance(x.get(k),str): reads[ow].add(x[k])
    for s in spk|({ow} if ow in P else set()): conv[s].add(tid)
    for x in walk(t):
        if isinstance(x.get('approval'),dict) and 'by' in x['approval']: app[x['approval']['companion']]+=1
for l in LT.values():
    if l['to'] in P: P[l['to']]['letters']+=1; P[l['to']]['said']+=txt(l['reply'])
for i,n in N.items(): P[i]['barkw']=txt(n.get('barks',[])); P[i]['barks']=len(n.get('barks') or [])
flat={q:json.dumps(v) for q,v in Q.items()}
crit={q for q in Q if Q[q].get('critical')}
def ids(js): return set(re.findall(r'npc_[a-z0-9_]+',js))
inQ=C.defaultdict(set)
for q,js in flat.items():
    for i in ids(js): inQ[i].add(q)
qf={q:{x[k] for x in walk(v) for k in('flag','knows') if isinstance(x.get(k),str)} for q,v in Q.items()}
helps=C.defaultdict(set)
for i,s in sets.items():
    for q,f in qf.items():
        if f&s: helps[i].add(q)
# narrator scenes: a node that names somebody and holds a quotation is credited to the first person of our list it names
short=C.defaultdict(list)
for i,n in N.items():
    for w in re.sub(r'\(.*?\)','',n['name']).split():
        if len(w)>3 and w not in('Elder','Sheriff','Deputy','Captain','Corporal','Factor','Grand','Brother','Sister','Mother','Doc','Boss','Assessor','Outrider','Warden','Guard','House','Hired','Rust','Pale','Sworn','Sergeant','Stationmaster','Caravan','Auctioneer','Dowager','Director','Digger','Three','Nine','Miner','Hand','Rustmouth'): short[w].append(i)
uniq={w:v[0] for w,v in short.items() if len(v)==1}; uniq.update(SECRET['alias'])
scene=0
for t in T.values():
    for n in (t['nodes'].values() if isinstance(t['nodes'],dict) else t['nodes']):
        s=n.get('speaker') or t['owner']
        if s in P: continue
        for x in ([n['text']] if isinstance(n['text'],str) else [y if isinstance(y,str) else y.get('text','') for y in n['text']]):
            x=x if isinstance(x,str) else ' '.join(map(str,x))
            q=sum(len(m.split()) for m in re.findall(r'"([^"]+)"',x)); w=[uniq[a] for a in re.findall(r"[A-Z][a-z]+",x) if a in uniq]
            if q and w: P[w[0]]['scene']+=q; scene+=q
comp=SECRET['companions']; love=set(SECRET['loved'])
adv=SECRET['adversaries']
raid={'rustdogs','pale','ghosts','gilt','rustmouths','twelves','grel','tanner','hollow','hired','reeds','post_nine','rib','drifters','rig_crew','unwritten','road','knock'}-{'knock'}
def foe(i):
    n=N[i]; return bool(n.get('hostile') or 'beaten' in n or 'noQuarter' in n or (ways[i]&{'combat','fight'} and (n.get('hostileIf') or n['team'] in raid)))
def serv(i): return bool(N[i].get('merchant') or N[i].get('surgeon') or ways[i]&{'barter','surgery','heal'})
def talk(i): return P[i]['said']>0 and conv[i]
def grp(i):
    if i in comp: return '1a' if i in love else '1b'
    if i in adv: return '2a'
    if N[i].get('hostile') or (not talk(i) and (N[i]['team'] in raid or foe(i) or N[i].get('hostileIf'))): return '2c'
    if talk(i) and (inQ[i]&crit or starts[i]&crit or (helps[i]&crit and P[i]['said']+P[i]['scene']>=800)): return '3'
    if foe(i) and talk(i): return '2b'
    if starts[i] and talk(i): return '4a'
    if serv(i): return '5'
    if talk(i) and (inQ[i] or helps[i]): return '4b'
    if talk(i): return '6a'
    return '6b'
G=C.defaultdict(list)
for i in N: G[grp(i)].append(i)
def verbs(i):
    v=0; w=ways[i]
    v+=talk(i) and 1 or 0; v+=bool(starts[i]); v+=serv(i); v+=i in comp; v+=i in love; v+=bool(w&{'combat','fight'}) or bool(N[i].get('hostileIf')); v+='enlist' in w; v+='trust' in w; v+='memory' in w; v+=bool(P[i]['letters']); v+=bool(P[i]['checks'])
    return int(v)
def level(i):
    p=P[i]; w=p['said']+p['scene']
    if i in comp: return 5
    if not talk(i): return 0
    if w>=2000 and p['decisions']>=2 and len(reads[i])>=10: return 4
    if w>=600 and len(reads[i])>=5 and p['consequence']>=3: return 3
    if w>=200 and p['consequence']>=1: return 2
    return 1
lab={'1a':'companions, can be loved','1b':'companions, others','2a':'main adversaries','2b':'lesser opponents with talk','2c':'enemies and guards without talk','3':'main-story people','4a':'side quest givers','4b':'others in side quests','5':'traders, healers (no quest given)','6a':'residents with a talk','6b':'residents, remarks only'}
rows=[]
for g in sorted(G):
    I=G[g]; W=[P[i]['said']+P[i]['scene'] for i in I]; m=lambda f:st.median(f(i) for i in I); a=lambda f:sum(f(i) for i in I)/len(I)
    r=[g,lab[g],len(I),sum(W),round(sum(W)/len(I)),round(st.median(W)),max(W),round(a(lambda i:len(conv[i])),1),round(a(lambda i:P[i]['options'])),round(a(lambda i:P[i]['consequence'])),round(a(lambda i:P[i]['decisions']),1),round(a(lambda i:len(reads[i])),1),round(a(lambda i:P[i]['checks']),1),round(a(verbs),1),round(a(level),1),dict(sorted(C.Counter(level(i) for i in I).items())),sum(bool(N[i].get('schedule')) for i in I)]
    rows.append(r); print(r)
print('sum',sum(r[2] for r in rows),'scene words',scene,'narr',tot['narr'],'said',sum(p['said'] for p in P.values()),'levels',C.Counter(level(i) for i in N))
allserv=[i for i in N if serv(i)]; giv=[i for i in N if starts[i]]
print('all services',len(allserv),C.Counter(grp(i) for i in allserv),'merchant',sum(bool(N[i].get('merchant')) for i in N),'all givers',len(giv),C.Counter(grp(i) for i in giv),'quests by a person',len({q for i in giv for q in starts[i]}))
one=[i for i in N if talk(i)]; print('talkers',len(one),'one conversation',sum(len(conv[i])==1 for i in one),'under200',sum(P[i]['said']+P[i]['scene']<200 for i in one),'median',st.median(P[i]['said']+P[i]['scene'] for i in one))
print('barks',C.Counter(P[i]['barks'] for i in N).most_common(5),'origin aware',sum('origin' in reads[i] for i in N),'notices a death',sum(any(str(r).startswith('dead:') for r in reads[i]) for i in N))
with open(sys.argv[2] if len(sys.argv)>2 else 'census.csv','w',newline='') as f:
    w=csv.writer(f); w.writerow('group label people words mean median max conversations options consequences decisions facts_read checks verbs level levels schedule'.split()); w.writerows(rows)

print('talkers with 3+ openings',sum(entries.get(i,0)>=3 for i in one),'can turn against the player',sum(bool(N[i].get('hostileIf')) for i in N),'words per talker',round(sum(P[i]['said']+P[i]['scene'] for i in one)/len(one)),'moves by the hour',sum(bool(N[i].get('schedule')) for i in N))
