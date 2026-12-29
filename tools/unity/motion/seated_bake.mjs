// Bakes the seated clips the Microsoft Rocketbox library ships for its own skeletons (MIT licence; Assets/Animations/all_animations_max_motextr_static)
// into the two small files the game seats people by (Game/Play/SeatTracks.cs).
//
//   node tools/unity/motion/seated_bake.mjs <folder with the clips> <folder for the .bytes>
//
// The clips are fetched from https://github.com/microsoft/Microsoft-Rocketbox (which commit: docs/qa/picks/sit10.txt), one file each, named as in
// PIECES below with ".fbx". They and our bodies share one skeleton (3ds Max Biped) with the same bone axes, so a bone's rotation in the body's own frame
// carries over by its name; rotations against the parent do not (the chains differ: carried over that way every trunk tips some 20 degrees forward).
//
// Axes: the files are right-handed (three.js), Unity is left-handed with x turned round: (x, y, z, w) becomes (x, -y, -z, w), a point (x, y, z) (-x, y, z).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
globalThis.window = globalThis;
globalThis.document = { createElementNS: () => ({ addEventListener() {}, removeEventListener() {} }), createElement: () => ({}) };
const at = createRequire(import.meta.url).resolve('three'); const three = path.resolve(path.dirname(at), '..');
const T = await import(path.join(three, 'build/three.module.js'));
const { FBXLoader } = await import(path.join(three, 'examples/jsm/loaders/FBXLoader.js'));
console.warn = () => {};

const FPS = 15;
const BONES = ['pelvis', 'spine', 'spine1', 'spine2', 'neck', 'head', 'lclavicle', 'lupperarm', 'lforearm', 'lhand', 'rclavicle', 'rupperarm', 'rforearm', 'rhand', 'lthigh', 'rthigh'];
const SWAP = [0, 1, 2, 3, 4, 5, 10, 11, 12, 13, 6, 7, 8, 9, 15, 14];
// Each piece: clip, from, to (s). "down" and "up" first; then what somebody does while they sit. Left out: a look at the watch, a hand to the hair or the
// face, hands clasped or up, a trunk bent far forward (the game has gestures of its own, and "leaning forward with arms held out" is what the owner saw).
const PIECES = {
  m: [['m_sit_down_chair_01', 0.05, 2.45], ['m_sit_stand_up_chair_01', 0.05, 2.05],
    ['m_sit_chair_breathe_01', 0, 12.6], ['m_sit_chair_idle_neutral_01', 0, 36], ['m_sit_chair_idle_neutral_02', 0, 18.4], ['m_sit_chair_idle_neutral_02', 20.2, 27.4],
    ['m_sit_chair_idle_waiting_01', 0, 8.2], ['m_sit_chair_idle_waiting_01', 11.6, 38.2], ['m_sit_chair_idle_waiting_01', 42.8, 51]],
  f: [['f_sit_down_chair_02', 1.95, 4.05, { turned: true, stands: 2.6 }], ['f_sit_stand_up_chair_01', 0.5, 2.8],
    ['f_sit_chair_breathe_01', 0, 19], ['f_sit_chair_idle_neutral_01', 0, 18.3], ['f_sit_chair_idle_neutral_01', 22.8, 33], ['f_sit_chair_idle_neutral_02', 0, 5.2],
    ['f_sit_chair_idle_neutral_02', 9.4, 12.5], ['f_sit_chair_idle_neutral_02', 21.4, 34.6], ['f_sit_chair_idle_waiting_01', 0, 11.2], ['f_sit_chair_idle_waiting_01', 14.2, 22.4],
    ['f_sit_chair_idle_waiting_02', 7.8, 14.4], ['f_sit_chair_idle_relaxed_01', 6.8, 34.6]],
};
// (the women's f_sit_down_chair_02 walks up and turns its back to the seat first: from the last of the turn on, seen from behind; "stands": when both feet have
// come to where they stay. f_sit_down_chair_01, used until sit pick 9, throws an elbow up behind the back: 17 cm behind the shoulder, here 7)
const BODY = { m: 'Male_Adult_05', f: 'Female_Adult_01' };   // whose bind pose tells how a left bone's axes stand to a right one's

