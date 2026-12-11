using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Drones;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round FB1 in data (Remco's playtest of 2026-12-09, ruling 228), for a project the full generator is never run on:
    /// the share of a blow a gun takes per difficulty (Medium 1.3, <see cref="BalanceSheet.Difficulties"/>), the repair
    /// drone's pause after a blow (<see cref="BalanceSheet.RepairPauseSeconds"/>) and the look of a boss's blow on a gate
    /// (Vfx_GateBlow, named on the library). Writes only those and is safe to run again; the generator's own steps write
    /// the same. None of them is in the calibration's input hash.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public static string ApplyRoundFB1Data()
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
                so.FindProperty("_towerDamageFactor").floatValue = sheet.TowerFactor;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(profile);
                report.Append(System.FormattableString.Invariant($"{sheet.Id}: a gun takes x{sheet.TowerFactor:0.##} of a blow, a bite of {profile.StructureDamageMultiplier * profile.TowerDamageFactor:0.###}\n"));
            }

            var drone = AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/RepairDrone.asset");
            if (drone != null)
            {
                var so = new SerializedObject(drone);
                so.FindProperty("_repairPauseSeconds").floatValue = BalanceSheet.RepairPauseSeconds;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(drone);
                report.Append(System.FormattableString.Invariant($"{drone.name}: welds {drone.RepairPauseSeconds:0.##} s after the last blow\n"));
            }

            foreach (VfxSpec spec in VfxSpecs)
            {
                if (spec.Name == GateBlowVfx)
                {
                    WriteImpact(LoadOrCreate<ImpactVfxDefinition>(VfxPath(spec.Name)), spec, new Dictionary<string, VfxSheet>());
                }
            }

            var library = AssetDatabase.LoadAssetAtPath<VfxLibrary>(VfxLibraryPath);
            if (library != null && Vfx(GateBlowVfx) != null)
            {
                var lib = new SerializedObject(library);
                lib.FindProperty("_gateBlow").objectReferenceValue = Vfx(GateBlowVfx);
                lib.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(library);
                report.Append($"{library.name}: a gate blow looks like {library.GateBlow.name}\n");
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
