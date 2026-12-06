using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2 (rulings 178, 179): the Gravemaw's blows on the guns beside its road, with its own data, and a blow
    /// braced for before a dive that never lands from where it comes up. Checkpoint 3: a told focus timeline (the clock
    /// of a boss's travel scene, rulings 178 and 180).
    /// </summary>
    public sealed class RoundP2ClockTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float Step = 0.02f;
        private const float StructureDamage = 0.75f;

        private sealed class Gun : IStructure
        {
            public Gun(Vector3 position) => Position = position;

            public Vector3 Position { get; }
            public bool IsAlive => true;
            public bool BlocksGround => false;
            public bool IsBase => false;
            public float HealthFraction => 1f;
            public float Damage { get; private set; }

            public void TakeDamage(float amount) => Damage += amount;

            public void Repair(float amount)
            {
            }
        }

        private GameObject _go;
        private Enemy _enemy;

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Gravemaw");
            _enemy = _go.AddComponent<Enemy>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        private void Launch(StructureRegistry structures, Vector3 start)
        {
            _enemy.Initialize(Gravemaw, new[] { start, start + new Vector3(0f, 0f, 100f) }, 1f, 1f, 0f, new TargetRegistry(), structures, 1f, EnemyOrigin.Gate, 0f, StructureDamage);
        }

        private const float Glide = 0.85f;
        private const float QuickGlide = 0.3f;
        private const float Longest = 30f;

        // Ticks until the stage changes (or a cap); returns the seconds it took.
        private static float Until(FocusTimeline timeline, FocusTimeline.Stage stage, float cap = 100f)
        {
            float t = 0f;
            while (timeline.Current != stage && t < cap)
            {
                timeline.Tick(Step);
                t += Step;
            }

            return t;
        }

        [Test]
        public void ATimeline_StaysUntilItIsTold_AndNeverPastItsLongestTime()
        {
            var timeline = new FocusTimeline(Glide, QuickGlide);
            timeline.BeginTold(Longest);
            Assert.IsTrue(timeline.IsTold);
            Assert.AreEqual(Glide, Until(timeline, FocusTimeline.Stage.Showing), 2f * Step);
            for (float t = 0f; t < 20f; t += Step)
            {
                timeline.Tick(Step);
            }

            Assert.AreEqual(FocusTimeline.Stage.Showing, timeline.Current, "it stays until it is told");
            Assert.IsTrue(timeline.Leave(), "told to leave");
            Assert.AreEqual(FocusTimeline.Stage.GlidingBack, timeline.Current);
            Assert.AreEqual(Glide, Until(timeline, FocusTimeline.Stage.Home), 2f * Step, "the normal glide home");
            for (float t = 0f; t < 5f; t += Step)
            {
                timeline.Tick(Step);
            }

            Assert.AreEqual(FocusTimeline.Stage.Home, timeline.Current, "at home it keeps the game until it is over");
            timeline.Over();
            Assert.AreEqual(FocusTimeline.Stage.Idle, timeline.Current);

            var guarded = new FocusTimeline(Glide, QuickGlide);
            guarded.BeginTold(Longest);
            Assert.AreEqual(Glide + Longest, Until(guarded, FocusTimeline.Stage.GlidingBack), 3f * Step, "the guard: never past its longest time");

            var timed = new FocusTimeline(Glide, QuickGlide);
            timed.Begin(2f);
            Assert.IsFalse(timed.Leave(), "a timed moment is not told");
            Assert.AreEqual(Glide + 2f + Glide, Until(timed, FocusTimeline.Stage.Idle), 3f * Step, "a timed moment as before");
        }

        [Test]
        public void ATimeline_SkippedWhileTold_GoesBackQuick()
        {
            foreach (FocusTimeline.Stage at in new[] { FocusTimeline.Stage.GlidingThere, FocusTimeline.Stage.Showing })
            {
                var timeline = new FocusTimeline(Glide, QuickGlide);
                timeline.BeginTold(Longest);
                if (at == FocusTimeline.Stage.Showing)
                {
                    Until(timeline, FocusTimeline.Stage.Showing);
                    timeline.Tick(1f);
                }
                else
                {
                    timeline.Tick(0.2f);
                }

                Assert.IsTrue(timeline.Skip(), at.ToString());
                Assert.AreEqual(QuickGlide, Until(timeline, FocusTimeline.Stage.Home), 2f * Step, at + ": the quick glide, then home");
                Assert.IsFalse(timeline.Leave(), "a skipped moment does not leave again");
                timeline.Over();
                Assert.AreEqual(FocusTimeline.Stage.Idle, timeline.Current);
            }

            var timed = new FocusTimeline(Glide, QuickGlide);
            timed.Begin(2f);
            timed.Tick(Glide + 0.5f);
            Assert.IsTrue(timed.Skip());
            Assert.AreEqual(QuickGlide, Until(timed, FocusTimeline.Stage.Idle), 2f * Step, "a timed moment skips as before");
        }

        [Test]
        public void ACreatureGivenANewRoad_DropsTheGunItWasStriking()
        {
            var gun = new Gun(new Vector3(1.5f, 0f, 0.5f));
            var structures = new StructureRegistry();
            structures.Add(gun);
            Launch(structures, Vector3.zero);
            int braced = 0;
            _enemy.Braced += (at, seconds) => braced++;
            int struck = 0;
            _enemy.GunStruck += s => struck++;
            for (float t = 0f; t < 0.5f; t += Step)
            {
                _enemy.Step(Step);
            }

            Assert.Greater(braced, 0, "it stopped at the gun and braced");
            Assert.AreEqual(0, struck, "the blow is still coming");
            // A dive: directed, carried ten cells on under the ground, then given its road again from there.
            _enemy.SetDirected(true);
            _enemy.Step(Step);
            Vector3 up = new Vector3(0f, 0f, 10.5f);
            _enemy.Place(up, Vector3.forward);
            _enemy.Reroute(new[] { up, up + new Vector3(0f, 0f, 90f) }, 10.5f);
            for (float t = 0f; t < 5f; t += Step)
            {
                _enemy.Step(Step);
            }

            Assert.AreEqual(0, struck, "no blow lands on the old gun from where it came up");
            Assert.AreEqual(0f, gun.Damage);
        }

        [Test]
        public void OnItsRoad_ABossWithBlows_StopsStrikesTwiceAndWalksOn()
        {
            EnemyDefinition gravemaw = Gravemaw;
            var gun = new Gun(new Vector3(1.5f, 0f, 0.5f));
            var structures = new StructureRegistry();
            structures.Add(gun);
            Launch(structures, Vector3.zero);
            var blows = new List<float>();
            var braces = new List<float>();
            var moved = new List<float>();
            float time = 0f;
            _enemy.GunStruck += s => blows.Add(time);
            _enemy.Braced += (at, seconds) => braces.Add(time);
            Vector3 last = _enemy.transform.position;
            for (; time < 10f; time += Step)
            {
                _enemy.Step(Step);
                if ((_enemy.transform.position - last).sqrMagnitude > 1e-8f)
                {
                    moved.Add(time);
                }

                last = _enemy.transform.position;
            }

            Assert.AreEqual(0f, braces[0], Step, "it stops at once: the gun stands in reach");
            Assert.AreEqual(2, blows.Count, "two blows a stop: " + string.Join(", ", blows));
            Assert.AreEqual(gravemaw.StrikeWindUp, blows[0], 2f * Step, "the first after the wind-up");
            Assert.AreEqual(gravemaw.GunStrikeInterval, blows[1] - blows[0], 2f * Step, "the second an interval later");
            Assert.AreEqual(2f * 56f * StructureDamage, gun.Damage, 1e-3f, "56 a blow (round B9) times the structure damage");
            Assert.IsTrue(moved.Count > 0, "it walks on");
            Assert.AreEqual(gravemaw.StopSeconds, moved[0], 2f * Step, "it stands for the whole stop");
            Assert.IsFalse(braces.Exists(b => b > blows[1] + Step && b < moved[0] + gravemaw.StrikeRest - Step), "it walks its rest before it may brace again");
        }
    }
}
