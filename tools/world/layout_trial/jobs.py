import os
import json
D=os.environ['OUT'].rstrip('/')+'/'
LT=dict(
 market=dict(sun='#ffb27a',si=2.1,sky='#8fa3c8',gr='#6b5a58',hi=1.25,bg='#a9a3b0',dir=[-.8,.62,.35],ex=1.1),
 rich=dict(sun='#fff4e0',si=2.7,sky='#dcebf5',gr='#a9b08c',hi=1.25,bg='#dfe8ea',dir=[-.5,1,.5],ex=.82),
 shale=dict(sun='#ffdca6',si=3.3,sky='#d8d6c4',gr='#b08a5c',hi=1.15,bg='#e0cfae',dir=[-.75,.75,.3],ex=.95),
 wild=dict(sun='#fff0cc',si=2.7,sky='#c9dfe6',gr='#7f8a5c',hi=1.3,bg='#c3d2d0',dir=[-.6,.7,-.35],ex=.95))
pl=lambda n:dict(name=n,out='p_'+n,plan=1,pitch=62,w=960,h=680)
g=lambda p,n,o,at,yaw,**k:dict(name=f'{p}_{n}',out=f'g_{p}_{o}',at=at,yaw=yaw,w=1280,h=576,light=LT[p],**k)
ln=lambda x,z,h=4,i=45:[x,z,h,'#ffb060',i,13]
json.dump([pl('market_new'),pl('market_now'),g('market','new','a',[73,54],15,lamps=[ln(66,52),ln(84,56),ln(74,44)],f0=6,f1=80),g('market','new','b',[41,20],-25,lamps=[ln(40,16),ln(44,26)],f0=6,f1=80),g('market','new','low',[72,54],35,pitch=22,dist=24,nocut=0,lamps=[ln(66,52),ln(84,56)],f0=4,f1=110),g('market','now','x',[50,60],15),g('market','now','y',[72,52],15)],open(D+'j1.json','w'))
json.dump([pl('rich_new'),pl('rich_now'),g('rich','new','a',[75,60],0),g('rich','new','b',[27,66],-35),g('rich','new','low',[75,84],0,pitch=20,dist=26,f0=20,f1=200),g('rich','now','x',[60,50],15),g('rich','now','y',[75,76],15)],open(D+'j2.json','w'))
json.dump([pl('shale_new'),pl('shale_now'),g('shale','new','a',[64,50],25,f0=8,f1=90),g('shale','new','b',[93,60],-30,f0=8,f1=90),g('shale','new','low',[66,46],60,pitch=20,dist=24,f0=6,f1=110),g('shale','now','x',[50,42],15),g('shale','now','y',[60,60],15)],open(D+'j3.json','w'))
json.dump([pl('wild_new'),pl('wild_now'),g('wild','new','a',[46,53],25),g('wild','new','b',[94,71],-20),g('wild','new','low',[60,48],-60,pitch=18,dist=26,f0=10,f1=130)],open(D+'j4.json','w'))
