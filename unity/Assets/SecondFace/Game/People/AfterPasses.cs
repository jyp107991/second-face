using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;

namespace SecondFace.Game.People
{
    /// <summary>
    /// The frame's step after every LateUpdate pass and before the frame's render (O3, ruled 2026-12-04): a player-loop system first in
    /// PostLateUpdate (PreLateUpdate ends with ScriptRunBehaviourLateUpdate, the LateUpdates). A body drawn here outside the game's own
    /// cameras (a portrait in the <see cref="Studio"/>, the autosave's picture) is drawn in its final pose, after the Animator and every pass
    /// that corrects it (<see cref="Drawn"/>), and the draw changes no renderer's visibility between Drawn's read and the Animator's own
    /// culling: what it makes visible, the next frame's Animator and Drawn both see alike.
    /// </summary>
    public static class AfterPasses
    {
        /// <summary>Called once a frame, in the step.</summary>
        public static event System.Action Step;

        private struct Marker { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            if (loop.subSystemList == null) return;
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(UnityEngine.PlayerLoop.PostLateUpdate)) continue;
                var subs = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList ?? new PlayerLoopSystem[0]);
                // (one of ours left by an earlier play session, its domain reloaded or not, goes first)
                subs.RemoveAll(s => s.type != null && s.type.FullName == typeof(Marker).FullName);
                subs.Insert(0, new PlayerLoopSystem { type = typeof(Marker), updateDelegate = Run });
                loop.subSystemList[i].subSystemList = subs.ToArray();
                PlayerLoop.SetPlayerLoop(loop);
                return;
            }
        }

        private static void Run()
        {
            if (!Application.isPlaying || Step == null) return;
            foreach (var d in Step.GetInvocationList())
            {
                try { ((System.Action)d)(); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }
    }
}
