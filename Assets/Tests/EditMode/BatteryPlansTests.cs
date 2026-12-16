using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The battery plans (round rUPG): the build orders of a player who thinks in batteries. Held on The Cinder Matriarch,
    /// the level they were written from (two roads, two flights), as rules: guns at every mouth, sky guns on every flight
    /// before it is flown, the same plan on every call.
    /// </summary>
    public class BatteryPlansTests
    {
        private const string LevelKey = "Level_C2_20";
        private const int Medium = 1;
        private const int Plans = 3;

        private static PlanSearchInput Input()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            int node = loaded.Catalog.Nodes.ToList().FindIndex(n => n.Level != null && n.Level.name == LevelKey);
            return BalanceStages.CellOf(loaded, node, Medium).Input(1f, 0, 14, 1);
        }

        [Test]
        public void TheFirstBattery_StandsAtTheMouthOfEveryRoad()
        {
            PlanSearchInput input = Input();
            foreach (PlanSpec plan in BatteryPlans.For(input, Plans))
            {
                List<PlanStep> first = plan.Steps.Where(s => s.Kind == PlanStep.Build).Take(2).ToList();
                float reach = input.Level.Towers.Find(t => t.Id == first[0].Item).Levels[0].Range;
                var mouths = input.Level.Geometry.EntranceSpots(reach, int.MaxValue);
                Assert.AreEqual(2, mouths.Count, "the caldera has two roads");
                foreach (List<Cell> mouth in mouths)
                {
                    Assert.IsTrue(first.Exists(s => mouth.Exists(c => c.X == s.X && c.Y == s.Y)), plan.Name + ": one of the first two guns stands at each mouth");
                }
            }
        }

        [Test]
        public void EveryFlight_HasASkyGun_BeforeItIsFlown()
        {
            PlanSearchInput input = Input();
            PlanSpec plan = BatteryPlans.For(input, 1)[0];
            for (int w = 0; w < input.Waves.Count; w++)
            {
                foreach (GroupSpec group in input.Waves[w].Groups.Where(g => g.Enemy != null && Layer.Has(g.Enemy.Layer, Layer.Air)))
                {
                    LevelGeometry.Route route = input.Level.Geometry.AirRouteFor(group.Path);
                    bool held = plan.Steps.Any(s => s.Kind == PlanStep.Build && s.Wave <= w + 1 && input.Level.Towers.Exists(t => t.Id == s.Item
                        && Layer.Has(t.Targets, Layer.Air) && input.Level.Geometry.InReach(new Cell(s.X, s.Y), t.Levels[0].Range, route).Length > 0));
                    Assert.IsTrue(held, $"wave {w + 1}: flyers on route {route.PathIndex} and no sky gun beside it");
                }
            }
        }

        [Test]
        public void TheSameCell_GivesTheSamePlans_AndNoStepOutOfOrder()
        {
            PlanSearchInput input = Input();
            List<PlanSpec> one = BatteryPlans.For(input, Plans);
            List<PlanSpec> two = BatteryPlans.For(input, Plans);
            Assert.AreEqual(Plans, one.Count);
            for (int p = 0; p < one.Count; p++)
            {
                Assert.IsTrue(one[p].SpendsAhead);
                CollectionAssert.AreEqual(one[p].Steps.Select(s => s.ToString()), two[p].Steps.Select(s => s.ToString()));
                CollectionAssert.IsOrdered(one[p].Steps.Select(s => s.Wave));
                Assert.AreEqual(one[p].Steps.Count(s => s.Kind == PlanStep.Build), one[p].Steps.Where(s => s.Kind == PlanStep.Build).Select(s => (s.X, s.Y)).Distinct().Count(), "no cell is built on twice");
            }
        }
    }
}
