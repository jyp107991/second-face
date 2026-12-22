using System;
using System.Collections;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>
    /// What stands behind the title: a place of the world seen from above, as the game sees it, the camera going slowly round
    /// it. The place is the one the player goes on from (the last save's; a new game's first), so what is brought in for the
    /// picture is what the game needs a moment later, and a character made at leisure begins without a wait. Until the
    /// ground, the place and its things are in, <see cref="In"/> is false and the title keeps its own dark cover (the bare
    /// pool of ground used to show: a grey slab across half the screen).
    /// </summary>
    public sealed class TitleView : MonoBehaviour
    {
        /// <summary>The camera over the place: how steep, how far, how fast round (degrees a second), and how much of the screen's
        /// width the title's band covers (the place is kept in the middle of the rest).</summary>
        public const float Pitch = 38f, Distance = 44f, Turn = 1.2f, Band = 0.44f;
        private const float LoadTimeout = 90f;

        public WorldStage Stage;
        public Func<string, bool> Built;
        /// <summary>Whether it is still wanted (no game begun, no measuring tour).</summary>
        public Func<bool> Wanted;
        public string Place;
        /// <summary>The place's hour (a night is shown at dusk: a dark title shows nothing).</summary>
        public double Hour = 7;

        /// <summary>The place is in and the camera on it.</summary>
        public bool In { get; private set; }

        private float _yaw = 35f;
        /// <summary>The point looked at, from the place's own centre (the world may be moved under it: WorldOrigin).</summary>
        private Vector3 _from;

        private IEnumerator Start()
        {
            while (Stage != null && !Stage.Raised) yield return null;
            if (!Go || Stage.World == null || Place == null || !Stage.World.Layout.Places.ContainsKey(Place)) yield break;
            Stage.Clock.SetHour(Hour < 6.5 || Hour > 19 ? 19 : Hour);
            WorldOrigin.Rebase(WorldOrigin.ShiftFor(WorldOrigin.ToUnity(Stage.World.PlaceCentreWorld(Place))));
            yield return Stage.WaitAround(Stage.World.PlaceCentre(Place), Built == null || Built(Place) ? Place : null, LoadTimeout);
            if (!Go) yield break;
            var spawn = Stage.Marker(Place, "spawn");
            var centre = Stage.World.PlaceCentre(Place);
            var look = Stage.Heart(Place, spawn != null ? spawn.Map : null) ?? (spawn != null ? spawn.transform.position : centre);
            _from = look - centre;
            yield return Stage.WaitAround(look, null, LoadTimeout);
            if (!Go) yield break;
            In = true;
            Aim();
        }

        private bool Go => Stage != null && Stage.Camera != null && (Wanted == null || Wanted());

        private void LateUpdate()
        {
            if (!In || !Go) return;
            _yaw += Turn * Time.unscaledDeltaTime;
            Aim();
        }

        private void Aim()
        {
            var cam = Stage.Camera;
            var turned = Quaternion.Euler(Pitch, _yaw, 0f);
            var at = Stage.World.PlaceCentre(Place) + _from;
            // the place in the middle of what the band leaves free: the camera looks that much to its left
            var half = Distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            var from = at - turned * Vector3.right * (half * Band) - turned * Vector3.forward * Distance;
            from.y = Mathf.Max(from.y, Stage.Ground(from, from.y) + 4f);
            cam.transform.SetPositionAndRotation(from, turned);
        }

        /// <summary>The game takes the camera and the world over.</summary>
        public void End()
        {
            StopAllCoroutines();
            In = false;
            enabled = false;
            Destroy(this);
        }
    }
}
