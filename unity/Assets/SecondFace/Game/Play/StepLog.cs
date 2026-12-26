namespace SecondFace.Game.Play
{
    /// <summary>
    /// What a fight says of one body's planned steps that did not go as asked (the mesh refused one or cut it short, or something moved the
    /// body between two). The mesh keeps its places from where the session first built it, so far from there every step comes back rounded to
    /// its float grid (0.12 mm at 1-2 km, 1 mm at 8-16 km): no fault, and never said. (Each was, with its stack: 37,471 of 37,865 lines and 50
    /// of a run's 61 MB, and the four walks that really went wrong lay among them unseen.) What is over that is said once per body and kind in
    /// a fight, and a walk's own sum once at its end. Unity-free.
    /// </summary>
    public sealed class StepLog
    {
        public enum Kind { Refused, Clamped, Moved }
        /// <summary>Under this a step off its mark is no fault whatever the grid: a clamp at a mesh edge's corner (m).</summary>
        public const float Harmless = 1e-3f;

        private readonly bool[] _said = new bool[3];
        private readonly int[] _n = new int[3];
        private readonly float[] _most = new float[3];

        /// <summary>The most that rounding alone puts a step off when places are kept to a float <paramref name="far"/> metres from their
        /// zero: a grid's step each way at both of the step's ends (half a step each), along x and z together.</summary>
        public static float Rounding(float far)
        {
            far = System.Math.Abs(far);
            return far < 1f ? 0f : (float)(System.Math.Pow(2, System.Math.Floor(System.Math.Log(far, 2)) - 23) * 1.5);
        }

        /// <summary>A step <paramref name="off"/> metres off: whether to say so (over the rounding, and the first of its kind for this body in
        /// this fight). Counted for the walk's sum all the same.</summary>
        public bool Says(Kind kind, float off, float rounding)
        {
            if (off <= (rounding > Harmless ? rounding : Harmless)) return false;
            var k = (int)kind;
            _n[k]++; if (off > _most[k]) _most[k] = off;
            if (_said[k]) return false;
            return _said[k] = true;
        }

        /// <summary>The walk's steps over the rounding, in words, and the count begun again; null when there were none (or the one said).</summary>
        public string Walked()
        {
            string s = null; var all = 0;
            for (var k = 0; k < 3; k++)
            {
                if (_n[k] == 0) continue;
                all += _n[k];
                s = (s == null ? "" : s + ", ") + $"{_n[k]} {((Kind)k).ToString().ToLowerInvariant()} (the most {_most[k] * 1000f:0.0} mm)";
                _n[k] = 0; _most[k] = 0f;
            }
            return all > 1 ? s : null;
        }
    }
}
