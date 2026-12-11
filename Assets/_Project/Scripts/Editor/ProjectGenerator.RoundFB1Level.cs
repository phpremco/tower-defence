using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// Round FB1's level change in data: Glassdune Pass (C2_03) imported again from its spec, as
    /// <see cref="ApplyRoundC2L1"/> imported the batch. The import solves the whole campaign's waves, so every other
    /// level's wave file is put back byte for byte, and the continent's look kit goes over the themes again. Safe to run
    /// again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private static readonly string[] RoundFB1Levels = { "C2_03" };

        public static string ApplyRoundFB1Level()
        {
            var report = new System.Text.StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(RoundFB1Levels);
            report.Append(ApplyCampaignLevels(RoundFB1Levels));
            report.Append(PutBack(stored)).Append('\n');
            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }
    }
}
