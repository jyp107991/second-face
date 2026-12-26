using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;

namespace SecondFace.Tests
{
    /// <summary>
    /// The fight's motion table (COMBAT.md A1–A8; Core <see cref="CombatMotion"/>), checked against the combat set staged in
    /// the project (Assets/SecondFace/Combat/Motion: each clip's FBX and sidecar): every state plays a clip that is there, for
    /// both sexes; every one-shot goes somewhere when it ends (no state is left hanging); loops loop as their sidecars say;
    /// root motion follows the min-residual rule (docs/COMBAT.md: each one-shot baked or applied by whichever leaves the transform
    /// nearer where the state it enters expects it, by the measured table tools/unity/motion/root_motion_steps.json); women play women's or unlabelled takes, men men's or unlabelled; strikes and throws carry their
    /// impact and release frames, rifle shots their fire frames; every weapon of the content is held as a staged model.
    /// </summary>
    public class CombatMotionTests
    {
        private static string _dir;

        private static string Dir()
        {
            if (_dir != null) return _dir;
            foreach (var start in new[] { System.AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                for (var d = new DirectoryInfo(start); d != null && _dir == null; d = d.Parent)
                    foreach (var rel in new[] { "unity/Assets/SecondFace/Combat/Motion", "Assets/SecondFace/Combat/Motion" })
                        if (Directory.Exists(Path.Combine(d.FullName, rel))) { _dir = Path.Combine(d.FullName, rel); break; }
            Assert.That(_dir, Is.Not.Null, "Assets/SecondFace/Combat/Motion");
            return _dir;
        }

        private static JObject Side(string clip) => JObject.Parse(File.ReadAllText(Path.Combine(Dir(), clip + ".json")));

        [Test]
        public void EveryStatePlaysAStagedClipForBothSexes()
        {
            var wrong = new List<string>();
            foreach (var s in CombatMotion.States)
                foreach (var female in new[] { false, true })
                {
                    var clip = s.ClipFor(female);
                    if (CombatMotion.Clip(clip) == null) wrong.Add($"{s.Name}: {clip} is not in the table's clips");
                    if (!File.Exists(Path.Combine(Dir(), clip + ".fbx"))) wrong.Add($"{s.Name}: {clip}.fbx not staged");
                    if (!File.Exists(Path.Combine(Dir(), clip + ".json"))) wrong.Add($"{s.Name}: {clip}.json not staged");
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            // one Animator state per clip: the names, and the women's takes' "_f" names, are unique
            var anim = CombatMotion.States.SelectMany(s => new[] { s.AnimName(false), s.AnimName(true) }).Distinct().ToList();
            Assert.That(anim.Count, Is.EqualTo(CombatMotion.States.Length + CombatMotion.States.Count(s => s.ClipF != null && s.ClipF != s.Clip)), "Animator state names are unique");
            Assert.That(CombatMotion.States.Select(s => s.Name).Distinct().Count(), Is.EqualTo(CombatMotion.States.Length), "state names are unique");
            Assert.That(CombatMotion.States.All(s => !s.Name.Contains(".")), Is.True, "no dots in state names (an Animator's paths use them)");
        }

        [Test]
        public void EveryClipOfTheTableIsStagedWithItsSidecar()
        {
            foreach (var c in CombatMotion.Clips.Concat(CombatMotion.Spare))
            {
                Assert.That(File.Exists(Path.Combine(Dir(), c.Name + ".fbx")), Is.True, c.Name + ".fbx");
                var side = Side(c.Name);
                Assert.That(side.Value<int?>("frames"), Is.GreaterThan(1), c.Name + ": frames");
                Assert.That(side.Value<int?>("fps") ?? 30, Is.EqualTo(30), c.Name + ": the set is at 30 fps");
            }
            // (and nothing the manifest keeps out: the four do_not_use clips have captured alternatives)
            foreach (var no in new[] { "fist_cross_ual", "fist_hook_ual", "fist_jab_ual", "getup_back_ual" })
                Assert.That(CombatMotion.Clip(no), Is.Null, no + " is do_not_use");
        }

        [Test]
        public void NoStateIsLeftHanging()
        {
            var names = new HashSet<string>(CombatMotion.States.Select(s => s.Name));
            foreach (var s in CombatMotion.States)
            {
                if (s.Loop) { Assert.That(s.Then, Is.Null, s.Name + ": a loop holds"); continue; }
                if (s.Speed == 0f) { Assert.That(s.Then, Is.Null, s.Name + ": a held frame holds"); continue; }
                Assert.That(s.Then, Is.Not.Null, s.Name + ": a one-shot goes somewhere");
                foreach (Arms a in System.Enum.GetValues(typeof(Arms)))
                    foreach (var crouched in new[] { false, true })
                    {
                        var next = CombatMotion.Next(s, a, crouched);
                        Assert.That(next == CombatMotion.None || names.Contains(next), Is.True, $"{s.Name} → {next} ({a}, crouched {crouched})");
                    }
                Assert.That(s.Cut, Is.InRange(0.05f, 1f), s.Name + ": its cut");
                Assert.That(s.From, Is.LessThan(s.Cut), s.Name + ": entered before it is cut");
            }
            // every beat's state exists for every weapon
            foreach (Arms a in System.Enum.GetValues(typeof(Arms)))
            {
                foreach (var n in new[] { CombatMotion.Idle(a), CombatMotion.Cover(a), CombatMotion.Aim(a), CombatMotion.Carry(a), CombatMotion.Reload(a) })
                    if (n != null) Assert.That(names, Does.Contain(n), $"{a}: {n}");
                // hands up: a state for each sex, never the other sex's
                foreach (var f in new[] { false, true })
                foreach (var from in new[] { null, CombatMotion.Idle(a), CombatMotion.Miss(a, f, true, 1), CombatMotion.Miss(a, f, false, 1) })
                {
                    var y = CombatMotion.Yield(a, f, from);
                    Assert.That(y == "yield_enter_slip", Is.EqualTo(!f && from is "miss_left" or "miss_right"), $"{a}: hands up over {from} is {y}");
                    Assert.That(names, Does.Contain(y), $"{a}: hands up ({(f ? "a woman" : "a man")})");
                    Assert.That(CombatMotion.State(y).Only, Is.Not.EqualTo(f ? "m" : "f"), $"{a}: {y} is the other sex's");
                }
                for (var i = 0; i < 6; i++)
                    foreach (var f in new[] { false, true })
                    {
                        Assert.That(names, Does.Contain(CombatMotion.Strike(a, f, i)), $"{a} blow {i}");
                        Assert.That(names, Does.Contain(CombatMotion.Miss(a, f, i % 2 == 0, i)), $"{a} miss {i}");
                    }
            }
            foreach (var z in new[] { "head", "torso", "legL" }) foreach (var b in new[] { false, true }) foreach (Arms a in System.Enum.GetValues(typeof(Arms))) Assert.That(names, Does.Contain(CombatMotion.Heavy(a, b, z)));
            foreach (Arms a in System.Enum.GetValues(typeof(Arms)))
                foreach (var f in new[] { false, true })
                {
                    Assert.That(names, Does.Contain(CombatMotion.Throw(a, f)), $"{a}: a throw");
                    Assert.That(CombatMotion.State(CombatMotion.Throw(a, f)).Only, Is.Not.EqualTo(f ? "m" : "f"), $"{a}: a throw is the other sex's");
                }
            foreach (var up in new[] { 1.0, 0.0, -1.0 }) foreach (var c in new[] { false, true }) Assert.That(names, Does.Contain(CombatMotion.Rise(up, c)));
        }

        [Test]
        public void LoopsLoopAsTheirSidecarsSay()
        {
            foreach (var s in CombatMotion.States)
                foreach (var f in new[] { false, true })
                {
                    var clip = s.ClipFor(f);
                    var loop = Side(clip).Value<bool?>("loop") ?? false;
                    if (s.Loop) Assert.That(loop, Is.True, $"{s.Name}: {clip} is a loop in its sidecar");
                    // (a one-shot state may be a looping clip's one pass, never a one-shot clip held as a loop)
                }
        }

        /// <summary>The min-residual rule (docs/COMBAT.md, "Root motion: the min-residual rule"; ruled 2026-12-02 after u33b): baked or
        /// applied, a clip draws the same world pose; the two differ only in where the transform ends, so each one-shot takes whichever
        /// leaves the transform nearer where the state it enters expects it (the table's choice, from residualApply and residualBake, the
        /// worst over the states, sexes and arms classes that play it). A loop is baked; a clip that turns applies its root (its turn and
        /// its travel together); a one-shot no state plays enters nothing and is not judged. The residuals are measured, not listed:
        /// tools/unity/motion/root_motion_steps.json, written by RootMotionTableTests.WriteTheRootMotionStepTable (Explicit, run by name)
        /// with the SHA-256 of each clip's .fbx. A one-shot with no row, or a row whose hash is not its .fbx's, fails.</summary>
        private static JObject _steps;

        private static JObject StepTable()
        {
            if (_steps != null) return _steps;
            for (var d = new DirectoryInfo(Dir()); d != null; d = d.Parent)
            {
                var f = Path.Combine(d.FullName, "tools", "unity", "motion", "root_motion_steps.json");
                if (File.Exists(f)) return _steps = JObject.Parse(File.ReadAllText(f));
            }
            Assert.Fail("tools/unity/motion/root_motion_steps.json (RootMotionTableTests.WriteTheRootMotionStepTable writes it)");
            return null;
        }

        private static string Sha256(string file)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return string.Concat(sha.ComputeHash(File.ReadAllBytes(file)).Select(b => b.ToString("x2")));
        }

        [Test]
        public void RootMotionAgreesWithEachClipsTravel()
        {
            var wrong = new List<string>();
            var rows = (JObject)StepTable()["clips"];
            var clips = CombatMotion.Clips.Concat(CombatMotion.Spare).GroupBy(c => c.Name).Select(g => g.First()).ToList();
            foreach (var c in clips)
            {
                var side = Side(c.Name);
                var loop = side.Value<bool?>("loop") ?? false;
                if (loop && c.XZ != RootXZ.Bake) wrong.Add($"{c.Name}: a loop plays in place");
                if (c.Turn && c.XZ != RootXZ.Apply) wrong.Add($"{c.Name}: a turn applied without its travel");
                if (c.Turn && c.DropTurn) wrong.Add($"{c.Name}: its turn both applied and dropped");
                if (loop) continue;
                if (rows[c.Name] is not JObject row) { wrong.Add($"{c.Name}: a one-shot with no row in root_motion_steps.json (run RootMotionTableTests by name)"); continue; }
                if (row.Value<string>("fbx_sha256") != Sha256(Path.Combine(Dir(), c.Name + ".fbx"))) { wrong.Add($"{c.Name}: its row in root_motion_steps.json is for another .fbx (hash): run RootMotionTableTests by name"); continue; }
                // (a one-shot a state plays is judged: a spare that gains a state gains a choice when the table is run again; ruled
                // 2026-12-02. A state that holds its end, then: none, enters nothing)
                var playedBy = CombatMotion.States.Where(s => !s.Loop && (s.Clip == c.Name || s.ClipF == c.Name)).ToList();
                if (!c.Turn && row.Value<string>("choice") == null && playedBy.Any(s => s.Then != null && s.Then != CombatMotion.None))
                    wrong.Add($"{c.Name}: played ({string.Join(", ", playedBy.Select(s => s.Name))}) but its row has no choice (run RootMotionTableTests by name)");
                if (c.Turn || row.Value<string>("choice") is not { } choice) continue;
                if (c.XZ.ToString() != choice) wrong.Add($"{c.Name}: imported {c.XZ}, but {choice} leaves the transform nearer where the next state expects it (apply {row["residualApply"]} cm, bake {row["residualBake"]} cm)");
            }
            foreach (var r in rows.Properties())
                if (!clips.Any(c => c.Name == r.Name)) wrong.Add($"{r.Name}: a row in root_motion_steps.json for no clip of the table");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            // the long cover transitions are cut at their first stride
            foreach (var s in CombatMotion.States.Where(s => s.Name == "cover_leave" || s.Name == "hit_shove"))
                Assert.That(s.Cut, Is.LessThanOrEqualTo(0.35f), s.Name + " is cut");
        }

        /// <summary>combat v2 README §3: a woman plays a woman's take or one whose sex is not recorded, a man a man's or an
        /// unrecorded one; the only exceptions are the men's guard and right hook (no woman's guard or hook is captured: the
        /// women's guard and the one-handed slash's body are a man's, flagged in COMBAT.md). A state only one sex plays is
        /// never picked for the other.</summary>
        [Test]
        public void EachSexPlaysItsOwnTakes()
        {
            var flagged = new HashSet<string> { "fist_guard_accad", "fist_hook_r_accad" };
            var wrong = new List<string>();
            foreach (var s in CombatMotion.States)
                foreach (var female in new[] { false, true })
                {
                    if (s.Only == (female ? "m" : "f")) continue;
                    var clip = s.ClipFor(female);
                    var set = Side(clip).Value<string>("set") ?? "both";
                    if (female && set == "m" && flagged.Contains(clip) && !s.Name.StartsWith("melee_") && !s.Name.EndsWith("_idle") && s.Name != "unarmed_relax") wrong.Add($"{s.Name}: {clip} is flagged only for the guard and the slash");
                    if (female && set == "m" && !flagged.Contains(clip)) wrong.Add($"{s.Name}: a man's take ({clip}) on women");
                    if (!female && set == "f") wrong.Add($"{s.Name}: a woman's take ({clip}) on men");
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            // and the strikes picked by sex are each sex's own (or unlabelled) blows
            foreach (Arms a in System.Enum.GetValues(typeof(Arms)))
                for (var i = 0; i < 6; i++)
                    foreach (var female in new[] { false, true })
                    {
                        var other = female ? "m" : "f";
                        Assert.That(CombatMotion.State(CombatMotion.Strike(a, female, i)).Only, Is.Not.EqualTo(other), $"{a} blow {i} for {(female ? "a woman" : "a man")}");
                        Assert.That(CombatMotion.State(CombatMotion.Miss(a, female, i % 2 == 0, i)).Only, Is.Not.EqualTo(other), $"{a} miss {i}");
                        Assert.That(Side(CombatMotion.State(CombatMotion.Strike(Arms.Unarmed, female, i)).ClipFor(female)).Value<string>("set"), Is.Not.EqualTo(other));
                    }
        }

        [Test]
        public void BlowsThrowsAndShotsCarryTheirFrames()
        {
            foreach (var s in CombatMotion.States)
                foreach (var f in new[] { false, true })
                {
                    var clip = s.ClipFor(f);
                    var side = Side(clip);
                    var frames = side.Value<int>("frames");
                    var ev = side["events"] as JObject;
                    string need = (s.Gate == "strike" || s.Gate == "strike2") && !s.Name.Contains("block") ? "impact" : s.Gate == "throw" ? "release" : null;
                    if (need == null) continue;
                    Assert.That(ev?[need], Is.Not.Null, $"{s.Name}: {clip} has no {need} frame");
                    foreach (var fr in ev[need].Values<int>())
                    {
                        Assert.That(fr, Is.InRange(1, frames - 2), $"{s.Name}: {clip} {need} at frame {fr} of {frames}");
                        var t = fr / (double)(frames - 1);
                        Assert.That(t, Is.GreaterThan(s.From).And.LessThan(s.Cut), $"{s.Name}: {clip}'s {need} ({t:0.00}) falls inside the part played ({s.From}-{s.Cut})");
                    }
                }
        }

        [Test]
        public void EveryContentWeaponIsHeldAsAStagedModel()
        {
            var db = ContentFixture.Db();
            var models = new HashSet<string>(CombatMotion.Models);
            var n = 0;
            foreach (var item in SecondFace.Core.Inventory.Items.All.Values.Where(i => i.Weapon != null))
            {
                n++;
                var h = CombatMotion.For(item);
                if (item.Weapon.Kind == "unarmed") { Assert.That(h.Shown, Is.False, item.Id + ": fists"); continue; }
                Assert.That(h.Shown, Is.True, item.Id + " is held as a model");
                Assert.That(models, Does.Contain(h.Model), item.Id);
                Assert.That(h.Variant, Is.InRange(1, 2), item.Id);
                var expect = item.Weapon.Kind switch
                {
                    "pistol" or "arc" => Arms.Pistol,
                    "rifle" or "smg" or "shotgun" => Arms.Rifle,
                    "thrown" => Arms.Thrown,
                    _ => item.Weapon.Hands >= 2 ? Arms.Club2 : Arms.Melee,
                };
                Assert.That(h.Arms, Is.EqualTo(expect), item.Id + "'s grip");
                // (the paint differs by who holds it, the model never does)
                Assert.That(CombatMotion.For(item, "a").Model, Is.EqualTo(CombatMotion.For(item, "b").Model));
            }
            Assert.That(n, Is.GreaterThan(10), "the content's weapons");
            Assert.That(CombatMotion.For(null).Arms, Is.EqualTo(Arms.Unarmed));
            Assert.That(CombatMotion.ByKind(new WeaponDef { Kind = "melee", Hands = 1, DmgType = "blade" }).Model, Is.EqualTo("machete"));
            Assert.That(CombatMotion.Thrown(new ItemDef { Weapon = new WeaponDef { Kind = "thrown", DmgType = "fire" } }).Model, Is.EqualTo("bottle"));
        }

        [Test]
        public void EveryModelHasItsGripsStaged()
        {
            var weapons = Path.Combine(Path.GetDirectoryName(Dir()), "Weapons");
            foreach (var m in CombatMotion.Models)
            {
                var j = JObject.Parse(File.ReadAllText(Path.Combine(weapons, m, m + ".json")));
                var pts = j["points_unity"] as JObject;
                Assert.That(pts?["grip_main"], Is.Not.Null, m + ": grip_main");
                var main = pts["grip_main"].Values<double>().ToArray();
                Assert.That(main.Select(System.Math.Abs).Max(), Is.LessThan(1e-3), m + ": the origin is the main grip");
                var held = CombatMotion.HeldModels.Values.FirstOrDefault(h => h.Model == m);
                var twoHands = CombatMotion.HeldModels.Values.Any(h => h.Model == m && (h.Arms == Arms.Rifle || h.Arms == Arms.Club2));
                if (twoHands && m != "crowbar") Assert.That(pts["grip_off"], Is.Not.Null, m + ": a two-handed weapon's grip_off");
                if (held.Arms == Arms.Pistol || held.Arms == Arms.Rifle) Assert.That(pts["muzzle"], Is.Not.Null, m + ": muzzle");
                Assert.That(File.Exists(Path.Combine(weapons, m, m + ".fbx")), Is.True, m + ".fbx");
                foreach (var v in new[] { "v1", "v2" })
                    foreach (var mat in (JObject)j["variants"][v]["materials"])
                        foreach (var map in new[] { "BaseColor", "Normal", "Mask" })
                        {
                            var file = (string)mat.Value[map];
                            if (file == null) continue;
                            Assert.That(File.Exists(Path.Combine(weapons, m, file)), Is.True, $"{m} {v} {map}: {file}");
                        }
            }
        }

        /// <summary>Every weapon wears its paint: each picture its sidecar names is imported flat (a Texture2D; all ninety once came in as
        /// cubes, so the builder found none and every weapon in the game was plain white), and the material of each paint names it.</summary>
        [Test]
        public void EveryWeaponsMaterialNamesItsPictures()
        {
            var weapons = Path.Combine(Path.GetDirectoryName(Dir()), "Weapons");
            var wrong = new List<string>();
            var seen = 0;
            foreach (var m in CombatMotion.Models)
            {
                var j = JObject.Parse(File.ReadAllText(Path.Combine(weapons, m, m + ".json")));
                foreach (var v in new[] { "v1", "v2" })
                    foreach (var slot in (JObject)j["variants"][v]["materials"])
                    {
                        var name = $"{m}_{new string(slot.Key.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray())}_{v}.mat";
                        var mat = File.ReadAllText(Path.Combine(weapons, m, name));
                        foreach (var (map, property) in new[] { ("BaseColor", "_BaseMap"), ("Normal", "_BumpMap"), ("Mask", "_MetallicGlossMap") })
                        {
                            var file = (string)slot.Value[map] ?? (string)j["variants"]["v1"]["materials"][slot.Key][map];
                            if (file == null) continue;
                            seen++;
                            var meta = File.ReadAllText(Path.Combine(weapons, m, file + ".meta"));
                            if (!meta.Contains("textureShape: 1")) wrong.Add($"{file} is not imported as a flat picture");
                            var guid = System.Text.RegularExpressions.Regex.Match(meta, "guid: ([0-9a-f]{32})").Groups[1].Value;
                            if (!System.Text.RegularExpressions.Regex.IsMatch(mat, $@"- {property}:\s+m_Texture: \{{fileID: 2800000, guid: {guid}")) wrong.Add($"{name} does not name {file} as its {property}");
                        }
                    }
            }
            Assert.That(seen, Is.GreaterThanOrEqualTo(90), "the pictures the sidecars name");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>The ready holds (HandsIk.Hold: a long gun's low ready standing and crouched, a two-handed club's) on bodies of
        /// real proportions (shoulder joints 0.31-0.40 m apart, shoulder-to-palm reach 0.55-0.68 m, the support shoulder level
        /// with the main one or 4 cm higher or lower; the frame is the shoulders' own, so neither stands ahead of the other in
        /// it) with every staged weapon of that kind (its sidecar's grip_off and butt): the off hand within the off arm's reach
        /// (WG2 can hold), the main elbow bent as a real hold bends it (80-120°, never the stopgap's straight arm), the support
        /// elbow 20-100° on a long gun (to 125° with both hands together on a club's handle), and a long gun clear of the
        /// trunk: no point from its butt to its fore-end less than 6 cm ahead of the shoulders' plane over the trunk's breadth
        /// (the shoulder joint sits about mid-depth of the upper chest: a stock resting in the shoulder's pocket lies 6-10 cm
        /// ahead of it).</summary>
        [Test]
        public void TheReadyHoldsReachAndBendOnEveryBody()
        {
            var weapons = Path.Combine(Path.GetDirectoryName(Dir()), "Weapons");
            (double X, double Y, double Z) P(JObject pts, string k) { var a = pts[k].Values<double>().ToArray(); return (a[0], a[1], a[2]); }
            static double Elbow(double d, double reach)
            {
                // a two-bone arm: the upper arm 47 % of the reach, the forearm to the palm 53 %
                double a = 0.47 * reach, b = 0.53 * reach;
                var c = System.Math.Max(-1.0, System.Math.Min(1.0, (a * a + b * b - d * d) / (2 * a * b)));
                return 180.0 - System.Math.Acos(c) * 180.0 / System.Math.PI;
            }
            static double Dist((double X, double Y, double Z) a, (double X, double Y, double Z) b) => System.Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));
            var wrong = new List<string>();
            foreach (var (arms, crouched, models) in new[] { (Arms.Rifle, false, new[] { "rifle_auto", "rifle_bolt", "shotgun_sawn" }), (Arms.Rifle, true, new[] { "rifle_auto", "rifle_bolt", "shotgun_sawn" }), (Arms.Club2, false, new[] { "bat" }) })
                foreach (var m in models)
                {
                    var hold = CombatMotion.Hold(arms, crouched).Value;
                    var pts = (JObject)JObject.Parse(File.ReadAllText(Path.Combine(weapons, m, m + ".json")))["points_unity"];
                    var off = P(pts, "grip_off");
                    foreach (var width in new[] { 0.31, 0.36, 0.40 })
                        foreach (var reach in new[] { 0.55, 0.62, 0.68 })
                            foreach (var rise in new[] { -0.04, 0.0, 0.04 })
                            {
                                var offShoulder = (-width, rise, 0.0);
                                // (the palm model the holds were sized on: the palm the end of a straight arm; the chain the game
                                // solves is TheReadyHoldsBendTheOffElbowOnTheIkChain)
                                var (grip, line) = CombatMotion.PlaceHold(hold, offShoulder, reach, reach, off, (0, 0, 0));
                                var offAt = Add(grip, CombatMotion.HoldTurn(line, off));
                                var who = $"{arms}{(crouched ? " crouched" : "")} {m}, shoulders {width} m, reach {reach} m, the off shoulder {rise:+0.00;-0.00} m";
                                var dOff = Dist(offAt, offShoulder);
                                if (dOff > 0.97 * reach) wrong.Add($"{who}: grip_off {dOff:0.00} m from the off shoulder (reach {reach})");
                                var eMain = Elbow(Dist(grip, (0, 0, 0)), reach); var eOff = Elbow(dOff, reach);
                                if (eMain < 80 || eMain > 120) wrong.Add($"{who}: the main elbow {eMain:0}°");
                                if (eOff < 20 || eOff > (arms == Arms.Club2 ? 125 : 100)) wrong.Add($"{who}: the off elbow {eOff:0}°");
                                if (arms != Arms.Rifle) continue;
                                var butt = P(pts, "butt");
                                for (var t = 0.0; t <= 1.0001; t += 0.1)
                                {
                                    var along = (butt.X + (off.X - butt.X) * t, butt.Y + (off.Y - butt.Y) * t, butt.Z + (off.Z - butt.Z) * t);
                                    var at = Add(grip, CombatMotion.HoldTurn(line, along));
                                    if (at.X > -width - 0.05 && at.X < 0.05 && at.Y > -0.62 && at.Y < 0.08 && at.Z < 0.06)
                                    { wrong.Add($"{who}: the gun {at.Z * 100:0} cm ahead of the shoulders over the trunk at {t:0.0} of butt to fore-end"); break; }
                                }
                            }
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>The ready holds on the arm the game's IK solves (Limbs.cs: TwoBone from the shoulder to the wrist, the hand
        /// turned to the grip's frame, the palm's centre CombatMotion.PalmAlong/PalmOut of the hand's length off the wrist):
        /// on the same bodies (shoulders 0.31-0.40 m apart, reach 0.55-0.68 m, the support shoulder ±4 cm), with arms of real
        /// proportions (upper arm 0.186, forearm 0.146, wrist to the middle knuckle 0.045-0.055 of stature: segment norms),
        /// every staged weapon: the off hand's wrist within 0.95 of its arm and its elbow bent 20-100° (125° on a club), the main
        /// elbow bent at least 80°.
        /// (PlaceHold kept grip_off within 0.95 of the palm's reach on a straight wrist; a fore-end's grip holds the hand across
        /// the line from the shoulder, so on this chain the off wrist fell at 0.99-1.03 of the arm on 28-33 of the 81 long-gun
        /// bodies and the IK straightened the arm, 2°: the off elbows CombatMotionPlayTests measured at 2°, 2026-11-17.)</summary>
        [Test]
        public void TheReadyHoldsBendTheOffElbowOnTheIkChain()
        {
            var weapons = Path.Combine(Path.GetDirectoryName(Dir()), "Weapons");
            (double X, double Y, double Z) P(JObject pts, string k) { var a = pts[k].Values<double>().ToArray(); return (a[0], a[1], a[2]); }
            static (double X, double Y, double Z) Sub((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);
            static double Len((double X, double Y, double Z) a) => System.Math.Sqrt(a.X * a.X + a.Y * a.Y + a.Z * a.Z);
            static double Elbow(double d, double upper, double fore)
            {
                // TwoBone.Solve: the chain's end clamped into its reach, the elbow's bend from straight
                d = System.Math.Min(System.Math.Max(d, System.Math.Abs(upper - fore) + 1e-4), upper + fore - 1e-4);
                var c = System.Math.Max(-1.0, System.Math.Min(1.0, (upper * upper + fore * fore - d * d) / (2 * upper * fore)));
                return 180.0 - System.Math.Acos(c) * 180.0 / System.Math.PI;
            }
            var wrong = new List<string>();
            foreach (var (arms, crouched, models) in new[] { (Arms.Rifle, false, new[] { "rifle_auto", "rifle_bolt", "shotgun_sawn" }), (Arms.Rifle, true, new[] { "rifle_auto", "rifle_bolt", "shotgun_sawn" }), (Arms.Club2, false, new[] { "bat" }) })
                foreach (var m in models)
                {
                    var hold = CombatMotion.Hold(arms, crouched).Value;
                    var pts = (JObject)JObject.Parse(File.ReadAllText(Path.Combine(weapons, m, m + ".json")))["points_unity"];
                    var off = P(pts, "grip_off");
                    foreach (var handShare in new[] { 0.045, 0.055 })
                        foreach (var width in new[] { 0.31, 0.36, 0.40 })
                            foreach (var reach in new[] { 0.55, 0.62, 0.68 })
                                foreach (var rise in new[] { -0.04, 0.0, 0.04 })
                                {
                                    // reach = upper + fore + PalmAlong · hand (Limbs.cs Hand.Reach)
                                    var k = reach / (0.186 + 0.146 + CombatMotion.PalmAlong * handShare);
                                    double upper = 0.186 * k, fore = 0.146 * k, hand = handShare * k;
                                    var offShoulder = (-width, rise, 0.0);
                                    var offPalm = CombatMotion.PalmFromWrist(CombatMotion.OffGrip(m), true, hand);
                                    var mainPalm = CombatMotion.PalmFromWrist(CombatMotion.MainGrip(m), false, hand);
                                    var (grip, line) = CombatMotion.PlaceHold(hold, offShoulder, reach, upper + fore, off, offPalm);
                                    var offWrist = Add(grip, CombatMotion.HoldTurn(line, Sub(off, offPalm)));
                                    var mainWrist = Sub(grip, CombatMotion.HoldTurn(line, mainPalm));
                                    var who = $"{arms}{(crouched ? " crouched" : "")} {m}, shoulders {width} m, reach {reach} m (hand {handShare} of stature), the off shoulder {rise:+0.00;-0.00} m";
                                    var dOff = Len(Sub(offWrist, offShoulder));
                                    if (dOff > 0.95 * (upper + fore) + 1e-6) wrong.Add($"{who}: the off wrist at {dOff / (upper + fore):0.000} of its arm");
                                    var eOff = Elbow(dOff, upper, fore);
                                    if (eOff < 20 || eOff > (arms == Arms.Club2 ? 125 : 100)) wrong.Add($"{who}: the off elbow {eOff:0}° on the chain the IK solves");
                                    var eMain = Elbow(Len(mainWrist), upper, fore);
                                    if (eMain < 80) wrong.Add($"{who}: the main elbow {eMain:0}° on the chain the IK solves");
                                }
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>A two-handed weapon (a long gun, a two-handed club) stays in both hands from its ready stance down into cover
        /// and in the crouch held there: every state of the way down holds it (HandsIk.Hold). (The way down played its
        /// unarmed capture's hands: the off hand let go for the whole crouch and the hold ramped back in once crouched,
        /// 2026-11-17.)</summary>
        [Test]
        public void ATwoHandedWeaponStaysInBothHandsIntoCover()
        {
            foreach (var a in new[] { Arms.Rifle, Arms.Club2 })
            {
                Assert.That(CombatMotion.Hold(a, false), Is.Not.Null, $"{a}: a ready hold");
                var ready = CombatMotion.State(CombatMotion.Idle(a));
                Assert.That(ready.Hands, Is.EqualTo(HandsIk.Hold), $"{a}: {ready.Name}");
                var down = CombatMotion.State("cover_down");
                Assert.That(down.Hands, Is.EqualTo(HandsIk.Hold), $"{a}: {down.Name}, the way down from {ready.Name}");
                var held = CombatMotion.State(CombatMotion.Next(down, a, true));
                Assert.That(held, Is.Not.Null, $"{a}: where {down.Name} goes");
                Assert.That(held.Name, Is.EqualTo(CombatMotion.Cover(a)), $"{a}: {down.Name} goes to the crouch held");
                Assert.That(held.Hands, Is.EqualTo(HandsIk.Hold), $"{a}: {held.Name}");
            }
        }

        /// <summary>While a man's captured two-handed cut plays he holds the club as the captured man did (palms 17.6 cm apart, CMU 02_07); in every
        /// other state, and a woman in all, as the weapon has the hands.</summary>
        [Test]
        public void AMansCutIsHeldAsItsActorHeldIt()
        {
            foreach (var s in CombatMotion.States)
            {
                Assert.That(CombatMotion.CutPalms(s, true), Is.Null, $"{s.Name}: a woman's hands");
                Assert.That(CombatMotion.CutPalms(s, false), s.Gate == "strike2" ? Is.EqualTo(0.176) : Is.Null, $"{s.Name}: a man's hands");
            }
            Assert.That(CombatMotion.CutPalms(null, false), Is.Null);
        }

        /// <summary>A man's two-handed club goes up out of his crouched hold as his hips rise and ends in the common one; a woman's ends in hers, from the common
        /// one; no other weapon's hold follows the hips. (One hold for both had the club's hands at a crouching man's knees, 2026-12-26.)</summary>
        [Test]
        public void TheClubsHoldFollowsTheHips()
        {
            static bool Same(CombatMotion.ReadyHold? a, CombatMotion.ReadyHold b) => a is { } h && System.Math.Abs(h.Pitch - b.Pitch) < 1e-9 && System.Math.Abs(h.Across - b.Across) < 1e-9
                && System.Math.Abs(h.Grip.X - b.Grip.X) < 1e-9 && System.Math.Abs(h.Grip.Y - b.Grip.Y) < 1e-9 && System.Math.Abs(h.Grip.Z - b.Grip.Z) < 1e-9;
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, false, CombatMotion.ClubHipsCrouchF), CombatMotion.ClubCrouchedM), "a man at the crouch's height");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, false, false, 0.95), CombatMotion.ClubReady), "a man standing");
            // (upright, his is the swordsman's, who stood so: his own is made for the lean of his ready, club pick 3)
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, false, false, 0.95, CombatMotion.ClubLeanUpright), CombatMotion.ClubReadyF), "a man standing upright");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, false, false, 0.95, 45), CombatMotion.ClubReady), "a man leaning further than his ready");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, false, CombatMotion.ClubHipsCrouchF, CombatMotion.ClubLeanUpright), CombatMotion.ClubCrouchedM), "a man at the crouch's height, upright");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, true, 0.2), CombatMotion.ClubReady), "a woman crouched");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, false, true, 0.95), CombatMotion.ClubReadyF), "a woman standing");
            var last = double.PositiveInfinity;
            for (var hips = 0.3; hips <= 0.95; hips += 0.05) { var y = CombatMotion.Hold(Arms.Club2, true, false, hips).Value.Grip.Y; Assert.That(y, Is.LessThanOrEqualTo(last + 1e-9), $"hips at {hips:0.00}"); last = y; }
            foreach (var hips in new[] { 0.3, 0.6, 0.95 }) Assert.That(Same(CombatMotion.Hold(Arms.Rifle, true, false, hips), CombatMotion.LongGunCrouched), $"the long gun, hips at {hips:0.00}");
        }

        private static (double X, double Y, double Z) Add((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        [Test]
        public void TheFightsPaceKeepsMotionHuman()
        {
            Assert.That(CombatMotion.Rate(CombatPace.Normal, false), Is.EqualTo(1f));
            Assert.That(CombatMotion.Rate(new CombatPace(3f, false), false), Is.EqualTo(1.6f).Within(1e-4));
            Assert.That(CombatMotion.Rate(new CombatPace(1f, true), false), Is.EqualTo(1f), "skip leaves our own turns alone");
            Assert.That(CombatMotion.Rate(new CombatPace(1f, true), true), Is.EqualTo(2.5f).Within(1e-4));
            Assert.That(CombatMotion.Rate(new CombatPace(0.5f, false), false), Is.EqualTo(1f), "never slower than captured");
        }
    }
}
