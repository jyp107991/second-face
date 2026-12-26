using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.World;

namespace SecondFace.Core.Sound
{
    /// <summary>Where the player is and what is going on, as far as the ear is concerned.</summary>
    public struct Ear
    {
        public string Region;
        /// <summary>The place's map (null in open country) and the settlement it is (null: none).</summary>
        public string Map, Settlement;
        /// <summary>Under a roof (a building of a place, or a place that is all indoors).</summary>
        public bool Inside;
        /// <summary>People are in the room (a bar, a hall).</summary>
        public bool Company;
        public double Hour;
        public WeatherKind Weather;
        /// <summary>How hard it rains, snows or blows (0..1, storms above 1 count as 1).</summary>
        public double Force;
        /// <summary>title, explore, talk, tense, fight, menu.</summary>
        public string Mood;
    }

    /// <summary>What should be heard: the beds and their gains, the passing sounds, the music there is to choose from, the mix.</summary>
    public sealed class Mix
    {
        public readonly Dictionary<string, double> Beds = new();
        public readonly Dictionary<string, double> Spots = new();
        public readonly List<string> Music = new();
        public double MusicGain = 1, AmbienceGain = 1, EffectsGain = 1;
        /// <summary>The world behind a wall or a menu (Hz; null: open).</summary>
        public double? Dull;
        public string Echo = "none";
    }

    /// <summary>
    /// What a place sounds like (DESIGN_UNITY §7): its region by day and by night, eased across dawn and dusk; the
    /// settlement laid over it; the weather over both; a roof that shuts all of it out but the weather, dulled; and the
    /// mood's mix. Pure: the game's own state in, a mix out (<see cref="Mix"/>), which the audio service eases towards.
    /// </summary>
    public static class Soundscape
    {
        /// <summary>Dawn and dusk: night beds give way to day's across these hours.</summary>
        public const double DawnFrom = 5.5, DawnTo = 7.5, DuskFrom = 18.5, DuskTo = 20.5;
        /// <summary>What is left of the weather's beds under a roof.</summary>
        public const double RoofGain = 0.45;
        /// <summary>The most any one bed may be turned up to, however many layers ask for it.</summary>
        public const double MostGain = 1.0;
        /// <summary>The most beds at once: a phone mixes them all day long, and past six nobody hears the seventh.</summary>
        public const int MostBeds = 6;

        /// <summary>How much of the day's sound there is at an hour (0 night, 1 day).</summary>
        public static double DayShare(double hour)
        {
            hour = ((hour % 24) + 24) % 24;
            if (hour >= DawnTo && hour <= DuskFrom) return 1;
            if (hour >= DuskTo || hour <= DawnFrom) return 0;
            return hour < 12 ? (hour - DawnFrom) / (DawnTo - DawnFrom) : (DuskTo - hour) / (DuskTo - DuskFrom);
        }

        /// <summary>The room a place's inside is: its own (a cistern, a clinic), or any building's.</summary>
        public static string Room(SoundsDef d, Ear e) =>
            e.Map != null && d.Indoors.TryGetValue(e.Map, out var r) ? r : !e.Inside ? null : e.Company ? "people" : "wood";

