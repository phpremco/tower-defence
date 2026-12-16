using System.Collections.Generic;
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
    /// Round C3-F3 in data: the two merged guns of Northern Crown, the Shatter (Cryo and Railgun) and the Arc Laser (Laser
    /// and Tesla), with their recipes, their place in the Codex and their models. The full generator's own steps call the
    /// same methods, so both write the same. Safe to run again: a second run changes nothing.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string ShatterId = "Shatter";
        public const string ArcLaserId = "ArcLaser";

        /// <summary>What a slug is worth on a body the cold already holds (Docs/STORY.md: "frozen enemies take double railgun damage").</summary>
        public const float ShatterChilledFactor = 2f;

        // The Shatter's own cold outlasts its reload, so its second slug on a body breaks it without help; a Cryo beside it
        // makes the first one break as well. Round C3-A2 (ruling 278, a merged gun must feel like a reward): smaller slugs
        // in quicker time, so less of a blow is lost on a body that is nearly dead, and a fifth more damage over time.
        private const float ShatterSlowFactor = 0.5f;
        private const float ShatterSlowSeconds = 2.6f;
        private const float ShatterInterval = 1.5f;
        private const float ShatterDamage = 38f;
        private const float ShatterReach = 6f;
        private const float ShatterHealth = 200f;

        // The Arc Laser's chain: every jump spans a stream of small creatures (1.5 apart) and keeps most of the pulse.
        // It never jumps back to a body this pulse has struck: on one creature it is a plain beam. Round C3-A2 (ruling 278):
        // fewer and heavier pulses that lose less per jump, so packs of bigger bodies gain more than the swarm of Skitters it
        // already held, and a jump too short for heavy creatures two cells apart: those stay the Acid Sprayer's.
        public const float ArcJumpRadius = 1.8f;
        public const float ArcJumpShare = 0.8f;
        private static readonly int[] ArcJumps = { 3, 4, 5 };
        private const float ArcPulsesPerSecond = 6f;
        private const float ArcDamage = 15f;
        private const float ArcReach = 4.3f;
        private const float ArcHealth = 190f;

        // A merged gun is built by its recipe (level 1 costs nothing here); its steps cost what the same steps of its two
        // parents cost together, so merging late and merging early end at the same price.
        private static TowerDefinition CreateShatter()
        {
            TowerDefinition tower = CreateTower(ShatterId, "Shatter", TargetLayers.Ground, 40f, 0f, new Color(0.72f, 0.95f, 1f),
                Levels(Lvl(0, ShatterDamage, ShatterReach, ShatterInterval), Harder("Denser slug", 42f, 205), Faster("Colder coils", 70f, 300)), ShatterHealth,
                slowFactor: ShatterSlowFactor, slowSeconds: ShatterSlowSeconds,
                roleLine: "Cryo and Railgun in one: a slug that chills, and lands twice as hard on anything already chilled. Made for bosses and chilled bodies; wasted on swarms; cannot aim up.",
                roles: new[] { TowerRole.AntiArmour, TowerRole.Control });
            SetShape(tower, "_shape", (int)TowerShape.Railgun);
            SetShape(tower, "_projectileStyle", (int)ProjectileStyle.Rail);
            SetEffect(tower, ShatterChilledFactor, 0f, 0f);
            return tower;
        }

        // No sweep time: a pulse that kills is paid in full (BeamBudget), because what it does not need there it spends on
        // the creatures it jumps to. The steps sit between two rules: more per coin than a second gun (UpgradeMargin), and on
        // regrowing creatures clear of the Acid Sprayer, which is made for them (RoleChecks).
        private static TowerDefinition CreateArcLaser()
        {
            TowerLevel[] levels = Levels(Lvl(0, ArcDamage, ArcReach, 1f / ArcPulsesPerSecond), Faster("Faster pulses", 135.9f, 130), Harder("Hotter arc", 214.8f, 205));
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i].Jumps = ArcJumps[i];
            }

            TowerDefinition tower = CreateTower(ArcLaserId, "Arc Laser", TargetLayers.Ground, BeamSpeed, 0f, new Color(0.5f, 0.75f, 1f), levels, ArcHealth,
                roleLine: "Laser and Tesla in one: the beam jumps on from the creature it burns to the ones beside it. Made for long streams and big swarms; weak on armour and on one big target; cannot aim up.",
                roles: new[] { TowerRole.LightFire, TowerRole.Splash });
            SetShape(tower, "_shape", (int)TowerShape.Laser);
            SetShape(tower, "_projectileStyle", (int)ProjectileStyle.Laser);
            SetEffect(tower, 1f, ArcJumpRadius, ArcJumpShare);
            return tower;
        }

        private static void SetEffect(TowerDefinition tower, float chilledFactor, float jumpRadius, float jumpShare)
        {
            var so = new SerializedObject(tower);
            so.FindProperty("_chilledFactor").floatValue = chilledFactor;
            so.FindProperty("_jumpRadius").floatValue = jumpRadius;
            so.FindProperty("_jumpShare").floatValue = jumpShare;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CombineRecipe CreateRecipe(RecipeSpec spec) =>
            CreateRecipe(spec.Id, Tower(spec.First), Tower(spec.Second), Tower(spec.Result), spec.Cost);

        [MenuItem("Tools/Generate/C3-F3 Merged guns (Shatter, Arc Laser)")]
        public static void ApplyRoundC3F3Menu() => Debug.Log(ApplyRoundC3F3());

        /// <summary>The two merged guns, their recipes, the Codex rows, their texts' keys and their models.</summary>
        public static string ApplyRoundC3F3()
        {
            var report = new StringBuilder();
            foreach (TowerDefinition tower in new[] { CreateShatter(), CreateArcLaser() })
            {
                EditorUtility.SetDirty(tower);
                string problem = tower.EffectProblem();
                report.Append(System.FormattableString.Invariant($"{tower.name}: L1 {tower.GetLevel(0).Damage:0.#} per {tower.GetLevel(0).FireInterval:0.###} s, effect problem '{problem}'\n"));
            }

            AssetDatabase.SaveAssets();
            int recipes = ListNorthRecipes();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int _))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            report.Append(System.FormattableString.Invariant($"models on {BlenderTowerBuilder.RebuildOnly(ShatterId, ArcLaserId)} guns, {recipes} recipes in the Codex"));
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // The continent's recipes as assets and at the end of the Codex; returns how many the Codex lists.
        private static int ListNorthRecipes()
        {
            var codex = AssetDatabase.LoadAssetAtPath<CodexCatalog>($"{DataRoot}/Levels/CodexCatalog.asset");
            var so = new SerializedObject(codex);
            SerializedProperty listed = so.FindProperty("_recipes");
            var recipes = new List<Object>();
            for (int i = 0; i < listed.arraySize; i++)
            {
                recipes.Add(listed.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            foreach (RecipeSpec spec in LevelSpecs.NorthRecipes)
            {
                CombineRecipe recipe = CreateRecipe(spec);
                EditorUtility.SetDirty(recipe);
                if (!recipes.Contains(recipe))
                {
                    recipes.Add(recipe);
                }
            }

            SetReferences(listed, recipes.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return recipes.Count;
        }
    }
}
