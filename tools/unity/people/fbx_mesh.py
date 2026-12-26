"""The bases' FBX files read without Blender: vertices, triangles, texture coordinates and materials of each mesh (binary FBX 7.x)."""
import struct,zlib,numpy as np
def read(path):
    b=open(path,'rb').read(); assert b[:18]==b'Kaydara FBX Binary'; ver=struct.unpack_from('<I',b,23)[0]; big=ver>=7500
    def node(o):
        if big: end,n,pl=struct.unpack_from('<QQQ',b,o); o+=24
        else: end,n,pl=struct.unpack_from('<III',b,o); o+=12
        ln=b[o]; name=b[o+1:o+1+ln].decode('latin1'); o+=1+ln
        if end==0: return None,o
        props=[]
        for _ in range(n):
            t=chr(b[o]); o+=1
            if t in 'YCIFDL':
                f={'Y':'h','C':'?','I':'i','F':'f','D':'d','L':'q'}[t]; props.append(struct.unpack_from('<'+f,b,o)[0]); o+=struct.calcsize('<'+f)
            elif t in 'SR':
                l=struct.unpack_from('<I',b,o)[0]; props.append(b[o+4:o+4+l]); o+=4+l
            else:
                l,e,c=struct.unpack_from('<III',b,o); o+=12; raw=b[o:o+c]; o+=c
                if e: raw=zlib.decompress(raw)
                props.append(np.frombuffer(raw,dtype={'f':'<f4','d':'<f8','l':'<i8','i':'<i4','b':'?'}[t],count=l))
        kids=[]
        while o<end:
            k,o=node(o)
            if k is None: break
            kids.append(k)
        return (name,props,kids),end
    o=27; top=[]
    while o<len(b):
        k,o=node(o)
        if k is None: break
        top.append(k)
    return top
def find(kids,name): return [k for k in kids if k[0]==name]
def meshes(path):
    top=read(path); obj=find(top,'Objects')[0]; con=find(top,'Connections')[0]; out=[]
    names={k[1][0]:(k[0],k[1][1].split(b'\0')[0].decode('latin1')) for k in obj[2] if k[1] and isinstance(k[1][0],int)}
    par={}
    for c in con[2]: par.setdefault(c[1][1],[]).append(c[1][2])
    for g in find(obj[2],'Geometry'):
        v=find(g[2],'Vertices'); 
        if not v or not find(g[2],'PolygonVertexIndex'): continue
        V=v[0][1][0].reshape(-1,3); I=find(g[2],'PolygonVertexIndex')[0][1][0]; uv=find(g[2],'LayerElementUV')[0][2]
        U=find(uv,'UV')[0][1][0].reshape(-1,2); ui=find(uv,'UVIndex'); ui=ui[0][1][0] if ui else np.arange(len(I))
        mt=find(g[2],'LayerElementMaterial'); mats=find(mt[0][2],'Materials')[0][1][0] if mt else np.zeros(1,int)
        tri=[];tuv=[];tm=[];st=0;p=0
        for e in range(len(I)):
            if I[e]<0:
                idx=list(range(st,e+1)); vi=[I[k] if I[k]>=0 else ~I[k] for k in idx]
                for k in range(1,len(idx)-1): tri.append((vi[0],vi[k],vi[k+1])); tuv.append((ui[idx[0]],ui[idx[k]],ui[idx[k+1]])); tm.append(mats[p] if len(mats)>1 else mats[0])
                st=e+1; p+=1
        model=[names.get(x) for x in par.get(g[1][0],[])]
        mm=[names[c[1][1]][1] for c in con[2] if any(c[1][2]==x for x in par.get(g[1][0],[])) and names.get(c[1][1],('',))[0]=='Material']
        out.append(dict(V=V,T=np.array(tri),UV=U,TUV=np.array(tuv),M=np.array(tm),model=model,mats=mm))
    return out
if __name__=='__main__':
    import sys
    for m in meshes(sys.argv[1]): print(m['model'],m['mats'],m['V'].shape,m['T'].shape,m['UV'].shape,np.unique(m['M']),m['V'].min(0).round(1),m['V'].max(0).round(1))
