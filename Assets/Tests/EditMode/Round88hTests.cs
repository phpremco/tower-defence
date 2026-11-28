using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88h, Remco 2026-11-23: a level's deviation from the level ladder is compensated with its own start money.
    /// The estimate for a new level (<see cref="StartMoneyEstimate"/>, <see cref="StartMoneyEstimator"/>), the solver's
    /// file as the one record of the sums (Tools/PlayTest/r88e_start_money_arg.txt), Remco's pins, and the ladder's
    /// numbers in the frozen thresholds file.
    /// </summary>
    public sealed class Round88hTests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string SumsPath = "Tools/PlayTest/r88e_start_money_arg.txt";
        private const string PinsPath = "Tools/PlayTest/start_money_pins.txt";
        private const string ThresholdsPath = "Tools/PlayTest/closed_loop_thresholds.txt";
        private const int NoEntry = -1;
        private const int MainCells = 100;

        private static readonly StartMoneyWeights Costly = new StartMoneyWeights(0.3f, 0.2f, 0.5f);

        // A main road of a hundred cells; the side road walks twenty of its own and joins for the last twenty.
        private static LevelShape Fork(Cell gate)
        {
            var roads = new List<RoadInput>
            {
                new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 0), new Cell(MainCells, 0) } },
                new RoadInput { PathIndex = 3, Waypoints = new[] { new Cell(80, 20), new Cell(80, 0), new Cell(MainCells, 0) } },
            };
            return LevelShape.Build(roads, new[] { gate }, new Cell[0], null);
        }

        private static LevelShape OneRoad() =>
            LevelShape.Build(new List<RoadInput> { new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 0), new Cell(MainCells, 0) } } }, new[] { new Cell(13, 0) }, new Cell[0], null);

        [Test]
        public void ALevelOfOneRoadWithoutRaids_IsEstimatedOnTheSharedRulesSum()
        {
            StartMoneyFeatures features = StartMoneyEstimate.Read(OneRoad(), 0, 12);
            Assert.AreEqual(0f, features.ShortRoad, 1e-4f);
            Assert.AreEqual(0f, features.RaidShare, 1e-4f);
            Assert.AreEqual(1f, StartMoneyEstimate.Factor(features, Costly), 1e-4f);
            Assert.AreEqual(240, StartMoneyEstimate.Money(240, features, Costly));
        }

        [Test]
        public void TheShortRoadsGate_IsReadAlongThatRoadsOwnWalk()
        {
            // The gate stands on the shared tail at main cell 90: the side road's creatures meet it after 30 of their 40 cells.
            StartMoneyFeatures features = StartMoneyEstimate.Read(Fork(new Cell(90, 0)), 4, 16);
            Assert.AreEqual(0.6f, features.ShortRoad, 1e-3f);
            Assert.AreEqual(0.75f, features.GateRun, 1e-3f);
            Assert.AreEqual(0.25f, features.RaidShare, 1e-4f);
        }

        [Test]
        public void AShortRoad_ALaterGateOnIt_AndMoreRaids_EachAddCoins_UnderWeightsThatAddCoins()
        {
            StartMoneyFeatures plain = StartMoneyEstimate.Read(OneRoad(), 0, 16);
            StartMoneyFeatures fork = StartMoneyEstimate.Read(Fork(new Cell(82, 0)), 0, 16);
            StartMoneyFeatures lateGate = StartMoneyEstimate.Read(Fork(new Cell(98, 0)), 0, 16);
            StartMoneyFeatures raided = StartMoneyEstimate.Read(Fork(new Cell(98, 0)), 6, 16);
            Assert.Greater(StartMoneyEstimate.Factor(fork, Costly), StartMoneyEstimate.Factor(plain, Costly));
            Assert.Greater(StartMoneyEstimate.Factor(lateGate, Costly), StartMoneyEstimate.Factor(fork, Costly));
            Assert.Greater(StartMoneyEstimate.Factor(raided, Costly), StartMoneyEstimate.Factor(lateGate, Costly));
        }

        [Test]
        public void TheEstimate_StaysInsideItsRange_AndIsWrittenInWholeSteps()
        {
            StartMoneyFeatures raided = StartMoneyEstimate.Read(Fork(new Cell(98, 0)), 16, 16);
            var wild = new StartMoneyWeights(5f, 5f, 5f);
            Assert.AreEqual(StartMoneyEstimate.MostFactor, StartMoneyEstimate.Factor(raided, wild), 1e-4f);
            Assert.AreEqual(StartMoneyEstimate.LeastFactor, StartMoneyEstimate.Factor(raided, new StartMoneyWeights(-5f, -5f, -5f)), 1e-4f);
            Assert.AreEqual(0, StartMoneyEstimate.Money(383, raided, Costly) % StartMoneyEstimate.Step);
        }

        [Test]
        public void ALevelThatSetsItsOwnSum_KeepsIt_WhenTheEstimateIsWritten()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                // A copy in memory: the asset itself is not touched.
                LevelDefinition copy = Object.Instantiate(node.Level);
                try
                {
                    var before = new int[catalog.Difficulties.Count];
                    var own = new bool[catalog.Difficulties.Count];
                    for (int d = 0; d < before.Length; d++)
                    {
                        own[d] = copy.TryGetStartMoney(catalog.Difficulties[d], out _);
                        before[d] = StartMoneyRule.For(copy, catalog.Difficulties[d]);
                    }

                    StartMoneyEstimator.WriteMissing(copy, catalog.Difficulties, Costly);
                    for (int d = 0; d < before.Length; d++)
                    {
                        DifficultyProfile difficulty = catalog.Difficulties[d];
                        int expected = own[d] ? before[d] : StartMoneyEstimator.Estimate(copy, difficulty, Costly);
                        Assert.AreEqual(expected, StartMoneyRule.For(copy, difficulty), $"{node.Level.name} {difficulty.name}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(copy);
                }
            }
        }

        [Test]
        public void EveryCampaignLevel_StartsOnTheSumsOfTheSolversFile_AndOnTheSharedRuleElsewhere()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            Dictionary<string, int> sums = Sums(SumsPath);
            Assert.Greater(sums.Count, 0, $"{SumsPath} holds no sum");
            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    string cell = $"{node.Level.name.Replace("Level_", string.Empty)} {difficulty.name}";
                    bool own = node.Level.TryGetStartMoney(difficulty, out int money);
                    bool listed = sums.TryGetValue(cell, out int sum) && sum != NoEntry;
                    Assert.AreEqual(listed, own, $"{cell}: the asset and {SumsPath} disagree on whether the level sets its own sum (Round88eStartMoney.Set)");
                    if (listed)
                    {
                        Assert.AreEqual(sum, money, $"{cell}: the asset does not hold the file's sum (Round88eStartMoney.Set)");
                    }
                }
            }
        }

        [Test]
        public void RemcosPins_AreTheSumsTheLevelsStartOn()
        {
            Dictionary<string, int> pins = Sums(PinsPath);
            Dictionary<string, int> sums = Sums(SumsPath);
            Assert.IsTrue(pins.TryGetValue("C1_03 Hard", out int shardRidgeHard) && shardRidgeHard == 350, "Shard Ridge on Hard is pinned at Remco's 350 (2026-11-25, forward-defence map)");
            foreach (KeyValuePair<string, int> pin in pins)
            {
                Assert.IsTrue(sums.TryGetValue(pin.Key, out int sum) && sum == pin.Value, $"{pin.Key}: pinned at {pin.Value}, the solver's file does not hold it");
            }
        }

        [Test]
        public void TheLaddersNumbers_AreWrittenInTheFrozenThresholds()
        {
            var names = new HashSet<string>();
            foreach (string line in File.ReadAllLines(ThresholdsPath))
            {
                string[] parts = line.Split(' ');
                if (parts.Length == 2 && !line.StartsWith("#"))
                {
                    names.Add(parts[0]);
                }
            }

            foreach (string name in new[] { "ladder_tilt_steps", "ladder_slack_steps", "ladder_step_most", "ladder_unlock_steps", "start_money_deadband_steps", "start_money_least", "start_money_most" })
            {
                Assert.IsTrue(names.Contains(name), $"{ThresholdsPath} has no line {name}");
            }
        }

        // "LevelKey Difficulty Money" lines; anything after a # is a comment.
        private static Dictionary<string, int> Sums(string path)
        {
            var sums = new Dictionary<string, int>();
            Assert.IsTrue(File.Exists(path), $"{path} is missing");
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Contains("#") ? raw.Substring(0, raw.IndexOf('#')) : raw;
                string[] words = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 3 && int.TryParse(words[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int money))
                {
                    sums[$"{words[0]} {words[1]}"] = money;
                }
            }

            return sums;
        }
    }
}
