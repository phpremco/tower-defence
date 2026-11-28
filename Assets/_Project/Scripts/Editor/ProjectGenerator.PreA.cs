using System.Text;
using Game.Balance;
using Game.Economy;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round S5 Pre-A in data, for a project the full generator is never run on: the research budget with the Acid
    /// Sprayer's upgrades (D13). Writes the permanent upgrades (the planned tower's three among them), what every
    /// level pays in research, the upgrade a Medium player is expected to bring (reported only: the waves are not
    /// solved again), and the boss arenas' names as table keys. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public static string ApplyPreA()
        {
            var report = new StringBuilder();
            report.Append(ApplyUpgradeTiers());

            var campaign = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceStages.CampaignPath);
            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceStages.UpgradesPath);
            var unlocks = AssetDatabase.LoadAssetAtPath<UnlockTable>(BalanceStages.UnlocksPath);
            var before = new int[campaign.Nodes.Count];
            for (int i = 0; i < before.Length; i++)
            {
                before[i] = campaign.Nodes[i].Level != null ? campaign.Nodes[i].Level.Reward.ResearchPoints : 0;
            }

            WriteLevelPayouts(campaign);
            AssetDatabase.SaveAssets();

            CampaignModel model = BalanceLedger.Campaign(campaign, upgrades, unlocks.StartingTowerIds, BalanceSheet.Rules, AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath));
            for (int i = 0; i < campaign.Nodes.Count; i++)
            {
                LevelDefinition level = campaign.Nodes[i].Level;
                int index = level != null ? model.IndexOf(Key(level)) : -1;
                if (index < 0)
                {
                    continue;
                }

                float was = level.ExpectedUpgradeBonus;
                WriteExpectedUpgradeBonus(level, model.PlayerAt(index, WaveSolver.SolveDifficulty).MeanTowerBonus);
                report.Append(System.FormattableString.Invariant($"{level.name}: research {before[i]} -> {level.Reward.ResearchPoints}, expected upgrade bonus {was:0.00} -> {level.ExpectedUpgradeBonus:0.00}\n"));
            }

            report.Append(KeyArenaNames());
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // For reference only: the upgrade a Medium player is expected to bring; the waves are already sized for it.
        private static void WriteExpectedUpgradeBonus(LevelDefinition level, float expectedBonus)
        {
            var so = new SerializedObject(level);
            so.FindProperty("_expectedUpgradeBonus").floatValue = Mathf.Round(Mathf.Clamp01(expectedBonus) * 100f) / 100f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
        }

        // The boss arenas are copies of levels with a name of their own; the name was written as text over its table key.
        private static string KeyArenaNames()
        {
            var report = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { ArenaLevelFolder }))
            {
                var arena = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(arena);
                SerializedProperty name = so.FindProperty("_displayName");
                string keyed = LocalisationTables.KeyOrText(arena, "_displayName", name.stringValue);
                if (keyed != name.stringValue)
                {
                    name.stringValue = keyed;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(arena);
                    report.Append($"{arena.name}: display name -> {keyed}\n");
                }
            }

            return report.ToString();
        }
    }
}
