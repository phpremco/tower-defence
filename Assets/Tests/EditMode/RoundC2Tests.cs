using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// S5 round C2: a level's walkers per difficulty (<see cref="WaveScriptSpec.WalkerShare"/>), the lever that put
    /// Sparkfield and Thousand Steps back in the order of the difficulties, and that it moves no other level.
    /// </summary>
    public sealed class RoundC2Tests
    {
        private const string Narrows = "C1_07";
        private const string Causeway = "C1_08";
        private const string Sparkfield = "C1_09";
        private const string Steps = "C1_10";
        private const string FirstOfTheSecondHalf = "C1_11";
        private const int Medium = 1;
        private const int Hard = 2;
        private const int Psycho = 3;
        private const float Tolerance = 0.002f;

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        [Test]
        public void AWalkerShare_IsReadPerDifficulty_AndIsOneWithoutAny()
        {
            var script = new WaveScriptSpec { WalkerShare = new[] { 1f, 1f, 1.5f } };
            Assert.AreEqual(1f, script.WalkerShareFor(Medium));
            Assert.AreEqual(1.5f, script.WalkerShareFor(Hard), 0.0001f);
            Assert.AreEqual(1.5f, script.WalkerShareFor(Psycho), 0.0001f, "a shorter array repeats its last entry");
            Assert.IsTrue(script.HasWalkerShare);
            Assert.IsFalse(new WaveScriptSpec().HasWalkerShare, "a level without one keeps its one scalar");
        }

        [Test]
        public void OnlyTheLongLevels_WriteAWalkerShare_AndEveryOtherLevelKeepsOneScalar()
        {
            // S5 round C4 (2026-11-27): Whistling Narrows and Prism Causeway are long levels too and write their own.
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                // S5 M4b (2026-11-28): every level from Basalt Gate on is a long level and writes its own (specs v2).
                bool own = spec.Key == Narrows || spec.Key == Causeway || spec.Key == Sparkfield || spec.Key == Steps || string.CompareOrdinal(spec.Key, FirstOfTheSecondHalf) >= 0;
                Assert.AreEqual(own, spec.Waves.HasWalkerShare, spec.Key);
                LevelDefinition level = Level(spec.Key);
                if (level != null && !own)
                {
                    Assert.AreEqual(1, level.BalanceTargetScale.Length, $"{spec.Key} stores one scalar for every difficulty");
                }
            }
        }

        [Test]
        public void TheShares_LeaveEasyAndMediumAlone_AndNeverLightenADifficulty()
        {
            foreach (float[] shares in new[] { LevelSpecs.SparkfieldWalkers, LevelSpecs.StepsWalkers })
            {
                Assert.AreEqual(1f, shares[0]);
                // FLAGGED, 2026-11-27 (S5 round C4): Thousand Steps Medium carries a small nudge after Remco's play
                // (LevelSpecs.StepsMediumNudge); Sparkfield's Medium stays on one.
                Assert.AreEqual(shares == LevelSpecs.StepsWalkers ? LevelSpecs.StepsMediumNudge : 1f, shares[Medium]);
                Assert.GreaterOrEqual(shares[Hard], 1f);
                Assert.GreaterOrEqual(shares[Psycho], shares[Hard]);
            }
        }

        [Test]
        public void TheStoredScalars_AreTheLevelsScalarTimesItsShare()
        {
            var shares = new Dictionary<string, float[]> { { Sparkfield, LevelSpecs.SparkfieldWalkers }, { Steps, LevelSpecs.StepsWalkers } };
            Dictionary<string, float> scalars = WaveTuning.Read();
            foreach (KeyValuePair<string, float[]> entry in shares)
            {
                float[] stored = Level(entry.Key).BalanceTargetScale;
                Assert.AreEqual(entry.Value.Length, stored.Length, entry.Key);
                for (int d = 0; d < stored.Length; d++)
                {
                    Assert.AreEqual(scalars[entry.Key] * entry.Value[d], stored[d], Tolerance, $"{entry.Key} difficulty {d}");
                }
            }
        }

        [Test]
        public void OnBothLevels_HardsWalkers_CarryAboutMediumsHealthAWave()
        {
            // FLAGGED, 2026-11-27 (S5 round C4, the curator's ruling after Remco played Sparkfield Hard and fell in wave
            // 21 "almost every time"): Sparkfield's Hard walkers went back to a share of one and its waves 19 to 22 were
            // thinned, so Hard's mean there is a little under Medium's (0.96 when written). The floor for Sparkfield is
            // 0.9 of Medium's; Thousand Steps keeps the whole of it. Hard is carried by its gates and its second boss.
            var floors = new Dictionary<string, float> { { Sparkfield, 0.9f }, { Steps, 1f } };
            // What the lever is for: as spawned (the wave's multiplier, the difficulty's health and its count), the
            // waves of Hard are no lighter than those of Medium. Compared on the mean over the level, since a wave's
            // kind (a raid, a rush) may differ between the difficulties.
            foreach (string key in new[] { Sparkfield, Steps })
            {
                float medium = 0f;
                float hard = 0f;
                foreach (DifficultyWaves set in Level(key).DifficultyWaves)
                {
                    float sum = 0f;
                    foreach (WaveDefinition wave in set.Waves)
                    {
                        sum += wave.HealthMultiplier;
                    }

                    float spawned = sum / set.Waves.Length * set.Difficulty.HealthMultiplier * set.Difficulty.CountMultiplier;
                    medium = set.Difficulty.name == "Medium" ? spawned : medium;
                    hard = set.Difficulty.name == "Hard" ? spawned : hard;
                }

                Assert.GreaterOrEqual(hard, medium * floors[key], key);
            }
        }
    }
}
