using System.Collections.Generic;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Ruling 252: the probes' health multiple on a finale level rides on the difficulty. The spawner gives every creature,
    /// the continent boss among them, the difficulty's health multiplier times the level's scale, so the new path must give
    /// the same product as the old one, keep the level valid, put the difficulty back, and leave other levels on the old path.
    /// </summary>
    public sealed class ContinentBossLiftTests
    {
        private const string LevelsFolder = "Assets/_Project/Data/Levels/";
        private const float Multiple = 1.25f;
        private const int Medium = 1;

        [TearDown]
        public void PutBack() => ContinentBossLift.Restore();

        [TestCase("Level_C1_20")]
        [TestCase("Level_C2_20")]
        public void AFinaleLevel_CarriesTheMultipleOnTheDifficulty_WithTheSameProduct(string name)
        {
            LevelDefinition level = Level(name);
            DifficultyProfile medium = Catalog().Difficulties[Medium];
            float before = medium.HealthMultiplier;
            float oldProduct = before * level.EnemyHealthScale * Multiple;

            LevelDefinition copy = HeadroomProbeTests.Scaled(level, Multiple);
            using (ContinentBossLift lift = ContinentBossLift.For(level, medium, Multiple))
            {
                Assert.IsNotNull(lift, name + " sends a continent boss");
                Assert.AreEqual(1f, copy.EnemyHealthScale, 1e-5f, name + ": the copy keeps its scale");
                Assert.AreEqual(oldProduct, medium.HealthMultiplier * copy.EnemyHealthScale, 1e-4f, name + ": the same health product as the old path");
                var errors = new List<string>();
                Assert.IsTrue(LevelValidator.Validate(copy, errors), name + ": " + string.Join("; ", errors));
            }

            Assert.AreEqual(before, medium.HealthMultiplier, 0f, name + ": the difficulty is put back");
            Assert.IsFalse(EditorUtility.IsDirty(medium), name + ": the lift never marks the difficulty dirty (ruling 252b)");
            UnityEngine.Object.DestroyImmediate(copy);
        }

        [Test]
        public void ALevelWithoutAContinentBoss_KeepsTheOldPath()
        {
            LevelDefinition level = Level("Level_C1_19");
            DifficultyProfile medium = Catalog().Difficulties[Medium];
            float before = medium.HealthMultiplier;
            Assert.IsNull(ContinentBossLift.For(level, medium, Multiple));
            LevelDefinition copy = HeadroomProbeTests.Scaled(level, Multiple);
            Assert.AreEqual(level.EnemyHealthScale * Multiple, copy.EnemyHealthScale, 1e-5f);
            Assert.AreEqual(before, medium.HealthMultiplier, 0f);
            UnityEngine.Object.DestroyImmediate(copy);
        }

        private static LevelDefinition Level(string name)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelsFolder + name + ".asset");
            Assert.IsNotNull(level, name);
            return level;
        }

        private static CampaignCatalog Catalog() => AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceProbeTests.CampaignPath);
    }
}
