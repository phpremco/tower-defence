using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// The C2 balance round in data: any of Ashen Reach's levels imported again from their specs, as each batch round made
    /// them (ApplyRoundC2L1 to ApplyRoundC2L5), with the same after-steps where a level has them (the span shoulders of
    /// Kiln Run and Twin Calderas, the causeway water of Hearthbreak). The waves of every level outside the list stay as
    /// they are stored (see ApplyRoundC2L1). Safe to run again: unchanged specs change no file.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Imports the named Ashen Reach levels again and puts the themes back on the look kit; returns the reports.</summary>
        public static string ApplyRoundC2Balance(params string[] keys)
        {
            var report = new System.Text.StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(keys);
            report.Append(ApplyCampaignLevels(keys));
            report.Append(PutBack(stored)).Append('\n');
            var mine = new HashSet<string>(keys);
            foreach (string span in new[] { AshenSpanLevel, AshenCalderaSpanLevel })
            {
                if (mine.Contains(span))
                {
                    report.Append(ApplySpanShoulders(span)).Append('\n');
                }
            }

            if (mine.Contains(AshenCausewayLevel))
            {
                report.Append(ApplyCausewayWater(AshenCausewayLevel)).Append('\n');
            }

            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }
    }
}
