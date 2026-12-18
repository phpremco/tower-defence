using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round ART, the targeted step for a project the full generator is never run on: rC3ART2's signature props of Northern
    /// Crown's levels 16 to 20 join the continent's landmark pieces, and those levels' environment variants, mists and themes
    /// are written again from their looks (the dressing of <see cref="LookSpec.SetPieces"/>, Crown Stair's dusk).
    /// Levels and waves are not touched. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this round dresses (their themes are rewritten from the same looks, so only Crown Stair's changes).</summary>
        public static readonly string[] RoundArtLevels = { "C3_16", "C3_17", "C3_18", "C3_19", "C3_20" };

        [MenuItem("Tools/Generate/ART Northern Crown 16 to 20 dressing")]
        public static void ApplyRoundArtMenu() => Debug.Log(ApplyRoundArt());

        /// <summary>Syncs and builds the round's pieces, then writes the levels' looks; returns what it did.</summary>
        public static string ApplyRoundArt()
        {
            string report = $"landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(NorthKey)}\n";
            report += ApplyLookVariants(RoundArtLevels);
            report += $"themes {ApplyThemeLooks(RoundArtLevels)}\n";
            AssetDatabase.SaveAssets();
            return report;
        }
    }
}
