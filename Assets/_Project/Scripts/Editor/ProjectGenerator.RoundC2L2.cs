using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// Batch C2-L2 in data, for a project the full generator is never run on: Ashen Reach's levels 6 to 10 from their
    /// specs (LevelSpecs.Ashen.06_10.cs), as ApplyRoundC2L1 made its first five. One step, safe to run again: the
    /// levels with their maps, landmarks, baked ground, map sites and story rows (ApplyCampaignLevels), the lava drawn
    /// against Kiln Run's two spans and Hearthbreak's causeway, then the continent's look kit over every theme again
    /// (it now holds five more landmarks and the span pieces, so the environment set and the variants of levels 1 to 5
    /// gain those entries). The waves of every level outside the batch stay as they are stored (see ApplyRoundC2L1).
    /// Texts the English table lacks are printed as "key = text": add them to Resources/Localization/en.data.txt by
    /// hand and run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] AshenBatchTwo = { "C2_06", "C2_07", "C2_08", "C2_09", "C2_10" };

        /// <summary>The level of the batch whose road crosses its river on spans, and the one with a causeway through its lake.</summary>
        public const string AshenSpanLevel = "C2_06";
        public const string AshenCausewayLevel = "C2_07";

        /// <summary>
        /// Writes the fire and sand creatures again (the two level bosses reach the guns from this batch on), imports the
        /// batch's levels, draws the lava against their crossings and puts the themes back on the look kit; returns the reports.
        /// </summary>
        public static string ApplyRoundC2L2()
        {
            var report = new System.Text.StringBuilder();
            report.Append(ApplyRoundC2F2());
            Dictionary<string, byte[]> stored = WavesOutside(AshenBatchTwo);
            report.Append(ApplyCampaignLevels(AshenBatchTwo));
            report.Append(PutBack(stored)).Append('\n');
            report.Append(ApplySpanShoulders(AshenSpanLevel)).Append('\n');
            report.Append(ApplyCausewayWater(AshenCausewayLevel)).Append('\n');
            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }
    }
}
