# collar_trial.py -- <in.fbx> <out.fbx> [near mm] [far mm] : the trial of RocketboxImportPostprocessor.CollarWithTheNeck in Blender, to look at with hair/shot.py (TURN=0,-30,0,-10): the cloth that lies close over the neck's skin (a shirt's collar) goes with the neck as that skin does, wholly within <near> of it, not at all beyond <far>
import sys,os
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'scarf_trial.py')).read().split("R=(-np.c_[[0]])")[0]
a0=sys.argv[sys.argv.index('--')+1:]; sys.argv=[*sys.argv[:sys.argv.index('--')+1],a0[0],'x','tuck','ffffff']; exec(src)
from mathutils.kdtree import KDTree
near,far=[float(v)/1000 for v in (a0[2:4] or (10,30))]; n=len(P); cloth=np.zeros(n,bool); skin=np.zeros(n,bool)
for t in me.loop_triangles:
    if t.material_index in hairy: continue
    for v,l in zip(t.vertices,t.loops):
        u=uv[l].uv
        if t.material_index!=bi or px[int(np.clip(u.y%1*ih,0,ih-1)),int(np.clip(u.x%1*iw,0,iw-1))]<.15: skin[v]=True
        else: cloth[v]=True
skin&=~cloth; band=(P[:,1]>Nk-.09)&(P[:,1]<NT+.02)&(np.abs(P[:,0])<.12)
wt=[{g.group:g.weight for g in v.groups} for v in me.vertices]; ni=[i for i,k in enumerate(gn) if k in('Bip01 Neck','Bip01 Head')]; nk=np.array([sum(w.get(i,0) for i in ni) for w in wt])
print('COLLAR neck share of the cloth now, by height above the neck bone cm:',[(h,round(float(np.mean(nk[cloth&band&(np.abs(P[:,1]-Nk-h/100)<.01)&(P[:,2]<NZ)])),2) if (cloth&band&(np.abs(P[:,1]-Nk-h/100)<.01)&(P[:,2]<NZ)).any() else None) for h in(-6,-4,-2,0,2,4,6)])
print('COLLAR neck share of the skin       :',[(h,round(float(np.mean(nk[skin&band&(np.abs(P[:,1]-Nk-h/100)<.01)&(P[:,2]<NZ)])),2) if (skin&band&(np.abs(P[:,1]-Nk-h/100)<.01)&(P[:,2]<NZ)).any() else None) for h in(-6,-4,-2,0,2,4,6)])
S_=np.where(skin&band)[0]; kd=KDTree(len(S_)); [kd.insert(P[i],int(i)) for i in S_]; kd.balance(); m=0; mx=0
for i in np.where(cloth&band)[0]:
    q=kd.find_n(P[i],6); d=q[0][2]
    if d>=far: continue
    al=np.clip((far-d)/(far-near),0,1); al=al*al*(3-2*al); al*=np.clip((NZ+.05-P[i][2])/.05,0,1)      # (whole from the neck's axis back, none 5 cm ahead of it: the points of a collar lie on the chest)
    if al<=0: continue
    r={}; s=0
    for _,k,e in q:
        w=1/(e+.002)**2; s+=w
        for g,x in wt[k].items(): r[g]=r.get(g,0)+w*x
    new={g:wt[i].get(g,0)*(1-al)+r.get(g,0)/s*al for g in set(wt[i])|set(r)}; top=sorted(new.items(),key=lambda t:-t[1])[:4]; z=sum(x for _,x in top)
    if sum(new.get(g,0) for g in ni)<=nk[i]+.01: continue                                              # (never less of the neck than it had)
    for g in list(wt[i]): o.vertex_groups[g].remove([int(i)])
    for g,x in top:
        if x/z>.004: o.vertex_groups[g].add([int(i)],x/z,'REPLACE')
    m+=1; mx=max(mx,al)
print('COLLAR points of cloth',int((cloth&band).sum()),'changed',m)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=a0[1],use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
