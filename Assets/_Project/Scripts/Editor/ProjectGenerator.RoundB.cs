using System.Text;
using Game.Balance;
using Game.Core;
using Game.Enemies;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// S5 round B in data, for a project the full generator is never run on. The Roller King's rolling slam: the reach
    /// row of its attack style in the combat rules, its attack and its blows on a gun (the Bestiary's own entry and
    /// <see cref="WalkerStrikes"/>), and its kill money by the threat formula. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string RollerKingId = "RollerKing";

        public static string ApplyRollerKingSlam()
        {
            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            report.Append(System.FormattableString.Invariant($"Reach of {nameof(AttackStyle.Shockwave)}: {rules.StructureReach(nameof(AttackStyle.Shockwave)):0.##} cells (boss reach {rules.BossReach:0.##})\n"));

            var king = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{RollerKingId}.asset");
            if (king == null)
            {
                return report.Append("MISSING ").Append(RollerKingId).Append('\n').ToString();
            }

            // Kill money follows threat as the generator writes it; a reward that was not on that formula keeps its number.
            BalanceRules sheet = BalanceSheet.Rules;
            bool onFormula = Threat.Reward(Priced(king, king.AttackDamage), sheet) == king.Reward;
            int reward = onFormula ? Threat.Reward(Priced(king, RollerKingSlamDamage), sheet) : king.Reward;
            report.Append(System.FormattableString.Invariant(
                $"{RollerKingId}: attack {king.AttackStyle} {king.AttackDamage:0.#} -> {AttackStyle.Shockwave} {RollerKingSlamDamage:0.#}, reward {king.Reward} -> {reward}{(onFormula ? string.Empty : " (kept: it was not on the formula)")}\n"));

            var so = new SerializedObject(king);
            so.FindProperty("_attackStyle").enumValueIndex = (int)AttackStyle.Shockwave;
            so.FindProperty("_attackDamage").floatValue = RollerKingSlamDamage;
            so.FindProperty("_reward").intValue = reward;
            so.FindProperty("_rules").objectReferenceValue = rules;
            WriteStrikes(so, RollerKingId, false);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(king);
            }

            AssetDatabase.SaveAssets();
            report.Append(System.FormattableString.Invariant(
                $"{RollerKingId}: {king.GunStrikes} slam of {king.GunDamage:0.#} per stop, wind-up {king.StrikeWindUp:0.##} s of {king.GunStrikeInterval:0.##} s, rest {king.StrikeRest:0.#} s, reach {king.StructureReach:0.##} cells\n"));
            return report.ToString();
        }
    }
}
