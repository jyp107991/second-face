using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Inventory;
using SecondFace.Core.Stats;

namespace SecondFace.Core.Combat
{
    /// <summary>A fighter's implants in a fight: which of them work now, and the numbers of what they do
    /// (<see cref="Bionics"/> has what a use costs).</summary>
    public static class Wired
    {
        /// <summary>The start of a mark in <see cref="Combatant.Used"/> that a turn's start wipes.</summary>
        public const string ThisTurn = "turn:";
        private const string Uses = "use:";

        public const int OverclockAp = 3, OverclockDebt = 1;
        /// <summary>How near a held shot has to be to catch someone at a dash (m).</summary>
        public const double DashShort = 6;
        /// <summary>What is left of the armour of someone read, and the crit a wired eye adds to any aimed shot.</summary>
        public const double ReadShare = 0.5;
        public const int OpticsCrit = 5;
        /// <summary>The aim someone linked loses while it lasts.</summary>
        public const int LinkAim = 25;
        public const int BreakMin = 10, BreakMax = 18, StaggerAp = 2;
        public const double BreakArmour = 0.5;
        /// <summary>The blow as a weapon: what the hits' own code (sounds, clips, reach) asks of one.</summary>
        public static readonly WeaponDef Arm = new() { Skill = "melee", Kind = "unarmed", Hands = 1, Dmg = new[] { BreakMin, BreakMax }, DmgType = "blunt", Ap = 4, Range = 1, Durability = 0 };

        public const string SecondHeart = "second_heart";
        public static int HeartHp(CharacterSheet s) => Math.Max(5, Num.RoundInt(Sheet.Derived(s).MaxHp * 0.1));

        /// <summary>Their implants are out: an episode has cut them, or somebody has reached in.</summary>
        public static bool Out(Combatant c) => Status.Has(c, Status.CutOut) || Status.Has(c, Status.Linked);

        /// <summary>Whether they have an ability and it works now (a piece in repair, not cut out; what is in the organs goes on by
        /// itself).</summary>
        public static bool Has(Combatant c, string ability)
        {
            var s = c?.Sheet;
            if (s?.Chrome == null || s.Chrome.Count == 0) return false;
            var found = false;
            foreach (var p in s.Chrome.Values)
                if (p != null && p.Condition >= Chrome.Working && Chrome.Def(p.Id)?.Abilities?.Contains(ability) == true) { found = true; break; }
            return found && (Bionics.Of(ability)?.Organ == true || !Out(c));
        }

        /// <summary>The Drift one use costs them now: more with each use in the same fight where the table says so, half for one whose
        /// implants answer to them (Override).</summary>
        public static int DriftOf(Combatant c, Bionic b)
        {
            var d = b.Drift + b.Step * TimesUsed(c, b);
            return d > 0 && Chrome.Mastered(c.Sheet) ? (d + 1) / 2 : d;
        }

        public static int TimesUsed(Combatant c, Bionic b)
        {
            var n = 0;
            foreach (var k in c.Used) if (k.StartsWith(Uses + b.Id + ":", StringComparison.Ordinal)) n++;
            return n;
        }

        internal static void Mark(Combatant c, Bionic b)
        {
            c.Used.Add(Uses + b.Id + ":" + TimesUsed(c, b));
            if (b.OnceATurn) c.Used.Add(ThisTurn + b.Id);
        }

        /// <summary>An aimed shot by the one who has read them: it goes where there is least armour.</summary>
        public static bool Reads(Combatant att, Combatant def, string aimed) =>
            CombatRules.AtPart(aimed) && att?.Id != null && Status.Get(def, Status.Read)?.From == att.Id;
    }

    /// <summary>
    /// A Drift episode (DESIGN §2c.1): the body and what is in it fall out of step. From Drift 75 (<see cref="Chrome.EpisodeChance"/>) the
    /// die is thrown as each of their turns begins and on every use of an implant, at the Drift the use leaves them with. One of three
    /// comes: the shakes (aim lost), a lock-up (half the AP they have) or the implants cut out. It passes by the end of their next turn at the
    /// latest, does no harm by itself, never takes a whole turn, and lets off some of the Drift; another cannot come while it lasts.
    /// </summary>
    public static class Episodes
    {
        public const int ShakesAim = 20, Discharge = 10;
        public static readonly IReadOnlyList<string> Kinds = new[] { Status.Shakes, Status.LockUp, Status.CutOut };

