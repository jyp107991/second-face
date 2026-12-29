"""setin.py <own_id>...: what regrow.sh made (g_<own_id>/) into the game's folder of that person"""
import sys,os,glob
S=os.environ['SF_WORK']; H=S+'/n4/tools/unity/people/hair'; sys.path.insert(0,os.path.dirname(H)); import rb_thigh_ride
from PIL import Image
def put(b,p):
    open(p+'.tmp','wb').write(b); os.replace(p+'.tmp',p)
def image(src,dst,size):
    im=Image.open(src).convert('RGBA' if dst.endswith('.png') else 'RGB')
    if max(im.size)>size: im=Image.merge(im.mode,[c.resize((size,size),Image.LANCZOS) for c in im.split()])
    im.save(dst+'.tmp','PNG' if dst.endswith('.png') else 'JPEG',**(dict(optimize=True) if dst.endswith('.png') else dict(quality=92))); os.replace(dst+'.tmp',dst)
for i in sys.argv[1:]:
    g=f'{S}/pf/bh/g_{i}'; d=f'{S}/n4/unity/Assets/SecondFace/People/Rocketbox/{i}'; h=os.path.basename(glob.glob(d+'/*_head_color.jpg')[0])[:-10]; raw=open(g+'/p.fbx','rb').read(); assert len(raw)>300000
    r=rb_thigh_ride.ride_bytes(raw,open(f'{d}/{i}.fbx.meta',encoding='utf-8',newline='').read(),edit_meta=False); put(r.fbx if r.fbx is not None else raw,f'{d}/{i}.fbx')
    image(g+'/head_color.jpg',f'{d}/{h}_color.jpg',1024); os.path.exists(g+'/head_normal.jpg') and image(g+'/head_normal.jpg',f'{d}/{h}_normal.jpg',512); image(g+'/hair_color.png',f'{d}/{h[:-5]}_hair_color.png',1024); print(i,'ridden' if r.fbx is not None else 'as it is',os.path.getsize(f'{d}/{h[:-5]}_hair_color.png')//1000,end='; ')
