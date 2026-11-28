using System;

namespace Game.Balance
{
    /// <summary>
    /// What a burrowing finale boss's last burrow costs the defence, for the finale model (S5 3.8): the gates it
    /// passes under are derived from the level's own gate shares and the road share it surfaces at, never typed in,
    /// and weighed by how often the modelled player breaks the weak point and cancels that burrow
    /// (<see cref="BalanceRules.WeakPointCancelRate"/>, a rule per difficulty and not a measurement: the bots do not
    /// play the window).
    /// </summary>
    public static class BurrowRule
    {
        /// <summary>Gates of a road that stand between two road shares (after the first, up to and with the second).</summary>
        /// <param name="gateShares">Share of the road at which each gate stands, 0 to 1.</param>
        public static int GatesBetween(float[] gateShares, float fromShare, float toShare)
        {
            int gates = 0;
            for (int i = 0; gateShares != null && i < gateShares.Length; i++)
            {
                gates += gateShares[i] > fromShare && gateShares[i] <= toShare ? 1 : 0;
            }

            return gates;
        }

        /// <summary>
        /// Gates the last burrow is expected to pass under: those between where it dives and where it surfaces, times
        /// the share of fights in which the player does not cancel it. Zero for a boss whose last burrow stays in the zone.
        /// </summary>
        /// <param name="diveShare">Share of its road it has covered when its bar reaches the last threshold.</param>
        /// <param name="surfaceShare">Share of its road at the rock at the head of the second line.</param>
        /// <param name="cancelRate">Share of fights in which the window before the last burrow is broken, 0 to 1.</param>
        public static float ExpectedGatesBypassed(float[] gateShares, float diveShare, float surfaceShare, float cancelRate)
        {
            float held = Math.Max(0f, Math.Min(1f, cancelRate));
            return GatesBetween(gateShares, diveShare, surfaceShare) * (1f - held);
        }

        /// <summary>
        /// Share of its road a boss has covered when its bar is down to a threshold, when it loses health evenly over
        /// the stretch it is under fire: from where the first gun reaches it to the last gate. A first reading for the
        /// finale model; the as-played finale probe replaces it per difficulty.
        /// </summary>
        public static float ShareAtThreshold(float threshold, float firstFireShare, float lastGateShare)
        {
            float lost = 1f - Math.Max(0f, Math.Min(1f, threshold));
            return firstFireShare + (lastGateShare - firstFireShare) * lost;
        }
    }
}
