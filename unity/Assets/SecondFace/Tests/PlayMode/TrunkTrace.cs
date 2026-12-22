using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>TEMP way back (m1melee 2026-12-22; never to land): how fast a fighter's trunk turns, as drawn: the angle between two frames of the line
    /// from the hips' joint to the neck's, per second, after every pass that writes the pose (the gate's probe runs at 10000). It writes nothing to
    /// the body. A window is opened by hand (<see cref="Begin"/>) or, with <see cref="Auto"/>, by itself at each two-handed blow's way back: from the
    /// first frame of the blow's own crossfade out, for <see cref="After"/> s.</summary>
    [DefaultExecutionOrder(20000)]
    public sealed class TrunkTrace : MonoBehaviour
    {
        public sealed class Win { public string Id, What; public float Secs, T, Peak, PeakAt, Tilt0, Tilt1; public int Frames; public bool Closed; }
        public const float After = 0.6f;
        public static bool Auto;
        public static readonly List<Win> All = new();

        private static readonly Dictionary<int, string> Blows = new();
        private readonly List<Win> _open = new();
        private Animator _a; private Transform _hips, _neck; private int _layer; private string _id; private Vector3 _dir; private float _tilt; private bool _has, _was;

        /// <summary>On this fighter's body from now on (once).</summary>
        public static TrunkTrace On(Fighter f)
        {
            var t = f.GetComponent<TrunkTrace>();
            if (t != null) return t;
            t = f.gameObject.AddComponent<TrunkTrace>();
            t._a = f.GetComponent<Animator>();
            t._hips = t._a.GetBoneTransform(HumanBodyBones.Hips); t._neck = t._a.GetBoneTransform(HumanBodyBones.Neck);
            t._layer = t._a.GetLayerIndex(CombatMotion.FullLayer);
            var top = f.transform; while (top.parent != null && !top.name.StartsWith("gate_")) top = top.parent;
            t._id = top.name.StartsWith("gate_") ? top.name.Substring(5) : top.name;
            if (Blows.Count == 0)
                foreach (var s in CombatMotion.States.Where(s => s.Name.StartsWith("club2_strike")))
                    foreach (var female in new[] { false, true }) Blows[Animator.StringToHash(s.AnimName(female))] = s.AnimName(female);
            return t;
        }

        public Win Begin(string what, float secs)
        {
            var w = new Win { Id = _id, What = what, Secs = secs, Tilt0 = _tilt, Tilt1 = _tilt };
            _open.Add(w); All.Add(w);
            return w;
        }

        private void LateUpdate()
        {
            if (_hips == null || _neck == null) return;
            var d = (_neck.position - _hips.position).normalized;
            var dt = Time.deltaTime;
            var speed = _has && dt > 0f ? Vector3.Angle(_dir, d) / dt : 0f;
            if (Auto)
            {
                var back = _a.IsInTransition(_layer) && Blows.TryGetValue(_a.GetCurrentAnimatorStateInfo(_layer).shortNameHash, out _);
                if (back && !_was) Begin("back:" + Blows[_a.GetCurrentAnimatorStateInfo(_layer).shortNameHash], After);
                _was = back;
            }
            _dir = d; _tilt = Vector3.Angle(Vector3.up, d); _has = true;
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                var w = _open[i];
                w.T += dt; w.Frames++; w.Tilt1 = _tilt;
                if (speed > w.Peak) { w.Peak = speed; w.PeakAt = w.T; }
                if (w.T >= w.Secs - 1e-4f) { w.Closed = true; _open.RemoveAt(i); }
            }
        }
    }
}
