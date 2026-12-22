using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace SecondFace.Tests
{
    /// <summary>
    /// The aim blade's table, tools/unity/motion/aim_blades.json (ruled 2026-12-03, P6: in a fixture of its own, so a run filtered by
    /// CombatMotionPlayTests never writes it; measured with the aim IK off, the clip's own blade). Explicit: run it by name.
    /// </summary>
    public class AimBladeTableTests
    {
        private sealed class Host : MonoBehaviour { }

        private GameObject _root;
        private Host _host;
        private CombatFx _fx;
        private WorldAssets _assets;
        private RocketboxCatalog _cat;
        private readonly List<GameObject> _bodies = new();

        private const string Man = "Male_Adult_08", Woman = "Female_Adult_01";

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            LongGunStance.Off = false;
            if (_root != null) Object.Destroy(_root);
            _bodies.Clear();
            yield return null;
        }

        private static void Content()
        {
            if (Registry.Items.Count > 0) return;
            var db = new ContentDb();
            foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
            Registry.Load(db);
        }

        /// <summary>Flat ground, a sun, the catalogue and the fight's set (ignored when it is not built).</summary>
        private IEnumerator Arena()
        {
#if UNITY_EDITOR
            _cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            _assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#endif
            if (_cat == null || _assets == null || _assets.Locomotion == null) { Assert.Ignore("no Rocketbox catalogue or locomotion built"); yield break; }
            if (_assets.Combat == null || _assets.Combat.Controller == null) { Assert.Ignore("the fight's motion is not built (Second Face/Build the fight's motion and weapons)"); yield break; }
            yield return BootTests.Clear();
            Content();
            _root = new GameObject("combat arena");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(_root.transform);
            ground.transform.localScale = new Vector3(80f, 1f, 80f); ground.transform.position = new Vector3(0f, -0.5f, 0f);
            var sun = new GameObject("sun").AddComponent<Light>();
            sun.transform.SetParent(_root.transform);
            sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
            _host = _root.AddComponent<Host>();
            _fx = new CombatFx(_root.transform);
        }

        private static BattleUnit Unit(string id, string weapon)
        {
            var inv = Inv.Empty();
            if (weapon != null) { Inv.AddItem(inv, Inv.MakeItem(weapon)); Inv.Equip(inv, 0); }
            var c = new Combatant { Id = id, Name = id, Team = "test", Sheet = Sheet.Empty(id), Inv = inv, Ap = 8, Morale = 60 };
            var u = new BattleUnit { C = c };
            u.Place(0, 0);
            return u;
        }

        /// <summary>A person as the game makes them, in a fight's view holding <paramref name="weapon"/>.</summary>
        private AnimatedUnitView Person(string id, Vector3 at, string weapon)
        {
            var go = Object.Instantiate(_cat.Get(id), at, Quaternion.identity, _root.transform);
            go.name = "fighter_" + id;
            var p = RbPeople.Of(id);
            RbDress.Apply(go, RbPeople.DyesFor(p, "combat_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null));
            var a = go.GetComponentInChildren<Animator>();
            Assert.That(a, Is.Not.Null, id + "'s animator");
            var amb = PeopleService.Animate(a, _assets.Locomotion, id, p?.Male ?? true);
            if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Assert.That(Fighter.HasLayers(a), Is.True, "the people's controller carries the fight's layers");
            _bodies.Add(go);
            var view = CombatViews.ForBody(Unit(id, weapon), go.transform, _host, _fx, _assets.Combat, female: p != null ? !p.Male : id.Contains("Female"), theirs: false);
            Assert.That(view, Is.Not.Null, id + "'s view");
            return view;
        }

        private static IEnumerator Wait(float s) { for (var t = 0f; t < s; t += Time.deltaTime) yield return null; }

        /// <summary>Writes tools/unity/motion/aim_blades.json (ruled 2026-12-03, the determinism fix's facing): a long gun's line against
        /// the body's front (degrees about up, + to the right) while rifle_aim holds, per sex: the mean over one cycle of the hold's loop
        /// at full weight, in 1/60 s steps, on the game's own people holding the carbine with the aim IK off (the clip's own blade, ruled 2026-12-03), aimed at a point 8 m ahead as the game aims
        /// (OnAim), with the spread over the frames. Core's AimBlades is generated from it (tools/unity/motion/export_applied_steps.py):
        /// the logic faces a body that aims a long gun at the target's heading less it, so the gun, not the chest, points at the target.
        /// AppliedStepsTests checks the generated table against the file and each row's hash against its clip's .fbx.</summary>
        [UnityTest, Explicit("writes tools/unity/motion/aim_blades.json; run by name when an aim clip or a long gun's grip changes"), Timeout(600000)]
        public IEnumerator WriteTheAimBladeTable()
        {
            var tools = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "unity", "motion"));
            Assert.That(Directory.Exists(tools), Is.True, tools);
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            // (the clip's own blade: without the turn the body gets behind a long gun, which is built on this table)
            LongGunStance.Off = true;
            yield return Arena();
            var wrong = new List<string>();
            var rows = new Newtonsoft.Json.Linq.JObject();
            foreach (var id in new[] { Man, Woman })
            {
                var v = Person(id, Vector3.zero, "w_carbine556");
                var f = v.Fighter;
                yield return Wait(1.2f);
                var at = v.Body.position + v.Body.forward * 8f;
                yield return v.OnAim(at);
                f.ClearAim();
                for (var w = 0f; w < 4f && !(f.Is("rifle_aim") && f.FullWeight > 0.99f); w += Time.deltaTime) yield return null;
                // (ruled 2026-12-03, P6: the clip's own blade, the aim IK off: its weight runs out in 0.15 s; waited twice that)
                yield return Wait(0.3f);
                if (!f.Is("rifle_aim") || f.Weapon == null) { wrong.Add($"{id}: never held rifle_aim with the gun in hand ({f.Current})"); continue; }
                var clip = CombatMotion.State("rifle_aim").ClipFor(f.Female);
                var len = f.Set.Length("rifle_aim", f.Female);
                var a = new List<double>();
                var since = 0f;
                for (var t = 0f; t < len; t += Time.deltaTime)
                {
                    // (the hold kept: aimed again at the same point well inside the lowering delay; the body is already turned to it)
                    if (since >= 0.4f) { since = 0f; yield return v.OnAim(at); f.ClearAim(); }
                    if (!f.Is("rifle_aim") || f.FullWeight < 0.99f || f.Weapon == null) { wrong.Add($"{id}: the hold left for {f.Current} after {t:0.00} s"); break; }
                    var front = v.Body.forward; front.y = 0f;
                    var line = f.Weapon.forward; line.y = 0f;
                    a.Add(Vector3.SignedAngle(front.normalized, line.normalized, Vector3.up));
                    since += Time.deltaTime;
                    yield return null;
                }
                var toAt = at - v.Body.position; toAt.y = 0f;
                var full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", $"{CombatMotion.Folder}/{clip}.fbx"));
                string hash;
                using (var sha = System.Security.Cryptography.SHA256.Create()) hash = string.Concat(sha.ComputeHash(File.ReadAllBytes(full)).Select(b => b.ToString("x2")));
                var sex = f.Female ? "f" : "m";
                if (a.Count > 0)
                    rows[sex] = new Newtonsoft.Json.Linq.JObject
                    {
                        ["state"] = "rifle_aim", ["clip"] = clip, ["fbx_sha256"] = hash, ["body"] = id, ["gun"] = "w_carbine556",
                        ["deg"] = System.Math.Round(a.Average(), 3), ["min"] = System.Math.Round(a.Min(), 3), ["max"] = System.Math.Round(a.Max(), 3), ["frames"] = a.Count,
                        ["targetFromFront"] = System.Math.Round(Vector3.SignedAngle(v.Body.forward, toAt.normalized, Vector3.up), 3),
                    };
                Debug.Log($"AimBladeTableTests: aim blade {id} ({sex}) {clip}: mean {(a.Count > 0 ? a.Average() : double.NaN):0.000} deg over {a.Count} frames"
                          + $" (min {(a.Count > 0 ? a.Min() : double.NaN):0.000}, max {(a.Count > 0 ? a.Max() : double.NaN):0.000}); target from the front {Vector3.SignedAngle(v.Body.forward, toAt.normalized, Vector3.up):0.000}");
                Object.Destroy(v.Body.gameObject);
                yield return null;
            }
            Time.captureDeltaTime = keep;
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            var doc = new Newtonsoft.Json.Linq.JObject
            {
                ["what"] = "A long gun's line against the body's front while rifle_aim holds (degrees about up, + to the right), per sex: the logic faces an aiming body at the target's heading less it (docs/COMBAT.md, the STEP: the facing).",
                ["generator"] = "SecondFace.Tests.AimBladeTableTests.WriteTheAimBladeTable (PlayMode, Explicit: run by name, commit the result)",
                ["generated"] = System.DateTime.UtcNow.ToString("yyyy-MM-dd"),
                ["method"] = "the game's own person (RbPeople, dressed, its Fighter) holding w_carbine556, OnAim at a point 8 m ahead with the aim IK cleared the frame it is asked (the clip's own blade), 1/60 s steps; once the hold weighs 0.99 or more, the gun's forward against the body's forward (both flat) each frame over one cycle of the hold's clip, aimed again at the same point every 0.4 s so it does not lower; deg = the mean, min/max = the frames' spread; learnt = the runtime value then (the old rule, removed with this table); targetFromFront = the aimed point from the body's front at the end.",
                ["blades"] = rows,
            };
            var outPath = Path.Combine(tools, "aim_blades.json");
            File.WriteAllText(outPath + ".tmp", doc.ToString(Newtonsoft.Json.Formatting.Indented) + "\n");
            if (File.Exists(outPath)) File.Delete(outPath);
            File.Move(outPath + ".tmp", outPath);
        }
    }
}
