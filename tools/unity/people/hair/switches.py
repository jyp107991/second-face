# The switches in the materials of the people made for the game that tell the shader what is hair (Person.shader), written into their .mat files; the
# editor's build keeps them (RocketboxPeopleBuild.Material sets neither). Run after a head is new: python3 -I switches.py; tests/hair_switches.test.ts fails without.
#  _PaintedHair and _DyeMask, every head: where hair is painted on the scalp (the mask greying.py draws). Without them the scalp is lit as skin, and shows as a
#  smooth black cap with strips lying on it (seen on all 91 in the game's pictures, run 52622175140, 2026-12-29; the library's own heads have had them since 12-26).
#  _Curls, by whose hair it is: the library's one long afro (Male_Adult_04's; V209) is lit as one round mass and broken into curls, not shown as the thirty flat strips
#  it is made of (1); its other hair of loose strips, curly or in locs, is lit as one mass (0.3).
import glob,json,os,re
R=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../..'))+'/'; P=R+'unity/Assets/SecondFace/People/Rocketbox/'; A=R+'unity/Assets/SecondFace/Game/Resources/Ageing/'; AFRO='Male_Adult_04'; LOOSE={'Female_Party_01','Female_Party_02','Male_Adult_02','Male_Adult_06','Sports_Male_03'}; MADE={'own_P4','own_P5','own_P7','own_P23','own_P69','own_P50','own_P21','own_P68'}; LAID={'own_F1','own_F4'}      # (LAID: heads of LOOSE that wear hair laid lock by lock now; lit as one mass it was flat and matte beside own_F7's and own_F8's, run 52872630480)
#      # (MADE: curls made by made/curls.sh: many small tufts, each of which would throw its own shadow on the next)
def put(f,*edits):
    s=o=open(f,encoding='utf-8',newline='').read()
    for pat,new in edits:
        s,n=re.subn(pat,lambda m:m.group(1)+new,s); assert n==1,(f,pat,n)
    if s!=o: open(f+'.tmp','w',encoding='utf-8',newline='').write(s); os.replace(f+'.tmp',f)
    return s!=o
whole={l.split()[0]:l.split()[1] for l in open(R+'tools/unity/people/hair/whole.txt',encoding='utf-8') if l.startswith('own_')}      # (whose whole head somebody who matters wears; the towns' rows name theirs)
n=0; afros=[]; loose=[]
for r in json.load(open(R+'tools/unity/people/data/principals.json',encoding='utf-8'))['principals']:
    i=r['id']; g=re.search(r'^guid: (\w{32})',open(A+i+'.png.meta',encoding='utf-8').read(),re.M).group(1); w=whole.get(i) or r.get('head'); curls='1' if w==AFRO else '0.3' if i in MADE or w in LOOSE and i not in LAID else '0'; d=P+i+'/'
    head=glob.glob(d+'*_head.mat'); assert len(head)==1,(i,head)
    # the hair itself: the head's cards
    hair=glob.glob(d+'*_hair.mat') or glob.glob(d+'*_opacity.mat')
    n+=put(head[0],(r'(- _DyeMask:\r?\n\s+m_Texture: )\{[^}]*\}','{fileID: 2800000, guid: '+g+', type: 3}'),(r'(- _PaintedHair: )[\d.]+','1'),(r'(- _Curls: )[\d.]+',curls))
    for h in hair: n+=put(h,('(- _Curls: )[\\d.]+',curls))
    if curls=='1': afros.append(i)
    if curls=='0.3': loose.append(i)
print(n,'materials written; the afro:',*afros,'; loose strips:',*loose)
