"""hairline.py: her own photographed hairline as a line round the head, seen from the high tie, and the old hair laid under what is made: edge(th), D-laid P"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fit import *
from scipy.ndimage import gaussian_filter1d,median_filter      # the median: a stray dark patch of the photograph is not a corner of the hairline
MM=95.
_l=np.load(WORK+'pressed.npz'); grows=hair      # where hair grows: also on what press.py gave her own skin at the temples (a curtain of the old hair hung there), as far forward as a woman's own line runs
if 'lent' in _l and _l['lent'].any(): grows=hair|(_l['lent']&(c[:,1]>np.interp(c[:,2],[10,30,45,62,72,86],[50,34,22,9,-3,-12])))
a,t=pol(c[H&grows&(c[:,0]>-2)]); tt=np.arccos(np.clip(np.cos(t),-1,1))*np.sign(t); g=np.radians(np.arange(-90,91,3)); e=np.array([np.percentile(a[np.abs(tt-x)<.07],97) if (np.abs(tt-x)<.07).sum()>3 else np.nan for x in g])
e=np.interp(g,g[~np.isnan(e)],e[~np.isnan(e)]); e=median_filter(e,9,mode='nearest'); ear=np.exp(-(np.degrees(g)/13)**4); e=np.minimum(e,np.radians(106)*ear+9*(1-ear)); e=gaussian_filter1d(e,1.1,mode='nearest'); dg=np.degrees(g); e=e+(4.2*np.exp(-((dg+90)/44)**4)+1.5*np.exp(-((dg+42)/14)**2))/MM
if 'dims' not in np.load(WORK+'pressed.npz'):      # her roll was combed square across the forehead: a woman's own line runs round at the temples, so its corners are filled
    e=np.where(np.degrees(g)<-34,np.maximum(e,gaussian_filter1d(e,float(os.environ.get('ROUND',4.6)),mode='nearest')),e); e=gaussian_filter1d(e,1.4,mode='nearest')
np.savez(WORK+'edge.npz',g=g,e=e)
from scipy.ndimage import grey_closing
_k=max(3,int(round(.5/np.median(np.diff(g))))|1); e=np.where(g>1.,grey_closing(e,size=_k,mode='mirror'),e)      # where the picture's two halves meet at the middle of the nape the line it is read from dips by up to 6 mm over a few degrees: closed over (this did not mend own_P23's nape; fit.py's neck did)
if os.environ.get('NAPE'):      # NAPE=<z>: a crop ends this far below the eyes at the back; what the photograph has under it stays on the skin as the taper (own_P23's ran on down under his collar and came out over it when he looked up)
    A_=np.linspace(.3,1,140)[:,None]*e; w_=ray(A_.ravel(),np.broadcast_to(g,A_.shape).ravel()); q_=(K.C+w_*f(w_)[:,None]).reshape(A_.shape+(3,)); in_=np.cumprod((q_[...,2]>float(os.environ['NAPE']))|(q_[...,1]<60),0).astype(bool); e=np.where(g>.2,gaussian_filter1d(np.minimum(e,A_[np.maximum(in_.sum(0)-1,0),np.arange(len(g))]),.8,mode='nearest'),e)
if os.environ.get('BROW'):      # BROW=<z>: a photographed fringe hides the forehead and the line is read at the fringe's lower end, on the brow: the hair roots no lower than this in the middle (a real hairline stands some 61 mm above the brow, here z 66 to 74), 14 mm lower at the corners, and falls from there over the photographed fringe (own_P13, P17, P60)
    A_=np.linspace(.3,1,140)[:,None]*e; w_=ray(A_.ravel(),np.broadcast_to(g,A_.shape).ravel()); q_=(K.C+w_*f(w_)[:,None]).reshape(A_.shape+(3,)); in_=np.cumprod((q_[...,2]>float(os.environ['BROW'])-14*np.clip(np.abs(q_[...,0])/55,0,1.2)**2)|(q_[...,1]>34),0).astype(bool); e=np.where(g<-.2,gaussian_filter1d(np.minimum(e,A_[np.maximum(in_.sum(0)-1,0),np.arange(len(g))]),1.2,mode='nearest'),e)
if os.environ.get('DOWN'):      # DOWN=<mm>: a hairline photographed too high comes down by so much across the forehead (own_N14's stood 67 mm above the brow, a real one 61: hline.py measures it); fade.py grows the crop to the same line
    e=e+float(os.environ['DOWN'])/MM*np.clip((-np.degrees(g)-22)/26,0,1)
def edge(th): s=np.arcsin(np.sin(th)); return np.interp(s,g,e)+(1.1*np.sin(th*9+.7)+.8*np.sin(th*17+2)+.5*np.sin(th*31))/MM
def cutline(th):      # where the made hair starts: her hairline, or on an undercut (CUT's `under`, mm above the eyes; 14 lower behind) a line round the head above the short sides, which stay as photographed
    import json; un=json.loads(os.environ.get('CUT','{}')).get('under'); r0=edge(th)
    if un is None: return r0
    A=np.linspace(.12,1,90)[:,None]*r0; w=ray(A.ravel(),np.broadcast_to(th,A.shape).ravel()); q=(K.C+w*f(w)[:,None]).reshape(A.shape+(3,)); lim=un-14*np.clip((q[...,1]-105)/50,0,1)-60*np.clip((34-q[...,1])/22,0,1); ok=np.cumprod(q[...,2]>lim,0).astype(bool)
    r1=A[np.maximum(ok.sum(0)-1,0),np.arange(len(th))]; return np.minimum(r0,gaussian_filter1d(r1,3 if len(th)>200 else 1.5,mode='nearest'))
# the old hair goes under it
hv=np.unique(T[H]); ah,th_=pol(P[hv]); D=(edge(th_)-ah)*MM; p_=P[hv]; only=np.isin(hv,np.setdiff1d(np.unique(T[H&hair]),np.unique(T[H&~hair]))); ff=np.clip((46-p_[:,1])/26,0,1)*np.clip((p_[:,2]-12)/22,0,1); ff=ff*ff*(3-2*ff); face=(ff>0)&~(only&(D>-11)); ok=np.where(face,D>-16,only&(D>-11))&~np.isin(hv,np.load(WORK+'pressed.npz')['nape'] if 'nape' in np.load(WORK+'pressed.npz') else [])     # (close.py has laid the neck) all of the scalp and the last of the skin before it lie on the one skull
w=np.clip((D+16)/14,0,1); w=w*w*(3-2*w); w=np.where(face,w*ff,1.); dp=np.clip((D+1)/7,0,1); _s=np.clip((D+3)/30,0,1); dp=_s*_s*(3-2*_s) if float(__import__('json').loads(os.environ.get('CUT','{}')).get('sweep',0)) else dp; dh=p_-K.C;      # (combed back, the brow's edge is in full view: the scalp sinks under the locks over 3 cm, not 7 mm, which read as a ridge)
r=np.linalg.norm(dh,axis=1); dh/=r[:,None]; P=P.copy(); fr0=f(dh); rn=r+(np.minimum(fr0-1.2*dp,1e9)-r)*w; print('skin moved mm: 95th, most',np.percentile(np.abs(rn-r)[ok&(D<0)],[95,100]).round(1)); P[hv[ok]]=K.C+dh[ok]*rn[ok][:,None]
# a strip of her own scalp just under the front edge of the hair, whole from temple to temple, pictured on from the forehead: the old scalp has small holes there and one saw through the thin first hairs
if 'dims' not in np.load(WORK+'pressed.npz') and not os.environ.get('FAIR'):      # (shell.py's joined sheet covers that edge; on own_F1 the strip's ends ran into the picture of the old hair and showed as light chips)
    _f=np.where(H)[0]; _x=P[T[_f]][...,0]; _v=P[T[_f]].reshape(-1,3); _va,_vt=pol(_v); _vD=((edge(_vt)-_va)*MM).reshape(-1,3); _c=P[T[_f]].mean(1); _fit=(np.abs(_c[:,0])<46)&(_c[:,1]<30)&(_c[:,2]>45)&(_vD.mean(1)>-22)&(_vD.mean(1)<-1)&(np.ptp(UV[_f],axis=1)<.06).all(1)
    if _fit.sum()<12: print('no bare forehead on the photograph: no strip under the front edge')      # (own_P13, P17, P60: the photograph's own fringe lies there)
    else:
        def _b(x,d): x=x/40; d=d/15; return np.stack([1+0*x,x,x*x,x**3,d,d*x,d*x*x],-1)
        _w=np.linalg.lstsq(_b(_x[_fit].ravel(),_vD[_fit].ravel()),UV[_f][_fit].reshape(-1,2),rcond=None)[0]; _e=np.abs(_b(_x[_fit],_vD[_fit])@_w-UV[_f][_fit]).max(-1)
        _th=np.radians(np.linspace(-90-36,-90+36,15)); _dd=np.array([-1.5,3.,8.,14.])[:,None]; _tt=np.broadcast_to(_th,(4,15)); _u=ray(edge(_th)[None]-_dd/MM,_tt); _u=_u.reshape(-1,3); _q=K.C+_u*(f(_u)-1.2*np.clip((np.repeat(_dd,15)+1)/7,0,1)-.55)[:,None]
        _i=np.array([[r_*15+c_ for c_ in range(14)] for r_ in range(3)]).ravel(); _t=np.r_[np.c_[_i,_i+1,_i+16],np.c_[_i,_i+16,_i+15]]; _t=_t if (np.cross(_q[_t[0,1]]-_q[_t[0,0]],_q[_t[0,2]]-_q[_t[0,0]])@_u[0])>0 else _t[:,::-1]; _uv=_b(_q[:,0],np.repeat(_dd,15))@_w
        T=np.r_[T,_t+len(P)]; P=np.r_[P,_q]; UV=np.r_[UV,_uv[_t]]; H=np.r_[H,np.ones(len(_t),bool)]; hair=np.r_[hair,np.ones(len(_t),bool)]; mi=np.r_[mi,np.full(len(_t),mi[np.where(H[:len(mi)])[0][0]])]; c=np.r_[c,_q[_t].mean(1)]; print('strip under the front edge',len(_t),'faces, its picture out by',(np.percentile(_e,95)*1024).round(1),'points')