        public static bool Lasts(Combatant c)
        {
            foreach (var k in Kinds) if (Status.Has(c, k)) return true;
            return false;
        }

        /// <summary>The chance of one now, or after so much more Drift (0..1).</summary>
        public static double Chance(Combatant c, double more = 0) =>
            !Bionics.Any(c.Sheet) || Lasts(c) ? 0 : Chrome.EpisodeChance(Math.Min(100, (c.Sheet.Drift ?? 0) + more));

        /// <summary>The die at a turn's start. No die is thrown where there is no chance of one, so nobody else's dice move.</summary>
        internal static string TurnStart(Rng rng, Combatant c, List<string> lines) => c.Stunned || c.Sheet.Hp <= 0 ? null : Throw(rng, c, lines, true);

        /// <summary>The die after an implant was used.</summary>
        internal static string OnUse(Rng rng, Combatant c, List<string> lines) => c.Sheet.Hp <= 0 ? null : Throw(rng, c, lines, false);

        private static string Throw(Rng rng, Combatant c, List<string> lines, bool starts)
        {
            var chance = Chance(c);
            if (chance <= 0 || !rng.Chance(chance)) return null;
            var kind = rng.Pick(Kinds);
            Bionics.Strain(c.Sheet, -Discharge);
            var power = 0;
            // (a turn that is just beginning, or one already spent: half of what they would have had)
            var ahead = starts || c.Ap < 2;
            if (kind == Status.LockUp)
            {
                if (ahead) power = Math.Max(0, CombatRules.MaxAp(c) - Status.ApChange(c)) / 2;
                else c.Ap -= (c.Ap + 1) / 2;
            }
            var s = Status.Add(c, kind, 1, power);
            // (one that begins with the turn ends with it, as does a lock-up paid for on the spot; the others last through their next)
            if (starts || (kind == Status.LockUp && !ahead)) s.Fresh = false;
            lines?.Add(kind == Status.Shakes ? $"Drift episode: {c.Name} has tremors." : kind == Status.LockUp ? $"Drift episode: {c.Name} locks up." : $"Drift episode: {c.Name}'s implants go offline.");
            return kind;
        }
    }

    /// <summary>One use of an implant before it is made: whether it can be and why not, what it costs, the chance that it brings on an
    /// episode, and that it takes (null: it cannot fail).</summary>
    public sealed class BionicPlan
    {
        public Bionic Def;
        public BattleUnit Target;
        public bool Ok;
        public string Reason;
        public int Ap, Drift;
        /// <summary>The chance of an episode once it is done (0..1).</summary>
        public double Episode;
        public int? Chance;
        /// <summary>The harm it would do, after armour (a blow of the arm).</summary>
        public int Min, Max;
    }

    /// <summary>A dash before it is made: with what any use has, the run and the held shots near enough to catch it.</summary>
    public sealed class DashPlan
    {
        public BionicPlan Use;
        public bool Ok => Use.Ok;
        public string Reason => Use.Reason;
        public double X, Z, Metres;
        public IReadOnlyList<(double X, double Z)> Path = Array.Empty<(double, double)>();
        public SurfaceCell Hazard;
        public readonly List<(BattleUnit Watcher, double X, double Z)> Reactions = new();
    }

    /// <summary>What an implant did.</summary>
    public sealed class BionicResult
    {
        public BionicPlan Plan;
        public bool Done;
        /// <summary>It took (a link that held, a blow that landed; true for what cannot fail).</summary>
        public bool Took;
        /// <summary>The blow of the arm, as any hit is shown.</summary>
        public BattleHit Hit;
        /// <summary>Whom a scan brought out of hiding.</summary>
        public readonly List<BattleUnit> Found = new();
        /// <summary>The episode it brought on (a status id; null: none).</summary>
        public string Episode;
    }

    /// <summary>The implants in the fight (COMBAT.md C8): each asks first (<see cref="PlanBionic"/>, <see cref="PlanDash"/>), so the interface
    /// says the AP, the Drift and the risk before anything is done; each is paid for whether or not it takes.</summary>
    public sealed partial class Battle
    {
        /// <summary>How many times an implant has been used in the fight (a walk before one cannot be taken back).</summary>
        internal int BionicsUsed;

