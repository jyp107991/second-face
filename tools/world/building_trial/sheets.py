from PIL import Image,ImageDraw,ImageFont
import os,sys
D=os.environ.get('OUT',os.path.dirname(os.path.abspath(__file__))).rstrip('/')+'/'
f=lambda s,b=1:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if b else ''),s)
def lab(im,t,xy=(16,12),s=26):
    d=ImageDraw.Draw(im,'RGBA'); w=d.textlength(t,font=f(s)); d.rectangle((xy[0]-10,xy[1]-6,xy[0]+w+10,xy[1]+s+8),fill=(15,14,12,205)); d.text(xy,t,font=f(s),fill=(245,240,228)); return im
o=lambda n:Image.open(D+n+'.jpg').convert('RGB')
g=8; W=1500; H=844; h2=(W-g)//2; hh=int(h2*844/1500)
A=Image.new('RGB',(W,2*H+2*hh+3*g+84),(15,14,12)); y=0
A.paste(lab(o('m_street'),'MERIDIAN: worn brick and patched concrete under half-dead towers'),(0,y)); y+=H+g
def two(a,b,y):
    for i,(n,t) in enumerate((a,b)): A.paste(lab(o(n).resize((h2,hh),Image.LANCZOS),t,(12,10),19),(i*(h2+g),y))
two(('m_sky','Meridian: rich heads on old towers, the Spire behind'),('m_civic','Meridian: a hall of the Ledger between the old houses'),y); y+=hh+g
two(('m_play','Meridian as you play it (posts = a person, 1.75 m)'),('h_play','Halcyon as you play it (posts = a person, 1.75 m)'),y); y+=hh+g
A.paste(lab(o('h_street'),'HALCYON: one white stone, one roofline, one distance, everywhere'),(0,y)); y+=H
d=ImageDraw.Draw(A); d.text((16,y+12),"A study, not the game's graphics: plain surfaces from free photo scans, no people, no weather, few street things.",font=f(21),fill=(225,218,204)); d.text((16,y+46),'The Second Face, building study, 2026-12-29',font=f(18,0),fill=(170,162,148)); A.save(D+'buildings_mix.jpg',quality=88)
L=o('line'); d=ImageDraw.Draw(L,'RGBA')
P=[tuple(map(int,a.split(','))) for a in os.environ['PTS'].split()]; N=['shack\n3 m','brick house\n18 m','housing block\n38 m','Tenured terrace\n73 m','old tower\n124 m','Ledger hall\n74 m','Halcyon house\n10 m']
for i,((x,y),n) in enumerate(zip(P,N)):
    yy=795; d.multiline_text((x+[-22,0,0,0,0,0,14][i],yy),n,font=f(14),fill=(245,240,228),anchor='ma',align='center')
lab(L,'Heights side by side (the Spire, about 260 m, would stand twice as high as the tower)',(16,12),22)
L2=o('line2'); d=ImageDraw.Draw(L2,'RGBA')
lab(L2,'Close up: post = a person of 1.75 m',(16,12),24)
def dim(x,y0,y1,t,side=1):
    d.line((x,y0,x,y1),fill=(255,255,255,255),width=3); d.line((x-7,y0,x+7,y0),fill=(255,255,255),width=3); d.line((x-7,y1,x+7,y1),fill=(255,255,255),width=3); w=d.textlength(t,font=f(19)); X=x+12 if side>0 else x-12-w; d.rectangle((X-5,(y0+y1)//2-14,X+w+5,(y0+y1)//2+13),fill=(15,14,12,215)); d.text((X,(y0+y1)//2-12),t,font=f(19),fill=(255,255,255))
M=[tuple(map(int,a.split(','))) for a in os.environ.get('DIM','').split()] or []
for (x,a,b),t,s in zip(M,['door 2.3 m','shop floor 4.2 m','floor 3.3 m'],[-1,1,1]): dim(x,a,b,t,s)
B=Image.new('RGB',(W,2*H+g),(15,14,12)); B.paste(L2,(0,0)); B.paste(L,(0,H+g)); B.save(D+'buildings_scale.jpg',quality=88); print(A.size,B.size)
