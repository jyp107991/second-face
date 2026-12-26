using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>A building of a place (PlaceBuilder): its footprint about its own position (x0, z0, x1, z1 on its walls'
    /// centrelines), the top of its floor and of its walls over it, and the roof that hides when someone is inside
    /// (<see cref="PlaceInteriors"/>). An underground one (a shelter, a mine's level) hides the surface while it is open.</summary>
    public sealed class PlaceBuilding : MonoBehaviour
    {
        public Vector4 Footprint;
        public float Floor, Height;
        /// <summary>The roof and everything kept on it (one child).</summary>
        public Transform Roof;
        /// <summary>Its doors and shutters (they would stand above walls cut away round the room).</summary>
        public Transform Fittings;
        public bool Underground;
        /// <summary>A whole map standing clear of its place, under its ground or over it: it is drawn while the player is in it
        /// (and one under the ground takes the surface away), but it is not opened itself; the buildings that stand in it are.</summary>
        public bool Cavern;
        /// <summary>How well lit it is under the ground, 0..1: a shelter 0, a clinic 1.</summary>
        public float Lit;
        /// <summary>The map it belongs to (a place may hold several).</summary>
        public string Map;

        /// <summary>The footprint as world bounds (places are not rotated).</summary>
        public Bounds WorldBounds
        {
            get
            {
                var o = transform.position;
                var min = new Vector3(Footprint.x, Floor - 0.5f, Footprint.y) + o;
                var max = new Vector3(Footprint.z, Height + 1.5f, Footprint.w) + o;
                var b = new Bounds(); b.SetMinMax(min, max);
                return b;
            }
        }
    }
}
