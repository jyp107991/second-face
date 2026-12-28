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

        /// <summary>A blanket with goods laid out on it (Core <see cref="CityKit.City.Spread"/>): its middle, its size (y nothing) and its turn.</summary>
        [Serializable] public struct Blanket { public Vector3 At, Size; public float Yaw; }
        /// <summary>What is laid out on the floor and walked round (<see cref="LooseThings"/>).</summary>
        [HideInInspector] public Blanket[] Spread = Array.Empty<Blanket>();
        public static Blanket[] Kept(CityKit.City city) =>
            city == null ? Array.Empty<Blanket>() : city.Spread.Select(b => new Blanket { At = new Vector3(b.X, b.Y, b.Z), Size = new Vector3(b.W, 0f, b.D), Yaw = b.Yaw }).ToArray();

        /// <summary>The thick walls and the rock (Core <see cref="PlacePlan.Mass"/>), solid all through: the engine's ground is made of surfaces, and between the
        /// faces of a wall four metres thick lay a strip of floor with a way from end to end; who was set down beside such a wall stood in it (V183, 2026-12-28).</summary>
        [HideInInspector] public Blanket[] Blocks = Array.Empty<Blanket>();
        public static Blanket[] Kept(IEnumerable<PlacePlan.Mass> of) =>
            of.Select(m => new Blanket { At = new Vector3((m.X0 + m.X1) / 2f, m.Height / 2f, (m.Z0 + m.Z1) / 2f), Size = new Vector3(m.X1 - m.X0, m.Height, m.Z1 - m.Z0) }).ToArray();

        public const string Named = "floor ";
        /// <summary>How thick a box is (m): a body thrown down does not go through it between two frames.</summary>
        private const float Thick = 0.4f;

        public static Sheet[] Kept(IEnumerable<PlaceFloor.Sheet> of) =>
            of.Select(s => new Sheet { Floor = s.Floor, Area = new Vector4(s.X0, s.Z0, s.X1, s.Z1), Top = s.Top }).ToArray();

        /// <summary>Those of the places that stand (the walkable ground is built on a waded pool's floor too, <see cref="HoledGround"/>).</summary>
        public static readonly List<PlaceFloors> Live = new();
        private void OnEnable() => Live.Add(this);
        private void OnDisable() => Live.Remove(this);

        /// <summary>A sheet's box, in the place's own space.</summary>
        public static Vector3 Middle(Sheet s) => new((s.Area.x + s.Area.z) / 2f, s.Top - Thick / 2f, (s.Area.y + s.Area.w) / 2f);
        public static Vector3 Size(Sheet s) => new(Mathf.Abs(s.Area.z - s.Area.x), Thick, Mathf.Abs(s.Area.w - s.Area.y));

        private void Awake()
        {
            var by = new Dictionary<string, GameObject>();
            foreach (var s in Sheets)
            {
                if (!by.TryGetValue(s.Floor, out var go)) { by[s.Floor] = go = new GameObject(Named + s.Floor); go.transform.SetParent(transform, false); }
                var c = go.AddComponent<BoxCollider>();
                c.center = Middle(s); c.size = Size(s);
            }
        }
    }
}
