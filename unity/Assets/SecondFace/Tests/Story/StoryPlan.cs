using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// One whole story as the deeds that make it, from a new game to the closing pages, for the game itself to play (PlayMode
    /// StoryPlayTests): a <see cref="StoryWalk"/> that has gone by the game's own ways, and of all it did only what the story needs to
    /// close every quest it closed. Kept as a file (<see cref="Path"/>: ids of the content and nothing of its words), made again by
    /// StoryPlanTests.Made when the content has moved on (StoryPlanTests.TheStoryStillGoesAsPlanned says when).
    /// </summary>
    public sealed class StoryPlan
    {
        public const string Path = "Assets/SecondFace/Tests/Story/story_plan.json";
        /// <summary>The first story's file, or that of a further one: played otherwise, it closes quests the first leaves open.</summary>
        public static string PathOf(int story) => story == 1 ? Path : Path.Replace(".json", $"_{story}.json");

        /// <summary>Whose story: the walk's number (its seed) and the reference build it is played with.</summary>
        public int Run;
        public JObject Build;
        public List<Beat> Deeds = new();
        /// <summary>The quests it closes, as <c>quest.how</c>.</summary>
        public List<string> Closes = new();
        /// <summary>Its stretches, each played by a test of its own: a name and the deed it begins at.</summary>
        public List<Stretch> Stretches = new();
        public sealed class Stretch { public string Name; public int From; }

        public static StoryPlan Read(string json) => JsonConvert.DeserializeObject<StoryPlan>(json);
        public string Write() => JsonConvert.SerializeObject(this, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, DefaultValueHandling = DefaultValueHandling.Ignore, ContractResolver = new Short() })
            .Replace("{\"Kind\"", "\n{\"Kind\"") + "\n";

        /// <summary>(empty lists are left out)</summary>
        private sealed class Short : Newtonsoft.Json.Serialization.DefaultContractResolver
        {
            protected override Newtonsoft.Json.Serialization.JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization how)
            {
                var p = base.CreateProperty(member, how);
                if (typeof(System.Collections.ICollection).IsAssignableFrom(p.PropertyType)) p.ShouldSerialize = o => p.ValueProvider.GetValue(o) is System.Collections.ICollection { Count: > 0 };
                return p;
            }
        }

        /// <summary>The walk at the story's first morning.</summary>
        public StoryWalk Morning(WorldLayout world)
        {
            var g = new StoryWalk(Run, Build, world).G;
            Here.Enter(g, "cistern9", "c9_mouth");
            return At(world, g);
        }

        /// <summary>The walk taken up from a state (its own from then on).</summary>
        public StoryWalk At(WorldLayout world, GameState g) => new(g, world, Build["tagged"].ToObject<string[]>(), Build["also"].ToObject<string[]>());

        public static GameState Copy(GameState g) => JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(g));

        /// <summary>The walk having done the deeds up to <paramref name="to"/>.</summary>
        public StoryWalk Until(int to, WorldLayout world)
        {
            var w = Morning(world);
            for (var i = 0; i < to && i < Deeds.Count; i++) w.Make(Deeds[i]);
            return w;
        }

        /// <summary>Whether the same comes of a deed once the one it is done with is up, <paramref name="up"/> minutes on, as would now: a word that is
        /// only to be had while they sleep is a fault of the content's (the story written down knows no beds, so its own hour says nothing of
        /// it). What the story has and nobody would say now either has nothing to do with their sleep.</summary>
        public bool Later(WorldLayout world, GameState g, Beat b, double up)
        {
            List<string> Said(double minutes)
            {
                var w = At(world, Copy(g)); w.G.Minutes += minutes;
                return w.Do(b) ? w.Beats.FindLast(x => x.Kind == b.Kind && x.Id == b.Id)?.Said : null;
            }
            // (an answer with no name of its own goes by its place on the page, which changes)
            return Said(up) is { } then && b.Said.Where(x => b.Tree == null || !x.StartsWith(b.Tree + ".", StringComparison.Ordinal)).Except(then).All(x => Said(0)?.Contains(x) != true);
        }

        public static List<string> Closed(GameState g) => g.World.Quests.Where(q => q.Value.Status != "active").Select(q => q.Key + "." + q.Value.Status).ToList();

        // ---- made

        /// <summary>What has come about in a story, as facts: a deed that brings none is not needed.</summary>
        private static IEnumerable<string> Facts(GameState g)
        {
            foreach (var f in g.Flags) if (!f.Key.StartsWith("talk.", StringComparison.Ordinal)) yield return "flag " + f.Key + "=" + f.Value;
            foreach (var k in g.World.Knowledge) yield return "knows " + k;
            foreach (var q in g.World.Quests) { yield return "quest " + q.Key + "." + q.Value.Stage + "." + q.Value.Status; foreach (var d in q.Value.Done) yield return "done " + q.Key + "." + d; }
            foreach (var x in g.World.KnownLocations) yield return "place " + x;
            foreach (var x in g.World.Seen.Keys) yield return "said " + x;
            foreach (var p in g.World.Party) yield return "with " + p;
            foreach (var i in g.Pc.Inventory.Items) yield return "has " + i.Def;
            foreach (var n in g.Npcs) if (n.Value.Dead == true) yield return "dead " + n.Key;
            // (what people think of the player, and what the player has put together: much hangs on it later)
            foreach (var a in g.World.Approval) yield return "thinks " + a.Key + "=" + a.Value;
            foreach (var r in g.World.Relations) yield return "stands " + r.Key + "=" + JsonConvert.SerializeObject(r.Value);
            foreach (var r in g.World.ReputationOf) yield return "name " + r.Key + "=" + JsonConvert.SerializeObject(r.Value);
            foreach (var m in g.World.MembershipOf) yield return "belongs " + m.Key + "=" + JsonConvert.SerializeObject(m.Value);
            foreach (var x in g.World.Leads.Concat(g.World.Conclusions)) yield return "lead " + x;
            yield return "level " + g.Pc.Sheet.Level;
        }

        /// <summary>Plays a run's story and cuts it down: first to the deeds that brought something new, then, from its end back and in
        /// ever smaller pieces, by whatever can go without the story closing one quest less (<paramref name="told"/>: quests another
        /// story closes, that this one need not). A few minutes.</summary>
        public static StoryPlan Make(int run, JObject build, WorldLayout world, Action<string> say, IEnumerable<string> told = null)
        {
            var w = new StoryWalk(run, build, world) { Violent = (run - 1) % 16 >= 8 };
            w.Play(120000);
            if (!w.Finished) { say($"run {run}: {w.Stopped}"); return null; }
            var closes = Closed(w.G); var deeds = new List<Beat>(); var was = new HashSet<string>();
            var story = new StoryPlan { Run = run, Build = build, Deeds = deeds };
            var a = story.Morning(world);
            foreach (var b in w.Beats)
            {
                if (a.Finished) break;
                var from = Here.Map(a.G);
                if (!a.Make(b, false)) continue;
                var now = new HashSet<string>(Facts(a.G));
                // (a word that takes one somewhere may be the only way there)
                if (!now.SetEquals(was) || b.Kind == Beat.Wait && b.Minutes >= 180 || b.Kind != Beat.Go && Here.Map(a.G) != (b.Map ?? from)) deeds.Add(b);
                was = now;
            }
            var whole = story.Until(deeds.Count, world);
            say($"run {run}: {w.Beats.Count} deeds, {closes.Count} quests closed; {deeds.Count} deeds that bring something: {(whole.Finished ? "to the end" : "not to the end")} without {string.Join(" ", closes.Except(Closed(whole.G)))}");
            if (!whole.Finished) return null;
            story.Closes = closes.Intersect(Closed(whole.G)).Except(told ?? Array.Empty<string>()).OrderBy(q => q, StringComparer.Ordinal).ToList();
            story.Cut(world, say);
            var last = story.Until(deeds.Count, world);
            var hops = last.Beats.Where(b => b.Kind == Beat.Go).ToList();
            say($"   {string.Join(", ", deeds.GroupBy(b => b.Kind).Select(g => $"{g.Count()} {g.Key}"))}; {hops.Count} ways gone ({hops.Count(b => b.Id == null)} by the map) between {hops.Select(b => b.Map).Distinct().Count()} maps; {last.Beats.Sum(b => b.Said.Count)} answers; unasked {string.Join(", ", last.Beats.SelectMany(b => b.Then).GroupBy(b => b.Kind).Select(g => $"{g.Count()} {g.Key}"))}; {last.G.Minutes / 1440:0} days, level {last.G.Pc.Sheet.Level}");
            return story;
        }

        /// <summary>Divides it into stretches of about as many ways to go, each beginning with one: a way takes the game longer than anything
        /// done at its end.</summary>
        public void Divide(int into, WorldLayout world)
        {
            var w = Morning(world); var by = new List<int>();   // (how many ways have been gone before each deed, and whether one leads to it)
            var goes = new List<bool>();
            foreach (var b in Deeds) { var n = w.Beats.Count; by.Add(w.Beats.Count(x => x.Kind == Beat.Go)); w.Make(b); goes.Add(w.Beats.Count > n && w.Beats[n].Kind == Beat.Go); }
            var all = w.Beats.Count(x => x.Kind == Beat.Go);
            Stretches = new List<Stretch> { new() { Name = "1", From = 0 } };
            for (var n = 1; n < Deeds.Count && Stretches.Count < into; n++)
                if (goes[n] && by[n] + n / 3.0 >= (all + Deeds.Count / 3.0) * Stretches.Count / into) Stretches.Add(new Stretch { Name = (Stretches.Count + 1).ToString(), From = n });
        }

        /// <summary>Gives every deed that hangs on the hour the hour it was done at (one that said nothing of it was done right only as long as
        /// the days went by to the minute as they had when the story was written down).</summary>
        public int Clocked(WorldLayout world)
        {
            var w = Morning(world); var given = 0;
            foreach (var b in Deeds)
            {
                var n = w.Beats.Count; w.Make(b);
                if (b.Minutes >= 0 || b.Kind is Beat.Wait or Beat.Go or Beat.Far || StoryWalk.Hours(b).Count == 0) continue;
                b.Minutes = Math.Floor(w.Beats.Skip(n).First(x => x.Kind == b.Kind && x.Id == b.Id).Minutes); given++;
            }
            return given;
        }

        /// <summary>Cuts it down as far as it goes, and lets every deed that can be done at any time of day be done at any.</summary>
        public void Cut(WorldLayout world, Action<string> say)
        {
            for (var piece = 256; piece >= 1; piece /= 2) { Pieces(world, piece, _ => null); say($"   pieces of {piece}: {Deeds.Count} deeds left"); }
            for (var piece = 32; piece >= 1; piece /= 2) Pieces(world, piece, b => b.Kind == Beat.Wait || b.Minutes < 0 || StoryWalk.Hours(b).Count > 0 ? b : new Beat { Kind = b.Kind, Place = b.Place, Map = b.Map, Id = b.Id, Tree = b.Tree, Minutes = -1, Won = b.Won, Said = b.Said, Then = b.Then });
            say($"   {Deeds.Count(b => b.Kind != Beat.Wait && b.Minutes >= 0)} of them at a time of day");
        }

        /// <summary>From the end back, puts <paramref name="other"/> (null: nothing) for each piece of the story where it closes all it closed
        /// without it.</summary>
        private void Pieces(WorldLayout world, int piece, Func<Beat, Beat> other)
        {
            // (the state every so many deeds, so that a try begins near what it changes)
            const int every = 16;
            var at = new Dictionary<int, string>(); var walk = Morning(world);
            for (var n = 0; n < Deeds.Count; n++) { if (n % every == 0) at[n] = JsonConvert.SerializeObject(walk.G); walk.Make(Deeds[n]); }
            for (var cut = (Deeds.Count - 1) / piece * piece; cut >= 0; cut -= piece)
            {
                var was = Deeds.Skip(cut).Take(piece).ToList(); var now = was.Select(other).Where(b => b != null).ToList();
                if (now.SequenceEqual(was)) continue;
                var from = cut / every * every;
                var t = At(world, JsonConvert.DeserializeObject<GameState>(at[from]));
                foreach (var b in Deeds.Skip(from).Take(cut - from).Concat(now).Concat(Deeds.Skip(cut + piece))) { if (t.Finished) break; t.Make(b); }
                if (!t.Finished || Closes.Except(Closed(t.G)).Any()) continue;
                Deeds.RemoveRange(cut, was.Count); Deeds.InsertRange(cut, now);
            }
        }
    }
}
