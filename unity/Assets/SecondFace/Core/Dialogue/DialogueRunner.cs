using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;


namespace SecondFace.Core.Dialogue
{
    public sealed class OptionView
    {
        public string Id;
        public string Text;
        /// <summary>e.g. "Speech 50"; empty when there is no check.</summary>
        public string CheckLabel = "";
        public bool CheckMet = true;
        public List<string> CheckNotes = new();
        /// <summary>For one who knows their way round a machine: how far short they are of it (0 when they are not), and whether
        /// failing costs anything. Null for anybody else.</summary>
        public int? Short;
        public bool Costly;
        /// <summary>Met by frightening them, not by talk.</summary>
        public bool Forced;
        /// <summary>For one who reads a room: who present would take it well (above nothing) or badly. Null for anybody else.</summary>
        public List<(string Who, double By)> Taken;
        /// <summary>Picking it ends the conversation.</summary>
        public bool Exit;
        public bool Locked;
        public bool Seen;
    }

    public sealed class PassiveView { public string Label; public string Text; }

    /// <summary>A companion's word on the node (U7).</summary>
    public sealed class InterjectView { public string Companion; public string Text; }

    public sealed class NodeView
    {
        public string Speaker;
        public string Text;
        /// <summary>This node has been read before (skippable).</summary>
        public bool Seen;
        /// <summary>The conversation came back to this node (a hub after a topic): <see cref="Text"/> is its `again` line,
        /// or empty when the speaker only waits (U7).</summary>
        public bool Returned;
        /// <summary>An opening heard in an earlier talk: <see cref="Text"/> is a greeting by what has happened since (U7).</summary>
        public bool Greeting;
        public List<PassiveView> Passives = new();
        /// <summary>A travelling companion's word on this node (at most one; U7).</summary>
        public List<InterjectView> Interjections = new();
        public List<OptionView> Options = new();
        /// <summary>How the speaker stands with the player, on the first page of a talk, for one who can read it (else null).</summary>
        public Regard Regard;
    }

    /// <summary>Something the player's own ways brought about in a talk, told by the page in the game's words.</summary>
    public sealed class TalkNote
    {
        /// <summary>again (a failed check may be tried once more), more (asked for more and got <see cref="Count"/>), secret (told of
        /// <see cref="Place"/>, or of nothing on a map: <see cref="Count"/> XP).</summary>
        public string Kind, Place;
        public int Count;
    }

    /// <summary>Hooks a conversation reaches: the quest engine, plus XP for passing a check.</summary>
    public interface IDialogueHost : ILogicHost
    {
        /// <summary>XP for passing a check of this difficulty (once per option); 0 for none.</summary>
        int CheckXp(int difficulty);
    }

    public class DialogueHost : LogicHost, IDialogueHost
    {
        public virtual int CheckXp(int difficulty) => 0;
        public static new readonly DialogueHost None = new();
    }

    /// <summary>
    /// Dialogue trees and the runner (port of dialogue/dialogue.ts). Checks are deterministic and shown up front;
    /// an unmet check follows its `fail` branch. Passive checks interject. Options remember being chosen.
    /// </summary>
    public sealed class DialogueRunner
    {
        public readonly DialogueDef Def;
        public readonly GameState G;
        public readonly IDialogueHost Host;
        public string Node { get; private set; }
        private readonly HashSet<string> _passivesShown = new();
        /// <summary>The nodes this conversation has said (U7: a node said again shows its `again` line, or a wait).</summary>
        private readonly HashSet<string> _said = new();
        private bool _returned;
        /// <summary>The greeting said in place of an opening already heard in an earlier talk (null: the opening itself).</summary>
        private string _greeting;
        /// <summary>What came of the player's own ways since the page last asked (it takes them as it shows them).</summary>
        public readonly List<TalkNote> Notes = new();

