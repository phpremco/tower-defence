using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The human policy's first sky gun (round rJDG): it stands beside where the flyers strike the base, measured from the flown
    /// routes' ends and not from the nearest door, and it covers that strike. On a split base the nearest door may be one no
    /// flyer goes to (Three Gates: the flyers strike the west door, a gun by the third door never saw them). Held on a
    /// synthetic map and on Three Gates (C3_19), three doors and two flights to one of them.
    /// </summary>
    public class HumanPlansSkyStrikeTests
    {
        private const string SplitBaseLevel = "Level_C3_19";
        private const int Medium = 1;
        private const float Range = 4f;

        // A road to a door at (20,0); the flyers strike the base elsewhere, at (20,10).
        private static LevelGeometry StrikeApartFromTheDoor(bool withFlight)
        {
            var road = new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 0), new Cell(20, 0) } };
            var flight = new RoadInput { PathIndex = 1, Waypoints = new[] { new Cell(0, 10), new Cell(20, 10) } };
            var spots = new List<Cell> { new Cell(18, 1), new Cell(20, 13) };
            return LevelGeometry.Build(new[] { road }, withFlight ? new[] { flight } : new RoadInput[0], new List<Cell>(), null, spots, 1f);
        }

        [Test]
        public void TheBaseDistance_IsMeasuredFromWhereTheFlyersStrike_NotFromTheNearestDoor()
        {
            LevelGeometry geometry = StrikeApartFromTheDoor(true);
            Assert.Less(SkySpotValue.BaseDistance(geometry, new Cell(20, 13)), SkySpotValue.BaseDistance(geometry, new Cell(18, 1)),
                "a spot by the door the flyers never strike is far from the strike");
            Assert.AreEqual(3f, SkySpotValue.BaseDistance(geometry, new Cell(20, 13), geometry.AirRoutes), 1e-4f);
            Assert.IsTrue(SkySpotValue.ReachesStrike(geometry, new Cell(20, 13), Range, geometry.AirRoutes));
            Assert.IsFalse(SkySpotValue.ReachesStrike(geometry, new Cell(18, 1), Range, geometry.AirRoutes));
        }

        [Test]
        public void WithoutAFlightRoute_TheNearestDoorStandsIn()
        {
            LevelGeometry geometry = StrikeApartFromTheDoor(false);
            Assert.Less(SkySpotValue.BaseDistance(geometry, new Cell(18, 1)), 2f);
            Assert.IsFalse(SkySpotValue.ReachesStrike(geometry, new Cell(18, 1), Range, geometry.AirRoutes), "no flight, no strike to cover");
        }

        [Test]
        public void OnASplitBase_TheFirstSkyGunCoversTheDoorTheFlyersStrike()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            int node = loaded.Catalog.Nodes.ToList().FindIndex(n => n.Level != null && n.Level.name == SplitBaseLevel);
            PlanSearchInput input = BalanceStages.CellOf(loaded, node, Medium).Input(1f, 0, 14, 1);
            LevelGeometry geometry = input.Level.Geometry;
            Assert.IsTrue(geometry.IsSplitBase, "the case this rule is for");
            HumanStyle style = HumanStyle.Average();
            PlanStep first = HumanPlans.For(input, style).Steps.First(s => s.Kind == PlanStep.Build && SkyOnly(input, s.Item));
            TowerStats tower = input.Level.Towers.Find(t => t.Id == first.Item);
            float range = tower.Levels[0].Range * input.Level.BoostOf(tower.Id).Range;
            ICollection<LevelGeometry.Route> flown = SkySpotValue.Flights(geometry, input.Waves).Keys;
            Assert.LessOrEqual(SkySpotValue.BaseDistance(geometry, first.Cell, flown), style.BaseSkyCells, first.ToString());
            Assert.IsTrue(SkySpotValue.ReachesStrike(geometry, first.Cell, range, flown), first + " covers where the flyers strike");
        }

        private static bool SkyOnly(PlanSearchInput input, string id)
        {
            TowerStats tower = input.Level.Towers.Find(t => t.Id == id);
            return tower != null && Layer.Has(tower.Targets, Layer.Air) && !Layer.Has(tower.Targets, Layer.Ground);
        }
    }
}
