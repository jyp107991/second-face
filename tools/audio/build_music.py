"""build_music.py name ... : cut the music. A piece kept whole has t1=None; otherwise the cut points move to the quietest moment near the time asked for"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from music import *
def valley(m,t,r):
    n=int(.25*SR); a=max(0,int((t-r)*SR)); b=min(len(m)-n,int((t+r)*SR)); k=np.arange(a,b,int(.05*SR)); return k[int(np.argmin([np.sqrt((m[i:i+n]**2).mean()) for i in k]))]/SR+.125
def ends(x):
    m=np.abs(mono(x)); g=np.where(m>10**(-56/20))[0]; return max(0,g[0]-int(.02*SR)),min(len(x),g[-1]+int(.3*SR))
def cut(name,spec,t0=0,t1=None,fi=.02,fo=7,ls=0,lf=140,hs=0,hf=4000,kind='music',note='',r=5):
    p,s,d=get(spec); x=load(p,2); a,b=ends(x); T=len(x)/SR; ch=[]
    if t0>0: t0=valley(mono(x),t0,min(r,t0)); a=int(t0*SR)
    if t1: t1=valley(mono(x),t1,r); b=int((t1+.5)*SR)
    y=x[a:b].copy(); ch.append('kept whole, silence at the ends trimmed' if not t0 and not t1 else 'excerpt %.1f-%.1f s of %.0f s'%(a/SR,b/SR,T))
    if t0>0: y=fadein(y,fi)
    if t1: y=fadeout(y,fo); ch.append('fade in %.2f s, fade out %.1f s'%(fi if t0 else 0,fo))
    else:
        y=fadeout(y,.5)
        if t0>0: ch.append('fade in %.2f s, runs to the piece\'s own end'%fi)
    if ls: y=shelf(y,lf,ls,'low'); ch.append('low shelf %+d dB below %d Hz (for phone speakers)'%(ls,lf))
    if hs: y=shelf(y,hf,hs); ch.append('high shelf %+d dB above %d Hz'%(hs,hf))
    m=mono(y); q,v,o=tempo(m); q3=np.array([lufs(y[k:k+5*SR]) for k in range(0,len(y)-4*SR,5*SR)]); sp=speechmod(m)
    ev='composer\'s own words: %s; measured: onsets %.1f/s, pulse %d bpm (strength %.2f), level per 5 s p10-p90 %.0f to %.0f LUFS before levelling, centroid %d Hz, 2-8 Hz modulation depth %.2f'%(d,o,q,v,np.percentile(q3,10),np.percentile(q3,90),centroid(m),sp[1])
    save(y,name,kind,s,'; '.join(ch)+'; levelled to -20 LUFS; MP3 to Ogg Vorbis',ev+(('; '+note) if note else ''))
S={}
S['mus_sallow_day']=dict(spec='km:Crowd Hammer',t1=150,ls=-11,lf=110)
S['mus_flats']=dict(spec='km:Sardana',t1=150)
S['mus_corridor']=dict(spec='km:Night of Chaos',ls=-2,t1=160)
S['mus_combat_1']=dict(spec='km:Industrial Cinematic',t1=133,ls=-5)
S['mus_combat_2']=dict(spec='km:Master Disorder',t1=171,fo=3,ls=-5)
S['mus_combat_3']=dict(spec='km:Satiate',t1=128,ls=-10,lf=110)
S['mus_combat_4']=dict(spec='km:The Escalation',t0=198,fi=.4,ls=-10,lf=110)
S['mus_tense_1']=dict(spec='km:Stay the Course',t1=130,ls=-11,lf=110)
S['mus_tense_2']=dict(spec='km:Man Down',t1=170,ls=-9,lf=110)
S['mus_title']=dict(spec='sb:signal-to-noise',t1=152)
S['mus_credits']=dict(spec='sb:hiraeth',t0=175,fi=3)
S['mus_sallow_night']=dict(spec='sb:shadows-and-dust',t0=258,fi=3)
S['mus_shore']=dict(spec='sb:ephemera',t1=135)
S['mus_meridian_day']=dict(spec='sb:machina',t1=140,ls=-4)
S['mus_meridian_night']=dict(spec='sb:neon',t1=135,ls=-4)
S['mus_teeth']=dict(spec='sb:permafrost',t0=300,fi=3)
S['mus_wet']=dict(spec='sb:decoherence',t1=150)
S['mus_town_1']=dict(spec='js:FrontPorchSitter')
S['mus_town_2']=dict(spec='js:ColdMorning',ls=-6)
S['mus_loss']=dict(spec='sb:in-this-moment')
S['mus_dawn']=dict(spec='sb:hymn-to-the-dawn',t1=140)
S['mus_ashlands']=dict(spec='sb:katabasis-i',t0=210,fi=3,t1=352)
S['mus_rich']=dict(spec='sb:solace',t1=150)
S['mus_deep']=dict(spec='km:Mirage',t1=140,ls=-3)
def sting(name,spec,on,sec,note,ls=0):
    p,s,d=get(spec); x=load(p,2); a=int((on-.03)*SR); y=x[a:a+int(sec*SR)].copy(); y=fadeout(fadein(y,.02),min(2.5,sec*.4))
    if ls: y=shelf(y,140,ls,'low')
    n=int(.02*SR); L=lambda q:db(np.sqrt((q**2).mean())); m=mono(y); dr=L(m[int(.03*SR):int(.15*SR)])-L(mono(x[a-int(.1*SR):a])); save(y,name,'sting',s,'cut from the piece at %.1f-%.1f s; fade in 0.02 s, fade out %.1f s%s; levelled to -20 LUFS; MP3 to Ogg Vorbis'%(on,on+sec,min(2.5,sec*.4),'; low shelf %+d dB below 140 Hz'%ls if ls else ''),'%s; first note stands %.0f dB above the 0.1 s before the cut'%(note,dr))
ST=dict(sting_won=('js:ColdMorning',156.8,7.9,'last phrase of the guitar piece, closing on A major (triad share 0.78 of the last 2 s)',-6),sting_lost=('js:FrontPorchSitter',129.22,7.6,'last phrase, falling to B minor (triad share 0.65), then dying away'),sting_found=('js:OnWaldenPond',184.42,7.2,'last phrase, six slow notes settling on E flat major (triad share 0.57)'))
if __name__=='__main__':
    for n in sys.argv[1:]: cut(n,**S[n]) if n in S else sting(n,*ST[n])
