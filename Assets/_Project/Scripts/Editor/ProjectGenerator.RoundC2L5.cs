using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// Batch C2-L5 in data, for a project the full generator is never run on: Ashen Reach's finale, Matriarch's Caldera
    /// (C2_20), from its spec (LevelSpecs.Ashen.20.cs), as ApplyRoundC2L4 made levels 16 to 19. One step, safe to run again:
    /// the level with its map, landmark, baked ground, map site, story rows and the dialogues behind them
    /// (ApplyCampaignLevels), then the continent's look kit over every theme again (it now holds the brood spire, so the
    /// environment set and the variants of levels 1 to 19 gain that entry). The waves of every level outside the batch stay
    /// as they are stored (see ApplyRoundC2L1). Texts the English table lacks are printed as "key = text": add them to
    /// Resources/Localization/en.data.txt by hand and run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] AshenBatchFive = { "C2_20" };

        /// <summary>Imports the batch's level and puts the themes back on the look kit; returns the reports.</summary>
        public static string ApplyRoundC2L5()
        {
            var report = new System.Text.StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(AshenBatchFive);
            report.Append(ApplyCampaignLevels(AshenBatchFive));
            report.Append(PutBack(stored)).Append('\n');
            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }
    }
}
