using System.Collections;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The picture in a phone's shape (20:9) for the tests that play the game as a player does. The editor without a window draws 640 by 480, where the
    /// interface, scaled by the picture's height, covers half as much again of its width as on a phone; what a finger reaches is another matter there.
    /// </summary>
    public static class PhoneShape
    {
        public const int Width = 1600, Height = 720;

        public static IEnumerator Take()
        {
#if UNITY_EDITOR
            if (Screen.width == Width && Screen.height == Height) yield break;
            try { UnityEditor.PlayModeWindow.SetCustomRenderingResolution(Width, Height, "phone"); }
            catch (System.Exception e) { Debug.LogWarning("PhoneShape: " + e.Message); }
            yield return null; yield return null;
            Debug.Log($"PhoneShape: the picture is {Screen.width} by {Screen.height}");
#else
            yield break;
#endif
        }
    }
}
