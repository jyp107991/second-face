using System.Collections;
using System.Collections.Generic;
using System.IO;
using SecondFace.Core.Content;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.Networking;

namespace SecondFace.Game
{
    /// <summary>
    /// The one authored object in the Boot scene. Locks the app to landscape full screen, opens the interface
    /// (<see cref="UIService"/>), loads the content registries from StreamingAssets (a card says what is loading,
    /// <see cref="TitleCard"/>), opens the saves and settings (<see cref="Session"/>) and starts raising the world round
    /// Shale (<see cref="WorldStage"/>) behind the title (<see cref="TitleScreen"/>, P5.3j): continue, a new game through
    /// character creation, load, settings. A game begun sets the player down in it in their own body (<see cref="Walkabout"/>),
    /// saved to the auto slot as it begins and whenever the app goes to the background; the HUD's menu button and the back
    /// gesture open the pause (save, load, settings, back to the title). The <see cref="DebugOverlay"/> is one
    /// three-finger tap away, with a button that runs the measuring tour (<see cref="MeasureTour"/>, step 23).
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        /// <summary>The content's files, while there is a reason to keep them: none has been found since the registry holds all the game
        /// reads (null; the trees of them took some 200 MB for as long as the game ran).</summary>
        public static ContentDb Content => null;
        /// <summary>What the world needs (set in the Boot scene by Second Face/Wire the Boot scene).</summary>
        public WorldAssets World;
        /// <summary>What the interface needs (set in the Boot scene by Second Face/Wire the Boot scene).</summary>
        public UIAssets Interface;
        /// <summary>The interface (null when the Boot scene holds no UI assets: the title card is then drawn with IMGUI).</summary>
        public UIService UI { get; private set; }
        public WorldStage Stage { get; private set; }
        public Walkabout Walkabout { get; private set; }
        /// <summary>The measuring tour while it runs (null while walking).</summary>
        public MeasureTour Tour { get; private set; }
        /// <summary>The saves and the settings (once the content is in).</summary>
        public Session Session { get; private set; }
        /// <summary>Where the session comes from (tests keep theirs apart); null: the device's persistent folder.</summary>
        public static System.Func<Session> MakeSession;
        /// <summary>The title while it is open.</summary>
        public TitleScreen Title { get; private set; }
        private bool _awaitingSetDown, _autosaveOnSetDown, _padWired;
        /// <summary>Photo mode while it is open (null otherwise).</summary>
        public PhotoScreen Photo { get; private set; }
        private string _status = "LOADING…";
        private string _error;
        private TitleCard _card;

        /// <summary>The most of the game's time one frame carries (s): slower than ten frames a second the game slows down and nobody leaps. At
        /// Unity's own third of a second somebody jogging went a metre a frame, over the corner of the way and back again: the player's first walk
        /// went 93 m to and fro beside their own door (played 2026-12-26). The tests in the editor keep Unity's, but for the first hour's.</summary>
        public const float LongestStep = 0.1f;

        private void Awake()
        {
            Step("the scene");   // (the clock begins as this is made: what the scene names is read in after it, before this)
            SecondFace.Game.People.AfterPasses.Step += AutosaveAtStep;
            Application.lowMemory += ShortOfMemory;
            RenderTier.Apply();   // the rendering tier by graphics API, before anything renders
            Application.targetFrameRate = 60;
            if (!Application.isEditor) Time.maximumDeltaTime = LongestStep;
            QualityService.InSoftware();
            if (Application.isMobilePlatform) QualityService.Create(transform);   // (as the phone carries it; the settings' choice once they are read)
            if (QualityService.Instance != null) QualityService.Instance.Apply(null);
            if (Application.isMobilePlatform) Warm.Create(transform);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.fullScreen = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            DontDestroyOnLoad(gameObject);
            if (Interface != null && Interface.Panel != null)
            {
                UI = UIService.Create(Interface, transform);
                _card = UI.Open(new TitleCard());
            }
        }

