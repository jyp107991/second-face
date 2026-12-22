using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Stats;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The game is started again and again, from the app's scene through the title and a new person to a walk begun: no start stands
    /// still. (3 of 65 starts in the tests of 2026-12-22 took 134 to 373 s in what looked like one frame, where the others took 4 to 6;
    /// a player would take the app for dead.) `test-results/starts.csv` holds each start's time and its longest frame; the log says
    /// what each step took (<see cref="Bootstrap"/>) and where a long frame was.
    /// </summary>
    [Category("Heavy")]
    public class StartsTests : IPrebuildSetup
    {
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp() { yield return BootTests.Clear(); }

        private const int Starts = 75;
        /// <summary>The longest one frame may be (s): a shared machine with no graphics card draws the first ones slowly.</summary>
        private const float Longest = 30f;

        [UnityTest, Timeout(9000000)]
        public IEnumerator NoStartStandsStill()
        {
            var dir = Path.Combine(Application.temporaryCachePath, "starts-saves");
            var rows = new List<string>(); var wrong = new List<string>();
            var results = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(results);
            for (var n = 0; n < Starts; n++)
            {
                yield return BootTests.Clear();
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Bootstrap.MakeSession = () => new Session(new SecondFace.Core.Save.DirectoryBackend(dir));
                Walkabout.StartAt = "shale";
                float t0 = Time.realtimeSinceStartup, at = t0, longest = 0f; var where = "";
                void Tick(string step) { var now = Time.realtimeSinceStartup; if (now - at > longest) { longest = now - at; where = step; } at = now; }
                SceneManager.LoadScene("Boot");
                yield return null; Tick("the scene");
                var boot = Object.FindAnyObjectByType<Bootstrap>();
                while (Time.realtimeSinceStartup - t0 < 900f && boot.Title == null) { yield return null; Tick("to the title"); }
                Assert.That(boot.Title, Is.Not.Null, "the title");
                for (var i = 0; i < 2; i++) { yield return null; Tick("the title"); }
                BootTests.Press(boot.Title.NewButton); Tick("creation opened");
                var creation = boot.UI.Top as CreationScreen;
                for (var i = 0; i < 3; i++) { yield return null; Tick("creation"); }
                var origins = Creation.Origins();
                BootTests.Press(creation.Content.Q<Button>("origin-" + origins[n % origins.Count].Id)); Tick("an origin chosen");
                yield return null; Tick("the origin's face");
                creation.Content.Q<TextField>("name").value = "Ash Corran";
                Assert.That(creation.Finish(), Is.True); Tick("the walk begun");
                while (Time.realtimeSinceStartup - t0 < 900f && (boot.Stage == null || boot.Stage.World == null || !boot.Stage.World.Ready)) { yield return null; Tick("the world read"); }
                for (var i = 0; i < 5; i++) { yield return null; Tick("the world begun"); }
                // (every third start is left standing in the whole town, the next one made as that town goes: the slow ones came after such a game)
                if (n % 3 == 0) while (Time.realtimeSinceStartup - t0 < 900f && !(boot.Walkabout.Ready && boot.Walkabout.Placed)) { yield return null; Tick("the town"); }
                var row = $"{n + 1},{origins[n % origins.Count].Id},{at - t0:0.0},{longest:0.0},{where}";
                rows.Add(row);
                File.WriteAllText(Path.Combine(results, "starts.csv"), "start,origin,seconds,longest_frame,where\n" + string.Join("\n", rows) + "\n");
                if (longest > Longest) { wrong.Add(row); Debug.LogWarning("StartsTests: stood still: " + row); }
            }
            Assert.That(wrong, Is.Empty, "starts that stood still (start, origin, seconds, longest frame, where):\n" + string.Join("\n", wrong));
        }
    }
}
