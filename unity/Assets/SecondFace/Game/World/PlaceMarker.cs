using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>A named point or area of a place the game uses (Core PlacePlan.Marker): a spawn, an exit, a trigger, a
    /// schedule spot, a talk or container prop, a person's post. Its transform is the point; an area's size is in
    /// <see cref="Size"/> (x across, y along z), centred on it.</summary>
    public sealed class PlaceMarker : MonoBehaviour
    {
        public string Kind;
        public string Id;
        /// <summary>What it refers to: an exit's destination, a person's definition.</summary>
        public string Ref;
        public Vector2 Size;
        /// <summary>Whoever stands here stands the way it is turned (Core <see cref="Core.World.Headings"/>).</summary>
        public bool Turned;
        /// <summary>The map it comes from (a place may hold two: a shelter under its mouth).</summary>
        public string Map;
        /// <summary>Of the view from behind one who comes in here, how much something tall stands before, at each heading (spawns; Core PlaceSight).</summary>
        public byte[] Shut;
        /// <summary>The camera's heading here for one that was meant: turned to the nearest that is open, where a front stands before it.</summary>
        public float Open(float yaw) => (float)Core.World.PlaceSight.Open(Shut, yaw);
    }
}
