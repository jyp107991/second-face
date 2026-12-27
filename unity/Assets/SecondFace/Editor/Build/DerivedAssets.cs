using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The committed assets that are built from others, the order they are built in, and the check that each is what its
    /// sources make now. Built from the captured clips (Motion/, Combat/Motion/) and their sidecars, in one pass
    /// (<see cref="MotionImportPostprocessor.ConfigureAll"/>, which ends with <see cref="LocomotionBuild.Derive"/>):
    /// Game/People/Pace.Clips.g.cs, People/Locomotion.controller (with the fight's layers) and Game/Resources/StepRecord.asset.
    /// Built from each Rocketbox body as imported (<see cref="RocketboxPeopleBuild.BuildSkins"/>): its _layers, _skin and
    /// _soles bytes, recorded in People/Rocketbox/SkinStamps.json (<see cref="SkinStamps"/>).
    /// The build's order (<see cref="BuildAll"/>; a landing or any batch that changes clips, sidecars, bodies or their
    /// builders runs it, each step after the one before it): (1) ConfigureAll: every clip configured and imported, then
    /// Pace.Clips.g.cs, the controller and the record of contact; (2) BuildSkins over every body (after ConfigureAll,
    /// as ruled at landing); (3) CombatAnimatorBuild.RefreshFacts: the fight's clip facts (CombatSet) from the clips
    /// step (1) imported; it adds a stance parameter to the controller only where one is missing (step (1)'s AddLayers
    /// puts them on). <see cref="Stale"/> lists what is not current, each with the step that builds it:
    /// DerivedAssetTests fails on any line, and tools/qa/locomotion_guard.mjs and derived_guard.mjs check the same
    /// without an editor in `npm run check` (CI's path: CI runs no EditMode tests). A stale derived asset is fixed by
    /// building it, never by editing it.
    /// </summary>
    public static class DerivedAssets
    {
        public const string ConfigureCommand = "tools/unity/editor.sh run SecondFace.EditorTools.MotionImportPostprocessor.ConfigureAll";
        public const string SkinsCommand = "tools/unity/editor.sh run SecondFace.EditorTools.DerivedAssets.BuildSkins";

        /// <summary>Every derived asset built, in the build's order; then the check (an error per stale asset left).</summary>
        [MenuItem("Second Face/Build derived assets (clips, controller, skins, fight facts)")]
        public static void BuildAll()
        {
            var configured = MotionImportPostprocessor.ConfigureAll();
            Debug.Log($"DerivedAssets: (1) {configured} clips configured, then derived from (LocomotionBuild.Derive)");
            BuildSkins();
            CombatAnimatorBuild.RefreshFacts();
            Check();
        }

        /// <summary>(2) Every body's layers, skin points and soles built again and recorded (RocketboxPeopleBuild.BuildSkins over
        /// all, whatever PEOPLE_SKINS says).</summary>
        [MenuItem("Second Face/Build Rocketbox people's skin points and soles (all, recorded)")]
        public static void BuildSkins()
        {
            var only = System.Environment.GetEnvironmentVariable("PEOPLE_SKINS");
            if (!string.IsNullOrEmpty(only)) { Debug.LogError($"DerivedAssets.BuildSkins: PEOPLE_SKINS is set ({only}): every body is built here; unset it"); return; }
            BodySlim.ImportAll();
            RocketboxPeopleBuild.BuildSkins();
        }

        /// <summary>For the command line: the derived assets that are not what their sources make, logged (an error each), none
        /// built.</summary>
        public static void Check()
        {
            var stale = Stale();
            if (stale.Count == 0) Debug.Log("DerivedAssets: every derived asset is current (Pace.Clips.g.cs, Locomotion.controller, StepRecord.asset, every body's skin bytes)");
            else foreach (var s in stale) Debug.LogError($"DerivedAssets: stale: {s}");
        }

        /// <summary>Every derived asset that is not what its sources make now, one line each with what to run (empty: all current).</summary>
        public static List<string> Stale()
        {
            var l = new List<string>();
            l.AddRange(StalePace());
            l.AddRange(StaleController());
            l.AddRange(StaleSteps());
            l.AddRange(SkinStamps.Stale());
            return l;
        }

        public static List<string> StalePace()
        {
            var l = new List<string>();
            var want = PaceClips.Bytes(PaceClips.MotionDir);
            if (!File.Exists(PaceClips.Path)) l.Add($"{PaceClips.Path}: missing ({ConfigureCommand} writes it)");
            else if (!File.ReadAllBytes(PaceClips.Path).SequenceEqual(want)) l.Add($"{PaceClips.Path}: not what {PaceClips.MotionDir}*.json make ({ConfigureCommand} writes it)");
            return l;
        }

        public static List<string> StaleController()
        {
            var l = new List<string>();
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath);
            if (ctl == null) { l.Add($"{LocomotionBuild.ControllerPath}: missing ({ConfigureCommand} builds it)"); return l; }
            var stamp = LocomotionBuild.Stamp();
            if (!ctl.parameters.Any(p => p.name == $"v{LocomotionBuild.Version}")) l.Add($"{LocomotionBuild.ControllerPath}: not layout v{LocomotionBuild.Version} ({ConfigureCommand} builds it)");
            if (LocomotionBuild.StampOf(ctl) != stamp)
                l.Add($"{LocomotionBuild.ControllerPath}: built from sidecar speeds {LocomotionBuild.StampOf(ctl) ?? "unstamped"}, the sidecars make {stamp} ({ConfigureCommand} builds it)");
            if (!CombatAnimatorBuild.HasLayers(ctl)) l.Add($"{LocomotionBuild.ControllerPath}: without this version's fight layers ({ConfigureCommand} builds it)");
            return l;
        }

        public static List<string> StaleSteps()
        {
            var l = new List<string>();
            var rec = AssetDatabase.LoadAssetAtPath<SecondFace.Game.People.StepRecord>(LocomotionBuild.StepsPath);
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath);
            if (rec == null) { l.Add($"{LocomotionBuild.StepsPath}: missing ({ConfigureCommand} builds it)"); return l; }
            if (ctl == null) return l;
            var stamp = LocomotionBuild.StepStamp(LocomotionBuild.BaseClips(ctl));
            if (rec.Stamp != stamp) l.Add($"{LocomotionBuild.StepsPath}: built from stamp {rec.Stamp}, the base layer's clips make {stamp} ({ConfigureCommand} builds it)");
            return l;
        }
    }
}
