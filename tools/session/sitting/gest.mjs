const L=await import('/tmp/claude-0/s/249632833858/scratchpad/sit9/lib.mjs'); const T=L.T;
for (const c of process.argv.slice(2)) { const r=L.rec(c); const rows=[]; 
  for (let t=0;t<=r.dur+1e-3;t+=0.4) { r.at(t); const p=n=>r.p(n).clone(); const hl=p('lthigh'),hr=p('rthigh'),side=hr.clone().sub(hl); side.y=0; side.normalize(); const fwd=new T.Vector3().crossVectors(new T.Vector3(0,1,0),side).normalize(); const pel=p('pelvis'); const d=p('neck').sub(pel);
    const h=(s,g)=>{const w=p(s+'hand').sub(pel),e=p(s+'forearm').sub(p(s+'upperarm')); return `${(w.dot(side)*g).toFixed(0)}/${w.y.toFixed(0)}/${w.dot(fwd).toFixed(0)}`;}; rows.push(`${t.toFixed(1)}: ${(Math.atan2(d.dot(fwd),d.y)*57.3).toFixed(0)}  ${h('l',-1)}  ${h('r',1)}`); }
  console.log(c,r.dur.toFixed(2)); console.log(rows.join(' | ')); }
