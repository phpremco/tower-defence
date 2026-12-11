using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Drones;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// Round FB1 (ruling 228), the repair pause on the game's own clock: a real gun with the real repair drone over it is
    /// struck; its health stays down for the drone's pause and climbs after it, and a second blow during the weld stops
    /// the weld again. No level and no save: the gun, the crew and the drone are built in the test's own scene.
    /// </summary>
    public sealed class RoundFB1RepairPausePlayTests
    {
        private const string RepairDronePath = "Assets/_Project/Data/Drones/RepairDrone.asset";
        private const string CannonPath = "Assets/_Project/Data/Towers/Cannon.asset";
        // Game seconds of slack on the pause: a frame or two at the test's frame rate.
        private const float Slack = 0.25f;
        private const float Blow = 30f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void CleanUp()
        {
            foreach (GameObject made in _made)
            {
                Object.Destroy(made);
            }

            _made.Clear();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator AStruckGun_StaysDownForThePause_ThenClimbs_AndASecondBlowStopsTheWeldAgain()
        {
            var definition = AssetDatabase.LoadAssetAtPath<DroneDefinition>(RepairDronePath);
            float pause = definition.RepairPauseSeconds;
            Assert.Greater(pause, 1f, "the repair drone has no pause in its data");

            var registry = new StructureRegistry();
            Tower gun = Build(registry);
            Drone drone = Launch(registry, definition, gun.Position);
            Time.timeScale = 1f;
            yield return null;

            gun.TakeDamage(Blow);
            float struckAt = Time.time;
            float down = gun.Health.Current;
            Assert.AreEqual(gun.Health.Max - Blow, down, 0.001f);

            // The pause: the drone is over the gun with its welder off, and the bar stays where the blow left it.
            while (Time.time - struckAt < pause - Slack)
            {
                Assert.AreEqual(down, gun.Health.Current, 0.001f, $"welded {Time.time - struckAt:0.00} s after the blow");
                yield return null;
            }

            Assert.AreEqual(DroneActivity.Holding, drone.Activity, "it waits over its job");

            // After it: the weld runs at the drone's rate.
            yield return new WaitForSeconds(Slack * 2f + 1f);
            Assert.AreEqual(DroneActivity.Repairing, drone.Activity);
            float welded = gun.Health.Current - down;
            Assert.Greater(welded, definition.RepairPerSecond * (1f - Slack), "the weld did not start after the pause");
            Assert.Less(welded, definition.RepairPerSecond * (1f + Slack * 3f), "the weld started before the pause was over");

            // A second blow: the weld stops for another pause.
            gun.TakeDamage(1f);
            float again = gun.Health.Current;
            yield return new WaitForSeconds(pause * 0.5f);
            Assert.AreEqual(again, gun.Health.Current, 0.001f, "welded under fire");
            Assert.AreEqual(DroneActivity.Holding, drone.Activity);
            yield return new WaitForSeconds(pause * 0.5f + Slack * 2f + 0.5f);
            Assert.Greater(gun.Health.Current, again, "and goes on once the gun is left alone");
        }

        private Tower Build(StructureRegistry registry)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(CannonPath);
            Assert.IsNotNull(definition, CannonPath);
            var go = new GameObject("Gun");
            _made.Add(go);
            Tower tower = go.AddComponent<Tower>();
            var targets = new TargetRegistry();
            tower.Initialize(definition, targets, new ProjectilePool(targets, go.transform), PlayerModifiers.None);
            tower.Register(registry);
            return tower;
        }

        private Drone Launch(StructureRegistry registry, DroneDefinition definition, Vector3 over)
        {
            var go = new GameObject("RepairDrone");
            _made.Add(go);
            Drone drone = go.AddComponent<Drone>();
            drone.Initialize(definition, over, DroneModifiers.None, new DroneWorld(over, registry, new RepairDispatcher(registry), new TargetRegistry(), null, null));
            return drone;
        }
    }
}
