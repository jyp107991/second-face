using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;
using SecondFace.Game.People;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Turn-based fights in the open world (P6.4; DESIGN_UNITY §5.2; COMBAT.md; the rules are Core <see cref="Battle"/>). A
    /// fight starts when someone standing near the walker turns hostile (their definition's hostileIf comes true: a choice
    /// in a conversation): the walker, everyone hostile within <see cref="Reach"/> and everyone whose ally condition holds
    /// stand where they are and take turns by initiative; come on unaware from a sneak, the hostiles lose their first turn
    /// (the surprise round). A sneak past enemies goes on until one of them notices or the player strikes (<see cref="Unaware"/>). The companions following the player (<see cref="PartyFollowers"/>) fight on the player's side
    /// under the player's hand (DESIGN_UNITY §5: direct control). On a turn under the player's hand the reachable area is on
    /// the ground (the move-and-act band and the dash), a tap on the ground previews the walk (its path, AP, the cover at its
    /// end, the shots it draws, whom it flanks, who would see it) and a second tap goes; a tap on an enemy opens the radial
    /// with every attack and its odds, the target's card listing the reasons; the cluster holds a stance, a throw (aimed on
    /// the ground with its footprint and arc, thrown with a second tap), a switch of weapon, patching up, undo of a walk
    /// nobody saw, a reload, a held shot (overwatch, cover fire) and end turn (asked again while AP are left); the pad does
    /// the same with a cursor. Others act by the battle's AI, step by step, each step played out by the fighters' views
    /// (<see cref="IUnitView"/>: the animation package's hooks), at the settings' pace (skip cuts their show; their walks
    /// out of the player's sight are made at once, beside the others'), the camera easing to the one acting and framing
    /// each shot, never cutting. Numbers float up from every hit; the end says how it went. The dead are written into the
    /// game (their placements no longer stand, the quests see them dead); companions go down instead, and get up wounded
    /// when it is over (Core <see cref="Party.AfterFight"/>); the player's defeat ends the game back at the title.
    /// </summary>
    public sealed partial class Combat : MonoBehaviour
    {
        public Walkabout Walkabout;
        public PeopleService People;
        public float Reach = 30f;
        /// <summary>How far an ally whose condition holds joins from (a rifle on the rise above the square).</summary>
        public float AllyReach = 80f;
        /// <remarks>On until the fight is wholly over (its dead written, the beaten back up): the battle itself stops a frame
        /// before that, and a hostility check in that frame started a second fight with the dead still standing on paper
        /// (they came back at the health they had, and the old fight's end then cleared the new one, 2026-11-17).</remarks>
        public bool Active => _battle != null;
        /// <summary>A fight decided and its set-up running (relaunch 52, ruled): the set-up closes an open conversation, and the close
        /// re-enters <see cref="Check"/> through the story's settle before the battle exists, which started a second fight over the
        /// first (r52f: two rosters, the second field taken with the first's carves standing). Set before <see cref="Starting"/> and
        /// the fight's coroutine, whose set-up runs to the battle before its first wait; cleared when that returns, the battle then
        /// holding <see cref="Active"/> until the fight ends, or when the set-up aborts.</summary>
        private bool _starting;
        /// <summary>The fight ended: victory, fled, defeat or truce.</summary>
        public event System.Action<string> Ended;
        /// <summary>A fight is about to start (the game saves).</summary>
        public event System.Action Starting;

        /// <summary>The fight's views of its fighters (the animation package sets this to its own; null: the placeholder,
        /// today's behaviour). Given the unit, its body, the fight and the shared effects.</summary>
        public static System.Func<BattleUnit, Transform, Combat, CombatFx, IUnitView> MakeView;
        /// <summary>The settings' pace (combat speed, skip), read as each turn begins (<see cref="Bootstrap"/> sets it).</summary>
        public static System.Func<CombatPace> Pace;

        private Battle _battle;
        private readonly Dictionary<BattleUnit, Transform> _bodies = new();
        private readonly Dictionary<BattleUnit, Townsperson> _people = new();
        private readonly Dictionary<BattleUnit, IUnitView> _views = new();
        private BattleUnit _player;
        /// <summary>The units under the player's hand (the player and the companions fighting beside them), and the one whose
        /// turn it is now (null on anyone else's).</summary>
        private readonly HashSet<BattleUnit> _controlled = new();
        private readonly HashSet<BattleUnit> _companions = new();
        /// <summary>The fight is under a roof (where the player stood as it began).</summary>
        private bool _indoors;
        private BattleUnit _acting;
        /// <summary>The terms of the pit bout on now (null in a real fight).</summary>
        private PitTerms _pit;
        private bool _playerDone;
        private SecondFace.Game.UI.CombatHud _hud;
        private CombatOverlay _overlay;
        private CombatCamera _camera;
        private CombatFx _fx;
        private CombatPace _pace = CombatPace.Normal;
        /// <summary>The fight's HUD is up (true) or down (false): the walkabout's own buttons and eye give way to it.</summary>
        public event System.Action<bool> Shown;
        private float _nextCheck;

        /// <summary>The battle on now (null outside a fight; tests and tools read it).</summary>
        public Battle Battle => _battle;
        /// <summary>The ground's marks (the reachable area, a preview, a throw, held shots).</summary>
        public CombatOverlay Overlay => _overlay;
        /// <summary>The fight's camera director.</summary>
        public CombatCamera CameraDirector => _camera;
        /// <summary>The pace the fight plays at now.</summary>
        public CombatPace CurrentPace => _pace;

        private void Update()
        {
            if (_appliedEnds.Count > 0 || _shifts.Count > 0) TakeShifts();   // (the step mechanism's carve changes, before the frame's NavMesh update)
            if (Active) { Wake(); FightUpdate(); return; }
            if (Walkabout == null || Walkabout.Walker == null || People == null) return;
            if (Walkabout.Conversation != null && Walkabout.Conversation.IsOpen) _wordsAt = Time.unscaledTime;
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.5f;
            if (!Walkabout.Busy) Check();
        }

        /// <summary>The game's difficulty (enemy aim and damage; the settings' choice), read as each fight starts.</summary>
        public static System.Func<(int HitMod, double DmgMul)> Difficulty;
        /// <summary>The settings' difficulty by id (story, normal, hard): how the hostile side's AI plays (Core
        /// <see cref="CombatDifficulty"/>), read as each fight starts.</summary>
        public static System.Func<string> DifficultyName;

        private float _talkAt = -100f;
        /// <summary>When a conversation was last open: whoever turns on the player over words has seen them, sneak or no.</summary>
        private float _wordsAt = -100f;
        // (a fight that broke off: not taken up again at once. On the play clock the save keeps (GameState.PlaytimeSec: it runs only
        // while a walker plays and time runs), so a pause or a menu holds it: on unscaled time a truce ran out while the game was paused;
        // not the stage's game clock: it is created paused and moves by orders, waits and travel, the game's own design, which stays, so a
        // real-time window on it never ran out in play; ruled 2026-11-28)
        private double _quietUntil = double.NegativeInfinity;

        /// <summary>A game begun, loaded or left (<see cref="Walkabout.Drop"/>): the session's timers back to their start. A load returns
        /// to the saved moment, not to the last timeline's truce: a fight that did not end in a win held its hostiles off for two
        /// minutes over a load (found 2026-11-28, FightMoveTests).</summary>
        public void Clear()
        {
            _nextCheck = 0f;
            _talkAt = -100f;
            _wordsAt = -100f;
            _quietUntil = double.NegativeInfinity;
        }

        /// <summary>The play clock now (seconds of play: GameState.PlaytimeSec, the clock the save keeps).</summary>
        private double Clock => Walkabout?.Game?.PlaytimeSec ?? 0;

        /// <summary>The truce still holding, as seconds of play left (0: none): what a save keeps of the quiet window (ruled 2026-11-28:
        /// a load returns to the saved moment, and a truce that moment held is part of it).</summary>
        public double TruceSecondsLeft() => System.Math.Max(0, _quietUntil - Clock);

        /// <summary>A truce from a save, its seconds left counted from the loaded game's play clock <paramref name="from"/> (after
        /// <see cref="Clear"/>; 0: none).</summary>
        public void Truce(double secondsLeft, double from)
        {
            if (secondsLeft > 0) _quietUntil = System.Math.Max(_quietUntil, from + secondsLeft);
        }

        /// <summary>The fight left by a load or the title (<see cref="Walkabout.Drop"/>): stopped where it stands, nothing of it written
        /// to the game (ruled 2026-11-28: a fight that ran on over a load wrote its deaths and wounds into the game loaded). Every
        /// coroutine this component runs while a fight is on is the fight's (the fight, its turns, the player's actions), so all stop;
        /// the turns' holds on the floating origin are released here, as a stopped coroutine runs no finally; the presentation is torn
        /// down as <see cref="Finish"/> does, without the results; no <see cref="Ended"/> is raised (what follows is the load's).</summary>
        public void Abandon()
        {
            // (a walk or a shot stopped half done never says it is over: the next fight's turn could not be played, nor ended, 2026-12-23)
            _busy = false; _walkingNow = null;
            if (!Active) return;
            StopAllCoroutines();
            foreach (var h in _holds) WorldOrigin.Release(h);
            _holds.Clear();
            if (Walkabout != null && Walkabout.Input != null) Walkabout.Input.GroundTap = null;
            if (Walkabout != null && Walkabout.Pad != null) Walkabout.Pad.Fight = null;
            ClearPreview();
            _overlay?.Clear();
            _camera?.End();
            foreach (var ev in _views.Values)
            {
                try { ev.OnEnd(); }
                catch (System.Exception e) { Debug.LogWarning($"Combat: a fighter's view did not end with the fight left: {e.Message}"); }
            }
            AbandonCarves();
            UncullAfterHandBacks();
            ShowBar(false);
            _battle = null; _acting = null; _pit = null; _undo = null; _playerDone = false; LastSummary = null;
            _bodies.Clear(); _people.Clear(); _controlled.Clear(); _companions.Clear(); _fallen.Clear(); _views.Clear(); _portraits.Clear(); _intents.Clear();
            Debug.Log("Combat: the fight left (a load or the title): stopped, nothing of it written to the game");
        }

        /// <summary>The floating origin's holds the fight's turns have taken and not yet released (<see cref="Abandon"/>).</summary>
        private readonly HashSet<int> _holds = new();

        /// <summary>Starts a fight if anyone standing near has turned hostile. <paramref name="fromTalk"/>: the story just
        /// moved on in words (a conversation's choice): a fight that starts from it is the player's side's move first.</summary>
        public bool Check(bool fromTalk = false)
        {
            if (fromTalk) _talkAt = Time.unscaledTime;
            if (Active || _starting || Walkabout?.Walker == null || People == null) return false;
            if (People.Settling || Clock < _quietUntil) return false;
            if (Walkabout.Game?.Pc?.Sheet != null && Walkabout.Game.Pc.Sheet.Hp <= 0) return false;   // (down: the defeat is under way)   // (the people the story just moved are still being stood up: looked at again soon)
            var hostile = Turned();
            if (hostile.Count == 0) return false;
            if (!Stealth.Fallen(Creeping, hostile.Select(p => p.Awareness))) return false;   // (they are being crept past)
            _starting = true;
            try
            {
                Starting?.Invoke();   // (saved first: a fight lost goes back to just before it)
                StartCoroutine(Fight(hostile, Time.unscaledTime - _talkAt < 5f));
            }
            finally { _starting = false; }
            return true;
        }

        /// <summary>The walker is in a sneak, and it is not words that have just been had.</summary>
        private bool Creeping => Walkabout.Walker.Sneaking && Time.unscaledTime - _wordsAt >= 5f;

        /// <summary>An enemy within reach whom the walker has come near in a sneak and who has not noticed: theirs is the first blow,
        /// if they want one (<see cref="Begin"/>).</summary>
        public bool Unaware(Townsperson p) => !Active && p != null && p.Def != null && !p.Inside && Walkabout != null && Walkabout.Walker != null && Walkabout.Game != null
            && Clock >= _quietUntil && Creeping && p.Awareness < Stealth.Noticed && Enemy(Walkabout.Game, p, Walkabout.Walker.transform.position);

        /// <summary>Everyone standing near the walker who is hostile now (and alive, not travelling with them, and not yielded to them:
        /// one who surrendered in a fight that ended is not fought again by itself, ruled 2026-12-02 after u31, where their content's
        /// hostility still held after the victory and the fight began again at once).</summary>
        private List<Townsperson> Turned(bool asked = false)
        {
            var g = Walkabout.Game;
            var at = Walkabout.Walker.transform.position;
            var them = People.StandingPeople.Where(p => p.Def != null && !p.Inside && Enemy(g, p, at)).ToList();
            if (them.Count > 0 || !asked) return them;
            // (a fight the story asks for with nobody but people who once gave up: it means them, and their yield is over)
            them = People.StandingPeople.Where(p => p.Def != null && !p.Inside && Enemy(g, p, at, true)).ToList();
            foreach (var p in them) Deaths.TurnedAgain(g, p.Def.Id, p.Id, p.Map?.Id);
            return them;
        }

        private bool Enemy(GameState g, Townsperson p, Vector3 at, bool yielded = false) => (at - p.transform.position).sqrMagnitude < Reach * Reach
                                                                             && Hostile(g, p) && !Dead(g, p) && !WithPlayer(g, p) && Yielded(g, p) == yielded;

        /// <summary>Someone indoors comes out of their door to a fight that has begun, friend or enemy (they were counted in it switched
        /// off: no body, no place on the mesh, nothing to aim at). One who is away from the place altogether does not come (false).</summary>
        private static bool Roused(Townsperson p)
        {
            if (!p.Inside) return p.gameObject.activeInHierarchy;
            if (p.Entry?.Activity == "away") return false;
            p.Inside = false;
            p.gameObject.SetActive(true);
            var ag = p.Agent;
            return ag != null && ag.enabled && UnityEngine.AI.NavMesh.SamplePosition(p.transform.position, out var hit, 4f, ag.areaMask) && ag.Warp(hit.position);
        }

        /// <summary>They surrendered to the player in a fight that has ended and the story has not turned them since (their save's
        /// <see cref="NpcSave.Yielded"/>), at the post they stand at: somebody beaten early in the story, who stands somewhere else
        /// against the player later on, is an enemy there.</summary>
        public static bool Yielded(GameState g, Townsperson p) => p.Def != null && Deaths.HasYielded(g, p.Def.Id, p.Id, p.Map?.Id);

        /// <summary>Hostile now: their content's condition holds (a camp that turns on the player once a flag is set), or a
        /// word came to blows (the content's <c>fight</c>: their save says so, as the web game kept it).</summary>
        public static bool Hostile(GameState g, Townsperson p) =>
            p.Def != null && ((p.Def.HostileIf != null && Logic.Test(p.Def.HostileIf, g)) || (g.Npcs.TryGetValue(p.Def.Id, out var s) && s.Hostile == true));

        /// <summary>A fight the story asks for (the content's <c>combat</c> and <c>fight</c> events, port of the web game's
        /// refreshHostility + startCombat): once the people the story just moved are standing (a few seconds at most), the
        /// hostility is tested again and the fight starts with whoever has turned, the player's side first. With a
        /// <paramref name="target"/> (the person being talked to) they turn hostile and are in it; with
        /// <paramref name="pit"/> it is a pit bout with them alone (<see cref="Pit"/>: fists and blades, nobody dies, the
        /// terms pay by the outcome). A truce that held after a lost fight does not stop it: the story asked.</summary>
        public IEnumerator Provoke(Townsperson target = null, PitTerms pit = null, System.Func<bool> still = null)
        {
            var t0 = Time.unscaledTime;
            while (People != null && People.Settling && Time.unscaledTime - t0 < 5f) yield return null;
            if (still != null && !still()) yield break;   // (the game it was asked in was left meanwhile: a load, the title)
            Begin(target, pit);
        }

        /// <summary>Starts the fight <see cref="Provoke"/> asks for at once: false when there is none to have (nobody has
        /// turned, the opponent is dead, a fight is on).</summary>
        public bool Begin(Townsperson target = null, PitTerms pit = null)
        {
            if (Active || _starting || Walkabout?.Walker == null || People == null) return false;
            var g = Walkabout.Game;
            if (g?.Pc?.Sheet == null || g.Pc.Sheet.Hp <= 0) return false;
            List<Townsperson> hostile;
            if (pit != null)
            {
                if (target == null || target.Def == null || Dead(g, target)) return false;
                hostile = new List<Townsperson> { target };
            }
            else
            {
                Turn(target);
                hostile = Turned(asked: true);
                if (target != null && target.Def != null && !Dead(g, target) && !hostile.Contains(target)) hostile.Insert(0, target);
            }
            if (hostile.Count == 0) return false;
            _quietUntil = double.NegativeInfinity;
            _talkAt = Time.unscaledTime;
            _starting = true;
            try
            {
                Starting?.Invoke();
                StartCoroutine(Fight(hostile, true, pit));
            }
            finally { _starting = false; }
            return true;
        }

        /// <summary>Someone turns on the player (a word that came to blows): their save says hostile from now on, as the web
        /// game kept it, so a fight near them takes them in; a yield of theirs ends here (the story turned them again).</summary>
        public void Turn(Townsperson person)
        {
            var g = Walkabout != null ? Walkabout.Game : null;
            if (g == null || person == null || person.Def == null || Dead(g, person)) return;
            if (!g.Npcs.TryGetValue(person.Def.Id, out var save)) g.Npcs[person.Def.Id] = save = new NpcSave();
            save.Hostile = true;
            Deaths.TurnedAgain(g, person.Def.Id, person.Id, person.Map?.Id);
        }

        /// <summary>The bout on now is a pit bout (null otherwise).</summary>
        public PitTerms Bout => Active ? _pit : null;
        /// <summary>How the last pit bout ended: "won", "lost" or "called" (null before any).</summary>
        public string LastBout { get; private set; }
        /// <summary>How the last fight ended, in words (B11; null before any).</summary>
        public FightSummary LastSummary { get; private set; }

        private static bool Dead(GameState g, Townsperson p) => p.Def != null && g.Npcs.TryGetValue(p.Def.Id, out var n) && n.Dead == true;

        /// <summary>A place's body of someone travelling with the player (kept out of sight there): never a side of its own.</summary>
        private static bool WithPlayer(GameState g, Townsperson p) => p.Def != null && g.World.Party.Contains(p.Def.Id);

        /// <summary>A companion following the player, as the battle's unit: their own sheet and pack (what the fight does to
        /// them stays with them), on the player's side, in the body that follows.</summary>
        private BattleUnit CompanionUnit(string id, Townsperson body)
        {
            var g = Walkabout.Game;
            var save = Party.Save(g, id);
            var def = body.Def;
            var c = new Combatant
            {
                Id = id, Name = string.IsNullOrEmpty(def?.Name) ? id : def.Name, Team = "player", Sheet = save.Sheet, Inv = save.Inv,
                Morale = CombatRules.InitialMorale(def?.Courage ?? 60), Courage = def?.Courage, Natural = def?.Natural,
            };
            var u = new BattleUnit { C = c, Hostile = false };
            u.Facing = Battle.Wrap(body.transform.eulerAngles.y);   // (the body's facing, as its place: the battle's input; ruled 2026-12-03)
            u.Place(WorldOrigin.WorldX(body.transform.position.x), WorldOrigin.WorldZ(body.transform.position.z));   // (the battle keeps the world's own terms)
            _bodies[u] = body.transform;
            _people[u] = body;
            body.Held = true;
            if (body.Agent != null && body.Agent.enabled && body.Agent.isOnNavMesh) body.Agent.ResetPath();
            _controlled.Add(u);
            _companions.Add(u);
            return u;
        }

        private BattleUnit UnitOf(Townsperson p, bool hostile)
        {
            var (sheet, inv) = NpcStats.Build(p.Def);
            var g = Walkabout.Game;
            if (g.Npcs.TryGetValue(p.Def.Id, out var save) && save.Hp != null) sheet.Hp = save.Hp.Value;
            var c = new Combatant
            {
                Id = p.Def.Id, Name = string.IsNullOrEmpty(p.Def.Name) ? p.Id : p.Def.Name, Team = p.Def.Team, Sheet = sheet, Inv = inv,
                Morale = CombatRules.InitialMorale(p.Def.Courage ?? 50), Courage = p.Def.Courage, Natural = p.Def.Natural, NoQuarter = p.Def.NoQuarter == true,
            };
            var u = new BattleUnit { C = c, Hostile = hostile, Leader = p.Def.Leader == true };
            u.Place(WorldOrigin.WorldX(p.transform.position.x), WorldOrigin.WorldZ(p.transform.position.z));
            u.Facing = Battle.Wrap(p.transform.eulerAngles.y);
            _bodies[u] = p.transform;
            _people[u] = p;
            p.Held = true;
            if (p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh) p.Agent.ResetPath();
            return u;
        }

        /// <summary>The fighters' Animators whose culling the fight changed, with what they had (ruled 2026-12-02). A townsperson's is culled
        /// completely (<see cref="PeopleService.Animate"/>), which stops its state machine while no camera sees it, and the fight reads that
        /// state back (the fighter's Current: a crouch into cover off-screen stood 4 s mid-transition, u29). For the fight they run with only
        /// their transforms culled, each put back when its own hand-back ends (<see cref="UncullAfterHandBacks"/>), as the fight ends
        /// (<see cref="Finish"/>, <see cref="FinishBout"/>) or is left (<see cref="Abandon"/>).</summary>
        private readonly Dictionary<Animator, AnimatorCullingMode> _culls = new();

        private void CullForTheFight()
        {
            Uncull();
            Wake();
        }

        /// <summary>Whoever of the fight's people is culled completely runs again: as it begins, and before each of its frames' Animators. One
        /// whose portrait was asked in the frame before the fight began is AlwaysAnimate then (Portraits), so the fight's start passed them
        /// over, and was put back to the culling the portrait had found once it was drawn: they stood frozen the whole fight off camera, a
        /// dodge asked of them never began (4 s), and the walk after it went on over the next one (a pit bout, 2026-12-22).</summary>
        private void Wake()
        {
            foreach (var p in _people.Values)
            {
                var a = p != null ? p.Animator : null;
                if (a == null || a.cullingMode != AnimatorCullingMode.CullCompletely || _culls.ContainsKey(a)) continue;
                _culls[a] = a.cullingMode;
                a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }

        private void Uncull()
        {
            foreach (var kv in _culls) if (kv.Key != null) kv.Key.cullingMode = kv.Value;
            _culls.Clear();
        }

        /// <summary>Each fighter's culling put back once its own hand-back has ended (ruled 2026-12-02): the hand-back waits on the Animator's
        /// state (the relax, a get-up), which a completely culled Animator off-screen never moves on, so put back at the fight's end it waited
        /// out its bound (3 s, a get-up's 14 s) while the routine walked the body. At once for a body with no fighter or no hand-back.</summary>
        private void UncullAfterHandBacks()
        {
            foreach (var kv in _culls)
            {
                var a = kv.Key; var mode = kv.Value;
                if (a == null) continue;
                var f = a.GetComponent<SecondFace.Game.Fighting.Fighter>();
                if (f != null) f.AfterHandBack(() => { if (a != null) a.cullingMode = mode; });
                else a.cullingMode = mode;
            }
            _culls.Clear();
        }

        /// <summary>The tests' switch: false leaves a fight where it stands (to show that its course does not depend on the re-centring,
        /// FightMoveTests).</summary>
        public static bool Recentres = true;

        /// <summary>The last fight's fighters' extent (m, the larger of x and z) and the re-centring's shift (tests).</summary>
        public float LastSpan { get; private set; }
        public Vector3 LastRecentre { get; private set; }
        /// <summary>The fight re-centred and not yet over: no rebase until its end (<see cref="WorldOrigin.Fighting"/>, R3).</summary>
        private bool _rebaseDeferred;

        /// <summary>Re-centres the world on the fighters (their bodies' extent's middle): unless a sequence still holds it, a rebase in whole
        /// <see cref="WorldOrigin.FightStep"/>s; a fight wider than a step is said (its farthest fighters then stand that much off the origin).</summary>
        private void Recentre(List<BattleUnit> units)
        {
            LastRecentre = Vector3.zero;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var u in units)
                if (_bodies.TryGetValue(u, out var b) && b != null)
                {
                    var p = b.position;
                    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                }
            if (x0 > x1) return;
            LastSpan = Mathf.Max(x1 - x0, z1 - z0);
            if (LastSpan > WorldOrigin.FightStep) Debug.Log($"Combat: the fighters span {LastSpan:0} m, more than a re-centring step ({WorldOrigin.FightStep:0} m): the farthest stand about {LastSpan * 0.5f:0} m from the origin");
            if (!Recentres) { Debug.Log("Combat: the fight not re-centred: switched off (a test)"); return; }
            if (WorldOrigin.Held) { Debug.Log($"Combat: the fight not re-centred: the world held still by {WorldOrigin.Holding}"); return; }
            LastRecentre = WorldOrigin.Recentre(new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f));
        }

        private IEnumerator Fight(List<Townsperson> hostiles, bool ourMove = false, PitTerms pit = null)
        {
            var g = Walkabout.Game;
            // (R3, ruled 2026-12-03 22:3xZ and 22:5xZ: the fight's start timed from its trigger to its field taken; from its re-centring to its
            // end no rebase, the keeper deferring one to the fight's end, the fight's area standing within a float's precision)
            var trigger = Time.realtimeSinceStartupAsDouble; var triggerFrame = Time.frameCount;
            _rebaseDeferred = false;
            WorldOrigin.Fighting = () => this != null && _battle != null && _rebaseDeferred;
            // a conversation open as the fight begins closes first, as AfterTalk closes one for what a choice opens: its camera
            // gives the view to the fight's from the first turn (ruled 2026-11-28; no conversation opens during a fight, Walkabout)
            if (Walkabout.Conversation != null && Walkabout.Conversation.IsOpen) Walkabout.Conversation.Close();
            _bodies.Clear(); _people.Clear(); _controlled.Clear(); _companions.Clear(); _fallen.Clear(); _views.Clear(); _portraits.Clear(); _intents.Clear();
            _acting = null; _busy = false; _walkingNow = null;
            _pit = pit;
            _undo = null;
            LastSummary = null;
            if (Walkabout.Search != null) Walkabout.Search.Withdraw();
            var units = new List<BattleUnit>();
            var pc = new Combatant
            {
                Id = "pc", Name = string.IsNullOrEmpty(g.Pc.Sheet.Name) ? "You" : g.Pc.Sheet.Name, Team = "player", Sheet = g.Pc.Sheet,
                Inv = g.Pc.Inventory, Morale = 70, IsPlayer = true,
            };
            _player = new BattleUnit { C = pc };
            var wp = Walkabout.Walker.transform.position;
            // (nobody begins a fight from their bed, but the shots wake those who are enemies too)
            if (pit == null)
                foreach (var p in People.StandingPeople)
                    if (p.Def != null && p.Inside && !hostiles.Contains(p) && Enemy(g, p, wp) && Roused(p)) hostiles.Add(p);
            _player.Place(WorldOrigin.WorldX(wp.x), WorldOrigin.WorldZ(wp.z));
            _player.Facing = Battle.Wrap(Walkabout.Walker.transform.eulerAngles.y);
            _bodies[_player] = Walkabout.Walker.transform;
            _controlled.Add(_player);
            units.Add(_player);
            // (who has not seen the walker come on them from a sneak is caught unaware: B11's surprise round)
            var sneaking = Walkabout.Walker.Sneaking;
            var unaware = new List<BattleUnit>();
            foreach (var h in hostiles)
            {
                var hu = UnitOf(h, true);
                units.Add(hu);
                if (sneaking && pit == null && h.Awareness < Stealth.Noticed) unaware.Add(hu);
            }
            // (a pit bout is the two of them: no party, no allies)
            if (pit == null)
            {
                // the party: every companion following the player, under the player's hand
                if (Walkabout.Party != null)
                {
                    Walkabout.Party.Gather();
                    foreach (var (id, body) in Walkabout.Party.Fighters()) units.Add(CompanionUnit(id, body));
                }
                // allies: anyone near whose ally condition holds, and the rank and file of those the player gives orders to
                var against = hostiles.Select(h => h.Def).ToList();
                foreach (var p in People.StandingPeople)
                    if (p.Def != null && !hostiles.Contains(p) && (wp - p.transform.position).sqrMagnitude < AllyReach * AllyReach
                        && ((p.Def.Ally != null && Logic.Test(p.Def.Ally, g)) || Ranks.StandsWith(g, p.Def, against)) && !Dead(g, p) && !WithPlayer(g, p) && Roused(p))
                        units.Add(UnitOf(p, false));
                pc.Lawful = Ranks.Word(g);
            }
            _ys.Clear(); _marksAt = null; _ends.Clear(); _legsLeft.Clear(); _queuedTo.Clear();
            _battle = new Battle(new NavField(this), new Rng(g.RngState != 0 ? g.RngState : 7u));
            _battle.PlayResolved += Resolved;   // (A1) the carve moves at resolution
            _indoors = Walkabout.Indoors();     // (asked once a fight: it is found by asking every interior)
            _toPlay.Clear(); PlaysDone.Clear(); ResolvedAt.Clear(); LongestLead = 0f; MostPending = 0; _walkField = null; _walkBuilds = -1;
            var (hitMod, dmgMul) = Difficulty != null ? Difficulty() : (0, 1.0);
            _battle.Difficulty = CombatDifficulty.For(DifficultyName != null ? DifficultyName() : "normal");
            _battle.EnemyHitMod = hitMod; _battle.EnemyDmgMul = dmgMul;
            foreach (var u in units) if (_controlled.Contains(u)) OnceADay.Enter(g, u.C);   // (what was used up today stays used up)
            _battle.Start(units, pit != null, ourMove || unaware.Count > 0);
            if (unaware.Count > 0) { _battle.Surprise(unaware); _player.C.Unseen = true; }   // (their first blow comes from hiding)
            else if (!ourMove) _battle.SetTraps();   // (their fight: what a trapsmith had waiting for them)
            _battle.TakePlaces();
            Debug.Log("Combat: " + string.Join(", ", units.Select(x => $"{x.C.Name} ({(x == _player ? "you" : x.Hostile ? "hostile" : "ally")}, hp {x.C.Sheet.Hp})")) + (unaware.Count > 0 ? $"; {unaware.Count} caught unaware" : ""));
            Walkabout.Walker.GoTo(Walkabout.Walker.transform.position);
            // the fight re-centred before its views, its camera and its first turn (MRC §19.4): once no sequence in flight holds the world
            // still (a word or a use ending; at most 2 s), a rebase brings its centre within 32 m of Unity's origin, where the fight's own
            // systems keep the precision they have there
            var held0 = Time.unscaledTime;
            while (WorldOrigin.Held && Time.unscaledTime - held0 < 2f) yield return null;
            Recentre(units);
            _rebaseDeferred = true;
            // the views, the ground's marks, the camera
            _fx ??= new CombatFx(transform);
            foreach (var u in units) ViewOf(u);
            if (_overlay == null) { _overlay = new GameObject("combat overlay").AddComponent<CombatOverlay>(); _overlay.transform.SetParent(transform, false); }
            _overlay.Clear();
            _pace = Pace != null ? Pace() : CombatPace.Normal;
            _camera = new CombatCamera(Walkabout.Rig) { Pace = _pace };
            if (!TryGetComponent<CombatCameraTick>(out var tick)) tick = gameObject.AddComponent<CombatCameraTick>();
            tick.Combat = this;
            ShowBar(true);
            Say(Strings.Get("combat.start"));
            if (unaware.Count > 0)
            {
                _hud?.Banner(Strings.Get("combat.surprise"), 2.2f);
                foreach (var u in unaware) FloatOver(u, Strings.Get("combat.float.surprised"), "surprised");
            }
            if (Walkabout.Input != null) Walkabout.Input.GroundTap = OnGround;
            if (Walkabout.Pad != null) Walkabout.Pad.Fight = OnPad;
            // (the carving build, ruled 2026-12-02: every living fighter stands carved into the mesh, the one acting uncarved at its turn's
            // start; the bystanders in the fight's area held and carved; every carve cut for the largest mover)
            HeldAgents.RemoveWhere(a => a == null);
            _shifts.Clear(); _appliedEnds.Clear(); _turnUnit = null;
            _moverR = 0f;
            foreach (var x in units) { var ag = AgentOf(x); if (ag != null) _moverR = Mathf.Max(_moverR, ag.radius); }
            if (_moverR <= 0f) _moverR = PlaceNav.AgentRadius;
            // (A1, ruling 3 of 2026-12-03: the walkable ground as baked, taken before any carve; carve changes still pending from before waited
            // for first, the wait timed)
            // (R3, ruled 2026-12-03 22:3xZ and 22:5xZ: a fight takes its ground once the world under it has settled, and the ground does not
            // change under a fight: after the re-centring, until the mesh's builder has nothing in flight and nothing owed, a build owed to the
            // rebase included, and every chunk meeting the fight's area and the field's reach stands; then the field is taken, the wait said)
            // (H6 (a), ruled 2026-12-04) checked before it yields: a coroutine yielded to costs its caller a frame even when it ends at once
            // (r55: the ground's wait was always one whole frame, 93-259 ms); ground already settled is taken in the trigger's frame
            if (!GroundSettledNow()) yield return GroundSettles();
            var settle0 = Time.realtimeSinceStartupAsDouble;
            if (_pending.Count > 0) yield return CarvesSettled();
            SettleWaitMs = (Time.realtimeSinceStartupAsDouble - settle0) * 1000.0;
            TakeWalkField();
            GroundTaken(trigger, triggerFrame);
            _fighting.Clear();
            foreach (var p in _people.Values) if (p != null) _fighting.Add(p);
            CullForTheFight();
            if (Walkabout.Nav != null) { Walkabout.Nav.Changed -= NavChanged; Walkabout.Nav.Changed += NavChanged; }
            _carveBound = CombatCamera.BaseFocusSeconds / Mathf.Max(0.1f, _pace.Speed);
            TakeArea();
            foreach (var x in units) Stand(x);
            var shown = 0;
            var quiet = 0;   // turns in a row in which nobody spent anything
            while (_battle.Active)
            {
                _pace = Pace != null ? Pace() : CombatPace.Normal;
                _camera.Pace = _pace;
                var before = Floats.Picture(_battle);
                var u = _battle.NextTurn();
                // (what the turn's start did: a bleed, a burn, the ground; someone caught off guard)
                ShowChanges(before, null);
                if (u == null) break;
                FlushLog(ref shown);
                var logged = _battle.Log.Count;
                MarksDirty();
                // (the fight's area re-taken; the one acting has its carve cleared, the clear waited for within its turn's opening)
                TakeArea();
                _turnUnit = u;
                Uncarve(u);
                if (_controlled.Contains(u)) yield return PlayerTurn(u);
                else yield return AiTurn(u);
                quiet = u.C.Ap >= CombatRules.MaxAp(u.C) && _battle.Log.Count == logged ? quiet + 1 : 0;
                if (quiet >= _battle.Order.Count * 3 || _battle.Stalemate) { _battle.Standoff(); _quietUntil = Clock + 60.0; }
                _battle.EndTurn();
                FlushLog(ref shown);
                // (the hand-over, D1 and D2: every body still walking stands, then every living fighter is carved at its place)
                yield return StandAll();
                yield return null;
            }
            FlushLog(ref shown);
            yield return Finish();
        }

        // ---- the end -------------------------------------------------------------------------------------------------

        private IEnumerator Finish()
        {
            var g = Walkabout.Game;
            if (Walkabout.Input != null) Walkabout.Input.GroundTap = null;
            if (Walkabout.Pad != null) Walkabout.Pad.Fight = null;
            ClearPreview();
            _overlay?.Clear();
            _camera?.End();
            // (the fight's carves go first: their clears are verified alongside the end's beat, then the agents come back, then the routines)
            ClearCarves();
            // (the game's dice go on from where the fight left them: two fights running began on the same rolls; what was used up today stays so)
            g.RngState = _battle.Rng.State;
            foreach (var u in _battle.Units) if (_controlled.Contains(u)) OnceADay.Leave(g, u.C);
            if (_pit != null) { yield return FinishBout(g); yield break; }
            // what the fight did to the world: the dead stay dead, the living keep their wounds; who surrendered and lives has yielded
            // (no fight with them starts by itself again, Turned)
            var laid = new HashSet<BattleUnit>();
            foreach (var u in _battle.Units)
            {
                if (u == _player || _companions.Contains(u)) continue;   // (a companion's wounds are on their own sheet)
                if (!g.Npcs.TryGetValue(u.C.Id, out var save)) g.Npcs[u.C.Id] = save = new NpcSave();
                save.Hp = u.C.Sheet.Hp;
                // (dead by their own name and by the post they stood at: the story asks for either)
                var post = _people.TryGetValue(u, out var body) && body != null ? body.Id : null; var where = body != null ? body.Map?.Id : null;
                // (and what they had is there to be found: on who fell; the weapon of who gave up, on the ground)
                if (body != null && (!u.Alive || u.Surrendered && !_battle.Parleyed))
                {
                    var spot = WorldOrigin.ToWorld(body.transform.position); var def = body.Def ?? (Registry.Npcs.TryGetValue(u.C.Id, out var d0) ? d0 : null);
                    var left = !u.Alive ? Fallen.Fell(g, def, u.C.Inv, where, spot.x, spot.y, spot.z) : Fallen.Yielded(g, def, u.C.Inv, where, spot.x, spot.y, spot.z);
                    if (left is { Laid: true }) laid.Add(u);
                }
                if (!u.Alive) Deaths.Fell(g, u.C.Id, post, where);
                // (a parley holds as a surrender does, and who ran from a fight their side lost is beaten too: the story waited for ever for
                // somebody who got away, 2026-12-22)
                else if (_battle.Beaten(u)) Deaths.Yielded(g, u.C.Id, post, where);
            }
            _battle.LiftMines();
            // companions who went down get up wounded, never dead
            if (Walkabout.Party != null) Walkabout.Party.AfterFight((int)g.Minutes);
            else Party.AfterFight(g, (int)g.Minutes);
            Camp.Triage(g);
            var outcome = _battle.Outcome ?? "truce";
            // losing forward: people whose content says what follows when they beat the player leave them on the ground, hurt,
            // and the story goes on (the opening's outriders: a lost fight sent the player back to the title, an hour of play
            // gone, 2026-11-16)
            if (outcome == "defeat")
            {
                var beaten = _battle.Units.Where(u => u != _player && u.Hostile)
                    .Select(u => Registry.Npcs.TryGetValue(u.C.Id, out var d) ? d : null).Where(d => d?.Beaten != null).Distinct().ToList();
                if (beaten.Count > 0)
                {
                    foreach (var d in beaten) Logic.Apply(d.Beaten, g);
                    var hp = System.Math.Max(1, Sheet.Derived(g.Pc.Sheet).MaxHp / 4);
                    g.Pc.Sheet.Hp = hp;
                    if (_player != null) _player.C.Sheet.Hp = hp;
                    outcome = "beaten";
                }
            }
            // whoever of a job's or a ruin's people were in it: that is settled now (P12)
            var they = _battle.Units.Where(u => u != _player && u.Hostile).Select(u => u.C.Id).ToList();
            // ("fled" is won: nobody of the other side stands, and one of them got away)
            var settled = outcome is "victory" or "fled" || (outcome == "truce" && _battle.Parleyed);
            Core.Quest.Jobs.FightOver(g, they, settled);
            Core.Quest.Ruins.FightOver(g, they, settled);
            if (settled && Ranks.Bounty(g, _battle.Units.Where(u => u != _player && u.Hostile && (!u.Alive || u.Surrendered)).Select(u => u.C.Id)) is > 0 and var bounty)
                Say(Strings.Get("combat.bounty", bounty));
            // (a fight that did not end in a win is not taken up again by itself at once: the beaten get up, a truce holds)
            if (outcome is not ("victory" or "fled")) _quietUntil = System.Math.Max(_quietUntil, Clock + 120.0);
            Say(Strings.Get(outcome == "defeat" || outcome == "beaten" ? "combat.lost" : outcome == "truce" ? _battle.Parleyed ? "combat.parleyed" : "combat.truce" : "combat.won"));
            // (B11: how it ended, in words: the dead, the prisoners, those who got away, the XP)
            LastSummary = FightSummary.Of(_battle, Strings.Get, outcome);
            _hud?.Summary(LastSummary.Title, LastSummary.Lines);
            if (settled && Walkabout.Search != null) Walkabout.Search.Offer();
            var beat = outcome == "defeat" || outcome == "beaten" ? 2.5f : 1.6f;
            yield return new WaitForSeconds(beat);
            // (beaten, the player gets up off the ground and the story goes on: left lying, the walker stayed a ragdoll)
            if (outcome == "beaten" && _player != null) ViewOf(_player)?.OnRise();
            // (A1: the weapons back in their holsters and slings, the living back to their own motion)
            foreach (var u in _battle.Units)
                if (_views.TryGetValue(u, out var ev))
                {
                    // (who laid theirs down goes on without it: a view takes up again what its fighter is said to hold)
                    if (laid.Contains(u) && ev is SecondFace.Game.Fighting.AnimatedUnitView { Fighter: { } f }) f.Equip(CombatMotion.For(null), false);
                    ev.OnEnd();
                }
            // (the clears verified within the end's beat; the living's agents back on the mesh where they stand)
            _carveBound = beat;
            yield return AgentsBack();
            // (the dead lie where they fell, no longer of the place's people)
            foreach (var u in _battle.Units) if (!u.Alive && Walkabout.Dead != null && !_companions.Contains(u) && _people.TryGetValue(u, out var fell)) Walkabout.Dead.Lay(fell);
            ShowBar(false);
            _battle = null;
            // (their routines back last, once the fight is over (ruled 2026-12-02): released before its end sequence, the town's routines
            // walked the fighters off while the fight still held the stage, u27)
            foreach (var p in _people.Values) if (p != null) p.Held = false;
            UncullAfterHandBacks();
            LetBystandersGo();
            if (Walkabout.Nav != null) Walkabout.Nav.Changed -= NavChanged;
            Walkabout.Quests.Update();
            if (Walkabout.Piles != null) Walkabout.Piles.Sync(g);
            Ended?.Invoke(outcome);
        }

        /// <summary>The end of a pit bout (port of the web game's): both fighters get back up off the floor, the loser hurt;
        /// the opponent goes back to what they were doing, nobody's enemy; the terms pay by the outcome (Core
        /// <see cref="Pit.Settle"/>); the game goes on whoever won.</summary>
        private IEnumerator FinishBout(GameState g)
        {
            var terms = _pit;
            var opponent = _battle.Units.FirstOrDefault(u => u != _player && u.Hostile);
            var result = Pit.Settle(g, opponent?.C.Sheet, opponent?.C.Id, _battle.Outcome ?? "truce", terms, Walkabout.Quests);
            LastBout = result;
            if (_player != null) _player.C.Sheet.Hp = g.Pc.Sheet.Hp;
            Say(Strings.Get(result == "won" ? "combat.pit_won" : result == "lost" ? "combat.pit_lost" : "combat.pit_called"));
            _hud?.Summary(Strings.Get(result == "won" ? "combat.pit_won" : result == "lost" ? "combat.pit_lost" : "combat.pit_called"), null);
            yield return new WaitForSeconds(result == "lost" ? 2f : 1f);
            foreach (var u in _battle.Units) ViewOf(u)?.OnRise();
            foreach (var u in _battle.Units) if (_views.TryGetValue(u, out var ev)) ev.OnEnd();
            _carveBound = result == "lost" ? 2f : 1f;
            yield return AgentsBack();
            ShowBar(false);
            _battle = null;
            _pit = null;
            foreach (var p in _people.Values) if (p != null) p.Held = false;   // (their routines back last, as Finish's)
            UncullAfterHandBacks();
            LetBystandersGo();
            if (Walkabout.Nav != null) Walkabout.Nav.Changed -= NavChanged;
            Walkabout.Quests.Update();
            Ended?.Invoke("pit_" + result);
        }

        // ---- the bar ---------------------------------------------------------------------------------------------------

        // (play-ch1 T44: the turn order along the top, health over every head, the action points and the fight's last lines
        // beside the party, the turn's buttons in the action cluster's place; the HUD's own buttons give way meanwhile)
        private void ShowBar(bool on)
        {
            var ui = UIService.Instance;
            if (ui == null) return;
            if (on)
            {
                if (_hud == null)
                {
                    _hud = new SecondFace.Game.UI.CombatHud(ui);
                    _hud.Pressed += OnAction;
                    _hud.PortraitTapped += OnPortrait;
                    _hud.BionicPressed += OnBionic;
                    _hud.EdgeTapped += OnPortrait;
                }
                if (_hud.Root.parent == null) _hud.Open(ui);
                _hud.HideSummary(); _hud.HideCard(); _hud.HidePoint();
                _lines.Clear();
                Refresh();
            }
            else _hud?.Close();
            Shown?.Invoke(on);
        }

        /// <summary>The fight's HUD (null outside a fight's first).</summary>
        public SecondFace.Game.UI.CombatHud Hud => _hud;
        /// <summary>The fight's HUD is up (through the fight and its last line, a moment after the battle itself ends).</summary>
        public bool HudUp => _hud != null && _hud.Root.parent != null;

        private bool Mine() => Active && _acting != null && _battle.Current == _acting && !_busy;

        private void Refresh()
        {
            if (_hud == null || _battle == null) return;
            var cur = _battle.Current;
            var mine = cur != null && cur == _acting;
            // (before the first turn it is nobody's: "'s turn." stood there with no name, 2026-12-27)
            var status = cur == null ? null
                : !mine ? Strings.Get("combat.their_turn", cur.C.Name)
                : cur == _player ? Strings.Get("combat.ap", cur.C.Ap, CombatRules.MaxAp(cur.C))
                : $"{cur.C.Name} · {Strings.Get("combat.ap", cur.C.Ap, CombatRules.MaxAp(cur.C))}";
            // (whose turn it is stands over the lines: the line that says the same is not read twice)
            _hud.Status(status, string.Join("\n", mine ? _lines : _lines.FindAll(l => l != status)));
            _hud.Mine(mine && !_busy);
            if (cur != null) _hud.Pips(cur.C.Ap, CombatRules.MaxAp(cur.C), mine ? _spend : 0);
            if (mine) _hud.Actions(CombatActions.For(_battle, cur, _undo?.Record, Strings.Get));
            _hud.ArmEndTurn(mine && _endArmed);
            _hud.Lit("throw", mine && _throwItem != null);
            RefreshBionics(cur, mine);
            MarksDirty();
        }

        private readonly List<SecondFace.Game.UI.CombatHud.Fighter> _fighters = new();
        private readonly List<TurnSlot> _slots = new();
        private readonly Dictionary<BattleUnit, Texture> _portraits = new();
        private int _fighterCount;
        private bool _marksDirty = true;
        private System.Func<Vector3, Vector2?> _toPanel;
        private Camera _cam;
        private Vector2 _panelArea;

        private void MarksDirty() => _marksDirty = true;

        /// <summary>Where the mover's body stood when its marks were last read from it (null: not read from a body).</summary>
        private Vector3? _marksAt;

        /// <summary>A unit whose body walks a move the battle has already taken (F3: committed as its walk begins): waited for
        /// (<see cref="_walkingNow"/>) or walked on while the fight goes on (its view's Moving).</summary>
        private bool Walking(BattleUnit u) => u != null && (u == _walkingNow || (_views.TryGetValue(u, out var v) && v != null && v.Moving));
        private BattleUnit _walkingNow;

        // ---- the rules' height for a unit (ruled 2026-11-28) ----------------------------------------------------------------
        // The NavMesh's height at the unit's logical place, never its body's. Its moves are the battle's as their walks begin (F3),
        // so its body is often still on the way, at the start's height. Kept per place: read from the mesh again whenever the unit's
        // place is not the one it was read at (a walk, Battle.Moved; the step at the end of a clip that applies its root, Battle.Shifted,
        // which also sets the body to this height; the fight's start, from the bodies; a battle restored, from its save). Battle logs on
        // uneven ground may differ from before this change, because until then the rules read the body's height (Ground and LineOfSight's
        // eye heights).
        private readonly Dictionary<BattleUnit, (double X, double Z, float Y)> _ys = new();

        /// <summary>The NavMesh's height at <paramref name="u"/>'s logical place (see above).</summary>
        internal float PlaceY(BattleUnit u)
        {
            if (u == null) return 0f;
            // (a standing unit's height kept from before its carve: inside its own hole the mesh's nearest point is the hole's edge, and an
            // intent's trial moves overwrite the cache below)
            if (_carves.TryGetValue(u, out var k) && k.X == u.PX && k.Z == u.PZ) return k.At.y;
            if (_ys.TryGetValue(u, out var c) && c.X == u.PX && c.Z == u.PZ) return c.Y;
            var y = MeshY(u.PX, u.PZ, _ys.TryGetValue(u, out c) ? c.Y : _bodies.TryGetValue(u, out var t) && t != null ? t.position.y : 0f);
            // (a trial's place, a hypothetical evaluation's (Core Battle.Trying: an intent's moves, a threat's stand), is never written: the
            // cache holds the units' real places only; written, a trial's height replaced the place's, ruled 2026-12-02)
            if (_battle != null && _battle.Trying) TrialHeights++;
            else _ys[u] = (u.PX, u.PZ, y);
            return y;
        }

        /// <summary>The height of a place just committed, kept when it is the unit's place: the mesh's under it (<see cref="MeshY"/>),
        /// from <paramref name="y"/>, the move's goal's. That goal lies on the planned path's straight line between two of its corners,
        /// which runs above or below the mesh where the ground between them curves.</summary>
        private void PlaceY(BattleUnit u, double x, double z, float y) { if (u != null && u.PX == x && u.PZ == z) _ys[u] = (x, z, MeshY(x, z, y)); }

        /// <summary>Within this of the place on the ground (m), the mesh's nearest point is taken as the point under it: its height is
        /// then within this times the slope's tangent of the mesh's at the place, a millimetre at the steepest the agents walk (45°).</summary>
        internal const float MeshYTolerance = 0.001f;
        /// <summary>The most nearest-point samples <see cref="MeshY"/> takes: at the steepest slope (45°) each leaves half the height's
        /// error (below), so 12 bring the worst start the 3 m search finds, 3 m off, under the millimetre.</summary>
        internal const int MeshYSamples = 12;

        /// <summary>The NavMesh's height under a place on the ground (<paramref name="x"/>, <paramref name="z"/>, the battle's terms),
        /// from a first guess <paramref name="y"/>. The mesh's nearest point to a point h above (or below) a slope of θ lies
        /// h sin θ cos θ to one side of the place, its height leaving h sin² θ of the error; so the nearest point is taken again from the
        /// place at each height found until it lies under the place within <see cref="MeshYTolerance"/> (ruled 2026-11-29). Two samples
        /// (the rule until then) left the rules' height 6-118 mm off the mesh on the square's slopes (the fight-move test, u22b).</summary>
        internal static float MeshY(double x, double z, float y)
        {
            for (var k = 0; k < MeshYSamples; k++)
            {
                var p = WorldOrigin.ToUnity(x, y, z);
                if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) break;
                y = hit.position.y;
                float dx = hit.position.x - p.x, dz = hit.position.z - p.z;
                if (dx * dx + dz * dz < MeshYTolerance * MeshYTolerance) break;
            }
            return y;
        }

        /// <summary>The turn order and the bars over heads, every frame of a fight (people move; the camera turns); their
        /// marks (cover, flank, sight of the preview, held shots, intents, a throw's catch) when anything has changed.</summary>
        /// <summary>The fight camera's tick, from <see cref="CombatCameraTick"/> at 40 (with the cameras, after the people).</summary>
        internal void TickCamera() { if (_camera != null && Active) _camera.Tick(); if (Active) SeeThem(); }

        private readonly List<(Vector3 Feet, float Wide)> _seen = new(); private float _planning;
        /// <summary>What is built over or before the fighters opens round each of them (PlaceReveal), and wider round one's own whose turn it is.</summary>
        private void SeeThem()
        {
            _seen.Clear();
            _planning = Mathf.MoveTowards(_planning, PlayersTurn ? PlaceReveal.Planning : 0f, Time.deltaTime * 8f);
            // (the one whose turn it is first: there may be more of them than openings)
            if (_battle.Current is { } now) Add(now);
            foreach (var u in _battle.Units) if (u != _battle.Current) Add(u);
            PlaceReveal.Fighters(_seen);

            void Add(BattleUnit u)
            {
                if (!(u.InFight || u.Surrendered) || (u.Hidden && u.Hostile) || BodyOf(u) is not { } body || body == null) return;
                _seen.Add((body.position, u == _acting ? _planning : 0f));
            }
        }

        private void LateUpdate()
        {
            if (_pending.Count > 0) VerifyCarves(settle: false);   // (every carve made or cleared, verified each frame: its frames kept; no change made here, after the frame's NavMesh update)
            ProbeSteps();
            RaiseEnds();
            // (on through the fight's last seconds too: the last numbers rise, the end is read)
            if (_hud == null || _battle == null || _hud.Root.parent == null) return;
            _cam = Walkabout != null && Walkabout.Stage != null ? Walkabout.Stage.Camera : UnityEngine.Camera.main;
            if (_cam == null || UIService.Instance == null) return;
            // the mover's marks again each time its body has gone one of the field's cells (Battle.CacheCell, 1/8 m: the cover and
            // the heights the marks are made of are the field's per cell)
            if (_battle.Current is { } mover && Walking(mover) && _bodies.TryGetValue(mover, out var mbody) && mbody != null
                && (_marksAt is not { } ma || new Vector2(mbody.position.x - ma.x, mbody.position.z - ma.z).magnitude >= (float)Battle.CacheCell)) MarksDirty();
            if (_marksDirty) { _marksDirty = false; Marks(); }
            for (var i = 0; i < _fighterCount; i++)
            {
                var u = _slots[i].Unit;
                _fighters[i].Over = _bodies.TryGetValue(u, out var body) && body != null ? Over(body) : Vector3.zero;
            }
            // a portrait asked a frame, shown once drawn (Portraits: in the next frame's step after the passes; no wait: initials until then)
            var asked = false;
            for (var i = 0; i < _fighterCount; i++)
            {
                var u = _slots[i].Unit;
                if (_portraits.TryGetValue(u, out var have))
                {
                    if (_fighters[i].Portrait == null && Portraits.Ready(have)) { _fighters[i].Portrait = have; }
                    continue;
                }
                if (asked) continue;
                var body = _bodies.TryGetValue(u, out var b) ? b : null;
                if (body != null && body.GetComponentInChildren<Animator>() == null) continue;   // (not dressed yet: asked again, the others meanwhile)
                _portraits[u] = body != null ? FacePictures.Of(body.gameObject) : null;
                asked = true;
            }
            // (placed from the camera's own view, not the window's pixels: a camera drawing to another size, a capture,
            // put the bars in the top corner)
            _panelArea = _hud.Area;
            _toPanel ??= ToPanel;
            _hud.Frame(_fighters, _fighterCount, _toPanel);
            MarkEdges();
        }

        private Vector2? ToPanel(Vector3 w)
        {
            if (w == Vector3.zero || _panelArea.x <= 0f || _cam == null) return null;
            var v = _cam.WorldToViewportPoint(w);
            if (v.z <= 0f || v.x < 0f || v.y < 0f || v.x > 1f || v.y > 1f) return null;
            return new Vector2(v.x * _panelArea.x, (1f - v.y) * _panelArea.y);
        }

        /// <summary>The fighters as the HUD shows them, and their marks: the order (Core <see cref="TurnOrder"/>), health and
        /// statuses; the cover each has against the one acting (from the previewed point when a walk is previewed), flanked;
        /// an eye on those who would see the previewed point; held shots; the intents the difficulty shows; ours caught in
        /// a throw's footprint.</summary>
        private void Marks()
        {
            _fighterCount = TurnOrder.Fill(_battle, _slots, u => _controlled.Contains(u));
            var acting = _battle.Current;
            var gun = acting != null && !CombatRules.IsMelee(CombatRules.WeaponOf(acting.C).def);
            double ax = acting?.PX ?? 0, az = acting?.PZ ?? 0;
            // (F3: a move is the battle's as its walk begins; while the mover's body is on its way its marks are read from where the
            // body is, so they change as it passes cover, never at once from the goal)
            _marksAt = null;
            if (Walking(acting) && _bodies.TryGetValue(acting, out var mb) && mb != null)
            {
                ax = WorldOrigin.WorldX(mb.position.x); az = WorldOrigin.WorldZ(mb.position.z); _marksAt = mb.position;
            }
            if (_preview != null && acting == _acting) { ax = _preview.X; az = _preview.Z; }
            var heat = _battle.SeenThrough();
            for (var i = 0; i < _fighterCount; i++)
            {
                if (_fighters.Count <= i) _fighters.Add(new SecondFace.Game.UI.CombatHud.Fighter());
                var s = _slots[i]; var u = s.Unit; var f = _fighters[i];
                if (f.Name != u.C.Name) { f.Name = u.C.Name; f.Initials = SecondFace.Game.UI.CombatHud.InitialsOf(u.C.Name); }
                f.Hostile = s.Hostile; f.Player = s.Player; f.Controlled = s.Controlled; f.Current = s.Current; f.NextRound = s.NextRound;
                f.Down = !u.InFight; f.Hp = s.Hp; f.MaxHp = s.MaxHp;
                f.Portrait = _portraits.TryGetValue(u, out var tex) && Portraits.Ready(tex) ? tex : null;   // (initials until it is drawn)
                f.Statuses.Clear(); f.Statuses.AddRange(s.Statuses);
                f.Cover = null; f.Flanked = false; f.Sees = false; f.Caught = false; f.Intent = null;
                f.Watching = u.Watch != null && !(u.Hidden && u.Hostile);
                f.Heat = heat.Count > 0 && heat.Contains(u);
                f.Edge = EdgeMarks.Threat(_slots, _fighterCount, i);
                if (acting != null && gun && u != acting && u.Hostile != acting.Hostile && !(u.Hidden && u.Hostile))
                {
                    var cs = _battle.CoverAt(acting, ax, az, u, u.PX, u.PZ);
                    var lvl = cs.Level == "half" && cs.HighGround ? "none" : cs.Level;
                    f.Cover = lvl; f.Flanked = cs.Flanked;
                }
                if (_preview?.Threats != null) foreach (var (foe, _) in _preview.Threats.Seen) if (foe == u) f.Sees = true;
                if (_throwPlan != null) foreach (var (cu, ally, _) in _throwPlan.Caught) if (cu == u && ally) f.Caught = true;
                if (_intents.TryGetValue(u, out var it) && it != null) f.Intent = it.C.IsPlayer ? Strings.Get("hud.you") : it.C.Name;   // (as the party's own row calls them)
            }
        }

        /// <summary>Just over a fighter's head (their head bone when they have one, else their height).</summary>
        private static Vector3 Over(Transform body)
        {
            var anim = body.GetComponentInChildren<Animator>();
            var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position + Vector3.up * 0.32f : body.position + Vector3.up * 2.05f;
        }

        private readonly List<string> _lines = new();
        private void Say(string line)
        {
            _lines.Add(line);
            while (_lines.Count > 2) _lines.RemoveAt(0);
            Refresh();
        }

        private void FlushLog(ref int shown)
        {
            for (; shown < _battle.Log.Count; shown++) { Say(_battle.Log[shown]); Debug.Log("Combat log: " + _battle.Log[shown]); }
        }

        // ---- the path ----------------------------------------------------------------------------------------------------

        private static float PathLength(NavMeshPath p)
        {
            var d = 0f;
            for (var i = 1; i < p.corners.Length; i++) d += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            return d;
        }

        private static Vector3 PointAlong(NavMeshPath p, float metres)
        {
            if (p.corners.Length == 0) return Vector3.zero;
            var left = metres;
            for (var i = 1; i < p.corners.Length; i++)
            {
                var seg = Vector3.Distance(p.corners[i - 1], p.corners[i]);
                if (left <= seg) return Vector3.Lerp(p.corners[i - 1], p.corners[i], seg > 0 ? left / seg : 0f);
                left -= seg;
            }
            return p.corners[p.corners.Length - 1];
        }

        // ---- the world as the battle sees it -------------------------------------------------------------------------------

        private sealed class NavField : IBattleField, IBattleGeometry
        {
            private readonly Combat _c;
            public NavField(Combat c) { _c = c; }

            // ---- the geometry (Core IBattleGeometry: heights and walks from the NavMesh, cover around a point by raycasts
            // at waist and head height in eight directions; no surfaces or exits from the world yet) ---------------------

            /// <summary>A height to look for the ground from: the walker's (a fight is local).</summary>
            private float HintY => _c.Walkabout != null && _c.Walkabout.Walker != null ? _c.Walkabout.Walker.transform.position.y : 0f;

            public double Height(double x, double z)
            {
                var p = WorldOrigin.ToUnity(x, HintY, z);
                if (_c.InHole(p, out var hy)) return hy;
                return NavMesh.SamplePosition(p, out var hit, 6f, NavMesh.AllAreas) ? hit.position.y : HintY;
            }

            private static readonly Vector3[] Dirs =
            {
                new(1, 0, 0), new(-1, 0, 0), new(0, 0, 1), new(0, 0, -1),
                new(0.7071f, 0, 0.7071f), new(0.7071f, 0, -0.7071f), new(-0.7071f, 0, 0.7071f), new(-0.7071f, 0, -0.7071f),
            };

            public IReadOnlyList<CoverPiece> CoverAround(double x, double z)
            {
                var g = Floor(x, z, HintY);
                var l = new List<CoverPiece>();
                bool Blocked(Vector3 dir, float h) =>
                    Physics.Raycast(g + Vector3.up * h, dir, out var hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Animator>() == null;
                foreach (var d in Dirs)
                {
                    var lvl = Blocked(d, 1.45f) ? "full" : Blocked(d, 0.7f) ? "half" : null;
                    if (lvl != null) l.Add(new CoverPiece(d.x, d.z, lvl));
                }
                return l;
            }

            public IReadOnlyList<(double X, double Z)> Path(BattleUnit u, double x, double z)
            {
                if (!Walk(u, x, z, out _)) return System.Array.Empty<(double, double)>();
                var l = new List<(double X, double Z)>(_walk.Count + 1) { (u.PX, u.PZ) };
                for (var i = 1; i < _walk.Count; i++) l.Add((WorldOrigin.WorldX(_walk[i].x), WorldOrigin.WorldZ(_walk[i].z)));
                return l;
            }

            private readonly List<Vector3> _walk = new();
            /// <summary>The walk from a unit's place to a point on the mesh (D4: from inside its own hole, and into another's, by the hole's
            /// edge on the straight line, ruled 2026-12-02); false when there is no whole path.</summary>
            private bool Walk(BattleUnit u, double x, double z, out float length)
            {
                var y = YOf(u);
                return _c.WalkOf(WorldOrigin.ToUnity(u.PX, y, u.PZ), WorldOrigin.ToUnity(x, y, z), Ground(u.PX, u.PZ, y), Ground(x, z, y), _walk, out length);
            }

            public bool SightBetween(double ax, double az, double bx, double bz)
            {
                var y = HintY;
                return Clear(Floor(ax, az, y) + Vector3.up * 1.5f, Floor(bx, bz, y) + Vector3.up * 1.1f);
            }

            public string GroundAt(double x, double z) => null;

            public IReadOnlyList<(double X, double Z)> Exits(BattleUnit u) => System.Array.Empty<(double, double)>();

            /// <summary>(A1, ruled 2026-12-03 19:40Z; ruling 3) An applied play's end: inside another fighter's hole it is not (that hole's edge
            /// on the mesh outward); else the walkable ground as baked judges it (<see cref="WalkField"/>: a carve hides the ground under it, the
            /// unit's own above all), and an end off it is snapped to its nearest point there (counted and logged: C4 items); an end the field
            /// cannot judge (no field, outside it, no ground within reach) is judged as before (the own hole's ground taken, else the mesh's,
            /// <see cref="MeshUnder"/>), counted.</summary>
            public bool Standable(BattleUnit u, double x, double z, out double sx, out double sz)
            {
                sx = x; sz = z;
                var p = WorldOrigin.ToUnity(x, (float)Height(u.PX, u.PZ), z);
                var own = u != null && _c._carves.TryGetValue(u, out var oc) ? oc : null;
                foreach (var c in _c._allCarves)
                {
                    if (c == own) continue;
                    var d = p - c.At; d.y = 0f;
                    if (d.sqrMagnitude >= c.Hole * c.Hole) continue;
                    var dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.forward;
                    var e = _c.Edge(c, p, p + dir * (2f * c.Hole));
                    if (e.HasValue) { sx = WorldOrigin.WorldX(e.Value.x); sz = WorldOrigin.WorldZ(e.Value.z); }
                    else if (!MeshUnder(x, z, p.y, out var nb) && nb.HasValue) { sx = WorldOrigin.WorldX(nb.Value.x); sz = WorldOrigin.WorldZ(nb.Value.z); }
                    return false;
                }
                var inOwn = false;
                if (own != null) { var o = p - own.At; o.y = 0f; inOwn = o.sqrMagnitude < own.Hole * own.Hole; }
                var f = _c._walkField;
                double fx = x, fz = z, off = 0;
                var judged = f != null ? f.Standable(x, z, p.y, out fx, out fz, out off) : null;
                if (judged == null)
                {
                    _c.EndsUnverified++;
                    Debug.Log($"Combat PLAY end not judged by the walkable field: {u.C.Id} at ({x:0.000}, {z:0.000}){(inOwn ? ", inside its own hole" : "")}: "
                              + $"{(f == null ? "no field" : "outside it, or no ground within its reach")}; judged as before (A1, ruling 3)");
                    if (inOwn) { _c.OwnHoleEnds++; return true; }
                    if (MeshUnder(x, z, p.y, out var near)) return true;
                    if (near.HasValue) { sx = WorldOrigin.WorldX(near.Value.x); sz = WorldOrigin.WorldZ(near.Value.z); }
                    return false;
                }
                if (_c.WalkStale)
                {
                    _c.EndsOnStaleField++;
                    Debug.Log($"Combat PLAY end judged on a stale walkable field (the mesh rebuilt in the fight): {u.C.Id} at ({x:0.000}, {z:0.000}), frame {Time.frameCount} (A1, ruling 3)");
                }
                if (judged == true) { if (inOwn) _c.OwnHoleEnds++; return true; }
                _c.EndsOffWalkable++;
                if (inOwn) _c.OwnHoleOffWalkable++;
                var q = WorldOrigin.ToUnity(fx, p.y, fz);
                foreach (var c in _c._allCarves)
                {
                    if (c == own) continue;
                    var d = q - c.At; d.y = 0f;
                    if (d.sqrMagnitude >= c.Hole * c.Hole) continue;
                    if (!MeshUnder(x, z, p.y, out var nb) && nb.HasValue) { sx = WorldOrigin.WorldX(nb.Value.x); sz = WorldOrigin.WorldZ(nb.Value.z); }
                    Debug.Log($"Combat PLAY end off the walkable mesh: {u.C.Id} at ({x:0.000}, {z:0.000}) {off * 1000:0.0} mm off it{(inOwn ? ", inside its own hole" : "")}; "
                              + $"its nearest point there inside {c.Who}'s hole: snapped to the carved mesh's nearest, ({sx:0.000}, {sz:0.000}) (C4; A1, ruling 3)");
                    return false;
                }
                sx = fx; sz = fz;
                Debug.Log($"Combat PLAY end off the walkable mesh: {u.C.Id} at ({x:0.000}, {z:0.000}) {off * 1000:0.0} mm off it{(inOwn ? ", inside its own hole" : "")}: snapped to ({fx:0.000}, {fz:0.000}) (C4; A1, ruling 3)");
                return false;
            }

            private Vector3 Ground(double x, double z, float y)
            {
                var p = WorldOrigin.ToUnity(x, y, z);
                return NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) ? hit.position : p;
            }

            /// <summary>The ground under a point: inside a standing body's hole, the carve's own (kept from before it: the mesh's nearest
            /// point there is the hole's edge, up to 0.6 m off), else the mesh's (<see cref="Ground"/>).</summary>
            private Vector3 Floor(double x, double z, float y)
            {
                var p = WorldOrigin.ToUnity(x, y, z);
                return _c.InHole(p, out var hy) ? new Vector3(p.x, hy, p.z) : Ground(x, z, y);
            }

            private float YOf(BattleUnit u) => _c.PlaceY(u);

            public double PathLength(BattleUnit u, double x, double z) => Walk(u, x, z, out var length) ? length : double.PositiveInfinity;

            private static bool Clear(Vector3 eye, Vector3 at) => PlaceCovers.Open(eye, at);

            public bool LineOfSight(BattleUnit a, BattleUnit b) => LineOfSightFrom(a.PX, a.PZ, b, YOf(a));
            public bool LineOfSightFrom(double x, double z, BattleUnit b) => LineOfSightFrom(x, z, b, YOf(b));
            private bool LineOfSightFrom(double x, double z, BattleUnit b, float y)
            {
                var eye = WorldOrigin.ToUnity(x, y + 1.5f, z);
                var at = WorldOrigin.ToUnity(b.PX, YOf(b) + 1.1f, b.PZ);
                return Clear(eye, at);
            }

            public string Cover(BattleUnit att, BattleUnit def)
            {
                var d = WorldOrigin.ToUnity(def.PX, YOf(def), def.PZ);
                var a = WorldOrigin.ToUnity(att.PX, YOf(att), att.PZ);
                var dir = a - d; dir.y = 0f;
                if (dir.magnitude < 2f) return "none";
                dir.Normalize();
                bool Blocked(float h) =>
                    Physics.Raycast(d + Vector3.up * h, dir, out var hit, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Animator>() == null;
                if (Blocked(1.45f)) return "full";
                return Blocked(0.7f) ? "half" : "none";
            }

            public CombatContext Context(BattleUnit def)
            {
                var clock = _c.Walkabout.Stage != null ? _c.Walkabout.Stage.Clock : null;
                var hour = clock != null ? (clock.Minutes % 1440) / 60.0 : 12.0;
                var night = hour < 5.5 || hour >= 20.5;
                return new CombatContext { Night = night, Darkness = night ? 0.55 : 0, Indoor = _c._indoors };
            }

            public IEnumerable<(double X, double Z)> Candidates(BattleUnit u, double reach)
            {
                var y = YOf(u);
                for (var r = 1.5; r <= reach + 0.01; r += 1.5)
                    for (var k = 0; k < 12; k++)
                    {
                        var ang = k * Mathf.PI / 6 + r * 0.37;
                        var p = WorldOrigin.ToUnity(u.PX + System.Math.Cos(ang) * r, y, u.PZ + System.Math.Sin(ang) * r);
                        if (NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) yield return (WorldOrigin.WorldX(hit.position.x), WorldOrigin.WorldZ(hit.position.z));
                    }
            }
        }
    }
}
