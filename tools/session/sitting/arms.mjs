// each clip at 15 fps: hips' height, trunk's lean, and per arm: the elbow out from the shoulder's own side (cm), its height under the shoulder (cm), behind the shoulder (cm, level), the wrist along the thigh
const L=await import('/tmp/claude-0/s/249632833858/scratchpad/sit9/lib.mjs'); const T=L.T;
for (const c of process.argv.slice(2)) {
  const r=L.rec(c); const out=[]; const k=v=>v.clone();
  for (let t=0;t<=r.dur+1e-3;t+=1/15) { r.at(t); const p=n=>k(r.p(n));
    const hl=p('lthigh'),hr=p('rthigh'),side=hr.clone().sub(hl); side.y=0; side.normalize(); const up=new T.Vector3(0,1,0); const fwd=new T.Vector3().crossVectors(up,side).normalize();
    const pel=p('pelvis'), neck=p('neck'); const d=neck.clone().sub(pel); const lean=Math.atan2(d.dot(fwd),d.y)*57.3;
    const arm=(s,sg)=>{const sh=p(s+'upperarm'),el=p(s+'forearm'),w=p(s+'hand'),hip=p(s+'thigh'),kn=p(s+'calf'); const e=el.clone().sub(sh); const th=kn.clone().sub(hip); const along=w.clone().sub(hip).dot(th)/th.lengthSq(); const foot=hip.clone().addScaledVector(th,along); return [e.dot(side)*sg,-e.y,-e.dot(fwd),along,w.distanceTo(foot)];};
    out.push([t,pel.y,lean,...arm('l',-1),...arm('r',1)]); }
  console.log(c,'dur',r.dur.toFixed(2)); if (process.env.ROWS) for (const o of out.filter((_,i)=>i%2==0)) console.log(o.map((v,i)=>v.toFixed(i==0||i==6||i==11?2:0)).join('\t'));
  else { const ys=out.map(o=>o[1]), lo=Math.min(...ys), hi=Math.max(...ys); const mv=out.filter(o=>o[1]>lo+0.06*(hi-lo)&&o[1]<hi-0.06*(hi-lo)); const m=(i,f)=>f(...mv.map(o=>o[i])).toFixed(0);
    console.log('  on the way: lean most',m(2,Math.max),'| elbow out L',m(3,Math.max),'R',m(8,Math.max),'| least under shoulder L',m(4,Math.min),'R',m(9,Math.min),'| behind L',m(5,Math.max),'R',m(10,Math.max)); }
}
