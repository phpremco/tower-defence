using System.Text;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// C3-F3: the merge proof map (<see cref="LevelSpecs.MergeProof"/>) as assets, outside the campaign and made the way the
    /// split-base proof map is: its level, theme and waves in <see cref="SplitProofFolder"/>, which no campaign step reads,
    /// writes or cleans. Safe to run again: the same spec gives the same files.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The proof map's level asset.</summary>
        public const string MergeProofLevelPath = SplitProofFolder + "/Level_" + LevelSpecs.MergeProofKey + ".asset";

        private const int NorthContinent = 2;
        private const string MergeProofDronesFrom = "C2_20";

        [MenuItem("Tools/Generate/C3-F3 merge proof map")]
        public static void ApplyMergeProofLevelMenu() => Debug.Log(ApplyMergeProofLevel());

        public static string ApplyMergeProofLevel()
        {
            CampaignLevelSpec spec = LevelSpecs.MergeProof;
            string themePath = $"{SplitProofFolder}/Theme_{spec.Key}.asset";
            if (AssetDatabase.LoadAssetAtPath<VisualTheme>(themePath) == null && !SeedNorthTheme(themePath))
            {
                return "no theme to start the merge proof map from: run ApplyRoundC3F0 first";
            }

            return BuildProofLevel(spec, NorthContinent, MergeProofDronesFrom);
        }
    }
}
