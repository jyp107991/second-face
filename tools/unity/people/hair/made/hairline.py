"""hairline.py: her own photographed hairline as a line round the head, seen from the high tie, and the old hair laid under what is made: edge(th), D-laid P"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fit import *
from scipy.ndimage import gaussian_filter1d,median_filter      # the median: a stray dark patch of the photograph is not a corner of the hairline
MM=95.
a,t=pol(c[H&hair&(c[:,0]>-2)]); tt=np.arccos(np.clip(np.cos(t),-1,1))*np.sign(t); g=np.radians(np.arange(-90,91,3)); e=np.array([np.percentile(a[np.abs(tt-x)<.07],97) if (np.abs(tt-x)<.07).sum()>3 else np.nan for x in g])
e=np.interp(g,g[~np.isnan(e)],e[~np.isnan(e)]); e=median_filter(e,9,mode='nearest'); ear=np.exp(-(np.degrees(g)/13)**4); e=np.minimum(e,np.radians(106)*ear+9*(1-ear)); e=gaussian_filter1d(e,1.1,mode='nearest'); dg=np.degrees(g); e=e+(4.2*np.exp(-((dg+90)/44)**4)+1.5*np.exp(-((dg+42)/14)**2))/MM
np.savez(WORK+'edge.npz',g=g,e=e)
def edge(th): s=np.arcsin(np.sin(th)); return np.interp(s,g,e)+(1.1*np.sin(th*9+.7)+.8*np.sin(th*17+2)+.5*np.sin(th*31))/MM
# the old hair goes under it
hv=np.unique(T[H]); ah,th_=pol(P[hv]); D=(edge(th_)-ah)*MM; p_=P[hv]; only=np.isin(hv,np.setdiff1d(np.unique(T[H&hair]),np.unique(T[H&~hair]))); ff=np.clip((46-p_[:,1])/26,0,1)*np.clip((p_[:,2]-12)/22,0,1); ff=ff*ff*(3-2*ff); face=(ff>0)&~(only&(D>-11)); ok=np.where(face,D>-16,only&(D>-11))     # all of the scalp and the last of the skin before it lie on the one skull
w=np.clip((D+16)/14,0,1); w=w*w*(3-2*w); w=np.where(face,w*ff,1.); dp=np.clip((D+1)/7,0,1); dh=p_-K.C; r=np.linalg.norm(dh,axis=1); dh/=r[:,None]; P=P.copy(); fr0=f(dh); rn=r+(np.minimum(fr0-1.2*dp,1e9)-r)*w; print('skin moved mm: 95th, most',np.percentile(np.abs(rn-r)[ok&(D<0)],[95,100]).round(1)); P[hv[ok]]=K.C+dh[ok]*rn[ok][:,None]
