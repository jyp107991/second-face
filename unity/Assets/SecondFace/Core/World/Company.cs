using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>How many travel with the player at once (<see cref="DerivedStats.Companions"/>: their Presence, and one more for a
    /// leader). Whoever the story has join always joins, so nothing it hangs on them can fail; past the limit the player is then
    /// asked who waits here (<see cref="Ask"/>), the newcomer among them, and whoever waits can be asked back as after any wait.</summary>
    public static class Company
    {
        /// <summary>The event a join past the limit sends the game, and the flag that keeps the question until it is answered.</summary>
        public const string Full = "party_full";
        public const string Question = "d_company_question";

        public static int Limit(GameState g) => Sheet.Derived(g.Pc.Sheet).Companions;

        /// <summary>How many more travel than the player can keep together.</summary>
        public static int Over(GameState g) => System.Math.Max(0, g.World.Party.Count - Limit(g));

        /// <summary>After a join: too many now, and the question is owed.</summary>
        public static void Joined(GameState g, ILogicHost host)
        {
            if (Over(g) == 0) return;
            g.Flags[Full] = true;
            host.Event(Full, null);
        }

        /// <summary>Whether the question is owed still (someone may have left since, for reasons of their own).</summary>
        public static bool Owed(GameState g)
        {
            if (!g.FlagTruthy(Full)) return false;
            if (Over(g) > 0) return true;
            g.Flags.Remove(Full);
            return false;
        }

        /// <summary>Who waits: a choice for each of the company (<paramref name="waits"/>: its words, by name). There is no way
        /// round it but a choice; whoever is named waits where they stand.</summary>
        public static DialogueDef Ask(GameState g, string question, System.Func<string, string> waits)
        {
            var options = new List<OptionDef>();
            foreach (var id in g.World.Party)
            {
                var name = Registry.Npcs.TryGetValue(id, out var n) && !string.IsNullOrEmpty(n.Name) ? n.Name : id;
                options.Add(new OptionDef { Text = waits(name), Exit = true, Repeat = true, Effects = new JArray { new JObject { ["leave"] = id } } });
            }
            var d = new DialogueDef
            {
                Id = Question, Owner = "narrator", Start = new List<StartDef> { new() { Node = "ask" } },
                Nodes = new Dictionary<string, NodeDef> { ["ask"] = new() { Speaker = "narrator", Text = question, Again = question, Options = options } },
            };
            Registry.Dialogues[Question] = d;
            return d;
        }
    }
}
