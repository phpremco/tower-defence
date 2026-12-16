using System.Text;
using Game.Combat;
using Game.Core;
using Game.Levels;
using Game.Towers;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C3-F5 in data: the Storm Flak, Northern Crown's fourth merged gun (Flak Turret and Tesla Coil), with its
    /// recipe, its place in the Codex and its model. The full generator's own steps call the same methods, so both write the
    /// same. Safe to run again: a second run changes nothing.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string StormFlakId = "StormFlak";

        // A shell that does not burst: it strikes one flyer in full and its charge runs on from flyer to flyer. Where the Flak's
        // burst takes a tight flock, the charge also crosses the gaps of a string of flyers; one big flyer is worth less to it
        // than to the two guns it is made of. First values, worked out on the reference fights (ruling 278: a quarter to a
        // third more than its parents' coins in its role). Splash and jumps never go together (TowerDefinition.EffectProblem).
        public const float StormJumpRadius = 1.6f;
        public const float StormJumpShare = 0.9f;
        private static readonly int[] StormJumps = { 4, 5, 6 };
        private const float StormDamage = 32f;
        private const float StormInterval = 0.5f;
        private const float StormReach = 5.5f;
        private const float StormHealth = 200f;
        private const float StormHarderDps = 102f;
        private const float StormFasterDps = 162f;

        // What the same steps of its two parents cost together (Flak 80 and 105, Tesla 75 and 105), as every merged gun's.
        private const int StormHarderPrice = 155;
        private const int StormFasterPrice = 210;

        private static TowerDefinition CreateStormFlak()
        {
            TowerLevel[] levels = Levels(Lvl(0, StormDamage, StormReach, StormInterval), Harder("Bigger capacitor", StormHarderDps, StormHarderPrice), Faster("Quicker feed", StormFasterDps, StormFasterPrice));
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i].Jumps = StormJumps[i];
            }

            TowerDefinition tower = CreateTower(StormFlakId, "Storm Flak", TargetLayers.Air, FlakShellSpeed, 0f, new Color(0.65f, 0.7f, 1f), levels, StormHealth, retargetRadius: MissileRetargetRadius,
                roleLine: "Flak and Tesla in one: the shell strikes a flyer and its charge runs on from one to the next. Made for flocks, tight or strung out; weak on one big flyer and on armour; cannot hit the ground.",
                roles: new[] { TowerRole.AntiAir });
            SetShape(tower, "_shape", (int)TowerShape.Flak);
            SetShape(tower, "_projectileStyle", (int)ProjectileStyle.Flak);
            SetEffect(tower, 1f, StormJumpRadius, StormJumpShare);
            return tower;
        }

        [MenuItem("Tools/Generate/C3-F5 Storm Flak")]
        public static void ApplyRoundC3F5Menu() => Debug.Log(ApplyRoundC3F5());

        /// <summary>The rules' named exception, the gun, its recipe, its Codex row, its texts' keys and its model.</summary>
        public static string ApplyRoundC3F5()
        {
            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            TowerDefinition gun = CreateStormFlak();
            EditorUtility.SetDirty(gun);
            DamageProfile profile = rules.ProfileOf(gun.DamageType, gun.name);
            report.Append(System.FormattableString.Invariant($"{gun.name}: L1 {gun.GetLevel(0).Damage:0.#} per {gun.GetLevel(0).FireInterval:0.##} s, {gun.EffectAt(0).Jumps} jumps, air {profile.Air:0.##}, armour {profile.Armour:0.##}, problems '{gun.EffectProblem()}{gun.StepProblem()}'\n"));
            AssetDatabase.SaveAssets();
            report.Append($"recipes in the Codex {ListNorthRecipes()}, models on {BlenderTowerBuilder.RebuildOnly(StormFlakId)} guns\n");
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int _))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