const [src, out] = process.argv.slice(2);
if (!src || !out) { console.error('usage: node tools/unity/motion/seated_bake.mjs <clips> <out>'); process.exit(2); }
const read = f => { const b = fs.readFileSync(f); const o = new FBXLoader().parse(b.buffer.slice(b.byteOffset, b.byteOffset + b.length), ''); o.updateMatrixWorld(true); const n = {}; o.traverse(x => { const k = x.name.replace(/[ _]/g, '').toLowerCase(); if (!n[k]) n[k] = x; }); return { o, n }; };
const unity = q => new T.Quaternion(q.x, -q.y, -q.z, q.w), mirror = unity;   // (the same turn: x turned round)
const people = process.env.PEOPLE || path.resolve(path.dirname(new URL(import.meta.url).pathname), '../../../unity/Assets/SecondFace/People/Rocketbox');

function hand(p, side) {   // where a wrist is on its own thigh: along it (0 hip, 1 knee), round it (0 on top, + outward; rad), from its line (m)
  const hip = p(side + 'thigh'), knee = p(side + 'calf'), wrist = p(side + 'hand');
  const u = knee.clone().sub(hip), len = u.length(); u.normalize();
  const d = wrist.clone().sub(hip), along = d.dot(u); d.addScaledVector(u, -along);
  const top = new T.Vector3(0, 1, 1); top.addScaledVector(u, -top.dot(u)).normalize();
  const wide = new T.Vector3().crossVectors(u, top).multiplyScalar(side === 'l' ? -1 : 1);   // (outward)
  const r = d.length() / 100, h = d.dot(top) / 100, s = along / len, turn = Math.atan2(d.dot(wide), d.dot(top));
  const w = Math.min(1, Math.max(0, (0.185 - r) / 0.035)) * Math.min(1, Math.max(0, (s + 0.2) / 0.15)) * Math.min(1, Math.max(0, (1.1 - s) / 0.1)) * Math.min(1, Math.max(0, (h + 0.02) / 0.04));
  return { s, turn, r, w };
}

