using System.Collections.Generic;
using System.Linq;
using SecondFace.Game.Sound;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The game's recordings (Assets/SecondFace/Sounds, their sources and licences in docs/CREDITS_AUDIO.md): imported by
    /// what each is for (<see cref="SoundImport"/>) and named by one <see cref="SoundSet"/> that the world's assets hold, so
    /// a build carries them.
    /// </summary>
    public static class SoundBuild
    {
        public const string Dir = "Assets/SecondFace/Sounds";
        public const string SetPath = Dir + "/SoundSet.asset";

        [MenuItem("Second Face/Build sounds")]
        public static SoundSet Build()
        {
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { Dir }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>(SetPath);
            var fresh = set == null;
            if (fresh) set = ScriptableObject.CreateInstance<SoundSet>();
            set.Clips = clips;
            if (fresh) AssetDatabase.CreateAsset(set, SetPath); else EditorUtility.SetDirty(set);
            var world = AssetDatabase.LoadAssetAtPath<WorldAssets>(WorldAssetsBuild.AssetPath);
            if (world != null && world.Sounds != set) { world.Sounds = set; EditorUtility.SetDirty(world); }
            AssetDatabase.SaveAssets();
            Debug.Log($"SoundBuild: {clips.Length} recordings");
            return set;
        }

        /// <summary>How each recording comes in, by its name: the score is streamed from storage; the beds and loops stay
        /// compressed in memory and are brought in when wanted; everything short is unpacked and ready, in one channel, since
        /// the game places it in the world itself.</summary>
        public static (AudioClipLoadType Load, AudioCompressionFormat Format, float Quality, bool Mono, bool Preload) Rule(string name)
        {
            if (name.StartsWith("mus_")) return (AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.5f, false, false);
            if (name.StartsWith("bed_")) return (AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.4f, false, false);
            if (name.StartsWith("loop_")) return (AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.4f, true, false);
            if (name.StartsWith("spot_") || name.StartsWith("sting_")) return (AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, 0.45f, name.StartsWith("spot_"), true);
            return (AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 1f, true, true);
        }
    }

    /// <summary>The import settings of the recordings, by <see cref="SoundBuild.Rule"/>.</summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        /// <summary>Bump when the rules change: Unity imports the recordings again only on a new version.</summary>
        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(SoundBuild.Dir + "/")) return;
            var a = (AudioImporter)assetImporter;
            var r = SoundBuild.Rule(System.IO.Path.GetFileNameWithoutExtension(assetPath));
            a.forceToMono = r.Mono;
            a.loadInBackground = !r.Preload;
            var s = a.defaultSampleSettings;
            s.loadType = r.Load; s.compressionFormat = r.Format; s.quality = r.Quality;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = r.Preload;
            a.defaultSampleSettings = s;
        }
    }
}
