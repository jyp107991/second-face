using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Core.Dialogue
{
    /// <summary>How somebody stands with the player, for one who can read it (<c>see_mood</c>).</summary>
    public sealed class Regard
    {
        public double Trust, Affection;
        /// <summary>What they hold against the player, and what they are glad of (the strongest of each; 0 for nothing).</summary>
        public double Against, For;
    }

    /// <summary>
    /// What the player's perks do in a conversation: whose checks are easier, what is noticed, what a failure costs, what is
    /// paid. The content knows nothing of them: a tree is a person's (its owner is one) or a thing's (the narrator's: a
    /// terminal, a record, a machine), and a check says which skill it asks.
    /// </summary>
    public static class Talents
    {
        /// <summary>A second try is this much easier than the first; a liar's word is; an old machine is, to one who speaks to it as
        /// an equal; what people give away is noticed at so many points of Senses or Wits less.</summary>
        public const int Again = 10, Glib = 5, Kin = 15, Tells = 3;
        /// <summary>To one known for easy words: how much harder it is to talk anybody round who has caught them at it once, and the trust
        /// that being caught costs.</summary>
        public const int Remembered = 10;
        public const double Caught = 5;
        private const string CaughtTag = "caught_lying";
        /// <summary>What it costs in trust to have frightened somebody into it.</summary>
        public const double Frightened = 5;
        /// <summary>The trust at which a confessor is told, and what a secret with no place in it teaches.</summary>
        public const double Deep = 50;
        public const int SecretXp = 2 * Discoveries.Xp;
        /// <summary>What everybody pays, against anybody else, one who asks for more.</summary>
        public const double More = 1.25;

        private static bool Has(GameState g, string flag) => Sheet.HasFlag(g.Pc.Sheet, flag);

        public static bool Person(string owner) => owner != null && Registry.Npcs.ContainsKey(owner);

        /// <summary>The flag of a check that has been failed once and may be tried again.</summary>
        public static string Tried(string option) => "again:" + option;

        /// <summary>What the perks take off a check, before what the content adds or takes.</summary>
        public static int Easier(GameState g, string owner, string option, CheckDef c)
        {
            var e = 0;
            if (c.Skill == "speech" && Has(g, "liar")) e += Glib;
            if (!Person(owner) && c.Skill is "science" or "mechanics" && Has(g, "machine_talk")) e += Kin;
            if (g.FlagTruthy(Tried(option))) e += Again;
            if (c.Skill == "speech" && Person(owner) && Has(g, "harsh_lie_memory") && g.World.Memories.TryGetValue(owner, out var held) && held.Any(m => m.Tag == CaughtTag)) e -= Remembered;
            return e;
        }

        /// <summary>The skill the player brings to a check: their own at it, or at anything with a lock or works in it their Science, when
        /// machines do as they say (Override).</summary>
        public static int Skill(GameState g, string owner, string skill)
        {
            var own = Checks.EffectiveSkill(g.Pc.Sheet, g.Pc.Inventory, skill);
            return skill is "mechanics" or "security" && !Person(owner) && Has(g, "m_sci_override") ? Math.Max(own, Checks.EffectiveSkill(g.Pc.Sheet, g.Pc.Inventory, "science")) : own;
        }

        /// <summary>What a frightening one brings to a Speech check instead of words (0 when they have no such way).</summary>
        public static int Force(GameState g, CheckDef c) => c.Skill == "speech" && Has(g, "brawn_intimidate") ? Sheet.Attr(g.Pc.Sheet, "brawn") * 10 : 0;

        /// <summary>Whether a failed check may be tried once more: talk with a silver tongue, a machine by one who knows its back
        /// doors.</summary>
        public static bool Retries(GameState g, string owner, string option, CheckDef c) =>
            !g.FlagTruthy(Tried(option)) && ((c.Skill == "speech" && Has(g, "speech_retry")) || (c.Skill == "science" && !Person(owner) && Has(g, "hack_hint")));

        /// <summary>Whether something noticed only by the skilled is noticed anyway: what a person gives away, by one who reads
        /// people; what an old record says, by one who reads those.</summary>
        public static bool Notices(GameState g, string owner, PassiveDef p, int value)
        {
            var dc = p.Dc ?? 0;
            var who = p.Skill ?? p.Attr;
            if (who is "senses" or "wits" && Person(owner) && Has(g, "detect_lies")) dc -= Tells;
            if (who is "science" or "wits" && !Person(owner) && Has(g, "scholar")) return true;
            if (who is "science" or "wits" or "mechanics" or "security" && !Person(owner) && Has(g, "m_sci_backchannel")) return true;
            return value >= dc;
        }

        private static double N(JToken t) => t == null || t.Type == JTokenType.Null ? 0 : (double)t;

        /// <summary>What failing at talk costs a practised liar: nothing that anybody would hold against them. What it costs one known
        /// for easy words (<c>harsh_lie_memory</c>): everything twice over, some trust whatever it was, and that it is never forgotten.</summary>
        public static JArray Failing(GameState g, string owner, CheckDef c, JArray effects)
        {
            if (c.Skill != "speech") return effects;
            if (!Has(g, "liar"))
            {
                if (!Person(owner) || !Has(g, "harsh_lie_memory")) return effects;
                var worse = new JArray((effects ?? new JArray()).Select(e => e.DeepClone()));
                foreach (var e in worse.OfType<JObject>())
                    foreach (var (kind, what) in new[] { ("trust", "by"), ("affection", "by"), ("approval", "by"), ("rep", "respect") })
                        if (e[kind] is JObject o && N(o[what]) < 0) o[what] = N(o[what]) * 2;
                worse.Add(new JObject { ["trust"] = new JObject { ["npc"] = owner, ["by"] = -Caught } });
                worse.Add(new JObject { ["memory"] = new JObject { ["npc"] = owner, ["tag"] = CaughtTag, ["valence"] = -30, ["strength"] = 100 } });
                return worse;
            }
            if (effects == null) return null;
            bool Held(JObject e) =>
                N(e["trust"]?["by"]) < 0 || N(e["affection"]?["by"]) < 0 || N(e["approval"]?["by"]) < 0 || N(e["memory"]?["valence"]) < 0
                || N(e["news"]?["valence"]) < 0 || N(e["rep"]?["respect"]) < 0;
            return new JArray(effects.OfType<JObject>().Where(e => !Held(e)));
        }

        /// <summary>How those present would take a choice, for one who reads a room (Read the Room): the one spoken to and whoever travels
        /// with the player, and whether they would think the better of the player for it (above nothing) or the worse, by all that comes
        /// of it as the check stands now, the next page's opening included. Null for anybody else.</summary>
        public static List<(string Who, double By)> Reading(GameState g, DialogueDef def, OptionDef o, bool met, bool forced, Func<string, bool> said)
        {
            if (!Has(g, "m_speech_read")) return null;
            var l = new List<(string Who, double By)>();
            void Took(string who, double by)
            {
                if (who == null || by == 0 || (who != def.Owner && !g.World.Party.Contains(who))) return;
                var at = l.FindIndex(x => x.Who == who);
                if (at < 0) l.Add((who, by)); else l[at] = (who, l[at].By + by);
            }
            void All(JArray fx)
            {
                foreach (var e in fx?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    Took((string)e["approval"]?["companion"], N(e["approval"]?["by"]));
                    Took((string)e["trust"]?["npc"], N(e["trust"]?["by"]));
                    Took((string)e["affection"]?["npc"], N(e["affection"]?["by"]));
                }
            }
            All(met ? o.Effects : Failing(g, def.Owner, o.Check, o.FailEffects));
            if (forced && Person(def.Owner)) Took(def.Owner, -Frightened);
            var next = met ? o.Next : o.Fail ?? o.Next;
            if (o.Exit != true && next != null && !said(next) && def.Nodes.TryGetValue(next, out var n)) All(n.Effects);
            l.RemoveAll(x => x.By == 0);
            return l;
        }

        /// <summary>What people hand over, with a quarter more on it for one who asks (<c>negotiate</c>): a payment only, once, not
        /// change for something the player hands over themselves. <paramref name="more"/> is how much was got so.</summary>
        public static JArray Paid(GameState g, string owner, OptionDef o, out int more)
        {
            more = 0;
            var fx = o.Effects;
            if (fx == null || o.Repeat == true || !Person(owner) || !Has(g, "negotiate")) return fx;
            if (fx.OfType<JObject>().Any(e => (string)e["take"] == "tolls")) return fx;
            foreach (var e in fx.OfType<JObject>())
                if ((string)e["give"] == "tolls") more += (int)Math.Floor((int)(e["count"] ?? 1) * (More - 1) + 0.5);
            if (more == 0) return fx;
            return new JArray(fx.Append(new JObject { ["give"] = "tolls", ["count"] = more }));
        }

        /// <summary>How they stand with the player (null for a thing, or to one who cannot tell).</summary>
        public static Regard Read(GameState g, string owner)
        {
            if (!Person(owner) || !Has(g, "see_mood")) return null;
            g.World.Relations.TryGetValue(owner, out var r);
            var held = g.World.Memories.TryGetValue(owner, out var l) ? l : new List<Memory>();
            return new Regard
            {
                Trust = r?.Trust ?? 0, Affection = r?.Affection ?? 0,
                Against = held.Count == 0 ? 0 : -Math.Min(0, held.Min(m => m.Valence)), For = held.Count == 0 ? 0 : Math.Max(0, held.Max(m => m.Valence)),
            };
        }

        /// <summary>The one secret somebody who trusts the player deeply has for them (<c>confessor</c>), told once: a place on
        /// nobody's map while there is one (the nearest to where they live first), and otherwise something that only teaches.
        /// The place's id, "" for the other, null when there is nothing to tell.</summary>
        public static string Confess(GameState g, string owner, ILogicHost host)
        {
            if (!Person(owner) || !Has(g, "confessor") || g.FlagTruthy("secret:" + owner)) return null;
            if (!g.World.Relations.TryGetValue(owner, out var r) || r.Trust < Deep) return null;
            g.SetFlag("secret:" + owner, true);
            var region = Registry.Npcs[owner].Settlement is string s && Registry.Settlements.TryGetValue(s, out var home) ? home.Region : null;
            var place = Registry.WorldMap?.Locations.Values.Where(l => l.Hidden == true && l.Kind == "landmark" && !Journey.Known(g, l.Id))
                .OrderBy(l => l.Region == region ? 0 : 1).ThenBy(l => l.Id, StringComparer.Ordinal).FirstOrDefault();
            if (place == null) { Logic.Apply(new JArray { new JObject { ["xp"] = SecretXp } }, g, host); return ""; }
            g.World.Knowledge.Add("loc_" + place.Id);
            Discoveries.Found(g, host);
            return place.Id;
        }
    }
}
