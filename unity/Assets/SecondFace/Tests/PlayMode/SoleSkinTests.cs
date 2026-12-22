using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SecondFace.Game.People;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// (T3, ruled 2026-12-20) Every Rocketbox person's foot data (<see cref="SoleSkin"/>) against their body as it is now: the data's
    /// identity (what the runtime can read: the mesh's name, vertex count, blend shapes and bone names) as the mesh gives it now, and its
    /// source hash (<see cref="SoleSkin.SourceHash"/>: the model file and its .meta) as the files are now. The mesh's vertices are not
    /// readable here (play mode, as on the phone; Read/Write is off on every Rocketbox body), so the content is checked by the model's
    /// files, as ruled for that case. A model changed or imported again without its soles built again (Second Face/Build Rocketbox
    /// people's soles) fails here, not only as a fall-back at run time.
    /// </summary>
    public class SoleSkinTests
    {
        [Test]
        public void EveryPersonsFootDataMatchesTheirMesh()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            if (cat == null) Assert.Ignore("no Rocketbox people installed");
            var bad = new List<string>(); var n = 0;
            foreach (var e in cat.People)
            {
                if (e == null || e.Prefab == null) continue;
                n++;
                var soles = e.Prefab.GetComponent<SoleSkin>();
                if (soles == null || soles.Data == null) { bad.Add($"{e.Id}: no foot data"); continue; }
                var smr = e.Prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null && !r.name.StartsWith("layer_")).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
                if (smr == null) { bad.Add($"{e.Id}: no body renderer"); continue; }
                SoleSkin.Stored(soles.Data, out var mesh, out var ident, out var source);
                var m = smr.sharedMesh;
                var nowIdent = SoleSkin.Identity(m, smr.bones);
                var model = AssetDatabase.GetAssetPath(m);
                string nowSource;
                try
                {
                    var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", model));
                    nowSource = SoleSkin.SourceHash(File.ReadAllBytes(path), File.ReadAllBytes(path + ".meta"));
                }
                catch (System.Exception x) { bad.Add($"{e.Id}: its model '{model}' could not be read ({x.Message})"); continue; }
                if (nowIdent != ident || nowSource != source)
                    bad.Add($"{e.Id}: built for {mesh} (identity {ident}, source {source}), the mesh is {m.name} (identity {nowIdent}) from {model} (source {nowSource})");
            }
            Assert.That(n, Is.GreaterThan(0), "no people in the catalogue");
            Assert.That(bad, Is.Empty, $"{bad.Count} of {n} people's foot data do not match their mesh (Second Face/Build Rocketbox people's soles)");
#else
            Assert.Ignore("editor only");
#endif
        }

        [Test]
        public void TheSourceHashIsTheModelAndItsMeta()
        {
            byte[] B(string s) => Encoding.UTF8.GetBytes(s);
            // SHA-256 of 8-byte little-endian lengths and the bytes: le64(3) "abc" le64(2) "de" (computed independently)
            Assert.That(SoleSkin.SourceHash(B("abc"), B("de")), Is.EqualTo("bb20916c560837a0d3d4bda7c626818e12e8be20944518c13f5cdf9dad73bed4"));
            Assert.That(SoleSkin.SourceHash(new byte[0], new byte[0]), Is.EqualTo("374708fff7719dd5979ec875d56cd2286f6d3cf7ec317a3b25632aab28ec37bb"));
            // the boundary between the model and its .meta counts: a byte moved across it changes the hash
            Assert.That(SoleSkin.SourceHash(B("ab"), B("cde")), Is.Not.EqualTo(SoleSkin.SourceHash(B("abc"), B("de"))));
            // a .meta changed alone (an import setting) changes it
            Assert.That(SoleSkin.SourceHash(B("abc"), B("df")), Is.Not.EqualTo(SoleSkin.SourceHash(B("abc"), B("de"))));
        }
    }
}
