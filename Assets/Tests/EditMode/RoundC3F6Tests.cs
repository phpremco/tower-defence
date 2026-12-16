using System.Collections.Generic;
using Game.Balance;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// C3-F6, the base with three doors: the main road from one side, a road facing it, and a third road that walks at the
    /// base from the side. Every map without such a third road is read exactly as before.
    /// </summary>
    public sealed class RoundC3F6Tests
    {
        private const int Width = 2;
        private const int MainPath = 0;
        private const int SidePath = 1;
        private const int FacingPath = 2;
        private const float CellSize = 1.5f;
        private const float Tolerance = 0.001f;

        // Around the middle of the grid, so a turned map stays on it.
        private static readonly Vector2Int Middle = new Vector2Int(20, 20);
        private static readonly Cell[] Main = { new Cell(-16, 6), new Cell(-8, 6), new Cell(-8, 0), new Cell(-1, 0) };
        private static readonly Cell[] Facing = { new Cell(16, -8), new Cell(8, -8), new Cell(8, -1), new Cell(1, -1) };
        private static readonly Cell[] FromAbove = { new Cell(-4, 16), new Cell(-4, 10), new Cell(0, 10), new Cell(0, 1) };
        private static readonly Cell[] FromBelow = { new Cell(-4, -16), new Cell(-4, -10), new Cell(-1, -10), new Cell(-1, -2) };

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        public void ASideRoad_HasItsOwnDoor_AndIsNoFacingRoad(int turns, bool above)
        {
            Cell[] main = Turned(Main, turns);
            Cell[] side = Turned(above ? FromAbove : FromBelow, turns);
            Assert.IsTrue(SplitBase.EndsBeside(main, side, Width));
            Assert.IsTrue(SplitBase.HasOwnDoor(main, side, Width));
            Assert.IsFalse(SplitBase.EndsFacing(main, side, Width));
            Assert.IsTrue(SplitBase.EndsFacing(main, Turned(Facing, turns), Width), "the facing road of the case");
            Assert.IsFalse(SplitBase.EndsBeside(main, Turned(Facing, turns), Width), "a facing road does not come from the side");
        }

        [Test]
        public void ARoadThatStopsShortOrJoinsTheMainRoad_HasNoDoorOfItsOwn()
        {
            Cell[] shortOfIt = { new Cell(0, 10), new Cell(0, 2) };
            Cell[] joins = { new Cell(-4, 10), new Cell(-4, 0), new Cell(-1, 0) };
            Cell[] withTheMainRoad = { new Cell(-16, -6), new Cell(-1, -6), new Cell(-1, 0) };
            Assert.IsFalse(SplitBase.HasOwnDoor(Main, shortOfIt, Width));
            Assert.IsFalse(SplitBase.HasOwnDoor(Main, joins, Width));
            Assert.IsFalse(SplitBase.HasOwnDoor(Main, withTheMainRoad, Width));
        }

        [Test]
        public void TheLayout_CountsThreeApproaches()
        {
            var layout = new RoadLayout { Width = 41, Height = 41, RoadWidth = Width, Road = Main, SecondRoad = Facing, ThirdRoad = FromAbove, BaseEdge = BaseEdge.CentreSplit };
            Assert.AreEqual(3, layout.Approaches.Count);
            layout.ThirdRoad = new[] { new Cell(-4, 10), new Cell(-4, 0), new Cell(-1, 0) };
            Assert.AreEqual(2, layout.Approaches.Count, "a third road that joins the main road brings no door");
        }

        [Test]
        public void TheFronts_AreReadInTheLevelsOrder_AndTheFacingRoadIsFoundWhereverItStands()
        {
            EnemyPath[] paths = ThreeDoors(0, above: true);
            CollectionAssert.AreEqual(new[] { MainPath, SidePath, FacingPath }, BaseFronts.ApproachPaths(paths, Width));
            Assert.AreEqual(FacingPath, BaseFronts.FacingPath(paths, Width));
            Assert.IsTrue(BaseFronts.ComesFromTheSide(paths, SidePath, Width));
            Assert.IsFalse(BaseFronts.ComesFromTheSide(paths, MainPath, Width));
            Assert.IsFalse(BaseFronts.ComesFromTheSide(paths, FacingPath, Width));
        }

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        public void WalkersOfEveryRoad_EndOneCellFromTheBase(int turns, bool above)
        {
            RoadCorridor road = Corridor(ThreeDoors(turns, above));
            Vector3 home = (End(road.Route(MainPath)) + End(road.Route(FacingPath))) * 0.5f;
            for (int p = 0; p <= FacingPath; p++)
            {
                Assert.AreEqual(CellSize, Vector3.Distance(home, End(road.Route(p))), Tolerance, $"path {p}");
            }

            Vector3 inbound = road.DirectionAt(LastCell(turns, above));
            Assert.AreEqual(1f, Vector3.Dot(inbound, (home - End(road.Route(SidePath))).normalized), Tolerance, "the side road's walkers stand straight before their door");
        }

        [Test]
        public void ATwoDoorBase_KeepsItsRoutes()
        {
            EnemyPath[] three = ThreeDoors(0, above: true);
            RoadCorridor with = Corridor(three);
            RoadCorridor without = Corridor(new[] { three[MainPath], three[FacingPath] });
            CollectionAssert.AreEqual(without.Route(0), with.Route(MainPath));
            CollectionAssert.AreEqual(without.Route(1), with.Route(FacingPath));
            Assert.AreEqual(Main.Length, without.Route(0).Length, "a point per corner, none added");
            Assert.AreEqual(Facing.Length, without.Route(1).Length, "a point per corner, none added");
            Assert.AreEqual(FromAbove.Length + 1, with.Route(SidePath).Length, "the last step to the side door");
        }

        private static Vector3 End(Vector3[] route) => route[route.Length - 1];

        private static Vector2Int LastCell(int turns, bool above)
        {
            Cell[] side = Turned(above ? FromAbove : FromBelow, turns);
            return OnGrid(side[side.Length - 1]);
        }

        private static RoadCorridor Corridor(EnemyPath[] paths) => new RoadCorridor(new GridMap(Middle * 2 + Vector2Int.one, CellSize), paths, Width, null);

        // The side road stands before the facing road, which no reader may rely on.
        private static EnemyPath[] ThreeDoors(int turns, bool above) => new[]
        {
            Path("Main", Turned(Main, turns)), Path("Side", Turned(above ? FromAbove : FromBelow, turns)), Path("Facing", Turned(Facing, turns)),
        };

        private static EnemyPath Path(string name, IReadOnlyList<Cell> road)
        {
            var waypoints = new Vector2Int[road.Count];
            for (int i = 0; i < waypoints.Length; i++)
            {
                waypoints[i] = OnGrid(road[i]);
            }

            return new EnemyPath { Name = name, Flying = false, Waypoints = waypoints };
        }

        private static Vector2Int OnGrid(Cell cell) => Middle + new Vector2Int(cell.X, cell.Y);

        private static Cell[] Turned(Cell[] road, int quarters)
        {
            var turned = (Cell[])road.Clone();
            for (int q = 0; q < quarters; q++)
            {
                for (int i = 0; i < turned.Length; i++)
                {
                    turned[i] = new Cell(-turned[i].Y, turned[i].X);
                }
            }

            return turned;
        }
    }
}
