# own19.py <old zip> <new zip> <out.jpg> : the owner's marked sheet: scarves and collars, front and behind, before and now; new faces of townspeople
import zipfile,cv2,sys,numpy as np
from PIL import Image,ImageDraw,ImageFont
S='/tmp/claude-0/s/249632833858/scratchpad/r1/'; o,n=[zipfile.ZipFile(S+f) for f in sys.argv[1:3]]
older=[zipfile.ZipFile(S+f) for f in ('made15.zip','made14.zip','made13.zip')]
def g(z,i):
    for q in ([z] if z is n else [z]+older):
        m=[x for x in q.namelist() if x.split('/')[-1]=='own_own_%s.jpg'%i]
        if m: z=q; m=m[0]; break
    return cv2.cvtColor(cv2.imdecode(np.frombuffer(z.read(m),'u1'),1),cv2.COLOR_BGR2RGB)
F='/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'; f=lambda s,b='-Bold':ImageFont.truetype(F%b,s); W=1500; im=Image.new('RGB',(W,2400),(32,30,28)); d=ImageDraw.Draw(im)
d.text((24,14),'In the game, before (left) and now (right)',font=f(30),fill='white'); d.text((24,54),'Motion gate RED: 104 of 71,961 fail. Work in progress, not finished.',font=f(22),fill=(255,120,100)); y=94
def pair(x,y,w,h,i,name,box):
    for k,z in enumerate((o,n)):
        a=Image.fromarray(g(z,i)[box[1]:box[3],box[0]:box[2]]).resize((w,h),Image.LANCZOS); im.paste(a,(x+k*(w+4),y))
    if name: d.rectangle((x,y,x+14+d.textlength(name,font=f(20)),y+28),fill=(32,30,28)); d.text((x+6,y+3),name,font=f(20),fill='white')
front=(44,186,470,477); back=(490,650,920,943)
for k,(i,nm) in enumerate((('N3','Ash'),('N7','Emmett'),('N13','Dario'),('F2','Iskra'),('F14','Matters in the story'),('F15','Matters in the story'))): pair(24+(k%2)*734,y+(k//2)*250,356,243,i,nm,front)
y+=3*250+8
for k,(i,nm) in enumerate((('N7','Emmett, from behind'),('P42','A townsman, from behind'))): pair(24+k*734,y,356,243,i,nm,back)
y+=258; d.text((24,y),"Townspeople with new faces (each looked like somebody else in the game)",font=f(24),fill='white'); y+=38
for k,i in enumerate(('P17','P39','P56','P29')): pair(24+(k%2)*734,y+(k//2)*388,356,380,i,'',(30,10,470,480))
y+=2*388+10; im=im.crop((0,0,W,y)); im.save(S+sys.argv[3],quality=90); print(im.size)
