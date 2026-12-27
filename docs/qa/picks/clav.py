"""How far the collar bone brings the shoulder forward as the arm crosses the chest: 56 takes of 14 real karate fighters (Szczesna 2021, CC0). Trunk frame from the breastbone and spine markers, never the shoulders."""
import sys,glob,re,collections,numpy as np
sys.path.insert(0,'/home/user/second-face/tools/qa/calibration'); import karate as K
D=sys.argv[1]; F=sorted(glob.glob(D+'/*.c3d'))
if len(sys.argv)>2 and sys.argv[2]=='labels':
    d=K.c3d.load(F[0]); print(len(d['labels']),[x.split(':')[-1] for x in d['labels']]); sys.exit()
def unit(v): return v/np.linalg.norm(v,axis=-1,keepdims=True)
rows=[]; skipped=[]
for f in F:
    who=re.search(r'B(\d+)',f).group(1); p,n=K.take(f)
    try: cl,st,c7,t10={q:p(q) for q in('CLAV','STRN','C7','T10')}.values()
    except (ValueError,KeyError) as e: skipped.append((f[-30:],str(e)[-60:])); continue
    up=unit((cl+c7)/2-(st+t10)/2); fw=(cl+st)/2-(c7+t10)/2; fw=unit(fw-(fw*up).sum(-1,keepdims=True)*up); rt=np.cross(fw,up)   # (right-handed, z up: forward x up = right)
    for s,sg in(('L',-1),('R',1)):
        try: sh,el,sj=p(s+'SHO'),p(s+'HUO'),p(s+'CLO')
        except (ValueError,KeyError) as e: skipped.append((f[-30:],str(e)[-60:])); continue
        base=(cl+c7)/2                                                              # the root of the neck
        v=sh-cl; out=sg*(v*rt).sum(-1); ah=(v*fw).sum(-1); hi=(v*up).sum(-1)
        pro=np.degrees(np.arctan2(ah,out)); ele=np.degrees(np.arctan2(hi,np.hypot(ah,out)))
        h=unit(el-sj); ho=sg*(h*rt).sum(-1); hf=(h*fw).sum(-1); hu=(h*up).sum(-1)
        elev=np.degrees(np.arccos(np.clip(-hu,-1,1))); pl=np.degrees(np.arctan2(hf,ho))   # plane: 0 straight out to the side, 90 straight ahead, over 90 across the chest
        for q in range(0,n,3): rows.append((who,s,pro[q],ele[q],elev[q],pl[q],ah[q]*100,out[q]*100,np.linalg.norm(v[q])*100,ho[q],hf[q],hu[q]))
R=np.array([r[2:] for r in rows],float); W=np.array([r[0] for r in rows]); ok=np.isfinite(R).all(1); R,W=R[ok],W[ok]
print(len(F),'takes',len(set(W)),'people',len(R),'readings; left out',len(skipped),skipped[:3])
np.save(D+'/../clav_rows.npy',np.c_[W.astype(float),R])
print('shoulder marker from the breastbone notch: middle %.1f cm; its turn forward p2 %.0f p50 %.0f p98 %.0f deg'%(np.median(R[:,6]),*np.percentile(R[:,0],(2,50,98))))
print('by the arm: rows elevation, columns plane; the middle turn forward (deg), readings')
pb=[-90,-30,0,30,60,90,110,130,180]; eb=[0,20,40,60,80,100,130]
print('           '+' '.join(f'{a:>4d}..{b:<4d}' for a,b in zip(pb,pb[1:])))
for a,b in zip(eb,eb[1:]):
    o=[]
    for c,d in zip(pb,pb[1:]):
        m=(R[:,2]>=a)&(R[:,2]<b)&(R[:,3]>=c)&(R[:,3]<d); o.append(f'{np.median(R[m,0]):5.0f}/{m.sum():<4d}' if m.sum()>=30 else '    -     ')
    print(f'{a:3d}..{b:<3d}   ',' '.join(o))
