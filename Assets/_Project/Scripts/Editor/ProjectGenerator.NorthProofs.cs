using System.Text;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// C3-B1: the proof maps of Northern Crown's levels 6 to 10 (<see cref="LevelSpecs.NorthProofOf"/>) as assets, outside
    /// the campaign and made the way the first north proof map is.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The level asset of the proof map that wears a level's look.</summary>
        public static string NorthProofLevelPathOf(string look) => $"{SplitProofFolder}/Level_{LevelSpecs.NorthProofKeyOf(look)}.asset";

        [MenuItem("Tools/Generate/C3-B1 north proof maps 6 to 10")]
        public static void ApplyNorthProofLevelsMenu() => Debug.Log(ApplyNorthProofLevels());

        public static string ApplyNorthProofLevels()
        {
            var report = new StringBuilder();
            foreach (string look in LevelSpecs.NorthProofLooks)
            {
                report.Append(ApplyNorthProofLevel(LevelSpecs.NorthProofOf(look))).Append('\n');
                if (look == LevelSpecs.CrevasseLook)
                {
                    // Draws the crevasse against the road, so the ice spans of the crossings are laid.
                    report.Append(ApplyCausewayWater(AssetDatabase.LoadAssetAtPath<LevelDefinition>(NorthProofLevelPathOf(look)))).Append('\n');
                }
            }

            return report.ToString();
        }
    }
}
