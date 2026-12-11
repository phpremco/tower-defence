using System.Collections.Generic;
using Game.Balance;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F9b: the Cinder Matriarch's bar is her own multipliers, written for a level whose creatures are not scaled,
    /// so a level that sends a continent boss keeps its enemy health scale at 1 (Matriarch's Caldera, batch C2-L5, too); and
    /// her counterplay names what draws her now (a Cryo a ground gun covers), not a lone Cryo as bait.
    /// </summary>
    public sealed class RoundC2F9bTests
    {
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string GravemawFinalePath = LevelFolder + "/Level_C1_20.asset";
        private const string ScaleProperty = "_enemyHealthMultiplier";
        private const float ScaledUp = 1.2f;
        private const string Matriarch = "CinderMatriarch";

        // Catches a finale whose creatures are scaled without a word from the validator: her bar would move with them unseen.
        [Test]
        public void ALevelThatSendsAContinentBoss_IsInvalid_OnceItsCreaturesAreScaled()
        {
            var finale = AssetDatabase.LoadAssetAtPath<LevelDefinition>(GravemawFinalePath);
            Assert.IsNotNull(finale, GravemawFinalePath);
            LevelDefinition copy = Object.Instantiate(finale);
            copy.hideFlags = HideFlags.DontSave;
            try
            {
                var errors = new List<string>();
                LevelValidator.Validate(copy, errors);
                Assert.IsFalse(errors.Exists(IsScaleError), "the unscaled finale is called scaled: " + string.Join("\n", errors));

                var level = new SerializedObject(copy);
                level.FindProperty(ScaleProperty).floatValue = ScaledUp;
                level.ApplyModifiedPropertiesWithoutUndo();
                LevelValidator.Validate(copy, errors);
                Assert.IsTrue(errors.Exists(IsScaleError), "a scaled finale passes the validator: " + string.Join("\n", errors));
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        // Catches a stored level (C2_20 once it exists) that sends a continent boss on scaled creatures.
        [Test]
        public void EveryStoredLevelThatSendsAContinentBoss_KeepsItsEnemyHealthScaleAtOne()
        {
            var failures = new List<string>();
            int finales = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { LevelFolder }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (level == null || !SendsAContinentBoss(level))
                {
                    continue;
                }

                finales++;
                if (!Mathf.Approximately(level.EnemyHealthScale, 1f))
                {
                    failures.Add($"{level.name}: enemy health scale {level.EnemyHealthScale}");
                }
            }

            Assert.Greater(finales, 0, "no stored level sends a continent boss: the search found nothing to guard");
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        // Catches a counterplay that still calls a lone Cryo bait: since ruling 179 she leaves the road only for a covered one.
        [Test]
        public void HerCounterplay_IsACoveredCryo_NotABait()
        {
            ContinentFinale? hers = null;
            foreach (ContinentFinale finale in FinalePlan.Finales)
            {
                if (finale.Boss == Matriarch)
                {
                    hers = finale;
                }
            }

            Assert.IsTrue(hers.HasValue, "her finale is not in the plan");
            bool covered = false;
            foreach ((string What, int Continent, bool Built) counter in hers.Value.Counters)
            {
                string what = counter.What;
                StringAssert.DoesNotContain("bait", what, "a lone Cryo no longer draws her");
                covered |= what.Contains("Cryo") && what.Contains("gun");
            }

            Assert.IsTrue(covered, "her counterplay does not name the covered Cryo that draws her");
        }

        private static bool IsScaleError(string error) => error.Contains("continent boss") && error.Contains("enemy health scale");

        private static bool SendsAContinentBoss(LevelDefinition level)
        {
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && group.Enemy.Boss != null)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }
}