        public static Mix For(SoundsDef d, Ear e)
        {
            var mix = new Mix();
            var mood = d.Moods.TryGetValue(e.Mood ?? "explore", out var m) ? m : d.Moods["explore"];
            mix.MusicGain = mood.Music; mix.AmbienceGain = mood.Ambience; mix.EffectsGain = mood.Effects; mix.Dull = mood.Dull;
            var day = DayShare(e.Hour);
            var place = e.Map != null && d.Places.TryGetValue(e.Map, out var pd) ? pd : null;
            var town = e.Settlement != null && Registry.Settlements.TryGetValue(e.Settlement, out var sd) && sd.Type != null && d.Settlements.TryGetValue(sd.Type, out var td) ? td : null;
            var region = e.Region != null && d.Regions.TryGetValue(e.Region, out var rd) ? rd : null;
            var room = Room(d, e);
            var weather = d.Weather.TryGetValue(e.Weather.ToString(), out var wb) ? wb : null;
            var force = Math.Max(0, Math.Min(1, e.Force));
            if (room != null)
            {
                var r = d.Rooms[room];
                Lay(mix, r, 1);
                mix.Echo = r.Echo;
                // underground and behind the megacity's glass the weather is not heard at all
                if (room == "wood" || room == "people") { Weather(mix, weather, force * RoofGain); mix.Dull ??= weather != null && weather.Count > 0 && force > 0 ? 1800 : null; }
            }
            else
            {
                foreach (var layer in new[] { region, town, place })
                {
                    if (layer == null) continue;
                    Lay(mix, layer.Day, day); Lay(mix, layer.Night, 1 - day);
                }
                // birds, dogs and hammers keep in out of a storm; the insects and frogs stop for hard rain
                if (e.Weather is WeatherKind.Storm or WeatherKind.Rain or WeatherKind.Snow or WeatherKind.Dust)
                {
                    foreach (var k in mix.Spots.Keys.ToList()) mix.Spots[k] *= 1 - 0.8 * force;
                    foreach (var k in mix.Beds.Keys.Where(k => k.EndsWith("_night") && k != "bed_town_night" && k != "bed_city_night").ToList()) mix.Beds[k] *= 1 - 0.9 * force;
                }
                Weather(mix, weather, force);
            }
            foreach (var k in mix.Beds.Keys.ToList()) { if (mix.Beds[k] < 0.01) mix.Beds.Remove(k); else mix.Beds[k] = Math.Min(MostGain, mix.Beds[k]); }
            foreach (var k in mix.Beds.OrderByDescending(b => b.Value).ThenBy(b => b.Key, StringComparer.Ordinal).Skip(MostBeds).Select(b => b.Key).ToList()) mix.Beds.Remove(k);
            foreach (var k in mix.Spots.Keys.ToList()) if (mix.Spots[k] < 0.01) mix.Spots.Remove(k);
            // the music: the mood's when it has its own, else the narrowest place that has any
            if (e.Mood == "title") mix.Music.Add(d.Music.Title);
            else if (e.Mood == "fight") mix.Music.AddRange(d.Music.Fight);
            else if (e.Mood == "tense") mix.Music.AddRange(d.Music.Tense);
            else
            {
                List<string> Of(DayNightDef x) => x == null ? null : (day >= 0.5 ? x.Day : x.Night)?.Music;
                var own = room != null && d.Rooms[room].Music.Count > 0 ? d.Rooms[room].Music : null;
                mix.Music.AddRange(own ?? new[] { Of(place), Of(town), Of(region) }.FirstOrDefault(x => x != null && x.Count > 0) ?? new List<string>());
            }
            return mix;
        }

        private static void Lay(Mix mix, SceneDef s, double by)
        {
            if (s == null || by <= 0) return;
            // the same bed in two layers is one bed, as loud as the louder of them wants
            foreach (var b in s.Beds) { var k = (string)b[0]; var g = (double)b[1] * by; mix.Beds[k] = mix.Beds.TryGetValue(k, out var was) ? Math.Max(was, g) : g; }
            foreach (var b in s.Spots) { var k = (string)b[0]; mix.Spots[k] = (mix.Spots.TryGetValue(k, out var was) ? was : 0) + (double)b[1] * by; }
        }

        /// <summary>The weather's beds: the first comes in with the first drops, a second only as it gets hard.</summary>
        private static void Weather(Mix mix, List<JArray> beds, double force)
        {
            if (beds == null || force <= 0) return;
            for (var i = 0; i < beds.Count; i++)
            {
                var share = i == 0 ? Math.Min(1, force * 2) : Math.Max(0, force * 2 - 1);
                if (share > 0) mix.Beds[(string)beds[i][0]] = (double)beds[i][1] * share;
            }
        }

        /// <summary>The step on a ground (a terrain layer, a floor), wet ground splashing only where water stands.</summary>
        public static string Step(SoundsDef d, string ground) => ground != null && d.Steps.TryGetValue(ground, out var s) ? s : "step_dirt_";
    }

    /// <summary>
    /// The score: which piece plays, when it gives way and how long the quiet is between two. Music is not wallpaper: out
    /// walking a piece plays once and then the world is heard on its own for a minute or three. A fight's music comes in at
    /// once and leaves when it ends; the walking piece it cut off goes on from where it was if the fight was short.
    /// Deterministic from its seed: the audio service only plays what <see cref="Now"/> says, from <see cref="At"/>.
    /// </summary>
    public sealed class Score
    {
        /// <summary>The quiet between two pieces out walking, s.</summary>
        public const double QuietLeast = 60, QuietMost = 180;
        /// <summary>A piece cut off is taken up again within this long, s.</summary>
        public const double TakeUp = 240;

        private readonly Random _rng;
        private readonly Func<string, double> _length;
        private double _quiet, _clock, _cutAt = -1e9;
        private string _cut; private double _cutFrom;
        private List<string> _pool = new();
        private bool _always;

