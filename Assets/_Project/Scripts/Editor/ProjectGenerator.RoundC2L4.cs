using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// Batch C2-L4 in data, for a project the full generator is never run on: Ashen Reach's levels 16 to 19 from their
    /// specs (LevelSpecs.Ashen.16_19.cs), as ApplyRoundC2L3 made levels 11 to 15. One step, safe to run again: the levels
    /// with their maps, landmarks, baked ground, map sites, story rows and the dialogues behind them (ApplyCampaignLevels),
    /// then the continent's look kit over every theme again (it now holds four more landmarks, so the environment set and
    /// the variants of levels 1 to 15 gain those entries). Ash Ring and Black Glass Mesa are the campaign's first maps
    /// with a split centre base (round C2-F1). The waves of every level outside the batch stay as they are stored (see
    /// ApplyRoundC2L1). Texts the English table lacks are printed as "key = text": add them to
    /// Resources/Localization/en.data.txt by hand and run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] AshenBatchFour = { "C2_16", "C2_17", "C2_18", "C2_19" };

        /// <summary>Imports the batch's levels and puts the themes back on the look kit; returns the reports.</summary>
        public static string ApplyRoundC2L4()
        {
            var report = new System.Text.StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(AshenBatchFour);
            report.Append(ApplyCampaignLevels(AshenBatchFour));
            report.Append(PutBack(stored)).Append('\n');
            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }
    }
}