        /// <summary>The verbs their implants give them, in the table's order (none for most people).</summary>
        public static List<Bionic> VerbsOf(BattleUnit u)
        {
            var l = new List<Bionic>();
            if (u?.C?.Sheet?.Chrome == null || u.C.Sheet.Chrome.Count == 0) return l;
            foreach (var b in Bionics.All) if (b.Active && Sheet.HasFlag(u.C.Sheet, b.Ability)) l.Add(b);
            return l;
        }

        /// <summary>A machine: what a link takes hold of whole.</summary>
        public static bool IsMachine(BattleUnit t) => t != null && Archetypes.Of(t) == Archetypes.Machine;

        /// <summary>Whether there is anything in them a link could reach.</summary>
        public static bool Linkable(BattleUnit t) => IsMachine(t) || (t != null && Bionics.Networked(t.C.Sheet));

        /// <summary>A use weighed. An enemy's verb without a target asks whether there is anyone it could be used on.</summary>
        public BionicPlan PlanBionic(BattleUnit u, string id, BattleUnit t = null)
        {
            var b = Bionics.Of(id);
            var p = new BionicPlan { Def = b, Target = t };
            if (b == null || !b.Active || u == null || !Sheet.HasFlag(u.C.Sheet, b.Ability)) { p.Reason = "Not now"; return p; }
            p.Ap = b.Ap; p.Drift = Wired.DriftOf(u.C, b);
            p.Episode = Episodes.Chance(u.C, p.Drift);
            p.Reason = !u.InFight || u.C.Stunned ? "Not now"
                : Status.Has(u.C, Status.CutOut) ? "Implants cut out" : Status.Has(u.C, Status.Linked) ? "Implants jammed"
                : b.OnceATurn && u.C.Used.Contains(Wired.ThisTurn + b.Id) ? "Used this turn"
                : b.Id == "scan" && Status.Has(u.C, Status.Scanning) ? "Already scanning"
                : b.Id == "dash" && u.C.Stance != Stances.Stand ? "Stand up first" : null;
            if (p.Reason == null && b.Kind == "foe")
            {
                if (t != null) p.Reason = OnFoe(u, t, b, p);
                else
                {
                    var why = EnemiesOf(u).Where(f => !f.Hidden).Select(f => OnFoe(u, f, b, null)).ToList();
                    // (the one thing wrong with all of them, or that none is near enough)
                    if (!why.Contains(null)) p.Reason = why.Count > 0 && why[0] is "Nothing to link" or "Needs a gun" && why.All(w => w == why[0]) ? why[0] : "Nobody in reach";
                }
            }
            if (p.Reason == null && u.C.Ap < p.Ap) p.Reason = $"Needs {p.Ap} AP";
            p.Ok = p.Reason == null;
            return p;
        }

        /// <summary>Why a verb cannot be used on this enemy (null: it can); its odds and harm into the plan.</summary>
        private string OnFoe(BattleUnit u, BattleUnit t, Bionic b, BionicPlan p)
        {
            if (u == t || u.Hostile == t.Hostile) return "Not now";
            if (!t.InFight || t.Surrendered) return "Out of the fight";
            switch (b.Id)
            {
                case "read":
                    if (CombatRules.IsMelee(CombatRules.WeaponOf(u.C).def)) return "Needs a gun";
                    if (Status.Get(t.C, Status.Read)?.From == u.C.Id) return "Read already";
                    return Sees(u, t) || SeesHeat(u, u.PX, u.PZ, t) ? null : "No line of sight";
                case "link":
                    if (!Linkable(t)) return "Nothing to link";
                    if (p != null) p.Chance = LinkChance(u, t);
                    if (IsMachine(t) ? t.C.Stunned : Status.Has(t.C, Status.Linked)) return "Linked already";
                    if (Distance(u, t) > b.Range) return "Too far to link";
                    return Sees(u, t) || SeesHeat(u, u.PX, u.PZ, t) ? null : "No line of sight";
                case "break":
                    if (p != null) { p.Chance = BreakChance(u, t); (p.Min, p.Max) = (BreakHarm(u, t, Wired.BreakMin), BreakHarm(u, t, Wired.BreakMax)); }
                    if (u.C.Stance == Stances.Prone) return "Stand up first";
                    return Distance(u, t) > Near ? "Out of reach" : null;
            }
            return "Not now";
        }

