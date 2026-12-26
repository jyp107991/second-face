using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Inventory;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.Combat
{
    /// <summary>A throwable laid at someone's feet in the fight (Mine Layer): it goes off under the first of the other side to
    /// walk over it; those it was laid for step round it.</summary>
    public sealed class Mine
    {
        public string Item; public double X, Z; public BattleUnit By;
        /// <summary>A trap that was there already, turned on the enemy (Trapsmith): nobody's to pick up again.</summary>
        public bool Rigged;
    }

    /// <summary>A charge before it is made: whether it can be and why not, its AP, the run's metres and where it ends.</summary>
    public sealed class ChargePlan { public bool Ok; public string Reason; public int Ap; public double Metres, X, Z; }

    /// <summary>A perk (or a second heart) that works once a day, kept between fights (a fight itself only knows what was used in it).</summary>
    public static class OnceADay
    {
        private static readonly string[] Kept = { "not_today", Wired.SecondHeart };
        private static string Flag(string perk, string who) => perk + ":" + who;
        private static double Today(GameState g) => Clock.DayOf(g.Minutes);

        /// <summary>Into a fight: what was used up today is used up in it too.</summary>
        public static void Enter(GameState g, Combatant c) { foreach (var k in Kept) if (g.Flag(Flag(k, c.Id)) is double day && day == Today(g)) c.Used.Add(k); }
        /// <summary>Out of it: what the fight used up is gone for the day.</summary>
        public static void Leave(GameState g, Combatant c) { foreach (var k in Kept) if (c.Used.Contains(k)) g.SetFlag(Flag(k, c.Id), Today(g)); }
    }

    /// <summary>What the perks let a fighter do besides shooting, striking and throwing: a shove, a hold, a charge, a mine, hiding,
    /// a call for a parley, companions in their places as it opens. Each asks (Can..., Plan...) before it does, as the attacks
    /// do, so the interface says what it costs and why it cannot be done now.</summary>
    public sealed partial class Battle
    {
        /// <summary>An arm's length (m), for what is done with the hands.</summary>
        public const double Near = 1.8;
        public const int ShoveAp = 2, GrabAp = 3, MineAp = 3, HideAp = 1, ParleyAp = 2, PlacesAp = 4;
        /// <summary>The longest run into a charge (m): five AP's walking.</summary>
        public const double ChargeMax = 7.5;
        /// <summary>How near a step sets a mine off (m).</summary>
        public const double TripRadius = 1.2;
        /// <summary>How far over their nerve the word has to carry for a side with guns in its hands to stop.</summary>
        public const int ParleyOver = 25;

        private static bool Knows(BattleUnit u, string flag) => u != null && Sheet.HasFlag(u.C.Sheet, flag);

        private (bool Ok, string Reason, int Ap) AtHand(BattleUnit u, BattleUnit t, bool knows, int ap)
        {
            var why = !knows || t == null || u == t || u.Hostile == t.Hostile ? "Not now" : !u.InFight || !t.InFight || t.Surrendered ? "Out of the fight"
                : Distance(u, t) > Near ? "Out of reach" : u.C.Ap < ap ? $"Needs {ap} AP" : null;
            return (why == null, why, ap);
        }

        // ---- a shove (Brute) ----------------------------------------------------------------------------------------------

        public (bool Ok, string Reason, int Ap) CanShove(BattleUnit u, BattleUnit t)
        {
            var c = AtHand(u, t, Knows(u, "shove"), ShoveAp);
            return c.Ok && t.C.Stance == Stances.Prone ? (false, "Already down", c.Ap) : c;
        }

        /// <summary>Puts an enemy at arm's length on the ground: the shot they held is lost, blows find them more easily, and they pay
        /// to get up. No roll and no wound. The two clips are ordered as an attack's are (the blow, then the drop).</summary>
        public bool Shove(BattleUnit u, BattleUnit t, out AppliedPlay push, out AppliedPlay fall)
        {
            push = fall = null;
            var c = CanShove(u, t);
            if (!c.Ok) { if (u.C.IsPlayer) Say(c.Reason); return false; }
            u.C.Ap -= c.Ap;
            Reveal(u);
            Face(u, t.PX, t.PZ);
            push = OrderPlay(u, CombatMotion.Strike(ArmsOf(u), u.Female, u.Blows++));
            var was = t.C.Stance;
            t.C.Stance = Stances.Prone; t.Watch = null;
            fall = OrderPlay(t, StanceClip(was, Stances.Prone));
            Say($"{u.C.Name} shoves {t.C.Name} to the ground.");
            return true;
        }

        // ---- a hold (Grappler) --------------------------------------------------------------------------------------------

        public (bool Ok, string Reason, int Ap) CanGrab(BattleUnit u, BattleUnit t)
        {
            var c = AtHand(u, t, Knows(u, "grab") && !Pit, GrabAp);
            return c.Ok && (u.C.Holds != null || t.C.HeldBy != null) ? (false, "Already held", c.Ap) : c;
        }

        /// <summary>The odds of getting hold of someone: half the Melee skill and the difference in Brawn.</summary>
        public static int GrabChance(Combatant a, Combatant d) =>
            Math.Max(10, Math.Min(95, 45 + Sheet.Skill(a.Sheet, "melee") / 2 + 5 * (Sheet.Attr(a.Sheet, "brawn") - Sheet.Attr(d.Sheet, "brawn"))));

        /// <summary>Takes hold of an enemy at arm's length: until they break free (a try at each of their turns,
        /// <see cref="Status.BreakChance"/>) they lose their turns, and stand between the holder and the other side's fire. Walking off,
        /// going down or being stunned lets go. True when it was tried, whether or not it held (<paramref name="held"/>).</summary>
        public bool Grab(BattleUnit u, BattleUnit t, out bool held)
        {
            held = false;
            var c = CanGrab(u, t);
            if (!c.Ok) { if (u.C.IsPlayer) Say(c.Reason); return false; }
            u.C.Ap -= c.Ap;
            Reveal(u);
            Face(u, t.PX, t.PZ);
            held = Rng.Next() * 100 < GrabChance(u.C, t.C);
            if (!held) { Say($"{t.C.Name} twists out of {u.C.Name}'s hands."); return true; }
            Status.Add(t.C, Status.Grabbed, 99, Sheet.Attr(u.C.Sheet, "brawn"), u.C.Id);
            t.C.HeldBy = u.C; u.C.Holds = t.C;
            t.Watch = null;
            Say($"{u.C.Name} has hold of {t.C.Name}.");
            return true;
        }

        /// <summary>Holds that no longer reach are let go (asked whenever someone has moved, never of a trial's places).</summary>
        private void Loosen()
        {
            if (Trying) return;
            foreach (var u in Units)
            {
                if (u.C.Holds == null) continue;
                var t = Units.FirstOrDefault(o => o.C == u.C.Holds);
                if (t != null && u.InFight && !u.C.Stunned && t.InFight && !t.Surrendered && Distance(u, t) <= Near + 0.4) continue;
                var who = u.C.Holds.Name;
                Status.LetGo(u.C.Holds);
                if (t != null && t.InFight && !t.Surrendered) Say($"{who} is free.");
            }
        }

        // ---- a charge (Charge) ----------------------------------------------------------------------------------------------

        private (BattleUnit Unit, ChargePlan Plan, int Left) _charge;

        /// <summary>A run straight at an enemy with a blow at its end, for the blow's AP and one: with a blade, a club or bare hands, on
        /// one's feet, from out of reach to <see cref="ChargeMax"/> of clear ground away.</summary>
        public ChargePlan PlanCharge(BattleUnit u, BattleUnit t)
        {
            var p = new ChargePlan { Ap = AttackAp(u, t) + 1 };
            var w = CombatRules.WeaponOf(u.C).def;
            var d = t == null ? 0 : Distance(u, t);
            var can = CombatRules.CanAttack(u.C);
            if (!Knows(u, "charge") || t == null || u.Hostile == t.Hostile) p.Reason = "Not now";
            else if (!CombatRules.IsMelee(w)) p.Reason = "Needs a blade";
            else if (!u.InFight || !t.InFight || t.Surrendered) p.Reason = "Out of the fight";
            else if (!can.Ok) p.Reason = can.Reason;
            else if (u.C.Stance != Stances.Stand) p.Reason = "Stand up first";
            else if (d <= CombatRules.MeleeReach(w)) p.Reason = "Too close to charge";
            else if (d > ChargeMax + Near) p.Reason = "Too far to charge";
            if (p.Reason != null) return p;
            var stop = Contact(u);   // (the run ends where the blow is struck from)
            p.X = t.PX + (u.PX - t.PX) / d * stop; p.Z = t.PZ + (u.PZ - t.PZ) / d * stop;
            if (Geometry != null && !Geometry.Standable(u, p.X, p.Z, out var sx, out var sz)) { p.X = sx; p.Z = sz; }
            var path = PathFor(u, p.X, p.Z);
            for (var i = 1; i < path.Count; i++) p.Metres += Tactics.Dist(path[i - 1].X, path[i - 1].Z, path[i].X, path[i].Z);
            if (path.Count < 2 || Tactics.Dist(p.X, p.Z, t.PX, t.PZ) > CombatRules.MeleeReach(w)) p.Reason = "No way there";
            else if (p.Metres > ChargeMax) p.Reason = "Too far to charge";
            else if (p.Metres > (d - stop) * 1.3 + 0.5) p.Reason = "No clear run";
            else if (u.C.Ap < p.Ap) p.Reason = $"Needs {p.Ap} AP";
            p.Ok = p.Reason == null;
            return p;
        }

        /// <summary>The charge begins: the run is walked as any walk is (its held shots, its ground), so its AP are lent for it;
        /// <see cref="RunHome"/> takes them back. Null when it cannot be made.</summary>
        public ChargePlan BeginCharge(BattleUnit u, BattleUnit t)
        {
            var p = PlanCharge(u, t);
            if (!p.Ok) { if (u.C.IsPlayer) Say(p.Reason); return null; }
            _charge = (u, p, u.C.Ap - 1);
            u.C.Ap = Math.Max(u.C.Ap, (int)Math.Ceiling(p.Metres * 2 / MetresPerAp) + 2);
            Say($"{u.C.Name} charges.");
            return p;
        }

        /// <summary>The run is over: the AP as the charge leaves them, the run behind the blow (<see cref="Combatant.Run"/>). Whether
        /// there is still a blow to strike.</summary>
        public bool RunHome(BattleUnit u, BattleUnit t)
        {
            if (_charge.Unit != u) return false;
            u.C.Ap = _charge.Left; u.C.Run = _charge.Plan.Metres;
            return u.InFight && !u.C.Stunned && t.InFight && !t.Surrendered && Preview(u, t, ShotOptions.Snap).Ok;
        }

        public void EndCharge(BattleUnit u) { u.C.Run = 0; _charge = default; }

        /// <summary>A charge with no body to move (tests, an auto-resolve): the run, then the blow (null when it never came).</summary>
        public BattleHit Charge(BattleUnit u, BattleUnit t)
        {
            var p = BeginCharge(u, t);
            if (p == null) return null;
            Moved(u, p.X, p.Z, p.Metres);
            var hit = RunHome(u, t) ? Blow(u, t) : null;
            EndCharge(u);
            return hit;
        }

        // ---- mines (Mine Layer) ---------------------------------------------------------------------------------------------

        public readonly List<Mine> Mines = new();

        public (bool Ok, string Reason, int Ap) CanLay(BattleUnit u)
        {
            var why = !Knows(u, "combat_mines") || !u.InFight ? "Not now" : Pit ? "No throwing in the pit" : Throwables(u.C).Count == 0 ? "Nothing to throw"
                : Mines.Any(m => Tactics.Dist(m.X, m.Z, u.PX, u.PZ) < 1) ? "One lies here already" : u.C.Ap < MineAp ? $"Needs {MineAp} AP" : null;
            return (why == null, why, MineAp);
        }

        /// <summary>Lays a throwable they carry where they stand, set to go off under whoever of the other side comes by.</summary>
        public bool LayMine(BattleUnit u, string itemId)
        {
            var c = CanLay(u);
            if (!c.Ok || Throwable(u.C, itemId) == null) { if (u.C.IsPlayer) Say(c.Reason ?? "Nothing to throw"); return false; }
            u.C.Ap -= c.Ap;
            Spend(u.C, itemId);
            Mines.Add(new Mine { Item = itemId, X = u.PX, Z = u.PZ, By = u });
            Say($"{u.C.Name} lays {Items.Def(itemId).Name} on the ground.");
            return true;
        }

        /// <summary>How far along a walk (m) a unit gets before it sets off a mine of the other side's (infinity: it does not).</summary>
        public double ToMine(BattleUnit u, IReadOnlyList<(double X, double Z)> path)
        {
            var at = double.PositiveInfinity;
            if (path == null || Mines.All(m => m.By.Hostile == u.Hostile)) return at;
            var walked = 0.0;
            SurfaceGrid.ForEachStep(path, 0.25, (x, z, step) =>
            {
                walked += step;
                if (step <= 0 || !Mines.Any(m => m.By.Hostile != u.Hostile && Tactics.Dist(m.X, m.Z, x, z) <= TripRadius)) return true;
                at = walked;
                return false;
            });
            return at;
        }

        /// <summary>The mine a unit has just walked onto goes off (null: none; the walk stops at it, <see cref="ToMine"/>).</summary>
        public ThrowResult Trip(BattleUnit u)
        {
            var m = Mines.FirstOrDefault(x => x.By.Hostile != u.Hostile && Tactics.Dist(x.X, x.Z, u.PX, u.PZ) <= TripRadius + 0.3);
            if (m == null) return null;
            Mines.Remove(m);
            var w = Items.Def(m.Item).Weapon;
            var r = new ThrowResult { Item = m.Item, Kind = ThrowKind(w), AimX = m.X, AimZ = m.Z, X = m.X, Z = m.Z, Radius = ThrowRadius(m.By.C, w) };
            Say($"{u.C.Name} walks onto {Items.Def(m.Item).Name}.");
            Detonate(r, w, m.By);
            ClearTurnCaches();
            return r;
        }

        /// <summary>After the fight, what was laid and never went off is picked up again by whoever laid it.</summary>
        public void LiftMines()
        {
            foreach (var m in Mines) if (m.By.Alive && !m.Rigged) Inv.AddItem(m.By.C.Inv, Inv.MakeItem(m.Item));
            Mines.Clear();
        }

        // ---- out of sight in the fight (Ghost Step) -------------------------------------------------------------------------

        private readonly Dictionary<BattleUnit, (double X, double Z)> _lastSeen = new();

        /// <summary>How near an enemy who has them in view has to be to notice someone hidden (m): 8 at Stealth 70, 4 at 100.</summary>
        public static double NoticeRange(Combatant c) => Math.Max(2.5, 16 - Sheet.Skill(c.Sheet, "stealth") * 0.12);

        /// <summary>Whether one can hide in a fight at all, and now: where no enemy has them in view (Ghost Step, or Vanish, whose
        /// masters also do it once a fight in plain view, if nobody is near enough to notice).</summary>
        public (bool Ok, string Reason, int Ap) CanHide(BattleUnit u)
        {
            var why = !Hides(u) || Pit || !u.InFight || u.Hidden ? "Not now" : Watchers(u).Any() && !Vanishes(u) ? "They can see you"
                : u.C.Ap < HideAp ? $"Needs {HideAp} AP" : null;
            return (why == null, why, HideAp);
        }

        public static bool Hides(BattleUnit u) => Knows(u, "combat_sneak") || Knows(u, "m_stealth_vanish");

        private IEnumerable<BattleUnit> Watchers(BattleUnit u) => EnemiesOf(u).Where(f => !f.Surrendered && Sees(f, u));

        private bool Vanishes(BattleUnit u) => Knows(u, "m_stealth_vanish") && !u.C.Used.Contains("vanish") && Watchers(u).All(f => Distance(f, u) > NoticeRange(u.C));

        /// <summary>Slips out of the fight's sight: the other side goes looking where it last saw them, and does not find them until it
        /// comes near (<see cref="NoticeRange"/>) with them in view, or they attack.</summary>
        public bool Hide(BattleUnit u)
        {
            var c = CanHide(u);
            if (!c.Ok) { if (u.C.IsPlayer) Say(c.Reason); return false; }
            u.C.Ap -= c.Ap;
            if (Watchers(u).Any()) u.C.Used.Add("vanish");
            u.Hidden = u.C.Unseen = true;
            _lastSeen[u] = (u.PX, u.PZ);
            Say($"{u.C.Name} slips out of sight.");
            return true;
        }

        /// <summary>No longer hidden, nor unseen.</summary>
        public void Reveal(BattleUnit u) { u.Hidden = false; u.C.Unseen = false; }

        /// <summary>Whether an enemy knows where they are: anyone not hidden, or one hidden who is near and in view.</summary>
        public bool Notices(BattleUnit by, BattleUnit u) => !u.C.Unseen || (Sees(by, u) && (!u.Hidden || Distance(by, u) <= NoticeRange(u.C)));

        /// <summary>The enemies a unit knows of as its turn is thought out. Whoever it notices is hidden no longer (not on a trial's
        /// thinking, which leaves everything as it was). An ambush's hidden, who hold a shot, are as they were.</summary>
        internal List<BattleUnit> Known(BattleUnit u, out (double X, double Z)? search)
        {
            search = null;
            var l = new List<BattleUnit>();
            foreach (var f in EnemiesOf(u).Where(f => !f.Surrendered).ToList())
            {
                if (Notices(u, f)) { if (f.C.Unseen && !Trying) { if (f.Hidden) Say($"{u.C.Name} has seen {f.C.Name}."); Reveal(f); } l.Add(f); }
                else if (!f.Hidden) l.Add(f);
                else search ??= _lastSeen.TryGetValue(f, out var at) ? at : (f.PX, f.PZ);
            }
            return l;
        }

        // ---- a parley (Peacemaker, Last Word) ---------------------------------------------------------------------------------

        /// <summary>The fight ended by a parley (the other side stood down and is not fought again by itself).</summary>
        public bool Parleyed { get; private set; }

        /// <summary>What being fewer than the other side takes off it, and being wounded, all of them (some: their share).</summary>
        public const int ParleyFewer = 30, ParleyHurt = 30;

        public static bool Parleys(BattleUnit u) => u.C.Lawful || Knows(u, "parley") || Knows(u, "m_speech_lastword");

        /// <summary>The AP a call for a parley takes: none of one whose word is the last.</summary>
        public static int ParleyCost(BattleUnit u) => Knows(u, "m_speech_lastword") ? 0 : ParleyAp;

        /// <summary>Whether the other side would stop for this one's word now, and the Speech it takes: their nerve, taken together, and
        /// <see cref="ParleyOver"/> (90 for ordinary people in a fight just begun; one whose word is the last needs only match their
        /// nerve). The worse it goes for them the less it takes: fewer than those they face, or badly wounded (under half their health),
        /// they are within anybody's reach who can talk.</summary>
        public (bool Ok, string Reason, int Need) CanParley(BattleUnit u)
        {
            var them = EnemiesOf(u).Where(f => !f.Surrendered).ToList();
            var need = 0; var cost = ParleyCost(u);
            if (them.Count > 0)
            {
                var hurt = them.Count(f => f.C.Sheet.Hp * 2 < Sheet.Derived(f.C.Sheet).MaxHp) / (double)them.Count;
                var fewer = them.Count < Units.Count(o => o.Hostile == u.Hostile && o.InFight);
                need = Math.Max(0, Num.RoundInt(them.Average(f => f.C.Morale) - ParleyHurt * hurt) + (Knows(u, "m_speech_lastword") ? 0 : ParleyOver) - (fewer ? ParleyFewer : 0));
            }
            var why = !Parleys(u) || Pit || !u.InFight || them.Count == 0 || u.C.Used.Contains("parley") ? "Not now"
                : them.Any(f => f.C.NoQuarter || ProfileOf(f) is { } p && (p.NoMorale || p.Instinct)) ? "They do not listen"
                : Sheet.Skill(u.C.Sheet, "speech") < need ? $"Needs Speech {need}" : u.C.Ap < cost ? $"Needs {cost} AP" : null;
            return (why == null, why, need);
        }

        /// <summary>Calls for a parley, once a fight: guns down on both sides, and it is over.</summary>
        public bool Parley(BattleUnit u)
        {
            var c = CanParley(u);
            if (!c.Ok) { if (u.C.IsPlayer) Say(c.Reason); return false; }
            u.C.Ap -= ParleyCost(u);
            u.C.Used.Add("parley");
            Say($"{u.C.Name} calls for a parley. The shooting stops.");
            Parleyed = true;
            Truce();
            return true;
        }

        // ---- places taken (Tactician) -----------------------------------------------------------------------------------------

        /// <summary>The fight opens with the player's companions where a tactician wants them: they act first in the opening round, with
        /// the AP to walk to their places on top of their own. Call after <see cref="Start"/> (and <see cref="Surprise"/>).</summary>
        public void TakePlaces()
        {
            if (Pit || !Knows(Player, "tactician")) return;
            var ours = Order.Where(u => !u.Hostile && !u.C.IsPlayer).ToList();
            if (ours.Count == 0) return;
            Order = ours.Concat(Order.Where(u => !ours.Contains(u))).ToList();
            foreach (var u in ours) Status.Add(u.C, Status.Placing, 1, PlacesAp);
        }

        // ---- the skills' masteries ----------------------------------------------------------------------------------------------

        public const int DisarmAp = 3, PlantAp = 2;
        /// <summary>How far an arc leaps from the one it hit (m), and what of its harm goes with it.</summary>
        public const double LeapReach = 4, LeapShare = 0.5;
        /// <summary>A charge that goes off against the body does this much more than one at their feet.</summary>
        public const double PlantedMul = 1.5;

        /// <summary>Dead Eye: once a fight, with a gun, a shot that cannot miss (<see cref="CombatRules.DeadEye"/>).</summary>
        public static bool CanDeadEye(BattleUnit u) =>
            Knows(u, "m_firearms_deadeye") && !u.C.Used.Contains(CombatRules.DeadEye) && CombatRules.WeaponOf(u.C).def is { Skill: "firearms" } w && !CombatRules.IsMelee(w);

        /// <summary>Overcharge: a whole cell in one shot of an arc weapon (<see cref="CombatRules.Overcharge"/>).</summary>
        public static bool CanOvercharge(BattleUnit u) => Knows(u, "m_arc_overcharge") && CombatRules.WeaponOf(u.C).def.Skill == "arc";

        /// <summary>Arc Chain: the current of an arc weapon's hit goes on to the nearest other enemy in reach of the one it struck, for
        /// half of what it did to them (among the hit's splash). Whether it did.</summary>
        public bool Leap(BattleHit hit)
        {
            var att = hit.Attacker; var def = hit.Defender;
            if (hit.Weapon?.Skill != "arc" || hit.Result == null || hit.Result.Damage <= 0 || !Knows(att, "m_arc_chain")) return false;
            var next = EnemiesOf(att).Where(o => o != def && o.InFight && !o.Surrendered && Distance(def, o) <= LeapReach).OrderBy(o => Distance(def, o)).FirstOrDefault();
            if (next == null) return false;
            var d = Math.Max(1, Num.RoundInt(hit.Result.Damage * LeapShare));
            next.C.Sheet.Hp = Math.Max(0, next.C.Sheet.Hp - d);
            CombatRules.Spared(next.C);
            hit.Splash.Add((next, d));
            Say($"The arc leaps to {next.C.Name} ({d}).");
            Hurt(next, att, d);
            if (!next.Alive) Killed(next, att);
            return true;
        }

        /// <summary>Disarm: a blow at the weapon in an enemy's hands, with a blade, a club or one's own.</summary>
        public (bool Ok, string Reason, int Ap) CanDisarm(BattleUnit u, BattleUnit t)
        {
            var c = AtHand(u, t, Knows(u, "m_melee_disarm"), DisarmAp);
            return !c.Ok ? c : !CombatRules.IsMelee(CombatRules.WeaponOf(u.C).def) ? (false, "Needs a blade", c.Ap)
                : CombatRules.WeaponOf(t.C).item == null ? (false, "Nothing in their hands", c.Ap) : c;
        }

        /// <summary>The odds of it: half the Melee skill and the difference in Reflex.</summary>
        public static int DisarmChance(Combatant a, Combatant d) =>
            Math.Max(10, Math.Min(95, 35 + Sheet.Skill(a.Sheet, "melee") / 2 + 5 * (Sheet.Attr(a.Sheet, "reflex") - Sheet.Attr(d.Sheet, "reflex"))));

        /// <summary>Strikes the weapon out of an enemy's hands: they fight on with what else they carry, or with their fists, and the
        /// shot they held is lost. It is found on them after. True when it was tried, whether or not it came loose.</summary>
        public bool Disarm(BattleUnit u, BattleUnit t, out bool loose, out AppliedPlay blow)
        {
            loose = false; blow = null;
            var c = CanDisarm(u, t);
            if (!c.Ok) { if (u.C.IsPlayer) Say(c.Reason); return false; }
            u.C.Ap -= c.Ap;
            Reveal(u);
            Face(u, t.PX, t.PZ);
            blow = OrderPlay(u, CombatMotion.Strike(ArmsOf(u), u.Female, u.Blows++));
            var name = Items.Def(CombatRules.WeaponOf(t.C).item.Def).Name;
            loose = Rng.Next() * 100 < DisarmChance(u.C, t.C);
            if (!loose) { Say($"{t.C.Name} keeps hold of {name}."); return true; }
            Inv.Unequip(t.C.Inv, t.C.Inv.Active);
            t.Watch = null;
            Say($"{u.C.Name} strikes {name} from {t.C.Name}'s hands.");
            return true;
        }

        /// <summary>The charges somebody carries that can be slipped into a pocket: what blows up.</summary>
        public static List<string> Charges(Combatant c) => Throwables(c).Where(i => ThrowKind(Throwable(c, i)) == "blast").ToList();

        /// <summary>Plant: a charge into the pocket of an enemy at arm's length who has not seen them (caught off guard, or they are
        /// hidden).</summary>
        public (bool Ok, string Reason, int Ap) CanPlant(BattleUnit u, BattleUnit t)
        {
            var c = AtHand(u, t, Knows(u, "m_stealth_plant") && !Pit, PlantAp);
            return !c.Ok ? c : !u.C.Unseen && !t.Surprised ? (false, "They can see you", c.Ap) : Charges(u.C).Count == 0 ? (false, "Nothing to throw", c.Ap)
                : Status.Has(t.C, Status.Planted) ? (false, "They carry one already", c.Ap) : c;
        }

        /// <summary>It goes off on them as their next turn begins; whoever planted it stays unseen.</summary>
        public bool Plant(BattleUnit u, BattleUnit t)
        {
            var c = CanPlant(u, t);
            if (!c.Ok) { if (u.C.IsPlayer) Say(c.Reason); return false; }
            u.C.Ap -= c.Ap;
            var item = Charges(u.C)[0];
            var w = Items.Def(item).Weapon;
            Spend(u.C, item);
            Status.Add(t.C, Status.Planted, 1, Num.RoundInt(Rng.Int(w.Dmg[0], w.Dmg[1]) * PlantedMul * (1 + 0.25 * Demolitions(u.C))), u.C.Id);
            Say($"{u.C.Name} slips {Items.Def(item).Name} into {t.C.Name}'s pocket.");
            return true;
        }

        /// <summary>The item a trapsmith's traps go off like, and how many there are.</summary>
        public const string TrapItem = "w_frag";
        public const int Traps = 2;

        /// <summary>Trapsmith: in a fight the others began, there is a trap already on the way of each of the two enemies nearest to the
        /// player, as far from the one as from the other. Call after <see cref="Start"/>.</summary>
        public void SetTraps()
        {
            var p = Player;
            if (Pit || !Knows(p, "m_sec_rearm") || !Items.Has(TrapItem)) return;
            foreach (var f in EnemiesOf(p).Where(f => !f.Surrendered).OrderBy(f => Distance(p, f)).Take(Traps))
            {
                var path = PathFor(f, p.PX, p.PZ);
                var all = 0.0;
                for (var i = 1; i < path.Count; i++) all += Tactics.Dist(path[i - 1].X, path[i - 1].Z, path[i].X, path[i].Z);
                if (all < 5) continue;
                var at = path[0]; var left = all / 2;
                for (var i = 1; i < path.Count; i++)
                {
                    var step = Tactics.Dist(path[i - 1].X, path[i - 1].Z, path[i].X, path[i].Z);
                    if (step >= left) { var k = left / step; at = (path[i - 1].X + (path[i].X - path[i - 1].X) * k, path[i - 1].Z + (path[i].Z - path[i - 1].Z) * k); break; }
                    left -= step;
                }
                // (never at anybody's feet, nor two in one place)
                if (Units.Any(o => o.InFight && Tactics.Dist(o.PX, o.PZ, at.X, at.Z) <= TripRadius + 0.3) || Mines.Any(m => Tactics.Dist(m.X, m.Z, at.X, at.Z) < 1)) continue;
                Mines.Add(new Mine { Item = TrapItem, X = at.X, Z = at.Z, By = p, Rigged = true });
            }
            if (Mines.Any(m => m.Rigged)) Say("The ways in are trapped.");
        }
    }
}
