using System.Collections.Generic;
using Game.Bosses;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (rulings 193, 194), where a lane switch brings a burrowing boss up: on another road, only where at least
    /// one gun that shoots ground answers it (a gate adds to a place's worth and is never enough alone), never behind
    /// where it left that road, never past a gate that stands, neither much nearer the base nor far back.
    /// </summary>
    public sealed class RoundB9LaneTests
    {
        private const float Eps = 1e-3f;
        private const float Never = -1f;

        // Gain 6, loss 20, reach 4.5, one gun, a gate within 8 ahead is worth 2: the Gravemaw's own, with cells of 1.
        private static LaneRules Rules(int minGuns = 1) => new LaneRules(6f, 20f, 4.5f, minGuns, 8f, 2f);

        private static LaneRoad Road(float length, float floor = 0f, float gate = float.PositiveInfinity, float lastLeft = Never) =>
            new LaneRoad(length, floor, gate, 3f, lastLeft);

        private static LaneAnchor Gun(int road, float progress, float off = 1f, float damage = 0f, int gun = 0) =>
            new LaneAnchor(road, gun, progress, off, damage);

        [Test]
        public void ItComesUp_OnAnotherRoad_NeverTheOneItDivesFrom()
        {
            var roads = new[] { Road(75f), Road(61f) };
            var guns = new[] { Gun(0, 40f), Gun(0, 41f), Gun(0, 42f), Gun(1, 20f) };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 45f, guns, Rules(), out LaneLanding landing));
            Assert.AreEqual(1, landing.Road);
            Assert.AreEqual(22f, landing.Progress, Eps, "as far along as a dive may carry it, the gun still in reach");
            Assert.AreEqual(1, landing.Guns);

            Assert.IsFalse(LaneSwitch.Pick(roads, 1, 41f, new[] { Gun(1, 20f) }, Rules(), out _), "its own road's guns are no landing");
        }

        [Test]
        public void ALanding_NeedsAGun_AGateAloneIsNeverEnough()
        {
            var roads = new[] { Road(75f), Road(61f, gate: 22f) };
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 45f, new LaneAnchor[0], Rules(), out _), "a standing gate, no gun");
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 45f, new[] { Gun(1, 19f, off: 5f) }, Rules(), out _), "a gun out of reach");
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 45f, new[] { Gun(1, 19f, off: 4.4f) }, Rules(), out LaneLanding one));
            Assert.AreEqual(1, one.Guns);
            Assert.AreEqual(3f, one.Score, Eps, "one gun and the gate ahead");
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 45f, new[] { Gun(1, 19f) }, Rules(minGuns: 2), out _), "the data may ask for more guns");
            Assert.AreEqual(1, new LaneRules(6f, 20f, 4.5f, 0, 8f, 2f).MinGuns, "never fewer than one");
        }

        [Test]
        public void MoreGuns_WinAPlace_AndAGateAheadAddsToIt()
        {
            var roads = new[] { Road(75f), Road(61f) };
            var guns = new[] { Gun(1, 10f), Gun(1, 30f), Gun(1, 31f), Gun(1, 32f) };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 30f, guns, Rules(), out LaneLanding landing));
            Assert.AreEqual(32f, landing.Progress, Eps, "among the three, at the one furthest along");
            Assert.AreEqual(3, landing.Guns);

            var gated = new[] { Road(75f), Road(61f, gate: 22f) };
            var two = new[] { Gun(1, 5f), Gun(1, 6f), Gun(1, 17f) };
            Assert.IsTrue(LaneSwitch.Pick(gated, 0, 45f, two, Rules(), out LaneLanding atGate));
            Assert.AreEqual(19f, atGate.Progress, Eps, "one gun and a gate beat two guns");
            Assert.AreEqual(1, atGate.Guns);
            Assert.AreEqual(3f, atGate.Score, Eps);
        }

        [Test]
        public void ItNeverComesUp_PastAGateThatStands()
        {
            var roads = new[] { Road(75f), Road(61f, gate: 22f) };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 35f, new[] { Gun(1, 21f) }, Rules(), out LaneLanding front));
            Assert.AreEqual(19f, front.Progress, Eps, "clear of the gate by its clearance");
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 35f, new[] { Gun(1, 30f) }, Rules(), out _), "the only gun stands behind the gate");

            var fallen = new[] { Road(75f), Road(61f) };
            Assert.IsTrue(LaneSwitch.Pick(fallen, 0, 35f, new[] { Gun(1, 30f) }, Rules(), out LaneLanding past));
            Assert.AreEqual(32f, past.Progress, Eps, "the gate fell: the road beyond is open");
        }

        [Test]
        public void OnARoadItStoodOn_ItComesBackWhereItLeft_OrFurther()
        {
            var roads = new[] { Road(75f), Road(61f, floor: 25f, lastLeft: 10f) };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 35f, new[] { Gun(1, 22f) }, Rules(), out LaneLanding landing));
            Assert.AreEqual(25f, landing.Progress, Eps, "not behind where it left");
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 35f, new[] { Gun(1, 18f) }, Rules(), out _), "the gun behind its floor is out of reach");
        }

        [Test]
        public void ADive_CarriesItNeitherMuchNearerTheBase_NorFarBack()
        {
            LaneRoad road = Road(61f);
            LaneSwitch.Stretch(road, 30f, Rules(), out float from, out float to);
            Assert.AreEqual(11f, from, Eps, "at the most 20 further from the base");
            Assert.AreEqual(37f, to, Eps, "at the most 6 nearer");

            var roads = new[] { Road(75f), road };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 30f, new[] { Gun(1, 50f, off: 0f), Gun(1, 40f, off: 0f) }, Rules(), out LaneLanding landing));
            Assert.AreEqual(37f, landing.Progress, Eps, "the place is held inside the stretch");
            Assert.AreEqual(1, landing.Guns, "only the gun in reach of it counts");
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 30f, new[] { Gun(1, 2f) }, Rules(), out _), "a gun far back is no landing");

            LaneSwitch.Stretch(Road(61f, floor: 40f), 30f, Rules(), out from, out to);
            Assert.Less(to, from, "a floor past the stretch leaves nothing");
        }

        // Ruling 207. Catches a landing that a gate's clearance or a gun's side moved behind the dive, and a dive measured
        // from the gate it stood on instead of from where it climbed down to.
        [Test]
        public void WhereItReallyStands_IsNeverFurtherFromTheBase_ThanWhereItReallyDives()
        {
            // The Gravemaw's own: no loss at all (ruling 198).
            var forward = new LaneRules(6f, 0f, 4.5f, 1, 8f, 2f);
            LaneRoad south = Road(61f);
            Assert.IsTrue(LaneSwitch.HoldsGround(south, 17f, 44f, forward), "a stand exactly as far from the base as the dive");
            Assert.IsTrue(LaneSwitch.HoldsGround(south, 19f, 44f, forward), "a stand nearer the base");
            Assert.IsFalse(LaneSwitch.HoldsGround(south, 14f, 44f, forward), "three cells behind the dive (the replica's seed 1)");
            Assert.IsTrue(LaneSwitch.HoldsGround(south, 14f, 48f, forward), "the same stand, had it dived from its gate");
            Assert.IsFalse(LaneSwitch.HoldsGround(south, 16.9f, 44f, forward), "a tenth of a cell behind is behind");
            Assert.IsTrue(LaneSwitch.HoldsGround(south, 14f, 44f, Rules()), "with a loss of 20 allowed it may");
        }

        [Test]
        public void InItsLastCells_BeforeTheBase_ItNoLongerDives()
        {
            var roads = new[] { Road(75f), Road(61f) };
            var guns = new[] { Gun(1, 58f), Gun(1, 57f) };
            Assert.IsFalse(LaneSwitch.Pick(roads, 0, 5.9f, guns, Rules(), out _));
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 6f, guns, Rules(), out LaneLanding landing));
            Assert.LessOrEqual(landing.Progress, 61f);
        }

        [Test]
        public void OfSeveralRoads_TheOneLeftLongestAgo_Wins()
        {
            var guns = new[] { Gun(1, 20f), Gun(2, 20f), Gun(2, 21f) };
            var fresh = new[] { Road(75f), Road(60f, lastLeft: 30f), Road(60f) };
            Assert.IsTrue(LaneSwitch.Pick(fresh, 0, 45f, guns, Rules(), out LaneLanding landing));
            Assert.AreEqual(2, landing.Road, "the road it never stood on");

            var both = new[] { Road(75f), Road(60f, lastLeft: 30f), Road(60f, lastLeft: 50f) };
            Assert.IsTrue(LaneSwitch.Pick(both, 0, 45f, guns, Rules(), out landing));
            Assert.AreEqual(1, landing.Road, "left longer ago, though the other has more guns");

            Assert.IsTrue(LaneSwitch.Pick(both, 0, 45f, new[] { Gun(2, 20f) }, Rules(), out landing));
            Assert.AreEqual(2, landing.Road, "a road without an answer is passed over");
        }

        [Test]
        public void EqualPlaces_GoToTheGunThatHurtItMost_ThenTheOneFurthestAlong()
        {
            var roads = new[] { Road(75f), Road(61f) };
            var hurt = new[] { Gun(1, 15f, damage: 900f), Gun(1, 30f, damage: 100f, gun: 1) };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 30f, hurt, Rules(), out LaneLanding landing));
            Assert.AreEqual(15f, landing.Progress, Eps, "beside the gun that hurt it most");

            var even = new[] { Gun(1, 15f), Gun(1, 30f, gun: 1) };
            Assert.IsTrue(LaneSwitch.Pick(roads, 0, 30f, even, Rules(), out landing));
            Assert.AreEqual(30f, landing.Progress, Eps, "no gun hurt it: the place furthest along");
        }

        [Test]
        public void AGun_AnswersWithinItsReach_MeasuredFromThePlaceItself()
        {
            LaneAnchor gun = Gun(1, 20f, off: 3f);
            Assert.IsTrue(LaneSwitch.Answers(gun, 20f, 4.5f));
            Assert.IsTrue(LaneSwitch.Answers(gun, 23.3f, 4.5f));
            Assert.IsFalse(LaneSwitch.Answers(gun, 23.4f, 4.5f), "3 off and 3.4 along is past 4.5");
        }
    }
}