        /// <summary>The odds of a link: Science against the grit of whoever wears it; a machine has none.</summary>
        public static int LinkChance(BattleUnit u, BattleUnit t) =>
            (int)Num.Clamp(35 + Num.RoundInt(Sheet.Skill(u.C.Sheet, "science") * 0.6) - (IsMachine(t) ? 0 : 3 * Sheet.Attr(t.C.Sheet, "grit")), 10, 95);

        /// <summary>The odds of the arm's blow: Melee against their Reflex, the statuses of the one striking and the side's difficulty.</summary>
        public int BreakChance(BattleUnit u, BattleUnit t) =>
            (int)Num.Clamp(50 + Sheet.Skill(u.C.Sheet, "melee") / 2 - 2 * Sheet.Attr(t.C.Sheet, "reflex") + (t.C.Stance == Stances.Prone ? 20 : 0)
                - Status.AimPenalty(u.C, true) + Num.RoundInt(u.Hostile ? EnemyHitMod : 0), 20, 95);

        /// <summary>What the arm's blow does with a roll of the die: strength and practice behind it as behind any, half their armour in
        /// front of it.</summary>
        private int BreakHarm(BattleUnit u, BattleUnit t, int roll)
        {
            var mods = Sheet.AllMods(u.C.Sheet);
            var d = (roll + CombatRules.Strength(u.C.Sheet, mods)) * CombatRules.Practised(u.C.Sheet, Wired.Arm, mods) * (u.Hostile ? EnemyDmgMul : 1);
            var dd = Sheet.Derived(t.C.Sheet);
            return Math.Max(1, Num.RoundInt((d - dd.Dt * Wired.BreakArmour) * (1 - Math.Min(90, dd.Dr) * Wired.BreakArmour / 100.0)));
        }

        /// <summary>Uses an implant (all but a dash, which has a body to move: <see cref="BeginDash"/>).</summary>
        public BionicResult UseBionic(BattleUnit u, string id, BattleUnit t = null)
        {
            var p = PlanBionic(u, id, t);
            var r = new BionicResult { Plan = p };
            if (p.Ok && ((p.Def.Kind == "foe" && t == null) || p.Def.Kind == "ground")) { p.Ok = false; p.Reason = "Not now"; }
            if (!p.Ok) { if (u.C.IsPlayer) Say(p.Reason); return r; }
            Pay(u, p);
            r.Done = r.Took = true;
            switch (p.Def.Id)
            {
                case "overclock":
                    u.C.Ap += Wired.OverclockAp;
                    // (put on anew: the turn it is used in never counts against it)
                    Status.Remove(u.C, Status.Overclocked);
                    Status.Add(u.C, Status.Overclocked, 1, Wired.OverclockDebt);
                    Say($"{u.C.Name} uses Overclock.");
                    break;
                case "scan":
                    Status.Add(u.C, Status.Scanning, 1);
                    Say($"{u.C.Name} uses Thermal Scan.");
                    foreach (var f in EnemiesOf(u).Where(f => (f.Hidden || f.C.Unseen) && Distance(u, f) <= p.Def.Range).ToList())
                    {
                        Say($"{u.C.Name} spots {f.C.Name}.");
                        Reveal(f);
                        r.Found.Add(f);
                    }
                    break;
                case "read":
                    Face(u, t.PX, t.PZ, aims: true);
                    Status.Remove(t.C, Status.Read);
                    Status.Add(t.C, Status.Read, 2, 0, u.C.Id);
                    Say($"{u.C.Name} analyses {t.C.Name}.");
                    break;
                case "link":
                    Face(u, t.PX, t.PZ);
                    r.Took = Rng.Next() * 100 < p.Chance;
                    if (!r.Took) { Say($"{t.C.Name} resists {u.C.Name}'s hack."); break; }
                    t.Watch = null;
                    if (IsMachine(t)) { t.C.Stunned = true; Say($"{u.C.Name} hacks {t.C.Name}: offline."); }
                    else { Status.Add(t.C, Status.Linked, 1, 0, u.C.Id); Say($"{u.C.Name} hacks {t.C.Name}'s implants."); }
                    break;
                case "break":
                    r.Hit = Swing(u, t, p.Chance ?? 0);
                    r.Took = r.Hit.Result.Hits[0].Hit;
                    break;
            }
            Settle(u, r);
            return r;
        }

