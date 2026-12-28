using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Stats;
using SecondFace.Core.World;
using SecondFace.Game;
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
    /// The floating origin (Game/World/WorldOrigin.cs, docs/MOTION_ROOT_CAUSE.md §19): a rebase moves no bone of anyone, mid-walk,
    /// mid-fight, mid-fall or mid-conversation, and no agent loses its way; a save round-trips across a rebase; no transform keeps the old
    /// origin in its local place (the containers); a fight begins re-centred and ends with the world whole; the streamer's preparations in
    /// flight land where the world now is. How alike the people stand at the box's edge is FloatingOriginPrecisionTests'.
    /// </summary>
    public class FloatingOriginTests : IPrebuildSetup
    {
        /// <summary>The places stand as the app has them (run by itself, it played in the committed copies, however old).</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        private static readonly string[] Bodies = { "Female_Adult_01", "Business_Female_02", "Male_Adult_08", "Construction_Male_03" };
        private static readonly HumanBodyBones[] Chain =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
        };
        private readonly List<GameObject> _made = new();

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var g in _made) if (g != null) Object.Destroy(g);
            _made.Clear();
            SetManaged(false);
            yield return BootTests.Clear();   // (the origin back at Unity's too)
        }

        // (the clearance's managed step where the tree has the job beside it: the twins' tolerances are the managed step's)
        private static void SetManaged(bool on) => typeof(ArmClearance).GetField("ManagedStep", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.SetValue(null, on);

        // ------------------------------------------------------------------------------------------------ the twins

        private sealed class Pair
        {
            public string Id; public Animator A, B; public Transform RA, RB; public bool Female; public AnimatedUnitView VA, VB;
            public readonly Vector3[] PA = new Vector3[Chain.Length], PB = new Vector3[Chain.Length];
            public readonly Quaternion[] QA = new Quaternion[Chain.Length], QB = new Quaternion[Chain.Length];
            public bool Has;
        }

        /// <summary>After every system: each bone root-relative in both twins, their difference, and each twin's own one-frame step
        /// (the rebase's frame is checked against its neighbours).</summary>
        [DefaultExecutionOrder(10000)]
        private sealed class Watcher : MonoBehaviour
        {
            public List<Pair> Pairs; public bool On;
            public float Deg, M; public string Where = "";
            /// <summary>When set: every frame, for each pair, twin and bone of the chain, its root-relative place and turn (x, y, z; x, y, z, w)
            /// and its world place's largest coordinate, appended (the guard's runs).</summary>
            public List<float[]> Rec;
            // each frame's largest own step (root-relative, m and degrees) per twin, for the continuity check
            public readonly List<(int Frame, float M, float Deg)> Steps = new();
            private void LateUpdate()
            {
                if (Rec != null)
                {
                    var row = new float[Pairs.Count * 2 * Chain.Length * 8];
                    var k = 0;
                    foreach (var p in Pairs)
                        foreach (var (an, root) in new[] { (p.A, p.RA), (p.B, p.RB) })
                        {
                            var inv = Quaternion.Inverse(root.rotation);
                            for (var i = 0; i < Chain.Length; i++, k += 8)
                            {
                                var t = an.GetBoneTransform(Chain[i]);
                                if (t == null) continue;
                                var rp = inv * (t.position - root.position); var rq = inv * t.rotation; var wp = t.position;
                                row[k] = rp.x; row[k + 1] = rp.y; row[k + 2] = rp.z;
                                row[k + 3] = rq.x; row[k + 4] = rq.y; row[k + 5] = rq.z; row[k + 6] = rq.w;
                                row[k + 7] = Mathf.Max(Mathf.Abs(wp.x), Mathf.Max(Mathf.Abs(wp.y), Mathf.Abs(wp.z)));
                            }
                        }
                    Rec.Add(row);
                }
                if (!On) return;
                float sm = 0f, sd = 0f;
                foreach (var p in Pairs)
                {
                    var ia = Quaternion.Inverse(p.RA.rotation); var ib = Quaternion.Inverse(p.RB.rotation);
                    for (var i = 0; i < Chain.Length; i++)
                    {
                        var a = p.A.GetBoneTransform(Chain[i]); var b = p.B.GetBoneTransform(Chain[i]);
                        if (a == null || b == null) continue;
                        var pa = ia * (a.position - p.RA.position); var pb = ib * (b.position - p.RB.position);
                        var qa = ia * a.rotation; var qb = ib * b.rotation;
                        var d = (pa - pb).magnitude; var g = (float)ClearanceAngle(a.localRotation, b.localRotation);
                        if (d > M) { M = d; Where = $"{p.Id} {Chain[i]}"; }
                        Deg = Mathf.Max(Deg, g);
                        if (p.Has)
                        {
                            sm = Mathf.Max(sm, Mathf.Max((pa - p.PA[i]).magnitude, (pb - p.PB[i]).magnitude));
                            sd = Mathf.Max(sd, Mathf.Max((float)ClearanceAngle(p.QA[i], qa), (float)ClearanceAngle(p.QB[i], qb)));
                        }
                        p.PA[i] = pa; p.PB[i] = pb; p.QA[i] = qa; p.QB[i] = qb;
                    }
                    p.Has = true;
                }
                Steps.Add((Time.frameCount, sm, sd));
            }
        }

        /// <summary>The angle between two turns, in double (Quaternion.Angle reads under 0.162° as 0).</summary>
        private static double ClearanceAngle(Quaternion a, Quaternion b)
        {
            double rw = a.w * (double)b.w + a.x * (double)b.x + a.y * (double)b.y + a.z * (double)b.z;
            double rx = a.w * (double)b.x - a.x * (double)b.w - a.y * (double)b.z + a.z * (double)b.y;
            double ry = a.w * (double)b.y + a.x * (double)b.z - a.y * (double)b.w - a.z * (double)b.x;
            double rz = a.w * (double)b.z - a.x * (double)b.y + a.y * (double)b.x - a.z * (double)b.w;
            return 2.0 * System.Math.Atan2(System.Math.Sqrt(rx * rx + ry * ry + rz * rz), System.Math.Abs(rw)) * 180.0 / System.Math.PI;
        }

        private IEnumerator Make(List<Pair> pairs, Vector3 at, Vector3 twin)
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/SecondFace/People/Locomotion.controller");
#else
            RocketboxCatalog cat = null; RuntimeAnimatorController controller = null;
#endif
            if (cat == null || controller == null) { Assert.Ignore("the cast's catalogue or the locomotion controller are not built"); yield break; }
            foreach (var g0 in new[] { at, twin })
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(g);
                g.transform.localScale = new Vector3(30f, 1f, 30f); g.transform.position = g0 + new Vector3(0f, -0.5f, 0f);
            }
            // identical ground under both twins from the first frame: the cubes' colliders synced where they were put (with the physics'
            // auto-sync off, the first frames' foot rays found the ground a twin was made on at its creation pose and the other's not,
            // and the twins' legs parted by 36-98°, MRC §19.3)
            Physics.SyncTransforms();
            var x = 0f;
            foreach (var id in Bodies)
            {
                var person = SecondFace.Core.Npc.RbPeople.Of(id);
                var pair = new Pair { Id = id, Female = !(person?.Male ?? id.Contains("Male")) };
                for (var k = 0; k < 2; k++)
                {
                    var w = Walker.Create(cat.Get(id), controller, (k == 0 ? at : twin) + new Vector3(x, 0f, 0f), 0f, person?.Male ?? id.Contains("Male"));
                    w.gameObject.name = "origin twin " + id;
                    _made.Add(w.gameObject);
                    RbDress.Apply(w.gameObject, SecondFace.Core.Npc.RbPeople.DyesFor(person, "walker_" + id, person?.Roles?.FirstOrDefault() ?? "settler", null));
                    if (w.Agent != null) w.Agent.enabled = false;
                    w.enabled = false;
                    if (k == 0) { pair.A = w.Animator; pair.RA = w.transform; } else { pair.B = w.Animator; pair.RB = w.transform; }
                }
                pairs.Add(pair);
                x += 1.8f;
            }
            yield return null;
        }

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }
        private static void Set(List<Pair> pairs, System.Action<Animator> f) { foreach (var p in pairs) { f(p.A); f(p.B); } }

        /// <summary>The town's states (standing, the walk, the jog, the sneak); <paramref name="rebaseAt"/> frames in, a rebase.</summary>
        private static IEnumerator Town(List<Pair> pairs, int rebaseAt = -1, Vector3 delta = default, List<int> rebased = null)
        {
            var f = 0;
            foreach (var (speed, sneak, n) in new[] { (0f, false, 90), (1.4f, false, 120), (3.2f, false, 90), (1f, true, 90), (0f, false, 60) })
            {
                Set(pairs, a => { a.SetFloat("Speed", speed); a.SetBool("Sneak", sneak); });
                for (var i = 0; i < n; i++, f++)
                {
                    if (f == rebaseAt) { WorldOrigin.Rebase(delta); rebased?.Add(Time.frameCount); }
                    yield return null;
                }
            }
        }

        private static IEnumerator FightLayer(List<Pair> pairs, int rebaseAt = -1, Vector3 delta = default, List<int> rebased = null)
        {
            var layer = pairs[0].A.GetLayerIndex(CombatMotion.FullLayer);
            Set(pairs, a => { a.SetLayerWeight(layer, 1f); var c = a.GetComponent<ArmClearance>(); if (c != null) c.Holding = true; });
            var f = 0;
            foreach (var s in CombatMotion.States.Where(s => s.Layer == CombatMotion.FullLayer && (s.Gate == "guard" || s.Gate == "ready" || s.Gate == "aim" || s.Gate == "strike")).Take(8))
            {
                foreach (var p in pairs)
                {
                    if (s.Only == (p.Female ? "m" : "f") || !p.A.HasState(layer, Animator.StringToHash(s.Name))) continue;
                    p.A.CrossFadeInFixedTime(s.Name, 0.1f, layer); p.B.CrossFadeInFixedTime(s.Name, 0.1f, layer);
                }
                for (var i = 0; i < 60; i++, f++)
                {
                    if (f == rebaseAt) { WorldOrigin.Rebase(delta); rebased?.Add(Time.frameCount); }
                    yield return null;
                }
            }
            Set(pairs, a => { a.SetLayerWeight(layer, 0f); var c = a.GetComponent<ArmClearance>(); if (c != null) c.Holding = false; });
            yield return Frames(30);
        }

        private (Watcher W, List<Pair> P) Watch(List<Pair> pairs)
        {
            var host = new GameObject("origin twins' watcher"); _made.Add(host);
            var w = host.AddComponent<Watcher>(); w.Pairs = pairs;
            return (w, pairs);
        }
        private static void Reset(Watcher w) { w.Deg = 0f; w.M = 0f; w.Where = ""; w.Steps.Clear(); foreach (var p in w.Pairs) p.Has = false; }

        /// <summary>A person made at the world's origin arrives as anyone made elsewhere does: FootPlant's first frame is an arrival
        /// wherever the body stands (its last place started at (0, 0, 0), and a body made within half a metre of it was taken as already
        /// standing there, MRC §19.3).</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator APersonMadeAtTheOriginArrivesAsAnyoneElse()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/SecondFace/People/Locomotion.controller");
