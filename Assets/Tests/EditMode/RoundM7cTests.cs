using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Drones;
using Game.Economy;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M7b-1c (2026-11-29): what a boss calls joins a road and skips no gate, a level's ore starts rich and then
    /// comes in smaller loads (one rule for the game and the models), and level 20's unused burrow spot is gone.
    /// </summary>
    public sealed class RoundM7cTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float Frame = 0.02f;
        private const int OutputTiers = 10;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        private static LevelDefinition Level(string key) => key == "arena"
            ? AssetDatabase.LoadAssetAtPath<BossArenaDefinition>($"{DataRoot}/Levels/BossArena.asset").Level
            : AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/{(key.StartsWith("Arena") ? "Arena/" : "Level_")}{key}.asset");

        private static DroneDefinition Harvester => AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/HarvestDrone.asset");

        private static BurrowLandings Landings(LevelDefinition level)
        {
            BurrowPower power = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset").Boss.Burrow;
            return new BurrowLandings(level, power.SpotBesideRoad, power.GateClearance);
        }

        private static IEnumerable<int> GroundPaths(LevelDefinition level) => Enumerable.Range(0, level.Paths.Length).Where(i => !level.Paths[i].Flying);

        private static List<float> GatesOn(LevelDefinition level, RoadLine line)
        {
            var gates = new List<float>();
            foreach (BlockadeSpot gate in level.Blockades)
            {
                float at = line.Project(level.Road.CentreOf(gate.Cell), out float off);
                if (off < 0.5f)
                {
                    gates.Add(at);
                }
            }

            return gates;
        }

        // ------------------------------------------------------------ what a boss calls

        // The fault: at 15 s the boss is under the ground near (4, 13), its route still runs from the rig to the road's end.
        [Test]
        public void OnLevel20_WhatIsCalledBeforeTheReturn_JoinsInFrontOfTheFirstGate()
        {
            LevelDefinition level = Level("C1_20");
            var called = new CalledRoads(level);
            Vector3 boss = level.Grid.CellToWorld(new Vector2Int(4, 13));
            Vector3[] stale = OffRoadRoute.Build(level, new StructureClearance(level).ColonyRigPosition, out float progress);
            stale[0] = boss;
            Assert.IsFalse(called.RunsAlongRoad(stale), "straight across the map is no road");

            Assert.IsTrue(Landings(level).TryReturn(0.08f, out BurrowLanding back));
            float[] limits = called.LimitsOf(boss, stale, progress, back.Stand);
            Vector3[] route = OffRoadRoute.Build(level, boss, out float joins, null, limits);
            Assert.LessOrEqual(joins, back.Progress + 1e-3f, "no further along than the boss will join");
            Assert.Less(joins, GatesOn(level, new RoadLine(level.Road.Route(0))).Min());
            Assert.IsTrue(level.Road.IsRoad(level.Grid.WorldToCell(route[1])), "a real road");
        }

        [TestCase("C1_20")]
        [TestCase("C1_06")]
        [TestCase("arena")]
        [TestCase("Arena_Lava")]
        [TestCase("Arena_Ice")]
        [TestCase("Arena_Bog")]
        [TestCase("Arena_Ruins")]
        public void FromAnywhere_ItJoinsNoFurtherThanTheBoss_AndInFrontOfEveryGateTheBossHasNotPassed(string key)
        {
            LevelDefinition level = Level(key);
            var called = new CalledRoads(level);
            foreach (int own in GroundPaths(level))
            {
                var line = new RoadLine(level.Road.Route(own));
                foreach (float leftAt in new[] { 0f, 0.3f, 0.6f, 0.9f })
                {
                    float progress = leftAt * line.Length;
                    Vector3[] stale = Rest(level.Road.Route(own), line, progress);
                    foreach (float returnAt in new[] { 0.05f, 0.5f, 0.95f })
                    {
                        Vector3 returnsTo = line.At(returnAt * line.Length, out _);
                        OffRoadRoute.Build(level, returnsTo, out float bossJoins);
                        OffRoadRoute.TryProgress(level.Road, OffRoadRoute.NearestRoadCell(level, returnsTo), out int bossPath, out _);
                        float bossLeft = new RoadLine(level.Road.Route(bossPath)).Length - bossJoins;
                        float[] limits = called.LimitsOf(returnsTo, stale, progress, returnsTo);
                        for (int x = 0; x < level.GridSize.x; x += 3)
                        {
                            for (int y = 0; y < level.GridSize.y; y += 3)
                            {
                                CheckJoin(level, new Vector2Int(x, y), limits, bossPath, bossJoins, bossLeft, progress, $"{key} road {own}, left at {progress:0}, back at {bossJoins:0}");
                            }
                        }
                    }
                }
            }
        }

        private static void CheckJoin(LevelDefinition level, Vector2Int from, float[] limits, int bossPath, float bossJoins, float bossLeft, float progress, string state)
        {
            Vector2Int cell = OffRoadRoute.NearestRoadCell(level, level.Grid.CellToWorld(from), null, limits);
            Assert.IsTrue(OffRoadRoute.TryProgress(level.Road, cell, out int path, out float joins), state);
            var line = new RoadLine(level.Road.Route(path));
            Assert.GreaterOrEqual(line.Length - joins, bossLeft - 1e-2f, $"{state}: {from} joins at {cell}, nearer the base than the boss");
            float passed = path == bossPath ? Mathf.Min(progress, bossJoins) : 0f;
            foreach (float gate in GatesOn(level, line))
            {
                Assert.IsTrue(gate <= passed || joins <= gate - Enemy.BlockadeStopDistance + 1e-2f, $"{state}: {from} joins road {path} at {joins:0.0}, past the gate at {gate:0.0}");
            }
        }

        // The rest of a road's route from a place on it.
        private static Vector3[] Rest(Vector3[] route, RoadLine line, float progress)
        {
            var rest = new List<Vector3> { line.At(progress, out _) };
            rest.AddRange(route.Where(point => line.Project(point, out _) > progress + 1e-3f));
            return rest.ToArray();
        }

        [TestCase("C1_20")]
        [TestCase("C1_06")]
        [TestCase("arena")]
        [TestCase("Arena_Bog")]
        public void WhatIsCalledOnTheRoad_KeepsTheBosssRoute(string key)
        {
            LevelDefinition level = Level(key);
            var called = new CalledRoads(level);
            foreach (int own in GroundPaths(level))
            {
                Vector3[] route = level.Road.Route(own);
                var line = new RoadLine(route);
                for (float at = 0f; at < line.Length - 0.5f; at += 0.5f)
                {
                    Vector3[] rest = Rest(route, line, at);
                    line.At(at, out Vector3 heading);
                    rest[0] += Vector3.Cross(Vector3.up, heading) * 0.3f;
                    Assert.IsTrue(called.RunsAlongRoad(rest), $"{key} road {own} at {at}");
                }
            }
        }

        [Test]
        public void ARouteBehindTheBoss_IsNotFollowed()
        {
            LevelDefinition level = Level("C1_20");
            Vector3[] route = level.Road.Route(0);
            var line = new RoadLine(route);
            Assert.IsFalse(new CalledRoads(level).RunsAlongRoad(new[] { line.At(24f, out _), line.At(20.5f, out _) }), "it dived at 16 and came up at 24");
        }

        [Test]
        public void WhereTheBossReturns_IsForgottenWhenItWalksAgain()
        {
            var body = new GameObject("Boss");
            _made.Add(body);
            var enemy = body.AddComponent<Enemy>();
            enemy.SetDirected(true);
            enemy.SetReturnsTo(Vector3.right);
            Assert.AreEqual(Vector3.right, enemy.ReturnsTo);
            enemy.Reroute(new[] { Vector3.zero, Vector3.forward }, 3f);
            Assert.IsNull(enemy.ReturnsTo);
            Assert.IsTrue(new CalledRoads(Level("C1_20")).FollowsItsRoute(enemy), "a boss that walks its route is followed, whatever its route");
        }

        // ------------------------------------------------------------ harvest

        [Test]
        public void TheRules_HoldTheDecidedNumbers_AndTheHarvestersLoad()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(420, rules.RichOre);
            Assert.AreEqual(3, rules.DeepLoad);
            Assert.AreEqual(rules.HarvestLoad, Harvester.HarvestValue);
            Assert.AreEqual(2, Harvester.MaxActive, "the cap stays");
        }

        [Test]
        public void TheRichOre_EndsAfterSeventyLoads_AndTheDeepOreNeverDoes()
        {
            BalanceRules rules = BalanceRules.Default;
            var seam = new OreSeam(rules);
            for (int load = 1; load <= 1000; load++)
            {
                Assert.AreEqual(load <= 70 ? 6 : 3, seam.Dig(rules.HarvestLoad, 1f), $"load {load}");
            }
        }

        [Test]
        public void TheLoadThatCrossesTheLine_IsStillFull()
        {
            var rules = new BalanceRules { RichOre = 10, DeepLoad = 3 };
            var seam = new OreSeam(rules);
            CollectionAssert.AreEqual(new[] { 6, 6, 3, 3 }, Enumerable.Range(0, 4).Select(_ => seam.Dig(6, 1f)));
            Assert.AreEqual(18, HarvestRule.BookCoins(4, 6, rules));
        }

        // RoundToInt(3 x output) gave tier 2 no more than tier 1, tier 7 no more than tier 6 and tier 10 no more than tier 9.
        [Test]
        public void EveryOutputTier_RaisesTheDeepLoads_ByItsWholeShare()
        {
            float bonus = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{DataRoot}/Upgrades/HarvestDrone_Output.asset").BonusPerLevel;
            BalanceRules rules = BalanceRules.Default;
            int before = 0;
            for (int tier = 0; tier <= OutputTiers; tier++)
            {
                float output = 1f + tier * bonus;
                var seam = new OreSeam(rules);
                int rich = 0;
                for (int load = 0; load < 70; load++)
                {
                    rich += seam.Dig(rules.HarvestLoad, output);
                }

                int deep = 0;
                for (int load = 0; load < 40; load++)
                {
                    deep += seam.Dig(rules.HarvestLoad, output);
                }

                Assert.AreEqual(420f * output, rich, 1f, $"tier {tier}: the rich ore");
                Assert.AreEqual(120f * output, deep, 1f, $"tier {tier}: forty deep loads");
                Assert.Greater(deep, before, $"tier {tier} pays more than the one below");
                before = deep;
            }
        }

        // The game's own drone and the models' function, over a whole level, with one harvester.
        [TestCase("C1_03")]
        [TestCase("C1_10")]
        [TestCase("C1_17")]
        [TestCase("C1_20")]
        public void ARealDrone_BringsWhatTheModelsSay(string key)
        {
            LevelDefinition level = Level(key);
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            WaveTiming.Starts(level, medium, out float seconds);
            Vector3 home = LevelVisualBuilder.BasePosition(level);
            Vector3 nearest = level.MineCells.Select(cell => level.Grid.CellToWorld(cell)).OrderBy(node => Vector3.Distance(node, home)).First();
            var wallet = new Wallet(0, false, medium.IncomeMultiplier);
            Drone drone = Fly(home, new[] { nearest }, new OreSeam(BalanceRules.Default), wallet);
            float trip = BalanceLedger.HarvestTripSeconds(level);
            for (float flown = Frame; flown <= seconds; flown += Frame)
            {
                drone.Step(Frame);
            }

            int model = HarvestRule.Coins(seconds, trip, medium.IncomeMultiplier, BalanceRules.Default);
            Debug.Log($"[Harvest] {key}: {seconds:0} s, trip {trip:0.00} s, a real drone {wallet.Money}, the models {model}");
            Assert.AreEqual(model, wallet.Money, 0.02f * model + BalanceRules.Default.HarvestLoad);
        }

        [Test]
        public void TwoDrones_ShareOneStretchOfRichOre()
        {
            var wallet = new Wallet(0, false);
            var seam = new OreSeam(BalanceRules.Default);
            Vector3[] nodes = { new Vector3(5f, 0f, 0f) };
            int loads = 0;
            Drone[] drones = { Fly(Vector3.zero, nodes, seam, wallet), Fly(Vector3.zero, nodes, seam, wallet) };
            foreach (Drone drone in drones)
            {
                drone.Delivered += _ => loads++;
            }

            for (int frame = 0; frame < 40000; frame++)
            {
                foreach (Drone drone in drones)
                {
                    drone.Step(Frame);
                }
            }

            Assert.Greater(loads, 100);
            // A load dug but not handed in yet may be one of the rich ones only at the start of the deep ore.
            Assert.AreEqual(HarvestRule.BookCoins(loads, BalanceRules.Default.HarvestLoad, BalanceRules.Default), wallet.Money, "one seam, however many dig it");
        }

        private Drone Fly(Vector3 home, Vector3[] nodes, OreSeam seam, Wallet wallet)
        {
            var structures = new StructureRegistry();
            var body = new GameObject("Drone");
            _made.Add(body);
            var drone = body.AddComponent<Drone>();
            drone.Initialize(Harvester, home, DroneModifiers.None, new DroneWorld(home, structures, new RepairDispatcher(structures), new TargetRegistry(), null, nodes, new System.Random(1), seam));
            drone.Delivered += value => drone.ReportPaid(wallet.Earn(value));
            return drone;
        }

        [Test]
        public void WhatIsShown_IsWhatThePurseGot()
        {
            var wallet = new Wallet(0, false, 0.5f);
            int shown = 0;
            Drone drone = Fly(Vector3.zero, new[] { new Vector3(5f, 0f, 0f) }, new OreSeam(BalanceRules.Default), wallet);
            drone.Paid += coins => shown += coins;
            for (int frame = 0; frame < 5000; frame++)
            {
                drone.Step(Frame);
            }

            Assert.Greater(shown, 0);
            Assert.AreEqual(wallet.Money, shown);
        }

        // The wave ledger is not here: its ore term also sets the Easy raid floor of the wave solve (BalanceRules.MineYield).
        [Test]
        public void ThePlanModel_CountsTheOreWithTheSameRule()
        {
            BalanceRules rules = BalanceRules.Default;
            var level = new LevelInput { StartingMoney = 100, HarvestTripSeconds = 7f, Income = 0.95f, StartEnergy = rules.HarvestDroneEnergy };
            level.Drones.Add(new DroneStats { Id = "H", Role = DroneRole.Harvest, EnergyCost = rules.HarvestDroneEnergy });
            var waves = Enumerable.Range(0, 60).Select(_ => new WaveSpec { StartDelay = 20f }).ToList();
            var plan = new PlanSpec { Steps = new[] { new PlanStep { Kind = PlanStep.Drone, Item = "H", Wave = 1 } } };
            PlanOutcome outcome = PlanEvaluator.Evaluate(level, waves, new DifficultyStats { DroneEnergyCap = 300 }, rules, plan, 0f);
            Assert.AreEqual(waves.Count, outcome.Lines.Count);
            for (int wave = 0; wave < waves.Count; wave++)
            {
                Assert.AreEqual(100 + HarvestRule.Coins(wave * 20f, 7f, 0.95f, rules), outcome.Lines[wave].Money, $"wave {wave + 1}");
            }
        }

        // ------------------------------------------------------------ level 20's spots

        [Test]
        public void Level20_KeepsItsThreeUsedSpots_AndTheirRocks()
        {
            LevelDefinition level = Level("C1_20");
            // CHANGED (S5 P2, rulings 178 and 179 q1): the agreed spots, rocks and landings of level 20.
            CollectionAssert.AreEqual(new[] { new Vector2Int(6, 15), new Vector2Int(10, 22), new Vector2Int(18, 20) }, level.BurrowSpots);
            CollectionAssert.AreEqual(new[] { new Vector2(4f, 14.5f), new Vector2(8.3f, 24.3f), new Vector2(17.5f, 24f) }, level.BurrowRocks);
            CollectionAssert.AreEqual(new[] { 14f, 24f, 33f }, Landings(level).All.Select(l => Mathf.Round(l.Progress * 100f) / 100f));
            foreach (Vector2Int cell in new[] { new Vector2Int(1, 9), new Vector2Int(1, 11), new Vector2Int(2, 9), new Vector2Int(2, 10), new Vector2Int(2, 11), new Vector2Int(3, 10) })
            {
                Assert.IsFalse(level.BlockedCells.Contains(cell) || level.ClearedCells.Contains(cell), $"{cell}: open again");
            }
        }

        [Test]
        public void ASpotBeforeTheReturnsShare_IsNoPlaceToReturnTo()
        {
            LevelDefinition level = Object.Instantiate(Level("C1_20"));
            _made.Add(level);
            var so = new SerializedObject(level);
            so.FindProperty("_burrowSpots").GetArrayElementAtIndex(1).vector2IntValue = new Vector2Int(3, 8);
            so.ApplyModifiedPropertiesWithoutUndo();
            BurrowLandings landings = Landings(level);
            Assert.AreEqual(3f, landings.All[0].Progress, 1e-3f);
            Assert.IsTrue(landings.TryReturn(0.08f, out BurrowLanding back));
            Assert.AreEqual(14f, back.Progress, 1e-3f);
        }
    }
}