        /// <summary>The arm's blow: a hit like any other to what follows it (nerve, a fall, the clips, the numbers).</summary>
        private BattleHit Swing(BattleUnit u, BattleUnit t, int chance)
        {
            Reveal(u);
            var hit = new BattleHit { Attacker = u, Defender = t, Weapon = Wired.Arm, Kind = "break", Facing = Face(u, t.PX, t.PZ), Result = new AttackResult { RoundsFired = 1 } };
            var h = new HitResult { Part = "torso", Hit = Rng.Next() * 100 < chance };
            hit.Result.Hits.Add(h);
            if (h.Hit)
            {
                h.Damage = hit.Result.Damage = BreakHarm(u, t, Rng.Int(Wired.BreakMin, Wired.BreakMax));
                t.C.Sheet.Hp = Math.Max(0, t.C.Sheet.Hp - h.Damage);
                h.Saved = CombatRules.SavedBy(t.C);
                h.Killed = hit.Result.Killed = t.C.Sheet.Hp <= 0;
                t.Watch = null;
                if (!h.Killed) Status.Add(t.C, Status.Staggered, 1, Wired.StaggerAp, u.C.Id);
                hit.Result.Messages.Add($"{u.C.Name} hits {t.C.Name} with Power Strike for {h.Damage}.");
                if (h.Killed) hit.Result.Messages.Add($"{t.C.Name} is killed.");
            }
            else hit.Result.Messages.Add($"{u.C.Name} misses with Power Strike.");
            foreach (var m in hit.Result.Messages) Say(m);
            AfterHit(hit);
            OrderRounds(hit, true);
            History.Add(hit);
            return hit;
        }

        private void Pay(BattleUnit u, BionicPlan p)
        {
            BionicsUsed++;
            u.C.Ap -= p.Ap;
            Bionics.Strain(u.C.Sheet, p.Drift);
            Wired.Mark(u.C, p.Def);
        }

        /// <summary>The die for the Drift a use has left them with.</summary>
        private void Settle(BattleUnit u, BionicResult r)
        {
            var lines = new List<string>();
            r.Episode = u.InFight ? Episodes.OnUse(Rng, u.C, lines) : null;
            foreach (var l in lines) Say(l);
            ClearTurnCaches();
        }

        // ---- heat ---------------------------------------------------------------------------------------------------------

        /// <summary>Someone scanning sees an enemy through smoke (never through a wall, to shoot at: <see cref="SeenThrough"/>).</summary>
        private bool SeesHeat(BattleUnit u, double x, double z, BattleUnit t) =>
            Status.Has(u.C, Status.Scanning) && !Status.Has(u.C, Status.Blinded) && Tactics.Dist(x, z, t.PX, t.PZ) <= Bionics.Of(Bionics.Scan).Range && LosCached(x, z, t);

        /// <summary>The enemies nobody of a side has in view and one of it who is scanning sees all the same, through walls or smoke: where
        /// they stand, how they are and the shot they hold.</summary>
        public List<BattleUnit> SeenThrough(bool hostile = false)
        {
            var l = new List<BattleUnit>();
            var eyes = Units.Where(o => o.Hostile == hostile && o.InFight && !o.Surrendered).ToList();
            var scan = eyes.Where(o => Status.Has(o.C, Status.Scanning)).ToList();
            if (scan.Count == 0) return l;
            var range = Bionics.Of(Bionics.Scan).Range;
            foreach (var f in Units)
                if (f.Hostile != hostile && f.InFight && scan.Any(s => Distance(s, f) <= range) && !eyes.Any(o => Sees(o, f))) l.Add(f);
            return l;
        }

        // ---- the dash -----------------------------------------------------------------------------------------------------

        private (BattleUnit Unit, BionicPlan Plan, int Left) _dash;
        private bool _running;