        private IEnumerator Start()
        {
            // the interface's words (the UI table is preloaded with the settings) and the content come in side by side: the words
            // take their time in frames, the content in the disk's and a worker's
            var words = Strings.Available ? UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation : default;
            var reading = new List<(string name, UnityWebRequest web, System.Threading.Tasks.Task<byte[]> disk)>();
            foreach (var name in ContentDb.Registries)
            {
                var path = Path.Combine(Application.streamingAssetsPath, "content", name + ".json");
                // On Android StreamingAssets live inside the APK: only UnityWebRequest can read them.
                if (path.Contains("://") || path.StartsWith("jar:")) { var req = UnityWebRequest.Get(path); req.SendWebRequest(); reading.Add((name, req, null)); }
                else if (!File.Exists(path)) { Fail($"{name}: missing"); yield break; }
                else reading.Add((name, null, System.Threading.Tasks.Task.Run(() => File.ReadAllBytes(path))));
            }
            if (Strings.Available) yield return words;
            Step("the words");
            var db = new ContentDb();
            for (var i = 0; i < reading.Count; i++)
            {
                var (name, web, disk) = reading[i];
                _status = "LOADING…";
                _card?.Set($"{Strings.Get("title.loading")} {i * 80 / reading.Count}%");
                while (web != null ? !web.isDone : !disk.IsCompleted) yield return null;
                if (web != null && web.result != UnityWebRequest.Result.Success) { Fail($"{name}: {web.error}"); yield break; }
                if (disk is { IsFaulted: true }) { Fail($"{name}: {disk.Exception?.GetBaseException().Message}"); yield break; }
                db.Load(name, web != null ? web.downloadHandler.data : disk.Result);
                web?.Dispose();
            }
            Step("the content read");
            // the typed registries the rules read (people, quests, where each conversation stands), made by a worker: the card moves on
            _card?.Set($"{Strings.Get("title.loading")} 80%");
            var typing = System.Threading.Tasks.Task.Run(() => Registry.Load(db));
            while (!typing.IsCompleted) yield return null;
            if (typing.IsFaulted) Debug.LogError($"Bootstrap: the content registries did not load: {typing.Exception?.GetBaseException()}");
            Step("the registries");
            Debug.Log($"Bootstrap: {Registry.Maps.Count} places, {Registry.Npcs.Count} people, {Registry.Dialogues.Count} conversations, {Registry.Quests.Count} quests, {Registry.Items.Count} items; {Screen.width}×{Screen.height} {SystemInfo.graphicsDeviceType} · {SystemInfo.deviceModel}");
            _status = "THE SECOND FACE";
            _card?.Set(Strings.Get("title.raising"));
            Session = MakeSession != null ? MakeSession() : Session.OnDevice();
            if (MakeSession == null) Troubles.Begin(Path.Combine(Application.persistentDataPath, "record"));
            Apply(Session.Settings);
            Session.SettingsChanged += Apply;
            Play.Combat.Difficulty = () => Session?.Settings != null ? Session.Settings.Mods : (0, 1.0);
            Play.Combat.DifficultyName = () => Session?.Settings?.Difficulty ?? "normal";
            Play.Combat.Pace = () => Session?.Settings != null ? new SecondFace.Core.Combat.CombatPace(Session.Settings.CombatSpeed, Session.Settings.CombatSkip) : SecondFace.Core.Combat.CombatPace.Normal;
            // the fight's bodies: captured motion and weapons in hands (COMBAT.md A1–A8) where the set is built
            Fighting.CombatViews.Install(World != null ? World.Combat : null);
            if (UI != null) UI.BackUnhandled += () => { if (Walkabout != null && Walkabout.Walker != null && Tour == null) OpenPause(); };
            FrameCosts.Ensure();
            var overlay = DebugOverlay.Ensure();
            Step("the saves and settings");
            if (World == null) yield break;
            WorldOrigin.Contain(gameObject);   // (the boot's object holds the walk's people, piles and overlays: it stays at the origin)
            Stage = gameObject.AddComponent<WorldStage>();
            Stage.Assets = World;
            Stage.Camera = Camera.main;
            if (Stage.Camera != null) SecondFace.Game.World.Look.Apply(Stage.Camera, World != null ? World.Look : null);   // the look (P4.14 step 6)
            Walkabout = gameObject.AddComponent<Walkabout>();
            Walkabout.Stage = Stage;
            var sound = Sound.SoundService.Create(transform, World.Sounds, Registry.Sounds, System.Environment.TickCount);
            if (sound != null)
            {
                sound.Stage = Stage; sound.Walkabout = Walkabout;
                sound.Settings = () => Session?.Settings;
                sound.Title = () => Title != null && Title.IsOpen;
                sound.Listen(UI);
            }
            Step("the stage and the sound");
            Walkabout.SetDown += SetDown;
            Walkabout.Said += line => _hud?.Note(line);
            if (sound != null) { Walkabout.Blown += at => sound.Moment("blast", at); Walkabout.Torn += at => sound.Moment("trap", at); }
            Walkabout.Told += (line, ms) => _hud?.Note(line, ms);
            Walkabout.Described += text =>
            {
                if (text == null) { _early.Clear(); _hud?.Place.Clear(); }
                else if (_hud != null) _hud.Place.Tell(text);
                else _early.Add(text);   // (said as the walk began, before there was a HUD to say it on)
            };
            Walkabout.Spoke += (head, line) => _hud?.Bark.Say(head, line);
            Walkabout.Learnt += (xp, level) => { if (level > 0) _hud?.Note(Strings.Get("hud.level", xp, level), 6000); else _hud?.Note(Strings.Get("hud.xp", xp)); _hudNext = 0f; };
            // a fight lost: the game is over, and is not saved; what the player goes on from is theirs to choose
            Walkabout.Defeated += Fell;
            // the auto slot kept close behind the story (a conversation's end, a fight's start), never more than twice a
            // minute: a fight lost goes back to just before it, not to the morning
            Walkabout.FightStarting += () => _beforeFight = SaveManager.Serialise(new SaveFile { Version = Migrations.CurrentVersion, Meta = new SaveMeta(), State = Walkabout.Snapshot() });
            Walkabout.Milestone += () =>
            {
                if (Time.unscaledTime - _autoAt < 30f || Walkabout == null || !Walkabout.Begun || Walkabout.Walker == null) return;
                _autoAt = Time.unscaledTime;
                _autosaveDue = true;   // (made in the frame's step after the passes: AutosaveAtStep)
            };
            Walkabout.Asked += (name, data) =>
            {
                if (name == "map") OpenMap();
                else if (name == Journey.GoOnEvent) GoOn();
                else if (name == "save") StorySave(data);
                else if (name == "credits") StartCoroutine(TheEnd());
            };
            // a move the content asked for (a lift, a district's transit): the place's name over the world until the walker
            // stands there
            Walkabout.Moving += where =>
            {
                if (UI == null) return;
                _awaitingSetDown = true;
                if (_card != null && _card.IsOpen) _card.Close();
                _card = UI.Open(TitleCard.Chapter((where ?? "").ToUpperInvariant()));
            };
            overlay.World = () => Tour != null ? Tour.WorldLine() : Walkabout.Line();
            overlay.Report = () => _lastTour;
            overlay.ButtonLabel = () => Tour != null ? "walk" : "measure (tour)";
            overlay.Button = ToggleTour;
            if (UI == null) { Walkabout.Begin(null); yield break; }   // no interface: straight into a new game
            _card?.Close();
            BeginView();
            OpenTitle();
            Step("the title");
            Debug.Log($"Bootstrap: started in {_steps.ElapsedMilliseconds} ms: {_took}");
        }

        // (what each step of the start took: a start that stood still for minutes, seen on 3 of 65 in the tests, says where)
        private readonly System.Diagnostics.Stopwatch _steps = System.Diagnostics.Stopwatch.StartNew();
        private readonly System.Text.StringBuilder _took = new();
        private long _stepAt;
        private string _step = "the start";
        private void Step(string what)
        {
            var now = _steps.ElapsedMilliseconds;
            _took.Append(_took.Length > 0 ? ", " : "").Append(what).Append(' ').Append(now - _stepAt).Append(" ms");
            _stepAt = now; _step = what;
        }

