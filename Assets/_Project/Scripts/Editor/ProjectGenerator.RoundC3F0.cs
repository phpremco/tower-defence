using System.Collections.Generic;
using System.Text;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round C3-F0 in data, for a project the full generator is never run on: what Northern Crown's levels stand on before
    /// any of them exists. The continent's mist, a theme that starts from its own environment set instead of Ashen Reach's,
    /// and the import of a batch of its levels (<see cref="ApplyNorthLevels"/>, the twin of ApplyRoundC2L1). No level, map
    /// site or wave is written by <see cref="ApplyRoundC3F0"/>: the campaign map gets the continent's twenty sites with its
    /// first imported level. Safe to run again: a second run changes nothing.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string NorthKey = "C3";

        /// <summary>The theme a new Northern Crown theme starts as (once): light and air come from its tint, the set and the mist are the continent's.</summary>
        private const string NorthThemeSeed = "C1_01";

        /// <summary>Northern Crown's mist: a pale blue copy of Crystal Plains' sheets, thin, because the ground is light already.</summary>
        public const string NorthMistPath = BlenderLiquidBuilder.DataFolder + "/Mist_NorthernCrown.asset";
        private const string NorthMistColour = "#B8CCE0";
        private const float NorthMistStrength = 0.5f;

        [MenuItem("Tools/Generate/C3-F0 Northern Crown base (mist)")]
        public static void ApplyRoundC3F0Menu() => UnityEngine.Debug.Log(ApplyRoundC3F0());

        public static string ApplyRoundC3F0()
        {
            MistDefinition mist = WriteContinentMist(NorthMistPath, NorthMistColour, NorthMistStrength);
            AssetDatabase.SaveAssets();
            return mist != null ? $"{mist.name} written" : $"{AshenMistSource} is missing: nothing written";
        }

        /// <summary>
        /// Imports a batch of Northern Crown's levels from their specs: levels, maps, baked ground, map sites, story rows and
        /// waves (ApplyCampaignLevels). The wave files of every level outside the batch are put back byte for byte, because
        /// the import solves the whole campaign and earlier levels hold waves today's solve does not give back.
        /// </summary>
        public static string ApplyNorthLevels(params string[] batch)
        {
            var report = new StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(batch);
            report.Append(ApplyCampaignLevels(batch));
            report.Append(PutBack(stored)).Append('\n');
            return report.ToString();
        }

        // A new Northern Crown theme at this path: the seed's light with the continent's own environment set and mist, so a
        // level never starts in the ash of the continent before. The tint and the look are written over it by BuildTheme.
        private static bool SeedNorthTheme(string path)
        {
            BlenderEnvironmentCatalog.ContinentRow row = System.Array.Find(BlenderEnvironmentCatalog.Continents, r => r.Key == NorthKey);
            var set = AssetDatabase.LoadAssetAtPath<EnvironmentSet>($"{BlenderEnvironmentBuilder.SetFolder}/{row.SetName}.asset");
            var mist = AssetDatabase.LoadAssetAtPath<MistDefinition>(NorthMistPath);
            if (set == null || mist == null || !AssetDatabase.CopyAsset($"{DataRoot}/Levels/Theme_{NorthThemeSeed}.asset", path))
            {
                return false;
            }

            var theme = AssetDatabase.LoadAssetAtPath<VisualTheme>(path);
            SetReference(theme, "_environment", set);
            SetReference(theme, "_mist", mist);
            EditorUtility.SetDirty(theme);
            return true;
        }
    }
}
