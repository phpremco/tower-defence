using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// Batch C2-L3 in data, for a project the full generator is never run on: Ashen Reach's levels 11 to 15 from their
    /// specs (LevelSpecs.Ashen.11_15.cs), as ApplyRoundC2L2 made levels 6 to 10. One step, safe to run again: the levels
    /// with their maps, landmarks, baked ground, map sites, story rows and the dialogues behind them (ApplyCampaignLevels),
    /// the lava drawn against Twin Calderas' span, then the continent's look kit over every theme again (it now holds five
    /// more landmarks, so the environment set and the variants of levels 1 to 10 gain those entries). Furnace Wells grants
    /// the Decoy Beacon and Twin Calderas the Dash. The waves of every level outside the batch stay as they are stored (see
    /// ApplyRoundC2L1). Texts the English table lacks are printed as "key = text": add them to
    /// Resources/Localization/en.data.txt by hand and run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] AshenBatchThree = { "C2_11", "C2_12", "C2_13", "C2_14", "C2_15" };

        /// <summary>The level of the batch whose middle road crosses the lava between its calderas on a span.</summary>
        public const string AshenCalderaSpanLevel = "C2_14";

        /// <summary>Imports the batch's levels, draws the lava against the span and puts the themes back on the look kit; returns the reports.</summary>
        public static string ApplyRoundC2L3()
        {
            var report = new System.Text.StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(AshenBatchThree);
            report.Append(ApplyCampaignLevels(AshenBatchThree));
            report.Append(PutBack(stored)).Append('\n');
            report.Append(ApplySpanShoulders(AshenCalderaSpanLevel)).Append('\n');
            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }
    }
}
