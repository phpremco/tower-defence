using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.PathObjects;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The rollers of S5 3.5 and 3.6 in their pure classes: the R.A.T.'s drive (inert during the drop, never past the
    /// leader at or ahead of it on its own road, for no longer than its escort time, parked at the road's end as a
    /// turret, then used up), its gun (the creature nearest its goal, on its own rhythm, credited to the object), what
    /// the pair is worth per coin against a slow and a fast file, and the Lava Ball's pass through a file of larvae. The numbers are the spec's first values. No assets, no scene;
    /// <c>PathObject</c>'s own wiring is held in <c>RollerPathObjectEditorTests</c>.
    /// </summary>
    public sealed class RollerTests
    {
        // The R.A.T.'s first numbers (spec 3.6).
        private const float RatSpeed = 2f;
        private const float RatPaceRange = 2.5f;
        private const float RatParkSeconds = 20f;
        private const float RatDropSeconds = 2.5f;

        // First value (review H3, 2026-11-28): as long as it parks. In all it may be held back by a leader this long.
        private const float RatEscortSeconds = 20f;

        // The spec's 30 made an escorted slow file a better buy than a gun; 10 was accepted on 2026-11-28 (S5_decisions).
        private const float RatRam = 10f;
        private const float RatRamOfTheSpec = 30f;
        private const float RatRadius = 1.1f;
        private const float RatShot = 8f;
        private const float RatShotInterval = 0.3f;
        private const float RatShotRange = 3f;
        private const int RatCost = 110;

        private static readonly DamageProfile Bullet = new DamageProfile(0.2f, 0.2f);

        // ---- the drive ------------------------------------------------------------------------------------------------

        [Test]
        public void DuringTheDrop_ItDoesNotMove_ThenItIsDeployedOnce()
        {
            var drive = new RollerDrive();
            int deployed = 0;
            drive.Deployed += () => deployed++;
            drive.Reset(RatDropSeconds, RatParkSeconds, RatEscortSeconds);

            float moved = 0f;
            for (int i = 0; i < 24; i++)
            {
                moved += drive.Advance(0.1f, RatSpeed, 50f, RollerDrive.NoLeader);
            }

            Assert.AreEqual(0f, moved, 0f, "2.4 s in: still in the carrier's claws");
            Assert.IsTrue(drive.IsDropping);
            Assert.AreEqual(0, deployed);

            drive.Advance(0.2f, RatSpeed, 50f, RollerDrive.NoLeader);
            Assert.IsFalse(drive.IsDropping);
            Assert.AreEqual(1, deployed);
            Assert.AreEqual(0.2f, drive.Advance(0.1f, RatSpeed, 50f, RollerDrive.NoLeader), 1e-5f, "then it drives at its speed");
            Assert.AreEqual(1, deployed);
        }

        [Test]
        public void WithNothingNear_ItDrivesAtFullSpeed()
        {
            Assert.AreEqual(0.4f, RollerDrive.PacedStep(0.4f, 30f, RollerDrive.NoLeader), 0f);
        }

        [Test]
        public void ItNeverPassesALeaderAhead_AndNothingBehindItHoldsIt()
        {
            Assert.AreEqual(0.4f, RollerDrive.PacedStep(0.4f, 30f, 28f), 0f, "two cells behind: it closes at full speed");
            Assert.AreEqual(0.1f, RollerDrive.PacedStep(0.4f, 30f, 29.9f), 1e-5f, "it stops level with the leader");
            Assert.AreEqual(0f, RollerDrive.PacedStep(0.4f, 30f, 30f), 0f, "level: it moves as the leader moves");
            Assert.AreEqual(0f, RollerDrive.PacedStep(0.4f, 30f, 30.01f), 0f, "level within a rounding error is still level");
            // Review H3: only what is at or ahead of it may hold it. Dropped a cell past a gate, the creatures biting
            // that gate are behind it: it drives on instead of standing there as a turret.
            Assert.AreEqual(0.4f, RollerDrive.PacedStep(0.4f, 30f, 31f), 0f, "a creature behind it is no leader");
            Assert.AreEqual(0.4f, RollerDrive.PacedStep(0.4f, 30f, 30f + 2f * RollerDrive.LevelTolerance), 0f);
        }

        [Test]
        public void ALeaderHeldAtAGate_HoldsItForItsEscortTime_ThenItDrivesOn()
        {
            // Review H3: level with a creature that stands at a gate for two minutes. It keeps it company for its
            // escort time and no longer; then it drives through to the base, parks and is used up.
            var drive = new RollerDrive();
            int spent = 0;
            drive.EscortSpent += () => spent++;
            drive.Reset(0f, RatParkSeconds, RatEscortSeconds);
            float toGoal = 30f;
            float held = 0f;
            float seconds = 0f;
            for (int i = 0; i < 1200 && !drive.IsExpired; i++)
            {
                float moved = drive.Advance(0.1f, RatSpeed, toGoal, 30f);
                held += !drive.IsParked && moved <= 0f ? 0.1f : 0f;
                toGoal = Mathf.Max(0f, toGoal - moved);
                if (toGoal <= 0f)
                {
                    drive.Arrive();
                }

                seconds += 0.1f;
            }

            Assert.AreEqual(RatEscortSeconds, held, 0.11f, "it stands with the leader for its escort time");
            Assert.AreEqual(1, spent, "the view is told once");
            Assert.IsTrue(drive.IsExpired, "120 s at a gate: it has long driven on, parked and gone");
            Assert.AreEqual(RatEscortSeconds + 30f / RatSpeed + RatParkSeconds, seconds, 0.5f, "its life is its escort, its road and its park time");
        }

        [Test]
        public void ClosingOnALeader_CostsNoEscortTime_OnlyBeingHeldBackDoes()
        {
            var drive = new RollerDrive();
            drive.Reset(0f, 0f, RatEscortSeconds);
            drive.Advance(0.1f, RatSpeed, 30f, 20f);
            Assert.AreEqual(RatEscortSeconds, drive.EscortRemaining, 0f, "ten cells behind, at full speed: nothing spent");
            drive.Advance(0.1f, RatSpeed, 30f, 29.95f);
            Assert.AreEqual(RatEscortSeconds - 0.1f, drive.EscortRemaining, 1e-4f, "held back: that step is escort time");
        }

        [Test]
        public void ARollerWithoutAnEscortTime_KeepsNobodysPace()
        {
            var drive = new RollerDrive();
            drive.Reset(0f, 0f, 0f);
            Assert.AreEqual(0.2f, drive.Advance(0.1f, RatSpeed, 30f, 30f), 1e-5f, "no budget, no escort: never a wait without an end");
        }

        // ---- its own road (review M1) --------------------------------------------------------------------------------

        // A road with a corner: twenty cells east, then ten north.
        private static readonly Vector3[] Corner = { new Vector3(0f, 0f, 0f), new Vector3(20f, 0f, 0f), new Vector3(20f, 0f, 10f) };

        [Test]
        public void TheRoad_MeasuresACreatureOnItsOwnLine()
        {
            var road = new RollerRoad();
            road.Reset(Corner);
            Assert.AreEqual(30f, road.Length, 1e-4f);
            Assert.AreEqual(25f, road.ToGoal(new Vector3(5f, 0f, 0.4f), out float off), 1e-4f, "five cells in, in the second row");
            Assert.AreEqual(0.4f, off, 1e-4f);
            Assert.AreEqual(4f, road.ToGoal(new Vector3(20f, 3f, 6f), out off), 1e-4f, "past the corner; height does not count");
            Assert.AreEqual(0f, off, 1e-4f);
        }

        [Test]
        public void TheLeader_IsTheForemostCreatureInItsLane_WhateverThatCreaturesOwnRouteSays()
        {
            var road = new RollerRoad();
            road.Reset(Corner);
            var near = new List<ITargetable>
            {
                // On the roller's road, six and eight cells in. Their own DistanceToGoal is that of another, longer
                // route (a nest's spur that joined here): by it both would read as "behind" a roller at five cells.
                new Walker(8f, 90f, 100f),
                new Walker(6f, 92f, 100f),
                // On another road that passes two cells beside this one, with a short route of its own: by its own
                // DistanceToGoal it would be the leader, far ahead.
                new Walker(7f, 3f, 100f) { Z = 2f },
            };

            Assert.AreEqual(22f, road.LeaderToGoal(near, RatRadius), 1e-4f, "the creature eight cells in, on this road's own length");
            near.RemoveRange(0, 2);
            Assert.IsTrue(float.IsNegativeInfinity(road.LeaderToGoal(near, RatRadius)), "what walks another road never holds it: no leader");
        }

        [Test]
        public void ARollerWithoutAParkTime_IsUsedUpAtTheRoadsEnd_AsEveryRollerWas()
        {
            var lavaBall = new RollerDrive();
            int parked = 0;
            lavaBall.Parked += () => parked++;
            lavaBall.Reset(0f, 0f, 0f);
            Assert.IsFalse(lavaBall.IsDropping, "no drop: it works at once");
            Assert.AreEqual(0.22f, lavaBall.Advance(0.1f, 2.2f, 10f, RollerDrive.NoLeader), 1e-5f);
            lavaBall.Arrive();
            Assert.IsTrue(lavaBall.IsExpired);
            Assert.IsFalse(lavaBall.IsParked);
            Assert.AreEqual(0, parked);
        }

        [Test]
        public void AtTheRoadsEnd_ItParksForItsTime_ThenItIsUsedUp()
        {
            var drive = new RollerDrive();
            int parked = 0;
            drive.Parked += () => parked++;
            drive.Reset(0f, RatParkSeconds, RatEscortSeconds);
            drive.Arrive();
            drive.Arrive();
            Assert.IsTrue(drive.IsParked);
            Assert.AreEqual(1, parked, "it parks once");

            for (int i = 0; i < 199; i++)
            {
                Assert.AreEqual(0f, drive.Advance(0.1f, RatSpeed, 0f, 5f), 0f, "parked: it stands");
            }

            Assert.IsFalse(drive.IsExpired, "19.9 s: still a turret");
            drive.Advance(0.2f, RatSpeed, 0f, 5f);
            Assert.IsTrue(drive.IsExpired);
        }

        [Test]
        public void AReusedDrive_StartsClean()
        {
            var drive = new RollerDrive();
            drive.Reset(0f, 5f, 1f);
            drive.Advance(2f, RatSpeed, 10f, 10f);
            Assert.AreEqual(0f, drive.EscortRemaining, 0f);
            drive.Arrive();
            drive.Advance(10f, RatSpeed, 0f, RollerDrive.NoLeader);
            Assert.IsTrue(drive.IsExpired);
            drive.Reset(1f, 5f, 3f);
            Assert.AreEqual(3f, drive.EscortRemaining, 0f, "a new escort time with the new life");
            Assert.IsFalse(drive.IsExpired);
            Assert.IsFalse(drive.IsParked);
            Assert.IsTrue(drive.IsDropping);
        }

        // ---- the gun ----------------------------------------------------------------------------------------------------

        [Test]
        public void TheGun_ShootsTheCreatureNearestItsGoalInRange_OnItsOwnRhythm()
        {
            var registry = new TargetRegistry();
            var leader = new Walker(2f, 5f, 100f);
            var behind = new Walker(-1f, 8f, 100f);
            var far = new Walker(9f, 1f, 100f);
            registry.Add(behind);
            registry.Add(leader);
            registry.Add(far);
            var gun = new RollerGun();
            object rat = new object();
            var shots = new List<Vector3>();
            gun.Fired += shots.Add;

            int fired = 0;
            for (int i = 0; i < 30; i++)
            {
                fired += gun.Tick(0.1f, Vector3.zero, registry, RatShot, RatShotInterval, RatShotRange, TargetLayers.Ground, Bullet, rat);
            }

            // Three seconds at one shot every 0.3 s, the first one free: ten or eleven with the rounding of the step.
            Assert.GreaterOrEqual(fired, 10);
            Assert.LessOrEqual(fired, 11);
            Assert.AreEqual(fired * RatShot, 100f - leader.Health.Current, 1e-3f, "all of it on the leader");
            Assert.AreEqual(100f, behind.Health.Current, 0f);
            Assert.AreEqual(100f, far.Health.Current, 0f, "out of range is out of range, however near its goal");
            Assert.AreSame(rat, leader.LastSource, "credited to the object, as its ram is");
            Assert.IsFalse(leader.LastSplash, "an aimed shot");
            Assert.AreEqual(fired, shots.Count);
        }

        [TestCase(0.02f)]
        [TestCase(0.1f)]
        [TestCase(0.5f)]
        public void TheGunsFire_DoesNotDependOnTheFrameLength(float step)
        {
            var registry = new TargetRegistry();
            var target = new Walker(1f, 5f, 100000f);
            registry.Add(target);
            var gun = new RollerGun();
            int fired = 0;
            int steps = Mathf.RoundToInt(30f / step);
            for (int i = 0; i < steps; i++)
            {
                fired += gun.Tick(step, Vector3.zero, registry, RatShot, RatShotInterval, RatShotRange, TargetLayers.Ground, Bullet, null);
            }

            Assert.AreEqual(100f, fired, 2f, "thirty seconds at 0.3 s a shot");
        }

        [Test]
        public void WithNothingInRange_NoShotIsBanked()
        {
            var registry = new TargetRegistry();
            var gun = new RollerGun();
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(0, gun.Tick(0.1f, Vector3.zero, registry, RatShot, RatShotInterval, RatShotRange, TargetLayers.Ground, Bullet, null));
            }

            registry.Add(new Walker(1f, 5f, 100f));
            Assert.AreEqual(1, gun.Tick(0.1f, Vector3.zero, registry, RatShot, RatShotInterval, RatShotRange, TargetLayers.Ground, Bullet, null), "one shot, not ten seconds' worth");
        }

        [Test]
        public void ARollerWithoutAGun_NeverFires()
        {
            var registry = new TargetRegistry();
            registry.Add(new Walker(1f, 5f, 100f));
            Assert.AreEqual(0, new RollerGun().Tick(1f, Vector3.zero, registry, 0f, 0f, 0f, TargetLayers.Ground, Bullet, null));
        }

        // ---- worth per coin: the R.A.T. against a file ----------------------------------------------------------------------

        /// <summary>
        /// Plays a R.A.T. dropped behind a file on a straight road: the creatures walk, the drive paces, ram and gun
        /// land as <c>PathObject.UpdateRoller</c> lands them. Returns the damage it did in its whole life.
        /// </summary>
        private static float PlayRat(int count, float body, float speed, float spacing, float road, out int kills, out float escortSeconds, float ram = RatRam, float shot = RatShot, float escort = RatEscortSeconds)
        {
            const float step = 0.1f;
            var line = new RollerRoad();
            line.Reset(new[] { Vector3.zero, new Vector3(road, 0f, 0f) });
            var near = new List<ITargetable>();
            var registry = new TargetRegistry();
            var file = new List<Walker>();
            for (int i = 0; i < count; i++)
            {
                // The file's head starts ten cells down the road, the rest behind it.
                var walker = new Walker(10f - i * spacing, road - (10f - i * spacing), body) { Speed = speed };
                file.Add(walker);
                registry.Add(walker);
            }

            var drive = new RollerDrive();
            var gun = new RollerGun();
            drive.Reset(RatDropSeconds, RatParkSeconds, escort);
            float x = 0f;
            float dealt = 0f;
            kills = 0;
            escortSeconds = 0f;
            var touched = new List<ITargetable>();
            for (int tick = 0; tick < 6000 && !drive.IsExpired; tick++)
            {
                foreach (Walker walker in file)
                {
                    walker.Walk(step, road, registry);
                }

                float leader = RollerDrive.NoLeader;
                if (!drive.IsDropping && !drive.IsParked && drive.EscortRemaining > 0f)
                {
                    registry.FindInRadius(new Vector3(x, 0f, 0f), RatPaceRange, TargetLayers.Ground, near);
                    leader = line.LeaderToGoal(near, RatRadius);
                }

                bool wasParked = drive.IsParked;
                float moved = drive.Advance(step, RatSpeed, road - x, leader);
                if (drive.IsDropping)
                {
                    continue;
                }

                escortSeconds += !wasParked && moved < RatSpeed * step ? step : 0f;
                x = Mathf.Min(road, x + moved);
                if (x >= road)
                {
                    drive.Arrive();
                }

                float before = Total(file);
                registry.FindInRadius(new Vector3(x, 0f, 0f), RatRadius, TargetLayers.Ground, touched);
                foreach (ITargetable target in touched)
                {
                    target.TakeDamage(ram * step);
                }

                gun.Tick(step, new Vector3(x, 0f, 0f), registry, shot, RatShotInterval, RatShotRange, TargetLayers.Ground, Bullet, null);
                dealt += before - Total(file);
            }

            foreach (Walker walker in file)
            {
                kills += walker.Health.IsDead ? 1 : 0;
            }

            return dealt;
        }

        private static float Total(List<Walker> file)
        {
            float total = 0f;
            foreach (Walker walker in file)
            {
                total += walker.Health.Current;
            }

            return total;
        }

        [Test]
        public void TheRat_CatchesAFastLeak_ThatTheOldSpeedNeverReached()
        {
            // Six Skitters (11 body, 1.6 cells a second) a long way ahead: at 1.1 a roller never reached one.
            float dealt = PlayRat(6, 11f, 1.6f, 0.5f, 60f, out int kills, out _);
            Assert.Greater(kills, 0, "at 2.0 it closes on a Skitter and kills leakers");
            Assert.Greater(dealt, 0f);
            Assert.IsTrue(float.IsInfinity(RollerRule.ContactSeconds(RatRadius, 1.1f, 1.6f)), "the asset's old 1.1 catches no Skitter, Prowler, Roller or Fire Larva");
            Assert.IsFalse(float.IsInfinity(RollerRule.ContactSeconds(RatRadius, RatSpeed, 1.6f)));
        }

        [Test]
        public void TheRat_EscortsTheHeadOfASlowFile_InsteadOfDrivingThrough_ForItsEscortTime()
        {
            // Eight walkers at 0.7 it cannot kill: an unpaced roller at 2.0 would touch each for 2.2 / 1.3 = 1.7 s and be gone.
            PlayRat(8, 4000f, 0.7f, 1f, 60f, out _, out float escortSeconds);
            Assert.Greater(escortSeconds, 0.9f * RatEscortSeconds, "it keeps the leader's pace and rams and shoots it");
            Assert.LessOrEqual(escortSeconds, RatEscortSeconds + 0.2f, "and never for longer than its escort time");
        }

        [Test]
        public void WhenTheHeadOfTheFileDies_ItDrivesOn_WhatIsBehindItNeverHoldsIt()
        {
            // The head of a file of 400-body walkers dies under ram and gun within its escort time. The rest of the
            // file is behind it then, and only what is at or ahead of it may hold it: it drives on to the base.
            PlayRat(8, 400f, 0.7f, 1f, 60f, out int kills, out float escortSeconds);
            Assert.GreaterOrEqual(kills, 1, "the head of the leak is what it kills");
            Assert.Less(escortSeconds, RatEscortSeconds, "it did not wait for the next head");
        }

        // The worst case for "no better buy than a gun": a file too tough to kill, escorted down a long road, then twenty
        // seconds parked among them. Against it: the same coins of the cheapest gun (Pulse Rifle, 50 coins, 5 a shot every
        // 0.35 s, as the asset has it on 2026-11-27) firing for the combat rules' helper horizon of 120 s.
        private const float HorizonSeconds = 120f;
        private const float GunDamageOverHorizon = RatCost / 50f * (5f / 0.35f) * HorizonSeconds;

        // An escort without an end, as the first draft had it: the worst case the escort time now rules out.
        private const float EndlessEscort = 100000f;

        [Test]
        public void History_AtTheSpecsRamOf30_AnEndlessEscortOfASlowFile_WasABetterBuyThanAGun()
        {
            // Why the ram is 10 and the escort has a budget: pacing keeps the ram on the head of a slow file, and
            // without a limit one R.A.T. at ram 30 did about 6350 to such a file against the gun's 3770.
            float slow = PlayRat(8, 4000f, 0.7f, 1f, 60f, out _, out _, RatRamOfTheSpec, RatShot, EndlessEscort);
            Assert.Greater(slow, GunDamageOverHorizon, "ram 30, shot 8, 110 coins, no escort limit: over the rule on a slow file");
        }

        [Test]
        public void WithItsAcceptedNumbers_ItIsNoBetterBuyThanAGun_AndNoToy()
        {
            float slow = PlayRat(8, 4000f, 0.7f, 1f, 60f, out _, out _);
            float fast = PlayRat(12, 4000f, 1.5f, 0.6f, 60f, out _, out _);
            Assert.Less(slow, GunDamageOverHorizon, "a slow file: its whole life is worth less than the gun's two minutes");
            Assert.Less(fast, GunDamageOverHorizon, "a fast file");
            Assert.Greater(slow, 0.25f * GunDamageOverHorizon, "and it is not a toy either");
            Assert.Less(PlayRat(8, 4000f, 0.7f, 1f, 60f, out _, out _, RatRam, RatShot, EndlessEscort), GunDamageOverHorizon, "ram 10 held the rule even before the escort had a limit");
        }

        // ---- the Lava Ball -------------------------------------------------------------------------------------------------------

        [Test]
        public void TheLavaBall_TravelsWithTheCreatures_SoItTouchesEachForLong()
        {
            // 70 coins, 55 a second, speed 2.2, radius 0.9 (spec 3.5); a Fire Larva walks 1.3 and has a body of 24.
            float contact = RollerRule.ContactSeconds(0.9f, 2.2f, 1.3f);
            Assert.AreEqual(2f, contact, 1e-4f, "its width over the difference of the speeds, not their sum");
            Assert.Greater(RollerRule.PassDamage(55f, 0.9f, 2.2f, 1.3f), 24f, "fire creatures are not immune in C1: the pass kills a larva");
            Assert.IsTrue(float.IsInfinity(RollerRule.ContactSeconds(0.9f, 2.2f, 2.2f)), "what is as fast as the ball is never overtaken");
            Assert.AreEqual(0f, RollerRule.PassDamage(0f, 0.9f, 2.2f, 2.2f), 0f, "a roller without damage does none, however long the company (review L5: not NaN)");
            Assert.IsTrue(float.IsPositiveInfinity(RollerRule.PassDamage(55f, 0.9f, 2.2f, 2.2f)), "the caller caps what never ends");
        }

        [Test]
        public void OneBallThroughAFileOfThirtyLarvae_PaysForItself_NotForThree()
        {
            // The file of levels 17 and 18: thirty larvae 0.25 s apart (0.325 cells), the ball let go five cells behind
            // its tail with forty cells of road left (the Molten Stair's straight).
            int reached = RollerRule.Reached(30, 0.25f * 1.3f, 5f, 40f, 2.2f, 1.3f);
            Assert.AreEqual(30, reached, "the Stair is long enough for the whole file");
            int bounty = reached * 2;
            Assert.GreaterOrEqual(bounty, 70 * 0.8f, "about its own price back in kill money");
            Assert.Less(bounty, 70 * 3f, "and nowhere near three balls");

            Assert.Less(RollerRule.Reached(30, 0.325f, 5f, 12f, 2.2f, 1.3f), 2, "on a short stretch it reaches the tail and no more: where it is let go matters");
            Assert.AreEqual(0, RollerRule.Reached(30, 0.325f, 5f, 40f, 1.1f, 1.3f), "a roller slower than the file reaches nothing");
        }

        /// <summary>A creature on a straight road: it walks towards the goal and is taken off the field when it gets there or dies.</summary>
        private sealed class Walker : ITargetable, ISourcedTarget
        {
            private float _x;

            /// <summary>Cells beside the road it walks.</summary>
            public float Z;

            public Walker(float x, float toGoal, float body)
            {
                _x = x;
                DistanceToGoal = toGoal;
                Health = new Health(body);
            }

            public float Speed;
            public Health Health { get; }
            public object LastSource { get; private set; }
            public bool LastSplash { get; private set; }
            public bool Gone { get; private set; }
            public Vector3 Position => new Vector3(_x, 0f, Z);
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal { get; private set; }
            public bool IsAlive => !Health.IsDead && !Gone;

            public void Walk(float deltaTime, float road, TargetRegistry registry)
            {
                if (!IsAlive)
                {
                    return;
                }

                _x += Speed * deltaTime;
                DistanceToGoal = road - _x;
                if (DistanceToGoal <= 0f)
                {
                    Gone = true;
                    registry.Remove(this);
                }
            }

            public void TakeDamage(float amount) => TakeDamageFrom(amount, null, true);

            public void ApplySlow(float speedFactor, float seconds)
            {
            }

            public void TakeDamageFrom(float amount, object source, bool splash, float armourFactor = 1f)
            {
                LastSource = source;
                LastSplash = splash;
                Health.TakeDamage(amount, armourFactor);
            }
        }
    }
}
