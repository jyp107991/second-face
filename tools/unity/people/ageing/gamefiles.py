"""The game's copies: Resources/Ageing/*.png with their import settings (linear, no mips, ASTC on Android), and Core/Npc/AgeingData.cs."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *; from pack import X0,Y0,W,H; import json,hashlib,shutil,re
from bake import TINT
T=GAME; O=T+'Game/Resources/Ageing/'
base=open(R+'Business_Female_01/'+[f for f in os.listdir(R+'Business_Female_01') if f.endswith('_dye.png.meta')][0]).read()
def meta(name,fmt):
    s=re.sub(r'guid: \w+','guid: '+hashlib.md5(('second-face ageing '+name).encode()).hexdigest(),base,count=1)
    for a,b in (('enableMipMap: 1','enableMipMap: 0'),('streamingMipmaps: 1','streamingMipmaps: 0'),('nPOTScale: 1','nPOTScale: 0'),('wrapU: 0','wrapU: 1'),('wrapV: 0','wrapV: 1'),('textureFormat: 50','textureFormat: %d'%fmt)):
        assert a in s,a; s=s.replace(a,b)
    # exact in the editor and on a desktop (the bake is only as good as its maps): uncompressed there
    s=s.replace('textureFormat: -1\n    textureCompression: 1','textureFormat: -1\n    textureCompression: 0'); return s
def put(src,name,fmt): shutil.copyfile(A+'ship/'+src,O+name); open(O+name+'.meta','w').write(meta(name,fmt))
put('m.png','lines_m.png',48); put('f.png','lines_f.png',48)
for n in EVERY: put(n+'.png',n+'.png',50)
g=lambda k:hashlib.md5(('second-face ageing '+k).encode()).hexdigest()
open(O[:-1]+'.meta','w').write(f'fileFormatVersion: 2\nguid: {g("folder")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
open(T+'Game/Resources/AgedFace.shader.meta','w').write(f'fileFormatVersion: 2\nguid: {g("shader")}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
L=json.load(open(A+'work/hairlum.json')); v=lambda x:f'{x:.4f}f'
Y=json.load(open(A+'work/years.json')); LOW={'decr','down','in','backward'}
cut=lambda k:(k.rsplit('-',1)[0],-1 if k.rsplit('-',1)[1] in LOW else 1); mv=sorted({cut(k)[0] for r in Y.values() for k in r if k!='aged'})
sgn=lambda r:{cut(k)[0]:cut(k)[1]*v for k,v in r.items() if k!='aged'}; fl=lambda x:('%.2f'%x).rstrip('0').rstrip('.')+'f' if abs(x)>=.005 else '0f'
moves=', '.join(f'"{k}"' for k in mv); years='\n'.join(f'            ["{n}"] = new[] {{ '+', '.join([fl(Y[n].get('aged',0))]+[fl(sgn(Y[n]).get(k,0)) for k in mv])+' },' for n in sorted(EVERY))
rows='\n'.join(f'            ["{n}"] = ({v(L[n])}, {v(L.get(n+":cards",L[n]))}),' for n in sorted(EVERY))
open(T+'Core/Npc/AgeingData.cs','w').write(f'''using System.Collections.Generic;

namespace SecondFace.Core.Npc
{{
    /// <summary>What <see cref="Ageing"/>'s maps need beside them, made with them by tools/unity/people/ageing: where the
    /// lines lie in the heads' shared layout, the colour they take, and each head's own hair's middle luminance (linear), on the head's
    /// texture and on its cut-out cards, which the greying keeps the strands' light and dark about.</summary>
    public static class AgeingData
    {{
        /// <summary>The lines' corner and size in the layout (v upwards).</summary>
        public static readonly (float X, float Y, float W, float H) Frame = ({X0}f / 1024f, {1024-Y0-H}f / 1024f, {W}f / 1024f, {H}f / 1024f);

        public static (float R, float G, float B) Tint(bool male) => male ? ({TINT['m'][0]}f, {TINT['m'][1]}f, {TINT['m'][2]}f) : ({TINT['f'][0]}f, {TINT['f'][1]}f, {TINT['f'][2]}f);

        public static (float Head, float Cards) HairOf(string head) => head != null && Hair.TryGetValue(head, out var h) ? h : (0.02f, 0.02f);

        /// <summary>The heads that have a map of their hair: every one in the library (<see cref="RbPeople.All"/>).</summary>
        public static readonly IReadOnlyDictionary<string, (float Head, float Cards)> Hair = new Dictionary<string, (float, float)>
        {{
{rows}
        }};

        /// <summary>The sliders the years move, in the order of <see cref="Years"/> after its first.</summary>
        public static readonly string[] Moves = {{ {moves} }};

        /// <summary>By head, what the whole of the years does to its shape: the share of the shape <c>aged</c>, then each slider of
        /// <see cref="Moves"/> (signed). Solved on the head's own mesh so that no measured feature of the old face lies more than a
        /// millimetre outside the library's own spread for the sex (the ends the sculptor's sliders stop at). Noughts for a head whose
        /// export carries no shapes (<see cref="RbPerson.Face"/> false): the years are its lines and its hair alone.</summary>
        public static readonly IReadOnlyDictionary<string, float[]> Years = new Dictionary<string, float[]>
        {{
{years}
        }};
    }}
}}
''')
print(len(os.listdir(O)),'files', sum(os.path.getsize(O+f) for f in os.listdir(O))//1024,'KB')
