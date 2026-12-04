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
    /// The fight's motion with weapons in hands (COMBAT.md A1–A8), on the game's own people (a Rocketbox man and woman as the
    /// gate makes them, with the people's controller and every runtime system on) through the game's own view
    /// (<see cref="CombatViews.ForBody"/>, the path a fight takes): each action plays its state and comes back to the weapon's
    /// stance by itself; the weapon stays in the hand (its grip within 1 cm of the palm) and the off hand on its grip
    /// (within 2 cm) all through aim and fire; every one-shot state of the table goes on where the table says within its
    /// own length (none is left hanging); in a fight the game starts, the bodies are the animated views. Needs the fight's
    /// set built (Second Face/Build the fight's motion and weapons): ignored until then.
    /// </summary>
    public class CombatMotionPlayTests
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

        /// <summary>(A1) An open field with no geometry (no snap): a battle to order a lone body's plays through.</summary>
        private sealed class OpenField : IBattleField
        {
            public double PathLength(BattleUnit u, double x, double z) => Tactics.Dist(u.PX, u.PZ, x, z);
            public bool LineOfSight(BattleUnit a, BattleUnit b) => true;
            public bool LineOfSightFrom(double x, double z, BattleUnit b) => true;
            public string Cover(BattleUnit att, BattleUnit def) => "none";
            public CombatContext Context(BattleUnit def) => new();
            public IEnumerable<(double X, double Z)> Candidates(BattleUnit u, double reachMetres) => System.Array.Empty<(double, double)>();
        }

        /// <summary>Runs <paramref name="act"/> and records every whole-body state the fighter goes through until
        /// <paramref name="after"/> seconds past its end.</summary>
        private IEnumerator Seen(AnimatedUnitView v, IEnumerator act, List<string> seen, float after)
        {
            var f = v.Fighter;
            var done = false;
            IEnumerator Run() { yield return act; done = true; }
            _host.StartCoroutine(Run());
            var tail = 0f;
            while (tail < after)
            {
                if (f.Current != null && (seen.Count == 0 || seen[^1] != f.Current)) seen.Add(f.Current);
                if (done) tail += Time.deltaTime;
                yield return null;
            }
        }

        private static IEnumerator Do(System.Action a) { a(); yield break; }

        private static readonly (string Item, Arms Arms)[] Kit =
        {
            ("w_carbine556", Arms.Rifle), ("w_pistol9", Arms.Pistol), ("w_machete", Arms.Melee), (null, Arms.Unarmed), ("w_sledge", Arms.Club2),
        };

        // ------------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(1800000)]
        public IEnumerator EveryActionPlaysItsStateAndComesBackToTheStance()
        {
            yield return Arena();
            var target = new Vector3(0f, 0f, 8f);
            var wrong = new List<string>();
            foreach (var (item, arms) in Kit)
                foreach (var id in new[] { Man, Woman })
                {
                    var v = Person(id, new Vector3(0f, 0f, 0f), item);
                    var f = v.Fighter;
                    var who = $"{id} with {item ?? "fists"}";
                    yield return Wait(1.2f);
                    var idle = CombatMotion.Idle(arms);
                    if (f.Current != idle) wrong.Add($"{who}: drew into {f.Current}, not {idle}");
                    if (f.Held.Shown && !f.InHand) wrong.Add($"{who}: the weapon not drawn");
                    IEnumerator Returns(string what, float within)
                    {
                        for (var t = 0f; t < within && f.Current != idle; t += Time.deltaTime) yield return null;
                        if (f.Current != idle) wrong.Add($"{who}: after {what}, {f.Current} (not back to {idle} within {within} s)");
                    }
                    var seen = new List<string>();
                    if (arms == Arms.Rifle || arms == Arms.Pistol)
                    {
                        yield return Seen(v, v.OnAim(target), seen, 0.1f);
                        if (!f.Is(CombatMotion.Aim(arms))) wrong.Add($"{who}: aimed into {f.Current}, not {CombatMotion.Aim(arms)}");
                        // a long gun's rounds are fired on the hold itself, each kicking the chest back (Fighter.Recoil): the
                        // stance never leaves the hold's actor between rounds
                        var kicks = 0; var was = 0f;
                        IEnumerator Kicks() { while (true) { if (f.RecoilNow > was + 1f) kicks++; was = f.RecoilNow; yield return null; } }
                        var watcher = _host.StartCoroutine(Kicks());
                        seen.Clear();
                        yield return Seen(v, v.OnFire(target + Vector3.up * 1.1f, true, 0, 1), seen, 0.1f);
                        if (arms == Arms.Rifle && (seen.Any(x => x != "rifle_aim") || kicks < 1)) wrong.Add($"{who}: a shot played {string.Join(",", seen)}, {kicks} kick(s)");
                        if (arms == Arms.Rifle)
                        {
                            seen.Clear(); kicks = 0;
                            IEnumerator Burst() { for (var i = 0; i < 3; i++) yield return v.OnFire(target + Vector3.up * 1.1f, true, i, 3); }
                            yield return Seen(v, Burst(), seen, 0.1f);
                            if (seen.Any(x => x != "rifle_aim") || kicks < 3) wrong.Add($"{who}: a burst played {string.Join(",", seen)}, {kicks} kick(s)");
                        }
                        _host.StopCoroutine(watcher);
                        yield return Returns("the shots (lowered)", 4f);
                        seen.Clear();
                        yield return Seen(v, v.OnReload(), seen, 0.2f);
                        if (!seen.Contains(CombatMotion.Reload(arms))) wrong.Add($"{who}: a reload played {string.Join(",", seen)}");
                        yield return Returns("the reload", 3f);
                    }
                    else
                    {
                        for (var n = 0; n < 2; n++)
                        {
                            seen.Clear();
                            var blow = CombatMotion.Strike(arms, f.Female, n);
                            yield return Seen(v, v.OnStrike(target, true), seen, 0.1f);
                            if (!seen.Contains(blow)) wrong.Add($"{who}: blow {n} played {string.Join(",", seen)}, not {blow}");
                            yield return Returns(blow, 4f);
                        }
                        seen.Clear();
                        yield return Seen(v, Do(() => v.OnMiss(target, true)), seen, 0.3f);
                        if (seen.Count == 0 || seen.All(s => s == idle)) wrong.Add($"{who}: a blow that missed played nothing");
                        yield return Returns("a miss", 4f);
                    }
                    // a crit from the front staggers; a graze from behind only turns the body (the procedural hit)
                    seen.Clear();
                    yield return Seen(v, Do(() => v.OnHit(target, "torso", "crit")), seen, 0.3f);
                    if (!seen.Contains(CombatMotion.Heavy(false, "torso"))) wrong.Add($"{who}: a crit played {string.Join(",", seen)}");
                    yield return Returns("a crit", 5f);
                    // down into cover and up
                    seen.Clear();
                    yield return Seen(v, Do(() => v.OnStance("crouch")), seen, 3.5f);
                    if (!seen.Contains("cover_down") || f.Current != CombatMotion.Cover(arms)) wrong.Add($"{who}: a crouch played {string.Join(",", seen)}, holds {f.Current}");
                    v.OnStance("stand");
                    // (as long as the way up plays to its cut, and its fade: combat set v4.4's men's rise is ACCAD Male2_D13's own,
                    // 2.7 s, against the 2 s this waited for the old one)
                    var rise = CombatMotion.State(CombatMotion.StandUp(f.Arms));
                    yield return Returns("standing up", f.Set.Length(rise.Name, f.Female) * (rise.Cut - rise.From) / rise.Speed + rise.Fade + 0.4f);
                    // a throw (the weapon back in hand after it)
                    seen.Clear();
                    var arc = new List<Vector3>();
                    PlaceholderUnitView.ArcPoints(v.Body.position + Vector3.up * 1.5f, target, arc);
                    yield return Seen(v, v.OnThrow(arc, "w_frag"), seen, 0.2f);
                    if (!seen.Contains("throw")) wrong.Add($"{who}: a throw played {string.Join(",", seen)}");
                    yield return Returns("a throw", 3f);
                    if (f.Held.Shown && !f.InHand) wrong.Add($"{who}: the weapon not back in hand after the throw");
                    // hands up
                    seen.Clear();
                    // (to the hold: the way up as long as its clip plays to its cut, and its fade; v4's take 2 s, the old one 0.8)
                    // (on the weapon class's own stance: CombatMotion.Yield, v4.1)
                    var enter = CombatMotion.Yield(f.Arms, f.Female);
                    var up = CombatMotion.State(enter);
                    yield return Seen(v, Do(v.OnYield), seen, f.Set.Length(enter, f.Female) * (up.Cut - up.From) / up.Speed + up.Fade + 0.4f);
                    if (f.Current != up.Then) wrong.Add($"{who}: hands up played {string.Join(",", seen)}, holds {f.Current} (not {up.Then})");
                    v.OnEnd();
                    yield return Wait(1.5f);
                    if (f.FullWeight > 0.05f) wrong.Add($"{who}: the fight's layer still weighs {f.FullWeight:0.00} after the end");
                    Object.Destroy(v.Body.gameObject);
                    yield return null;
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>(ruled 2026-12-03, P4 and P7) An applied clip's body follows the clip's own data at the body's own scale: a man and a woman,
        /// each scaled 1.1 and turned 30 degrees, crouch into cover (cover_down, its root applied); at the play's end the body lies where its
        /// anchor plus the window's path at the play's last time, turned by the anchor's facing and scaled by humanScale x the animator's lossy
        /// scale over the row's, puts it, within 1 mm (computed here apart from the fighter), the play runs to its cut, and its scale is the
        /// lossy one (unscaled, the end would lie a tenth of the travel off).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AnAppliedClipEndsOnItsDataAtTheBodysScale()
        {
            yield return Arena();
            var wrong = new List<string>();
            foreach (var id in new[] { Man, Woman })
            {
                var v = Person(id, new Vector3(id == Man ? -2f : 2f, 0f, 0f), "w_carbine556");
                v.Body.localScale = Vector3.one * 1.1f;
                v.Body.rotation = Quaternion.Euler(0f, 30f, 0f);
                var f = v.Fighter;
                yield return Wait(1.2f);
                var started = false; var ended = false; var endAt = Vector3.zero; var endT = -1f; var endYaw = 0f;
                void S(Fighter x, string state, string clip) { if (x == f && state == "cover_down") started = true; }
                void E(Fighter x, string state, bool walk) { if (x == f && state == "cover_down") { ended = true; endAt = x.Body.position; endT = x.AppliedEndT; endYaw = x.Body.eulerAngles.y; } }
                Fighter.AppliedRootStarted += S; Fighter.AppliedRootEnded += E;
                try
                {
                    // (A1, Q1 ruled 2026-12-03 20:45Z) ordered through the battle: its end taken at resolution from the unit's place and facing
                    // (the body's) at the body's scale; the body ends on it within 1 cm (the STEP property from the battle's side)
                    var u = v.Unit;
                    u.Place(WorldOrigin.WorldX(v.Body.position.x), WorldOrigin.WorldZ(v.Body.position.z)); u.Facing = v.Body.eulerAngles.y;
                    u.BodyScale = f.Animator.humanScale * f.Animator.transform.lossyScale.y;
                    var play = new Battle(new OpenField(), new SecondFace.Core.Rng(1)).OrderPlay(u, Battle.StanceClip("stand", "crouch"));
                    if (play == null || !play.Shifts) { wrong.Add($"{id}: the battle ordered no root-applying crouch ({play})"); continue; }
                    v.OnStance("crouch", play);
                    for (var w = 0f; w < 2f && !started; w += Time.deltaTime) yield return null;
                    if (!started) { wrong.Add($"{id}: cover_down never applied its root ({f.Current})"); continue; }
                    var row = f.AnchorRow; var at = f.AnchorAt; var facing = f.AnchorFacing; var scale = f.AnchorScale;
                    var a = f.Animator;
                    var want = a.humanScale * a.transform.lossyScale.y / row.HumanScale;
                    if (Mathf.Abs(a.transform.lossyScale.y - 1.1f) > 1e-4f) wrong.Add($"{id}: the animator's lossy scale {a.transform.lossyScale.y:0.0000}, not 1.1");
                    if (Mathf.Abs(scale - (float)want) > 1e-5f) wrong.Add($"{id}: the play's scale {scale:0.00000}, not humanScale x lossy over the row's {want:0.00000}");
                    for (var w = 0f; w < 4f && !ended; w += Time.deltaTime) yield return null;
                    if (!ended) { wrong.Add($"{id}: cover_down still applying after 4 s"); continue; }
                    row.At(endT, out var px, out var pz, out _);
                    double k = a.humanScale * 1.1 / row.HumanScale, r = facing * System.Math.PI / 180.0, c = System.Math.Cos(r), sn = System.Math.Sin(r);
                    var ex = at.x + (px * c + pz * sn) * k; var ez = at.z + (-px * sn + pz * c) * k;
                    var off = new Vector2(endAt.x - (float)ex, endAt.z - (float)ez).magnitude;
                    var unscaled = new Vector2((float)(px * (1.1 - 1.0) * a.humanScale / row.HumanScale), (float)(pz * (1.1 - 1.0) * a.humanScale / row.HumanScale)).magnitude;
                    var len = f.Set.Length("cover_down", f.Female);
                    var frame = 2f * Time.deltaTime / Mathf.Max(0.1f, len);
                    Debug.Log($"CombatMotionPlayTests: {id} cover_down ({row.Clip}) at scale 1.1: ended {off * 1000f:0.00} mm from its data (unscaled it would be {unscaled * 1000f:0.0} mm off), "
                              + $"end t {endT:0.000} of cut {row.Cut:0.000}, yaw {endYaw:0.000} against its facing {facing:0.000}, anchor by {f.AnchorBy}");
                    if (off > 0.001f) wrong.Add($"{id}: cover_down ended {off * 1000f:0.00} mm from its data's end (anchor + path x humanScale x lossy)");
                    var onPlay = new Vector2(endAt.x - (float)WorldOrigin.ToUnity(play.X, 0f, play.Z).x, endAt.z - (float)WorldOrigin.ToUnity(play.X, 0f, play.Z).z).magnitude;
                    Debug.Log($"CombatMotionPlayTests: {id} cover_down ended {onPlay * 1000f:0.00} mm from the battle's end {play}");
                    if (onPlay > 0.01f) wrong.Add($"{id}: cover_down ended {onPlay * 1000f:0.00} mm from the end the battle took at resolution {play}");
                    if (endT < row.Cut - frame) wrong.Add($"{id}: cover_down's play ended at {endT:0.000}, short of its cut {row.Cut:0.000}");
                    if (Mathf.Abs(Mathf.DeltaAngle(endYaw, (float)facing)) > 0.01f) wrong.Add($"{id}: the body turned {Mathf.DeltaAngle((float)facing, endYaw):0.000} deg in a clip that does not turn");
                }
                finally { Fighter.AppliedRootStarted -= S; Fighter.AppliedRootEnded -= E; }
                Object.Destroy(v.Body.gameObject);
                yield return null;
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>A long gun's aim is held from the moment it is reached until it has been quiet for the lowering delay, however
        /// long the aim took (a wide turn onto a target at the side, the raise, the facing learnt: longer than the delay); and a
        /// shot asked while the gun is coming down raises it again before the round leaves it. (The quiet was counted from the
        /// aim's start, so a long aim came down the frame it was reached; and the layer crossfading out of the hold still read
        /// as aimed, so the shot fired on the lowering gun: "a shot played rifle_lower", 2026-11-17.)</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheAimHoldsUntilQuietAndAShotNeverLeavesALoweringGun()
        {
            yield return Arena();
            var wrong = new List<string>();
            foreach (var id in new[] { Man, Woman })
            {
                var v = Person(id, Vector3.zero, "w_carbine556");
                var f = v.Fighter;
                yield return Wait(1.2f);
                var side = v.Body.position + v.Body.right * 8f;
                var delay = Mathf.Max(0.6f, v.Pace.Seconds(1.1f, v.Theirs));
                yield return v.OnAim(side);
                if (!f.Is("rifle_aim")) wrong.Add($"{id}: aimed into {f.Current}, not rifle_aim");
                // held, untouched, for most of the delay from the moment the aim is reached
                for (var t = 0f; t < 0.8f * delay; t += Time.deltaTime)
                {
                    if (f.Current != "rifle_aim" || !f.Is("rifle_aim")) { wrong.Add($"{id}: the aim left for {f.Current} {t:0.00} s after it was reached (the delay {delay:0.00} s)"); break; }
                    yield return null;
                }
                // left alone, it comes down ...
                var lowering = false;
                for (var t = 0f; t < delay + 2f && !lowering; t += Time.deltaTime) { lowering = f.Current == "rifle_lower"; if (!lowering) yield return null; }
                if (!lowering) { wrong.Add($"{id}: the aim never came down ({f.Current})"); }
                else
                {
                    // ... and a shot asked as it comes down raises it first: the round leaves a gun held at the aim
                    var kicks = new List<string>(); var was = f.RecoilNow;
                    IEnumerator Kicks() { while (true) { if (f.RecoilNow > was + 1f) kicks.Add(f.Is("rifle_aim") ? f.Current : f.Current + " (the layer leaving rifle_aim)"); was = f.RecoilNow; yield return null; } }
                    var watcher = _host.StartCoroutine(Kicks());
                    yield return v.OnFire(side + Vector3.up * 1.1f, true, 0, 1);
                    yield return null;
                    _host.StopCoroutine(watcher);
                    if (kicks.Count != 1 || kicks[0] != "rifle_aim") wrong.Add($"{id}: a shot asked as the gun came down fired on {(kicks.Count == 0 ? "nothing" : string.Join(",", kicks))}");
                }
                v.OnEnd();
                yield return Wait(0.6f);
                Object.Destroy(v.Body.gameObject);
                yield return null;
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>The fight's end hands the body back on the body itself (Fighter.HandBack): hands held up come down as the
        /// fight's layers let go, at once, the weapon thrown down back in its sling; a body destroyed while its hand-back or a
        /// get-up is still under way takes them with it (nothing is done to it afterwards, no weapon is left behind); and a new
        /// fight's view on the same body stops the last fight's hand-back, which would otherwise let go of the new stance.
        /// (Run by the fight's host, the end held hands up 1.5 s with the layer at full weight, then took the weapon up on a
        /// Fighter destroyed meanwhile: MissingReferenceException at Fighter.Make, 2026-11-17.)</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheEndHandsTheBodyBackAndGoesWithIt()
        {
            yield return Arena();
            var wrong = new List<string>();
            static int Loose() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(t => t.parent == null && t.name.StartsWith("held_"));
            var loose = Loose();
            foreach (var id in new[] { Man, Woman })
            {
                // hands up, then the end: the layers let go at once, the weapon slung
                var v = Person(id, Vector3.zero, "w_carbine556");
                var f = v.Fighter;
                yield return Wait(1.2f);
                v.OnYield();
                yield return Wait(1.5f);
                v.OnEnd();
                yield return Wait(0.8f);
                if (f.FullWeight > 0.05f || f.ArmsWeight > 0.05f) wrong.Add($"{id}: 0.8 s after the end the fight's layers weigh {f.FullWeight:0.00}, {f.ArmsWeight:0.00}");
                if (f.Weapon == null || f.InHand) wrong.Add($"{id}: the weapon thrown down not back in its sling after the end ({(f.Weapon == null ? "none" : "in hand")})");
                // destroyed 0.8 s after the end (the old path: the end took the weapon up on the destroyed body 1.5 s on)
                Object.Destroy(v.Body.gameObject);
                yield return Wait(2.5f);
                // a fall, the get-up under way, the body destroyed: the get-up goes with it
                v = Person(id, Vector3.zero, "w_carbine556");
                yield return Wait(1.2f);
                v.OnFall(v.Body.position + Vector3.forward * 3f);
                yield return Wait(2.5f);
                v.OnRise();
                yield return Wait(0.5f);
                if (!v.Rising) wrong.Add($"{id}: not getting up 0.5 s after the rise was asked");
                Object.Destroy(v.Body.gameObject);
                yield return Wait(1.5f);
            }
            // a man's end with his fists up: the captured relax, then the layers let go; destroyed during it
            {
                var v = Person(Man, Vector3.zero, null);
                yield return Wait(1.2f);
                v.OnEnd();
                yield return null;
                Object.Destroy(v.Body.gameObject);
                yield return Wait(3.5f);
            }
            // a new fight's view takes the body while the last one's hand-back is under way (the man's relax): the new stance
            // is not let go when the old hand-back would have finished
            {
                var v = Person(Man, Vector3.zero, null);
                yield return Wait(1.2f);
                v.OnEnd();
                yield return null;
                var next = CombatViews.ForBody(Unit(Man, "w_carbine556"), v.Body, _host, _fx, _assets.Combat, female: false, theirs: false);
                Assert.That(next, Is.Not.Null, "a second view on the same body");
                Assert.That(next.Fighter, Is.SameAs(v.Fighter), "the same fighter");
                var f = next.Fighter;
                yield return Wait(1.0f);
                var low = 1f;
                for (var t = 0f; t < 3.5f; t += Time.deltaTime) { low = Mathf.Min(low, f.FullWeight); yield return null; }
                if (low < 0.99f || f.Current != CombatMotion.Idle(Arms.Rifle)) wrong.Add($"{Man}: the new fight's stance let go by the last fight's end (weight down to {low:0.00}, holds {f.Current})");
                next.OnEnd();
                yield return Wait(0.6f);
                Object.Destroy(v.Body.gameObject);
                yield return null;
            }
            yield return null;
            if (Loose() > loose) wrong.Add($"{Loose() - loose} weapon(s) left lying loose after their bodies were destroyed");
            // (any exception thrown into a destroyed body fails the test by itself: the runner fails on an unexpected error)
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>COMBAT.md A1: the weapon stays in the hand (its main grip within 1 cm of the palm's centre) in every frame,
        /// and the off hand on the weapon's grip_off (a pistol's support beside its grip) within 2 cm through the aim, the shot
        /// and the burst, and through the carry over a walk.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator WeaponsStayInHandAndTheOffHandOnItsGrip()
        {
            yield return Arena();
            var target = new Vector3(0f, 0f, 9f);
            var wrong = new List<string>();
            foreach (var item in new[] { "w_carbine556", "w_bolt308", "w_sawnoff", "w_pistol9", "w_revolver38" })
                foreach (var id in new[] { Man, Woman })
                {
                    var v = Person(id, Vector3.zero, item);
                    var f = v.Fighter;
                    yield return Wait(1f);
                    var main = new List<float>(); var off = new List<float>();
                    var done = false;
                    IEnumerator Act()
                    {
                        // (the aim held as the game holds it between shots: a held shot)
                        v.Unit.Watch = new Watch();
                        v.OnHold(Watch.Overwatch);
                        yield return v.OnAim(target);
                        yield return Wait(1.5f);
                        yield return v.OnFire(target + Vector3.up * 1.1f, true, 0, 1);
                        for (var i = 0; i < 3; i++) yield return v.OnFire(target + Vector3.up * 1.1f, true, i, 3);
                        yield return Wait(0.3f);
                        v.Unit.Watch = null;
                        done = true;
                    }
                    _host.StartCoroutine(Act());
                    while (!done)
                    {
                        if (f.InHand && f.MainError >= 0f) main.Add(f.MainError);
                        if (f.OffError >= 0f) off.Add(f.OffError);
                        yield return null;
                    }
                    var who = $"{id} with {item}";
                    if (main.Count < 30) wrong.Add($"{who}: the weapon in hand {main.Count} frames");
                    else if (main.Max() > 0.01f) wrong.Add($"{who}: the grip {main.Max() * 100f:0.0} cm from the palm (≤ 1)");
                    if (off.Count < 30) wrong.Add($"{who}: the off hand held {off.Count} frames of the aim and fire");
                    else if (off.Max() > 0.02f) wrong.Add($"{who}: the off hand {off.Max() * 100f:0.0} cm from its grip (p100; ≤ 2), p50 {off.OrderBy(x => x).ElementAt(off.Count / 2) * 100f:0.0}");
                    // the carry over a walk (long guns: two hands on it)
                    if (f.Arms == Arms.Rifle)
                    {
                        var carry = new List<float>();
                        f.Locomote(true, false);
                        var a = f.Animator;
                        for (var t = 0f; t < 3f; t += Time.deltaTime)
                        {
                            v.Body.position += v.Body.forward * Walker.WalkSpeed * Time.deltaTime;
                            Pace.Set(a, Walker.WalkSpeed, false, 0.12f, Time.deltaTime);
                            if (t > 0.6f && f.OffError >= 0f) carry.Add(f.OffError);
                            yield return null;
                        }
                        f.Locomote(false, false);
                        a.SetFloat("Speed", 0f);
                        if (carry.Count < 30) wrong.Add($"{who}: the off hand held {carry.Count} frames of the carried walk");
                        else if (carry.Max() > 0.02f) wrong.Add($"{who}: walking, the off hand {carry.Max() * 100f:0.0} cm from its grip (≤ 2)");
                    }
                    v.OnEnd();
                    yield return Wait(0.2f);
                    Object.Destroy(v.Body.gameObject);
                    yield return null;
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>The ready holds made for each body (HandsIk.Hold, Core CombatMotion.ReadyHold): in a long gun's ready stance,
        /// crouched behind cover with it, carrying it over a walk, and in a two-handed club's ready, the off hand on grip_off
        /// within 2 cm every frame and both elbows bent as a held weapon bends them (the authored stopgap's arms stood straight,
        /// 0-21°, and its off hand 26-46 cm from the grip, 2026-11-17).</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheReadyHoldsHaveBothHandsOnTheWeapon()
        {
            yield return Arena();
            var wrong = new List<string>();
            static float Bend(Animator a, bool left)
            {
                var u = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var l = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var h = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                return Vector3.Angle(l.position - u.position, h.position - l.position);
            }
            foreach (var item in new[] { "w_carbine556", "w_bolt308", "w_sledge" })
                foreach (var id in new[] { Man, Woman })
                {
                    var v = Person(id, Vector3.zero, item);
                    var f = v.Fighter;
                    var a = f.Animator;
                    var who = $"{id} with {item}";
                    IEnumerator Watch(string what, float seconds, System.Func<bool> on)
                    {
                        var off = new List<float>(); var bendR = new List<float>(); var bendL = new List<float>();
                        for (var t = 0f; t < seconds; t += Time.deltaTime)
                        {
                            if (t > 0.6f && on())
                            {
                                if (f.OffError >= 0f) off.Add(f.OffError);
                                bendR.Add(Bend(a, false)); bendL.Add(Bend(a, true));
                            }
                            yield return null;
                        }
                        if (off.Count < 20) { wrong.Add($"{who}, {what}: the off hand held {off.Count} frames"); yield break; }
                        if (off.Max() > 0.02f) wrong.Add($"{who}, {what}: the off hand {off.Max() * 100f:0.0} cm from its grip (≤ 2)");
                        if (bendR.Min() < 60f) wrong.Add($"{who}, {what}: the main elbow bent {bendR.Min():0}° (a held weapon bends it)");
                        if (bendL.Min() < 15f) wrong.Add($"{who}, {what}: the off elbow bent {bendL.Min():0}° (straight)");
                    }
                    yield return Wait(0.5f);
                    var idle = CombatMotion.Idle(f.Arms);
                    yield return Watch("the ready stance", 2f, () => f.Current == idle);
                    if (f.Arms == Arms.Rifle)
                    {
                        v.OnStance("crouch");
                        // (down into cover too: the way down holds the gun as the crouch does)
                        yield return Watch("down into cover and crouched behind it", 4f, () => f.Current == "cover_down" || f.Current == CombatMotion.Cover(f.Arms));
                        v.OnStance("stand");
                        yield return Wait(1.5f);
                    }
                    if (CombatMotion.Carry(f.Arms) != null)
                    {
                        f.Locomote(true, false);
                        var t0 = Time.time;
                        IEnumerator Walk() { while (Time.time - t0 < 3f) { v.Body.position += v.Body.forward * Walker.WalkSpeed * Time.deltaTime; Pace.Set(a, Walker.WalkSpeed, false, 0.12f, Time.deltaTime); yield return null; } }
                        _host.StartCoroutine(Walk());
                        yield return Watch("carried over a walk", 3f, () => f.Carrying == CombatMotion.Carry(f.Arms));
                        f.Locomote(false, false);
                        a.SetFloat("Speed", 0f);
                    }
                    v.OnEnd();
                    yield return Wait(0.2f);
                    Object.Destroy(v.Body.gameObject);
                    yield return null;
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        // TEMP r53 (T52a feet trace): one frame of the fight's feet
        private sealed class T53Frame { public float Knee; public bool Aim; public float Sole; public string Line; public AnimationClip Clip; public float T55T; }
        private static T53Frame T53Rec(SecondFace.Game.Fighting.Fighter f, Animator a, Transform body, bool aim)
        {
            var full = a.GetLayerIndex(CombatMotion.FullLayer);
            var info = a.GetCurrentAnimatorStateInfo(full); var inT = a.IsInTransition(full);
            var ci = a.GetCurrentAnimatorClipInfo(full); var clip = ci.Length > 0 ? ci.OrderByDescending(x => x.weight).First().clip : null;
            float K(bool left)
            {
                var u = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var l = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var ft = a.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                return Vector3.Angle(l.position - u.position, ft.position - l.position);
            }
            var kl = K(true); var kr = K(false);
            var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var rf = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
            var hips = a.GetBoneTransform(HumanBodyBones.Hips).position.y;
            (float Y, Vector3 N) Ray(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(body) ? (h.point.y, h.normal) : (float.NaN, Vector3.zero);
            var gl = Ray(lf); var gr = Ray(rf); var gb = Ray(body.position);
            var flat = new Vector2(rf.x - lf.x, rf.z - lf.z).magnitude;
            var slope = flat > 1e-3f ? Mathf.Atan2(gr.Y - gl.Y, flat) * Mathf.Rad2Deg : 0f;
            var nav = UnityEngine.AI.NavMesh.SamplePosition(body.position, out var nh, 1f, UnityEngine.AI.NavMesh.AllAreas) ? nh.position.y : float.NaN;
            var ag = body.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>();
            var line = $"f{Time.frameCount} {f.Current} clip {(clip != null ? clip.name : "none")} t {info.normalizedTime:0.000}{(inT ? " IN TRANSITION" : "")} full {f.FullWeight:0.00} knee L {kl:0.0} R {kr:0.0} soles {f.SoleOver.x * 100f:0.00}/{f.SoleOver.y * 100f:0.00} cm; "
                + $"body y {body.position.y:0.0000} (LateUpdate entry {f.T53LateY:0.0000}) hips {hips:0.0000} over the lower ground {hips - Mathf.Min(gl.Y, gr.Y):0.0000}; ground L {gl.Y:0.0000} n {gl.N:F3} R {gr.Y:0.0000} n {gr.N:F3} slope {slope:0.00} deg; under the body {gb.Y:0.0000} navmesh {nav:0.0000}; "
                + $"agent {(ag == null ? "none" : $"{(ag.enabled ? "on" : "off")} upd {ag.updatePosition} base {ag.baseOffset:0.000} next y {ag.nextPosition.y:0.0000}")}; root motion {a.applyRootMotion} dPos {a.deltaPosition.x * 1000f:0.00},{a.deltaPosition.y * 1000f:0.00},{a.deltaPosition.z * 1000f:0.00} mm dRot {a.deltaRotation.eulerAngles:F3}; Feet: {f.T53Feet}" + $"; T55 layers:{T55Layers(a)} | stages: {f.T55Stages}";   // TEMP r55 (G2 iii)
            return new T53Frame { Knee = Mathf.Min(kl, kr), Aim = aim, Sole = Mathf.Min(f.SoleOver.x, f.SoleOver.y), Line = line, Clip = clip, T55T = info.normalizedTime };
        }
        // TEMP r53: the clip's root as imported (baked into the pose or extracted)
        private static string T53Import(AnimationClip clip)
        {
            if (clip == null) return "no clip";
            var path = AssetDatabase.GetAssetPath(clip);
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) return $"{path}: not a model";
            var c = (mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations).FirstOrDefault(x => x.name == clip.name);
            if (c == null) return $"{Path.GetFileName(path)}: no clip {clip.name} in its import";
            return $"{Path.GetFileName(path)}: XZ {(c.lockRootPositionXZ ? "BAKED into the pose" : "EXTRACTED")} (original {c.keepOriginalPositionXZ}), Y {(c.lockRootHeightY ? "baked" : "extracted")} (original {c.keepOriginalPositionY}, feet {c.heightFromFeet}), "
                + $"rotation {(c.lockRootRotation ? "baked" : "extracted")} (original {c.keepOriginalOrientation}); humanMotion {clip.humanMotion} rootCurves {clip.hasRootCurves} motionCurves {clip.hasMotionCurves}";
        }

        // TEMP r55 (G2 iii): every layer of the animator now (state, time, clips by their files, a transition's other end)
        private static Dictionary<int, string> _t55Names;
        private static string T55Name(int h)
        {
            if (_t55Names == null)
            {
                _t55Names = new Dictionary<int, string>();
                foreach (var s in CombatMotion.States) { _t55Names[Animator.StringToHash(s.AnimName(false))] = s.Name; _t55Names[Animator.StringToHash(s.AnimName(true))] = s.Name + "(f)"; }
                _t55Names[Animator.StringToHash("Locomotion")] = "Locomotion"; _t55Names[Animator.StringToHash(CombatMotion.StanceBase)] = CombatMotion.StanceBase;
            }
            return _t55Names.TryGetValue(h, out var n) ? n : $"#{h}";
        }
        private static string T55Clips(AnimatorClipInfo[] cs) => string.Join(", ", cs.Select(c => $"{(c.clip != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(c.clip)) : "null")} {c.weight:0.00}"));
        private static string T55Layers(Animator a)
        {
            var s = "";
            for (var i = 0; i < a.layerCount; i++)
            {
                var cur = a.GetCurrentAnimatorStateInfo(i);
                s += $" [{i} {a.GetLayerName(i)} w {a.GetLayerWeight(i):0.00}: {T55Name(cur.shortNameHash)} t {cur.normalizedTime:0.000} ({T55Clips(a.GetCurrentAnimatorClipInfo(i))})";
                if (a.IsInTransition(i)) { var nx = a.GetNextAnimatorStateInfo(i); s += $" -> {T55Name(nx.shortNameHash)} t {nx.normalizedTime:0.000} at {a.GetAnimatorTransitionInfo(i).normalizedTime:0.00} ({T55Clips(a.GetNextAnimatorClipInfo(i))})"; }
                s += "]";
            }
            return s;
        }
        // TEMP r55 (G2 i, ii): the worst aim frame's clip at its time, alone: (ii) on this body's own avatar (its catalogue model, nothing added:
        // no controller, no layer, no runtime system) through the humanoid retarget, Foot IK off and on; (i) on the take's own model
        private void T55Alone(string who, string id, T53Frame fr)
        {
            var clip = fr.Clip;
            if (clip == null) { Debug.Log($"TRACE55K: {who}: no clip"); return; }
            var tn = Mathf.Clamp01(fr.T55T); var t = tn * clip.length;
            var path = AssetDatabase.GetAssetPath(clip); var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            string Knees(Animator an)
            {
                float K(bool left)
                {
                    var u = an.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                    var l = an.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                    var ft = an.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                    return u == null || l == null || ft == null ? float.NaN : Vector3.Angle(l.position - u.position, ft.position - l.position);
                }
                return $"knee L {K(true):0.0} R {K(false):0.0}";
            }
            string Eval(GameObject model, string what)
            {
                if (model == null) return $"{what}: no model";
                var an = model.GetComponentInChildren<Animator>();
                var comps = string.Join(",", model.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct());
                if (an == null || an.avatar == null) return $"{what}: no animator or avatar (components {comps})";
                an.runtimeAnimatorController = null; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var r = $"{what} (avatar {an.avatar.name}, human {an.avatar.isHuman}; components {comps}):";
                foreach (var ik in new[] { false, true })
                {
                    var g = UnityEngine.Playables.PlayableGraph.Create("T55 alone");
                    try
                    {
                        g.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                        var o = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", an);
                        var c = UnityEngine.Animations.AnimationClipPlayable.Create(g, clip);
                        c.SetApplyFootIK(ik); c.SetApplyPlayableIK(false);
                        UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, c);
                        g.Play(); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)t); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)t);
                        g.Evaluate(0f);
                        r += $" Foot IK {(ik ? "on" : "off")}: {Knees(an)};";
                    }
                    finally { g.Destroy(); }
                }
                return r;
            }
            var hold = new GameObject("T55 hold"); hold.SetActive(false); hold.transform.position = new Vector3(60f, 0f, 60f);
            try
            {
                var body = Object.Instantiate(_cat.Get(id), hold.transform, false);
                var src = path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
                var actor = src != null ? Object.Instantiate(src, hold.transform, false) : null;
                if (actor != null) actor.transform.localPosition = new Vector3(3f, 0f, 0f);
                hold.SetActive(true);
                Debug.Log($"TRACE55K: {who}: the clip {Path.GetFileName(path)} ({clip.name}, {clip.length:0.000} s) at t {tn:0.000} ({t:0.000} s); the game's frame: {fr.Line.Split(';')[0]} | "
                    + $"(ii) {Eval(body, "this body's avatar, the clip alone")} | (i) {Eval(actor, "the take's own model")} (avatar setup {(mi != null ? mi.avatarSetup.ToString() : "?")}, source avatar {(mi != null && mi.sourceAvatar != null ? mi.sourceAvatar.name : "none")})");
            }
            catch (System.Exception e) { Debug.Log($"TRACE55K: {who}: failed: {e.GetType().Name} {e.Message}"); }
            finally { Object.Destroy(hold); }
        }

        // TEMP r59 (N2): the swivel's source. Each pivot and creep frame of a planted foot the fight recorded (Fighter.T59N) in the gates'
        // terms (the full layer at 0.99 and up, no crossfade) against the source take at the same time on its own model (Foot IK off; the
        // take's root motion over the frame's time: its own world, and its root's frame), with the import's bake flags. TRACE59N: the top 20
        // of each kind; TRACE59F: each clip's flags; TRACE59S: the sums.
        // TEMP r60 (O5): the feet test's own fast planted frames (the measure as it stands, F4's) against the source take: the full layer's
        // clip and its time at the frame before and at the frame (as the test reads the pose: the frame before's), the take played over
        // that span on its own model (Foot IK off), its ankle and ball over the test's own frame time (TRACE60F); each body's counts (TRACE60G)
        private sealed class T60Rec { public string Who, Side; public int F; public float V, Dt; public (AnimationClip Clip, float T, bool Fade) Was, Now; }
        private static readonly List<T60Rec> T60Fast = new();
        private static (AnimationClip Clip, float T, bool Fade) T60Clip(Animator a)
        {
            var full = a != null ? a.GetLayerIndex(CombatMotion.FullLayer) : -1;
            if (full < 0) return (null, float.NaN, false);
            AnimationClip c = null; var w = 0f;
            foreach (var ci in a.GetCurrentAnimatorClipInfo(full)) if (ci.weight > w) { w = ci.weight; c = ci.clip; }
            var st = a.GetCurrentAnimatorStateInfo(full);
            var tn = st.loop ? st.normalizedTime - Mathf.Floor(st.normalizedTime) : Mathf.Clamp01(st.normalizedTime);
            return (c, c != null ? tn * c.length : float.NaN, a.IsInTransition(full));
        }
        private static void T60Split()
        {
            var hold = new GameObject("T60 hold"); hold.transform.position = new Vector3(-80f, 0f, -80f);
            var models = new Dictionary<string, Animator>();
            try
            {
                Animator ModelOf(AnimationClip c)
                {
                    var path = AssetDatabase.GetAssetPath(c);
                    if (models.TryGetValue(path, out var have)) return have;
                    Animator an = null;
                    var src = path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
                    if (src != null) { var go = Object.Instantiate(src, hold.transform, false); an = go.GetComponentInChildren<Animator>(); }
                    if (an != null && an.avatar != null && an.avatar.isHuman) { an.runtimeAnimatorController = null; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; } else an = null;
                    return models[path] = an;
                }
                foreach (var x in T60Fast)
                {
                    string take;
                    if (x.Was.Clip == null || x.Now.Clip == null) take = "no clip";
                    else if (x.Was.Clip != x.Now.Clip) take = $"clip changed from {x.Was.Clip.name}";
                    else if (x.Now.T < x.Was.T) take = "time back (a wrap)";
                    else
                    {
                        var an = ModelOf(x.Now.Clip); var left = x.Side == "L";
                        var foot = an != null ? an.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot) : null;
                        var toe = an != null ? an.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes) : null;
                        if (foot == null) take = "no model";
                        else
                        {
                            var tr = an.transform; tr.SetPositionAndRotation(hold.transform.position, Quaternion.identity); an.applyRootMotion = true;
                            var g = UnityEngine.Playables.PlayableGraph.Create("T60 take");
                            try
                            {
                                g.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                                var o = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", an);
                                var c = UnityEngine.Animations.AnimationClipPlayable.Create(g, x.Now.Clip);
                                c.SetApplyFootIK(false); c.SetApplyPlayableIK(false);
                                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, c);
                                g.Play(); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)x.Was.T); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)x.Was.T);
                                g.Evaluate(0f);
                                Vector3 Ball() => toe != null ? toe.position : foot.position + foot.rotation * Vector3.forward * 0.14f;
                                var a0 = foot.position; var b0 = Ball(); var p0 = tr.position; var q0 = tr.rotation; var la0 = tr.InverseTransformPoint(a0); var lb0 = tr.InverseTransformPoint(b0);
                                g.Evaluate(Mathf.Max(1e-4f, x.Now.T - x.Was.T));
                                var moved = (tr.position - p0).sqrMagnitude > 1e-12f || Quaternion.Angle(tr.rotation, q0) > 1e-4f;
                                if (!moved) tr.SetPositionAndRotation(p0 + an.deltaPosition, an.deltaRotation * q0);
                                var a1 = foot.position; var b1 = Ball(); var la1 = tr.InverseTransformPoint(a1); var lb1 = tr.InverseTransformPoint(b1);
                                static float Yaw(Vector3 a, Vector3 b) => Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                                static float Fl(Vector3 v) => new Vector2(v.x, v.z).magnitude;
                                var dt = Mathf.Max(1e-4f, x.Dt);
                                take = $"take world ankle {Fl(a1 - a0) / dt * 100f:0.0} ball {Fl(b1 - b0) / dt * 100f:0.0} cm/s yaw {Mathf.DeltaAngle(Yaw(a0, b0), Yaw(a1, b1)) / dt:0.0} deg/s; "
                                    + $"root frame ankle {Fl(la1 - la0) / dt * 100f:0.0} ball {Fl(lb1 - lb0) / dt * 100f:0.0} cm/s; root {Fl(tr.position - p0) / dt * 100f:0.0} cm/s";
                            }
                            finally { g.Destroy(); }
                        }
                    }
                    Debug.Log($"TRACE60F: {x.Who} f{x.F} {x.Side}: game ankle {x.V * 100f:0.0} cm/s dt {x.Dt * 1000f:0.0} ms; {(x.Now.Clip != null ? x.Now.Clip.name : "none")} {x.Was.T:0.000} -> {x.Now.T:0.000} s{(x.Was.Fade || x.Now.Fade ? " FADE" : "")} | {take}");
                }
            }
            catch (System.Exception ex) { Debug.Log($"TRACE60F: failed: {ex.GetType().Name} {ex.Message}"); }
            finally { Object.Destroy(hold); }
        }

        private static void T59Source()
        {
            var all = Fighter.T59N.Where(x => x.Clip != null && !float.IsNaN(x.T) && x.W >= 0.99f && !x.Fade).ToList();
            Debug.Log($"TRACE59S: {Fighter.T59N.Count} frames recorded, {all.Count} in the gates' terms (w >= 0.99, no crossfade)");
            var hold = new GameObject("T59 hold"); hold.transform.position = new Vector3(-80f, 0f, -80f);
            var models = new Dictionary<string, Animator>(); var flags = new Dictionary<AnimationClip, string>(); var takes = new Dictionary<(AnimationClip, int, bool), float[]>();
            try
            {
                Animator ModelOf(AnimationClip c)
                {
                    var path = AssetDatabase.GetAssetPath(c);
                    if (!flags.ContainsKey(c))
                    {
                        var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                        var cas = mi == null ? new ModelImporterClipAnimation[0] : mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations;
                        var ca = cas.FirstOrDefault(k => k.name == c.name) ?? (cas.Length == 1 ? cas[0] : null);
                        flags[c] = $"{System.IO.Path.GetFileName(path)} {c.name} ({c.length:0.000} s): " + (ca == null ? $"no import clip ({cas.Length})" : $"bake rotation {ca.lockRootRotation} Y {ca.lockRootHeightY} XZ {ca.lockRootPositionXZ}; "
                            + $"keep original orientation {ca.keepOriginalOrientation} Y {ca.keepOriginalPositionY} XZ {ca.keepOriginalPositionXZ}; from feet {ca.heightFromFeet}; loop {ca.loopTime}; offsets rot {ca.rotationOffset:0.0} y {ca.heightOffset:0.000}")
                            + $"; motion curves {c.hasMotionCurves} root curves {c.hasRootCurves} generic root {c.hasGenericRootTransform}; avatar setup {(mi != null ? mi.avatarSetup.ToString() : "?")}";
                        Debug.Log("TRACE59F: " + flags[c]);
                    }
                    if (models.TryGetValue(path, out var have)) return have;
                    Animator an = null;
                    var src = path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
                    if (src != null) { var go = Object.Instantiate(src, hold.transform, false); an = go.GetComponentInChildren<Animator>(); }
                    if (an != null && an.avatar != null && an.avatar.isHuman) { an.runtimeAnimatorController = null; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; } else an = null;
                    models[path] = an;
                    return an;
                }
                float[] Take(Fighter.T59Frame x)
                {
                    var left = x.Side == "L"; var key = (x.Clip, Mathf.RoundToInt(x.T * 1000f), left);
                    if (takes.TryGetValue(key, out var have)) return have;
                    float[] r = null;
                    var an = ModelOf(x.Clip);
                    var foot = an != null ? an.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot) : null;
                    var toe = an != null ? an.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes) : null;
                    if (foot != null)
                    {
                        var tr = an.transform; tr.SetPositionAndRotation(hold.transform.position, Quaternion.identity); an.applyRootMotion = true;
                        var g = UnityEngine.Playables.PlayableGraph.Create("T59 take");
                        try
                        {
                            g.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                            var o = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", an);
                            var c = UnityEngine.Animations.AnimationClipPlayable.Create(g, x.Clip);
                            c.SetApplyFootIK(false); c.SetApplyPlayableIK(false);
                            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, c);
                            g.Play(); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)x.T); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)x.T);
                            g.Evaluate(0f);
                            Vector3 Ball() => toe != null ? toe.position : foot.position + foot.rotation * Vector3.forward * 0.14f;
                            var a0 = foot.position; var b0 = Ball(); var p0 = tr.position; var q0 = tr.rotation; var la0 = tr.InverseTransformPoint(a0); var lb0 = tr.InverseTransformPoint(b0);
                            var dt = Mathf.Max(1e-3f, x.Dt);
                            g.Evaluate(dt);
                            var moved = (tr.position - p0).sqrMagnitude > 1e-12f || Quaternion.Angle(tr.rotation, q0) > 1e-4f;
                            var dP = an.deltaPosition; var dQ = an.deltaRotation;
                            if (!moved) tr.SetPositionAndRotation(p0 + dP, dQ * q0);
                            var a1 = foot.position; var b1 = Ball(); var la1 = tr.InverseTransformPoint(a1); var lb1 = tr.InverseTransformPoint(b1);
                            static float Yaw(Vector3 a, Vector3 b) => Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                            static float Fl(Vector3 v) => new Vector2(v.x, v.z).magnitude;
                            r = new[] { Fl(a1 - a0) / dt, Fl(b1 - b0) / dt, Mathf.DeltaAngle(Yaw(a0, b0), Yaw(a1, b1)) / dt,
                                Fl(la1 - la0) / dt, Fl(lb1 - lb0) / dt, Mathf.DeltaAngle(Yaw(la0, lb0), Yaw(la1, lb1)) / dt,
                                Fl(tr.position - p0) / dt, Mathf.DeltaAngle(q0.eulerAngles.y, tr.rotation.eulerAngles.y) / dt, moved ? 1f : 0f };
                        }
                        finally { g.Destroy(); }
                    }
                    takes[key] = r;
                    return r;
                }
                string Line(Fighter.T59Frame x, float[] k) => $"{x.Who} f{x.F} {x.Side}{(x.Loaded ? " loaded" : "")} {x.Kind}: {x.State} {x.Clip.name} t {x.T:0.000} s ({x.Tn:0.000}), the record {(x.Down == null ? "none" : x.Down.Value ? "down" : "lifted")} | "
                    + $"game (body frame, after the solve): ankle {x.Ank * 100f:0.0} cm/s yaw {x.Yaw:0.0} deg/s, pin {x.Pin * 100f:0.0} cm/s, the Animator's ankle {x.AnimFoot * 100f:0.0} cm/s, the actor's turn's {x.ActorTurn * 100f:0.0} cm/s (hips {x.RateH:0.0} thigh {x.RateThigh:0.0} deg/s), the body {x.Body * 100f:0.0} cm/s | "
                    + (k == null ? "the take: no model" : $"the take in its world: ankle {k[0] * 100f:0.0} ball {k[1] * 100f:0.0} cm/s yaw {k[2]:0.0} deg/s; in its root's frame: ankle {k[3] * 100f:0.0} ball {k[4] * 100f:0.0} cm/s yaw {k[5]:0.0} deg/s; its root: {k[6] * 100f:0.0} cm/s, yaw {k[7]:0.0} deg/s ({(k[8] > 0.5f ? "moved by the Animator" : "by its deltas")})");
                foreach (var kind in new[] { "pivot", "creep" })
                {
                    var of = all.Where(x => x.Kind == kind).ToList();
                    foreach (var x in of.OrderByDescending(x => kind == "pivot" ? x.Pin : x.AnimFoot).Take(20)) Debug.Log("TRACE59N: " + Line(x, Take(x)));
                    int still = 0, own = 0, other = 0, none = 0, ownDown = 0; var w = new List<float>[8]; for (var j = 0; j < 8; j++) w[j] = new List<float>();
                    var byClip = new Dictionary<string, (int N, int Still, int Own)>();
                    foreach (var x in of)
                    {
                        var k = Take(x);
                        if (k == null) { none++; continue; }
                        var stillW = k[0] < 0.03f && k[1] < 0.03f && Mathf.Abs(k[2]) < 15f; var movesR = k[3] > 0.05f || k[4] > 0.05f || Mathf.Abs(k[5]) > 20f; var movesW = k[0] >= 0.05f || k[1] >= 0.05f || Mathf.Abs(k[2]) >= 20f;
                        if (stillW && movesR) still++; else if (movesW) { own++; if (x.Down == true) ownDown++; } else other++;
                        for (var j = 0; j < 8; j++) w[j].Add(Mathf.Abs(k[j]));
                        byClip.TryGetValue(x.Clip.name + " " + x.State, out var bc); byClip[x.Clip.name + " " + x.State] = (bc.N + 1, bc.Still + (stillW && movesR ? 1 : 0), bc.Own + (movesW ? 1 : 0));
                    }
                    static float Med(List<float> l) { if (l.Count == 0) return float.NaN; l.Sort(); return l[l.Count / 2]; }
                    float GM(System.Func<Fighter.T59Frame, float> s) { var l = of.Select(s).Where(v => !float.IsNaN(v)).Select(Mathf.Abs).ToList(); return Med(l); }
                    Debug.Log($"TRACE59S: {kind}: {of.Count} frames; the take still in its world and moving in its root's frame (its root's motion, which the fight's body drops) {still}; the take's foot moving in its own world {own} ({ownDown} of them the record calls down); other {other}; no model {none} | "
                        + $"medians: the take's world ankle {Med(w[0]) * 100f:0.0} ball {Med(w[1]) * 100f:0.0} cm/s |yaw| {Med(w[2]):0.0}; root frame ankle {Med(w[3]) * 100f:0.0} ball {Med(w[4]) * 100f:0.0} cm/s |yaw| {Med(w[5]):0.0}; root {Med(w[6]) * 100f:0.0} cm/s |yaw| {Med(w[7]):0.0} deg/s; "
                        + $"game: the Animator's ankle {GM(x => x.AnimFoot) * 100f:0.0} cm/s, |yaw| after the solve {GM(x => x.Yaw):0.0}, the actor's turn hips {GM(x => x.RateH):0.0} thigh {GM(x => x.RateThigh):0.0} deg/s | by clip: "
                        + string.Join("; ", byClip.OrderByDescending(kv => kv.Value.N).Take(8).Select(kv => $"{kv.Key} {kv.Value.N} (root {kv.Value.Still}, own {kv.Value.Own})")));
                }
            }
            catch (System.Exception ex) { Debug.Log($"TRACE59S: failed: {ex.GetType().Name} {ex.Message}"); }
            finally { Object.Destroy(hold); }
        }

        /// <summary>(H2) One judged aim frame: the straighter knee now (after the fighter's passes), the Animator's own straighter knee at the
        /// same frame (<see cref="Fighter.AnimatorKnees"/>, NaN if not read then) and both its knees, the full layer's clip and its time, and
        /// whether the full layer plays that one clip alone (no layer over it weighs anything), as the synthetic check needs.</summary>
        private sealed class AimKnee { public float Now, Own; public Vector2 Seam; public AnimationClip Clip; public float T; public bool Alone; }

        /// <summary>(H2) The aim's knees at the frame the test sees: the pose of the frame before (the test runs after Update), so the seam's
        /// read of that frame.</summary>
        private static AimKnee AimKneeNow(Fighter f, Animator a, float now)
        {
            var k = new AimKnee { Now = now, Own = float.NaN, Seam = new Vector2(float.NaN, float.NaN), T = float.NaN };
            if (f.AnimatorKneesFrame == Time.frameCount - 1) { k.Seam = f.AnimatorKnees; k.Own = Mathf.Min(k.Seam.x, k.Seam.y); }
            var full = a.GetLayerIndex(CombatMotion.FullLayer);
            var clips = a.GetCurrentAnimatorClipInfo(full).Where(c => c.weight > 0.01f).ToArray();
            var over = 0f; for (var i = full + 1; i < a.layerCount; i++) over = Mathf.Max(over, a.GetLayerWeight(i));
            if (clips.Length == 1 && clips[0].clip != null)
            {
                var info = a.GetCurrentAnimatorStateInfo(full);
                k.Clip = clips[0].clip;
                k.T = (info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime)) * k.Clip.length;
                k.Alone = over < 0.001f;
            }
            return k;
        }

        /// <summary>(H2, ruled 2026-12-04) The long gun's aim: the straighter knee after the fighter's passes within 6° of the Animator's own at
        /// the same frame; the seam read on every judged frame; and, the synthetic check, the seam's knees at the worst frame the full layer
        /// plays alone the same, within 0.5°, as the clip played alone at its time on a fresh body of the same person through its humanoid
        /// retarget, Foot IK off as the fight's states play (CombatAnimatorBuild).</summary>
        private void JudgeAimKnees(string who, string id, List<AimKnee> knees, List<string> wrong)
        {
            var unread = knees.Count(k => float.IsNaN(k.Own));
            if (unread > 0) { wrong.Add($"{who}: the Animator's own knee not read on {unread} of {knees.Count} aim frames"); return; }
            var worst = knees.OrderByDescending(k => k.Now - k.Own).First();
            Debug.Log($"CombatMotionPlayTests H2: {who}: {knees.Count} aim frames; the straighter knee at most {worst.Now - worst.Own:0.0}° past the Animator's own ({worst.Now:0.0}° against {worst.Own:0.0}°; its knees L {worst.Seam.x:0.0} R {worst.Seam.y:0.0})");
            if (worst.Now - worst.Own > 6f) wrong.Add($"{who}: the aim's straighter knee bent {worst.Now:0.0}° against the Animator's own {worst.Own:0.0}° at the same frame (within 6)");
            var check = knees.Where(k => k.Alone).OrderByDescending(k => k.Now - k.Own).FirstOrDefault();
            if (check == null) { wrong.Add($"{who}: no aim frame with the full layer's one clip alone to check the seam against"); return; }
            var alone = AloneKnees(id, check.Clip, check.T);
            Debug.Log($"CombatMotionPlayTests H2: {who}: the seam's knees L {check.Seam.x:0.00} R {check.Seam.y:0.00} against {check.Clip.name} alone at {check.T:0.000} s: L {alone.x:0.00} R {alone.y:0.00}");
            if (!(Mathf.Abs(alone.x - check.Seam.x) <= 0.5f && Mathf.Abs(alone.y - check.Seam.y) <= 0.5f))
                wrong.Add($"{who}: the seam's knees L {check.Seam.x:0.0} R {check.Seam.y:0.0} are not the Animator's own: {check.Clip.name} alone at {check.T:0.000} s on this body reads L {alone.x:0.0} R {alone.y:0.0} (within 0.5)");
        }

        /// <summary>(H2's synthetic check) The knees' bend (left, right) of a clip alone at <paramref name="t"/> s on a fresh catalogue body of
        /// <paramref name="id"/> through its humanoid retarget, Foot IK off: no controller, no layer, no runtime system.</summary>
        private Vector2 AloneKnees(string id, AnimationClip clip, float t)
        {
            var hold = new GameObject("H2 alone"); hold.SetActive(false); hold.transform.position = new Vector3(60f, 0f, 60f);
            try
            {
                var body = Object.Instantiate(_cat.Get(id), hold.transform, false);
                hold.SetActive(true);
                var an = body.GetComponentInChildren<Animator>();
                if (an == null || an.avatar == null || clip == null) return new Vector2(float.NaN, float.NaN);
                an.runtimeAnimatorController = null; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var g = UnityEngine.Playables.PlayableGraph.Create("H2 alone");
                try
                {
                    g.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                    var o = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", an);
                    var c = UnityEngine.Animations.AnimationClipPlayable.Create(g, clip);
                    c.SetApplyFootIK(false); c.SetApplyPlayableIK(false);
                    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, c);
                    g.Play(); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)t); UnityEngine.Playables.PlayableExtensions.SetTime(c, (double)t);
                    g.Evaluate(0f);
                    float K(bool left)
                    {
                        var u = an.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                        var l = an.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                        var ft = an.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                        return u == null || l == null || ft == null ? float.NaN : Vector3.Angle(l.position - u.position, ft.position - l.position);
                    }
                    return new Vector2(K(true), K(false));
                }
                finally { g.Destroy(); }
            }
            finally { Object.Destroy(hold); }
        }

        /// <summary>The fight's feet (Fighter.Feet; docs/PEOPLE_MOTION.md F1, F4, K1): in the stances that stand (the guard, a
        /// long gun's and a pistol's ready and aim, the crouch, hands up) the lower foot's sole on its ground within 1 cm (the
        /// clips as retargeted left both 2.5-4 cm up, F1), a planted foot never sliding (its ankle over 10 cm/s on at most 2 %
        /// of the frames it is planted, F4: a crossfade between two stances is stepped, not slid: it slid 130-208 cm/s into
        /// cover and hands up), and the long gun's aim standing on the straight knee its actors stand on (the straighter knee
        /// within 6° of the Animator's own at the same frame, read before the fighter's passes (H2, ruled 2026-12-04): a held foot bent
        /// it 14-22° on a centimetre of the clip's sway, K1). The seam that reads the Animator's own pose is checked against the clip
        /// played alone on the same body.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheFightsFeetStandOnTheGroundAndStepBetweenStances()
        {
            yield return Arena();
            SecondFace.Game.Fighting.Fighter.T53FeetOn = true;   // TEMP r53 (T52a)
            Fighter.T59N.Clear();   // TEMP r59 (N2)
            T60Fast.Clear();   // TEMP r60 (O5)
            SecondFace.Game.Fighting.Fighter.RecordAnimatorKnees = true;
            var wrong = new List<string>();
            var target = new Vector3(0f, 0f, 8f);
            static float Knee(Animator a, bool left)
            {
                var u = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var l = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var f = a.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                return Vector3.Angle(l.position - u.position, f.position - l.position);
            }
            foreach (var (item, arms) in new[] { ("w_carbine556", Arms.Rifle), ("w_pistol9", Arms.Pistol), ((string)null, Arms.Unarmed) })
                foreach (var id in new[] { Man, Woman })
                {
                    var v = Person(id, Vector3.zero, item);
                    var f = v.Fighter; var a = f.Animator;
                    var who = $"{id} with {item ?? "fists"}";
                    var low = new List<float>(); var planted = 0; var fast = 0; var knees = new List<AimKnee>();
                    var t53 = new List<T53Frame>();   // TEMP r53
                    Vector3 wasL = Vector3.zero, wasR = Vector3.zero; var have = false; var t60Was = ((AnimationClip)null, float.NaN, false);   // TEMP r60 (O5: t60Was)
                    var done = false;
                    IEnumerator Act()
                    {
                        yield return Wait(1.5f);
                        if (arms != Arms.Unarmed) { v.Unit.Watch = new Watch(); v.OnHold(Watch.Overwatch); yield return v.OnAim(target); yield return Wait(2f); v.Unit.Watch = null; }
                        v.OnStance("crouch"); yield return Wait(3f);
                        v.OnStance("stand"); yield return Wait(2f);
                        v.OnYield(); yield return Wait(2f);
                        done = true;
                    }
                    _host.StartCoroutine(Act());
                    while (!done)
                    {
                        yield return null;
                        var s = CombatMotion.State(f.Current);
                        if (s == null || f.FullWeight < 0.99f || !(s.Gate is "guard" or "ready" or "aim" or "aim_pistol" or "crouch" or "yield")) { have = false; continue; }
                        low.Add(Mathf.Min(f.SoleOver.x, f.SoleOver.y));
                        t53.Add(T53Rec(f, a, v.Body, s.Gate == "aim" && !a.IsInTransition(a.GetLayerIndex(CombatMotion.FullLayer))));   // TEMP r53
                        var l = a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                        var t60Now = T60Clip(a);   // TEMP r60 (O5)
                        if (have && Time.deltaTime > 0f)
                            foreach (var (now, was, on, side) in new[] { (l, wasL, f.Planted.x > 0.5f, "L"), (r, wasR, f.Planted.y > 0.5f, "R") })
                                if (on) { planted++; var sp = new Vector2(now.x - was.x, now.z - was.z).magnitude / Time.deltaTime; if (sp > 0.10f) { fast++; if (T60Fast.Count < 5000) T60Fast.Add(new T60Rec { Who = who, Side = side, F = Time.frameCount, V = sp, Dt = Time.deltaTime, Was = t60Was, Now = t60Now }); } }   // TEMP r60 (O5: T60Fast)
                        wasL = l; wasR = r; have = true; t60Was = t60Now;   // TEMP r60 (O5: t60Was)
                        if (s.Gate == "aim" && !a.IsInTransition(a.GetLayerIndex(CombatMotion.FullLayer))) knees.Add(AimKneeNow(f, a, Mathf.Min(Knee(a, true), Knee(a, false))));
                    }
                    // TEMP r53 (T52a feet trace): the worst frames (the knee's in the aim; the sole's at the failing percentiles and the extremes)
                    if (t53.Count > 0)
                    {
                        var aimF = t53.Where(x => x.Aim).ToList();
                        var pick = new List<(string Why, T53Frame Fr)>();
                        if (aimF.Count > 0) pick.Add(("knee max (aim)", aimF.OrderByDescending(x => x.Knee).First()));
                        var bySole = t53.OrderBy(x => x.Sole).ToList();
                        T53Frame Q(float q) => bySole[Mathf.Clamp(Mathf.RoundToInt(q * (bySole.Count - 1)), 0, bySole.Count - 1)];
                        pick.Add(("sole P02", Q(0.02f))); pick.Add(("sole P98", Q(0.98f))); pick.Add(("sole min", bySole[0])); pick.Add(("sole max", bySole[^1]));
                        Debug.Log($"TRACE53F: {who}: {t53.Count} frames, {aimF.Count} in the aim; knee max {(aimF.Count > 0 ? aimF.Max(x => x.Knee) : 0f):0.0}");
                        foreach (var (why, fr) in pick) Debug.Log($"TRACE53F: {who}: {why}: {fr.Line}; import: {T53Import(fr.Clip)}");
                        if (aimF.Count > 0) T55Alone(who, id, aimF.OrderByDescending(x => x.Knee).First());   // TEMP r55 (G2 i, ii)
                    }
                    if (low.Count < 30) wrong.Add($"{who}: {low.Count} frames in a standing fight stance");
                    else
                    {
                        var sorted = low.OrderBy(x => x).ToList();
                        float P(float q) => sorted[Mathf.Clamp(Mathf.RoundToInt(q * (sorted.Count - 1)), 0, sorted.Count - 1)];
                        if (P(0.02f) < -0.01f || P(0.98f) > 0.01f) wrong.Add($"{who}: the lower sole {P(0.02f) * 100f:0.0} … {P(0.98f) * 100f:0.0} cm over its ground (within 1)");
                    }
                    Debug.Log($"TRACE60G: {who}: planted {planted}, fast {fast}");   // TEMP r60 (O5)
                    if (planted > 0 && fast > 0.02f * planted) wrong.Add($"{who}: a planted foot over 10 cm/s on {100f * fast / planted:0.0} % of its frames (≤ 2)");
                    // (the long gun's aim: the straighter knee within 6° of the Animator's own at the same frame, H2; the aim hold's fixed
                    // 1.7° was CMU 80_03's, another clip's than the raise held at its end)
                    if (arms == Arms.Rifle && knees.Count > 10) JudgeAimKnees(who, id, knees, wrong);
                    v.OnEnd();
                    yield return Wait(0.3f);
                    Object.Destroy(v.Body.gameObject);
                    yield return null;
                }
            SecondFace.Game.Fighting.Fighter.T53FeetOn = false;   // TEMP r53
            T59Source();   // TEMP r59 (N2)
            T60Split();   // TEMP r60 (O5)
            SecondFace.Game.Fighting.Fighter.RecordAnimatorKnees = false;
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>The fight clips' turn back onto their actors (CombatSet.ClipTurn, docs/COMBAT_ROOT_CAUSE.md 19) comes in with
        /// the stance, eases across every crossfade between stances and goes out with the stance, nothing popping: at the gate's
        /// 1/60 s step, through a draw, the aims and their lowering, the blows, the way into cover and up, hands up and the end,
        /// for a man and a woman with every weapon, the turns and shift the fighter puts on the hips and thighs never jump in one frame (no
        /// frame's change past 1° and 0.5 cm more than twice the larger of its neighbours', a one-frame spike; a clip's own turn may
        /// change as fast as the clip moves, the women's rise from cover about 4° a frame, smoothly); and the turn is on (over 0.5°)
        /// in the stances that need it. And the sits' turn (SeatTurn, docs/MOTION_ROOT_CAUSE.md §16) the same way, on the walker's
        /// bodies made as the game makes them (Walker.Animate), into and out of each of the base layer's sits (the controller's
        /// states tagged "sit") by Walker.Sit's and Walker.Stand's crossfades: on while seated, nothing popping.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator TheTurnOntoTheActorEasesAcrossEveryCrossfade()
        {
            yield return Arena();
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            var target = new Vector3(0f, 0f, 8f);
            var wrong = new List<string>();
            var report = new List<string>();
            try
            {
                foreach (var (item, arms) in Kit)
                    foreach (var id in new[] { Man, Woman })
                    {
                        var v = Person(id, Vector3.zero, item);
                        var f = v.Fighter;
                        var who = $"{id} with {item ?? "fists"}";
                        var rot = new List<Quaternion>(); var thighL = new List<Quaternion>(); var thighR = new List<Quaternion>(); var shift = new List<Vector3>(); var where = new List<string>();
                        var on = 0f;
                        var done = false;
                        IEnumerator Act()
                        {
                            yield return Wait(1.5f);
                            if (arms == Arms.Rifle || arms == Arms.Pistol) { v.Unit.Watch = new Watch(); v.OnHold(Watch.Overwatch); yield return v.OnAim(target); yield return Wait(2f); v.Unit.Watch = null; yield return Wait(3f); }
                            else { yield return v.OnStrike(target, true); yield return Wait(2.5f); }
                            v.OnStance("crouch"); yield return Wait(3.5f);
                            v.OnStance("stand"); yield return Wait(3.5f);
                            v.OnYield(); yield return Wait(3f);
                            v.OnEnd(); yield return Wait(1.5f);
                            done = true;
                        }
                        _host.StartCoroutine(Act());
                        while (!done)
                        {
                            yield return null;
                            var root = f.Animator.transform;
                            rot.Add(f.TurnRot); thighL.Add(f.TurnThighL); thighR.Add(f.TurnThighR); shift.Add(root.InverseTransformVector(f.TurnShift));
                            where.Add(f.Current ?? "-");
                            on = Mathf.Max(on, f.TurnAngle);
                        }
                        var dR = new List<float> { 0f }; var dS = new List<float> { 0f };
                        // (the hips' turn and either thigh's, whichever changed the more in the frame)
                        for (var i = 1; i < rot.Count; i++)
                        {
                            dR.Add(Mathf.Max(Quaternion.Angle(rot[i - 1], rot[i]), Quaternion.Angle(thighL[i - 1], thighL[i]), Quaternion.Angle(thighR[i - 1], thighR[i])));
                            dS.Add((shift[i] - shift[i - 1]).magnitude);
                        }
                        var pops = new List<string>();
                        for (var i = 1; i < dR.Count; i++)
                        {
                            var nR = Mathf.Max(dR[i - 1], i + 1 < dR.Count ? dR[i + 1] : 0f); var nS = Mathf.Max(dS[i - 1], i + 1 < dS.Count ? dS[i + 1] : 0f);
                            if (dR[i] > 1f + 2f * nR || dS[i] > 0.005f + 2f * nS)
                                pops.Add($"{where[i - 1]} -> {where[i]} frame {i}: {dR[i]:0.00}° and {dS[i] * 100f:0.00} cm in a frame (neighbours {nR:0.00}°, {nS * 100f:0.00} cm)");
                        }
                        report.Add($"{who}: {rot.Count} frames, the turn up to {on:0.0}°, its change at most {dR.Max():0.00}° and {dS.Max() * 100f:0.00} cm a frame");
                        if (pops.Count > 0) wrong.Add($"{who}: {pops.Count} pop(s): {string.Join("; ", pops.Take(5))}");
                        if (on < 0.5f) wrong.Add($"{who}: the turn never on (at most {on:0.00}°)");
                        Object.Destroy(v.Body.gameObject);
                        yield return null;
                    }
                // the sits
                var sits = new List<string>();
#if UNITY_EDITOR
                if (_assets.Locomotion is UnityEditor.Animations.AnimatorController ctl)
                    foreach (var c in ctl.layers[0].stateMachine.states) if (c.state.tag == SeatTurn.Tag) sits.Add(c.state.name);
#endif
                sits.Sort(System.StringComparer.Ordinal);
                if (sits.Count == 0) wrong.Add("no sits tagged \"sit\" in the people's controller");
                foreach (var id in new[] { Man, Woman })
                {
                    var go = Object.Instantiate(_cat.Get(id), Vector3.zero, Quaternion.identity, _root.transform);
                    var p = RbPeople.Of(id);
                    RbDress.Apply(go, RbPeople.DyesFor(p, "walker_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null));
                    var a = go.GetComponentInChildren<Animator>();
                    Walker.Animate(a, _assets.Locomotion, p?.Male ?? true);
                    var seat = a.GetComponent<SeatTurn>();
                    Assert.That(seat, Is.Not.Null, "the walker's body turns its sits");
                    seat.Set = _assets.Combat;
                    var rot = new List<Quaternion>(); var thighL = new List<Quaternion>(); var thighR = new List<Quaternion>(); var shift = new List<Vector3>(); var where = new List<string>();
                    var on = new Dictionary<string, float>();
                    var done = false;
                    void Planting(bool up) { if (a.TryGetComponent<FootPlant>(out var fp)) fp.enabled = up; if (a.TryGetComponent<ArmClearance>(out var ac)) ac.enabled = up; }
                    IEnumerator Sit()
                    {
                        yield return Wait(1f);
                        foreach (var s in sits)
                        {
                            Planting(false); a.CrossFadeInFixedTime(s, Walker.SitTime * 0.8f, 0);
                            yield return Wait(3f);
                            a.CrossFadeInFixedTime("Locomotion", Walker.SitTime * 0.6f, 0); Planting(true);
                            yield return Wait(1.5f);
                        }
                        done = true;
                    }
                    _host.StartCoroutine(Sit());
                    while (!done)
                    {
                        yield return null;
                        rot.Add(seat.TurnRot); thighL.Add(seat.TurnThighL); thighR.Add(seat.TurnThighR); shift.Add(a.transform.InverseTransformVector(seat.TurnShift));
                        var st = a.GetCurrentAnimatorStateInfo(0);
                        var name = sits.FirstOrDefault(s => st.IsName(s)) ?? "Locomotion";
                        where.Add(name + (a.IsInTransition(0) ? "~" : ""));
                        if (name != "Locomotion") on[name] = Mathf.Max(on.TryGetValue(name, out var o) ? o : 0f, Mathf.Max(seat.TurnAngle, Quaternion.Angle(Quaternion.identity, seat.TurnThighL), Quaternion.Angle(Quaternion.identity, seat.TurnThighR)));
                    }
                    var dR = new List<float> { 0f }; var dS = new List<float> { 0f };
                    for (var i = 1; i < rot.Count; i++)
                    {
                        dR.Add(Mathf.Max(Quaternion.Angle(rot[i - 1], rot[i]), Quaternion.Angle(thighL[i - 1], thighL[i]), Quaternion.Angle(thighR[i - 1], thighR[i])));
                        dS.Add((shift[i] - shift[i - 1]).magnitude);
                    }
                    var pops = new List<string>();
                    for (var i = 1; i < dR.Count; i++)
                    {
                        var nR = Mathf.Max(dR[i - 1], i + 1 < dR.Count ? dR[i + 1] : 0f); var nS = Mathf.Max(dS[i - 1], i + 1 < dS.Count ? dS[i + 1] : 0f);
                        if (dR[i] > 1f + 2f * nR || dS[i] > 0.005f + 2f * nS)
                            pops.Add($"{where[i - 1]} -> {where[i]} frame {i}: {dR[i]:0.00}° and {dS[i] * 100f:0.00} cm in a frame (neighbours {nR:0.00}°, {nS * 100f:0.00} cm)");
                    }
                    report.Add($"{id} seated: {rot.Count} frames, the turn up to {string.Join(", ", sits.Select(s => $"{s} {(on.TryGetValue(s, out var o) ? o : 0f):0.0}°"))}, its change at most {dR.Max():0.00}° and {dS.Max() * 100f:0.00} cm a frame");
                    if (pops.Count > 0) wrong.Add($"{id} seated: {pops.Count} pop(s): {string.Join("; ", pops.Take(5))}");
                    foreach (var s in sits) if (!on.TryGetValue(s, out var o) || o < 0.5f) wrong.Add($"{id}: the turn never on in {s} (at most {(on.TryGetValue(s, out var o2) ? o2 : 0f):0.00}°)");
                    Object.Destroy(go);
                    yield return null;
                }
            }
            finally { Time.captureDeltaTime = keep; }
            Debug.Log("TheTurnOntoTheActorEasesAcrossEveryCrossfade:\n" + string.Join("\n", report));
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong) + "\n" + string.Join("\n", report));
        }

        /// <summary>Every one-shot state of the table, played on its own, goes on where the table says (the weapon's idle, its
        /// crouch, or the named state) within its own length at its speed; the loops hold; nothing is left hanging.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NoStateIsLeftHanging()
        {
            yield return Arena();
            var wrong = new List<string>();
            foreach (var id in new[] { Man, Woman })
            {
                var v = Person(id, Vector3.zero, "w_carbine556");
                var f = v.Fighter;
                yield return Wait(1f);
                v.OnEnd();   // (the view's own beats stop: the states are played here by hand)
                yield return Wait(0.6f);
                foreach (var s in CombatMotion.States.Where(s => s.Layer == CombatMotion.FullLayer))
                {
                    if (s.Only == (f.Female ? "m" : "f")) continue;
                    // the weapon the state is for (its idle is where it goes)
                    var arms = s.Name.StartsWith("pistol") ? Arms.Pistol : s.Name.StartsWith("melee") ? Arms.Melee : s.Name.StartsWith("club2") ? Arms.Club2
                        : s.Name.StartsWith("unarmed") ? Arms.Unarmed : Arms.Rifle;
                    if (f.Arms != arms) f.Equip(new CombatMotion.Held(arms == Arms.Pistol ? "pistol" : arms == Arms.Melee ? "machete" : arms == Arms.Club2 ? "bat" : arms == Arms.Rifle ? "rifle_auto" : null, 1, arms), inHand: true);
                    f.Crouched = false;
                    Assert.That(f.Play(s.Name, 0.05f, restart: true), Is.True, s.Name + " plays");
                    var length = f.Set.Length(s.Name, f.Female) / Mathf.Max(0.05f, Mathf.Abs(s.Speed) * f.Rate);
                    var next = CombatMotion.Next(s, arms, false);
                    if (s.Loop || s.Speed == 0f)
                    {
                        yield return Wait(Mathf.Min(2f, length * 1.2f));
                        if (!f.Is(s.Name)) wrong.Add($"{id}: {s.Name} (a hold) left for {f.Current}");
                        continue;
                    }
                    // (the Animator takes a crossfade asked for in its next update: in the frame it is asked, the state is not
                    // yet current nor next, and timing it from there read every one-shot as "still playing 0.0 s on" once it had
                    // started, 2026-11-17)
                    var entered = 0f;
                    while (entered < 0.5f && !f.Is(s.Name)) { entered += Time.deltaTime; yield return null; }
                    if (!f.Is(s.Name)) { wrong.Add($"{id}: {s.Name} never began ({f.Current} playing)"); continue; }
                    var limit = length * (s.Cut - s.From) + 1f;
                    var t = 0f;
                    while (t < limit && f.Is(s.Name)) { t += Time.deltaTime; yield return null; }
                    yield return Wait(0.3f);
                    if (f.Is(s.Name)) wrong.Add($"{id}: {s.Name} still playing {t:0.0} s on (its part {length * (s.Cut - s.From):0.0} s)");
                    else if (next == CombatMotion.None)
                    {
                        var info = f.Animator.GetCurrentAnimatorStateInfo(f.Animator.GetLayerIndex(CombatMotion.FullLayer));
                        if (!info.IsName(CombatMotion.None)) wrong.Add($"{id}: {s.Name} went on to {f.Current}, not none");
                    }
                    else if (f.Current != next && !(f.Is(next))) wrong.Add($"{id}: {s.Name} went on to {f.Current}, not {next}");
                }
                Object.Destroy(v.Body.gameObject);
                yield return null;
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>
        /// The kick's and the hit's springs (<see cref="Fighter.Spring"/>) hold at any frame time and move alike at every frame
        /// rate: from a shot's kick and a hit's impulse, stepped by 16.7, 33.3, 85 and 250 ms frames, each stays finite and dies
        /// away, and reaches the same peak (stepped to the peak's moment, the last step the remainder) within float tolerance;
        /// each peak is the one the explicit step showed at 60 fps (the impulses scaled to keep it: the kick 4.66°, a hit of size
        /// 10 7.089°). The explicit step these replace grew without bound on frames over 40 ms (the kick) and 64 ms (the hit):
        /// on 85 ms frames a pistol's kick went to NaN (KnockTests on 71ce5403, 2026-11-28).
        /// </summary>
        [Test]
        public void TheRecoilAndHitSpringsHoldAtAnyFrameTime()
        {
            var springs = new[]
            {
                ("kick", Fighter.KickOmega, Fighter.KickDamp, Fighter.KickImpulse, 4.6607f),
                ("hit", Fighter.HitOmega, Fighter.HitDamp, Fighter.HitOmega * 10f / 0.6f * Fighter.HitLook, 7.0888f),
            };
            var steps = new[] { 1f / 60f, 1f / 30f, 0.085f, 0.25f };
            var rows = new List<string>();
            foreach (var (name, w, z, v0, want) in springs)
            {
                var wd = w * Mathf.Sqrt(1f - z * z);
                var at = Mathf.Atan(wd / (z * w)) / wd;   // the first peak's moment
                var peaks = new List<float>();
                foreach (var h in steps)
                {
                    // to the peak's moment: whole frames, then the remainder
                    float x = 0f, v = v0, t = 0f;
                    while (t + h <= at) { Fighter.Spring(ref x, ref v, w, z, h); t += h; }
                    Fighter.Spring(ref x, ref v, w, z, at - t);
                    peaks.Add(x);
                    // and on for 2,000 frames: finite throughout, and settled
                    float y = 0f, u = v0, top = 0f;
                    for (var i = 0; i < 2000; i++)
                    {
                        Fighter.Spring(ref y, ref u, w, z, h);
                        Assert.That(float.IsFinite(y) && float.IsFinite(u), Is.True, $"{name} at {h * 1000f:0.0} ms frames: finite at frame {i}");
                        top = Mathf.Max(top, Mathf.Abs(y));
                    }
                    Assert.That(Mathf.Abs(y), Is.LessThan(1e-3f), $"{name} at {h * 1000f:0.0} ms frames: settled");
                    Assert.That(top, Is.LessThanOrEqualTo(want * 1.0001f), $"{name} at {h * 1000f:0.0} ms frames: never past its peak");
                    rows.Add($"{name} {h * 1000f:0.0} ms: peak {x:0.0000}, the most seen in frames {top:0.0000}");
                }
                foreach (var p in peaks)
                {
                    Assert.That(p, Is.EqualTo(peaks[0]).Within(1e-4f * want), $"{name}: the same peak at every frame time ({string.Join(", ", peaks.Select(q => q.ToString("0.00000")))})");
                    Assert.That(p, Is.EqualTo(want).Within(0.005f * want), $"{name}: the peak its impulse is set for ({want:0.000})");
                }
            }
            Debug.Log("CombatMotionPlayTests: the springs: " + string.Join("; ", rows));
        }

        /// <summary>The importer's clip settings as the table says (Humanoid, looping as the sidecar says, root motion by the
        /// travel table) and the controller's fight layers built from it.</summary>
        [Test]
        public void TheFightsClipsAndLayersAreAsTheTableSays()
        {
#if UNITY_EDITOR
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>("Assets/SecondFace/Combat/CombatSet.asset");
            if (set == null) { Assert.Ignore("the fight's motion is not built"); return; }
            var wrong = new List<string>();
            foreach (var c in CombatMotion.Clips)
            {
                var path = $"{CombatMotion.Folder}/{c.Name}.fbx";
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) { wrong.Add(c.Name + ": not imported"); continue; }
                if (imp.animationType != ModelImporterAnimationType.Human) wrong.Add(c.Name + ": not Humanoid");
                var side = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.ChangeExtension(path, ".json")));
                var loop = side.Value<bool?>("loop") ?? false;
                foreach (var clip in imp.clipAnimations)
                {
                    if (clip.loopTime != loop) wrong.Add($"{c.Name}: loops {clip.loopTime}, its sidecar {loop}");
                    if (clip.lockRootPositionXZ != (c.XZ == RootXZ.Bake)) wrong.Add($"{c.Name}: XZ baked {clip.lockRootPositionXZ}, the table {c.XZ}");
                    if (!clip.lockRootHeightY) wrong.Add($"{c.Name}: its height is root motion");
                    // (the take's own height over its floor, its T-pose stood on it; a seated take, with no standing stance, the
                    // table's: CombatImportPostprocessor.FromFeet, 2026-11-18)
                    var feet = imp.userData != null && imp.userData.EndsWith(" seated") && c.Y == RootY.Feet;
                    if (clip.keepOriginalPositionY == feet) wrong.Add($"{c.Name}: Y as captured {clip.keepOriginalPositionY}, the table {c.Y}{(feet ? " (seated)" : "")}");
                    if (clip.lockRootRotation == (c.Turn || c.DropTurn)) wrong.Add($"{c.Name}: turn baked {clip.lockRootRotation}");
                }
                // the whole take its sidecar describes, at its capture's own rate
                var frames = side.Value<int?>("frames") ?? 0; var fps = side.Value<float?>("fps") ?? 30f;
                var imported = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview"));
                if (imported == null) wrong.Add(c.Name + ": no clip imported");
                else if (frames > 1 && Mathf.Abs(imported.length - (frames - 1) / fps) > 1.5f / fps && Mathf.Abs(imported.length - frames / fps) > 1.5f / fps)
                    wrong.Add($"{c.Name}: {imported.length:0.00} s long, its sidecar says {frames} frames ({frames / fps:0.00} s)");
                else if (imported.isLooping != loop) wrong.Add($"{c.Name}: the clip loops {imported.isLooping}, its sidecar {loop}");
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            var ctl = set.Controller as UnityEditor.Animations.AnimatorController;
            Assert.That(ctl, Is.Not.Null);
            foreach (var layer in new[] { CombatMotion.FullLayer, CombatMotion.ArmsLayer })
            {
                var l = ctl.layers.FirstOrDefault(x => x.name == layer);
                Assert.That(l, Is.Not.Null, layer);
                Assert.That(l.defaultWeight, Is.EqualTo(0f), layer + " weighs nothing at rest");
                var names = new HashSet<string>(l.stateMachine.states.Select(x => x.state.name));
                foreach (var s in CombatMotion.States.Where(s => s.Layer == layer))
                    foreach (var female in new[] { false, true })
                        Assert.That(names, Does.Contain(s.AnimName(female)), $"{layer}: {s.AnimName(female)}");
                foreach (var cs in l.stateMachine.states)
                {
                    var s = CombatMotion.State(cs.state.name.EndsWith("_f") && CombatMotion.State(cs.state.name) == null ? cs.state.name.Substring(0, cs.state.name.Length - 2) : cs.state.name);
                    if (s == null || s.Then == null) continue;
                    Assert.That(cs.state.transitions.Length, Is.GreaterThan(0), $"{cs.state.name}: a one-shot with no way on");
                    Assert.That(cs.state.transitions.All(t => t.hasExitTime), Is.True, $"{cs.state.name}: goes on at its end");
                }
            }
            // the base layer's state for the fight's stance: its own locomotion without Foot IK, which Unity applies by the
            // base layer's state under the fight's layers too (CombatMotion.StanceBase)
            var baseSm = ctl.layers[0].stateMachine;
            var stand = baseSm.states.Select(x => x.state).FirstOrDefault(x => x.name == CombatMotion.StanceBase);
            Assert.That(stand, Is.Not.Null, "the base layer's " + CombatMotion.StanceBase);
            Assert.That(stand.iKOnFeet, Is.False, CombatMotion.StanceBase + ": no Foot IK");
            Assert.That(baseSm.defaultState.motion, Is.Not.Null, "the base layer's locomotion has its motion");
            Assert.That(stand.motion, Is.SameAs(baseSm.defaultState.motion), CombatMotion.StanceBase + ": the base's own locomotion");
#else
            Assert.Ignore("editor only");
#endif
        }

        /// <summary>A fight the game starts at Shale takes its people as animated views: the player's weapon drawn into the
        /// hand at the start, and a turn played by the allies' AI plays the fight's states.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AFightInTheGameUsesTheAnimatedBodies()
        {
#if UNITY_EDITOR
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            if (assets == null || assets.Combat == null) { Assert.Ignore("the fight's motion is not built"); yield break; }
#endif
            var qol = new CombatQolTests();
            Walkabout walk = null;
            yield return CombatQolTests.BootAt(b => walk = b.Walkabout);
            Townsperson them = null;
            yield return qol.FightNearest(walk, x => them = x);
            var c = walk.Combat;
            var me = c.Battle.Units.First(u => u.C.IsPlayer);
            var view = c.ViewFor(me) as AnimatedUnitView;
            Assert.That(view, Is.Not.Null, "the player's body is the animated view");
            yield return Wait(1.5f);
            Assert.That(view.Fighter.InHand, Is.True, "the weapon drawn as the fight begins");
            Assert.That(view.Fighter.Current, Is.EqualTo(CombatMotion.Idle(view.Fighter.Arms)), "the weapon's ready stance");
            var theirs = c.ViewFor(c.Battle.Units.First(u => u.Hostile));
            Assert.That(theirs, Is.InstanceOf<AnimatedUnitView>(), "their body too");
            var seen = new HashSet<string>();
            yield return CombatQolTests.MyTurnOf(walk);
            IEnumerator Watch()
            {
                while (c.Active) { if (view.Fighter.Current != null) seen.Add(view.Fighter.Current); yield return null; }
            }
            var w = walk.StartCoroutine(Watch());
            yield return c.PlayerTurnByAi();
            yield return Wait(2f);
            walk.StopCoroutine(w);
            Assert.That(seen.Count, Is.GreaterThan(0), "the turn played the fight's states");
            yield return qol.CleanUp();
        }
    }
}
