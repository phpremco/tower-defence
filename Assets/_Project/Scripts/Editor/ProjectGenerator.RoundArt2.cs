using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round ART2, the targeted step for a project the full generator is never run on: rBLD's fifty Blender pieces join the
    /// landmark lists of Crystal Plains, Ashen Reach and Northern Crown, the dressed levels' environment variants and mists
    /// are written again from their looks (<see cref="LookSpec.SetPieces"/>), and the themes of the Crystal Plains levels
    /// whose look this round gave them are rebuilt. Levels and waves are not touched. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels whose dressing this round writes (environment variants and mists).</summary>
        public static readonly string[] RoundArt2Levels =
        {
            "C1_01", "C1_02", "C1_03", "C1_04", "C1_05", "C1_06", "C1_07", "C1_08", "C1_09", "C1_10",
            "C1_11", "C1_12", "C1_13", "C1_14", "C1_15", "C1_16", "C1_17", "C1_18", "C1_19", "C1_20",
            "C2_01", "C2_02", "C2_03", "C2_04", "C2_05", "C2_06", "C2_07", "C2_08", "C2_09", "C2_10",
            "C2_11", "C2_12", "C2_13", "C2_14", "C2_15", "C2_16", "C2_17", "C2_18", "C2_19", "C2_20",
            "C3_01", "C3_02", "C3_03", "C3_04", "C3_05", "C3_06", "C3_07", "C3_08", "C3_09", "C3_10",
            "C3_11", "C3_12", "C3_13", "C3_14", "C3_15", "C3_16", "C3_17", "C3_19",
        };

        /// <summary>The Crystal Plains levels that wore the continent's look unchanged and now have one of their own (themes rebuilt).</summary>
        public static readonly string[] RoundArt2Themes = { "C1_01", "C1_02", "C1_03", "C1_04", "C1_05", "C1_06", "C1_07", "C1_09" };

        [MenuItem("Tools/Generate/ART2 rBLD pieces and map dressing")]
        public static void ApplyRoundArt2Menu() => Debug.Log(ApplyRoundArt2());

        /// <summary>Syncs and builds the round's pieces, then writes the levels' dressing and looks; returns what it did.</summary>
        public static string ApplyRoundArt2()
        {
            string report = string.Empty;
            foreach (string continent in new[] { "C1", "C2", NorthKey })
            {
                report += $"{continent} landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(continent)}\n";
            }

            report += ApplyLookVariants(RoundArt2Levels);
            report += $"themes {ApplyThemeLooks(RoundArt2Themes)}\n";
            AssetDatabase.SaveAssets();
            return report;
        }
    }
}
