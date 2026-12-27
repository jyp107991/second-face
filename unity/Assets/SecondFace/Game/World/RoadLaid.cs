using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>A road's strip as it was laid on its stretch of land, kept with it: a place's water takes pieces out of what is drawn and walked
    /// while the place stands (<see cref="ChunkTerrain.SetHoles"/>), and they come back when it goes.</summary>
    public sealed class RoadLaid : MonoBehaviour
    {
        public List<int> Triangles;
    }
}
