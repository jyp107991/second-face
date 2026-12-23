using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>A body's portrait for the pages, let go with the body it is of: a portrait is kept by the body, and people are made and
    /// put away all day long (six of the walker's and one of every person looked at stayed in memory after each round of the places,
    /// the long play of 2026-12-22).</summary>
    [DisallowMultipleComponent]
    public sealed class FacePictures : MonoBehaviour
    {
        public static RenderTexture Of(GameObject person)
        {
            if (person == null) return null;
            if (!person.TryGetComponent<FacePictures>(out _)) { person.AddComponent<FacePictures>(); TheirAge.ForPicture(person); }
            return Portraits.Of(person);
        }

        private void OnDestroy() => Portraits.Forget(gameObject);
    }
}
