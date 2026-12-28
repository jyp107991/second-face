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
    /// The arms' clearance turns a forearm or a hand and reckons where the arm's skin points have gone, many times a frame, before the body is drawn. What it reckons must be what is drawn:
    /// a point of the forearm's in the crook of the elbow may hang from the upper arm, wholly or in part, and stays behind. Until 2026-12-28 it was turned with the forearm all the same, and
    /// one man's arm stood 1.4 cm in his chest where the clearance read it clear (docs/qa/picks/turn1.txt).
    /// </summary>
    public class SkinTurnTests
    {
        private readonly List<GameObject> _made = new();
        [UnityTearDown] public IEnumerator CleanUp() { foreach (var g in _made) if (g != null) Object.Destroy(g); _made.Clear(); yield return null; }

        [UnityTest, Timeout(1800000)]
        public IEnumerator AnArmsPointsGoWhereItsSkinGoes()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<SecondFace.Game.World.WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#else
            RocketboxCatalog cat = null; SecondFace.Game.World.WorldAssets assets = null;
#endif
            if (cat == null || assets == null || assets.Locomotion == null) { Assert.Ignore("the cast's catalogue or the world's assets are not built"); yield break; }
            var wrong = new List<string>(); int read = 0, all = 0; var without = new List<string>(); float worst = 0f, stiffest = 0f; double stiff = 0; long points = 0;
            foreach (var e in cat.People.Where(e => e != null && e.Prefab != null))
            {
                var go = Object.Instantiate(e.Prefab); _made.Add(go); go.name = "turned_" + e.Id;
                var p = RbPeople.Of(e.Id); RbDress.Apply(go, RbPeople.DyesFor(p, go.name, p?.Roles?.FirstOrDefault() ?? "settler", null));
                // (made as the game makes a townsperson: the prefab alone has no clearance)
                var a = go.GetComponentInChildren<Animator>(); SecondFace.Game.Play.PeopleService.Animate(a, assets.Locomotion, e.Id, p?.Male ?? true); a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var c = a.GetComponent<ArmClearance>(); all++;
                yield return null; yield return null;
                if (c == null || !c.SkinReady) { without.Add(e.Id); Object.Destroy(go); continue; }
                c.enabled = false; a.enabled = false; read++;
                var sk = c.Skin; var most = 0f; var at = "";
                foreach (var (first, upperBone, foreBone, handBone) in new[] { (BodySkin.Part.UpperArmL, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                    (BodySkin.Part.UpperArmR, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) })
                {
                    Transform upper = a.GetBoneTransform(upperBone), fore = a.GetBoneTransform(foreBone), hand = a.GetBoneTransform(handBone);
                    int from = sk.Begin(first), to = sk.End(first + 2), foreAt = sk.Begin(first + 1);
                    sk.Pose(); var before = new Vector3[to - from]; for (var i = from; i < to; i++) before[i - from] = sk.P[i];
                    // (as the clearance does it: the elbow bent a good way, then the wrist, each about an axis of no bone's own)
                    var bend = Quaternion.AngleAxis(40f, new Vector3(0.6f, 0.5f, -0.4f).normalized); fore.rotation = bend * fore.rotation; sk.TurnFore(first, fore.position, bend);
                    var tilt = Quaternion.AngleAxis(-25f, new Vector3(-0.3f, 0.8f, 0.5f).normalized); hand.rotation = tilt * hand.rotation; sk.TurnHand(first, hand.position, tilt);
                    var said = new Vector3[to - from]; for (var i = from; i < to; i++) said[i - from] = sk.P[i];
                    sk.Pose();
                    for (var i = from; i < to; i++)
                    {
                        var off = (said[i - from] - sk.P[i]).magnitude; points++;
                        if (off > most) { most = off; at = $"{sk.PartOf(i)} point {i}"; }
                        // (what the stiff turn would have said of the elbow's part, for the record)
                        if (i < sk.Begin(first + 2)) { var s = ((i >= foreAt ? fore.position + bend * (before[i - from] - fore.position) : before[i - from]) - sk.P[i]).magnitude; stiff += s; stiffest = Mathf.Max(stiffest, s); }
                    }
                }
                worst = Mathf.Max(worst, most);
                if (most > 0.0002f) wrong.Add($"{e.Id}: {at} stands {most * 1000f:0.00} mm from its skin");
                Object.Destroy(go);
            }
            Debug.Log($"SkinTurnTests: {read} people, {points} points, at most {worst * 1000f:0.000} mm from the skin; turned stiffly they would have stood up to {stiffest * 100f:0.0} cm from it, {stiff / System.Math.Max(1, points) * 1000.0:0.0} mm on average");
            Assert.That(without, Is.Empty, "without a skin to read: " + string.Join(", ", without)); Assert.That(read, Is.EqualTo(all).And.GreaterThan(0), "everybody was read");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }
    }
}
