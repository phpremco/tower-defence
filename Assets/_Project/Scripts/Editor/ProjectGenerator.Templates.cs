using System;
using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Core;
using Game.Levels;
using Game.PathObjects;
using Game.Towers;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor
{
    /// <summary>
    /// Generator part for the campaign levels: every <see cref="CampaignLevelSpec"/> becomes a level asset. The map comes
    /// from the pure layout generator: attempts are tried in a fixed order, the pure <see cref="LayoutChecks"/> choose,
    /// the game's <see cref="LevelValidator"/> asserts on the written asset, and the first attempt that passes both
    /// stays, so the same spec always gives the same level. Waves are solved later, once the whole campaign exists.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const int ScatterSeedFactor = 31;
        private const int MineSeedOffset = 5;

        private static void GenerateCampaignLevels(GeneratorContext context)
        {
            context.CampaignLevels.Clear();
            var forSale = new List<PathObjectDefinition>();
            CampaignLevelSpec[][] continents = LevelSpecs.Continents;
            for (int c = 0; c < continents.Length; c++)
            {
                for (int i = 0; i < continents[c].Length; i++)
                {
                    CampaignLevelSpec spec = continents[c][i];
                    bool created = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelAssetPath(spec)) == null;
                    LevelDefinition level = BuildCampaignLevel(spec, c, forSale.ToArray(), context);
                    context.CampaignLevels.Add(new SpecLevel(spec, level, c, i, created));

                    // A gadget is sold from the level after the one that grants it: the script's N-1 rule.
                    foreach (string id in spec.RewardGadgets)
                    {
                        PathObjectDefinition gadget = PathObjectById(context, id);
                        if (!forSale.Contains(gadget))
                        {
                            forSale.Add(gadget);
                        }
                    }
                }
            }
        }

        private static string LevelAssetPath(CampaignLevelSpec spec) => $"{_levelFolder ?? DataRoot + "/Levels"}/Level_{spec.Key}.asset";

        // C2-F1: the folder a level outside the campaign is made in (the split-base proof map's); null for every campaign level.
        private static string _levelFolder;

        // C2-F1: a level on no map node (the split-base proof map) sells the drones of the campaign level it is read after.
        private static string _dronesFrom;

        /// <summary>
        /// Round 88h: a level this run created starts on the estimate read from its map and script
        /// (<see cref="StartMoneyEstimator"/>), after its waves exist (the raid share is read from them). A level that
        /// was there keeps its sums: they are measured (Tools/PlayTest/start_money.py) or Remco's.
        /// </summary>
        private static void EstimateStartMoneyOfNewLevels(GeneratorContext context)
        {
            foreach (SpecLevel level in context.CampaignLevels)
            {
                if (level.Created)
                {
                    Debug.Log($"[Generator] {StartMoneyEstimator.WriteMissing(level.Level, context.Campaign.Difficulties)}");
                }
            }
        }

        private static LevelDefinition BuildCampaignLevel(CampaignLevelSpec spec, int continent, PathObjectDefinition[] forSale, GeneratorContext context)
        {
            VisualTheme theme = BuildTheme(spec);

            bool created = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelAssetPath(spec)) == null;
            var level = LoadOrCreate<LevelDefinition>(LevelAssetPath(spec));
            WriteLevelBasics(level, spec, continent, theme, context);
            if (created)
            {
                WriteSpawnOrigins(level);
            }

            ConfigureLevelExtras(level, forSale, RecipesOffered(spec));
            ConfigureLevelDrones(level, _dronesFrom ?? spec.Key, context);

            WriteBestLayout(level, spec, context.Blockade, context.Difficulties);
            return level;
        }

        /// <summary>The spawn origins every campaign level shares (the "Origin art" step builds them), or null before it ran.</summary>
        public static SpawnOriginDefinition SharedSpawnOrigins() => AssetDatabase.LoadAssetAtPath<SpawnOriginDefinition>(BlenderOriginBuilder.DefinitionPath);

        // C2-F0, the nest fault: the game uses a level's written nests only through its spawn origins, which the "Origin
        // art" step alone handed out, so levels made by ApplyCampaignLevels went without (Crystal Plains 7-20). A new level
        // gets them here, before its layout is checked, so the validator's spawn checks see them too. A level that exists
        // keeps its reference: Crystal Plains 7-20 stay as their waves were tuned until their own ruling.
        private static void WriteSpawnOrigins(LevelDefinition level)
        {
            var so = new SerializedObject(level);
            so.FindProperty("_spawnOrigins").objectReferenceValue = SharedSpawnOrigins();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static VisualTheme BuildTheme(CampaignLevelSpec spec)
        {
            var theme = LoadOrCreate<VisualTheme>($"{_levelFolder ?? DataRoot + "/Levels"}/Theme_{spec.Key}.asset");
            Palette palette = ContinentPalette(spec.Tint);
            // S5: a level's own look rides on top of its tint (LookSpec); null wears the tint alone.
            ApplyLook(ref palette, spec.Look);
            ConfigureThemePalette(theme, palette);
            WriteLookExtras(theme, spec.Look);
            EditorUtility.SetDirty(theme);
            return theme;
        }

        /// <summary>
        /// S5 M8d: the themes of these levels from their specs, nothing else (no layout, waves, bake or variants): for a
        /// change of light, tint or grading. A change to the ground or rock colour needs its terrain baked too
        /// (<see cref="RebakeLevelTerrain"/>). Tools/PlayTest/Scripts/ApplyRoundM8dThemes.cs.
        /// </summary>
        public static string ApplyThemeLooks(params string[] keys)
        {
            var report = new System.Text.StringBuilder();
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (System.Array.IndexOf(keys, spec.Key) >= 0)
                {
                    report.Append(BuildTheme(spec).name).Append(' ');
                }
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // The first layout attempt that passes the pure checks and the game's validator is written and stays.
        private static RoadLayout WriteBestLayout(LevelDefinition level, CampaignLevelSpec spec, TowerDefinition blockade, DifficultyProfile[] difficulties)
        {
            var failures = new List<string>();
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec.Layout, attempt);
                List<string> errors = LayoutChecks.Check(layout, spec.Layout, BalanceSheet.Rules);
                if (errors.Count == 0)
                {
                    WriteLayout(level, spec, layout, blockade, difficulties);
                    errors = ValidateLayoutCopy(level);
                    if (errors.Count == 0)
                    {
                        EditorUtility.SetDirty(level);
                        return layout;
                    }
                }

                failures.Add($"attempt {attempt}: {string.Join("; ", errors)}");
            }

            throw new InvalidOperationException($"Level {spec.Key}: none of {RoadGenerator.Attempts} layout attempts passed.\n{string.Join("\n", failures)}");
        }

        /// <summary>
        /// Round 88n without a relayout: the flight routes of every level whose spec writes them
        /// (<see cref="ForwardDefenceSpec.AuthorsAirRoutes"/>), from the same layout attempt the level was written from.
        /// Only the flying paths of the level asset change; a level whose ground no longer matches its spec is refused,
        /// because then the whole map has to be laid out again. Safe to run again.
        /// </summary>
        public static string ApplyFlightRoutes()
        {
            var report = new System.Text.StringBuilder();
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (spec.Layout.Forward == null || !spec.Layout.Forward.AuthorsAirRoutes)
                {
                    continue;
                }

                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{spec.Key}.asset");
                report.Append(spec.Key).Append(": ").Append(level == null ? "no level asset" : WriteFlightRoutes(level, spec)).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static string WriteFlightRoutes(LevelDefinition level, CampaignLevelSpec spec)
        {
            var failures = new List<string>();
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec.Layout, attempt);
                List<string> errors = LayoutChecks.Check(layout, spec.Layout, BalanceSheet.Rules);
                if (errors.Count > 0)
                {
                    failures.Add($"attempt {attempt}: {string.Join("; ", errors)}");
                    continue;
                }

                if (!SameGround(level, layout))
                {
                    return $"attempt {attempt} passes but its roads or gates are not the level's: lay the level out again";
                }

                var so = new SerializedObject(level);
                SerializedProperty paths = so.FindProperty("_paths");
                WriteCells(paths.GetArrayElementAtIndex(WaveComposer.NorthAirRoute).FindPropertyRelative("Waypoints"), Vectors(layout.NorthAir));
                WriteCells(paths.GetArrayElementAtIndex(WaveComposer.SouthAirRoute).FindPropertyRelative("Waypoints"), Vectors(layout.SouthAir));
                so.ApplyModifiedPropertiesWithoutUndo();
                List<string> invalid = ValidateLayoutCopy(level);
                EditorUtility.SetDirty(level);
                return $"attempt {attempt}, north {string.Join(" ", layout.NorthAir)}, south {string.Join(" ", layout.SouthAir)}, validator errors {invalid.Count}{(invalid.Count > 0 ? ": " + string.Join("; ", invalid) : string.Empty)}";
            }

            return "no attempt passes the layout checks\n" + string.Join("\n", failures);
        }

        // The roads and the gates of a level against a layout: what a flight route may not move.
        private static bool SameGround(LevelDefinition level, RoadLayout layout)
        {
            Vector2Int[] main = Vectors(layout.Road);
            if (!level.Paths[WaveComposer.Road].Waypoints.SequenceEqual(main) || level.Blockades.Length != layout.Gates.Count)
            {
                return false;
            }

            for (int i = 0; i < layout.Gates.Count; i++)
            {
                if (level.Blockades[i].Cell != Vector(layout.Gates[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Round 88k: one level's terrain pictures again from its map and theme, nothing else (no layout, no waves): for a
        /// change to how the ground is painted or to a theme's ground values. Tools/PlayTest/Scripts/RebakeTerrain.cs.
        /// </summary>
        internal static string RebakeLevelTerrain(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");
            if (level == null)
            {
                return $"Level_{key} is missing";
            }

            BakeTerrain(level);
            RememberBake(level);
            AssetDatabase.SaveAssets();
            return $"Level_{key}: terrain baked again ({level.ClearedCells.Length} cleared cells)";
        }

        /// <summary>
        /// Round 29: one campaign level's map again from its spec (layout, terrain bake, the arena copies that borrow its map),
        /// for a spec change to a single level while the full generator must not run. Everything else about the level stays;
        /// its waves must be solved again afterwards (the geometry changed).
        /// </summary>
        internal static string RelayoutCampaignLevel(string key)
        {
            CampaignLevelSpec spec = null;
            foreach (CampaignLevelSpec[] continent in LevelSpecs.Continents)
            {
                foreach (CampaignLevelSpec candidate in continent)
                {
                    spec = candidate.Key == key ? candidate : spec;
                }
            }

            if (spec == null)
            {
                return $"no level spec {key}";
            }

            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");
            var blockade = AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{DataRoot}/Towers/Blockade.asset");
            if (level == null || blockade == null)
            {
                return $"Level_{key} or the Blockade tower is missing: run the full generator first";
            }

            RoadLayout layout = WriteBestLayout(level, spec, blockade, DifficultyAssets());
            BakeTerrain(level);
            RememberBake(level);
            int arenas = RebuildArenaCopiesOf(level.name);
            AssetDatabase.SaveAssets();
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            var gates = new List<string>();
            foreach (Cell gate in layout.Gates)
            {
                // Round 88i: a forward-defence map has gates on the second road too; those read against its own walk.
                int index = LayoutGeometry.IndexOf(walk, gate);
                List<Cell> own = walk;
                string of = string.Empty;
                if (index < 0 && layout.SecondRoad != null && LayoutGeometry.IndexOf(LayoutGeometry.Walk(layout.SecondRoadToBase), gate) >= 0)
                {
                    own = LayoutGeometry.Walk(layout.SecondRoadToBase);
                    of = " of the second road";
                }
                else if (index < 0 && layout.ThirdRoad != null)
                {
                    own = LayoutGeometry.Walk(layout.ThirdRoadToBase);
                    of = " of the third road";
                }

                index = index >= 0 ? index : LayoutGeometry.IndexOf(own, gate);
                gates.Add($"{index} ({(float)index / Math.Max(1, own.Count - 1):P0}{of})");
            }

            return $"{key}: attempt {layout.Attempt}, road {walk.Count} cells, gates at {string.Join(", ", gates)}, first gate share {spec.Layout.FirstGateShare:0.00}, {arenas} arena copies rebuilt";
        }

        // The validator runs on a fresh copy: the asset caches its road and terrain, which the write just changed.
        private static List<string> ValidateLayoutCopy(LevelDefinition level)
        {
            LevelDefinition copy = Object.Instantiate(level);
            var errors = new List<string>();
            try
            {
                LevelValidator.ValidateLayout(copy, errors);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }

            return errors;
        }

        // Everything about a level that does not depend on its map.
        private static void WriteLevelBasics(LevelDefinition level, CampaignLevelSpec spec, int continent, VisualTheme theme, GeneratorContext context)
        {
            var so = new SerializedObject(level);
            so.FindProperty("_displayName").stringValue = spec.Name;
            so.FindProperty("_regionName").stringValue = spec.Area;
            so.FindProperty("_briefing").stringValue = spec.Briefing;
            so.FindProperty("_cellSize").floatValue = 1f;
            so.FindProperty("_theme").objectReferenceValue = theme;
            SerializedProperty camera = so.FindProperty("_camera");
            camera.FindPropertyRelative("PitchDegrees").floatValue = CameraPitchDegrees;
            camera.FindPropertyRelative("YawDegrees").floatValue = CameraYawDegrees;
            camera.FindPropertyRelative("FitMargin").floatValue = 0.04f;
            so.FindProperty("_startingMoney").intValue = spec.Money;
            WriteStartEnergy(so.FindProperty("_startEnergy"), spec.StartEnergy, context.Difficulties);
            WriteRoutes(so.FindProperty("_routes"), spec.Routes, context.Difficulties);
            so.FindProperty("_enemyHealthMultiplier").floatValue = 1f;
            so.FindProperty("_baseHealth").intValue = spec.BaseHealth;
            so.FindProperty("_hero").objectReferenceValue = context.Hero;
            so.FindProperty("_baseTurret").objectReferenceValue = context.BaseTurret;
            SerializedProperty stars = so.FindProperty("_starBaseHealthFractions");
            stars.arraySize = 2;
            stars.GetArrayElementAtIndex(0).floatValue = 0.5f;
            stars.GetArrayElementAtIndex(1).floatValue = 0.9f;

            SerializedProperty reward = so.FindProperty("_reward");
            reward.FindPropertyRelative("NewTower").objectReferenceValue = string.IsNullOrEmpty(spec.RewardTower) ? null : TowerById(context, spec.RewardTower);
            reward.FindPropertyRelative("Source").intValue = (int)(UnlockSource)Enum.Parse(typeof(UnlockSource), spec.Source);
            reward.FindPropertyRelative("Story").stringValue = spec.RewardStory;
            reward.FindPropertyRelative("Credit").stringValue = spec.Credit;
            SetReferences(reward.FindPropertyRelative("NewPathObjects"), spec.RewardGadgets.Select(id => (Object)PathObjectById(context, id)).ToArray());
            reward.FindPropertyRelative("HeroPerk").objectReferenceValue = string.IsNullOrEmpty(spec.RewardHeroPerk) ? null : context.HeroPerks[spec.RewardHeroPerk];

            reward.FindPropertyRelative("NewRecipe").objectReferenceValue = string.IsNullOrEmpty(spec.RewardRecipe) ? null : RecipeById(spec.RewardRecipe);

            // The bar shows only what is unlocked, so every level sells its continent's whole roster.
            // S5 M5: and a gun an earlier level of the continent rewards that is not in the roster (the Acid Sprayer),
            // from the level that rewards it on (a level sells what it grants: WorldContentTests).
            var roster = new List<string>(LevelSpecs.Rosters[continent]);
            foreach (CampaignLevelSpec earlier in LevelSpecs.Continents[continent])
            {
                if (!string.IsNullOrEmpty(earlier.RewardTower) && !roster.Contains(earlier.RewardTower))
                {
                    roster.Add(earlier.RewardTower);
                }

                if (earlier.Key == spec.Key)
                {
                    break;
                }
            }

            SetReferences(so.FindProperty("_availableTowers"), roster.Select(id => (Object)TowerById(context, id)).ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // S5 round A: the drone energy a level starts with per difficulty, where its spec writes it. A spec without it
        // leaves the level's list alone (levels 1 to 6 have none; a list set by hand stays).
        private static void WriteStartEnergy(SerializedProperty list, int[] energy, DifficultyProfile[] difficulties)
        {
            if (energy.Length == 0)
            {
                return;
            }

            list.arraySize = Mathf.Min(energy.Length, difficulties.Length);
            for (int d = 0; d < list.arraySize; d++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(d);
                entry.FindPropertyRelative("Difficulty").objectReferenceValue = difficulties[d];
                entry.FindPropertyRelative("Energy").intValue = energy[d];
            }
        }

        // S5: the roads that open or close during the level, where its spec writes any (RouteWindow). The road's own
        // waves are the first difficulty's; every difficulty that differs from them gets an entry of its own. A spec
        // without any leaves the level's list empty.
        private static void WriteRoutes(SerializedProperty list, RouteScheduleSpec[] routes, DifficultyProfile[] difficulties)
        {
            list.arraySize = routes.Length;
            for (int i = 0; i < routes.Length; i++)
            {
                RouteScheduleSpec route = routes[i];
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_pathIndex").intValue = RouteScheduleSpec.PathOf(route.Road);
                entry.FindPropertyRelative("_opensAtWave").intValue = route.OpensFor(0);
                entry.FindPropertyRelative("_closesAtWave").intValue = route.ClosesFor(0);
                entry.FindPropertyRelative("_warnWaves").intValue = route.WarnWaves;
                entry.FindPropertyRelative("_countdownWaves").intValue = route.CountdownWaves;
                entry.FindPropertyRelative("_color").colorValue = ColourOr(route.Colour, RouteWindow.DefaultColor);
                entry.FindPropertyRelative("_sealedPiece").stringValue = route.SealedPiece;
                entry.FindPropertyRelative("_openedPiece").stringValue = route.OpenedPiece;

                var own = new List<int>();
                for (int d = 1; d < difficulties.Length; d++)
                {
                    if (route.OpensFor(d) != route.OpensFor(0) || route.ClosesFor(d) != route.ClosesFor(0))
                    {
                        own.Add(d);
                    }
                }

                SerializedProperty timings = entry.FindPropertyRelative("_perDifficulty");
                timings.arraySize = own.Count;
                for (int t = 0; t < own.Count; t++)
                {
                    SerializedProperty timing = timings.GetArrayElementAtIndex(t);
                    timing.FindPropertyRelative("Difficulty").objectReferenceValue = difficulties[own[t]];
                    timing.FindPropertyRelative("OpensAtWave").intValue = route.OpensFor(own[t]);
                    timing.FindPropertyRelative("ClosesAtWave").intValue = route.ClosesFor(own[t]);
                }
            }
        }

        // S5 round B: the level's own events, where its spec writes any. A lightning cell is written as the map is and
        // mirrored with a flipped map, as every cell of a spec is.
        private static void WriteEvents(SerializedProperty list, LevelEvent[] events, RoadLayout layout, DifficultyProfile[] difficulties)
        {
            if (events.Length == 0)
            {
                return;
            }

            list.arraySize = events.Length;
            for (int i = 0; i < events.Length; i++)
            {
                LevelEvent e = events[i];
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_kind").enumValueIndex = (int)e.Kind;
                entry.FindPropertyRelative("_fromWave").intValue = e.FromWave;
                entry.FindPropertyRelative("_toWave").intValue = e.ToWave;
                SerializedProperty cells = entry.FindPropertyRelative("_cells");
                cells.arraySize = e.Cells.Length;
                for (int c = 0; c < e.Cells.Length; c++)
                {
                    var cell = new Cell(e.Cells[c].x, e.Cells[c].y);
                    cell = layout.BaseEdge == BaseEdge.West ? LayoutFlip.Across(layout, cell) : cell;
                    cells.GetArrayElementAtIndex(c).vector2IntValue = new Vector2Int(cell.X, cell.Y);
                }

                entry.FindPropertyRelative("_delay").floatValue = e.Delay;
                entry.FindPropertyRelative("_seconds").floatValue = e.Seconds;
                entry.FindPropertyRelative("_radius").floatValue = e.Radius;
                entry.FindPropertyRelative("_amount").floatValue = e.Amount;
                entry.FindPropertyRelative("_energy").intValue = e.Energy;
                entry.FindPropertyRelative("_focus").boolValue = e.Focus;
                entry.FindPropertyRelative("_snowfall").floatValue = e.Snowfall;
                entry.FindPropertyRelative("_warnWaves").intValue = e.WarnWaves;
                entry.FindPropertyRelative("_fogThinned").floatValue = e.FogThinned;

                // Specs v2: a pod's coins per difficulty, where the spec writes them (level 15).
                SerializedProperty coins = entry.FindPropertyRelative("_coinsPerDifficulty");
                coins.arraySize = Mathf.Min(e.CoinsPerDifficulty.Length, difficulties.Length);
                for (int d = 0; d < coins.arraySize; d++)
                {
                    SerializedProperty own = coins.GetArrayElementAtIndex(d);
                    own.FindPropertyRelative("Difficulty").objectReferenceValue = difficulties[d];
                    own.FindPropertyRelative("Coins").intValue = e.CoinsPerDifficulty[d];
                }
                entry.FindPropertyRelative("_feeds").enumValueIndex = (int)e.Feeds;
                entry.FindPropertyRelative("_feedSeconds").floatValue = e.FeedSeconds;
                entry.FindPropertyRelative("_feedRate").floatValue = e.FeedRate;
                entry.FindPropertyRelative("_color").colorValue = e.Color;
            }
        }

        private static void WriteLayout(LevelDefinition level, CampaignLevelSpec spec, RoadLayout layout, TowerDefinition blockade, DifficultyProfile[] difficulties)
        {
            var so = new SerializedObject(level);
            var size = new Vector2Int(layout.Width, layout.Height);
            so.FindProperty("_gridSize").vector2IntValue = size;
            WriteEvents(so.FindProperty("_events"), spec.Events, layout, difficulties);
            WriteBossRaid(so, spec.BossRaid);

            // Road 0, flying routes 1 and 2, an optional second road as path 3 and a third as path 4 (S5: a map of
            // three fronts), which the waves use by index (LayoutChecks.SecondRoadPath, ThirdRoadPath).
            Vector2Int[] main = Vectors(layout.Road);
            var paths = new List<(string Name, bool Flying, Vector2Int[] Waypoints)>
            {
                ("Road", false, main),
                ("North air route", true, Vectors(layout.NorthAir)),
                ("South air route", true, Vectors(layout.SouthAir)),
            };
            if (layout.SecondRoad != null)
            {
                paths.Add(("Second road", false, MergeIntoMain(Vectors(layout.SecondRoad), main)));
            }

            if (layout.ThirdRoad != null && layout.ThirdRoad.Length > 0)
            {
                if (paths.Count != LayoutChecks.ThirdRoadPath)
                {
                    throw new InvalidOperationException($"Level {spec.Key}: a third road needs a second road before it (it is path {LayoutChecks.ThirdRoadPath}).");
                }

                paths.Add(("Third road", false, MergeIntoMain(Vectors(layout.ThirdRoad), main)));
            }

            WritePaths(so.FindProperty("_paths"), paths.ToArray());
            so.FindProperty("_roadWidth").intValue = layout.RoadWidth;
            Vector2Int[] plazas = Vectors(layout.PlazaCells);
            WriteCells(so.FindProperty("_plazaCells"), plazas);
            HashSet<Vector2Int> road = RoadCells(size, paths, layout.RoadWidth, plazas);

            TerrainPatch[] terrain = layout.Terrain.Select(p => new TerrainPatch { Cell = Vector(p.Cell), Kind = (TerrainKind)p.Kind }).ToArray();
            // C2-F6: the sinkholes follow the nests, as nests that open late (numbered after the ordinary ones).
            ElementNest[] nests = layout.Nests.Select(n => new ElementNest { Cell = Vector(n.Cell), Element = (Element)Enum.Parse(typeof(Element), n.Element) })
                .Concat(layout.Sinkholes.Select(s => new ElementNest { Cell = Vector(s.Cell), Element = (Element)Enum.Parse(typeof(Element), s.Element), OpensAtWave = s.OpensAtWave }))
                .ToArray();
            Vector2Int[] gates = Vectors(layout.Gates);

            // Gates and nests reserve their cells, so no rock or mining node lands on one.
            // Round 88j: so do the second line's build cells; a rock there would take a spot out of a small pocket.
            // S5 round A: and the build ground of an island map, which is all the ground such a map has.
            Vector2Int[] reserved = gates.Concat(NestCells(nests)).Concat(Vectors(layout.SecondLine)).Concat(Vectors(layout.EmergencySpots)).Concat(Vectors(layout.Islands)).ToArray();
            // S5 M4: the level's landmark keeps its ground: no rock, no ore and no tower on it.
            LandmarkSpec landmark = spec.Look?.Landmark;
            Vector2Int[] landmarkGround = LandmarkGround(landmark, layout, size, road, reserved);
            reserved = reserved.Concat(landmarkGround).ToArray();
            WriteLandmark(so.FindProperty("_landmarks"), landmark, layout);
            // S5 M6: the burrow spots of a level a burrowing boss ends (mirrored with a flipped map, as every cell
            // of a spec is) and the spans over its ravine.
            WriteCells(so.FindProperty("_burrowSpots"), spec.BossSpots.Select(cell => SpecCell(cell, layout)).ToArray());
            Vector2[] burrowRocks = spec.BossRocks.Select(rock => SpecRock(rock, layout)).ToArray();
            SerializedProperty rocks = so.FindProperty("_burrowRocks");
            rocks.arraySize = burrowRocks.Length;
            for (int i = 0; i < burrowRocks.Length; i++)
            {
                rocks.GetArrayElementAtIndex(i).vector2Value = burrowRocks[i];
            }

            WriteSpans(so.FindProperty("_spans"), spec.Spans, layout);
            int seed = spec.Layout.Seed * ScatterSeedFactor + layout.Attempt;
            // S5 round C: a terrace is written whole (the erosion that roughens a drawn patch leaves it alone); so are
            // the level's own raised blocks and its own liquid (ForwardDefenceSpec.Plateaus, Liquids): a mesa's edge,
            // a lava channel's bank and a ravine's lip are where the author drew them.
            // S5 M6b (2026-11-29): and the cell of a hand-placed nest (they come first in the layout's nests): eroded,
            // the nest moved to the patch's next cell (Kestrel Drop's quicksand nest at (1,5) came out at (1,6)).
            int authoredNests = spec.Layout.Forward?.Nests?.Length ?? 0;
            Vector2Int[] authored = Vectors(layout.Terraces).Concat(Vectors(layout.Plateaus)).Concat(Vectors(layout.Liquids))
                .Concat(NestCells(nests).Take(authoredNests)).Concat(layout.Sinkholes.Select(s => Vector(s.Cell))).ToArray();
            TerrainPatch[] kept = WriteTerrain(so.FindProperty("_terrain"), terrain, road, gates, authored);
            Vector2Int[] blocked = ScatterBlocked(size, road, terrain, reserved, seed, BlockedFraction);
            Vector2Int[] cleared = ClearedCells(blocked, layout, kept).Concat(Shores(size, road, layout, kept, blocked))
                .Concat(landmarkGround.Where(cell => !kept.Any(p => p.Cell == cell && TerrainMap.IsLiquid(p.Kind)))).Distinct().ToArray();

            // Round 88i: a closed approach is where the ore lies (no gun stands there anyway, and the harvester's flight
            // from the base stays short): its nodes take cleared cells of the approach.
            Vector2Int[] mines = cleared.Length == 0
                ? PickMineCells(size, road, terrain, blocked, reserved, seed + MineSeedOffset)
                // Specs v2: not on a level's own bare ground (RoadLayout.Bare): that is closed ground too, but it lies
                // along a lead-in or between two kill zones, far from the base the harvester flies from.
                : PickMineCells(size, road, kept, blocked, reserved, seed + MineSeedOffset, cleared.Except(Vectors(layout.Bare)).Except(landmarkGround).ToArray());
            WriteCells(so.FindProperty("_blockedCells"), blocked);
            // S5 M7a: the ground under the burrow rocks is closed after the rest is drawn, so no scattered rock and no
            // ore node moves for it.
            Vector2Int[] rockGround = RockGround(burrowRocks, size).Where(cell => !road.Contains(cell) && !kept.Any(p => p.Cell == cell && TerrainMap.IsLiquid(p.Kind)))
                .Except(blocked).ToArray();
            WriteCells(so.FindProperty("_clearedCells"), cleared.Concat(rockGround).Distinct().Except(mines).ToArray());
            WriteCells(so.FindProperty("_secondLineCells"), Vectors(layout.SecondLine).Concat(Vectors(layout.EmergencySpots)).ToArray());
            WriteCells(so.FindProperty("_mineCells"), mines);
            WriteNests(so.FindProperty("_nests"), nests, kept);

            // The first continent's bosses come through the main gate (Docs/LEVEL_GUIDE.md).
            SerializedProperty entrance = so.FindProperty("_bossEntrance");
            entrance.FindPropertyRelative("Kind").enumValueIndex = (int)EntranceKind.Gate;
            entrance.FindPropertyRelative("Cell").vector2IntValue = Vector2Int.zero;

            SerializedProperty blockades = so.FindProperty("_blockades");
            blockades.arraySize = gates.Length;
            for (int i = 0; i < gates.Length; i++)
            {
                SerializedProperty element = blockades.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Cell").vector2IntValue = gates[i];
                element.FindPropertyRelative("Blockade").objectReferenceValue = blockade;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            // Round 65: raised ground keeps clear of the road, slopes down over a ring no tower stands on, and closes the
            // cells a gun could not see the road from.
            ApplyPlateauSkirt(level);
        }

        private static Vector2Int SpecCell(Cell cell, RoadLayout layout) =>
            new Vector2Int(Mirrored(layout) ? layout.Width - 1 - cell.X : cell.X, cell.Y);

        private static Vector2 SpecRock(float[] rock, RoadLayout layout) =>
            new Vector2(Mirrored(layout) ? layout.Width - 1 - rock[0] : rock[0], rock[1]);

        // A spec's cells are mirrored on every map whose base is not in the east, as they always were; C2-F1: not on a
        // split centre base, which is never flipped (its cells stand where the spec writes them).
        private static bool Mirrored(RoadLayout layout) => layout.BaseEdge != BaseEdge.East && layout.BaseEdge != BaseEdge.CentreSplit;

        // The cells of the field under the burrow rocks.
        private static IEnumerable<Vector2Int> RockGround(Vector2[] rocks, Vector2Int size)
        {
            foreach (Vector2 rock in rocks)
            {
                for (int x = 0; x < size.x; x++)
                {
                    for (int y = 0; y < size.y; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (LevelDefinition.UnderBurrowRock(rock, cell))
                        {
                            yield return cell;
                        }
                    }
                }
            }
        }

        private static void WriteSpans(SerializedProperty list, SpanSpec[] spans, RoadLayout layout)
        {
            list.arraySize = spans.Length;
            for (int i = 0; i < spans.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("PathIndex").intValue = RouteScheduleSpec.PathOf(spans[i].Road);
                element.FindPropertyRelative("From").vector2IntValue = SpecCell(spans[i].From, layout);
                element.FindPropertyRelative("To").vector2IntValue = SpecCell(spans[i].To, layout);
                element.FindPropertyRelative("Intact").stringValue = spans[i].Intact;
                element.FindPropertyRelative("Warned").stringValue = spans[i].Warned;
                element.FindPropertyRelative("Fallen").stringValue = spans[i].Fallen;
                element.FindPropertyRelative("Focus").boolValue = spans[i].Focus;
            }
        }

        // A landmark is written unmirrored, as the map is: a flipped map stands it on the mirrored cell.
        private static Vector2Int LandmarkCell(LandmarkSpec landmark, RoadLayout layout) => UnmirroredCell(landmark.Cell, layout);

        private static Vector2Int UnmirroredCell(Cell cell, RoadLayout layout) =>
            new Vector2Int(Mirrored(layout) ? layout.Width - 1 - cell.X : cell.X, cell.Y);

        // The cells of the field round a landmark's pivot, less the road and what the level reserved before it.
        private static Vector2Int[] LandmarkGround(LandmarkSpec landmark, RoadLayout layout, Vector2Int size, HashSet<Vector2Int> road, Vector2Int[] reserved)
        {
            var ground = new List<Vector2Int>();
            if (landmark == null)
            {
                return ground.ToArray();
            }

            Vector2Int centre = LandmarkCell(landmark, layout);
            int reach = Mathf.CeilToInt(landmark.ClearCells);
            for (int x = Mathf.Max(0, centre.x - reach); x <= Mathf.Min(size.x - 1, centre.x + reach); x++)
            {
                for (int y = Mathf.Max(0, centre.y - reach); y <= Mathf.Min(size.y - 1, centre.y + reach); y++)
                {
                    var cell = new Vector2Int(x, y);
                    if ((cell - centre).magnitude <= landmark.ClearCells && !road.Contains(cell) && !reserved.Contains(cell))
                    {
                        ground.Add(cell);
                    }
                }
            }

            return ground.ToArray();
        }

        private static void WriteLandmark(SerializedProperty list, LandmarkSpec landmark, RoadLayout layout)
        {
            list.arraySize = landmark != null ? 1 : 0;
            if (landmark == null)
            {
                return;
            }

            SerializedProperty element = list.GetArrayElementAtIndex(0);
            element.FindPropertyRelative("Mesh").stringValue = landmark.Mesh;
            element.FindPropertyRelative("Cell").vector2IntValue = LandmarkCell(landmark, layout);
            element.FindPropertyRelative("Scale").floatValue = landmark.Scale;
            element.FindPropertyRelative("Yaw").floatValue = landmark.Yaw;
            element.FindPropertyRelative("ClearCells").floatValue = landmark.ClearCells;
            float[] flow = landmark.FlowAtlas;
            element.FindPropertyRelative("FlowAtlas").rectValue = flow.Length == 4 ? new Rect(flow[0], flow[1], flow[2], flow[3]) : Rect.zero;
            element.FindPropertyRelative("FlowSpeed").floatValue = landmark.FlowSpeed;
            element.FindPropertyRelative("Glow").colorValue = ColourOr(landmark.Glow, Color.white);
            element.FindPropertyRelative("GlowStrength").floatValue = landmark.GlowStrength;
            element.FindPropertyRelative("GlowRadius").floatValue = landmark.GlowRadius;
            element.FindPropertyRelative("GlowRing").floatValue = landmark.GlowRing;
            element.FindPropertyRelative("EmissionGain").floatValue = landmark.EmissionGain;
            SerializedProperty veins = element.FindPropertyRelative("VeinStarts");
            veins.arraySize = landmark.VeinStarts.Length;
            for (int i = 0; i < veins.arraySize; i++)
            {
                veins.GetArrayElementAtIndex(i).vector2IntValue = UnmirroredCell(landmark.VeinStarts[i], layout);
            }
        }

        // Round 88i: a closed approach holds no tower. Its cells that the terrain left as ground (the sand flats cover the
        // rest) and that carry no scattered rock are the level's cleared cells.
        private static Vector2Int[] ClearedCells(Vector2Int[] scattered, RoadLayout layout, TerrainPatch[] terrain)
        {
            var taken = new HashSet<Vector2Int>(terrain.Where(p => TerrainMap.IsLiquid(p.Kind)).Select(p => p.Cell));
            taken.UnionWith(scattered);
            return Vectors(layout.Sealed).Where(cell => !taken.Contains(cell)).ToArray();
        }

        // S5 round A, an island map: the lake's thin ends are eroded away before the terrain is written, and what is
        // left there is shore, not build ground. Every cell off the road that is no island, no second line, no liquid
        // and no rock is cleared ground, so towers stand on the islands only.
        private static IEnumerable<Vector2Int> Shores(Vector2Int size, HashSet<Vector2Int> road, RoadLayout layout, TerrainPatch[] terrain, Vector2Int[] scattered)
        {
            if (layout.Islands.Count == 0)
            {
                yield break;
            }

            var taken = new HashSet<Vector2Int>(terrain.Where(p => TerrainMap.IsLiquid(p.Kind)).Select(p => p.Cell));
            taken.UnionWith(scattered);
            taken.UnionWith(road);
            taken.UnionWith(Vectors(layout.Islands));
            taken.UnionWith(Vectors(layout.SecondLine));
            taken.UnionWith(Vectors(layout.EmergencySpots));
            taken.UnionWith(Vectors(layout.Sealed));
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!taken.Contains(cell))
                    {
                        yield return cell;
                    }
                }
            }
        }

        private static Vector2Int Vector(Cell cell) => new Vector2Int(cell.X, cell.Y);

        private static Vector2Int[] Vectors(IEnumerable<Cell> cells) => cells.Select(Vector).ToArray();

        private static TowerDefinition TowerById(GeneratorContext context, string id)
        {
            TowerDefinition tower = context.Roster.Standard.Concat(context.Roster.Hybrids).Concat(context.Roster.Merged).Append(context.Roster.AcidSprayer).FirstOrDefault(t => t != null && t.Id == id);
            return tower != null ? tower : throw new InvalidOperationException($"No tower with id '{id}'.");
        }

        private static CombineRecipe RecipeById(string id) => Required<CombineRecipe>($"{DataRoot}/Recipes/{id}.asset");

        private static CombineRecipe[] RecipesOffered(CampaignLevelSpec spec) =>
            LevelSpecs.RecipesOffered(LevelSpecs.All, spec).Select(RecipeById).ToArray();

        private static PathObjectDefinition PathObjectById(GeneratorContext context, string id)
        {
            PathObjectDefinition gadget = context.PathObjects.FirstOrDefault(p => p.name == id);
            return gadget != null ? gadget : throw new InvalidOperationException($"No path object with id '{id}'.");
        }

        // Crystal Plains: grey-blue stone under a violet sky, glowing crystal everywhere. Each level tints the palette
        // with its dominant element, so the continent reads as one place with its own corners.
        private static Palette ContinentPalette(string tint)
        {
            var palette = new Palette
            {
                Background = new Color(0.03f, 0.03f, 0.07f),
                Ground = new Color(0.15f, 0.16f, 0.22f),
                Path = new Color(0.8f, 0.84f, 0.96f),
                Slot = new Color(0.3f, 0.55f, 1f),
                Base = new Color(0.35f, 0.85f, 1f),
                Light = new Color(0.94f, 0.94f, 1f),
                LightIntensity = 1.25f,
                Sky = new Color(0.32f, 0.32f, 0.46f),
                Fog = new Color(0.04f, 0.04f, 0.09f),
                FogDensity = 0.01f,
                Bloom = 1.3f,
                Rock = new Color(0.36f, 0.36f, 0.44f),
                Accent = new Color(0.6f, 0.62f, 1f),
                Water = new Color(0.08f, 0.36f, 0.6f),
                Lava = new Color(1f, 0.42f, 0.1f),
                Sand = new Color(0.55f, 0.52f, 0.58f),
                Props = new[] { PropKind.Rock, PropKind.Crystal, PropKind.Boulder, PropKind.Crystal, PropKind.Frond, PropKind.Rock },
                Vein = 0.55f,
                AmbientRate = 10f,
                AmbientRise = 0.1f,
                Ambience = AmbienceKind.Wind,
                Plant = new Color(0.32f, 0.42f, 0.56f),
            };

            if (ContinentTints.TryGetValue(tint, out Tint apply))
            {
                apply(ref palette);
            }

            return palette;
        }
    }
}
