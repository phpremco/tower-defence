using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Core;
using Game.Drones;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round A: the mirrored map (<see cref="LayoutFlip"/>, <see cref="BaseEdge"/>), the island map
    /// (<see cref="ForwardDefenceSpec.Islands"/>), the spread of the kill zones (<see cref="LayoutChecks.SpreadKillZones"/>,
    /// <see cref="LayoutChecks.GateGroups"/>), and levels 7 and 8 as built: Whistling Narrows with its base in the west
    /// and two gate groups, Prism Causeway with build ground on its islands only. The same proof of the flip runs
    /// outside Unity (Tools/LayoutLab, "flip").
    /// </summary>
    public sealed class RoundATests
    {
        private const string Narrows = "C1_07";
        private const string Causeway = "C1_08";
        private const string EmberShelf = "C1_17";
        private const int FirstDroneLatest = 4;
        private static readonly BalanceRules Rules = BalanceRules.Default;

        private static RoadLayout FirstFair(LayoutSpec spec)
        {
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec, attempt);
                if (LayoutChecks.Check(layout, spec, Rules).Count == 0)
                {
                    return layout;
                }
            }

            return null;
        }

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        private static HashSet<long> Keys(IEnumerable<Cell> cells) => new HashSet<long>(cells.Select(LayoutGeometry.Key));

        private static HashSet<long> RoadCells(RoadLayout layout)
        {
            HashSet<long> cells = LayoutGeometry.Corridor(layout.Road, layout.RoadWidth);
            if (layout.SecondRoad != null)
            {
                cells.UnionWith(LayoutGeometry.Corridor(layout.SecondRoad, layout.RoadWidth));
            }

            cells.UnionWith(layout.PlazaCells.Select(LayoutGeometry.Key));
            return cells;
        }

        // ---- the flip -----------------------------------------------------------------------------------------------

        [Test]
        public void AFlippedMap_IsTheMirrorOfTheMapAsWritten_AndAsFair()
        {
            int flipped = 0;
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                ForwardDefenceSpec forward = spec.Layout.Forward;
                // A terrace map (S5 round C) is left out as the island map is: Thousand Steps' first gate stands on the
                // stair at the first cell a forward gate may take, and the mirror walks the road's other row, which
                // puts it a cell before that. A terrace map that is to be flipped must be written with that margin.
                // Curator-approved 2026-11-28 (S5 M4b): a map of three fronts is left out too. LayoutFlip mirrors two roads;
                // Hollow Strata (ForwardDefenceSpec.ThirdRoad) is written unflipped and its mirror is not built yet.
                // Curator-approved 2026-11-28 (S5 M5): a map with its base in the middle (Corroded Basin,
                // ForwardDefenceSpec.CentreBase) is left out as well. It has no east or west to mirror; LayoutFlip builds
                // another map from it (LayoutLab "flip C1_16": every count differs).
                // Curator-approved 2026-11-28 (S5 M5b): Ember Shelf is left out by name. It is written unflipped
                // and never flipped in the game; its mirror walks the roads' other row, which puts the two gates of the
                // second column next to a turn and the second line a cell inside the base ring. The map as written is
                // fair (LayoutLab, Round88lTests). To flip it one day its gate shares and second line need a cell of margin.
                if (forward == null || forward.Islands.Length > 0 || forward.Terraces.Length > 0 || forward.ThirdRoad.Length > 0 || forward.CentreBase || spec.Key == EmberShelf)
                {
                    continue;
                }

                bool written = forward.Flip;
                forward.Flip = false;
                RoadLayout east = FirstFair(spec.Layout);
                Assert.IsNotNull(east, $"{spec.Key}: no fair layout as written");
                forward.Flip = true;
                RoadLayout west = RoadGenerator.Build(spec.Layout, east.Attempt);
                List<string> errors = LayoutChecks.Check(west, spec.Layout, Rules);
                forward.Flip = written;

                Assert.AreEqual(BaseEdge.East, east.BaseEdge, spec.Key);
                Assert.AreEqual(BaseEdge.West, west.BaseEdge, spec.Key);
                Assert.AreEqual(0, west.Base.X, $"{spec.Key}: the base stands on the west edge");
                Assert.AreEqual(west.Width - 1, west.Road[0].X, $"{spec.Key}: the road enters on the east edge");
                Assert.IsEmpty(errors, $"{spec.Key}: the mirror of a fair map is fair: {string.Join("; ", errors)}");

                HashSet<long> Across(IEnumerable<Cell> cells) => Keys(cells.Select(c => LayoutFlip.Across(east, c)));
                Assert.IsTrue(Across(RoadCells(east).Select(k => new Cell((int)(k >> 32), (int)(k & 0xffffffffL)))).SetEquals(RoadCells(west)), $"{spec.Key}: road cells");
                Assert.IsTrue(Across(east.Sealed).SetEquals(Keys(west.Sealed)), $"{spec.Key}: closed ground");
                Assert.IsTrue(Across(east.SecondLine).SetEquals(Keys(west.SecondLine)), $"{spec.Key}: second line");
                Assert.IsTrue(Across(east.EmergencySpots).SetEquals(Keys(west.EmergencySpots)), $"{spec.Key}: spots before the base");
                Assert.IsTrue(Across(east.Terrain.Select(p => p.Cell)).SetEquals(Keys(west.Terrain.Select(p => p.Cell))), $"{spec.Key}: terrain");
                Assert.IsTrue(Across(east.Nests.Select(n => n.Cell)).SetEquals(Keys(west.Nests.Select(n => n.Cell))), $"{spec.Key}: nests");

                HashSet<long> road = RoadCells(west);
                List<Cell> walk = LayoutGeometry.Walk(west.Road);
                List<Cell> sideWalk = west.SecondRoad != null ? LayoutGeometry.Walk(west.SecondRoad) : new List<Cell>();
                foreach (Cell gate in west.Gates)
                {
                    Assert.IsTrue(LayoutGeometry.IndexOf(walk, gate) >= 0 || LayoutGeometry.IndexOf(sideWalk, gate) >= 0, $"{spec.Key}: gate {gate} stands on the walked row");
                    Assert.IsTrue(road.Contains(LayoutGeometry.Key(west.AnchorOf(gate))), $"{spec.Key}: gate {gate} is measured from the road's other row");
                }

                CollectionAssert.AreEqual(
                    LayoutChecks.GateGroups(east).Select(g => LayoutChecks.KillZoneGround(east, g)).ToArray(),
                    LayoutChecks.GateGroups(west).Select(g => LayoutChecks.KillZoneGround(west, g)).ToArray(),
                    $"{spec.Key}: the kill zones hold the same ground");
                Assert.AreEqual(LayoutChecks.SpreadKillZones(east), LayoutChecks.SpreadKillZones(west), 1e-6f, spec.Key);
                flipped++;
            }

            Assert.GreaterOrEqual(flipped, 5, "Glass Meadows to Crysium Vein and Whistling Narrows");
        }

        [Test]
        public void AWaypointOnAStraightStretch_ClaimsNoCellBeyondTheRoad()
        {
            // A junction is a waypoint the road runs straight through: its rows are the legs' own (RoadCorridor.ShiftCells).
            Cell[] road = { new Cell(0, 5), new Cell(6, 5), new Cell(10, 5) };
            HashSet<long> corridor = LayoutGeometry.Corridor(road, 2);
            Assert.AreEqual(22, corridor.Count);
            Assert.IsFalse(corridor.Contains(LayoutGeometry.Key(6, 3)), "the cell two rows right of the junction is no road");
            Vector2Int[] shifted = RoadCorridor.ShiftCells(new[] { new Vector2Int(0, 5), new Vector2Int(6, 5), new Vector2Int(10, 5) }, 1);
            Assert.AreEqual(new Vector2Int(6, 4), shifted[1], "the game's second row at the junction");
        }

        [Test]
        public void TheChecks_ReadTheBaseEdgeFromTheLayout()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(Narrows);
            RoadLayout layout = FirstFair(spec.Layout);
            Assert.IsNotNull(layout);
            layout.BaseEdge = BaseEdge.East;
            Assert.IsTrue(LayoutChecks.Check(layout, spec.Layout, Rules).Exists(e => e.Contains("west edge and end at the base on the east edge")));
        }

        // ---- kill zones spread ------------------------------------------------------------------------------------

        [Test]
        public void GateGroups_AreTheGatesAGroundGunCanBridge()
        {
            var layout = new RoadLayout { Width = 40, Height = 22 };
            layout.Gates.AddRange(new[] { new Cell(5, 5), new Cell(11, 5), new Cell(18, 5), new Cell(30, 5) });
            List<List<Cell>> groups = LayoutChecks.GateGroups(layout);
            Assert.AreEqual(2, groups.Count, "the first three chain (six and seven apart), the fourth is twelve from the nearest");
            Assert.AreEqual(3, groups[0].Count);
            Assert.AreEqual(1, groups[1].Count);
        }

        [Test]
        public void NoKillZone_HoldsMostOfTheBuildGround_OnAnyForwardMap()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                if (spec.Layout.Forward == null)
                {
                    continue;
                }

                RoadLayout layout = FirstFair(spec.Layout);
                Assert.IsNotNull(layout, spec.Key);
                Assert.LessOrEqual(LayoutChecks.SpreadKillZones(layout), LayoutChecks.LargestZoneMost, spec.Key);
            }
        }

        [Test]
        public void AOneRoadMapOfS5_HasTwoGateGroups_AndTheCheckRefusesOne()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(Narrows);
            Assert.AreEqual(2, spec.Layout.Forward.MinGateGroups);
            RoadLayout layout = FirstFair(spec.Layout);
            Assert.IsNotNull(layout);
            List<List<Cell>> groups = LayoutChecks.GateGroups(layout);
            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(2, groups[0].Count, "a pair at the first hairpin");
            Assert.AreEqual(2, groups[1].Count, "a pair at the second");

            // Quartz Flats has one group of four: asked for two, it is refused.
            CampaignLevelSpec flats = LevelSpecs.ByKey("C1_05");
            flats.Layout.Forward.MinGateGroups = 2;
            RoadLayout one = RoadGenerator.Build(flats.Layout, 0);
            Assert.IsTrue(LayoutChecks.Check(one, flats.Layout, Rules).Exists(e => e.Contains("group(s) a ground gun cannot bridge")));
        }

        // ---- islands ----------------------------------------------------------------------------------------------

        [Test]
        public void OnAnIslandMap_EverythingOffTheRoadIsIslandLakeOrTheBasesOwnGround()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(Causeway);
            ForwardDefenceSpec forward = spec.Layout.Forward;
            RoadLayout layout = FirstFair(spec.Layout);
            Assert.IsNotNull(layout);
            HashSet<long> road = RoadCells(layout);
            HashSet<long> islands = Keys(layout.Islands);
            HashSet<long> kept = Keys(layout.SecondLine.Concat(layout.EmergencySpots).Concat(layout.Sealed));
            var water = new HashSet<long>(layout.Terrain.Where(p => p.Kind == LayoutTerrain.Water).Select(p => LayoutGeometry.Key(p.Cell)));
            Assert.Greater(islands.Count, 0);
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    long key = LayoutGeometry.Key(x, y);
                    if (!road.Contains(key) && !islands.Contains(key) && !kept.Contains(key))
                    {
                        Assert.IsTrue(water.Contains(key), $"({x},{y}) is open ground outside every island");
                    }
                }
            }

            foreach (Cell cell in layout.Islands)
            {
                Assert.IsFalse(water.Contains(LayoutGeometry.Key(cell)), $"island cell {cell} is under water");
                Assert.IsFalse(layout.Sealed.Exists(c => LayoutGeometry.Same(c, cell)), $"island cell {cell} is closed ground");
            }

            foreach (Cell cell in layout.Sealed)
            {
                bool nearGate = layout.Gates.Exists(g => LayoutGeometry.Chebyshev(g, cell) <= 2);
                Assert.IsTrue(water.Contains(LayoutGeometry.Key(cell)) || nearGate || LayoutGeometry.Chebyshev(cell, layout.Base) <= forward.BaseIsland,
                    $"closed ground at {cell} is neither the base's island nor a gate's step");
            }
        }

        [Test]
        public void TheChecks_RefuseAnIslandThatReachesBothCauseways_AndOneTooSmall()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(Causeway);
            ForwardDefenceSpec forward = spec.Layout.Forward;
            Cell[] islands = forward.Islands;
            try
            {
                // An islet between the causeways, in reach of the north one's low leg and the south one's high leg.
                forward.Islands = islands.Concat(new[] { new Cell(10, 10), new Cell(12, 11) }).ToArray();
                List<string> errors = LayoutChecks.Check(RoadGenerator.Build(spec.Layout, 0), spec.Layout, Rules);
                Assert.IsTrue(errors.Exists(e => e.Contains("reaches both roads")), string.Join("; ", errors));

                forward.Islands = islands.Concat(new[] { new Cell(2, 10), new Cell(3, 10) }).ToArray();
                errors = LayoutChecks.Check(RoadGenerator.Build(spec.Layout, 0), spec.Layout, Rules);
                Assert.IsTrue(errors.Exists(e => e.Contains("an island needs")), string.Join("; ", errors));
            }
            finally
            {
                forward.Islands = islands;
            }
        }

        // ---- the levels as built ------------------------------------------------------------------------------------

        [Test]
        public void WhistlingNarrows_HasItsBaseInTheWest_AndPrismCausewayBuildsOnIslandsOnly()
        {
            LevelDefinition narrows = Level(Narrows);
            Assert.IsNotNull(narrows, "run Tools/PlayTest/Scripts/ApplyRoundA.cs");
            Vector2Int[] road = narrows.Paths[WaveComposer.Road].Waypoints;
            Assert.AreEqual(narrows.GridSize.x - 1, road[0].x, "the creatures come from the east");
            Assert.AreEqual(0, road[road.Length - 1].x, "the base stands on the west edge");
            Assert.AreEqual(4, narrows.Blockades.Length);

            LevelDefinition causeway = Level(Causeway);
            Assert.IsNotNull(causeway);
            RoadLayout layout = FirstFair(LevelSpecs.ByKey(Causeway).Layout);
            var allowed = new HashSet<Vector2Int>(layout.Islands.Concat(layout.SecondLine).Concat(layout.EmergencySpots).Select(c => new Vector2Int(c.X, c.Y)));
            var grid = new BuildGrid(causeway);
            int build = 0;
            var stray = new List<Vector2Int>();
            for (int x = 0; x < causeway.GridSize.x; x++)
            {
                for (int y = 0; y < causeway.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (grid.CanBuild(cell))
                    {
                        build++;
                        if (!allowed.Contains(cell))
                        {
                            stray.Add(cell);
                        }
                    }
                }
            }

            Assert.IsEmpty(stray, $"build cells off the islands: {string.Join(" ", stray)}");

            Assert.GreaterOrEqual(build, layout.Islands.Count * 3 / 4, "the islands are build ground (a spawn pod's opening may take a cell)");
        }

        [Test]
        public void BothLevels_PassTheValidator_AndPayForTheFirstRepairDroneByWaveFourOnMedium()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
            DifficultyProfile medium = catalog.Difficulties[AcceptanceRules.Medium];
            foreach (string key in new[] { Narrows, Causeway })
            {
                LevelDefinition level = Level(key);
                Assert.IsNotNull(level, key);
                var errors = new List<string>();
                Assert.IsTrue(LevelValidator.Validate(level, errors), $"{key}: {string.Join("; ", errors)}");
                DroneDefinition repair = level.RepairDrone;
                Assert.IsNotNull(repair, $"{key} sells the repair drone");
                int wave = WaveTiming.FirstDroneWave(level, medium, repair);
                Assert.IsTrue(wave >= 1 && wave <= FirstDroneLatest, $"{key}: the first repair drone is affordable in wave {wave} on Medium, the spec asks wave {FirstDroneLatest} at the latest (S5 1.3)");
                Assert.IsTrue(catalog.Nodes.Any(n => n.Level == level), $"{key} has its site on the map");
            }
        }

        [Test]
        public void ARift_MaySendAWalkerWithoutAnElement_OnlyWhereTheLevelNamesIt()
        {
            var roller = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Roller.asset");
            var cragback = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Cragback.asset");
            var skyray = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Skyray.asset");
            Assert.AreEqual(Element.None, roller.Element);
            Assert.IsTrue(NestAssignment.MaySend(Element.Stone, roller), "a walker without an element, named for the rift");
            Assert.IsTrue(NestAssignment.MaySend(Element.Stone, cragback), "the rift's own");
            Assert.IsFalse(NestAssignment.MaySend(Element.Water, cragback), "a stone creature out of a lake");
            Assert.IsFalse(NestAssignment.MaySend(Element.Stone, skyray), "a flyer without an element keeps to its routes");

            // Whistling Narrows, wave 15 (S5 round C4; 9 on the short level): the Rollers of the stampede all come out of the rear rift.
            LevelDefinition level = Level(Narrows);
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
            foreach (DifficultyProfile difficulty in catalog.Difficulties)
            {
                WaveDefinition wave = level.GetWaves(difficulty)[LevelSpecs.NarrowsStampedeWave - 1];
                NestAssignment nests = NestAssignment.Draw(wave, difficulty, level.Nests, new System.Random(1));
                int fromRift = 0;
                for (int g = 0; g < wave.Groups.Count; g++)
                {
                    SpawnGroup group = wave.Groups[g];
                    if (group.Source == SpawnSource.Nest && group.Enemy == roller)
                    {
                        Assert.AreEqual(2, group.Nest, "the rift behind the first pair of gates");
                        Assert.AreEqual(1, nests.NestOf(g, 0), $"{difficulty.name}: the draw sends them out of that rift");
                        fromRift += WaveScheduler.CountOf(group, difficulty);
                    }
                }

                Assert.GreaterOrEqual(fromRift, 5, $"{difficulty.name}: the stampede");
            }
        }
    }
}
