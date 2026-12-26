using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The measuring tour (step 23, for the owner's measurement, step 24): on the raised <see cref="WorldStage"/>, the game
    /// camera (28° FOV, 14–26 m off, pitched 40–58°) tours four views of Shale in a loop, <see cref="ViewSeconds"/> each,
    /// turning slowly: the main street and the square from the widest zoom, inside the saloon (the building open), and
    /// the town's edge with the scrub. Each view's frames after <see cref="SettleSeconds"/> are measured (mean, 95th
    /// percentile, worst; mean draw calls) and the last lap is shown on the <see cref="DebugOverlay"/>, so a screenshot of
    /// the overlay is the measurement. Run from the overlay's button while walking (step 25), or on its own.
    /// Asked for when the app is started (the argument <see cref="Everywhere"/>, which only the emulated phone gives: it shows every place of
    /// the story, and a player must not see them by a button), it goes round the whole country once after its first lap (P13): every place there is, by day and by night, each with a line in
    /// tour.csv on the phone's own storage (how long it took to come in, its frames, its draw calls, the memory held), and back to Shale,
    /// where the memory is read again: what it holds more than at the start was kept from places left behind. In a development build the
    /// record of what the graphics chip had to draw (<see cref="Warm"/>) covers the country with it.
    /// </summary>
    public sealed class MeasureTour : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the tour's views move with the world.</summary>
        public void OnRebase(Vector3 d) { foreach (var v in _views) v.At += d; }

        public WorldStage Stage;
        public float ViewSeconds = 20f, SettleSeconds = 3f;
        /// <summary>How long the world may take to come in round Shale before the tour starts anyway.</summary>
        public float LoadTimeout = 180f;

        /// <summary>The argument that asks for the way round (adb shell am start ... -e unity "-tour-everywhere").</summary>
        public const string Everywhere = "-tour-everywhere";
        /// <summary>The way round is gone after the first lap.</summary>
        public bool GoesRound = Asked;
        public static readonly bool Asked = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), Everywhere) >= 0;
        /// <summary>The way round: how long a place is looked at by day and again by night (s), and how long one is waited for (s).</summary>
        public float PlaceSeconds = 4f, PlaceTimeout = 60f;
        /// <summary>The places the way round goes to (null: every one that is built).</summary>
        public System.Func<string, bool> Goes;
        /// <summary>Where the way round looks (the people and their ground are brought to it), and whether they are there (null: nobody is waited for).</summary>
        public Transform Eye;
        public System.Func<bool> Peopled;
        /// <summary>The way round's lines so far, its header first, and whether it was gone to its end.</summary>
        public readonly List<string> Lines = new() { "place,hour,came_in_s,mean_ms,worst_ms,draws,memory_mb,graphics_mb,managed_mb,draws_least,people" };
        public bool WentRound { get; private set; }

        /// <summary>The ground, the props and the town are in round Shale and the tour is running.</summary>
        public bool Ready { get; private set; }
        public string Status => Stage != null ? Stage.Status : "no stage";
        public string Current { get; private set; }
        public int Laps { get; private set; }

        private sealed class View
        {
            public string Name;
            public Vector3 At;
            public float Pitch, Yaw, Distance, Spin;
            public readonly List<float> Frames = new();
            public double Draws;
            /// <summary>The fewest calls of any of its frames: the view's own. The sky's cube, made anew when the hour jumps, adds some ninety to a few.</summary>
            public long Least = long.MaxValue;
            public string Result;
        }

        private readonly List<View> _views = new();
        private ProfilerRecorder _draws;

        private void OnEnable() => _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        private void OnDisable()
        {
            _draws.Dispose(); Ready = false; Current = null;
            if (_was is { } minutes && Stage != null && Stage.Clock != null) Stage.Clock.Minutes = minutes;   // (the game's own hour, if it was stopped on the way)
            _was = null;
        }
        private double? _was;

        private IEnumerator Start()
        {
            if (Stage == null) yield break;
            Debug.Log($"MeasureTour: begun{(GoesRound ? ", the whole country after the first lap" : "")}");
            if (!Stage.Raised) yield return Stage.Raise();
            if (!Stage.Raised) yield break;
            var world = Stage.World;
            var centre = world.PlaceCentre("shale");
            Look(centre, 45f, 30f, 26f);
            yield return Stage.WaitAround(centre, "shale", LoadTimeout);
            var bar = Stage.Marker("shale", "spot", "bar")?.transform.position ?? centre;
            var edge = centre + new Vector3(70f, 0, 45f);
            edge.y = Stage.Ground(edge, centre.y);
            _views.Clear();
            _views.Add(new View { Name = "street", At = centre + new Vector3(-6f, 0, 4f), Pitch = 45f, Yaw = 35f, Distance = 26f, Spin = 4f });
            _views.Add(new View { Name = "square", At = centre + new Vector3(1f, 0, 12f), Pitch = 40f, Yaw = 215f, Distance = 26f, Spin = 4f });
            _views.Add(new View { Name = "saloon", At = bar, Pitch = 58f, Yaw = 25f, Distance = 14f, Spin = 2f });
            _views.Add(new View { Name = "edge", At = edge, Pitch = 40f, Yaw = 250f, Distance = 26f, Spin = 4f });
            Ready = true;
            while (true)
            {
                foreach (var v in _views)
                {
                    Current = v.Name;
                    world.Focus = v.At;   // inside the saloon the building opens
                    v.Frames.Clear(); v.Draws = 0;
                    var t = 0f;
                    while (t < ViewSeconds)
                    {
                        Look(v.At, v.Pitch, v.Yaw + v.Spin * t, v.Distance);
                        yield return null;
                        t += Time.unscaledDeltaTime;
                        if (t < SettleSeconds) continue;
                        v.Frames.Add(Time.unscaledDeltaTime * 1000f);
                        if (_draws.Valid) v.Draws += _draws.LastValue;
                    }
                    v.Result = Summary(v);
                }
                Laps++;
                if (GoesRound && !WentRound) yield return GoRound();
            }
        }

        /// <summary>Every place once, the nearest next, by day and by night; then Shale again. The clock goes back to the game's hour.</summary>
        private IEnumerator GoRound()
        {
            var world = Stage.World; var clock = Stage.Clock;
            var left = Stage.Streamer.Places.Entries.Select(e => e.Id).Where(id => world.Layout.Places.ContainsKey(id) && (Goes == null || Goes(id))).Distinct().ToList();
            left.Remove("shale");
            _was = clock.Minutes;
            yield return LookAt("shale");
            for (var here = "shale"; left.Count > 0;)
            {
                var from = world.Layout.Places[here].Centre;
                here = left.OrderBy(id => { var c = world.Layout.Places[id].Centre; double dx = c[0] - from[0], dz = c[1] - from[1]; return dx * dx + dz * dz; }).ThenBy(id => id, System.StringComparer.Ordinal).First();
                left.Remove(here);
                yield return LookAt(here);
            }
            yield return LookAt("shale");
            clock.Minutes = _was.Value; _was = null;
            WentRound = true;
            Debug.Log($"MeasureTour: went round {Lines.Count / 2 - 2} places and back");
        }

        private IEnumerator LookAt(string id)
        {
            var world = Stage.World;
            WorldOrigin.Rebase(WorldOrigin.ShiftFor(world.PlaceCentre(id)));
            yield return null;
            Current = id;
            var t0 = Time.realtimeSinceStartup;
            var turned = 35f;
            Look(world.PlaceCentre(id), 45f, turned, 26f);
            yield return Stage.WaitAround(world.PlaceCentre(id), id, PlaceTimeout);
            var came = Time.realtimeSinceStartup - t0;
            var aside = (Stage.Heart(id) ?? world.PlaceCentre(id)) - world.PlaceCentre(id);   // (from the centre: the world may be moved meanwhile)
            if (Eye != null) Eye.position = world.PlaceCentre(id) + aside;
            t0 = Time.realtimeSinceStartup;
            for (var i = 0; i < 5 || Peopled != null && !Peopled() && Time.realtimeSinceStartup - t0 < 20f; i++) yield return null;
            foreach (var hour in new[] { 13, 22 })
            {
                Stage.Clock.SetHour(hour);
                var v = new View();
                for (var t = 0f; t < PlaceSeconds || v.Frames.Count < 3; t += Time.unscaledDeltaTime)
                {
                    var at = world.PlaceCentre(id) + aside;
                    world.Focus = at;
                    Look(at, 45f, turned += 20f * Mathf.Min(Time.unscaledDeltaTime, 0.1f), 26f);
                    yield return null;
                    if (t < PlaceSeconds * 0.25f && v.Frames.Count == 0) continue;
                    v.Frames.Add(Time.unscaledDeltaTime * 1000f);
                    if (_draws.Valid) { v.Draws += _draws.LastValue; if (_draws.LastValue > 0 && _draws.LastValue < v.Least) v.Least = _draws.LastValue; }
                }
                // (the people in the picture: each is a few calls, and as many again in the sun's map)
                var people = FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(q => q.isVisible).Select(q => q.GetComponentInParent<Animator>()).Where(a => a != null).Distinct().Count();
                const double mb = 1024.0 * 1024.0;
                Lines.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2:0.0},{3:0.0},{4:0.0},{5:0},{6:0},{7:0},{8:0},{9},{10}", id, hour, came, v.Frames.Average(), v.Frames.Max(), v.Draws / v.Frames.Count,
                    Profiler.GetTotalAllocatedMemoryLong() / mb, Profiler.GetAllocatedMemoryForGraphicsDriver() / mb, Profiler.GetMonoUsedSizeLong() / mb,
                    v.Least == long.MaxValue ? 0 : v.Least, people));
            }
            File.WriteAllLines(Path.Combine(Application.persistentDataPath, "tour.csv"), Lines);
        }

        private void Look(Vector3 at, float pitch, float yaw, float distance)
        {
            var cam = Stage.Camera.transform;
            cam.rotation = Quaternion.Euler(pitch, yaw, 0f);
            cam.position = at + Vector3.up * 1.2f - cam.rotation * Vector3.forward * distance;
        }

        private static string Summary(View v)
        {
            if (v.Frames.Count == 0) return "no frames";
            var sorted = v.Frames.OrderBy(f => f).ToList();
            var mean = sorted.Average();
            var p95 = sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * 0.95f))];
            var draws = v.Draws > 0 ? $" · draws {v.Draws / v.Frames.Count:0}" : "";
            return $"{mean:0.0} ms mean ({1000f / mean:0} fps) · 95 % {p95:0.0} · worst {sorted[^1]:0.0}{draws}";
        }

        /// <summary>The world line for the overlay.</summary>
        public string WorldLine() => Stage == null ? null : Stage.Line() + $" · view {Current ?? "-"}";

        /// <summary>The last lap's results, one line per view, for the overlay (the screenshot the owner sends).</summary>
        public string Report()
        {
            if (_views.Count == 0 || _views.All(v => v.Result == null)) return null;
            var sb = new StringBuilder($"tour lap {Laps} ({ViewSeconds:0} s a view, after {SettleSeconds:0} s):");
            foreach (var v in _views) sb.Append($"\n  {v.Name,-7} {v.Result ?? "…"}");
            if (Lines.Count > 1) sb.Append($"\n  {(WentRound ? "the way round" : "on the way round")}: {Lines.Count - 1} looks");
            return sb.ToString();
        }
    }
}
