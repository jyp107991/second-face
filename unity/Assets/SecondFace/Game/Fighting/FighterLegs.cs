using UnityEngine;

namespace SecondFace.Game.Fighting
{
    /// <summary>
    /// The fighter's legs, before the arms' clearance (item 3b, 2026-12-19): at order 8, after the animation, the foot plant (-20),
    /// the gaze (0) and the hands' curl (5), before ClearanceSystem's batch (9) and ArmClearance (10), it runs the first half of
    /// <see cref="Fighter"/>'s late pass (<see cref="Fighter.LegsPass"/>: the play's bookkeeping, the hips' sink and the legs' IK), so
    /// the clearance holds the arms off the thighs and hips this frame draws. Added by <see cref="Fighter.Bind"/>.
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class FighterLegs : MonoBehaviour
    {
        private Fighter _f;

        private void Awake() => _f = GetComponent<Fighter>();

        private void LateUpdate()
        {
            if (_f != null && _f.isActiveAndEnabled) _f.LegsPass();
        }
    }
}
