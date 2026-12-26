"""python3 -I read_crouch5.py <folder with crouch4_4 .. crouch4_7>: crouch pick 5 by its rules (docs/qa/picks/crouch5.txt)."""
import json,sys,os,glob,collections,csv
root=sys.argv[1]; ARMS=('A','R','RS','A2'); PARTS=('4','5','6','7'); C={a:{} for a in ARMS}; parts=collections.defaultdict(set)
for a in ARMS:
    for f in glob.glob(os.path.join(root,'crouch4_*','**',f'motion_gate_crouch4_*_{a}.json'),recursive=True):
        if os.path.basename(f).split('_')[3] not in PARTS: continue
        parts[a].add(os.path.basename(f).split('_')[3])
        for r in json.load(open(f)): C[a][(r['person'].replace(' (player)',''),r['state'],r['measure'])]=(bool(r['pass']),r['p98'],r['max'])
people={k[0] for k in C['A']}; whole=all(len(parts[a])==4 for a in ARMS)
print('' if whole else 'NOT A VERDICT: parts missing\n','parts',{a:len(parts[a]) for a in ARMS},'people',len(people),'failing',{a:sum(not v[0] for v in C[a].values()) for a in ARMS},sep='')
keys=set.intersection(*(set(C[a]) for a in ARMS)) if all(C.values()) else set()
bare={k for k in keys if k[1].endswith(':unarmed')}; keys-=bare
print('bare-handed cells that change against A (decide nothing)',{a:[(k[0],k[1][7:],k[2]) for k in bare if C[a][k][0]!=C['A'][k][0]] for a in ARMS[1:]})
noise={k for k in keys if C['A'][k][0]!=C['A2'][k][0]}; keys-=noise; print('cells',len(keys),'left out (A and A2 differ)',len(noise))
hop=collections.defaultdict(lambda:[0,0,0]); off=collections.defaultdict(list)
for f in glob.glob(os.path.join(root,'crouch4_*','**','crouch4_*_count.csv'),recursive=True):
    if os.path.basename(f).split('_')[1] not in PARTS: continue
    for r in csv.DictReader(open(f)):
        h=hop[r['arm']]; h[0]+=int(r['frames']); h[1]+=int(r['none_clear']); h[2]+=int(r['hops15'])
        if r['state']=='combat:crouch:rifle': off[r['arm']].append(float(r['standoff_cm']))
share={a:h[2]/max(1,h[0]) for a,h in hop.items()}
for a in('R','RS'):
    closed=[k for k in keys if not C['A'][k][0] and C[a][k][0]]; opened=[k for k in keys if C['A'][k][0] and not C[a][k][0]]
    left=[(k[0],round(v[1],2)) for k,v in C[a].items() if k[1]=='combat:crouch:rifle' and k[2]=='C1' and not v[0]]
    by=collections.Counter((k[1],k[2]) for k in opened); bad=[k for k in opened if k[1]=='combat:ready:rifle' or k[1].startswith('combat:crouch')]
    print(f'\n{a}: closes {len(closed)}, opens {len(opened)}, leaves {sum(not v[0] for v in C[a].values())}')
    print('  1. C1 crouch:rifle failing',left,'holds' if not left else 'FAILS')
    print('  2. most opened in one state and measure',by.most_common(3),'in the ready or a crouch',bad,'holds' if len(closed)>=5*len(opened) and all(n<=1 for n in by.values()) and not bad and closed else 'FAILS')
    if 'A' in share and a in share: print(f'  3. frames in which the elbow hops: {share[a]*100:.3f} % against {share["A"]*100:.3f} %','holds' if share[a]<=1.1*share['A'] else 'FAILS',f'; none clear {hop[a][1]/hop[a][0]*100:.1f} % against {hop["A"][1]/hop["A"][0]*100:.1f} %; stand-off crouched most {max(off[a] or [0]):.1f} cm')
    for n,l in(('closed',closed),('opened',opened)): print('  '+n,dict(collections.Counter(f'{k[2]} {k[1][7:]}' for k in l).most_common(14)))
for p in('Medical_Female_03','Sports_Female_02','Female_Adult_04','Business_Female_02','Female_Adult_15'):
    print(p,{a:C[a].get((p,'combat:crouch:rifle','C1'),(None,None,None))[1:] for a in ARMS})
