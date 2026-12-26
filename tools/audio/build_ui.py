import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cutter import *
D='designers-choice-complete|'; S={}
soft=dict(nr=10,hpf=90,sh=-3,shf=5000)
S['ui_tap_1']=('ui',[(D+'Pencil, Set Down',.08,.2,soft)],'a pencil put down on a desk')
S['ui_tap_2']=('ui',[(D+'Retractable Pen, Set Down',.20,.2,soft)],'a pen put down on a desk')
S['ui_tap_3']=('ui',[(D+'Card, Hit on Other',.05,.16,dict(soft,hpf=120))],'a card laid on another')
S['ui_back']=('ui',[(D+'Card, Swipe from Other Hand 03',.05,.24,soft)],'a card slid away')
S['ui_confirm']=('ui',[(D+'Ink Stamp, Stamping_',2.27,.2,dict(soft,sh=3))],'one ink stamp')
S['ui_deny']=('ui',[(D+'Deck of Cards, Thump',.32,.14,dict(soft,rate=.8)),(D+'Deck of Cards, Thump',.32,.14,dict(soft,rate=.74,delay=.16,gain=-1))],'two dull knocks of a card deck, lowered')
S['ui_open']=('ui',[(D+'Page, Turn 04',.50,.62,soft)],'a book page turned')
S['ui_close']=('ui',[(D+'Page, Turn 03',.50,.18,dict(soft,rate=.92)),(D+'Comic Book, Drop',.01,.16,dict(soft,delay=.12,gain=-1))],'a page folded over and a book let down')
S['ui_quest']=('ui',[(D+'Pencil, Writing',5.80,.95,dict(soft,hpf=250,nr=18)),(D+'Pencil, Set Down',.08,.2,dict(soft,delay=1.0,gain=1))],'a line written in pencil, the pencil put down')
S['ui_lead']=('ui',[(D+'Book, Page, Turn 01',.55,.35,soft),(D+'Pen, Top, Open',0,.1,dict(soft,delay=.36,gain=-2))],'a short page flick and a pen uncapped')
S['ui_level']=('ui',[(D+'Music Box, Single',0,.7,dict(nr=0,hpf=200,sh=-9,shf=3500,gain=-7)),(D+'Finger Cymbals',10.38,2.2,dict(nr=6,hpf=500,sh=-6,shf=6000,rate=.62,delay=.62,fade=.5,tl=-45))],'a small spring wound, then one low soft chime',2.4,1.2)
S['ui_save']=('ui',[(D+'Ink Stamp, Stamping_',9.39,.2,dict(soft,rate=1.1)),(D+'Jewerly',10.87,.12,dict(soft,delay=.22,gain=-5))],'a stamp and a small box latched')
# glass steps: a shoe step, a crunch, and small shards from two glass recordings (all CC0)
st=dict(nr=8,hpf=70)
for i,(cs,r,g1,g2) in enumerate([(1.66,.88,12.23,11.17),(2.89,.95,13.36,8.10),(4.29,1.0,13.55,10.62),(5.58,1.07,14.14,12.49),(6.71,1.15,12.63,5.90)],1):
    S['step_glass_%d'%i]=('step',[(D+'Footsteps On Concrete',cs,.24,dict(st,gain=-3)),(D+'Step On Thing',0,.7,dict(nr=0,hpf=150,rate=r,delay=.01,gain=-2)),
        ('SSE_Library_GLASS|Small & medium',g1,.3,dict(nr=0,hpf=900,delay=.03,gain=-7)),('SSE_Library_GLASS|Small glass',g2,.3,dict(nr=0,hpf=900,delay=.07,gain=-10))],'one step, a crunch and small shards',.62,.2)
if __name__=='__main__': run(S,sys.argv[1:])
