using System.Text;
using Game.Balance;
using Game.Drones;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round 88t in data, for a project the full generator is never run on: drone energy. The difficulty profiles
    /// get what a level starts with, gains per second and per wave, and stores at most; the three drones get their
    /// price in energy, and the harvest drone the lighter load of a drone that costs no money. All from
    /// <see cref="BalanceRules"/>; safe to run again, and the generator's own steps (CreateDifficulty, CreateDrone)
    /// write the same.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>What a drone of this job costs in drone energy (the rules' figure).</summary>
        public static int DroneEnergyPriceOf(DroneKind kind)
        {
            BalanceRules rules = BalanceRules.Default;
            switch (kind)
            {
                case DroneKind.Repair:
                    return rules.RepairDroneEnergy;
                case DroneKind.Harvest:
                    return rules.HarvestDroneEnergy;
                default:
                    return rules.AttackDroneEnergy;
            }
        }

        // The drone energy of one difficulty of the balance sheet, by its place in the sheet (Easy first).
        private static void StampDroneEnergy(SerializedObject profile, string difficultyId)
        {
            BalanceRules rules = BalanceRules.Default;
            int index = System.Array.FindIndex(BalanceSheet.Difficulties, sheet => sheet.Id == difficultyId);
            float factor = index < 0 ? 1f : rules.DroneEnergyFactorFor(index);
            profile.FindProperty("_droneEnergyStart").intValue = rules.DroneEnergyStart;
            profile.FindProperty("_droneEnergyPerSecond").floatValue = rules.DroneEnergyPerSecond * factor;
            profile.FindProperty("_droneEnergyPerWave").intValue = UnityEngine.Mathf.RoundToInt(rules.DroneEnergyPerWave * factor);
            profile.FindProperty("_droneEnergyCap").intValue = rules.DroneEnergyCap;
        }

        public static string ApplyRound88t()
        {
            var report = new StringBuilder();
            foreach (BalanceSheet.Difficulty sheet in BalanceSheet.Difficulties)
            {
                var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/{sheet.Id}.asset");
                if (profile == null)
                {
                    continue;
                }

                var so = new SerializedObject(profile);
                StampDroneEnergy(so, sheet.Id);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(profile);
                report.Append(System.FormattableString.Invariant($"{sheet.Id}: drone energy start {profile.DroneEnergyStart}, {profile.DroneEnergyPerSecond:0.###} a second, {profile.DroneEnergyPerWave} a wave, cap {profile.DroneEnergyCap}\n"));
            }

            foreach (string guid in AssetDatabase.FindAssets("t:DroneDefinition", new[] { $"{DataRoot}/Drones" }))
            {
                var drone = AssetDatabase.LoadAssetAtPath<DroneDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(drone);
                so.FindProperty("_energyCost").intValue = DroneEnergyPriceOf(drone.Kind);
                if (drone.Kind == DroneKind.Harvest)
                {
                    so.FindProperty("_harvestValue").intValue = BalanceRules.Default.HarvestLoad;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(drone);
                report.Append($"{drone.name}: {drone.EnergyCost} energy, {drone.HarvestValue} coins a load\n");
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
