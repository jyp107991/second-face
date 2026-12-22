using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>A place's own meshes in one file (PlaceBuilder puts them in it): written in binary though the project writes
    /// text, half the size of the same meshes in hexadecimal and one import instead of a hundred.</summary>
    [PreferBinarySerialization]
    public sealed class PlaceMeshes : ScriptableObject { }
}
