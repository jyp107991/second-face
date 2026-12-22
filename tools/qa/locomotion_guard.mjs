// The people's controller plays each gait at the speed Pace sends for it (R84, B100). Run by `npm run check` (and so by CI), with
// no editor: in unity/Assets/SecondFace/People/Locomotion.controller every base-layer blend tree on "Speed" ("Men <g>", "Women <g>")
// holds its set's gaits (Pace.MenGaits / WomenGaits in Game/People/Pace.cs) in Pace's order, each at its clip's sidecar speed
// (Motion/<clip>.json) and at the Speed Pace sends for it (Game/People/Pace.Clips.g.cs, written from the sidecars), within
// 1e-4 m/s; and every Pace speed is its sidecar's. A threshold left
// behind by a sidecar's new speed puts the speed Pace sends between two gaits, and the Animator mixes them (the men's jog with 17 %
// of a run half a stride out of step: W1 at every touchdown, and the stride calibration measured on the mix). Fixed by building the
// controller again (MotionImportPostprocessor.ConfigureAll, which ends with LocomotionBuild.Derive), never by moving a threshold
// by hand. Pace.Clips.g.cs being the sidecars' own text is tools/qa/derived_guard.mjs's check.
// The editor's own test of the same: Tests/CombatBuild/LocomotionGuardTests.cs. Usage: node tools/qa/locomotion_guard.mjs [unity dir]
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

const UNITY = process.argv[2] ?? new URL('../../unity', import.meta.url).pathname;
const A = join(UNITY, 'Assets/SecondFace');
const MOTION = join(A, 'Motion');
const TOL = 1e-4;
const wrong = [];

// the clips by GUID (Motion/<clip>.fbx.meta)
const byGuid = new Map();
for (const f of readdirSync(MOTION)) {
  if (!f.endsWith('.fbx.meta')) continue;
  const m = /^guid: ([0-9a-f]{32})$/m.exec(readFileSync(join(MOTION, f), 'utf8'));
  if (m) byGuid.set(m[1], f.slice(0, -'.fbx.meta'.length));
}

// the sidecars' speeds
const sidecar = (clip) => {
  const p = join(MOTION, `${clip}.json`);
  return existsSync(p) ? Number(JSON.parse(readFileSync(p, 'utf8')).speed) : NaN;
};

// Pace's sets: each `new[] { "name", ... }` line inside MenGaits / WomenGaits, each gait at the speed Pace.Clips.g.cs gives it
const pace = readFileSync(join(A, 'Game/People/Pace.cs'), 'utf8');
const clipsG = join(A, 'Game/People/Pace.Clips.g.cs');
const speeds = new Map();
if (!existsSync(clipsG)) wrong.push('no Game/People/Pace.Clips.g.cs (MotionImportPostprocessor.ConfigureAll writes it)');
else for (const m of readFileSync(clipsG, 'utf8').matchAll(/case "(\w+)": speed = ([0-9.]+)f; hip = ([0-9.]+)f; found = true; break;/g)) speeds.set(m[1], Number(m[2]));
const sets = (field) => {
  const start = pace.indexOf(`[][] ${field} =`);
  if (start < 0) { wrong.push(`Pace.cs: no ${field}`); return []; }
  const body = pace.slice(pace.indexOf('{', start), pace.indexOf('};', start));
  return body.split('\n').filter((l) => /^\s*new\[\]/.test(l))
    .map((l) => [...l.matchAll(/"(\w+)"/g)].map((m) => {
      if (!speeds.has(m[1])) wrong.push(`Pace.cs ${field}: ${m[1]} has no speed in Pace.Clips.g.cs`);
      return { name: m[1], speed: speeds.get(m[1]) ?? NaN };
    }));
};
const paceSets = { Men: sets('MenGaits'), Women: sets('WomenGaits') };

// the controller's blend trees on "Speed"
const ctl = readFileSync(join(A, 'People/Locomotion.controller'), 'utf8');
const trees = new Map();
for (const doc of ctl.split(/^--- /m)) {
  if (!doc.startsWith('!u!206 ')) continue;
  if (!/^ {2}m_BlendParameter: Speed$/m.test(doc)) continue;
  const name = /^ {2}m_Name: (.*)$/m.exec(doc)?.[1] ?? '?';
  const kids = [...doc.matchAll(/m_Motion: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: \d+)?\}\n\s+m_Threshold: ([-0-9.eE+]+)/g)]
    .map((m) => ({ guid: m[2] ?? null, threshold: Number(m[3]) }));
  if (trees.has(name)) wrong.push(`two trees on "Speed" named ${name}`);
  trees.set(name, kids);
}

let gaits = 0;
for (const [sex, list] of Object.entries(paceSets)) {
  if (list.length === 0) wrong.push(`Pace.cs: no ${sex} sets read`);
  list.forEach((set, g) => {
    const label = `${sex} ${g}`;
    for (const s of set) {
      const side = sidecar(s.name);
      if (!(Math.abs(s.speed - side) <= TOL)) wrong.push(`Pace ${label} ${s.name}: sends ${s.speed}, its sidecar's speed ${side}`);
    }
    const kids = trees.get(label);
    if (!kids) { wrong.push(`no tree on "Speed" named ${label} in the controller`); return; }
    const clips = kids.filter((k) => k.guid);
    const idle = kids.filter((k) => !k.guid);
    if (idle.length !== 1 || Math.abs(idle[0].threshold) > TOL) wrong.push(`${label}: the idle tree is not the one child at 0`);
    const names = clips.map((k) => byGuid.get(k.guid) ?? `(guid ${k.guid})`);
    if (names.join(',') !== set.map((s) => s.name).join(','))
      wrong.push(`${label}: the controller's gaits ${names.join(', ')}; Pace's set ${set.map((s) => s.name).join(', ')}`);
    clips.forEach((k, i) => {
      gaits++;
      const side = sidecar(names[i]);
      if (!(Math.abs(k.threshold - side) <= TOL)) wrong.push(`${label} ${names[i]}: threshold ${k.threshold}, its sidecar's speed ${side}`);
      if (set[i] && set[i].name === names[i] && !(Math.abs(k.threshold - set[i].speed) <= TOL))
        wrong.push(`${label} ${names[i]}: threshold ${k.threshold}, Pace sends ${set[i].speed}`);
    });
  });
}
for (const name of trees.keys()) if (!/^(Men|Women) \d+$/.test(name) || !paceSets[name.split(' ')[0]]?.[Number(name.split(' ')[1])])
  wrong.push(`a tree on "Speed" (${name}) that no Pace set has`);

if (gaits === 0) wrong.push('no gaits found in the controller');
if (wrong.length) {
  console.error(`locomotion guard: FAIL (${wrong.length}): the controller's thresholds are not the speeds Pace sends; build it again (MotionImportPostprocessor.ConfigureAll)`);
  for (const w of wrong) console.error(`  ${w}`);
  process.exit(1);
}
console.log(`locomotion guard: OK: ${gaits} gaits in ${trees.size} trees at their sidecar speeds, as Pace sends them (within ${TOL} m/s)`);
