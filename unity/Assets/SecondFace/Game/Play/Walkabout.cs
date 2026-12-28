using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.People;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The walkabout (step 25, the `play-walkabout` build): on the raised <see cref="WorldStage"/>, a stand-in for the
    /// player set down at Shale's spawn, the game camera on them, touch to look round, tap to walk, pinch to zoom, the
    /// NavMesh following them over the open ground and through the town, and the P2 people standing about the town at
    /// its people's posts, idling. The world streams round the walker. <see cref="Pause"/> hands the camera to the
    /// measuring tour and back. A tap on one of the townsfolk opens the radial (P5.3c): talk walks the walker over, the
    /// person turns to them and their conversation from the content opens in the panel (P5.3d; on a fresh game state,
    /// <see cref="Game"/>, so what is said there stays in the walkabout); look has them meet each other's eyes and the
    /// person waves. The walker carries a kit (<see cref="Kit"/>) the pack shows; the townsfolk who keep a stall can be
    /// traded with (P5.3h): the walker goes over and their barter table opens with their face across it.
    /// </summary>
    public sealed class Walkabout : MonoBehaviour
    {
        public WorldStage Stage;
        public float LoadTimeout = 180f;

        public Walker Walker { get; private set; }
        public OrbitRig Rig { get; private set; }
        public WorldNav Nav { get; private set; }
        public TouchInput Input { get; private set; }
        /// <summary>The gamepad and the keys (P5.3l).</summary>
        public PadInput Pad { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>The walker stands on a built NavMesh and the camera follows them.</summary>
        public bool Ready => Walker != null && Nav != null && Nav.Ready && Walker.Agent.isOnNavMesh;
        /// <summary>The last setting down has put the walker down (none is under way).</summary>
        public bool Placed => _down == _placing;
        /// <summary>How many of the world's people stand in it now (those near the walker).</summary>
        public int Townsfolk => People != null ? People.Standing : 0;
        /// <summary>The world's people keeping their routines (P6.2; null until the walker is first set down).</summary>
        public PeopleService People { get; private set; }
        /// <summary>The party in the world: the companions following the player, and those waiting where they were left
        /// (null until the walker is first set down).</summary>
        public PartyFollowers Party { get; private set; }
        /// <summary>The people about watching the walker (P6.3: the light on them, who has noticed them).</summary>
        public Watchers Watch { get; private set; }
        /// <summary>The standing places' things that can be used: containers, talking props, fires, seats (P6.1).</summary>
        public int Things => _equipped.Values.Sum();
        /// <summary>The places whose things are equipped, and how many each has.</summary>
        private readonly System.Collections.Generic.Dictionary<GameObject, int> _equipped = new();
        /// <summary>A line for the HUD (a lock that held, a lock picked).</summary>
        public event System.Action<string> Said;
        /// <summary>The same for a line that takes some reading, with how long it stands (ms).</summary>
        public event System.Action<string, long> Told;
        /// <summary>What a place says as the player comes into it (null: the game ended, nothing of it is left to read).</summary>
        public event System.Action<string> Described;
        /// <summary>Somebody near says something in passing: whose head it is said over, and the words.</summary>
        public event System.Action<Transform, string> Spoke;
        internal void SpeakUp(Transform head, string line) => Spoke?.Invoke(head, line);
        /// <summary>The people about saying things as the player goes by.</summary>
        public Chatter Chatter { get; private set; }
        /// <summary>Who of the people about stands with whom.</summary>
        public Together Together { get; private set; }
        /// <summary>Those of a place who sit (V197).</summary>
        public Sitters Sitters { get; private set; }
        /// <summary>Those who stand at their posts, and which way (V206).</summary>
        public Posts Posts { get; private set; }
        /// <summary>The container open now (null when none).</summary>
        public LootScreen Loot { get; private set; }
        /// <summary>Things on the ground: the bundles in the world (P6.1).</summary>
        public GroundPiles Piles { get; private set; }
        /// <summary>Those who fell in the fights here, lying where they fell.</summary>
        public LyingDead Dead { get; private set; }
        /// <summary>The fallen searched: the button when a fight is over, and what they had cleared away in time.</summary>
        public FallenSearch Search { get; private set; }
        /// <summary>The game being played (<see cref="Begin"/>; a new game at Shale until one is begun): the conversations,
        /// the notebook, the pack and the saves run on it.</summary>
        public GameState Game { get; private set; } = States.NewGame(StartAt, 0, 0);
        /// <summary>A game has begun (the walker is set down once the world is in).</summary>
        public bool Begun { get; private set; }
        /// <summary>The walker was set down for the game begun last (a new game, or a load).</summary>
        public event System.Action SetDown;
        /// <summary>A lock was blown with a charge, here; or torn off by an arm that is stronger than it.</summary>
        public event System.Action<Vector3> Blown, Torn;
        /// <summary>The quests on <see cref="Game"/>: the conversations run with it as their host, so what is said can start
        /// and move the content's quests (the notebook and the HUD follow them).</summary>
        /// <summary>Where a new game begins (the opening: the home place above the Cistern's door), its spawn and quest.</summary>
        public const string StartPlace = "cistern9", StartSpawn = "home", StartQuest = "q_ch1_knock";
        /// <summary>Where the next new game begins (tests of the town set it to Shale).</summary>
        public static string StartAt = StartPlace;
        public QuestEngine Quests => _quests ??= new QuestEngine(Registry.Quests, Game, new Host(this));
        private QuestEngine _quests;

        /// <summary>The story moved on: a place's people are brought up to date (who leaves goes, who arrives comes). Not while a fight the
        /// content asked for is about to begin and somebody it has turned on the player would go: the choice that begins it often settles
        /// the quarrel in the same breath, and two of three hired men on a quay were gone before the first blow (V179). They go, if they
        /// are still to go, once it is over (<see cref="Provoke(Townsperson, PitTerms, bool)"/>, <see cref="Settle"/>).</summary>
        private void Moved()
        {
            if (People == null) return;
            if (_provoking > 0 && People.StandingPeople.Any(p => p.Placement?.If != null && Combat.Hostile(Game, p) && !Core.World.Logic.Test(p.Placement.If, Game))) return;
            People.Refresh();
        }

        /// <summary>Something was put together in the notebook: what is known now moves the quests on, and may bring somebody or send them off.</summary>
        public void Concluded() { Quests.Update(); Party?.Sync(); Moved(); }
        /// <summary>What the content asks of the world that the walkabout does not do itself (the map; later the fight,
        /// the surgeon's chair, the Dust table): the event's name and data.</summary>
        public event System.Action<string, Newtonsoft.Json.Linq.JToken> Asked;
        /// <summary>The camp open now (null when none).</summary>
        public CampScreen Camping { get; private set; }
        /// <summary>Who the conversation open now is with (null for a talking thing).</summary>
        private Interactable _speaking;
        /// <summary>The conversation open now (null when none).</summary>
        public DialoguePanel Conversation { get; private set; }
        /// <summary>Fights (P6.4) and the maps' area triggers (P7), made with the walker.</summary>
        public Combat Combat { get; private set; }
        public Triggers Triggers { get; private set; }
        /// <summary>The ways between the maps a place holds.</summary>
        public Exits Exits { get; private set; }
        /// <summary>A line for the HUD.</summary>
        public void Say(string line) => Said?.Invoke(line);
        /// <summary>The player lost a fight.</summary>
        public event System.Action Defeated;
        /// <summary>A conversation, a trade, a table (Dust, the surgeon's), a fight or a move to another place is under way, or asked for and
        /// about to be: the world's own events wait.</summary>
        public bool Busy => (Conversation != null && Conversation.IsOpen) || (Trade != null && Trade.IsOpen) || (Table != null && Table.IsOpen)
                            || (Combat != null && Combat.Active) || _responding > 0 || _coming > 0 || (Begun && !Placed) || Telling;
        private int _responding;
        /// <summary>What a word or a trigger asked for (a tree, a move, a table) and comes in the next frame. (Between the two nothing was open:
        /// a trigger that waited on the same word fired just then, closed the page that had this moment opened and began it again, with its
        /// first page counted as read; a way out underfoot could be taken by one who was to be somewhere else.)</summary>
        private int _coming;
        /// <summary>What was just said has asked for another conversation, which opens with the next frame.</summary>
        public bool Coming => _coming > 0;
        /// <summary>The closing pages' pictures (null until the first is asked for).</summary>
        public ClosingPages Closing { get; private set; }
        /// <summary>The story's closing pages are being read: the walk is laid by, and the clock and the game's own moment with it.</summary>
        public bool Telling => Closing != null && Closing.On;
        /// <summary>A table open with someone now: Dust, the surgeon's (null when none).</summary>
        public UIScreen Table { get; private set; }

        /// <summary>A map trigger fires: its line said, its effects applied, the quests and the people brought up to date.</summary>
        public void Fire(Core.Scene.TriggerDef def)
        {
            if (!string.IsNullOrEmpty(def.Text)) Described?.Invoke(def.Text);
            if (Stage != null && Stage.Clock != null) Game.Minutes = Stage.Clock.Minutes;
            var before = Game.Minutes;
            // (by the quests, as a conversation's are: a trigger or a way that begins, moves or ends one did nothing by the plain host)
            if (def.Effects != null) Logic.Apply(def.Effects, Game, Quests);
            if (Stage != null && Stage.Clock != null && Game.Minutes != before) Stage.Clock.Minutes += Game.Minutes - before;
            Quests.Update();
            if (Party != null) Party.Sync();
            Moved();
        }

        /// <summary>The last page has closed and the player is on their feet again: what was bought, sold, used, dropped, taken or fitted on
        /// it may be what a quest or somebody was waiting for (they stood still until the next word with anyone).</summary>
        public void PagesClosed()
        {
            if (Game == null || Quests == null || Quests.G != Game || Walker == null || !Placed || Telling || Combat != null && Combat.Active) return;
            Quests.Update();
            if (Party != null) Party.Sync();
            Moved();
        }

        /// <summary>The story moved on after a conversation or a fight: the quests, the places' people, a fight if anyone
        /// turned hostile.</summary>
        public void Settle()
        {
            Milestone?.Invoke();
            Quests.Update();
            if (Telling) return;   // (nobody stands about to be moved on)
            // the party first: one who joined goes on in the body they stood in before the place's people are brought anew
            if (Party != null) Party.Sync();
            Moved();
            if (Combat != null) Combat.Check(true);
        }
        /// <summary>The story moved on (a conversation closed, a fight is about to start): a moment to keep (the auto slot).</summary>
        public event System.Action Milestone;
        /// <summary>A fight is about to start: nothing of it has happened yet.</summary>
        public event System.Action FightStarting;

        /// <summary>The barter table open now (null when none).</summary>
        public BarterScreen Trade { get; private set; }

        /// <summary>What the walkabout's player carries until the opening gives them their own: the Cistern's issue worn,
        /// a pipe in hand, a zip gun and a few rounds, water, a bandage or two, jerky, salvage, a lamp and some Tolls.</summary>
        private void Kit()
        {
            var inv = Game.Pc.Inventory;
            if (inv.Items.Count > 0 || inv.Equipped.Count > 0 || Registry.Items.Count == 0) return;
            // a Knock household's kit, as the web game's new game gives it: thin, scarcity starts at home
            foreach (var (id, n) in new[] { ("r_scrap", 1), ("w_shiv", 1), ("c_bandage", 1), ("c_jerky", 2), ("c_water", 1) })
                if (Items.Has(id)) Inv.AddItem(inv, Inv.MakeItem(id, n));
            inv.Tolls = 20;
            Inv.Equip(inv, inv.Items.FindIndex(i => i.Def == "r_scrap"));
            Inv.Equip(inv, inv.Items.FindIndex(i => i.Def == "w_shiv"));
            Inv.SyncGear(Game.Pc.Sheet, inv);
        }

        /// <summary>Plays a game (a new one, <paramref name="fresh"/>: it gets the starting kit; or one loaded): the walker
        /// is set down where it stood (its
        /// <see cref="GameState.Spot"/>) or at the town's spawn, in the player's own body as the character was made, once
        /// the world round them is in. Called while walking (a load), the walker goes there at once.</summary>
        public void Begin(GameState state, bool fresh = false)
        {
            Game = state ?? States.NewGame(StartAt, 0, 0);
            Camp.Fireside(Game, false);   // (saved in the middle of a talk by the fire: it is over)
            _quests = null;
            _arriving = null;
            _resuming = !fresh && state != null && state.Spot == null ? state.MapId : null;   // (kept in the middle of a move: on to its map)
            Drop();
            // (the saved moment's truce, if it held one, from now: Drop has set every other timer back to its start)
            if (Combat != null && Game.TruceSecondsLeft > 0) Combat.Truce(Game.TruceSecondsLeft, Game.PlaytimeSec);
            Game.TruceSecondsLeft = 0;
            Begun = true;
            _clockOf = null;
            if (fresh || state == null)
            {
                Kit();   // a loaded game keeps what it carries, even nothing
                Debts.Start(Game);
                // the opening (owner's note D): hatch day at Knock, seven in the morning, the day's quest begun
                if (Game.LocationId == StartPlace && Game.Spot == null)
                {
                    Game.Minutes = Math.Floor(Game.Minutes / 1440) * 1440 + 7 * 60;
                    if (Registry.Quests.ContainsKey(StartQuest)) Quests.QuestStart(StartQuest);
                }
            }
            StartClock();
            Know("cistern9");
            Know("shale");
            // the papers on the boards, and what the player has taken on or come to, put back among the content (P12)
            Core.Quest.Jobs.Sync(Game);
            Core.Quest.Ruins.Register(Game);
            Debts.Register(Game, Strings.Get);
            _ruin = null;
            _owners.Clear();
            if (_raised) StartCoroutine(Place());
        }

        private GameState _clockOf;

        /// <summary>The world's clock takes the game's hour, and once a game runs from there, under its own weather. Called as the game
        /// begins and again as the walker is set down: whoever makes their character faster than the world is raised begins before
        /// there is a clock.</summary>
        private void StartClock()
        {
            if (Stage == null || Stage.Clock == null) return;
            Stage.Clock.Minutes = Game.Minutes;
            if (_clockOf == Game) return;
            _clockOf = Game;
            Stage.Clock.Paused = false;
            Stage.Clock.Seed = Core.World.Weather.SeedOf(Game.Pc?.Sheet?.Name, Game.Origin);
        }

        /// <summary>The game's own time while a photograph has turned the sky to another hour (null: the sky's is the game's).</summary>
        public double? HourOfGame;

        /// <summary>The game as it stands now, for a save: where the walker is and how the camera looks at them, the hour.</summary>
        public GameState Snapshot()
        {
            if (Telling) return Game;   // (kept as the pages began)
            // (not while a move or a load is setting the player down: the walker still stands where another moment left them)
            if (Placed && Party != null) Party.Keep();   // where the waiting stand
            if (Placed && Walker != null)
            {
                var p = WorldOrigin.ToWorld(Walker.Footing);   // (saved in the world's own terms: no format change)
                Game.Spot = new WorldSpot
                {
                    X = p.x, Y = p.y, Z = p.z, Yaw = Walker.transform.eulerAngles.y,
                    CamYaw = Rig != null ? Rig.Yaw : 0f, CamPitch = Rig != null ? Rig.Pitch : 50f, CamDistance = Rig != null ? Rig.Distance : 20f,
                };
            }
            if (Stage != null && Stage.Clock != null) Game.Minutes = HourOfGame ?? Stage.Clock.Minutes;
            Game.TruceSecondsLeft = Combat != null ? Combat.TruceSecondsLeft() : 0;   // (a truce the moment holds, 2026-11-28)
            return Game;
        }

        /// <summary>A page is open in the middle of something a save must not keep half done: a game of Dust with the stakes in the pot,
        /// somebody's things taken and the theft not yet reckoned (that is done as the page closes, and a game taken up again has no page
        /// open: the stake was lost and the theft was free).</summary>
        public bool HalfDone => (Table is DustScreen { IsOpen: true, Settled: false }) || (Loot is { IsOpen: true, Taken: > 0 });

        /// <summary>What <see cref="HalfDone"/> says, put right in a save's own copy of the game.</summary>
        public void PutRight(GameState saved)
        {
            if (Table is DustScreen { IsOpen: true, Settled: false } dust) dust.Undone(saved);
            if (Loot is { IsOpen: true, Taken: > 0 }) Loot.Closed(saved);
        }

        /// <summary>What the last game had queued is dropped as a game begins, loads or ends (2026-11-28): a talk to come, a fight to
        /// provoke, what a closing conversation asked for, a walk to someone or something; and the fight's session timers go back to
        /// their start (<see cref="Combat.Clear"/>). A load returns to the saved moment, not to the last timeline's. Each queued
        /// routine reads the era after its waits and leaves (its finally blocks run).</summary>
        public void Drop()
        {
            _era++;
            if (Closing != null) Closing.Stop();
            if (Combat != null) { Combat.Abandon(); Combat.Clear(); }
        }
        private int _era;

        /// <summary>Leaves the game (back to the title): the walker goes; the world and the town stay.</summary>
        public void End()
        {
            Begun = false;
            Described?.Invoke(null);
            Drop();
            WorldOrigin.Keeper.Leader = null;
            _arriving = null;
            _placing++;   // a setting down under way is dropped
            if (Walker != null) Destroy(Walker.gameObject);
            Walker = null;
            if (Party != null) Party.Clear();
            if (Input != null) Input.Walker = null;
            if (Pad != null) Pad.Walker = null;
            if (Rig != null) Rig.Leader = null;
            if (Piles != null) Piles.Clear();
            if (Dead != null) Dead.Clear();
        }

        private bool _raised;
        private int _placing;
        /// <summary>The last setting down that has put the walker down (behind <see cref="_placing"/> while one is under way).</summary>
        private int _down;

        private IEnumerator Start()
        {
            if (Stage == null) yield break;
            if (!Stage.Raised) yield return Stage.Raise();
            if (!Stage.Raised) yield break;
            var assets = Stage.Assets;
            if (assets.Walker == null || assets.Locomotion == null) { Debug.LogWarning("Walkabout: no walker in the world assets (Second Face/Build world assets)"); yield break; }
            _raised = true;
            if (Begun) yield return Place();
        }

        /// <summary>Sets the walker down for the game begun (replacing one already walking), the camera, the touches and
        /// the town's people round them.</summary>
        private IEnumerator Place()
        {
            var ticket = ++_placing;
            var assets = Stage.Assets;
            var spot = Game.Spot;
            if (_arriving == null && !string.IsNullOrEmpty(_resuming)) _arriving = Goto.Resolve(_resuming, null, PlaceOf);
            _resuming = null;
            // the world rebased about where the walker will stand, the saved spot or the place's centre (in the world's own terms),
            // before anything of the walk is placed: a journey's rebase comes under its card (docs/MOTION_ROOT_CAUSE.md §19)
            {
                var placeId = string.IsNullOrEmpty(Game.LocationId) || !Stage.World.Layout.Places.ContainsKey(Game.LocationId) ? "shale" : Game.LocationId;
                var target = spot != null ? new Vector3(spot.X, spot.Y, spot.Z) : Stage.World.PlaceCentreWorld(placeId);
                // (no leader while placing: the old walker, a chunk off after this rebase, made the keeper rebase straight back, and the
                // Unity points kept across the waits below set the new walker down that far off, MRC §19.3; the new walker leads once it stands)
                WorldOrigin.Keeper.Leader = null;
                // (nor is the walked ground made anew round the old one: two or three builds nobody walked on, while the place ahead was still coming in, V160)
                if (Nav != null) Nav.Target = null;
                WorldOrigin.Rebase(WorldOrigin.ShiftFor(WorldOrigin.ToUnity(target)));
            }
            // a journey broken off on the road: whoever is there stands about that point of it (P12)
            if (Road == null) { Road = gameObject.AddComponent<RoadStops>(); Road.Walkabout = this; }
            Road.Raise(Game);
            Vector3 at;
            float yaw;
            PlaceMarker door = null;
            if (spot != null) { at = WorldOrigin.ToUnity(new Vector3(spot.X, spot.Y, spot.Z)); yaw = spot.Yaw; }
            else
            {
                var place = string.IsNullOrEmpty(Game.LocationId) || !Stage.World.Layout.Places.ContainsKey(Game.LocationId) ? "shale" : Game.LocationId;
                var centre = Stage.World.PlaceCentre(place);
                // (a place not built yet stands as a bare pad: it is never shown, so it is not waited for)
                yield return Stage.WaitAround(centre, Built(place) ? place : null, LoadTimeout);
                if (ticket != _placing) yield break;
                // a move the content asked for lands on its map's spawn (a lift's top, a cell); else the place's own
                var arrival = Arrival(place);
                var marker = arrival ?? Stage.Marker(place, "spawn", StartSpawn) ?? Stage.Marker(place, "spawn");
                at = marker != null ? marker.transform.position : centre;
                yaw = marker != null ? marker.transform.eulerAngles.y : 0f; door = marker;
                // arriving, the walker and the view face where the place's life is, not the map's drawn facing (an arrival
                // looked out at bare ground beside the road, play-ch1 T43); a named spawn keeps its own facing
                var heart = arrival != null ? null : Stage.Heart(place, marker != null ? marker.Map : null);
                if (heart.HasValue)
                {
                    var to = heart.Value - at; to.y = 0f;
                    if (to.sqrMagnitude > 16f) yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
            }
            yield return Stage.WaitAround(at, People == null ? (Game.LocationId ?? "shale") : null, LoadTimeout);
            if (ticket != _placing || Stage.Camera == null) yield break;   // left meanwhile, or the camera went with the scene
            StartClock();
            Road.Ground();
            if (Road.Stop != null) at.y = Stage.Ground(at, at.y);
            if (Walker != null) Destroy(Walker.gameObject);
            var pcLook = PlayerBody.Look(Game.Pc);
            var body = PlayerBody.Base(pcLook, assets.PlayerF, assets.PlayerM, assets.Rocketbox);
            var pcMale = body == null || (pcLook?.Rb != null ? RbPeople.Of(pcLook.Rb)?.Male ?? pcLook.Body == "m" : pcLook?.Body == "m");
            Walker = Walker.Create(body != null ? body : assets.Walker, assets.Locomotion, at, yaw, pcMale);
            WorldOrigin.Keeper.Ensure();
            WorldOrigin.Keeper.Leader = Walker.transform;   // (the box is kept about the walker)
            _down = ticket;
            if (body != null) { PlayerBody.Apply(Walker.gameObject, Game.Pc); AgedFace.Put(Walker.gameObject, pcLook, 0, TheirAge.Close); }   // (their scar and tattoo)
            if (Nav == null) Nav = gameObject.AddComponent<WorldNav>();
            Nav.Streamer = Stage.Streamer;
            Nav.Target = Walker.transform;
            if (Rig == null) Rig = OrbitRig.Create(Stage.Camera, Walker.transform);
            Rig.Follow(Walker.transform);
            if (spot != null) Rig.View(spot.CamYaw, spot.CamPitch, spot.CamDistance);
            else Rig.View(door != null ? door.Open(yaw + 20f) : yaw + 20f, Rig.Pitch, Rig.Distance);   // (past a wall that stands before it)
            if (Input == null)
            {
                Input = gameObject.AddComponent<TouchInput>();
                Input.Rig = Rig; Input.Camera = Stage.Camera;
                Input.Tapped += OnTapped;
                Input.GroundHeld += at => { if (Wayfinder.Mark(this, at)) Said?.Invoke(Strings.Get("hud.marked")); };
                Input.TooDeep += () => Said?.Invoke(Strings.Get("hud.too_deep"));
            }
            Input.Walker = Walker;
            if (Combat == null)
            {
                Combat = gameObject.AddComponent<Combat>();
                Combat.Walkabout = this;
                Combat.Ended += outcome => { if (outcome == "defeat") Defeated?.Invoke(); else Settle(); };
                Combat.Starting += () => { FightStarting?.Invoke(); Milestone?.Invoke(); };
            }
            if (Chatter == null) { Chatter = gameObject.AddComponent<Chatter>(); Chatter.Walkabout = this; }
            if (!TryGetComponent<TheirAge>(out _)) gameObject.AddComponent<TheirAge>().Walkabout = this;
            if (Together == null) { Together = gameObject.AddComponent<Together>(); Together.Walkabout = this; }
            if (Sitters == null) { Sitters = gameObject.AddComponent<Sitters>(); Sitters.Walkabout = this; Combat.Starting += Sitters.AllUp; }
            if (Posts == null) { Posts = gameObject.AddComponent<Posts>(); Posts.Walkabout = this; }
            if (Triggers == null) { Triggers = gameObject.AddComponent<Triggers>(); Triggers.Walkabout = this; }
            if (Exits == null) { Exits = gameObject.AddComponent<Exits>(); Exits.Walkabout = this; }
            if (Pad == null)
            {
                Pad = gameObject.AddComponent<PadInput>();
                Pad.Rig = Rig; Pad.Camera = Stage.Camera;
            }
            Pad.Walker = Walker;
            Populate(assets);
            // the party beside the walker, wherever they were set down (a new game, a load, a journey by the map)
            if (Party == null) { Party = gameObject.AddComponent<PartyFollowers>(); Party.Walkabout = this; }
            Party.SetDown();
            if (Piles == null)
            {
                Piles = gameObject.AddComponent<GroundPiles>();
                Piles.Material = assets.Sack;
                Piles.Chosen += (thing, verb) => StartCoroutine(Use(thing, verb, null, null));
            }
            if (Dead == null)
            {
                Dead = gameObject.AddComponent<LyingDead>(); Dead.Walkabout = this;
                Dead.Chosen += (thing, verb) => StartCoroutine(Use(thing, verb, null, null));
                Dead.Changed += () => { if (Piles != null) Piles.Sync(Game); };
                Piles.WithABody = f => !f.Laid && Dead.Lies(f.Who);
            }
            Dead.Clear();
            if (Search == null) { Search = gameObject.AddComponent<FallenSearch>(); Search.Walkabout = this; }
            Search.Withdraw();
            Fallen.Tidy(Game);
            Piles.Clear();
            Piles.Sync(Game);
            // a move's map is visited (as the web game's map entry had it): a room not stamped as a place of its own, or
            // under one, is not marked by walking in (Visit)
            if (_arriving != null && Discoveries.Visit(Game, Quests, _arriving.Map.Id)) Quests.Update();
            _arriving = null;
            if (Company.Owed(Game)) StartCoroutine(WhoWaits());   // (a game saved with the question still to be asked)
            SetDown?.Invoke();
            if (spot != null) StartCoroutine(Footed(ticket));
            // a game closed on one of the closing pages goes on with the next
            if (Registry.Dialogues.TryGetValue(Epilogue.Tree, out var pages) && Epilogue.Interrupted(Game, pages))
                StartCoroutine(TreeAfter(Epilogue.Tree, () => OpenTree(Epilogue.Tree, "")));
        }

        /// <summary>A saved spot that nobody can stand on any more (a newer build of the game put a wall there, or a file was tampered
        /// with) does not leave the player stuck: they go to the nearest ground on the same level, or to the place's own
        /// spawn.</summary>
        private IEnumerator Footed(int ticket)
        {
            while (ticket == _placing && Walker != null && (Nav == null || !Nav.Ready || !Nav.Settled)) yield return null;
            for (var i = 0; i < 20; i++) yield return null;   // (the walker finds the mesh within its own reach by itself)
            if (ticket != _placing || Walker == null || Ready || Combat != null && Combat.Active) yield break;
            var at = Walker.transform.position;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 10f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(hit.position.y - at.y) < 1.5f && Walker.Agent.Warp(hit.position))
            {
                Debug.LogWarning($"Walkabout: nobody can stand where the game was saved; set down {Vector3.Distance(at, hit.position):0.0} m off");
                yield break;
            }
            Debug.LogWarning("Walkabout: nobody can stand where the game was saved, nor near it; set down at the place's own spawn");
            Game.Spot = null;
            Moving?.Invoke(Core.World.Here.Name(Game.LocationId));
            StartCoroutine(Place());
        }

        /// <summary>A place is built (it has a prefab to show; the rest stand as bare pads until their kits are made).</summary>
        public bool Built(string place)
        {
            var set = Stage?.Streamer?.PlaceSpawner?.Places;
            return set == null || set.AddressOf(place) != null;
        }

        /// <summary>The spawn a move is landing on, in the place shown (null when no move is under way or the place does not
        /// stand: the place's own spawn is used).</summary>
        private PlaceMarker Arrival(string place)
        {
            if (_arriving == null) return null;
            var go = Stage?.Streamer?.PlaceSpawner?.Instance(place);
            if (go == null) return null;
            PlaceMarker first = null;
            foreach (var m in go.GetComponentsInChildren<PlaceMarker>())
            {
                if (m.Kind != "spawn" || m.Map != _arriving.Map.Id) continue;
                if (_arriving.Spawn != null && m.Id == _arriving.Spawn.Id) return m;
                first ??= m;
            }
            if (first == null) Debug.LogWarning($"Walkabout: {_arriving.Map.Id} is not stamped into {place}; set down at the place's spawn");
            return first;
        }

        /// <summary>The move under way (the content's goto): the map and spawn it lands on.</summary>
        private GotoTarget _arriving;
        private string _resuming;
        /// <summary>Where the last move the content asked for went (tests read it).</summary>
        public GotoTarget LastMove { get; private set; }
        /// <summary>A move to another map has begun: the name of the map (the card over the world says it).</summary>
        public event System.Action<string> Moving;

        /// <summary>The world place that holds a map (its own place, or a place by that id), as the world's layout has it.</summary>
        public string PlaceOf(string map)
        {
            var layout = Stage?.World?.Layout;
            if (layout == null || string.IsNullOrEmpty(map)) return null;
            if (PlaceCells.For(map) is { } cell) return cell.Place;   // (an interior, a storey, what lies under the ground)
            foreach (var p in layout.Places.Values) if (p.Map == map) return p.Id;
            return layout.Places.ContainsKey(map) ? map : null;
        }

        /// <summary>Moves the player to a map's spawn (the content's <c>goto</c>: a lift, a district's transit, a cell; port
        /// of the web game's loadLocation): the minutes it takes pass, the walker is set down at the spawn in the world
        /// place that holds the map (Core <see cref="Goto"/>: its own, the one it lies under or beside, or its town while
        /// it is not stamped yet), the camera and the touches with them, and the party comes along (set down beside them).
        /// False when the map is unknown or no place holds it.</summary>
        public bool Move(GotoOrder order)
        {
            if (order == null || Stage == null || Stage.World == null || !Stage.World.Ready) return false;
            var target = Goto.Resolve(order.Location, order.Spawn, PlaceOf);
            if (target == null) { Debug.LogWarning($"Walkabout: no place holds {order.Location} (goto)"); return false; }
            if (!target.SpawnFound && !string.IsNullOrEmpty(order.Spawn)) Debug.LogWarning($"Walkabout: {order.Location} has no spawn {order.Spawn}; its first instead");
            if (Party != null) Party.Keep();   // the companions left waiting stay where they stand
            ClockToGame();
            Game.Minutes += order.Minutes;
            if (Stage.Clock != null) { Stage.Clock.Minutes = Game.Minutes; if (Stage.Sky != null) Stage.Sky.Apply(); }
            // (the map is walked on, and known to have been, from now: what waits for either need not wait for the landing)
            if (Core.World.Here.Enter(Game, target.Place, target.Map.Id) | Discoveries.Visit(Game, Quests, target.Map.Id)) Quests.Update();
            Game.Spot = null;
            _arriving = target;
            LastMove = target;
            Moving?.Invoke(string.IsNullOrEmpty(target.Map.Name) ? target.Map.Id : target.Map.Name);
            if (_raised) StartCoroutine(Place());
            return true;
        }

        /// <summary>The world's people (P6.2) for the game begun: each standing place's placements whose condition holds,
        /// in bodies of the cast (<see cref="PeopleService"/>: near the walker they stand and keep their routines), and the
        /// standing places' things, each place's as it comes.</summary>
        private void Populate(WorldAssets assets)
        {
            var spawner = Stage.Streamer != null ? Stage.Streamer.PlaceSpawner : null;
            if (People == null)
            {
                People = gameObject.AddComponent<PeopleService>();
                Extras.Playing = () => this != null ? Game : null;
                People.Chosen += (person, verb) => StartCoroutine(Respond(person, verb));
                if (spawner != null)
                {
                    spawner.Shown += (id, place) => Equip(place, id);
                    spawner.Dropping += (id, place) => _equipped.Remove(place);   // its things go with it
                    spawner.Coming += id => { if (Game != null) Core.Quest.Ruins.Arrive(Game, id); };
                }
            }
            People.Clock = Stage.Clock;
            People.World = Stage.World;
            People.Spawner = spawner;
            People.Focus = Walker.transform;
            People.Locomotion = assets.Locomotion;
            People.Bodies = assets.Cast != null && assets.Cast.Length > 0
                ? assets.Cast.Where(c => c != null && c.Prefab != null).ToList()
                : (assets.Townsfolk ?? new GameObject[0]).Where(g => g != null)
                    .Select((g, i) => new WorldAssets.CastEntry { Id = g.name, Prefab = g, Male = i % 2 == 0, Age = 35f }).ToList();
            // everyone made from the two bases and their own measurements, dressed from the whole cast's wardrobe (P4.13)
            People.BaseF = assets.PlayerF;
            People.BaseM = assets.PlayerM;
            People.Rocketbox = assets.Rocketbox != null && assets.Rocketbox.People.Length > 0 ? assets.Rocketbox : null;
            if (spawner != null) foreach (var (id, _) in spawner.Standing()) Core.Quest.Ruins.Arrive(Game, id);
            People.Begin(Game);
            if (Combat != null) Combat.People = People;
            if (Triggers != null) Triggers.Spawner = spawner;
            if (spawner != null)
                foreach (var (id, place) in spawner.Standing()) Equip(place, id);
            if (Watch == null)
            {
                Watch = gameObject.AddComponent<Watchers>();
                Watch.Noticed += _ => { if (Walker != null && Walker.Sneaking) Said?.Invoke(Strings.Get("stealth.seen")); };
            }
            Watch.Walker = Walker;
            Watch.People = People;
            Watch.Sky = Stage.Sky;
            Watch.Game = Game;
            Watch.Indoors = Indoors;
            Watch.Hour = () => (Stage.Clock != null ? Stage.Clock.Minutes : Game.Minutes) / 60;
            Watch.Calm();
        }

        /// <summary>Into a sneak or out of it (P6.3; the HUD's sneak button, Ctrl, the pad's left stick pressed).</summary>
        public void ToggleSneak()
        {
            if (Walker != null) Walker.Sneak(!Walker.Sneaking, Stealth.SneakPace(Game?.Pc?.Sheet));
        }

        private readonly Dictionary<string, Interactable> _things = new();
        /// <summary>One of a map's things to look at or to open, by its key there (null: not standing in the world now).</summary>
        public Interactable Thing(string map, string key) => map != null && key != null && _things.TryGetValue(map + "/" + key, out var it) && it != null && it.isActiveAndEnabled ? it : null;

        /// <summary>The place's things (P6.1): its containers open (a lock first), its talking props say their piece, its
        /// fires are somewhere to camp.</summary>
        private void Equip(GameObject place, string placeId)
        {
            if (place == null || _equipped.ContainsKey(place)) return;
            var n = 0;
            foreach (var m in place.GetComponentsInChildren<PlaceMarker>())
            {
                if (m.Kind != "container" && m.Kind != "talk" && m.Kind != "fire" && m.Kind != "seat") continue;
                var map = Registry.Maps.TryGetValue(string.IsNullOrEmpty(m.Map) ? placeId : m.Map, out var d) ? d : null;
                string title;
                string verb;
                if (m.Kind == "fire") { title = Strings.Get("camp.fire"); verb = "camp"; }
                else if (m.Kind == "seat") { title = Strings.Get("seat.chair"); verb = "sit"; }
                else if (m.Kind == "talk")
                {
                    if (map?.Talk == null || !map.Talk.TryGetValue(m.Id, out var t)) continue;
                    title = t.Name; verb = "look";
                }
                else
                {
                    if (map?.Containers == null || !map.Containers.TryGetValue(m.Id, out var c)) continue;
                    title = c.Name; verb = "open";
                }
                var it = Interactable.Add(m.gameObject, m.Id, title, 0.5f, 1.2f, verb);
                it.Stands(PropOf(m));
                it.Chosen += (thing, v) => StartCoroutine(Use(thing, v, map?.Id ?? placeId, map));
                if (verb is "look" or "open") _things[(map?.Id ?? placeId) + "/" + m.Id] = it;
                n++;
            }
            // the map's own doors: while one is shut it is looked at, and says its piece
            foreach (var g in place.GetComponentsInChildren<PlaceGate>(true))
            {
                if (string.IsNullOrEmpty(g.Door) || g.Tap != null || !Registry.Maps.TryGetValue(g.Map, out var map) || map.Talk == null || !map.Talk.TryGetValue(g.Door, out var t)) continue;
                g.Tap = new GameObject("tap"); g.Tap.transform.SetParent(g.transform, false); g.Tap.transform.localPosition = g.Middle;
                var it = Interactable.Add(g.Tap, g.Door, t.Name, 0.6f, 2f, "look");
                it.Stands(g.transform);
                it.Chosen += (thing, v) => StartCoroutine(Use(thing, v, map.Id, map));
                _things[map.Id + "/" + g.Door] = it;
                n++;
            }
            _equipped[place] = n;
        }

        /// <summary>The model a thing's mark belongs to: the prop of its name in the same place, else the one standing on the mark.</summary>
        private static Transform PropOf(PlaceMarker m)
        {
            var part = m.transform.parent != null ? m.transform.parent.parent : null;
            var props = part != null ? part.Find("props") : null;
            if (props == null) return null;
            Transform best = null; var near = 0.4f;
            foreach (Transform p in props)
            {
                if (p.name == m.Id) return p;
                var d = p.position - m.transform.position; d.y = 0f;
                if (d.magnitude < near) { near = d.magnitude; best = p; }
            }
            return best;
        }

        /// <summary>How near a thing must be to be used (metres, on the ground).</summary>
        public const float Reach = 2.5f;

        /// <summary>Whether one who stood there would stand in a thing or in somebody who fell.</summary>
        private bool InTheWay(Vector3 spot, float body = 0.4f) => PlaceDressing.Underfoot(spot) || Dead != null && Dead.At(spot, body);

        /// <summary>A fight over and a page about to open, the player takes the few steps off whoever fell where they stand (V173); where no clear spot near can
        /// be walked to, they stay.</summary>
        public IEnumerator OffTheFallen()
        {
            if (Walker == null || Dead == null || !Dead.At(Walker.transform.position)) yield break;
            const int All = UnityEngine.AI.NavMesh.AllAreas;
            var era = _era; var from = Walker.transform.position; var way = new UnityEngine.AI.NavMeshPath(); Vector3? clear = null;
            foreach (var r in new[] { 0.6f, 0.9f, 1.3f, 1.8f })
                for (var k = 0; k < 12 && clear == null; k++)
                    if (UnityEngine.AI.NavMesh.SamplePosition(from + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * r, out var to, 0.2f, All) && !InTheWay(to.position, 0.6f)
                        && UnityEngine.AI.NavMesh.CalculatePath(from, to.position, All, way) && way.status == UnityEngine.AI.NavMeshPathStatus.PathComplete) clear = to.position;
            if (clear is not { } spot || !Walker.GoTo(spot)) yield break;
            _coming++;
            try { for (var t = Time.time; Time.time - t < 3f && era == _era && Walker != null && Walker.Goal != null;) yield return null; }
            finally { _coming--; }
        }

        /// <summary>The spot to stand on by somebody or something, or, where one would stand in a crate, a stool or one of the fallen there, the nearest beside it
        /// that is as near to them and can be walked to (V172).</summary>
        private Vector3 Beside(Vector3 about, Vector3 spot)
        {
            const int All = UnityEngine.AI.NavMesh.AllAreas;
            if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, Walker.SampleRadius, All) || !InTheWay(hit.position)) return spot;
            float Off(Vector3 p) { p -= about; p.y = 0f; return p.magnitude; }
            var off = Off(hit.position); var best = spot; var least = float.MaxValue; var way = new UnityEngine.AI.NavMeshPath();
            foreach (var r in new[] { 0.4f, 0.65f, 0.9f })
            {
                for (var k = 0; k < 12; k++)
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(hit.position + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * r, out var to, 0.2f, All)) continue;
                    var cost = Mathf.Abs(Off(to.position) - off) + 0.2f * Vector3.Distance(Walker.transform.position, to.position);
                    if (cost >= least || Off(to.position) > Reach - 0.3f || InTheWay(to.position)) continue;
                    if (!UnityEngine.AI.NavMesh.CalculatePath(Walker.transform.position, to.position, All, way) || way.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                    least = cost; best = to.position;
                }
                if (least < float.MaxValue) return best;
            }
            return spot;
        }

        /// <summary>A thing used: the walker goes over and faces it (out of reach, it says so), then a container opens (or its lock holds) and a
        /// talking prop's conversation begins.</summary>
        public IEnumerator Use(Interactable thing, string verb, string placeId, MapDef map)
        {
            // (a sequence in flight that keeps Unity points across frames: the floating origin waits for it, §19.1)
            var hold = WorldOrigin.Hold("a use (" + verb + ")", 30f);
            try { yield return UseBody(thing, verb, placeId, map); }
            finally { WorldOrigin.Release(hold); }
        }

        public IEnumerator UseBody(Interactable thing, string verb, string placeId, MapDef map)
        {
            if (Walker == null || thing == null || _called > 0) yield break;
            var era = _era; var mine = ++_errand;
            var at = thing.transform.position;
            var away = Walker.transform.position - at;
            away.y = 0f;
            // a chair is sat on from its front (-z at its yaw); anything else is used from the walker's side of it
            var front = thing.transform.rotation * Vector3.back;
            if (verb == "sit" && Sitters != null && Sitters.Taken(at)) { Said?.Invoke(Strings.Get("seat.taken")); yield break; }
            var spot = verb == "sit" ? at + front * 0.75f : at + (away.sqrMagnitude > 0.01f ? away.normalized : thing.transform.forward) * 1.0f;
            if (verb != "sit") spot = Beside(at, spot);
            var there = Walker.GoTo(spot); var bound = Bound();
            for (var t0 = Time.time; there && Walker != null && Walker.Goal != null && Time.time - t0 < 30f;)
            {
                yield return null;
                if (mine != _errand || CalledOff(bound)) yield break;
            }
            if (Walker == null || thing == null || era != _era || mine != _errand || CalledOff(bound) || Talking) yield break;
            var off = at - Walker.transform.position;
            off.y = 0f;
            if (off.magnitude > Reach) { Said?.Invoke(Strings.Get("loot.cannot_reach")); yield break; }
            // round to it as to a person (the feet step round with the body: turned in one frame, it left them crossed and behind it, seen under every
            // thing looked at on the story's pictures, V138), and to the thing as soon as it is nearly before them; a chair's sit turns them itself
            if (verb != "sit")
            {
                StartCoroutine(Round(at, era, mine));
                for (var t0 = Time.time; Walker != null && Away(at) > Nearly && Time.time - t0 < 1.5f && era == _era && mine == _errand && !CalledOff(bound);) yield return null;
                if (Walker == null || thing == null || era != _era || mine != _errand || CalledOff(bound) || Talking) yield break;
            }
            if (verb == "sit")
            {
                // the hips over the seat, a hand's breadth forward of its middle, facing out of the chair; on the floor the
                // walker stands on (a place's markers lie at its ground; a room's floor is higher)
                if (Sitters != null && Sitters.Taken(at)) { Said?.Invoke(Strings.Get("seat.taken")); yield break; }   // (somebody was quicker)
                var seat = at + front * 0.06f;
                seat.y = Sitters.OnFloor(Walker.transform.position).y;
                // (a chair's sit is a woman's capture, CMU 114: a man takes the stool's, CMU 13, until a man's is captured)
                SeatFit.OnChair(Walker.Animator);
                Walker.Sit(SecondFace.Game.People.Pace.Female(Walker.Animator) ? "sit" : "sit_stool", seat, thing.transform.eulerAngles.y + 180f);
                yield break;
            }
            if (verb == "take" || verb == "search")
            {
                // stoop to it, and open it as the hands reach the ground
                var stoop = Walker.PickUp();
                if (stoop > 0f) yield return new WaitForSeconds(stoop);
                if (thing != null && era == _era) OpenPile(thing);
                yield break;
            }
            if (verb == "open") OpenContainer(thing, placeId, map);
            else if (verb == "look") LookAt(thing, map);
            else if (verb == "camp") OpenCamp(true);
        }

        /// <summary>Makes camp where the walker is (P6.1): out of doors anywhere, indoors at a fire (or anywhere when
        /// <paramref name="force"/>: at a fire, a bed of one's own, the content's <c>camp</c> event). In a place its map
        /// says how much game there is, whether a caravan takes letters, and its snares are kept under it; out on the
        /// land the biome says, and the snares are kept where they were set. Null when it cannot be made here (said).</summary>
        public CampScreen OpenCamp(bool force = false)
        {
            var ui = UIService.Instance;
            if (ui == null || Walker == null) return null;
            if (Camping != null && Camping.IsOpen) return Camping;
            if (!force && Indoors() && !NearFire()) { Said?.Invoke(Strings.Get("camp.not_here")); return null; }
            var at = WorldOrigin.ToWorld(Walker.transform.position);   // (the world's own: the places, the biomes, the snares)
            var place = Here();
            var inPlace = place != null && (place.Contains(at.x, at.z) || !string.IsNullOrEmpty(Game.MapId));
            var mapId = inPlace ? Core.World.Here.Map(Game) : null;
            var map = mapId != null && Registry.Maps.TryGetValue(mapId, out var md) ? md : null;
            var world = Stage != null ? Stage.World : null;
            var biome = "";
            if (world != null && world.Ready)
            {
                var b = world.Control.Sample(at.x, at.z).Biome;
                if (b >= 0 && b < world.Layout.Biomes.Length) biome = world.Layout.Biomes[b];
            }
            var name = place == null ? Strings.Get("camp.open_land")
                : inPlace ? place.Name : Strings.Get("camp.near", place.Name);
            // the walker sits on the ground (facing the fire, if there is one) while the camp is made; the world stops,
            // so the body moves on unscaled time and gets up when camp is broken; a bed of one's own is not sat by
            var fire = NearestFire();
            var sits = fire != null || !Indoors();
            if (sits) SitDown(fire);
            Camping = ui.Open(new CampScreen(new CampModel
            {
                Game = Game,
                Where = name,
                Abundance = inPlace ? map?.Hunting ?? 0 : Camp.WildGame(biome),
                TrapsAt = inPlace ? mapId : Camp.WildSpot(at.x, at.z),
                Town = inPlace && !string.IsNullOrEmpty(map?.Settlement),
                Host = Quests,
                Now = () => Stage != null && Stage.Clock != null ? Stage.Clock.Minutes : Game.Minutes,
                Then = minutes =>
                {
                    if (Stage != null && Stage.Clock != null) Stage.Clock.Minutes = minutes;
                    if (Stage != null && Stage.Sky != null) Stage.Sky.Apply();   // the world is stopped: turn the sky now
                    Quests.Update();
                },
                Operate = () => OperateOnSelf(),
                Talk = id =>
                {
                    var who = FindObjectsByType<Interactable>(FindObjectsSortMode.None).FirstOrDefault(i => i.Id == id);
                    if (who != null) StartCoroutine(Fireside(who));
                },
                Done = () => { if (sits) GetUp(); },
            }));
            return Camping;
        }

        /// <summary>A talk by the camp's fire with one who travels along: what they say only there is said while it goes on
        /// (<see cref="Camp.Fireside"/>).</summary>
        public IEnumerator Fireside(Interactable who)
        {
            var game = Game;
            Camp.Fireside(game, true);
            try { yield return Respond(who, "talk"); }
            finally { Camp.Fireside(game, false); }
        }

        /// <summary>Sits on the ground where the walker is, facing a fire if there is one (the animator on unscaled time:
        /// camp stops the world).</summary>
        private void SitDown(PlaceMarker fire)
        {
            if (Walker == null) return;
            if (Walker.Animator != null) Walker.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            var yaw = Walker.transform.eulerAngles.y;
            if (fire != null)
            {
                var to = fire.transform.position - Walker.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) yaw = Quaternion.LookRotation(to, Vector3.up).eulerAngles.y;
            }
            SeatFit.OnGround(Walker.Animator);
            Walker.Sit("sit_ground", Walker.Footing, yaw);
        }

        private void GetUp()
        {
            if (Walker == null) return;
            Walker.Stand();
            if (Walker.Animator != null) Walker.Animator.updateMode = AnimatorUpdateMode.Normal;
        }

        /// <summary>The walker is inside a building (or under the ground).</summary>
        public bool Indoors()
        {
            foreach (var i in FindObjectsByType<PlaceInteriors>(FindObjectsSortMode.None))
                if (i.Inside != null) return true;
            return false;
        }

        /// <summary>A fire is within reach of the walker.</summary>
        public bool NearFire() => NearestFire() != null;

        /// <summary>The nearest fire within reach of the walker (null when none).</summary>
        public PlaceMarker NearestFire()
        {
            if (Walker == null) return null;
            var p = Walker.Footing;
            PlaceMarker best = null;
            var bestD = Reach;
            foreach (var m in FindObjectsByType<PlaceMarker>(FindObjectsSortMode.None))
            {
                if (m.Kind != "fire") continue;
                var to = m.transform.position - p;
                to.y = 0f;
                if (to.magnitude <= bestD) { bestD = to.magnitude; best = m; }
            }
            return best;
        }

        /// <summary>The cell a point of the world is in (an interior, a storey or what lies under the ground, standing clear of
        /// its place), or null.</summary>
        private PlaceCells.Cell Cell(Vector3 at)
        {
            foreach (var place in Stage.World.Layout.Places.Values)
            {
                if (place.Centre == null || !PlaceCells.Of(place.Id).Any()) continue;
                var c = Stage.World.PlaceCentreWorld(place.Id);
                var map = PlaceCells.CellAt(place.Id, at.x - c.x, at.y - c.y, at.z - c.z, id => Registry.Maps.TryGetValue(id, out var m) ? m : null);
                if (map != null) return PlaceCells.For(map);
            }
            return null;
        }

        /// <summary>The place the walker is nearest (null before they are set down, or with no world laid out).</summary>
        public PlaceInfo Here()
        {
            var layout = Stage != null && Stage.World != null ? Stage.World.Layout : null;
            if (layout == null || Walker == null) return null;
            var at = WorldOrigin.ToWorld(Walker.transform.position);
            if (Cell(at) is { } cell) return layout.Places[cell.Place];
            PlaceInfo best = null;
            var d2 = float.MaxValue;
            foreach (var p in layout.Places.Values)
            {
                var d = (new Vector2(p.Centre[0], p.Centre[1]) - new Vector2(at.x, at.z)).sqrMagnitude;
                if (d < d2) { d2 = d; best = p; }
            }
            return best;
        }

        /// <summary>The stop on the road the player is at (P12; null before the first setting down).</summary>
        public RoadStops Road { get; private set; }

        /// <summary>Whoever waits at a stop on the road has their say: the one whose stop it is comes and talks; where nobody
        /// does, the tree is read as the road's own.</summary>
        public void Meet(RoadStop stop)
        {
            foreach (var n in stop.Npcs)
                if ((n.Dialogue ?? stop.Dialogue) == stop.Dialogue && !IsDead(n.Id ?? n.Def)) { StartCoroutine(Comes(n.Id ?? n.Def)); return; }
            if (stop.Npcs.Count == 0 && !string.IsNullOrEmpty(stop.Dialogue)) OpenTree(stop.Dialogue, "");
        }

        private bool IsDead(string id) => Game.Npcs.TryGetValue(id, out var n) && n.Dead == true;

        /// <summary>The conversations' host beyond the quests: their events reach the walkabout.</summary>
        private sealed class Host : LogicHost
        {
            private readonly Walkabout _w;
            public Host(Walkabout w) { _w = w; }
            public override void Event(string name, Newtonsoft.Json.Linq.JToken data) => _w.OnEvent(name, data);
        }

        /// <summary>An event from the content (a choice's effect, a quest's, a trigger's; port of the web game's dialogue
        /// and logic hosts): camp (a bed of one's own); trade with whoever is being talked to; everyone healed; someone
        /// comes to talk; a move to another map (goto); a fight with whoever has turned (combat) or with the person talked
        /// to (fight; a pit bout with <c>{ pit: { win, lose } }</c>); another conversation (dialogue); a recorded memory
        /// (reverie: the picture turns cold while it plays); a title card (title); a photograph of the player (photo); a closing
        /// page's picture (slide). The rest go to <see cref="Asked"/>.
        /// What opens a screen or moves the player waits for the conversation to close first.</summary>
        private void OnEvent(string name, Newtonsoft.Json.Linq.JToken data)
        {
            // the person being talked to: only while their conversation is open (a quest's or a trigger's effect later has
            // nobody across from the player, as the web game's dialogue host had it)
            var who = Conversation != null && Conversation.IsOpen ? _speaking : null;
            switch (name)
            {
                case "camp": StartCoroutine(AfterTalk(() => OpenCamp(true))); break;
                case "barter":
                    if (who != null) StartCoroutine(AfterTalk(() => OpenTrade(who)));
                    break;
                case "heal": Camp.HealAll(Game); break;
                case "talk":
                    // someone comes to talk (a trigger: the stranger at the door, the riders in the square); never into a fight:
                    // a talk asked for while a fight is on or about to start waits for its end, then opens only if it still can
                    // (ruled 2026-11-28; Comes)
                    StartCoroutine(Comes(data?["npc"]?.ToString()));
                    break;
                case "goto":
                    var order = GotoOrder.From(data);
                    if (order != null) StartCoroutine(AfterTalk(() => Move(order)));
                    break;
                case "combat":
                    // a word, a quest or a trigger turned someone: the hostility is tested again and whoever turned fights
                    // (as the web game's: the conversation is not cut short; the fight starts as it closes)
                    if (Combat != null) Provoke(null, null, false);
                    break;
                case "fight":
                    // with the person being talked to: they turn on the player now, or square up for a pit bout
                    var person = who != null ? who.GetComponent<Townsperson>() : null;
                    if (person == null || Combat == null) { Debug.LogWarning("Walkabout: a fight asked for with nobody being talked to"); break; }
                    var pit = PitTerms.From(data);
                    if (pit == null) Combat.Turn(person);
                    Provoke(person, pit, true);
                    break;
                case "dialogue":
                    // (never into a fight: TreeAfter)
                    var tree = (string)data?["tree"];
                    if (!string.IsNullOrEmpty(tree)) StartCoroutine(TreeAfter(tree, () => OpenTree(tree, (string)data["name"] ?? "")));
                    break;
                case "reverie":
                    var memory = (string)data?["tree"];
                    if (!string.IsNullOrEmpty(memory)) StartCoroutine(TreeAfter(memory, () => OpenReverie(memory, (string)data["name"])));
                    break;
                case "title":
                    ShowTitle((string)data?["text"] ?? "");
                    break;
                case "surgery":
                    // the surgeon's table, with whoever is being talked to (a mender with a surgeon's stock)
                    if (who != null) StartCoroutine(AfterTalk(() => OpenSurgery(who)));
                    break;
                case "dust":
                    // a game of Dust with whoever is being talked to: a stake each, or a prize
                    var terms = DustTerms.From(data);
                    if (who != null) StartCoroutine(AfterTalk(() => OpenDust(who, terms)));
                    break;
                case Ranks.Event:
                    var news = Ranks.Line((string)data?["faction"], (string)data?["rank"], (string)data?["how"], Strings.Get);
                    if (news != null) { foreach (var part in Reading.Cut(news, NewsPart)) _news.Enqueue(part); if (!_telling) StartCoroutine(TellNews()); }
                    break;
                case Company.Full: StartCoroutine(WhoWaits()); break;
                case Containers.BlowEvent: StartCoroutine(AfterTalk(() => { ClockToGame(); _blow?.Invoke(); })); break;
                case "photo":
                {
                    var era = _era;
                    StartCoroutine(Photograph.Take(this, (string)data?["place"], (string)data?["spot"], () => era == _era && Begun));
                    break;
                }
                case "slide":
                    if (Closing == null) { Closing = gameObject.AddComponent<ClosingPages>(); Closing.Walkabout = this; }
                    Closing.Show(SlideOrder.From(data));
                    break;
                case "credits": EndPages(); break;
                // (both are refused, or lie under the page, while it is open: the yes that asks for them is still being said)
                case Journey.GoOnEvent:
                case "map": StartCoroutine(AfterTalk(() => Asked?.Invoke(name, data))); break;
                default: Asked?.Invoke(name, data); break;
            }
        }

        /// <summary>A place won or lost in a faction is told once whatever is being said or fought is over, one line after another,
        /// each for as long as it takes to read.</summary>
        private IEnumerator TellNews()
        {
            _telling = true;
            try
            {
                var game = Game;
                while (_news.Count > 0 && Game == game)
                {
                    yield return null;
                    if (!Placed || Paused || Busy || _provoking > 0 || (Combat != null && Combat.Active) || Conversation is { IsOpen: true } || UIService.Instance is { Top: not null }) continue;
                    // (what a rank gives is told a sentence or two at a time: whole, it was up to 270 letters over the world)
                    var line = _news.Dequeue();
                    var ms = (long)(Reading.Seconds(line) * 1000);
                    Told?.Invoke(line, ms);
                    yield return new WaitForSeconds(ms / 1000f);
                }
            }
            finally { _telling = false; _news.Clear(); }
        }
        private readonly System.Collections.Generic.Queue<string> _news = new();
        private const int NewsPart = 130;
        private bool _telling;

        /// <summary>More travel with the player than they can keep together: once whatever is being said or fought is over, they are
        /// asked who waits here, until there are no more than there should be.</summary>
        private IEnumerator WhoWaits()
        {
            if (_whoWaits) yield break;
            _whoWaits = true;
            try
            {
                var game = Game;
                while (true)
                {
                    yield return null;
                    if (Game != game || !Company.Owed(game)) yield break;
                    if (!Placed || Paused || Busy || _provoking > 0 || (Combat != null && Combat.Active) || Conversation is { IsOpen: true } || UIService.Instance is { Top: not null }) continue;
                    var limit = Company.Limit(game);
                    Company.Ask(game, limit == 1 ? Strings.Get("party.full_one") : Strings.Get("party.full", limit), n => Strings.Get("party.waits", n));
                    if (OpenTree(Company.Question, "") == null) yield break;
                }
            }
            finally { _whoWaits = false; }
        }
        private bool _whoWaits;
        /// <summary>The last page has been turned: the credits are asked for (the content's <c>credits</c>), over the last picture.</summary>
        public void EndPages()
        {
            if (Closing != null) Closing.Over();
            Asked?.Invoke("credits", null);
        }

        /// <summary>The fight the content asked for starts once the conversation has closed (<paramref name="close"/>: closed
        /// for it, as a word that comes to blows ends the talk; Combat <see cref="Combat.Provoke"/>); whoever was being
        /// talked to stays with the player meanwhile.</summary>
        private void Provoke(Townsperson target, PitTerms pit, bool close)
        {
            _provoking++;
            var era = _era;
            IEnumerator Run()
            {
                try
                {
                    yield return null;   // (the choice that asked runs to its end first)
                    if (era != _era) yield break;
                    if (close && Conversation != null && Conversation.IsOpen) Conversation.Close();
                    while (Conversation != null && Conversation.IsOpen) yield return null;
                    if (era != _era) yield break;
                    yield return Combat.Provoke(target, pit, () => era == _era);
                }
                finally
                {
                    _provoking--;
                    // (no fight came of it: who was kept for it goes now)
                    if (era == _era && _provoking == 0 && !(Combat != null && Combat.Active)) Moved();
                }
            }
            StartCoroutine(Run());
        }
        private int _provoking;

        /// <summary>A conversation with no face (a door, a camp's approach, a memory): the tree under a name. Null when the
        /// tree is unknown or has nothing to say now.</summary>
        public DialoguePanel OpenTree(string tree, string name)
        {
            // (never while a fight is on, ruled 2026-11-28: no fight action opens one; the world's ask waits, TreeAfter)
            if (Combat != null && Combat.Active) return null;
            var ui = UIService.Instance;
            if (ui == null || string.IsNullOrEmpty(tree)) return null;
            ClockToGame();
            if (tree.StartsWith("d_jobs_", StringComparison.Ordinal)) Core.Quest.Jobs.Sync(Game);   // (a board has today's papers)
            if (!Registry.Dialogues.TryGetValue(tree, out var def)) return null;
            var runner = new DialogueRunner(def, Game, Quests);
            if (runner.Ended) return null;
            _speaking = null;
            var comes = def.Nodes != null && runner.Node != null && def.Nodes.TryGetValue(runner.Node, out var opens) && opens.Comes;
            Townsperson near = null;
            var panel = new DialoguePanel(runner, id => SpeakerName(id, def, name), id => Telling ? null : FaceOf(id));
            if (!Telling)
            {
                // (whoever speaks first, when they stand near: a word a place or a quest brings is a conversation like any other)
                var id = runner.View()?.Speaker;
                var stands = string.IsNullOrEmpty(id) || Walker == null ? null : Standing(id);
                var by = stands != null ? stands.transform : string.IsNullOrEmpty(id) || Walker == null ? null : Party?.Of(id) is { } f ? f.transform : null;
                if (by != null && (by.position - Walker.transform.position).sqrMagnitude >= 12f * 12f) by = null;
                // (a page that begins by telling of somebody who stands near shows them too: of a line of dockers and three hired men the player was seen alone, 2026-12-28, V178)
                var told = by == null && id == "narrator" && Walker != null && def.Owner != "narrator" && Standing(def.Owner) is { } o && (o.transform.position - Walker.transform.position).sqrMagnitude < 12f * 12f ? o.transform : by;
                Closer(panel, told);
                // (and it is them the player speaks with, as with anyone tapped: who keeps out of a talk asks whose it is)
                if (by != null && stands != null && !Combat.Hostile(Game, stands) && stands.TryGetComponent<Interactable>(out var it)) { near = stands; _speaking = it; }
            }
            TimeFollows(panel);
            // (the way they were going ends here: tapped on past a gate, they walked on under the page)
            if (!Telling && Walker != null && Walker.Goal != null && !(Combat != null && Combat.Active)) Walker.GoTo(Walker.transform.position);
            Conversation = ui.Open(panel);
            if (near != null) StartCoroutine(Attends(near, panel, comes));
            if (Road != null) Road.Opened(tree);
            if (Telling) Closing.Page(panel);
            if (tree == OldPrint.Tree) StartCoroutine(OldPrint.Show(this, panel));
            return panel;
        }

        /// <summary>
        /// A word a place or a quest brings, from somebody who stands near: they stop what they are at, the two look at and turn to each other, and one
        /// who is said to come up (<see cref="NodeDef.Comes"/>) does, while the page is read. (The page opened and nobody moved: at a gate the talk
        /// went on across nine metres, the speaker going about her round, 2026-12-27.)
        /// </summary>
        private IEnumerator Attends(Townsperson p, DialoguePanel panel, bool comes)
        {
            const float word = 1.8f, most = 9f;
            var era = _era; var person = p.transform; var it = p.GetComponent<Interactable>();
            bool On() => era == _era && p != null && Walker != null && Conversation == panel && panel.IsOpen;
            float Off() { var d = person.position - Walker.transform.position; d.y = 0f; return d.magnitude; }
            p.Held = true;
            Gaze Eyes(Component of) => of != null ? of.GetComponentInChildren<Gaze>() : null;
            Transform HeadOf(Component of) { var a = of.GetComponentInChildren<Animator>(); return a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : of.transform; }
            Gaze theirs = Eyes(p), mine = Eyes(Walker); Transform their = HeadOf(p), my = HeadOf(Walker);
            if (theirs != null) theirs.Target = my;
            if (mine != null) mine.Target = their;
            if (comes && Off() > word + 0.6f && Sitters != null) { yield return Sitters.Rise(p); if (p != null) p.Held = true; }
            if (comes && p != null && Off() > word + 0.6f && p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh)
            {
                var away = person.position - Walker.transform.position; away.y = 0f;
                var to = Walker.transform.position + away.normalized * word; var way = new UnityEngine.AI.NavMeshPath();
                if (UnityEngine.AI.NavMesh.SamplePosition(to, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas) && p.Agent.CalculatePath(hit.position, way) && way.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                {
                    p.Agent.SetPath(way);
                    for (var t0 = Time.time; On() && Time.time - t0 < most && p.Agent.enabled && p.Agent.isOnNavMesh && p.Agent.hasPath && Off() > word + 0.3f;) yield return null;
                    if (p != null) p.Held = true;   // (there: the way stops)
                }
            }
            for (var t0 = Time.time; On() && Walker.Goal != null && Time.time - t0 < 1f;) yield return null;
            if (On())
            {
                StartCoroutine(Round(person.position, era, _errand));
                if (!Sitters.Sits(p)) yield return Face(person, Walker.transform.position);
            }
            while (On()) yield return null;
            // (what the talk asked for with them, a table or a fight, opens as it closes)
            for (var i = 0; i < 2; i++) yield return null;
            while (era == _era && p != null && it != null && With(it)) yield return null;
            if (theirs != null && theirs.Target == my) theirs.Target = null;
            if (mine != null && mine.Target == their) mine.Target = null;
            // (unless they are spoken with again by now, by a tap or by the next word)
            if (p != null && !(Talking && _speaking == it) && _answering != it) p.Held = false;
        }

        /// <summary>The face a page shows beside what is said: whoever says it, when they stand here; of an ordinary person's words, which are
        /// written for whoever has them, the one spoken with (<paramref name="with"/>). Null for the narrator and for who is not here.</summary>
        private Texture FaceOf(string id, GameObject with = null)
        {
            if (with == null)
                with = string.IsNullOrEmpty(id) || id == "narrator" ? null
                    : id == "pc" ? Walker != null ? Walker.gameObject : null
                    : Standing(id) is { } p ? p.gameObject
                    : Party?.Of(id) is { } f ? f.gameObject : null;
            // (still being dressed: as they were last seen)
            return with == null ? null : with.GetComponentInChildren<Animator>() != null ? FacePictures.Of(with) : FacePictures.Last(with);
        }

        /// <summary>One of the content's people as they stand in the world, the nearest when they stand twice. (A quarter of the places somebody has
        /// go by an id of their own, for a second post or a later hour: asked for by who they are, nobody was found, and their page showed the letter
        /// of their name; the first hour played, 2026-12-26.)</summary>
        private Townsperson Standing(string id) =>
            People?.StandingPeople.Where(p => p.Id == id || p.Def?.Id == id)
                .OrderBy(p => Walker != null ? (p.transform.position - Walker.transform.position).sqrMagnitude : 0f).FirstOrDefault();

        /// <summary>A speaker's name in a conversation with no face: nobody's for the narrator, the player's own, a person's
        /// from the content, the tree's name for its owner.</summary>
        private string SpeakerName(string id, DialogueDef def, string title)
        {
            if (string.IsNullOrEmpty(id) || id == "narrator") return "";
            if (id == "pc") return string.IsNullOrEmpty(Game.Pc.Sheet.Name) ? Strings.Get("dialogue.you") : Game.Pc.Sheet.Name;
            if (Registry.Npcs.TryGetValue(id, out var n) && !string.IsNullOrEmpty(n.Name)) return n.Name;
            return id == def.Owner || string.IsNullOrEmpty(def.Owner) ? title : id;
        }

        /// <summary>The cold picture while a recorded memory plays (null until the first).</summary>
        public SecondFace.Game.World.Reverie Reverie { get; private set; }
        /// <summary>A recorded memory is playing (the picture is cold).</summary>
        public bool InReverie => Reverie != null && Reverie.On;

        /// <summary>A recorded memory (the content's <c>reverie</c>): the picture turns cold, washed and grainy (a
        /// post-processing volume over the look), the memory's tree plays under its name, and the picture comes back when
        /// it ends. Null when the tree has nothing to say.</summary>
        public DialoguePanel OpenReverie(string tree, string name)
        {
            if (Reverie == null) Reverie = SecondFace.Game.World.Reverie.Create(transform);
            Reverie.Begin();
            var panel = OpenTree(tree, string.IsNullOrEmpty(name) ? Strings.Get("reverie.title") : name);
            if (panel == null) { Reverie.End(); return null; }
            panel.Reverie = true;
            panel.Ended += () => { if (Reverie != null) Reverie.End(); };
            return panel;
        }

        /// <summary>The title card up now (a chapter's, an act's; null when none).</summary>
        public TitleCard Title { get; private set; }
        private readonly System.Collections.Generic.Queue<string> _titles = new();
        private bool _titling;

        /// <summary>A title card over the world (the content's <c>title</c>: a chapter begins, an act ends): its first line
        /// small over the rest, for a few seconds, then it fades. Each waits for the conversation that raised it to close
        /// and for the card before it to go, so each stands alone.</summary>
        public void ShowTitle(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _titles.Enqueue(text);
            if (!_titling) StartCoroutine(Titles());
        }

        /// <summary>How long a title card stays, seconds (real time: a camp or a menu does not hold it).</summary>
        public const float TitleSeconds = 5f;

        private bool Talking => Conversation != null && Conversation.IsOpen;
        /// <summary>Who the player is speaking with now (null: nobody, or a page nobody stands behind).</summary>
        public Transform SpokenTo => Talking && _speaking != null ? _speaking.transform : null;
        /// <summary>Whether the walker has to do with somebody just now: on the way to them, speaking with them, or at a trade or a table with them.</summary>
        public bool DealsWith(Component who) => who != null && (_answering != null && _answering.gameObject == who.gameObject || _speaking != null && Talking && _speaking.gameObject == who.gameObject || _with != null && _with.gameObject == who.gameObject && With(_with));

        private IEnumerator Titles()
        {
            _titling = true;
            try
            {
                while (_titles.Count > 0)
                {
                    yield return null;
                    while (Talking) yield return null;
                    var ui = UIService.Instance;
                    var text = _titles.Dequeue();
                    if (ui == null) continue;
                    for (var again = true; again;)
                    {
                        again = false;
                        var card = Title = ui.Open(TitleCard.Chapter(text));
                        var t0 = Time.unscaledTime;
                        while (card.IsOpen && !Talking && Time.unscaledTime - t0 < TitleSeconds - TitleCard.FadeSeconds) yield return null;
                        // (someone spoken to while it stands: the card goes at once, not half behind the page, and comes again after
                        // the talk if there was no time to read it)
                        if (Talking) again = card.IsOpen && Time.unscaledTime - t0 < TitleSeconds * 0.5f;
                        else
                        {
                            card.FadeOut();
                            t0 = Time.unscaledTime;
                            while (card.IsOpen && !Talking && Time.unscaledTime - t0 < TitleCard.FadeSeconds) yield return null;
                        }
                        // (only the card goes: a conversation opened over it meanwhile stays)
                        if (card.IsOpen) ui.Dismiss(card);
                        if (Title == card) Title = null;
                        while (again && Talking) yield return null;
                    }
                }
            }
            finally { _titling = false; }
        }

        /// <summary>Someone comes to talk: once they stand (the trigger that brings them may have just placed them, and the
        /// people service stands a few a frame), their conversation opens; a few seconds at most, counted while the player is
        /// free: nobody new is stood in a place where somebody is being talked to or fights, and a page takes as long as it is read
        /// (counted through it, whoever was to come just as another talk began never came at all).
        /// <para>Never into a fight (ruled 2026-11-28): a talk asked for while a fight is on, or with one about to start (a word
        /// that comes to blows can ask for the fight and the talk together), waits until the fight is wholly over, then opens
        /// only if it still can: the person still stands, alive, and has not turned on the player. Otherwise it is dropped, the
        /// fight having overtaken it (said in the log). Before, such a talk opened nine frames into the fight and its
        /// conversation's camera held the screen to the fight's end, the fighters off it.</para></summary>
        private IEnumerator Comes(string id)
        {
            if (string.IsNullOrEmpty(id)) yield break;
            var era = _era;
            Interactable it = null; var free = 0f; var fought = false;
            do
            {
                while (it == null)
                {
                    var person = People?.StandingPeople.FirstOrDefault(p => p.Def != null && (p.Def.Id == id || p.Id == id));
                    it = person != null ? person.GetComponent<Interactable>() : null;
                    if (it != null) break;
                    if (free >= 8f) { Debug.LogWarning($"Walkabout: {id} was to come and talk, and is not standing"); yield break; }
                    yield return null;
                    if (era != _era) yield break;
                    // (a frame that took long is no more than a tenth of a second of theirs: they are stood a few a frame)
                    if (!Busy) free += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                }
                while ((Conversation != null && Conversation.IsOpen) || _called > 0 || _provoking > 0 || (Combat != null && Combat.Active))
                {
                    fought |= _provoking > 0 || (Combat != null && Combat.Active);
                    yield return null;
                    if (era != _era) yield break;
                }
            }
            while (it == null && !fought);   // (the place's people were brought anew as the talk before closed: looked for again)
            if (fought)
            {
                // (looked up again by id: who stands may have changed over the fight)
                var now = People?.StandingPeople.FirstOrDefault(p => p.Def != null && (p.Def.Id == id || p.Id == id));
                if (now == null || !StillTalks(now)) { Debug.Log($"Walkabout: {id}'s talk dropped: the fight overtook it (they no longer stand, are dead or have turned)"); yield break; }
                it = now.GetComponent<Interactable>();
                if (it == null) yield break;
            }
            yield return Respond(it, "talk", true);
        }

        /// <summary>Whether a talk that waited out a fight can still open: the person, standing, is alive and has not turned on
        /// the player (<see cref="Comes"/>).</summary>
        private bool StillTalks(Townsperson p)
        {
            if (p == null || !p.isActiveAndEnabled) return false;
            if (p.Def != null && Game.Npcs.TryGetValue(p.Def.Id, out var n) && n.Dead == true) return false;
            return !Combat.Hostile(Game, p);
        }

        /// <summary>A tree the world asks for (the content's dialogue and reverie events) opens as the conversation that asked
        /// closes, as <see cref="AfterTalk"/>; never into a fight (ruled 2026-11-28): asked for while a fight is on or about to
        /// start, it waits until the fight is wholly over (and any conversation then open has closed) and opens only if it still
        /// has something to say, its conditions read then; otherwise it is dropped (said in the log).</summary>
        private IEnumerator TreeAfter(string tree, System.Func<DialoguePanel> open)
        {
            var era = _era;
            _coming++;
            try { yield return null; } finally { _coming--; }
            if (era != _era) yield break;
            if (Conversation != null && Conversation.IsOpen) Conversation.Close();
            var fought = false;
            while (_provoking > 0 || (Combat != null && Combat.Active)) { fought = true; yield return null; if (era != _era) yield break; }
            if (fought) while (Conversation != null && Conversation.IsOpen) { yield return null; if (era != _era) yield break; }
            // (not while a move is still setting the player down: what is told at the far end of a move asked for with it is told there. The
            // page stood open before a grey nothing until the place was up, V121)
            if (!Placed)
            {
                _coming++;
                try { while (!Placed) { yield return null; if (era != _era) yield break; } } finally { _coming--; }
            }
            if (fought) { yield return OffTheFallen(); if (era != _era) yield break; }
            if (open() == null && fought) Debug.Log($"Walkabout: the tree {tree} dropped: the fight overtook it (it has nothing to say now)");
        }

        /// <summary>Closes the conversation (after the choice that asked has run) and then does something.</summary>
        private IEnumerator AfterTalk(System.Action then)
        {
            var era = _era;
            _coming++;
            try { yield return null; } finally { _coming--; }
            if (era != _era) yield break;
            if (Conversation != null && Conversation.IsOpen) Conversation.Close();
            then();
        }

        /// <summary>Opens a container on the loot screen (a lock is tried first: two minutes a try, the result said);
        /// null when it held or there is no such container.</summary>
        public LootScreen OpenContainer(Interactable thing, string placeId, MapDef map)
        {
            var ui = UIService.Instance;
            if (ui == null || thing == null || map?.Containers == null || !map.Containers.TryGetValue(thing.Id, out var def)) return null;
            var rng = new Rng(Game.RngState != 0 ? Game.RngState : 1u);
            var o = Containers.Open(Game, placeId, thing.Id, def, rng);
            Game.RngState = rng.State;
            if (o.Check != null) Spent();
            if (!o.Open)
            {
                var check = o.Check.GetValueOrDefault();
                Said?.Invoke(Strings.Get(o.Skill == "science" ? "loot.locked_science" : "loot.locked", check.Value, check.Dc));
                if (Containers.CanTear(Game, def)) AskToTear(thing, placeId, map, def);
                else if (Containers.ChargeFor(Game) is { } charge) AskToBlow(thing, placeId, map, def, charge);
                return null;
            }
            if (o.Picked) Said?.Invoke(Strings.Get("loot.picked", o.Xp));
            if (o.Parts.Count > 0) Said?.Invoke(Strings.Get("loot.parts", string.Join(", ", o.Parts.Select(n => Core.Inventory.Items.Def(n.Item).Name))));
            return ShowLoot(thing, map, o);
        }

        /// <summary>A lock that held, before someone who carries what opens any: whether to use a charge on it (Shaped Charge).</summary>
        private void AskToBlow(Interactable thing, string placeId, MapDef map, ContainerDef def, string charge)
        {
            _blow = () => Forced(thing, map, rng => Containers.Blow(Game, placeId, thing.Id, def, rng), "loot.blown", Blown);
            Journey.Ask(Strings.Get("loot.blow", Core.Inventory.Items.Def(charge).Name), Strings.Get("loot.blow_yes"), Strings.Get("loot.blow_no"), Containers.BlowEvent);
            OpenTree(Journey.Question, "");
        }

        /// <summary>The same before someone whose arm is stronger than the lock: what it would add to their Drift, and whether to.</summary>
        private void AskToTear(Interactable thing, string placeId, MapDef map, ContainerDef def)
        {
            _blow = () => Forced(thing, map, rng => Containers.Tear(Game, placeId, thing.Id, def, rng), "loot.torn", Torn);
            var drift = Core.Stats.Bionics.Of(Core.Stats.Bionics.Break).Drift;
            Journey.Ask(Strings.Get("loot.tear", drift, Mathf.RoundToInt((float)(Game.Pc.Sheet.Drift ?? 0))), Strings.Get("loot.tear_yes", drift), Strings.Get("loot.blow_no"), Containers.BlowEvent);
            OpenTree(Journey.Question, "");
        }

        private void Forced(Interactable thing, MapDef map, System.Func<Rng, Opened> open, string said, System.Action<Vector3> heard)
        {
            var rng = new Rng(Game.RngState != 0 ? Game.RngState : 1u);
            var o = thing != null ? open(rng) : null;
            Game.RngState = rng.State;
            if (o == null) return;
            Spent();
            heard?.Invoke(thing.transform.position);
            Said?.Invoke(Strings.Get(said, o.Xp));
            ShowLoot(thing, map, o);
        }

        /// <summary>What a yes to the last lock's question does.</summary>
        private System.Action _blow;

        /// <summary>What is in an open container, on the loot screen.</summary>
        private LootScreen ShowLoot(Interactable thing, MapDef map, Opened o)
        {
            var ui = UIService.Instance;
            // someone else's (P6.3): whose it is, who is watching as it opens; what is taken from it is a theft, seen or not
            var model = new LootModel { Name = o.Name, Container = o.Inv, Pc = Game.Pc, Done = Took(Game) };
            var owner = Owners.Now(Game, map, thing.Id, OwnersOf(map));
            if (owner != null)
            {
                model.Owner = NameOf(owner);
                var seeing = Watch != null ? Watch.Seeing() : new System.Collections.Generic.List<Townsperson>();
                // (quick fingers: only somebody close by sees it for what it is)
                if (Walker != null) seeing.RemoveAll(p => !Theft.Sees(Game.Pc.Sheet, Vector3.Distance(p.transform.position, Walker.transform.position)));
                var witnesses = seeing.Select(p => p.Def != null ? p.Def.Id : p.Id).ToList();
                if (seeing.Count > 0) model.Seen = Onlookers(seeing);
                model.StolenIn = (g, worth) => Theft.Taken(g, map.Id, map.Name, owner, witnesses, worth);
                model.Stolen = worth =>
                {
                    model.StolenIn(Game, worth);
                    if (seeing.Count > 0) Said?.Invoke(Strings.Get("loot.seen_taking", NameOf(seeing[0])));
                };
            }
            Loot = ui.Open(new LootScreen(model));
            return Loot;
        }

        /// <summary>What was taken may be what a quest was waiting for: the quests and the people brought up to date as the screen closes
        /// (they stood still till the next word with somebody). Not when it closed because the game it was open in was left.</summary>
        private System.Action Took(GameState g) => () =>
        {
            if (Game != g) return;
            Quests.Update();
            if (Party != null) Party.Sync();
            Moved();
        };

        private readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, string>> _owners = new();

        /// <summary>Whose each of a map's containers is (Core <see cref="Owners"/>; worked out once a map).</summary>
        private System.Collections.Generic.Dictionary<string, string> OwnersOf(MapDef map)
        {
            if (map == null) return null;
            if (!_owners.TryGetValue(map.Id, out var o)) _owners[map.Id] = o = Owners.Of(map, PlacePlan.Build(map));
            return o;
        }

        /// <summary>The names of those looking on, the first three and how many more there are.</summary>
        private static string Onlookers(System.Collections.Generic.List<Townsperson> seeing)
        {
            var names = string.Join(", ", seeing.Take(3).Select(p => NameOf(p)));
            return seeing.Count > 3 ? Strings.Get("loot.and_more", names, seeing.Count - 3) : names;
        }

        /// <summary>The name of somebody who stands there (a passer-by has theirs only on them, not in the content).</summary>
        private static string NameOf(Townsperson p) => !string.IsNullOrEmpty(p.Def?.Name) ? p.Def.Name : NameOf(p.Def != null ? p.Def.Id : p.Id);

        /// <summary>A person's name as the content has it (their id when it has none).</summary>
        private static string NameOf(string npc)
        {
            if (npc != null && Registry.Npcs.TryGetValue(npc, out var d) && !string.IsNullOrEmpty(d.Name)) return d.Name;
            return npc;
        }

        /// <summary>A pile on the ground on the loot screen (its bundle goes when it is emptied); null when there is none.</summary>
        public LootScreen OpenPile(Interactable thing)
        {
            var ui = UIService.Instance;
            if (thing != null && Fallen.Of(Game, thing.Id) is { } had) return OpenFallen(new[] { had });
            if (ui == null || thing == null || !Game.Containers.TryGetValue(thing.Id, out var inv) || inv == null) return null;
            Loot = ui.Open(new LootScreen(new LootModel
            {
                Name = Strings.Get("ground.title"), Container = inv, Pc = Game.Pc,
                Done = () => { if (Piles != null) Piles.Sync(Game); Took(Game)(); },
            }));
            return Loot;
        }

        /// <summary>What the fallen had, all of <paramref name="them"/> on one page (Core <see cref="Fallen"/>); null when they have nothing left.</summary>
        public LootScreen OpenFallen(IReadOnlyList<FallenState> them)
        {
            var ui = UIService.Instance;
            var full = them?.Where(f => f != null && Game.Containers.TryGetValue(f.Key, out var i) && i != null && (i.Items.Count > 0 || i.Tolls > 0)).ToList();
            if (ui == null || full == null || full.Count == 0) return null;
            var g = Game;
            Loot = ui.Open(new LootScreen(new LootModel
            {
                Name = full.Count == 1 ? FallenSearch.Title(full[0]) : Strings.Get("fallen.all"), Pc = g.Pc,
                Container = g.Containers[full[0].Key], Also = full.Skip(1).Select(f => g.Containers[f.Key]).ToList(),
                Note = full.Any(f => !f.Laid) ? Strings.Get("fallen.clothes") : null,
                Done = () =>
                {
                    if (Game != g) return;
                    Fallen.Tidy(g, _ => true);
                    if (Dead != null) Dead.Marks();
                    if (Piles != null) Piles.Sync(g);
                    Took(g)();
                },
            }));
            return Loot;
        }

        /// <summary>Drops some of a carried stack where the walker stands (into a pile near by, or a new one, its bundle
        /// laid down); null when nothing was dropped.</summary>
        public Pile Drop(int index, int count)
        {
            if (Walker == null) return null;
            var at = Walker.transform.position + Walker.transform.forward * 0.45f;   // at the feet, a little ahead
            at.y = Walker.transform.position.y;
            at = WorldOrigin.ToWorld(at);   // (a pile lies where the world says: saved in its own terms)
            var pile = Ground.Drop(Game, Game.Pc.Inventory, index, count, at.x, at.y, at.z);
            if (pile != null && Piles != null) Piles.Sync(Game);
            return pile;
        }

        /// <summary>The game's minutes as the world's clock has them (before a conversation reckons with the time).</summary>
        private void ClockToGame()
        {
            if (Telling) return;   // (the clock has the pictures' hours)
            if (Stage != null && Stage.Clock != null) Game.Minutes = Stage.Clock.Minutes;
        }

        /// <summary>A conversation's time effects (a watch until ten, a sleep to dawn) move the world's clock, after each line
        /// and when it ends: the choice that moves the time often ends the conversation ("I'll take the lamp", "Sleep until
        /// morning"), and followed only line by line its jump was lost (the watch began at seven in the morning, the cot slept
        /// no night away; KnockPlaythroughTests, 2026-11-16).</summary>
        private void TimeFollows(DialoguePanel panel)
        {
            var minutes = Game.Minutes;
            var era = _era;   // (a conversation closed for a load asks for nothing in the game loaded)
            void Follow()
            {
                Quests.Update();   // a choice's effects may move a quest on
                if (Stage != null && Stage.Clock != null && Game.Minutes != minutes) { Stage.Clock.Minutes += Game.Minutes - minutes; minutes = Game.Minutes; }
            }
            panel.Presented += _ => Follow();
            panel.Ended += () => { if (era != _era) return; Follow(); Settle(); };
        }

        /// <summary>A talking prop's conversation (a sign, the pumps, a bed): false when it has none to give.</summary>
        public bool LookAt(Interactable thing, MapDef map)
        {
            if (Combat != null && Combat.Active) return false;   // (never while a fight is on, as OpenConversation)
            var ui = UIService.Instance;
            if (ui == null || thing == null || map?.Talk == null || !map.Talk.TryGetValue(thing.Id, out var talk)
                || !Registry.Dialogues.TryGetValue(talk.Dialogue, out var def)) return false;
            ClockToGame();
            var runner = new DialogueRunner(def, Game, Quests);
            if (runner.Ended) return false;
            _speaking = null;
            // whose words the page is at: a person the line is given to, and of the talk's own lines their owner's while they stand by (a porter at his desk, a surgeon at the
            // table one tapped: their words stood under the thing's name with no face, 2026-12-28, V178). Null: the thing's own, or the narrator's.
            bool By(string id) => Standing(id) is { } p && (p.transform.position - thing.transform.position).sqrMagnitude < 12f * 12f;
            string Whose()
            {
                if (runner.Node == null || !def.Nodes.TryGetValue(runner.Node, out var line)) return null;
                if (line.Speaker != null) return Registry.Npcs.ContainsKey(line.Speaker) ? line.Speaker : null;
                return !string.IsNullOrEmpty(def.Owner) && Registry.Npcs.ContainsKey(def.Owner) && By(def.Owner) ? def.Owner : null;
            }
            bool Seen() => Whose() is { } who && (By(who) || Party?.Of(who) != null);
            // (whoever else the page names, a companion who speaks up or who made a check, goes by their own name)
            string Named(string id)
            {
                var who = Whose();
                if (who != null && (id == who || id == def.Owner)) return SpeakerName(who, def, talk.Name);
                return id == "pc" || !string.IsNullOrEmpty(id) && id != def.Owner && Registry.Npcs.ContainsKey(id) ? SpeakerName(id, def, talk.Name) : talk.Name;
            }
            var panel = new DialoguePanel(runner, Named, _ => Seen() ? FaceOf(Whose()) : null) { Thing = true, Someone = Seen };
            // (somebody near answers: it is them the player speaks with, the two are seen and turn to each other, as in any talk. A porter spoke from ten metres
            // off while the view kept to a rusted lift, 2026-12-28, V178)
            var says = Whose() is { } first && By(first) && Standing(first) is { } near && !Combat.Hostile(Game, near) ? near : null;
            if (says != null && says.TryGetComponent<Interactable>(out var them)) _speaking = them;
            Closer(panel, says != null ? says.transform : thing.transform);
            TimeFollows(panel);
            Conversation = ui.Open(panel);
            if (says != null) StartCoroutine(Attends(says, panel, false));
            return true;
        }

        /// <summary>The town is known, and the places its roads lead to (the walkabout's map starts with them).</summary>
        private void Know(string town)
        {
            var known = Game.World.KnownLocations;
            if (!known.Contains(town)) known.Add(town);
            foreach (var r in Registry.WorldMap.Routes)
            {
                var other = r.A == town ? r.B : r.B == town ? r.A : null;
                if (other == null || known.Contains(other)) continue;
                if (Registry.WorldMap.Locations.TryGetValue(other, out var l) && l.Hidden == true) continue;
                known.Add(other);
            }
        }

        /// <summary>The radial over the nearest person or thing within reach, those ahead first (the pad's act button).</summary>
        public bool ActNearest(float reach = 4f)
        {
            if (Walker == null || Stage == null || Stage.Camera == null) return false;
            Interactable best = null;
            var bestScore = float.MaxValue;
            var p = Walker.transform.position;
            var fwd = Walker.transform.forward;
            foreach (var it in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            {
                var to = it.transform.position - p;
                to.y = 0f;
                var d = to.magnitude;
                if (d > reach) continue;
                var score = d * (d < 0.01f || Vector3.Dot(fwd, to / d) > 0.3f ? 1f : 2f);
                // (the party is always within reach: one of them is acted on only when no one else is near)
                if (Party != null && Party.Holds(it)) score *= 3f;
                if (score < bestScore) { bestScore = score; best = it; }
            }
            if (best == null) return false;
            var screen = Stage.Camera.WorldToScreenPoint(best.transform.position + Vector3.up * 1.2f);
            OnTapped(best, new Vector2(screen.x, screen.y));
            return true;
        }

        /// <summary>The radial over a tapped person (or thing).</summary>
        private void OnTapped(Interactable it, Vector2 screen)
        {
            if (Combat != null && Combat.Tapped(it, screen)) return;
            var ui = UIService.Instance;
            Registry.Dialogues.Ahead(TreeOf(it));   // (what they may say is read while the hand chooses and the walker comes over)
            if (ui == null) { it.Choose(it.Verbs.FirstOrDefault()); return; }
            ui.Open(new RadialMenu(ui.ToPanel(screen), it.Title, Verbs(it), v => { if (v == "attack") Combat.Begin(); else it.Choose(v); }));
        }

        /// <summary>What the radial offers over someone (or something): an enemy who has not noticed the player's sneak is looked at or
        /// fallen upon, not talked to.</summary>
        public List<RadialVerb> Verbs(Interactable it)
        {
            var verbs = it.Verbs.Select(v => new RadialVerb(v, !it.Closed.Contains(v)));
            if (Combat == null || !Combat.Unaware(it.GetComponent<Townsperson>())) return verbs.ToList();
            return verbs.Where(v => v.Id is not ("talk" or "trade")).Prepend(new RadialVerb("attack")).ToList();
        }

        /// <summary>The townsfolk answer a verb: talk brings the walker over and the person turns and talks; look has
        /// them meet each other's eyes and the person waves. One errand at a time: the last the player gave, and a tap on the ground or the
        /// stick calls it off; but somebody who <paramref name="comes"/> to the player (the story's, a road's) is met whatever else was in
        /// hand. (Two people asked in turn each opened their page, one over the other, 2026-12-23.)</summary>
        public IEnumerator Respond(Interactable who, string verb, bool comes = false)
        {
            if (!comes && _called > 0) yield break;
            var mine = ++_errand;
            _answering = who;
            // their routine waits while they deal with the walker
            var townsperson = who != null ? who.GetComponent<Townsperson>() : null;
            var era = _era;
            if (townsperson != null)
            {
                townsperson.Held = true;
                if (townsperson.Agent != null && townsperson.Agent.enabled && townsperson.Agent.isOnNavMesh) townsperson.Agent.ResetPath();
            }
            _responding++; if (comes) _called++;
            try { yield return Responding(who, verb, mine, comes); }
            finally { _responding--; if (comes) _called--; if (_answering == who) _answering = null; if (mine == _betweenFor) Between(null); }
            if (townsperson != null) townsperson.Held = false;
            if (era == _era) Settle();
        }

        /// <summary>Whom the player last asked, or who last came to them, until that errand is over.</summary>
        private Interactable _answering;

        /// <summary>The ground between the walker and who they talk with is theirs: the place's people go round it, not through (V62).
        /// Narrow enough to touch neither; nothing is cut out of the walkable ground. And who is spoken with holds their ground: two of the
        /// same rank share the way round one another, and one who stands gives none, so a passer-by went 8 cm past their middle
        /// (2026-12-26). (null: it is anyone's again; <paramref name="errand"/>: whose, which gives it back.)</summary>
        private void Between(Transform other, int errand = 0)
        {
            if (_between != null) { Destroy(_between); _between = null; }
            if (_stands != null) _stands.avoidancePriority = _stoodAt;
            _stands = null; _betweenFor = errand;
            if (other == null || Walker == null) return;
            if (other.TryGetComponent(out _stands)) { _stoodAt = _stands.avoidancePriority; _stands.avoidancePriority = Mathf.Min(_stoodAt, StandsFirm); }
            var way = other.position - Walker.transform.position; way.y = 0f;
            if (way.magnitude < 1.1f || way.magnitude > 2.6f) return;
            _between = new GameObject("between them");
            _between.transform.SetParent(other.parent, false);
            _between.transform.position = Walker.transform.position + way * 0.5f;
            var o = _between.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            o.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; o.radius = way.magnitude * 0.5f - 0.35f; o.height = 1.8f; o.center = new Vector3(0f, 0.9f, 0f);
            o.carving = false;
        }
        private GameObject _between;
        private int _betweenFor, _stoodAt;
        private UnityEngine.AI.NavMeshAgent _stands;
        /// <summary>The rank in the way (0 the first, the player's 50, the town's 60) of somebody in the middle of a talk.</summary>
        private const int StandsFirm = 20;

        private IEnumerator Responding(Interactable who, string verb, int mine, bool comes) => RespondingBody(who, verb, mine, comes);

        /// <summary>The player's errand in hand (each has its number), and how many people are on their way to a word of the story's.</summary>
        private int _errand, _called;

        /// <summary>Where the walker is bound, in the world's own terms (the origin moves under a goal on a long way).</summary>
        private Vector3? Bound() => Walker != null && Walker.Goal is { } g ? WorldOrigin.ToWorld(g) : null;

        /// <summary>The walker has been sent somewhere else than where the errand sent them (<paramref name="bound"/>), or is led by the stick:
        /// it is called off.</summary>
        private bool CalledOff(Vector3? bound)
        {
            if (Walker == null || !(Walker.Steering || Bound() is { } now && !(bound is { } was && (now - was).sqrMagnitude < 0.04f))) return false;
            _errand++;
            return true;
        }

        /// <summary>The player walks up to a person, to a word's distance. The ground is made ready round the walker as they go, and an
        /// errand is dropped when it changes under them (on an open road it does as they are set down): then it is asked again, where they
        /// stand (to 2026-12-22 the talk opened from where they were, once fifteen metres off). Ends where the way does.</summary>
        private IEnumerator Up(Transform person, int era, int mine, bool comes)
        {
            const float stand = 1.3f, near = 2.2f, most = 25f;
            float Off() { var d = Walker.transform.position - person.position; d.y = 0f; return d.magnitude; }
            var t0 = Time.time;
            for (var idle = 0; idle < 6 && Time.time - t0 < most;)
            {
                var from = Off();
                var away = Walker.transform.position - person.position; away.y = 0f;
                var spot = person.position + (away.sqrMagnitude > 0.01f ? away.normalized : person.forward) * stand;
                var goal = Walker.GoTo(Beside(person.position, spot)) ? Walker.Goal : null; var bound = Bound();
                while (Walker != null && person != null && era == _era && Walker.Goal != null && Time.time - t0 < most)
                {
                    yield return null;
                    if (!comes && (mine != _errand || CalledOff(bound))) yield break;
                }
                if (Walker == null || person == null || era != _era || !comes && (mine != _errand || CalledOff(bound))) yield break;
                // there, or as near as the way goes
                if (Off() <= near) yield break;
                if (goal is { } g) { g -= Walker.transform.position; g.y = 0f; if (g.magnitude < 0.6f) yield break; }
                // (a little nearer is on the way: only a stand on one spot counts against it)
                idle = from - Off() > 0.3f ? 0 : idle + 1;
                for (var t = Time.time; Time.time - t < 0.4f;)
                {
                    yield return null;
                    if (!comes && (mine != _errand || CalledOff(bound))) yield break;
                }
                if (Walker == null || person == null || era != _era) yield break;
            }
            Debug.Log($"Walkabout: a word from {Off():0.0} m off: no way up to {person.name} (on the walkable ground {Walker.Agent.isOnNavMesh}, path {Walker.Agent.pathStatus})");
        }

        private IEnumerator RespondingBody(Interactable who, string verb, int mine, bool comes)
        {
            if (Walker == null || who == null) yield break;
            var era = _era;
            var asked = Time.frameCount;
            var person = who.transform;
            var anim = who.GetComponentInChildren<Animator>();
            var gaze = anim != null ? anim.GetComponent<Gaze>() : null;
            var ambient = anim != null ? anim.GetComponent<Ambient>() : null;
            var walkerAnim = Walker.GetComponentInChildren<Animator>();
            var walkerGaze = walkerAnim != null ? walkerAnim.GetComponent<Gaze>() : null;
            var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : person;
            var walkerHead = walkerAnim != null && walkerAnim.isHuman ? walkerAnim.GetBoneTransform(HumanBodyBones.Head) : Walker.transform;
            if (verb == "talk" || verb == "trade")
            {
                // (the approach and the turn keep Unity points across frames: the floating origin waits for them, §19.1; what follows
                // waits on states and transforms, so a fight begun from the word re-centres at once, MRC §19.4)
                var hold = WorldOrigin.Hold("a word's approach (" + verb + ")", 30f);
                try
                {
                    yield return Up(person, era, mine, comes);
                    if (Walker == null || person == null || era != _era || !comes && mine != _errand) yield break;
                    // each round to the other, both at once (to 2026-12-27 only the other turned: whoever was come upon from close by was spoken to over
                    // the player's shoulder, their back to them, on half the talks of the story's pictures, V139)
                    StartCoroutine(Round(person.position, era, _errand));
                    if (!Sitters.Sits(person)) yield return Face(person, Walker.transform.position);
                    for (var t0 = Time.time; Walker != null && person != null && Away(person.position) > Nearly && Time.time - t0 < 1f && era == _era && Walker.Goal == null && !Walker.Steering;) yield return null;
                    if (Walker == null || person == null || era != _era) yield break;
                }
                finally { WorldOrigin.Release(hold); }
                // (the place has opened another word meanwhile: the player's own errand gives way, somebody's of the story waits)
                while (Talking && Conversation.Tree != TreeOf(who) && person != null && era == _era) { if (!comes) yield break; yield return null; }
                if (!comes && mine != _errand) yield break;
            }
            if (person == null || era != _era) yield break;
            if (verb == "talk" || verb == "trade") Between(person, mine);
            if (gaze != null) gaze.Target = walkerHead;
            if (walkerGaze != null) walkerGaze.Target = head;
            if (ambient != null) ambient.Gesture(verb == "talk" ? "talk" : "wave");   // not ?. on a component
            // (the place brought their talk itself as the player came up to them, and it is on or over: that was the talk asked for, never
            // the same page a second time over the first: the outriders, 2026-12-22)
            var had = verb == "talk" && _opened.At > asked && _opened.Tree == TreeOf(who);
            if (verb == "talk" && (had || OpenConversation(who)))
            {
                while (Conversation != null && Conversation.IsOpen) yield return null;
                // what the conversation asked for with them (a trade, a table, a fight) opens as it closes: they stay with
                // the player until it is done
                for (var i = 0; i < 2; i++) yield return null;
                while (With(who) && era == _era) yield return null;
            }
            else if (verb == "trade" && OpenTrade(who))
                while (Trade != null && Trade.IsOpen) yield return null;
            else
            {
                // (no conversation with them, or none now: they still answer, or it is said that they do not)
                var answered = verb == "talk" && Chatter != null && Chatter.Answer(who.GetComponent<Townsperson>());
                if (verb == "talk" && !answered) Said?.Invoke(Strings.Get("people.no_words", string.IsNullOrEmpty(who.Title) ? Strings.Get("people.someone") : who.Title));
                yield return new WaitForSeconds(answered ? 4f : verb == "talk" ? 1.5f : 6f);
            }
            if (gaze != null && gaze.Target == walkerHead) gaze.Target = null;
            if (walkerGaze != null && walkerGaze.Target == head) walkerGaze.Target = null;
        }

        /// <summary>Something is on with this person: a trade or a table with them, or a fight.</summary>
        private bool With(Interactable who) =>
            (_with == who && ((Trade != null && Trade.IsOpen) || (Table != null && Table.IsOpen))) || _provoking > 0 || (Combat != null && Combat.Active);
        /// <summary>Who the trade or the table open now is with.</summary>
        private Interactable _with;

        /// <summary>Near enough to facing a thing to begin on it, the last of the turn going on meanwhile (degrees).</summary>
        public const float Nearly = 30f;

        /// <summary>How far round from the walker's own way a point lies (degrees).</summary>
        private float Away(Vector3 at)
        {
            var to = at - Walker.transform.position; to.y = 0f;
            return to.sqrMagnitude > 0.01f ? Vector3.Angle(Walker.transform.forward, to) : 0f;
        }

        /// <summary>The walker turns to a thing or a person at the pace of <see cref="Face"/>, for as long as nothing else moves them: a walk, a seat, another errand.</summary>
        private IEnumerator Round(Vector3 at, int era, int mine)
        {
            // (a sequence in flight that keeps Unity points across frames: the floating origin waits for it, §19.1)
            var hold = WorldOrigin.Hold("a turn to a thing", 30f);
            try
            {
                var turn = FaceBody(Walker.transform, at);
                while (Walker != null && era == _era && mine == _errand && Walker.Goal == null && !Walker.Steering && !Walker.Seated && turn.MoveNext()) yield return null;
            }
            finally { WorldOrigin.Release(hold); }
        }

        /// <summary>Turns a person to face a point (the conversation turn), over a time that grows with the turn (half a
        /// second for a glance round, 1.3 s for about-face) so their feet step round (FootPlant). The motion and posture gate
        /// plays this (docs/PEOPLE_MOTION.md §2.3).</summary>
        public static IEnumerator Face(Transform person, Vector3 point, float seconds = -1f)
        {
            // (a sequence in flight that keeps Unity points across frames: the floating origin waits for it, §19.1)
            var hold = WorldOrigin.Hold("a turn to face", 30f);
            try { yield return FaceBody(person, point, seconds); }
            finally { WorldOrigin.Release(hold); }
        }

                public static IEnumerator FaceBody(Transform person, Vector3 point, float seconds = -1f)
        {
            var to = point - person.position;
            to.y = 0;
            if (to.sqrMagnitude <= 0.01f) yield break;
            var from = person.rotation;
            var goal = Quaternion.LookRotation(to.normalized, Vector3.up);
            // (a person turns about a second for 180°: at 1.3 s the gate's conversation turn found the chest still 20-23° off
            // the one who spoke, T1, 2026-11-06)
            if (seconds <= 0f) seconds = Mathf.Lerp(0.5f, 1.05f, Quaternion.Angle(from, goal) / 180f);
            for (var t = 0f; t < 1f && person != null; t += Time.deltaTime / seconds)
            {
                person.rotation = Quaternion.Slerp(from, goal, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            if (person != null) person.rotation = goal;
        }

        /// <summary>The conversation a person here has (a placement may say other things than the person's own).</summary>
        private string TreeOf(Interactable who)
        {
            if (who == null) return null;
            var stands = who.TryGetComponent<Townsperson>(out var t) ? t.Placement : null;
            return stands?.Dialogue ?? NpcOf(who)?.Dialogue;
        }

        /// <summary>Opens a person's conversation from the content in the panel (false when they have none): their own, or
        /// <paramref name="tree"/> with them.</summary>
        public bool OpenConversation(Interactable who, string tree = null)
        {
            // (never while a fight is on, ruled 2026-11-28: its camera would take the fight's view; a talk the content asks for
            // then waits for the fight's end, Comes)
            if (Combat != null && Combat.Active) return false;
            var ui = UIService.Instance;
            var npc = NpcOf(who);
            tree ??= TreeOf(who);
            if (ui == null || npc == null || string.IsNullOrEmpty(tree) || !Registry.Dialogues.TryGetValue(tree, out var def)) return false;
            if (Talking) return Conversation.Tree == tree;   // (it is open already; never one over another)
            ClockToGame();
            var runner = new DialogueRunner(def, Game, Quests);
            if (runner.Ended) return false;
            _speaking = who;
            // (whose face it is is asked for each time: a town brought again is still being dressed when they are spoken to)
            GameObject Face() => who != null && who.GetComponentInChildren<Animator>() != null ? who.gameObject : null;
            // (a talk several people share is written as its owner's. The owner away, or one of two of the same name, it is whoever is spoken with:
            // a second guard's page showed the first one's face, or a letter where none stood, 2026-12-28)
            var absent = !string.IsNullOrEmpty(def.Owner) && def.Owner != "narrator" && def.Owner != npc.Id
                && (Standing(def.Owner) == null || Registry.Npcs.TryGetValue(def.Owner, out var owner) && owner.Name == npc.Name) ? def.Owner : null;
            string Who(string id) => id != null && id == absent ? npc.Id : id;
            var panel = new DialoguePanel(runner,
                id => Registry.Npcs.TryGetValue(Who(id), out var n) && !string.IsNullOrEmpty(n.Name) ? n.Name : who.Title,
                id => FaceOf(Who(id), Who(id) == who.Id || Who(id) == npc.Id || !Registry.Npcs.ContainsKey(id ?? "") ? Face() : null));
            Closer(panel, who.transform);
            TimeFollows(panel);
            Conversation = ui.Open(panel);
            _opened = (tree, Time.frameCount);
            if (Road != null) Road.Opened(tree);
            return true;
        }

        /// <summary>The last talk opened with somebody, and in which frame.</summary>
        private (string Tree, int At) _opened;

        /// <summary>The conversation view (CLAUDE.md §2, overhead always): the game view eases closer over the player and who or what the
        /// page is of, in the part of the screen it leaves free, and stays there, line after line; no cuts, never eye level.</summary>
        private void Closer(DialoguePanel panel, Transform other)
        {
            if (Stage.Camera == null || Walker == null || !Walker.gameObject.activeInHierarchy) return;
            var shots = ConversationCamera.Begin(Stage.Camera, Walker.transform, other != null ? other : Walker.transform);
            panel.Ended += () => { if (shots != null) shots.End(); };
        }

        /// <summary>Opens a merchant's barter table, their face across it (false when they keep no stall).</summary>
        public bool OpenTrade(Interactable who)
        {
            var ui = UIService.Instance;
            var npc = NpcOf(who);
            if (ui == null || npc == null || npc.Merchant == null) return false;
            _with = who;
            Trade = ui.Open(new BarterScreen(new BarterModel
            {
                Game = Game, MerchantId = npc.Id, Def = npc.Merchant, Name = string.IsNullOrEmpty(npc.Name) ? who.Title : npc.Name,
                Settlement = string.IsNullOrEmpty(npc.Settlement) ? "shale" : npc.Settlement, AskFace = () => who != null ? FaceOf(npc.Id, who.gameObject) : null,
            }));
            return true;
        }

        /// <summary>The world's clock as the tables read it (it leads while walking), and what passing time on it does: the sky
        /// turns now (a table may stop the world), the quests look again.</summary>
        private double ClockNow() => Stage != null && Stage.Clock != null ? Stage.Clock.Minutes : Game.Minutes;

        /// <summary>Something done took its minutes off the game's: the world's clock follows. (It leads, and what it had not been told of was
        /// lost at its next word.)</summary>
        public void Spent() => ClockTo(Game.Minutes);

        private void ClockTo(double minutes)
        {
            if (Stage != null && Stage.Clock != null) Stage.Clock.Minutes = minutes;
            if (Stage != null && Stage.Sky != null) Stage.Sky.Apply();
            Quests.Update();
        }

        /// <summary>Opens a surgeon's table with their face across it (null when they keep none): Game
        /// <see cref="SurgeryScreen"/> on Core <see cref="Surgery"/>; the hours an operation takes pass on the world's clock.</summary>
        public SurgeryScreen OpenSurgery(Interactable who)
        {
            var ui = UIService.Instance;
            var npc = NpcOf(who);
            if (ui == null || npc == null || npc.Surgeon == null) return null;
            _with = who;
            var screen = ui.Open(new SurgeryScreen(new SurgeryModel
            {
                Game = Game, SurgeonId = npc.Id, Def = npc, Name = string.IsNullOrEmpty(npc.Name) ? who.Title : npc.Name,
                AskFace = () => who != null ? FaceOf(npc.Id, who.gameObject) : null,
                Now = ClockNow, Then = ClockTo,
                Said = line => Said?.Invoke(line),
            }));
            Table = screen;
            return screen;
        }

        /// <summary>The player's own table, at a camp (Surgeon): themselves and whatever boxed pieces they carry. Null for anybody who
        /// has not the hands for it.</summary>
        public SurgeryScreen OperateOnSelf()
        {
            var ui = UIService.Instance;
            var self = Surgery.Self(Game);
            if (ui == null || self == null) return null;
            var screen = ui.Open(new SurgeryScreen(new SurgeryModel
            {
                Game = Game, SurgeonId = Surgery.Own, Def = self, Name = string.IsNullOrEmpty(self.Name) ? Strings.Get("dialogue.you") : self.Name, AskFace = () => FaceOf("pc"),
                Now = ClockNow, Then = ClockTo, Said = line => Said?.Invoke(line),
            }));
            Table = screen;
            return screen;
        }

        /// <summary>Sits down to Dust with someone, their face over the table (null when they cannot: the player or they
        /// short of the stake, said): both put the stake in the pot (Core <see cref="Dust.Ante"/>), the game is played on
        /// Game <see cref="DustScreen"/>, and the pot or the prize is paid the moment it is decided.</summary>
        public DustScreen OpenDust(Interactable who, DustTerms terms)
        {
            var ui = UIService.Instance;
            var npc = NpcOf(who);
            if (ui == null || npc == null || terms == null) return null;
            var name = string.IsNullOrEmpty(npc.Name) ? who.Title : npc.Name;
            var refusal = Dust.CanSit(Game, npc, terms);
            if (refusal != null)
            {
                Said?.Invoke(refusal == "you_short" ? Strings.Get("dust.you_short", terms.Stake) : Strings.Get("dust.they_short", name));
                return null;
            }
            Dust.Ante(Game, npc, terms);
            _with = who;
            var screen = ui.Open(new DustScreen(new DustModel
            {
                Game = Game, Npc = npc, Name = name, AskFace = () => who != null ? FaceOf(npc.Id, who.gameObject) : null, Terms = terms, Host = Quests,
                Said = line => Said?.Invoke(line),
                Settled = () => Quests.Update(),
            }));
            Table = screen;
            return screen;
        }

        /// <summary>Who someone in the world is: their routine's person, else the definition named by their id.</summary>
        private static NpcDef NpcOf(Interactable who)
        {
            var person = who != null ? who.GetComponent<Townsperson>() : null;
            if (person != null && person.Def != null) return person.Def;
            return who != null && Registry.Npcs.TryGetValue(who.Id, out var d) ? d : null;
        }

        private void Update()
        {
            // while a load sets the walker down elsewhere the world streams round where they are going, not where they were
            if (!Paused && Walker != null && _down == _placing) Stage.World.Focus = Walker.transform.position;
            // (a frame counts for no more than the longest the world moves on in one: the frame a load, or a phone's sleep, ran in
            // was counted whole, and took its seconds from a truce the save had kept)
            if (Begun && Walker != null && Time.timeScale > 0f) Game.PlaytimeSec += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
            // the day goes on while the player is out in it, and waits for them everywhere else
            if (Stage != null && Stage.Clock != null) Stage.Clock.Held = !Begun || !Placed || Paused || Busy || UIService.Instance is { Top: not null };
            if (Ready && Time.unscaledTime >= _nextVisit) { _nextVisit = Time.unscaledTime + 0.5f; Visit(); Weathered(); }
            if (Ready && Placed && !Busy && Time.unscaledTime >= _nextPass) { _nextPass = Time.unscaledTime + 1f; Pass(); }
        }

        /// <summary>The weather that the open page, or the place, tells of (Core <see cref="Core.World.StoryWeather"/>).</summary>
        private void Weathered()
        {
            if (Stage?.Sky == null || Game == null || Walker == null) return;
            var at = WorldOrigin.ToWorld(Walker.transform.position);
            var p = Stage.World?.Layout?.PlaceAt(at.x, at.z, 60f);
            Stage.Sky.Story = Core.World.StoryWeather.Of(Talking ? Conversation.Tree : null, Talking ? Conversation.Node : null, p == null ? null : string.IsNullOrEmpty(p.Map) ? p.Id : p.Map, Game);
        }

        private float _nextPass;

        /// <summary>The time that has passed is lived by the world (Core <see cref="Elapsed"/>): timers, events that waited for
        /// their hour, news on the roads, the body's day. Not while the player is in the middle of something.</summary>
        public void Pass()
        {
            if (Game == null) return;
            ClockToGame();
            Learn();
            Laden = Inv.Overloaded(Game.Pc.Inventory, Game.Pc.Sheet);
            var minutes = Game.Minutes;
            // (looked for only where somebody minds: a roof is found by asking every interior)
            var r = Elapsed.Step(Game, Quests, Traits.MindRoofs(Game) && Indoors());
            if (Game.Minutes != minutes && Stage != null && Stage.Clock != null) Stage.Clock.Minutes = Game.Minutes;
            foreach (var piece in r.Neglected) Said?.Invoke(Strings.Get("chrome.upkeep", piece));
            if (!r.Moved) return;
            Quests.Update();
            Party?.Sync();
            Moved();
        }

        /// <summary>The player carries more than they can: no jogging and no journeys until something is put down (what Brawn, a
        /// pack mule's back and the choice of what to take are for).</summary>
        public bool Laden { get; private set; }

        private void LateUpdate()
        {
            if (!Laden || Walker == null || Walker.Agent == null || Combat != null && Combat.Active) return;
            var a = Walker.Agent;
            if (a.speed > Walker.WalkSpeed) a.speed = Walker.WalkSpeed;
            if (a.velocity.sqrMagnitude > Walker.WalkSpeed * Walker.WalkSpeed * 1.02f) a.velocity = a.velocity.normalized * Walker.WalkSpeed;
        }

        // ---- what the player has learnt since it was last said ------------------------------------------------------

        private Core.State.GameState _learntIn;
        private int _learntXp, _learntLevel;
        /// <summary>The experience gained since the last time (a quest done, a fight, a find) and the level it made, once the
        /// player is back on their feet: gained, level (0 when it made none).</summary>
        public event System.Action<int, int> Learnt;

        private void Learn()
        {
            var s = Game.Pc.Sheet;
            var (gained, rose) = ReferenceEquals(_learntIn, Game) ? (s.Xp - _learntXp, s.Level > _learntLevel) : (0, false);   // (a game begun or loaded: nothing is news)
            _learntIn = Game; _learntXp = s.Xp; _learntLevel = s.Level;
            if (gained > 0) Learnt?.Invoke(gained, rose ? s.Level : 0);
        }

        private float _nextVisit;
        /// <summary>The ruin the player is in (null in none): it is left behind when they go.</summary>
        private string _ruin;

        /// <summary>The ruin the player was in is behind them, on foot or by the map: from today it can fill again.</summary>
        public void LeaveRuin()
        {
            if (_ruin != null) Core.Quest.Ruins.Leave(Game, _ruin);
            _ruin = null;
        }

        /// <summary>The place the walker stands in is where the game is (the web game's map entry): its id the game's
        /// location, the place known on the map, and its maps visited (<c>visited_&lt;map&gt;</c>, which the story's
        /// "reach Shale", "go to the overpass" wait for), however the walker came there: on foot or by the map.</summary>
        public void Visit()
        {
            if (_down != _placing) return;   // (a setting down under way: the walker still stands where they were)
            var layout = Stage?.World?.Layout;
            if (layout == null || Walker == null || Game == null) return;
            var at = WorldOrigin.ToWorld(Walker.transform.position);   // (the places are in the world's own terms: the origin moves)
            if (_ruin != null && !(layout.Places.TryGetValue(_ruin, out var was) && was.Contains(at.x, at.z, 12f)))
                LeaveRuin();
            var cell = Cell(at);
            var p = cell != null ? layout.Places.TryGetValue(cell.Place, out var holds) ? holds : null : layout.PlaceAt(at.x, at.z, 4f);
            if (p == null) return;
            if (Core.Quest.Ruins.Site(p.Id) != null) _ruin = p.Id;
            var changed = Core.World.Here.Enter(Game, p.Id, cell?.Map);
            if (!Game.World.KnownLocations.Contains(p.Id)) { Game.World.KnownLocations.Add(p.Id); changed = true; }
            changed |= cell != null ? Discoveries.Visit(Game, Quests, cell.Map) : Discoveries.Visit(Game, Quests, p.Map, p.Id);
            if (changed) { Quests.Update(); Party?.Sync(); Moved(); }
        }

        /// <summary>Hands the camera to someone else (the measuring tour) or takes it back.</summary>
        public void Pause(bool paused)
        {
            Paused = paused;
            if (Input != null) Input.enabled = !paused;
            if (Stage.Camera.TryGetComponent<Unity.Cinemachine.CinemachineBrain>(out var brain)) brain.enabled = !paused;
            if (!paused && Rig != null) Rig.Snap();
        }

        /// <summary>The world line for the overlay.</summary>
        public string Line()
        {
            var nav = Nav == null ? "no mesh" : Nav.Ready ? $"mesh ×{Nav.Builds}" : "mesh building";
            return Stage.Line() + $" · walker {(Walker == null ? "-" : Walker.Agent.isOnNavMesh ? "on" : "off")} the {nav} · {Townsfolk} people";
        }
    }
}
