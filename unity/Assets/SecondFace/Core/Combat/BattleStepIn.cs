using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.Combat
{
    /// <summary>A field whose walks go by its cells' centres (<see cref="GridField"/>): it says itself whether the straight line between two
    /// points is open ground, which the length of its path does not.</summary>
    public interface ICellField { bool LineOpen(double ax, double az, double bx, double bz); }

    /// <summary>The step before a blow, as planned or taken (<see cref="Battle.PlanStep"/>): from where to where, the distance the blow wants
    /// (<see cref="Battle.Contact"/>) and the one it is struck from, and why that is farther (null: it is not).</summary>
    public sealed class BlowStep
    {
        public BattleUnit Unit, Target;
        public double FromX, FromZ, X, Z, TargetX, TargetZ;
        /// <summary>Metres stepped (0: struck from where they stood).</summary>
        public double Metres;
        public double Contact, Distance;
        public string Reason;
        public bool Taken => Metres > 0;
        public override string ToString() => $"{Unit} -> {Target}: {Metres:0.00} m, struck from {Distance:0.00} (contact {Contact:0.00}{(Reason != null ? ", " + Reason : "")})";
    }

    /// <summary>
    /// The step of "an arm's length and a step" (<see cref="CombatRules.MeleeReach"/>; COMBAT.md C11). A blow may be struck at anyone within
    /// the reach (1.8 m, the spear 3.4), and the captured blows carry 0.5 to 1.3 m: whoever strikes from farther than theirs carries first
    /// steps up to contact, straight at the target or a little round it. The step is part of the reach already paid for: no AP, no dice, no
    /// held shot that the blow itself would not have drawn from the old place, and no change to the odds. It never goes into fire, chem,
    /// current or a mine, or through a wall: then the blow is struck from where they stand. It pushes nobody and ends no nearer than
    /// <see cref="Apart"/> to anyone: in a crowd the blow is struck from as near as there is room. The step says why. Every blow steps by
    /// the same rule: an attack that misses, an answer (Riposte), a blow carried on (Follow-Through), a held one (a guard), a shove, a
    /// hold, a disarm, an implant's arm.
    /// </summary>
    public sealed partial class Battle
    {
        /// <summary>The nearest two people stand to each other (m, place to place).</summary>
        public const double Apart = 0.8;
        /// <summary>The surface of a trunk ahead of its place (m), and what the measured reach may be out by (m).</summary>
        private const double Trunk = 0.06, ReachError = 0.10;

        /// <summary>How far ahead of where the striker stood the weapon's tip (or the knuckles) is at the blow's beat (m), man and woman: the
        /// shortest blow of each kind's clips, read off the clips on bodies of real proportions on 2026-12-23 (m1melee's reach_short.py, each
        /// within 0.10 m). A new clip's reach goes here.</summary>
        private static readonly Dictionary<string, (double Man, double Woman)> BlowReach = new()
        {
            ["knife"] = (0.82, 0.67), ["hatchet"] = (0.87, 0.73), ["crowbar"] = (1.10, 0.94), ["machete"] = (1.30, 1.14),
            // (two-handed: the bat, and the crowbar that stands in for the spear: the captured cut of 2026-12-26, read by StepInPlayTests the same day)
            ["bat/2"] = (1.36, 1.24), ["crowbar/2"] = (1.13, 1.00),
            // (a man's captured one-two steps in: its cross, the one hit, is 1.26 m ahead at the beat; read off the clip laid over the game's own arcs, 2026-12-27)
            ["fists"] = (1.26, 0.59),
            // (a hold, a disarm: the hands take hold where they reach on their own, no punch thrown)
            ["grip"] = (0.76, 0.59),
        };

        /// <summary>Every step taken or asked for by a blow, in order (tests, the log).</summary>
        public readonly List<BlowStep> StepsIn = new();

        private static double ReachOf(BattleUnit u, bool hands)
        {
            var (_, inst) = CombatRules.WeaponOf(u.C);
            var held = CombatMotion.For(inst != null && Inventory.Items.Has(inst.Def) ? Inventory.Items.Def(inst.Def) : null, u.C.Id);
            var key = hands ? "grip" : held.Arms == Arms.Club2 ? held.Model + "/2" : held.Arms == Arms.Melee ? held.Model : "fists";
            var r = BlowReach.TryGetValue(key ?? "fists", out var known) ? known : BlowReach["fists"];
            return u.Female ? r.Woman : r.Man;
        }

        /// <summary>The distance a unit's blows are struck from (m, place to place): what they carry, less the measure's error, to the target's
        /// surface; never nearer than two people stand. <paramref name="hands"/>: with the hands, whatever they hold (a grip).</summary>
        public static double Contact(BattleUnit u, bool hands = false) => Math.Max(Apart, ReachOf(u, hands) - ReachError + Trunk);

        /// <summary>The farthest a blow is struck from without a step (m): a step under 15 cm is a shuffle, and is taken only where the blow would
        /// end more than 8 cm short of the body as measured (never one under 5 cm).</summary>
        public static double Touches(BattleUnit u, bool hands = false) => Contact(u, hands) + Math.Max(0.05, Math.Min(0.15, ReachOf(u, hands) + Trunk + 0.08 - Contact(u, hands)));

        /// <summary>The step a unit would take before a blow at another (nothing moves).</summary>
        public BlowStep PlanStep(BattleUnit u, BattleUnit t, bool hands = false)
        {
            var far = Distance(u, t);
            var want = Contact(u, hands);
            var s = new BlowStep { Unit = u, Target = t, FromX = u.PX, FromZ = u.PZ, X = u.PX, Z = u.PZ, TargetX = t.PX, TargetZ = t.PZ, Contact = want, Distance = far };
            if (far <= Touches(u, hands)) return s;
            if (u.C.HeldBy != null || u.C.Stance == Stances.Prone) { s.Reason = u.C.HeldBy != null ? "held" : "on the ground"; return s; }
            var hold = u.C.Holds != null ? Units.FirstOrDefault(o => o.C == u.C.Holds) : null;
            var from = Math.Atan2(u.PX - t.PX, u.PZ - t.PZ);
            // at contact, straight or else round the target, the nearest first; where people leave no room there, as near as they do
            for (var r = want; r < far - 0.05 && (r == want || s.Reason is NoRoom or InTheirWay); r += 0.2)
                for (var k = 0; k <= 8; k++)
                {
                    var a = from + (k + 1) / 2 * (k % 2 == 0 ? -1 : 1) * (Math.PI / 12);
                    double x = t.PX + Math.Sin(a) * r, z = t.PZ + Math.Cos(a) * r;
                    var why = hold != null && Tactics.Dist(x, z, hold.PX, hold.PZ) > Near ? "holds somebody" : StepBarred(u, t, x, z, far - r + 0.4);
                    if (why == null)
                    {
                        s.X = x; s.Z = z; s.Distance = r; s.Metres = Tactics.Dist(u.PX, u.PZ, x, z);
                        if (r == want) s.Reason = null;
                        return s;
                    }
                    s.Reason ??= why;   // (what bars the straight step to contact)
                }
            return s;
        }

        private const string NoRoom = "no room", InTheirWay = "somebody in the way";

        /// <summary>Why a unit cannot step to a place to strike from it (null: it can): the walk there no longer than <paramref name="most"/>.</summary>
        private string StepBarred(BattleUnit u, BattleUnit t, double x, double z, double most)
        {
            foreach (var o in Units)
            {
                // (someone who gave up stands there still; whoever is nearer already may stay as near)
                if (o == u || o == t || !o.Alive || o.Fled && !o.Surrendered) continue;
                var now = Distance(u, o);
                if (Tactics.Dist(x, z, o.PX, o.PZ) < Math.Min(Apart, now) - 1e-6) return NoRoom;
                if (Tactics.SegmentDistance(u.PX, u.PZ, x, z, o.PX, o.PZ, out _) < Math.Min(0.6, now) - 1e-6) return InTheirWay;
            }
            IReadOnlyList<(double X, double Z)> way = new[] { (u.PX, u.PZ), (x, z) };
            if (Geometry is ICellField cells) { if (!cells.LineOpen(u.PX, u.PZ, x, z)) return "a wall or low cover between"; }
            else if (Geometry != null)
            {
                way = Geometry.Path(u, x, z);
                if (way == null || way.Count < 2 || Tactics.Dist(way[way.Count - 1].X, way[way.Count - 1].Z, x, z) > 0.02) return "no way";
                var len = 0.0;
                for (var i = 1; i < way.Count; i++) len += Tactics.Dist(way[i - 1].X, way[i - 1].Z, way[i].X, way[i].Z);
                if (len > most) return "only a long way round";
            }
            if (Surfaces.HazardOn(way) != null) return "a hazard";
            if (!double.IsPositiveInfinity(ToMine(u, way))) return "a mine";
            if (Geometry != null && !Geometry.Standable(u, x, z, out _, out _)) return "no footing";
            if (Geometry != null && !Geometry.SightBetween(x, z, t.PX, t.PZ)) return "a wall or low cover between";
            return null;
        }

        /// <summary>Takes the step before a blow at another: the unit's place is where the blow is struck from, and the Unity side walks the
        /// body there. No AP, no dice, no held shot, and the ground does nothing (it is never a hazard's).</summary>
        public BlowStep StepIn(BattleUnit u, BattleUnit t, bool hands = false)
        {
            var s = PlanStep(u, t, hands);
            if (s.Taken) Shifted(u, s.X, s.Z, "step in", Heading(s.FromX, s.FromZ, s.X, s.Z));
            StepsIn.Add(s);
            return s;
        }

        /// <summary>An attack as it is made: a blow's step, then <see cref="Attack"/> (with a body to move, the Unity side walks it between
        /// <see cref="StepIn"/> and <see cref="Struck"/>). A shot, or a blow that cannot be struck, steps nowhere.</summary>
        public BattleHit Blow(BattleUnit att, BattleUnit def, string aimed = null, bool burst = false) =>
            CombatRules.IsMelee(CombatRules.WeaponOf(att.C).def) && Preview(att, def, aimed, burst).Ok ? Struck(StepIn(att, def), aimed, burst) : Attack(att, def, aimed, burst);

        /// <summary>The blow after its step. A held shot or a guard that could not have answered it from the old place does not answer it from
        /// the new one; a guard's blow comes first, and is a blow with a step of its own; so is an answer to a miss, and a blow carried on.</summary>
        public BattleHit Struck(BlowStep s, string aimed = null, bool burst = false)
        {
            var att = s.Unit; var def = s.Target;
            var held = new List<(Watch W, string Mode)>();
            var first = new List<BattleHit>();
            BattleHit hit = null;
            try
            {
                if (s.Taken)
                    foreach (var o in Units)
                        if (o.InFight && o.Hostile != att.Hostile && o.Watch is { Mode: Watch.Cover or Watch.Guard } w && !Triggers(o, att, s.FromX, s.FromZ, 0)) { held.Add((w, w.Mode)); w.Mode = Watch.Overwatch; }
                var pv = Preview(att, def, aimed, burst);
                if (pv.Ok)
                    foreach (var g in Units.Where(o => o.InFight && o.Hostile != att.Hostile && o.Watch?.Mode == Watch.Guard).ToList())
                    {
                        if (!Triggers(g, att, att.PX, att.PZ, 0)) continue;
                        var r = React(g, att, false);
                        HeldBlow(r);
                        first.Add(r);
                        if (g.Watch != null) { held.Add((g.Watch, Watch.Guard)); g.Watch.Mode = Watch.Overwatch; }   // (once a blow, as any held shot)
                        if (r.Result.Hits.Any(h => h.Hit)) Status.Add(att.C, Status.Suppressed, 1, 1, g.C.Id);
                        if (!att.Alive) break;
                    }
                if (first.Count == 0 || att.Alive && !att.C.Stunned) hit = Attack(att, def, aimed, burst);
                if (hit == null && first.Count > 0)
                {
                    // (as an attack stopped by the shots that answered it: paid for, never struck)
                    att.C.Ap -= pv.Ap; att.Hidden = false;
                    hit = new BattleHit { Attacker = att, Defender = def, Weapon = CombatRules.WeaponOf(att.C).def, Kind = "attack", Facing = Face(att, def.PX, def.PZ, aims: true), Result = new AttackResult() };
                    History.Add(hit);
                }
            }
            finally { foreach (var (w, mode) in held) w.Mode = mode; }
            if (hit == null) return null;
            hit.Interrupts.InsertRange(0, first);
            foreach (var f in hit.Followups) StepUnder(f);
            return hit;
        }

        /// <summary>A guard's blow is struck as any other: a step up to whoever set it off where they now stand, and the clip ordered. One who
        /// has gone by, out of reach at their walk's end, is struck at from the post.</summary>
        internal void HeldBlow(BattleHit r)
        {
            if (r == null || r.Strikes.Count > 0 || !CombatRules.IsMelee(r.Weapon) || !r.Attacker.Alive) return;
            var w = r.Attacker; var t = r.Defender;
            if (Distance(w, t) <= CombatRules.MeleeReach(r.Weapon)) { StepIn(w, t); r.Facing = Face(w, t.PX, t.PZ, aims: true); }
            else StepsIn.Add(new BlowStep { Unit = w, Target = t, FromX = w.PX, FromZ = w.PZ, X = w.PX, Z = w.PZ, TargetX = t.PX, TargetZ = t.PZ, Contact = Contact(w), Distance = Distance(w, t), Reason = "gone by" });
            r.Strikes.Add(OrderPlay(w, CombatMotion.Strike(ArmsOf(w), w.Female, w.Blows++)));
        }

        /// <summary>The step under a follow-up's blow, which the attack has resolved and ordered from where its striker stood: the blow is
        /// moved to start from the step's end, turned to its target, its own travel with it.</summary>
        private void StepUnder(BattleHit f)
        {
            var p = f.Strikes.Count > 0 ? f.Strikes[0] : null;
            if (p == null) return;
            var u = p.Unit; var t = f.Defender;
            double ex = u.PX, ez = u.PZ, ef = u.Facing;
            u.Place(p.FromX, p.FromZ);
            var s = PlanStep(u, t);
            StepsIn.Add(s);
            if (!s.Taken) { u.Place(ex, ez); return; }
            Shifted(u, s.X, s.Z, "step in");
            u.Facing = ef;
            f.Facing = Face(u, t.PX, t.PZ, aims: true);
            var turn = Wrap(f.Facing - p.FromFacing);
            double a = turn * (Math.PI / 180), c = Math.Cos(a), sn = Math.Sin(a), dx = p.RawX - p.FromX, dz = p.RawZ - p.FromZ;
            p.FromX = p.X = s.X; p.FromZ = p.Z = s.Z; p.FromFacing = f.Facing;
            p.RawX = s.X + dx * c + dz * sn; p.RawZ = s.Z - dx * sn + dz * c;
            if (!double.IsNaN(p.Facing)) p.Facing = Wrap(p.Facing + turn);
            if (!p.Shifts) return;
            p.X = p.RawX; p.Z = p.RawZ; p.Snap = 0;
            if (Geometry != null && !Geometry.Standable(u, p.X, p.Z, out var sx, out var sz)) { p.Snap = Tactics.Dist(p.X, p.Z, sx, sz); p.X = sx; p.Z = sz; if (!Snaps.Contains(p)) Snaps.Add(p); }
            Shifted(u, p.X, p.Z, p.State, p.Facing);
        }
    }
}
