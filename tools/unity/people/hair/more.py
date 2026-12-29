"""more.py: jobs for the story's other important people: a library head of their own people and a real person's proportions laid on it (RocketboxSculpt.Another, ported)."""
import re,json,sys,zlib,random,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad'; N=S+'/n4/unity/Assets/SecondFace/Core/Npc/'
sys.path.insert(0,S+'/pf/tools/unity/people'); import people_recipes as pr
fl=lambda s:[float(x.rstrip('f')) for x in re.findall(r'-?[\d.]+f?',s)]
D=open(N+'RocketboxSculptData.cs').read(); F=open(N+'FacesData.cs').read()
lst=lambda t,n:re.findall(r'"([^"]+)"',re.search(r'string\[\] '+n+r' = \{(.*?)\}',t,re.S).group(1))
RS=lst(D,'Sliders'); FS=lst(F,'Sliders'); SET=set(lst(F,'Set'))
def table(name):
    b=D[D.index(' '+name+' = new()'):]; o={}
    for m in re.finditer(r'\["([^"]+)"\] = \(new double\[\] \{(.*?)\}, new double\[\] \{(.*?)\}\)',b): o.setdefault(m[1],(np.array(fl(m[2])),np.array(fl(m[3]))))
    return o
E=table('Effect'); E={k:E[k] for k in RS}; ROOM=table('Room')
G={}
for m in re.finditer(r'\["([a-z_]+/[mf])"\] = new Real\[\]\s*\{(.*?)\n            \}',F,re.S):
    G[m[1]]=[(int(a),np.array(fl(v))) for a,v in re.findall(r'Age = (\d+), V = new float\[\] \{(.*?)\}',m[2])]
RACE={'west_african':['black'],'east_african':['black'],'north_european':['white'],'mediterranean':['white','middle_eastern'],'latin_american':['latino'],'indigenous_american':['latino'],'east_asian':['east_asian'],'southeast_asian':['southeast_asian'],'south_asian':['indian']}
def change(v):
    d=np.zeros(24)
    for k,x in v.items():
        e=E[k][0 if x<0 else 1]; d+=np.where(np.abs(e)<.4,0,e)*abs(x)
    return d
ALIAS={'rel_FA10k':'Female_Adult_10','rel_FA06k':'Female_Adult_06','rel_MA21pk':'Male_Adult_21','kW5':'Business_Female_01','kW6':'Business_Female_01','kW7':'Business_Female_01','kM8':'Military_Male_01','kM11':'Military_Male_01','rel_MA19k':'Male_Adult_19','kM6':'Military_Male_06','kM2':'Military_Male_01','kH1':'Male_Adult_18'}   # (the kept faces stand on that head's own mesh)
def apart(h,a,b=None):
    h=h if h in ROOM else ALIAS[h]; q=np.maximum(ROOM[h][1]-ROOM[h][0],.1)/4; return float(np.sqrt(np.mean(((change(a)-change(b or {}))/q)**2)))
def clamp(h,v):
    lo,hi=ROOM[h]; o={}
    for k,x in v.items():
        e=E[k][0 if x<0 else 1]; r=1.
        for f in range(24):
            if abs(e[f])>=.4: r=min(r,max(0,min(1,(hi[f] if e[f]>0 else lo[f])/e[f])))
        o[k]=float(np.clip(x,-r,r))
    for _ in range(32):
        sc={}; C={k:np.where(np.abs(E[k][0 if x<0 else 1])<.4,0,E[k][0 if x<0 else 1])*abs(x) for k,x in o.items()}
        for f in range(24):
            up=sum(max(c[f],0) for c in C.values()); dn=sum(min(c[f],0) for c in C.values())
            if up+dn>hi[f]+1e-6 and up>0:
                for k,c in C.items():
                    if c[f]>0: sc[k]=min(sc.get(k,1),max(0,(hi[f]-dn)/up))
            elif up+dn<lo[f]-1e-6 and dn<0:
                for k,c in C.items():
                    if c[f]<0: sc[k]=min(sc.get(k,1),max(0,(lo[f]-up)/dn))
        if not sc: break
        for k,s in sc.items(): o[k]*=s
    return o
SOFT={'chin-width':(-.5,.10),'chin-bones':(-.4,.0),'chin-height':(-.35,.2),'nose-nostrils-width':(-.5,.12),'nose-scale-horiz':(-.5,.12),'nose-scale-vert':(-.6,.35),'mouth-scale-horiz':(-.35,.6),'cheek-volume':(-.3,.4)}   # women: inside what the library's own women carry well
def soft(v,sex): return {k:(float(np.clip(x,*SOFT[k])) if sex=='f' and k in SOFT else x) for k,x in v.items()}
def another(h,sex,people,age,name,told=.75,share=.9,sibs=(),tries=240):
    h=ALIAS.get(h,h) if h not in ROOM else h; r=random.Random(zlib.crc32(name.encode())); al=[f for x in RACE[people] for f in G.get(f'{x}/{sex}',[])]; c=3 if age<30 else 4 if age<40 else 5 if age<50 else 6
    for d in range(6):
        P=[f for f in al if abs(f[0]-c)<=d]
        if len(P)>=6: break
    M=np.mean([f[1] for f in P],0); best,far={},-1
    for _ in range(tries):
        fs=r.sample(P,3); w=r.uniform(.4,.6); w2=(1-w)*r.uniform(.5,.75); W=np.array([w,w2,1-w-w2]); b=sum(a*(f[1]-M) for a,f in zip(W,fs))/np.sqrt((W**2).sum())
        v=clamp(h,soft({s:share*float(b[FS.index(s)]) for s in RS if s in FS and s in SET} | {'eye-scale':float(np.clip(share*b[FS.index('eye-scale')],-.22,.45))},sex)); a=min([apart(h,v)]+[apart(h,v,w_) for w_ in sibs])
        if a>far: best,far=v,a
        if far>=told: break
    return best,far
