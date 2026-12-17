using System.Collections.Generic;
using Game.Balance;
using Game.Bosses;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Round F9: the Frost Warden's finale on Warden's Lake as pure logic and data. Its freeze ring takes the nearest guns,
    /// a share of those in reach and never more than a cap; its pace rises as it weakens and the march and the rage come on
    /// top; its raid ends at its share of the bar; with the finale numbers zero it paces as it always did; the planner folds
    /// its march and its ring into one body; and C3_20 sends its raid on a quiet wave, clear of every boss.
    /// </summary>
    public sealed class RoundF9Tests
    {
        private const string BossFolder = "Assets/_Project/Data/Enemies/Bosses";
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C3_20.asset";
        private const string DifficultyFolder = "Assets/_Project/Data/Difficulty";
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard", "Psycho" };
        private const float ExposedBar = 0.4f;
        private const float Tolerance = 1e-5f;

        private static List<(int Id, float Distance)> Guns(params float[] distances)
        {
            var guns = new List<(int Id, float Distance)>();
            for (int i = 0; i < distances.Length; i++)
            {
                guns.Add((i, distances[i]));
            }

            return guns;
        }

        // ---------------------------------------------------------------- the freeze ring

        [Test]
        public void Ring_TakesNothing_WhenNoGunIsInReach()
        {
            Assert.IsEmpty(FreezeRing.Pick(Guns(5f, 6f, 9f), 4f, 0.25f, 6));
            Assert.IsEmpty(FreezeRing.Pick(Guns(), 4f, 0.25f, 6));
        }

        [Test]
        public void Ring_TakesOneGun_WhenAnyIsInReach()
        {
            CollectionAssert.AreEqual(new[] { 1 }, FreezeRing.Pick(Guns(8f, 3f, 2.5f + 6f), 4f, 0.25f, 6), "one gun in reach: that one");
            Assert.AreEqual(1, FreezeRing.Pick(Guns(1f, 2f, 3f), 4f, 0.25f, 6).Length, "a quarter of three rounds down to none, but one is the least");
        }

        [Test]
        public void Ring_NeverTakesMoreThanAQuarter_NorMoreThanTheCap()
        {
            for (int inReach = 1; inReach <= 40; inReach++)
            {
                var distances = new float[inReach];
                for (int i = 0; i < inReach; i++)
                {
                    distances[i] = 0.1f * i;
                }

                int taken = FreezeRing.Pick(Guns(distances), 4f, 0.25f, 6).Length;
                Assert.LessOrEqual(taken, 6, inReach + " in reach: the cap");
                Assert.LessOrEqual(taken, System.Math.Max(1, inReach / 4), inReach + " in reach: a quarter, rounded down, at least one");
                Assert.GreaterOrEqual(taken, 1);
            }

            Assert.AreEqual(6, FreezeRing.Pick(Guns(new float[40]), 4f, 0.25f, 6).Length, "40 guns in reach: the cap of six");
        }

        [Test]
        public void Ring_TakesTheNearestFirst_AndIsTheSameForTheSameGuns()
        {
            List<(int Id, float Distance)> guns = Guns(3.9f, 0.5f, 7f, 2f, 1f, 3f, 2.5f, 0.8f);
            int[] first = FreezeRing.Pick(guns, 4f, 0.25f, 6);
            CollectionAssert.AreEqual(new[] { 1 }, first, "seven in reach: a quarter is one, the nearest");
            CollectionAssert.AreEqual(first, FreezeRing.Pick(guns, 4f, 0.25f, 6), "the same guns give the same answer");
            CollectionAssert.AreEqual(new[] { 1, 7, 4, 3 }, FreezeRing.Pick(guns, 4f, 0.6f, 6), "a larger share: nearest first");
            CollectionAssert.AreEqual(new[] { 0, 1 }, FreezeRing.Pick(Guns(1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f), 4f, 0.25f, 6), "ties keep the order they came in");
        }

        [Test]
        public void Ring_IsOff_WithZeroNumbers()
        {
            Assert.AreEqual(0, FreezeRing.CountFor(10, 0f, 6));
            Assert.AreEqual(0, FreezeRing.CountFor(10, 0.25f, 0));
            Assert.IsFalse(new GateBreakerPower().HasRing, "a fresh power (every other appearance) has no ring");
        }

        // ---------------------------------------------------------------- the pace

        [Test]
        public void Pace_RisesFromOneAtAFullBar_ToItsLowPaceAtTheExposedPhase_AndStaysThere()
        {
            Assert.AreEqual(1f, WardenPace.ByHealth(1f, 1.35f, ExposedBar), Tolerance);
            Assert.AreEqual(1.35f, WardenPace.ByHealth(ExposedBar, 1.35f, ExposedBar), Tolerance);
            Assert.AreEqual(1.35f, WardenPace.ByHealth(0.1f, 1.35f, ExposedBar), Tolerance);
            Assert.AreEqual(1.175f, WardenPace.ByHealth(0.7f, 1.35f, ExposedBar), Tolerance, "half-way between full and exposed");
            float last = 0f;
            for (float bar = 1f; bar >= 0f; bar -= 0.01f)
            {
                float pace = WardenPace.ByHealth(bar, 1.35f, ExposedBar);
                Assert.GreaterOrEqual(pace, last - Tolerance, "never slower as it weakens");
                last = pace;
            }
        }

        [Test]
        public void Pace_WithTheMarchAndTheRage_HasItsTopWrittenDown()
        {
            Assert.AreEqual(1f, WardenPace.March(0.6f, 0.5f, 1.4f), Tolerance, "above half: no march");
            Assert.AreEqual(1.4f, WardenPace.March(0.5f, 0.5f, 1.4f), Tolerance);
            float top = WardenPace.Pace(0.2f, 1.35f, ExposedBar, 0.5f, 1.4f);
            Assert.AreEqual(1.89f, top, Tolerance, "x1.35 by health times x1.4 on the march");
            var rage = new GateRage(0.15f, 4);
            for (int i = 0; i < 6; i++)
            {
                rage.GateBroken();
            }

            float withRage = GateBreakerSignature.PaceOf(rage.Pace, true, 1.35f, true, 0.2f, 1.35f, ExposedBar, 0.5f, 1.4f);
            // The rage at its cap (+15% a gate, four gates) multiplies on top: a change in the rage numbers shows up here.
            Assert.AreEqual(3.024f, withRage, 1e-4f, "x1.89 times the rage cap x1.6");
        }

        [Test]
        public void Pace_WithTheFinaleNumbersZero_IsThePaceItAlwaysHad()
        {
            foreach (float bar in new[] { 1f, 0.7f, 0.45f, 0.4f, 0.2f })
            {
                foreach (bool exposed in new[] { false, true })
                {
                    float before = 1.3f * (exposed ? 1.35f : 1f);
                    Assert.AreEqual(before, GateBreakerSignature.PaceOf(1.3f, exposed, 1.35f, false, bar, 1.35f, ExposedBar, 0.5f, 1.4f), Tolerance, "outside its finale (a raid, any other level)");
                    Assert.AreEqual(before, GateBreakerSignature.PaceOf(1.3f, exposed, 1.35f, true, bar, 0f, ExposedBar, 0f, 0f), Tolerance, "a finale whose numbers are zero");
                }
            }
        }

        // ---------------------------------------------------------------- the raid

        [Test]
        public void Raid_Ends_OnceItHasLostItsShare_AndTheSignatureCanRaid()
        {
            Assert.IsTrue(typeof(IRaidingSignature).IsAssignableFrom(typeof(GateBreakerSignature)), "the Gate Breaker can raid, so its raid ends");
            var clock = new RaidClock(0.15f, 1f);
            Assert.IsFalse(clock.IsOver(0.9f));
            Assert.IsTrue(clock.IsOver(0.85f), "15% of the bar it came up with is gone");
            Assert.AreEqual(1f, clock.Progress(0.85f), Tolerance);
            var carried = new RaidClock(0.15f, 0.8f);
            Assert.IsFalse(carried.IsOver(0.7f));
            Assert.IsTrue(carried.IsOver(0.68f), "a share of the bar it came up with, not of its full bar");
        }

        // ---------------------------------------------------------------- the planner

        [Test]
        public void Planner_FoldsTheRingIntoMoreHealth_AndLeavesOtherBossesAlone()
        {
            var boss = new EnemyStats { Id = "Boss", Health = 10000f, Speed = 1f, FightSpeed = 1f, IsContinentBoss = true };
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = boss, Count = 1 });
            var waves = new List<WaveSpec> { wave };
            Assert.AreSame(waves, new BossMarchFacts().Fought(waves, 10000f), "no march and no ring: the waves as they were");
            float tax = 0.25f * 4f / 24f;
            IReadOnlyList<WaveSpec> taxed = new BossMarchFacts { FireTax = tax }.Fought(waves, 10000f);
            Assert.AreEqual(10000f / (1f - tax), taxed[0].Groups[0].Enemy.Health, 0.5f, "a ring tax of 4/24 on a quarter of the guns");
            Assert.AreEqual(10000f, boss.Health, 0f, "the original is not touched");
            IReadOnlyList<WaveSpec> marched = new BossMarchFacts { Below = 0.5f, Pace = 1.89f, FireTax = tax }.Fought(waves, 10000f);
            Assert.AreEqual(1f + 0.5f * 0.89f, marched[0].Groups[0].Enemy.Speed, 1e-4f, "half its bar marching at x1.89");
        }

        // ---------------------------------------------------------------- the data

        [Test]
        public void WardensData_HasItsFinaleNumbers_AndTheLedgerReadsThem()
        {
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/FrostWardenBoss.asset");
            Assert.IsNotNull(boss, "the Frost Warden's boss data");
            GateBreakerPower power = boss.GateBreaker;
            Assert.IsTrue(power.HasRing);
            Assert.AreEqual(ProjectGenerator.WardenRingShare, power.RingShare, Tolerance);
            Assert.AreEqual(ProjectGenerator.WardenRingCap, power.RingCap);
            Assert.AreEqual(ProjectGenerator.WardenPaceLow, power.PaceLow, Tolerance);
            Assert.AreEqual(ProjectGenerator.WardenMarchBelow, power.MarchBelow, Tolerance);
            Assert.IsTrue(power.KneelOnDeath);
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "Warden's Lake");
            BossMarchFacts march = BossRaidLedger.MarchOf(level, AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DifficultyFolder}/Medium.asset"));
            Assert.AreEqual(ProjectGenerator.WardenMarchBelow, march.Below, Tolerance);
            Assert.AreEqual(ProjectGenerator.WardenRingShare * ProjectGenerator.WardenRingFreezeSeconds / ProjectGenerator.WardenRingSeconds, march.FireTax, Tolerance);
        }

        // His armour lets only part of every hit through, so his raid asks the guns for the same work as the Matriarch's.
        [Test]
        public void WardensRaid_EndsAtTheMatriarchsShare_ThroughHisArmour()
        {
            var warden = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/FrostWardenBoss.asset");
            var matriarch = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/CinderMatriarchBoss.asset");
            Assert.IsNotNull(warden, "the Frost Warden's boss data");
            Assert.IsNotNull(matriarch, "the Cinder Matriarch's boss data");
            float through = 1f - warden.GateBreaker.ArmourSoak;
            foreach (string name in Difficulties)
            {
                Assert.AreEqual(matriarch.Raid.BarShareOn(name) * through, warden.Raid.BarShareOn(name), Tolerance, name);
            }
        }

        [Test]
        public void WardensLake_SendsItsRaidOnWaveThirty_ClearOfEveryBossWave()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "Warden's Lake");
            Assert.IsTrue(level.BossRaid.Exists);
            Assert.AreEqual(LevelSpecs.WardenRaidWave, level.BossRaid.Wave);
            foreach (string name in Difficulties)
            {
                WaveDefinition[] waves = level.GetWaves(AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DifficultyFolder}/{name}.asset"));
                Assert.AreEqual("FrostWarden", BossRaidSpot.FinaleBoss(waves).name, name + ": the raider is the finale's boss");
                for (int wave = level.BossRaid.Wave - 3; wave <= level.BossRaid.Wave + 3; wave++)
                {
                    foreach (SpawnGroup group in waves[wave - 1].Groups)
                    {
                        Assert.IsFalse(group.Enemy != null && group.Enemy.IsBoss, $"{name}: no boss on wave {wave}, within three of the raid");
                    }
                }
            }
        }
    }
}
