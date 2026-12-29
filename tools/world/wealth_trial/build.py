# the shape study's viewer, with its shapes taken out and the kinds and streets of this study put in
import os,subprocess,sys
HERE=os.path.dirname(os.path.abspath(__file__))+'/'; OUT=os.environ['OUT'].rstrip('/')+'/'
subprocess.run([sys.executable,HERE+'../shape_trial/build.py'],check=True)
t=open(OUT+'view.html').read(); n=open(HERE+'../shape_trial/shapes.js').read(); i=t.index(n[:200]); head=t[:i]
a=n.index('const X={'); b=n.index('const P3='); c=n.index('// ---------- scenes ----------'); d=n.index('// ---------- picture ----------')
hi=n[n.index('function hills'):n.index('Z.canal=')]
helpers=n[:a]+'const X={};\n'+n[b:c]+hi
helpers=helpers.replace("cuv('f_pv'","cuv('f_pvg'").replace("(O,F,P,y,k='f_deck'","(O,F,P,y,k='f_cnc'")
pic=n[d:].replace('const k of Object.keys(X)','const k of Object.keys(X2)').replace('X[k](O,fr(0,0,0),{})','if(typeof X2[k]!="function"||k=="yard"||k=="fence")continue;X2[k](O,fr(0,0,0),{})')
def r(a,b):
    global pic
    assert pic.count(a)==1,(pic.count(a),a[:60]); pic=pic.replace(a,b)
r("window.shot=o=>{trees.length=0;","const flo=await tx('flora.png',1);flo.colorSpace=T.SRGBColorSpace;const floM=new T.MeshStandardMaterial({map:flo,alphaTest:.5,side:T.DoubleSide,vertexColors:true,roughness:1});\nwindow.shot=o=>{BB.length=0;trees.length=0;")
r("for(const[x,z]of M)FIG","if(BB.length){const b=mk();BB.forEach(([x,y,z,h,k,w],i)=>{const u=(k%4)/4,v=k<4?.5:0,g=.95+((i*37)%10)/28;for(let e=0;e<3;e++){const a=e*1.047+i*.7,c=cos(a)*w*.5,s=sin(a)*w*.5;quad(b,[V(x-c,y,z-s),V(x+c,y,z+s),V(x+c,y+h,z+s),V(x-c,y+h,z-s)],[u+.002,v+.004,u+.248,v+.496],[g,g,g*.94])}});for(let i=0;i<b.n.length;i+=3){b.n[i]=0;b.n[i+1]=1;b.n[i+2]=0}floM.onBeforeCompile=s=>{s.fragmentShader=s.fragmentShader.replace('#include <normal_fragment_begin>','vec3 normal=normalize(vNormal);vec3 nonPerturbedNormal=normal;')};{const Q=bake(b,floM);Q.receiveShadow=false;all.add(Q)}}\nfor(const[x,z]of M)FIG")
r("k.startsWith('bfloor')?'floor':k=='path'?'dirt':k","k=='lanes'?'dirt':k")
r("SC[o.scene]","Y0[o.scene]")
r("env:.80,em:.30,ex:1.0","env:1.10,em:.75,ex:1.12")
r("sun:0xffe9c4,si:3.5","sun:0xffe2b8,si:3.3")
r("fog:0x9cc3e0","fog:0xd2d3cd")
open(OUT+'view.html','w').write(head+helpers+open(HERE+'kinds.js').read()+open(HERE+'scenes.js').read()+pic+"\n</script>\n")
