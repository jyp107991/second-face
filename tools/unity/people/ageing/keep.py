"""What forty years do to each head's shape, held inside what the sculptor allows: the years' shapes at their full, then, for every measured feature that
ends more than TOL mm past the library's own spread for the sex (the ends the sculptor's sliders stop at; or past the head's own value where that is
already outside), the shapes that push it that way taken back and the slider that moves it the other way given a little; the old shape itself last.
A landmark that jumps to another place on the surface (its change far from the one the shapes make on every other head) says nothing and is left out.
With heads after its name it solves those alone and keeps the others' rows. A head whose export carries no shapes (RbPerson.Face false) has nothing to
solve: a row of noughts, and the years are its lines and its hair alone."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake import *; from rocketbox_features import Face; import warnings; warnings.filterwarnings('ignore')
e=np.load(A+'work/effect.npz'); FT=[str(x) for x in e['ft']]; EFF={}
for q_ in e.files:
    if '|' in q_:
        a=e[q_]; q=np.nanmedian(a,0); s=(np.nanpercentile(a,90,0)-np.nanpercentile(a,10,0))/2; EFF[q_]=np.where((np.abs(q)<.4)|(s>np.abs(q)),0,q)
# the whole of the years, by sex, before it is held
X={'m':{'aged':1,'nose-scale-depth-decr':.3,'chin-height-incr':.12,'chin-width-incr':.2,'nose-scale-vert-incr':.25,'nose-point-down':.2,'neck-double-incr':.3,'mouth-upperlip-volume-decr':.15,'mouth-lowerlip-volume-decr':.15,'ear-scale-incr':.35,'mouth-angles-down':.25,'eye-height2-decr':.3,'eye-bag-incr':.3,'mouth-laugh-lines-out':.25,'eyebrows-trans-down':.15},
   'f':{'aged':1,'nose-scale-depth-decr':.15,'nose-scale-vert-incr':.25,'nose-point-down':.2,'neck-double-incr':.4,'mouth-upperlip-volume-decr':.15,'mouth-lowerlip-volume-decr':.15,'ear-scale-incr':.35,'mouth-angles-down':.25,'eye-height2-decr':.3,'eye-bag-incr':.3,'mouth-laugh-lines-out':.25,'eyebrows-trans-down':.15}}
TOL=1.; J=json.load(open(TOOLS+'data/rocketbox_features.json'))
# feature, which way it is past: what is taken away first, then what is given against it (shape, mm a unit, at most)
HELP={('nose_length',1):(['nose-scale-vert-incr'],None),('philtrum',-1):(['nose-scale-vert-incr','nose-point-down'],None),('lower_face',-1):(['nose-scale-vert-incr'],('chin-height-incr',21.6,.35)),('chin_length',-1):([],('chin-height-incr',21.6,.35)),
 ('chin_width',-1):([],('chin-width-incr',19.5,.5)),('jaw_low_width',1):(['neck-double-incr'],('chin-bones-decr',4.,.7)),('nose_projection',1):(['nose-point-down'],('nose-scale-depth-decr',9.,.6)),
 ('upper_lip_fwd',-1):(['mouth-upperlip-volume-decr'],('nose-scale-depth-decr',3.5,.6)),('lips_forward',-1):(['mouth-lowerlip-volume-decr','mouth-upperlip-volume-decr'],('mouth-trans-forward',7.8,.3)),('lower_lip_fwd',-1):(['mouth-lowerlip-volume-decr'],None),
 ('chin_forward',-1):([],('chin-prognathism-incr',7.4,.3)),('brow_projection',1):(['eyebrows-trans-down'],None)}
def solve(n):
    s='m' if P[n]['male'] else 'f'; h=np.load(A+'heads/'+n+'.npz'); V=h['V'].astype(float)*1000; f=Face(V,h['ht']); own=f.measures(); q=J['sexes'][s]['features']; x=dict(X[s]); first=None
    for it in range(24):
        D=sum(v*h['key_'+k]*1000 for k,v in x.items()); Y=dict(zip(FT,sum(v*EFF[k+'|'+s] for k,v in x.items()))); m=f.measures(V+D); past=[]
        for k in own:
            if k not in q or not np.isfinite(own[k]+m[k]) or k in ('eye_spacing','eye_size'): continue
            d=m[k]-own[k]
            if abs(d-Y.get(k,0))>1.5+abs(Y.get(k,0)): continue
            up,dn=m[k]-max(q[k]['hi'],own[k]),min(q[k]['lo'],own[k])-m[k]
            if max(up,dn)>TOL: past.append((float(max(up,dn)),k,1 if up>dn else -1))
        past.sort(reverse=True)
        if first is None: first=[(round(a,1),k) for a,k,_ in past]
        if not past: break
        done=False
        for over,k,w in past:
            less,more=HELP.get((k,w),([],None)); g=[z for z in less if x.get(z,0)>1e-3]
            if g: x[g[0]]=max(0,x[g[0]]-.15); done=True
            elif more and x.get(more[0],0)<more[2]-1e-3: x[more[0]]=min(more[2],x.get(more[0],0)+(over-TOL+.15)/more[1]); done=True
        if not done: x['aged']=max(.2,x['aged']-.1)
        if x['aged']<=.2: break
    return x,first,[(round(a,1),k) for a,k,_ in past]
if __name__=='__main__':
    some=sys.argv[1:]; R=json.load(open(A+'work/years.json')) if some else {}
    for n in some or EVERY:
        if 'key_aged' not in np.load(A+'heads/'+n+'.npz').files: R[n]={}; print(n,'has no shapes in its export: nothing of it moves'); continue
        x,a,b=solve(n); R[n]={k:round(float(v),3) for k,v in x.items() if v>1e-3}; print(n,'aged',round(x['aged'],2),'before',a,'after',b,{k:round(v,2) for k,v in R[n].items() if abs(v-X['m' if P[n]['male'] else 'f'].get(k,0))>.01},flush=True)
    json.dump(R,open(A+'work/years.json','w'),indent=1); v=np.array([r['aged'] for r in R.values() if r]); print('of',len(v),': the old shape whole on',(v>=.99).sum(),', least',v.min(),', under .6 on',(v<.6).sum())
