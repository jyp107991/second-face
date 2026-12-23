"""A person's own face, years on: the maps and tables the game bakes it from (Game/Resources/Ageing, Core/Npc/AgeingData.cs).

Everything comes from Rocketbox's own textures and shapes. In order, each with `python3 -B -I <file>` (numpy, scipy, Pillow, a C compiler;
the first through Blender), the working files under $SF_AGEING_WORK (default: ageing_work beside the repository):
  extract.py     every person's head out of the FBX, with the shapes the years use   blender -b --python extract.py -- <People/Rocketbox> <work>/heads
  detail.py      what an older face has in its skin that the young of its sex have not
  final.py       the two shared maps, one for each sex, kept to bare skin
  hairmask.py    where each head's own hair, brows and beard are
  pack.py .7     the maps as the game ships them (the women's take .7 of the older man's folds: the library has one woman past fifty, and she is smooth)
  effect.py      what each shape does to the measured features
  keep.py        each head's change of shape, held inside the library's own spread
  gamefiles.py   the game's copies and Core/Npc/AgeingData.cs
and to look and measure: all.py (every head as shipped, nineteen and forty-one years on, beside a real older one), feat.py, ident.py, print.py.
heads.txt lists the heads the player can choose, heads_townspeople.txt the library's others, whom only townspeople wear (AgeingTests.cs
fails when a head has no map). What the heads share is made from heads.txt alone (effect.py: the shapes' effects; detail.py: the young's mean
of the library), so a head added to the second list changes no other's map or row: hairmask.py and keep.py take the heads to do after their
name, and pack.py after its share, and leave the others' files and rows as they are."""
import numpy as np, glob, os, sys
from PIL import Image
HERE=os.path.dirname(os.path.abspath(__file__))+'/'; TOOLS=os.environ.get('SF_PEOPLE_TOOLS',os.path.dirname(HERE[:-1]))+'/'; REPO=os.path.abspath(HERE+'../../../..')+'/'
if TOOLS not in sys.path: sys.path.insert(1,TOOLS)
GAME=REPO+'unity/Assets/SecondFace/'
R=os.environ.get('SF_ROCKETBOX',GAME+'People/Rocketbox')+'/'
A=os.environ.get('SF_AGEING_WORK',REPO+'../ageing_work')+'/'
for d in ('heads','work','out','ship'): os.makedirs(A+d,exist_ok=True)
SELECT=open(HERE+'heads.txt').read().split()
TOWN=open(HERE+'heads_townspeople.txt').read().split(); EVERY=SELECT+TOWN
import re
P={}
for m in re.finditer(r'new RbPerson \{ Id = "([^"]+)", Male = (true|false), Age = (\d+), People = "([^"]+)", Style = "([^"]+)"',open(GAME+'Core/Npc/RbPeopleData.cs').read()):
    P[m[1]]=dict(male=m[2]=='true',age=int(m[3]),people=m[4],style=m[5])
def file(n,kind):
    q=[p for p in glob.glob(R+n+'/*_'+kind+'.*') if not p.endswith('.meta')]
    return q[0] if q else None
def tex(n,kind='head_color'): return np.asarray(Image.open(file(n,kind)).convert('RGB'),np.float32)/255
def lin(c): return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def srgb(c): c=np.clip(c,0,1); return np.where(c<=.0031308,12.92*c,1.055*c**(1/2.4)-.055)
def lum(c): return c@np.array([.2126,.7152,.0722],np.float32)
def lab(c):
    l=lin(c); M=np.array([[.4124,.3576,.1805],[.2126,.7152,.0722],[.0193,.1192,.9505]])/np.array([[.9505],[1],[1.089]])
    t=l@M.T; f=np.where(t>.008856,np.cbrt(t),7.787*t+16/116)
    return np.stack([116*f[...,1]-16,500*(f[...,0]-f[...,1]),200*(f[...,1]-f[...,2])],-1).astype(np.float32)
