using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using SecondFace.Game.People;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The fight's stance curves (<see cref="StanceWidth"/>, RF) from the build's own playback. Each clip RF covers carries a
    /// "stance_width" block in its sidecar (Combat/Motion/&lt;clip&gt;.json: tn, wL, wR, w; B79's definition), which
    /// <see cref="CombatImportPostprocessor.Stance"/> turns into the clip's Animator curves. The block is data the build derives,
    /// never typed: it is the clip's actor as this build plays it, so it is written again whenever that playback can change (a
    /// clip's bytes, its configuration, TakeStance's rule). Three steps, in this order, after the clips are configured
    /// (<see cref="MotionImportPostprocessor.ConfigureAll"/>) and before the fight's facts are baked
    /// (<see cref="CombatAnimatorBuild.RefreshFacts"/>):
    /// <list type="number">
    /// <item><see cref="Capture"/> (editor): every covered clip played on its own actor exactly as the turn bake plays it
    /// (<see cref="CombatAnimatorBuild.BakeTurnAt"/>: the clip file's own avatar, no controller, no root motion, Foot IK off, a
    /// manual graph sampled at n = round(length x frame rate) + 1 even keys), its hips, hip joints and ankles in the actor's root
    /// frame and its humanScale written to <see cref="CaptureFile"/> (floats round-trip exact, culture-invariant).</item>
    /// <item>tools/unity/motion/stance_sidecar.py (no editor): the blocks computed from the capture by B79's definition and
    /// written into the sidecars, each replacing the clip's old block and keeping every other byte of the sidecar.</item>
    /// <item><see cref="Reimport"/> (editor): the check that every clip plays its new block. A sidecar is an input of its clip's
    /// import (<see cref="CombatImportPostprocessor"/>, version 10), so the refresh as the editor starts has already imported again
    /// each clip whose sidecar the writer changed, and none should be left; a clip whose imported curves are still not its
    /// sidecar's is imported again (forced), and none may differ after.</item>
    /// </list>
    /// The capture reads bones only: the stance curves do not move them (StanceWidth, a component, is off on the bare actor),
    /// so a second capture after the reimport is the same and the writer then changes nothing (the build's fixed point).
    /// </summary>
    public static class StanceWidthBuild
    {
        public const string Block = "stance_width";
        /// <summary>The capture, under the project folder (unity/test-results/: not committed).</summary>
        public const string CaptureFile = "test-results/stance_capture.json";
        public const string Schema = "stance_capture.v1";

        private static readonly (string Name, HumanBodyBones Bone)[] Read =
        {
            ("Hips", HumanBodyBones.Hips), ("LeftUpperLeg", HumanBodyBones.LeftUpperLeg), ("RightUpperLeg", HumanBodyBones.RightUpperLeg),
            ("LeftFoot", HumanBodyBones.LeftFoot), ("RightFoot", HumanBodyBones.RightFoot),
        };

        private static string Norm(string p) => p.Replace('\\', '/');

        /// <summary>Every fight clip, in ordinal order of its path.</summary>
        public static List<string> Clips() => Directory.GetFiles(CombatImportPostprocessor.MotionDir, "*.fbx").Select(Norm)
            .OrderBy(p => p, StringComparer.Ordinal).ToList();

        /// <summary>The clip's sidecar's stance block, or null.</summary>
        public static JObject BlockOf(string fbx)
        {
            var json = Path.ChangeExtension(fbx, ".json");
            return File.Exists(json) ? JObject.Parse(File.ReadAllText(json))[Block] as JObject : null;
        }

        /// <summary>The clips RF covers: those whose sidecar carries the block (B79's scope).</summary>
        public static List<string> Scope() => Clips().Where(p => BlockOf(p) != null).ToList();

        private static AnimationClip ClipAt(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));

        private static string Sha256(string path)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }

        private static string F(float x)
        {
            if (float.IsNaN(x) || float.IsInfinity(x)) throw new InvalidDataException("StanceWidthBuild: a sample is not a number");
            return x.ToString("G9", CultureInfo.InvariantCulture);
        }

        /// <summary>One clip on its own actor, as <see cref="CombatAnimatorBuild.BakeTurnAt"/> plays it: the bones of
        /// <see cref="Read"/> in the actor's root frame at each of the n keys (key i at i/(n-1) of the clip, the last held
        /// 1e-4 s inside its end), and the actor's humanScale. Null without a clip, a model or a human avatar.</summary>
        public static Vector3[,] Sample(string path, AnimationClip clip, out float humanScale, out int n)
        {
            humanScale = 0f; n = 0;
            var own = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (clip == null || own == null || !own.isHuman || model == null) return null;
            var actor = Object.Instantiate(model); actor.hideFlags = HideFlags.HideAndDontSave;
            PlayableGraph g = default;
            try
            {
                foreach (var mb in actor.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                var a = actor.GetComponentInChildren<Animator>();
                if (a == null) a = actor.AddComponent<Animator>();
                a.avatar = own;
                a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true;
                actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                a.Rebind();
                g = PlayableGraph.Create("stance capture"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(g, "o", a);
                var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f);
                o.SetSourcePlayable(cp); g.Play();
                humanScale = a.humanScale;
                n = Mathf.Max(2, Mathf.RoundToInt(clip.length * clip.frameRate) + 1);
                var bones = Read.Select(r => a.GetBoneTransform(r.Bone)).ToArray();
                if (bones.Any(b => b == null)) return null;
                var s = new Vector3[n, Read.Length];
                for (var i = 0; i < n; i++)
                {
                    var t = i / (float)(n - 1);
                    var time = Mathf.Min(t * clip.length, clip.length - 1e-4f);
                    cp.SetTime(time); cp.SetDone(false); g.Evaluate(0f);
                    for (var j = 0; j < bones.Length; j++) s[i, j] = a.transform.InverseTransformPoint(bones[j].position);
                }
                return s;
            }
            finally
            {
                if (g.IsValid()) g.Destroy();
                Object.DestroyImmediate(actor);
            }
        }

        /// <summary>For the command line (tools/unity/editor.sh run): the capture of every clip in <see cref="Scope"/>; throws
        /// (the run fails) if a clip cannot be played on its own actor.</summary>
        public static void Capture()
        {
            var scope = Scope();
            var sb = new StringBuilder();
            sb.Append("{\"schema\": \"").Append(Schema).Append("\", \"unity\": \"").Append(Application.unityVersion).Append("\", \"clips\": [");
            var keys = 0;
            for (var c = 0; c < scope.Count; c++)
            {
                var path = scope[c];
                var clip = ClipAt(path);
                var s = Sample(path, clip, out var hs, out var n);
                if (s == null) throw new InvalidDataException($"StanceWidthBuild: {path}: no clip, model or human avatar to play");
                keys += n;
                sb.Append(c == 0 ? "\n" : ",\n");
                sb.Append("{\"name\": \"").Append(Path.GetFileNameWithoutExtension(path)).Append("\", \"path\": \"").Append(path)
                  .Append("\", \"fbx_sha256\": \"").Append(Sha256(path)).Append("\", \"meta_sha256\": \"").Append(Sha256(path + ".meta"))
                  .Append("\", \"frameRate\": ").Append(F(clip.frameRate)).Append(", \"length\": ").Append(F(clip.length))
                  .Append(", \"n\": ").Append(n.ToString(CultureInfo.InvariantCulture)).Append(", \"humanScale\": ").Append(F(hs));
                for (var j = 0; j < Read.Length; j++)
                {
                    sb.Append(", \"").Append(Read[j].Name).Append("\": [");
                    for (var i = 0; i < n; i++)
                    {
                        var v = s[i, j];
                        sb.Append(i == 0 ? "[" : ", [").Append(F(v.x)).Append(", ").Append(F(v.y)).Append(", ").Append(F(v.z)).Append(']');
                    }
                    sb.Append(']');
                }
                sb.Append('}');
            }
            sb.Append("\n]}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(CaptureFile));
            var tmp = CaptureFile + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(CaptureFile)) File.Replace(tmp, CaptureFile, null); else File.Move(tmp, CaptureFile);
            Debug.Log($"StanceWidthBuild: captured {scope.Count} clips, {keys} keys, into {CaptureFile} (sha256 {Sha256(CaptureFile)})");
        }

        /// <summary>The clip's imported stance curves are its sidecar's block as <see cref="CombatImportPostprocessor.Stance"/> sets
        /// them (each key at tn x the clip's length, its value as a float; within 1e-6), or neither has any. False with the reason.</summary>
        public static bool CurvesMatch(string path, out string why)
        {
            why = null;
            var clip = ClipAt(path);
            if (clip == null) { why = "no clip"; return false; }
            AnimationCurve Curve(string p) => AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), p));
            var names = new[] { StanceWidth.OnParam, StanceWidth.LeftParam, StanceWidth.RightParam, StanceWidth.WeightParam };
            var curves = names.Select(Curve).ToArray();
            var block = BlockOf(path);
            if (block == null)
            {
                if (curves.Any(cv => cv != null)) { why = "stance curves on the clip, no block in its sidecar"; return false; }
                return true;
            }
            if (curves.Any(cv => cv == null)) { why = "a block in the sidecar, no stance curves on the clip"; return false; }
            var tn = (JArray)block["tn"];
            var len = clip.length;
            var t = tn.Select(x => (float)x * len).ToArray();
            var want = new[] { null, (JArray)block["wL"], (JArray)block["wR"], (JArray)block["w"] };
            for (var k = 1; k < names.Length; k++)
            {
                var cv = curves[k];
                if (cv.length != t.Length) { why = $"{names[k]}: {cv.length} keys, the block {t.Length}"; return false; }
                for (var i = 0; i < t.Length; i++)
                {
                    var key = cv.keys[i];
                    if (Mathf.Abs(key.time - t[i]) > 1e-6f || Mathf.Abs(key.value - (float)want[k][i]) > 1e-6f)
                    { why = $"{names[k]} key {i}: ({key.time:R}, {key.value:R}) on the clip, ({t[i]:R}, {(float)want[k][i]:R}) in the block"; return false; }
                }
            }
            var on = curves[0];
            if (on.length < 1 || on.keys.Any(k => Mathf.Abs(k.value - 1f) > 1e-6f)) { why = $"{StanceWidth.OnParam} is not 1 throughout"; return false; }
            return true;
        }

        /// <summary>For the command line: every fight clip whose imported stance curves are not its sidecar's is imported again
        /// (forced, in one batch); throws if any still differs after. Returns how many were imported again: 0 when the refresh
        /// imported each changed sidecar's clip again, as an input of its import (<see cref="CombatImportPostprocessor"/>, version
        /// 10); more only where that did not happen, which the log line counts.</summary>
        public static int Reimport()
        {
            var again = Clips().Where(p => !CurvesMatch(p, out _)).ToList();
            AssetDatabase.StartAssetEditing();
            try { foreach (var path in again) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); }
            finally { AssetDatabase.StopAssetEditing(); }
            var still = new List<string>();
            foreach (var path in Clips())
                if (!CurvesMatch(path, out var why)) still.Add($"{path}: {why}");
            Debug.Log($"StanceWidthBuild: imported again {again.Count} clips whose stance curves were not their sidecars'; " +
                      $"{Scope().Count} clips carry the curves; {still.Count} differ after");
            if (still.Count > 0) throw new InvalidDataException("StanceWidthBuild: stance curves still not their sidecars': " + string.Join("; ", still.Take(10)));
            return again.Count;
        }
    }
}
