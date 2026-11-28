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
    /// Round 88o, the rest of Remco's attack rule ("when they attack the tower, that costs time, and at that moment they
    /// can't attack the base"; "the whole attack can be an animation; at that moment the enemy stands still for a bit"):
    /// a walker that fires at the guns beside its road commits to one gun, stands still for the wind-up, the blow and
    /// the recovery, and walks on for a rest before it may brace again. A pack of each kind is walked down a road past
    /// guns with nothing shooting back, the worst case for the guns, and what the guns take and when the pack reaches
    /// the base is read.
    /// </summary>
    public sealed class Round88oTests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies/";
        private const float Step = 0.05f;
        private const float RoadCells = 40f;
        private const int Pack = 6;
        private const float PackInterval = 1.5f;

        // The ordinary walkers that fire at guns, and the walking bosses that do.
        private static readonly string[] Shooters = { "Cragback", "Shardback", "Stinger", "Bulwark" };
        private static readonly string[] BossShooters = { "AcidEmpress", "CrystalWarlord", "PackAlpha", "SlimeMonarch" };

        private sealed class Structure : IStructure
        {
            public Structure(Vector3 position, bool blocks, bool isBase)
            {
                Position = position;
                BlocksGround = blocks;
                IsBase = isBase;
            }

            public Vector3 Position { get; }
            public float Damage { get; private set; }
            public int Blows { get; private set; }
            public bool Down { get; set; }
            public bool IsAlive => !Down;
            public bool BlocksGround { get; }
            public bool IsBase { get; }
            public float HealthFraction => 1f;

            public void TakeDamage(float amount)
            {
                Damage += amount;
                Blows++;
            }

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

        private static EnemyDefinition Load(string id)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyFolder + id + ".asset");
            Assert.IsNotNull(enemy, id);
            return enemy;
        }

        private Enemy Spawn(EnemyDefinition kind, StructureRegistry structures)
        {
            var go = new GameObject(kind.name);
            _made.Add(go);
            var enemy = go.AddComponent<Enemy>();
            enemy.Initialize(kind, new[] { Vector3.zero, new Vector3(RoadCells, 0f, 0f) }, 1f, 1f, 0f, new TargetRegistry(), structures);
            return enemy;
        }

        // Walks a pack down the straight road to the base at its end; returns the seconds until its first bite there.
        private float WalkPack(EnemyDefinition kind, int count, IReadOnlyList<Structure> guns, out Structure colony)
        {
            var structures = new StructureRegistry();
            foreach (Structure gun in guns)
            {
                structures.Add(gun);
            }

            colony = new Structure(new Vector3(RoadCells, 0f, 0f), true, true);
            structures.Add(colony);
            var pack = new List<Enemy>();
            float limit = RoadCells / kind.Speed * 4f;
            for (float t = 0f; t < limit; t += Step)
            {
                if (pack.Count < count && t >= pack.Count * PackInterval)
                {
                    pack.Add(Spawn(kind, structures));
                }

                foreach (Enemy enemy in pack)
                {
                    enemy.Step(Step);
                }

                if (colony.Damage > 0f)
                {
                    return t;
                }
            }

            return -1f;
        }

        // One gun a cell beside the road, halfway.
        private static List<Structure> OneGun() => new List<Structure> { new Structure(new Vector3(RoadCells * 0.5f, 0f, 1f), false, false) };

        // A kill zone: a gun every three cells along a quarter of the road, a cell and a half beside it.
        private static List<Structure> KillZone()
        {
            var guns = new List<Structure>();
            for (float x = 15f; x <= 25f; x += 2.5f)
            {
                guns.Add(new Structure(new Vector3(x, 0f, 1.5f), false, false));
            }

            return guns;
        }

        // What a pack of each kind did to one gun a cell beside the road until round 88o, when it fired every attack
        // interval at full walking speed (this test's report, run on round 88n's code).
        private static readonly Dictionary<string, float> OneGunBefore = new Dictionary<string, float>
        {
            { "Cragback", 63f }, { "Shardback", 168f }, { "Stinger", 108f }, { "Bulwark", 216f },
            { "AcidEmpress", 196f }, { "CrystalWarlord", 180f }, { "PackAlpha", 48f }, { "SlimeMonarch", 200f },
        };

        // A gun with no star: the Gun Turret's own health is the least a gun has.
        private const float PlainGunHealth = 100f;

        [Test]
        public void APackPastGuns_PerKind_HurtsThemLess_AndArrivesLater()
        {
            var report = new System.Text.StringBuilder("Round88o walkers past guns (pack of 6, a boss alone, nothing shooting back): kind | one gun: damage, blows | kill zone of 5: total, worst gun | base reached, free -> one gun -> kill zone (s)\n");
            var all = new List<string>(Shooters);
            all.AddRange(BossShooters);
            foreach (string id in all)
            {
                EnemyDefinition kind = Load(id);
                int count = kind.IsBoss ? 1 : Pack;
                float free = WalkPack(kind, count, new List<Structure>(), out _);
                List<Structure> one = OneGun();
                float pastOne = WalkPack(kind, count, one, out _);
                List<Structure> zone = KillZone();
                float pastZone = WalkPack(kind, count, zone, out _);
                float total = 0f;
                float worst = 0f;
                foreach (Structure gun in zone)
                {
                    total += gun.Damage;
                    worst = Mathf.Max(worst, gun.Damage);
                }

                report.Append($"{id} | {one[0].Damage:0.#}, {one[0].Blows} | {total:0.#}, {worst:0.#} | {free:0.0} -> {pastOne:0.0} -> {pastZone:0.0}\n");
                Assert.Greater(one[0].Damage, 0f, $"{id} still strikes a gun beside its road");
                Assert.LessOrEqual(one[0].Damage, OneGunBefore[id] * 0.5f, $"{id}: a gun beside the road takes at most half of what it took in passing");
                Assert.Greater(pastOne, free + kind.StopSeconds - 0.2f, $"{id}: a stop at a gun is time it is not at the base");
                Assert.Greater(pastZone, pastOne, $"{id}: more guns in reach, more stops");
                if (!kind.IsBoss)
                {
                    Assert.Less(one[0].Damage, PlainGunHealth, $"a whole pack of {id} leaves a plain gun standing when it kills none of them");
                }
            }

            Debug.Log(report.ToString());
        }

        [Test]
        public void AWalker_StandsStillForWindUpBlowAndRecovery_ThenWalksItsRest()
        {
            EnemyDefinition kind = Load("Shardback");
            var near = new Structure(new Vector3(10f, 0f, 1f), false, false);
            // A second gun in reach of the same spot: one target at a time, the nearest.
            var far = new Structure(new Vector3(10f, 0f, -3f), false, false);
            var colony = new Structure(new Vector3(RoadCells, 0f, 0f), true, true);
            var structures = new StructureRegistry();
            structures.Add(near);
            structures.Add(far);
            structures.Add(colony);
            Enemy enemy = Spawn(kind, structures);
            var braces = new List<float>();
            var blows = new List<float>();
            float now = 0f;
            enemy.Braced += (_, seconds) =>
            {
                Assert.AreEqual(kind.StrikeWindUp, seconds, 0.001f, "the brace says when the blow lands");
                braces.Add(now);
            };
            enemy.Attacked += _ => blows.Add(now);
            float stood = 0f;
            float firstStop = -1f;
            float firstWalk = -1f;
            for (; now < 40f && colony.Damage <= 0f; now += Step)
            {
                Vector3 before = enemy.transform.position;
                int blowsBefore = blows.Count;
                float nearBefore = near.Damage;
                enemy.Step(Step);
                bool moved = (enemy.transform.position - before).sqrMagnitude > 1e-8f;
                if (enemy.IsStriking)
                {
                    Assert.IsFalse(moved, "a walker that strikes a gun stands still");
                    stood += Step;
                    firstStop = firstStop < 0f ? now : firstStop;
                }
                else if (firstStop >= 0f && firstWalk < 0f)
                {
                    firstWalk = now;
                }

                if (blows.Count > blowsBefore && braces.Count == 1)
                {
                    Assert.Greater(near.Damage, nearBefore, "the first blow lands on the nearest gun, the one it braced for");
                }
            }

            Assert.Greater(blows.Count, 1, "the gun stays in reach for more than one stop");
            Assert.AreEqual(blows.Count, braces.Count, "every blow is braced for");
            Assert.AreEqual(kind.StrikeWindUp, blows[0] - braces[0], Step * 2f, "the wind-up");
            Assert.AreEqual(kind.StopSeconds, firstWalk - firstStop, Step * 3f, "a stop is the wind-up, the blow and the recovery");
            Assert.AreEqual(kind.StopSeconds + kind.StrikeRest, braces[1] - braces[0], Step * 3f, "it walks its rest before it braces again");
            Assert.AreEqual(blows.Count * kind.GunDamage, near.Damage + far.Damage, 0.001f, "one blow per stop, at its gun damage");
            Assert.AreEqual(blows.Count * kind.StopSeconds, stood, 0.3f, "all the time it stood is the time of its stops");
        }

        [Test]
        public void AWalker_WhoseGunIsSoldUnderIt_WalksOn()
        {
            EnemyDefinition kind = Load("Cragback");
            var gun = new Structure(new Vector3(10f, 0f, 1f), false, false);
            var structures = new StructureRegistry();
            structures.Add(gun);
            structures.Add(new Structure(new Vector3(RoadCells, 0f, 0f), true, true));
            Enemy enemy = Spawn(kind, structures);
            float t = 0f;
            for (; t < 30f && !enemy.IsStriking; t += Step)
            {
                enemy.Step(Step);
            }

            Assert.IsTrue(enemy.IsStriking, "it stops at the gun");
            structures.Remove(gun);
            Vector3 before = enemy.transform.position;
            enemy.Step(Step);
            enemy.Step(Step);
            Assert.IsFalse(enemy.IsStriking);
            Assert.Greater((enemy.transform.position - before).sqrMagnitude, 0f, "with its gun gone it walks on");
            Assert.AreEqual(0f, gun.Damage, "and the gun that left took no blow");
        }

        [Test]
        public void AWalker_WhoseGunFalls_RecoversAndWalksOn_WithoutABlowOnTheWreck()
        {
            EnemyDefinition kind = Load("Bulwark");
            var gun = new Structure(new Vector3(10f, 0f, 1f), false, false);
            var structures = new StructureRegistry();
            structures.Add(gun);
            structures.Add(new Structure(new Vector3(RoadCells, 0f, 0f), true, true));
            Enemy enemy = Spawn(kind, structures);
            for (float t = 0f; t < 30f && gun.Blows == 0; t += Step)
            {
                enemy.Step(Step);
            }

            Assert.AreEqual(1, gun.Blows);
            gun.Down = true;
            for (float t = 0f; t < 30f; t += Step)
            {
                enemy.Step(Step);
            }

            Assert.AreEqual(1, gun.Blows, "a wreck is no target");
        }

        [Test]
        public void EveryWalkerThatHurtsGuns_HasItsStopAndRestInData_AndTheModelSlowsIt()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data/Enemies" }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy.Flies)
                {
                    Assert.AreEqual(0f, enemy.StopSeconds, $"{enemy.name}: a flyer's blows are counted over its flight");
                    continue;
                }

                var so = new SerializedObject(enemy);
                bool strikes = enemy.AttackDamage > 0f;
                Assert.AreEqual(strikes, so.FindProperty("_gunStrikes").intValue > 0, $"{enemy.name}: the blows per stop are written for exactly the walkers that hurt guns");
                Assert.AreEqual(strikes, so.FindProperty("_strikeRest").floatValue > 0f, $"{enemy.name}: and so is the rest");
                Game.Balance.EnemyStats stats = Game.Levels.BalanceLedger.Stats(enemy);
                if (!strikes)
                {
                    Assert.AreEqual(1f, enemy.StrikingPace, $"{enemy.name} never stops at a gun");
                    continue;
                }

                Assert.Greater(enemy.StrikeRest, enemy.StopSeconds, $"{enemy.name} walks longer than it stands");
                Assert.Less(enemy.StrikingPace, 1f);
                float cover = Game.Balance.BalanceRules.Default.GroundStrikeCover;
                float walk = enemy.AverageSpeed * (enemy.Rages ? enemy.RageSpeedMultiplier : 1f);
                Assert.AreEqual(walk / (1f + cover * enemy.StopSeconds / enemy.StrikeRest), stats.InRangeSpeed, 0.0001f, $"{enemy.name}: the model counts the stopped time under the guns");
                Assert.Less(stats.InRangeSpeed, walk);
                Assert.Greater(stats.InRangeSpeed, walk * enemy.StrikingPace, "but not as if a gun were in reach the whole way");
            }
        }

        [Test]
        public void AWalkerAtTheBase_BitesAtTheBasesOwnTempo()
        {
            EnemyDefinition kind = Load("Cragback");
            float free = WalkPack(kind, 1, new List<Structure>(), out _);
            var colony = new Structure(new Vector3(RoadCells, 0f, 0f), true, true);
            var structures = new StructureRegistry();
            structures.Add(colony);
            Enemy enemy = Spawn(kind, structures);
            const float Siege = 20f;
            for (float t = 0f; t < free + Siege; t += Step)
            {
                enemy.Step(Step);
            }

            Assert.AreEqual(1f + Mathf.Floor(Siege / kind.BaseSiegeInterval), colony.Blows, 1.001f, "one bite per siege interval, the base's own tempo in data");
        }

        [Test]
        public void ALeaningRaid_RidesLessOfAFullGroundWave_OnMediumAndHard()
        {
            Game.Balance.BalanceRules rules = Game.Balance.BalanceRules.Default;
            var leaning = new Game.Balance.WaveLean(0, Game.Balance.WaveLean.Even + 0.1f, false);
            const int Easy = 0, Medium = 1, Hard = 2, Psycho = 3;
            float thin = Game.Balance.WaveComposer.RaidGroundShare(Game.Balance.WaveLean.None, Medium, rules);
            for (int d = Easy; d <= Psycho; d++)
            {
                float full = Mathf.Min(1f, rules.SplitFrontWalkersFor(d) / rules.AirFactor);
                float share = Game.Balance.WaveComposer.RaidGroundShare(leaning, d, rules);
                Assert.GreaterOrEqual(share, thin, $"difficulty {d}: never less than a plain raid's thin stream");
                Assert.AreEqual(Mathf.Max(thin, full * rules.Grammar.RaidGroundFor(d)), share, 1e-4f, $"difficulty {d}");
            }

            Assert.AreEqual(1f, rules.Grammar.RaidGroundFor(Psycho), "Psycho rides the full wave");
            Assert.Less(rules.Grammar.RaidGroundFor(Medium), rules.Grammar.RaidGroundFor(Hard), "Medium rides the least");
            Assert.Less(rules.Grammar.RaidGroundFor(Hard), 1f, "Hard rides less than the full wave (Remco: Shard Ridge on Hard does not have to be hard)");
        }
    }
}
