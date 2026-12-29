using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>A seated body's hands back on their thighs once everything that moves an arm has had its turn (<see cref="SeatFit.LayAgain"/>).</summary>
    // (11: after the arms' clearance (9, 10) and the idle's own arms (10))
    [DefaultExecutionOrder(11)]
    public sealed class SeatHands : MonoBehaviour
    {
        internal SeatFit Fit;
        private void LateUpdate() { if (Fit != null) Fit.LayAgain(); }
    }
}