        /// <summary>The piece playing (null: quiet) and how far in it is, s.</summary>
        public string Now { get; private set; }
        public double At { get; private set; }
        /// <summary>How long the change to it takes, s.</summary>
        public double Fade { get; private set; } = 3;
        public string Last { get; private set; }

        /// <param name="length">How long a piece is, s (0: not there; it is passed over).</param>
        public Score(int seed, Func<string, double> length) { _rng = new Random(seed); _length = length; _quiet = 4; }

        /// <summary>What may play now. <paramref name="always"/>: no quiet between pieces (a fight, the title).</summary>
        public void Want(IReadOnlyList<string> pool, bool always)
        {
            pool = pool.Where(p => _length(p) > 0).ToList();
            var same = always == _always && pool.Count == _pool.Count && pool.All(_pool.Contains);
            if (same) return;
            var wasAlways = _always;
            _pool = pool.ToList(); _always = always;
            if (Now != null && _pool.Contains(Now) && always == wasAlways) return;   // it belongs here too: let it play
            if (always)
            {
                if (Now != null && !wasAlways) { _cut = Now; _cutFrom = At; _cutAt = _clock; }
                Start(Pick(), 0, 0.8);
            }
            else if (wasAlways)
            {
                var back = _cut != null && _clock - _cutAt <= TakeUp && _pool.Contains(_cut);
                if (back) Start(_cut, _cutFrom, 6);
                else { Stop(4); _quiet = 20 + _rng.NextDouble() * 40; }
                _cut = null;
            }
            else { Stop(6); _quiet = Math.Min(_quiet, 0) + 15 + _rng.NextDouble() * 30; }   // (walked into another country)
        }

        public void Tick(double dt)
        {
            _clock += dt;
            if (Now != null)
            {
                At += dt;
                if (At < _length(Now)) return;
                if (_always) Start(Pick(), 0, 1.5);
                else { Stop(0); _quiet = QuietLeast + _rng.NextDouble() * (QuietMost - QuietLeast); }
                return;
            }
            if (_pool.Count == 0) return;
            _quiet -= dt;
            if (_quiet <= 0) Start(Pick(), 0, _always ? 0.8 : 5);
        }

        /// <summary>Never the piece just heard, while there is another.</summary>
        private string Pick()
        {
            var from = _pool.Where(p => p != Last).ToList();
            if (from.Count == 0) from = _pool;
            return from.Count == 0 ? null : from[_rng.Next(from.Count)];
        }

        private void Start(string piece, double at, double fade) { Now = piece; At = at; Fade = fade; if (piece != null) Last = piece; }
        private void Stop(double fade) { Now = null; At = 0; Fade = fade; }
    }

    /// <summary>When a passing sound is heard next, and which take of it: never the same take twice running, never on a beat.</summary>
    public sealed class Passing
    {
        private readonly Random _rng;
        private readonly Dictionary<string, double> _next = new();
        private readonly Dictionary<string, int> _take = new();

        public Passing(int seed) { _rng = new Random(seed); }

        /// <summary>The sounds due in this step, given how often a minute each comes on average.</summary>
        public List<string> Tick(double dt, IReadOnlyDictionary<string, double> perMinute)
        {
            var due = new List<string>();
            foreach (var gone in _next.Keys.Where(k => !perMinute.ContainsKey(k)).ToList()) _next.Remove(gone);
            foreach (var kv in perMinute.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                if (!_next.TryGetValue(kv.Key, out var left)) left = Wait(kv.Value) * _rng.NextDouble();
                left -= dt;
                if (left <= 0) { due.Add(kv.Key); left = Wait(kv.Value); }
                _next[kv.Key] = left;
            }
            return due;
        }

        /// <summary>An exponential wait, never under a quarter of the average nor over three times it.</summary>
        private double Wait(double perMinute)
        {
            var mean = 60.0 / Math.Max(0.01, perMinute);
            return Math.Max(mean / 4, Math.Min(mean * 3, -Math.Log(1 - _rng.NextDouble()) * mean));
        }

        /// <summary>A take of <paramref name="takes"/> (1-based), not the last one.</summary>
        public int Take(string name, int takes)
        {
            if (takes <= 1) return 1;
            var last = _take.TryGetValue(name, out var l) ? l : 0;
            var n = 1 + _rng.Next(last == 0 ? takes : takes - 1);
            if (last != 0 && n >= last) n++;
            _take[name] = n;
            return n;
        }
    }
}
