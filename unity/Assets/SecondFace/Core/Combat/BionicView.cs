using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Stats;

namespace SecondFace.Core.Combat
{
    /// <summary>An implant's verb as its button shows it: the name, what it does in a line, what it costs (AP, Drift), the chance of an
    /// episode once it is used, and why not when it cannot be.</summary>
    public sealed class BionicCard
    {
        public Bionic Def;
        public BionicPlan Plan;
        public string Id => Def.Id;
        public bool Ok => Plan.Ok;
        public string Name, Does, Cost, Risk, Why;
    }

    /// <summary>The implants in words (COMBAT.md C8), for the fight's buttons, the surgery's table and the character page: all from the one
    /// table and the rules' own numbers, so that what is promised is what is done.</summary>
    public static class BionicView
    {
        /// <summary>The verbs of the one acting, usable or not, in the table's order. Empty for anyone without such a piece.</summary>
        public static List<BionicCard> Cards(Battle b, BattleUnit u, Words w) => Battle.VerbsOf(u).Select(v => Card(b.PlanBionic(u, v.Id), w, u.C.Sheet)).ToList();

        public static BionicCard Card(BionicPlan p, Words w, CharacterSheet s = null) => new()
        {
            Def = p.Def, Plan = p, Name = Name(p.Def, w), Does = Does(p.Def, w, s), Cost = Cost(p, w), Risk = Risk(p, w),
            Why = p.Ok ? null : ShotCard.WhyText(p.Reason, w),
        };

        public static string Name(Bionic v, Words w) => w("bionic." + v.Id);

        /// <summary>"2 AP · Drift +4".</summary>
        public static string Cost(BionicPlan p, Words w) => w("bionic.cost", p.Ap, p.Drift);

        /// <summary>The chance of an episode once it is done, always said, none included.</summary>
        public static string Risk(BionicPlan p, Words w) => p.Episode > 0 ? w("bionic.risk", Percent(p.Episode)) : w("bionic.risk.none");

        /// <summary>A verb over a foe on the radial, in two short lines: the odds where it can fail and the AP, then the Drift. (Where a use
        /// risks an episode the fight shows its whole card and asks for a second tap: <see cref="Lines"/>.)</summary>
        public static string Note(BionicPlan p, Words w) => !p.Ok ? ShotCard.WhyText(p.Reason, w)
            : (p.Chance != null ? w("combat.odds", p.Chance.Value, p.Ap) : w("combat.card.ap", p.Ap)) + "\n" + w("bionic.drift", p.Drift);

        /// <summary>A use over someone or somewhere, line by line, before it is made: what it would do to them, what it costs, the risk.</summary>
        public static List<string> Lines(BionicPlan p, Words w)
        {
            var l = new List<string>();
            if (p.Max > 0) l.Add(w("combat.card.damage", p.Min, p.Max));
            l.Add(Cost(p, w));
            l.Add(Risk(p, w));
            return l;
        }

        /// <summary>A use's name and odds: "Link · 62%".</summary>
        public static string Headline(BionicPlan p, Words w) => p.Chance != null ? w("combat.chance", Name(p.Def, w), p.Chance.Value) : Name(p.Def, w);

        /// <summary>A bolt before it is made: how far, what it costs, the risk, who is near enough to fire at it, the cover where it ends
        /// (<paramref name="end"/>: the same place as a walk's card has it).</summary>
        public static (string Headline, List<string> Lines) Dash(DashPlan p, MoveCard end, Words w)
        {
            var l = Lines(p.Use, w);
            foreach (var (watcher, _, _) in p.Reactions) l.Add(w("combat.bionic.caught", watcher.C.Name));
            if (p.Hazard != null) l.Add(w("combat.move.hazard", w(MoveCard.HazardKey(p.Hazard))));
            if (end?.CoverLine != null && p.Ok) l.Add(end.CoverLine);
            return (w("combat.bionic.metres", Name(p.Use.Def, w), Num.RoundInt(p.Metres)), l);
        }

        /// <summary>A chance in whole per cent: never "0%" for something that can happen.</summary>
        public static int Percent(double p) => p <= 0 ? 0 : Math.Max(1, Num.RoundInt(p * 100));

        /// <summary>What an ability does, in a line or two, with the rules' own numbers.</summary>
        public static string Does(Bionic v, Words w, CharacterSheet s = null)
        {
            switch (v.Id)
            {
                case "overclock": return w("bionic.overclock.does", Wired.OverclockAp, Wired.OverclockDebt);
                case "dash": return w("bionic.dash.does", v.Range, Wired.DashShort);
                case "scan": return w("bionic.scan.does", v.Range);
                case "read": return w("bionic.read.does", Wired.OpticsCrit);
                case "link": return w("bionic.link.does", Wired.LinkAim, v.Range);
                case "break": return w("bionic.break.does", Wired.BreakMin, Wired.BreakMax, Wired.StaggerAp);
                case "heart": return s != null ? w("bionic.heart.does", Wired.HeartHp(s), v.Drift) : w("bionic.heart.does_any", v.Drift);
                default: return w("bionic." + v.Id + ".does");
            }
        }

        /// <summary>What a piece's abilities do, for the surgery's table and the character page: the name, the cost of a use where there is
        /// one, the line.</summary>
        public static List<(string Name, string Cost, string Does)> OfPiece(ChromeDef def, Words w, CharacterSheet s = null)
        {
            var l = new List<(string, string, string)>();
            foreach (var a in def?.Abilities ?? new List<string>())
            {
                var v = Bionics.Of(a);
                if (v != null) l.Add((Name(v, w), v.Active ? w("bionic.cost", v.Ap, v.Drift) : v.Kind == "talk" && v.Drift > 0 ? w("bionic.drift", v.Drift) : null, Does(v, w, s)));
            }
            return l;
        }

        /// <summary>Drift as anyone can read it outside a fight: how much, the band, what it risks in the next fight, and what brings it down.
        /// The second is empty for a body with nothing in it.</summary>
        public static (string Level, string Risk) Drift(CharacterSheet s, int baseline, Words w)
        {
            var drift = Num.RoundInt(s.Drift ?? 0);
            var level = w("drift.level", drift, w("surgery.drift." + Chrome.DriftBand(s.Drift ?? 0)));
            if (!Bionics.Any(s)) return (level, null);
            var risk = Bionics.Risk(s);
            var line = risk > 0 ? w("drift.risk", Percent(risk)) : w("drift.safe", Math.Max(1, (int)Math.Ceiling(75 - (s.Drift ?? 0))));
            return (level, line + " " + (drift > baseline + 1 ? w("drift.rest", baseline) : w("drift.settled", baseline)));
        }
    }
}
