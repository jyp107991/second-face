"""close.py <head npz> <head texture> <out npz>: for a head whose photographed hair is combed close to a skull of real size, with a tail or knot behind (press.py is for a moulded hairdo that stands off).
Her scalp, hairline and ears stay as photographed; the tail is pressed onto the skull, under what is made. Writes what press.py writes, with the points the skull is fitted through (own) and its measures (dims)."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import numpy as np, skull as K
from PIL import Image
h=np.load(sys.argv[1]); P,T,UV,mi=h['P'].copy(),h['T'],h['UV'],h['mi']; k=K.head_ids(h); H=mi==k; c=P[T].mean(1); im=np.asarray(Image.open(sys.argv[2]).convert('RGB').resize((1024,1024)),float)/255
w=np.array([[1/3]*3,[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]]); q=np.einsum('kj,fjc->fkc',w,UV)%1; lum=im[((1-q[...,1])*1023).astype(int),(q[...,0]*1023).astype(int)].mean(1)@[.2126,.7152,.0722]
inside=(c[:,1]<62)&(c[:,2]<30)&(np.abs(c[:,0])<62); skinl=np.median(lum[H&(c[:,1]<0)&(c[:,2]>28)&(np.abs(c[:,0])<30)&(c[:,2]<45)]); hair=H&~inside&(lum<.52*skinl)&((c[:,2]>8)|(c[:,1]>85))&(c[:,2]>-120)
if os.environ.get('MAP'):      # fair hair is no darker than skin: the game's own map of what is hair on her picture (greying.py) says it instead
    mp=np.asarray(Image.open(os.environ['MAP']).convert('RGB').resize((1024,1024),Image.BILINEAR),float)[...,0]/255; on_=mp[((1-q[...,1])*1023).astype(int),(q[...,0]*1023).astype(int)].mean(1); hair=H&~inside&(on_>.5)&((c[:,2]>8)|(c[:,1]>85))&(c[:,2]>-120)
ear=(np.abs(c[:,0])>66)&(c[:,2]<40)&(c[:,1]>36)&(c[:,1]<132); hair&=~(ear&(c[:,2]<22)&((lum>.22*skinl) if not os.environ.get('MAP') else (c[:,1]<104)))
top=H&(c[:,2]>40)&(c[:,1]<150); BR=np.ptp(c[H&(np.abs(c[:,2]-58)<12)&(c[:,1]<140)][:,0]); TOP=c[top][:,2].max(); gl=c[H&(np.abs(c[:,0])<5)&(c[:,2]>12)&(c[:,2]<30)&(c[:,1]<20)][:,1].min(); LN=float(os.environ.get('LENGTH',min(192,c[H&(c[:,2]>70)&(np.abs(c[:,0])<15)][:,1].max()-gl+1)))
dims=np.array([min(BR,152),LN,min(TOP,113)]); print('hers: breadth',BR.round(),'length',round(LN),'top',TOP.round(),'| skull set to',dims.round())
own=c[H&~ear&(c[:,1]<gl+LN+1)&(((c[:,2]>8)&(c[:,1]<48)&(c[:,1]>-34)&((c[:,2]>28)|(np.abs(c[:,0])>52)))|((c[:,2]>40)&(c[:,1]<150))|((c[:,1]>108)&(c[:,2]<-45)&(c[:,2]>-95)&(np.abs(c[:,0])>12)))]
own=own-(own-K.C)/np.linalg.norm(own-K.C,axis=1,keepdims=True)*0; np.savez(sys.argv[3],drop=np.zeros(len(T),bool),P=P,P0=P,T=T,UV=UV,mi=mi,hair=hair,k=k,own=own,dims=dims); np.save(WORK+'patch_src.npy',np.zeros(0,int))
from importlib import import_module
f=import_module('fit').f; hv=np.unique(T[H]); d=P[hv]-K.C; r=np.linalg.norm(d,axis=1); u=d/r[:,None]; far=r-f(u); m=(far>2.5)&(P[hv][:,1]>96)&~((np.abs(P[hv][:,0])>66)&(P[hv][:,2]<40)&(P[hv][:,1]<132))&((P[hv][:,2]>-86)|(P[hv][:,1]>158)); P[hv[m]]=K.C+u[m]*(f(u[m])-1.2)[:,None]
print('tail points pressed',int(m.sum()),'by mm, most',far[m].max().round() if m.any() else 0,'| hair faces',int(hair.sum())); np.savez(sys.argv[3],drop=np.zeros(len(T),bool),P=P,P0=h['P'],T=T,UV=UV,mi=mi,hair=hair,k=k,own=own,dims=dims)
