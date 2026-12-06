using Game.Balance;
using Game.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Gravemaw at Drillhead Prime (S5 3.8, decision D6) in its pure pieces: it surfaces only on the level's known
    /// spots, forward, between its least and most reach; damage in the weak-point window shortens the next burrow step
    /// by step and cancels it when the window breaks; the last burrow passes the gates with its long telegraph unless
    /// the window before it was hit; the cameo's timeline; and the finale model's gates bypassed, derived from the
    /// layout. No assets, no scene. The signature's coroutines are wired to these in round J.
    /// </summary>
    public sealed class BurrowTargetTests
    {
        // A straight road of 100 cells with gates at 40, 55 and 70; rocks and cracks beside it, one rock at the head of
        // the second line (80), one spot on another road.
        private static readonly Vector3[] Road = { new Vector3(0f, 0f, 0f), new Vector3(60f, 0f, 0f), new Vector3(60f, 0f, 40f) };
        private const float LastGate = 70f;
        private static readonly BurrowReach Reach = new BurrowReach(6f, 22f, 4, true, 3f, 6f);

        private static BurrowSpots Spots() => BurrowSpots.Along(Road, new[]
        {
            new Vector3(52f, 0f, 1f),   // 52
            new Vector3(12f, 0f, -1f),  // 12
            new Vector3(30f, 0f, 2f),   // 30
            new Vector3(38f, 0f, 0f),   // 38
            new Vector3(61f, 0f, 20f),  // 80: the rock at the head of the second line
            new Vector3(61f, 0f, 6f),   // 66
            new Vector3(20f, 0f, 30f),  // another road's: 30 cells off
        }, 3f);

        // ---- the spots ------------------------------------------------------------------------------------------------

        [Test]
        public void TheSpots_AreLaidAlongTheBossesOwnRoad_InRoadOrder()
        {
            BurrowSpots spots = Spots();
            Assert.AreEqual(6, spots.Count, "a rock beside another road is not a spot of this one");
            Assert.AreEqual(100f, spots.RoadLength, 1e-3f);
            float[] expected = { 12f, 30f, 38f, 52f, 66f, 80f };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], spots.ProgressOf(i), 1e-3f);
            }

            Assert.AreEqual(61f, spots.PositionOf(5).x, 0f, "a spot keeps its own place: it surfaces on the rock, not on the road");
        }

        [Test]
        public void ALevelWithoutSpots_GivesNoBurrow()
        {
            Assert.IsTrue(BurrowTarget.Plan(BurrowSpots.Along(Road, null, 3f), 10f, false, 0f, LastGate, Reach).Cancelled);
            Assert.IsTrue(BurrowTarget.Plan(null, 10f, false, 0f, LastGate, Reach).Cancelled);
        }

        // ---- where it surfaces ------------------------------------------------------------------------------------------

        [Test]
        public void ItSurfaces_OnTheFurthestKnownSpotWithinItsReach_ForwardOnly()
        {
            BurrowSpots spots = Spots();
            BurrowPlan plan = BurrowTarget.Plan(spots, 20f, false, 0f, LastGate, Reach);
            // From 20 it reaches 26 to 42: the spots at 30 and 38; it takes the further.
            Assert.AreEqual(38f, spots.ProgressOf(plan.Spot), 1e-3f);
            Assert.IsFalse(plan.PastGates);
            Assert.AreEqual(3f, plan.TelegraphSeconds, 0f);

            // Never backwards, never nearer than its least reach: from 35 the spot at 38 is too near, 52 is the one.
            Assert.AreEqual(52f, spots.ProgressOf(BurrowTarget.Plan(spots, 35f, false, 0f, LastGate, Reach).Spot), 1e-3f);
        }

        [Test]
        public void WithNoSpotInReach_ItWalks()
        {
            // From 81 nothing lies ahead: the burrow does not happen.
            Assert.IsTrue(BurrowTarget.Plan(Spots(), 81f, false, 0f, LastGate, Reach).Cancelled);
        }

        [Test]
        public void AnOrdinaryBurrow_NeverCarriesItPastTheNextGate()
        {
            BurrowSpots spots = Spots();
            // S5 M7b: from 60 it reaches 66 to 82, which holds the rock at 80 beyond the gate at 70: only the last burrow
            // may pass a gate, so it takes the one at 66 in front of it.
            BurrowPlan plan = BurrowTarget.Plan(spots, 60f, false, 0f, LastGate, Reach, nextGateProgress: LastGate);
            Assert.AreEqual(66f, spots.ProgressOf(plan.Spot), 1e-3f);
            Assert.IsFalse(plan.PastGates);
        }

        // ---- the weak point shortens and cancels ---------------------------------------------------------------------------

        [Test]
        public void DamageInTheWindow_ShortensTheNextReach_StepByStep()
        {
            Assert.AreEqual(22f, BurrowTarget.ReachAhead(Reach, 0f), 0f);
            Assert.AreEqual(22f, BurrowTarget.ReachAhead(Reach, 0.2f), 0f, "under a quarter: no step yet");
            Assert.AreEqual(18f, BurrowTarget.ReachAhead(Reach, 0.25f), 1e-4f);
            Assert.AreEqual(14f, BurrowTarget.ReachAhead(Reach, 0.6f), 1e-4f);
            Assert.AreEqual(10f, BurrowTarget.ReachAhead(Reach, 0.99f), 1e-4f);
            Assert.AreEqual(6f, BurrowTarget.ReachAhead(Reach, 1f), 1e-4f);

            BurrowSpots spots = Spots();
            // From 20, untouched: 38. Half broken (reach 14, so up to 34): only the spot at 30 is left.
            Assert.AreEqual(38f, spots.ProgressOf(BurrowTarget.Plan(spots, 20f, false, 0f, LastGate, Reach).Spot), 1e-3f);
            Assert.AreEqual(30f, spots.ProgressOf(BurrowTarget.Plan(spots, 20f, false, 0.5f, LastGate, Reach).Spot), 1e-3f);
        }

        [Test]
        public void ABrokenWindow_CancelsTheBurrow_AndItWalks()
        {
            Assert.IsTrue(BurrowTarget.Plan(Spots(), 20f, false, 1f, LastGate, Reach).Cancelled);
            Assert.IsTrue(BurrowTarget.Plan(Spots(), 45f, true, 1f, LastGate, Reach).Cancelled, "the last burrow too");
        }

        [Test]
        public void TheWindow_CountsDamageAsAShareOfTheFullBar_OnlyWhileOpen()
        {
            var window = new WeakPointWindow();
            int broken = 0;
            float closedAt = -1f;
            float opened = 0f;
            window.Broken += () => broken++;
            window.Closed += share => closedAt = share;
            window.Opened += seconds => opened = seconds;

            window.Hit(500f);
            Assert.AreEqual(0f, window.Break, 0f, "before it surfaces nothing counts");

            // 2.5 s; four percent of a bar of 10 000 is 400.
            window.Open(2.5f, 10000f, 0.04f);
            Assert.AreEqual(2.5f, opened, 0f);
            window.Hit(100f);
            Assert.AreEqual(0.25f, window.Break, 1e-4f);
            window.Tick(1f);
            window.Hit(100f);
            Assert.AreEqual(0.5f, window.Break, 1e-4f);
            window.Tick(2f);
            Assert.IsFalse(window.IsOpen);
            Assert.AreEqual(0.5f, closedAt, 1e-4f);
            window.Hit(5000f);
            Assert.AreEqual(0.5f, window.Break, 1e-4f, "after it closes nothing counts: the share stands for the next burrow");
            Assert.AreEqual(0, broken);

            window.Open(2.5f, 10000f, 0.04f);
            Assert.AreEqual(0f, window.Break, 0f, "every surfacing is a new chance");
            window.Hit(450f);
            window.Hit(450f);
            Assert.IsTrue(window.IsBroken);
            Assert.AreEqual(1f, window.Break, 0f);
            Assert.AreEqual(1, broken, "it breaks once");
        }

        [Test]
        public void TheMineStun_LengthensTheWindow()
        {
            var window = new WeakPointWindow();
            float added = 0f;
            window.Extended += seconds => added += seconds;
            window.Extend(4f);
            Assert.AreEqual(0f, added, 0f, "a closed window is not lengthened");

            window.Open(2.5f, 10000f, 0.04f);
            window.Extend(4f);
            Assert.AreEqual(6.5f, window.SecondsLeft, 1e-4f);
            window.Tick(6f);
            Assert.IsTrue(window.IsOpen);
            window.Tick(1f);
            Assert.IsFalse(window.IsOpen);
            window.Reset();
            Assert.AreEqual(0f, window.Break, 0f);
        }

        // ---- the last burrow, both ways ----------------------------------------------------------------------------------------

        [Test]
        public void TheLastBurrow_PassesTheGates_OntoTheSecondLine_WithTheLongTelegraph()
        {
            BurrowSpots spots = Spots();
            // At its last threshold it stands at 45, in the zone; the window before was left alone.
            BurrowPlan plan = BurrowTarget.Plan(spots, 45f, true, 0f, LastGate, Reach);
            Assert.AreEqual(80f, spots.ProgressOf(plan.Spot), 1e-3f, "the rock at the head of the second line, whatever its reach");
            Assert.IsTrue(plan.PastGates);
            Assert.AreEqual(6f, plan.TelegraphSeconds, 0f, "six seconds, twice the others");
        }

        [Test]
        public void TheLastBurrow_StaysInTheZone_WhenTheWindowBeforeItWasHit()
        {
            BurrowSpots spots = Spots();
            BurrowPlan plan = BurrowTarget.Plan(spots, 45f, true, 0.3f, LastGate, Reach);
            // Reach 18 from 45 would be 63, and never beyond the last gate at 70: the spot at 52.
            Assert.AreEqual(52f, spots.ProgressOf(plan.Spot), 1e-3f);
            Assert.IsFalse(plan.PastGates, "the player earned it: it surfaces inside the zone");
            Assert.AreEqual(3f, plan.TelegraphSeconds, 0f);

            // Even when its shortened reach would still carry it past the last gate, it stays in front of it.
            BurrowPlan near = BurrowTarget.Plan(spots, 58f, true, 0.3f, LastGate, Reach);
            Assert.AreEqual(66f, spots.ProgressOf(near.Spot), 1e-3f);
            Assert.IsFalse(near.PastGates);
        }

        [Test]
        public void ABossWhoseLastBurrowDoesNotPassTheGates_PlansItLikeTheOthers()
        {
            var plain = new BurrowReach(6f, 22f, 4, false, 3f, 6f);
            BurrowSpots spots = Spots();
            BurrowPlan plan = BurrowTarget.Plan(spots, 20f, true, 0f, LastGate, plain);
            Assert.AreEqual(38f, spots.ProgressOf(plan.Spot), 1e-3f);
            Assert.AreEqual(3f, plan.TelegraphSeconds, 0f);
        }

        // ---- the cameo ---------------------------------------------------------------------------------------------------------------

        [TestCase(0.02f)]
        [TestCase(0.2f)]
        [TestCase(0.7f)]
        public void TheCameo_IsAnnounced_Surfaces_StandsExposed_AndDives(float step)
        {
            var cameo = new BurrowCameo();
            float announced = 0f, exposed = 0f, surfacedAt = -1f, divedAt = -1f, clock = 0f;
            cameo.Announced += seconds => announced = seconds;
            cameo.Surfaced += seconds => { exposed = seconds; surfacedAt = clock; };
            cameo.Dived += () => divedAt = clock;
            Assert.AreEqual(BurrowCameo.Stage.Idle, cameo.Current);

            cameo.Begin(3f, 2.5f);
            Assert.AreEqual(3f, announced, 0f);
            for (int i = 0; i < 400 && cameo.Current != BurrowCameo.Stage.Done; i++)
            {
                clock += step;
                cameo.Tick(step);
            }

            Assert.AreEqual(2.5f, exposed, 0f);
            Assert.AreEqual(3f, surfacedAt, step + 1e-3f);
            Assert.AreEqual(5.5f, divedAt, step + 1e-3f, "telegraph and window together, at any frame length");
            Assert.IsFalse(cameo.IsExposed);
        }

        [Test]
        public void AMineUnderTheCameo_KeepsItUpLonger()
        {
            var cameo = new BurrowCameo();
            cameo.Begin(1f, 2f);
            cameo.Extend(4f);
            cameo.Tick(1.5f);
            Assert.IsTrue(cameo.IsExposed);
            cameo.Extend(4f);
            cameo.Tick(4f);
            Assert.IsTrue(cameo.IsExposed, "stunned on the surface");
            cameo.Tick(2f);
            Assert.AreEqual(BurrowCameo.Stage.Done, cameo.Current);
        }

        // ---- the finale model ------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheGatesBypassed_FollowFromTheLayout_AndFromHowOftenThePlayerCancels()
        {
            float[] gates = { 0.40f, 0.55f, 0.70f };
            Assert.AreEqual(2, BurrowRule.GatesBetween(gates, 0.45f, 0.80f), "dives at 45 %, surfaces at 80 %: the gates at 55 and 70");
            Assert.AreEqual(0, BurrowRule.GatesBetween(gates, 0.72f, 0.80f), "already past the last gate: nothing to bypass");
            Assert.AreEqual(3, BurrowRule.GatesBetween(gates, 0.1f, 0.80f));

            var rules = new BalanceRules();
            Assert.AreEqual(4, rules.WeakPointCancelRate.Length, "one rate per difficulty");
            float easy = BurrowRule.ExpectedGatesBypassed(gates, 0.45f, 0.80f, rules.WeakPointCancelRateFor(0));
            float psycho = BurrowRule.ExpectedGatesBypassed(gates, 0.45f, 0.80f, rules.WeakPointCancelRateFor(3));
            Assert.AreEqual(2f * (1f - rules.WeakPointCancelRateFor(0)), easy, 1e-4f);
            Assert.Greater(psycho, easy, "the harder the difficulty, the less often the modelled player breaks the window");
            Assert.AreEqual(0f, BurrowRule.ExpectedGatesBypassed(gates, 0.45f, 0.80f, 1f), 0f, "a player who always cancels loses no gate");
            Assert.AreEqual(2f, BurrowRule.ExpectedGatesBypassed(gates, 0.45f, 0.80f, 0f), 0f);
        }

        [Test]
        public void WhereItStandsAtAThreshold_IsReadFromTheStretchItIsUnderFire()
        {
            // Under fire from 20 % of the road to the last gate at 70 %: at a quarter of its bar it has lost three quarters.
            Assert.AreEqual(0.575f, BurrowRule.ShareAtThreshold(0.25f, 0.20f, 0.70f), 1e-4f);
            Assert.AreEqual(0.20f, BurrowRule.ShareAtThreshold(1f, 0.20f, 0.70f), 1e-4f);
        }
    }
}