        public DialogueRunner(DialogueDef def, GameState g, IDialogueHost host = null)
        {
            Def = def; G = g; Host = host ?? DialogueHost.None;
            Node = null;
            foreach (var s in def.Start) if (Logic.Test(s.If, g)) { Node = s.Node; break; }
            if (Node == null) return;
            // (U7: an opening said in an earlier talk is not said again; the speaker greets by what has happened since)
            g.World.Visited.TryGetValue($"{def.Id}.{Node}", out var before);
            var opening = def.Nodes.TryGetValue(Node, out var on) ? on : null;
            _greeting = before > 0 && opening != null && opening.Text is not JArray
                ? (opening.Again != null ? Render(opening.Again, g) : Greetings.For(g, def.Owner))
                : null;
            Greetings.Talked(g, def.Owner);
            _openedAt = Node;
            Enter(Node);
            if (_greeting != null) _returned = false;
            if (Talents.Confess(g, def.Owner, Host) is { } secret)
                Notes.Add(new TalkNote { Kind = "secret", Place = secret.Length > 0 ? secret : null, Count = Talents.SecretXp });
        }

        public bool Ended => Node == null;
        private string _openedAt;

        private static readonly Regex Token = new(@"\{(\w+)\}", RegexOptions.Compiled);

        /// <summary>Pronoun and name substitution: {name}, {they} {them} {their} {theirs} {themself}, capitalised forms.</summary>
        public static string Render(JToken t, GameState g)
        {
            string raw = "";
            if (t == null || t.Type == JTokenType.Null) raw = "";
            else if (t.Type == JTokenType.String) raw = (string)t;
            else if (t is JArray variants)
            {
                foreach (var v in variants) if (Logic.Test(v["if"], g)) { raw = (string)v["text"]; break; }
            }
            var p = g.Pc.Pronouns;
            var P = p == "he" ? new Dictionary<string, string> { ["they"] = "he", ["them"] = "him", ["their"] = "his", ["theirs"] = "his", ["themself"] = "himself" }
                : p == "she" ? new Dictionary<string, string> { ["they"] = "she", ["them"] = "her", ["their"] = "her", ["theirs"] = "hers", ["themself"] = "herself" }
                : new Dictionary<string, string> { ["they"] = "they", ["them"] = "them", ["their"] = "their", ["theirs"] = "theirs", ["themself"] = "themself" };
            return Token.Replace(raw, m =>
            {
                var k = m.Groups[1].Value;
                if (k == "name") return string.IsNullOrEmpty(g.Pc.Sheet.Name) ? "stranger" : g.Pc.Sheet.Name;
                var low = k.ToLowerInvariant();
                if (P.TryGetValue(low, out var word)) return char.IsUpper(k[0]) ? char.ToUpperInvariant(word[0]) + word.Substring(1) : word;
                return m.Value;
            });
        }

        private int CheckValue(CheckDef c) => c.Skill == "stealth" ? Stealth.SkillAt(G.Pc.Sheet, G.Minutes / 60 % 24)
            : c.Skill != null ? Talents.Skill(G, Def.Owner, c.Skill) : Sheet.Attr(G.Pc.Sheet, c.Attr);

        /// <summary>Whether a check is met as it stands, and whether only by frightening them.</summary>
        private (bool Met, bool Forced) Meets(CheckDef c, int dc)
        {
            if (CheckValue(c) >= dc) return (true, false);
            var forced = Talents.Force(G, c) >= dc;
            return (forced, forced);
        }

        /// <summary>How hard a check is on the skills' scale: an attribute runs to 10 where a skill runs to 100.</summary>
        private static int Difficulty(CheckDef c) => c.Skill != null ? c.Dc : c.Dc * 10;

        private (int dc, List<string> notes) CheckDc(CheckDef c, string option)
        {
            int dc = c.Dc - Talents.Easier(G, Def.Owner, option, c);
            var notes = new List<string>();
            if (c.Mods != null)
                foreach (var m in c.Mods)
                    if (Logic.Test(m.If, G)) { dc += m.Dc; notes.Add($"{(m.Dc > 0 ? "+" : "−")}{Math.Abs(m.Dc)}: {m.Why}"); }
            return (Math.Max(0, dc), notes);
        }

