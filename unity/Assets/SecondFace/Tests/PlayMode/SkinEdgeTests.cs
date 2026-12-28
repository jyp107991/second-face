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
    /// The arm's points at the edge of what it wears (BodySkin.EdgeFlag, docs/qa/picks/edge2.txt), on every body: where the wraps end on the forearm there is
    /// a point at so many corners of the cut that none is 7.5 mm from one, and each lies on the cloth as it is drawn; without the wraps each stands where its part's first point stands, and so
    /// no arm that wears none is held otherwise than it was.
    /// </summary>
    public class SkinEdgeTests
    {
        private const float OnTheCloth = 0.003f;

        [UnityTest]
        public IEnumerator TheEdgeOfTheWrapsIsFeltWhereItIsDrawn()
        {
#if UNITY_EDITOR
            BodySkin.PickEdge = true;   // TEMP edge pick 2
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var bodies = 0; var points = 0; var off = new List<string>(); var bare = new List<string>(); var none = new List<string>(); var most = 0;
            foreach (var e in cat.People.Where(x => x != null && x.Prefab != null).OrderBy(x => x.Id))
            {
                var go = Object.Instantiate(e.Prefab); go.name = "edge_" + e.Id;
                var a = go.GetComponentInChildren<Animator>(); if (a != null) a.enabled = false;
                var worn = RbPeople.DyesFor(RbPeople.Of(e.Id), "edge_" + e.Id, "settler", null);
                worn.Layers = new[] { "wraps" };
                RbDress.Apply(go, worn);
                yield return null;
                var skin = go.GetComponentInChildren<BodySkin>();
                Assert.That(skin, Is.Not.Null, e.Id + "'s skin");
                skin.Pose();
                var edge = skin.Edges().ToList();
                if (edge.Count == 0) none.Add(e.Id);
                most = Mathf.Max(most, edge.Count);
                if (edge.Any(x => !x.There)) off.Add($"{e.Id}: {edge.Count(x => !x.There)} of {edge.Count} are not there though the wraps are worn");
                var cloth = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name.Contains("wraps"));
                Assert.That(cloth, Is.Not.Null, e.Id + "'s wraps");
                var m = new Mesh(); cloth.BakeMesh(m, true);
                var at = Matrix4x4.TRS(cloth.transform.position, cloth.transform.rotation, Vector3.one); var v = m.vertices.Select(x => at.MultiplyPoint3x4(x)).ToArray();
                Object.DestroyImmediate(m);
                foreach (var (i, _) in edge)
                {
                    var d = Mathf.Sqrt(v.Min(q => (q - skin.P[i]).sqrMagnitude)); points++;
                    if (d > OnTheCloth) off.Add($"{e.Id} point {i}: {d * 100f:0.00} cm from the cloth");
                }
                // without the wraps: none of them is a point of its own
                skin.Wear(new Dictionary<string, float>()); skin.Pose();
                foreach (var (i, there) in skin.Edges())
                    if (there || (skin.P[i] - skin.P[skin.Begin(skin.PartOf(i))]).sqrMagnitude > 0f) bare.Add($"{e.Id} point {i}");
                bodies++;
                Object.Destroy(go);
            }
            Debug.Log($"SkinEdge: {bodies} bodies, {points} points at the wraps' edge (at most {most} a body); none on {none.Count}: {string.Join(", ", none)}; {off.Count} off the cloth: {string.Join("; ", off.Take(12))}");
            Assert.That(bodies, Is.GreaterThanOrEqualTo(79), "the bodies read");
            Assert.That(points, Is.GreaterThan(bodies * 4), "the points read");
            Assert.That(bare, Is.Empty, "points that stand without their garment");
            Assert.That(off, Is.Empty, "points that do not lie on the cloth");
#else
            yield break;
#endif
        }

        [TearDown] public void Tidy() => BodySkin.PickEdge = false;   // TEMP edge pick 2
    }
}
