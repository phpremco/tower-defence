using System.Collections.Generic;
using Game.Economy;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 level runtime: the level events of levels 11 to 20 (<see cref="LevelEventKind.Whiteout"/>,
    /// <see cref="LevelEventKind.SupplyDrop"/>, <see cref="LevelEventKind.Quake"/>) on the pure schedule, and the roads
    /// that open or close during a level (<see cref="RouteSchedule"/>). Pure: no assets, no scene (the same file runs
    /// under Tools/LevelRtLab).
    /// </summary>
    public sealed class LevelRtEventsTests
    {
        private const float Step = 0.25f;

        [Test]
        public void AWhiteout_HidesThePreviewOfItsWaves_AndHangsFromTheWaveBeforeToTheWaveAfter()
        {
            LevelEvent squall = LevelEvent.Whiteout(19, 20);
            var schedule = new LevelEventSchedule(new[] { squall });
            var changes = new List<bool>();
            schedule.WhiteoutChanged += (e, on) => changes.Add(on);

            Assert.IsFalse(schedule.HidesPreview(18));
            Assert.IsTrue(schedule.HidesPreview(19));
            Assert.IsTrue(schedule.HidesPreview(20));
            Assert.IsFalse(schedule.HidesPreview(21));
            Assert.IsNull(schedule.Whiteout, "clear before the level starts");

            schedule.BeginWave(17);
            Assert.IsNull(schedule.Whiteout);
            schedule.BeginWave(18);
            Assert.AreSame(squall, schedule.Whiteout, "the squall closes in while the preview of wave 19 would show");
            schedule.BeginWave(19);
            schedule.BeginWave(20);
            Assert.AreSame(squall, schedule.Whiteout);
            Assert.AreEqual(1, changes.Count, "one squall, told once");
            schedule.BeginWave(21);
            Assert.IsNull(schedule.Whiteout, "it lifts with the wave after the span");
            Assert.AreEqual(2, changes.Count);
            Assert.IsTrue(changes[0]);
            Assert.IsFalse(changes[1]);
        }

        [Test]
        public void AWhiteoutOverTheFirstWave_HangsBeforeTheLevelStarts_AndEndsWithTheLevel()
        {
            var schedule = new LevelEventSchedule(new[] { LevelEvent.Whiteout(1, 2) });
            Assert.IsNotNull(schedule.Whiteout);
            bool lifted = false;
            schedule.WhiteoutChanged += (e, on) => lifted |= !on;
            schedule.BeginWave(1);
            schedule.End();
            Assert.IsTrue(lifted);
            Assert.IsNull(schedule.Whiteout);
        }

        [Test]
        public void ASupplyDrop_IsMarkedAfterItsWaveIsOut_AndPaysCoinsAndEnergyWhenItLands()
        {
            var cell = new Vector2Int(10, 18);
            LevelEvent drop = LevelEvent.SupplyDrop(19, cell, 120, 40, delay: 4f, seconds: 5f);
            var schedule = new LevelEventSchedule(new[] { drop });
            var wallet = new Wallet(200, false);
            var energy = new DroneEnergy(30, 0f, 0, 250);
            int marked = 0;
            int landed = 0;
            float fuse = 0f;
            schedule.Marked += (e, at, seconds) =>
            {
                marked++;
                fuse = seconds;
                Assert.AreEqual(cell, at);
            };
            schedule.Landed += (e, at) =>
            {
                landed++;
                SupplyDrop.Apply(wallet, energy, e);
            };

            schedule.BeginWave(19);
            Run(schedule, 30f);
            Assert.AreEqual(0, marked, "nothing while the wave still comes out");
            schedule.EndWave(18);
            Run(schedule, 30f);
            Assert.AreEqual(0, marked, "another wave's end drops nothing");

            schedule.EndWave(19);
            Run(schedule, 3.5f);
            Assert.AreEqual(0, marked, "the delay");
            Run(schedule, 1f);
            Assert.AreEqual(1, marked);
            Assert.AreEqual(5f, fuse, 0.001f);
            Run(schedule, 4f);
            Assert.AreEqual(0, landed, "the pod is still falling");
            Run(schedule, 1.5f);
            Assert.AreEqual(1, landed);
            Assert.AreEqual(320, wallet.Money);
            Assert.AreEqual(70, energy.Stored);
            Run(schedule, 30f);
            Assert.AreEqual(1, landed, "one pod");
        }

        [Test]
        public void ASupplyDrop_NeverLiftsTheEnergyPastItsCap()
        {
            var energy = new DroneEnergy(240, 0f, 0, 250);
            SupplyDrop.Apply(null, energy, LevelEvent.SupplyDrop(3, new Vector2Int(1, 1), 0, 40));
            Assert.AreEqual(250, energy.Stored);
        }

        [Test]
        public void AQuake_RumblesThenJolts_OnceInItsWave_AndNeedsNoCell()
        {
            LevelEvent quake = LevelEvent.Quake(30, strength: 0.8f, delay: 8f, rumble: 3f);
            var schedule = new LevelEventSchedule(new[] { quake });
            var order = new List<string>();
            schedule.Marked += (e, at, seconds) =>
            {
                order.Add("rumble");
                Assert.AreEqual(LevelEvent.NoCell, at);
                Assert.AreEqual(3f, seconds, 0.001f);
            };
            schedule.Landed += (e, at) => order.Add("jolt");

            schedule.BeginWave(29);
            Run(schedule, 30f);
            Assert.AreEqual(0, order.Count);
            schedule.BeginWave(30);
            Run(schedule, 7.5f);
            Assert.AreEqual(0, order.Count);
            Run(schedule, 1f);
            Assert.AreEqual(1, order.Count);
            Run(schedule, 3.5f);
            Assert.AreEqual(2, order.Count);
            Assert.AreEqual("rumble", order[0]);
            Assert.AreEqual("jolt", order[1]);
            Assert.AreEqual(0.8f, quake.Strength, 0.001f);
            Assert.AreEqual(LevelEvent.MaxQuakeStrength, new LevelEvent(LevelEventKind.Quake, 3, 3, amount: 7f).Strength, 0.001f, "a quake is held to what the camera may be asked");
        }

        [Test]
        public void TheNewKinds_LeaveLightningAndSurgeAsTheyWere()
        {
            var cells = new[] { new Vector2Int(3, 3), new Vector2Int(5, 5) };
            var lightning = new LevelEvent(LevelEventKind.Lightning, 9, 0, cells, delay: 5f, seconds: 2f);
            var surge = new LevelEvent(LevelEventKind.Surge, 14, 16);
            var schedule = new LevelEventSchedule(new[] { lightning, surge, LevelEvent.Quake(9, delay: 100f), LevelEvent.Whiteout(12, 12) });
            var struck = new List<Vector2Int>();
            schedule.Landed += (e, at) =>
            {
                if (e.Kind == LevelEventKind.Lightning)
                {
                    struck.Add(at);
                }
            };

            schedule.BeginWave(9);
            Run(schedule, 8f);
            schedule.BeginWave(10);
            Run(schedule, 8f);
            Assert.AreEqual(2, struck.Count);
            Assert.AreEqual(cells[0], struck[0]);
            Assert.AreEqual(cells[1], struck[1]);
            Assert.AreEqual(0f, schedule.StartDelay(15, 8f), 0f);
            Assert.AreEqual(8f, schedule.StartDelay(14, 8f), 0f);
            schedule.BeginWave(14);
            Assert.AreSame(surge, schedule.Surge);
        }

        [Test]
        public void Problem_NamesWhatIsWrongWithEachNewKind()
        {
            var grid = new GridMap(new Vector2Int(16, 10), 1f);
            Assert.IsNull(LevelEvent.Whiteout(4, 5).Problem(12, grid));
            Assert.IsNotNull(LevelEvent.Whiteout(4, 15).Problem(12, grid), "past the last wave");
            Assert.IsNull(LevelEvent.SupplyDrop(6, new Vector2Int(3, 3), 120, 40).Problem(12, grid));
            Assert.IsNotNull(LevelEvent.SupplyDrop(6, new Vector2Int(30, 3), 120, 40).Problem(12, grid), "off the map");
            Assert.IsNotNull(LevelEvent.SupplyDrop(6, new Vector2Int(3, 3), 0, 0).Problem(12, grid), "an empty pod");
            Assert.IsNotNull(new LevelEvent(LevelEventKind.SupplyDrop, 6, 6, amount: 50f).Problem(12, grid), "no cell");
            Assert.IsNull(LevelEvent.Quake(6).Problem(12, grid), "a quake needs no cell");
            Assert.IsNotNull(LevelEvent.Quake(6, strength: 0f).Problem(12, grid));
            Assert.IsNotNull(LevelEvent.Quake(6, cells: new[] { new Vector2Int(-2, 1) }).Problem(12, grid), "a quake's cell off the map");
            Assert.IsNotNull(new LevelEvent(LevelEventKind.Lightning, 9, 0).Problem(12, grid), "lightning still needs a cell");
        }

        [Test]
        public void ARoadThatOpensLate_IsClosedUntilItsWave_AndWarnsAhead()
        {
            const int road = 3;
            var hard = ScriptableObject.CreateInstance<DifficultyProfile>();
            var medium = ScriptableObject.CreateInstance<DifficultyProfile>();
            var window = new RouteWindow(road, 17, 0, warnWaves: 3, perDifficulty: new[] { new RouteTiming { Difficulty = hard, OpensAtWave = 13 } });
            Assert.IsNull(window.Problem());
            Assert.IsFalse(window.OpenOn(16, medium));
            Assert.IsTrue(window.OpenOn(17, medium));
            Assert.IsFalse(window.OpenOn(12, hard));
            Assert.IsTrue(window.OpenOn(13, hard), "Hard opens it earlier");

            var schedule = new RouteSchedule(new[] { window }, medium, 5);
            var changes = new List<string>();
            var warnings = new List<int>();
            schedule.RouteChanged += (w, open) => changes.Add(open ? "open" : "closed");
            schedule.RouteNearing += (w, left) => warnings.Add(left);
            Assert.IsFalse(schedule.IsOpen(road), "closed before the first wave");
            Assert.IsTrue(schedule.IsOpen(0), "a road without a window is open");
            Assert.AreEqual(0, schedule.PathFor(road), "a spawn written for the closed road takes the main road");
            Assert.IsFalse(schedule.IsOpenOn(road, 16), "a wave ahead can be asked");
            Assert.IsTrue(schedule.IsOpenOn(road, 17));
            Assert.IsTrue(schedule.IsOpenOn(0, 1), "a road without a window is open on every wave");

            for (int wave = 1; wave <= 16; wave++)
            {
                schedule.BeginWave(wave);
                Assert.IsFalse(schedule.IsOpen(road), $"wave {wave}");
            }

            Assert.AreEqual(0, changes.Count);
            Assert.AreEqual(3, warnings.Count, "waves 14, 15 and 16 warn");
            Assert.AreEqual(3, warnings[0]);
            Assert.AreEqual(1, warnings[2]);
            Assert.AreEqual(0f, schedule.Nearness(window, 13), 0.001f);
            Assert.AreEqual(1f / 3f, schedule.Nearness(window, 14), 0.001f);
            Assert.AreEqual(1f, schedule.Nearness(window, 16), 0.001f);

            schedule.BeginWave(17);
            Assert.IsTrue(schedule.IsOpen(road));
            Assert.AreEqual(road, schedule.PathFor(road));
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual("open", changes[0]);
            schedule.BeginWave(18);
            Assert.AreEqual(1, changes.Count, "it stays open");
            Assert.AreEqual(3, warnings.Count);
            Object.DestroyImmediate(hard);
            Object.DestroyImmediate(medium);
        }

        [Test]
        public void ARoadThatCloses_SendsNothingFromItsWaveOn()
        {
            const int road = 3;
            var window = new RouteWindow(road, 0, 35, warnWaves: 8);
            var schedule = new RouteSchedule(new[] { window }, null, 4);
            int closed = 0;
            int firstWarning = 0;
            schedule.RouteChanged += (w, open) => closed += open ? 0 : 1;
            schedule.RouteNearing += (w, left) => firstWarning = firstWarning == 0 ? left : firstWarning;
            Assert.IsTrue(schedule.IsOpen(road));
            for (int wave = 1; wave <= 34; wave++)
            {
                schedule.BeginWave(wave);
                Assert.IsTrue(schedule.IsOpen(road), $"wave {wave}");
            }

            Assert.AreEqual(8, firstWarning, "the span groans eight waves ahead");
            schedule.BeginWave(35);
            Assert.IsFalse(schedule.IsOpen(road));
            Assert.AreEqual(1, closed);
            schedule.BeginWave(50);
            Assert.IsFalse(schedule.IsOpen(road));
            Assert.AreEqual(1, closed);
            Assert.AreEqual(0, window.NextChange(35, null), "nothing more to come");
        }

        [Test]
        public void AWindow_ThatClosesBeforeItOpens_IsRefused_AndALevelWithoutWindowsIsAllOpen()
        {
            Assert.IsNotNull(new RouteWindow(3, 10, 6).Problem());
            Assert.IsNull(new RouteWindow(3, 10, 20).Problem());
            var none = new RouteSchedule(null, null, 4);
            Assert.IsFalse(none.Any);
            none.BeginWave(1);
            Assert.IsTrue(none.IsOpen(3));
            Assert.AreEqual(3, none.PathFor(3));
            // A window on a path the level has not is ignored, not an exception in the middle of a wave.
            var stray = new RouteSchedule(new[] { new RouteWindow(9, 5, 0) }, null, 4);
            stray.BeginWave(1);
            Assert.IsTrue(stray.IsOpen(9));
        }

        [Test]
        public void ASpawnForAClosedRoad_NeverTakesAClosedRoad()
        {
            // The main road itself is the one that opens late: the old guard fell back onto it.
            var firstClosed = new RouteSchedule(new[] { new RouteWindow(0, 5, 0) }, null, 5, new[] { 0, 3 });
            Assert.IsFalse(firstClosed.IsOpen(0));
            Assert.AreEqual(3, firstClosed.PathFor(0), "the first main road that is open");
            Assert.AreEqual(3, firstClosed.PathFor(3));
            firstClosed.BeginWave(5);
            Assert.AreEqual(0, firstClosed.PathFor(0));

            // Three fronts, two of them closed: the third takes what was written for either.
            var twoClosed = new RouteSchedule(new[] { new RouteWindow(0, 9, 0), new RouteWindow(3, 0, 4) }, null, 5, new[] { 0, 3, 4 });
            twoClosed.BeginWave(4);
            Assert.AreEqual(4, twoClosed.PathFor(0));
            Assert.AreEqual(4, twoClosed.PathFor(3));

            // No road open at all (the validator refuses such a level): the guard names none, never a closed one.
            var allClosed = new RouteSchedule(new[] { new RouteWindow(0, 9, 0), new RouteWindow(3, 9, 0) }, null, 4, new[] { 0, 3 });
            Assert.AreEqual(RouteSchedule.NoRoad, allClosed.PathFor(0));
            Assert.AreEqual(RouteSchedule.NoRoad, allClosed.PathFor(3));
            Assert.AreEqual(1, allClosed.PathFor(1), "a path without a window (a flight route) is its own");
        }

        [Test]
        public void ASupplyDrop_InTheLastTwoWaves_IsRefused()
        {
            var grid = new GridMap(new Vector2Int(16, 10), 1f);
            var cell = new Vector2Int(3, 3);
            Assert.IsNull(LevelEvent.SupplyDrop(10, cell, 120, 40).Problem(12, grid), "the third wave from the end still takes one");
            Assert.IsNotNull(LevelEvent.SupplyDrop(11, cell, 120, 40).Problem(12, grid));
            Assert.IsNotNull(LevelEvent.SupplyDrop(12, cell, 120, 40).Problem(12, grid));
            Assert.IsNotNull(new LevelEvent(LevelEventKind.SupplyDrop, 6, 0, new[] { cell }, amount: 50f).Problem(12, grid), "an open end runs to the last wave");
            Assert.IsNull(new LevelEvent(LevelEventKind.SupplyDrop, 6, 10, new[] { cell }, amount: 50f).Problem(12, grid));
        }

        [Test]
        public void APodInFlight_IsPaidOutWhenTheLevelIsWon_AndLostWithALostLevel()
        {
            LevelEvent drop = LevelEvent.SupplyDrop(5, new Vector2Int(4, 4), 120, 40, delay: 4f, seconds: 5f);
            foreach (float flown in new[] { 0f, 2f, 6f })
            {
                var schedule = new LevelEventSchedule(new[] { drop, LevelEvent.Quake(5, delay: 100f) });
                int pods = 0;
                int others = 0;
                schedule.Landed += (e, at) =>
                {
                    pods += e.Kind == LevelEventKind.SupplyDrop ? 1 : 0;
                    others += e.Kind == LevelEventKind.SupplyDrop ? 0 : 1;
                };
                schedule.BeginWave(5);
                schedule.EndWave(5);
                Run(schedule, flown);
                schedule.End(won: true);
                Assert.AreEqual(1, pods, $"won {flown} s after the wave was out: the pod lands, marked or not");
                Assert.AreEqual(0, others, "a quake still on its clock is dropped");
                Run(schedule, 30f);
                Assert.AreEqual(1, pods, "and it lands once");
            }

            var lost = new LevelEventSchedule(new[] { drop });
            int landed = 0;
            lost.Landed += (e, at) => landed++;
            lost.BeginWave(5);
            lost.EndWave(5);
            Run(lost, 6f);
            lost.End();
            Run(lost, 30f);
            Assert.AreEqual(0, landed, "a lost level pays no pod");
        }

        /// <summary>
        /// The event kinds a level may name today that the schedule gives no behaviour: none since S5 M1 gave
        /// <see cref="LevelEventKind.BossCameo"/> its row (Gravemaw's cameo on level 20, wave
        /// <c>LevelSpecs.DrillCameoWave</c>). A new kind without behaviour is named here, dated, or the test below fails.
        /// </summary>
        private static readonly LevelEventKind[] KnownPendingKinds = { };

        // S5 M1: levels 11 to 20 are written but not in the campaign yet (LevelSpecs.CrystalDrafted); their events are
        // held sound with the campaign's.
        private static IEnumerable<CampaignLevelSpec> EverySpec()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                yield return spec;
            }

            foreach (CampaignLevelSpec spec in LevelSpecs.CrystalDrafted)
            {
                yield return spec;
            }
        }

        [Test]
        public void ABossCameo_IsMarkedOnItsCell_ThenSurfaces_AndIsDroppedWithTheLevel()
        {
            var cell = new Vector2Int(24, 16);
            LevelEvent cameo = LevelEvent.BossCameo(33, cell, delay: 8f, telegraph: 6f, exposed: 2.5f);
            Assert.IsTrue(LevelEventSchedule.HasBehaviour(LevelEventKind.BossCameo));
            Assert.IsNull(cameo.Problem(60, new GridMap(new Vector2Int(40, 24), 1f)));
            Assert.IsNotNull(new LevelEvent(LevelEventKind.BossCameo, 33, 33).Problem(60, new GridMap(new Vector2Int(40, 24), 1f)), "a cameo names its cell");
            Assert.AreEqual(2.5f, cameo.Exposed, 1e-4f);

            var schedule = new LevelEventSchedule(new[] { cameo });
            float telegraph = -1f;
            Vector2Int marked = LevelEvent.NoCell;
            int surfaced = 0;
            schedule.Marked += (e, at, seconds) => { marked = at; telegraph = seconds; };
            schedule.Landed += (e, at) => surfaced++;
            schedule.BeginWave(32);
            Run(schedule, 30f);
            Assert.AreEqual(-1f, telegraph, "nothing on another wave");
            schedule.BeginWave(33);
            Run(schedule, 7.5f);
            Assert.AreEqual(-1f, telegraph, "not before its delay");
            Run(schedule, 1f);
            Assert.AreEqual(6f, telegraph, 1e-4f, "the mark carries the telegraph");
            Assert.AreEqual(cell, marked);
            Assert.AreEqual(0, surfaced);
            Run(schedule, 6.5f);
            Assert.AreEqual(1, surfaced, "it surfaces once, after the telegraph");

            var cut = new LevelEventSchedule(new[] { cameo });
            int late = 0;
            cut.Landed += (e, at) => late++;
            cut.BeginWave(33);
            Run(cut, 9f);
            cut.End(true);
            Run(cut, 30f);
            Assert.AreEqual(0, late, "a level that is over shows no cameo");
        }

        [Test]
        public void EventsOfEverySpec_AreSound_AndOnlyTheKnownKindsWaitForBehaviour()
        {
            var pending = new List<LevelEventKind>();
            foreach (CampaignLevelSpec spec in EverySpec())
            {
                var grid = new GridMap(new Vector2Int(spec.Layout.Width, spec.Layout.Height), 1f);
                foreach (LevelEvent levelEvent in spec.Events)
                {
                    Assert.IsNull(levelEvent.Problem(spec.Waves.Waves, grid), $"{spec.Key} {levelEvent.Kind}");
                }

                LevelEventSchedule.Pending(spec.Events, pending);
            }

            Assert.AreEqual(KnownPendingKinds.Length, pending.Count, "event kinds in use without behaviour: " + string.Join(", ", pending));
            for (int i = 0; i < KnownPendingKinds.Length; i++)
            {
                Assert.AreEqual(KnownPendingKinds[i], pending[i]);
            }

            foreach (LevelEventKind kind in new[] { LevelEventKind.Lightning, LevelEventKind.Surge, LevelEventKind.Whiteout, LevelEventKind.SupplyDrop, LevelEventKind.Quake, LevelEventKind.BossCameo })
            {
                Assert.IsTrue(LevelEventSchedule.HasBehaviour(kind), kind.ToString());
            }
        }

        private static void Run(LevelEventSchedule schedule, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                schedule.Tick(Step);
            }
        }
    }
}
