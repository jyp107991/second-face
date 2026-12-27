"""way_up.py <repo root> [check]: the women's way up out of the crouch (rise_f2_built): the captured way down into it (crouch_down_f_accad, ACCAD Female1_A07_Crouch), key for key backwards, from a key at which she is
down (FIRST) to the one at which both feet have turned and she is all but standing (LAST), set by one turn and shift over the floor on the feet of the crouch she holds (crouch_hold_f_built, the same capture's own crouch).
Why backwards: no woman of the takes at hand rises from a deep crouch (tools/unity/motion/combat_v44_jobs.py lists what was mined); the one in use (CMU 114_05) rises as from a seat, hips 62 cm up and 40 cm behind the feet.
A movement played backwards has the same accelerations, so the same push of the floor: a controlled way down is a way up a body can do. Its feet stand still in the capture, so they do here.
Writes the clip, its side file and its import settings (those of the crouched hold: the same skeleton, written where it stands). 'check' writes nothing and prints what it reads."""
import hashlib,json,os,struct,sys
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from off_arm_guard import read,write,arr,kid,scene
NEW,DOWN,HOLD='rise_f2_built','crouch_down_f_accad','crouch_hold_f_built'
FIRST,LAST=47,20   # (before key 20 she turns both feet on the floor: feet pick 10)
FEET=('LeftFoot','RightFoot','LeftToes','RightToes')
def setarr(pr,v,kind):
    import zlib
    enc=pr[1][1]; raw=np.asarray(v,kind).tobytes(); pr[1]=(len(v),enc,zlib.compress(raw,1) if enc else raw)
def eul(v):
    x,y,z=np.radians(np.atleast_2d(v)).T; o=np.zeros_like(x); u=np.ones_like(x); s,c=np.sin,np.cos
    X=np.array([[u,o,o],[o,c(x),-s(x)],[o,s(x),c(x)]]).transpose(2,0,1); Y=np.array([[c(y),o,s(y)],[o,u,o],[-s(y),o,c(y)]]).transpose(2,0,1); Z=np.array([[c(z),-s(z),o],[s(z),c(z),o],[o,o,u]]).transpose(2,0,1)
    return Z@Y@X
def ang(M):
    """the turns of eul, continuous from key to key"""
    y=np.arcsin(np.clip(-M[:,2,0],-1,1)); x=np.arctan2(M[:,2,1],M[:,2,2]); z=np.arctan2(M[:,1,0],M[:,0,0]); A=np.degrees(np.stack([x,y,z],1)); out=[A[0]]
    for a in A[1:]:
        p=out[-1]; two=[a,np.array([a[0]+180,180-a[1],a[2]+180])]; two=[p+((t-p+180)%360-180) for t in two]; out.append(min(two,key=lambda t:np.abs(t-p).max()))
    return np.array(out)
class Take:
    def __init__(s,path):
        s.head,s.ver,s.nodes,s.foot=read(path); s.name,s.par,s.rest,s.curve,s.cn=scene(s.nodes); s.w={}; s.n=len(arr(kid(s.curve('LeftLowerArm','X'),b'KeyValueFloat').props[0]))
    def loc(s,b):
        r=s.rest[b]; assert 'PreRotation' not in r
        def ch(kind,d):
            v=np.tile(np.array(r.get(kind,d),float),(s.n,1))
            for i,a in enumerate('XYZ'):
                c=s.curve(b,a,kind)
                if c is not None: v[:,i]=arr(kid(c,b'KeyValueFloat').props[0])
            return v
        M=np.zeros((s.n,4,4)); M[:,:3,:3]=eul(ch('Lcl Rotation',[0,0,0]))*ch('Lcl Scaling',[1,1,1])[:,None,:]; M[:,:3,3]=ch('Lcl Translation',[0,0,0]); M[:,3,3]=1; return M
    def world(s,b):
        if b not in s.w: s.w[b]=s.world(s.par[b])@s.loc(b) if s.par.get(b) in s.rest else s.loc(b)
        return s.w[b]
    def pos(s,b): return s.world(b)[:,:3,3]
