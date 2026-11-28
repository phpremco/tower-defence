using System.Text;
using Game.Core;
using Game.Towers;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// S5 round M1 in data, for a project the full generator is never run on: the combat rules with the slug's armour
    /// bypass, the Acid row and the three duels (<see cref="CreateCombatRules"/>), and the Railgun's slug at the damage
    /// the duels were accepted at (<see cref="RailgunLevels"/>). Only the hit and the rhythm of each level are written:
    /// prices, health and names stay as the asset has them. Safe to run again; the generator's own steps write the same.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string RailgunId = "Railgun";

        public static string ApplyRoundM1()
        {
            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            report.Append(System.FormattableString.Invariant(
                $"Combat rules: {rules.Duels.Length} duel(s), Piercing bypasses armour {rules.ProfileOf(DamageType.Piercing, RailgunId).BypassesArmour}\n"));

            var railgun = AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{DataRoot}/Towers/{RailgunId}.asset");
            if (railgun == null)
            {
                return report.Append("MISSING ").Append(RailgunId).Append('\n').ToString();
            }

            TowerLevel[] levels = RailgunLevels();
            var so = new SerializedObject(railgun);
            SerializedProperty stored = so.FindProperty("_levels");
            for (int i = 0; i < levels.Length && i < stored.arraySize; i++)
            {
                SerializedProperty level = stored.GetArrayElementAtIndex(i);
                level.FindPropertyRelative(nameof(TowerLevel.Damage)).floatValue = levels[i].Damage;
                level.FindPropertyRelative(nameof(TowerLevel.FireInterval)).floatValue = levels[i].FireInterval;
                report.Append(System.FormattableString.Invariant($"{RailgunId} level {i + 1}: slug {levels[i].Damage:0.##} every {levels[i].FireInterval:0.##} s\n"));
            }

            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(railgun);
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
