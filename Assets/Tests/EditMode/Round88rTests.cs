using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Drones;
using Game.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88r. Remco after Shard Ridge on Hard: no creature attacks a drone (it is on no list a creature picks a
    /// target from), Hard's plated walkers a tick tougher (<see cref="BalanceRules.PlatedHealth"/> 1.3), every attack
    /// in the look of its creature (<see cref="StrikeTheme"/>, a warm strike colour, a mark with the edge of what is
    /// coming), and a boss tells its blows on a gate and the base as it tells its blows on a gun.
    /// </summary>
    public sealed class Round88rTests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string DroneFolder = "Assets/_Project/Data/Drones";

        private readonly List<Object> _made = new List<Object>();

        private static EnemyDefinition Enemy(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static IEnumerable<EnemyDefinition> Enemies()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyFolder }))
            {
                yield return AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        [Test]
        public void Drones_AreOnNoListACreaturePicksATargetFrom()
        {
            var structures = new StructureRegistry();
            var world = new DroneWorld(Vector3.zero, structures, new RepairDispatcher(structures), new TargetRegistry(), null, new Vector3[0]);
            foreach (string id in new[] { "RepairDrone", "HarvestDrone", "AttackDrone" })
            {
                var definition = AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DroneFolder}/{id}.asset");
                Assert.IsNotNull(definition, id);
                var go = new GameObject(id);
                _made.Add(go);
                go.AddComponent<Drone>().Initialize(definition, new Vector3(1f, 0f, 1f), DroneModifiers.None, world);
            }

            Assert.AreEqual(0, structures.Count, "a drone joined the registry every creature and every boss power aims from");
            Assert.IsNull(structures.FindNearest(Vector3.zero, 100f), "nothing to strike, brace at or stop for");
            var found = new List<IStructure>();
            structures.FindNearest(Vector3.zero, 100f, 8, found, openOnly: true);
            Assert.AreEqual(0, found.Count, "a braced blow and a volley find no drone");
            Assert.AreEqual(0, structures.DamageInRadius(Vector3.zero, 100f, 50f), "a pulse catches no drone");
        }

        [Test]
        public void ACreatureWalksPastADrone_WithoutStoppingOrStriking()
        {
            var structures = new StructureRegistry();
            var world = new DroneWorld(Vector3.zero, structures, new RepairDispatcher(structures), new TargetRegistry(), null, new Vector3[0]);
            var droneObject = new GameObject("Drone");
            _made.Add(droneObject);
            var drone = droneObject.AddComponent<Drone>();
            drone.Initialize(AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DroneFolder}/RepairDrone.asset"), new Vector3(0.5f, 0f, 3f), DroneModifiers.None, world);
            float hull = drone.Health.Current;

            foreach (string id in new[] { "Cragback", "Skyray" })
            {
                var go = new GameObject(id);
                _made.Add(go);
                var enemy = go.AddComponent<Enemy>();
                bool braced = false;
                enemy.Braced += (_, _) => braced = true;
                enemy.Initialize(Enemy(id), new[] { Vector3.zero, new Vector3(0f, 0f, 100f) }, 1f, 1f, 0f, new TargetRegistry(), structures);
                for (int i = 0; i < 200; i++)
                {
                    enemy.Step(0.05f);
                    Assert.IsFalse(enemy.IsStriking, $"{id} stood still at a drone");
                }

                Assert.IsFalse(braced, $"{id} braced at a drone");
                Assert.Greater(enemy.Position.z, 3f, $"{id} walked on past the drone");
            }

            Assert.AreEqual(hull, drone.Health.Current, 0.0001f, "the drone took a blow");
        }

        [Test]
        public void PlatedHealth_OnHard_IsOnePointThree_AndOneElsewhere()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(1f, rules.PlatedHealthFor(0), 0.0001f, "Easy");
            Assert.AreEqual(1f, rules.PlatedHealthFor(1), 0.0001f, "Medium");
            Assert.AreEqual(1.3f, rules.PlatedHealthFor(2), 0.0001f, "Hard");
            Assert.AreEqual(1f, rules.PlatedHealthFor(3), 0.0001f, "Psycho");
            var hard = AssetDatabase.LoadAssetAtPath<Game.Levels.DifficultyProfile>("Assets/_Project/Data/Difficulty/Hard.asset");
            Assert.AreEqual(1.3f, hard.PlatedHealth, 0.0001f, "the profile the spawner and the ledger read (run ApplyWaves)");
            Assert.AreEqual(1.3f, hard.PlatedHealthFor(Enemy("Cragback")), 0.0001f, "the lava rock itself");
        }

        [Test]
        public void EveryKindThatAttacks_StrikesInAWarmColour()
        {
            foreach (EnemyDefinition enemy in Enemies())
            {
                if (enemy.Attacks)
                {
                    Assert.IsTrue(EnemyDefinition.IsAlienWarm(enemy.StrikeColor), $"{enemy.name} strikes in a cool or grey colour ({enemy.StrikeColor})");
                }
            }
        }

        [Test]
        public void EveryKindThatAttacks_HasTheThemeOfWhatItIs()
        {
            // Written out, not derived: the table is the design. A kind that attacks and is not here fails below.
            var themes = new Dictionary<string, StrikeTheme>
            {
                { "Cragback", StrikeTheme.Molten }, { "Shalebat", StrikeTheme.Molten },
                { "Wisp", StrikeTheme.Arc }, { "CoreWisp", StrikeTheme.Arc }, { "StormMatriarch", StrikeTheme.Arc }, { "SealedOne", StrikeTheme.Arc },
                { "Stinger", StrikeTheme.Acid }, { "Skyray", StrikeTheme.Acid }, { "SkySovereign", StrikeTheme.Acid }, { "Mirebat", StrikeTheme.Acid },
                { "Tidebat", StrikeTheme.Acid }, { "Mireleech", StrikeTheme.Acid }, { "Oozer", StrikeTheme.Acid }, { "SlimeMonarch", StrikeTheme.Acid },
                { "AcidEmpress", StrikeTheme.Acid }, { "BroodMother", StrikeTheme.Acid },
                { "Shardback", StrikeTheme.Crystal }, { "Glazeback", StrikeTheme.Crystal }, { "CrystalWarlord", StrikeTheme.Crystal }, { "ShardCrawler", StrikeTheme.Crystal },
                { "ShardRunner", StrikeTheme.Crystal }, { "Shattered", StrikeTheme.Crystal },
                { "Emberbat", StrikeTheme.Ember }, { "FireLarva", StrikeTheme.Ember }, { "CinderMatriarch", StrikeTheme.Ember }, { "Kilnstrider", StrikeTheme.Ember }, { "Slagstrider", StrikeTheme.Ember },
                { "Frostbat", StrikeTheme.Frost }, { "FrostWarden", StrikeTheme.Frost }, { "Shiverling", StrikeTheme.Frost },
                { "Hoarweaver", StrikeTheme.Frost }, { "HoarMatron", StrikeTheme.Frost }, { "Floebreaker", StrikeTheme.Frost },
                { "Mossbat", StrikeTheme.Spore }, { "Rotbloom", StrikeTheme.Spore },
                { "Dustbat", StrikeTheme.Dust }, { "Roller", StrikeTheme.Dust }, { "RollerKing", StrikeTheme.Dust }, { "Siftjaw", StrikeTheme.Dust }, { "Sandreaver", StrikeTheme.Dust },
                { "Skitter", StrikeTheme.Claw }, { "Prowler", StrikeTheme.Claw }, { "Bulwark", StrikeTheme.Claw }, { "PackAlpha", StrikeTheme.Claw },
                { "Lichenhide", StrikeTheme.Claw },
                { "HiveQueen", StrikeTheme.Claw }, { "Gravemaw", StrikeTheme.Claw },
            };
            foreach (EnemyDefinition enemy in Enemies())
            {
                if (!enemy.Attacks)
                {
                    continue;
                }

                Assert.IsTrue(themes.TryGetValue(enemy.name, out StrikeTheme theme), $"{enemy.name} attacks but has no strike look of its own (ProjectGenerator.StrikeLooks)");
                Assert.AreEqual(theme, enemy.StrikeTheme, $"{enemy.name} (run ApplyRound88o)");
            }
        }

        [Test]
        public void EveryTheme_HasALookOfItsOwn_AndTheChargeThrowsNothing()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(StrikeTheme)).Length, StrikeLook.Count, "a theme without a look");
            var seen = new HashSet<StrikeLook>();
            foreach (StrikeTheme theme in System.Enum.GetValues(typeof(StrikeTheme)))
            {
                StrikeLook look = StrikeLook.For(theme);
                Assert.IsTrue(seen.Add(look), $"{theme} shares another theme's look");
                Assert.Greater(look.Sparks + look.Chips, 0, $"{theme}: a blow that throws nothing");
                Assert.AreEqual(theme == StrikeTheme.Arc, look.Lightning, $"{theme}: only a charge jumps as an arc");
            }

            Assert.AreEqual(MarkEdge.Molten, StrikeLook.For(StrikeTheme.Molten).Edge, "the mark of lava has a crust");
            Assert.AreEqual(MarkEdge.Arc, StrikeLook.For(StrikeTheme.Arc).Edge, "the mark of a charge crackles");
            Assert.AreEqual(MarkEdge.Drip, StrikeLook.For(StrikeTheme.Acid).Edge, "the mark of acid drips");
            Assert.AreEqual(MarkEdge.Fangs, StrikeLook.For(StrikeTheme.Claw).Edge, "the mark of teeth is the maw");
        }

        [Test]
        public void EveryMarkEdge_HasItsOwnSharedMaterial()
        {
            var seen = new HashSet<Material>();
            foreach (MarkEdge edge in System.Enum.GetValues(typeof(MarkEdge)))
            {
                Material material = GlowDecal.StrikeMarkMaterial(edge);
                Assert.IsNotNull(material, edge.ToString());
                Assert.AreSame(material, GlowDecal.StrikeMarkMaterial(edge), $"{edge}: one material for every mark of this edge");
                Assert.IsTrue(seen.Add(material), $"{edge} wears another edge's material");
            }
        }

        [Test]
        public void ABossAtAGate_TellsEveryBlowBeforeItLands()
        {
            // The Shard Ridge bosses never strike a gun (they fight through their powers), so until this round nothing
            // of theirs ever laid a mark under a target.
            foreach (string id in new[] { "BroodMother", "CoreWisp" })
            {
                EnemyDefinition boss = Enemy(id);
                Assert.IsTrue(boss.IsBoss && boss.BlockadeDamage > 0f, id);
                var gate = new Gate { Position = new Vector3(0f, 0f, 3f) };
                var structures = new StructureRegistry();
                structures.Add(gate);
                var go = new GameObject(id);
                _made.Add(go);
                var enemy = go.AddComponent<Enemy>();
                var told = new List<float>();
                int blows = 0;
                enemy.SiegeBraced += (at, seconds) =>
                {
                    Assert.AreEqual(gate.Position, at, $"{id}: the mark lies under the gate");
                    told.Add(seconds);
                };
                enemy.Attacked += _ => blows++;
                enemy.Initialize(boss, new[] { Vector3.zero, new Vector3(0f, 0f, 100f) }, 1f, 1f, 0f, new TargetRegistry(), structures);
                for (int i = 0; i < 400 && blows < 3; i++)
                {
                    enemy.Step(0.05f);
                }

                Assert.GreaterOrEqual(blows, 3, $"{id} never bit the gate");
                Assert.IsTrue(enemy.IsBesieging, $"{id} stands at the gate");
                Assert.GreaterOrEqual(told.Count, blows - 1, $"{id}: every blow after the first is told as the one before it lands");
                foreach (float seconds in told)
                {
                    Assert.Greater(seconds, 0f, $"{id}: a blow told with no time to read it");
                }

                structures.Remove(gate);
                enemy.Step(0.05f);
                Assert.IsFalse(enemy.IsBesieging, $"{id}: the gate is gone and it walks on");
            }
        }

        [Test]
        public void APowerThatHurts_IsDrawnInTheStrikeLook_NotInACoolColour()
        {
            foreach (EnemyDefinition enemy in Enemies())
            {
                foreach (BossAbilityDefinition power in enemy.Abilities)
                {
                    bool hurts = power.Damage > 0f && (power.Kind == BossAbilityKind.Pulse || power.Kind == BossAbilityKind.Laser || power.Kind == BossAbilityKind.Volley);
                    Assert.AreEqual(hurts, power.HurtsStructures, $"{enemy.name}/{power.name}");
                    if (hurts)
                    {
                        Assert.IsTrue(enemy.Attacks, enemy.name);
                        Assert.IsTrue(EnemyDefinition.IsAlienWarm(enemy.StrikeColor), $"{enemy.name}: {power.name} would be drawn in a cool colour");
                    }
                }
            }
        }

        private sealed class Gate : IStructure
        {
            public Vector3 Position { get; set; }

            public bool IsAlive => true;

            public bool BlocksGround => true;

            public bool IsBase => false;

            public float HealthFraction => 1f;

            public void TakeDamage(float amount)
            {
            }

            public void Repair(float amount)
            {
            }
        }
    }
}
