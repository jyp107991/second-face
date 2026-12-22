using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Quest;
using SecondFace.Core.Save;
using SecondFace.Core.State;

namespace SecondFace.Tests
{
    /// <summary>Plays a conversation every way it can go, through the game's own dialogue and quest engines.</summary>
    public static class TalkThrough
    {
        /// <summary>Every way through a conversation from here, one copy of the game for each.</summary>
        public static void Every(GameState g, string tree, string trail, bool check, Action<GameState, string, bool> ended, Action<GameState> register, Func<string, bool> skip = null, HashSet<string> nodes = null)
        {
            // (a conversation is played again from the top for every branch, as its own state is the runner's)
            register(g);
            var from = JsonConvert.SerializeObject(g, SaveManager.Json);
            void Go(List<string> picks, bool usedCheck)
            {
                Assert.That(picks.Count, Is.LessThan(24), $"{tree}: goes round and round: {trail} > {string.Join(" > ", picks)}");
                var s = JsonConvert.DeserializeObject<GameState>(from, SaveManager.Json);
                var q = new QuestEngine(Registry.Quests, s);
                var r = new DialogueRunner(Registry.Dialogues[tree], s, new Host(q));
                foreach (var c in picks) { r.Choose(c); q.Update(); }
                if (r.Ended) { ended(s, trail + " > " + string.Join(" > ", picks), usedCheck); return; }
                nodes?.Add(r.Node);
                var v = r.View();
                Assert.That(v.Text, Is.Not.Null.And.Not.Empty, $"{tree}: says nothing after {string.Join(" > ", picks)}");
                Assert.That(v.Text, Does.Not.Contain("{"), $"{tree}: a word left open");
                var open = v.Options.Where(o => !o.Locked).ToList();
                Assert.That(open, Is.Not.Empty, $"{tree}: stuck after {string.Join(" > ", picks)}");
                foreach (var o in v.Options)
                {
                    Assert.That(o.Text, Does.Not.Contain("{"), $"{tree}: a word left open in an answer");
                    if (o.Locked || (skip != null && skip(o.Id)) || picks.Count(x => x == o.Id) > 0) continue;
                    var passed = usedCheck || (o.CheckLabel != "" && o.CheckMet);
                    Go(new List<string>(picks) { o.Id }, passed);
                }
            }
            Go(new List<string>(), check);
        }

        public sealed class Host : DialogueHost
        {
            private readonly QuestEngine _q;
            public Host(QuestEngine q) { _q = q; }
            public override void QuestStart(string id) => _q.QuestStart(id);
            public override void QuestStage(string id, string stage) => _q.QuestStage(id, stage);
            public override void QuestEnd(string id, string status) => _q.QuestEnd(id, status);
        }
    }
}
