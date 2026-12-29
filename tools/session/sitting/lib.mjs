import fs from 'fs';
const R='/home/user/second-face/node_modules/three/';
export const T=await import(R+'build/three.module.js'); globalThis.window=globalThis; globalThis.document={createElementNS:()=>({addEventListener(){},removeEventListener(){}}),createElement:()=>({})}; console.warn=()=>{};
const {FBXLoader}=await import(R+'examples/jsm/loaders/FBXLoader.js');
export function load(f){ const b=fs.readFileSync(f); const o=new FBXLoader().parse(b.buffer.slice(b.byteOffset,b.byteOffset+b.length),''); o.updateMatrixWorld(true); const N={}; o.traverse(x=>{const k=x.name.replace(/[ _]/g,'').toLowerCase(); if(!N[k])N[k]=x}); return {o,N}; }
export function rec(c){ const {o,N}=load('/tmp/claude-0/s/249632833858/scratchpad/rsit/a/'+c+'.fbx'); const clip=o.animations.reduce((a,x)=>x.tracks.length>(a?.tracks.length||0)?x:a,null), m=new T.AnimationMixer(o); m.clipAction(clip).setLoop(T.LoopOnce); m.clipAction(clip).clampWhenFinished=true; m.clipAction(clip).play(); return {N,dur:clip.duration,at(t){m.setTime(Math.min(t,clip.duration-1e-4));o.updateMatrixWorld(true)},p(k){const v=new T.Vector3();N['bip01'+k].getWorldPosition(v);return v},q(k){const v=new T.Quaternion();N['bip01'+k].getWorldQuaternion(v);return v}}; }
export const B=['pelvis','spine','spine1','spine2','neck','head','lclavicle','lupperarm','lforearm','lhand','rclavicle','rupperarm','rforearm','rhand'];
