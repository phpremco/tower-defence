using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Batch C3-L2 in data, for a project the full generator is never run on: Northern Crown's levels 6 to 10 from their
    /// specs (LevelSpecs.North.06_10.cs) with maps, landmarks, baked ground, map sites, story rows and waves
    /// (<see cref="ApplyNorthLevels"/>), the crevasse of Blue Crevasse drawn up to its road, and each level's own variant of
    /// the continent's set. Run <see cref="ApplyRoundC3B1Art"/> and <see cref="ApplyRoundC3B1Data"/> before it. Safe to run
    /// again. Texts the English table lacks are printed as "key = text".
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] NorthBatchTwo = { "C3_06", "C3_07", "C3_08", "C3_09", "C3_10" };

        private const string NorthCausewayLevel = "C3_07";

        [MenuItem("Tools/Generate/C3-L2 Northern Crown levels 6 to 10")]
        public static void ApplyRoundC3L2Menu() => Debug.Log(ApplyRoundC3L2());

        public static string ApplyRoundC3L2()
        {
            var report = new StringBuilder();
            report.Append(ApplyNorthLevels(NorthBatchTwo));
            report.Append(ApplyCausewayWater(NorthCausewayLevel)).Append('\n');
            report.Append(ApplyLookVariants(NorthBatchTwo));
            return report.ToString();
        }
    }
}