# name, base, people, age, tone shift
LAB={'indigenous_american':'Hispanic','north_european':'White','west_african':'Black','east_african':'Black','east_asian':'Asian','southeast_asian':'Asian','south_asian':'MENA','latin_american':'Hispanic','mediterranean':'MENA'}
WHO=[l.split() for l in '''Tamsin Female_Party_01 f north_european 24 0
Iskra Female_Adult_07 f mediterranean 29 0
Odile Female_Adult_08 f north_european 55 0
Amity rel_FA10k f south_asian 27 0.8
Sunhee Female_Adult_11 f east_asian 33 0
Paloma Female_Party_02 f latin_american 38 0
rd02 Sports_Female_01 f north_european 33 0
factor Female_Adult_14 f mediterranean 41 0
cr01 Business_Female_02 f north_european 52 0
hc02 Business_Female_04 f latin_american 40 0
of02 Female_Adult_13 f north_european 29 0
a3u1 Female_Adult_17 f north_european 36 0
nb01 Business_Female_01 f east_african 58 0
Leila Female_Adult_15 f mediterranean 24 0
Yusra rel_FA06k f mediterranean 39 0'''.split('\n')]
WHO0=WHO; MEN=[l.split() for l in '''Dace rel_MA21pk m mediterranean 26 0
Ilya cap_Pilot_Male_03n m north_european 41 0
Ash Military_Male_04 m latin_american 38 0
Ettore Business_Male_06 m mediterranean 34 0
Eamon Sports_Male_01 m north_european 39 0
Lio Male_Adult_10 m east_asian 29 0
Emmett Business_Male_02 m east_asian 33 0
rd01 Male_Adult_13 m north_european 52 0
sh04 cap_Police_Male_03n m north_european 44 0
hc01 Male_Adult_03 m north_european 58 0'''.split('\n')]
if __name__=='__main__' and sys.argv[1:2]==['crowd']: import os; WHO=[l.split()[:6] for l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)),os.environ.get('CROWD','crowd.txt'))) if l.strip() and l[0]!='#']; sys.argv=[sys.argv[0]]+(sys.argv[2:] or [w[0] for w in WHO])
if __name__=='__main__' and sys.argv[1:2]==['men']: WHO=MEN; sys.argv=[sys.argv[0]]+(sys.argv[2:] or [m[0] for m in MEN])
if __name__=='__main__':
    J=[]; V={}; TRY={}; T=sys.argv[1:]
    hd=lambda b:ALIAS.get(b,b); CROWD=WHO is not WHO0 and WHO is not MEN; SIB=[]
    if CROWD: SIB=[(b,another(b,sex,pe,int(age),n)[0]) for n,b,sex,pe,age,ts in WHO0+MEN]      # (those the story's own people have)
    for n,b,sex,pe,age,ts in WHO:
        kin=[w_ for b_,w_ in SIB if hd(b_)==hd(b)] if CROWD else []; v,a=another(b,sex,pe,int(age),n+TRY.get(n,''),told=.8 if CROWD else .75,sibs=kin,tries=500 if CROWD else 240,share=1.1 if CROWD else .9); V[n]=(b,v); CROWD and SIB.append((b,v)); print(n,b,'apart %.2f'%a,{k:round(x,2) for k,x in v.items() if abs(x)>.08})
        sl={}
        for k,x in v.items():
            if abs(x)<.02: continue
            s=pr.SIDES.get(k,('decr','incr')); sl[f'{k}-{s[1] if x>0 else s[0]}']=round(abs(x),3)
        J.append(dict(name='sf_'+n,people=pe,sex=sex,base=b,base_people=pe,source=LAB[pe],spec=LAB[pe],sliders=sl,eyes='own',iris_shift=0.,hide='',tone='own',undertone=0.,tone_shift=float(ts),hair=pe,note='',keep_hair=1))
    for a in V:
        for c in V:
            if a<c and V[a][0].split('_FA')[-1][:2]==V[c][0].split('_FA')[-1][:2] and V[a][0][:3]=='rel': print('between',a,c,round(apart(V[a][0],V[a][1],V[c][1]),2))
    json.dump({'jobs':[j for j in J if not T or j['name'][3:] in T]},open(S+('/pf/jobs_more.json' if not T else '/pf/jobs_some.json'),'w'),indent=1)
