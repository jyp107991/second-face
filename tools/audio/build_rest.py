"""build_rest.py [prefix ...] : gas, things, creatures, machines, spots"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cutter import *
D='designers-choice-complete'; S={}
A='SSE_Library_AIR|'
S['gas_release_1']=('oneshot',[(A+'Carbon dioxide fire extinguisher; long',3.24,1.32,dict(hpf=180,sh=3,shf=3000,tl=-40,fade=.35,lim=6,fin=.02))],'title: carbon dioxide extinguisher; the second blast, without the bang the first opens with')
S['gas_release_2']=('oneshot',[(A+'Steam or fire extinguisher',20.67,2.3,dict(hpf=180,sh=3,shf=3000,tl=-40,fade=.35))],'title: steam or fire extinguisher blasts')
DR='Red_Library_Doors|'; DS='SSE_Library_DOORS|'; O='oneshot'
def d(sub): return D+'|'+sub
S['door_wood_open']=(O,[(DR+'R09-34',.74,1.6,dict(sh=2))],'title: two doors; handle, then the leaf moves')
S['door_wood_close']=(O,[(DR+'R09-10',3.24,.6,dict(low=-3,lof=120))],'title: door shutting')
S['door_metal_open']=(O,[(DS+'Elevator doors or large metal',4.69,.36,dict()),(DS+'Elevator doors or large metal',7.68,1.7,dict(delay=.3,gain=-3,sh=6,low=-5,lof=150))],'title: large metal cabinet, latches; latch, then the leaf rumbles open')
S['door_metal_close']=(O,[(DS+'Elevator doors or large metal',13.01,1.15,dict(sh=3))],'title: large metal cabinet, latches; loudest closing')
S['lock_pick']=(O,[(DR+'R09-44',2.76,1.5,dict(hpf=250,sh=8,shf=1500,nr=14,th=-30))],'title: unlocking a door; small clicks of the wards')
S['lock_open']=(O,[(d('DOORHdwr-Samsung Galaxy Smartphone, CU_Door Lock, Locking'),3.40,.4,dict())],'title: door lock, locking, unlocking')
S['lock_fail']=(O,[(d('DOORHdwr-Samsung Galaxy Smartphone_Doorknob, Rattling'),7.03,1.08,dict(hpf=120,sh=8,shf=900,low=-6,lof=350))],'title: doorknob, rattling: it will not turn')
T='Toolbox, Unlatch'
S['crate_open']=(O,[(d(T),0.0,1.95,dict(sh=4))],'title: toolbox, unlatch, open')
S['crate_close']=(O,[(d(T),3.74,1.5,dict())],'title: toolbox, close, latch')
S['coins_1']=(O,[('fsd:349275',.05,.8,dict(nr=0))],'title: coin on coins')
S['coins_2']=(O,[('Red_Library_Foley_Props_1|R15-81',1.40,.6,dict())],'title: metal clanking coins')
S['coins_3']=(O,[(d('Penny, Drop, Spin 04'),0.0,.65,dict(hpf=250))],'title: penny, drop, spin')
S['eat']=(O,[(d('Apple, Bite, Chewing'),.10,.85,dict())],'title: apple, bite; only the crunch of the first two bites, no breath')
J='Jacket, Put On'
S['bandage']=(O,[(d('OBJTape'),0.0,.5,dict(sh=-3,shf=5000)),(d(J),9.66,.55,dict(delay=.5,gain=-9,nr=14))],'titles: tape rip; jacket rustle')
S['pills']=(O,[(d('Pill Bottle 03'),.18,.6,dict())],'title: pill bottle, shaken twice')
B_='OBJBook-Blue Snowball Microphone_'
S['page_1']=(O,[(d(B_+'Book, Page, Turn 01'),.13,.75,dict())],'title: book, page, turn')
S['page_2']=(O,[(d(B_+'Book, Page, Turn 05'),.51,.7,dict(nr=14))],'title: book, page, turn')
S['page_3']=(O,[(d(B_+'Book, Page, Turn 06'),.5,.95,dict())],'title: book, page, turn')
S['tool_ratchet']=(O,[(d('MECHRtch-Blue Snowball Microphone, CU_Wrench'),6.93,1.3,dict())],'title: ratchet wrench')
CAN='Can, Tin, Pick'; LB='Lunchbox, Metal, Pick'; F2='Red_Library_Foley_Props_2|'; DG='Red_Library_Animals_Dogs|'
S['pickup_1']=(O,[(d(CAN),7.59,.3,dict())],'title: tin can, picked up, put down')
S['pickup_2']=(O,[(d(LB),4.93,.5,dict(sh=3))],'title: metal lunchbox, picked up')
S['pickup_3']=(O,[(d(CAN),2.67,.25,dict(gain=-5,delay=.10)),(d(LB),16.95,.5,dict(sh=3))],'titles: metal lunchbox picked up; tin can')
S['cloth_1']=(O,[(F2+'R18-05',8.10,.85,dict(sh=3))],'title: put on and take off coat')
S['cloth_2']=(O,[(F2+'R18-05',14.36,.85,dict(sh=3))],'title: put on and take off coat')
S['cloth_3']=(O,[(F2+'R21-42',10.98,.8,dict(sh=5,low=-4))],'title: heavy fabric rustling')
S['drink']=(O,[('Red_Library_Water_1|R23-22',2.62,1.35,dict())],'title: water poured from bottle; three gulps of the bottle, no mouth')
P_='Rolling Ball Pen'
S['pen_1']=(O,[(d(P_),2.28,.78,dict(hpf=450,nr=18,sh=6,shf=1500))],'title: rolling ball pen, writing')
S['pen_2']=(O,[(d(P_),11.9,.68,dict(hpf=450,nr=18,sh=6,shf=1500,th=-30))],'title: rolling ball pen, writing')
S['switch_1']=(O,[(d('CU_Light Switch, Button'),3.43,.12,dict(sh=-4,shf=6000,tl=-40))],'title: light switch, button')
S['switch_2']=(O,[(d('Plastic, Clicking, Flash'),.23,.14,dict(tl=-40))],'title: flashlight, clicking')
S['spark_1']=(O,[('SSE_Library_ELECTRICITY|SPARKS/ELECSprk_Huge',.17,.75,dict(fade=.15))],'title: huge hissing electric sparks nearby')
S['spark_2']=(O,[('SSE_Library_ELECTRICITY|SPARKS/ELECSprk_Huge',2.87,.55,dict(fade=.15))],'title: huge hissing electric sparks nearby')
S['spark_3']=(O,[('SSE_Library_ELECTRICITY|SPARKS/ELECSprk_Huge',3.75,.45,dict(fade=.15))],'title: huge hissing electric sparks nearby')
S['dog_growl_1']=(O,[(DG+'R11-45',9.80,1.42,dict(sh=3,fade=.2))],'title: growling dog')
S['dog_growl_2']=(O,[(DG+'R11-45',18.0,1.2,dict(sh=3,fade=.2))],'title: growling dog')
S['dog_bark_1']=(O,[(DG+'R01-52',.97,.38,dict(sh=3))],'title: large dog barking')
S['dog_bark_2']=(O,[(DG+'R01-54',3.55,.4,dict(sh=2))],'title: aggressive dog bark')
S['dog_bark_3']=(O,[(DG+'R01-17',3.32,.42,dict(sh=3))],'title: ferocious barks and growls')
S['dog_hurt_1']=(O,[(DG+'R01-13',1.02,.72,dict())],'title: dog whimpering')
S['dog_hurt_2']=(O,[(DG+'R01-13',11.15,.75,dict())],'title: dog whimpering')
BR='Red_Library_Animals_Birds|'; AN='SSE_Library_ANIMALS|'; TH='SSE_Library_WEATHER|'
CW='CU and Distant_American'
for k,(t,q) in enumerate(((43.36,1.1),(32.34,1.1),(22.33,1.25)),1): S['spot_crow_%d'%k]=(O,[(d(CW),t,q,dict(hpf=300,lpf=6000,nr=14,fade=.2))],'title: american crow, cawing')
S['spot_gull_1']=(O,[(BR+'R01-71',1.88,1.0,dict(hpf=300,nr=12,fade=.2))],'title: close up seagull')
S['spot_gull_2']=(O,[(BR+'R01-71',3.55,1.2,dict(hpf=300,nr=12,fade=.2))],'title: close up seagull')
S['spot_gull_3']=(O,[(BR+'R04-46',8.37,.85,dict(hpf=300,nr=12,fade=.2))],'title: seagulls at beach')
for k,(t,q) in enumerate(((2.67,1.75),(7.56,1.75),(11.90,1.85)),1): S['spot_hawk_%d'%k]=(O,[(BR+'R30-34',t,q,dict(hpf=400,fade=.25))],'title: red tailed hawk')
S['spot_owl_1']=(O,[(BR+'R01-27',2.62,2.5,dict(hpf=150,lpf=2500,fade=.25))],'title: great horned owl hoot')
S['spot_owl_2']=(O,[(BR+'R01-27',6.65,2.4,dict(hpf=150,lpf=2500,fade=.25))],'title: great horned owl hoot')
for k,(t,q) in enumerate(((7.93,2.45),(4.80,.45),(23.25,.45)),1): S['spot_dog_far_%d'%k]=(O,[(AN+'Distant dogs barking',t,q,dict(hpf=150,lpf=3000,fade=.2))],'title: distant dogs barking')
S['spot_dog_far_2']=(O,[(AN+'Distant dogs barking',1.85,3.35,dict(hpf=150,lpf=3000,fade=.2))],'title: distant dogs barking')
S['spot_dog_far_3']=(O,[(AN+'Distant dogs barking',23.25,3.9,dict(hpf=150,lpf=3000,fade=.2))],'title: distant dogs barking')
S['spot_thunder_1']=(O,[(TH+'Thunderclap; strong; distant',.05,7.6,dict(hpf=35,nr=0,sh=5,shf=350,tl=-42,fade=1.5))],'title: thunderclap, strong, distant')
S['spot_thunder_2']=(O,[(TH+'Thunderclap; strong but dull',.11,8.2,dict(hpf=35,nr=0,sh=5,shf=350,tl=-42,fade=2))],'title: thunderclap, strong but dull')
S['spot_thunder_3']=(O,[(TH+'long distant rolling',3.0,8.5,dict(hpf=35,nr=0,sh=5,shf=350,tl=-60,fade=3))],'title: thunder, long distant rolling sound')
for k,(t,q) in enumerate(((1.80,.7),(4.88,.8),(9.04,.8)),1): S['spot_goat_%d'%k]=(O,[(AN+'ANMLFarm_Goat calls',t,q,dict(hpf=200,lpf=6000,fade=.12))],'title: goat calls')
BL='Red_Library_Bells_Horns_Whistles|'; CK='Red_Library_Creaks|'; HM='Distant_Hammer'
S['spot_train_far_1']=(O,[(BL+'R20-39',.6,5.2,dict(hpf=150,lpf=2200,fade=.6))],'title: diesel train whistles')
S['spot_train_far_2']=(O,[(BL+'R20-39',25.1,4.4,dict(hpf=150,lpf=2200,fade=.6))],'title: diesel train whistles')
S['spot_train_far_3']=(O,[(BL+'R21-50',26.6,6.3,dict(hpf=150,lpf=2200,fade=.6))],'title: long train whistles')
S['spot_hammer_far_1']=(O,[(d(HM),.03,3.1,dict(hpf=70,lpf=5000,sh=6,shf=700,fade=.3))],'title: distant hammer, hammering nail')
S['spot_hammer_far_2']=(O,[(d(HM),6.0,2.85,dict(hpf=70,lpf=5000,sh=6,shf=700,fade=.3))],'title: distant hammer, hammering nail')
S['spot_hammer_far_3']=(O,[('SSE_Library_METAL|Blacksmith',8.74,2.8,dict(hpf=150,lpf=3000,fade=.4))],'title: blacksmith hitting anvil with hammer')
S['spot_bell_far_1']=(O,[(BL+'R05-01',.26,3.3,dict(hpf=150,lpf=3500,fade=1.2))],'title: metal bell')
S['spot_bell_far_2']=(O,[(BL+'R05-01',8.96,3.4,dict(hpf=150,lpf=3500,fade=1.2))],'title: metal bell')
S['spot_bell_far_3']=(O,[(BL+'R04-59',5.06,4.2,dict(hpf=120,lpf=2500,nr=8,fade=1.4))],'title: short bell tolls; three strokes')
S['spot_creak_1']=(O,[(CK+'R04-51',2.84,1.65,dict(fade=.2))],'title: creaky wood')
S['spot_creak_2']=(O,[(CK+'R23-02',5.94,1.1,dict(fade=.2))],'title: creaky wooden floor')
S['spot_creak_3']=(O,[(CK+'R23-02',7.88,1.7,dict(fade=.3))],'title: creaky wooden floor')
for k,(t,q) in enumerate(((1.61,.4),(3.22,.4),(12.80,.38)),1): S['spot_drip_%d'%k]=(O,[(d('Bathtub Dripping'),t,q,dict(hpf=150,fade=.08))],'title: bathtub dripping; one drop')
GD='SSE_Library_WIND|Gusty desert'
S['spot_gust_1']=(O,[(GD,3.4,5.2,dict(hpf=60,nr=0,sh=5,shf=700,fin=1.2,fade=2.2))],'title: gusty desert wind; one swell')
S['spot_gust_2']=(O,[(GD,13.2,5.4,dict(hpf=60,nr=0,sh=5,shf=700,fin=1.2,fade=2.2))],'title: gusty desert wind; one swell')
DB='SSE_Library_DIRT_SAND|Falling rock'
S['spot_rockfall_1']=(O,[(DB,5.82,1.2,dict(fade=.25))],'title: falling rock and dirt debris')
S['spot_rockfall_2']=(O,[('SSE_Library_NATURAL_DISASTER|Rocks falling',12.32,2.8,dict(fade=.6))],'title: rocks falling')
S['spot_rockfall_3']=(O,[(DB,.72,2.75,dict(fade=.4))],'title: falling rock and dirt debris')
for k,(t,q) in enumerate(((1.95,5.4),(58.2,5.6),(19.6,5.2)),1): S['spot_coyote_%d'%k]=(O,[('nps:yell-YELLCoyotes150315',t,q,dict(hpf=250,lpf=6000,fin=.05 if k!=3 else .5,fade=.8))],'page: a coyote group howl echoes in the night')
RS='CU_Robot Servo Motors'; MT='SSE_Library_METAL|'; CR=MT+'Large hard metal crash'; BA=MT+'Metal barrel being hit'; OB=MT+'Metal objects hitting and fall'; SC='Red_Library_Metal|R16-42'; SP='SSE_Library_ELECTRICITY|SPARKS/ELECSprk_Huge'
def sv(t,dur,rate,gain): return (d(RS),t,dur,dict(rate=rate,gain=gain,hpf=120,nr=8,sh=-4,shf=4500,fade=.05))
S['machine_step_1']=(O,[sv(7.10,.22,.55,-9),(CR,.05,.55,dict(rate=.80,delay=.30,low=4,lof=160))],'servo runs, then the weight lands; titles: robot servo motors; large hard metal crash')
S['machine_step_2']=(O,[sv(9.60,.20,.50,-9),(BA,.14,.37,dict(rate=.72,delay=.28,low=3)),(OB,5.00,.16,dict(delay=.29,gain=-5))],'servo, then the weight lands; titles: robot servo motors; metal barrel hit; metal objects')
S['machine_step_3']=(O,[sv(14.2,.22,.60,-9),(BA,23.77,.37,dict(rate=.66,delay=.27,low=3)),(CR,.05,.4,dict(rate=.9,delay=.28,gain=-7))],'servo, then the weight lands; titles: robot servo motors; metal barrel hit; large hard metal crash')
S['machine_hurt_1']=(O,[(OB,2.03,.36,dict(rate=.9)),(SP,.25,.40,dict(delay=.06,gain=-9,fade=.15)),sv(3.93,.12,.6,-6)],'titles: metal objects hitting; huge hissing electric sparks; robot servo motors')
S['machine_hurt_2']=(O,[(OB,1.65,.38,dict(rate=.82)),(SC,10.91,.45,dict(delay=.10,gain=-6,nr=14)),(SP,3.0,.3,dict(delay=.16,gain=-12,fade=.12))],'titles: metal objects hitting; metal scraping and screeching; electric sparks')
S['machine_down']=(O,[(d(RS),17.3,1.5,dict(glide=(.95,.22),hpf=70,nr=8,sh=-3,shf=4500,gain=-6,fade=.4)),(OB,3.21,1.95,dict(rate=.85,delay=1.35)),(CR,.05,.7,dict(rate=.7,delay=1.75,gain=-2,low=4))],'the servo runs down, then the machine falls; titles: robot servo motors; metal objects hitting and fall; large hard metal crash')
S['trap_snap']=(O,[(OB,1.35,.22,dict(sh=3)),('SSE_Library_WOOD|Gallows trap being sprung 2',.56,.3,dict(gain=-6,delay=.004)),(OB,.96,.2,dict(gain=-7,delay=.05))],'titles: metal objects hitting; trap being sprung: a hard metal clap')
def alert():
    r=np.random.default_rng(11); n=int(1.5*SR); t=np.arange(n)/SR; z=np.zeros(n)
    for a,f,L in ((0,392,.34),(.40,523,.34),(.80,392,.55)):
        k=int(a*SR); m=int(L*SR); u=np.arange(m)/SR; f0=f*(1-.02*np.exp(-u*30)); ph=2*np.pi*np.cumsum(f0)/SR; v=sum(np.sin(ph*h+.3*h)/h**1.1 for h in (1,2,3,5,7)); v=np.tanh(1.6*v)*(1+.35*np.sin(2*np.pi*43*u)); e=np.minimum(1,u/.012)*np.minimum(1,(L-u)/.06); z[k:k+m]+=v*e
    b=sum(signal.lfilter(*signal.iirpeak(q,12,fs=SR),z)*g for q,g in ((620,1.),(1180,.8),(2350,.5))); z=.35*z/np.abs(z).max()+b/np.abs(b).max(); z=z+.02*lp(r.standard_normal(n),4000)*np.minimum(1,env(np.abs(z)+1e-6,.02,1/SR*441)[0].max()); z=fadeout(hp(z,180),.15)
    src=dict(title='synthesised (tools/build_rest.py, seed 11)',author='ours',page='tools/build_rest.py',lic='ours (made for this library)',licurl='')
    q=save(z,'machine_alert','oneshot',src,'three horn notes (392, 523, 392 Hz) with 43 Hz roughness, saturated, through three small-speaker resonances; mono, faded, peak set','ours; %s; voiced share %.2f'%(feats(z),voiced(z))); print(q['file'],q['seconds'],q['level'],q['evidence'])
if __name__=='__main__': run(S,sys.argv[1:]); [alert() for a in sys.argv[1:] if 'machine_alert'.startswith(a)]
