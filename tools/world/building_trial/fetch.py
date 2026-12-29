# fetches the CC0 surfaces of the study from polyhaven.com (1k pictures)
import json,os,urllib.request,concurrent.futures as cf
O=os.environ['OUT'].rstrip('/')+'/ph/'; os.makedirs(O,exist_ok=True)
def get(u): return urllib.request.urlopen(urllib.request.Request(u,headers={'User-Agent':'asset-fetch/1.0'}),timeout=40).read()
def one(a):
    k,i=a
    try:
        f=json.loads(get('https://api.polyhaven.com/files/'+i)); n=0
        for m,s in (('Diffuse','d'),('nor_gl','n')):
            if m in f: b=get(f[m]['1k']['jpg']['url']); open(O+k+'_'+s+'.jpg','wb').write(b); n+=len(b)
        return k,n//1000
    except Exception as e: return k,repr(e)[:90]
L={'concrete':'concrete_wall_006','paint':'painted_concrete','brick':'brick_wall_02','tin':'corrugated_iron_02','rust':'rusty_metal_02','plaster':'clay_plaster','asphalt':'asphalt_02','floor':'concrete_floor_worn_001','planks':'weathered_planks','dirt':'dirt_aerial_02','grass':'aerial_grass_rock','rubble':'concrete_debris','metal':'metal_plate'}
with cf.ThreadPoolExecutor(6) as p:
    for r in p.map(one,L.items()): print(*r)