        private static string CheckName(string skill, string attr) => skill != null ? Rules.SkillInfos[skill].Name : Rules.AttributeInfos[attr].Name;

        private string OptionId(int i, OptionDef o) => o.Id ?? $"{Def.Id}.{Node}.{i}";

        private void Enter(string id)
        {
            if (!Def.Nodes.TryGetValue(id, out var n)) throw new ArgumentException($"Dialogue {Def.Id}: unknown node {id}");
            var key = $"{Def.Id}.{id}";
            G.World.Visited.TryGetValue(key, out var v);
            G.World.Visited[key] = v + 1;
            _returned = !_said.Add(id);
            if (!_returned) Logic.Apply(n.Effects, G, Host);
        }

        public NodeView View()
        {
            if (Node == null) return null;
            var n = Def.Nodes[Node];
            var greet = _greeting != null && Node == _openedAt && !_returned;
            var view = new NodeView { Speaker = n.Speaker ?? Def.Owner, Text = greet ? _greeting : _returned ? Render(n.Again, G) : Render(n.Text, G), Returned = _returned, Greeting = greet };
            G.World.Visited.TryGetValue($"{Def.Id}.{Node}", out var visits);
            view.Seen = visits > 1;
            if (Node == _openedAt && !_returned) view.Regard = Talents.Read(G, Def.Owner);
            if (n.Passives != null)
            {
                for (int i = 0; i < n.Passives.Count; i++)
                {
                    var p = n.Passives[i];
                    if (p.If != null && !Logic.Test(p.If, G)) continue;
                    if (p.Skill != null || p.Attr != null)
                    {
                        int value = p.Skill != null ? Sheet.Skill(G.Pc.Sheet, p.Skill) : Sheet.Attr(G.Pc.Sheet, p.Attr);
                        if (!Talents.Notices(G, Def.Owner, p, value)) continue;
                    }
                    var key = $"{Node}.{i}";
                    if (_passivesShown.Add(key)) Logic.Apply(p.Effects, G, Host);
                    string label = p.Skill != null || p.Attr != null ? CheckName(p.Skill, p.Attr)
                        : p.Label ?? (p.If != null && p.If.ContainsKey("origin") ? ((string)p.If["origin"]).Replace("_", " ") : "insight");
                    view.Passives.Add(new PassiveView { Label = label.ToUpperInvariant(), Text = Render(p.Text, G) });
                }
            }
            // (U7: a travelling companion's word, the first that applies; its effects once in the whole game)
            if (n.Interject != null && !_returned)
                foreach (var ij in n.Interject)
                {
                    if (string.IsNullOrEmpty(ij.Companion) || !Travelling(ij.Companion) || (ij.If != null && !Logic.Test(ij.If, G))) continue;
                    var key = $"interject.{Def.Id}.{Node}.{ij.Companion}";
                    G.World.Seen.TryGetValue(key, out var said);
                    if (said == 0) { G.World.Seen[key] = 1; Logic.Apply(ij.Effects, G, Host); }
                    view.Interjections.Add(new InterjectView { Companion = ij.Companion, Text = Render(ij.Text, G) });
                    break;
                }
            // (U7: a topic heard to its end closes; a node whose topics are all spent keeps them rather than strand the talk)
            var spent = new HashSet<int>();
            for (int i = 0; i < n.Options.Count; i++)
                if (!Back(n.Options[i].Next) && Spent(Node, i, new HashSet<string> { Node })) spent.Add(i);
            var open = 0;
            for (int i = 0; i < n.Options.Count; i++)
                if (!spent.Contains(i) && (Logic.Test(n.Options[i].If, G) || n.Options[i].ShowLocked == true) && !Asked(i, n.Options[i])) open++;
            if (open == 0) spent.Clear();
            for (int i = 0; i < n.Options.Count; i++)
            {
                var o = n.Options[i];
                var id = OptionId(i, o);
                bool ok = Logic.Test(o.If, G);
                if (!ok && o.ShowLocked != true) continue;
                G.World.Seen.TryGetValue(id, out var seen);
                if (Asked(i, o)) continue;
                if (spent.Contains(i)) continue;
                var ov = new OptionView { Id = id, Text = Render(o.Text, G), Locked = !ok, Seen = seen != 0, Exit = o.Exit == true && o.Check == null };
                if (o.Check != null)
                {
                    var (dc, notes) = CheckDc(o.Check, id);
                    (ov.CheckMet, ov.Forced) = Meets(o.Check, dc);
                    ov.CheckLabel = $"{(ov.Forced ? CheckName(null, "brawn") : CheckName(o.Check.Skill, o.Check.Attr))} {dc}";
                    ov.CheckNotes = notes;
                    if (o.Check.Skill == "science" && !Talents.Person(Def.Owner) && Sheet.HasFlag(G.Pc.Sheet, "hack_hint"))
                    {
                        ov.Short = Math.Max(0, dc - CheckValue(o.Check));
                        ov.Costly = o.FailEffects is { Count: > 0 };
                    }
                }
                if (ok) ov.Taken = Talents.Reading(G, Def, o, ov.CheckMet, ov.Forced, _said.Contains);
                view.Options.Add(ov);
            }
            return view;
        }

