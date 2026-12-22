using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Save;
using SecondFace.Core.Sound;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.Sound
{
    /// <summary>
    /// What the player hears (DESIGN_UNITY §7). The rules are Core's (<see cref="Soundscape"/>, <see cref="Score"/>,
    /// <see cref="Passing"/> over the table in content/world/sound.ts); this plays them: the beds eased from one place, hour
    /// and weather into the next, the sounds that pass, the props that hum and burn, the score, the fight and the interface.
    /// The ears are at the player's head and turn with the camera, so what is on the left of the screen is on the left.
    /// It only ever reads the game: nothing moves, waits or rolls for a sound, and with no recordings the game is silent
    /// and otherwise the same.
    /// </summary>
    public sealed class SoundService : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The service there is (null: a test, or a build without recordings).</summary>
        public static SoundService Now { get; private set; }

        public SoundSet Set;
        public SoundsDef Def;
        /// <summary>The settings as they stand (null: full volume).</summary>
        public Func<Settings> Settings;
        public Walkabout Walkabout;
        public WorldStage Stage;
        public UIService UI;
        /// <summary>The title is open.</summary>
        public Func<bool> Title;

        /// <summary>One-shots at once, the phone's own limit well above it: past this the quietest gives way.</summary>
        public const int Voices = 20;
        /// <summary>Props heard at once.</summary>
        public const int MostLoops = 6;
        /// <summary>How long one bed takes to give way to another, s.</summary>
        public const float BedEase = 2.5f;

        private sealed class Bed { public AudioSource Source; public AudioLowPassFilter Dull; public float Want, Is; public bool Asked; }
        private sealed class Loop { public AudioSource Source; public AudioLowPassFilter Wall; public Vector3 At; public PropSoundDef Def; public string Key; public float Is; public bool Behind; }

        private readonly Dictionary<string, Bed> _beds = new();
        private readonly List<AudioSource> _shots = new();
        private readonly Dictionary<string, Loop> _loops = new();
        private readonly Queue<(AudioSource, AudioLowPassFilter)> _spare = new();
        private AudioSource _flat, _musicA, _musicB;
        private string _playing;
        private float _fade = 3f, _bus, _music, _ambience, _effects;
        private Transform _ears;
        private AudioReverbZone _echo;
        private Score _score;
        private Passing _passing;
        private readonly Passing _pick = new(Environment.TickCount);
        private Mix _mix = new();
        private float _nextLook, _nextLoops, _nextWall;
        private int _screens;
        private string _top;
        /// <summary>What was heard last (tests and the debug overlay).</summary>
        public Mix Mixed => _mix;
        public string Playing => _playing;
        public string Last { get; private set; }
        public Ear Ear { get; private set; }

        public static SoundService Create(Transform parent, SoundSet set, SoundsDef def, int seed)
        {
            if (set == null || def == null) return null;
            var s = new GameObject("Sound").AddComponent<SoundService>();
            s.transform.SetParent(parent, false);
            s.Set = set; s.Def = def;
            s.Begin(seed);
            return s;
        }

        private void Begin(int seed)
        {
            Now = this;
            // one pair of ears: the camera's own give way to the player's
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None)) l.enabled = false;
            _ears = new GameObject("Ears").transform;
            _ears.SetParent(transform, false);
            _ears.gameObject.AddComponent<AudioListener>();
            _echo = _ears.gameObject.AddComponent<AudioReverbZone>();
            _echo.minDistance = 40f; _echo.maxDistance = 60f;
            _echo.enabled = false;
            _flat = Source("Interface", 0f);
            _musicA = Source("Music", 0f); _musicB = Source("Music", 0f);
            _musicA.priority = _musicB.priority = 0;
            for (var i = 0; i < Voices; i++) _shots.Add(Source("Voice", 1f));
            _score = new Score(seed, name => { var c = Set.One(name); return c != null ? c.length : 0; });
            _passing = new Passing(seed);
            gameObject.AddComponent<Footfalls>().Service = this;
            WorldOrigin.Hold(this);
        }

        private void OnDestroy()
        {
            WorldOrigin.Release(this);
            if (UI != null) UI.StackChanged -= Screens;
            if (Now == this) Now = null;
        }

        /// <summary>Hears the interface: every button's tap, every page that opens and closes.</summary>
        public void Listen(UIService ui)
        {
            UI = ui;
            if (ui == null) return;
            _screens = ui.Stack.Count;
            ui.StackChanged += Screens;
            ui.Root.RegisterCallback<ClickEvent>(e => { if (ButtonOf(e.target as VisualElement) is { } b) Moment(b.name == "menu-back" ? "back" : "tap"); }, TrickleDown.TrickleDown);
        }

        private static Button ButtonOf(VisualElement e) => e as Button ?? e?.GetFirstAncestorOfType<Button>();

        private void Screens()
        {
            var n = UI.Stack.Count;
            if (n > _screens) { _top = Turned(UI.Top); if (_top != null) Moment(_top); }
            else if (n < _screens && _top != null) { Moment(_top == "crate_open" ? "crate_close" : _top == "page" ? "page" : "close"); _top = Turned(UI.Top); }
            _screens = n;
        }

        /// <summary>What opening a page sounds like: a lid, a leaf of the notebook, a tap (null: nothing).</summary>
        private static string Turned(UIScreen s) => s switch
        {
            null or TitleCard or TitleScreen or PhotoScreen or DialoguePanel => null,
            LootScreen => "crate_open",
            NotebookScreen or MapScreen => "page",
            _ => "open",
        };

        // ---- what changed for the player since the last look: a quest, a level, money, what they wear

        private GameState _of;
        private int _quests, _level, _tolls, _items, _worn;

        /// <summary>Watches the game itself, so nothing in it has to say it made a sound. A loaded game is no change.</summary>
        private void Changes()
        {
            var g = Walkabout != null ? Walkabout.Game : null;
            if (g == null) { _of = null; return; }
            int quests = 0, items = 0, worn = 17;
            foreach (var q in g.World.Quests.Values) quests += 1 + q.Log.Count + q.Done.Count + (q.Status == "active" ? 0 : 1000);
            foreach (var i in g.Pc.Inventory.Items) items += i.Qty;
            foreach (var e in g.Pc.Inventory.Equipped) if (e.Value != null) worn = worn * 31 + (e.Key + e.Value.Def).GetHashCode();
            var (level, tolls) = (g.Pc.Sheet.Level, g.Pc.Inventory.Tolls);
            if (ReferenceEquals(g, _of))
            {
                if (level > _level) Moment("level");
                else if (quests != _quests) Moment(quests - _quests >= 1000 ? "lead" : "quest");
                else if (tolls != _tolls) Moment("coins");
                else if (worn != _worn) Moment("wear");
                else if (items > _items) Moment("pickup");
            }
            _of = g; (_quests, _level, _tolls, _items, _worn) = (quests, level, tolls, items, worn);
        }

        private AudioSource Source(string name, float spatial)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial;
            s.dopplerLevel = 0f;
            s.spread = 40f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 3f; s.maxDistance = 60f;
            if (spatial <= 0f) s.reverbZoneMix = 0f;
            return s;
        }

        public void OnRebase(Vector3 d)
        {
            _ears.position += d;
            foreach (var s in _shots) s.transform.position += d;
            foreach (var l in _loops.Values) { l.At += d; l.Source.transform.position = l.At; }
        }

        // ---- the mix, frame by frame

        /// <summary>A setting's gain: the ear hears in powers, so half way along the slider is half as loud.</summary>
        public static float Gain(float setting) => setting <= 0f ? 0f : Mathf.Pow(10f, Mathf.Lerp(-36f, 0f, Mathf.Clamp01(setting)) / 20f);

        private void Update()
        {
            var dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            Place();
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + 0.25f;
                Ear = Listening();
                _mix = Soundscape.For(Def, Ear);
                _score.Want(_mix.Music, Ear.Mood is "title" or "fight" or "tense");
                Reverb(_mix.Echo);
                Changes();
            }
            var s = Settings?.Invoke();
            _bus = s != null ? Gain(s.Volume) : 1f;
            var ease = 1f - Mathf.Exp(-dt / 0.6f);
            _music = Mathf.Lerp(_music, (s != null ? Gain(s.MusicVolume) : 1f) * (float)_mix.MusicGain, ease);
            _ambience = Mathf.Lerp(_ambience, (s != null ? Gain(s.AmbienceVolume) : 1f) * (float)_mix.AmbienceGain, ease);
            _effects = (s != null ? Gain(s.EffectsVolume) : 1f) * (float)_mix.EffectsGain;
            Beds(dt);
            Music(dt);
            Loops(dt);
            if (_ambience * _bus > 0.001f) foreach (var name in _passing.Tick(dt, _mix.Spots)) Pass(name);
        }

        /// <summary>The ears where the player stands (the camera's place while there is nobody).</summary>
        private void Place()
        {
            var cam = Stage != null && Stage.Camera != null ? Stage.Camera.transform : Camera.main != null ? Camera.main.transform : null;
            var w = Walkabout != null && !Walkabout.Telling ? Walkabout.Walker : null;
            var acting = Walkabout != null && Walkabout.Combat != null && Walkabout.Combat.Battle?.Current is { } u && cam != null ? Body(u) : null;
            if (w != null) _ears.position = (acting != null ? Vector3.Lerp(w.transform.position, acting.position, 0.5f) : w.transform.position) + Vector3.up * 1.6f;
            else if (cam != null) _ears.position = cam.position;
            if (cam != null) _ears.rotation = Quaternion.Euler(0f, cam.eulerAngles.y, 0f);
        }

        private Ear Listening()
        {
            var e = new Ear { Hour = 12, Mood = "explore", Weather = WeatherKind.Clear };
            if (Title != null && Title()) { e.Mood = "title"; }
            else if (Walkabout != null && Walkabout.Combat != null && Walkabout.Combat.Active) e.Mood = "fight";
            else if (Walkabout != null && (Walkabout.Telling || Walkabout.Conversation != null && Walkabout.Conversation.IsOpen)) e.Mood = "talk";
            else if (UI != null && UI.Top != null && !(UI.Top is TitleCard)) e.Mood = "menu";
            else if (Walkabout != null && Walkabout.Watch != null && Walkabout.Walker != null && Walkabout.Walker.Sneaking && Walkabout.Watch.Highest > 0.5) e.Mood = "tense";
            if (Stage == null || Stage.World == null || !Stage.World.Ready) return e;
            var at = Stage.World.FocusWorld;
            var biome = Stage.World.Control.Sample(at.x, at.z).Biome;
            var biomes = Stage.World.Layout.Biomes;
            e.Region = biomes != null && biome >= 0 && biome < biomes.Length ? biomes[biome] : null;
            if (Stage.Clock != null)
            {
                e.Hour = Stage.Clock.Hour;
                if (e.Region != null) e.Weather = Weather.For(e.Region, Stage.Clock.Day, Stage.Clock.Seed);
            }
            if (Stage.Sky != null)
            {
                if (Stage.Sky.Force is { } forced) e.Weather = forced;
                var l = Stage.Sky.Look;
                e.Force = l == null ? 0 : e.Weather switch
                {
                    WeatherKind.Rain => l.Rain, WeatherKind.Snow => l.Snow, WeatherKind.Dust => l.Dust / 2, WeatherKind.Storm => l.Dust / 3,
                    WeatherKind.Clear => 0, _ => 1,
                };
            }
            var here = Walkabout == null ? null : Walkabout.Telling ? Walkabout.Closing.Place : Walkabout.Here();
            if (here != null && here.Contains(at.x, at.z, 12f))
            {
                e.Map = string.IsNullOrEmpty(here.Map) ? here.Id : here.Map;
                var room = Room(here.Id);
                e.Inside = room != null;
                // under the ground is a place of its own (a shelter beneath its mouth)
                if (room != null && room.Underground && Below(here.Id) is { } below) e.Map = below;
                if (Registry.Maps.TryGetValue(e.Map, out var map)) { e.Settlement = map.Settlement; e.Inside |= map.Interior == true; }
                e.Company = e.Inside && Walkabout.People != null && Near(Walkabout.People.StandingPeople, 7f) >= 4;
            }
            return e;
        }

        private PlaceBuilding Room(string place)
        {
            var go = Stage.Streamer != null && Stage.Streamer.PlaceSpawner != null ? Stage.Streamer.PlaceSpawner.Instance(place) : null;
            return go != null && go.TryGetComponent<PlaceInteriors>(out var i) ? i.Inside : null;
        }

        /// <summary>The map under a place's ground (its markers carry the map they come from).</summary>
        private string Below(string place)
        {
            var go = Stage.Streamer.PlaceSpawner.Instance(place);
            var y = _ears.position.y - 1.6f;
            string best = null; var d = float.MaxValue;
            foreach (var m in go.GetComponentsInChildren<PlaceMarker>())
            {
                if (string.IsNullOrEmpty(m.Map) || Mathf.Abs(m.transform.position.y - y) > 2.5f) continue;
                var to = (m.transform.position - _ears.position).sqrMagnitude;
                if (to < d) { d = to; best = m.Map; }
            }
            return best;
        }

        private int Near(IEnumerable<Townsperson> people, float within)
        {
            var n = 0;
            foreach (var p in people) if ((p.transform.position - _ears.position).sqrMagnitude < within * within) n++;
            return n;
        }

        private void Reverb(string echo)
        {
            var preset = echo switch { "room" => AudioReverbPreset.Room, "hall" => AudioReverbPreset.Hallway, "cave" => AudioReverbPreset.Cave, _ => AudioReverbPreset.Off };
            if (_echo.reverbPreset != preset) _echo.reverbPreset = preset;
            _echo.enabled = preset != AudioReverbPreset.Off;
        }

        private void Beds(float dt)
        {
            foreach (var b in _beds.Values) b.Want = 0f;
            foreach (var kv in _mix.Beds)
            {
                if (!_beds.TryGetValue(kv.Key, out var b))
                {
                    var clip = Set.One(kv.Key);
                    if (clip == null) continue;
                    var (src, dull) = _spare.Count > 0 ? _spare.Dequeue() : (Source("Bed", 0f), null);
                    dull ??= src.gameObject.AddComponent<AudioLowPassFilter>();
                    src.spatialBlend = 0f; src.reverbZoneMix = 0f; src.loop = true; src.priority = 32; src.clip = clip; src.volume = 0f; src.pitch = 1f;
                    _beds[kv.Key] = b = new Bed { Source = src, Dull = dull };
                }
                b.Want = (float)kv.Value;
            }
            foreach (var kv in _beds.ToList())
            {
                var b = kv.Value;
                if (Ready(b.Source.clip, ref b.Asked) && !b.Source.isPlaying && b.Want > 0f)
                {
                    b.Source.time = UnityEngine.Random.Range(0f, b.Source.clip.length * 0.9f);   // (never the same first seconds of the wind)
                    b.Source.Play();
                }
                b.Is = Mathf.MoveTowards(b.Is, b.Want, dt / BedEase);
                b.Source.volume = b.Is * _ambience * _bus;
                b.Dull.enabled = _mix.Dull != null;
                if (_mix.Dull is { } hz) b.Dull.cutoffFrequency = (float)hz;
                if (b.Want > 0f || b.Is > 0f) continue;
                Let(b.Source);
                _spare.Enqueue((b.Source, b.Dull));
                _beds.Remove(kv.Key);
            }
        }

        /// <summary>A long recording is brought in off the main thread the first time it is wanted.</summary>
        private static bool Ready(AudioClip c, ref bool asked)
        {
            if (c == null) return false;
            if (c.loadState == AudioDataLoadState.Loaded) return true;
            if (!asked) { asked = true; c.LoadAudioData(); }
            return false;
        }

        private static void Let(AudioSource s)
        {
            s.Stop();
            var c = s.clip;
            s.clip = null;
            if (c != null && !c.preloadAudioData) c.UnloadAudioData();
        }

        private bool _askedMusic;
        private void Music(float dt)
        {
            _score.Tick(dt);
            if (_score.Now != _playing)
            {
                (_musicA, _musicB) = (_musicB, _musicA);
                if (_musicA.clip != null) Let(_musicA);
                _playing = _score.Now;
                _fade = Mathf.Max(0.05f, (float)_score.Fade);
                _askedMusic = false;
                _musicA.clip = _playing != null ? Set.One(_playing) : null;
                _musicA.volume = 0f;
            }
            if (_musicA.clip != null && !_musicA.isPlaying && Ready(_musicA.clip, ref _askedMusic) && _score.At < _musicA.clip.length - 0.2f)
            {
                _musicA.time = (float)_score.At;
                _musicA.Play();
            }
            var full = _music * _bus;
            _musicA.volume = _musicA.isPlaying ? Mathf.MoveTowards(_musicA.volume, full, dt / _fade) : 0f;
            if (_musicA.volume > full) _musicA.volume = full;
            if (_musicB.clip == null) return;
            _musicB.volume = Mathf.MoveTowards(_musicB.volume, 0f, dt / _fade);
            if (_musicB.volume <= 0f) Let(_musicB);
        }

        // ---- the world's own sounds

        /// <summary>A sound that passes: somewhere out of sight round the ears, further than a stone's throw.</summary>
        private void Pass(string name)
        {
            var a = UnityEngine.Random.value * Mathf.PI * 2f;
            var r = UnityEngine.Random.Range(14f, 38f);
            Play(name, _ears.position + new Vector3(Mathf.Cos(a) * r, UnityEngine.Random.Range(0f, 6f), Mathf.Sin(a) * r), 0.8f, 12f, 90f, _ambience, 160, 0.06f);
        }

        /// <summary>The props that burn, hum and turn: the nearest few of the places standing, each through its own walls.</summary>
        private void Loops(float dt)
        {
            if (Time.unscaledTime >= _nextLoops)
            {
                _nextLoops = Time.unscaledTime + 1f;
                var want = new List<(float D, string Key, Vector3 At, PropSoundDef Def)>();
                var night = Soundscape.DayShare(Ear.Hour) < 0.5;
                var spawner = Stage != null && Stage.Streamer != null ? Stage.Streamer.PlaceSpawner : null;
                if (spawner != null && Walkabout != null && Walkabout.Walker != null)
                    foreach (var (id, place) in spawner.Standing())
                    {
                        if (place == null || (place.transform.position - _ears.position).sqrMagnitude > 200f * 200f) continue;
                        var info = Stage.World.Layout.Places.TryGetValue(id, out var pi) ? pi : null;
                        var mapId = info != null && !string.IsNullOrEmpty(info.Map) ? info.Map : id;
                        if (!Registry.Maps.TryGetValue(mapId, out var map) || map.Props == null) continue;
                        for (var i = 0; i < map.Props.Count; i++)
                        {
                            var p = map.Props[i];
                            if (!Def.Props.TryGetValue(p.Kind, out var d) || d.Night && !night) continue;
                            var (x, z) = PlacePlan.TileCentre(map, p.X, p.Y);
                            var at = place.transform.TransformPoint(new Vector3(x, 0.8f, z));
                            var far = (at - _ears.position).magnitude;
                            if (far < d.Reach * 1.5f) want.Add((far / (float)d.Reach, $"{id}/{i}", at, d));
                        }
                    }
                var kept = want.OrderBy(w => w.D).Take(MostLoops).ToDictionary(w => w.Key);
                foreach (var l in _loops.Values) l.Def = kept.TryGetValue(l.Key, out var k) ? k.Def : null;
                foreach (var w in kept.Values)
                {
                    if (_loops.ContainsKey(w.Key) || Set.One(w.Def.Loop) is not { } clip) continue;
                    var (src, wall) = _spare.Count > 0 ? _spare.Dequeue() : (Source("Loop", 1f), null);
                    wall ??= src.gameObject.AddComponent<AudioLowPassFilter>();
                    src.spatialBlend = 1f; src.reverbZoneMix = 1f; src.loop = true; src.priority = 96; src.clip = clip; src.volume = 0f;
                    src.minDistance = 1.5f; src.maxDistance = (float)w.Def.Reach * 1.5f; src.rolloffMode = AudioRolloffMode.Linear;
                    src.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
                    src.transform.position = w.At;
                    wall.enabled = false;
                    clip.LoadAudioData();
                    _loops[w.Key] = new Loop { Source = src, Wall = wall, At = w.At, Def = w.Def, Key = w.Key };
                }
            }
            if (Time.unscaledTime >= _nextWall)
            {
                _nextWall = Time.unscaledTime + 0.3f;
                foreach (var l in _loops.Values) l.Behind = Physics.Linecast(_ears.position, l.At + Vector3.up * 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            foreach (var l in _loops.Values.ToList())
            {
                var gain = l.Def != null ? (float)l.Def.Gain * (l.Behind ? 0.45f : 1f) : 0f;
                if (!l.Source.isPlaying && l.Source.clip.loadState == AudioDataLoadState.Loaded && gain > 0f)
                {
                    l.Source.time = UnityEngine.Random.Range(0f, l.Source.clip.length * 0.9f);
                    l.Source.Play();
                }
                l.Is = Mathf.MoveTowards(l.Is, gain, dt / 0.8f);
                l.Source.volume = l.Is * _ambience * _bus;
                l.Wall.enabled = l.Behind;
                l.Wall.cutoffFrequency = 900f;
                if (l.Def != null || l.Is > 0f) continue;
                l.Source.Stop(); l.Source.clip = null; l.Source.rolloffMode = AudioRolloffMode.Logarithmic;   // (its recording may be another loop's too: kept)
                _spare.Enqueue((l.Source, l.Wall));
                _loops.Remove(l.Key);
            }
        }

        // ---- one-shots

        /// <summary>Plays a take of a name at a point. Quietly does nothing for a name with no recording.</summary>
        public void Play(string name, Vector3 at, float gain = 1f, float near = 3f, float far = 60f, float? bus = null, int priority = 128, float bend = 0.04f)
        {
            var clip = Take(name);
            if (clip == null) return;
            var level = gain * (bus ?? _effects) * _bus;
            if (level < 0.002f || (at - _ears.position).sqrMagnitude > far * far) return;
            AudioSource best = null;
            foreach (var s in _shots) { if (!s.isPlaying) { best = s; break; } if (best == null || s.volume < best.volume) best = s; }
            if (best == null || best.isPlaying && best.volume > level) return;
            best.Stop();
            best.transform.position = at;
            best.clip = clip; best.volume = level; best.priority = priority;
            best.minDistance = near; best.maxDistance = far;
            best.pitch = 1f + UnityEngine.Random.Range(-bend, bend);   // (no two shots of a gun are one recording twice)
            best.Play();
            Last = clip.name;
        }

        private AudioClip Take(string name)
        {
            var takes = Set.Takes(name);
            return takes.Length == 0 ? null : takes[_pick.Take(name, takes.Length) - 1];
        }

        /// <summary>A moment by its key in the table: in the world where <paramref name="at"/> is given, else flat (the interface,
        /// the player's own hands).</summary>
        public void Moment(string key, Vector3? at = null, float gain = 1f)
        {
            if (!Def.Moments.TryGetValue(key, out var name)) return;
            if (at is { } p) { Play(name, p, gain); return; }
            var clip = Take(name);
            if (clip == null) return;
            _flat.PlayOneShot(clip, gain * (Settings?.Invoke() is { } s ? Gain(s.EffectsVolume) : 1f) * _bus);   // (not the mood's: a menu's own taps are not dulled by the menu)
            Last = clip.name;
        }

        /// <summary>A short phrase of the score over whatever plays (a fight won or lost, something found).</summary>
        public void Sting(string name) { if (Take(name) is { } c) { _flat.PlayOneShot(c, _music * _bus); Last = c.name; } }

        // ---- the fight

        private Transform Body(BattleUnit u) => Walkabout.Combat.BodyOf(u);
        private static WeaponSoundDef Weapon(SoundsDef d, BattleUnit u) =>
            u?.C != null && CombatRules.WeaponOf(u.C).item?.Def is { } id && d.Weapons.TryGetValue(id, out var w) ? w : null;
        private static bool Is(BattleUnit u, string archetype) => u?.C != null && Archetypes.Of(u) == archetype;

        /// <summary>A round leaves a muzzle: whoever stands behind it fired.</summary>
        public void Fired(Vector3 muzzle)
        {
            var b = Walkabout != null && Walkabout.Combat != null ? Walkabout.Combat.Battle : null;
            BattleUnit by = null; var d = 9f;
            if (b != null) foreach (var u in b.Units) { var t = Body(u); if (t == null) continue; var q = (t.position + Vector3.up * 1.3f - muzzle).sqrMagnitude; if (q < d) { d = q; by = u; } }
            Play(Weapon(Def, by)?.Shot ?? (Is(by, Archetypes.Machine) ? Def.Moments["heavy"] : "shot_pistol_"), muzzle, 1f, 9f, 140f, null, 8, 0.03f);
        }

        public void Swing(BattleUnit by, Vector3 at)
        {
            if (Is(by, Archetypes.Animal)) Moment("dog_attack", at); else Moment("swing", at, 0.7f);
        }

        /// <summary>A blow or a round lands on somebody: the weapon's own sound, then what it landed on.</summary>
        public void Struck(BattleUnit by, BattleUnit on, Vector3 at, bool melee)
        {
            if (melee) Play(Weapon(Def, by)?.Blow ?? Def.Moments["fists"], at, 0.9f);
            var stuff = Is(on, Archetypes.Machine) ? "machine" : Armoured(on) ? "armour" : "flesh";
            Play(Def.Struck[stuff], at, melee ? 0.6f : 0.9f);
            if (stuff == "machine") Moment("machine_hurt", at, 0.6f); else if (Is(on, Archetypes.Animal)) Moment("dog_hurt", at);
        }

        private static bool Armoured(BattleUnit u) => u?.C?.Inv != null && u.C.Inv.Equipped.Values.Any(e => e != null && Registry.Items.TryGetValue(e.Def, out var d) && d.Armor != null && d.Armor.Dr >= 3);

        /// <summary>A round goes by, or a blow meets the air.</summary>
        public void Missed(BattleUnit on, Vector3 at, bool melee)
        {
            if (melee) return;   // (its swing has been heard)
            Play(Def.Struck["past"], at, 0.8f);
            Play(Def.Struck[UnityEngine.Random.value < 0.3f ? "ricochet" : "ground"], at + UnityEngine.Random.insideUnitSphere * 2f, 0.6f);
        }

        /// <summary>What was thrown does what it does: a blast, a fire taking, gas or smoke let out, a crack of current.</summary>
        public void Landed(WeaponDef thrown, Vector3 at) => Moment(Battle.ThrowKind(thrown) switch
        {
            "fire" => "burn", "smoke" or "chem" => "gas", "shock" => "spark", _ => "blast",
        }, at);
        public void Landed(string item, Vector3 at) { if (item != null && Registry.Items.TryGetValue(item, out var d)) Landed(d.Weapon, at); }

        public void Reload(BattleUnit by, Vector3 at) => Play(Weapon(Def, by)?.Reload ?? "reload_pistol", at, 0.8f);
        public void Fell(BattleUnit who, Vector3 at) => Moment(Is(who, Archetypes.Machine) ? "machine_down" : "fall", at);
        public void Case(Vector3 at) => Moment("shell", at, 0.35f);
    }
}
