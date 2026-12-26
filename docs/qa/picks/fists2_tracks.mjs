// fists2_tracks.mjs <motion dir> <out.json> <name regex> (from the repository's root): each clip's ankles, toes and hips in the world at 60 a second, its foot bones' turns too
import { readFileSync, readdirSync, writeFileSync } from 'fs'; import { pathToFileURL } from 'url';
const [,, dir, out, re] = process.argv; const root = process.cwd() + '/node_modules/three/';
const THREE = await import(pathToFileURL(root + 'build/three.module.js')); const { FBXLoader } = await import(pathToFileURL(root + 'examples/jsm/loaders/FBXLoader.js'));
globalThis.window ??= globalThis; const o = {};
for (const f of readdirSync(dir).filter(f => f.endsWith('.fbx') && new RegExp(re).test(f))) {
  const b = readFileSync(dir + '/' + f); let g; try { g = new FBXLoader().parse(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength), ''); } catch (e) { console.log(f, String(e).slice(0, 90)); continue; }
  const c = g.animations[0]; if (!c) { console.log(f, 'no clip'); continue; }
  const mx = new THREE.AnimationMixer(g); const a = mx.clipAction(c); a.setLoop(THREE.LoopOnce, 1); a.clampWhenFinished = true; a.play();
  const bone = n => { let r = null; g.traverse(x => { if (!r && x.name === n) r = x; }); return r; }; const N = Math.round(c.duration * 60); const T = {};
  const names = ['Hips', 'LeftFoot', 'RightFoot', 'LeftToes', 'RightToes', 'LeftUpperLeg', 'RightUpperLeg']; if (names.some(n => !bone(n))) { console.log(f, 'bones missing'); continue; }
  for (const n of names) T[n] = { p: [], q: [] };
  for (let i = 0; i <= N; i++) { mx.setTime(Math.min(i / 60, c.duration - 1e-5)); g.updateMatrixWorld(true);
    for (const n of names) { const p = new THREE.Vector3(), q = new THREE.Quaternion(), s = new THREE.Vector3(); bone(n).matrixWorld.decompose(p, q, s); T[n].p.push(p.toArray()); T[n].q.push(q.toArray()); } }
  o[f.replace('.fbx', '')] = { dur: c.duration, T };
}
writeFileSync(out, JSON.stringify(o)); console.log(Object.keys(o).length, 'clips');