        /// <summary>A frame longer than this (s) is told to the record: the game stood still, and where it had got to.</summary>
        private const float Stood = 5f;
        private double _frameAt;
        private void Watch()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            if (_frameAt > 0 && now - _frameAt > Stood)
                Debug.LogWarning($"Bootstrap: one frame of {now - _frameAt:0.0} s; the last step told: {_step}; {(UI != null && UI.Top != null ? UI.Top.GetType().Name : "no page")} open, {(Stage != null ? Stage.Line() : "no stage")}");
            _frameAt = now;
        }

        // --- the game: begun, saved, loaded, left ----------------------------------------------------------------

        /// <summary>What stands behind the title at the start: the place the player goes on from.</summary>
        private TitleView _view;
        private void BeginView()
        {
            var latest = Session?.Latest();
            _view = gameObject.AddComponent<TitleView>();
            _view.Stage = Stage;
            _view.Built = Walkabout.Built;
            _view.Wanted = () => Walkabout != null && !Walkabout.Begun && Tour == null;
            _view.Place = latest != null && !string.IsNullOrEmpty(latest.LocationId) ? latest.LocationId : Play.Walkabout.StartAt;
            if (latest != null) _view.Hour = Core.State.Clock.HourOf(latest.Minutes);
        }
        private void EndView() { if (_view != null) _view.End(); _view = null; }

        /// <summary>The title over the world coming in (what is open goes).</summary>
        public TitleScreen OpenTitle()
        {
            if (UI == null) return null;
            UI.CloseAll();
            var latest = Session?.Latest();
            Title = UI.Open(new TitleScreen(new TitleModel
            {
                Latest = latest,
                AnySave = latest != null,
                Status = () => Stage == null || Stage.Status == null ? null : Stage.Status.Length > 0 ? Stage.Status : Strings.Get("title.raising"),
                View = () => _view == null || _view.In,
                Continue = () => { if (latest != null) Load(latest.Slot); },
                NewGame = NewGame,
                Load = () => OpenSaves(false),
                Settings = () => OpenSettings(),
                Stopped = Troubles.Record?.Stopped != null,
                Share = Troubles.Share,
            }));
            Troubles.Record?.Told();
            return Title;
        }

        /// <summary>A new game asked for. The last one's own save, when it is the only one it has, goes into a free slot as the new one begins
        /// (<see cref="OpenCreation"/>); with no slot free the player is asked first.</summary>
        private void NewGame()
        {
            var last = Session?.OnlyInAuto();
            if (last == null || Session.FreeSlot() != null) { OpenCreation(); return; }
            UI.Open(new ConfirmScreen(Strings.Get("title.new_over", string.IsNullOrEmpty(last.Label) ? "?" : last.Label, SavesScreen.Played(last.PlaytimeSec)),
                Strings.Get("title.new_over_yes"), Strings.Get("title.new_over_no"), () => OpenCreation()));
        }
        private string _kept;

        /// <summary>Character creation; its begin starts a new game with the person made.</summary>
        public CreationScreen OpenCreation()
        {
            if (UI == null || World == null) return null;
            _step = "character creation";
            return UI.Open(new CreationScreen(new CreationModel
            {
                BodyF = World.PlayerF, BodyM = World.PlayerM, Idle = World.Locomotion, Rocketbox = World.Rocketbox,
                Done = (pc, origin) =>
                {
                    var g = States.NewGame(Play.Walkabout.StartAt, 0, 0, pc);
                    g.Origin = origin;
                    _kept = Session?.OnlyInAuto() != null ? Session.KeepAuto() : null;
                    Begin(g, true);
                },
            }));
        }

        /// <summary>Plays a game (a new one, or a loaded one): the screens close, a card says the player is being set down
        /// until they are (a new game is then saved to the auto slot).</summary>
        public void Begin(GameState g, bool fresh = false)
        {
            if (Walkabout == null) return;
            _step = "a game begun";
            _over = false;
            EndView();
            Walkabout.Drop();   // (the last game's queue first: a conversation closed for the load asks for nothing)
            UI?.CloseAll();
            Title = null;
            _awaitingSetDown = true;
            _autosaveOnSetDown = fresh;
            if (UI != null)
            {
                _card = UI.Open(new TitleCard());
                _card.Set(Strings.Get("title.setting_down"));
            }
            Walkabout.Begin(g, fresh);
            StartCoroutine(LetGo());
        }

        private void SetDown()
        {
            _awaitingSetDown = false;
            // (only the card goes: a conversation the move's own page opened over it goes on)
            if (_card != null && _card.IsOpen) UI.Dismiss(_card);
            if (Session != null) Apply(Session.Settings);
            WirePad();
            if (_autosaveOnSetDown) StartCoroutine(AutosaveSoon());
            _autosaveOnSetDown = false;
            if (_kept != null) _hud?.Note(Strings.Get("hud.last_kept", SavesScreen.SlotName(_kept)), 6000);
            _kept = null;
            TellTheWay();
            _hudNext = 0f;
        }

        /// <summary>The pad's and the keys' buttons (P5.3l): what the HUD's open, the pause (and out of it, and out of
        /// photo mode), acting on what is near, photo mode, quicksave and quickload.</summary>
        private void WirePad()
        {
            var pad = Walkabout != null ? Walkabout.Pad : null;
            if (pad == null || _padWired) return;
            _padWired = true;
            pad.Act += () => Walkabout.ActNearest();
            pad.Pack += () => OpenPack();
            pad.Map += () => OpenMap();
            pad.Notebook += () => OpenNotebook(null);
            pad.Photo += () => OpenPhoto();
            pad.Camp += () => { if (UI != null && UI.Top == null) Walkabout.OpenCamp(); };
            pad.Sneak += () => Walkabout.ToggleSneak();
            pad.Pause += () =>
            {
                if (Photo != null && Photo.IsOpen) Photo.Close();
                else if (UI != null && UI.Top is PauseScreen pause) pause.Close();
                else if (UI != null && UI.Top == null) OpenPause();
            };
            pad.QuickSave += () => { var kept = Save(Session.Quick); _hud?.Note(kept == null ? Strings.Get("hud.not_saved") : string.IsNullOrEmpty(kept.Title) ? Strings.Get("hud.saved") : Strings.Get("hud.saved_as", kept.Title)); };
            pad.QuickLoad += () => { if (!Load(Session.Quick)) _hud?.Note(Strings.Get("hud.no_quicksave")); };
        }

        /// <summary>Photo mode over the game (null when there is no walker): the world stops until it is done.</summary>
        public PhotoScreen OpenPhoto()
        {
            if (UI == null || Walkabout == null || Walkabout.Walker == null || Tour != null || Walkabout.Telling) return null;
            if (Photo != null && Photo.IsOpen) return Photo;
            UI.CloseAll();
            var mode = gameObject.AddComponent<PhotoMode>();
            mode.Walkabout = Walkabout;
            mode.Pad = Walkabout.Pad;
            if (!mode.Begin()) { Destroy(mode); return null; }
            Photo = UI.Open(new PhotoScreen(mode, () => { mode.End(); Destroy(mode); Photo = null; }));
            return Photo;
        }

        /// <summary>The auto slot once the camera has settled on the walker (a picture taken in the frame they are set
        /// down reads a camera Cinemachine has not placed yet).</summary>
        private IEnumerator AutosaveSoon()
        {
            for (var i = 0; i < 2; i++) yield return null;
            _autosaveDue = true;
        }

        /// <summary>(O3, ruled 2026-12-04) An autosave asked by the story (a milestone) or the set-down: made in the frame's step after every
        /// LateUpdate pass and before the frame's render (<see cref="SecondFace.Game.People.AfterPasses"/>), so its picture draws the bodies'
        /// final poses and touches no renderer's visibility between the Animator's culling and <see cref="SecondFace.Game.People.Drawn"/>'s
        /// read. Quitting to the title and the pause save at once (the world goes away).</summary>
        private bool _autosaveDue;
        private void AutosaveAtStep()
        {
            if (!_autosaveDue || this == null) return;
            if (Walkabout != null && Walkabout.Begun && !Walkabout.Placed) return;   // (once the player stands where they are going)
            _autosaveDue = false;
            Autosave();
        }

        private void OnDestroy()
        {
            SecondFace.Game.People.AfterPasses.Step -= AutosaveAtStep;
            Application.lowMemory -= ShortOfMemory;
        }

        /// <summary>The phone says it is short of memory (it closes what does not give some back): the game is saved, and what it
        /// holds and does not use is let go. At most every <see cref="ShortEvery"/> seconds: letting go costs a moment.</summary>
        private void ShortOfMemory()
        {
            if (_short > 0f && Time.realtimeSinceStartup - _short < ShortEvery) return;
            _short = Time.realtimeSinceStartup;
            Play.Troubles.Record?.Say("memory", $"the phone is short of memory; {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1000000} MB held");
            if (Walkabout != null && Walkabout.Ready) _autosaveDue = true;
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }
        private const float ShortEvery = 30f;
        private float _short;

        /// <summary>What the place left behind held is let go while the card is still up (it costs a moment nobody sees there).</summary>
        private System.Collections.IEnumerator LetGo()
        {
            yield return new WaitForSecondsRealtime(1f);
            if (_card != null && _card.IsOpen && _awaitingSetDown) yield return Resources.UnloadUnusedAssets();
        }

        /// <summary>Loads a slot and plays it (false when it is empty or cannot be read).</summary>
        public bool Load(string slot)
        {
            var f = Session?.Read(slot);
            if (f == null) return false;
            _told.Clear();   // (what another game's journey showed)
            Begin(f.State);
            return true;
        }

        /// <summary>Saves the game as it stands to a slot, with a picture of the scene (null when there is no game to
        /// save or it could not be written); <paramref name="title"/>: what the story calls it.</summary>
        public SaveMeta Save(string slot, string title = null)
        {
            if (Session == null || Walkabout == null || !Walkabout.Begun || Walkabout.Walker == null || _over) return null;
            // (in a fight: the game as it stood when the fight was about to start, whoever asks, the phone putting the game away
            // among them. Its middle is not in a save, and a game loaded without the fight would be a way out of it)
            var fighting = Walkabout.Combat != null && Walkabout.Combat.Active && _beforeFight != null;
            var g = fighting ? SaveManager.Parse(_beforeFight).State : Walkabout.Snapshot();
            if (fighting) { g.PlaytimeSec = Walkabout.Game.PlaytimeSec; title ??= Strings.Get("saves.before_fight"); }
            else if (Walkabout.HalfDone)
            {
                // (put right in a copy: the page is still open, and the game goes on from where it is)
                g = SaveManager.Parse(SaveManager.Serialise(new SaveFile { Version = Migrations.CurrentVersion, Meta = new SaveMeta(), State = g })).State;
                Walkabout.PutRight(g);
            }
            var (here, name) = Nearest();
            var meta = new SaveMeta
            {
                Label = g.Pc?.Sheet?.Name, LocationId = here, LocationName = name, Minutes = g.Minutes, PlaytimeSec = g.PlaytimeSec,
                Thumb = Session.Thumb(Stage.Camera), Title = title, Finished = Epilogue.Finished(g),
            };
            try { return Session.Write(slot, g, meta).Meta; }
            catch (System.Exception e) { Debug.LogWarning($"Bootstrap: the game was not saved to {slot} ({e.Message})"); if (slot == Session.Auto) _hud?.Note(Strings.Get("hud.not_saved"), 6000); return null; }
        }

        private string _beforeFight;

        /// <summary>The save the story makes itself before a point of no return (the content's <c>save</c>, <c>{ slot, label }</c>), at
        /// once: the game as it stands before the choice is made. It has a slot of its own that nothing else writes to, whatever the
        /// settings say of autosaves.</summary>
        private void StorySave(Newtonsoft.Json.Linq.JToken data)
        {
            var slot = (string)data?["slot"];
            if (slot != SaveManager.Story) { Debug.LogWarning($"Bootstrap: the story asked for a save to {slot}; kept in its own slot"); slot = SaveManager.Story; }
            var kept = Save(slot, (string)data?["label"]);
            _hud?.Note(Strings.Get(kept != null ? "hud.saved" : "hud.not_saved"));
        }

        /// <summary>After the last page (the content's <c>credits</c>): the finished game is kept in the auto slot, the credits are
        /// read, and the title comes back. What it offers to continue is then the save the story made before its point of no return,
        /// or a later one of a game that is not over (<see cref="SaveManager.Latest"/>); the finished game can still be loaded, and
        /// its player stands where the story left them.</summary>
        private IEnumerator TheEnd()
        {
            if (_ending) yield break;
            _ending = true;
            try
            {
                yield return null;
                while (Walkabout.Conversation != null && Walkabout.Conversation.IsOpen) yield return null;
                if (!Walkabout.Begun) yield break;
                _autosaveDue = false;
                Autosave();
                if (UI != null)
                {
                    var page = Credited = UI.Open(new CreditsScreen());
                    while (page.IsOpen) yield return null;
                }
                if (!Walkabout.Begun) yield break;
                Walkabout.End();
                OpenTitle();
            }
            finally { _ending = false; }
        }
        private bool _ending;
        /// <summary>The credits read at the end of a story (null before; tests turn them).</summary>
        public CreditsScreen Credited { get; private set; }

        /// <summary>Saves to the auto slot (when the settings keep autosaves).</summary>
        private float _autoAt = -100f;

        public SaveMeta Autosave() => Session != null && Session.Settings.Autosave ? Save(Session.Auto) : null;

        private void OnApplicationPause(bool paused)
        {
            if (paused && Tour == null) Autosave();   // (the measuring tour turns the clock)
            _frameAt = 0;   // (the time in the pocket is no frame)
            Troubles.Record?.Front(!paused);
        }

        private void OnApplicationQuit() => Troubles.Record?.Front(false);

        /// <summary>The pause over the game (null when there is no game, or the measuring tour runs).</summary>
        public PauseScreen OpenPause()
        {
            if (UI == null || Walkabout == null || Walkabout.Walker == null || Tour != null) return null;
            if (UI.Top is PauseScreen open) return open;
            var g = Walkabout.Snapshot();
            var (_, place) = Nearest();
            return UI.Open(new PauseScreen(new PauseModel
            {
                Line = TitleScreen.Describe(new SaveMeta { Label = g.Pc?.Sheet?.Name, LocationName = place, Minutes = g.Minutes }),
                Save = () => OpenSaves(true),
                Load = Session != null && Session.Latest() != null ? () => OpenSaves(false) : null,
                Settings = () => OpenSettings(),
                Photo = () => OpenPhoto(),
                Quit = QuitToTitle,
            }));
        }

        /// <summary>The player is dead: nothing of this game is saved any more.</summary>
        private bool _over;

        /// <summary>A fight lost: the moment before it, another save, how hard fights are, or the title.</summary>
        private void Fell()
        {
            _over = true;
            if (UI == null) { Walkabout?.End(); return; }
            _step = "a fight lost";
            var before = _beforeFight; var played = Walkabout.Game.PlaytimeSec;
            var (_, place) = Nearest();
            UI.CloseAll();
            UI.Open(new FellScreen(new FellModel
            {
                Line = TitleScreen.Describe(new SaveMeta { Label = Walkabout.Game.Pc?.Sheet?.Name, LocationName = place, Minutes = Walkabout.Game.Minutes }),
                Again = before == null ? null : () => { var g = SaveManager.Parse(before).State; g.PlaytimeSec = played; Begin(g); },
                Load = Session != null && Session.Latest() != null ? () => OpenSaves(false) : null,
                Settings = () => OpenSettings(),
                Quit = () => { Walkabout?.End(); OpenTitle(); },
            }));
        }

        /// <summary>Back to the title: the game is saved to the auto slot, the walker goes, the title opens.</summary>
        public void QuitToTitle()
        {
            // (not saved, the setting off or the phone full: it is theirs to say. Not yet set down, there is nothing to lose)
            if (Autosave() == null && UI != null && Walkabout != null && Walkabout.Walker != null && !_over)
                UI.Open(new ConfirmScreen(Strings.Get("pause.unsaved"), Strings.Get("pause.unsaved_yes"), Strings.Get("pause.unsaved_no"), Leave));
            else Leave();
        }

        private void Leave()
        {
            Walkabout?.End();
            OpenTitle();
        }

        public SavesScreen OpenSaves(bool saving)
        {
            if (UI == null || Session == null) return null;
            return UI.Open(new SavesScreen(new SavesModel { Session = Session, Saving = saving, Save = slot => Save(slot), Load = slot => Load(slot) }));
        }

        public SettingsScreen OpenSettings()
        {
            if (UI == null || Session == null) return null;
            return UI.Open(new SettingsScreen(() => Session.Settings, edit => Session.Change(edit), Troubles.Record != null ? Troubles.Share : null));
        }

        private string _graphics; private int _frames;

        /// <summary>The settings where they take: the words' size and contrast, the camera's turn, the look the phone is asked for.</summary>
        private void Apply(Settings s)
        {
            if (s == null) return;
            UI?.Present(System.Array.IndexOf(Settings.TextScales, s.TextScale), s.HighContrast, s.ClearColours);
            CombatOverlay.Colours = SecondFace.Core.Combat.FightColours.Of(s.ClearColours);
            DialoguePanel.HeardWhole = s.SkipSeen;
            Look.Bright(s.Brightness);
            if (QualityService.Instance != null && (_graphics != s.Graphics || _frames != s.Frames)) { _graphics = s.Graphics; _frames = s.Frames; QualityService.Instance.Apply(s); }
            var rig = Walkabout != null ? Walkabout.Rig : null;
            if (rig != null) { rig.TurnSpeed = s.TurnSpeed; rig.InvertTurn = s.InvertTurn; }
        }

        /// <summary>The place the walker is nearest (the town before they are set down).</summary>
        private (string Id, string Name) Nearest()
        {
            var best = Walkabout != null ? Walkabout.Here() : null;
            if (best == null) return ("shale", Content?.Entry("maps", "shale")?["name"]?.ToString() ?? "Shale");
            return (best.Id, string.IsNullOrEmpty(best.Name) ? best.Id : best.Name);
        }

        private string _lastTour;

        /// <summary>Runs the measuring tour (the walkabout pauses and lends it the camera) or stops it and walks again.</summary>
        public void ToggleTour()
        {
            if (Stage == null || !Stage.Raised) return;
            if (Tour == null)
            {
                EndView();
                Walkabout.Pause(true);
                Tour = gameObject.AddComponent<MeasureTour>();
                Tour.Stage = Stage;
                // (the way round shows each place with its people, as the closing pages do: they and their ground follow the view)
                var w = Walkabout;
                Tour.Eye = WorldOrigin.Contain(new GameObject("TourEye")).transform;
                if (w.Walker != null) Tour.Eye.position = w.Walker.transform.position;
                if (w.People != null) w.People.Focus = Tour.Eye;
                if (w.Nav != null) w.Nav.Target = Tour.Eye;
                if (w.Party != null) w.Party.enabled = false;
                if (w.Pad != null) w.Pad.enabled = false;
                Tour.Peopled = () => (w.Nav == null || w.Nav.Settled) && (w.People == null || !w.People.Settling);
            }
            else
            {
                _lastTour = Tour.Report() ?? _lastTour;
                if (Tour.Eye != null) Destroy(Tour.Eye.gameObject);
                Destroy(Tour);
                Tour = null;
                var w = Walkabout;
                if (w.Party != null) w.Party.enabled = true;
                if (w.Pad != null) w.Pad.enabled = true;
                if (w.Walker != null)
                {
                    WorldOrigin.Rebase(WorldOrigin.ShiftFor(w.Walker.transform.position));
                    Stage.World.Focus = w.Walker.transform.position;
                    if (w.Nav != null) w.Nav.Target = w.Walker.transform;
                    if (w.People != null) w.People.Focus = w.Walker.transform;
                }
                Walkabout.Pause(false);
            }
        }

        private void Fail(string error)
        {
            _error = error;
            _card?.Set(Strings.Get("title.failed"), error);
        }

        private Hud _hud;
        private HudState _hudState;
        private GameObject _hudFace;

        /// <summary>A location's name as the player knows it: its map's own name (Knock, not the shelter under it), else the
        /// world map's.</summary>
        private static string PlaceName(string location) => SecondFace.Core.World.Here.Name(location);
        private float _hudNext;

        /// <summary>The HUD over the walkabout (P5.3b): the compass turns with the camera, the clock is the world's.</summary>
        public Hud Hud => _hud;
        /// <summary>What the HUD shows now (tests read the party strip from it).</summary>
        public HudState HudState => _hudState;

        private void UpdateHud()
        {
            if (UI == null || Walkabout == null || Walkabout.Walker == null || Stage == null) return;
            if (_hud == null)
            {
                _hud = new Hud(UI);
                _hud.Actions(OpenNotebook, () => OpenMap(), () => OpenPack(), () => Walkabout.OpenCamp(), () => Walkabout.ToggleSneak());
                _hud.Menu(() => OpenPause());
                _hud.MemberTapped += who => OpenCharacter(who);
                _hud.ObjectiveTapped += () => OpenNotebook(SecondFace.Core.World.Notebook.Tracked(Walkabout.Game, Registry.Quests));
                UI.StackChanged += () =>
                {
                    _hudNext = 0f;   // a quest tracked in the notebook, or one a conversation began, shows at once
                    if (UI.Top == null && Walkabout != null) Walkabout.PagesClosed();
                };
                foreach (var text in _early) _hud.Place.Tell(text);
                _early.Clear();
                _hudState = new HudState { Place = "", Party = { new HudMember { Name = Strings.Get("hud.you"), Hp = 1, MaxHp = 1, Leader = true } } };
            }
            TickTips();
            var walk = UI.Top == null && !Walkabout.Busy && Time.timeScale > 0f;
            _hud.Place.Tick(Time.unscaledDeltaTime, walk && (_tip == null || _tip.Showing == null));
            _hud.Bark.Tick(Time.unscaledDeltaTime, Stage.Camera, walk);
            _hud.Root.style.display = Tour != null ? UnityEngine.UIElements.DisplayStyle.None : UnityEngine.UIElements.DisplayStyle.Flex;
            var cam = Stage.Camera;
            if (cam != null)
            {
                var f = cam.transform.forward;   // north is +z
                if (f.x * f.x + f.z * f.z > 1e-4f) _hud.Heading(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
            }
            var fighting = Walkabout.Combat != null && (Walkabout.Combat.Active || Walkabout.Combat.HudUp);
            if (fighting != _hud.Fight) _hud.Fighting(fighting);
            if (Walkabout.Watch != null) _hud.Watched(Walkabout.Walker.Sneaking, Walkabout.Watch.Highest);
            if (Time.unscaledTime < _hudNext || Stage.Clock == null) return;
            _hudNext = Time.unscaledTime + 1f;
            var minutes = Stage.Clock.Minutes;
            _hudState.Day = Stage.Clock.Day;
            // the tracked quest's next objective (the walkabout's own game: conversations can start the content's quests)
            var g = Walkabout.Game;
            // the place the player is in, by its own map's name (it read "Shale" everywhere, Knock's square included, T35)
            _hudState.Place = SecondFace.Core.World.Here.Walked(g);
            // the player's own face in the party strip (a letter stood there, T36), drawn once a walker
            var me = Walkabout.Walker.gameObject;
            if (_hudFace != me && _hudState.Party.Count > 0) { _hudFace = me; _hudState.Party[0].Portrait = Play.FacePictures.Of(me); }
            Members(g);
            var tracked = SecondFace.Core.World.Notebook.Tracked(g, Registry.Quests);
            var page = tracked == null ? null : SecondFace.Core.World.Notebook.Quests(g, Registry.Quests).Find(e => e.Id == tracked);
            _hudState.Quest = page?.Title;
            var next = SecondFace.Core.World.Notebook.Next(page);
            _hudState.Objective = next?.Text;
            _hudState.Waits = Wayfinder.Waits(Walkabout, next?.At) is { } rest
                ? Strings.Get(rest.Asleep ? "hud.asleep" : "hud.away", $"{(int)rest.Until:00}:{(int)System.Math.Round(rest.Until * 60 % 60):00}") : null;
            var aim = Wayfinder.Place(Walkabout, next?.At);
            _hudState.Where = aim == null || aim == g.LocationId ? null : PlaceName(aim);
            _hudState.Bearing = Wayfinder.Bearing(Walkabout, next?.At);
            _hudState.Mark = Wayfinder.Marked(Walkabout);
            _hudState.Clock = $"{(int)(minutes % 1440 / 60):00}:{(int)(minutes % 60):00}";
            _hud.Show(_hudState);
        }

        // ---- the one-time tips (P12, Core Tips) ----------------------------------------------------------------------

        private readonly System.Collections.Generic.List<string> _early = new();
        private TipCard _tip;
        private float _tipNext, _tipAt;
        private UIScreen _tipOver;
        private bool _tipFight;
        private double _walked, _turned;
        private Vector3 _walkedFrom;
        private float _turnedFrom;
        private bool _walkedBegun;
        /// <summary>The card the tips are shown on (tests read it).</summary>
        public TipCard Tip => _tip;

        /// <summary>Tells the player how a thing is done the first time it can be: one line at a time, kept as told with the
        /// settings; none while they are off, under a page or a question, or while the world waits.</summary>
        private void TickTips()
        {
            if (Session?.Settings == null || Tour != null) return;
            var at = WorldOrigin.ToWorld(Walkabout.Walker.transform.position);   // (the origin moves; the world's own terms do not)
            var yaw = Walkabout.Rig != null ? Walkabout.Rig.Yaw : 0f;
            if (_walkedBegun)
            {
                var step = Vector3.Distance(at, _walkedFrom);
                if (step < 5f) _walked += step;   // (a journey or a move is not a walk)
                _turned += Mathf.Abs(Mathf.DeltaAngle(_turnedFrom, yaw));
            }
            _walkedBegun = true; _walkedFrom = at; _turnedFrom = yaw;
            if (!Session.Settings.Tips || Walkabout.Telling) { _tip?.Hide(); return; }   // (none over the closing pages: nothing is left there to learn)
            var talk = Walkabout.Conversation != null && Walkabout.Conversation.IsOpen ? Walkabout.Conversation : null;
            var fight = Walkabout.Combat != null && Walkabout.Combat.Active;
            var open = UI.Top != null;
            var line = _hud.LongNote && !open && !fight && talk == null;   // (a long line stands where a tip on the walk would)
            if (_tip != null && _tip.Showing != null)
            {
                if (UI.Top == _tipOver && fight == _tipFight && !line) return;
                // (a page opened or closed, a fight began or a long line came to where it stands: it is of what went before, and in the way; told again if there was no time to read it)
                if (Time.unscaledTime - _tipAt < SecondFace.Core.World.Tips.Read) { var cut = _tip.Showing; Session.Change(s => s.TipsTold.Remove(cut)); }
                _tip.Hide();
                return;
            }
            if (Time.unscaledTime < _tipNext || Time.timeScale <= 0f || Walkabout.Game == null) return;
            _tipNext = Time.unscaledTime + 0.5f;
            var facts = new SecondFace.Core.World.TipFacts
            {
                Game = Walkabout.Game, Walked = _walked, Turned = _turned, Sneaking = Walkabout.Walker.Sneaking,
                Free = !open && !fight && !Walkabout.Busy && _hud.Place.Showing == null && !line,
                Check = talk != null && talk.Checks,
                Turn = fight && !open && Walkabout.Combat.PlayersTurn,
            };
            var told = Session.Settings.TipsTold;
            var had = told.Count;
            var id = SecondFace.Core.World.Tips.Next(facts, told);
            if (id != null) told.Add(id);
            if (told.Count != had) Session.Change(s => s.TipsTold = new System.Collections.Generic.List<string>(told));
            if (id == null) return;
            if (_tip == null) { _tip = new TipCard(UI); _tip.Gone += () => _tipNext = Time.unscaledTime + SecondFace.Core.World.Tips.Gap; }
            _tip.Show(id, talk != null, fight);
            _tipOver = UI.Top; _tipFight = fight; _tipAt = Time.unscaledTime;
        }

        /// <summary>The party strip: the player, then each companion travelling with them (their portrait once their body
        /// stands, else their initial; their name; their health from their own sheet).</summary>
        private void Members(GameState g)
        {
            var party = _hudState.Party;
            if (party.Count == 0) return;
            var pc = g.Pc.Sheet;
            party[0].Hp = pc.Hp;
            party[0].MaxHp = System.Math.Max(1, SecondFace.Core.Stats.Sheet.Derived(pc).MaxHp);
            party[0].Mark = SecondFace.Core.Stats.SheetDraft.Waiting(pc);
            var ids = new System.Collections.Generic.List<string>();
            foreach (var id in g.World.Party) if (Registry.Npcs.ContainsKey(id)) ids.Add(id);
            while (party.Count > ids.Count + 1) party.RemoveAt(party.Count - 1);
            for (var i = 0; i < ids.Count; i++)
            {
                if (party.Count <= i + 1) party.Add(new HudMember());
                var m = party[i + 1];
                var id = ids[i];
                var def = Registry.Npcs[id];
                var save = SecondFace.Core.Npc.Party.Save(g, id);
                m.Leader = false;
                m.Name = !string.IsNullOrEmpty(def.Name) ? def.Name : Content?.Entry("npcs", id)?["name"]?.ToString() ?? id;
                m.Hp = save.Sheet != null ? save.Sheet.Hp : 1;
                m.MaxHp = save.Sheet != null ? System.Math.Max(1, SecondFace.Core.Stats.Sheet.Derived(save.Sheet).MaxHp) : 1;
                // (drawn once for each body: a portrait is cached by the body it is of)
                var body = Walkabout.Party != null ? Walkabout.Party.Of(id) : null;
                m.Portrait = body != null ? Play.FacePictures.Of(body.gameObject) : null;
            }
        }

        /// <summary>Opens the notebook over the walkabout's game, at a quest if given.</summary>
        public NotebookScreen OpenNotebook(string quest)
        {
            if (UI == null || Walkabout == null) return null;
            if (UI.Top is NotebookScreen open) return open;
            var book = NotebookScreen.FromContent(Walkabout.Game, Walkabout.Quests, Walkabout.Concluded).At("quests", quest);
            book.Tried = Walkabout.Spent;
            return UI.Open(book);
        }

        private void OpenNotebook() => OpenNotebook(null);

        /// <summary>Opens the character's pages: the player's, or at whoever of the party was tapped (they follow the player in the
        /// strip's order). Not in a fight: what a level gives is chosen when there is time to.</summary>
        public CharacterScreen OpenCharacter(int person = 0)
        {
            if (UI == null || Walkabout == null || Walkabout.Combat != null && Walkabout.Combat.Active) return null;
            if (UI.Top is CharacterScreen open) return open;
            var g = Walkabout.Game;
            var people = new System.Collections.Generic.List<CharacterPage> { new() { Id = "you", Name = Strings.Get("hud.you"), Sheet = g.Pc.Sheet, Chooses = true } };
            foreach (var id in g.World.Party)
                if (Registry.Npcs.TryGetValue(id, out var def))
                    people.Add(new CharacterPage { Id = id, Name = !string.IsNullOrEmpty(def.Name) ? def.Name : id, Sheet = SecondFace.Core.Npc.Party.Save(g, id).Sheet });
            return UI.Open(new CharacterScreen(people, person, () => _hudNext = 0f));
        }

        /// <summary>Opens the pack over the walkabout: the walker's kit, the live figure in the player's body.</summary>
        public PackScreen OpenPack()
        {
            if (UI == null || Walkabout == null || Stage == null) return null;
            if (UI.Top is PackScreen open) return open;
            var assets = Stage.Assets;
            var look = SecondFace.Game.People.PlayerBody.Look(Walkabout.Game.Pc);
            return UI.Open(new PackScreen(new PackModel
            {
                Game = Walkabout.Game, Body = SecondFace.Game.People.PlayerBody.Base(look, assets.PlayerF, assets.PlayerM, assets.Rocketbox),
                Idle = assets.Locomotion, Fit = look.Body, Look = look,
                Drop = Walkabout.Walker != null ? (i, n) => Walkabout.Drop(i, n) != null : null,
                Read = (tree, name) => Walkabout.OpenTree(tree, name) != null,
            }));
        }

        /// <summary>Opens the world map over the walkabout: the places its game knows, the walker where they stand, the
        /// quickest journeys from the place they are nearest.</summary>
        public MapScreen OpenMap()
        {
            var layout = Stage?.World?.Layout;
            if (UI == null || Walkabout == null || Walkabout.Walker == null || layout == null) return null;
            if (UI.Top is MapScreen open) return open;
            var g = Walkabout.Game;
            var at = WorldOrigin.ToWorld(Walkabout.Walker.transform.position);   // (the map is the world's)
            // (at a stop on the road the player is at no place: journeys are reckoned from that point of the way)
            var stop = Walkabout.Road != null ? Walkabout.Road.Stop : null;
            var here = stop != null ? null : Nearest().Id;
            var from = stop != null ? stop.Map : here;
            // what the player has walked to, been told of, or made out from the way (Core Journey)
            var known = new System.Collections.Generic.HashSet<string>();
            foreach (var id in layout.Places.Keys) if (Journey.Known(g, id)) known.Add(id);
            if (here != null) known.Add(here);
            var face = Walkabout.Walker.transform.forward;
            var hour = Stage.Clock != null ? Stage.Clock.Hour : 8.0;
            return UI.Open(new MapScreen(new MapModel
            {
                Sheet = Interface != null ? Interface.WorldMap : null,
                Layout = layout,
                Known = known,
                Here = here,
                Aim = Wayfinder.Place(Walkabout, SecondFace.Core.World.Notebook.Next(SecondFace.Core.World.Notebook.Quests(g, Registry.Quests).Find(e => e.Id == SecondFace.Core.World.Notebook.Tracked(g, Registry.Quests)))?.At),
                Player = new Vector2(at.x, at.z),
                Heading = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg,
                Plan = to => Journey.Plan(g, Registry.WorldMap, layout, from, to, hour),
                Travel = to => TravelTo(from, to),
                Held = () => Held(from),
                Mark = g.Mark is { Length: 2 } m ? new Vector2(m[0], m[1]) : null,
                Marked = to => { Walkabout.Game.Mark = to is { } t ? new[] { t.x, t.y } : null; _hudNext = 0f; },
            }));
        }

        /// <summary>Why nobody sets out from here now (null: they can).</summary>
        private string Held(string here)
        {
            if (Walkabout.Busy) return Strings.Get("travel.busy");
            if (here == Play.Walkabout.StartPlace && !Walkabout.Snapshot().Flags.ContainsKey("kn_free_to_leave")) return Strings.Get("travel.not_yet");
            return Walkabout.Laden ? Strings.Get("travel.laden") : null;
        }

        /// <summary>Sets out for a known place from the map (P7: the journey as a card while the world streams in, not a
        /// load): the hours pass, the walker is set down at the place's spawn. Not out of the opening's home before the
        /// story lets the player go (the stranger's road waits for them); leaving it so is leaving by the toll road.</summary>
        public void TravelTo(string here, string to)
        {
            var layout = Stage?.World?.Layout;
            if (Walkabout == null || layout == null || to == null || to == here) return;
            var g = Walkabout.Snapshot();
            if (Held(here) is { } why) { _hud?.Note(why, 4000); return; }
            var trip = Journey.Plan(g, Registry.WorldMap, layout, here, to, Clock.HourOf(g.Minutes));
            if (trip == null) { _hud?.Note(Strings.Get("map.no_way")); return; }
            // (the road out of the opening's home is the story's; and a journey is broken off at most once)
            var quiet = here == Play.Walkabout.StartPlace || Journey.Stopped(g) != null;
            if (here == Play.Walkabout.StartPlace) g.Flags["c9_left"] = true;
            SetOut(g, to, rng => Journey.Go(g, Registry.WorldMap, to, trip, rng, Walkabout.Quests, quiet));
        }

        /// <summary>On from where a journey broke off (the question at a stop on the road, Core <see cref="Journey.Ask"/>).</summary>
        public void GoOn()
        {
            if (Walkabout == null || Walkabout.Game == null || Walkabout.Busy) return;
            var g = Walkabout.Snapshot();
            if (Journey.Stopped(g) is not { } stop) return;
            SetOut(g, stop.To, rng => Journey.GoOn(g, Registry.WorldMap, rng, Walkabout.Quests));
        }

        /// <summary>Makes a journey and sets the player down where it came to: at its end, or at the point of the road where
        /// someone wants them. What was seen and met on the way is told once they stand there.</summary>
        private void SetOut(GameState g, string to, System.Func<SecondFace.Core.Rng, JourneyResult> walk)
        {
            var rng = new SecondFace.Core.Rng(g.RngState != 0 ? g.RngState : 1u);
            Walkabout.LeaveRuin();
            var r = walk(rng);
            _told.Clear();
            for (; r != null; r = Journey.GoOn(g, Registry.WorldMap, rng, Walkabout.Quests))
            {
                foreach (var d in r.Seen) _told.Add(Strings.Get("road.made_out", Play.RoadStops.PlaceName(d.Id), Mathf.Max(1, Mathf.RoundToInt((float)d.Km))));
                _told.AddRange(r.Passed);
                if (r.Foraged.Count > 0) _told.Add(Strings.Get("road.foraged", string.Join(", ", System.Linq.Enumerable.Select(r.Foraged, f => f.Value > 1 ? $"{ItemName(f.Key)} ×{f.Value}" : ItemName(f.Key)))));
                if (r.Stop == null) break;
                g.Spot = Play.RoadStops.Spot(Stage != null ? Stage.World : null, r.Stop);
                if (g.Spot != null) break;   // (no dry ground by that road to stand on: the journey goes on)
                g.World.RoadSeen.Remove(r.Stop.Encounter);   // (and nobody was met there: what happens once is still to come)
            }
            g.RngState = rng.State;
            UI?.CloseAll();
            Begin(g);
            _card?.Set(Strings.Get("travel.on_the_road", Play.RoadStops.PlaceName(to)).ToUpperInvariant());
        }

        private readonly System.Collections.Generic.List<string> _told = new();
        private static string ItemName(string id) => Core.Inventory.Items.Has(id) ? Core.Inventory.Items.Def(id).Name : id;

        /// <summary>What the way showed, read as a page once the player stands (nothing when it showed nothing).</summary>
        private void TellTheWay()
        {
            if (_told.Count == 0 || Walkabout == null) return;
            Journey.Tell(_told, Strings.Get("road.next"), Strings.Get("road.last"));
            _told.Clear();
            Walkabout.OpenTree(Journey.Page, "");
        }

        private void LateUpdate()
        {
            Watch();
            if (Tour != null) _lastTour = Tour.Report() ?? _lastTour;
            // (the emulated phone's way round the country: begun by F4, over when it has gone round)
            if (MeasureTour.Asked && (Tour != null ? Tour.WentRound : Walkabout != null && Walkabout.Walker != null && Walkabout.Placed && UnityEngine.InputSystem.Keyboard.current is { } keys && (keys.f4Key.isPressed || keys.f4Key.wasPressedThisFrame))) ToggleTour();
            UpdateHud();
            // the card stays over the world while a game's ground comes in
            if (_card == null || !_card.IsOpen || !_awaitingSetDown || Stage == null) return;
            _card.Set((string.IsNullOrEmpty(Stage.Status) ? Strings.Get("title.setting_down") : Stage.Status).ToUpperInvariant());
        }

        private GUIStyle _style;

        private void OnGUI()
        {
            if (UI != null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.045f), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _style.normal.textColor = new Color(0.93f, 0.86f, 0.70f);
            if (_error != null) { GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "CONTENT FAILED\n" + _error, _style); return; }
            if (Walkabout == null) { GUI.Label(new Rect(0, 0, Screen.width, Screen.height), _status, _style); return; }
            if (Walkabout.Walker != null || Tour != null) return;
            // the title card stays over the world while it comes in
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), _status + "\n" + (Stage.Status ?? "setting the walker down…"), _style);
        }
    }
}
