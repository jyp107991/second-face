using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>TEMP, never to land: which points of the body and of each worn garment the gate files as the arm (MotionProbe's own lists, read by
    /// reflection), with where each lies along the upper arm in the neutral pose; and the arm rule's own points beside them.
    /// test-results/sleeve_filing.csv.</summary>
    public class SleeveFilingTests
    {
        private const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        [UnityTest, Timeout(3600000)]
        public IEnumerator WhatTheGateFilesAsTheArm()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            if (cat == null || controller == null) { Assert.Ignore("the cast's prefabs or the locomotion controller are not built"); yield break; }
            yield return BootTests.Clear();
            var rows = new List<string> { "id,surface,vertex,side,along,off_cm,filed,x,y,z" };
            var ids = cat.People.Where(e => e?.Prefab != null).Select(e => e.Id).OrderBy(i => i, System.StringComparer.Ordinal).ToArray();
            var baked = new Mesh();
            foreach (var id in ids)
            {
                var go = Object.Instantiate(cat.Get(id), Vector3.zero, Quaternion.identity); go.name = "gate_" + id;
                var p = RbPeople.Of(id);
                RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null));
                var a = go.GetComponentInChildren<Animator>();
                PeopleService.Animate(a, controller, id, p?.Male ?? true);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var probe = a.gameObject.AddComponent<MotionProbe>(); probe.Person = id;
                if (!probe.Calibrate()) { rows.Add($"{id},error {probe.Error}"); Object.Destroy(go); continue; }
                var filed = new Dictionary<string, HashSet<int>>();
                foreach (var s in (IEnumerable)typeof(MotionProbe).GetField("_surfs", Any).GetValue(probe))
                    filed[(string)s.GetType().GetField("Name", Any).GetValue(s)] = new HashSet<int>((int[])s.GetType().GetField("Arm", Any).GetValue(s));
                var body = (SkinnedMeshRenderer)typeof(MotionProbe).GetField("_smr", Any).GetValue(probe);
                var hp = new HumanPoseHandler(a.avatar, a.transform); var pose = new HumanPose(); hp.GetHumanPose(ref pose);
                for (var i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
                hp.SetHumanPose(ref pose);
                var arms = new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "L"), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "R") }
                    .Select(k => (A: a.GetBoneTransform(k.Item1).position, B: a.GetBoneTransform(k.Item2).position, Side: k.Item3)).ToArray();
                foreach (var (name, set) in filed)
                {
                    var r = name == "body" ? body : go.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(q => q.name == name);
                    r.BakeMesh(baked, true); var v = baked.vertices; var m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                    for (var i = 0; i < v.Length; i++)
                    {
                        var w = m.MultiplyPoint3x4(v[i]);
                        foreach (var (from, to, side) in arms)
                        {
                            var ab = to - from; var t = Vector3.Dot(w - from, ab) / ab.sqrMagnitude; var off = (w - from - ab * t).magnitude;
                            if (t < 0.4f || t > 0.8f || off > 0.16f) continue;
                            var q = a.transform.InverseTransformPoint(w);
                            rows.Add(System.FormattableString.Invariant($"{id},{name},{i},{side},{t:0.000},{off * 100f:0.0},{(set.Contains(i) ? 1 : 0)},{q.x:0.000},{q.y:0.000},{q.z:0.000}"));
                        }
                    }
                }
                hp.Dispose(); Object.Destroy(go);
                yield return null;
            }
            Object.Destroy(baked);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "sleeve_filing.csv"));
            Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllLines(path, rows);
            Assert.That(rows.Count, Is.GreaterThan(ids.Length));
#else
            yield break;
#endif
        }
    }
}
