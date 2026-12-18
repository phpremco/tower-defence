using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The human policy's three reactions (round rJDG2), as a sensible player plays them: a Decoy Beacon where his guns
    /// overlap when hidden diggers walk past (Ashen Hollow, C2_13), a sky gun over every place the flyers stop to bite the
    /// base (Three Gates, C3_19 Hard: two flights stop on opposite sides of one door), and a gun in front of the next stop
    /// when a road's gate falls (C2_03 Medium). Held on the levels' own data and on a synthetic flight.
    /// </summary>
    public class HumanPlansReactionTests
    {
        private const string DiggerLevel = "Level_C2_13";
        private const string NoBeaconLevel = "Level_C2_09";
        private const string SplitBaseLevel = "Level_C3_19";
        private const string OneRoadLevel = "Level_C2_03";
        private const int Medium = 1;
        private const int Hard = 2;
        private const int FallWave = 14;

        // The second gate on Dune Crossing's one road, as a play log places it (a cell off the gate cell).
        private static readonly Cell FallenGate = new Cell(17, 12);

        private static BalanceStages.Loaded _loaded;

        [OneTimeSetUp]
        public void Load() => _loaded = BalanceStages.Load(true);

        private static PlanSearchInput Input(string level, int difficulty)
        {
            int node = _loaded.Catalog.Nodes.ToList().FindIndex(n => n.Level != null && n.Level.name == level);
            return BalanceStages.CellOf(_loaded, node, difficulty).Input(1f, 0, 14, 1);
        }

        [Test]
        public void AFlyerStops_ItsBiteReachShortOfTheBase()
        {
            var flight = new RoadInput { PathIndex = 1, Waypoints = new[] { new Cell(0, 10), new Cell(20, 10) } };
            var road = new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 0), new Cell(20, 0) } };
            LevelGeometry geometry = LevelGeometry.Build(new[] { road }, new[] { flight }, new List<Cell>(), null, new List<Cell>(), 1f);
            LevelGeometry.Route route = geometry.AirRoutes[0];
            Cell stop = SkySpotValue.StopCell(route, route.Cells[route.Cells.Count - 1], 2.5f);
            Assert.AreEqual(new Cell(18, 10), stop);
            Assert.AreEqual(new Cell(5, 5), SkySpotValue.StopCell(route, new Cell(5, 5), 2.5f), "a route that never comes close: the target itself");
        }

        [Test]
        public void HiddenDiggers_GetABeaconWhereHisGunsOverlap()
        {
            PlanSearchInput input = Input(DiggerLevel, Medium);
            HumanStyle style = HumanStyle.Average();
            PlanStep[] steps = HumanPlans.For(input, style).Steps;
            GadgetStats decoy = input.Level.Gadgets.Find(g => g.Kind == GadgetKind.Decoy);
            Assert.IsNotNull(decoy, "the level sells the beacon");
            List<PlanStep> beacons = steps.Where(s => s.Kind == PlanStep.Decoy).ToList();
            Assert.Greater(beacons.Count, 0, "a digger level gets beacons");
            Assert.AreEqual(beacons.Count, beacons.Select(s => s.Wave).Distinct().Count(), "one beacon a wave at most");
            LevelGeometry geometry = input.Level.Geometry;
            var pads = new HashSet<(int, int)>(beacons.Select(b => (b.X, b.Y)));
            foreach (PlanStep beacon in beacons)
            {
                Assert.AreEqual(decoy.Id, beacon.Item);
                Assert.IsTrue(geometry.Spots.Contains(beacon.Cell), beacon + " stands on a build pad");
                int guns = steps.Count(s => s.Kind == PlanStep.Build && s.Wave <= beacon.Wave && Ground(input, s.Item) && geometry.Reaches(s.Cell, Range(input, s.Item), beacon.Cell));
                Assert.GreaterOrEqual(guns, style.DecoyMinGuns, beacon + " stands where his guns overlap");
                Assert.IsTrue(geometry.GroundRoutes.Any(r => r.Cells.Any(c => Distance(c, beacon.Cell) <= decoy.Radius / geometry.CellSize)), beacon + " calls from beside a road");
            }

            Assert.IsFalse(steps.Any(s => s.Kind == PlanStep.Build && pads.Contains((s.X, s.Y))), "no gun waits for a beacon's pad");
            style.DecoyDiggers = 0;
            Assert.IsFalse(HumanPlans.For(input, style).Steps.Any(s => s.Kind == PlanStep.Decoy), "switched off");
            Assert.IsFalse(HumanPlans.For(Input(NoBeaconLevel, Medium), HumanStyle.Average()).Steps.Any(s => s.Kind == PlanStep.Decoy), "no beacon on the bar, none in the plan");
        }

        [Test]
        public void EveryPlaceTheFlyersStop_IsInReachOfASkyGun()
        {
            PlanSearchInput input = Input(SplitBaseLevel, Hard);
            HumanStyle style = HumanStyle.Skilled();
            LevelGeometry geometry = input.Level.Geometry;
            Dictionary<LevelGeometry.Route, (float Share, float Speed)> flights = SkySpotValue.Flights(geometry, input.Waves);
            Assert.AreEqual(2, flights.Count, "two flights to one door");
            PlanStep[] covered = HumanPlans.For(input, style).Steps;
            style.CoverEveryStrike = false;
            PlanStep[] bare = HumanPlans.For(input, style).Steps;
            bool uncoveredBefore = false;
            foreach (LevelGeometry.Route route in flights.Keys)
            {
                Cell stop = SkySpotValue.StopCell(route, route.Cells[route.Cells.Count - 1], style.StrikeStandoffCells / geometry.CellSize);
                int seen = FirstFlyers(input, route) + System.Math.Max(0, style.AirLag);
                Assert.IsTrue(SkyAt(input, covered, seen).Any(s => geometry.Reaches(s.Cell, Range(input, s.Item), stop)), $"the stop at {stop} is covered by wave {seen}");
                uncoveredBefore |= !SkyAt(input, bare, input.Waves.Count).Any(s => geometry.Reaches(s.Cell, Range(input, s.Item), stop));
            }

            Assert.IsTrue(uncoveredBefore, "without the rule one flight bites the base out of reach of every sky gun (rJDG: Skyray 98 % of the base damage)");
        }

        [Test]
        public void AFallenGate_GetsAGunInFrontOfTheNextStop_AndNothingChangesBefore()
        {
            PlanSearchInput input = Input(OneRoadLevel, Medium);
            HumanStyle style = HumanStyle.Average();
            LevelGeometry geometry = input.Level.Geometry;
            var falls = new List<(Cell, int)> { (FallenGate, FallWave) };
            PlanStep[] plain = HumanPlans.For(input, style).Steps;
            PlanStep[] reacting = HumanPlans.For(input, style, null, falls).Steps;
            string[] Before(PlanStep[] steps) => steps.Where(s => s.Wave <= FallWave).Select(s => s.ToString()).ToArray();
            Assert.AreEqual(Before(plain), Before(reacting), "the plan up to the fall is the plan without it");

            LevelGeometry.Route road = geometry.GroundRoutes[0];
            int fell = Gates(geometry, road).First(i => Distance(road.Cells[i], FallenGate) <= 1.5f);
            int next = Gates(geometry, road).Where(i => i > fell).DefaultIfEmpty(road.Cells.Count - 1).Min();
            List<Cell> queue = road.Cells.GetRange(next - 3, 4);
            PlanStep answer = reacting.FirstOrDefault(s => s.Kind == PlanStep.Build && s.Wave > FallWave && Ground(input, s.Item));
            Assert.IsNotNull(answer);
            Assert.AreEqual(FallWave + style.FallReactLag, answer.Wave, "he answers the wave after he saw it");
            Assert.IsTrue(queue.Any(c => geometry.Reaches(answer.Cell, Range(input, answer.Item), c)), answer + " reaches the queue of the next stop");

            style.FallReactLag = -1;
            Assert.AreEqual(plain.Select(s => s.ToString()).ToArray(), HumanPlans.For(input, style, null, falls).Steps.Select(s => s.ToString()).ToArray(), "no reaction: the fixed plan");
        }

        private static IEnumerable<int> Gates(LevelGeometry geometry, LevelGeometry.Route road) =>
            geometry.Gates.Select(g => road.Cells.FindIndex(c => c.X == g.X && c.Y == g.Y)).Where(i => i >= 0);

        private static IEnumerable<PlanStep> SkyAt(PlanSearchInput input, PlanStep[] steps, int wave) =>
            steps.Where(s => s.Kind == PlanStep.Build && s.Wave <= wave && SkyOnly(input, s.Item));

        private static int FirstFlyers(PlanSearchInput input, LevelGeometry.Route route)
        {
            for (int w = 0; w < input.Waves.Count; w++)
            {
                if (input.Waves[w].Groups.Any(g => g.Enemy != null && Layer.Has(g.Enemy.Layer, Layer.Air) && input.Level.Geometry.AirRouteFor(g.Path) == route))
                {
                    return w + 1;
                }
            }

            return 0;
        }

        private static float Range(PlanSearchInput input, string id)
        {
            TowerStats tower = input.Level.Towers.Find(t => t.Id == id);
            return tower.Levels[0].Range * input.Level.BoostOf(tower.Id).Range;
        }

        private static bool Ground(PlanSearchInput input, string id)
        {
            TowerStats tower = input.Level.Towers.Find(t => t.Id == id);
            return tower != null && tower.IsGun && Layer.Has(tower.Targets, Layer.Ground);
        }

        private static bool SkyOnly(PlanSearchInput input, string id)
        {
            TowerStats tower = input.Level.Towers.Find(t => t.Id == id);
            return tower != null && Layer.Has(tower.Targets, Layer.Air) && !Layer.Has(tower.Targets, Layer.Ground);
        }

        private static float Distance(Cell a, Cell b) => (float)System.Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
