using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// S5 round C4: Whistling Narrows and Prism Causeway as long levels (24 and 28 waves), and a level's own lever for
    /// the size of a crowd over a stretch of waves (<see cref="WaveScriptSpec.Crowd"/>), which thins Hard on Sparkfield
    /// and Prism Causeway.
    /// </summary>
    public sealed class RoundC4Tests
    {
        private const int Medium = 1;
        private const int Hard = 2;
        private const int Psycho = 3;
        private const float Tolerance = 0.0001f;

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        [Test]
        public void ACrowd_ThinsItsWavesOnItsDifficulties_AndLeavesTheOthersWhole()
        {
            var script = new WaveScriptSpec { Waves = 10, Budget = 10f, FinalBudget = 100f, Crowd = new[] { WaveScripts.Crowd(4, 6, Hard, Hard, 0.5f) } };
            Assert.AreEqual(script.BudgetOf(5) * 0.5f, script.BudgetOf(5, Hard), Tolerance);
            Assert.AreEqual(script.BudgetOf(4) * 0.5f, script.BudgetOf(4, Hard), Tolerance, "the first wave of the stretch");
            Assert.AreEqual(script.BudgetOf(6) * 0.5f, script.BudgetOf(6, Hard), Tolerance, "the last wave of the stretch");
            Assert.AreEqual(script.BudgetOf(3), script.BudgetOf(3, Hard), Tolerance, "the wave before it");
            Assert.AreEqual(script.BudgetOf(7), script.BudgetOf(7, Hard), Tolerance, "the wave after it");
            Assert.AreEqual(script.BudgetOf(5), script.BudgetOf(5, Medium), Tolerance, "an easier difficulty");
            Assert.AreEqual(script.BudgetOf(5), script.BudgetOf(5, Psycho), Tolerance, "a harder difficulty");
            Assert.AreEqual(script.BudgetOf(5), new WaveScriptSpec { Waves = 10, Budget = 10f, FinalBudget = 100f }.BudgetOf(5, Hard), Tolerance, "a level without one");
        }

        [Test]
        public void TheThinnedStretches_SendFewerHeadsOnHard_ThanTheirBudgetWould()
        {
            // As stored: the heads of the stretch on Hard over the heads of the same waves on Psycho, whose count
            // multiplier is no smaller and whose budget is whole, against the same ratio over the rest of the level.
            foreach ((string key, int from, int to) in new[] { ("C1_08", 13, 18), ("C1_09", 19, 22) })
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(1, spec.Waves.Crowd.Length, key);
                Assert.AreEqual(from, spec.Waves.Crowd[0].FromWave, key);
                Assert.AreEqual(to, spec.Waves.Crowd[0].ToWave, key);
                Assert.That(spec.Waves.Crowd[0].Share, Is.InRange(0.5f, 0.95f), key);
                float inside = Heads(key, "Hard", from, to) / Heads(key, "Medium", from, to);
                float before = Heads(key, "Hard", 1, from - 1) / Heads(key, "Medium", 1, from - 1);
                Assert.Less(inside, before * 0.9f, $"{key}: Hard's heads over Medium's in waves {from} to {to} ({inside:0.00}) against the waves before ({before:0.00})");
            }
        }

        [Test]
        public void WhistlingNarrowsAndPrismCauseway_AreLongLevels_WithTheirBossLast()
        {
            foreach ((string key, int waves) in new[] { ("C1_07", LevelSpecs.NarrowsWaves), ("C1_08", LevelSpecs.CausewayWaves) })
            {
                LevelDefinition level = Level(key);
                Assert.IsNotNull(level, key);
                foreach (DifficultyWaves set in level.DifficultyWaves)
                {
                    Assert.AreEqual(waves, set.Waves.Length, $"{key} {set.Difficulty.name}");
                    int bosses = 0;
                    for (int w = 0; w < set.Waves.Length; w++)
                    {
                        bosses += HasBoss(set.Waves[w]) ? 1 : 0;
                    }

                    Assert.IsTrue(HasBoss(set.Waves[waves - 1]), $"{key} {set.Difficulty.name}: the last wave carries the level's boss");
                    Assert.LessOrEqual(bosses, 2, $"{key} {set.Difficulty.name}: never more than two bosses (S5 D8)");
                }
            }

            Assert.AreEqual(24, LevelSpecs.NarrowsWaves);
            Assert.AreEqual(28, LevelSpecs.CausewayWaves);
            Assert.Less(LevelSpecs.NarrowsEarlyBossWave, LevelSpecs.NarrowsStampedeWave, "the stampede opens the second half, after the second boss");
            Assert.Less(LevelSpecs.CausewayEarlyBossWave, LevelSpecs.CausewayRiseWave, "the Tidebats rise in the second half, after the second boss");
        }

        private static bool HasBoss(WaveDefinition wave)
        {
            foreach (SpawnGroup group in wave.Groups)
            {
                if (group.Enemy != null && group.Enemy.IsBoss)
                {
                    return true;
                }
            }

            return false;
        }

        // The walkers and flyers of a run of waves as spawned on one difficulty (bosses apart).
        private static float Heads(string key, string difficulty, int from, int to)
        {
            float heads = 0f;
            foreach (DifficultyWaves set in Level(key).DifficultyWaves)
            {
                if (set.Difficulty.name != difficulty)
                {
                    continue;
                }

                for (int w = from; w <= to; w++)
                {
                    foreach (SpawnGroup group in set.Waves[w - 1].Groups)
                    {
                        heads += group.Enemy != null && !group.Enemy.IsBoss ? WaveScheduler.CountOf(group, set.Difficulty) : 0;
                    }
                }
            }

            return heads;
        }
    }
}
