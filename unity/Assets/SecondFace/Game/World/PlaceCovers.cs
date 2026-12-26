using System;
using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>
    /// What stops a shot and an eye in a place (Core <see cref="PlaceCover"/>: its walls, blocks and what lies about, by one rule),
    /// as box colliders, all of them from the first frame. The fight's rays find them (they are on a layer of the default ones);
    /// a finger's and a camera's do not (<see cref="Seen"/>): a wall cut away before the player still stops a bullet, but what is
    /// behind it is seen and can be tapped.
    /// </summary>
    public sealed class PlaceCovers : MonoBehaviour
    {
        /// <summary>The boxes as <see cref="PlaceCover.Pack"/> keeps them.</summary>
        [HideInInspector] public byte[] Boxes = Array.Empty<byte>();

        public const int Layer = 8;
        /// <summary>All that is seen: every layer but these boxes'.</summary>
        public const int Seen = ~(1 << Layer);

        /// <summary>Whether nothing solid stands between an eye and a point: the fight's line and a watcher's are one. People's own
        /// bodies (their ragdolls' colliders) do not stop it, and it ends a little short of the point.</summary>
        public static bool Open(Vector3 eye, Vector3 at)
        {
            var dir = at - eye; if (dir.magnitude < 0.5f) return true;
            foreach (var h in Physics.RaycastAll(eye, dir.normalized, dir.magnitude - 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<Animator>() == null) return false;
            return true;
        }

        /// <summary>The boxes standing.</summary>
        public int Count { get; private set; }

        private void Awake()
        {
            // (a box collider turns with its object alone: those of one turn share one)
            var by = new Dictionary<int, GameObject>(); Count = Boxes.Length / PlaceCover.Bytes;
            for (var k = 0; k < Count; k++)
            {
                var b = PlaceCover.Unpack(Boxes, k); var turn = Mathf.RoundToInt(b.Yaw);
                if (!by.TryGetValue(turn, out var go))
                {
                    by[turn] = go = new GameObject($"cover {turn}") { layer = Layer };
                    go.transform.SetParent(transform, false); go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                }
                var c = go.AddComponent<BoxCollider>();
                c.center = Quaternion.Euler(0f, -turn, 0f) * new Vector3(b.X, b.Y, b.Z); c.size = new Vector3(b.Sx, b.Sy, b.Sz);
            }
        }
    }
}