        /// <summary>Whether someone at a dash is out of a held shot's reach (asked by the sight lines while the run is resolved, and only
        /// then).</summary>
        private bool Outrun(double ax, double az, double bx, double bz) => _running && Tactics.Dist(ax, az, bx, bz) > Wired.DashShort;

        /// <summary>A dash to a point: on one's feet, along a way of up to the ability's reach, for its own AP whatever the length.</summary>
        public DashPlan PlanDash(BattleUnit u, double x, double z)
        {
            var d = new DashPlan { Use = PlanBionic(u, "dash"), X = x, Z = z };
            var p = d.Use;
            if (p.Reason == "Not now") return d;
            d.Path = PathFor(u, x, z);
            for (var i = 1; i < d.Path.Count; i++) d.Metres += Tactics.Dist(d.Path[i - 1].X, d.Path[i - 1].Z, d.Path[i].X, d.Path[i].Z);
            if (d.Path.Count < 2 || d.Metres < 0.5 || MoveCost(u, x, z) == int.MaxValue) p.Reason ??= "No way there";
            else if (d.Metres > p.Def.Range + 0.05) p.Reason ??= "Too far to dash";
            p.Ok = p.Reason == null;
            if (d.Path.Count < 2) return d;
            d.Hazard = Surfaces.Count > 0 ? Surfaces.HazardOn(d.Path) : null;
            var watchers = Units.Where(w => w.InFight && w.Hostile != u.Hostile && w.Watch != null).ToList();
            if (watchers.Count == 0) return d;
            var fired = new HashSet<BattleUnit>();
            _running = true;
            try
            {
                SurfaceGrid.ForEachStep(d.Path, 0.75, (px, pz, step) =>
                {
                    if (step <= 0) return true;
                    foreach (var w in watchers) if (!fired.Contains(w) && Triggers(w, u, px, pz, Tactics.Dist(u.PX, u.PZ, px, pz))) { fired.Add(w); d.Reactions.Add((w, px, pz)); }
                    return true;
                });
            }
            finally { _running = false; }
            return d;
        }

        /// <summary>The dash begins: paid for, and the AP of the walk lent (as a charge's are) until <see cref="EndDash"/>. Null when it cannot
        /// be made.</summary>
        public DashPlan BeginDash(BattleUnit u, double x, double z)
        {
            var d = PlanDash(u, x, z);
            if (!d.Ok) { if (u.C.IsPlayer) Say(d.Reason); return null; }
            Pay(u, d.Use);
            _dash = (u, d.Use, u.C.Ap);
            // (oil on the way counts twice, and a path measured by the body's own ground may be a little longer)
            u.C.Ap = (int)Math.Ceiling(d.Metres * 2.5 / MetresPerAp) + 3;
            Say($"{u.C.Name} dashes.");
            return d;
        }

        /// <summary>A walk as it is made (<see cref="Moved"/>), or the run of a dash, which only the held shots near it can catch.</summary>
        public MoveOutcome Walked(BattleUnit u, double x, double z, double metres)
        {
            _running = _dash.Unit != null && _dash.Unit == u;
            try
            {
                var o = Moved(u, x, z, metres);
                foreach (var r in o.Reactions) HeldBlow(r);
                return o;
            }
            finally { _running = false; }
        }

        /// <summary>The dash is over: the AP as it leaves them, and the die for its Drift.</summary>
        public BionicResult EndDash(BattleUnit u)
        {
            var r = new BionicResult();
            if (_dash.Unit == null || _dash.Unit != u) return r;
            r.Plan = _dash.Plan; r.Done = r.Took = true;
            u.C.Ap = _dash.Left;
            _dash = default;
            Settle(u, r);
            return r;
        }

        /// <summary>A dash with no body to move (tests, an auto-resolve).</summary>
        public BionicResult Dash(BattleUnit u, double x, double z)
        {
            var d = BeginDash(u, x, z);
            if (d == null) return new BionicResult { Plan = PlanDash(u, x, z).Use };
            var metres = Math.Min(d.Metres, ToMine(u, d.Path));
            var end = metres >= d.Metres - 1e-6 ? (d.X, d.Z) : Along(d.Path, metres);
            Walked(u, end.Item1, end.Item2, metres);
            if (u.Alive) Trip(u);
            return EndDash(u);
        }
    }
}
