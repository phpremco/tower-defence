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
    /// Round 88i, Remco 2026-11-24, an experiment on Shard Ridge only: gates are forward protection. The spec's rules
    /// (<see cref="ForwardDefenceSpec"/>: a gate on each road in the middle of its walk, the roads meet near the base, no
    /// gate on the approach), the written level (no build cell within a ground gun's reach of the approach but the
    /// emergency spots, cleared cells that hold no tower), and that no other level takes part.
    /// </summary>
    public sealed class Round88iTests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string ShardRidgePath = "Assets/_Project/Data/Levels/Level_C1_03.asset";
        private const string ShardRidgeKey = "C1_03";

        private static LayoutSpec Spec() => LevelSpecs.ByKey(ShardRidgeKey).Layout;

        // The roads and the gates are authored, so they are the same on every attempt; the attempt only draws the terrain.
        private static RoadLayout Layout()
        {
            RoadLayout layout = RoadGenerator.Build(Spec(), 0);
            Assert.IsNull(layout.Problem, layout.Problem);
            return layout;
        }

        [Test]
        public void ShardRidgesSpec_PassesTheLayoutChecks_OnSomeAttempt()
        {
            var failures = new List<string>();
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                List<string> errors = LayoutChecks.Check(RoadGenerator.Build(Spec(), attempt), Spec(), BalanceSheet.Rules);
                if (errors.Count == 0)
                {
                    return;
                }

                failures.Add($"attempt {attempt}: {string.Join("; ", errors)}");
            }

            Assert.Fail(string.Join("\n", failures));
        }

        [Test]
        public void EveryRoad_HasAGateOfItsOwnInTheMiddleOfItsWalk_AndNoneOnTheApproach()
        {
            RoadLayout layout = Layout();
            List<Cell> main = LayoutGeometry.Walk(layout.Road);
            List<Cell> second = LayoutGeometry.Walk(layout.SecondRoadToBase);
            int approach = RoadGenerator.ApproachCells(layout, Spec().Forward);
            int onMain = 0;
            int onSecond = 0;
            foreach (Cell gate in layout.Gates)
            {
                int index = LayoutGeometry.IndexOf(main, gate);
                List<Cell> walk = index >= 0 ? main : second;
                index = index >= 0 ? index : LayoutGeometry.IndexOf(second, gate);
                Assert.GreaterOrEqual(index, 0, $"gate {gate} stands on no road");
                float share = index / (float)(walk.Count - 1);
                Assert.That(share, Is.InRange(LayoutChecks.ForwardGateEarliest, LayoutChecks.ForwardGateLatest), $"gate {gate} at {share:P0} of its road");
                Assert.Greater(walk.Count - 1 - index, approach, $"gate {gate} stands on the approach");
                onMain += walk == main ? 1 : 0;
                onSecond += walk == second ? 1 : 0;
            }

            Assert.AreEqual(3, onMain, "gates on the long road");
            Assert.AreEqual(2, onSecond, "gates on the south track");
        }

        [Test]
        public void TheRoadsMeetNearTheBase_AndStayTwoFronts()
        {
            RoadLayout layout = Layout();
            List<Cell> main = LayoutGeometry.Walk(layout.Road);
            Cell junction = layout.SecondRoad[layout.SecondRoad.Length - 1];
            float share = LayoutGeometry.IndexOf(main, junction) / (float)(main.Count - 1);
            Assert.GreaterOrEqual(share, LayoutChecks.ForwardJunctionEarliest, $"the roads meet at {share:P0} of the long road");

            var roads = new List<RoadInput>
            {
                new RoadInput { PathIndex = 0, Waypoints = layout.Road },
                new RoadInput { PathIndex = 3, Waypoints = layout.SecondRoadToBase },
            };
            LevelShape shape = LevelShape.Build(roads, layout.Gates, new Cell[0], null);
            Assert.AreEqual(2, shape.GroundFronts(BalanceSheet.Rules.TrunkReference), "ground fronts");
            foreach (LevelShape.Gate gate in shape.Gates)
            {
                Assert.IsFalse(gate.OnTrunk, "no gate stands on the stretch both roads walk");
            }
        }

        [Test]
        public void AGateTooNearTheBase_OrARoadWithoutAGate_FailsTheChecks()
        {
            LayoutSpec late = Spec();
            late.Forward.MainGateShares = new[] { 0.52, 0.574, 0.88 };
            Assert.IsTrue(LayoutChecks.Check(RoadGenerator.Build(late, 0), late, BalanceSheet.Rules).Exists(e => e.Contains("approach")), "a gate at 88 % of the road");

            LayoutSpec bare = Spec();
            bare.Gates = 3;
            bare.Forward.SecondGateShares = new double[0];
            Assert.IsTrue(LayoutChecks.Check(RoadGenerator.Build(bare, 0), bare, BalanceSheet.Rules).Exists(e => e.Contains("no gate of its own")), "the south track without a gate");
        }

        [Test]
        public void OnTheWrittenLevel_OnlyTheSecondLineReachesTheApproach()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ShardRidgePath);
            Assert.IsNotNull(level, ShardRidgePath);
            RoadLayout layout = Layout();
            ForwardDefenceSpec forward = Spec().Forward;
            int approach = RoadGenerator.ApproachCells(layout, forward);
            var road = new List<Vector2Int>();
            foreach (Cell[] waypoints in new[] { layout.Road, layout.SecondRoadToBase })
            {
                List<Cell> walk = LayoutGeometry.Walk(waypoints);
                for (int i = walk.Count - 1 - approach; i < walk.Count; i++)
                {
                    road.AddRange(level.Road.Rung(new Vector2Int(walk[i].X, walk[i].Y)));
                }
            }

            var build = new BuildGrid(level);
            var inReach = new List<Vector2Int>();
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (build.CanBuild(cell) && road.Exists(r => (r - cell).sqrMagnitude <= forward.ApproachReach * forward.ApproachReach))
                    {
                        inReach.Add(cell);
                    }
                }
            }

            var spots = new List<Vector2Int>();
            foreach (Cell spot in layout.EmergencySpots)
            {
                spots.Add(new Vector2Int(spot.X, spot.Y));
            }

            Assert.AreEqual(forward.EmergencySpots, spots.Count, "emergency spots");
            // Round 88j: the second line's pockets are open ground inside the approach too.
            foreach (Cell spot in layout.SecondLine)
            {
                spots.Add(new Vector2Int(spot.X, spot.Y));
            }

            CollectionAssert.AreEquivalent(spots, inReach, "the build cells within a ground gun's reach of the approach");
        }

        [Test]
        public void TheWrittenLevel_CarriesTheSpecsGates_AndValidates()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ShardRidgePath);
            Assert.IsNotNull(level, ShardRidgePath);
            RoadLayout layout = Layout();
            Assert.AreEqual(layout.Gates.Count, level.Blockades.Length, "gates");
            for (int i = 0; i < layout.Gates.Count; i++)
            {
                Assert.AreEqual(new Vector2Int(layout.Gates[i].X, layout.Gates[i].Y), level.Blockades[i].Cell, $"gate {i}");
            }

            var errors = new List<string>();
            LevelValidator.ValidateLayout(level, errors);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void ClearedCells_HoldNoTower_AndAreNoRockRoadOrLiquid()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ShardRidgePath);
            Assert.IsNotNull(level, ShardRidgePath);
            Assert.IsNotEmpty(level.ClearedCells, "Shard Ridge's approach is cleared ground");
            var build = new BuildGrid(level);
            var blocked = new HashSet<Vector2Int>(level.BlockedCells);
            foreach (Vector2Int cell in level.ClearedCells)
            {
                Assert.IsFalse(build.CanBuild(cell), $"a tower can stand on the cleared cell {cell}");
                Assert.IsFalse(blocked.Contains(cell), $"{cell} is cleared and a rock");
                Assert.IsFalse(level.Road.IsRoad(cell) || level.Terrain.IsLiquid(cell), $"the cleared cell {cell} is road or liquid");
            }
        }

        [Test]
        public void OnlyForwardDefenceLevels_HaveClearedGround_AndLandingSiteIsNotOne()
        {
            // Round 88l: the experiment became the rule for the first continent's later levels; Landing Site stays as it
            // plays (Remco).
            Assert.IsNull(LevelSpecs.ByKey("C1_01").Layout.Forward, "Landing Site keeps its drawn map");
            Assert.IsNotNull(LevelSpecs.ByKey(ShardRidgeKey).Layout.Forward, "Shard Ridge is forward defence");

            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                CampaignLevelSpec spec = SpecOf(node.Level.name);
                bool forward = spec != null && spec.Layout.Forward != null;
                Assert.AreEqual(forward, node.Level.ClearedCells.Length > 0, $"{node.Level.name}: cleared cells follow the spec");
            }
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
