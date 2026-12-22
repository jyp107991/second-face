// TEMP pick (m2rifle, 2026-12-22, pick4): never lands. It changes no file and cannot fail: what goes wrong is logged ("TEMP pick4: ERROR ...").
// Rules: PREREG_PICK4.txt.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Stats;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    public class ZRifleMarginPickTests
    {
        private const string Tag = "TEMP pick4: ";
        // (the whole cast)
        private static readonly string[] Aimers =
        {
            "Business_Female_01", "Business_Female_02", "Business_Female_03", "Business_Female_04", "Business_Male_01", "Business_Male_02",
            "Business_Male_03", "Business_Male_04", "Business_Male_05", "Business_Male_06", "Business_Male_07", "Construction_Female_01",
            "Construction_Male_02", "Construction_Male_03", "Construction_Male_05", "Construction_Male_06", "Construction_Male_07", "Construction_Male_08",
            "Female_Adult_01", "Female_Adult_02", "Female_Adult_03", "Female_Adult_04", "Female_Adult_05", "Female_Adult_07",
            "Female_Adult_08", "Female_Adult_09", "Female_Adult_11", "Female_Adult_12", "Female_Adult_13", "Female_Adult_14",
            "Female_Adult_15", "Female_Adult_17", "Gardener_Male_01", "Male_Adult_01", "Male_Adult_02", "Male_Adult_03",
            "Male_Adult_04", "Male_Adult_05", "Male_Adult_06", "Male_Adult_07", "Male_Adult_08", "Male_Adult_09",
            "Male_Adult_10", "Male_Adult_11", "Male_Adult_12", "Male_Adult_13", "Male_Adult_14", "Male_Adult_16",
            "Male_Adult_20", "Medical_Female_01", "Medical_Female_02", "Medical_Female_03", "Medical_Male_01", "Medical_Male_02",
            "Medical_Male_03", "Police_Male_06", "Police_Male_07", "Sports_Female_02", "Sports_Male_04", "Wood_Male_01",
            "cap_DM01s", "cap_Fire_Male_07n", "cap_MA17k", "cap_Military_Male_02n", "cap_Military_Male_03n", "cap_Military_Male_05n",
            "cap_PM01i", "cap_PM02m", "cap_Pilot_Male_03n", "cap_Police_Male_01n", "cap_Police_Male_03n", "cap_Police_Male_04n",
            "cap_Police_Male_05n", "cap_Security_Male_01n", "rel_FA06k", "rel_FA10k", "rel_MA15s", "rel_MA19k",
            "rel_MA21pk",
        };
        private const float Lane = 7f;             // (HumanMotionGateTests.Lane)
        private const float AimBudget = 5400f;   // real seconds, then the test stops where it is and says so

        private sealed class Runner : MonoBehaviour { }

        private static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "riflepick4"));
        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        private static void Say(string s) => Debug.Log(Tag + s);

        /// <summary>Runs a test's steps, nested ones too; an exception ends them with a line in the log, never the test.</summary>
        private static IEnumerator Safe(string name, float budget, IEnumerator inner, System.Action last)
        {
            LogAssert.ignoreFailingMessages = true;
            var t0 = Time.realtimeSinceStartup; var f0 = Time.frameCount;
            Say($"{name}: start at frame {f0}, captureDeltaTime {Time.captureDeltaTime:R}, fixedDeltaTime {Time.fixedDeltaTime:R}");
            var stack = new Stack<IEnumerator>(); stack.Push(inner);
            var end = "done";
            while (stack.Count > 0)
            {
                if (Time.realtimeSinceStartup - t0 > budget) { end = $"STOPPED: over its {budget:0} s"; break; }
                object now = null;
                try
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    now = top.Current;
                    if (now is IEnumerator deeper) { stack.Push(deeper); continue; }
                }
                catch (System.Exception e) { end = "ERROR " + e.GetType().Name + ": " + e.Message; Debug.Log(Tag + name + ": " + end + "\n" + e.StackTrace); break; }
                yield return now;
            }
            try { last?.Invoke(); } catch (System.Exception e) { Say($"{name}: ERROR in the writing: {e.Message}"); }
            Say($"{name}: {end}, {Time.frameCount - f0} frames, {Time.realtimeSinceStartup - t0:0} s");
        }

        private static IEnumerator Wait(float s) { for (int n = Mathf.Max(1, Mathf.RoundToInt(s * 60f)), i = 0; i < n; i++) yield return null; }

        private static BattleUnit Unit(string id, string item)
        {
            var inv = Inv.Empty();
            Inv.AddItem(inv, Inv.MakeItem(item)); Inv.Equip(inv, 0);
            var u = new BattleUnit { C = new Combatant { Id = id, Name = id, Team = "gate", Sheet = Sheet.Empty(id), Inv = inv, Ap = 8, Morale = 60 } };
            u.Place(0, 0);
            return u;
        }

        // ================================================================================================ 1. the aim's upper arms (A1)

        private sealed class Aimer
        {
            public string Id; public GameObject Go; public Animator A; public MotionProbe Probe; public AnimatedUnitView View;
            public ArmClearance Clear; public RbLayerSet Set; public RbDyes Dyes; public string[] Worn = new string[0];
            public readonly Dictionary<string, List<float[]>> Rows = new();
        }

        /// <summary>The rifle's aim as the gate shows it, whole cast, with the held arm's margin off the body as today, at the surface, at the
        /// resting arm's contact, and as today again.</summary>
        [UnityTest, Timeout(6000000)]
        public IEnumerator RifleAimMargins()
        {
            var csv = new StringBuilder("person,variant,phase,i,a1R,a1L,a2R,a2L,solvedR,solvedL,triedR,degR,foundR,clothR,triedL,degL,foundL,clothL,offErrCm\n");
            var cells = new StringBuilder("variant,person,state,measure,n,p2,p50,p98,min,max\n");
            yield return Safe("margins", AimBudget, All(csv, cells), () =>
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(Path.Combine(Dir, "margin_frames.csv"), csv.ToString()); File.WriteAllText(Path.Combine(Dir, "margin_cells.csv"), cells.ToString());
            });
        }

        private static IEnumerator All(StringBuilder csv, StringBuilder cells)
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            if (cat == null || assets == null || assets.Combat == null) { Say("ERROR no catalogue, world assets or fight's motion"); yield break; }
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            foreach (var v in new[] { "A", "B", "C", "A2" })
            {
                for (var from = 0; from < Aimers.Length; from += 10) yield return Batch(v, Aimers.Skip(from).Take(10).ToArray(), cat, assets, csv, cells);
                Say($"variant {v} done");
            }
