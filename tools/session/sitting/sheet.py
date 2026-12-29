import sys
from PIL import Image, ImageDraw
out,w,cols=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); fs=sys.argv[4:]
tiles=[]
for i,f in enumerate(fs):
    im=Image.open(f).convert('RGB'); im=im.resize((w,int(im.height*w/im.width)),Image.LANCZOS); ImageDraw.Draw(im).text((4,2),str(i),fill=(255,60,60)); tiles.append(im)
h=max(t.height for t in tiles); rows=(len(tiles)+cols-1)//cols
S=Image.new('RGB',(w*cols,h*rows))
for i,t in enumerate(tiles): S.paste(t,((i%cols)*w,(i//cols)*h))
S.save(out,quality=88)
for i,f in enumerate(fs): print(i,f.split('/')[-1][:60])
