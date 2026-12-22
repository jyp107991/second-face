using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.EditorTools;
using SecondFace.Game.People;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The people's controller plays each gait at the speed Pace sends for it (LocomotionBuild, Pace; R84, B100): every gait of
    /// every base-layer tree on "Speed" sits at its clip's sidecar speed and at its set's Speed in Pace, within 1e-4 m/s, in
    /// Pace's order, and the controller carries the stamp of the sidecars it was built from. A threshold left behind by a
    /// sidecar's new speed makes the Animator mix two gaits at the speed Pace sends for one (the men's jog with 17 % of a run
    /// half a stride out of step: W1 at every touchdown, the stride calibration measured on the mix). The same check runs
    /// without the editor in `npm run check` (tools/qa/locomotion_guard.mjs).
    /// </summary>
    public class LocomotionGuardTests
    {
        private const float Tol = 1e-4f;

        private static AnimatorController Controller()
        {
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath);
            if (ctl == null) Assert.Fail($"no controller at {LocomotionBuild.ControllerPath}");
            return ctl;
        }

        private static float SidecarSpeed(string clip)
        {
            var json = $"Assets/SecondFace/Motion/{clip}.json";
            if (!File.Exists(json)) return float.NaN;
            var j = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(json));
            return j.Value<float?>("speed") ?? float.NaN;
        }

        /// <summary>The base layer's "Locomotion" tree: by "Sex" (0 men, 1 women), then by "Gait" (each set), then on "Speed".</summary>
        private static List<(string Label, (string Name, float Speed, float Hip)[] Set, BlendTree Tree)> SpeedTrees(AnimatorController ctl)
        {
            var loco = ctl.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomotion");
            Assert.That(loco, Is.Not.Null, "no Locomotion state on the base layer");
            var bySex = loco.motion as BlendTree;
            Assert.That(bySex != null && bySex.blendParameter == "Sex", Is.True, "Locomotion is not a tree on \"Sex\"");
            var l = new List<(string, (string, float, float)[], BlendTree)>();
            foreach (var (at, sets, label) in new[] { (0f, Pace.MenSets, "Men"), (1f, Pace.WomenSets, "Women") })
            {
                var sex = bySex.children.FirstOrDefault(c => Mathf.Abs(c.threshold - at) < 1e-6f).motion as BlendTree;
                Assert.That(sex != null && sex.blendParameter == "Gait", Is.True, $"{label}: no tree on \"Gait\" at Sex {at}");
                Assert.That(sex.children.Length, Is.EqualTo(sets.Length), $"{label}: {sex.children.Length} gait sets in the controller, {sets.Length} in Pace");
                for (var g = 0; g < sets.Length; g++)
                {
                    var pace = sex.children.FirstOrDefault(c => Mathf.Abs(c.threshold - g) < 1e-6f).motion as BlendTree;
                    Assert.That(pace != null && pace.blendParameter == "Speed", Is.True, $"{label} {g}: no tree on \"Speed\"");
                    l.Add(($"{label} {g}", sets[g], pace));
                }
            }
            return l;
        }

        [Test]
        public void EachGaitSitsAtTheSpeedPaceSendsForIt()
        {
            var wrong = new List<string>();
            var n = 0;
            foreach (var (label, set, tree) in SpeedTrees(Controller()))
            {
                var gaits = tree.children.Where(c => c.motion is AnimationClip).ToArray();
                var names = gaits.Select(c => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(c.motion))).ToArray();
                if (!names.SequenceEqual(set.Select(x => x.Name)))
                    wrong.Add($"{label}: gaits {string.Join(", ", names)}; Pace's set {string.Join(", ", set.Select(x => x.Name))}");
                var idle = tree.children.Where(c => c.motion is BlendTree).ToArray();
                if (idle.Length != 1 || Mathf.Abs(idle[0].threshold) > Tol) wrong.Add($"{label}: the idle tree is not the one child at 0");
                for (var i = 0; i < gaits.Length && i < set.Length; i++)
                {
                    n++;
                    var side = SidecarSpeed(names[i]);
                    if (!(Mathf.Abs(gaits[i].threshold - side) <= Tol))
                        wrong.Add($"{label} {names[i]}: threshold {gaits[i].threshold:0.0000}, its sidecar's speed {side:0.0000}");
                    if (names[i] == set[i].Name && !(Mathf.Abs(gaits[i].threshold - set[i].Speed) <= Tol))
                        wrong.Add($"{label} {names[i]}: threshold {gaits[i].threshold:0.0000}, Pace sends {set[i].Speed:0.0000}");
                }
            }
            Assert.That(n, Is.GreaterThan(0), "no gaits found");
            Assert.That(wrong, Is.Empty, "the controller's thresholds are not the speeds Pace sends (LocomotionBuild.Refresh): " + string.Join("; ", wrong));
        }

        [Test]
        public void TheControllerCarriesTheStampOfTheTreesSidecars()
        {
            var ctl = Controller();
            Assert.That(ctl.parameters.Count(p => p.name.StartsWith(LocomotionBuild.StampPrefix, System.StringComparison.Ordinal)), Is.EqualTo(1), "one stamp parameter");
            Assert.That(LocomotionBuild.StampOf(ctl), Is.EqualTo(LocomotionBuild.Stamp()), "built from other sidecar speeds or layout than the tree's (LocomotionBuild.Refresh)");
        }
    }
}
