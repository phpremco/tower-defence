using System.Text;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Batch C3-L1 in data, for a project the full generator is never run on: Northern Crown's levels 1 to 5 from their specs
    /// (LevelSpecs.North.01_05.cs), with their maps, landmarks, baked ground, map sites, story rows and waves
    /// (<see cref="ApplyNorthLevels"/>), then each level's own variant of the continent's set. The continent's twenty sites
    /// join the campaign map with it. Safe to run again. Texts the English table lacks are printed as "key = text": add
    /// them to Resources/Localization/en.data.txt by hand and run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] NorthBatchOne = { "C3_01", "C3_02", "C3_03", "C3_04", "C3_05" };

        // Snow under a digger: blue-grey in the shade, white where it is thrown, never the sand of Ashen Reach. The heap is
        // darker than the road's frost, so the wake still reads on it.
        private static readonly (string Field, Color Colour)[] NorthWake =
        {
            ("_spray", new Color(0.5f, 0.58f, 0.7f, 0.5f)),
            ("_clod", new Color(0.88f, 0.94f, 1f, 1f)),
            ("_lip", new Color(0.82f, 0.89f, 0.98f, 0.7f)),
            ("_mound", new Color(0.56f, 0.66f, 0.8f, 1f)),
            ("_moundRim", new Color(0.85f, 0.95f, 1f, 1f)),
        };

        [MenuItem("Tools/Generate/C3-L1 Northern Crown levels 1 to 5")]
        public static void ApplyRoundC3L1Menu() => Debug.Log(ApplyRoundC3L1());

        public static string ApplyRoundC3L1()
        {
            var report = new StringBuilder();
            report.Append($"rules: {CreateCombatRules().Families.Length} family rows\n");
            report.Append(WriteNorthWake()).Append('\n');
            report.Append(ApplyNorthLevels(NorthBatchOne));
            report.Append(ApplyLookVariants(NorthBatchOne));
            return report.ToString();
        }

        // On the continent's set; every level's variant is copied from it.
        private static string WriteNorthWake()
        {
            BlenderEnvironmentCatalog.ContinentRow row = System.Array.Find(BlenderEnvironmentCatalog.Continents, r => r.Key == NorthKey);
            var set = Required<EnvironmentSet>($"{BlenderEnvironmentBuilder.SetFolder}/{row.SetName}.asset");
            var so = new SerializedObject(set);
            SerializedProperty wake = so.FindProperty("_diggerWake");
            foreach ((string field, Color colour) in NorthWake)
            {
                wake.FindPropertyRelative(field).colorValue = colour;
            }

            bool changed = so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssetIfDirty(set);
            }

            return $"{set.name}: snow under the diggers {(changed ? "written" : "as it was")}";
        }
    }
}
