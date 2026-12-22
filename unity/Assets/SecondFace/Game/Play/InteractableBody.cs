using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>The solid shape of a thing that can be acted on: a finger on it means the thing (<see cref="Interactable.Stands"/>).</summary>
    public sealed class InteractableBody : MonoBehaviour
    {
        public Interactable Of;
    }
}
