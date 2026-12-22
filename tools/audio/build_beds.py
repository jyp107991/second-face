import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
import bed as B
def join(x):
    """loop join: sample step at the wrap over the 99.9th centile of steps inside; level 0.4 s either side of the wrap against the spread of such steps inside"""
    m=mono(x); d=np.abs(np.diff(m)); s=abs(m[0]-m[-1])/(np.percentile(d,99.9)+1e-12)
    h=int(.4*SR); r=db(np.sqrt([(m[k:k+h]**2).mean() for k in range(0,len(m)-h+1,h)])); inner=np.abs(np.diff(r)); return s,abs(r[0]-db(np.sqrt((m[-h:]**2).mean()))),float(np.percentile(inner,95))
def tones(x):
    """share of 23 ms frames above 1 kHz dominated by one narrow peak: birds, whistles, beeps"""
    m=mono(x); f,t,S=signal.spectrogram(m,SR,nperseg=2048,noverlap=1024); k=(f>1000)&(f<9000); P=S[k]; return float((P.max(0)/(P.sum(0)+1e-20)>.35).mean())
def bed(name,i,t,N=48,X=5,sub=None,skip=0,hpf=60,lpf=None,sh=0,shf=2000,nr=0,ride=0,kind='bed',note='',fn=None):
    if fn: x,s,extra=fn()
    else:
        p,s,_=B.get(i,sub,skip); x=load(p,2 if kind=='bed' else 1,start=t,dur=N+X+.5); extra='cut %.1f-%.1f s%s'%(t,t+N+X,' of a %d MB excerpt from byte %d MB'%(24,skip) if '.part' in p else '')
    assert len(x)>=(N+X)*SR,(name,len(x)/SR)
    ch=extra
    if nr: x=denoise(x,quietest(x,.6),nr); ch+='; noise reduction %d dB'%nr
    x=hp(x,hpf); ch+='; high-pass %d Hz'%hpf
    if lpf: x=lp(x,lpf); ch+='; low-pass %d Hz'%lpf
    if sh: x=shelf(x,shf,sh); ch+='; %+d dB above %d Hz'%(sh,shf)
    if ride:
        # slow gain ride: pulls 2 s loudness towards its median by the given share
        w=int(2*SR); c=np.concatenate([[0],np.cumsum(mono(x)**2)]); i0=np.arange(0,len(x),SR//10); r=np.array([(c[min(len(x),k+w//2)]-c[max(0,k-w//2)])/(min(len(x),k+w//2)-max(0,k-w//2)) for k in i0]); l=10*np.log10(r+1e-14)
        g=np.interp(np.arange(len(x)),i0,(np.median(l)-l)*ride); x=x*(10**(g/20))[:,None] if x.ndim>1 else x*10**(g/20); ch+='; slow gain ride %d per cent'%(ride*100)
    y=loop(x,N*SR,X*SR); a,b,c=join(y); T=B.table(y); 
    ev='steady: %.0f to %.0f LUFS per 10 s before levelling; speech-band modulation %.2f at depth %.2f; voiced share %.2f; tonal frames %.2f; centroid %.0f Hz; join step %.2f of the 99.9th centile, level step %.1f dB against %.1f dB inside%s'%(T[:,0].min(),T[:,0].max(),T[:,2].mean(),T[:,3].mean(),T[:,4].mean(),tones(y),centroid(y),a,b,c,('; '+note) if note else '')
    r=save(y,name,kind,s,ch+'; made seamless with a %g s equal-power crossfade; levelled'%X,ev); print('%-18s %4.0fs %6.1f %5.0fkB | %s'%(name,r['seconds'],r['level'],r['bytes']/1e3,ev),flush=True)
S={}
S['bed_wind_salt']=dict(i='aporee_13595_15862',t=9,N=48,X=5,hpf=130,sh=6,shf=1500,note='title: windstorm, Mojave desert')
S['bed_dust_storm']=dict(i='aporee_44293_50371',t=95,N=50,X=6,hpf=70,sh=6,shf=1200,note='notes: a sand storm at the edge of the Sahara')
S['bed_wind_grass']=dict(i='aporee_38613_44126',t=180,N=48,X=6,hpf=160,sh=6,shf=2500,note='title: wind in tall grass prairie')
S['bed_wind_high']=dict(i='aporee_65562_75723',t=110,N=50,X=6,hpf=90,sh=5,shf=700,note='title: wind on a summit, between stones')
S['bed_pines']=dict(i='aporee_51715_59066',t=242,N=50,X=6,hpf=90,note='title: pine forest in the wind')
S['bed_shore']=dict(i='aporee_32031_36790',t=8,N=52,X=6,hpf=50,note='notes: waves on a shingle beach')
S['bed_marsh']=dict(i='aporee_63811_73555',t=42,N=48,X=5,hpf=90,note='title: marshland at night')
S['bed_river']=dict(i='aporee_57001_65198',t=20,N=48,X=4,hpf=60,note='title: water in a shallow river')
S['bed_insects_night']=dict(i='aporee_32988_37901',t=62,N=48,X=4,hpf=200,sh=-4,shf=5000,note='notes: crickets and grasshoppers in wheat fields, late night')
S['bed_frogs_night']=dict(i='aporee_45129_51271',t=441,N=49,X=5,hpf=120,note='notes: toads and frogs by a pond in the San Luis Potosi desert')
S['bed_rain_light']=dict(i='aporee_46484_52792',t=305,N=48,X=5,hpf=90,note='notes: steady autumn rain on leaves')
S['bed_snow_wind']=dict(i='aporee_65561_75722',t=196,N=48,X=6,hpf=120,sh=5,shf=700,note='title: wind in the snow, north Norway')
S['bed_room_machines']=dict(i='aporee_19027_22069',t=12,N=45,X=4,hpf=45,note='title: fan noise in a server room')
S['bed_room_deep']=dict(i='aporee_28106_32385',t=38,N=50,X=5,hpf=40,note='notes: water dripping in a small mountain cave')
S['bed_room_wood']=dict(i='aporee_27537_31745',t=118,N=50,X=6,hpf=45,sh=4,shf=900,ride=.4,note='notes: wind in a broken wooden hut; the creaks are its own')
S['bed_yard']=dict(i='aporee_25239_29271',t=1,N=44,X=4,hpf=50,ride=.4,note='notes: by the Gdansk shipyard')
S['bed_dam']=dict(i='aporee_34640_39822',t=39,N=48,X=4,hpf=40,note='title: weir')
S['bed_city_day']=dict(i='aporee_51783_59148',t=28,N=46,X=5,hpf=60,ride=.5,note='title: distant construction site, city')
S['bed_city_night']=dict(i='aporee_50314_57392',t=440,N=48,X=5,hpf=60,note='notes: city at 3 am after rain, water dripping')
def murmur(N,lpf):
    from scan import find
    n=find('Red_Library_Crowds_Indoor_1','R05-14')[0]; x=load(ia('Red_Library_Crowds_Indoor_1',n),1); x=denoise(x,quietest(x,.4),6); y=lp(hp(loop(x[int(.5*SR):],N*SR,4*SR),110),lpf); r=lambda s:np.roll(y,int(s*SR))
    L=y+.8*r(N*.29)+.6*r(N*.61); R=r(N*.47)+.8*r(N*.79)+.6*r(N*.13); z=np.stack([L,R],1); z=np.concatenate([z,z[:6*SR]]); return z,src_ia('Red_Library_Crowds_Indoor_1',n)
def people():
    z,s=murmur(46,3200); return z,s,'made a 46 s loop; three copies of it, seconds apart, laid over each other in each channel so that no word can be followed; low-pass 3200 Hz'
S['bed_room_people']=dict(i=None,t=0,N=46,X=4,hpf=90,fn=people,note='title: indistinct murmur')
def town():
    p,s,_=B.get('aporee_33686_38756'); x=load(p,2,start=117,dur=54); m,q=murmur(46,1800); n=min(len(x),len(m)); x=x[:n]/np.sqrt((x[:n]**2).mean()); m=m[:n]/np.sqrt((m[:n]**2).mean()); y=x+10**(-7/20)*m
    s=dict(title=s['title']+' + '+q['title'],author=s['author']+' ; '+q['author'],page=s['page']+' ; '+q['page'],lic=s['lic']+' ; '+q['lic'],licurl=s['licurl']+' ; '+q['licurl']); return y,s,'forging recording cut 117-171 s; the murmur laid under it 7 dB lower (six copies seconds apart, low-pass 1800 Hz, so that no word can be followed)'
S['bed_town_day']=dict(i=None,t=0,N=46,X=5,hpf=90,fn=town,note='notes: hammer on anvil some way off; faint murmur')
S['bed_rain_heavy']=dict(i='aporee_61123_70270',t=95,N=48,X=5,hpf=60,note='title: heavy rain, from a balcony')
S['bed_town_night']=dict(i='aporee_23009_26722',t=40,N=44,X=5,hpf=90,sh=-3,shf=3000,note='title: quiet village ambience')
if __name__=='__main__':
    for n,k in S.items():
        if len(sys.argv)>1 and n not in sys.argv[1:]: continue
        try: bed(n,**k)
        except (Exception,SystemExit) as e: print('FAIL',n,repr(e)[:300])
