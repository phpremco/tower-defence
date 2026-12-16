using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// C3-A2: Northern Crown's proof map (<see cref="LevelSpecs.NorthProof"/>) as assets, outside the campaign and made the
    /// way the merge proof map is. It wears level 1's ground and light, so the look is judged before the levels exist.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The proof map's level asset.</summary>
        public const string NorthProofLevelPath = SplitProofFolder + "/Level_" + LevelSpecs.NorthProofKey + ".asset";

        [MenuItem("Tools/Generate/C3-A2 north proof map")]
        public static void ApplyNorthProofLevelMenu() => Debug.Log(ApplyNorthProofLevel());

        public static string ApplyNorthProofLevel() => ApplyNorthProofLevel(LevelSpecs.NorthProof);

        private static string ApplyNorthProofLevel(CampaignLevelSpec spec)
        {
            string themePath = $"{SplitProofFolder}/Theme_{spec.Key}.asset";
            if (AssetDatabase.LoadAssetAtPath<VisualTheme>(themePath) == null && !SeedNorthTheme(themePath))
            {
                return "no theme to start the north proof map from: run ApplyRoundC3F0 first";
            }

            var theme = AssetDatabase.LoadAssetAtPath<VisualTheme>(themePath);
            string variant = WriteEnvironmentVariant(theme, spec);
            EditorUtility.SetDirty(theme);
            return variant + "\n" + BuildProofLevel(spec, NorthContinent, MergeProofDronesFrom);
        }
    }
}
