using System.Collections;
using System.Collections.Generic;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// Round B12 (ruling 211) on level 20, Medium, from the real start (<see cref="RoundP2Field"/>), the raid on the first
    /// wave and no guns: the Gravemaw lying on a gate wears it down at its data's share of its weight and blows, and the
    /// gate keeps holding the walkers behind it until it falls (Remco, 2026-12-09: Rollers rolled over a gate that still
    /// stood). Only in a worker copy.
    /// </summary>
    public sealed class RoundB12GateTests
    {
        private const string SkitterPath = "Assets/_Project/Data/Enemies/Skitter.asset";
        private const string RollerPath = "Assets/_Project/Data/Enemies/Roller.asset";
        private const int NorthRoadPath = 0;
        private const int SouthRoadPath = 3;
        // The quiet wave's one creature comes after everything the damage case looks at.
        private const float QuietSeconds = 110f;
        // Rollers down the boss's own road, from before it reaches its first gate until well after the gate has fallen.
        private const int Rollers = 14;
        private const float RollerEvery = 4f;
        private const float RollersFrom = 30f;
        // Game seconds on the gate that the wear is measured over: two of its straddle loops.
        private const float MeasureSeconds = 6.5f;
        // The wear comes in blows: the measure may be this many blows off the even rate.
        private const float BlowsOfSlack = 2f;
        // A walker held at a gate stands in front of its centre; this far past it (cells) it has gone through.
        private const float PastSlack = 0.25f;
        private const float WellPast = 1f;
        // TEST FIX (red by its own set-up, run pm1_b12gate): cells between its first gate and the post Spencer is sent to.
        private const float SpencerAwayFromGate = 4f;

        private readonly RoundP2Field _f = new RoundP2Field();
        private RoundB9Field _b;
        private readonly List<Enemy> _walkers = new List<Enemy>();

        private BossRaid Raid => _f.Director.Raid;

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

        private static WaveDefinition Wave(string enemyPath, int count, int path, float every, float delay)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(enemyPath);
            Assert.IsNotNull(enemy, enemyPath);
            return new WaveDefinition(new[]
            {
                new SpawnGroup { Enemy = enemy, Count = count, PathIndex = path, Source = SpawnSource.Gate, Interval = every, Delay = delay },
            });
        }

        private static void RaidOnTheFirstWave(SerializedObject level)
        {
            level.FindProperty("_bossRaid.Wave").intValue = 1;
            level.FindProperty("_bossRaid.PathIndex").intValue = NorthRoadPath;
        }

        // The level with the raid on its first wave, live, at the third speed; every walker that is not the boss is kept.
        private IEnumerator LoadTheRaid(WaveDefinition first)
        {
            _walkers.Clear();
            yield return _f.Load(RaidOnTheFirstWave, seen: true, before: new[] { first });
            _b.Reset();
            _f.Context.EnemySpawned.Subscribe(enemy =>
            {
                if (enemy.Definition.Boss == null && !enemy.Definition.Flies)
                {
                    _walkers.Add(enemy);
                }
            });
            yield return _f.Deploy();
            _f.Speed(2);
        }

        // Its entrance, its walk and its mount: it lies on its first gate. Hands back that gate.
        private IEnumerator OntoItsFirstGate(System.Action<Tower> found)
        {
            yield return _f.SkippingLinesUntil(() => Raid.Underway && _f.Boss != null, "the raid's boss");
            yield return _f.UntilAsked(1);
            yield return _f.UntilLanded(1);
            yield return _f.SkippingLinesUntil(() => _f.Brain.State == "OnGate" || _f.Context.Outcome != LevelOutcome.Running, "it lying on its first gate");
            Assert.AreEqual("OnGate", _f.Brain.State, "it never lay on a gate");
            Tower gate = null;
            foreach (Tower candidate in _f.Gates())
            {
                if (candidate.Burden > 0f)
                {
                    gate = candidate;
                }
            }

            Assert.IsNotNull(gate, "no gate of its road sags under it");
            Assert.IsTrue(gate.IsAlive, "the gate fell before it lay on it");
            found(gate);
        }

        // TEST FIX (red by its own set-up, run pm1_b12gate): Spencer guards gate 1 and takes his guard share (0.4) of every
        // hit on it, so the gate lost 0.6 of what the boss dealt. A player sends him to another post (Commander.MoveTo,
        // which lets go of the gate at once), as RoundP2FightTests and RoundB9FightTests do since ruling 187.
        private void SendSpencerAwayFromItsFirstGate()
        {
            Tower gate = _f.Gates()[0];
            Game.Hero.Commander hero = _f.Context.Hero;
            Assert.IsNotNull(hero, "no Spencer");
            int away = -1;
            for (int i = 0; i < hero.PostCount && away < 0; i++)
            {
                if (RoundP2Field.Flat(hero.StandAt(i), gate.Position) > SpencerAwayFromGate * _f.Cell)
                {
                    away = i;
                }
            }

            Assert.GreaterOrEqual(away, 0, "no post away from its first gate");
            hero.MoveTo(away);
        }

        private float RoadOf(Vector3 at, out int lane)
        {
            lane = _b.LaneOf(at, out float progress);
            return progress;
        }

        // The walker of the boss's road that is furthest along it, in road covered; minus one when none walks there.
        private float FurthestWalker(out Enemy who)
        {
            float furthest = -1f;
            who = null;
            foreach (Enemy walker in _walkers)
            {
                if (walker == null || !walker.isActiveAndEnabled || !walker.IsAlive)
                {
                    continue;
                }

                float progress = RoadOf(walker.Position, out int lane);
                if (lane == 0 && progress > furthest)
                {
                    furthest = progress;
                    who = walker;
                }
            }

            return furthest;
        }

        private int HeldAt(Tower gate)
        {
            int held = 0;
            foreach (Enemy walker in _walkers)
            {
                if (walker != null && walker.isActiveAndEnabled && walker.IsAlive && RoundP2Field.Flat(walker.Position, gate.Position) <= Enemy.BlockadeStopDistance)
                {
                    held++;
                }
            }

            return held;
        }

        // ---------------------------------------------------------------- the cases

        // Catches a Gravemaw that wears a gate down at its full strength (or at any rate but its data's share of its
        // weight and blows), which is what made a gate fall in a quarter of a minute.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator LyingOnAGate_ItWearsItDown_AtItsDatasShareOfItsWeightAndBlows()
        {
            yield return LoadTheRaid(Wave(SkitterPath, 1, SouthRoadPath, 1f, QuietSeconds));
            SendSpencerAwayFromItsFirstGate();
            Tower gate = null;
            yield return OntoItsFirstGate(found => gate = found);
            EnemyDefinition gravemaw = RoundP2Field.GravemawDefinition;
            ClimbPower climb = gravemaw.Boss.Climb;
            float strength = _f.Context.Difficulty.StructureDamageMultiplier * climb.GateDamageShare;
            float rate = (climb.GateWeightDamage + gravemaw.BlockadeDamage / gravemaw.AttackInterval) * strength;
            float blow = gravemaw.BlockadeDamage * strength;
            Assert.Greater(gate.Health.Current, rate * MeasureSeconds + BlowsOfSlack * blow, "the gate is too far gone to measure on");
            Assert.IsNull(gate.Guard, "the gate is guarded: part of every hit goes to its guard");

            float health = gate.Health.Current;
            float from = Time.time;
            yield return _f.SkippingLinesUntil(() => Time.time - from >= MeasureSeconds || !gate.IsAlive || _f.Brain.State != "OnGate", "the measured seconds on the gate");
            float seconds = Time.time - from;
            Assert.IsTrue(gate.IsAlive, "the gate fell inside the measure");
            Assert.AreEqual("OnGate", _f.Brain.State, "it left the gate inside the measure");
            Assert.AreEqual(rate * seconds, health - gate.Health.Current, BlowsOfSlack * blow, $"over {seconds} s on the gate it did not wear it down at {rate} a second");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches walkers (Rollers first of all) that go over or through a gate that still stands because the Gravemaw
        // lies on it, a gate that stops blocking or turns into a bridge under it, a sag that no longer shows, and a
        // watch that could not have seen a pass (no walker at the gate, or none going on once it has fallen).
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator WhileItLiesOnAStandingGate_TheGateHoldsTheWalkers_UntilItFalls()
        {
            yield return LoadTheRaid(Wave(RollerPath, Rollers, NorthRoadPath, RollerEvery, RollersFrom));
            Tower gate = null;
            yield return OntoItsFirstGate(found => gate = found);
            float gateAt = RoadOf(gate.Position, out int gateLane);
            Assert.AreEqual(0, gateLane, "its first gate is not on the north road");
            float past = gateAt + PastSlack * _f.Cell;
            int heldMost = 0;
            int frames = 0;
            yield return _f.SkippingLinesUntil(() =>
            {
                if (!gate.IsAlive || _f.Context.Outcome != LevelOutcome.Running)
                {
                    return true;
                }

                frames++;
                Assert.Greater(gate.Burden, 0f, "the gate does not sag under it");
                Assert.IsFalse(gate.IsBridged, "the gate under it is a bridge");
                Assert.IsTrue(gate.BlocksGround, "the gate under it does not block the road");
                float furthest = FurthestWalker(out Enemy who);
                Assert.LessOrEqual(furthest, past, $"a {(who != null ? who.Definition.name : "walker")} is {(furthest - gateAt) / _f.Cell} cells past a gate that stands at {gate.Health.Current} of {gate.Health.Max}");
                heldMost = Mathf.Max(heldMost, HeldAt(gate));
                return false;
            }, "the gate's fall");

            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome, "the level ended before the gate fell");
            Assert.IsFalse(gate.IsAlive, "the gate never fell");
            Assert.Greater(frames, 0, "the gate was not watched for a frame");
            Assert.Greater(heldMost, 0, "no walker stood at the gate while it lay on it: this proves nothing");
            yield return _f.SkippingLinesUntil(() => FurthestWalker(out _) > gateAt + WellPast * _f.Cell || _f.Context.Outcome != LevelOutcome.Running, "a walker going on past the fallen gate");
            Assert.Greater(FurthestWalker(out _), gateAt + WellPast * _f.Cell, "no walker went on once the gate had fallen: the watch could not have seen a pass");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }
    }
}
