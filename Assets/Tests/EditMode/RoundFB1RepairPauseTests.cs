using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Drones;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round FB1 (ruling 228, Remco 2026-12-09: "no visible tower damage with repair drones on bosses"): the repair pause.
    /// A repair drone does not weld a structure until its pause after the structure's last blow is over
    /// (<see cref="DroneDefinition.RepairPauseSeconds"/>, <see cref="IStruck"/>). The crew takes quiet work first and
    /// waits over a job under fire only when nothing quiet is left; one claim per structure and "finish first" stay.
    /// </summary>
    public sealed class RoundFB1RepairPauseTests
    {
        private const string RepairDronePath = "Assets/_Project/Data/Drones/RepairDrone.asset";
        private const string CannonPath = "Assets/_Project/Data/Towers/Cannon.asset";
        private const float Speed = 4f;
        private const float Pause = 3.5f;
        private const float Frame = 0.1f;

        private sealed class Struck : IStructure, IStruck
        {
            private const float Max = 100f;
            private float _current;

            public Struck(Vector3 position, float fraction, bool blocks = false, bool isBase = false)
            {
                Position = position;
                _current = fraction * Max;
                BlocksGround = blocks;
                IsBase = isBase;
            }

            public Vector3 Position { get; }
            public bool IsAlive => _current > 0f;
            public bool BlocksGround { get; }
            public bool IsBase { get; }
            public float HealthFraction => _current / Max;
            public float Health => _current;
            public float SecondsSinceStruck { get; set; } = float.PositiveInfinity;

            public void TakeDamage(float amount)
            {
                _current = Mathf.Max(0f, _current - amount);
                SecondsSinceStruck = 0f;
            }

            public void Repair(float amount) => _current = Mathf.Min(Max, _current + amount);
        }

        private readonly object _droneA = new object();
        private readonly object _droneB = new object();
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        // ---- the rule ------------------------------------------------------------------------------------------------

        [Test]
        public void UnderFire_LastsThePause_AndNeverWithoutAPauseOrARecord()
        {
            var gun = new Struck(Vector3.zero, 0.5f) { SecondsSinceStruck = 0f };
            Assert.IsTrue(RepairDispatcher.UnderFire(gun, Pause));
            gun.SecondsSinceStruck = Pause - 0.01f;
            Assert.IsTrue(RepairDispatcher.UnderFire(gun, Pause));
            gun.SecondsSinceStruck = Pause;
            Assert.IsFalse(RepairDispatcher.UnderFire(gun, Pause), "the pause is over");
            gun.SecondsSinceStruck = 0f;
            Assert.IsFalse(RepairDispatcher.UnderFire(gun, 0f), "no pause in the data, no pause in play");
            Assert.IsFalse(RepairDispatcher.UnderFire(new Struck(Vector3.zero, 0.5f), Pause), "never struck");
        }

        [Test]
        public void TheRepairDrone_CarriesThePauseInItsData()
        {
            var drone = AssetDatabase.LoadAssetAtPath<DroneDefinition>(RepairDronePath);
            Assert.IsNotNull(drone, RepairDronePath);
            Assert.AreEqual(Pause, drone.RepairPauseSeconds, 0.0001f, "ruling 228: 3-4 s, data");
        }

        [Test]
        public void GunsGatesBaseTurretsAndTheBase_AllRememberTheirLastBlow()
        {
            Assert.IsTrue(typeof(IStruck).IsAssignableFrom(typeof(Tower)), "guns, gates and base turrets are towers");
            Assert.IsTrue(typeof(IStruck).IsAssignableFrom(typeof(BaseStructure)));

            var health = new Health(100f);
            var home = new BaseStructure(Vector3.zero, health);
            Assert.IsFalse(RepairDispatcher.UnderFire(home, Pause), "a base nobody struck");
            home.TakeDamage(10f);
            Assert.IsTrue(RepairDispatcher.UnderFire(home, Pause), "struck this moment");

            Tower gun = Build(CannonPath);
            Assert.IsFalse(RepairDispatcher.UnderFire(gun, Pause), "a gun nobody struck");
            gun.TakeDamage(10f);
            Assert.IsTrue(RepairDispatcher.UnderFire(gun, Pause), "struck this moment");
        }

        // ---- the crew ------------------------------------------------------------------------------------------------

        [Test]
        public void QuietWorkGoesFirst_HoweverBadlyTheOneUnderFireNeedsIt()
        {
            var registry = new StructureRegistry();
            var mauled = new Struck(Vector3.zero, 0.1f, true) { SecondsSinceStruck = 0.2f };
            var quiet = new Struck(new Vector3(30f, 0f, 0f), 0.9f);
            registry.Add(mauled);
            registry.Add(quiet);
            var crew = new RepairDispatcher(registry);

            Assert.AreSame(quiet, crew.Assign(_droneA, Vector3.zero, Speed, null, Pause), "it cannot weld the gate under the claws: the scratched gun far away");
            Assert.AreSame(mauled, new RepairDispatcher(registry).Assign(_droneA, Vector3.zero, Speed, null), "without a pause the old order holds");
        }

        [Test]
        public void WithNothingQuietLeft_TheDroneGoesToTheBestJobUnderFire_AndKeepsItWhileItWaits()
        {
            var registry = new StructureRegistry();
            var gate = new Struck(Vector3.zero, 0.4f, true) { SecondsSinceStruck = 0.2f };
            var gun = new Struck(new Vector3(30f, 0f, 0f), 0.9f) { SecondsSinceStruck = 0.5f };
            registry.Add(gate);
            registry.Add(gun);
            var crew = new RepairDispatcher(registry);

            IStructure job = crew.Assign(_droneA, Vector3.zero, Speed, null, Pause);
            Assert.AreSame(gate, job, "need over flight time, as ever");
            gate.SecondsSinceStruck = 0f;
            Assert.AreSame(gate, crew.Assign(_droneA, Vector3.zero, Speed, job, Pause), "struck again: it waits, nothing quiet to go to");
            Assert.AreSame(gun, crew.Assign(_droneB, Vector3.zero, Speed, null, Pause), "one claim per structure stays: the second drone waits over the gun");
        }

        [Test]
        public void AJobThatComesUnderFire_IsLeftForQuietWork_AndTakenUpAgainAfterIt()
        {
            var registry = new StructureRegistry();
            var gate = new Struck(Vector3.zero, 0.5f, true);
            var gun = new Struck(new Vector3(10f, 0f, 0f), 0.8f);
            registry.Add(gate);
            registry.Add(gun);
            var crew = new RepairDispatcher(registry);

            IStructure job = crew.Assign(_droneA, Vector3.zero, Speed, null, Pause);
            Assert.AreSame(gate, job);

            gate.TakeDamage(5f);
            job = crew.Assign(_droneA, Vector3.zero, Speed, job, Pause);
            Assert.AreSame(gun, job, "it does not hover over a siege while a quiet gun needs it");
            Assert.IsFalse(crew.IsClaimed(gate), "the gate is given back for another drone");

            gate.SecondsSinceStruck = Pause + 1f;
            Assert.AreSame(gun, crew.Assign(_droneA, gun.Position, Speed, job, Pause), "a quiet job is finished first");
            gun.Repair(100f);
            Assert.AreSame(gate, crew.Assign(_droneA, gun.Position, Speed, job, Pause), "then back to the gate");
        }

        [Test]
        public void AQuietGun_IsNotLeftForACriticalGateUnderFire()
        {
            var registry = new StructureRegistry();
            var gun = new Struck(Vector3.zero, 0.8f);
            var gate = new Struck(new Vector3(1f, 0f, 0f), 0.05f, true) { SecondsSinceStruck = 0f };
            registry.Add(gun);
            registry.Add(gate);
            var crew = new RepairDispatcher(registry);

            IStructure job = crew.Assign(_droneA, Vector3.zero, Speed, null, Pause);
            Assert.AreSame(gun, job);
            Assert.AreSame(gun, crew.Assign(_droneA, Vector3.zero, Speed, job, Pause), "the critical gate cannot be welded yet");
            gate.SecondsSinceStruck = Pause;
            Assert.AreSame(gate, crew.Assign(_droneA, Vector3.zero, Speed, job, Pause), "the blows stopped: critical work pulls as before");
        }

        [Test]
        public void TheOrderOfWork_IsReadOverQuietWork_SoTheBaseIsWeldedWhileEveryGunIsUnderFire()
        {
            var registry = new StructureRegistry();
            var gun = new Struck(Vector3.zero, 0.5f) { SecondsSinceStruck = 0f };
            var home = new Struck(new Vector3(5f, 0f, 0f), 0.7f, true, true);
            registry.Add(gun);
            registry.Add(home);
            var crew = new RepairDispatcher(registry);

            IStructure job = crew.Assign(_droneA, Vector3.zero, Speed, null, Pause);
            Assert.AreSame(home, job, "guns go before the base, but not one it cannot weld");
            gun.SecondsSinceStruck = Pause;
            Assert.AreSame(gun, crew.Assign(_droneA, Vector3.zero, Speed, job, Pause), "the gun is quiet: the old order again");
        }

        // ---- the drone -----------------------------------------------------------------------------------------------

        [Test]
        public void ADroneOverAStruckJob_HoldsItsWelder_UntilThePauseIsOver()
        {
            var registry = new StructureRegistry();
            var gun = new Struck(Vector3.zero, 0.5f) { SecondsSinceStruck = 0f };
            registry.Add(gun);
            Drone drone = Launch(registry, PausedDrone());

            for (int i = 0; i < 20; i++)
            {
                drone.Step(Frame);
            }

            Assert.AreEqual(DroneActivity.Holding, drone.Activity, "over its job, welder off");
            Assert.AreEqual(DroneState.Holding, drone.State);
            Assert.AreEqual(50f, gun.Health, 0.0001f, "nothing was welded during the pause");
            Assert.IsTrue(drone.WorkPoint.HasValue, "its light stays on the job: repair pending");

            gun.SecondsSinceStruck = Pause;
            drone.Step(Frame);
            Assert.AreEqual(DroneActivity.Repairing, drone.Activity);
            Assert.Greater(gun.Health, 50f, "the weld starts the moment the pause is over");

            float before = gun.Health;
            gun.TakeDamage(1f);
            drone.Step(Frame);
            Assert.AreEqual(DroneActivity.Holding, drone.Activity, "struck again: the welder goes off again");
            Assert.AreEqual(before - 1f, gun.Health, 0.0001f);
        }

        [Test]
        public void TheWaitingWord_FitsACard_AndWaitingIsNotCountedAsWork()
        {
            string word = Loc.Get("drone.state.holding");
            Assert.AreNotEqual("drone.state.holding", word);
            Assert.LessOrEqual(word.Length, DroneDefinition.MaxRoleLength);
            Assert.AreNotEqual(DroneState.Working, DroneStates.Of(DroneActivity.Holding));
        }

        // ---- helpers -------------------------------------------------------------------------------------------------

        private DroneDefinition PausedDrone()
        {
            var real = AssetDatabase.LoadAssetAtPath<DroneDefinition>(RepairDronePath);
            Assert.Greater(real.RepairPauseSeconds, 0f);
            return real;
        }

        private Drone Launch(StructureRegistry registry, DroneDefinition definition)
        {
            var go = new GameObject("Drone");
            _made.Add(go);
            Drone drone = go.AddComponent<Drone>();
            drone.enabled = false;
            drone.Initialize(definition, Vector3.zero, DroneModifiers.None, new DroneWorld(Vector3.zero, registry, new RepairDispatcher(registry), new TargetRegistry(), null, null));
            return drone;
        }

        private Tower Build(string definitionPath)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(definitionPath);
            Assert.IsNotNull(definition, definitionPath);
            var go = new GameObject("Tower");
            _made.Add(go);
            Tower tower = go.AddComponent<Tower>();
            tower.enabled = false;
            var targets = new TargetRegistry();
            tower.Initialize(definition, targets, new ProjectilePool(targets, go.transform), PlayerModifiers.None);
            return tower;
        }
    }
}