#else
            RocketboxCatalog cat = null; RuntimeAnimatorController controller = null;
#endif
            if (cat == null || controller == null) { Assert.Ignore("the cast's catalogue or the locomotion controller are not built"); yield break; }
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(g);
            g.transform.localScale = new Vector3(20f, 1f, 20f); g.transform.position = new Vector3(0f, -0.5f, 0f);
            Physics.SyncTransforms();
            var made = new List<(Vector3 At, FootPlant Plant)>();
            foreach (var at in new[] { Vector3.zero, new Vector3(0.3f, 0f, 0.2f), new Vector3(4f, 0f, 0f) })
            {
                var w = Walker.Create(cat.Get("Female_Adult_01"), controller, at, 0f, false);
                w.gameObject.name = "arriving " + at; _made.Add(w.gameObject);
                if (w.Agent != null) w.Agent.enabled = false;
                w.enabled = false;
                made.Add((at, w.Animator.GetComponent<FootPlant>()));
            }
            yield return Frames(10);
            foreach (var (at, plant) in made)
            {
                Assert.That(plant, Is.Not.Null, $"made at {at}: a foot plant");
                Assert.That(plant.Arrivals, Is.EqualTo(1), $"made at {at}: arrived once, on its first frame");
            }
        }

        /// <summary>The frame of a rebase against its neighbours: no bone's own root-relative step in it is more than its neighbours'
        /// largest and the floor (m, degrees).</summary>
        private static string Jumps(Watcher w, List<int> rebased, float floorM = 0.001f, float floorDeg = 0.5f)
        {
            var bad = new List<string>();
            foreach (var r in rebased)
            {
                var k = w.Steps.FindIndex(s => s.Frame >= r);
                if (k < 0) continue;
                // (the rebase's own frame and the next, the agents' and the NavMesh's)
                for (var j = k; j <= k + 1 && j < w.Steps.Count; j++)
                {
                    var near = w.Steps.Where((s, i) => System.Math.Abs(i - j) is >= 2 and <= 5).ToList();
                    if (near.Count == 0) continue;
                    float m = near.Max(s => s.M), d = near.Max(s => s.Deg);
                    if (w.Steps[j].M > m + floorM || w.Steps[j].Deg > d + floorDeg)
                        bad.Add($"frame {w.Steps[j].Frame}: a step of {w.Steps[j].M * 1000f:0.0} mm {w.Steps[j].Deg:0.00}° against its neighbours' {m * 1000f:0.0} mm {d:0.00}°");
                }
            }
            return string.Join("; ", bad);
        }

        /// <summary>A float's step at a coordinate's magnitude (m).</summary>
        private static float Spacing(float v) => v < 1e-30f ? 1.4e-45f : Mathf.Pow(2f, Mathf.Floor(Mathf.Log(v, 2f)) - 23f);

        /// <summary>(b)'s sequence on fresh twins (a chunk apart: the rebase takes one to the origin and the other a chunk the other way): the
        /// walk, the fight's states, the fall; one rebase, in segment <paramref name="segment"/> (0 the walk, 150 frames in; 1 the fight's
        /// states, 200 frames in; 2 the fall, 40 frames in; -1 none: the control). Every frame recorded into <paramref name="rec"/>; each
        /// segment's rebase point (whether or not it rebases) into <paramref name="atRecord"/>; the rebased segment's Jumps and every
        /// segment's twins apart into the lists. The people systems in <paramref name="off"/> are switched off on both twins.</summary>
        /// <summary>The record at which the last sequence's fall began (its records from there on), or -1 with no fall.</summary>
        private int _fallAt = -1;

        private IEnumerator BSequence(int segment, List<float[]> rec, List<int> atRecord, List<string> jumps, List<string> apart, HashSet<System.Type> off = null)
        {
            _fallAt = -1;
            var pairs = new List<Pair>();
            yield return Make(pairs, Vector3.zero, new Vector3(WorldOrigin.Step, 0f, 0f));
            // (the people systems named in <paramref name="off"/> switched off on both twins: (b)'s floor and its sets)
            if (off != null)
                foreach (var p in pairs)
                    foreach (var root in new[] { p.RA, p.RB })
                        foreach (var ty in off)
                            foreach (var c in root.GetComponentsInChildren(ty, true))
                                if (c is Behaviour b) b.enabled = false;
            var (w, _) = Watch(pairs);
            w.Rec = rec;
            yield return Frames(30);
            var rebased = new List<int>();
            void Note() { atRecord.Add(rec.Count); }
            // the walk
            Reset(w); w.On = true;
            {
                var f = 0;
                foreach (var (speed, sneak, n) in new[] { (0f, false, 90), (1.4f, false, 120), (3.2f, false, 90), (1f, true, 90), (0f, false, 60) })
                {
                    Set(pairs, a => { a.SetFloat("Speed", speed); a.SetBool("Sneak", sneak); });
                    for (var i = 0; i < n; i++, f++)
                    {
                        if (f == 150) { if (segment == 0) { WorldOrigin.Rebase(new Vector3(-WorldOrigin.Step, 0f, 0f)); rebased.Add(Time.frameCount); } Note(); }
                        yield return null;
                    }
                }
            }
            w.On = false;
            jumps.Add(segment == 0 ? Jumps(w, rebased) : "");
            apart.Add($"walk {w.Deg:0.000}° {w.M * 1000f:0.0} mm ({w.Where})");
            rebased.Clear();
            Reset(w); w.On = true;
            {
                var layer = pairs[0].A.GetLayerIndex(CombatMotion.FullLayer);
                Set(pairs, a => { a.SetLayerWeight(layer, 1f); var c = a.GetComponent<ArmClearance>(); if (c != null) c.Holding = true; });
                var f = 0;
                foreach (var st in CombatMotion.States.Where(st => st.Layer == CombatMotion.FullLayer && (st.Gate == "guard" || st.Gate == "ready" || st.Gate == "aim" || st.Gate == "strike")).Take(8))
                {
                    foreach (var p in pairs)
                    {
                        if (st.Only == (p.Female ? "m" : "f") || !p.A.HasState(layer, Animator.StringToHash(st.Name))) continue;
                        p.A.CrossFadeInFixedTime(st.Name, 0.1f, layer); p.B.CrossFadeInFixedTime(st.Name, 0.1f, layer);
                    }
                    for (var i = 0; i < 60; i++, f++)
                    {
                        if (f == 200) { if (segment == 1) { WorldOrigin.Rebase(new Vector3(WorldOrigin.Step, 0f, 0f)); rebased.Add(Time.frameCount); } Note(); }
                        yield return null;
                    }
                }
                Set(pairs, a => { a.SetLayerWeight(layer, 0f); var c = a.GetComponent<ArmClearance>(); if (c != null) c.Holding = false; });
                yield return Frames(30);
            }
            w.On = false;
            jumps.Add(segment == 1 ? Jumps(w, rebased) : "");
            apart.Add($"the fight's states {w.Deg:0.000}° {w.M * 1000f:0.0} mm ({w.Where})");
            // the fall: the fight's own views, the ragdoll handed the body, a rebase while it falls
#if UNITY_EDITOR
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#else
            WorldAssets assets = null;
#endif
            if (assets != null && assets.Combat != null)
            {
                if (Registry.Items.Count == 0)
                {
                    var db = new ContentDb();
                    foreach (var name in ContentDb.Registries) db.Load(name, System.IO.File.ReadAllText(System.IO.Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                    Registry.Load(db);
                }
                var fxRoot = new GameObject("origin fx"); _made.Add(fxRoot);
                var fx = new CombatFx(fxRoot.transform);
                foreach (var p in pairs)
                {
                    BattleUnit U() { var u = new BattleUnit { C = new Combatant { Id = p.Id, Name = p.Id, Team = "gate", Sheet = Sheet.Empty(p.Id), Inv = Inv.Empty(), Ap = 8, Morale = 60 } }; u.Place(0, 0); return u; }
                    p.VA = CombatViews.ForBody(U(), p.RA, w, fx, assets.Combat, p.Female, theirs: false);
                    p.VB = CombatViews.ForBody(U(), p.RB, w, fx, assets.Combat, p.Female, theirs: false);
                }
                yield return Frames(60);
                rebased.Clear();
                Reset(w); w.On = true;
                _fallAt = rec.Count;
                foreach (var p in pairs) { p.VA?.OnFall(p.RA.position + Vector3.forward * 2f); p.VB?.OnFall(p.RB.position + Vector3.forward * 2f); }
                yield return Frames(40);
                if (segment == 2) { WorldOrigin.Rebase(new Vector3(-WorldOrigin.Step, 0f, 0f)); rebased.Add(Time.frameCount); }
                Note();
                yield return Frames(150);
                w.On = false;
                // (the fall is chaotic: the twins part by the ragdoll's own band, 89-133 mm near the origin, §19.2; a missed holder
                // would show as a jump in a twin's own step, which is what is checked)
                jumps.Add(segment == 2 ? Jumps(w, rebased, 0.02f, 5f) : "");
            }
            w.Rec = null;
            foreach (var g in _made) if (g != null) Object.Destroy(g);
            _made.Clear();
            WorldOrigin.Reset();   // (the next run from the same origin)
            yield return null; yield return null;
        }

        /// <summary>The whole people stack is deterministic: the same twins and sequence (the walk, the fight's states), every people system
        /// on, twice from the same fixed clock, bit-identical on every frame (each bone's root-relative place and turn). Without it no twin
        /// comparison and no control proves anything; it is (b)'s precondition too. The clock is started a frame before anyone is made (the
        /// frame it is set in still runs on real time). The fall that follows is recorded only (the reason below).</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TwoRunsOfThePeopleStackAreBitIdentical()
        {
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            yield return null;
            SetManaged(true);
            try
            {
                var one = new List<float[]>(); var two = new List<float[]>(); var at1 = new List<int>(); var at2 = new List<int>();
                yield return BSequence(-1, one, at1, new List<string>(), new List<string>());
                var fall1 = _fallAt;
                yield return BSequence(-1, two, at2, new List<string>(), new List<string>());
                var fall2 = _fallAt;
                Assert.That(two.Count, Is.EqualTo(one.Count), "the same frames in both runs");
                Assert.That(fall2, Is.EqualTo(fall1), "the fall begins at the same record in both runs");
                var covered = fall1 >= 0 ? fall1 : one.Count;
                var segs = new[] { "the walk", "the fight's states", "the fall" };
                // (the fall is recorded only, ruled 2026-11-28: two runs' falls part at their first step after the ragdoll is handed the body, with
                // PhysX's Enhanced Determinism off, as the project has it, and on alike (measured both ways, 2026-11-28), the actors added and
                // removed between runs; the walk and the fight's states before it are bit-identical, and a missed holder in the fall shows as a
                // jump in a twin's own step, which (b) checks)
                for (var r = 0; r < covered; r++)
                    for (var e = 0; e < one[r].Length; e++)
                        if (one[r][e] != two[r][e])
                        {
                            var seg = at1.Count(a => a <= r) - 1;
                            Assert.Fail($"the two runs part at record {r} of {one.Count} ({(seg >= 0 && seg < segs.Length ? "after " + segs[seg] + "'s point" : "before the walk's point")}), {Chain[(e / 8) % Chain.Length]} [{e % 8}]: {one[r][e]:R} against {two[r][e]:R}");
                        }
                var part = -1;
                for (var r = covered; r < one.Count && part < 0; r++)
                    for (var e = 0; e < one[r].Length; e++)
                        if (one[r][e] != two[r][e]) { part = r; break; }
                Debug.Log($"FloatingOriginTests: the people stack, two runs bit-identical over {covered} frames (the walk and the fight's states); " +
                          $"the fall (records {covered}-{one.Count - 1}, recorded only) {(part < 0 ? "bit-identical too" : $"parts at record {part}, its step {part - covered + 1}")}");
            }
            finally { Time.captureDeltaTime = keep; }
        }

        /// <summary>Every people system that acts on the twins' bones here (they have no fighter until the fall): the guard's floor runs
        /// with all of them off.</summary>
        private static readonly System.Type[] PeopleSystems = { typeof(FootPlant), typeof(Gaze), typeof(ArmClearance), typeof(HandPose), typeof(SeatTurn), typeof(BodySkin) };

        /// <summary>The people systems that choose between branches (a foot's lock held or let go, the arm's side and contact chosen by a
        /// largest-of): a rounding-sized change of input can change their output by more than its own size. The others (Gaze, HandPose,
        /// SeatTurn, BodySkin) are continuous in their inputs.</summary>
        private static readonly System.Type[] BranchingSystems = { typeof(FootPlant), typeof(ArmClearance) };

        /// <summary>(b)'s bound for the branching systems, in float steps over the floor (ruled 2026-11-28, option B, MRC §19.5).</summary>
        private const float BranchingBound = 10f;

        /// <summary>(b) A rebase mid-walk, mid-fight's states and mid-fall moves no bone of anyone. Against a control: the same twins and
        /// sequence twice, without the rebase and with it, bit-identical on every frame before the rebase (a drifting control, the capture
        /// clock's real-time start, §18, proves nothing: the test fails on it and says so).
        /// <para>The floor (ruled 2026-11-28, MRC §19.5): in the rebase's frame and the next, each bone's root-relative step off the
        /// control's, measured in the same frame with every people system off. It is the engine's own: a 512 m shift moves the bones' world
        /// coordinates across magnitudes, and the Animator's and the transforms' arithmetic rounds differently at the new place (with every
        /// people system off a rebase's frame read 2.0-2.2 float steps, 0.068 mm on a foot mid-walk and 0.12 mm mid-fight, rf1 and u1). It is
        /// measured here, per bone and frame, each run, not assumed.</para>
        /// <para>The bounds (ruled 2026-11-28, option B), from two populations measured apart. Precision: a shifted stored point re-rounds
        /// at its new coordinate, and a system that differences two of them or branches on them carries that rounding on, 1.5-4.4 float
        /// steps over the floor (all on: 4.1 mid-walk on a hand, 3.6 mid-fight on a shank; ArmClearance alone 4.4, FootPlant alone 4.0;
        /// rf1, rf2, u1). Holders: a world point kept across the rebase and not shifted reads the whole 512 m as a speed or a pull, 221.8
        /// float steps and more (FootPlant's sole points before they were shifted, b1; a locked foot 1 m, §19.3). The continuous systems are
        /// asserted at the floor and one float step (alone they read the floor exactly, rf1 and rf2: 2.0 steps, as with every system off);
        /// the branching systems at the floor and <see cref="BranchingBound"/> steps, 2.3 times the largest precision excess (4.4) and 22
        /// times below the smallest holder (221.8). More than that is read as a holder: a world point the rebase did not shift (§19.1).
        /// FootPlant's own 2-4 steps are its arithmetic, by reading its stored points: every world point it keeps across frames (its
        /// ends, from, was, last, shown, sole points, the legs' pins and the locks' places) is shifted in <c>OnRebase</c>; each re-rounds
        /// at its new coordinate by up to half a float step, and the sole's speed and the locks' pull difference two such points over one
        /// frame, so the leg's solve carries a few float steps to the shank (0.24 mm against a 0.061 mm step there, rf2); a missed point
        /// would read hundreds.</para>
        /// <para>Three sets, each its own control: every people system off (the floor, the walk and the fight); the continuous systems
        /// only, FootPlant and ArmClearance off (asserted at the floor and one float step, every bone, mid-walk and mid-fight); every
        /// system on (asserted at the floor and <see cref="BranchingBound"/> steps, every bone, mid-walk and mid-fight). Nothing is
        /// recorded only.</para>
        /// <para>Mid-fall the control parts at the fall's first step (the ragdoll does not repeat, the reason below), so the control's
        /// guard is recorded only and the check there is each twin's own step against its neighbours' (Jumps), asserted in both sets with
        /// systems on. Where a bit-identical control exists the neighbour check is not used: it flagged the walk's own hand swing at its
        /// peak (57.8 mm against its neighbours' 54.7), which the control shares. How far the twins part after the rebase is recorded:
        /// the branching systems' choices can part them until item (iv) makes those choices continuous.</para></summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator ARebaseMovesNoBoneMidWalkMidFightAndMidFall()
        {
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            // (the fixed clock a frame before anyone is made: the frame it is set in still runs on real time, and twins made in it stepped
            // differently from those made later, MRC §19.3)
            yield return null;
            SetManaged(true);
            try
            {
                var segs = new[] { "mid-walk", "mid-fight", "mid-fall" };
                const int Stride = 8;
                // (the fall is recorded only, ruled 2026-11-28: two runs' falls part at their first step after the ragdoll is handed the body, with
                // PhysX's Enhanced Determinism off, as the project has it, and on alike (measured both ways, 2026-11-28), the actors added and
                // removed between runs; the walk and the fight's states before it are bit-identical, and a missed holder in the fall shows as a
                // jump in a twin's own step, which is checked there)
                var sets = new (string Name, HashSet<System.Type> Off, int Segments, float Bound)[]
                {
                    ("every people system off (the floor)", new HashSet<System.Type>(PeopleSystems), 2, 0f),
                    ("the continuous systems only (FootPlant and ArmClearance off)", new HashSet<System.Type>(BranchingSystems), 3, 1f),
                    ("every people system on", new HashSet<System.Type>(), 3, BranchingBound),
                };
                var controls = new List<float[]>[sets.Length]; var moveds = new List<float[]>[sets.Length][]; var ats = new List<int>[sets.Length];
                var jumpsOf = new List<string>[sets.Length]; var apartOf = new List<string>[sets.Length];
                int fallC = -1;
                for (var s = 0; s < sets.Length; s++)
                {
                    controls[s] = new List<float[]>(); ats[s] = new List<int>(); moveds[s] = new List<float[]>[segs.Length];
                    jumpsOf[s] = new List<string>(); apartOf[s] = new List<string>();
                    yield return BSequence(-1, controls[s], ats[s], new List<string>(), new List<string>(), sets[s].Off);
                    if (s == 0) fallC = _fallAt;
                    Assert.That(_fallAt, Is.EqualTo(fallC), $"{sets[s].Name}: the fall begins at the same record as the floor's");
                    Assert.That(ats[s], Is.EqualTo(ats[0]), $"{sets[s].Name}: the rebase points at the same records as the floor's");
                    var control = controls[s]; var atC = ats[s];
                    for (var r = 0; r < sets[s].Segments && r < atC.Count; r++)
                    {
                        var moved = new List<float[]>(); var atM = new List<int>(); var jumps = new List<string>(); var apart = new List<string>();
                        yield return BSequence(r, moved, atM, jumps, apart, sets[s].Off);
                        Assert.That(atM, Is.EqualTo(atC), $"{sets[s].Name}, {segs[r]}: the rebase points at the same records in both runs");
                        Assert.That(moved.Count, Is.EqualTo(control.Count), $"{sets[s].Name}, {segs[r]}: the same frames in both runs");
                        Assert.That(_fallAt, Is.EqualTo(fallC), $"{sets[s].Name}, {segs[r]}: the fall begins at the same record in both runs");
                        // the precondition: bit-identical on every frame before the rebase, the fall's excepted
                        var pre = fallC >= 0 ? System.Math.Min(atC[r], fallC) : atC[r];
                        for (var k = 0; k < pre; k++)
                            for (var e = 0; e < control[k].Length; e++)
                                if (control[k][e] != moved[k][e])
                                    Assert.Fail($"{sets[s].Name}, {segs[r]}: the control is not bit-identical to the rebased run before the rebase (record {k} of {atC[r]}, entry {e}: {control[k][e]:R} against {moved[k][e]:R}); a guard against a drifting control proves nothing (§18: the capture clock's real-time start)");
                        moveds[s][r] = moved;
                        jumpsOf[s].Add(r < jumps.Count ? jumps[r] : ""); apartOf[s].Add(r < apart.Count ? apart[r] : "");
                    }
                }
                // a bone's step off its control in record k (m), and the largest world coordinate it stood at over the two records
                static float Off(List<float[]> c, List<float[]> m, int k, int e)
                {
                    var sc = new Vector3(c[k][e] - c[k - 1][e], c[k][e + 1] - c[k - 1][e + 1], c[k][e + 2] - c[k - 1][e + 2]);
                    var sm = new Vector3(m[k][e] - m[k - 1][e], m[k][e + 1] - m[k - 1][e + 1], m[k][e + 2] - m[k - 1][e + 2]);
                    return (sm - sc).magnitude;
                }
                static float Mag(List<float[]> c, List<float[]> m, int k, int e) => Mathf.Max(Mathf.Max(c[k][e + 7], c[k - 1][e + 7]), Mathf.Max(m[k][e + 7], m[k - 1][e + 7]));
                string Bone(int e) => $"{Bodies[e / Stride / (2 * Chain.Length)]} {((e / Stride / Chain.Length) % 2 == 0 ? "A" : "B")} {Chain[(e / Stride) % Chain.Length]}";
                var lines = new List<string>(); var fails = new List<string>();
                for (var s = 0; s < sets.Length; s++)
                {
                    var parts = new List<string>();
                    for (var r = 0; r < segs.Length; r++)
                    {
                        if (moveds[s][r] == null) continue;
                        var control = controls[s]; var moved = moveds[s][r]; var at = ats[s][r];
                        var inFall = fallC >= 0 && at >= fallC;
                        float worst = 0f, worstFloor = 0f; var where = "";
                        for (var k = at; k <= at + 1 && k < control.Count; k++)
                        {
                            if (k < 1) continue;
                            for (var e = 0; e + Stride <= control[k].Length; e += Stride)
                            {
                                var d = Off(control, moved, k, e);
                                var floor = !inFall && moveds[0][r] != null ? Off(controls[0], moveds[0][r], k, e) : 0f;
                                if (s == 0) floor = 0f;   // (the floor's own set: its steps off the control, in float steps)
                                var step = Spacing(Mag(control, moved, k, e));
                                var over = (d - floor) / step;
                                if (over > worst) { worst = over; worstFloor = floor; where = $"record {k}, {Bone(e)}: {d * 1000f:0.0000} mm against the floor's {floor * 1000f:0.0000} mm, a step there {step * 1000f:0.0000} mm"; }
                            }
                        }
                        parts.Add($"{segs[r]} {worst:0.0} float steps {(s == 0 ? "off the control" : $"over the floor (bound {sets[s].Bound:0})")} ({where}){(inFall ? ", recorded only (the fall)" : "")}");
                        if (s > 0 && !inFall && worst > sets[s].Bound)
                            fails.Add($"{sets[s].Name}, {segs[r]}: a bone's step {worst:0.0} float steps over the floor, past the bound of {sets[s].Bound:0} ({where})" +
                                      (s == 2 ? "; read as a holder: a world point kept across the rebase and not shifted (§19.1)" : "; a continuous system's step above the floor and one float step"));
                    }
                    var fallJumps = jumpsOf[s].Count > 2 ? jumpsOf[s][2] : "";
                    if (s > 0 && !string.IsNullOrEmpty(fallJumps)) fails.Add($"{sets[s].Name}, mid-fall: a bone jumps in the rebase's frames ({fallJumps})");
                    lines.Add($"{sets[s].Name}: {string.Join("; ", parts)}{(s > 0 ? $"; mid-fall Jumps [{fallJumps}]" : "")}; the twins apart (recorded): {string.Join("; ", apartOf[s])}");
                }
                Debug.Log($"FloatingOriginTests: (b) against the control, three sets: {string.Join(" || ", lines)}");
                Assert.That(fails, Is.Empty, string.Join("\n", fails));
            }
            finally { Time.captureDeltaTime = keep; }
        }

        // ------------------------------------------------------------------------------------------------ in the game

        /// <summary>(b, c) In Shale with its people about: a rebase mid-walk keeps every agent on the NavMesh and the walker on their way
        /// (its goal shifted with the world); mid-conversation the camera keeps its framing; a save made before a rebase loads after it
        /// to the same world place.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator InShaleARebaseKeepsTheWayTheViewAndTheSave()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            Assert.That(System.Math.Abs(WorldOrigin.OX) + System.Math.Abs(WorldOrigin.OZ), Is.GreaterThan(0), "the walk began with the world rebased about Shale");
            Assert.That(walk.Walker.transform.position.magnitude, Is.LessThan(WorldOrigin.Box * 1.5f), "the walker near Unity's origin");
            int OnMesh() => Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Count(a => a.isActiveAndEnabled && a.isOnNavMesh);
            // the walk
            var ahead = walk.Walker.transform.position + walk.Walker.transform.forward * 12f;
            if (UnityEngine.AI.NavMesh.SamplePosition(ahead, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) walk.Walker.GoTo(hit.position);
            for (var i = 0; i < 20; i++) yield return null;
            var agent = walk.Walker.Agent;
            var hadPath = agent.hasPath; var goalW = WorldOrigin.ToWorld(agent.destination); var atW = WorldOrigin.ToWorld(walk.Walker.transform.position);
            var on0 = OnMesh();
            var d = new Vector3(WorldOrigin.Step, 0f, -WorldOrigin.Step);
            WorldOrigin.Rebase(d);
            for (var i = 0; i < 4; i++) yield return null;
            var on1 = OnMesh();
            Debug.Log($"FloatingOriginTests: agents on the NavMesh {on0} -> {on1}; the walker's path {hadPath} -> {agent.hasPath}, goal {goalW} -> {WorldOrigin.ToWorld(agent.destination)}");
            Assert.That(on1, Is.EqualTo(on0), "no agent left the NavMesh in the rebase");
            Assert.That(Vector3.Distance(WorldOrigin.ToWorld(walk.Walker.transform.position), atW), Is.LessThan(1.5f), "the walker where they were in the world");
            if (hadPath && agent.hasPath) Assert.That(Vector3.Distance(WorldOrigin.ToWorld(agent.destination), goalW), Is.LessThan(0.2f), "on their way to the same world point");
            // the save before a rebase, loaded after it
            walk.Walker.Steer(Vector3.zero, 0f);
            for (var i = 0; i < 30; i++) yield return null;
            var savedW = WorldOrigin.ToWorld(walk.Walker.Footing);
            Assert.That(boot.Save("origin_trip"), Is.Not.Null, "saved");
            var file = boot.Session.Read("origin_trip");
            Assert.That(new Vector3(file.State.Spot.X, file.State.Spot.Y, file.State.Spot.Z), Is.EqualTo(savedW).Using(Vector3EqualityComparerWithin(0.01f)), "the save holds the world's own place");
            WorldOrigin.Rebase(new Vector3(-WorldOrigin.Step, 0f, WorldOrigin.Step));
            for (var i = 0; i < 3; i++) yield return null;
            Assert.That(boot.Load("origin_trip"), Is.True, "loaded");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && (boot.Walkabout == null || !boot.Walkabout.Ready)) yield return null;
            walk = boot.Walkabout;
            var loadedW = WorldOrigin.ToWorld(walk.Walker.Footing);
            Debug.Log($"FloatingOriginTests: saved at {savedW}, loaded at {loadedW} (offset {WorldOrigin.OX}, {WorldOrigin.OZ})");
            Assert.That(Vector3.Distance(new Vector3(loadedW.x, 0f, loadedW.z), new Vector3(savedW.x, 0f, savedW.z)), Is.LessThan(0.3f), "the walker set down at the saved world place");
            // the conversation's camera across a rebase
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var speaker = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => Registry.Npcs.TryGetValue(i.Id, out var n) && !string.IsNullOrEmpty(n.Dialogue))
                .OrderBy(i => Vector3.Distance(i.transform.position, walk.Walker.transform.position)).FirstOrDefault();
            if (speaker != null && walk.OpenConversation(speaker))
            {
                for (var i = 0; i < 60; i++) yield return null;
                var cam = Camera.main.transform;
                var rel0 = cam.position - walk.Walker.transform.position;
                WorldOrigin.Rebase(new Vector3(WorldOrigin.Step, 0f, 0f));
                yield return null; yield return null;
                var rel1 = cam.position - walk.Walker.transform.position;
                Debug.Log($"FloatingOriginTests: the conversation's camera against the walker {rel0} -> {rel1}");
                Assert.That(walk.Conversation.IsOpen, Is.True, "the conversation goes on");
                Assert.That(Vector3.Distance(rel0, rel1), Is.LessThan(0.1f), "the conversation's framing kept");
                boot.UI.CloseAll();
            }
            else Assert.Inconclusive("no one to talk to near the walker");
        }

        private static IEqualityComparer<Vector3> Vector3EqualityComparerWithin(float e) => new Within(e);
        private sealed class Within : IEqualityComparer<Vector3>
        {
            private readonly float _e; public Within(float e) { _e = e; }
            public bool Equals(Vector3 a, Vector3 b) => Vector3.Distance(a, b) <= _e;
            public int GetHashCode(Vector3 v) => 0;
        }

        // ------------------------------------------------------------------------------------------------ the containers

        /// <summary>Every transform whose local place is farther out than its world place by more than the hard box: the child of a holder a
        /// rebase moved off Unity's origin (a holder not marked <see cref="WorldOrigin.Container"/>), which keeps the old origin in its local
        /// coordinates and with it the old origin's rounding (MRC §19.3). Grouped by the holder (its path and how many it holds so), then
        /// the first of them by path.</summary>
        private static List<string> FarLocals()
        {
            var bad = new List<Transform>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.parent != null && t.localPosition.magnitude > t.position.magnitude + WorldOrigin.HardBox) bad.Add(t);
            if (bad.Count == 0) return new List<string>();
            var lines = bad.GroupBy(t => PathOf(t.parent)).OrderByDescending(gr => gr.Count()).Take(30)
                .Select(gr => $"under {gr.Key} (at {gr.First().parent.position}): {gr.Count()}").ToList();
            lines.AddRange(bad.Take(12).Select(t => $"{PathOf(t)}: local {t.localPosition}, world {t.position}"));
            return lines;
        }
        private static string PathOf(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }

        private static void Check(List<string> fails, string when)
        {
            var bad = FarLocals();
            Debug.Log($"FloatingOriginTests: {when}: {(bad.Count == 0 ? "no transform keeps the old origin" : string.Join("; ", bad))}");
            if (bad.Count > 0) fails.Add($"{when}: {string.Join("; ", bad)}");
        }

        /// <summary>(c, the containers) In Shale, after the walk's own rebase and three steps out and back, and in a fight before and after a
        /// rebase, no transform keeps the old origin in its local place.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NoTransformKeepsTheOldOriginInTownOrInAFight()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var fails = new List<string>();
            Check(fails, "in Shale after the walk's own rebase");
            for (var k = 1; k <= 3; k++) { WorldOrigin.Rebase(new Vector3(WorldOrigin.Step, 0f, 0f)); yield return Frames(4); Check(fails, $"{k} out"); }
            for (var k = 1; k <= 3; k++) { WorldOrigin.Rebase(new Vector3(-WorldOrigin.Step, 0f, 0f)); yield return Frames(4); Check(fails, $"{k} back"); }
            yield return TributeFight(walk);
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            yield return Frames(60);
            Check(fails, "in the fight");
            WorldOrigin.Rebase(new Vector3(WorldOrigin.Step, 0f, WorldOrigin.Step));
            yield return Frames(4);
            Check(fails, "in the fight, rebased");
            Assert.That(fails, Is.Empty, string.Join("\n", fails));
        }

        /// <summary>(c, the containers) After a fast travel (Shale to the Rust Dogs' camp: the game begun again under the road's card) and a
        /// rebase there, no transform keeps the old origin in its local place.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NoTransformKeepsTheOldOriginAfterAFastTravel()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var fails = new List<string>();
            Check(fails, "in Shale");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f)
            {
                yield return Frames(30);
                if (walk.Conversation != null && walk.Conversation.IsOpen) { walk.Conversation.Close(); continue; }
                if (!walk.Busy) break;
            }
            Assert.That(walk.Busy, Is.False, "free to set out");
            BootTests.QuietRoad(walk.Game);
            boot.TravelTo("shale", "rustdogs");
            yield return null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 420f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            Assert.That(boot.Walkabout != null && boot.Walkabout.Ready, Is.True, "set down at the Rust Dogs' camp");
            Assert.That(boot.Walkabout.Game.LocationId, Is.EqualTo("rustdogs"));
            yield return Frames(120);
            Check(fails, "after the fast travel");
            WorldOrigin.Rebase(new Vector3(0f, 0f, -WorldOrigin.Step));
            yield return Frames(4);
            Check(fails, "after the fast travel, rebased");
            Assert.That(fails, Is.Empty, string.Join("\n", fails));
        }

        /// <summary>The raiders' tribute in Shale, begun as PartyTests begins it: the raiders come to the town, the walker goes within 9 m
        /// of their lead, the fight is asked for; until it is on (at most 30 s).</summary>
        private static IEnumerator TributeFight(Walkabout walk)
        {
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            Townsperson raider = null;
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null)
            {
                PartyTests.Quiet(walk);
                yield return null;
            }
            Assert.That(raider, Is.Not.Null, "the raiders came to the town");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active)
            {
                PartyTests.Quiet(walk);
                if (!walk.Busy) walk.Combat.Check(true);
                for (var i = 0; i < 30; i++) yield return null;
            }
        }

        private static int AgentsOnTheMesh() => Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Count(a => a.isActiveAndEnabled && a.isOnNavMesh);
        private static int AgentsOff() => Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Count(a => a.isActiveAndEnabled && !a.isOnNavMesh);

        /// <summary>(c, the fight re-centred, MRC §19.4) A fight begun away from Unity's origin (the world moved a chunk off first) begins with
        /// its centre within 32 m of it along x and z (WorldOrigin.Recentre, whole 64 m steps); every fighter's body stands at its battle
        /// place and that place is the world's own (the battle's logical places unchanged); no agent leaves the NavMesh; and when it is over
        /// the world is whole, as after any rebase: no transform keeps the old origin, every agent on the NavMesh, a rebase after it the same.
        /// The fighters' extent is said (wider than a 64 m step, the farthest stand that much off the origin).</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AFightBeginsReCentredAndEndsWithTheWorldWhole()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            // (anywhere: the world a chunk off along both axes, so the fight does not begin near the origin by the walk's own rebase)
            WorldOrigin.Rebase(new Vector3(WorldOrigin.Step, 0f, -WorldOrigin.Step));
            yield return Frames(4);
            var rebases = WorldOrigin.Rebases;
            yield return TributeFight(walk);
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && WorldOrigin.Rebases == rebases) yield return null;
            yield return Frames(2);
            var battle = walk.Combat.Battle;
            Assert.That(battle, Is.Not.Null, "the battle");
            var units = battle.Units.Where(u => u.Alive).ToList();
            var at = units.Select(u => WorldOrigin.ToUnity(u.PX, 0, u.PZ)).ToList();
            float x0 = at.Min(p => p.x), x1 = at.Max(p => p.x), z0 = at.Min(p => p.z), z1 = at.Max(p => p.z);
            var centre = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            Debug.Log($"FloatingOriginTests: the fight re-centred by {walk.Combat.LastRecentre}: its centre at Unity {centre}, its fighters spanning {walk.Combat.LastSpan:0.0} m ({units.Count} of them)");
            Assert.That(WorldOrigin.Rebases, Is.GreaterThan(rebases), "the fight began with a rebase");
            Assert.That(Mathf.Abs(centre.x), Is.LessThanOrEqualTo(WorldOrigin.FightStep * 0.5f + 0.01f), "the fight's centre within 32 m along x");
            Assert.That(Mathf.Abs(centre.z), Is.LessThanOrEqualTo(WorldOrigin.FightStep * 0.5f + 0.01f), "the fight's centre within 32 m along z");
            if (walk.Combat.LastSpan > WorldOrigin.FightStep) Debug.Log($"FloatingOriginTests: the fighters span {walk.Combat.LastSpan:0} m, more than a step: the farthest stand {walk.Combat.LastSpan * 0.5f:0} m off the origin");
            // every fighter where the battle has them, and the battle's places the world's own
            var misplaced = new List<string>();
            foreach (var u in units)
            {
                var body = walk.Combat.BodyOf(u);
                if (body == null) { misplaced.Add($"{u.C.Id} without a body"); continue; }
                var p = body.position; var want = WorldOrigin.ToUnity(u.PX, p.y, u.PZ);
                var off = new Vector2(p.x - want.x, p.z - want.z).magnitude;
                if (off > 0.3f) misplaced.Add($"{u.C.Id} {off:0.00} m from its battle place");
            }
            Assert.That(misplaced, Is.Empty, "every fighter at its battle place: " + string.Join("; ", misplaced));
            Assert.That(AgentsOff(), Is.Zero, "no agent off the NavMesh after the re-centring");
            // the fight to its end, the player's turns by the AI
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 600f && walk.Combat.Active)
            {
                if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi();
                yield return null;
            }
            Assert.That(walk.Combat.Active, Is.False, "the fight ended");
            yield return Frames(120);
            var fails = new List<string>();
            Check(fails, "after the fight");
            Assert.That(AgentsOff(), Is.Zero, "every agent on the NavMesh after the fight");
            WorldOrigin.Rebase(new Vector3(-WorldOrigin.Step, 0f, 0f));
            yield return Frames(4);
            Check(fails, "after the fight, rebased");
            Assert.That(AgentsOff(), Is.Zero, "every agent on the NavMesh after a rebase after the fight");
            Assert.That(walk.Ready, Is.True, "the walker on the NavMesh");
            Assert.That(fails, Is.Empty, string.Join("\n", fails));
        }

        /// <summary>(c, the fight re-centred) A fight begun while a word is under way (the walker talking to someone, the one talked to turned
        /// on them) re-centres before its first turn: a word holds the world still only while it walks up and turns to face (its Unity
        /// points), not while it waits on the conversation or the fight it asked for (MRC §19.4).</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AFightBegunDuringAWordReCentresBeforeItsFirstTurn()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            // (the world a chunk off along both axes, so the fight does not begin near the origin by the walk's own rebase)
            WorldOrigin.Rebase(new Vector3(WorldOrigin.Step, 0f, -WorldOrigin.Step));
            yield return Frames(4);
            var speaker = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => i.GetComponent<Townsperson>() != null && Registry.Npcs.TryGetValue(i.Id, out var n) && !string.IsNullOrEmpty(n.Dialogue))
                .OrderBy(i => Vector3.Distance(i.transform.position, walk.Walker.transform.position)).FirstOrDefault();
            if (speaker == null) { Assert.Inconclusive("no one to talk to near the walker"); yield break; }
            walk.StartCoroutine(walk.Respond(speaker, "talk"));
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && (walk.Conversation == null || !walk.Conversation.IsOpen)) yield return null;
            Assert.That(walk.Conversation != null && walk.Conversation.IsOpen, Is.True, "the word under way (the conversation open)");
            var rebases = WorldOrigin.Rebases;
            Assert.That(walk.Combat.Begin(speaker.GetComponent<Townsperson>()), Is.True, "the one talked to turns on the walker");
            walk.Conversation.Close();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && (!walk.Combat.Active || walk.Combat.Acting == null)) yield return null;
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            Assert.That(walk.Combat.Acting, Is.Not.Null, "its first turn began");
            var units = walk.Combat.Battle.Units.Where(u => u.Alive).Select(u => WorldOrigin.ToUnity(u.PX, 0, u.PZ)).ToList();
            var centre = new Vector3((units.Min(p => p.x) + units.Max(p => p.x)) * 0.5f, 0f, (units.Min(p => p.z) + units.Max(p => p.z)) * 0.5f);
            Debug.Log($"FloatingOriginTests: a fight begun during a word: re-centred by {walk.Combat.LastRecentre}, its centre at Unity {centre} before its first turn (holds then: {WorldOrigin.Holding})");
            Assert.That(WorldOrigin.Rebases, Is.GreaterThan(rebases), "the fight began with a rebase");
            Assert.That(walk.Combat.LastRecentre, Is.Not.EqualTo(Vector3.zero), "re-centred (not held off by the word)");
            Assert.That(Mathf.Abs(centre.x), Is.LessThanOrEqualTo(WorldOrigin.FightStep * 0.5f + 0.01f), "the fight's centre within 32 m along x");
            Assert.That(Mathf.Abs(centre.z), Is.LessThanOrEqualTo(WorldOrigin.FightStep * 0.5f + 0.01f), "the fight's centre within 32 m along z");
        }

        /// <summary>(d) The streamer's preparations in flight survive a rebase: the chunks being prepared when the world moved are built
        /// where the world now is (each chunk's terrain at its world corner less the offset).</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheStreamersPreparationsLandWhereTheWorldIs()
        {
#if UNITY_EDITOR
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#else
            WorldAssets assets = null;
#endif
            if (assets == null || !assets.Complete) { Assert.Ignore("the world's assets are not built"); yield break; }
            var stageGo = new GameObject("origin stage"); _made.Add(stageGo);
            var stage = stageGo.AddComponent<WorldStage>();
            stage.Assets = assets;
            var camGo = new GameObject("origin camera"); _made.Add(camGo);
            stage.Camera = camGo.AddComponent<Camera>();
            yield return stage.Raise();
            Assert.That(stage.Raised, Is.True, stage.Status);
            var shaleW = stage.World.PlaceCentreWorld("shale");
            WorldOrigin.Rebase(WorldOrigin.ShiftFor(WorldOrigin.ToUnity(shaleW)));
            yield return stage.WaitAround(WorldOrigin.ToUnity(shaleW), null, 120f);
            // two chunks east: the streamer prepares them; while it does, the world moves
            stage.World.Focus = WorldOrigin.ToUnity(shaleW + new Vector3(2f * WorldGrid.Chunk, 0f, 0f));
            var preparing = typeof(WorldStreamer).GetField("_preparing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            int Preparing() => (preparing?.GetValue(stage.Streamer) as System.Collections.ICollection)?.Count ?? 0;
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && Preparing() == 0) yield return null;
            var inFlight = Preparing();
            var d = new Vector3(-WorldOrigin.Step, 0f, 0f);
            var focusW = stage.World.FocusWorld;
            WorldOrigin.Rebase(d);
            stage.World.Focus = WorldOrigin.ToUnity(focusW);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && (Preparing() > 0 || !WorldGrid.Around(focusW.x, focusW.z, 1).All(c => stage.Streamer.IsBuilt(c.cx, c.cz)))) yield return null;
            var wrong = new List<string>();
            foreach (var (cx, cz) in stage.Streamer.Built)
            {
                var t = stage.Streamer.TerrainAt(cx, cz);
                if (t == null) continue;
                var (x0, z0) = WorldGrid.Origin(cx, cz);
                var want = WorldOrigin.ToUnity(x0, ControlMap.Floor, z0);
                if ((t.transform.position - want).sqrMagnitude > 1e-6f) wrong.Add($"chunk {cx},{cz} at {t.transform.position}, not {want}");
            }
            Debug.Log($"FloatingOriginTests: {inFlight} chunks in preparation at the rebase; {stage.Streamer.Built.Count} built; wrong: {string.Join("; ", wrong)}");
            Assert.That(inFlight, Is.GreaterThan(0), "a chunk was being prepared when the world moved");
            Assert.That(wrong, Is.Empty, "every chunk built where the world now is");
        }
    }
}
