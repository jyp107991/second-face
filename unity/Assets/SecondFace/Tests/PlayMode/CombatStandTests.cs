using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>A fighter's body and the battle's place for it at the hand-over (Combat.Stand).</summary>
    public class CombatStandTests
    {
        private const BindingFlags Own = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        [UnityTearDown]
        public IEnumerator TearDown() { yield return BootTests.Clear(); }

        private static object Call(Combat c, string method, params object[] with) => typeof(Combat).GetMethod(method, Own).Invoke(c, with);
        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>A crouch moves the battle's place for the fighter to its end as it is ordered, and his body there as it plays. Stood between
        /// the two (the hand-over of a turn that ends on the crouch: Combat.StandAll), he is carved at the end and his body stays where he stands:
        /// put on the end at once, he jumped 45-132 mm on, and back as the crouch began (npc_rd_t1, npc_rd_t3, npc_sh_11; 2026-12-22). In the
        /// raiders' fight, in the player's turn, on every fighter whose crouch moves him 2 cm or more: his body still in the frame he is stood
        /// and until the crouch begins, never more than 1 cm off the place the fight has shown (Combat.StandingOff), and on the battle's place after it.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AFighterStoodBeforeHisCrouchBeginsStaysWhereItStarts()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return (IEnumerator)typeof(FightMoveTests).GetMethod("TributeFight", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { (System.Action<Walkabout>)(w => walk = w), false, (uint?)7u, nameof(CombatStandTests) });
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            for (var i = 0; i < 90; i++) yield return null;
            var read = 0;
            foreach (var u in b.Units.ToList())
            {
                if (!u.Alive || u == c.Acting || u.C.Stance != Stances.Stand || !c.Carved(u) || !(Call(c, "ViewOf", u) is AnimatedUnitView v) || v.Fighter == null) continue;
                var body = c.BodyOf(u); var f = v.Fighter; var who = u.C.Id;
                t0 = Time.realtimeSinceStartup;
                while ((f.Bound || f.Deferring || v.Moving) && Time.realtimeSinceStartup - t0 < 8f) yield return null;
                if (f.Bound || f.Deferring || v.Moving || c.Leads(u, out _, out _)) continue;
                // (freed as the fight frees the one acting: its carve cleared, its agent back on)
                Call(c, "Uncarve", u);
                yield return (IEnumerator)Call(c, "Unstood", u);
                var agent = (NavMeshAgent)Call(c, "AgentOf", u);
                Assert.That(agent != null && agent.enabled && agent.isOnNavMesh, Is.True, $"{who}: its agent is on (else nothing could put the body anywhere)");
                yield return null;
                var from = body.position;
                u.C.MinorUsed = false; u.C.Ap = Mathf.Max(u.C.Ap, 2);
                Assert.That(b.SetStance(u, Stances.Crouch, out var play), Is.True, $"{who} crouches");
                v.OnStance(Stances.Crouch, play);
                var way = play == null ? 0f : (float)Tactics.Dist(play.FromX, play.FromZ, play.X, play.Z);
                Assert.That(f.Applying, Is.Null, $"{who}: the crouch is ordered and has not begun");
                // (what the hand-over does with every living fighter not yet carved, in the frame of the order)
                Call(c, "Stand", u);
                var moved = Flat(body.position, from);
                Debug.Log($"CombatStandTests: {who}: the crouch goes {way * 1000f:0.0} mm; stood before it began, the body moved {moved * 1000f:0.0} mm");
                if (way >= 0.02f) read++;
                Assert.That(moved, Is.LessThan(0.001f), $"{who}: stood before his crouch began, his body stays where he stands (the crouch goes {way * 1000f:0} mm)");
                Assert.That(c.Carved(u), Is.True, $"{who}: carved all the same (nobody's way goes through him)");
                var worst = 0f; var began = false; t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 20f && c.Leads(u, out _, out _))
                {
                    yield return null;
                    began |= f.Applying != null;
                    var (off, id) = c.StandingOff();
                    if (id == who) worst = Mathf.Max(worst, off);
                }
                Assert.That(began, Is.True, $"{who}: the crouch played");
                Assert.That(worst, Is.LessThanOrEqualTo(0.01f), $"{who}: standing off the place the fight has shown (m)");
                yield return null; yield return null;
                Assert.That(Flat(body.position, WorldOrigin.ToUnity(u.PX, body.position.y, u.PZ)), Is.LessThanOrEqualTo(0.01f), $"{who}: on the battle's place after the crouch (m)");
            }
            Assert.That(read, Is.GreaterThanOrEqualTo(2), "fighters whose crouch moves them 2 cm or more (else this proves too little)");
        }
    }
}
