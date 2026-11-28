using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88n, Remco after losing Shard Ridge on Hard twice ("the air units shoot my air defence at the base to pieces
    /// quite fast"; "when they attack the tower, that costs time, and at that moment they can't attack the base. Now it
    /// all goes in one go"): a flyer has one target at a time. A raid of the level's own flyers is flown past a sky gun to
    /// the base without anything shooting back, the worst case for the gun, and what the gun and the base take is read.
    /// </summary>
    public sealed class Round88nFlyerTests
    {
        private const string SkyrayPath = "Assets/_Project/Data/Enemies/Skyray.asset";
        private const float Step = 0.05f;
        private const float FlightHeight = 2f;

        // Shard Ridge on Hard, wave 15, the larger share of the last raid as played: ten Skyrays on one route.
        private const int RaidOnOneRoute = 10;

        // A sky gun with two stars: the Rocket's 130 and one star's 26 (BalanceSheet.GunHealthPerStar).
        private const float TwoStarSkyGun = 156f;

        private sealed class Structure : IStructure
        {
            public Structure(Vector3 position, bool blocks, bool isBase, float health)
            {
                Position = position;
                BlocksGround = blocks;
                IsBase = isBase;
                Health = health;
            }

            public Vector3 Position { get; }
            public float Health { get; }
            public float Damage { get; private set; }
            public bool IsAlive => Damage < Health;
            public bool BlocksGround { get; }
            public bool IsBase { get; }
            public float HealthFraction => Mathf.Max(0f, 1f - Damage / Health);

            public void TakeDamage(float amount) => Damage += amount;

            public void Repair(float amount)
            {
            }
        }

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                Object.DestroyImmediate(go);
            }

            _made.Clear();
        }

        // Flies a raid along a straight route of forty cells past a gun one cell beside it, halfway, to the base at the end.
        // Returns the seconds until the first flyer reached the base.
        private float FlyRaid(EnemyDefinition flyer, int count, float seconds, Structure gun, Structure colony, out float baseAfterTenSeconds)
        {
            var structures = new StructureRegistry();
            structures.Add(gun);
            structures.Add(colony);
            var targets = new TargetRegistry();
            Vector3[] route = { Vector3.zero, colony.Position };
            var raid = new List<Enemy>();
            float arrived = -1f;
            baseAfterTenSeconds = 0f;
            for (float t = 0f; t < seconds; t += Step)
            {
                // One flyer every interval of a packed raid.
                if (raid.Count < count && t >= raid.Count * 0.8f)
                {
                    var go = new GameObject("Flyer");
                    _made.Add(go);
                    var enemy = go.AddComponent<Enemy>();
                    enemy.Initialize(flyer, route, 1f, 1f, FlightHeight, targets, structures);
                    raid.Add(enemy);
                }

                foreach (Enemy enemy in raid)
                {
                    enemy.Step(Step);
                }

                if (arrived < 0f && colony.Damage > 0f)
                {
                    arrived = t;
                }

                if (arrived >= 0f && t <= arrived + 10f)
                {
                    baseAfterTenSeconds = colony.Damage;
                }
            }

            return arrived;
        }

        [Test]
        public void AFlyer_StopsToStrikeOneGun_ThenFliesOn_AndBesiegesTheBaseAtItsOwnTempo()
        {
            var skyray = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SkyrayPath);
            Assert.IsNotNull(skyray, SkyrayPath);
            Assert.Greater(skyray.GunStrikes, 0, "a Skyray has blows for the guns beside its route");
            Assert.Less(skyray.GunDamage, skyray.BlockadeDamage, "and hits a gun softer than a gate");

            var first = new Structure(new Vector3(10f, 0f, 1f), false, false, 100000f);
            var second = new Structure(new Vector3(25f, 0f, 1f), false, false, 100000f);
            var colony = new Structure(new Vector3(40f, 0f, 0f), true, true, 100000f);
            var structures = new StructureRegistry();
            structures.Add(first);
            structures.Add(second);
            structures.Add(colony);
            var go = new GameObject("Flyer");
            _made.Add(go);
            var enemy = go.AddComponent<Enemy>();
            enemy.Initialize(skyray, new[] { Vector3.zero, colony.Position }, 1f, 1f, FlightHeight, new TargetRegistry(), structures);
            int braces = 0;
            int blows = 0;
            bool bracedFirst = true;
            enemy.Braced += (_, seconds) =>
            {
                braces++;
                Assert.Greater(seconds, 0f, "a brace gives time to react");
            };
            enemy.Attacked += _ =>
            {
                blows++;
                bracedFirst &= braces >= System.Math.Min(blows, skyray.GunStrikes);
            };

            float hovered = 0f;
            float arrived = -1f;
            float atBase = 0f;
            for (float t = 0f; t < 80f; t += Step)
            {
                Vector3 before = enemy.transform.position;
                enemy.Step(Step);
                bool moved = (enemy.transform.position - before).sqrMagnitude > 1e-8f;
                if (enemy.IsStriking)
                {
                    Assert.IsFalse(moved, "a flyer that strikes a gun hovers");
                    hovered += Step;
                }

                if (arrived < 0f && colony.Damage > 0f)
                {
                    arrived = t;
                }

                atBase += arrived >= 0f ? Step : 0f;
            }

            Assert.AreEqual(skyray.GunStrikes * skyray.GunDamage, first.Damage, 0.001f, "all its blows land on the first gun it meets");
            Assert.AreEqual(0f, second.Damage, "it has none left for the next gun: it flies past");
            Assert.IsTrue(bracedFirst, "every blow on a gun is braced for first");
            Assert.AreEqual(skyray.GunStrikeSeconds, hovered, 0.2f, "the hover is the time its blows take");
            // The same flight with no gun beside it: the raid of one arrives that much sooner.
            var open = new Structure(new Vector3(20f, 0f, 30f), false, false, 100000f);
            var untouched = new Structure(new Vector3(40f, 0f, 0f), true, true, 100000f);
            float free = FlyRaid(skyray, 1, 60f, open, untouched, out _);
            Assert.AreEqual(skyray.GunStrikeSeconds, arrived - free, 0.2f, "the time at the gun is time it is not at the base");
            // One blow per siege interval at the base; until round 88n two cooldown readers made it two.
            Assert.AreEqual(skyray.BlockadeDamage * (1f + Mathf.Floor(atBase / skyray.BaseSiegeInterval)), colony.Damage, skyray.BlockadeDamage + 0.001f, "the base takes one blow per siege interval");
        }

        [Test]
        public void AFlyer_WhoseGunIsSoldUnderIt_FliesOn()
        {
            var skyray = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SkyrayPath);
            var gun = new Structure(new Vector3(10f, 0f, 1f), false, false, 100000f);
            var colony = new Structure(new Vector3(40f, 0f, 0f), true, true, 100000f);
            var structures = new StructureRegistry();
            structures.Add(gun);
            structures.Add(colony);
            var go = new GameObject("Flyer");
            _made.Add(go);
            var enemy = go.AddComponent<Enemy>();
            enemy.Initialize(skyray, new[] { Vector3.zero, colony.Position }, 1f, 1f, FlightHeight, new TargetRegistry(), structures);
            float t = 0f;
            for (; t < 30f && !enemy.IsStriking; t += Step)
            {
                enemy.Step(Step);
            }

            Assert.IsTrue(enemy.IsStriking, "it stops at the gun");
            // Sold (or its wreck cleared) in the middle of the wind-up: a structure leaves the registry and its object
            // is destroyed. The bot runs of Crysium Vein threw here before the flyer asked the registry first.
            structures.Remove(gun);
            Vector3 before = enemy.transform.position;
            enemy.Step(Step);
            enemy.Step(Step);
            Assert.IsFalse(enemy.IsStriking);
            Assert.Greater((enemy.transform.position - before).sqrMagnitude, 0f, "with its gun gone it flies on");
            Assert.AreEqual(0f, gun.Damage, "and the gun that left took no blow");
        }

        [Test]
        public void ARaid_PastASkyGun_LeavesATwoStarGunStanding()
        {
            var skyray = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SkyrayPath);
            Assert.IsNotNull(skyray, SkyrayPath);
            var gun = new Structure(new Vector3(20f, 0f, 1f), false, false, 100000f);
            var colony = new Structure(new Vector3(40f, 0f, 0f), true, true, 100000f);
            float arrived = FlyRaid(skyray, RaidOnOneRoute, 90f, gun, colony, out float baseInTen);
            Debug.Log($"Round88n raid pass: {RaidOnOneRoute} Skyrays, nothing shooting back: the gun takes {gun.Damage:0}, the first flyer is at the base after {arrived:0.0} s, the base takes {baseInTen:0} in the ten seconds after that");
            Assert.Less(gun.Damage, TwoStarSkyGun * 0.6f, "a two-star sky gun keeps well over a third of its health when the whole raid strikes it and it kills none");
            Assert.Greater(gun.Damage, 0f, "the raid still costs repair money");
        }
    }
}