        /// <summary>In this talk, the line each line was first come to from.</summary>
        private readonly Dictionary<string, string> _from = new();

        /// <summary>That way leads back where this line was come from: not a topic, and never closed ("Not yet" can be said as
        /// often as one likes).</summary>
        private bool Back(string to)
        {
            if (to == null) return false;
            var at = Node;
            for (var i = 0; i < 64 && _from.TryGetValue(at, out at); i++) if (at == to) return true;
            return false;
        }

        /// <summary>An answer given once and not offered again.</summary>
        private bool Asked(int i, OptionDef o, string nodeId = null) => o.Once == true && G.World.Seen.TryGetValue(OptionId(i, o, nodeId ?? Node), out var n) && n != 0;

        /// <summary>A companion who travels with the player now (in the party; or joined and neither left waiting somewhere
        /// nor gone from the road).</summary>
        private bool Travelling(string id) => G.World.Party.Contains(id)
                                              || (G.Companions != null && G.Companions.TryGetValue(id, out var c) && c != null && c.Left != true
                                                  && (c.WaitingAt == null || c.WaitingAt.Type == JTokenType.Null));

        /// <summary>Effects that do the same the second time (a flag set, a thing learned, a lead, a memory overwritten): an
        /// option carrying only these can close as a spent topic; anything else (items, approval, reputation, XP, news,
        /// quests) is the content's to gate.</summary>
        private static readonly HashSet<string> Idempotent = new() { "set", "learn", "lead", "memory" };

        private static bool Harmless(JArray effects)
        {
            if (effects == null) return true;
            foreach (var t in effects)
            {
                if (t is not JObject e) return false;
                var known = false;
                foreach (var p in e.Properties()) if (Idempotent.Contains(p.Name)) { known = true; break; }
                if (!known) return false;
            }
            return true;
        }

        /// <summary>Option i of a node is a spent topic (U7): asked before, nothing in it changes the world again, and
        /// everything it opens has been heard (the nodes it leads to said before, their own topics spent or leading back).
        /// Exits, services (`repeat`), checks and lines that read the world (variants) never close.</summary>
        private bool Spent(string nodeId, int i, HashSet<string> path)
        {
            var o = Def.Nodes[nodeId].Options[i];
            if (o.Exit == true || o.Repeat == true || o.Check != null || o.Next == null) return false;
            if (!Logic.Test(o.If, G)) return false;
            G.World.Seen.TryGetValue(OptionId(i, o, nodeId), out var seen);
            if (seen == 0 || !Harmless(o.Effects)) return false;
            return Heard(o.Next, path);
        }

