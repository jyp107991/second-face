using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using SecondFace.Core.Content;

namespace SecondFace.Core.Stats
{
    /// <summary>One thing a perk asks for, in the sheet's own terms, and whether it is there.</summary>
    public struct PerkNeed
    {
        /// <summary>"level", "attr", "skill" or "trait" (one that must not be had).</summary>
        public string Kind;
        public string Id;
        public int Needs, Has;
        public bool Met;
    }

    /// <summary>How a perk stands for a person.</summary>
    public enum PerkStanding
    {
        /// <summary>Within reach, and there is a pick to spend.</summary>
        Open,
        /// <summary>Had, at the highest rank there is.</summary>
        Full,
        /// <summary>Had, with a rank more to come.</summary>
        Had,
        /// <summary>Not had: something it asks for is missing, or there is no pick to spend.</summary>
        Closed,
    }

    /// <summary>
    /// The character's page while it is open: a working copy of the sheet the points are put on, so that a point can be taken
    /// back and a perk left again until the page is closed; <see cref="Keep"/> then writes it to the sheet. (A slip of the
    /// thumb on a phone must not cost a level.)
    /// </summary>
    public sealed class SheetDraft
    {
        /// <summary>The sheet itself: as it was until <see cref="Keep"/>.</summary>
        public CharacterSheet Of { get; }
        /// <summary>The sheet as the page has it.</summary>
        public CharacterSheet Now { get; private set; }
        private readonly List<string> _picked = new();

        public SheetDraft(CharacterSheet s) { Of = s; Now = Copy(s); }

        private static CharacterSheet Copy(CharacterSheet s)
        {
            var c = JsonConvert.DeserializeObject<CharacterSheet>(JsonConvert.SerializeObject(s));
            return c;
        }

        public bool Changed => Now.UnspentSkill != Of.UnspentSkill || _picked.Count > 0;
        public IReadOnlyList<string> Picked => _picked;

        private static int Bought(CharacterSheet s, string k) => s.SkillBought.TryGetValue(k, out var b) ? b : 0;

        public bool CanRaise(string k) => Now.UnspentSkill >= Sheet.RaiseCost(Now, k).cost && Sheet.Skill(Now, k) < Rules.SkillMax;
        public bool CanLower(string k) => Bought(Now, k) > Bought(Of, k);

        /// <summary>Puts points in a skill, as many as asked for and there are.</summary>
        public int Raise(string k, int times = 1)
        {
            var n = 0;
            while (n < times && Sheet.RaiseSkill(Now, k)) n++;
            return n;
        }

        /// <summary>Takes back points put in since the page was opened. A perk picked on the strength of them goes back too.</summary>
        public int Lower(string k, int times = 1)
        {
            var n = 0;
            var (cost, gain) = Sheet.RaiseCost(Now, k);
            while (n < times && CanLower(k))
            {
                Now.SkillBought[k] = Math.Max(Bought(Of, k), Bought(Now, k) - gain);
                Now.UnspentSkill += cost;
                n++;
            }
            if (n > 0) Recheck();
            return n;
        }

        /// <summary>Takes a perk (a rank of it).</summary>
        public bool Pick(string id)
        {
            if (!Sheet.TakePerk(Now, id)) return false;
            _picked.Add(id);
            return true;
        }

        public bool CanUnpick(string id) => _picked.Contains(id);

        /// <summary>Leaves a perk picked since the page was opened (and whatever stood on it).</summary>
        public bool Unpick(string id)
        {
            if (!Undo(id)) return false;
            Recheck();
            return true;
        }

        private bool Undo(string id)
        {
            var i = _picked.LastIndexOf(id);
            if (i < 0) return false;
            _picked.RemoveAt(i);
            var rank = Now.PerkRank(id) - 1;
            if (rank > 0) Now.Perks[id] = rank; else Now.Perks.Remove(id);
            Now.PendingPerks++;
            return true;
        }

        /// <summary>Every perk picked is still within reach without itself; one that is not goes back, and those after it are asked again.</summary>
        private void Recheck()
        {
            for (var again = true; again;)
            {
                again = false;
                foreach (var id in _picked.AsEnumerable().Reverse().ToList())
                {
                    if (!Undo(id)) continue;
                    if (Pick(id)) { continue; }
                    again = true;
                    break;
                }
            }
        }

