using Game.Core;
using Game.Drones;
using Game.Enemies;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round PT2 (Remco's play of the two Ashen finales): the Cinder Matriarch's march on the base and what a film's damage
    /// is worth on a boss, and the repair drone's slower weld. Writes those numbers alone, into the three assets that hold them.
    /// </summary>
    public static partial class ProjectGenerator
    {
        // What a level 3 Acid Sprayer does to a boss over its whole bar is then about what 240 coins of another gun do.
        private const float BossFilmDamageFactor = 0.4f;

        /// <summary>The round's numbers (idempotent): CombatRules' film factor, the Cinder Matriarch's finale and the repair drone's rate.</summary>
        public static string ApplyRoundPT2Data()
        {
            var rules = AssetDatabase.LoadAssetAtPath<CombatRules>(CombatRules.AssetPath);
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{MatriarchId}Boss.asset");
            var drone = AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/RepairDrone.asset");
            if (rules == null || boss == null || drone == null)
            {
                return "the combat rules, the Cinder Matriarch's boss data or the repair drone is missing: nothing written";
            }

            var ruleData = new SerializedObject(rules);
            ruleData.FindProperty("_bossFilmDamageFactor").floatValue = BossFilmDamageFactor;
            ruleData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rules);

            var bossData = new SerializedObject(boss);
            WriteMarch(bossData);
            bossData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);
            var droneData = new SerializedObject(drone);
            droneData.FindProperty("_repairPerSecond").floatValue = BalanceSheet.RepairDronePerSecond;
            droneData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(drone);
            AssetDatabase.SaveAssetIfDirty(drone);
            AssetDatabase.SaveAssetIfDirty(rules);
            AssetDatabase.SaveAssetIfDirty(boss);
            return $"{rules.name}: a film on a boss {rules.BossFilmDamageFactor}; {boss.name}: hunts after {boss.Hunt.FinaleCooldownSeconds} s and "
                + $"{boss.Hunt.AdvanceCells} cells, marches below {boss.Hunt.MarchBelow} of her bar at {boss.Hunt.MarchPace}x, gates x{boss.Hunt.MarchGateFactor}, base x{boss.Hunt.MarchBaseFactor}, shell open {boss.Hunt.MarchOpensShell}, hits on her x{boss.Hunt.MarchDamageTaken}; {drone.name}: {drone.RepairPerSecond} a second";
        }

        // The Cinder Matriarch's finale, for a fresh asset (CreateBossData) and for this step.
        private static void WriteMarch(SerializedObject boss)
        {
            boss.FindProperty("_hunt._finaleCooldownSeconds").floatValue = 22f;
            boss.FindProperty("_hunt._advanceCells").floatValue = 12f;
            boss.FindProperty("_hunt._marchBelow").floatValue = 0.5f;
            boss.FindProperty("_hunt._marchPace").floatValue = 1.4f;
            boss.FindProperty("_hunt._marchGateFactor").floatValue = 1.5f;
            boss.FindProperty("_hunt._marchBaseFactor").floatValue = 0.8f;
            boss.FindProperty("_hunt._marchOpensShell").boolValue = true;
            boss.FindProperty("_hunt._marchDamageTaken").floatValue = 1.5f;
        }
    }
}
