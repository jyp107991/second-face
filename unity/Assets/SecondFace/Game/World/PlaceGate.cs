using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>A gate across a street the story keeps shut for now (Core PlaceGates): it stands, and holds the way, until its
    /// exit's condition holds.</summary>
    public sealed class PlaceGate : MonoBehaviour
    {
        /// <summary>The exit it stands at (Core PlaceExits: map#number).</summary>
        public string Way;
    }
}
