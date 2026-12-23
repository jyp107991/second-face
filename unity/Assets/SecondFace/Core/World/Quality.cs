using System;
using System.Text.RegularExpressions;

namespace SecondFace.Core.World
{
    /// <summary>How much of the look a phone is asked for (BUILD_PLAN §6.K).</summary>
    public enum Grade { Low, Mid, High }

    /// <summary>What a grade asks of the phone.</summary>
    public sealed class QualitySteps
    {
        /// <summary>Frames a second aimed at; the world's resolution against the screen's (the words are always drawn at the screen's own).</summary>
        public int Frames; public float Scale;
        /// <summary>How far the sun's shadows reach at the most (m). They reach as far as the camera sees (<see cref="Quality.Reach"/>).</summary>
        public float Shadows;
        /// <summary>How much of the grass and the small growth stands (0..1), how far off it is drawn (m), and how soon things are drawn simpler.</summary>
        public float Growth, GrowthReach, Detail;
        /// <summary>Whether the brightest things glow (bloom: a chain of passes over the whole picture). The colours are graded on every phone.</summary>
        public bool Glow;
    }

    /// <summary>
    /// The grades of the look and which one a phone begins with. A phone the list does not know is judged by its memory; one judged too
    /// kindly is put right by <see cref="PaceKeeper"/> while it plays, and the player can choose for themselves (Settings).
    /// </summary>
    public static class Quality
    {
        public static readonly string[] Choices = { "auto", "low", "mid", "high" };
        /// <summary>Frames a second offered (0: as the grade has it).</summary>
        public static readonly int[] Frames = { 0, 30, 60 };

        public static QualitySteps Of(Grade g) => g switch
        {
            Grade.High => new QualitySteps { Frames = 60, Scale = 1f, Shadows = 70f, Growth = 1f, GrowthReach = 150f, Detail = 1.25f, Glow = true },
            Grade.Mid => new QualitySteps { Frames = 30, Scale = 0.85f, Shadows = 48f, Growth = 0.75f, GrowthReach = 130f, Detail = 1f, Glow = true },
            _ => new QualitySteps { Frames = 30, Scale = 0.7f, Shadows = 36f, Growth = 0.45f, GrowthReach = 90f, Detail = 0.7f },
        };

        /// <summary>The widest screen reckoned with (20:9), and the share of the reach over which the shadows fade out at its end
        /// (the pipelines' cascade border).</summary>
        public const double Wide = 20.0 / 9.0, Fade = 0.1;

        /// <summary>How far the sun's shadows have to reach (m from the camera) for all the ground it sees to have them: the far corners of
        /// the screen, for a camera tilted down by so many degrees at a point so far off, through a lens of so many degrees; a little more
        /// for ground that rises. The most, for a camera that looks out over the land.</summary>
        public static float Reach(double distance, double pitch, double lens, float most)
        {
            const double rad = Math.PI / 180;
            var half = lens / 2 * rad; var top = pitch * rad - half;   // (how far the screen's upper edge looks down)
            if (top < 6 * rad) return most;
            var deep = distance * Math.Sin(pitch * rad) / Math.Sin(top) * Math.Cos(half);
            var up = Math.Tan(half); var side = up * Wide;
            return (float)Math.Min(most, deep * Math.Sqrt(1 + up * up + side * side) * 1.05 / (1 - Fade));
        }

        /// <summary>The grade chosen, or the phone's own.</summary>
        public static Grade Chosen(string choice, Grade own) => choice switch { "low" => Grade.Low, "mid" => Grade.Mid, "high" => Grade.High, _ => own };

        /// <summary>What a phone begins with: by its graphics chip's name, no more than its memory carries (an "8 GB" phone tells of
        /// some 7,400 MB, a "6 GB" one of some 5,500).</summary>
        public static Grade Pick(string gpu, int memoryMb, bool vulkan)
        {
            if (!vulkan) return Grade.Low;
            var most = memoryMb >= 7000 ? Grade.High : memoryMb >= 5000 ? Grade.Mid : Grade.Low;
            var chip = Chip(gpu) ?? (memoryMb >= 7000 ? Grade.Mid : Grade.Low);
            return chip < most ? chip : most;
        }

