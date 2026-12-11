using System.Collections;
using System.Collections.Generic;
using Game.Bosses;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (rulings 193, 194, 195): the Gravemaw's fight on level 20 Medium as this round builds it. A burrow plays
    /// live and is a lane switch: it comes up on the other road, among guns that shoot ground and never past a standing
    /// gate, and the place is marked a short moment before; back on a road it stood on it comes up where it left or
    /// further; with no gun on the other road a threshold is the roar and it stays; it leaves a standing gate for a lane
    /// switch; small packs come in on its road while it lives and flee into the ground, unpaid, when it dies; and the
    /// alarm shows no arrow at the road's entrance for a boss that comes up out of the ground.
    /// The real start (<see cref="RoundP2Field"/>), the escort killed once the boss stands. Only in a worker copy.
    /// </summary>
    public sealed class RoundB9FightTests
    {
        private const float Lethal = 1e9f;
        private const float UnderSecondThreshold = 0.495f;
        private const float AfterLanding = 3f;
        private const float WarnSlack = 0.6f;
        private const float SouthGunsAt = 8f;
        // Cells a stand may read behind the dive: the frame it is read in, not a rule.
        private const float LandingSlack = 0.25f;
        // The north road in cells: the gun it comes back to, in front of the first gate (27).
        private const float NorthGunAt = 21f;
        // Cells from gate 1 beyond which a post no longer guards it.
        private const float SpencerAwayFromGate = 4f;
        // TEST FIX (ruling 196): it now breaks out at the start of the north road (75 cells), further from the base than
        // the whole south road is long (61). Ruling 198 lets a dive land no further from the base than where it went
        // under, so the first place a dive can reach the south guns from lies this many cells into the north road: from
        // here the landing lies at most 5.5 cells into the south road, in reach of the gun at 8, and the way back to the
        // north road (14 to 20 cells further along it) still lies in front of its first gate.
        private const float DivesFrom = 13.5f;
        // Cells from a road's first cell within which a creature that comes in at the entrance is first seen.
        private const float EntranceWithin = 4f;
        // Cells between the marked hole and where its body is told to have come up: a throw puts the two apart.
        private const float MarkedWithin = 2.5f;

        private readonly RoundP2Field _f = new RoundP2Field();
        private RoundB9Field _b;

        private List<RoundP2FrameLog.Entry> Frames => _f.Log.Frames;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        [SetUp]
        public void CountProblems()
        {
            _f.CountProblems();
            _b = new RoundB9Field(_f);
        }

        [TearDown]
        public void CleanUp() => _f.CleanUp();

        // ---------------------------------------------------------------- helpers

        private IEnumerator ThroughTheEntrance()
        {
            yield return _f.Deploy();
            _f.Speed(2);
            yield return _f.UntilAsked(1);
            yield return _f.UntilLanded(1);
            yield return null;
            KillTheEscort();
        }

        // TEST FIX (rulings 196, 198): walks on from its break-out at the road's start to where a dive can land (DivesFrom).
        private IEnumerator UntilADiveCanLand() => _f.SkippingLinesUntil(
            () => _f.Brain.State == "Road" && !_f.Brain.Hidden && _b.BossLane(out float at) == 0 && at >= DivesFrom * _f.Cell, "the north road at " + DivesFrom + " cells");

        // TEST FIX (red in round B9b, rB10/results/spencerdiag.txt): Spencer guards gate 1 and the hits that wreck it reach him
        // first (300 -> 0 in the frame of the wreck). A player sends him to another post first, as RoundP2FightTests does
        // since ruling 187, so the wreck leaves him standing and his words count.
        private void WreckGateOneWithSpencerAway()
        {
            Tower gate = _f.Gates()[0];
            Commander hero = _f.Context.Hero;
            Assert.IsNotNull(hero, "no Spencer");
            Assert.IsFalse(hero.IsDown, "Spencer is down before the wreck");
            int away = -1;
            for (int i = 0; i < hero.PostCount && away < 0; i++)
            {
                if (RoundP2Field.Flat(hero.StandAt(i), gate.Position) > SpencerAwayFromGate * _f.Cell)
                {
                    away = i;
                }
            }

            Assert.GreaterOrEqual(away, 0, "no post away from gate 1");
            hero.MoveTo(away);
            RoundP2Field.Wreck(gate);
            Assert.IsFalse(hero.IsDown, "the wreck took Spencer down");
        }

        // The escort is gone, so only the boss (and later its support) can touch a gun or a gate.
        private void KillTheEscort()
        {
            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>())
            {
                if (enemy != _f.Boss && enemy.IsAlive)
                {
                    enemy.Health.TakeDamage(Lethal);
                }
            }
        }

        // Three guns that shoot ground beside the south road, where a dive from the north road's first stretch may land.
        private List<Tower> GunsOnTheSouthRoad()
        {
            var guns = new List<Tower>();
            for (int i = 0; i < 3; i++)
            {
                guns.Add(_b.PlantGroundGun(1, SouthGunsAt + 2f * i));
            }

            return guns;
        }

        private IEnumerator UntilWentUnder(int dives) =>
            _f.SkippingLinesUntil(() => _f.Brain.Record.WentUnder >= dives, "dive " + dives);

        private IEnumerator UntilOnARoad() => _f.SkippingLinesUntil(() => _f.Brain.State == "Road" && !_f.Brain.Hidden, "its road");

        // Every burrow from a frame on, from the frame it starts to dive to the frame it stands on a road again: live in
        // every frame, never under a scene, and no scene asked beyond the entrance's. (Between burrows another moment of
        // the level may hold the game; that is not the burrow's.)
        private void EveryBurrowIsLive(int from)
        {
            bool under = false;
            int burrows = 0;
            for (int i = from; i < Frames.Count; i++)
            {
                string state = Frames[i].State;
                if (!under && state == "Burrow")
                {
                    under = true;
                    burrows++;
                }
                else if (under && state == "Road")
                {
                    under = false;
                }

                if (!under)
                {
                    continue;
                }

                // TEST FIX (ruling 203; rB10/results/gatediag3.txt): a line of the level's dialogue player (Voss's scan of a
                // creature seen for the first time, a tip) holds the clock for the frame before the wait skips it. That hold
                // is the line's, not the burrow's, and where it falls depends on frame timing. Spencer's burrow bark is no
                // such line: it is a speech bubble (BossIntroDirector.Say) that never plays through the dialogue player, so
                // a bark that held the clock would still be caught here.
                if (!Frames[i].Line)
                {
                    Assert.Greater(Frames[i].Scale, 0f, $"frame {i}: the game's clock stood still");
                }

                Assert.IsFalse(Frames[i].Focus, $"frame {i}: a focus moment");
                Assert.IsFalse(Frames[i].InScene, $"frame {i}: the boss is in a scene");
                Assert.AreEqual(1, Frames[i].Asked, $"frame {i}: a scene beyond the entrance's");
            }

            Assert.Greater(burrows, 0, "no burrow in the log: this proves nothing");
        }

        // ---------------------------------------------------------------- the cases

        // Catches a burrow that holds the game, moves the camera, lands on its own road, lands where no gun can answer or
        // past a standing gate, or comes without a warning.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator ABurrow_PlaysLive_OnTheOtherRoad_AmongTheGuns_WarnedAShortMomentBefore()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            List<Tower> guns = GunsOnTheSouthRoad();
            Assert.AreEqual(0, _b.BossLane(out _), "it does not start on the north road");
            var warned = new List<(float Time, Vector3 At, float Seconds)>();
            var surfaced = new List<(float Time, Vector3 At)>();
            _f.Signature.SurfaceWarned += (at, seconds) => warned.Add((Time.time, at, seconds));
            _f.Signature.Surfaced += at => surfaced.Add((Time.time, at));
            var marker = Object.FindAnyObjectByType<BossMarkerView>();
            Assert.IsNotNull(marker, "no boss marker");
            yield return UntilADiveCanLand();
            int from = Frames.Count;
            Vector3 camera = _f.Pan.Focus;
            _f.LowerBarTo(RoundP2Field.UnderFirstThreshold);
            bool marked = false;
            Vector3 markedAt = Vector3.zero;
            yield return _f.SkippingLinesUntil(() =>
            {
                if (marker.MarksSurfacing)
                {
                    marked = true;
                    markedAt = marker.Target;
                }

                return _f.Brain.Record.WentUnder >= 1 && _f.Brain.State == "Road" && !_f.Brain.Hidden;
            }, "the first lane switch");
            yield return _b.WaitGameSeconds(AfterLanding);

            EveryBurrowIsLive(from);
            Assert.AreEqual(1, _f.Brain.Record.WentUnder);
            Assert.LessOrEqual(RoundP2Field.Flat(camera, _f.Pan.Focus), 1e-3f, "the camera was moved");
            int lane = _b.BossLane(out float progress);
            Assert.AreEqual(1, lane, "it did not come up on the other road");
            Assert.LessOrEqual(progress, _b.FirstGate(1) - _b.Clearance + 0.6f * _f.Cell + 0.55f * AfterLanding * _f.Cell, "past the south road's first gate");
            Assert.AreEqual(1, surfaced.Count, "it broke the ground once");
            int landedLane = _b.LaneOf(surfaced[0].At, out float landed);
            Assert.AreEqual(1, landedLane);
            Assert.LessOrEqual(landed, _b.FirstGate(1) - _b.Clearance + 2f * _f.Cell, "it broke out past the gate's clearance");
            Assert.GreaterOrEqual(_b.Answering(1, landed, guns), 1, "no gun that shoots ground answers where it came up");

            Assert.AreEqual(1, warned.Count, "one warning for one burrow");
            Assert.AreEqual(RoundB9Field.Rules.WarnSeconds, warned[0].Seconds, WarnSlack, "the warning's length");
            Assert.AreEqual(warned[0].Seconds, surfaced[0].Time - warned[0].Time, WarnSlack, "it broke out when the warning said");
            Assert.LessOrEqual(RoundP2Field.Flat(warned[0].At, surfaced[0].At), MarkedWithin * _f.Cell, "it came up somewhere else than marked");
            Assert.IsTrue(marked, "the marker never pointed at the place");
            Assert.LessOrEqual(RoundP2Field.Flat(markedAt, warned[0].At), 1e-2f, "the marker pointed somewhere else");
            Assert.IsFalse(marker.MarksSurfacing, "the marker still points at the hole");
            Assert.LessOrEqual(_f.Brain.Thrown.Count, 1);
            foreach (Tower thrown in _f.Brain.Thrown)
            {
                Assert.IsTrue(guns.Contains(thrown) && thrown.IsAlive, "it threw another gun, or wrecked it");
            }

            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a stay that never ends, a second dive that only comes at a threshold, a switch back to behind where it
        // left that road, further from the base than where it dived (ruling 198) or past a standing gate, and the burrow
        // line said at every burrow.
        // REWRITTEN (ruling 198; the red of round B9 was the set-up, rB10/results/staydiag_finding.txt): the stay is put
        // on its lane clock the moment it stands on the south road, because with dives that only go forward the way back
        // in front of the north road's first gate exists only in its first cells there; left to walk for the stay's 40
        // seconds it is past them, and then the rule rightly gives no dive.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator AfterItsStay_ItSwitchesBack_ForwardOnly_AndSpencerSaysTheLineOnce()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            List<Tower> guns = GunsOnTheSouthRoad();
            // The guns it comes back to stand ahead of where it will leave the north road. The north road's first gate is
            // down (as it is by the time a stay matters in a real fight), so the way back is not cut off by its clearance.
            WreckGateOneWithSpencerAway();
            Tower north = _b.PlantGroundGun(0, NorthGunAt);
            guns.Add(north);
            guns.Add(_b.PlantGroundGun(0, NorthGunAt + 2f));
            _b.LaneOf(north.Position, out float northAt);
            Assert.AreEqual(NorthGunAt, northAt / _f.Cell, 2f, "the north gun was built elsewhere: " + _b.WhyNoDive(guns));
            yield return RoundP2Field.Until(() => _f.Intro.Barks > 0, "the meeting's bark");
            yield return UntilADiveCanLand();
            int from = Frames.Count;
            _b.BossLane(out float left);
            var surfaced = new List<Vector3>();
            _f.Signature.Surfaced += surfaced.Add;
            _f.LowerBarTo(RoundP2Field.UnderFirstThreshold);
            yield return UntilWentUnder(1);
            yield return UntilOnARoad();
            Assert.AreEqual(1, _b.BossLane(out float south), "it did not switch to the south road: " + _b.WhyNoDive(guns));
            Assert.Greater(_f.Boss.Health.BarFraction, 0.5f, "the bar fell under the second threshold: the stay proves nothing");
            var clock = (LaneClock)RoundP2Field.Get(_f.Signature, "_laneClock");
            Assert.Less(clock.Stayed, RoundB9Field.Rules.StaySeconds, "its stay was already up: this proves nothing");
            float toBase = _b.Lanes[1].Road.Length - south;
            _b.Stayed(RoundB9Field.Rules.StaySeconds);
            // In game time, so a level that ends meanwhile cannot leave this waiting on a clock that stands still.
            float deadline = Time.time + 30f;
            yield return _f.SkippingLinesUntil(() => _f.Brain.Record.WentUnder >= 2 || Time.time >= deadline || _f.Context.Outcome != LevelOutcome.Running, "dive 2 or its deadline");
            if (_f.Brain.Record.WentUnder < 2)
            {
                Assert.Fail("no second dive: " + _b.WhyNoDive(guns));
            }

            Assert.Greater(_f.Boss.Health.BarFraction, 0.5f, "a threshold brought the second dive, not its stay");
            yield return UntilOnARoad();

            EveryBurrowIsLive(from);
            Assert.AreEqual(2, _f.Brain.Record.WentUnder);
            Assert.AreEqual(0, _b.BossLane(out _), "it did not come back to the north road");
            Assert.AreEqual(2, surfaced.Count, "it broke the ground once a dive");
            Assert.AreEqual(0, _b.LaneOf(surfaced[1], out float back));
            Assert.Less(left, NorthGunAt * _f.Cell, "it left the north road past the gun: this proves nothing");
            Assert.GreaterOrEqual(back, left - 2f * _f.Cell, "it came up behind where it left");
            Assert.LessOrEqual(_b.Lanes[0].Road.Length - back, toBase + 1f * _f.Cell, "ruling 198: it came up further from the base than where it stood");
            Assert.LessOrEqual(back, _b.Lanes[0].NextGateAfter(_b.FirstGate(0)) - _b.Clearance + 2f * _f.Cell, "past the north road's next standing gate");
            Assert.GreaterOrEqual(_b.Answering(0, back, guns), 1, "no gun that shoots ground answers where it came up");
            Assert.IsTrue(_f.Context.Hero != null && !_f.Context.Hero.IsDown, "Spencer is down: his words prove nothing");
            Assert.AreEqual(1, _b.Said(BossMoment.Burrow), "the burrow line: once a fight");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a dive to a road where only gates stand (ruling 194: a gate alone is never enough), and a stay that
        // carries it there later.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator WithNoGunOnTheOtherRoad_AThresholdIsTheRoar_AndItStays()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            // A sky gun never answers: it cannot hit the boss.
            _f.PlantGun(19f);
            yield return UntilADiveCanLand();
            int from = Frames.Count;
            _f.LowerBarTo(RoundP2Field.UnderFirstThreshold);
            yield return _f.SkippingLinesUntil(() => _f.Brain.Record.Burrows >= 1, "the burrow coming due");
            yield return _f.UntilState("Roar");
            yield return UntilOnARoad();
            yield return _b.WaitGameSeconds(RoundB9Field.Rules.StaySeconds + 10f);

            Assert.AreEqual(1, Frames[Frames.Count - 1].Asked, "a scene beyond the entrance's");
            Assert.AreEqual(1, _f.Brain.Record.Burrows, "a stay without a landing counts as no burrow");
            Assert.AreEqual(0, _f.Brain.Record.WentUnder, "it dived with nowhere to go");
            for (int i = from; i < Frames.Count; i++)
            {
                Assert.IsFalse(Frames[i].Hidden, $"frame {i}: it hid");
            }

            if (_f.Brain.State == "Road")
            {
                Assert.AreEqual(0, _b.BossLane(out _), "it left the north road");
            }

            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a boss that sits out a due lane switch on a standing gate, and one that dives back to in front of that
        // gate afterwards.
        // REWRITTEN second half (ruling 198): it used to dive back to in front of the gate it left. That place lies
        // further from the base than where it stands on the south road by then, so forward only there is no dive back.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator OnAStandingGate_ItLeavesForALaneSwitch_AndNeverDivesBackToInFrontOfIt()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            List<Tower> guns = GunsOnTheSouthRoad();
            guns.Add(_b.PlantGroundGun(1, SouthGunsAt + 6f));
            Tower gate = _f.Gates()[0];
            yield return _f.UntilState("OnGate");
            Assert.AreEqual(0, _f.Brain.Record.WentUnder, "it dived before the gate: this proves nothing");
            int from = Frames.Count;
            _f.LowerBarTo(RoundP2Field.UnderFirstThreshold);
            // TEST FIX (ruling 207): where it really dives, after its climb down, is kept to measure its landing against.
            float divedToGoal = float.NaN;
            yield return _f.SkippingLinesUntil(() =>
            {
                // The gate stands the whole time: what it does to the gate is put back.
                gate.Repair(gate.Health.Max);
                if (_f.Brain.Record.WentUnder == 0 && _b.BossLane(out float north) == 0)
                {
                    divedToGoal = _b.Lanes[0].Road.Length - north;
                }

                return _f.Brain.Record.WentUnder >= 1;
            }, "the dive off the gate");
            Assert.IsTrue(gate.IsAlive, "the gate fell: this proves nothing");
            yield return UntilOnARoad();
            Assert.AreEqual(1, _b.BossLane(out float south), "it did not switch to the south road");
            Assert.Less(divedToGoal, _b.Lanes[0].Road.Length - _f.GateProgress(gate), "it did not climb down past its gate before it dived: this proves nothing");
            Assert.LessOrEqual(_b.Lanes[1].Road.Length - south, divedToGoal + LandingSlack * _f.Cell, "it stands further from the base than where it dived");
            Assert.GreaterOrEqual(_b.Answering(1, south, guns), 1, "no gun answers where it stands");
            Tower north = _b.PlantGroundGun(0, (_f.GateProgress(gate) - _b.Clearance) / _f.Cell - 1f);
            _f.LowerBarTo(UnderSecondThreshold);
            float until = Time.time + RoundB9Field.Rules.MinStaySeconds + 15f;
            int hidden = 0;
            yield return _f.SkippingLinesUntil(() =>
            {
                gate.Repair(gate.Health.Max);
                hidden += _f.Brain.Hidden ? 1 : 0;
                return Time.time >= until || _f.Context.Outcome != LevelOutcome.Running;
            }, "its least stay and fifteen seconds more");

            EveryBurrowIsLive(from);
            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome, "the level ended: this proves nothing");
            Assert.AreEqual(1, _f.Brain.Record.WentUnder, "it dived back behind where it stood");
            Assert.AreEqual(0, hidden, "frames under the ground after it stood on the south road");
            Assert.AreEqual(1, _b.BossLane(out _), "it left the south road");
            Assert.IsTrue(gate.IsAlive && north.IsAlive);
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches the alarm's arrow at the road's entrance (or anywhere) while the boss is still under the ground on its
        // way in (ruling 195), and a marker that never picks the boss up once it stands.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheAlarm_ShowsNoArrow_UntilItHasBrokenOut_ThenTheMarkerFollowsIt()
        {
            yield return _f.Load(seen: true);
            bool surfaced = false;
            bool alarmed = false;
            int early = 0;
            _f.Context.BossSurfaced.Subscribe(at => surfaced = true);
            BossMarkerView marker = null;
            yield return _f.SkippingLinesUntil(() =>
            {
                marker = marker != null ? marker : Object.FindAnyObjectByType<BossMarkerView>();
                alarmed |= _f.Context.BossWave;
                if (!surfaced && marker != null && marker.Shown)
                {
                    early++;
                }

                return surfaced;
            }, "its break-out");
            Assert.IsTrue(alarmed, "no boss wave was told: this proves nothing");
            Assert.IsNotNull(marker, "no boss marker");
            Assert.AreEqual(0, early, "frames with the arrow up before it had broken out");
            yield return UntilOnARoad();
            yield return _f.SkippingLinesUntil(() => marker.Shown, "the marker on the boss");
            Assert.LessOrEqual(RoundP2Field.Flat(marker.Target, _f.Boss.transform.position), 0.5f * _f.Cell, "the marker is not on the boss");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches packs on the wrong road or not from its entrance, a pile-up past the cap, packs after its death, a pack
        // left walking (or paid for) once the boss is dead (ruling 195: it flees into the ground), and a win held up by it.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator SupportPacks_ComeInOnItsRoad_AndFleeUnpaidWhenItDies()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            BossSupport support = _f.Director.Support;
            BossSupportRow row = RoundP2Field.GravemawDefinition.Boss.Support.RowFor(_f.Context.Difficulty.name);
            Assert.IsNotNull(row, "no support row for this difficulty");
            Assert.AreEqual(0, support.PacksSent, "a pack before it stood on its road");
            var spawned = new List<Enemy>();
            var cameInAt = new List<float>();
            var lanes = new List<int>();
            // The support's own list is filled before this handler runs: only its creatures are kept.
            var theirs = (List<Enemy>)RoundP2Field.Get(support, "_alive");
            _f.Context.EnemySpawned.Subscribe(creature =>
            {
                if (!theirs.Contains(creature))
                {
                    return;
                }

                spawned.Add(creature);
                lanes.Add(_b.LaneOf(creature.transform.position, out float at));
                cameInAt.Add(at);
            });
            float stood = Time.time;
            int most = 0;
            var queued = (System.Collections.ICollection)RoundP2Field.Get(support, "_queue");
            yield return _f.SkippingLinesUntil(() =>
            {
                most = Mathf.Max(most, support.Alive);
                // REWRITTEN (the red of round B9 looked in the frame the second pack was called, before its file had come
                // in): two packs called and every creature of them sent.
                return support.PacksSent >= 2 && queued.Count == 0 && support.Alive >= 1;
            }, "two packs, every creature of them sent");
            Assert.GreaterOrEqual(Time.time - stood, row.FirstDelay - 1f);
            Assert.AreEqual(_b.PathOf(0), support.LastPath, "not on the road the boss is on");
            Assert.GreaterOrEqual(spawned.Count, row.Packs[0].Size + row.Packs[1].Size, "the two packs' creatures");
            Assert.LessOrEqual(most, row.MaxAlive - 1 + row.Packs[0].Size, "more support alive than the cap lets in");
            for (int i = 0; i < spawned.Count; i++)
            {
                Assert.IsFalse(spawned[i].Definition.IsBoss);
                Assert.AreEqual(0, lanes[i], "a creature off the boss's road");
                Assert.Less(cameInAt[i], EntranceWithin * _f.Cell, "it did not come in at the road's entrance");
            }

            // The boss dies while its pack walks: the pack flees into the ground, unpaid, and no longer holds up the win.
            int walking = support.Alive;
            Assert.Greater(walking, 0, "no support creature walks: this proves nothing");
            int packs = support.PacksSent;
            var fled = new List<Vector3>();
            _f.Context.BossSupportFled.Subscribe(fled.Add);
            float baseHealth = _f.Context.BaseHealth.Current;
            _f.Boss.Health.TakeDamage(Lethal);
            Assert.IsFalse(_f.Boss.IsAlive, "this must kill it");
            int money = _f.Context.Wallet.Money;
            // TEST FIX (red in round B12, rB12/results/holddiag.txt): since ruling 211 a gate it lies on holds the walkers, so
            // Spencer at gate 1 had killed the wave's own creatures; with the boss dead and its pack fled nothing walked, the
            // level was won in that frame and the game clock stood still. The half second is waited out unless the win comes first.
            float fledBy = Time.time + 0.5f;
            yield return _f.SkippingLinesUntil(() => Time.time >= fledBy || _f.Context.Outcome == LevelOutcome.Won, "half a game second or the win");
            Assert.AreEqual(0, support.Alive, "its support still walks");
            Assert.AreEqual(walking, support.Fled, "not every one of them fled");
            Assert.AreEqual(walking, fled.Count, "the field was not told of each");
            Assert.AreEqual(money, _f.Context.Wallet.Money, "a fled creature was paid for");
            Assert.AreEqual(baseHealth, _f.Context.BaseHealth.Current, "a fled creature bit the base");
            foreach (Enemy creature in spawned)
            {
                Assert.IsFalse(creature.IsAlive, "a support creature is still on the field");
            }

            // What the wave itself still has on the field is not the support's: it is killed, and the level is won.
            foreach (Enemy creature in Object.FindObjectsByType<Enemy>())
            {
                if (creature.IsAlive)
                {
                    creature.Health.TakeDamage(Lethal);
                }
            }

            yield return _f.SkippingLinesUntil(() => _f.Context.Outcome == LevelOutcome.Won, "the win");
            Assert.AreEqual(packs, support.PacksSent, "a pack came after its death");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a blow braced for before a dive that lands on the old gun from where it came up (P2's case, on a lane switch).
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator ABlowIsDropped_WhenItDives()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance();
            GunsOnTheSouthRoad();
            yield return _f.ToSpeed(1f);
            Tower gun = _f.PlantGun(17.5f);
            bool braced = false;
            int struck = 0;
            _f.Boss.Braced += (at, seconds) => braced = true;
            _f.Boss.GunStruck += s => struck += s == (object)gun ? 1 : 0;
            yield return _f.SkippingLinesUntil(() => braced, "braced at the gun");
            Assert.AreEqual(0, struck, "the blow already landed: this proves nothing");
            float health = gun.Health.Current;
            _f.LowerBarTo(RoundP2Field.UnderFirstThreshold);
            // Its least stay is over (a wait, not what this case is about).
            _b.Stayed(RoundB9Field.Rules.MinStaySeconds);
            yield return UntilWentUnder(1);
            yield return UntilOnARoad();
            yield return _b.WaitGameSeconds(AfterLanding);
            Assert.AreEqual(1, _f.Brain.Record.WentUnder, "it never dived");
            Assert.AreEqual(0, struck, "a blow landed on the old gun");
            Assert.AreEqual(health, gun.Health.Current, 1e-3f, "the old gun lost health");
        }
    }
}
