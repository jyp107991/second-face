import sys
from PIL import Image, ImageDraw
out,cols,x0,y0,x1,y1,sc=sys.argv[1],int(sys.argv[2]),*[float(v) for v in sys.argv[3:8]]
fs=sys.argv[8:]; T=[]
for i,f in enumerate(fs):
    im=Image.open(f).convert('RGB'); W,H=im.size; im=im.crop((int(x0*W),int(y0*H),int(x1*W),int(y1*H))); im=im.resize((int(im.width*sc),int(im.height*sc)),Image.LANCZOS); ImageDraw.Draw(im).text((4,2),str(i),fill=(255,60,60)); T.append(im)
w,h=T[0].size; S=Image.new('RGB',(w*cols,h*((len(T)+cols-1)//cols)))
for i,t in enumerate(T): S.paste(t,((i%cols)*w,(i//cols)*h))
S.save(out,quality=88); print(S.size)
