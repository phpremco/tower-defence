using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M4c (2026-11-28, the curator's ruling): the boss ladder's own lever. A level may write the share of
    /// its formula bar its last boss walks in with (<see cref="WaveScriptSpec.LastBossShare"/>); levels 1 to 10 write
    /// none and are built as before. WaveFormulaTests holds the stored bars (the formula times the share, or the
    /// floor) and the ladder itself.
    /// </summary>
    public sealed class RoundM4cTests
    {
        private const int Difficulties = 4;
        private const int FirstLevelWithAShare = 11;

        [Test]
        public void ALevelsLastBossShare_IsReadPerDifficulty_AndIsOneWithoutAny()
        {
            var script = new WaveScriptSpec { LastBossShare = new[] { 1f, 1.2f, 1.5f } };
            Assert.AreEqual(1f, script.LastBossShareFor(0));
            Assert.AreEqual(1.2f, script.LastBossShareFor(1), 0.0001f);
            Assert.AreEqual(1.5f, script.LastBossShareFor(2), 0.0001f);
            Assert.AreEqual(1.5f, script.LastBossShareFor(3), 0.0001f, "a shorter list repeats its last entry");
            Assert.AreEqual(1f, new WaveScriptSpec().LastBossShareFor(2), "a level without one leaves the formula alone");
        }

        [Test]
        public void TheLastBossShares_OnlyRaiseABoss_AndTheLevelsBuiltBeforeThemWriteNone()
        {
            int written = 0;
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                // "C1_07": the level's number on its continent.
                int number = int.Parse(spec.Key.Substring(spec.Key.IndexOf('_') + 1));
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                Assert.IsNotNull(script, spec.Key);
                for (int d = 0; d < Difficulties; d++)
                {
                    float share = script.LastBossShareFor(d);
                    if (number < FirstLevelWithAShare)
                    {
                        Assert.AreEqual(1f, share, $"{spec.Key} difficulty {d}: built on the formula's bar");
                        continue;
                    }

                    // The lever answers a floor that outgrew the next level's bar: it lifts a boss, it never spares one.
                    Assert.GreaterOrEqual(share, 1f, $"{spec.Key} difficulty {d}");
                    written += share > 1f ? 1 : 0;
                }
            }

            Assert.Greater(written, 0, "no level writes a share");
        }
    }
}
