"""The files the game ships, from the working arrays: ship/<sex>.png (448 x 400, the layout's face at its own scale, x 288-736 y 180-580
of 1024: R the log light and dark over 0.5, G and B the normal's two slopes over 0.5, A nothing) and ship/<head>.png (256: R the head's
hair, G the cards'), with the colour the lines take (per channel, by regression) printed for the shader. With heads after the share: their
maps alone, the shared ones left as they are."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
X0,Y0,W,H=288,180,448,400
if __name__=='__main__':
    os.makedirs(A+'ship',exist_ok=True); share=float(sys.argv[1]) if len(sys.argv)>1 else 0.
    some=sys.argv[2:]
    for sex in '' if some else 'mf':
        z=np.load(A+f'work/final_{sex}.npz'); c,s=z['c'].astype(np.float32),z['s'].astype(np.float32)
        if sex=='f' and share: q=np.load(A+'work/lines_f.npz'); c=.65*c+share*q['c'].astype(np.float32); s=.8*s+share*q['s'].astype(np.float32)
        l=c.mean(-1); print(sex,'colour of the lines per unit',[(round(float((c[...,k]*l).sum()/(l*l).sum()),3)) for k in range(3)],'range',float(np.abs(l).max()),float(np.abs(s).max()))
        up=lambda a:np.asarray(Image.fromarray(a).resize((1024,1024),Image.BILINEAR))
        im=np.stack([l,up(s[...,0]),up(s[...,1])],-1)[Y0:Y0+H,X0:X0+W]; Image.fromarray((np.clip(im+128/255,0,1)*255+.5).astype(np.uint8)).save(A+f'ship/{sex}.png')
    for n in some or EVERY:
        a=Image.open(A+f'work/hair_{n}.png').resize((256,256),Image.BOX); a.save(A+f'ship/{n}.png',optimize=True)
    print(sum(os.path.getsize(f) for f in glob.glob(A+'ship/*.png'))//1024,'KB of png')