for (const sex of ['m', 'f']) {
  const bind = BONES.map(b => { const q = new T.Quaternion(); body(sex).n['bip01' + b].getWorldQuaternion(q); return unity(q); });
  const frames = [], pieces = [];
  let low = 0; const clips = {};
  for (const [i, [name, from, to, how]] of PIECES[sex].entries()) {
    const c = clips[name] ??= (() => { const { o, n } = read(path.join(src, name + '.fbx')); const clip = o.animations.reduce((a, x) => (x.tracks.length > (a?.tracks.length || 0) ? x : a), null); const m = new T.AnimationMixer(o); const act = m.clipAction(clip); act.setLoop(T.LoopOnce); act.clampWhenFinished = true; act.play(); return { o, n, m, dur: clip.duration }; })();
    const p = k => { const v = new T.Vector3(); c.n['bip01' + k].getWorldPosition(v); return v; };
    const set = t => { c.m.setTime(Math.min(t, c.dur - 1e-4)); c.o.updateMatrixWorld(true); };
    const count = Math.round((to - from) * FPS) + 1, list = [];
    c.o.rotation.y = how?.turned ? Math.PI : 0;
    set(0); const first = p('pelvis'); set(c.dur); const last = p('pelvis');
    if (how) { set(how.stands); first.z = (p('lfoot').z + p('rfoot').z) / 2 + 3; }   // (the hips over the feet stand 3 cm ahead of the ankles, as in the other clips)
    const stood = i === 0 ? first : last, sat = i === 0 ? last : first;
    for (let k = 0; k < count; k++) {
      set(from + k / FPS);
      const q = BONES.map(b => { const v = new T.Quaternion(); c.n['bip01' + b].getWorldQuaternion(v); return unity(v); });
      const dir = s => { const d = p(s + 'calf').sub(p(s + 'thigh')).normalize(); return [-d.x, d.y, d.z]; };
      const pv = p('pelvis');
      list.push({ q, kl: dir('l'), kr: dir('r'), hl: hand(p, 'l'), hr: hand(p, 'r'), up: i < 2 ? Math.max(0, (pv.y - sat.y) / (stood.y - sat.y)) : 0, ahead: i < 2 ? Math.min(how ? 1 : 9, (pv.z - sat.z) / (stood.z - sat.z)) : 0 });
    }
    // (how much a hand lies there, over a quarter of a second: it is not put down in one frame)
    for (const h of ['hl', 'hr']) { const w = list.map(f => f[h].w); list.forEach((f, k) => { let a = 0, n = 0; for (let j = k - 2; j <= k + 2; j++) if (j >= 0 && j < count) { a += w[j]; n++; } f[h].w = a / n; }); }
    pieces.push([frames.length, count]); frames.push(...list); low++;
  }
  const n = BONES.length, shorts = n * 4 + 6 + 8 + 2;
  const buf = Buffer.alloc(4 + 4 + 4 + 4 + 4 + n * 16 + pieces.length * 8 + frames.length * shorts * 2); let o = 0;
  o += buf.write('SEAT', o, 'ascii'); for (const v of [1, FPS, n, pieces.length]) o = buf.writeInt32LE(v, o);
  // (a mirrored clip: bone b takes the other side's turn t as mirror(t) * this)
  for (let b = 0; b < n; b++) { const k = mirror(bind[SWAP[b]].clone().invert()).multiply(bind[b]).normalize(); for (const v of [k.x, k.y, k.z, k.w]) o = buf.writeFloatLE(v, o); }
  for (const [a, c] of pieces) { o = buf.writeInt32LE(a, o); o = buf.writeInt32LE(c, o); }
  const i16 = (v, s) => { o = buf.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(v * s))), o); };
  for (const f of frames) {
    for (const q of f.q) for (const v of [q.x, q.y, q.z, q.w]) i16(v, 32767);
    for (const v of [...f.kl, ...f.kr]) i16(v, 32767);
    for (const h of [f.hl, f.hr]) { i16(h.s, 10000); i16(h.turn, 10000); i16(Math.min(h.r, 0.6), 50000); i16(h.w, 32767); }
    i16(f.up, 10000); i16(f.ahead, 10000);
  }
  fs.mkdirSync(out, { recursive: true }); fs.writeFileSync(path.join(out, `seated_${sex}.bytes`), buf.subarray(0, o));
  const q = (a, p) => { a = [...a].sort((x, y) => x - y); return a[Math.min(a.length - 1, Math.floor(p * a.length))]; };
  const loops = frames.slice(pieces[2][0]), deg = v => Math.round(v * 57.2958);
  const knee = k => loops.map(f => deg(Math.atan2(f[k][0] * (k === 'kl' ? -1 : 1), f[k][2])));
  console.log(`seated_${sex}.bytes`, o, 'bytes,', pieces.length, 'pieces,', frames.length, 'frames; knees out L', [.02, .5, .98].map(p => q(knee('kl'), p)).join('/'), 'R', [.02, .5, .98].map(p => q(knee('kr'), p)).join('/'),
    '; hands down', (loops.filter(f => f.hl.w > 0.5 && f.hr.w > 0.5).length / loops.length).toFixed(3), 'from the line (cm) L', [.02, .5, .98].map(p => (100 * q(loops.map(f => f.hl.r), p)).toFixed(1)).join('/'), 'R', [.02, .5, .98].map(p => (100 * q(loops.map(f => f.hr.r), p)).toFixed(1)).join('/'));
}
function body(sex) { return (body[sex] ??= read(path.join(people, BODY[sex], BODY[sex] + '.fbx'))); }
