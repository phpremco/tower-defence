using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The human build policy (round rHUM): a sky gun's spot is worth the seconds a flyer spends in its reach, stops at a gate
    /// or the base included; the plan is the same on every call, its first sky gun stands beside the base once flyers were
    /// seen, sky guns only stand by a flight route, no kind of gun crowds out the mix, and the star-or-gun weight decides
    /// between upgrades and new guns, and the first ground guns fight in front of the gates. Held on synthetic routes and
    /// on The Cinder Matriarch (two roads, two flights).
    /// </summary>
    public class HumanPlansTests
    {
        private const string LevelKey = "Level_C2_20";
        private const int Medium = 1;
        private const float Range = 3f;
        private const float FlyerSpeed = 2f;

        // A flight from (0,5) to the base at (20,5) with a gate under it at (10,5).
        private static LevelGeometry Flight()
        {
            var flight = new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 5), new Cell(20, 5) } };
            var road = new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 0), new Cell(20, 0) } };
            var spots = new List<Cell> { new Cell(10, 7), new Cell(4, 7), new Cell(19, 7) };
            return LevelGeometry.Build(new[] { road }, new[] { flight }, new List<Cell> { new Cell(10, 5) }, new Cell(10, 0), spots, 1f);
        }

        private static PlanSearchInput Input()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            int node = loaded.Catalog.Nodes.ToList().FindIndex(n => n.Level != null && n.Level.name == LevelKey);
            return BalanceStages.CellOf(loaded, node, Medium).Input(1f, 0, 14, 1);
        }

        [Test]
        public void ASpotBesideAGateUnderTheRoute_BeatsOneInMidFlight()
        {
            LevelGeometry geometry = Flight();
            HumanStyle style = HumanStyle.Average();
            LevelGeometry.Route route = geometry.AirRoutes[0];
            float gate = SkySpotValue.Seconds(geometry, new Cell(10, 7), Range, route, FlyerSpeed, style);
            float middle = SkySpotValue.Seconds(geometry, new Cell(4, 7), Range, route, FlyerSpeed, style);
            Assert.AreEqual(0f, SkySpotValue.Dwell(geometry, new Cell(4, 7), Range, route, style), "no stop in reach in mid-flight");
            Assert.AreEqual(style.GateDwellSeconds, SkySpotValue.Dwell(geometry, new Cell(10, 7), Range, route, style), 1e-4f, "the bite at the gate");
            Assert.Greater(gate, middle, "the same flight in reach, plus the stop at the gate");
        }

        [Test]
        public void TheBaseDoorstep_CountsTheStopAtTheBase()
        {
            LevelGeometry geometry = Flight();
            HumanStyle style = HumanStyle.Average();
            LevelGeometry.Route route = geometry.AirRoutes[0];
            Assert.AreEqual(style.BaseDwellSeconds, SkySpotValue.Dwell(geometry, new Cell(19, 7), Range, route, style), 1e-4f);
            Assert.Less(SkySpotValue.BaseDistance(geometry, new Cell(19, 7)), SkySpotValue.BaseDistance(geometry, new Cell(4, 7)));
        }

        [Test]
        public void AFasterFlyer_SpendsLessTimeInReach()
        {
            LevelGeometry geometry = Flight();
            LevelGeometry.Route route = geometry.AirRoutes[0];
            HumanStyle style = HumanStyle.Average();
            Assert.Greater(SkySpotValue.Seconds(geometry, new Cell(4, 7), Range, route, FlyerSpeed, style), SkySpotValue.Seconds(geometry, new Cell(4, 7), Range, route, 2f * FlyerSpeed, style));
        }

        [Test]
        public void ThePlan_IsTheSameOnEveryCall()
        {
            PlanSearchInput input = Input();
            PlanSpec one = HumanPlans.For(input, HumanStyle.Average());
            PlanSpec two = HumanPlans.For(input, HumanStyle.Average());
            Assert.AreEqual(one.Steps.Select(s => s.ToString()).ToArray(), two.Steps.Select(s => s.ToString()).ToArray());
            Assert.IsFalse(one.SpendsAhead, "money the paper did not count on stays in hand");
            Assert.Greater(one.Steps.Count(s => s.Kind == PlanStep.Build), 10);
        }

        [Test]
        public void TheFirstSkyGun_StandsBesideTheBase_AfterTheFlyersShowedUp()
        {
            PlanSearchInput input = Input();
            HumanStyle style = HumanStyle.Average();
            PlanSpec plan = HumanPlans.For(input, style);
            PlanStep first = plan.Steps.First(s => s.Kind == PlanStep.Build && SkyOnly(input, s.Item));
            int flyers = input.Waves.ToList().FindIndex(w => w.Groups.Any(g => g.Enemy != null && Layer.Has(g.Enemy.Layer, Layer.Air))) + 1;
            Assert.GreaterOrEqual(first.Wave, flyers + style.AirLag, "he reacts to the flyers he has seen");
            Assert.LessOrEqual(SkySpotValue.BaseDistance(input.Level.Geometry, first.Cell), style.BaseSkyCells);
        }

        [Test]
        public void EverySkyGun_StandsByAFlightRoute()
        {
            PlanSearchInput input = Input();
            foreach (PlanStep step in HumanPlans.For(input, HumanStyle.Average()).Steps.Where(s => s.Kind == PlanStep.Build && SkyOnly(input, s.Item)))
            {
                TowerStats tower = input.Level.Towers.Find(t => t.Id == step.Item);
                Assert.IsTrue(input.Level.Geometry.AirRoutes.Any(r => input.Level.Geometry.InReach(step.Cell, tower.Levels[0].Range, r).Length > 0), step.ToString());
            }
        }

        [Test]
        public void NoKindOfGroundGun_CrowdsOutTheMix()
        {
            PlanSearchInput input = Input();
            HumanStyle style = HumanStyle.Average();
            var ground = HumanPlans.For(input, style).Steps.Where(s => s.Kind == PlanStep.Build && !SkyOnly(input, s.Item)).ToList();
            foreach (IGrouping<string, PlanStep> kind in ground.GroupBy(s => s.Item))
            {
                Assert.LessOrEqual(kind.Count(), System.Math.Round(style.MaxKindShare * ground.Count) + 1, kind.Key);
            }

            Assert.AreEqual(ground.Take(4).Select(s => s.Item).Distinct().Count(), System.Math.Min(4, ground.Count), "the first guns are all different");
        }

        [Test]
        public void TheStarWeight_DecidesBetweenUpgradesAndNewGuns()
        {
            PlanSearchInput input = Input();
            HumanStyle never = HumanStyle.Average();
            never.UpgradeBias = 0f;
            HumanStyle eager = HumanStyle.Average();
            eager.UpgradeBias = 3f;
            // One plan per style (the plan is deterministic): planning again for every upgrade step made this test plan about
            // 140 times, 185 s in a quiet batch run, past the test runner's 180 s limit.
            int Stars(HumanStyle style)
            {
                PlanSpec plan = HumanPlans.For(input, style);
                return plan.Steps.Count(s => s.Kind == PlanStep.Upgrade && !SkyOnlyAt(input, plan, s));
            }
            Assert.AreEqual(0, Stars(never), "no ground star without weight on stars");
            Assert.Greater(Stars(eager), Stars(HumanStyle.Average()));
        }

        [Test]
        public void TheFirstGroundGuns_FightInFrontOfTheGates()
        {
            PlanSearchInput input = Input();
            HumanStyle front = HumanStyle.Average();
            front.BehindGateWeight = 0.3f;
            HumanStyle anywhere = HumanStyle.Average();
            anywhere.BehindGateWeight = 1f;
            Assert.Greater(InFront(input, front), InFront(input, anywhere), "a standing gate stops the walkers: guns behind it wait");
        }

        // How many of the first eight ground guns reach a road cell at or before the first gate on that road.
        private static int InFront(PlanSearchInput input, HumanStyle style)
        {
            const int FirstGuns = 8;
            LevelGeometry geometry = input.Level.Geometry;
            int count = 0;
            foreach (PlanStep step in HumanPlans.For(input, style).Steps.Where(s => s.Kind == PlanStep.Build && !SkyOnly(input, s.Item)).Take(FirstGuns))
            {
                TowerStats tower = input.Level.Towers.Find(t => t.Id == step.Item);
                float range = tower.Levels[0].Range * input.Level.BoostOf(tower.Id).Range;
                if (geometry.GroundRoutes.Any(r => geometry.InReach(step.Cell, range, r).Any(i => i <= FirstGate(geometry, r))))
                {
                    count++;
                }
            }

            return count;
        }

        private static int FirstGate(LevelGeometry geometry, LevelGeometry.Route route)
        {
            int[] at = geometry.Gates.Select(g => route.Cells.FindIndex(c => c.X == g.X && c.Y == g.Y)).Where(i => i >= 0).ToArray();
            return at.Length > 0 ? at.Min() : int.MaxValue;
        }

        private static bool SkyOnly(PlanSearchInput input, string id)
        {
            TowerStats tower = input.Level.Towers.Find(t => t.Id == id);
            return tower != null && Layer.Has(tower.Targets, Layer.Air) && !Layer.Has(tower.Targets, Layer.Ground);
        }

        private static bool SkyOnlyAt(PlanSearchInput input, PlanSpec plan, PlanStep upgrade)
        {
            PlanStep build = plan.Steps.First(s => s.Kind == PlanStep.Build && s.X == upgrade.X && s.Y == upgrade.Y);
            return SkyOnly(input, build.Item);
        }
    }
}