        private bool Heard(string nodeId, HashSet<string> path)
        {
            if (path.Contains(nodeId)) return true;   // (back to where the topic began)
            if (!Def.Nodes.TryGetValue(nodeId, out var n)) return false;
            G.World.Visited.TryGetValue($"{Def.Id}.{nodeId}", out var visits);
            if (visits == 0 || n.Text is JArray || !Harmless(n.Effects)) return false;
            path.Add(nodeId);
            for (int k = 0; k < n.Options.Count; k++)
            {
                var o = n.Options[k];
                if (o.Repeat == true || !Logic.Test(o.If, G) || Asked(k, o, nodeId)) continue;
                // (a way out that does something, not taken yet or able to do it again, is still there to take: "Come with me
                // now" stays open to somebody who first said "Not yet")
                if (o.Exit == true || o.Next == null)
                {
                    G.World.Seen.TryGetValue(OptionId(k, o, nodeId), out var taken);
                    if (o.Check != null || o.Effects != null && (taken == 0 || !Harmless(o.Effects))) { path.Remove(nodeId); return false; }
                    continue;
                }
                if (path.Contains(o.Next)) continue;
                if (!Spent(nodeId, k, path)) { path.Remove(nodeId); return false; }
            }
            path.Remove(nodeId);
            return true;
        }

        private string OptionId(int i, OptionDef o, string nodeId) => o.Id ?? $"{Def.Id}.{nodeId}.{i}";

        /// <summary>Choose an option by id. Returns whether a check passed (true when there was none).</summary>
        public bool Choose(string optionId)
        {
            if (Node == null) throw new InvalidOperationException("Dialogue has ended");
            var n = Def.Nodes[Node];
            int i = -1;
            for (int k = 0; k < n.Options.Count; k++) if (OptionId(k, n.Options[k]) == optionId) { i = k; break; }
            if (i < 0) throw new ArgumentException($"Dialogue {Def.Id}: no option {optionId} at {Node}");
            var o = n.Options[i];
            if (!Logic.Test(o.If, G)) throw new InvalidOperationException($"Dialogue {Def.Id}: option {optionId} is locked");
            G.World.Seen.TryGetValue(optionId, out var seen);
            bool firstTime = seen == 0;
            bool passed = true, forced = false;
            if (o.Check != null) (passed, forced) = Meets(o.Check, CheckDc(o.Check, optionId).dc);
            if (!passed && Talents.Retries(G, Def.Owner, optionId, o.Check))
            {
                // (not said yet, as far as anybody remembers: the talk stands where it stood, and another way of putting it is easier)
                G.SetFlag(Talents.Tried(optionId), true);
                Notes.Add(new TalkNote { Kind = "again", Count = Talents.Again });
                _returned = true;
                return false;
            }
            G.World.Seen[optionId] = seen + 1;
            if (passed)
            {
                Logic.Apply(Talents.Paid(G, Def.Owner, o, out var more), G, Host);
                if (more > 0) Notes.Add(new TalkNote { Kind = "more", Count = more });
                if (forced && Talents.Person(Def.Owner)) Logic.Apply(new JArray { new JObject { ["trust"] = new JObject { ["npc"] = Def.Owner, ["by"] = -Talents.Frightened } } }, G, Host);
                int learned = o.Check != null && firstTime ? Host.CheckXp(Difficulty(o.Check)) : 0;
                if (learned > 0) Logic.Apply(new JArray { new JObject { ["xp"] = learned } }, G, Host);
            }
            else Logic.Apply(Talents.Failing(G, Def.Owner, o.Check, o.FailEffects), G, Host);
            var next = passed ? o.Next : (o.Fail ?? o.Next);
            if (o.Exit == true || next == null) { Node = null; return passed; }
            if (next != _openedAt && !_from.ContainsKey(next)) _from[next] = Node;
            Node = next;
            Enter(next);
            return passed;
        }
    }
}
