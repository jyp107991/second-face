using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// People while the game's time stands still (the pause page, camp, photo mode, a picture the gate takes): they keep the pose last drawn.
    /// At a scaled time of nothing an Animator still writes its clip's own pose every frame, and the rules that correct it go by the time that
    /// passed: the feet (FootPlant, the fighter's) had none, so behind the pause page and in photo mode everybody's feet and hips fell back to
    /// the raw recording's, 2.5 to 4 cm off the ground in a fight's stances, and every picture taken with the time stopped showed that
    /// (found 2026-12-26). So the Animators are switched off before they evaluate in the first frame in which no time passes, and on again in
    /// the first in which it does (an Animator switched off keeps its states; only its object's deactivation loses them). A body is left to its
    /// Animator when that has written no pose of it while time ran (it would stand in its bind pose), when its states ran on unseen, and when it
    /// animates on unscaled time (the walker at camp).
    /// </summary>
    [DefaultExecutionOrder(-31900)]
    public sealed class Standstill : MonoBehaviour
    {
        private static readonly List<Animator> Bodies = new();
        private static readonly HashSet<Animator> Held = new();
        private static Standstill _me;
        private static int _ran = -1;

        /// <summary>Whether <paramref name="a"/> is switched off because no time passes: a body as good as animated, whose pose stands.</summary>
        public static bool Holds(Animator a) => Held.Count > 0 && a != null && Held.Contains(a);

        /// <summary>Whether <paramref name="a"/> animates, the time standing still or not.</summary>
        public static bool On(Animator a) => a != null && (a.isActiveAndEnabled || Holds(a) && a.gameObject.activeInHierarchy);

        /// <summary>A person's Animator is looked after from here on (the feet's rule asks: every person has one).</summary>
        internal static void Watch(Animator a)
        {
            if (a == null || !Application.isPlaying) return;
            if (!Bodies.Contains(a)) Bodies.Add(a);
            if (_me != null) return;
            var go = new GameObject("standstill (people while no time passes)");
            DontDestroyOnLoad(go);
            _me = go.AddComponent<Standstill>();
        }

        /// <summary>Someone else switches this Animator now (a fall, the get-up, the dead at rest): it is theirs.</summary>
        internal static void Forget(Animator a) { if (a != null) Held.Remove(a); }

        private void Update()
        {
            if (Time.deltaTime > 0f)
            {
                _ran = Time.frameCount;
                if (Held.Count > 0) LetGo();
                return;
            }
            for (var i = Bodies.Count - 1; i >= 0; i--)
            {
                var a = Bodies[i];
                if (a == null) { Bodies.RemoveAt(i); continue; }
                if (!a.isActiveAndEnabled || a.updateMode != AnimatorUpdateMode.Normal || Held.Contains(a)) continue;
                var wrote = Drawn.WroteAt(a);
                if (wrote < 0 || a.cullingMode == AnimatorCullingMode.CullUpdateTransforms && wrote < _ran) continue;
                a.enabled = false;
                Held.Add(a);
            }
        }

        private void OnDestroy() { if (_me != this) return; _me = null; LetGo(); }

        private static void LetGo()
        {
            foreach (var a in Held) if (a != null) a.enabled = true;
            Held.Clear();
        }
    }
}
