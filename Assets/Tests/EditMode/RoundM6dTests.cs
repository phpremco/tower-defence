using System;
using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M6d (2026-11-29): the ledger's film on a stream that carries creatures of earlier waves. The film's
    /// damage was read on the wave's own mean body, which grows with the wave's health multiplier, and credited against
    /// a stream whose carried part does not: a wave the ledger's player answers with sprayers (a regrower and plate in
    /// one wave) read lighter as its creatures grew tougher, on eleven waves of levels 18 to 20
    /// (Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher). The film's share of the stream is now
    /// the planned wave's (<see cref="WaveLoad.FilmBody"/>), so its work grows in step with the stream and no faster.
    /// </summary>
    public sealed class RoundM6dTests
    {
        private const int Steps = 14;
        private const float Lowest = 0.1f;
        private const float Highest = 10f;
        private const float Rounding = 1e-4f;

        private static readonly BalanceRules Rules = BalanceRules.Default;

        /// <summary>Level, difficulty and wave (from one) of the eleven waves whose pressure fell before this round.</summary>
        private static readonly (string Key, int Difficulty, int Wave)[] Fell =
        {
            ("C1_18", 2, 31), ("C1_18", 3, 38), ("C1_18", 3, 39),
            ("C1_19", 3, 44), ("C1_19", 3, 48), ("C1_19", 3, 49),
            ("C1_20", 3, 52), ("C1_20", 3, 54), ("C1_20", 3, 56), ("C1_20", 3, 58), ("C1_20", 3, 59),
        };

        private static EnemyStats Walker(string id, float health, float speed, float armor = 0f, float regrow = 0f) =>
            new EnemyStats { Id = id, Health = health, Armor = armor, Speed = speed, Reward = 2, AttackInterval = 1f, BlockadeDamage = 4f, RegrowPerSecond = regrow, RegrowDelay = 2f };

        private static TowerStats Sprayer()
        {
            var level = new TowerLevelStats(50, 1f, 3.5f, 0.5f) { ConditionShare = 0.12f, ConditionSeconds = 6f, ConditionCap = 150f };
            return new TowerStats { Id = "Sprayer", ArmourFactor = 0.5f, Levels = new[] { level } };
        }

        private static LevelInput Level()
        {
            var road = new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 0), new Cell(30, 0) } };
            var level = new LevelInput
            {
                Key = "Test",
                StartingMoney = 200,
                Shape = LevelShape.Build(new[] { road }, new[] { new Cell(20, 0) }, new Cell[0], null),
                GateHealth = 500f,
            };
            level.Towers.Add(Sprayer());
            return level;
        }

        // Slow tanks first; then a regrower and a plated kind, sent so that they reach the gate among the tanks.
        private static List<WaveSpec> TanksThenARegrowerAndPlate()
        {
            var tanks = new WaveSpec();
            tanks.Groups.Add(new GroupSpec { Enemy = Walker("Tank", 400f, 0.3f), Count = 6, Interval = 1f });
            var mixed = new WaveSpec { StartDelay = 30f };
            mixed.Groups.Add(new GroupSpec { Enemy = Walker("Regrower", 300f, 0.6f, 0f, 0.05f), Count = 6, Interval = 1f });
            mixed.Groups.Add(new GroupSpec { Enemy = Walker("Plated", 155f, 0.6f, 405f), Count = 6, Interval = 1f });
            return new List<WaveSpec> { tanks, mixed };
        }

        private static DifficultyStats Medium => new DifficultyStats { Id = "Medium", Index = 1 };

        [Test]
        public void TheFilmsBody_IsTheWavesOwnMean_UntilEarlierWavesLeaveCreaturesOnTheRoad()
        {
            // Four creatures at three times their planned health: 1200 of body and 600 of plate between them.
            var load = new WaveLoad { StreamHealth = 1800f, GroundCount = 4, OverPlan = 3f };
            load.StreamArmour.Add(1200f, 600f);
            Assert.AreEqual(300f, load.FilmBody, 1e-3f, "no carried creatures: the wave's own mean body, whatever its multiplier");

            // 1200 carried: the stream is 3000 against 600 + 1200 as planned, so the planned body of 100 grows by 5/3 and not by 3.
            load.CarriedHealth = 1200f;
            load.StreamHealth += load.CarriedHealth;
            Assert.AreEqual(100f * 3000f / 1800f, load.FilmBody, 1e-3f, "the film grows with the stream as a whole");

            var planned = new WaveLoad { StreamHealth = 600f + 1200f, CarriedHealth = 1200f, GroundCount = 4 };
            planned.StreamArmour.Add(400f, 200f);
            Assert.AreEqual(100f, planned.FilmBody, 1e-3f, "on the wave as planned the film reads the wave's own mean body");

            Assert.AreEqual(0f, new WaveLoad { CarriedHealth = 100f, StreamHealth = 100f }.FilmBody, "no creature of its own: no film is planned");
        }

        [Test]
        public void TheFilmsShareOfTheStream_IsThePlannedWaves_WhateverTheMultiplier()
        {
            LevelInput level = Level();
            List<WaveSpec> waves = TanksThenARegrowerAndPlate();
            var loads = new List<WaveLoad>();
            Ledger.Evaluate(level, waves, Medium, Rules, loads);
            Assert.Greater(loads[1].CarriedHealth, 0f, "the tanks reach the gate among the second wave");
            float planned = loads[1].FilmBody / loads[1].StreamHealth;
            Assert.AreEqual(loads[1].StreamArmour.Health / loads[1].GroundCount, loads[1].FilmBody, 1e-3f, "at the planned health: the wave's own mean body");

            foreach (float multiplier in new[] { 0.1f, 3f, 10f })
            {
                waves[1].HealthMultiplier = multiplier;
                loads.Clear();
                Ledger.Evaluate(level, waves, Medium, Rules, loads);
                Assert.AreEqual(planned, loads[1].FilmBody / loads[1].StreamHealth, planned * 1e-4f, $"at x{multiplier}");
            }
        }

        [Test]
        public void AWaveOfARegrowerAndPlate_AnsweredWithSprayers_NeverReadsLighterAsItGrowsTougher()
        {
            LevelInput level = Level();
            List<WaveSpec> waves = TanksThenARegrowerAndPlate();
            WaveLine planned = Ledger.Evaluate(level, waves, Medium, Rules)[1];
            Assert.Greater(planned.Towers, 0, "the purse buys sprayers: " + planned.Purchase);
            float before = 0f;
            for (int step = 0; step <= Steps; step++)
            {
                waves[1].HealthMultiplier = Lowest * (float)Math.Pow(Highest / Lowest, step / (double)Steps);
                float pressure = Ledger.Evaluate(level, waves, Medium, Rules)[1].GroundPressure;
                Assert.GreaterOrEqual(pressure, before - Rounding, $"at x{waves[1].HealthMultiplier:0.000} the ground pressure fell");
                before = pressure;
            }
        }

        [Test]
        public void TheElevenWavesThatFell_OnLevels18To20_RiseWithTheirHealth()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            Assert.IsNotNull(loaded.Catalog, "Run Tools/Generate/Scenes and Starter Data first.");
            CampaignModel model = loaded.Model;
            foreach ((string key, int d, int number) in Fell)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");
                Assert.IsNotNull(level, key);
                List<WaveSpec> waves = BalanceStages.Waves(model, level, loaded.Catalog.Difficulties[d]);
                LevelInput input = model.InputFor(model.IndexOf(key), d);
                int w = number - 1;
                Assert.Less(w, waves.Count, key);
                float stored = waves[w].HealthMultiplier;
                foreach (BalanceRules lens in new[] { model.Rules.HumanTowersOnly(), model.Rules.HumanWithHero() })
                {
                    float before = 0f;
                    for (int step = 0; step <= Steps; step++)
                    {
                        waves[w].HealthMultiplier = stored * Lowest * (float)Math.Pow(Highest / Lowest, step / (double)Steps);
                        float pressure = Ledger.Evaluate(input, waves, model.Difficulties[d], lens)[w].GroundPressure;
                        Assert.GreaterOrEqual(pressure, before - Rounding, $"{key} difficulty {d} wave {number} at x{waves[w].HealthMultiplier:0.000}: the ground pressure fell");
                        before = pressure;
                    }
                }

                waves[w].HealthMultiplier = stored;
            }
        }
    }
}
