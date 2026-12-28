using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// An arm that holds a club is placed by the clearance: it bends the clip's arm to its hold, tries the elbow in one plane after another and reads how deep the arm's skin then stands in
    /// the body. The skin it reads must be the skin that is drawn. Until 2026-12-28 each bone took the points filed under it along, stiffly, and the elbow's corner, which hangs from two bones,
    /// was read up to centimetres from where it is (docs/qa/picks/turn3.txt).
    /// </summary>
    public class HeldSkinTests
    {
        private readonly List<GameObject> _made = new();
        [UnityTearDown] public IEnumerator CleanUp() { foreach (var g in _made) if (g != null) Object.Destroy(g); _made.Clear(); yield return null; }

        /// <summary>Asks for both arms' holds each frame, as a fighter does before the clearance's step.</summary>
        [DefaultExecutionOrder(8)] private sealed class Holds : MonoBehaviour
        {
            public ArmClearance C; public Animator A; public int Way; public bool Club = true;
            private void LateUpdate()
            {
                var t = A.transform; var hips = A.GetBoneTransform(HumanBodyBones.Hips).position;
                // (before the belly, high at the breast, low by the thigh, far out ahead)
                var (up, ahead, side) = Way switch { 0 => (0.18f, 0.32f, 0.10f), 1 => (0.42f, 0.24f, 0.04f), 2 => (-0.05f, 0.18f, 0.26f), _ => (0.30f, 0.50f, 0.12f) };
                C.HoldClear(club: Club);
                for (var s = 0; s < 2; s++)
                {
                    var hand = A.GetBoneTransform(s == 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                    C.HoldArm(s == 0 ? 0 : 3, 1f, hips + t.up * up + t.forward * ahead + t.right * (s == 0 ? side : -side), Quaternion.AngleAxis(25f, t.right) * hand.rotation, null, false);
                }
            }
        }

        /// <summary>Straight after the step, before anything else touches the arms: what it believed, and what is drawn.</summary>
        [DefaultExecutionOrder(11)] private sealed class Reads : MonoBehaviour
        {
            public ArmClearance C; public float Worst; public string At = ""; public int Frames; public long Points;
            private void LateUpdate()
            {
                if (C.HeldSolvedFrame != Time.frameCount || !C.HeldSolvedR || !C.HeldSolvedL) return;
                var sk = C.Skin; Frames++;
                var said = new List<(int I, Vector3 P)>();
                foreach (var first in new[] { BodySkin.Part.UpperArmL, BodySkin.Part.UpperArmR }) for (var i = sk.Begin(first); i < sk.End(first + 2); i++) said.Add((i, sk.JobPoint(i)));
                sk.Pose();
                foreach (var (i, p) in said) { var off = (p - sk.P[i]).magnitude; Points++; if (off > Worst) { Worst = off; At = $"{sk.PartOf(i)} point {i}"; } }
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator AHeldArmIsReadWhereItIsDrawn()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<SecondFace.Game.World.WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#else
            RocketboxCatalog cat = null; SecondFace.Game.World.WorldAssets assets = null;
#endif
            if (cat == null || assets == null || assets.Locomotion == null) { Assert.Ignore("the cast's catalogue or the world's assets are not built"); yield break; }
            var wrong = new List<string>(); var unread = new List<string>(); int read = 0, all = 0; float worst = 0f, other = 0f; long points = 0;
            foreach (var e in cat.People.Where(e => e != null && e.Prefab != null))
            {
                var go = Object.Instantiate(e.Prefab); _made.Add(go); go.name = "held_" + e.Id; all++;
                var p = RbPeople.Of(e.Id); RbDress.Apply(go, RbPeople.DyesFor(p, go.name, p?.Roles?.FirstOrDefault() ?? "settler", null));
                // (made as the game makes a townsperson: the prefab alone has no clearance)
                var a = go.GetComponentInChildren<Animator>(); SecondFace.Game.Play.PeopleService.Animate(a, assets.Locomotion, e.Id, p?.Male ?? true); a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var c = a.GetComponent<ArmClearance>();
                yield return null; yield return null;
                if (c == null || !c.SkinReady) { unread.Add(e.Id + " (no skin)"); Object.Destroy(go); continue; }
                var holds = a.gameObject.AddComponent<Holds>(); holds.C = c; holds.A = a; var reads = a.gameObject.AddComponent<Reads>(); reads.C = c;
                for (var way = 0; way < 4; way++) { holds.Way = way; for (var k = 0; k < 4; k++) yield return null; }
                if (reads.Frames < 12) unread.Add($"{e.Id} ({reads.Frames} frames)"); else read++;
                worst = Mathf.Max(worst, reads.Worst); points += reads.Points;
                if (reads.Worst > 0.0005f) wrong.Add($"{e.Id}: {reads.At} was read {reads.Worst * 1000f:0.00} mm from its skin");
                // (any other hold keeps the stiff reading: how far off that is shows that this test can see it)
                if (read <= 10) { reads.Worst = 0f; holds.Club = false; for (var way = 0; way < 4; way++) { holds.Way = way; for (var k = 0; k < 4; k++) yield return null; } other = Mathf.Max(other, reads.Worst); }
                Object.Destroy(go);
            }
            Debug.Log($"HeldSkinTests: {read} of {all} people, {points} points, at most {worst * 1000f:0.000} mm from the skin; off: {wrong.Count}; ten people with another hold: up to {other * 1000f:0.0} mm\n" + string.Join("\n", wrong.Take(12)));
            Assert.That(unread, Is.Empty, "not read: " + string.Join(", ", unread)); Assert.That(read, Is.EqualTo(all).And.GreaterThan(0), "everybody was read");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }
    }
}