        /// <summary>Everything as it was when the page was opened.</summary>
        public void Drop() { Now = Copy(Of); _picked.Clear(); }

        /// <summary>What the page has is what the person is. Health gained with it is had at once.</summary>
        public void Keep()
        {
            if (!Changed) return;
            var hp = Sheet.Derived(Of).MaxHp;
            Of.SkillBought = new Dictionary<string, int>(Now.SkillBought);
            Of.UnspentSkill = Now.UnspentSkill;
            Of.Perks = new Dictionary<string, int>(Now.Perks);
            Of.PendingPerks = Now.PendingPerks;
            if (Of.Hp > 0) Of.Hp += Math.Max(0, Sheet.Derived(Of).MaxHp - hp);
            Now = Copy(Of); _picked.Clear();
        }

        // ---- what the page says ---------------------------------------------------------------------------------------

        /// <summary>Whether a person has something to spend that can be spent (the mark on their portrait).</summary>
        public static bool Waiting(CharacterSheet s) =>
            s != null && (s.UnspentSkill > 0 && Rules.Skills.Any(k => Sheet.Skill(s, k) < Rules.SkillMax) || s.PendingPerks > 0 && Registry.Perks.Keys.Any(p => Sheet.PerkAvailable(s, p)));

        /// <summary>How far a person is through their level: the experience since it began, and what the next one takes (0 at the top).</summary>
        public static (int Into, int Of) Progress(CharacterSheet s) =>
            s.Level >= Rules.LevelCap ? (0, 0) : (Math.Max(0, s.Xp - Rules.XpForLevel(s.Level)), Rules.XpForLevel(s.Level + 1) - Rules.XpForLevel(s.Level));

        /// <summary>What a perk asks for, and what of it a person has.</summary>
        public static List<PerkNeed> Needs(CharacterSheet s, string id)
        {
            var needs = new List<PerkNeed>();
            if (!Registry.Perks.TryGetValue(id, out var p)) return needs;
            void Add(string kind, string of, int need, int has) => needs.Add(new PerkNeed { Kind = kind, Id = of, Needs = need, Has = has, Met = has >= need });
            if (p.Req.Level > 0) Add("level", null, p.Req.Level, s.Level);
            if (p.Req.Attrs != null) foreach (var kv in p.Req.Attrs) Add("attr", kv.Key, kv.Value, Sheet.Attr(s, kv.Key));
            if (p.Req.Skills != null) foreach (var kv in p.Req.Skills) Add("skill", kv.Key, kv.Value, Sheet.Skill(s, kv.Key));
            if (p.Req.NotTraits != null)
                foreach (var t in p.Req.NotTraits) needs.Add(new PerkNeed { Kind = "trait", Id = t, Met = !s.Traits.Contains(t) });
            return needs;
        }

        public static PerkStanding Standing(CharacterSheet s, string id)
        {
            if (!Registry.Perks.TryGetValue(id, out var p)) return PerkStanding.Closed;
            var rank = s.PerkRank(id);
            if (rank >= (p.Ranks ?? 1)) return PerkStanding.Full;
            if (s.PendingPerks > 0 && Sheet.PerkAvailable(s, id)) return PerkStanding.Open;
            return rank > 0 ? PerkStanding.Had : PerkStanding.Closed;
        }

        /// <summary>The perks in the order the page lists them: those that can be taken now, those had, then the rest by how near
        /// they are (the fewest things missing, the lowest level).</summary>
        public static List<string> Perks(CharacterSheet s)
        {
            int Order(PerkStanding x) => x == PerkStanding.Open ? 0 : x == PerkStanding.Closed ? 2 : 1;
            return Registry.Perks.Keys
                .Select(id => (id, at: Standing(s, id), missing: Needs(s, id).Count(n => !n.Met), level: Registry.Perks[id].Req.Level))
                .OrderBy(x => Order(x.at)).ThenBy(x => Order(x.at) == 2 ? x.missing : 0).ThenBy(x => Order(x.at) == 1 ? 0 : x.level)
                .ThenBy(x => Registry.Perks[x.id].Name, StringComparer.Ordinal).Select(x => x.id).ToList();
        }
    }
}
