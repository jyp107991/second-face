using System.Collections.Generic;

namespace SecondFace.Core.Combat
{
    /// <summary>Where a blow lands against the front of the body that strikes it (degrees about up, + to the right), per state and sex: the captured
    /// fighters struck at somebody who stood a little to one side of them, a man's one-handed thrust 26 degrees to his right. The logic faces a striker
    /// at the target's heading less it, as <see cref="AimBlades"/> does for a gun, so the blow ends on the target and not beside it (docs/qa/v1.md V50).
    /// Read off the game's own people at the blow's beat by StepInPlayTests.AtTheBeatTheBlowReachesTheBody (blows.csv, point_off_target_deg, the mean
    /// over the weapons a state is struck with; run 51905714447, 2026-12-26; the men's one-handed ones from run 52062512626, 2026-12-27, from where the
    /// striker stood as the blow began: his thrust steps in, and by where the step had carried him it was turned 11 degrees too far). A new clip is read again and its row goes here; 0 for any other state.</summary>
    public static class BlowTurns
    {
        public static double Of(string state, bool female) => state != null && Table.TryGetValue(state + (female ? "/f" : "/m"), out var d) ? d : 0.0;
        /// <summary>Every row, keyed "state/sex" (tests).</summary>
        public static IEnumerable<KeyValuePair<string, double>> All => Table;

        private static readonly Dictionary<string, double> Table = new()
        {
            // (a man's one-two: the cross from where he stood as it began, and the jab on the same line; read off the clip laid over the game's own arcs, 2026-12-27)
            ["unarmed_onetwo/m"] = -7.7,
            ["melee_slash/m"] = 6.5, ["melee_strike/m"] = 26.2, ["club2_strike/m"] = 7.9, ["club2_strike_b/m"] = 7.9,
            ["unarmed_cross/f"] = 23.7, ["melee_slash/f"] = 8.6, ["melee_strike/f"] = 23.7, ["club2_strike/f"] = 9.95, ["club2_strike_b/f"] = 9.95,
        };
    }
}
