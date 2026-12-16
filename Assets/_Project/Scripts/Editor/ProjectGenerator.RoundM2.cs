using System.Text;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hero;
using Game.PathObjects;
using Game.Towers;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// S5 round M2 in data, for a project the full generator is never run on: the content levels 11 to 20 reward and
    /// field, built ahead of those levels. The Acid Sprayer (S5 3.4), the Lichenhide (3.3), Field Repair as Gate
    /// Repair's upgrade (3.7) and the R.A.T. behind the ground drone (3.6). Each has one method the full generator's
    /// own step calls too, so both write the same. Safe to run again. No level of 1 to 10 lists any of them.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string AcidSprayerId = "AcidSprayer";
        public const string LichenhideId = "Lichenhide";
        public const string FieldRepairAbilityId = "Ability_FieldRepair";
        public const string FieldRepairPerkId = "Perk_FieldRepair";
        public const string RatId = "GroundDrone";

        // The sprayer's first numbers (spec 3.4, D4): a token spray, the film is the gun. Four percent of the body a
        // second for six seconds, never more than 30 a second (a boss is not melted); the first step makes the reagent
        // stronger, the second makes it cling. The step prices are first values: a film does not stack, so a step is
        // always worth more than a second sprayer on the same creatures.
        public const int AcidSprayerPrice = 120;
        // S5 M4 (curator, after M3): the steps cost 50 and 70 (they were 70 and 90), the stronger reagent eats 12 % a
        // second, and the film's ceiling grows with the tower's level (30 / 75 / 150): late bodies are six times as
        // big, and a ceiling that stood still left the sprayer behind its own fight from level 2 on.
        public const int StrongerReagentPrice = 50;
        public const int ClingingFilmPrice = 70;
        public const float FilmShare = 0.055f;
        public const float StrongerFilmShare = 0.12f;
        public const float FilmCap = 30f;
        public const float StrongerFilmCap = 75f;
        public const float ClingingFilmCap = 150f;
        private const float SprayDamage = 4f;
        private const float SprayInterval = 0.5f;
        private const float SprayReach = 3.4f;
        private const float SpraySpeed = 9f;
        private const float SprayerHealth = 150f;

        // Pale sulphur yellow, the model's accent (ArtSource, Tower_Acid): the reagent is ours, acid green is the aliens'.
        private static readonly Color ReagentYellow = new Color(1f, 0.9f, 0.42f);

        private static TowerLevel[] AcidSprayerLevels()
        {
            TowerLevel build = Lvl(AcidSprayerPrice, SprayDamage, SprayReach, SprayInterval);
            build.ConditionShare = FilmShare;
            build.ConditionSeconds = 6f;
            build.ConditionCap = FilmCap;
            return Levels(build, Film("Stronger reagent", StrongerReagentPrice, StrongerFilmShare, 6f, StrongerFilmCap), Film("Clinging film", ClingingFilmPrice, StrongerFilmShare, 10f, ClingingFilmCap));
        }

        private static TowerDefinition CreateAcidSprayer()
        {
            TowerDefinition tower = CreateTower(AcidSprayerId, "Acid Sprayer", TargetLayers.Ground, SpraySpeed, 0f, ReagentYellow, AcidSprayerLevels(), SprayerHealth,
                roleLine: "Stops them healing. The film keeps eating: a share of the body every second, so it bites the big ones and is wasted on swarms. Bosses shrug off most of it. Half on armour; cannot aim up.",
                roles: new[] { TowerRole.Corrosion });
            SetShape(tower, "_shape", (int)TowerShape.AcidSprayer);
            SetShape(tower, "_projectileStyle", (int)ProjectileStyle.AcidSpray);
            var so = new SerializedObject(tower);
            so.FindProperty("_filmUpgradeShare").floatValue = BalanceSheet.Rules.FilmUpgradeShare;
            so.ApplyModifiedPropertiesWithoutUndo();
            return tower;
        }

        // The Lichenhide (spec 3.3): 300 body, no plate, slow; left alone for 1.2 s it regrows a twentieth of its body a
        // second, so what leaves a kill zone wounded arrives at the next one whole. It hits like the Bulwark's class.
        public const float LichenhideBody = 300f;
        public const float LichenhideRegrow = 0.05f;
        public const float LichenhideRegrowDelay = 1.2f;

        private static EnemyDefinition CreateLichenhide()
        {
            EnemyDefinition enemy = CreateEnemy(new Creature
            {
                Id = LichenhideId, BodyHalfWidth = 0.9f,
                Description = "Six-limbed grazer under a crown of glowing lichen. Leave it alone for a moment and its wounds close: kill it in one zone, or stop the healing.",
                Layer = TargetLayers.Ground, Health = LichenhideBody, Speed = 0.7f, BaseDamage = 4,
                Attack = AttackStyle.Slam, AttackDamage = 8f, BlockadeDamage = 20f, AttackRange = 1.6f, AttackInterval = 1.6f,
                Color = new Color(0.45f, 0.55f, 0.4f), Eyes = new Color(1f, 0.75f, 0.25f), Accent = new Color(1f, 0.82f, 0.3f), Blood = RedBlood,
                Scale = 0.9f, Shape = EnemyShape.Bulwark, Death = DeathStyle.Collapse,
            });
            var so = new SerializedObject(enemy);
            so.FindProperty("_regrowPerSecond").floatValue = LichenhideRegrow;
            so.FindProperty("_regrowDelay").floatValue = LichenhideRegrowDelay;
            so.ApplyModifiedPropertiesWithoutUndo();
            return enemy;
        }

        // Field Repair (spec 3.7, D9): at once and on demand, the guarded gate 40 % and every standing gun and base
        // turret within 3.5 of Spencer 30 % of its own health. It takes Gate Repair's slot once the perk is owned.
        private static HeroAbilityDefinition CreateFieldRepair(HeroAbilityDefinition gateRepair)
        {
            HeroAbilityDefinition ability = CreateAbility(FieldRepairAbilityId, "Field Repair", HeroAbilityKind.FieldRepair, 25f, 40, 0f, 3.5f, 0.4f, new Color(0.75f, 0.95f, 1f),
                "Spencer welds the gate he guards (40% of its health) and every standing turret around him (30%), at once.");
            var so = new SerializedObject(ability);
            so.FindProperty("_structureFraction").floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>($"{PerkFolder}/{FieldRepairPerkId}.asset");
            var gate = new SerializedObject(gateRepair);
            gate.FindProperty("_upgradedBy").objectReferenceValue = perk;
            gate.FindProperty("_upgradedTo").objectReferenceValue = perk != null ? ability : null;
            gate.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gateRepair);
            return ability;
        }

        // The R.A.T. (spec 3.6, D10; the curator's accepted numbers of 2026-11-28): it drives with the creatures at 2.0,
        // keeps the pace of the foremost one within 2.5 for at most 20 s, shoots it (8 every 0.3 s within 3), rams for
        // 10 a second and parks at the base ring as a turret for 20 s. Dropped by its carrier in 2.5 s.
        private static PathObjectDefinition CreateRat()
        {
            PathObjectDefinition rat = CreatePathObject(RatId, "R.A.T.", PathObjectKind.Roller, PathObjectPlacement.Road, TargetLayers.Ground, 110, 1.1f, 0.5f, 10f, 1f, 2f, 0f, new Color(0.4f, 0.9f, 1f), PathObjectEffect.Patrol,
                "A tracked gun dropped on the road. It drives with the creatures towards the base, keeps pace with the one in front and shoots it, then parks at the base as a turret for a while.");
            var so = new SerializedObject(rat);
            so.FindProperty("_shotDamage").floatValue = 8f;
            so.FindProperty("_shotInterval").floatValue = 0.3f;
            so.FindProperty("_shotRange").floatValue = 3f;
            so.FindProperty("_shotDamageType").enumValueIndex = (int)DamageType.Bullet;
            so.FindProperty("_dropSeconds").floatValue = 2.5f;
            so.FindProperty("_paceRange").floatValue = 2.5f;
            so.FindProperty("_escortSeconds").floatValue = 20f;
            so.FindProperty("_parkSeconds").floatValue = 20f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rat);
            return rat;
        }

        /// <summary>The four pieces of content and their texts' keys (the lines are added to en.data.txt by hand first).</summary>
        public static string ApplyRoundM2Data()
        {
            var report = new StringBuilder();
            TowerDefinition sprayer = CreateAcidSprayer();
            EditorUtility.SetDirty(sprayer);
            report.Append(System.FormattableString.Invariant(
                $"{sprayer.name}: film {sprayer.GetLevel(0).ConditionShare:0.##}/s for {sprayer.GetLevel(0).ConditionSeconds:0.#} s cap {sprayer.GetLevel(0).ConditionCap:0}, problem '{sprayer.ConditionProblem()}'\n"));

            EnemyDefinition lichenhide = CreateLichenhide();
            report.Append(System.FormattableString.Invariant(
                $"{lichenhide.name}: body {lichenhide.MaxHealth:0}, speed {lichenhide.Speed:0.##}, regrows {lichenhide.RegrowPerSecond:0.##}/s after {lichenhide.RegrowDelay:0.#} s, reward {lichenhide.Reward}\n"));

            var gateRepair = AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>($"{AbilityFolder}/Ability_GateRepair.asset");
            HeroAbilityDefinition fieldRepair = CreateFieldRepair(gateRepair);
            report.Append($"{fieldRepair.name}: upgrades {gateRepair.name} by {(gateRepair.UpgradedBy != null ? gateRepair.UpgradedBy.name : "MISSING PERK")}\n");

            PathObjectDefinition rat = CreateRat();
            SetShape(rat, "_look", (int)PathObjectLook.GroundDrone);
            report.Append(System.FormattableString.Invariant($"{rat.name}: speed {rat.Speed:0.#}, ram {rat.Damage:0}, shot {rat.ShotDamage:0}/{rat.ShotInterval:0.#} s, escort {rat.EscortSeconds:0} s, park {rat.ParkSeconds:0} s, cost {rat.Cost}\n"));

            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int keyed))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
