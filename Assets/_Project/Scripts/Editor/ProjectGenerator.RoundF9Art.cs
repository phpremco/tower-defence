using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The art of round F9 (rC3ART2 IMPORT sections 1, 3, 5b and 5c), the targeted step for a project the full generator is
    /// never run on: Northern Crown's ground layers and landmarks of levels 16 to 20 with the Warden's Lake set, the Frost
    /// Warden's finale clips from their companion export (his model and its GUID untouched), and the ice shells he freezes
    /// over a gun. It reads the same catalog rows as the full generator, so both give the same assets. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string FrostWardenId = "FrostWarden";

        [MenuItem("Tools/Generate/F9 Frost Warden finale art and Northern Crown 16 to 20 art")]
        public static void ApplyRoundF9ArtMenu() => Debug.Log(ApplyRoundF9Art());

        /// <summary>Syncs and builds the round's art without rebuilding anything else; returns what it did.</summary>
        public static string ApplyRoundF9Art()
        {
            // RebuildLandmarks also syncs the continent's level layers, the new ground tilings included.
            string report = $"landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(NorthKey)}\n";
            report += $"Frost Warden with his finale clips, enemies wearing him {BlenderArtBuilder.RebuildOnly(FrostWardenId)}\n";
            report += BlenderBossFxBuilder.SyncAndBuildGunIceShells() + "\n";
            AssetDatabase.SaveAssets();
            return report;
        }
    }
}
