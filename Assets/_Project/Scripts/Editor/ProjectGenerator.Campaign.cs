using System.Collections.Generic;
using System.IO;
using Game.Balance;
using Game.Hero;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Generator part for the campaign around the levels: the globe's continents with their level sites, the hero perks
    /// the levels grant, and the retirement of the seven levels the continent campaign replaced.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string PerkFolder = DataRoot + "/Hero/Perks";

        /// <summary>A continent on the globe as the generator writes it.</summary>
        private readonly struct ContinentSpec
        {
            public ContinentSpec(string key, string name, float longitude, float latitude, float radius, Color colour, MapLayer layer, float bearing)
            {
                Key = key;
                Name = name;
                Longitude = longitude;
                Latitude = latitude;
                Radius = radius;
                Colour = colour;
                Layer = layer;
                Bearing = bearing;
            }

            public string Key { get; }
            public string Name { get; }
            public float Longitude { get; }
            public float Latitude { get; }
            public float Radius { get; }
            public Color Colour { get; }
            public MapLayer Layer { get; }

            /// <summary>Which way the rows of level sites run (degrees from east towards north); the first site is at the start of row one.</summary>
            public float Bearing { get; }
        }

        // The six continents of STORY.md. Surface centres lie at least 77 degrees apart, so the 30 degree caps never meet,
        // and the Crowns reach their poles. The Core is a fissure on Southern Crown's north rim, under the surface.
        private static readonly ContinentSpec[] ContinentTable =
        {
            new ContinentSpec("C1", "Crystal Plains", -40f, 6f, 30f, new Color(0.48f, 0.5f, 0.72f), MapLayer.Surface, 0f),
            new ContinentSpec("C2", "Ashen Reach", 60f, -15f, 30f, new Color(0.58f, 0.36f, 0.26f), MapLayer.Surface, 0f),
            new ContinentSpec("C3", "Northern Crown", 60f, 62f, 30f, new Color(0.78f, 0.84f, 0.9f), MapLayer.Surface, 0f),
            new ContinentSpec("C4", "Mirewood", -140f, 15f, 30f, new Color(0.26f, 0.42f, 0.3f), MapLayer.Surface, 0f),
            new ContinentSpec("C5", "Southern Crown", 150f, -60f, 30f, new Color(0.74f, 0.8f, 0.88f), MapLayer.Surface, 0f),
            new ContinentSpec("C6", "The Core", 150f, -32f, 14f, new Color(0.35f, 0.1f, 0.06f), MapLayer.Core, 0f),
        };

        // The levels the continent campaign replaced. Their ids are never reused; their data goes, their code support stays.
        private static readonly string[] RetiredLevelKeys = { "Landing", "Forest", "Lava", "Ruins", "Nest", "Ice", "Swamp" };

        private static CampaignCatalog CreateCampaign(GeneratorContext context)
        {
            var catalog = LoadOrCreate<CampaignCatalog>($"{DataRoot}/Levels/CampaignCatalog.asset");
            var so = new SerializedObject(catalog);

            SerializedProperty regionArray = so.FindProperty("_regions");
            regionArray.arraySize = ContinentTable.Length;
            for (int i = 0; i < ContinentTable.Length; i++)
            {
                ContinentSpec continent = ContinentTable[i];
                SerializedProperty element = regionArray.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_displayName").stringValue = continent.Name;
                element.FindPropertyRelative("Longitude").floatValue = continent.Longitude;
                element.FindPropertyRelative("Latitude").floatValue = continent.Latitude;
                element.FindPropertyRelative("RadiusDegrees").floatValue = continent.Radius;
                element.FindPropertyRelative("Colour").colorValue = continent.Colour;
                element.FindPropertyRelative("Key").stringValue = continent.Key;
                element.FindPropertyRelative("Layer").enumValueIndex = (int)continent.Layer;
            }

            // A continent with level specs holds all twenty of its sites; the ones without a level yet show "coming soon".
            var nodes = new List<(string Name, GlobePoint Place, int Region, LevelDefinition Level)>();
            for (int c = 0; c < ContinentTable.Length; c++)
            {
                List<SpecLevel> levels = context.CampaignLevels.FindAll(l => l.Continent == c);
                if (levels.Count == 0)
                {
                    continue;
                }

                GlobePoint[] places = ContinentSites(c);
                for (int i = 0; i < places.Length; i++)
                {
                    SpecLevel level = levels.Find(l => l.Index == i);
                    nodes.Add((level != null ? level.Spec.Name : SiteName(c, i), places[i], c, level?.Level));
                }
            }

            SerializedProperty nodeArray = so.FindProperty("_nodes");
            nodeArray.arraySize = nodes.Count;
            for (int i = 0; i < nodes.Count; i++)
            {
                SerializedProperty element = nodeArray.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_displayName").stringValue = nodes[i].Name;
                element.FindPropertyRelative("Longitude").floatValue = nodes[i].Place.Longitude;
                element.FindPropertyRelative("Latitude").floatValue = nodes[i].Place.Latitude;
                element.FindPropertyRelative("Region").intValue = nodes[i].Region;
                element.FindPropertyRelative("Level").objectReferenceValue = nodes[i].Level;
            }

            DifficultyProfile[] difficulties = context.Difficulties;
            SerializedProperty difficultyArray = so.FindProperty("_difficulties");
            difficultyArray.arraySize = difficulties.Length;
            for (int i = 0; i < difficulties.Length; i++)
            {
                difficultyArray.GetArrayElementAtIndex(i).objectReferenceValue = difficulties[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        // The twenty level sites of a continent: its painted route, or the placer's where none is painted yet.
        private static GlobePoint[] ContinentSites(int continent)
        {
            ContinentSpec spec = ContinentTable[continent];
            return PlanetLayout.Sites(spec.Key) ?? NodePlacer.Route(spec.Longitude, spec.Latitude, spec.Radius, BalanceSheet.Rules.LevelsPerContinent, spec.Bearing, SiteRuggedness);
        }

        // A site without a level is named after its continent and its place in it ("Ashen Reach 3").
        private static string SiteName(int continent, int index) => $"{ContinentTable[continent].Name} {index + 1}";

        /// <summary>
        /// Round C2-F0: a continent's twenty sites on the campaign map, as the full generator lays them out, for the first
        /// level of a continent imported without it (<see cref="ApplyCampaignLevels"/>). They go after the sites of the
        /// continents before it (regions fill in order) and hold no level yet ("coming soon"). A continent that has its
        /// sites keeps them: returns how many sites were added, 0 when there were. Only the catalog given changes, and
        /// nothing is saved here.
        /// </summary>
        public static int AddContinentSites(CampaignCatalog campaign, int continent)
        {
            if (campaign.NodeCount(continent) > 0)
            {
                return 0;
            }

            int at = 0;
            while (at < campaign.Nodes.Count && campaign.Nodes[at].Region < continent)
            {
                at++;
            }

            GlobePoint[] places = ContinentSites(continent);
            var so = new SerializedObject(campaign);
            SerializedProperty nodes = so.FindProperty("_nodes");
            for (int i = 0; i < places.Length; i++)
            {
                if (at + i < nodes.arraySize)
                {
                    nodes.InsertArrayElementAtIndex(at + i);
                }
                else
                {
                    nodes.arraySize++;
                }

                SerializedProperty element = nodes.GetArrayElementAtIndex(at + i);
                element.FindPropertyRelative("_displayName").stringValue = SiteName(continent, i);
                element.FindPropertyRelative("Longitude").floatValue = places[i].Longitude;
                element.FindPropertyRelative("Latitude").floatValue = places[i].Latitude;
                element.FindPropertyRelative("Region").intValue = continent;
                element.FindPropertyRelative("Level").objectReferenceValue = null;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
            return places.Length;
        }

        /// <summary>
        /// Puts the painted planet layout on the campaign as it stands (the continents' centres and radii and the painted
        /// level sites), without running the rest of the generator. The full generator writes the same.
        /// </summary>
        [MenuItem("Tools/Generate/Planet Layout (continents, level sites)")]
        public static void ApplyPlanetLayoutMenu()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>($"{DataRoot}/Levels/CampaignCatalog.asset");
            if (catalog == null)
            {
                Debug.LogWarning("Planet layout: no campaign catalog yet; run the generator first.");
                return;
            }

            var so = new SerializedObject(catalog);
            SerializedProperty regions = so.FindProperty("_regions");
            for (int i = 0; i < regions.arraySize && i < ContinentTable.Length; i++)
            {
                SerializedProperty element = regions.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Longitude").floatValue = ContinentTable[i].Longitude;
                element.FindPropertyRelative("Latitude").floatValue = ContinentTable[i].Latitude;
                element.FindPropertyRelative("RadiusDegrees").floatValue = ContinentTable[i].Radius;
            }

            int moved = 0;
            SerializedProperty nodes = so.FindProperty("_nodes");
            var seen = new int[ContinentTable.Length];
            for (int i = 0; i < nodes.arraySize; i++)
            {
                SerializedProperty node = nodes.GetArrayElementAtIndex(i);
                int region = node.FindPropertyRelative("Region").intValue;
                if (region < 0 || region >= ContinentTable.Length)
                {
                    continue;
                }

                GlobePoint[] sites = PlanetLayout.Sites(ContinentTable[region].Key);
                int index = seen[region]++;
                if (sites == null || index >= sites.Length)
                {
                    continue;
                }

                node.FindPropertyRelative("Longitude").floatValue = sites[index].Longitude;
                node.FindPropertyRelative("Latitude").floatValue = sites[index].Latitude;
                moved++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Planet layout {PlanetLayout.Version}: {moved} level site(s) placed.");
        }

        // The route of level sites keeps off the mountain chains the globe painter draws.
        private static float SiteRuggedness(GlobePoint place) => Game.UI.GlobePainter.Ruggedness(PlanetCoordinates.ToDirection(place.Longitude, place.Latitude));

        // STORY.md, hero upgrades of continent 1: the pistol at level 5, the blade at 10, an ability at 15; continent 2's
        // pistol perk (ProjectGenerator.RoundC2F1), blade perk (ProjectGenerator.RoundC2F6) and ability perk, the Dash
        // (ProjectGenerator.RoundC2F5c), follow them.
        private static void GenerateHeroPerks(GeneratorContext context)
        {
            AddPerk(context, "Perk_QuickReload", "Quick Reload", HeroPerkSlot.Pistol, "Spencer reloads his pistol in half the time.", reload: QuickReloadMultiplier);
            AddPerk(context, WideSlashId, "Wide Slash", HeroPerkSlot.Blade, "A wider sweep of the laser blade that hits several enemies at once.");
            WriteWideSlash(context.HeroPerks[WideSlashId]);
            AddPerk(context, "Perk_FieldRepair", "Field Repair", HeroPerkSlot.Ability, "Spencer repairs the gate and the turrets around him.");
            AddCrysiumRounds(context.HeroPerks);
            AddChargedSlash(context.HeroPerks);
            WriteChargedSlash(context.HeroPerks[ChargedSlashPerkId], AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>($"{AbilityFolder}/Ability_Shockwave.asset"));
            AddDash(context.HeroPerks);
            WriteDash(context.HeroPerks[LevelSpecs.AshenDashPerkId], context.Hero);
            AddArmorPiercing(context.HeroPerks);
            AddArcBlade(context.HeroPerks);
            AddOverclock(context.HeroPerks);
            WriteOverclock(context.HeroPerks[OverclockId], context.Hero);
            AssignHeroPerks(context);
        }

        // S5 3.7, Wide Slash: one cut goes through three creatures, reaches a quarter further, and the two after the
        // first take six tenths of the blade. First values for the ledger and the bots.
        private const string WideSlashId = "Perk_WideSlash";
        public const int WideSlashTargets = 3;
        public const float WideSlashReach = 1.25f;
        public const float WideSlashExtraShare = 0.6f;

        private static void WriteWideSlash(HeroPerkDefinition perk)
        {
            var so = new SerializedObject(perk);
            so.FindProperty("_meleeTargets").intValue = WideSlashTargets;
            so.FindProperty("_meleeReachMultiplier").floatValue = WideSlashReach;
            so.FindProperty("_extraTargetShare").floatValue = WideSlashExtraShare;
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }
        }

        /// <summary>S5 round B without the full generator: the Wide Slash perk's numbers on its asset. Safe to run again.</summary>
        public static string ApplyWideSlash()
        {
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>($"{PerkFolder}/{WideSlashId}.asset");
            if (perk == null)
            {
                return $"MISSING {WideSlashId}\n";
            }

            WriteWideSlash(perk);
            AssetDatabase.SaveAssets();
            return System.FormattableString.Invariant($"{WideSlashId}: {perk.MeleeTargets} creatures a cut, reach x{perk.MeleeReachMultiplier:0.##}, the others at {perk.ExtraTargetShare:0.##}\n");
        }

        private static void AddPerk(GeneratorContext context, string id, string displayName, HeroPerkSlot slot, string description, float interval = 1f, float reload = 1f)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{id}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_slot").enumValueIndex = (int)slot;
            so.FindProperty("_description").stringValue = description;
            so.FindProperty("_rangedIntervalMultiplier").floatValue = interval;
            so.FindProperty("_reloadMultiplier").floatValue = reload;
            so.ApplyModifiedPropertiesWithoutUndo();
            context.HeroPerks[id] = perk;
        }

        // Deletes the replaced levels' data: level, theme, waves and baked ground. Runs before the campaign is rebuilt and
        // does nothing once they are gone.
        private static void RetireOldLevels()
        {
            foreach (string key in RetiredLevelKeys)
            {
                string[] paths =
                {
                    $"{DataRoot}/Levels/Level_{key}.asset",
                    $"{DataRoot}/Levels/Theme_{key}.asset",
                    $"{WavesFolder}/Waves_{key}.asset",
                    $"{TerrainArtFolder}/Level_{key}_albedo.png",
                    $"{TerrainArtFolder}/Level_{key}_emission.png",
                };
                foreach (string path in paths)
                {
                    if (File.Exists(path) && !AssetDatabase.DeleteAsset(path))
                    {
                        throw new System.InvalidOperationException($"Could not delete the retired asset {path}.");
                    }
                }
            }
        }
    }
}
