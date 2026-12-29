"""Draws the world as its data has it: land by region with its relief, rivers, railway, roads, places and ruins (hidden ones left out).
Use: python3 draw_map.py <folder with control.bin, places.json and roads.json> <picture to write>"""
import json,math,os,struct,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
W,O=sys.argv[1:3]; J=lambda n:json.load(open(os.path.join(W,n),encoding='utf8'))
b=open(os.path.join(W,'control.bin'),'rb').read(); _,_,w,h,t=struct.unpack('<4siiii',b[:20]); a=np.frombuffer(b[20:],dtype='<u2').reshape(h,w,4).astype(float)
H=a[...,0]/65535*600-50; B=np.clip(np.round(a[...,2]/4096).astype(int),0,7); A=a[...,3]/65535
C=np.array([[205,178,120],[228,210,160],[180,170,95],[110,150,140],[140,135,150],[235,240,245],[78,68,66],[70,110,60]],float)
N=['The Sallow','Glass Flats','Rail Corridor','Drowned Shore','Meridian','The Teeth','Ashlands','Northern Wet']
gy,gx=np.gradient(H,t); im=C[B]*np.clip(1+(gx-gy)*2.2,.6,1.3)[...,None]; im[(H<0)|(A>.5)]=[70,105,140]
im=Image.fromarray(np.clip(im,0,255).astype('uint8')[::-1]).resize((w*4,h*4),Image.BICUBIC); d=ImageDraw.Draw(im); k=4/t; X=lambda p:(p[0]*k,(h*t-p[1])*k)
P=J('places.json')['places']; P=[p for p in (P.values() if isinstance(P,dict) else P) if not p['hidden']]; R=J('roads.json')
seen=lambda q:min(max(0,math.dist(q,p['centre'])-max(p['size'])/2) for p in P)<400
for r in R['rivers']: d.line([X(p) for p in r['points']],fill=(45,85,150),width=6)
for r in R['roads']:
    if seen(r['points'][0]) and seen(r['points'][-1]): d.line([X(p) for p in r['points']],fill=(120,60,40),width=2)
for r in R['rails']: d.line([X(p) for p in r['points']],fill=(20,20,20),width=4)
for p in P:
    x,y=X(p['centre']); s=4 if p['kind']=='ruin' else 8; d.ellipse([x-s,y-s,x+s,y+s],fill=(50,50,50) if p['kind']=='ruin' else (200,40,40),outline='white')
try: F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',26)
except OSError: F=ImageFont.load_default()
at={0:(960,900),1:(560,850),2:(900,385),3:(140,900),4:(130,740),5:(1300,560),6:(1240,930),7:(760,90)}
for i,n in enumerate(N): d.text(at[i],n,font=F,fill='white',stroke_width=3,stroke_fill='black')
im.convert('RGB').save(O,quality=88)