def sha(p): return hashlib.sha256(open(p,'rb').read()).hexdigest()
if __name__=='__main__':
    root=sys.argv[1].rstrip('/')+'/unity/Assets/SecondFace/Combat/Motion/'; check='check' in sys.argv[2:]
    d,h=Take(root+DOWN+'.fbx'),Take(root+HOLD+'.fbx'); keys=list(range(FIRST,LAST-1,-1)); n=len(keys)
    # the floor's turn and shift that lays the four points of her feet, as they stand at FIRST, on the hold's
    P=np.array([d.pos(b)[FIRST][[0,2]] for b in FEET]); Q=np.array([h.pos(b)[0][[0,2]] for b in FEET]); p,q=P.mean(0),Q.mean(0)
    U,_,V=np.linalg.svd((P-p).T@(Q-q)); R=V.T@np.diag([1,np.sign(np.linalg.det(V.T@U.T))])@U.T; far=np.linalg.norm((R@(P-p).T).T+q-Q,axis=1); t=q-R@p
    G=np.eye(4); G[0,0],G[0,2],G[2,0],G[2,2]=R[0,0],R[0,1],R[1,0],R[1,1]; G[0,3],G[2,3]=t
    print('the feet lie on the hold\'s within (cm)',(far*100).round(2),'turned',round(float(np.degrees(np.arctan2(R[0,1],R[0,0]))),2),'shifted',t.round(4)); assert far.max()<0.02
    top=d.par['Hips']; W=d.world(top); assert np.abs(W-W[0]).max()<1e-6; L=np.linalg.inv(W[0])@G@W[0]@d.loc('Hips'); A=ang(L[:,:3,:3]); assert np.abs(eul(A)-L[:,:3,:3]).max()<1e-5
    for i,a in enumerate('XYZ'):
        for kind,v in (('Lcl Translation',L[:,i,3]),('Lcl Rotation',A[:,i])):
            c=d.curve('Hips',a,kind); setarr(kid(c,b'KeyValueFloat').props[0],v,'<f4')
    done=set()
    for o in next(k for k in d.nodes if k.name==b'Objects').kids:
        if o.name==b'AnimationCurve':
            T,V=kid(o,b'KeyTime').props[0],kid(o,b'KeyValueFloat').props[0]; tm,v=arr(T),arr(V); assert len(tm)==len(v)==d.n and len(arr(kid(o,b'KeyAttrRefCount').props[0]))==1
            setarr(T,tm[:n],'<i8'); setarr(V,v[keys],'<f4'); setarr(kid(o,b'KeyAttrRefCount').props[0],[n],'<i4'); end=int(tm[n-1]); kid(o,b'Default').props[0][1]=struct.pack('<d',float(v[keys[0]])); done.add(len(tm))
    for o in next(k for k in d.nodes if k.name==b'Objects').kids:
        if o.name==b'AnimationStack':
            for k in kid(o,b'Properties70').kids:
                if k.props[0][1] in(b'LocalStop',b'ReferenceStop'): k.props[4][1]=struct.pack('<q',end)
    for k in next(k for k in d.nodes if k.name==b'Takes').kids:
        if k.name==b'Take':
            for x in k.kids:
                if x.name in(b'LocalTime',b'ReferenceTime'): x.props[1][1]=struct.pack('<q',end)
    def rename(x):
        for pr in x.props:
            if pr[0]=='S' and DOWN.encode() in pr[1]: pr[1]=pr[1].replace(DOWN.encode(),NEW.encode())
        for k in x.kids: rename(k)
    for x in d.nodes: rename(x)
    out=root+NEW+'.fbx'
    if check: sys.exit()
    write(out,d.head,d.ver,d.nodes,d.foot)
    r=Take(out); print('written',n,'keys; hips',[round(float(x),3) for x in r.pos('Hips')[::5,1]],'the hold\'s',round(float(h.pos('Hips')[0,1]),3))
    print('at its first key off the hold\'s (cm)',{b:round(float(np.linalg.norm(r.pos(b)[0]-h.pos(b)[0]))*100,1) for b in('Hips','Head','LeftHand','RightHand')+FEET},'feet move in all (cm)',{b:round(float(np.ptp(r.pos(b),axis=0).max())*100,1) for b in FEET})
    # the import settings: the hold's, as a take that does not go round; the side file: the way down's, backwards
    m=open(root+HOLD+'.fbx.meta',encoding='utf-8').read(); guid=lambda s:hashlib.md5(('second-face/'+s).encode()).hexdigest(); old=m.split('guid: ')[1].split('\n')[0]
    for a,b in ((old,guid(NEW+'.fbx')),(f'lastFrame: {h.n}\n',f'lastFrame: {n}\n'),('loopTime: 1','loopTime: 0'),('loopBlend: 1\n','loopBlend: 0\n')): assert m.count(a)==1,(a,m.count(a)); m=m.replace(a,b)
    open(root+NEW+'.fbx.meta','w',encoding='utf-8').write(m.replace(HOLD,NEW))
    j=json.load(open(root+DOWN+'.json',encoding='utf-8')); w=j.pop('stance_width'); lo=j['range'][0]
    for k in('root_travel','plant_record'): j.pop(k)
    P=r.pos('Hips'); j.update(name=NEW,frames=n,root=False,travel_m=[round(float(P[-1,0]-P[0,0]),3),round(float(P[-1,2]-P[0,2]),3)],root_note='in place (the feet stand still)',state='S17',kind="up from the crouched hold to standing, the feet planted (woman)",
        source_kind='built',authoring=f'built on capture ACCAD Female1_A07_Crouch: crouch_down_f_accad\'s keys {FIRST} to {LAST} backwards, its feet on crouch_hold_f_built\'s (tools/unity/motion/way_up.py)',range=[round(lo+LAST/30,3),round(lo+FIRST/30,3)],backwards=True,chain='cover_f')
    j['stance_width']={'schema':w['schema'],'source':f'{DOWN}\'s own block, its keys {FIRST} to {LAST} backwards; '+w['source'],'humanScale_own':w['humanScale_own'],'tn':[round(i/(n-1),7) for i in range(n)],**{k:[w[k][i] for i in keys] for k in('wL','wR','w')}}
    raw=json.dumps(j,indent=1,ensure_ascii=False); open(root+NEW+'.json','w',encoding='utf-8').write(raw+'\n')
    s=open(root+HOLD+'.json.meta',encoding='utf-8').read(); s=s.replace(s.split('guid: ')[1].split('\n')[0],guid(NEW+'.json')); open(root+NEW+'.json.meta','w',encoding='utf-8').write(s)
    print('sha',sha(out)[:16])
