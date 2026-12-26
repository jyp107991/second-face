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
    /// <summary>A garment lies on its wearer the same wherever they stand. A point's shares of its bones that come to more than one carry it off by its
    /// distance from the scene's origin times the odd share: 1/255 of it for one point in eleven of all worn garments, until 2026-12-26
    /// (docs/qa/picks/cloth3.txt).</summary>
    public class GarmentPlaceTests
    {
        private static readonly string[] Wearers = { "cap_Police_Male_04n", "Female_Adult_11", "cap_Military_Male_03n" };
        private const float Far = 512f;   // a chunk: as far as the walker comes from the origin, and a whole number of a float's steps

        private static GameObject Dressed(string id)
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var prefab = cat != null ? cat.Get(id) : null;
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity); go.name = "worn_" + id;
            var p = RbPeople.Of(id);
            RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null));
            foreach (var a in go.GetComponentsInChildren<Animator>()) a.enabled = false;   // the pose the prefab holds, in both places
            return go;
#else
            return null;
#endif
        }

        private static Dictionary<string, Vector3[]> Baked(GameObject go)
        {
            var at = new Dictionary<string, Vector3[]>(); var m = new Mesh(); var o = go.transform.position;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.StartsWith("layer_") && r.sharedMesh != null))
            {
                r.BakeMesh(m, true); var w = Matrix4x4.TRS(r.transform.position - o, r.transform.rotation, Vector3.one);
                at[r.name] = m.vertices.Select(v => w.MultiplyPoint3x4(v)).ToArray();
            }
            Object.Destroy(m);
            return at;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AGarmentLiesTheSameWhereverItsWearerStands()
        {
            yield return BootTests.Clear();
            var wrong = new List<string>(); var worn = 0;
            foreach (var id in Wearers)
            {
                var go = Dressed(id); if (go == null) { Assert.Ignore("the cast's prefabs are not built"); yield break; }
                yield return null;
                var near = Baked(go);
                go.transform.position = new Vector3(Far, 0f, 0f); yield return null;
                var far = Baked(go);
                foreach (var kv in near)
                {
                    worn++; var most = 0f; var off = 0;
                    for (var i = 0; i < kv.Value.Length; i++) { var d = (kv.Value[i] - far[kv.Key][i]).magnitude; most = Mathf.Max(most, d); if (d > 0.002f) off++; }
                    if (off > 0) wrong.Add($"{id} {kv.Key}: {off} of {kv.Value.Length} points moved, the furthest {most * 100f:0.0} cm");
                }
                Object.Destroy(go); yield return null;
            }
            Assert.That(worn, Is.GreaterThan(3), "nobody wore anything");
            Assert.That(wrong, Is.Empty, $"garments that lie another way {Far} m from the origin:\n" + string.Join("\n", wrong));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AGarmentIsDrawnTheSameWhereverItsWearerStands()
        {
            yield return BootTests.Clear();
            var wrong = new List<string>();
            var sun = new GameObject("worn_sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(50f, 200f, 0f); sun.shadows = LightShadows.None;
            var cam = new GameObject("worn_cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.grey; cam.fieldOfView = 30f;
            foreach (var id in Wearers)
            {
                var go = Dressed(id); if (go == null) { Assert.Ignore("the cast's prefabs are not built"); yield break; }
                var shots = new List<Color[]>();
                foreach (var x in new[] { 0f, Far })
                {
                    go.transform.position = new Vector3(x, 0f, 0f);
                    cam.transform.position = new Vector3(x + 1.4f, 2.2f, 3.6f); cam.transform.LookAt(new Vector3(x, 0.95f, 0f));
                    for (var i = 0; i < 3; i++) yield return null;
                    PlacesPlayTests.Shot(cam, $"worn_{id}_{x:0}", 600, 900); shots.Add(PlacesPlayTests.PixelsOf(cam, 600, 900));
                }
                var other = 0; for (var i = 0; i < shots[0].Length; i++) { var d = shots[0][i] - shots[1][i]; if (Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b) > 0.3f) other++; }
                Debug.Log($"WORN {id}: {other} of {shots[0].Length} pixels differ between 0 and {Far} m");
                if (other > shots[0].Length / 200) wrong.Add($"{id}: {other} of {shots[0].Length} pixels");
                Object.Destroy(go); yield return null;
            }
            Object.Destroy(cam.gameObject); Object.Destroy(sun.gameObject);
            Assert.That(wrong, Is.Empty, $"people drawn another way {Far} m from the origin: " + string.Join(", ", wrong));
        }
    }
}
