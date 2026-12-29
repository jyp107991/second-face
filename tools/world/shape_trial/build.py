# the viewer of the building study with the shapes of this one put in
import os
HERE=os.path.dirname(os.path.abspath(__file__))+'/'; OUT=os.environ['OUT'].rstrip('/')+'/'
t=open(HERE+'../building_trial/view.html').read()
def r(a,b,n=1):
    global t
    assert t.count(a)>=1,a[:60]; t=t.replace(a,b) if n==0 else t.replace(a,b,n)
r("ID=Object.fromEntries(names.map((n,i)=>[n,i]));","ID=Object.fromEntries(names.map((n,i)=>[n,i])),n2=await(await fetch('names2.json')).json();n2.forEach((n,i)=>ID[n]=i);")
r("te,sg]=await Promise.all([","te,sg,fa,fn,fm,fe,mk8,spt]=await Promise.all([")
r("tx('sign.png',1)]","tx('sign.png',1),tx('a2.jpg',1),tx('n2.jpg'),tx('m2.jpg'),tx('e2.jpg',1),tx('marks.png',1),tx('spot.png',1)]")
r("return[x+m,y-.125*fv+m,x+.125*fu-m,y-m]}","const g=[x+m,y-.125*fv+m,x+.125*fu-m,y-m];g.f=k[0]=='f'&&k[1]=='_';return g}")
r("function quad(b,P,uv,col,bot=1){","function quad(b,P,uv,col,bot=1,NN){if(uv.f&&b.f)b=b.f;")
r("b.n.push(n.x,n.y,n.z);b.u","{const w=NN?NN[i]:n;b.n.push(w.x,w.y,w.z)}b.u")
r("U=[f[0],U[1],f[2],U[3]];","{const z=U;U=[f[0],z[1],f[2],z[3]];U.f=z.f}")
r("k=='o'?O.o:k=='sign'?O.sign:t[k]","k=='o'?t:k=='f'?O.f:k=='sign'?O.sign:k=='mark'?O.mark:k=='sp'?O.sp:t[k]")
new=open(HERE+'shapes.js').read()
i=t.index("const cv=document.getElementById('c')"); t=t[:i]+new+"\n</script>\n"
open(OUT+'view.html','w').write(t)
