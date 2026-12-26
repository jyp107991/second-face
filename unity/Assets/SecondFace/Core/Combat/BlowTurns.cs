using System.Collections.Generic;

namespace SecondFace.Core.Combat
{
    /// <summary>Where a blow lands against the front of the body that strikes it (degrees about up, + to the right), per state and sex: the captured
    /// fighters struck at somebody who stood a little to one side of them, a man's one-handed thrust 37 degrees to his right. The logic faces a striker
    /// at the target's heading less it, as <see cref="AimBlades"/> does for a gun, so the blow ends on the target and not beside it (docs/qa/v1.md V50).
    /// Read off the game's own people at the blow's beat by StepInPlayTests.AtTheBeatTheBlowReachesTheBody (blows.csv, point_off_target_deg, the mean
    /// over the weapons a state is struck with; run 51905714447, 2026-12-26). A new clip is read again and its row goes here; 0 for any other state.</summary>
    public static class BlowTurns
    {
        public static double Of(string state, bool female) => state != null && Table.TryGetValue(state + (female ? "/f" : "/m"), out var d) ? d : 0.0;
        /// <summary>Every row, keyed "state/sex" (tests).</summary>
        public static IEnumerable<KeyValuePair<string, double>> All => Table;

        private static readonly Dictionary<string, double> Table = new()
        {
            ["unarmed_jab/m"] = -9.4, ["unarmed_cross/m"] = -10.2, ["unarmed_cross_b/m"] = -11.0, ["unarmed_hook_l/m"] = -11.9, ["unarmed_uppercut_l/m"] = -5.3, ["unarmed_uppercut_r/m"] = -12.1,
            ["melee_slash/m"] = 8.5, ["melee_strike/m"] = 37.2, ["club2_strike/m"] = 7.1, ["club2_strike_b/m"] = 7.1,
            ["unarmed_cross/f"] = 23.7, ["melee_slash/f"] = 8.6, ["melee_strike/f"] = 23.7, ["club2_strike/f"] = 9.3, ["club2_strike_b/f"] = 9.3,
        };
    }
}
