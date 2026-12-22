using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Quest;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SecondFace.Tests
{
    /// <summary>
    /// A long play (docs/QA.md, pass two: memory over time). The same round again and again (four places far apart, a talk, every page
    /// opened, a save and a load) and back to where it began, at the same hour: what the game holds after a round is what it held
    /// after the one before. What grows with every round is a leak, and a phone that is played for an evening pays for it.
    /// <para><c>test-results/long_play.csv</c>: after each round, how many of each kind of thing are held and the memory; then what grew
    /// with every round, by name.</para>
    /// </summary>
    public class LongPlayTests : IPrebuildSetup
    {
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp() { yield return BootTests.Clear(); }

        /// <summary>The first round fills the game's pools and stores, the rest are compared.</summary>
        private const int Rounds = 4;
        private static readonly string[] Home = { "shale" }, Way = { "rc_fourways", "hc_terrace", "orchard", "wheel", "overpass", "md_lantern" };

        private static float Now => Time.realtimeSinceStartup;

        private sealed class Held
        {
            public readonly Dictionary<string, int> Kinds = new();
            public readonly Dictionary<string, int> Names = new();
            public double Mb, Managed, Graphics;
        }

        [UnityTest, Timeout(9000000)]
        public IEnumerator TheGameHoldsNoMoreAfterEveryRound()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout; var g = walk.Game;
            g.Flags["kn_free_to_leave"] = true;
            var way = Way.Where(m => walk.PlaceOf(m) != null).Take(4).ToList();
            Assert.That(way.Count, Is.GreaterThanOrEqualTo(3), "places to go round");
            var rounds = new List<Held>(); var rows = new List<string>();
            for (var round = 0; round < Rounds; round++)
            {
                foreach (var to in way.Concat(Home))
                {
                    yield return Go(boot, to);
                    yield return Pages(boot, round);
                }
                Assert.That(boot.Save("slot1"), Is.Not.Null, "saved");
                Assert.That(boot.Load("slot1"), Is.True, "loaded");
                yield return Stand(boot, "after the load");
                // the same place at the same hour: the same people about
                walk = boot.Walkabout;
                walk.Stage.Clock.SetHour(13); walk.Game.Minutes = walk.Stage.Clock.Minutes;
                var t = Now;
                while (Now - t < 20f) { Hush(boot); yield return null; }
                yield return Resources.UnloadUnusedAssets();
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                yield return null;
                var held = Count(); rounds.Add(held);
                rows.Add(string.Join(",", "round", round + 1, held.Mb.ToString("0.0", CultureInfo.InvariantCulture), held.Managed.ToString("0.0", CultureInfo.InvariantCulture), held.Graphics.ToString("0.0", CultureInfo.InvariantCulture),
                    string.Join(";", held.Kinds.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key} {k.Value}"))));
                Write(rows);
            }

            // what grew with every round after the first
            var wrong = new List<string>();
            foreach (var name in rounds[^1].Names.Keys)
            {
                var n = rounds.Select(r => r.Names.TryGetValue(name, out var c) ? c : 0).ToArray();
                if (Enumerable.Range(2, Rounds - 2).All(i => n[i] > n[i - 1])) rows.Add(string.Join(",", "grows", "\"" + name.Replace("\"", "'") + "\"", string.Join(" ", n)));
            }
            Write(rows);
            foreach (var kind in rounds[^1].Kinds.Keys)
            {
                var n = rounds.Select(r => r.Kinds.TryGetValue(kind, out var c) ? c : 0).ToArray();
                var more = n[^1] - n[1];
                if (more > Mathf.Max(12, n[1] * 0.01f) && Enumerable.Range(2, Rounds - 2).All(i => n[i] > n[i - 1])) wrong.Add($"{kind}: {string.Join(" ", n)}");
            }
            var mb = rounds.Select(r => r.Mb).ToArray();
            if (mb[^1] > mb[1] * 1.05 && Enumerable.Range(2, Rounds - 2).All(i => mb[i] > mb[i - 1])) wrong.Add("memory (MB): " + string.Join(" ", mb.Select(m => m.ToString("0", CultureInfo.InvariantCulture))));
            Assert.That(wrong, Is.Empty, "held more after every round:\n" + string.Join("\n", wrong) + "\n" + string.Join("\n", rows.Where(r => r.StartsWith("grows", StringComparison.Ordinal)).Take(40)));
        }

        private static void Write(List<string> rows)
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "memory.txt"), DebugOverlay.Weigh(80) + "\n");
            File.WriteAllText(Path.Combine(dir, "long_play.csv"), "what,round,memory_mb,managed_mb,graphics_mb,held\n" + string.Join("\n", rows) + "\n");
        }

        /// <summary>Whatever the moment opened is closed: this is about what is held, not what is said.</summary>
        private static void Hush(Bootstrap boot)
        {
            var w = boot.Walkabout;
            if (w == null) return;
            if (w.Conversation is { IsOpen: true } c) c.Close();
            if (w.Combat != null && w.Combat.Active) w.Combat.Abandon();
            if (w.Loot is { IsOpen: true } l) l.Close();
            if (w.Camping is { IsOpen: true } k) k.Close();
        }

        private static IEnumerator Stand(Bootstrap boot, string what)
        {
            var t = Now;
            while (Now - t < 420f && (boot.Walkabout == null || !boot.Walkabout.Ready || boot.UI.Top is TitleCard)) { Hush(boot); yield return null; }
            Assert.That(boot.Walkabout.Ready, Is.True, $"{what} ({boot.Walkabout.Line()})");
            t = Now;
            while (Now - t < 6f) { Hush(boot); yield return null; }
        }

        private static IEnumerator Go(Bootstrap boot, string map)
        {
            Hush(boot);
            Assert.That(boot.Walkabout.Move(new GotoOrder { Location = map }), Is.True, map);
            yield return null;
            yield return Stand(boot, map);
        }

        private static IEnumerator Pages(Bootstrap boot, int round)
        {
            var walk = boot.Walkabout;
            IEnumerator Look(UIScreen page)
            {
                for (var i = 0; i < 12; i++) yield return null;
                if (page != null && page.IsOpen) page.Close();
                yield return null;
            }
            yield return Look(boot.OpenNotebook(null));
            yield return Look(boot.OpenCharacter());
            yield return Look(boot.OpenPack());
            yield return Look(boot.OpenMap());
            yield return Look(boot.OpenPause());
            boot.UI.CloseAll();
            var at = walk.Walker.transform.position;
            var near = walk.People != null
                ? walk.People.StandingPeople.Where(p => p.Def != null && !p.Inside && p.Def.Dialogue != null && p.GetComponent<Interactable>() != null).OrderBy(p => (p.transform.position - at).sqrMagnitude).FirstOrDefault()
                : null;
            if (near != null && walk.OpenConversation(near.GetComponent<Interactable>()))
            {
                for (var i = 0; i < 60; i++) yield return null;
                Hush(boot);
            }
            for (var i = 0; i < 20; i++) yield return null;
        }

        private static Held Count()
        {
            var h = new Held();
            void Of<T>(string kind) where T : Object
            {
                var all = Resources.FindObjectsOfTypeAll<T>(); var n = 0;
                foreach (var o in all)
                {
                    // (what the game made or loaded; the editor's own windows and previews are not the game's)
                    if (o == null || (o.hideFlags & HideFlags.HideInHierarchy) != 0 && typeof(T) == typeof(GameObject)) continue;
                    n++;
                    var name = kind + " " + System.Text.RegularExpressions.Regex.Replace(o.name ?? "", "[0-9]+", "#");
                    h.Names[name] = h.Names.TryGetValue(name, out var c) ? c + 1 : 1;
                }
                h.Kinds[kind] = n;
            }
            Of<GameObject>("objects"); Of<Mesh>("meshes"); Of<Material>("materials"); Of<Texture>("textures"); Of<AnimationClip>("clips"); Of<AudioClip>("sounds"); Of<UnityEngine.AI.NavMeshData>("walk meshes"); Of<TerrainData>("grounds");
            h.Mb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1e6;
            h.Managed = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1e6;
            h.Graphics = UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1e6;
            return h;
        }
    }
}
