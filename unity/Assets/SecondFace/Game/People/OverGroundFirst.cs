using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>TEMP get-up pick 5 (docs/qa/picks/getup5.txt): <see cref="OverGround"/>'s pass before the arms' clearance (9 and 10), after the way back from the lying pose (-1) and the fingers (5).</summary>
    [DefaultExecutionOrder(7)]
    public sealed class OverGroundFirst : MonoBehaviour
    {
        internal OverGround Of;
        private void LateUpdate() { if (OverGround.PickFirst && Of != null && Of.enabled) Of.First(); }
    }
}