#else
            yield break;
#endif
        }

        /// <summary>The variant's margin (m, off the drawn surface; under 0 = pressed in): B at the surface, C the resting arm's contact.</summary>
        private static void Margins(ArmClearance c, string v)
        {
            if (c == null || v.StartsWith("A")) return;
            c.MoveMargin = 0f; c.SkinMargin = v == "B" ? 0f : -c.RestGive;
        }

        private static IEnumerator Batch(string variant, string[] ids, RocketboxCatalog cat, WorldAssets assets, StringBuilder csv, StringBuilder cells)
        {
            yield return BootTests.Clear();
            var root = new GameObject("rifle margins");
            var runner = root.AddComponent<Runner>();
            var flat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flat.name = "flat"; flat.transform.SetParent(root.transform);
            flat.transform.localScale = new Vector3(200f, 1f, 70f); flat.transform.position = new Vector3(0f, -0.5f, 0f);
            Physics.SyncTransforms();
            var ground = new[] { flat.GetComponent<Collider>() };
            var people = new List<Aimer>();
            for (var i = 0; i < ids.Length; i++)
            {
                var prefab = cat.Get(ids[i]);
                if (prefab == null) { Say($"aim: ERROR no prefab {ids[i]}"); continue; }
                var go = Object.Instantiate(prefab, new Vector3((i - (ids.Length - 1) * 0.5f) * Lane, 0f, 0f), Quaternion.identity, root.transform);
                go.name = "gate_" + ids[i];
                var p = RbPeople.Of(ids[i]);
                var dyes = RbPeople.DyesFor(p, "gate_" + ids[i], p?.Roles?.FirstOrDefault() ?? "settler", null);
                RbDress.Apply(go, dyes);
                var a = go.GetComponentInChildren<Animator>();
                var amb = PeopleService.Animate(a, assets.Locomotion, ids[i], p?.Male ?? true);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
                var probe = a.gameObject.AddComponent<MotionProbe>();
                probe.Person = ids[i]; probe.Ground = ground;
                if (!probe.Calibrate()) Say($"aim: ERROR {ids[i]}: {probe.Error}");
                var s = new Aimer { Id = ids[i], Go = go, A = a, Probe = probe, Clear = go.GetComponentInChildren<ArmClearance>(), Set = go.GetComponentInChildren<RbLayerSet>(true), Dyes = dyes };
                if (dyes.Layers != null) s.Worn = dyes.Layers.ToArray();
                Margins(s.Clear, variant);
                if (s.Clear == null) Say($"ERROR {ids[i]} has no clearance");
                people.Add(s);
            }
            yield return Wait(1f);
            var fx = new CombatFx(root.transform);
            var ahead = Vector3.forward * 8f;
            foreach (var s in people)
            {
                s.Probe.FaceTarget = ahead;
                var p = RbPeople.Of(s.Id);
                s.View = CombatViews.ForBody(Unit(s.Id, "w_carbine556"), s.Go.transform, runner, fx, assets.Combat, p != null ? !p.Male : s.Id.Contains("Female"), theirs: false);
                if (s.View == null) Say($"aim: ERROR no view for {s.Id}");
            }
            people.RemoveAll(s => s.View == null);
            yield return Wait(1.2f);
            yield return Read(people, variant, "ready", "combat:ready:rifle", 60, null, csv);
            foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + ahead)); }
            yield return Read(people, variant, "raise", "pick4:raise", 96, null, csv);
            yield return Read(people, variant, "aim", "combat:aim:rifle", 150, null, csv);
            yield return Read(people, variant, "shot", "combat:aim:rifle_shot", 1, Fire(people, runner, ahead, 1), csv);
            yield return Read(people, variant, "burst", "combat:aim:rifle_burst", 1, Fire(people, runner, ahead, 3), csv);
            foreach (var s in people)
                foreach (var (state, by) in s.Probe.Samples)
                    foreach (var (m, v) in by)
                    {
                        if (v.Count == 0) continue;
                        var (lo, mid, hi) = Pct(v);
                        cells.Append(variant).Append(',').Append(s.Id).Append(',').Append(state).Append(',').Append(m).Append(',').Append(v.Count);
                        foreach (var q in new[] { lo, mid, hi, v.Min(), v.Max() }) cells.Append(',').Append(F(q));
                        cells.Append('\n');
                    }
            Object.Destroy(root);
            yield return null;
        }

        private static System.Func<bool> Fire(List<Aimer> people, Runner runner, Vector3 ahead, int rounds)
        {
            var left = 0; var begun = false;
            IEnumerator Shoot(AnimatedUnitView v) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + ahead + Vector3.up * 1.1f, true, i, rounds); left--; }
            return () =>
            {
                if (!begun) { begun = true; left = people.Count; foreach (var s in people) runner.StartCoroutine(Shoot(s.View)); }
                return left > 0;
            };
        }

        /// <summary>Reads each person's drawn arms and what the clearance reports for the frame just drawn (a step resumes before the next
        /// frame is posed: the bones and the reports are the last frame's), for <paramref name="frames"/> frames and while <paramref name="busy"/>.</summary>
        private static IEnumerator Read(List<Aimer> people, string variant, string phase, string state, int frames, System.Func<bool> busy, StringBuilder csv)
        {
            foreach (var s in people) { s.Probe.State = state; s.Probe.Kind = MotionProbe.K.Stand; }
            var on = busy != null && busy();
            for (var i = 0; (i < frames || on) && i < 1500; i++)
            {
                yield return null;
                on = busy != null && busy();
                foreach (var s in people)
                {
                    Vector3 P(HumanBodyBones b) => s.A.GetBoneTransform(b).position;
                    var uR = P(HumanBodyBones.RightUpperArm); var eR = P(HumanBodyBones.RightLowerArm); var hR = P(HumanBodyBones.RightHand);
                    var uL = P(HumanBodyBones.LeftUpperArm); var eL = P(HumanBodyBones.LeftLowerArm); var hL = P(HumanBodyBones.LeftHand);
                    var o = s.Clear != null ? s.Clear.HeldOut : new float[8];
                    var fresh = s.Clear != null && s.Clear.HeldSolvedFrame == Time.frameCount - 1;
                    var limit = s.Clear != null ? -(s.Clear.SkinMargin + s.Clear.MoveMargin) * 100f : 0f;   // (the depth is told past the margin: the clothed surface's is this much more)
                    var row = new[]
                    {
                        Vector3.Angle(eR - uR, Vector3.down), Vector3.Angle(eL - uL, Vector3.down), Vector3.Angle(eR - uR, hR - eR), Vector3.Angle(eL - uL, hL - eL),
                        fresh && s.Clear.HeldSolvedR ? 1f : 0f, fresh && s.Clear.HeldSolvedL ? 1f : 0f, o[0], o[1], o[2], o[3] + limit, o[4], o[5], o[6], o[7] + limit,
                        s.View.Fighter != null ? s.View.Fighter.OffError * 100f : -1f,
                    };
                    csv.Append(s.Id).Append(',').Append(variant).Append(',').Append(phase).Append(',').Append(i);
                    foreach (var v in row) csv.Append(',').Append(F(v));
                    csv.Append('\n');
                }
            }
            foreach (var s in people) s.Probe.Kind = null;
        }

        /// <summary>(the gate's percentiles: the nearest rank, sorted[round(q (n - 1))])</summary>
        private static (float, float, float) Pct(IEnumerable<float> v)
        {
            var s = v.OrderBy(x => x).ToArray(); float At(float q) => s[Mathf.Clamp(Mathf.RoundToInt(q * (s.Length - 1)), 0, s.Length - 1)];
            return (At(0.02f), At(0.5f), At(0.98f));
        }
    }
}
