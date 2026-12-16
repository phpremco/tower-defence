using System.Text;
using Game.Balance;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// C2-F1: the split-base proof map (<see cref="LevelSpecs.SplitProof"/>) as assets, outside the campaign: its level,
    /// theme and waves in <see cref="SplitProofFolder"/>, which no campaign step reads, writes or cleans. The level is
    /// made as a campaign level is (layout, checks, validator, baked ground) and its waves are composed by the campaign
    /// model with the map read as a level after the catalog's last (so a player of Ashen Reach's latest level plays it).
    /// No map node, no story, no reward, no bake cache entry. Safe to run again: the same spec gives the same files.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string SplitProofFolder = "Assets/_Project/Data/TestLevels";

        /// <summary>The proof map's level asset.</summary>
        public const string SplitProofLevelPath = SplitProofFolder + "/Level_" + LevelSpecs.SplitProofKey + ".asset";

        // Its theme starts as a copy of Obsidian Steps' (Ashen Reach's environment, liquids and mist) and wears its tint.
        private const string SplitProofThemeSource = DataRoot + "/Levels/Theme_C2_15.asset";
        private const int AshenContinent = 1;
        private const string SplitProofDronesFrom = "C2_15";

        [MenuItem("Tools/Generate/C2-F1 split-base proof map")]
        public static void ApplySplitProofLevelMenu() => Debug.Log(ApplySplitProofLevel());

        public static string ApplySplitProofLevel()
        {
            CampaignLevelSpec spec = LevelSpecs.SplitProof;
            if (!AssetDatabase.IsValidFolder(SplitProofFolder))
            {
                AssetDatabase.CreateFolder(DataRoot, "TestLevels");
            }

            string themePath = $"{SplitProofFolder}/Theme_{spec.Key}.asset";
            if (AssetDatabase.LoadAssetAtPath<VisualTheme>(themePath) == null && !AssetDatabase.CopyAsset(SplitProofThemeSource, themePath))
            {
                return "no theme to start the proof map from: " + SplitProofThemeSource;
            }

            return BuildProofLevel(spec, AshenContinent, SplitProofDronesFrom);
        }

        // A proof map of a continent as assets: built as a campaign level is, into the test levels' folder.
        private static string BuildProofLevel(CampaignLevelSpec spec, int continent, string dronesFrom)
        {
            var report = new StringBuilder();
            GeneratorContext context = ContextFromAssets();
            _levelFolder = SplitProofFolder;
            _dronesFrom = dronesFrom;
            try
            {
                LevelDefinition level = BuildCampaignLevel(spec, continent, GadgetsForSale(spec, context), context);
                BakeTerrain(level);
                EditorUtility.SetDirty(level);
                AssetDatabase.SaveAssets();
                report.Append($"{level.name}: grid {level.GridSize.x}x{level.GridSize.y}, {level.Blockades.Length} gates, {level.Paths.Length} paths, base fronts {BaseFronts.ApproachPaths(level).Count}, {level.SecondLineCells.Length} second-line cells\n");
                report.Append(WriteProofWaves(level, spec, continent)).Append('\n');
                report.Append(StartMoneyEstimator.WriteMissing(level, AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceStages.CampaignPath).Difficulties)).Append('\n');
                AssetDatabase.SaveAssets();
                // Its texts are in the data table (en.data.txt) like a campaign level's; the fields take their keys.
                System.Collections.Generic.List<string> missing = LocalisationTables.KeyKnownTexts(out int keyed);
                AssetDatabase.SaveAssets();
                report.Append($"{keyed} text field(s) keyed; {missing.Count} text(s) the table lacks\n");
            }
            finally
            {
                _levelFolder = null;
                _dronesFrom = null;
            }

            return report.ToString();
        }

        // The campaign model as the waves step builds it, with the proof map after the catalog's last level.
        private static string WriteProofWaves(LevelDefinition level, CampaignLevelSpec spec, int continent)
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceStages.CampaignPath);
            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceStages.UpgradesPath);
            var unlocks = AssetDatabase.LoadAssetAtPath<UnlockTable>(BalanceStages.UnlocksPath);
            // The calibration is applied once the proof map is in (BalanceLedger.Campaign's own order: levels, then calibration).
            CampaignModel model = BalanceLedger.Campaign(campaign, upgrades, unlocks.StartingTowerIds, BalanceSheet.Rules);
            Bestiary bestiary = BestiaryFromAssets();
            foreach (EnemyDefinition enemy in bestiary.All)
            {
                model.Enemies[enemy.name] = BalanceLedger.Stats(enemy);
            }

            foreach (Game.Balance.BossSpec boss in spec.Waves.Bosses)
            {
                if (!model.Enemies.ContainsKey(boss.Enemy) && bestiary.ById(boss.Enemy) is EnemyDefinition named)
                {
                    model.Enemies[named.name] = BalanceLedger.Stats(named);
                }
            }

            BalanceLedger.AddLevel(model, level, continent, campaign.Difficulties);
            int index = model.IndexOf(spec.Key);
            var calibration = AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath);
            calibration?.Apply(model);
            var scheduleErrors = new System.Collections.Generic.List<string>();
            SurpriseSchedule.Check(level, spec.Waves.Surprises, spec.Waves.Waves, bestiary.ById, scheduleErrors);
            RoadSchedule.Check(level, spec.Waves.RoadPlan, spec.Waves.Waves, scheduleErrors);
            System.Collections.Generic.List<System.Collections.Generic.List<WaveSpec>> sets = model.BuildWaves(index, spec.Waves, out _);
            float bonus = model.PlayerAt(index, WaveSolver.SolveDifficulty).MeanTowerBonus;
            WriteWaveSets(level, campaign, sets, bestiary, bonus, spec.Waves.TargetScale);
            EditorUtility.SetDirty(level);
            return $"waves: {sets.Count} difficulties of {(sets.Count > 0 ? sets[0].Count : 0)} waves, fronts {model.Facts[index].Geometry.Fronts.Count}, ground fronts {model.Facts[index].Shape.GroundFronts(BalanceSheet.Rules.TrunkReference)}{(scheduleErrors.Count > 0 ? "; " + string.Join("; ", scheduleErrors) : string.Empty)}";
        }
    }
}
