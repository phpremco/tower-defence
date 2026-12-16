using System.Collections.Generic;
using Game.Balance;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Drones;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round PT2 (Remco's playtest of 2026-12-12): the rules behind its fixes, checked without a scene. What a film is worth on
    /// a boss, where the player is told a boss comes from, when the Cinder Matriarch may hunt again, drones that keep apart, and
    /// solid decoration that gives way to a boss's body.
    /// </summary>
    public sealed class RoundPT2RulesTests
    {
        private const string Data = "Assets/_Project/Data/";
        private const float Pulse = 0.5f;

        // The level 3 sprayer's film as the ledger reads it: far more than its ceiling on a boss's body.
        private const float Share = 0.08f;
        private const float Cap = 150f;
        private const float BossBody = 8000f;

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Data + path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static EnemyDefinition Creature(string name) => Load<EnemyDefinition>("Enemies/" + name + ".asset");

        private static IEnumerable<EnemyDefinition> Creatures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { Data + "Enemies" }))
            {
                yield return AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        // Ruling 258: the MAIN PUSH marker is gone, and its word with it.
        [Test]
        public void TheLeanMarkersWord_IsGone() => Assert.IsFalse(Loc.Has("hud.lean_marker"));

        // ---- a film on a boss -----------------------------------------------------------------------------------------------

        // Catches a game and a ledger that read different values, by default and as the asset stands.
        [Test]
        public void TheRulesTheirAssetAndTheLedger_AgreeOnAFilmOnABoss()
        {
            var fresh = ScriptableObject.CreateInstance<CombatRules>();
            try
            {
                float model = new BalanceRules().BossFilmDamageFactor;
                Assert.AreEqual(fresh.BossFilmDamageFactor, model, 0f, "the defaults");
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<CombatRules>(CombatRules.AssetPath).BossFilmDamageFactor, model, 0f, "the asset");
                Assert.That(model, Is.InRange(0.01f, 0.99f), "a film on a boss is worth less than on others, never nothing");
            }
            finally
            {
                Object.DestroyImmediate(fresh);
            }
        }

        // Catches a creature that is no boss with another film than before, and a boss that was forgotten.
        [Test]
        public void EveryBossTakesTheFactor_AndEveryOtherCreatureTheFilmInFull()
        {
            float factor = AssetDatabase.LoadAssetAtPath<CombatRules>(CombatRules.AssetPath).BossFilmDamageFactor;
            int bosses = 0;
            foreach (EnemyDefinition creature in Creatures())
            {
                bosses += creature.IsBoss ? 1 : 0;
                Assert.AreEqual(creature.IsBoss ? factor : 1f, creature.FilmDamageFactor, 0f, creature.name);
            }

            Assert.Greater(bosses, 6, "the six continent bosses and the level bosses");
        }

        // Catches a pulse that lands twice, a factor missed or taken twice, and a ledger that reckons with another rate.
        [Test]
        public void AFilmOnABoss_PulsesAtItsCeilingTimesTheFactor_AsTheLedgerReads_AndStillBlocksHealing()
        {
            float factor = new BalanceRules().BossFilmDamageFactor;
            float full = PulsesOf(1f, out float healFull);
            float onBoss = PulsesOf(factor, out float healBoss);
            Assert.AreEqual(Cap * Pulse, full, 0.01f, "one pulse of 75: the 150 on the popup is the sum of one second");
            Assert.AreEqual(ConditionRule.BossDps(Share, Cap, BossBody, factor) * Pulse, onBoss, 0.01f, "the game and the ledger");
            Assert.AreEqual(0f, healFull, 0f);
            Assert.AreEqual(0f, healBoss, 0f, "the heal block is whole on a boss");
        }

        // One second of film: two pulses; returns one of them.
        private static float PulsesOf(float factor, out float healFactor)
        {
            var health = new Health(BossBody);
            var body = new Body(health);
            var afflictions = new Afflictions();
            afflictions.Reset(0f, 0f, Pulse, 0f);
            afflictions.FilmDamageFactor = factor;
            var film = new Condition(Share, 10f, Cap, new DamageProfile(1f, 0f));
            afflictions.ApplyCondition(film, "a sprayer", health);
            afflictions.ApplyCondition(film, "a second sprayer", health);
            for (int i = 0; i < 21; i++)
            {
                afflictions.Tick(0.05f, health, body);
            }

            Assert.AreEqual(2, body.Hits, "two pulses in a second, however many sprayers");
            healFactor = health.HealFactor;
            return (BossBody - health.Current) / body.Hits;
        }

        [Test]
        public void APooledBody_ForgetsTheBossFactor()
        {
            var afflictions = new Afflictions { FilmDamageFactor = 0.4f };
            afflictions.Reset(0f, 0f, Pulse, 0f);
            Assert.AreEqual(1f, afflictions.FilmDamageFactor, 0f);
        }

        private sealed class Body : ITargetable
        {
            private readonly Health _health;

            public Body(Health health) => _health = health;

            public int Hits { get; private set; }
            public Vector3 Position => Vector3.zero;
            public Vector3 Velocity => Vector3.zero;
            public bool IsAlive => !_health.IsDead;
            public TargetLayers Layer => TargetLayers.Ground;
            public float PathProgress => 0f;
            public float DistanceToGoal => 1f;

            public void TakeDamage(float amount)
            {
                Hits++;
                _health.TakeDamage(amount);
            }

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }

        // ---- where a boss comes from ----------------------------------------------------------------------------------------

        private static WaveDefinition LastWave(LevelDefinition level)
        {
            WaveDefinition[] waves = level.GetWaves(Load<DifficultyProfile>("Difficulty/Medium.asset"));
            return waves[waves.Length - 1];
        }

        // Catches the fault Remco saw (a boss out of the lava announced on road 1) on every level that has a boss in its last wave.
        [Test]
        public void ABossWithAPool_IsToldFromItsPool_AndInNoRoadsNumber()
        {
            int pools = 0;
            var roads = new List<int>();
            var shares = new List<RoadShare>();
            var medium = Load<DifficultyProfile>("Difficulty/Medium.asset");
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { Data + "Levels" }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                WaveDefinition[] waves = level.GetWaves(medium);
                WaveDefinition last = waves != null && waves.Length > 0 ? waves[waves.Length - 1] : null;
                BossApproach approach = BossApproach.Of(level, last);
                if (approach.Boss == null || approach.Boss.Boss == null || approach.Boss.Boss.Arrival != BossArrival.Pool || approach.Way != BossWayIn.Pool)
                {
                    continue;
                }

                pools++;
                Assert.AreEqual(approach.Liquid, level.Terrain.KindAt(level.Grid.WorldToCell(approach.Point)), level.name + ": the marker stands in the pool");
                Assert.IsTrue(approach.IsTold && approach.IsOffRoad, level.name);
                FrontSplit.Roads(level, roads);
                FrontSplit.Collect(last, roads, medium, shares, null, approach.Boss);
                foreach (RoadShare share in shares)
                {
                    Assert.AreEqual(WalkersWithout(last, approach.Boss, share.PathIndex, medium), share.Count, level.name + " road " + share.PathIndex);
                }
            }

            Assert.Greater(pools, 0, "no level has a boss out of a pool");
        }

        private static int WalkersWithout(WaveDefinition wave, EnemyDefinition boss, int path, DifficultyProfile difficulty)
        {
            int count = 0;
            foreach (SpawnGroup group in wave.Groups)
            {
                count += group.Enemy != null && group.Enemy != boss && !group.Enemy.Flies && group.Source == SpawnSource.Gate && group.PathIndex == path
                    ? WaveScheduler.CountOf(group, difficulty) : 0;
            }

            return count;
        }

        [Test]
        public void EachBoss_IsToldAsItReallyComes()
        {
            var caldera = Load<LevelDefinition>("Levels/Level_C2_20.asset");
            BossApproach matriarch = BossApproach.Of(caldera, LastWave(caldera));
            Assert.AreEqual("CinderMatriarch", matriarch.Boss.name);
            Assert.AreEqual(BossWayIn.Pool, matriarch.Way);
            Assert.AreEqual(TerrainKind.Lava, matriarch.Liquid);

            var nest = Load<LevelDefinition>("Levels/Level_C1_20.asset");
            BossApproach gravemaw = BossApproach.Of(nest, LastWave(nest));
            Assert.AreEqual("Gravemaw", gravemaw.Boss.name);
            Assert.AreEqual(BossWayIn.Burrow, gravemaw.Way, "it breaks out of the ground on its road");
            Assert.IsFalse(gravemaw.IsOffRoad, "it stays in its road's row");

            var walked = Load<LevelDefinition>("Levels/Level_C2_07.asset");
            BossApproach kiln = BossApproach.Of(walked, LastWave(walked));
            Assert.AreEqual("Kilnstrider", kiln.Boss.name);
            Assert.AreEqual(BossWayIn.Road, kiln.Way);
            Assert.IsFalse(kiln.IsTold, "a boss that walks in needs no line of its own");

            Assert.IsFalse(BossApproach.Of(caldera, null).IsTold, "no wave, no boss");
        }

        // ---- the finale -------------------------------------------------------------------------------------------------------

        [Test]
        public void TwoHunts_AreNeverFromOneSpot()
        {
            Assert.IsTrue(ColdHunt.HasAdvanced(ColdHunt.NeverLeft, 0f, 12f), "her first hunt waits for nothing");
            Assert.IsFalse(ColdHunt.HasAdvanced(30f, 30f, 12f));
            Assert.IsFalse(ColdHunt.HasAdvanced(30f, 20f, 12f), "a dive that set her back does not count");
            Assert.IsFalse(ColdHunt.HasAdvanced(30f, 41.9f, 12f));
            Assert.IsTrue(ColdHunt.HasAdvanced(30f, 42f, 12f));
        }

        // Catches a finale without its march: data that never turns her, or turns her before half her bar.
        [Test]
        public void HerData_MarchesFromHalfHerBar_Faster_AndHuntsLessInTheFinaleThanOnTheRaid()
        {
            BossDefinition boss = Creature("CinderMatriarch").Boss;
            HuntPower hunt = boss.Hunt;
            Assert.That(hunt.MarchBelow, Is.InRange(0.35f, 0.5f), "above half she hunts; a march much later is no finale");
            Assert.IsTrue(hunt.MarchOpensShell, "nothing hurt her for five seconds of every sixteen");
            Assert.That(hunt.MarchDamageTaken, Is.InRange(1f, 1.5f), "ruling 261");
            Assert.That(hunt.MarchBaseFactor, Is.InRange(0.75f, 1f), "ruling 261: at the base she stays frightening");
            Assert.Greater(hunt.MarchPace, 1.1f, "clearly faster");
            Assert.Greater(hunt.MarchGateFactor, 1f);
            Assert.Greater(hunt.FinaleCooldownSeconds, hunt.CooldownSeconds);
            Assert.Greater(hunt.AdvanceCells, 0f);
        }

        // ---- drones keep apart --------------------------------------------------------------------------------------------------

        // Catches drones on one spot, and a station that jumps.
        [Test]
        public void ThreeAttackDrones_OnOneCreature_FanOutWithoutAJump()
        {
            const float ring = 2.5f;
            const float step = 1f / 60f;
            var air = new DroneAirspace();
            object[] drones = { new object(), new object(), new object() };
            var bearings = new float[3];
            var at = new Vector3[3];
            float widest = 0f;
            for (int frame = 0; frame < 300; frame++)
            {
                for (int i = 0; i < 3; i++)
                {
                    bearings[i] = air.Settle(drones[i], Vector3.zero, ring, bearings[i], step);
                    Vector3 now = DroneAirspace.On(Vector3.zero, ring, bearings[i]);
                    widest = frame > 0 ? Mathf.Max(widest, Vector3.Distance(now, at[i])) : widest;
                    at[i] = now;
                }
            }

            for (int i = 0; i < 3; i++)
            {
                Assert.GreaterOrEqual(Vector3.Distance(at[i], at[(i + 1) % 3]), DroneAirspace.Spacing * 0.95f, "two drones still hang together");
            }

            Assert.Less(widest / step, 5f, "a station moved faster than a drone flies");
        }

        [Test]
        public void HarvestDrones_OnOneNode_EachHaveAPlace_AndAFreedPlaceIsUsedAgain()
        {
            var air = new DroneAirspace();
            object first = new object();
            object second = new object();
            Assert.AreEqual(Vector3.zero, air.TakePlace(first, 4), "one drone hangs over the ore, as before");
            Assert.Greater(air.TakePlace(second, 4).magnitude, 1f);
            Assert.AreEqual(Vector3.zero, air.TakePlace(new object(), 5), "another node is another place");
            air.LeavePlace(first);
            Assert.AreEqual(Vector3.zero, air.TakePlace(second, 4));
        }

        // ---- a boss's body and the scenery ----------------------------------------------------------------------------------------

        [Test]
        public void ABossesBody_PressesLooseRockIntoTheGround_AndLeavesTheShapeOfTheLevel()
        {
            var host = new GameObject("Instancer");
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                EnvironmentInstancer decor = EnvironmentInstancer.Create(host.transform);
                Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                EnvironmentMesh rock = new EnvironmentMesh("Rock", cube, material, null, true, Matrix4x4.identity).WithContact(DecorContact.Climbable, default);
                decor.AddDecor(rock, Matrix4x4.Translate(new Vector3(1f, 0f, 0f)), false, formation: true, crushable: true);
                decor.AddDecor(rock, Matrix4x4.Translate(new Vector3(-1f, 0f, 0f)), false);
                decor.AddDecor(rock, Matrix4x4.Translate(new Vector3(6f, 0f, 0f)), false, crushable: true);
                decor.Finish();

                Assert.IsTrue(decor.TouchesCrushable(Vector3.zero, 1.2f));
                var broken = new List<BrokenDecor>();
                var opened = new List<Vector3>();
                Assert.AreEqual(1, decor.Crush(Vector3.zero, 1.2f, broken, opened), "only the loose rock her body touches");
                Assert.AreEqual(1, broken.Count);
                Assert.AreEqual(1, opened.Count, "the cell it stood on is told free");
                Assert.IsFalse(decor.TouchesCrushable(Vector3.zero, 1.2f));
                Assert.IsTrue(decor.TouchesCrushable(new Vector3(6f, 0f, 0f), 0.5f), "the far rock stands");
                Assert.AreEqual(0, decor.Crush(Vector3.zero, 1.2f, broken, opened), "once");
                Assert.IsFalse(decor.IsClear(new Vector3(-1f, 0f, 0f), 0.1f, 0.4f), "a cliff of the level went too");
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void ACrushedFormation_OpensItsCellsForTheNextWalk()
        {
            var rock = new DecorFormation(new Vector3(-0.5f, 0.6f, -0.5f), new Vector3(0.5f, 0.6f, 0.5f), DecorContact.Climbable);
            var layer = new ClimbLayer(new GridMap(new Vector2Int(4, 4), 1f), new List<Vector2Int>(), new TerrainMap(new TerrainPatch[0]), new[] { rock });
            Vector2Int cell = layer.Grid.WorldToCell(rock.Centre);
            Assert.IsTrue(float.IsPositiveInfinity(layer.WalkCost(cell, false)));
            layer.Open(rock.Centre);
            Assert.Less(layer.WalkCost(cell, false), float.PositiveInfinity, "still closed");
            Assert.Less(layer.HeightAt(cell), rock.Top, "she would still step up onto it");
            layer.Open(rock.Centre);
        }

        // ---- the burn behind her ------------------------------------------------------------------------------------------------------

        // Catches the mark Remco saw stay on the road (58.png): a patch no one aged once its creature was gone.
        [Test]
        public void APatch_DiesOfItsOwnAge_WithoutAnyoneWalking()
        {
            var trail = new LavaTrail(2f, 0.6f, 8);
            trail.Walk(Vector3.zero);
            trail.Walk(Vector3.right);
            trail.Lift();
            trail.Step(1.9f);
            Assert.IsTrue(trail.IsLive(0));
            trail.Step(0.2f);
            Assert.IsFalse(trail.IsLive(0) || trail.IsLive(1));
        }
    }
}
