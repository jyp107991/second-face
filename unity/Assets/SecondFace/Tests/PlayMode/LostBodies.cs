using System.Collections.Generic;
using System.Linq;
using SecondFace.Game.Fighting;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// What stands of a body whose place is not a number, read the moment the engine says so (its message comes inside the call that
    /// was given the place): the first bone from the root down that has none, and what the Animator and the fight had just put into it.
    /// </summary>
    internal static class LostBodies
    {
        /// <summary>The engine's own words for a place or a turn that is no number.</summary>
        public static bool Says(string message) => message != null && message.Contains("assign attempt for") && message.Contains("is not valid");

        private static bool Fine(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
        private static bool Fine(Vector3 v) => Fine(v.x) && Fine(v.y) && Fine(v.z);
        private static bool Fine(Quaternion q) => Fine(q.x) && Fine(q.y) && Fine(q.z) && Fine(q.w);
        private static bool Fine(Transform t) => Fine(t.localPosition) && Fine(t.localRotation) && Fine(t.localScale) && Fine(t.position) && Fine(t.rotation);

        /// <summary>The bodies with a bone that has no place, each in a line; where every bone has one, those in a fight (what was to be
        /// written was none, and was refused).</summary>
        public static string Said()
        {
            var all = Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var lost = all.Where(a => a.GetComponentsInChildren<Transform>().Any(t => !Fine(t))).ToList();
            var tell = lost.Count > 0 ? lost : all.Where(a => a.GetComponent<Fighter>() is { Ready: true }).ToList();
            return $"frame {Time.frameCount}, dt {Time.deltaTime}, unscaled {Time.unscaledDeltaTime}, scale {Time.timeScale}; {(lost.Count > 0 ? "lost" : "every bone has its place; in the fight")}: " + string.Join(" || ", tell.Take(12).Select(Of));
        }

        private static string Of(Animator a)
        {
            var bad = a.GetComponentsInChildren<Transform>().FirstOrDefault(t => !Fine(t)); var top = a.transform.root;
            var s = new List<string> { $"{top.name}/{a.name} at {a.transform.position} turned {a.transform.eulerAngles} scale {a.transform.lossyScale}" };
            if (bad != null) s.Add($"first {bad.name} local {bad.localPosition} {bad.localRotation} {bad.localScale} world {bad.position}");
            s.Add($"on {a.isActiveAndEnabled} human {a.isHuman} {a.humanScale} init {a.isInitialized} culling {a.cullingMode} speed {a.speed} root {a.applyRootMotion}");
            if (a.runtimeAnimatorController != null && a.isInitialized)
            {
                for (var l = 0; l < a.layerCount; l++)
                {
                    var i = a.GetCurrentAnimatorStateInfo(l); var w = l == 0 ? 1f : a.GetLayerWeight(l);
                    var to = "";
                    if (a.IsInTransition(l)) { var n = a.GetNextAnimatorStateInfo(l); var x = a.GetAnimatorTransitionInfo(l); to = $" to {n.shortNameHash} at {n.normalizedTime} of {n.length} by {x.normalizedTime} of {x.duration}"; }
                    if (l == 0 || w != 0f) s.Add($"layer {a.GetLayerName(l)} {w}: {i.shortNameHash} at {i.normalizedTime} of {i.length} x{i.speed}x{i.speedMultiplier}{to}");
                }
                s.Add(string.Join(" ", a.parameters.Where(p => p.type == AnimatorControllerParameterType.Float).Select(p => p.name + "=" + a.GetFloat(p.nameHash))));
                s.Add($"body {a.bodyPosition} velocity {a.velocity}");
            }
            if (a.GetComponent<Fighter>() is { } f) s.Add($"fighter {(f.Ready ? "ready" : "not ready")} state {f.Current ?? "none"} shift {f.TurnShift} turn {f.TurnAngle} at {(f.Body != null ? f.Body.position.ToString() : "no body")}");
            return string.Join("; ", s);
        }
    }
}
