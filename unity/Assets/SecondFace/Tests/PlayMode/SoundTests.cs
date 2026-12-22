using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Save;
using SecondFace.Core.Sound;
using SecondFace.Game.Sound;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The sound player over recordings made here (a tone each), without a world: what it plays, at what level.</summary>
    public class SoundTests
    {
        private GameObject _root;

        private static AudioClip Tone(string name, float seconds)
        {
            var c = AudioClip.Create(name, (int)(seconds * 22050), 1, 22050, false);
            c.SetData(Enumerable.Range(0, (int)(seconds * 22050)).Select(i => Mathf.Sin(i * 0.1f) * 0.2f).ToArray(), 0);
            return c;
        }

        private static SoundsDef Table()
        {
            var d = new SoundsDef();
            d.Moods["explore"] = new MoodDef();
            d.Moments["tap"] = "ui_tap_"; d.Moments["open"] = "ui_open";
            return d;
        }

        private SoundService Make(SoundsDef d, Settings s, params string[] clips)
        {
            _root = new GameObject("root");
            var set = ScriptableObject.CreateInstance<SoundSet>();
            set.Clips = clips.Select(c => Tone(c, 0.4f)).ToArray();
            var sound = SoundService.Create(_root.transform, set, d, 7);
            sound.Settings = () => s;
            return sound;
        }

        [TearDown] public void Down() { if (_root != null) Object.DestroyImmediate(_root); }

        [Test]
        public void ANumberedTakeIsFoundByItsFamily()
        {
            var set = ScriptableObject.CreateInstance<SoundSet>();
            set.Clips = new[] { Tone("step_wood_2", 0.1f), Tone("step_wood_1", 0.1f), Tone("ui_open", 0.1f) };
            Assert.That(set.Takes("step_wood_").Select(c => c.name), Is.EqualTo(new[] { "step_wood_1", "step_wood_2" }));
            Assert.That(set.Takes("step_wood_2").Length, Is.EqualTo(1));
            Assert.That(set.One("ui_open").name, Is.EqualTo("ui_open"));
            Assert.That(set.Takes("nothing"), Is.Empty);
            Assert.That(set.One(null), Is.Null);
        }

        [UnityTest]
        public IEnumerator OnePairOfEarsAndNoRecordingIsNoSound()
        {
            var camera = new GameObject("camera").AddComponent<AudioListener>();
            var s = Make(Table(), new Settings(), "ui_tap_1", "ui_tap_2");
            yield return null;
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled), Is.EqualTo(1));
            Assert.That(camera.enabled, Is.False);
            s.Moment("open"); s.Moment("not a moment"); s.Play("nothing_", Vector3.zero);
            Assert.That(s.Last, Is.Null);
            s.Moment("tap");
            Assert.That(s.Last, Does.StartWith("ui_tap_"));
            Object.DestroyImmediate(camera.gameObject);
        }

        [UnityTest]
        public IEnumerator AShotTooFarOffIsNotHeardAndTheVoicesAreBounded()
        {
            var s = Make(Table(), new Settings(), "shot_rifle_1");
            yield return null;
            s.Play("shot_rifle_", new Vector3(500f, 0f, 0f));
            Assert.That(s.Last, Is.Null, "out of earshot");
            for (var i = 0; i < SoundService.Voices * 3; i++) s.Play("shot_rifle_", new Vector3(i % 5, 0f, 1f));
            Assert.That(_root.GetComponentsInChildren<AudioSource>().Count(a => a.isPlaying), Is.LessThanOrEqualTo(SoundService.Voices));
        }

        [Test]
        public void AVolumeOfNothingIsSilentAndAFullOneIsUnity()
        {
            Assert.That(SoundService.Gain(0f), Is.EqualTo(0f));
            Assert.That(SoundService.Gain(1f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(SoundService.Gain(0.5f), Is.InRange(0.1f, 0.2f), "18 dB down half way");
        }

        [Test]
        public void EveryNameInTheGamesTableHasARecording()
        {
            var set = Resources.FindObjectsOfTypeAll<SecondFace.Game.World.WorldAssets>().Select(w => w.Sounds).FirstOrDefault(x => x != null);
#if UNITY_EDITOR
            set ??= UnityEditor.AssetDatabase.LoadAssetAtPath<SoundSet>("Assets/SecondFace/Sounds/SoundSet.asset");
#endif
            Assert.That(set, Is.Not.Null, "Second Face/Build sounds");
            UiTests.Content();
            Assert.That(Registry.Sounds.Names().Distinct().Where(n => set.Takes(n).Length == 0), Is.Empty);
        }
    }
}
