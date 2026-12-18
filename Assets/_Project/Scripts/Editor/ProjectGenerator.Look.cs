using System;
using System.Linq;
using Game.Core;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Generator part for a level's own look (S5, Tools/PlayTest/S5_look_variety.md): a <see cref="LookSpec"/> on top of
    /// the level's tint. <see cref="ApplyLook"/> is the brief's part A (palette, light, grading, props, ambience: data
    /// that every theme already has); <see cref="WriteLookExtras"/> writes the fields of part C (ground and road hue,
    /// decor glow, the wind on the motes); <see cref="ApplyLookVariants"/> is part B (a variant environment set and
    /// mist per level). DRAFT, written outside Unity: needs Unity verification (compile, a contact sheet of stills).
    /// A landmark (<see cref="LookSpec.Landmark"/>, part C10) is not placed yet: it is data only.
    /// </summary>
    public static partial class ProjectGenerator
    {
        // ConfigureThemePalette reads a zero as "not set" for the sun's yaw and the grading: a look that means zero
        // (the sun dead ahead, no saturation change) writes the nearest value that is not.
        private const float NearZero = 0.001f;

        private static void ApplyLook(ref Palette p, LookSpec look)
        {
            if (look == null)
            {
                return;
            }

            SetColour(ref p.Background, look.Background);
            SetColour(ref p.Ground, look.Ground);
            SetColour(ref p.Rock, look.Rock);
            SetColour(ref p.Accent, look.Accent);
            SetColour(ref p.Plant, look.Plant);
            SetColour(ref p.Rift, look.Rift);
            SetColour(ref p.Light, look.Light);
            SetColour(ref p.Sky, look.Sky);
            SetColour(ref p.Rim, look.Rim);
            SetColour(ref p.Fog, look.Fog);
            SetColour(ref p.ShadowTint, look.ShadowTint);
            SetColour(ref p.HighlightTint, look.HighlightTint);
            SetLiquid(ref p, look.LiquidElement, look.Liquid);
            // A number the look does not write keeps the tint's (the tints set their own sun, fog and grading).
            SetNumber(ref p.LightIntensity, look.LightIntensity);
            SetNumber(ref p.SunPitch, look.SunPitch);
            SetNumber(ref p.SunYaw, NotZero(look.SunYaw));
            SetNumber(ref p.FogDensity, look.FogDensity);
            SetNumber(ref p.Bloom, look.Bloom);
            SetNumber(ref p.Vein, look.Vein);
            SetNumber(ref p.GroundLift, look.GroundLift);
            SetNumber(ref p.Contrast, NotZero(look.Contrast));
            SetNumber(ref p.Saturation, NotZero(look.Saturation));
            SetNumber(ref p.AmbientRate, look.AmbientRate);
            SetNumber(ref p.AmbientRise, look.AmbientRise);
            if (look.Props.Length > 0)
            {
                p.Props = look.Props.Select(name => (PropKind)Enum.Parse(typeof(PropKind), name)).ToArray();
            }

            if (!string.IsNullOrEmpty(look.Ambience))
            {
                p.Ambience = (AmbienceKind)Enum.Parse(typeof(AmbienceKind), look.Ambience);
            }
        }

        // The fields of the brief's part C, which the shared palette does not carry: written straight onto the theme.
        private static void WriteLookExtras(VisualTheme theme, LookSpec look)
        {
            var so = new SerializedObject(theme);
            so.FindProperty("_groundTint").colorValue = ColourOr(look?.GroundTint, Color.white) * (look?.GroundTintLift ?? 1f);
            so.FindProperty("_roadTint").colorValue = ColourOr(look?.RoadTint, Color.white) * (look?.RoadLift ?? 1f);
            // Alpha zero keeps the set's own glow (VisualTheme.HasDecorGlow).
            so.FindProperty("_decorGlow").colorValue = ColourOr(look?.DecorGlow, new Color(0f, 0f, 0f, 0f));
            SerializedProperty plain = so.FindProperty("_plainProps");
            string[] plainNames = look?.PlainProps ?? new string[0];
            plain.arraySize = plainNames.Length;
            for (int i = 0; i < plainNames.Length; i++)
            {
                plain.GetArrayElementAtIndex(i).intValue = (int)(PropKind)Enum.Parse(typeof(PropKind), plainNames[i]);
            }

            so.FindProperty("_ambientDrift").vector2Value = look != null ? new Vector2(look.AmbientDriftX, look.AmbientDriftZ) : Vector2.zero;
            WriteSky(so, look);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // S5 M6: a level's own sky (dusk over Kestrel Drop, night over Drillhead Prime). A look that names none
        // leaves the theme's sky alone (the art builder gives every theme its continent's).
        private static void WriteSky(SerializedObject theme, LookSpec look)
        {
            if (look == null || string.IsNullOrEmpty(look.SkyMap))
            {
                return;
            }

            string folder = BlenderArtBuilder.AssetFolder(BlenderModelImporter.SkiesFolder);
            var high = AssetDatabase.LoadAssetAtPath<Cubemap>($"{folder}/Sky_{look.SkyMap}.png");
            if (high == null)
            {
                throw new InvalidOperationException($"A look names the sky '{look.SkyMap}', but {folder}/Sky_{look.SkyMap}.png is no cubemap.");
            }

            theme.FindProperty("_skyCubemap").objectReferenceValue = high;
            theme.FindProperty("_skyCubemapLow").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Cubemap>($"{folder}/{BlenderSync.LowFolder}/Sky_{look.SkyMap}.png");
            theme.FindProperty("_skyExposure").floatValue = look.SkyExposure;
        }

        /// <summary>
        /// The brief's part B for every level whose spec carries a look: a copy of the theme's environment set with the
        /// look's moss coverage and silhouettes, and a copy of its mist in the look's colour ("none" takes the mist
        /// off). Run it after the themes have their continent's set and mist (the environment builder assigns them);
        /// a theme without a set is left alone. Safe to run again: the copies are overwritten in place.
        /// </summary>
        public static string ApplyLookVariants()
        {
            var report = new System.Text.StringBuilder();
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                var theme = AssetDatabase.LoadAssetAtPath<VisualTheme>($"{DataRoot}/Levels/Theme_{spec.Key}.asset");
                if (spec.Look == null || theme == null)
                {
                    continue;
                }

                report.Append(spec.Key).Append(": ").Append(WriteEnvironmentVariant(theme, spec)).Append(", ").Append(WriteMistVariant(theme, spec)).Append('\n');
                EditorUtility.SetDirty(theme);
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static string WriteEnvironmentVariant(VisualTheme theme, CampaignLevelSpec spec)
        {
            LookSpec look = spec.Look;
            bool layers = !string.IsNullOrEmpty(look.GroundLayer) || !string.IsNullOrEmpty(look.AltLayer) || !string.IsNullOrEmpty(look.RoadLayer);
            if (theme.Environment == null)
            {
                return "environment as the continent's";
            }

            if (look.MossCoverage < 0f && look.Silhouettes == null && !layers && look.SetPieces.Length == 0)
            {
                // S5 M6b (2026-11-29): a new theme is copied from an earlier sibling and may wear that sibling's
                // variant (Kestrel Drop came out in Ember Shelf's ground); a look that varies nothing wears the set.
                SetReference(theme, "_environment", ContinentSetOf(theme.Environment));
                return "environment as the continent's";
            }

            string path = $"{FolderOf(theme)}/Environment_{spec.Key}.asset";
            // Always from the continent's set: a second run must not copy the variant over itself and lose a layer
            // the look no longer names.
            EnvironmentSet variant = CopyOf(ContinentSetOf(theme.Environment), path);
            var so = new SerializedObject(variant);
            if (layers)
            {
                BlenderEnvironmentBuilder.WriteLayers(so, spec.Key.Substring(0, spec.Key.IndexOf('_')), look.GroundLayer, look.AltLayer, look.RoadLayer);
            }

            if (look.MossCoverage >= 0f)
            {
                so.FindProperty("_altCoverage").floatValue = Mathf.Clamp01(look.MossCoverage);
            }

            if (look.Silhouettes != null)
            {
                // Keeps the silhouettes the look names, in the set's order; none named leaves the horizon bare.
                SerializedProperty list = so.FindProperty("_silhouettes");
                for (int i = list.arraySize - 1; i >= 0; i--)
                {
                    string name = variant.Silhouettes[i] != null ? variant.Silhouettes[i].Name : string.Empty;
                    if (!look.Silhouettes.Any(wanted => name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        list.DeleteArrayElementAtIndex(i);
                    }
                }

                if (list.arraySize == 0)
                {
                    so.FindProperty("_silhouetteCount").intValue = 0;
                }
            }

            WriteSetPieces(so.FindProperty("_setPieces"), look.SetPieces);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(variant);
            SetReference(theme, "_environment", variant);
            return $"environment variant (moss {look.MossCoverage:0.##}, silhouettes {(look.Silhouettes == null ? "kept" : string.Join("/", look.Silhouettes))})";
        }

        // Round ART: the level's dressing, in the look's order (the continent's set the variant is copied from has none).
        private static void WriteSetPieces(SerializedProperty list, SetPieceSpec[] pieces)
        {
            list.arraySize = pieces.Length;
            for (int i = 0; i < pieces.Length; i++)
            {
                SetPieceSpec piece = pieces[i];
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.Mesh)).stringValue = piece.Mesh;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.Cell)).vector2Value = new Vector2(piece.X, piece.Y);
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.Yaw)).floatValue = piece.Yaw;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.Scale)).floatValue = piece.Scale;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.Lift)).floatValue = piece.Lift;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.FromWave)).intValue = piece.FromWave;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.UntilWave)).intValue = piece.UntilWave;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.SealsRoad)).boolValue = piece.SealsRoad;
                entry.FindPropertyRelative(nameof(EnvironmentSetPiece.Clearing)).floatValue = piece.Clearing;
            }
        }

        // The variant stands beside the theme that wears it: a campaign level's in Levels, a proof map's in TestLevels.
        private static string FolderOf(VisualTheme theme) => System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(theme)).Replace('\\', '/');

        // A theme that wears a level's variant (its own, or the sibling's it was copied from: S5 M6b) is read back to
        // the continent's set the variant was copied from (same prefix: the set of that name in the art folder).
        private static EnvironmentSet ContinentSetOf(EnvironmentSet worn)
        {
            if (!worn.name.StartsWith("Environment_", StringComparison.Ordinal))
            {
                return worn;
            }

            foreach (BlenderEnvironmentCatalog.ContinentRow row in BlenderEnvironmentCatalog.Continents)
            {
                if (row.Prefix == worn.Prefix)
                {
                    var set = AssetDatabase.LoadAssetAtPath<EnvironmentSet>($"{BlenderEnvironmentBuilder.SetFolder}/{row.SetName}.asset");
                    return set != null ? set : worn;
                }
            }

            return worn;
        }

        /// <summary>
        /// The look variants of the named levels only (S5 M2: the glass ground of level 8, the slate terrace tops of
        /// level 10), for a project the full generator is never run on. Safe to run again.
        /// </summary>
        public static string ApplyLookVariants(params string[] keys)
        {
            var report = new System.Text.StringBuilder();
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                var theme = AssetDatabase.LoadAssetAtPath<VisualTheme>($"{DataRoot}/Levels/Theme_{spec.Key}.asset");
                if (spec.Look == null || theme == null || System.Array.IndexOf(keys, spec.Key) < 0)
                {
                    continue;
                }

                report.Append(spec.Key).Append(": ").Append(WriteEnvironmentVariant(theme, spec)).Append(", ").Append(WriteMistVariant(theme, spec)).AppendLine();
                EditorUtility.SetDirty(theme);
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static string WriteMistVariant(VisualTheme theme, CampaignLevelSpec spec)
        {
            string mist = spec.Look.Mist;
            string path = $"{DataRoot}/Levels/Mist_{spec.Key}.asset";
            MistDefinition source = ContinentMistOf(theme, spec, path);
            if (string.IsNullOrEmpty(mist) || source == null)
            {
                return "mist as the continent's";
            }

            // S5 M4: a theme without a mist asset is drawn with the painted mist (LevelVisualBuilder), so "none" is a
            // variant without layers, not an empty reference.
            bool none = string.Equals(mist, "none", StringComparison.OrdinalIgnoreCase);
            Color colour = Color.clear;
            if (!none && !ColorUtility.TryParseHtmlString(mist, out colour))
            {
                return $"mist colour '{mist}' is no colour";
            }

            MistDefinition variant = CopyOf(source, path);
            var so = new SerializedObject(variant);
            SerializedProperty layers = so.FindProperty("_layers");
            if (none)
            {
                layers.arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(variant);
                SetReference(theme, "_mist", variant);
                return "no mist";
            }

            so.FindProperty("_colour").colorValue = colour;
            for (int i = 0; i < layers.arraySize; i++)
            {
                SerializedProperty alpha = layers.GetArrayElementAtIndex(i).FindPropertyRelative("_alpha");
                alpha.floatValue = Mathf.Clamp01(source.Layers[i].Alpha * spec.Look.MistStrength);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(variant);
            SetReference(theme, "_mist", variant);
            return $"mist {mist}";
        }

        // The mist a level's variant is copied from: the theme's own unless it already wears its variant (or none),
        // then the first level of the continent's, which no look gives a variant.
        private static MistDefinition ContinentMistOf(VisualTheme theme, CampaignLevelSpec spec, string variantPath)
        {
            if (theme.Mist != null && AssetDatabase.GetAssetPath(theme.Mist) != variantPath)
            {
                return theme.Mist;
            }

            string continent = spec.Key.Substring(0, spec.Key.IndexOf('_'));
            var first = AssetDatabase.LoadAssetAtPath<VisualTheme>($"{DataRoot}/Levels/Theme_{continent}_01.asset");
            return first != null ? first.Mist : null;
        }

        // A copy of a shared asset at a path of the level's own: made once, then overwritten in place so its guid stays.
        // A theme that already wears its copy is refreshed from the continent's asset the copy was made of only when
        // the copy is deleted first; that is the round's job, not every run's.
        private static T CopyOf<T>(T source, string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == source)
            {
                return existing;
            }

            if (existing == null)
            {
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path);
                return AssetDatabase.LoadAssetAtPath<T>(path);
            }

            // CopySerialized copies the name too, and Unity warns of an asset whose name is not its file's.
            string ownName = existing.name;
            EditorUtility.CopySerialized(source, existing);
            existing.name = ownName;
            return existing;
        }

        private static void SetReference(VisualTheme theme, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(theme);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static float? NotZero(float? value) => value.HasValue && value.Value == 0f ? NearZero : value;

        private static void SetNumber(ref float target, float? value)
        {
            if (value.HasValue)
            {
                target = value.Value;
            }
        }

        private static void SetColour(ref Color target, string hex)
        {
            if (!string.IsNullOrEmpty(hex))
            {
                target = ColourOr(hex, target);
            }
        }

        private static Color ColourOr(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex))
            {
                return fallback;
            }

            return ColorUtility.TryParseHtmlString(hex, out Color colour) ? colour : throw new InvalidOperationException($"'{hex}' is no colour (a look writes \"#RRGGBB\").");
        }

        // The look's one liquid colour goes to the palette's field for its element; an element the palette has no
        // colour for (none, or a typing mistake) is refused.
        private static void SetLiquid(ref Palette p, string element, string hex)
        {
            if (string.IsNullOrEmpty(hex))
            {
                return;
            }

            Color colour = ColourOr(hex, default);
            switch (element)
            {
                case "Water":
                    p.Water = colour;
                    break;
                case "Fire":
                case "Lava":
                    p.Lava = colour;
                    break;
                case "Ice":
                    p.Ice = colour;
                    break;
                case "Bog":
                    p.Bog = colour;
                    break;
                case "Sand":
                    p.Sand = colour;
                    break;
                case "Stone":
                case "Rift":
                    p.Rift = colour;
                    break;
                default:
                    throw new InvalidOperationException($"A look's liquid element '{element}' has no colour in the palette.");
            }
        }
    }
}
