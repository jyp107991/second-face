using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.World;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The floors of a place's map made solid (Core <see cref="PlaceFloor"/>), as box colliders from the first frame: the feet stand on
    /// them, a fallen body and a dropped thing lie on them, a finger comes to them, and a step sounds of them (each box's object is
    /// named "floor" and what it is of). They are on the default layer: seen as the ground outside is.
    /// </summary>
    public sealed class PlaceFloors : MonoBehaviour
    {
        /// <summary>A sheet as it is kept with the place: its floor, its corners (x0, z0, x1, z1) and its top.</summary>
        [Serializable] public struct Sheet { public string Floor; public Vector4 Area; public float Top; }
        [HideInInspector] public Sheet[] Sheets = Array.Empty<Sheet>();

        public const string Named = "floor ";
        /// <summary>How thick a box is (m): a body thrown down does not go through it between two frames.</summary>
        private const float Thick = 0.4f;

        public static Sheet[] Kept(IEnumerable<PlaceFloor.Sheet> of) =>
            of.Select(s => new Sheet { Floor = s.Floor, Area = new Vector4(s.X0, s.Z0, s.X1, s.Z1), Top = s.Top }).ToArray();

        private void Awake()
        {
            var by = new Dictionary<string, GameObject>();
            foreach (var s in Sheets)
            {
                if (!by.TryGetValue(s.Floor, out var go)) { by[s.Floor] = go = new GameObject(Named + s.Floor); go.transform.SetParent(transform, false); }
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3((s.Area.x + s.Area.z) / 2f, s.Top - Thick / 2f, (s.Area.y + s.Area.w) / 2f);
                c.size = new Vector3(s.Area.z - s.Area.x, Thick, s.Area.w - s.Area.y);
            }
        }
    }
}
