using System.Collections;
using SecondFace.Core.Content;
using SecondFace.Core.World;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// A photograph the story takes of the player (the content's <c>photo</c>, <c>{ place, spot }</c>): a lens above and ahead
    /// of them sees them where they stand, once they have been set down there; the flash goes, and the print lies on the
    /// screen a while (<see cref="PrintCard"/>). The walk and whatever is being said go on.
    /// </summary>
    public static class Photograph
    {
        /// <summary>The lens: ahead of the player and over them (m), looking down on them at about 37°.</summary>
        public const float Ahead = 3.9f, Over = 4.1f, Lens = 32f;
        /// <summary>The picture's size (pixels, 4 by 3).</summary>
        public const int Width = 960, Height = 720;
        /// <summary>The longest the player's coming is waited for, how far the spot may be from where they were set down, and the
        /// breath before the flash.</summary>
        public const float Wait = 30f, Near = 15f, Breath = 0.9f;

        /// <summary>The card of the last one taken (null before; tests read it).</summary>
        public static PrintCard Last { get; private set; }

        /// <summary>Takes it (run by the walkabout; <paramref name="still"/> false: the game it was for has gone).</summary>
        public static IEnumerator Take(Walkabout w, string place, string spot, System.Func<bool> still)
        {
            yield return null;
            var t = Time.unscaledTime;
            while (still() && !(w.Placed && w.Ready) && Time.unscaledTime - t < Wait) yield return null;
            if (!still() || w.Walker == null || UIService.Instance == null) yield break;
            // the few steps to the spot, before anyone sees (the card of the place's name is only now going)
            if (Spot(w, place, spot) is { } at && (at - w.Walker.transform.position).magnitude < Near && NavMesh.SamplePosition(at, out var hit, 1.5f, NavMesh.AllAreas)
                && w.Walker.Agent.isOnNavMesh) w.Walker.Agent.Warp(hit.position);
            for (var s = 0f; s < Breath && still(); s += Time.unscaledDeltaTime) yield return null;
            if (!still() || w.Walker == null || UIService.Instance == null) yield break;
            var picture = Picture(w);
            if (picture == null) yield break;
            var ui = UIService.Instance;
            var card = Last = ui.Open(new PrintCard(picture));
            while (card.IsOpen && card.Tick(Mathf.Min(0.05f, Time.unscaledDeltaTime))) yield return null;
            // (only the card goes: whatever was opened over it stays)
            if (card.IsOpen) ui.Dismiss(card);
        }

        /// <summary>What the lens sees now: the player, from ahead and above, no wall between.</summary>
        public static RenderTexture Picture(Walkabout w)
        {
            var main = w.Stage != null ? w.Stage.Camera : null;
            if (main == null || w.Walker == null) return null;
            var head = ConversationCamera.Head(w.Walker.transform);
            var chest = Vector3.Lerp(w.Walker.transform.position, head, 0.7f);
            var to = w.Walker.transform.position + w.Walker.transform.forward * Ahead + Vector3.up * Over;
            var way = to - head;
            // (a wall nearer than the lens: it hangs on it)
            foreach (var h in Physics.RaycastAll(head, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<Animator>() == null && (h.point - head).sqrMagnitude < (to - head).sqrMagnitude) to = h.point - way.normalized * 0.3f;
            var go = new GameObject("lens");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(main);
                cam.enabled = false;
                cam.targetTexture = null;
                cam.fieldOfView = Lens;
                cam.aspect = (float)Width / Height;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                go.transform.SetPositionAndRotation(to, Quaternion.LookRotation(chest - to, Vector3.up));
                return CameraPicture.Take(cam, Width, Height);
            }
            finally { Object.Destroy(go); }
        }

        /// <summary>Where a map's spot is (its marker, else by the map's plan about its place's middle); null when nothing says.</summary>
        private static Vector3? Spot(Walkabout w, string map, string spot)
        {
            var place = w.PlaceOf(map);
            if (place == null || spot == null) return null;
            var go = w.Stage.Streamer?.PlaceSpawner?.Instance(place);
            if (go != null)
                foreach (var m in go.GetComponentsInChildren<PlaceMarker>())
                    if (m.Kind == "spot" && m.Id == spot && (m.Map == map || string.IsNullOrEmpty(m.Map))) return m.transform.position;
            if (!Registry.Maps.TryGetValue(map, out var def) || def.Spots == null || !def.Spots.TryGetValue(spot, out var t)) return null;
            var (x, z) = PlacePlan.TileCentre(def, t.X, t.Y);
            var at = w.Stage.World.PlaceCentre(place) + new Vector3(x, 0f, z);
            at.y = w.Stage.Ground(at, at.y);
            return at;
        }
    }
}
