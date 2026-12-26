using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SecondFace.Game.Sound
{
    /// <summary>
    /// The game's recordings (DESIGN_UNITY §7), held by <see cref="SecondFace.Game.World.WorldAssets"/> so a build carries
    /// them. Holding one costs nothing: the beds, loops and music are not loaded with it (their import has no preload) but
    /// when first wanted. Built by Second Face/Build sounds (Editor/Build/SoundBuild.cs) from Assets/SecondFace/Sounds.
    /// </summary>
    [CreateAssetMenu(menuName = "Second Face/Sound set")]
    public sealed class SoundSet : ScriptableObject
    {
        public AudioClip[] Clips = Array.Empty<AudioClip>();

        private static readonly AudioClip[] None = Array.Empty<AudioClip>();
        private Dictionary<string, AudioClip[]> _takes;

        /// <summary>The recordings of a name as the table writes it: one ("ui_open"), or every numbered take of it
        /// ("step_wood_": step_wood_1, step_wood_2...). Empty when there is none.</summary>
        public AudioClip[] Takes(string name)
        {
            if (string.IsNullOrEmpty(name)) return None;
            if (_takes == null)
            {
                _takes = new Dictionary<string, AudioClip[]>();
                foreach (var g in Clips.Where(c => c != null).GroupBy(c => Family(c.name)))
                {
                    if (g.Key != null) _takes[g.Key] = g.OrderBy(c => c.name, StringComparer.Ordinal).ToArray();
                    foreach (var c in g) _takes[c.name] = new[] { c };
                }
            }
            return _takes.TryGetValue(name, out var t) ? t : None;
        }

        public AudioClip One(string name) { var t = Takes(name); return t.Length > 0 ? t[0] : null; }

        /// <summary>The name a numbered take goes by ("shot_rifle_2": "shot_rifle_"); null for one without a number.</summary>
        public static string Family(string clip)
        {
            var cut = clip.LastIndexOf('_') + 1;
            return cut > 0 && cut < clip.Length && clip.Skip(cut).All(char.IsDigit) ? clip.Substring(0, cut) : null;
        }

        private void OnEnable() => _takes = null;
    }
}
