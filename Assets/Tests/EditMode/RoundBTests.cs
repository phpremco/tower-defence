using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round B: the Roller King's rolling slam (a blow on a gun that obeys the attack rule: stop, wind up, strike,
    /// recover, rest), the spec's bosses back on levels 7 and 8, a level's own boss share, Wide Slash, the level events
    /// (lightning, a surge of waves) and the Tesla's reference fight.
    /// </summary>
    public sealed class RoundBTests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string PerkPath = "Assets/_Project/Data/Hero/Perks/Perk_WideSlash.asset";
        private const float Tick = 0.1f;
        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private sealed class Gun : IStructure, IChargeable
        {
            public Gun(Vector3 position, DamageType type = DamageType.Bullet, bool blocks = false, bool isBase = false)
            {
                Position = position;
                DamageType = type;
                BlocksGround = blocks;
                IsBase = isBase;
            }

            public Vector3 Position { get; }
            public bool IsAlive => true;
            public bool BlocksGround { get; }
            public bool IsBase { get; }
            public float HealthFraction => 1f;
            public DamageType DamageType { get; }
            public float Damage { get; private set; }
            public float Jammed { get; private set; }
            public float Fed { get; private set; }
            public float FedRate { get; private set; }

            public void TakeDamage(float amount) => Damage += amount;

            public void Repair(float amount)
            {
            }

            public void Jam(float seconds) => Jammed += seconds;

            public void Overcharge(float rate, float seconds)
            {
                FedRate = rate;
                Fed += seconds;
            }
        }

        private sealed class Body : ITargetable
        {
            public Vector3 Position { get; set; }
            public bool IsAlive => true;
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal { get; set; }
            public float Taken { get; private set; }

            public void TakeDamage(float amount) => Taken += amount;

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }

        private sealed class Guarded : IGuardable
        {
            public Vector3 Position { get; set; }
            public IDamageGuard Guard { get; set; }
            public bool CanRestore => false;

            public void Restore(float fraction)
            {
            }
        }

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

        private static EnemyDefinition Kind(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");

        private static CombatRules Rules() => AssetDatabase.LoadAssetAtPath<CombatRules>(CombatRules.AssetPath);

        // ---- the Roller King's rolling slam ----------------------------------------------------------------------

        [Test]
        public void TheRollerKing_SlamsOneGunPerStop_FromABossesReach_InAWarmColour()
        {
            EnemyDefinition king = Kind("RollerKing");
            CombatRules rules = Rules();
            Assert.AreEqual(AttackStyle.Shockwave, king.AttackStyle);
            Assert.AreEqual(ProjectGenerator.RollerKingSlamDamage, king.GunDamage, 0.0001f);
            Assert.AreEqual(1, king.GunStrikes, "one slam per stop");
            Assert.AreEqual(ProjectGenerator.RollerKingSlamWindUp, king.StrikeWindUp, 0.0001f);
            Assert.GreaterOrEqual(king.StrikeWindUp, 1.2f, "a boss's slam is seen coming");
            Assert.Greater(king.StrikeRecovery, 0.5f, "it lies still after the blow");
            Assert.AreEqual(ProjectGenerator.RollerKingSlamRest, king.StrikeRest, 0.0001f);
            Assert.Greater(king.StrikeRest, king.StopSeconds, "it rolls on for longer than it stood");
            Assert.GreaterOrEqual(king.StructureReach, rules.BossReach, "it reaches a gun a boss must reach");
            Assert.AreEqual(StrikeStyle.Slam, king.StrikeStyle);
            Assert.IsTrue(EnemyDefinition.IsAlienWarm(king.StrikeColor), "the slam is drawn in a warm colour");
            // One gun per slam: under what a volley boss lands in the time of one stop and its rest.
            float perSecond = king.GunDamage / (king.StopSeconds + king.StrikeRest);
            float volley = ProjectGenerator.BossVolleyDamage * ProjectGenerator.BossVolleyTargets / ProjectGenerator.BossVolleyInterval;
            Assert.Less(perSecond, volley * 0.5f);
        }

        [Test]
        public void TheRollerKing_Stops_WindsUp_Strikes_Recovers_AndOnlyThenRollsOn()
        {
            EnemyDefinition king = Kind("RollerKing");
            var gun = new Gun(new Vector3(4f, 0f, 0f));
            var structures = new StructureRegistry();
            structures.Add(gun);
            var go = new GameObject("King");
            _made.Add(go);
            var enemy = go.AddComponent<Enemy>();
            int braced = 0;
            enemy.Braced += (at, seconds) => braced++;
            enemy.Initialize(king, new[] { Vector3.zero, new Vector3(0f, 0f, 40f) }, 1f, 1f, 0f, new TargetRegistry(), structures);

            float t = 0f;
            for (; t < king.StrikeWindUp - 0.15f; t += Tick)
            {
                enemy.Step(Tick);
            }

            Assert.AreEqual(1, braced, "it braces once for the blow");
            Assert.AreEqual(0f, gun.Damage, "nothing lands during the wind-up");
            Assert.AreEqual(0f, enemy.Position.z, 0.0001f, "it stands still while it winds up");

            for (; t < king.StrikeWindUp + 0.15f; t += Tick)
            {
                enemy.Step(Tick);
            }

            Assert.AreEqual(king.GunDamage, gun.Damage, 0.0001f, "the slam lands once, after the wind-up");
            for (; t < king.GunStrikeInterval - 0.15f; t += Tick)
            {
                enemy.Step(Tick);
            }

            Assert.AreEqual(0f, enemy.Position.z, 0.0001f, "it recovers on the spot");
            float rolledFrom = t;
            for (; t < rolledFrom + king.StrikeRest - 0.5f; t += Tick)
            {
                enemy.Step(Tick);
            }

            Assert.Greater(enemy.Position.z, 0.5f, "then it rolls on");
            Assert.AreEqual(king.GunDamage, gun.Damage, 0.0001f, "and strikes nothing while it rests");
        }

        [Test]
        public void TheSpecsBosses_AreBackOnLevelsSevenAndEight()
        {
            foreach ((string key, string last, string second, int secondWave) in new[] { ("C1_07", "RollerKing", "PackAlpha", LevelSpecs.NarrowsEarlyBossWave), ("C1_08", "PackAlpha", "RollerKing", LevelSpecs.CausewayEarlyBossWave) })
            {
                LevelDefinition level = Level(key);
                Assert.IsNotNull(level, key);
                foreach (DifficultyWaves set in level.DifficultyWaves)
                {
                    Assert.AreEqual(last, BossOf(set.Waves[set.Waves.Length - 1]), $"{key} {set.Difficulty.name}: the last wave's boss");
                    bool hard = set.Difficulty.name == "Hard" || set.Difficulty.name == "Psycho";
                    Assert.AreEqual(hard ? second : null, BossOf(set.Waves[secondWave - 1]), $"{key} {set.Difficulty.name}: wave {secondWave}");
                    int bosses = 0;
                    foreach (WaveDefinition wave in set.Waves)
                    {
                        bosses += BossOf(wave) != null ? 1 : 0;
                    }

                    Assert.AreEqual(hard ? 2 : 1, bosses, $"{key} {set.Difficulty.name}: bosses");
                }
            }
        }

        private static string BossOf(WaveDefinition wave)
        {
            foreach (SpawnGroup group in wave.Groups)
            {
                if (group.Enemy != null && group.Enemy.IsBoss)
                {
                    return group.Enemy.name;
                }
            }

            return null;
        }

        // ---- a level's own boss share ----------------------------------------------------------------------------

        [Test]
        public void ALevelsEarlyBossShare_IsReadPerDifficulty_AndIsOneWithoutAny()
        {
            var script = new WaveScriptSpec { EarlyBossShare = new[] { 1f, 1f, 0.7f, 1f } };
            Assert.AreEqual(1f, script.EarlyBossShareFor(0));
            Assert.AreEqual(0.7f, script.EarlyBossShareFor(2), 0.0001f);
            Assert.AreEqual(1f, script.EarlyBossShareFor(3));
            Assert.AreEqual(1f, new WaveScriptSpec().EarlyBossShareFor(2), "a level without one leaves the formula alone");
        }

        [Test]
        public void TheEarlyBossShares_AreShares_AndTheLastBossOfTheirLevelsKeepsItsBar()
        {
            // The stored bars themselves are held by WaveFormulaTests (formula times the share, or the floor).
            Assert.That(LevelSpecs.GlassMeadowsHardEarlyBoss, Is.InRange(0.5f, 0.95f));
            Assert.That(LevelSpecs.NarrowsHardEarlyBoss, Is.InRange(0.5f, 1f));
            Assert.That(LevelSpecs.CausewayHardEarlyBoss, Is.InRange(0.5f, 1f));
            BalanceRules rules = BalanceSheet.Rules;
            float plain = rules.BossDifficultyFor(2) / rules.BossDifficultyFor(1);
            foreach (string key in new[] { "C1_02", "C1_07", "C1_08" })
            {
                float medium = 0f;
                float hard = 0f;
                foreach (DifficultyWaves set in Level(key).DifficultyWaves)
                {
                    WaveDefinition last = set.Waves[set.Waves.Length - 1];
                    float bar = last.BossHealthScale * last.HealthMultiplier * set.Difficulty.HealthMultiplier;
                    medium = set.Difficulty.name == "Medium" ? bar : medium;
                    hard = set.Difficulty.name == "Hard" ? bar : hard;
                }

                Assert.GreaterOrEqual(hard / medium, plain * 0.97f, $"{key}: Hard's last boss over Medium's is the plain step of the difficulties");
            }
        }

        // ---- Wide Slash --------------------------------------------------------------------------------------------

        [Test]
        public void WideSlash_IsThreeCreaturesACut_AQuarterFurther_TheOthersAtSixTenths()
        {
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(PerkPath);
            Assert.IsNotNull(perk);
            Assert.AreEqual(ProjectGenerator.WideSlashTargets, perk.MeleeTargets);
            Assert.AreEqual(ProjectGenerator.WideSlashReach, perk.MeleeReachMultiplier, 0.0001f);
            Assert.AreEqual(ProjectGenerator.WideSlashExtraShare, perk.ExtraTargetShare, 0.0001f);
            HeroPerkModifiers none = HeroPerkModifiers.From(null);
            Assert.AreEqual(1, none.MeleeTargets);
            Assert.AreEqual(1f, none.MeleeReachMultiplier);
            HeroPerkModifiers wide = HeroPerkModifiers.From(new[] { perk });
            Assert.AreEqual(3, wide.MeleeTargets);
            Assert.AreEqual(1.25f, wide.MeleeReachMultiplier, 0.0001f);
            Assert.AreEqual(0.6f, wide.ExtraTargetShare, 0.0001f);
            Assert.AreEqual(1f, wide.RangedIntervalMultiplier, "it leaves the pistol alone");
        }

        [Test]
        public void ACutOfTheWidenedBlade_GoesThroughTheThreeNearestTheirGoal_AndWithoutThePerkThroughOne()
        {
            const float Damage = 20f;
            const float Reach = 2f;
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(PerkPath);
            foreach (bool owned in new[] { false, true })
            {
                var targets = new TargetRegistry();
                // Four in a row before him; the last stands beyond the plain reach and inside the widened one.
                var bodies = new[]
                {
                    new Body { Position = new Vector3(0.6f, 0f, 0f), DistanceToGoal = 1f },
                    new Body { Position = new Vector3(1.2f, 0f, 0f), DistanceToGoal = 2f },
                    new Body { Position = new Vector3(1.6f, 0f, 0f), DistanceToGoal = 4f },
                    new Body { Position = new Vector3(2.3f, 0f, 0f), DistanceToGoal = 3f },
                };
                foreach (Body body in bodies)
                {
                    targets.Add(body);
                }

                Commander hero = Hero(targets, Damage, Reach, owned ? new[] { perk } : new HeroPerkDefinition[0]);
                int slashed = 0;
                hero.Slashed += count => slashed = count;
                Assert.IsTrue((bool)typeof(Commander).GetMethod("StrikeOnce", Private).Invoke(hero, null));
                Assert.AreEqual(Damage, bodies[0].Taken, 0.0001f, "the one nearest its goal takes the blade in full");
                if (!owned)
                {
                    Assert.AreEqual(0f, bodies[1].Taken + bodies[2].Taken + bodies[3].Taken, "a plain blade cuts one");
                    Assert.AreEqual(0, slashed, "and raises no wide cut");
                    Assert.AreEqual(Reach, hero.MeleeReach, 0.0001f);
                    continue;
                }

                Assert.AreEqual(Damage * 0.6f, bodies[1].Taken, 0.0001f);
                Assert.AreEqual(Damage * 0.6f, bodies[3].Taken, 0.0001f, "the third is the next nearest its goal, at the widened reach");
                Assert.AreEqual(0f, bodies[2].Taken, "three a cut, no more");
                Assert.AreEqual(3, slashed);
                Assert.AreEqual(Reach * 1.25f, hero.MeleeReach, 0.0001f);
            }
        }

        [Test]
        public void TheLedger_CountsAWidenedCutOnlyInACrowd_AndOnlyOnceOwned()
        {
            var hero = new HeroStats();
            hero.Perks.Add(new HeroPerkStats { Id = "Wide", MeleeTargets = 3, ExtraTargetShare = 0.6f });
            var owned = new HashSet<string> { "Wide" };
            Assert.AreEqual(1f, hero.BladeBodies(new HashSet<string>(), 10f), "not owned");
            Assert.AreEqual(1f, hero.BladeBodies(owned, 1f), "a creature alone");
            Assert.AreEqual(1.6f, hero.BladeBodies(owned, 2f), 0.0001f);
            Assert.AreEqual(2.2f, hero.BladeBodies(owned, 10f), 0.0001f, "three a cut at most");
            Assert.AreEqual(1f, hero.BladeBodies(owned, 0f), "no crowd given: one");
        }

        private Commander Hero(TargetRegistry targets, float damage, float reach, HeroPerkDefinition[] perks)
        {
            var definition = ScriptableObject.CreateInstance<HeroDefinition>();
            var blade = ScriptableObject.CreateInstance<HeroWeaponDefinition>();
            _made.Add(definition);
            _made.Add(blade);
            var bladeProps = new SerializedObject(blade);
            bladeProps.FindProperty("_damage").floatValue = damage;
            bladeProps.FindProperty("_reach").floatValue = reach;
            bladeProps.ApplyModifiedPropertiesWithoutUndo();
            var props = new SerializedObject(definition);
            props.FindProperty("_weapon").objectReferenceValue = blade;
            props.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("WideHero");
            _made.Add(go);
            var hero = go.AddComponent<Commander>();
            // The post puts him at the origin, facing the row.
            hero.Initialize(definition, targets, new List<HeroPost> { new HeroPost(new Guarded(), Vector3.zero, Vector3.right) }, 0, PlayerModifiers.None, perks);
            return hero;
        }

        // ---- level events ------------------------------------------------------------------------------------------

        [Test]
        public void ASurge_TakesTheCountdownOffItsLaterWaves_AndTellsWhenItBeginsAndEnds()
        {
            var surge = new LevelEvent(LevelEventKind.Surge, 14, 16);
            var schedule = new LevelEventSchedule(new[] { surge });
            Assert.AreEqual(8f, schedule.StartDelay(13, 8f));
            Assert.AreEqual(8f, schedule.StartDelay(14, 8f), "the surge's first wave keeps its countdown");
            Assert.AreEqual(0f, schedule.StartDelay(15, 8f));
            Assert.AreEqual(0f, schedule.StartDelay(16, 8f));
            Assert.AreEqual(8f, schedule.StartDelay(17, 8f));

            var changes = new List<bool>();
            schedule.SurgeChanged += (e, on) => changes.Add(on);
            schedule.BeginWave(13);
            Assert.IsNull(schedule.Surge);
            schedule.BeginWave(14);
            schedule.BeginWave(15);
            schedule.BeginWave(16);
            Assert.AreSame(surge, schedule.Surge);
            CollectionAssert.AreEqual(new[] { true }, changes, "told once, at its first wave");
            schedule.BeginWave(17);
            Assert.IsNull(schedule.Surge);
            CollectionAssert.AreEqual(new[] { true, false }, changes);

            schedule.BeginWave(14);
            schedule.End();
            Assert.IsNull(schedule.Surge, "the level's end ends a surge under way");
        }

        [Test]
        public void Lightning_MarksOneCellAWaveInTurn_AndLandsAfterTheMarksSeconds()
        {
            var cells = new[] { new Vector2Int(3, 4), new Vector2Int(9, 2) };
            var lightning = new LevelEvent(LevelEventKind.Lightning, 9, 0, cells, delay: 5f, seconds: 2f);
            var schedule = new LevelEventSchedule(new[] { lightning });
            var marked = new List<Vector2Int>();
            var landed = new List<Vector2Int>();
            float fuse = 0f;
            schedule.Marked += (e, cell, seconds) =>
            {
                marked.Add(cell);
                fuse = seconds;
            };
            schedule.Landed += (e, cell) => landed.Add(cell);

            schedule.BeginWave(8);
            Run(schedule, 10f);
            Assert.AreEqual(0, marked.Count, "nothing before its first wave");

            schedule.BeginWave(9);
            Run(schedule, 4.8f);
            Assert.AreEqual(0, marked.Count, "the mark waits its delay");
            Run(schedule, 0.4f);
            CollectionAssert.AreEqual(new[] { cells[0] }, marked);
            Assert.AreEqual(2f, fuse, 0.0001f);
            Run(schedule, 1.7f);
            Assert.AreEqual(0, landed.Count, "the strike waits out the mark");
            Run(schedule, 0.5f);
            CollectionAssert.AreEqual(new[] { cells[0] }, landed);

            schedule.BeginWave(10);
            Run(schedule, 8f);
            schedule.BeginWave(11);
            Run(schedule, 8f);
            CollectionAssert.AreEqual(new[] { cells[0], cells[1], cells[0] }, landed, "the cells in turn, one a wave, to the level's end");

            schedule.BeginWave(12);
            Run(schedule, 5.5f);
            schedule.End();
            Run(schedule, 5f);
            Assert.AreEqual(3, landed.Count, "a strike still on its clock is dropped when the level ends");
        }

        private static void Run(LevelEventSchedule schedule, float seconds)
        {
            for (float t = 0f; t < seconds - 0.0001f; t += Tick)
            {
                schedule.Tick(Tick);
            }
        }

        [Test]
        public void AStrike_SilencesTheGunsRoundIt_FeedsAGunOfCharge_AndLeavesGatesAndTheBaseAlone()
        {
            var lightning = new LevelEvent(LevelEventKind.Lightning, 9, 0, new[] { Vector2Int.zero }, radius: 1.5f, amount: 3f, feeds: DamageType.Arc, feedSeconds: 6f, feedRate: 1.5f);
            var near = new Gun(new Vector3(1f, 0f, 0f));
            var tesla = new Gun(new Vector3(0f, 0f, 1.4f), DamageType.Arc);
            var far = new Gun(new Vector3(1.6f, 0f, 0f));
            var gate = new Gun(new Vector3(0.5f, 0f, 0f), blocks: true);
            var colony = new Gun(new Vector3(0f, 0f, 0.5f), isBase: true);
            var structures = new StructureRegistry();
            foreach (Gun gun in new[] { near, tesla, far, gate, colony })
            {
                structures.Add(gun);
            }

            int caught = LightningStrike.Apply(structures, lightning, Vector3.zero, 1f);
            Assert.AreEqual(2, caught);
            Assert.AreEqual(3f, near.Jammed, 0.0001f, "a gun within a cell and a half falls silent for three seconds");
            Assert.AreEqual(0f, near.Fed);
            Assert.AreEqual(6f, tesla.Fed, 0.0001f, "a gun of charge feeds on it");
            Assert.AreEqual(1.5f, tesla.FedRate, 0.0001f);
            Assert.AreEqual(0f, tesla.Jammed);
            Assert.AreEqual(0f, far.Jammed + gate.Jammed + colony.Jammed, "out of reach, a gate and the base are left alone");
            foreach (Gun gun in new[] { near, tesla, far, gate, colony })
            {
                Assert.AreEqual(0f, gun.Damage, "a strike costs no health");
            }
        }

        [Test]
        public void AnEvent_ThatSpansWavesTheLevelHasNot_OrMarksACellOffTheMap_IsAProblem()
        {
            var grid = new GridMap(new Vector2Int(20, 10), 1f);
            Assert.IsNull(new LevelEvent(LevelEventKind.Lightning, 9, 0, new[] { new Vector2Int(3, 3) }).Problem(16, grid));
            Assert.IsNull(new LevelEvent(LevelEventKind.Surge, 14, 16).Problem(20, grid));
            Assert.IsNotNull(new LevelEvent(LevelEventKind.Lightning, 9, 0).Problem(16, grid), "no cell");
            Assert.IsNotNull(new LevelEvent(LevelEventKind.Lightning, 9, 0, new[] { new Vector2Int(20, 3) }).Problem(16, grid), "off the map");
            Assert.IsNotNull(new LevelEvent(LevelEventKind.Surge, 14, 22).Problem(20, grid), "past the last wave");
            Assert.IsNotNull(new LevelEvent(LevelEventKind.Surge, 14, 14).Problem(20, grid), "one wave joins nothing");
        }

        // ---- the Tesla's reference fight ---------------------------------------------------------------------------

        [Test]
        public void OnBunchedRunners_TheTeslaClearsFastestPerCoin_AtEveryMoment()
        {
            CombatRules rules = Rules();
            Assert.IsTrue(rules.TryScenario(ProjectGenerator.BunchedRunners, out RoleScenario scenario), "the rules carry the Tesla's reference fight");
            EnemyDefinition enemy = RoleMatrix.Enemy(scenario.Enemy);
            Assert.IsNotNull(enemy, scenario.Enemy);
            Assert.AreNotEqual(EnemyTraits.None, RoleMatrix.TraitsOf(rules, enemy) & EnemyTraits.Fast, $"{scenario.Enemy} is fast");
            Assert.IsTrue(scenario.Moving, "the pack runs");
            foreach (RoleChecks.Moment moment in RoleChecks.Moments)
            {
                float tesla = 0f;
                float next = 0f;
                string runnerUp = string.Empty;
                foreach (RoleMatrix.Source tower in RoleMatrix.Towers(rules, moment.Level))
                {
                    if (tower.Kind != RoleMatrix.SourceKind.Tower)
                    {
                        continue;
                    }

                    float rate = RoleChecks.Rate(tower, scenario, enemy, rules, moment);
                    if (tower.Id == "Tesla")
                    {
                        tesla = rate;
                    }
                    else if (rate > next)
                    {
                        next = rate;
                        runnerUp = tower.Name;
                    }
                }

                Assert.Greater(tesla, 0f, "the Tesla is a standard tower");
                Assert.GreaterOrEqual(tesla, next * 1.3f, $"{moment.Name}: the Tesla {tesla:0.000} per 100 coins a second, {runnerUp} {next:0.000}");
            }
        }

        [Test]
        public void AnEnergyBody_SwallowsHalfAnArc_SoTheWispStaysTheLasers()
        {
            CombatRules rules = Rules();
            Assert.AreEqual(0.5f, rules.FamilyFactor(DamageType.Arc, CreatureFamily.Energy), 0.0001f);
            Assert.AreEqual(1f, rules.FamilyFactor(DamageType.Arc, CreatureFamily.None), 0.0001f);
            var wisps = new RoleScenario { Trait = EnemyTraits.None, Enemy = "Wisp", Count = 4, Spacing = 0.8f, Moving = true, Margin = 1f };
            EnemyDefinition wisp = RoleMatrix.Enemy(wisps.Enemy);
            foreach (RoleChecks.Moment moment in RoleChecks.Moments)
            {
                float tesla = 0f;
                float laser = 0f;
                foreach (RoleMatrix.Source tower in RoleMatrix.Towers(rules, moment.Level))
                {
                    float rate = tower.Kind == RoleMatrix.SourceKind.Tower ? RoleChecks.Rate(tower, wisps, wisp, rules, moment) : 0f;
                    tesla = tower.Id == "Tesla" ? rate : tesla;
                    laser = tower.Id == "Laser" ? rate : laser;
                }

                Assert.GreaterOrEqual(laser, tesla * 1.3f, $"{moment.Name}: four Wisps, the Laser {laser:0.000} per 100 coins a second, the Tesla {tesla:0.000}");
            }
        }
    }
}
