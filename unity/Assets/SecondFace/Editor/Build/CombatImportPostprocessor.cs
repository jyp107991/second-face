using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// How the fight's staged assets import (COMBAT.md A1–A8; the staging's tools/unity/combat/stage_combat.py copies them in):
    /// <list type="bullet">
    /// <item>Clips (Combat/Motion/*.fbx): Humanoid, the avatar from the clip's own skeleton in its bind pose (the converters'
    /// true T-pose at frame 0, outside the take), the whole take, looping as the sidecar says, root motion by Core
    /// <see cref="CombatMotion.Clip"/> (the step rule, docs/COMBAT.md, by the measured table tools/unity/motion/root_motion_steps.json): a clip whose travel is applied keeps it as root motion
    /// (the game's fighter applies it through the agent), the rest bake it into the pose and play in place; the height
    /// baked from the feet for a standing clip, as captured for a crouch, a get-up or a fall; the body's turn kept in the
    /// pose from its facing as the clip starts (a hook's hips, a throw's wind-up), extracted for a get-up whose turn the
    /// body takes, dropped for a stumble that spins on its capture.</item>
    /// <item>Weapons (Combat/Weapons/&lt;name&gt;/): the model in metres with its axis conversion baked (its nulls, grip_main
    /// at the origin, grip_off, muzzle, tip, where the sidecar says), materials remapped by name to the build's lore
    /// materials (CombatAnimatorBuild); maps as URP Lit takes them (normal maps as normal maps, the mask linear: R metallic,
    /// G occlusion, A smoothness), 1024 px for long guns and 512 otherwise, as staged.</item>
    /// </list>
    /// The motion's own postprocessor (Assets/SecondFace/Motion) is not used for these: the fight's clips are another
    /// folder with their own rules, and the people's locomotion stays exactly as it was.
    /// </summary>
    public sealed class CombatImportPostprocessor : AssetPostprocessor
    {
        /// <summary>Bump when the rules below change (Unity reimports only on a new version); also when Core's table of the clips'
        /// root motion changes (4: 2026-12-02, root motion by step events; 6: 2026-12-19, step_fwd_u_7717 applied: the stand_f landing
        /// moved its min-residual choice; 7: 2026-12-19, step_fwd_u_7717 baked again: the B67 plant landing moved it back; 8: 2026-12-19, step_fwd_u_7717
        /// applied again: each residual read under its own import, Apply 10.5 against Bake 10.9).</summary>
        public override uint GetVersion() => 10;   // 9: RF's stance curves (B107): every clip again, with them (on the imported clip);
                                                   // 10: each clip's sidecar an input of its import (Sidecar): every clip again, to declare it

        public const string MotionDir = CombatMotion.Folder + "/";
        public const string WeaponDir = CombatMotion.WeaponFolder + "/";

        private bool IsClip => assetPath.StartsWith(MotionDir) && assetPath.EndsWith(".fbx");
        private bool IsWeapon => assetPath.StartsWith(WeaponDir) && assetPath.EndsWith(".fbx");
        private bool IsWeaponMap => assetPath.StartsWith(WeaponDir) && (assetPath.EndsWith(".png") || assetPath.EndsWith(".jpg"));

        private static readonly string[] LongGuns = { "rifle_auto", "rifle_bolt", "shotgun_sawn" };

        /// <summary>The clip's sidecar (Combat/Motion/&lt;clip&gt;.json: its loop, its root basis, RF's stance block), or null if it has
        /// none. Every read of it during the clip's import comes through here, and each read declares the sidecar an input of that
        /// import (<see cref="AssetPostprocessor.context"/>, AssetImporters.AssetImportContext.DependsOnSourceAsset: Unity 6000.3
        /// Scripting API, "AssetPostprocessor.context" and "AssetImportContext.DependsOnSourceAsset"; the editor's own
        /// UnityEditor.CoreModule.xml: "Allows you to specify that an Asset depends directly on the source file of another Asset").
        /// So Unity imports the clip again whenever its sidecar's bytes change, at the next refresh, with no forced import, and no
        /// Library imported before (a cached one on CI) keeps a clip's loop, root basis or stance curves from an older sidecar:
        /// until version 10 a sidecar was not an import input, and a changed one played its old values until the clip itself
        /// changed. A clip with no sidecar reads none and declares none (every fight clip has one).</summary>
        private JObject Sidecar()
        {
            var json = Path.ChangeExtension(assetPath, ".json");
            if (!File.Exists(json)) return null;
            context.DependsOnSourceAsset(json);
            return JObject.Parse(File.ReadAllText(json));
        }

        private void OnPreprocessModel()
        {
            var imp = (ModelImporter)assetImporter;
            if (IsClip)
            {
                // the avatar's configuration from the file's own T-pose whenever its bytes change, the explicit mapping and the
                // T-pose stood as the actor stands in the take, as the everyday motion's (MotionImportPostprocessor.Prepare,
                // Configure; combat set v4 README §1: every v4 meta stores no configuration and no mapping)
                var first = MotionImportPostprocessor.Prepare(imp, assetPath);
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = !first;
                imp.animationCompression = ModelImporterAnimationCompression.Optimal;
                imp.animationRotationError = 0.3f; imp.animationPositionError = 0.3f;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.isReadable = false;
                imp.resampleCurves = true;
                imp.importBlendShapes = false;
            }
            else if (IsWeapon)
            {
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.useFileScale = true;
                imp.globalScale = 1f;
                imp.bakeAxisConversion = true;
                imp.importBlendShapes = false;
                imp.importCameras = false; imp.importLights = false;
                imp.addCollider = false;
                imp.isReadable = false;
                imp.meshCompression = ModelImporterMeshCompression.Medium;
                imp.importNormals = ModelImporterNormals.Import;
                imp.importTangents = ModelImporterTangents.CalculateMikk;
                // (materials by name: CombatAnimatorBuild remaps each to its lore material)
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!IsClip) return;
            var imp = (ModelImporter)assetImporter;
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var side = Sidecar();
            var loop = side?.Value<bool?>("loop") ?? false;
            var clip = CombatMotion.Clip(name);
            var defaults = imp.defaultClipAnimations;
            var clips = imp.clipAnimations != null && imp.clipAnimations.Length > 0 ? imp.clipAnimations : defaults;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                // the whole take, every time (a range kept in a .meta from an older export would cut it)
                if (defaults != null)
                    foreach (var d in defaults)
                        if (d.takeName == c.takeName || defaults.Length == 1) { c.firstFrame = d.firstFrame; c.lastFrame = d.lastFrame; break; }
                Settings(c, loop, clip, MotionImportPostprocessor.Seated(imp), TakeBasis(side));
            }
            imp.clipAnimations = clips;
        }

        /// <summary>
        /// RF's curves (<see cref="StanceWidth"/>; B79 rulings (1)-(4), B107) from the sidecar's "stance_width" block, as Animator curves on
        /// the imported clip: "StanceL"/"StanceR", the clip's actor's ankle across its own level hip line from the hips' middle over its
        /// own humanScale at each key (Unity's own-actor playback, B79); "StanceW", the rule's weight at the key from the actor's own
        /// hips height over its humanScale (1 at 35.3 cm and above, 0 at 30.6 and below, linear between: B79 (1)); "StanceOn", 1
        /// throughout. Linear between keys. Each key at its normalised time times the clip's own length as Unity imported it, so the
        /// last key is the clip's own end and the clip keeps its length, its stop and every fact baked from it (B107 q107: curves
        /// given to the importer in normalised time end at the take's frame span, one float step past two clips' own end, and
        /// lengthened them). Nothing goes into the .meta. A sidecar without the block adds none.
        /// </summary>
        public static void Stance(AnimationClip clip, JObject side)
        {
            if (clip != null && side?["stance_width"] is JObject st && st["tn"] is JArray tn && tn.Count >= 2)
            {
                var len = clip.length;
                var t = tn.Select(x => (float)x * len).ToArray();
                AnimationCurve Of(string key)
                {
                    var v = ((JArray)st[key]).Select(x => (float)x).ToArray();
                    var cv = new AnimationCurve(t.Select((ti, i) => new Keyframe(ti, v[i])).ToArray());
                    for (var i = 0; i < cv.length; i++)
                    {
                        AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.Linear);
                        AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.Linear);
                    }
                    return cv;
                }
                void Set(string name, AnimationCurve cv) => AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), name), cv);
                Set(StanceWidth.OnParam, AnimationCurve.Constant(t[0], t[t.Length - 1], 1f));
                Set(StanceWidth.LeftParam, Of("wL"));
                Set(StanceWidth.RightParam, Of("wR"));
                Set(StanceWidth.WeightParam, Of("w"));
            }
        }

        /// <summary>A clip's settings from the table (also what the build's tests check the imported clips against).</summary>
        /// <summary>The height: the take's own over its floor (its T-pose stood on that floor: TakeStance), never "from the
        /// feet", which Unity reads at the take's first key; a seated take with no standing stance (<paramref name="seated"/>:
        /// its T-pose kept) the table's (a crouch, a get-up as captured; otherwise from its first key's feet, as before).</summary>
        public static bool FromFeet(MotionClip clip, bool seated) => seated && (clip == null || clip.Y == RootY.Feet);

        /// <summary>A clip written in its take's frame (its json's "root_basis": "take", combat set v4.1): a chain's clips share
        /// one frame, so each is stood where the take stood it, based upon Original. Based upon the body orientation and the
        /// centre of mass, Unity stands every clip at its own first key, and a chain cut from one take parts at its joins (CMU
        /// 79_96's raise into its own aim: 17.9 / 10.9 cm and 42°; v4.1 README §1).</summary>
        public static bool TakeBasis(JObject side) => side?.Value<string>("root_basis") == "take";

        public static void Settings(ModelImporterClipAnimation c, bool loop, MotionClip clip, bool seated, bool takeBasis = false)
        {
            var apply = clip != null && clip.XZ == RootXZ.Apply;
            var feet = FromFeet(clip, seated);
            var turn = clip != null && (clip.Turn || clip.DropTurn);
            c.loopTime = loop; c.loopPose = loop;
            c.lockRootRotation = !turn; c.keepOriginalOrientation = takeBasis;
            c.lockRootPositionXZ = !apply; c.keepOriginalPositionXZ = takeBasis;
            c.lockRootHeightY = true; c.keepOriginalPositionY = !feet; c.heightFromFeet = feet;
        }

        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!IsClip || clip == null) return;
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var side = Sidecar();
            var loop = side?.Value<bool?>("loop") ?? false;
            var take = TakeBasis(side);
            var m = CombatMotion.Clip(name);
            var s = AnimationUtility.GetAnimationClipSettings(clip);
            var apply = m != null && m.XZ == RootXZ.Apply;
            var feet = FromFeet(m, MotionImportPostprocessor.Seated((ModelImporter)assetImporter));
            var turn = m != null && (m.Turn || m.DropTurn);
            s.loopTime = loop; s.loopBlend = loop;
            s.loopBlendOrientation = !turn; s.keepOriginalOrientation = take;
            s.loopBlendPositionXZ = !apply; s.keepOriginalPositionXZ = take;
            s.loopBlendPositionY = true; s.keepOriginalPositionY = !feet; s.heightFromFeet = feet;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            Stance(clip, side);
        }

        private void OnPreprocessTexture()
        {
            if (!IsWeaponMap) return;
            var imp = (TextureImporter)assetImporter;
            var file = Path.GetFileNameWithoutExtension(assetPath);
            var weapon = Path.GetFileName(Path.GetDirectoryName(assetPath));
            imp.mipmapEnabled = true;
            imp.maxTextureSize = LongGuns.Contains(weapon) ? 1024 : 512;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.wrapMode = TextureWrapMode.Repeat;
            if (file.EndsWith("_Normal")) { imp.textureType = TextureImporterType.NormalMap; imp.sRGBTexture = false; }
            else if (file.EndsWith("_Mask")) { imp.textureType = TextureImporterType.Default; imp.sRGBTexture = false; imp.alphaSource = TextureImporterAlphaSource.FromInput; }
            else
            {
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = true;
                // (the bottle's glass carries its alpha in its base map)
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = assetPath.EndsWith(".png");
            }
        }

        /// <summary>The people's controller built again (LocomotionBuild clears every layer): the fight's layers put back
        /// on it, once the import is done.</summary>
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!imported.Contains(LocomotionBuild.ControllerPath)) return;
            EditorApplication.delayCall += () =>
            {
                var ctl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(LocomotionBuild.ControllerPath);
                if (ctl != null && !CombatAnimatorBuild.HasLayers(ctl) && CombatAnimatorBuild.ClipsImported()) CombatAnimatorBuild.AddLayers(ctl, false);
            };
        }
    }
}
