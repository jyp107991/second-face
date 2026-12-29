"""sheet4.py <folder> <stem> <arms,> <from> <to> <step> <out> [x0,y0,x1,y1 share]: whole pictures, rows of arms; and the change from one picture to the next"""
import sys,glob
from PIL import Image,ImageDraw
import numpy as np
d,stem,arms,a,b,st,out=sys.argv[1:8]; box=[float(v) for v in (sys.argv[8] if len(sys.argv)>8 else '0,0,1,1').split(',')]
arms=arms.split(','); a,b,st=int(a),int(b),int(st)
R={x:sorted(glob.glob(f'{d}/{stem}_{x}_[0-9]*.jpg')) for x in arms}; im=Image.open(R[arms[0]][0]); w,h=im.size
bx=(int(w*box[0]),int(h*box[1]),int(w*box[2]),int(h*box[3])); W=250; H=int((bx[3]-bx[1])*W/(bx[2]-bx[0])); idx=list(range(a,b,st))
S=Image.new('RGB',(W*len(idx),(H+14)*len(arms))); dr=ImageDraw.Draw(S)
for r,x in enumerate(arms):
    for c,i in enumerate(idx):
        if i<len(R[x]): S.paste(Image.open(R[x][i]).crop(bx).resize((W,H)),(c*W,r*(H+14)+14)); dr.text((c*W+3,r*(H+14)+1),f'{x} {i}',fill='white')
    ims=[np.asarray(Image.open(f).convert('L').crop(bx),float) for f in R[x]]
    print(stem,x,'5 largest changes',sorted(((round(float(np.abs(p-q).mean()),2),k) for k,(p,q) in enumerate(zip(ims,ims[1:]))),reverse=True)[:5])
S.save(out,quality=88); print(S.size,(w,h))
