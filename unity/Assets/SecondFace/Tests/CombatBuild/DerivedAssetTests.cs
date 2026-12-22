using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.EditorTools;
using SecondFace.Game.People;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The derived-asset freshness guard (DerivedAssets): every committed asset built from others is what its sources make now
    /// (Game/People/Pace.Clips.g.cs from the sidecars, People/Locomotion.controller from the sidecars' speeds, StepRecord.asset
    /// from its clips' sidecars and import settings, every Rocketbox body's _layers, _skin and _soles bytes from its import,
    /// sources and builder), each failure naming the asset, what differs and the command that builds it; Pace's numbers are
    /// the sidecars' and come out the same bytes each time; and the guard sees a touched input (each checked on a copy in the
    /// system's temporary folder, nothing in the project touched). The same checks run without an editor in `npm run check`
    /// (tools/qa/derived_guard.mjs, locomotion_guard.mjs), CI's path.
    /// </summary>
    public class DerivedAssetTests
    {
        private static string Scratch()
        {
            var d = Path.Combine(Path.GetTempPath(), "sf_derived_" + System.Guid.NewGuid().ToString("N")).Replace('\\', '/') + "/";
            Directory.CreateDirectory(d);
            return d;
        }

        private static void Copy(string rel, string root)
        {
            var dst = root + rel;
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(rel, dst, true);
        }

        private static void Flip(string file)
        {
            var b = File.ReadAllBytes(file);
            b[b.Length / 2] ^= 0x01;
            File.WriteAllBytes(file, b);
        }

        // ------------------------------------------------------------------------------------------- current

        [Test]
        public void PaceClipsAreWhatTheSidecarsMake() =>
            Assert.That(DerivedAssets.StalePace(), Is.Empty, "the derived asset is stale: " + string.Join("; ", DerivedAssets.StalePace()));

        [Test]
        public void TheControllerIsBuiltFromTheSidecarsSpeeds() =>
            Assert.That(DerivedAssets.StaleController(), Is.Empty, "the derived asset is stale: " + string.Join("; ", DerivedAssets.StaleController()));

        [Test]
        public void TheRecordOfContactIsBuiltFromItsClips() =>
            Assert.That(DerivedAssets.StaleSteps(), Is.Empty, "the derived asset is stale: " + string.Join("; ", DerivedAssets.StaleSteps()));

        [Test]
        public void EachBodysSkinBytesAreBuiltFromItsImport()
        {
            var bodies = SkinStamps.Bodies();
            Assert.That(bodies.Count, Is.GreaterThan(0), $"no bodies in {RocketboxImportPostprocessor.People}");
            var stale = SkinStamps.Stale();
            Assert.That(stale, Is.Empty, $"{stale.Count} of {bodies.Count} bodies' skin bytes are stale:\n" + string.Join("\n", stale));
        }

        // ------------------------------------------------------------------------------------------- Pace's numbers

        /// <summary>Every gait Pace names (its sets and the sneak) at its sidecar's speed and hip height, as compiled.</summary>
        [Test]
        public void PaceSendsEachGaitAtItsSidecarsNumbers()
        {
            var wrong = new List<string>();
            var named = Pace.MenSets.Concat(Pace.WomenSets).SelectMany(s => s).Append(("sneak", Pace.SneakSpeed, Pace.SneakHip)).Distinct().ToList();
            Assert.That(named.Count, Is.GreaterThan(0));
            var gaits = PaceClips.Gaits(PaceClips.MotionDir).ToDictionary(g => g.Name);
            foreach (var (name, speed, hip) in named)
            {
                if (!gaits.TryGetValue(name, out var g)) { wrong.Add($"{name}: no gait sidecar ({PaceClips.MotionDir}{name}.json with a speed over 0)"); continue; }
                var s = float.Parse(g.Speed, CultureInfo.InvariantCulture);
                var h = float.Parse(g.Hip, CultureInfo.InvariantCulture);
                if (!(Mathf.Abs(speed - s) <= 1e-6f) || !(Mathf.Abs(hip - h) <= 1e-6f))
                    wrong.Add($"{name}: Pace {speed} m/s, hip {hip} m; its sidecar {g.Speed} m/s, hip {g.Hip} m");
            }
            Assert.That(wrong, Is.Empty, "Pace (compiled) is not its sidecars' (Pace.Clips.g.cs stale or not compiled: " + DerivedAssets.ConfigureCommand + "): " + string.Join("; ", wrong));
        }

        /// <summary>Pace.For reads each set slowest first.</summary>
        [Test]
        public void EachSetGoesSlowestFirst()
        {
            var wrong = new List<string>();
            foreach (var (label, sets) in new[] { ("Men", Pace.MenSets), ("Women", Pace.WomenSets) })
                for (var g = 0; g < sets.Length; g++)
                    for (var i = 1; i < sets[g].Length; i++)
                        if (!(sets[g][i].Speed > sets[g][i - 1].Speed)) wrong.Add($"{label} {g}: {sets[g][i].Name} ({sets[g][i].Speed}) after {sets[g][i - 1].Name} ({sets[g][i - 1].Speed})");
            Assert.That(wrong, Is.Empty, "a gait set not slowest first (Pace.MenGaits, WomenGaits): " + string.Join("; ", wrong));
        }

        /// <summary>The same sidecars give the same bytes: twice, in other cultures, and from a copy written in another order.</summary>
        [Test]
        public void PaceClipsComeOutTheSameBytesEachTime()
        {
            var once = PaceClips.Bytes(PaceClips.MotionDir);
            Assert.That(PaceClips.Bytes(PaceClips.MotionDir), Is.EqualTo(once), "a second run");
            var was = Thread.CurrentThread.CurrentCulture;
            try
            {
                foreach (var c in new[] { "de-DE", "tr-TR", "fr-FR" })
                {
                    Thread.CurrentThread.CurrentCulture = new CultureInfo(c);
                    Assert.That(PaceClips.Bytes(PaceClips.MotionDir), Is.EqualTo(once), $"in the culture {c}");
                }
            }
            finally { Thread.CurrentThread.CurrentCulture = was; }
            var root = Scratch();
            try
            {
                foreach (var f in Directory.GetFiles(PaceClips.MotionDir, "*.json").OrderByDescending(f => f, System.StringComparer.Ordinal)) Copy(f.Replace('\\', '/'), root);
                Assert.That(PaceClips.Bytes(root + PaceClips.MotionDir), Is.EqualTo(once), "from a copy written in reverse order");
                Assert.That(once.Contains((byte)'\r'), Is.False, "LF line ends only");
            }
            finally { Directory.Delete(root, true); }
        }

        // ------------------------------------------------------------------------------------------- the guard sees a touch

        /// <summary>On a copy of the sidecars: Pace.Clips.g.cs made from the copy is the committed file until one gait's speed moves
        /// by a millimetre a second; the record of contact's stamp over the copy is the record's until one clip's sidecar or
        /// import settings change.</summary>
        [Test]
        public void TheGuardSeesATouchedSidecar()
        {
            var root = Scratch();
            try
            {
                foreach (var f in Directory.GetFiles(PaceClips.MotionDir).Where(f => f.EndsWith(".json") || f.EndsWith(".meta"))) Copy(f.Replace('\\', '/'), root);
                var committed = File.ReadAllBytes(PaceClips.Path);
                Assert.That(PaceClips.Bytes(root + PaceClips.MotionDir), Is.EqualTo(committed), "the copy's sidecars make the committed file (the project's must be current first)");
                var gait = PaceClips.Gaits(root + PaceClips.MotionDir).First().Name;
                var file = $"{root}{PaceClips.MotionDir}{gait}.json";
                JObject j;
                using (var r = new JsonTextReader(new StringReader(File.ReadAllText(file))) { FloatParseHandling = FloatParseHandling.Decimal }) j = JObject.Load(r);
                j["speed"] = j.Value<decimal>("speed") + 0.001m;
                File.WriteAllText(file, j.ToString(Formatting.None));
                Assert.That(PaceClips.Bytes(root + PaceClips.MotionDir), Is.Not.EqualTo(committed), $"a touched speed ({gait}) not seen");

                var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath);
                var rec = AssetDatabase.LoadAssetAtPath<StepRecord>(LocomotionBuild.StepsPath);
                Assert.That(ctl != null && rec != null, Is.True, "the controller and the record of contact");
                var paths = LocomotionBuild.BaseClips(ctl).Select(c => AssetDatabase.GetAssetPath(c)).ToList();
                Assert.That(paths.Count, Is.GreaterThan(0));
                foreach (var p in paths) Copy(p + ".meta", root);
                foreach (var p in paths) Copy(Path.ChangeExtension(p, ".json"), root);
                Assert.That(LocomotionBuild.StepStamp(paths, root), Is.EqualTo(rec.Stamp), "the copy's clips make the record's stamp (the project's must be current first)");
                Flip(root + paths[paths.Count / 2] + ".meta");
                Assert.That(LocomotionBuild.StepStamp(paths, root), Is.Not.EqualTo(rec.Stamp), $"a touched import setting ({paths[paths.Count / 2]}.meta) not seen");
            }
            finally { Directory.Delete(root, true); }
        }

        /// <summary>On a copy of one body's files, the record and the builders' code: current, then stale for a touched product,
        /// a touched source and touched code, each.</summary>
        [Test]
        public void TheGuardSeesATouchedSkin()
        {
            var bodies = SkinStamps.Bodies();
            Assert.That(bodies.Count, Is.GreaterThan(0));
            var id = bodies.Contains("Business_Female_01") ? "Business_Female_01" : bodies[0];
            var dir = RocketboxImportPostprocessor.People + id;
            var only = new[] { id };
            var root = Scratch();
            try
            {
                Copy(SkinStamps.ManifestPath, root);
                foreach (var f in SkinStamps.BuilderFiles) Copy(f, root);
                foreach (var f in Directory.GetFiles(dir).Select(f => f.Replace('\\', '/')).Where(f => !f.EndsWith(".prefab") && !f.EndsWith(".mat"))) Copy(f, root);
                Assert.That(SkinStamps.Stale(root, false, only), Is.Empty, $"{id}'s copy is current (the project's must be current first)");
                foreach (var (what, file) in new[]
                         {
                             ("a product", $"{dir}/{id}_skin.bytes"), ("a source", $"{dir}/{id}.fbx.meta"), ("the code", SkinStamps.BuilderFiles[0]),
                         })
                {
                    var keep = File.ReadAllBytes(root + file);
                    Flip(root + file);
                    Assert.That(SkinStamps.Stale(root, false, only), Is.Not.Empty, $"{what} touched ({file}) not seen");
                    File.WriteAllBytes(root + file, keep);
                    Assert.That(SkinStamps.Stale(root, false, only), Is.Empty, $"{what} put back ({file}): current again");
                }
            }
            finally { Directory.Delete(root, true); }
        }
    }
}
