using Game.Enemies;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// S5 round P2 (ruling 178) in data, for a project the full generator is never run on: the Gravemaw package. The
    /// numbers live in the generator's own sources (the boss spec, WalkerStrikes, the level 20 spec), so a full run writes
    /// the same; these two steps write only what this round changed. Both are safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>One blow of the Gravemaw on a gun beside its road, before the difficulty's structure damage.</summary>
        public const float GravemawGunBlow = 56f;
        public const int GravemawGunStrikes = 2;
        public const float GravemawGunStrikeInterval = 1.6f;
        public const float GravemawStrikeRest = 5f;
        public const float GravemawMinAhead = 4f;
        public const float GravemawWindowBreakShare = 0.042f;

        private const string GravemawId = "Gravemaw";
        private const string DrillheadKey = "C1_20";
        private const string MediumName = "Medium";
        private const int MediumIndex = 1;

        /// <summary>
        /// The Gravemaw's blows on guns (Gravemaw.asset), its burrow numbers (GravemawBoss.asset) and its Medium bar at
        /// Drillhead Prime (the last Medium wave of Waves_C1_20.asset). No wave solve runs: that file keeps every other value.
        /// </summary>
        public static string ApplyRoundP2Data()
        {
            BossSpec spec = GravemawSpec();
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{GravemawId}.asset");
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{GravemawId}Boss.asset");
            var waves = AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_{DrillheadKey}.asset");
            if (spec == null || enemy == null || boss == null || waves == null)
            {
                return "the Gravemaw's spec, enemy, boss data or level 20 waves are missing: nothing written";
            }

            var so = new SerializedObject(enemy);
            so.FindProperty("_attackDamage").floatValue = spec.Creature.AttackDamage;
            WriteStrikes(so, enemy.name, enemy.Flies);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);

            var bo = new SerializedObject(boss);
            WriteBurrowNumbers(bo, spec);
            bo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);

            string medium = WriteMediumFinale(waves, LevelSpecs.DrillFinaleBoss[MediumIndex]);
            AssetDatabase.SaveAssets();
            return $"{enemy.name}: attack damage {enemy.AttackDamage}, {enemy.GunStrikes} blows every {enemy.GunStrikeInterval} s, rest {enemy.StrikeRest} s; "
                + $"burrow: min ahead {boss.Burrow.MinAhead}, window break share {boss.Burrow.WindowBreakShare}; {medium}";
        }

        /// <summary>Level 20 laid out again from its spec (its burrow spots and rocks), the terrain baked: round 29's narrow path.</summary>
        public static string ApplyRoundP2Level() => RelayoutCampaignLevel(DrillheadKey);

        private static BossSpec GravemawSpec()
        {
            foreach (BossSpec spec in ContinentBosses())
            {
                if (spec.Id == GravemawId)
                {
                    return spec;
                }
            }

            return null;
        }

        // The continent boss's own multiplier on the last Medium wave, the only value of the file this round writes.
        private static string WriteMediumFinale(LevelWaves waves, float multiplier)
        {
            var so = new SerializedObject(waves);
            SerializedProperty sets = so.FindProperty("_difficultyWaves");
            for (int i = 0; i < sets.arraySize; i++)
            {
                SerializedProperty set = sets.GetArrayElementAtIndex(i);
                Object difficulty = set.FindPropertyRelative("Difficulty").objectReferenceValue;
                if (difficulty == null || difficulty.name != MediumName)
                {
                    continue;
                }

                SerializedProperty list = set.FindPropertyRelative("Waves");
                SerializedProperty last = list.GetArrayElementAtIndex(list.arraySize - 1);
                last.FindPropertyRelative("_continentBossHealth").floatValue = multiplier;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(waves);
                return $"Medium wave {list.arraySize} continent boss multiplier {multiplier}";
            }

            return "no Medium set in the level 20 waves: nothing written there";
        }
    }
}
