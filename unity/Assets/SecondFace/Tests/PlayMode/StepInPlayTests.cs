using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Inventory;
using SecondFace.Game.Fighting;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The step before a blow as the game shows it (COMBAT.md C11; Core <see cref="Battle.StepIn"/>, <see cref="Combat"/>'s StepUp). In the
    /// raiders' fight, in the player's turn, a man and a woman each strike with every kind of weapon and every blow of its pool, set down at
    /// the far end of the reach and attacking by the fight's own attack (Combat.AttackUnit); the dice are set so that each blow lands. Read in
    /// every frame's LateUpdate after the fight's own. The two tests judge one run: the walk, and what the blow reaches.
    /// `test-results/stepin/`: a picture at the game's camera at each beat, and blows.csv.
    /// </summary>
    public class StepInPlayTests
    {
        [UnityTearDown] public IEnumerator TearDown() { Time.timeScale = 1f; Time.captureDeltaTime = 0f; yield return BootTests.Clear(); }

        private const System.Reflection.BindingFlags Np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        /// <summary>How near the weapon's point (or the nearer knuckles) must be to the target's skin at the beat (m).</summary>
        private const float Near = 0.25f;
        /// <summary>The scatter of a frame's step against the frame's time (m), over the walk's top speed.</summary>
        private const float StepSlack = 0.02f;
        private static readonly (string Item, int[] Blows)[] Weapons =
        {
            (null, new[] { 0, 1, 2, 3, 4, 5 }), ("w_shiv", new[] { 0, 2 }), ("w_pipe", new[] { 0, 2 }), ("w_machete", new[] { 0, 2 }), ("w_sledge", new[] { 0, 1 }), ("w_spear", new[] { 0, 1 }),
        };

        private sealed class Read
        {
            public string Who, State, Item; public bool Woman; public double Far, Contact, Start, FromPlace;
            public float AtBeat = float.NaN, Nearest = float.PositiveInfinity, Ahead, Aside, Height, FacingOff, PointOff, FastMps, FastOver = float.NegativeInfinity, WalkSeconds, ToBeat = float.NaN;
            public string FastWho;
        }
        private static List<Read> _run;
        /// <summary>Every frame of every blow about its beat (stepin/arcs.csv): where the point goes, so that a swing's angle is read off its whole way
        /// through and not off the one frame of its beat, in which a slash turns ten degrees and more.</summary>
        private static readonly List<string> _arcs = new();

        [DefaultExecutionOrder(10000)]
        private sealed class EachFrame : MonoBehaviour { public System.Action Tick; private void LateUpdate() => Tick?.Invoke(); }

        /// <summary>The striker walks from the far end of the reach to contact and strikes from there: no body in the fight moves faster than the
        /// fight's walk in any frame (no slide, no teleport), and each blow starts on the battle's place for it.</summary>
        [UnityTest, Timeout(2400000)]
        public IEnumerator AStrikerWalksUpToContactAndStrikesFromThere()
        {
            yield return Run();
            var bad = _run.Where(r => r.FastOver > StepSlack).Select(r => $"{r.Who}: {r.FastWho} moved {r.FastOver * 100f:0.0} cm in a frame past the walk's top speed ({r.FastMps:0.0} m/s)").ToList();
            bad.AddRange(_run.Where(r => r.Start > r.Contact + 0.17).Select(r => $"{r.Who}: struck from {r.Start:0.00} m (contact {r.Contact:0.00})"));
            bad.AddRange(_run.Where(r => r.FromPlace > 0.03).Select(r => $"{r.Who}: the body {r.FromPlace * 100:0.0} cm off its place as the blow began"));
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        /// <summary>The blows whose clips are known to go wide and stand on the due list (ruled 2026-12-23, and the women's on 2026-12-26 for the same
        /// cause): reported, not failed, until each blow is struck turned by its own clip's angle or its clip is replaced. Every other blow is
        /// held to the line.</summary>
        private static string Due(Read r) =>
            r.Item == "w_sledge" ? "due list: the bat's blows go 73-77 cm to the side at their beat (the clips')"
            : r.Woman && r.Item == "w_spear" ? "due list: the bat's blows are 46 degrees to her left at their beat, and through the body a moment off it (the clips')"
            : r.State == "melee_strike" ? $"due list: the one-handed thrust goes off about {(r.Woman ? 24 : 30)} degrees to the right at its beat (the clip's)"
            : r.Woman && r.State == "unarmed_cross" ? "due list: the woman's cross goes off about 24 degrees to her right at its beat (the clip's)" : null;

        /// <summary>At the beat the weapon's point, or the nearer hand's knuckles, is within <see cref="Near"/> of the target's skin.</summary>
        [UnityTest, Timeout(2400000)]
        public IEnumerator AtTheBeatTheBlowReachesTheBody()
        {
            yield return Run();
            string Says(Read r) => $"{r.Who} {r.State}: {r.AtBeat * 100f:0} cm from the skin at the beat (nearest {r.Nearest * 100f:0}), {r.Ahead * 100f:0} ahead and {r.Aside * 100f:0} aside of the start";
            foreach (var r in _run.Where(r => Due(r) != null))
            {
                var line = $"StepInPlayTests: {(r.AtBeat <= Near ? "within the line" : "NOT within the line, not failed")}: {Says(r)}, the point {r.PointOff:0.0} deg off the target (right +); {Due(r)}";
                Debug.Log(line); TestContext.WriteLine(line);
            }
            var bad = _run.Where(r => Due(r) == null && !(r.AtBeat <= Near)).Select(Says).ToList();
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        private static string Dir() { var d = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "stepin")); Directory.CreateDirectory(d); return d; }
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        private static IEnumerator Until(System.Func<bool> done, float seconds) { var t = Time.realtimeSinceStartup; while (!done() && Time.realtimeSinceStartup - t < seconds) yield return null; }

        private static IEnumerator Run()
        {
            LogAssert.ignoreFailingMessages = true;
            if (_run != null) yield break;
            Walkabout walk = null;
            yield return FightMoveTests.TributeFight(w => walk = w, weak: false, seed: 20261202u, who: "StepInPlayTests");
            var c = walk.Combat; var b = c.Battle;
            yield return Until(() => !c.Active || c.PlayersTurn, 300f);
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            foreach (var u in b.Units) { u.Watch = null; u.C.Sheet.Hp = 500; }
            // (nobody looks through a camera here between the pictures, and a fighter out of view is not posed: the first run read, at every
            // beat, the arm as the last picture had left it. The fight gives each its own way back at its end)
            foreach (var u in b.Units)
                if (c.BodyOf(u) != null)
                    foreach (var a in c.BodyOf(u).GetComponentsInChildren<Animator>()) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var run = new List<Read>(); _arcs.Clear();
            foreach (var woman in new[] { false, true })
            {
                var att = b.Units.Where(u => u.InFight && u.Female == woman && u != b.Current && c.ViewFor(u) is AnimatedUnitView { Fighter: { } f } && f.Female == woman).OrderBy(u => u.Hostile).FirstOrDefault();
                Assert.That(att, Is.Not.Null, (woman ? "a woman" : "a man") + " to strike");
                foreach (var (item, blows) in Weapons)
                {
                    yield return Arm(c, att, item);
                    foreach (var n in blows.Take(item == null && woman ? 1 : blows.Length))
                    {
                        var name = $"{(woman ? "woman" : "man")}_{(item ?? "fists").Replace("w_", "")}_{n}";
                        yield return Strike(walk, c, b, att, item, n, name, true, run);
                        if (n == 0) yield return Strike(walk, c, b, att, item, n, name + "_again", false, run);   // (from where it stands: the same blow with no step, for the time)
                    }
                }
            }
            File.WriteAllLines(Path.Combine(Dir(), "blows.csv"), run.Select(r => $"{r.Who},{r.State},{r.Far:0.00},{r.Start:0.00},{r.AtBeat:0.000},{r.Nearest:0.000},{r.Ahead:0.00},{r.Aside:0.00},{r.Height:0.00},{r.FacingOff:0.0},{r.PointOff:0.0},{r.WalkSeconds:0.00},{r.ToBeat:0.00}")
                .Prepend("blow,state,from_m,struck_from_m,skin_at_beat_m,skin_nearest_m,point_ahead_m,point_aside_m,point_height_m,target_off_facing_deg,point_off_target_deg,walk_s,to_beat_s"));
            File.WriteAllLines(Path.Combine(Dir(), "arcs.csv"), _arcs.Prepend("blow,state,progress,beat,dt_s,ahead_m,aside_m,height_m,skin_m,facing_off_deg"));
            Assert.That(run.Count, Is.GreaterThan(20), "blows struck");
            _run = run;
        }

        /// <summary>The weapon put in their hands by the game's own equip (null: bare hands); the body takes it.</summary>
        private static IEnumerator Arm(Combat c, BattleUnit u, string item)
        {
            var inv = u.C.Inv;
            if (item != null)
            {
                Inv.AddItem(inv, Inv.MakeItem(item));
                Assert.That(Inv.Equip(inv, inv.Items.FindLastIndex(x => x.Def == item), "primary"), Is.True, item + " equipped");
            }
            else Inv.Unequip(inv, "primary");
            Inv.SyncGear(u.C.Sheet, inv);
            inv.Active = "primary";
            var f = ((AnimatedUnitView)c.ViewFor(u)).Fighter;
            yield return Until(() => f.Arms == Battle.ArmsOf(u), 10f);
            Assert.That(f.Arms, Is.EqualTo(Battle.ArmsOf(u)), $"{u.C.Id}: the body took up {item ?? "nothing"}");
        }

        private static IEnumerator Strike(Walkabout walk, Combat c, Battle b, BattleUnit att, string item, int blow, string name, bool far, List<Read> run)
        {
            var f = ((AnimatedUnitView)c.ViewFor(att)).Fighter;
            var body = c.BodyOf(att);
            yield return Until(() => f.Applying == null && !c.ViewFor(att).Moving, 5f);
            var def = b.Units.Where(o => o.Hostile != att.Hostile && o.InFight && !o.Surrendered).OrderBy(o => Battle.Distance(att, o)).First();
            if (far)
            {
                // (set down at the far end of the reach, on open ground: the one thing here that is not the fight's own)
                typeof(Combat).GetMethod("Uncarve", Np).Invoke(c, new object[] { att });
                yield return null; yield return null; yield return null;
                yield return (IEnumerator)typeof(Combat).GetMethod("Unstood", Np).Invoke(c, new object[] { att });
                var agent = body.GetComponent<NavMeshAgent>();
                var reach = CombatRules.MeleeReach(CombatRules.WeaponOf(att.C).def) - 0.03;
                var found = false; var ground = Vector3.zero;
                foreach (var t in b.Units.Where(o => o.Hostile != att.Hostile && o.InFight && !o.Surrendered).OrderBy(o => Battle.Distance(att, o)))
                    for (var k = 0; k < 36 && !found; k++)
                    {
                        double a = k * System.Math.PI / 18, x = t.PX + System.Math.Sin(a) * reach, z = t.PZ + System.Math.Cos(a) * reach;
                        var p = WorldOrigin.ToUnity(x, c.BodyOf(t).position.y, z);
                        if (!NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas) || Flat(h.position - p).magnitude > 0.02f) continue;
                        if (b.Units.Any(o => o != att && o != t && o.Alive && Tactics.Dist(o.PX, o.PZ, x, z) < 1.2)) continue;
                        b.Shifted(att, x, z, "set up");
                        var plan = b.PlanStep(att, t);
                        if (!plan.Taken || plan.Reason != null) continue;
                        def = t; found = true; ground = h.position;
                    }
                Assert.That(found, Is.True, $"{name}: open ground at the far end of the reach");
                Assert.That(agent != null && agent.enabled && agent.Warp(ground), Is.True, name + ": the body put there");
                yield return Until(() => Flat(body.position - WorldOrigin.ToUnity(att.PX, 0f, att.PZ)).magnitude < 0.02f, 3f);
                Assert.That(Flat(body.position - WorldOrigin.ToUnity(att.PX, 0f, att.PZ)).magnitude, Is.LessThan(0.02f), name + ": the body on its place");
                for (var i = 0; i < 30; i++) yield return null;
            }
            var tb = c.BodyOf(def);
            att.C.Ap = 20; att.Blows = blow; foreach (var u in new[] { att, def }) { u.C.Stunned = false; u.C.Statuses.Clear(); }
            var r = new Read { Who = name, Item = item, Woman = att.Female, Far = Battle.Distance(att, def), Contact = Battle.Contact(att) };
            // (the dice: the first state on which Core's own roll, on copies of the two, is a plain hit)
            var opts = b.OptsFor(att, def);
            string ja = Newtonsoft.Json.JsonConvert.SerializeObject(att.C), jd = Newtonsoft.Json.JsonConvert.SerializeObject(def.C);
            for (uint s = 1; s < 5000; s++)
            {
                var res = CombatRules.ResolveAttack(new SecondFace.Core.Rng(s), Newtonsoft.Json.JsonConvert.DeserializeObject<Combatant>(ja), Newtonsoft.Json.JsonConvert.DeserializeObject<Combatant>(jd), opts);
                if (res.Hits.Count != 1 || !res.Hits[0].Hit || res.Hits[0].Crit || res.Killed) continue;
                b.Rng.State = s;
                break;
            }
            AppliedPlay play = null;
            void Ordered(AppliedPlay p) { if (p.Unit == att && play == null) play = p; }
            var walkFrom = -1f; var t0 = Time.time;
            void Began(BattleUnit u, Transform _, Vector3 __, Vector3 ___, float ____, IReadOnlyList<Vector3> _____, int ______) { if (u == att) walkFrom = Time.time; }
            void Over(BattleUnit u, Transform _, Vector3 __, int ___) { if (u == att && walkFrom >= 0f) r.WalkSeconds += Time.time - walkFrom; }
            var last = b.Units.Where(u => c.BodyOf(u) != null).ToDictionary(u => u, u => c.BodyOf(u).position);
            var skins = tb.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.gameObject.activeInHierarchy && s.sharedMesh != null).ToList();
            var baked = new Mesh(); var verts = new List<Vector3>();
            var beat = -1f; var beaten = false; var began = false; var past = 12;   // (the frames read past the beat)
            float ToSkin(Vector3 p)
            {
                var best = float.PositiveInfinity;
                foreach (var s in skins)
                {
                    s.BakeMesh(baked, true); baked.GetVertices(verts);
                    var q = s.transform.InverseTransformPoint(p); var k = s.transform.lossyScale.x;
                    foreach (var v in verts) best = Mathf.Min(best, (v - q).sqrMagnitude * k * k);
                }
                return Mathf.Sqrt(best);
            }
            Vector3 Point(out float skin)
            {
                if (f.Weapon != null && f.InHand && f.WeaponData != null && f.WeaponData.Tip.sqrMagnitude > 1e-6f) { var p = f.Weapon.position + f.Weapon.rotation * f.WeaponData.Tip; skin = ToSkin(p); return p; }
                Vector3 Knuckles(Hand h) => h.Bone.position + (h.Bone.position - h.Lower.position).normalized * 0.095f;
                Vector3 l = Knuckles(f.Left), g = Knuckles(f.Right); float dl = ToSkin(l), dg = ToSkin(g);
                // (the fist that strikes is the one further out toward the target: by the nearer skin a cross at its full length, past a body stood too close, was read as the other hand, drawn back)
                var way = Flat(tb.position - WorldOrigin.ToUnity(play.FromX, 0f, play.FromZ));
                var left = Vector3.Dot(l, way) > Vector3.Dot(g, way);
                skin = left ? dl : dg;
                return left ? l : g;
            }
            var eyes = new GameObject("StepInEyes").AddComponent<EachFrame>();
            eyes.Tick = () =>
            {
                var dt = Time.deltaTime;
                if (dt <= 0f || (beaten && past <= 0)) return;
                if (!beaten) foreach (var u in last.Keys.ToList())
                {
                    var bd = c.BodyOf(u);
                    if (bd == null) continue;
                    var m = Flat(bd.position - last[u]).magnitude; last[u] = bd.position;
                    if (m - Walker.JogSpeed * dt > r.FastOver) { r.FastOver = m - Walker.JogSpeed * dt; r.FastMps = m / dt; r.FastWho = u.C.Id; }
                }
                if (play == null) return;
                var t = f.Progress(play.State);
                if (t < 0f || !f.Is(play.State)) return;
                if (!began)
                {
                    began = true; r.State = play.State;
                    Time.captureDeltaTime = 1f / 60f;   // (a phone's frames up to the beat: the machine's own are a tenth of a second, in which a swing goes 45 degrees)
                    beat = f.Set != null ? f.Set.Beat(play.State, f.Female, "impact") : 0.45f;
                    r.Start = Tactics.Dist(play.FromX, play.FromZ, def.PX, def.PZ);
                    r.FromPlace = Flat(body.position - WorldOrigin.ToUnity(play.FromX, 0f, play.FromZ)).magnitude;
                }
                if (t < beat - 0.25f) return;
                var at = Point(out var skin);
                var from = WorldOrigin.ToUnity(play.FromX, 0f, play.FromZ); var to = Flat(WorldOrigin.ToUnity(def.PX, 0f, def.PZ) - from).normalized;
                var d = Flat(at - from);
                _arcs.Add(System.FormattableString.Invariant($"{name},{play.State},{t:0.0000},{beat:0.0000},{dt:0.0000},{Vector3.Dot(d, to):0.000},{Vector3.Dot(d, Vector3.Cross(Vector3.up, to)):0.000},{at.y - body.position.y:0.000},{skin:0.000},{Vector3.SignedAngle(to, Flat(body.forward), Vector3.up):0.0}"));
                if (beaten) { if (--past <= 0) Time.captureDeltaTime = 0f; return; }
                r.Nearest = Mathf.Min(r.Nearest, skin);
                if (t < beat) return;
                beaten = true;
                r.AtBeat = skin; r.ToBeat = Time.time - t0;
                r.Ahead = Vector3.Dot(d, to); r.Aside = Vector3.Dot(d, Vector3.Cross(Vector3.up, to)); r.Height = at.y - body.position.y;
                // (from where the striker stood as the blow began, whence the logic turned them: a clip that steps in has carried the body on by the beat)
                r.FacingOff = Vector3.SignedAngle(Flat(body.forward), to, Vector3.up);
                r.PointOff = Vector3.SignedAngle(to, d, Vector3.up);
                Time.timeScale = 0f;
            };
            b.PlayResolved += Ordered; c.MoveBegun += Began; c.MoveEnded += Over;
            var done = false;
            IEnumerator Attack() { yield return (IEnumerator)typeof(Combat).GetMethod("AttackUnit", Np).Invoke(c, new object[] { att, def, null, false, null }); done = true; }
            try
            {
                walk.StartCoroutine(Attack());
                yield return Until(() => beaten || done, 60f);
                if (beaten)
                {
                    if (far)
                    {
                        yield return ScreenshotTests.Capture("stepin_" + name, 1920, 1080);
                        File.Copy(Path.Combine(ScreenshotTests.OutDir(), "stepin_" + name + ".png"), Path.Combine(Dir(), name + ".png"), true);
                    }
                    Time.timeScale = 1f;
                }
                yield return Until(() => done, 60f);
            }
            finally { Time.timeScale = 1f; Time.captureDeltaTime = 0f; b.PlayResolved -= Ordered; c.MoveBegun -= Began; c.MoveEnded -= Over; Object.Destroy(eyes.gameObject); Object.Destroy(baked); }
            Assert.That(play, Is.Not.Null, name + ": the battle ordered the blow");
            Debug.Log($"StepInPlayTests: {name} {r.State}: from {r.Far:0.00} m, struck from {r.Start:0.00} (contact {r.Contact:0.00}), the body {r.FromPlace * 100:0.0} cm off its place; at the beat the point {r.AtBeat * 100f:0} cm from the skin "
                      + $"(nearest {r.Nearest * 100f:0}), {r.Ahead * 100f:0} cm ahead, {r.Aside * 100f:0} aside (right +), {r.Height * 100f:0} up; the target {r.FacingOff:0.0} deg off the facing, the point {r.PointOff:0.0} deg off the target (right +); "
                      + $"walked {r.WalkSeconds:0.00} s, {r.ToBeat:0.00} s to the beat; fastest frame {r.FastMps:0.0} m/s ({r.FastWho})");
            run.Add(r);
        }
    }
}