        /// <summary>A graphics chip's grade by its name; null for one not known.</summary>
        public static Grade? Chip(string gpu)
        {
            if (string.IsNullOrEmpty(gpu)) return null;
            int Number(string pattern) { var m = Regex.Match(gpu, pattern, RegexOptions.IgnoreCase); return m.Success ? int.Parse(m.Groups[1].Value) : -1; }
            // Qualcomm: 740, 750 and 830 up are the flagships' of 2023 on; 810 is a middle phone's in spite of its number
            var n = Number(@"Adreno\D*(\d{3})");
            if (n >= 0) return n >= 820 || n >= 740 && n < 800 ? Grade.High : n >= 700 || n >= 640 && n < 700 ? Grade.Mid : Grade.Low;
            // Arm: Immortalis is what its largest are called
            if (gpu.IndexOf("Immortalis", StringComparison.OrdinalIgnoreCase) >= 0) return Grade.High;
            n = Number(@"Mali-G(\d{2,3})");
            if (n >= 0) return n >= 610 || n >= 76 && n < 100 ? Grade.Mid : Grade.Low;
            // Samsung's own
            n = Number(@"Xclipse\D*(\d{3})");
            if (n >= 0) return n >= 940 ? Grade.High : Grade.Mid;
            return null;
        }
    }

    /// <summary>
    /// Keeps a phone's pace: when its graphics cannot hold the frames aimed at, or it grows hot, the world is drawn at a lower
    /// resolution, a step at a time; when there has been room for a while, a step back. Steps are rare on purpose (each one is seen), and a
    /// step up that had to be taken back is not tried again for five minutes.
    /// </summary>
    public sealed class PaceKeeper
    {
        public static readonly float[] Steps = { 1f, 0.9f, 0.8f, 0.7f };
        /// <summary>Seconds between two judgements, and at least between two steps down.</summary>
        public const double Every = 5, Down = 10, Up = 40, Never = 300;

        /// <summary>How hot the phone says it is, as Android counts it: 0 not at all, 1 light, 2 moderate, 3 severe and on.</summary>
        public int Heat { get; private set; }
        public int Step { get; private set; }
        /// <summary>What the grade's resolution is multiplied by now.</summary>
        public float Scale => Steps[Step];
        /// <summary>Severe heat: no more than thirty frames a second, whatever was chosen.</summary>
        public bool Slowed => Heat >= 3;

        private double _judged = double.NaN, _changed = double.NegativeInfinity, _roomSince = double.NaN, _notBefore = double.NegativeInfinity;
        private bool _last;   // (the last step was up)
        private double _sum; private int _n; private int _late;

        /// <summary>A frame drawn: the clock (s), how long its graphics took (ms; 0 when the phone does not tell: then the whole frame's), and
        /// the time a frame has (ms).</summary>
        /// <returns>True when the step changed.</returns>
        public bool Frame(double now, double graphicsMs, double frameMs, double budgetMs, int heat)
        {
            Heat = heat;
            if (double.IsNaN(_judged)) _judged = now;
            _sum += graphicsMs > 0 ? graphicsMs : frameMs; _n++;
            if (now - _judged < Every) return false;
            var mean = _sum / _n; _judged = now; _sum = 0; _n = 0;
            // (without the graphics' own time a frame waits for the screen: late only when it is well over)
            var late = mean > budgetMs * (graphicsMs > 0 ? 0.95 : 1.15);
            _late = late ? _late + 1 : 0;
            var hot = heat >= 2;
            if ((_late >= 2 || hot) && Step < Steps.Length - 1 && now - _changed >= Down)
            {
                if (_last && now - _changed < 60) _notBefore = now + Never;
                Step++; _changed = now; _last = false; _late = 0; _roomSince = double.NaN;
                return true;
            }
            var room = !late && heat <= 1 && mean < budgetMs * (graphicsMs > 0 ? 0.7 : 1.02);
            if (!room) { _roomSince = double.NaN; return false; }
            if (double.IsNaN(_roomSince)) _roomSince = now;
            if (Step == 0 || now - _roomSince < Up || now - _changed < Up || now < _notBefore) return false;
            Step--; _changed = now; _last = true; _roomSince = double.NaN;
            return true;
        }
    }
}
