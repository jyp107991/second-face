#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>The people's own controller, as committed and as the game plays it (Assets/SecondFace/People/Locomotion.controller),
    /// against Core's table (<see cref="CombatMotion.States"/>): it carries "combat_v&lt;Version&gt;", and every state of the table is on
    /// its layer once under its Animator name for each sex, playing that sex's clip of the table, with nothing else there but "none".
    /// CombatBuildTests builds the layers onto a copy of the controller, so it proves the build, not the asset: a table changed with
    /// the layers left as they were (Y1 rev 3, run qy2, 2026-12-21: two states added, the version left at 8, so nothing built them)
    /// passed it, while every woman's Animator had no state of those names ("State could not be found") and her yield never played.
    /// Unity only (the asset and the editor's API): Core's dotnet build compiles this folder without UNITY_EDITOR, so the file is
    /// empty there.</summary>
    public class CombatControllerTests
    {
        private const string ControllerPath = "Assets/SecondFace/People/Locomotion.controller";

        private static AnimatorController Controller()
        {
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(ctl, Is.Not.Null, ControllerPath);
            return ctl;
        }

        [Test]
        public void TheControllerCarriesTheTablesVersion()
        {
            var tags = Controller().parameters.Select(p => p.name).Where(n => n.StartsWith("combat_v")).ToList();
            Assert.That(tags, Is.EqualTo(new[] { $"combat_v{CombatMotion.Version}" }),
                "the fight layers' version: a change to CombatMotion's states bumps CombatMotion.Version, and the layers are built again " +
                "(Second Face/Build the fight's motion and weapons, or CombatAnimatorBuild.Rebuild from the command line)");
        }

        [Test]
        public void EveryStateOfTheTableIsOnTheControllerWithItsClip()
        {
            var ctl = Controller();
            var wrong = new List<string>();
            foreach (var layerName in new[] { CombatMotion.FullLayer, CombatMotion.ArmsLayer })
            {
                var layer = ctl.layers.FirstOrDefault(l => l.name == layerName);
                if (layer == null) { wrong.Add($"no layer {layerName}"); continue; }
                var states = layer.stateMachine.states.Select(s => s.state).ToList();
                var table = new HashSet<string> { CombatMotion.None };
                foreach (var s in CombatMotion.States.Where(s => s.Layer == layerName))
                    foreach (var female in new[] { false, true })
                    {
                        var anim = s.AnimName(female);
                        var who = female ? "women" : "men";
                        table.Add(anim);
                        var found = states.Where(x => x.name == anim).ToList();
                        if (found.Count != 1) { wrong.Add($"{layerName}: {anim} ({s.Name}, {who}): {found.Count} states of that name"); continue; }
                        var clip = found[0].motion as AnimationClip;
                        var path = clip != null ? AssetDatabase.GetAssetPath(clip) : null;
                        var want = $"{CombatMotion.Folder}/{s.ClipFor(female)}.fbx";
                        if (path != want) wrong.Add($"{layerName}: {anim} ({s.Name}, {who}) plays {path ?? "no clip"}, the table {want}");
                    }
                foreach (var extra in states.Select(x => x.name).Where(n => !table.Contains(n)).Distinct())
                    wrong.Add($"{layerName}: {extra}: not a state of the table");
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }
    }
}
#endif
