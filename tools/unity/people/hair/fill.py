"""fill.py <head texture> <hair map> <out jpg> : the lines of skin between painted braids filled with the hair beside them: a plain close-cropped scalp"""
import sys,numpy as np
from PIL import Image
from scipy import ndimage as nd
C=np.asarray(Image.open(sys.argv[1]).convert('RGB'),float); n=C.shape[0]; m=np.asarray(Image.open(sys.argv[2]).convert('RGB').resize((n,n),Image.BICUBIC),float)[...,0]/255; L=C@[.2126,.7152,.0722]; k=n/1024
yy=np.mgrid[0:n,0:n][0]/k; b=nd.binary_closing(np.pad(m>.5,60),iterations=int(14*k))[60:-60,60:-60]&((yy<215)|(np.abs(np.mgrid[0:n,0:n][1]/k-512)>215)); b&=nd.binary_dilation(m>.5,iterations=int(6*k)); hair=np.median(C[(m>.8)&b],0); rng=np.random.default_rng(5); g=nd.gaussian_filter(rng.normal(size=(n,n)),(1.6*k,.8*k)); g/=g.std()
D=hair*np.clip(1+.16*g,.55,1.6)[...,None]; w=nd.gaussian_filter(nd.binary_erosion(b,iterations=int(3*k))*1.,4*k)[...,None]; O=C*(1-w)+D*w
# painted hair on the side of the neck, below the ears, is skin again
import os; src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'borrow.py')).read(); g_={'np':np,'nd':nd,'N':1024}; i=src.index('def raster('); j=i+min(q for q in (src.find('\n'+c,i+5)-i for c in ('PF,','red=','AF,','lb,','if ','def ','F,H=')) if q>0); exec(src[i:j],g_)
h=np.load(sys.argv[4]); hi=next(i for i,x in enumerate(h['mats']) if str(x).split('.')[0].endswith('_head')); s_=h['mi']==hi; P_,_=g_['raster'](dict(P=h['P'],T=h['T'][s_],U=h['UV'][s_]%1.0000001)); z=np.nan_to_num(P_[...,2],nan=99); y=np.nan_to_num(P_[...,1],nan=999)
r=lambda x:np.asarray(Image.fromarray(x.astype(np.float32)).resize((n,n),1)); area=r(z)<-26; area&=(r(y)<108)&(r(y)>25); dark=(L<np.median(L[(m<.05)&(r(z)<0)&(r(z)>-60)&(r(y)<60)])*.62)|(m>.25); bad=nd.binary_dilation(area&dark,iterations=int(5*k))&(r(z)<-20); ok=(~bad&(m<.1)&(r(z)<20))*1.
sk=np.stack([nd.gaussian_filter(O[...,c]*ok,18*k)/np.maximum(nd.gaussian_filter(ok,18*k),1e-4) for c in range(3)],2); w2=nd.gaussian_filter(bad*1.,2.5*k)[...,None]; O=O*(1-w2)+sk*w2*np.clip(1+.05*g,.8,1.2)[...,None]; print('FILL neck',int(bad.sum()))
Image.fromarray(O.clip(0,255).astype(np.uint8)).save(sys.argv[3],quality=95,subsampling=0); print('FILL',hair.round())
