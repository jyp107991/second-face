import json,subprocess,cv2,numpy as np,sys
R='/tmp/claude-0/s/249632833858/scratchpad/n4'; rows=json.load(open(R+'/tools/unity/people/data/principals.json')); rows=rows if isinstance(rows,list) else rows.get('rows') or rows.get('principals') or list(rows.values())[0]
T=dict(north_european=61.0,mediterranean=57.7,east_asian=58.6,southeast_asian=56.7,latin_american=55.7,south_asian=52.8,indigenous_american=53.2,east_african=38.2,west_african=37.6)
ls=subprocess.run(['git','-C',R,'ls-tree','-r','--name-only','HEAD','unity/Assets/SecondFace/People/Rocketbox/'],capture_output=True,text=True).stdout.split(); H={}
for p in ls:
    if p.endswith('_head_color.jpg') and '/own_' in p: H[p.split('/')[-2]]=p
out=[]
for r in rows:
    p=H.get(r['id'])
    if not p: out.append((99,r['id'],'no picture')); continue
    b=subprocess.run(['git','-C',R,'show','HEAD:'+p],capture_output=True).stdout; a=cv2.imdecode(np.frombuffer(b,np.uint8),1)
    if a is None: continue
    a=cv2.resize(a,(1024,1024),interpolation=cv2.INTER_AREA); l=cv2.cvtColor(a.astype('f4')/255,cv2.COLOR_BGR2LAB); c=np.median(np.r_[l[325:375,375:430].reshape(-1,3),l[325:375,594:649].reshape(-1,3)],0); t=T.get(r['people'],0)+3
    out.append((float(c[0]-t),r['id'],r['people'],r['sex'],(r.get('head') or r.get('kept') or '-'),'L %.0f a %.0f b %.0f'%tuple(c),'people %.0f'%t))
for o in sorted(out,key=lambda o:-o[0]): print('%+5.1f'%o[0],*o[1:])
