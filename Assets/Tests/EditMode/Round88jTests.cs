using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88j, Remco 2026-11-24 after playing the forward-defence map of round 88i ("once they are through the gates I can
    /// do nothing"; "that energy ball breaks all gates in no time"): defence in depth (a second line that is smaller than a
    /// front), a gate takes a share of a level boss's bite, a split map is held front by front in the model, and its waves
    /// come down every road.
    /// </summary>
    public sealed class Round88jTests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string ShardRidgePath = "Assets/_Project/Data/Levels/Level_C1_03.asset";
        private const string ShardRidgeKey = "C1_03";
        private const float GunReach = 4f;

        private static LayoutSpec Spec() => LevelSpecs.ByKey(ShardRidgeKey).Layout;

        private static LevelDefinition ShardRidge()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ShardRidgePath);
            Assert.IsNotNull(level, ShardRidgePath);
            return level;
        }

        // Two roads of twenty cells that meet at (20,5) and walk five cells on to the base, a gate on each at x = 10.
        private static LevelGeometry TwoRoads(bool split)
        {
            var roads = new List<RoadInput>
            {
                new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 10), new Cell(20, 10), new Cell(20, 5), new Cell(25, 5) } },
                new RoadInput { PathIndex = 1, Waypoints = new[] { new Cell(0, 0), new Cell(20, 0), new Cell(20, 5), new Cell(25, 5) } },
            };
            var gates = new List<Cell> { new Cell(10, 10), new Cell(10, 0) };
            var spots = new List<Cell>();
            for (int x = 4; x <= 12; x++)
            {
                spots.Add(new Cell(x, 12));
                spots.Add(new Cell(x, 2));
            }

            spots.Add(new Cell(22, 7));
            LevelGeometry geometry = LevelGeometry.Build(roads, new List<RoadInput>(), gates, gates[0], spots, 1f);
            if (split)
            {
                geometry.SetFronts(new List<(Cell Gate, int Gates, int[] Paths)> { (gates[0], 1, new[] { 0 }), (gates[1], 1, new[] { 1 }) });
            }

            return geometry;
        }

        [Test]
        public void TheSecondLine_IsOpenGround_SmallerThanAFront_AndClearOfTheBase()
        {
            RoadLayout layout = RoadGenerator.Build(Spec(), 0);
            Assert.IsNull(layout.Problem, layout.Problem);
            int secondLine = layout.SecondLine.Count + layout.EmergencySpots.Count;
            Assert.Greater(layout.SecondLine.Count, 0, "the spec writes a pocket");

            var level = ShardRidge();
            var build = new BuildGrid(level);
            foreach (Cell cell in layout.SecondLine)
            {
                Assert.IsTrue(build.CanBuild(new Vector2Int(cell.X, cell.Y)), $"a tower cannot stand on the second-line cell {cell}");
                Assert.GreaterOrEqual(LayoutGeometry.Chebyshev(cell, layout.Base), LayoutChecks.BaseRing, $"{cell} lies in the ring round the base");
            }

            // Each front's kill zone is larger than the whole second line, by the checks' own bounds.
            var main = new List<Cell>();
            var south = new List<Cell>();
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            foreach (Cell gate in layout.Gates)
            {
                (LayoutGeometry.IndexOf(walk, gate) >= 0 ? main : south).Add(gate);
            }

            int smallest = Mathf.Min(LayoutChecks.KillZoneGround(layout, main), LayoutChecks.KillZoneGround(layout, south));
            Assert.GreaterOrEqual(smallest, LayoutChecks.KillZoneLeast, "the smaller kill zone");
            Assert.That(secondLine, Is.InRange(LayoutChecks.SecondLineLeast * smallest, LayoutChecks.SecondLineMost * smallest), $"second line {secondLine} against a kill zone of {smallest}");
        }

        [Test]
        public void ASecondLineAsLargeAsAFront_OrInsideAKillZone_FailsTheChecks()
        {
            LayoutSpec wide = Spec();
            wide.Forward.SecondLine = new[] { new Cell(21, 6), new Cell(27, 9) };
            Assert.IsTrue(LayoutChecks.Check(RoadGenerator.Build(wide, 0), wide, BalanceSheet.Rules).Exists(e => e.Contains("second line holds")), "a pocket of 26 cells");

            LayoutSpec forward = Spec();
            forward.Forward.SecondLine = new[] { new Cell(19, 12), new Cell(21, 13) };
            Assert.IsTrue(LayoutChecks.Check(RoadGenerator.Build(forward, 0), forward, BalanceSheet.Rules).Exists(e => e.Contains("no second line")), "a pocket beside a gate");
        }

        [Test]
        public void AForwardMapWithTwoRoads_IsASplitMap_WithAFrontPerRoad()
        {
            LevelGeometry geometry = BalanceLedger.Geometry(ShardRidge());
            Assert.AreEqual(2, geometry.Fronts.Count, "fronts");
            Assert.AreEqual(3, geometry.Fronts[0].Gates, "gates on the long road");
            Assert.AreEqual(2, geometry.Fronts[1].Gates, "gates on the south track");
            foreach (LevelGeometry.Route route in geometry.GroundRoutes)
            {
                Assert.GreaterOrEqual(route.GateIndex, 0, $"road {route.PathIndex} stops at a gate of its own");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                // Round 88l: a map is split when its spec is forward defence with a second road (Fault Line and the
                // levels after it joined Shard Ridge); every other map is held at one defence gate.
                CampaignLevelSpec spec = SpecOf(node.Level.name);
                bool forwardRoads = spec != null && spec.Layout.Forward != null && spec.Layout.Forward.SecondRoad.Length > 0;
                // Batch C2-L3: a one-road map whose sinkholes are fronts of their own (C2-F6, Dune Sea) is split as well.
                forwardRoads |= spec != null && spec.Layout.Forward != null && spec.Layout.Sinkholes.Length > 0;
                Assert.AreEqual(forwardRoads, BalanceLedger.Geometry(node.Level).SplitFronts, $"{node.Level.name}: split fronts");
            }
        }

        [Test]
        public void OnASplitMap_TheRankingWeavesTheFronts_AndAOneGateMapRanksAsBefore()
        {
            LevelGeometry split = TwoRoads(true);
            List<Cell> ranked = split.Rank(GunReach, false, false);
            int north = 0;
            int south = 0;
            for (int i = 0; i < 6; i++)
            {
                north += FrontLedger.FrontOf(split, ranked[i], GunReach) == 0 ? 1 : 0;
                south += FrontLedger.FrontOf(split, ranked[i], GunReach) == 1 ? 1 : 0;
            }

            Assert.AreEqual(3, north, "of the first six spots, on the first front");
            Assert.AreEqual(3, south, "of the first six spots, on the second front");

            // Without fronts the map keeps its one defence gate: the second road never meets it, and no spot of that road guards a queue.
            LevelGeometry single = TwoRoads(false);
            Assert.IsFalse(single.SplitFronts);
            Assert.IsFalse(single.CoverAt(new Cell(9, 2), GunReach).Gate, "a spot at the second road's gate");
            Assert.IsTrue(split.CoverAt(new Cell(9, 2), GunReach).Gate, "the same spot on the split map");
        }

        [Test]
        public void AGunFiresOnTheFrontItCovers_AndTheSecondLineOnBoth()
        {
            LevelGeometry geometry = TwoRoads(true);
            float[] north = geometry.FrontWeights(new Cell(9, 12), GunReach);
            Assert.AreEqual(1f, north[0], 1e-4f);
            Assert.AreEqual(0f, north[1], 1e-4f);
            float[] behind = geometry.FrontWeights(new Cell(22, 7), GunReach);
            Assert.AreEqual(0.5f, behind[0], 0.15f, "a gun where the roads have met");
            Assert.AreEqual(1f, behind[0] + behind[1], 1e-4f);
        }

        [Test]
        public void TheWorstFront_IsThePressure()
        {
            LevelGeometry geometry = TwoRoads(true);
            var load = new WaveLoad { StreamHealth = 1000f };
            load.Groups.Add(new WaveGroup { Count = 10, Health = 60f, Path = 0 });
            load.Groups.Add(new WaveGroup { Count = 10, Health = 40f, Path = 1 });

            var streamLoad = new float[2];
            var bossLoad = new float[2];
            FrontLedger.Loads(geometry, load, streamLoad, bossLoad);
            Assert.AreEqual(600f, streamLoad[0], 0.01f);
            Assert.AreEqual(400f, streamLoad[1], 0.01f);

            // All the guns on one front: the other is open, however large the sum.
            Assert.IsTrue(float.IsInfinity(FrontLedger.GroundPressure(geometry, load, new[] { 5000f, 0f }, new float[2])));
            // Spread as the walkers are: each front holds.
            Assert.AreEqual(1f, FrontLedger.GroundPressure(geometry, load, new[] { 600f, 400f }, new float[2]), 1e-4f);
            Assert.AreEqual(2f, FrontLedger.GroundPressure(geometry, load, new[] { 800f, 200f }, new float[2]), 1e-4f);
        }

        [Test]
        public void EveryGroundWaveOfShardRidge_ComesDownBothRoads()
        {
            Assert.IsTrue(LevelSpecs.ByKey(ShardRidgeKey).Waves.SplitFronts, "the script of a split map");
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                Assert.AreEqual(spec.Layout.Forward != null && spec.Layout.HasSecondRoad, spec.Waves.SplitFronts, $"{spec.Key}: the script's split fronts follow the map");
            }

            LevelDefinition level = ShardRidge();
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            foreach (DifficultyProfile difficulty in catalog.Difficulties)
            {
                WaveDefinition[] waves = level.GetWaves(difficulty);
                for (int i = 0; i < waves.Length; i++)
                {
                    int main = 0;
                    int second = 0;
                    foreach (SpawnGroup group in waves[i].Groups)
                    {
                        if (group.Source != SpawnSource.Gate || group.Enemy.IsBoss || level.Paths[group.PathIndex].Flying)
                        {
                            continue;
                        }

                        main += group.PathIndex == 0 ? group.Count : 0;
                        second += group.PathIndex == 0 ? 0 : group.Count;
                    }

                    if (main + second >= 4)
                    {
                        Assert.Greater(main, 0, $"{difficulty.name} wave {i + 1}: nothing on the long road");
                        Assert.Greater(second, 0, $"{difficulty.name} wave {i + 1}: nothing on the south track");
                    }
                }
            }
        }

        [Test]
        public void AGate_TakesAShareOfALevelBossesBite_InTheModelToo()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.That(rules.BossGateShare, Is.InRange(0.3f, 0.7f), "the share of a level boss's bite a gate takes");

            // The siege: the same boss leak takes less off a gate than the full bite would.
            var level = new LevelInput { BaseHealth = 600f, GateHealth = 500f };
            var load = new WaveLoad { BossHealth = 2000f, BossStrike = 30f, BossCount = 1 };
            SiegeState state = SiegeState.Start(level, 1);
            var guards = new SiegeGuards { QueueSingle = 1000f };
            SiegeLine line = Leak.Resolve(level, load, rules, guards, state, 60f);
            var full = new BalanceRules { BossGateShare = 1f };
            SiegeState fullState = SiegeState.Start(level, 1);
            SiegeLine fullLine = Leak.Resolve(level, load, full, guards, fullState, 60f);
            Assert.Less(line.GateDamage, fullLine.GateDamage, "gate damage with the share against the full bite");
        }

        private static CampaignLevelSpec SpecOf(string levelName)
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if ("Level_" + spec.Key == levelName)
                {
                    return spec;
                }
            }

            return null;
        }
    }
}
