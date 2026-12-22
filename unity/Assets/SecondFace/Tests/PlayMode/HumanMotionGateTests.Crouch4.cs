// TEMP crouch4 (m3feet, 2026-12-22; branch wip/pick-crouch4 only, never for main), on the foot pick's machinery. It writes no verdict.
// Crouch4_1.._8   the whole cast (the verdict's own chunks of ten) through the fight, tree a (batch 2 as it lands) and tree f (a with the loaded
//                 foot first, Fighter.LoadedFirst) in one launch: the gate's measures, every crossfade's choice of foot, every step
// Crouch4_dump    six women, trees a and f, with every frame of the clearance's input, stages and result in the crouch and the way up (rifle,
//                 pistol, two-handed club): why the clearance leaves an arm in the body that its own reader sees
// Crouch4_held    ten people, tree a, the same record of the held arms (SolveSide) in the ready, raise, aim, shots, lower, throw, blow and miss
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        private static readonly string[] Crouch4Women = { "Business_Female_03", "Business_Female_04", "Female_Adult_02", "Female_Adult_05", "Female_Adult_11", "Female_Adult_15" };
        private static readonly string[] Crouch4Held = { "Male_Adult_05", "Police_Male_06", "Medical_Male_02", "cap_Fire_Male_07n", "Business_Male_07", "Business_Male_01", "Medical_Female_03", "Female_Adult_11", "Business_Female_03", "Female_Adult_05" };
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_1() => Pick3Run(1, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_2() => Pick3Run(2, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_3() => Pick3Run(3, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_4() => Pick3Run(4, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_5() => Pick3Run(5, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_6() => Pick3Run(6, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_7() => Pick3Run(7, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_8() => Pick3Run(8, "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_dump() => Crouch4Run("c6", Crouch4Women, "crouch", "a", "f");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Crouch4_held() => Crouch4Run("h10", Crouch4Held, "held", "a");

        /// <summary>Named people through the fight, once a tree, as <see cref="Pick3Run(int, bool, string[])"/>, with the clearance recorded.</summary>
        private IEnumerator Crouch4Run(string part, string[] ids, string dump, params string[] trees)
        {
            LogAssert.ignoreFailingMessages = true;
            Pick3Tree.Out($"pick3_people_{part}.json", JsonConvert.SerializeObject(new { chunk = part, cast = ids.Length, people = ids.Select(i => new { id = i, female = Female(i) }) }, Formatting.Indented));
            yield return Pick3Tree.MeasurePath();
            var done = 0;
            foreach (var t in trees)
            {
                var name = $"motion_gate_pick3_{t}_{part}";
                for (var i = 0; i < 60 && Time.frameCount % 60 != 0; i++) yield return null;
                UnityEngine.Random.InitState(20261222);
                Pick3 = new Pick3Tree(t, LinesOf(t), name) { Dump = dump };
                Debug.Log($"TEMP pick3: {part} tree {t} lines [{string.Join(",", LinesOf(t))}] begins at frame {Time.frameCount}: {string.Join(", ", ids)}");
                var inner = Fixed(Gate(ids, name, captures: false, assert: false));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { Pick3.End(); Pick3 = null; }
                foreach (var f in new[] { name + ".json", name + "_c1v.json" }) Pick3Tree.Keep(f);
                var bin = Path.Combine(Pick3Tree.Dir, name + "_dump.bin.gz");
                if (File.Exists(Path.Combine(Pick3Tree.Dir, name + ".json")) && File.Exists(bin) && new FileInfo(bin).Length > 1000000) done++;
                Debug.Log($"TEMP pick3: {part} tree {t} done at frame {Time.frameCount}; the record {(File.Exists(bin) ? new FileInfo(bin).Length : 0)} bytes");
            }
            Assert.That(done, Is.EqualTo(trees.Length), "TEMP crouch4: the trees done, each with its record");
        }
    }

    public sealed partial class Pick3Tree
    {
        /// <summary>What the clearance is recorded in: null nothing, "crouch" (down, held and up with the long gun, the pistol and the two-handed club), "held" (the held arms' states).</summary>
        public string Dump;
        private bool _on, _keep;
        private readonly StringBuilder _carries = new("person,frame,next,loadedNow,loadedNext,dL,dR,reachL,reachR,hold,today,rule,on\n"), _steps = new("person,state,measured,current,frame,foot,carried,loaded\n");
        // (a state here is recorded; one marked true stays open to the next state's order: the raise, the lower, the way back)
        private static readonly Dictionary<string, bool> Held = new()
        {
            ["combat:ready:rifle"] = true, ["combat:aim:rifle"] = true, ["combat:aim:rifle_shot"] = true, ["combat:aim:rifle_burst"] = true, ["combat:throw:rifle"] = false,
            ["combat:ready:club2"] = true, ["combat:strike:club2"] = true, ["combat:strike:club2_block"] = false,
        };

        public void People(IEnumerable<GameObject> people)
        {
            if (Dump == null) return;
            RiseDump.On = true; RiseDump.Round = 0;
            RiseDump.Begin(Path.Combine(Dir, _file + "_dump.bin.gz"), people);
        }
        public void State(string state)
        {
            if (Dump == null) return;
            var arms = state.Split(':').Last(); var keep = false;
            _on = Dump == "crouch" ? (state.StartsWith("combat:crouch:") || state.StartsWith("combat:cover_up:")) && (arms is "rifle" or "pistol" or "club2") : Held.TryGetValue(state, out keep);
            _keep = keep;
            RiseDump.Open(state, _on ? int.MaxValue : -1);
        }
        public void Idle() { if (Dump != null && _on && !_keep) RiseDump.Open(null, Time.frameCount + 1); }
        public void Step(string person, string state, bool measured, string current, string foot, bool carried, bool loaded) =>
            _steps.Append(person).Append(',').Append(state).Append(measured ? ",1," : ",0,").Append(current).Append(',').Append(Time.frameCount).Append(',').Append(foot).Append(carried ? ",1," : ",0,").Append(loaded ? "1\n" : "0\n");
        private void EndDump()
        {
            RiseDump.End(); RiseDump.On = false;
            foreach (var (n, t) in new[] { ("_carries", _carries), ("_steps", _steps) })
                using (var o = File.Create(Path.Combine(Dir, _file + n + ".csv.gz"))) using (var z = new GZipStream(o, CompressionMode.Compress)) { var by = Encoding.UTF8.GetBytes(t.ToString()); z.Write(by, 0, by.Length); }
        }
    }
}
#endif
