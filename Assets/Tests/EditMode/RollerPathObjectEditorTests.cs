using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.PathObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The rollers through <see cref="PathObject"/> itself (S5 3.5, 3.6): a R.A.T. is inert during its drop, keeps the
    /// pace of the leader at or ahead of it on its own road for no longer than its escort time, shoots and rams, parks
    /// at the road's end and is used up after its park time (so it is never a turret that stays); a roller
    /// without those numbers (the Lava Ball) drives and ends exactly as before. The pure pieces are in
    /// <see cref="RollerTests"/>. Needs the editor (it builds definitions in memory).
    /// </summary>
    public sealed class RollerPathObjectEditorTests
    {
        private sealed class Walker : ITargetable
        {
            public Vector3 Position { get; set; }
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal { get; set; }
            public bool IsAlive => true;
            public float Taken { get; private set; }

            public void TakeDamage(float amount) => Taken += amount;

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }

        private static readonly Vector3[] Road = { new Vector3(0f, 0f, 0f), new Vector3(20f, 0f, 0f) };

        // The R.A.T.'s first numbers: ram 10 (accepted 2026-11-28), escort 20 s (review H3).
        private const float Ram = 10f;
        private const float EscortSeconds = 20f;

        private readonly List<Object> _created = new List<Object>();
        private TargetRegistry _targets;

        [SetUp]
        public void SetUp() => _targets = new TargetRegistry();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private PathObject Place(float speed, float ram, bool rat)
        {
            var definition = ScriptableObject.CreateInstance<PathObjectDefinition>();
            _created.Add(definition);
            var so = new SerializedObject(definition);
            so.FindProperty("_kind").enumValueIndex = (int)PathObjectKind.Roller;
            so.FindProperty("_speed").floatValue = speed;
            so.FindProperty("_damage").floatValue = ram;
            so.FindProperty("_radius").floatValue = 1.1f;
            if (rat)
            {
                so.FindProperty("_shotDamage").floatValue = 8f;
                so.FindProperty("_shotInterval").floatValue = 0.3f;
                so.FindProperty("_shotRange").floatValue = 3f;
                so.FindProperty("_dropSeconds").floatValue = 2.5f;
                so.FindProperty("_paceRange").floatValue = 2.5f;
                so.FindProperty("_escortSeconds").floatValue = EscortSeconds;
                so.FindProperty("_parkSeconds").floatValue = 20f;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("Roller");
            _created.Add(go);
            go.transform.position = Road[0];
            var roller = go.AddComponent<PathObject>();
            roller.Initialize(definition, _targets, Road, 1);
            return roller;
        }

        private static void Run(PathObject roller, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / 0.1f); i++)
            {
                roller.Step(0.1f);
            }
        }

        [Test]
        public void ALavaBall_DrivesToTheRoadsEnd_AndIsUsedUpThere_AsBefore()
        {
            PathObject ball = Place(2.2f, 55f, false);
            bool finished = false;
            ball.Finished += _ => finished = true;
            var touched = new Walker { Position = new Vector3(5f, 0f, 0f), DistanceToGoal = 15f };
            _targets.Add(touched);

            Run(ball, 2f);
            Assert.AreEqual(4.4f, ball.transform.position.x, 0.05f, "no drop, no pacing: it rolls through at its speed");
            Assert.IsFalse(ball.IsDropping);
            Run(ball, 8f);
            Assert.IsTrue(finished, "used up at the end of the road");
            Assert.IsFalse(ball.IsParked);
            // It touched the creature while its 2.2 cells of width passed over it: one second at 55.
            Assert.AreEqual(55f, touched.Taken, 8f);
        }

        [Test]
        public void ARat_IsInertDuringItsDrop()
        {
            PathObject rat = Place(2f, Ram, true);
            var onTop = new Walker { Position = new Vector3(0.5f, 0f, 0f), DistanceToGoal = 19.5f };
            _targets.Add(onTop);
            int deployed = 0;
            rat.Deployed += () => deployed++;

            Run(rat, 2.4f);
            Assert.AreEqual(0f, rat.transform.position.x, 0f);
            Assert.AreEqual(0f, onTop.Taken, 0f, "it neither rams nor shoots in the carrier's claws");
            Assert.IsTrue(rat.IsDropping);
            Run(rat, 0.3f);
            Assert.AreEqual(1, deployed);
            Assert.Greater(onTop.Taken, 0f);
        }

        [Test]
        public void ARat_KeepsTheLeadersPace_AndShootsIt()
        {
            PathObject rat = Place(2f, Ram, true);
            var leader = new Walker { Position = new Vector3(6f, 0f, 0f), DistanceToGoal = 14f };
            _targets.Add(leader);
            int shots = 0;
            rat.Fired += _ => shots++;

            Run(rat, 2.6f + 10f);
            Assert.AreEqual(6f, rat.transform.position.x, 0.05f, "it closes on the leader and does not drive past it");
            Assert.Greater(shots, 20, "and shoots it while it escorts");

            _targets.Remove(leader);
            Run(rat, 1f);
            Assert.AreEqual(8f, rat.transform.position.x, 0.25f, "with nothing ahead it drives on");
        }

        [Test]
        public void ALeaderHeldAtAGate_NeverMakesItAPermanentTurret()
        {
            // Review H3: a creature that stands at a gate for 120 s, the R.A.T. level with it. It keeps it company for
            // its escort time, then drives through, parks at the base for its park time and is used up.
            PathObject rat = Place(2f, Ram, true);
            var held = new Walker { Position = new Vector3(6f, 0f, 0f), DistanceToGoal = 14f };
            _targets.Add(held);
            bool finished = false;
            int spent = 0;
            rat.Finished += _ => finished = true;
            rat.EscortSpent += () => spent++;

            // The drop (2.5 s), three seconds to close six cells, and most of its escort time.
            Run(rat, 2.6f + 3f + EscortSeconds - 2f);
            Assert.AreEqual(6f, rat.transform.position.x, 0.05f, "it stands with the leader while its escort time lasts");
            Assert.AreEqual(0, spent);

            Run(rat, 6f);
            Assert.AreEqual(1, spent, "the escort time is spent once");
            Assert.Greater(rat.transform.position.x, 10f, "and it drives on, through the creature it kept company");

            Run(rat, 120f - (2.6f + 3f + EscortSeconds + 4f));
            Assert.IsTrue(finished, "120 s after the drop the leader still stands at its gate, and the R.A.T. is long gone");
        }

        [Test]
        public void CreaturesBehindIt_NeverHoldIt()
        {
            // Review H3: dropped one cell past a gate. The creatures biting that gate are within its pace range, but
            // behind it: only what is at or ahead of it may hold it.
            PathObject rat = Place(2f, Ram, true);
            rat.transform.position = new Vector3(5f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                _targets.Add(new Walker { Position = new Vector3(4f - 0.4f * i, 0f, 0f), DistanceToGoal = 16f + 0.4f * i });
            }

            Run(rat, 2.6f + 3f);
            Assert.AreEqual(11f, rat.transform.position.x, 0.4f, "it drives on at its speed from where it was dropped");
        }

        [Test]
        public void ACreatureOnAnotherRoad_NeverHoldsIt_WhateverItsOwnRouteSays()
        {
            // Review M1: a road that passes two cells beside this one. Its creature is within the pace range, and by
            // its own route (short) it would read as a leader far ahead, or (long) as one that holds the R.A.T. back.
            PathObject rat = Place(2f, Ram, true);
            _targets.Add(new Walker { Position = new Vector3(4f, 0f, 2f), DistanceToGoal = 3f });
            _targets.Add(new Walker { Position = new Vector3(8f, 0f, -2f), DistanceToGoal = 95f });

            Run(rat, 2.6f + 4f);
            Assert.AreEqual(8f, rat.transform.position.x, 0.4f, "it paces only what walks its own road");
        }

        [Test]
        public void ItPacesTheLeader_OnItsOwnRoad_NotByTheCreaturesOwnRouteLength()
        {
            // The leader walks this road, but its own route is another, longer one (a nest's spur that joined here): by
            // its DistanceToGoal it would read as behind the roller and never be escorted.
            PathObject rat = Place(2f, Ram, true);
            var leader = new Walker { Position = new Vector3(6f, 0f, 0.4f), DistanceToGoal = 80f };
            _targets.Add(leader);

            Run(rat, 2.6f + 8f);
            Assert.AreEqual(6f, rat.transform.position.x, 0.05f, "level with the leader on this road's own length");
        }

        [Test]
        public void ARat_ParksAtTheRoadsEnd_ForItsTime_ThenItIsUsedUp()
        {
            PathObject rat = Place(2f, Ram, true);
            bool finished = false;
            int parked = 0;
            rat.Finished += _ => finished = true;
            rat.Parked += () => parked++;

            Run(rat, 2.6f + 10.2f);
            Assert.AreEqual(1, parked);
            Assert.IsTrue(rat.IsParked);
            Assert.IsFalse(finished, "it stands at the base as a turret");
            Assert.AreEqual(20f, rat.transform.position.x, 0.01f);

            var atTheBase = new Walker { Position = new Vector3(18f, 0f, 0f), DistanceToGoal = 2f };
            _targets.Add(atTheBase);
            Run(rat, 5f);
            Assert.Greater(atTheBase.Taken, 100f, "parked, its gun still fires");
            Run(rat, 15.5f);
            Assert.IsTrue(finished, "twenty seconds, then it is used up");
        }

        [Test]
        public void TheDefinition_SaysWhatIsMissing()
        {
            var definition = ScriptableObject.CreateInstance<PathObjectDefinition>();
            _created.Add(definition);
            var so = new SerializedObject(definition);
            so.FindProperty("_kind").enumValueIndex = (int)PathObjectKind.Roller;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNull(definition.RollerProblem(), "a plain roller");
            so.FindProperty("_parkSeconds").floatValue = 20f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNotNull(definition.RollerProblem(), "parking without a gun");
            so.FindProperty("_shotDamage").floatValue = 8f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNotNull(definition.RollerProblem(), "a gun without an interval and a range");
            so.FindProperty("_shotInterval").floatValue = 0.3f;
            so.FindProperty("_shotRange").floatValue = 3f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNull(definition.RollerProblem());

            so.FindProperty("_paceRange").floatValue = 2.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNotNull(definition.RollerProblem(), "a pace range without an escort time: an escort without a limit is a turret that never leaves");
            so.FindProperty("_escortSeconds").floatValue = EscortSeconds;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNull(definition.RollerProblem());
            so.FindProperty("_paceRange").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNotNull(definition.RollerProblem(), "an escort time without a pace range");
        }

        [Test]
        public void ARat_TellsWhereItRams_OnlyOnceItIsDown()
        {
            PathObject rat = Place(2f, Ram, true);
            var onTop = new Walker { Position = Road[0], DistanceToGoal = 20f };
            _targets.Add(onTop);
            int rammed = 0;
            Vector3 at = Vector3.one;
            rat.Rammed += position =>
            {
                rammed++;
                at = position;
            };

            Run(rat, 2.3f);
            Assert.AreEqual(0, rammed, "nothing is rammed in the carrier's claws");
            Run(rat, 0.4f);
            Assert.Greater(rammed, 0);
            Assert.AreEqual(Road[0], at);
        }
    }
}
