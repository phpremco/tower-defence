using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F8a in data, for a project the full generator is never run on: Ashen Reach's look kit 1. One step that
    /// writes only what this round adds and is safe to run again: the continent's new decoration (ash pillars, glass
    /// blades, vents) and landmarks in its environment set, its own mist, and the themes of levels 1 to 5 with their
    /// environment and mist variants, ready for those levels to bind when they are imported (EnsureTheme keeps a theme
    /// that exists). No level, no terrain bake and nothing of Crystal Plains is written.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The theme a new Ashen theme starts as (once): the continent's first, whose light and air the tint overwrites.</summary>
        private const string AshenThemeSeed = "C1_01";

        /// <summary>Ashen Reach's own mist: a smoke-brown copy of Crystal Plains' sheets, thinner (the ash plain stays readable).</summary>
        public const string AshenMistPath = BlenderLiquidBuilder.DataFolder + "/Mist_AshenReach.asset";
        private const string AshenMistSource = BlenderLiquidBuilder.DataFolder + "/Mist_CrystalPlains.asset";
        private const string AshenMistColour = "#9A8C80";
        private const float AshenMistStrength = 0.55f;

        private static readonly PropKind[] AshenNewDecor = { PropKind.Column, PropKind.Spike, PropKind.IceShard, PropKind.Scree };

        /// <summary>Writes this round's decor, landmarks, mist and themes; returns a line per step.</summary>
        public static string ApplyRoundC2F8aLooks()
        {
            const string continent = "C2";
            var report = new System.Text.StringBuilder();
            report.Append($"decor kinds rebuilt {BlenderEnvironmentBuilder.RebuildDecor(continent, AshenNewDecor)}\n");
            report.Append($"landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(continent)}\n");
            BlenderEnvironmentCatalog.ContinentRow row = System.Array.Find(BlenderEnvironmentCatalog.Continents, r => r.Key == continent);
            var set = AssetDatabase.LoadAssetAtPath<EnvironmentSet>($"{BlenderEnvironmentBuilder.SetFolder}/{row.SetName}.asset");
            MistDefinition mist = WriteAshenMist();
            if (set == null || mist == null)
            {
                return report.Append($"{row.SetName} or {AshenMistSource} is missing: no theme written").ToString();
            }

            foreach (string key in LevelSpecs.AshenLookKeys)
            {
                report.Append(key).Append(": ").Append(WriteAshenTheme(key, set, mist)).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // The continent's mist, always from Crystal Plains' sheets, so a second run writes the same alphas.
        private static MistDefinition WriteAshenMist() => WriteContinentMist(AshenMistPath, AshenMistColour, AshenMistStrength);

        // A continent's own mist: Crystal Plains' sheets in its colour, each sheet this much of its alpha.
        private static MistDefinition WriteContinentMist(string path, string hexColour, float strength)
        {
            var source = AssetDatabase.LoadAssetAtPath<MistDefinition>(AshenMistSource);
            if (source == null)
            {
                return null;
            }

            MistDefinition mist = CopyOf(source, path);
            ColorUtility.TryParseHtmlString(hexColour, out Color colour);
            var so = new SerializedObject(mist);
            so.FindProperty("_colour").colorValue = colour;
            SerializedProperty layers = so.FindProperty("_layers");
            for (int i = 0; i < layers.arraySize; i++)
            {
                layers.GetArrayElementAtIndex(i).FindPropertyRelative("_alpha").floatValue = Mathf.Clamp01(source.Layers[i].Alpha * strength);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mist);
            return mist;
        }

        // A level's theme: seeded once, then set back to the continent's set and mist before its look is written, so
        // the variants are made from the same sources on every run.
        private static string WriteAshenTheme(string key, EnvironmentSet set, MistDefinition mist)
        {
            string path = $"{DataRoot}/Levels/Theme_{key}.asset";
            if (AssetDatabase.LoadAssetAtPath<VisualTheme>(path) == null)
            {
                AssetDatabase.CopyAsset($"{DataRoot}/Levels/Theme_{AshenThemeSeed}.asset", path);
            }

            var spec = new CampaignLevelSpec { Key = key, Tint = LevelSpecs.AshenTint(key), Look = LevelSpecs.AshenLook(key, default) };
            VisualTheme theme = BuildTheme(spec);
            SetReference(theme, "_environment", set);
            SetReference(theme, "_mist", mist);
            string variants = $"{WriteEnvironmentVariant(theme, spec)}, {WriteMistVariant(theme, spec)}";
            EditorUtility.SetDirty(theme);
            return $"{theme.name} ({spec.Tint}), {variants}";
        }
    }
}
