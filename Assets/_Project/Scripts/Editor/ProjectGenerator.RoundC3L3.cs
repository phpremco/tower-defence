using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Batch C3-L3 in data (round C3-H4), for a project the full generator is never run on: Northern Crown's levels 11 to 15
    /// from their specs (LevelSpecs.North.11_15.cs) with maps, landmarks, baked ground, map sites, story rows and waves, and
    /// each level's own variant of the continent's set. Run <see cref="ApplyRoundC3F5"/>, <see cref="ApplyRoundC3F7"/> and
    /// <see cref="ApplyRoundC3F8"/> before it. Safe to run again. Texts the English table lacks are printed as "key = text".
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] NorthBatchThree = { "C3_11", "C3_12", "C3_13", "C3_14", "C3_15" };

        [MenuItem("Tools/Generate/C3-L3 Northern Crown art, levels 11 to 15")]
        public static void ApplyRoundC3L3ArtMenu() => Debug.Log(ApplyRoundC3L3Art());

        [MenuItem("Tools/Generate/C3-L3 Northern Crown levels 11 to 15")]
        public static void ApplyRoundC3L3Menu() => Debug.Log(ApplyRoundC3L3());

        /// <summary>The landmarks and ground layers of round C3ART2 that levels 11 to 15 wear, and the Glazeback's corrupted skin; run it before <see cref="ApplyRoundC3L3"/>.</summary>
        public static string ApplyRoundC3L3Art()
        {
            string report = $"landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(NorthKey)}\n";
            // C3-F7 built the Glazeback's plain art only; its stand-in body (the Shardback's) has a baked corrupted skin, so the
            // catalog also lists Glazeback_Corrupted, which needs its own art (CreatureArtTests).
            report += $"Glazeback's corrupted skin built {BlenderArtBuilder.RebuildOnly(GlazebackId + BlenderArtCatalog.CorruptedSuffix)}\n";
            AssetDatabase.SaveAssets();
            return report;
        }

        public static string ApplyRoundC3L3()
        {
            var report = new StringBuilder();
            report.Append(ApplyNorthLevels(NorthBatchThree));
            report.Append(ApplyLookVariants(NorthBatchThree));
            return report.ToString();
        }
    }
}
