using System.Collections.Generic;
using System.Linq;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2 (rulings 178, 179), the Gravemaw's burrows: the cap ahead is the next standing gate, it reaches four
    /// cells ahead, a window's break counts for one burrow, a hunt for the gun that hurt it most when no spot is in
    /// reach (never past a standing gate), and the hero's line only for a burrow that really took it under.
    /// </summary>
    public sealed class RoundP2BurrowTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float BarMax = 1000f;
        private const float WindowShare = 0.04f;
        private const float Eps = 1e-3f;

        private static LevelDefinition Drillhead => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_20.asset");

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static BurrowPower Power => Gravemaw.Boss.Burrow;

        private static BurrowReach Reach =>
            new BurrowReach(Power.MinAhead, Power.MaxAhead, Power.BreakSteps, Power.LastSurfacesPastGates, Power.TelegraphSeconds, Power.LastTelegraphSeconds);

        private static BurrowLandings Landings() => new BurrowLandings(Drillhead, Power.SpotBesideRoad, Power.GateClearance);

        private static float[] Gates(BurrowLandings landings)
        {
            var gates = new List<float>();
            for (float at = landings.NextGateAfter(-1f); !float.IsPositiveInfinity(at); at = landings.NextGateAfter(at))
            {
                gates.Add(at);
            }

            return gates.ToArray();
        }

        // The next standing gate beyond a place, with the gates whose bit is set in "fallen" fallen.
        private static float NextStanding(float[] gates, int fallen, float progress)
        {
            for (int i = 0; i < gates.Length; i++)
            {
                if ((fallen & (1 << i)) == 0 && gates[i] > progress)
                {
                    return gates[i];
                }
            }

            return float.PositiveInfinity;
        }

        private static float GateBehind(float[] gates, float progress)
        {
            float behind = -1f;
            foreach (float gate in gates)
            {
                if (gate <= progress)
                {
                    behind = gate;
                }
            }

            return behind;
        }

        private static BurrowPlan Plan(BurrowLandings landings, float progress, bool last, float windowBreak, bool offered, float nextStanding) =>
            BurrowTarget.Plan(BurrowSpots.Of(landings), progress, last, windowBreak, landings.LastGateProgress, Reach, offered, nextStanding);

        private static void PlayWindow(WeakPointWindow window, BurrowWindows windows, bool afterBurrow, float hit)
        {
            windows.Opened(afterBurrow);
            window.Open(Power.ExposedSeconds, BarMax, WindowShare);
            window.Hit(hit);
            window.Tick(Power.ExposedSeconds + 1f);
        }

        // ------------------------------------------------------------ layer A

        [Test]
        public void Plan_TheCapIsTheNextStandingGate_AFallenGateDoesNotStopIt()
        {
            BurrowLandings landings = Landings();
            float[] gates = Gates(landings);
            CollectionAssert.AreEqual(new[] { 14f, 24f, 33f }, landings.All.Select(l => Mathf.Round(l.Progress)).ToArray(), "the three spots");
            CollectionAssert.AreEqual(new[] { 27f, 40f, 53f }, gates.Select(Mathf.Round).ToArray(), "the three gates");
            BurrowSpots spots = BurrowSpots.Of(landings);
            BurrowPlan fallen = Plan(landings, 24f, false, 0f, false, NextStanding(gates, 1, 24f));
            Assert.IsFalse(fallen.Cancelled, "gate 1 fallen, gate 2 standing: from 24 a spot is in reach");
            Assert.AreEqual(33f, spots.ProgressOf(fallen.Spot), 0.5f, "the spot at 33");
            Assert.IsTrue(Plan(landings, 24f, false, 0f, false, NextStanding(gates, 0, 24f)).NoSpotInReach, "gate 1 standing: none before it");
        }

        [Test]
        public void Plan_NeverComesUpPastAStandingGate_InAnyGateState()
        {
            BurrowLandings landings = Landings();
            float[] gates = Gates(landings);
            BurrowSpots spots = BurrowSpots.Of(landings);
            int checkedPlans = 0;
            for (int fallen = 0; fallen < 8; fallen++)
            {
                for (float at = 0f; at <= landings.Road.Length; at += 0.5f)
                {
                    foreach (bool last in new[] { false, true })
                    {
                        foreach (bool offered in new[] { false, true })
                        {
                            float next = NextStanding(gates, fallen, at);
                            BurrowPlan plan = Plan(landings, at, last, 0f, offered, next);
                            if (plan.Cancelled)
                            {
                                continue;
                            }

                            checkedPlans++;
                            float spot = spots.ProgressOf(plan.Spot);
                            Assert.Less(spot, next, $"from {at}, fallen {fallen}, last {last}, offered {offered}");
                            Assert.GreaterOrEqual(spot, at + Power.MinAhead - Eps, $"from {at}: forward by the least reach");
                            Assert.IsFalse(plan.PastGates, $"from {at}: no spot lies past the last gate");
                        }
                    }
                }
            }

            Assert.Greater(checkedPlans, 0);
        }

        [Test]
        public void Plan_ReachesFourCellsAhead_NotThree()
        {
            Assert.AreEqual(4f, Power.MinAhead, "the asset's least reach");
            BurrowLandings landings = Landings();
            float[] gates = Gates(landings);
            BurrowSpots spots = BurrowSpots.Of(landings);
            BurrowPlan from20 = Plan(landings, 20f, false, 0f, false, NextStanding(gates, 0, 20f));
            Assert.IsFalse(from20.Cancelled);
            Assert.AreEqual(24f, spots.ProgressOf(from20.Spot), 0.5f);
            Assert.IsTrue(Plan(landings, 21f, false, 0f, false, NextStanding(gates, 0, 21f)).Cancelled, "three cells ahead is too near");
        }

        [Test]
        public void Plan_SaysWhyItWalks_NoSpotOrABrokenWindow()
        {
            BurrowLandings landings = Landings();
            float[] gates = Gates(landings);
            BurrowPlan broken = Plan(landings, 10f, false, 1f, false, NextStanding(gates, 0, 10f));
            Assert.IsTrue(broken.Cancelled);
            Assert.IsFalse(broken.NoSpotInReach, "a broken window: it walks");
            BurrowPlan none = Plan(landings, 25f, false, 0f, false, NextStanding(gates, 0, 25f));
            Assert.IsTrue(none.Cancelled);
            Assert.IsTrue(none.NoSpotInReach, "no spot in reach");
            Assert.IsFalse(BurrowPlan.Walk.NoSpotInReach);
            Assert.IsTrue(BurrowPlan.NoSpot.NoSpotInReach && BurrowPlan.NoSpot.Cancelled);
        }

        [Test]
        public void Windows_ABreakCountsForOneBurrowOnly()
        {
            var window = new WeakPointWindow();
            var windows = new BurrowWindows(window);
            windows.Reset();
            PlayWindow(window, windows, true, 20f);
            Assert.Greater(window.Break, 0f);
            Assert.AreEqual(window.Break, windows.TakeBreak(), "the first burrow after it pays for it");
            Assert.AreEqual(0f, windows.TakeBreak(), "the second does not");
            PlayWindow(window, windows, false, 20f);
            Assert.AreEqual(window.Break, windows.TakeBreak(), "the return's window too, once");
            Assert.AreEqual(0f, windows.TakeBreak());
        }

        [Test]
        public void Windows_ThePassPastTheGates_StillNeedsTheLastOpenedWindowUntouched()
        {
            // A road with spots 8, 12 and 20 cells ahead of 10 and its last gate at 25: the spot at 30 lies past it.
            BurrowSpots spots = BurrowSpots.Along(new[] { Vector3.zero, new Vector3(60f, 0f, 0f) }, new[] { new Vector3(18f, 0f, 0f), new Vector3(22f, 0f, 0f), new Vector3(30f, 0f, 0f) }, 1f);
            var window = new WeakPointWindow();
            var windows = new BurrowWindows(window);
            windows.Reset();
            PlayWindow(window, windows, true, 0f);
            Assert.IsTrue(windows.PassPermitted, "untouched after a burrow");
            Assert.IsTrue(BurrowTarget.Plan(spots, 10f, true, windows.TakeBreak(), 25f, Reach, windows.PassPermitted).PastGates);

            PlayWindow(window, windows, true, 10f);
            Assert.Greater(windows.TakeBreak(), 0f, "a cancelled burrow used the hit up");
            Assert.IsTrue(windows.Offered);
            Assert.IsTrue(windows.LastTouched);
            Assert.IsFalse(windows.PassPermitted);
            BurrowPlan last = BurrowTarget.Plan(spots, 10f, true, windows.TakeBreak(), 25f, Reach, windows.PassPermitted);
            Assert.IsFalse(last.Cancelled);
            Assert.IsFalse(last.PastGates, "it stays in front of the gates");
            Assert.Less(spots.ProgressOf(last.Spot), 25f);

            PlayWindow(window, windows, true, 0f);
            Assert.IsTrue(windows.PassPermitted, "a new untouched window permits it again");
        }

        [Test]
        public void OnAStandingGate_AHuntIsNoReasonToLeave()
        {
            BurrowLandings landings = Landings();
            float[] gates = Gates(landings);
            var window = new WeakPointWindow();
            var windows = new BurrowWindows(window);
            windows.Reset();
            PlayWindow(window, windows, true, 10f);
            float before = windows.BreakBefore;
            var gate = new GateBurrow(landings, BurrowSpots.Of(landings), Reach, windows, p => NextStanding(gates, 0, p));
            var burrows = new ThresholdTracker(Power.Thresholds);
            int asked = 0;
            Assert.IsFalse(gate.TryLeave(burrows, 0f, gates[1] - 1f, plan =>
            {
                asked++;
                return true;
            }), "on gate 2 no spot lies ahead before it: only a hunt is left, and that is no reason to climb down");
            Assert.AreEqual(0, asked, "no line is looked for");
            Assert.AreEqual(0, burrows.Passed, "nothing fired");
            Assert.IsTrue(burrows.IsDue(0f), "it stays due");
            Assert.AreEqual(before, windows.BreakBefore, "no window is used up");
        }

        // ------------------------------------------------------------ layer B

        [Test]
        public void Hunt_TheStretchEndsClearOfTheNextStandingGate()
        {
            HuntBurrow.Stretch(36f, 27f, 40f, 3f, 22f, 75f, out float from, out float to);
            Assert.AreEqual(30f, from, Eps, "the gate behind plus the clearance");
            Assert.AreEqual(37f, to, Eps, "the next standing gate less the clearance");
            HuntBurrow.Stretch(5f, -1f, 40f, 3f, 22f, 75f, out from, out to);
            Assert.AreEqual(0f, from, Eps, "no gate behind: the road's start");
            Assert.AreEqual(27f, to, Eps, "no further ahead than its reach");
            float shortened = BurrowTarget.ReachAhead(Reach, 0.5f);
            Assert.Less(shortened, Power.MaxAhead);
            HuntBurrow.Stretch(5f, -1f, 40f, 3f, shortened, 75f, out _, out to);
            Assert.AreEqual(5f + shortened, to, Eps, "a hit window shortens it");
            HuntBurrow.Stretch(60f, 53f, float.PositiveInfinity, 3f, 22f, 75f, out from, out to);
            Assert.AreEqual(56f, from, Eps);
            Assert.AreEqual(75f, to, Eps, "past the last gate: the road's end");
            HuntBurrow.Stretch(38f, 27f, 40f, 3f, 22f, 75f, out from, out to);
            Assert.AreEqual(30f, from, Eps);
            Assert.AreEqual(37f, to, Eps, "right before a gate it may go back inside the stretch");
        }

        [Test]
        public void Hunt_TakesTheGunThatHurtMost_InsideTheStretch()
        {
            var into = new List<int>();
            HuntBurrow.Ranked(new[] { 45f, 33f, 35f, 31f, 36f, 34f }, new[] { 900f, 300f, 500f, 0f, 100f, 200f }, 30f, 37f, into);
            CollectionAssert.AreEqual(new[] { 2, 1, 5 }, into, "best first, the top gun outside the stretch and the one without damage passed over, three at most");
        }

        [Test]
        public void Hunt_WithoutAGunInTheStretch_Walks()
        {
            var into = new List<int> { 7 };
            HuntBurrow.Ranked(new[] { 45f, 20f }, new[] { 900f, 300f }, 30f, 37f, into);
            Assert.IsEmpty(into, "no gun inside the stretch");
            HuntBurrow.Ranked(new[] { 33f }, new[] { 900f }, 38f, 37f, into);
            Assert.IsEmpty(into, "an empty stretch");
        }

        [Test]
        public void Hunt_WhereItStands_IsNeverBehindAStandingGate()
        {
            BurrowLandings landings = Landings();
            float[] gates = Gates(landings);
            float clearance = Power.GateClearance * Drillhead.CellSize;
            var holes = new List<Vector3>();
            for (float along = 0f; along <= landings.Road.Length; along += 1f)
            {
                Vector3 at = landings.Road.At(along, out Vector3 heading);
                Vector3 side = Vector3.Cross(Vector3.up, heading).normalized;
                foreach (float off in new[] { -6f, -3f, -1.5f, 0f, 1.5f, 3f, 6f })
                {
                    holes.Add(at + side * off);
                }
            }

            var stretches = new HashSet<(float, float, float)>();
            for (int fallen = 0; fallen < 8; fallen++)
            {
                for (float at = 0f; at <= landings.Road.Length; at += 0.5f)
                {
                    float next = NextStanding(gates, fallen, at);
                    HuntBurrow.Stretch(at, GateBehind(gates, at), next, clearance, Power.MaxAhead, landings.Road.Length, out float from, out float to);
                    if (to >= from)
                    {
                        stretches.Add((from, to, next));
                    }
                }
            }

            Assert.Greater(stretches.Count, 0);
            foreach ((float from, float to, float next) in stretches)
            {
                foreach (Vector3 hole in holes)
                {
                    Vector3 stand = landings.StandNear(hole, from, to, out _);
                    float p = landings.Road.Project(stand, out float off);
                    string where = $"hole {hole}, stretch {from}-{to}";
                    Assert.AreEqual(0f, off, 1e-2f, where + ": on its road");
                    Assert.GreaterOrEqual(p, from - Eps, where);
                    Assert.LessOrEqual(p, to + Eps, where);
                    Assert.Less(p, next, where + ": before the next standing gate");
                    foreach (float gate in gates)
                    {
                        Assert.GreaterOrEqual(Mathf.Abs(p - gate), clearance - Eps, where + $": clear of the gate at {gate}");
                    }
                }
            }
        }

        // ------------------------------------------------------------ the bark

        [Test]
        public void ABurrowThatIsCalledOff_IsNoBurrowMoment()
        {
            var record = new BossRecord();
            typeof(BossRecord).GetProperty(nameof(BossRecord.Burrows)).SetValue(record, 1);
            Assert.AreEqual(0, BossMoments.Count(record, BossMoment.Burrow), "fired but called off: nothing to say");
            typeof(BossRecord).GetProperty(nameof(BossRecord.WentUnder)).SetValue(record, 1);
            Assert.AreEqual(1, BossMoments.Count(record, BossMoment.Burrow), "it went under");
            record.Clear();
            Assert.AreEqual(0, record.WentUnder);
        }
    }
}
