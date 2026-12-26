using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SecondFace.Core.Save
{
    /// <summary>
    /// How the game last ended, and what went wrong while it ran (P13): a mark on the disk while it is in front (gone when it is put
    /// away or left, which is how a phone closes a game), and its warnings and faults written as they come, so that a run which
    /// dies leaves its last words. The next start reads them: a mark still there means the run before stopped by itself. Nothing is
    /// sent anywhere; the player can hand the report over. Nothing of the player's own is in it: the version, the device, the
    /// lines. A record that cannot be written never stops the game.
    /// </summary>
    public sealed class RunRecord
    {
        /// <summary>The lines kept of one run (the first ones, where a trouble starts, and room for the last).</summary>
        public const int First = 60, Last = 60, LineLength = 1200;

        private readonly string _dir;
        private readonly object _lock = new();
        private readonly Queue<string> _last = new();
        private readonly Dictionary<string, int> _seen = new();
        private string _head = "";
        private int _written;
        private bool _front;

        private readonly Func<string> _time;

        /// <param name="time">The time of day a line is written with (null: none).</param>
        public RunRecord(string dir, Func<string> time = null) { _dir = dir; _time = time; }

        private string Mark => Path.Combine(_dir, "running");
        private string Now => Path.Combine(_dir, "run.txt");
        private string Before => Path.Combine(_dir, "last.txt");

        /// <summary>The report of the run before, if it stopped by itself (null: it was put away or left as it should be).</summary>
        public string Stopped { get; private set; }

        /// <summary>A run begins (<paramref name="head"/>: the version and the device): the one before is read and put by.</summary>
        public void Begin(string head)
        {
            _head = head ?? "";
            Try(() =>
            {
                Directory.CreateDirectory(_dir);
                var died = File.Exists(Mark);
                if (File.Exists(Now)) { if (File.Exists(Before)) File.Delete(Before); File.Move(Now, Before); }
                else if (died) File.WriteAllText(Before, "(it left no words)\n");
                if (died) Stopped = File.ReadAllText(Before);
                File.WriteAllText(Now, _head + "\n");
            });
            Front(true);
        }

        /// <summary>The game comes to the front or is put away (a phone may end it there without a word: that is no fault).</summary>
        public void Front(bool inFront)
        {
            if (_front == inFront) return;
            _front = inFront;
            Try(() => { if (inFront) File.WriteAllText(Mark, _head); else { Flush(); if (File.Exists(Mark)) File.Delete(Mark); } });
        }

        /// <summary>A warning or a fault, at once on the disk while there is room among the first; the same one again only counts.
        /// Called from any thread.</summary>
        public void Say(string kind, string message, string where = null)
        {
            lock (_lock)
            {
                message = Cut(message);
                var again = _seen.TryGetValue(message, out var n);
                _seen[message] = n + 1;
                if (again) return;
                var line = $"{(_time != null ? _time() + " " : "")}{kind}: {message}{(string.IsNullOrEmpty(where) ? "" : "\n    " + Cut(where).TrimEnd().Replace("\n", "\n    "))}";
                if (_written < First) { _written++; Try(() => File.AppendAllText(Now, line + "\n")); }
                else { _last.Enqueue(line); if (_last.Count > Last) _last.Dequeue(); if (kind == "fault") Flush(); }
            }
        }

        /// <summary>What this run has said so far and, if it stopped by itself, the run before: for the player to hand over.</summary>
        public string Report()
        {
            var s = new StringBuilder();
            Try(() =>
            {
                Flush();
                if (Stopped != null) s.AppendLine("THE RUN BEFORE STOPPED BY ITSELF").AppendLine(Stopped.TrimEnd()).AppendLine().AppendLine("THIS RUN");
                if (File.Exists(Now)) s.Append(File.ReadAllText(Now));
            });
            lock (_lock) foreach (var (m, n) in _seen) if (n > 1) s.AppendLine($"({n} times) {(m.Length > 100 ? m.Substring(0, 100) : m)}");
            return s.ToString();
        }

        /// <summary>The run before has been told of: not again.</summary>
        public void Told() => Stopped = null;

        private void Flush()
        {
            lock (_lock)
            {
                if (_last.Count == 0) return;
                var t = string.Join("\n", _last) + "\n"; _last.Clear();
                Try(() => { if (new FileInfo(Now).Length < 200_000) File.AppendAllText(Now, "...\n" + t); });
            }
        }

        private static string Cut(string s) => string.IsNullOrEmpty(s) ? "" : s.Length > LineLength ? s.Substring(0, LineLength) : s;

        private static void Try(Action a)
        {
            try { a(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
