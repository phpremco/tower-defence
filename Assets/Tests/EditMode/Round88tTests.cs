using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Drones;
using Game.Editor;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88t. Drones on their own in-level energy (Remco 2026-11-25: "I never feel room to spend money on drones;
    /// it should be a boon, not at the cost of my defence"): energy builds by the second and by the wave up to a cap,
    /// a launch takes energy and never money, no drone is free at the start, and the Drones panel lights a card by
    /// energy alone. View: an arc of charge stays rooted in what throws it while that moves (the Core Wisp's volley).
    /// </summary>
    public sealed class Round88tTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard", "Psycho" };
        private static readonly string[] Drones = { "RepairDrone", "HarvestDrone", "AttackDrone" };
        private const int Medium = 1;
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

        [Test]
        public void Energy_BuildsBySecondAndByWave()
        {
            var energy = new DroneEnergy(0, 0.5f, 10, 250);
            Assert.AreEqual(0, energy.Stored, "nothing at the start");
            int told = -1;
            energy.Changed += stored => told = stored;

            energy.Tick(10f);
            Assert.AreEqual(5, energy.Stored, "half a point a second");
            Assert.AreEqual(5, told, "the HUD hears the new number");

            energy.WaveFinished();
            Assert.AreEqual(15, energy.Stored, "ten for a wave that has come out");

            for (int i = 0; i < 600; i++)
            {
                energy.Tick(1f / 60f);
            }

            Assert.AreEqual(20, energy.Stored, "frame-sized steps add up to the same ten seconds");
        }

        [Test]
        public void Energy_StopsAtItsCap()
        {
            var energy = new DroneEnergy(0, 0.5f, 10, 250);
            energy.Tick(10000f);
            Assert.AreEqual(250, energy.Stored);
            energy.WaveFinished();
            Assert.AreEqual(250, energy.Stored, "a wave adds nothing over the cap");
            Assert.AreEqual(1f, energy.Fill, 1e-4f);
            Assert.IsTrue(energy.TrySpend(100));
            Assert.AreEqual(150, energy.Stored, "and the store fills again from where a launch left it");
        }

        [Test]
        public void Energy_IsNeverOverdrawn_AndTheTestModeNeverPays()
        {
            var energy = new DroneEnergy(0, 0.5f, 10, 250);
            energy.Tick(100f);
            Assert.IsFalse(energy.CanAfford(100), "50 in store");
            Assert.IsFalse(energy.TrySpend(100));
            Assert.AreEqual(50, energy.Stored, "a refused launch takes nothing");

            var endless = new DroneEnergy(0, 0f, 0, 250, infinite: true);
            Assert.IsTrue(endless.TrySpend(150), "infinite money means infinite energy: the test mode launches at once");
            Assert.AreEqual(0, endless.Stored);
        }

        [Test]
        public void NoDroneIsFreeAtTheStart_OnAnyDifficulty()
        {
            int cheapest = int.MaxValue;
            int dearest = 0;
            foreach (string id in Drones)
            {
                var drone = AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/{id}.asset");
                Assert.IsNotNull(drone, id);
                Assert.Greater(drone.EnergyCost, 0, id + " costs energy");
                cheapest = Mathf.Min(cheapest, drone.EnergyCost);
                dearest = Mathf.Max(dearest, drone.EnergyCost);
            }

            foreach (string id in Difficulties)
            {
                var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/{id}.asset");
                Assert.IsNotNull(profile, id);
                Assert.Less(profile.DroneEnergyStart, cheapest, id + ": the start energy buys no drone");
                Assert.GreaterOrEqual(profile.DroneEnergyCap, dearest, id + ": the cap holds the dearest drone");
                Assert.Greater(profile.DroneEnergyPerSecond, 0f, id + ": energy builds over time");
                Assert.Greater(profile.DroneEnergyPerWave, 0, id + ": and with every wave");
            }
        }

        [Test]
        public void TheData_CarriesTheRules()
        {
            BalanceRules rules = BalanceRules.Default;
            for (int d = 0; d < Difficulties.Length; d++)
            {
                var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/{Difficulties[d]}.asset");
                float factor = rules.DroneEnergyFactorFor(d);
                Assert.AreEqual(rules.DroneEnergyStart, profile.DroneEnergyStart, Difficulties[d]);
                Assert.AreEqual(rules.DroneEnergyPerSecond * factor, profile.DroneEnergyPerSecond, 1e-4f, Difficulties[d] + ": run ApplyRound88t.cs");
                Assert.AreEqual(Mathf.RoundToInt(rules.DroneEnergyPerWave * factor), profile.DroneEnergyPerWave, Difficulties[d]);
                Assert.AreEqual(rules.DroneEnergyCap, profile.DroneEnergyCap, Difficulties[d]);
            }

            Assert.AreEqual(rules.RepairDroneEnergy, Drone("RepairDrone").EnergyCost);
            Assert.AreEqual(rules.HarvestDroneEnergy, Drone("HarvestDrone").EnergyCost);
            Assert.AreEqual(rules.AttackDroneEnergy, Drone("AttackDrone").EnergyCost);
            Assert.AreEqual(rules.HarvestLoad, Drone("HarvestDrone").HarvestValue, "the harvester's load: run ApplyRound88t.cs");
        }

        // A harvester that costs no money must not pay like the one that cost 150 coins.
        [Test]
        public void TheFreeHarvester_BringsLighterLoads()
        {
            BalanceRules rules = BalanceRules.Default;
            const int boughtDroneLoad = 10;
            Assert.Less(rules.HarvestLoad, boughtDroneLoad, "lighter than the load of the drone that was bought with coins");
            Assert.Greater(rules.HarvestLoad, 0, "and it still earns money: that is its job");
        }

        // The pace Remco approved: slow. At the 33 to 40 seconds a wave takes in play the cheapest drone's energy is
        // there after three to four waves (so during wave 4 or 5) and a second drone's after seven to nine.
        [Test]
        public void TheFirstDroneComesAroundWaveFour_TheSecondAroundWaveEight()
        {
            BalanceRules rules = BalanceRules.Default;
            for (int d = 0; d < Difficulties.Length; d++)
            {
                string id = Difficulties[d];
                var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/{id}.asset");
                // Psycho charges faster by its factor (its start money counted on an early harvester); the pace is
                // judged without it, and even with it no drone comes before two waves are out.
                float factor = rules.DroneEnergyFactorFor(d);
                foreach (float waveSeconds in new[] { 33f, 40f })
                {
                    float perWave = profile.DroneEnergyPerSecond * waveSeconds + profile.DroneEnergyPerWave;
                    float first = (Drone("RepairDrone").EnergyCost - profile.DroneEnergyStart) / perWave;
                    float second = (Drone("RepairDrone").EnergyCost + Drone("HarvestDrone").EnergyCost - profile.DroneEnergyStart) / perWave;
                    Assert.That(first * factor, Is.InRange(2.5f, 4.5f), $"{id}, {waveSeconds} s a wave: waves until the first drone");
                    Assert.That(second * factor, Is.InRange(6.5f, 9.5f), $"{id}, {waveSeconds} s a wave: waves until the second drone");
                    Assert.GreaterOrEqual(first, 2f, $"{id}, {waveSeconds} s a wave: no drone in the first two waves");
                }
            }
        }

        [Test]
        public void ALaunch_IsDecidedByEnergyAndBays_NeverByMoney()
        {
            DroneDefinition repair = Drone("RepairDrone");
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_03.asset");
            var poor = new Wallet(0, false);
            var context = new LevelContext(level, medium, poor, null, null, null, null, null, null, null, 16, false);

            Assert.IsFalse(context.CanLaunch(repair), "no energy yet: the card is dark");
            context.DroneEnergy.Tick(120f);
            context.DroneEnergy.WaveFinished();
            context.DroneEnergy.WaveFinished();
            context.DroneEnergy.WaveFinished();
            context.DroneEnergy.WaveFinished();
            Assert.GreaterOrEqual(context.DroneEnergy.Stored, repair.EnergyCost);
            Assert.IsTrue(context.CanLaunch(repair), "with the energy in store the card is lit, with an empty purse");

            context.SetActiveDrones(repair, context.MaxDrones(repair));
            Assert.IsFalse(context.CanLaunch(repair), "every bay taken");

            var rich = new LevelContext(level, medium, new Wallet(100000, false), null, null, null, null, null, null, null, 16, false);
            Assert.IsFalse(rich.CanLaunch(repair), "money buys no drone");
        }

        [Test]
        public void TheDroneController_TakesEnergy_AndLeavesThePurseAlone()
        {
            DroneDefinition repair = Drone("RepairDrone");
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_03.asset");
            var wallet = new Wallet(500, false);
            var targets = new TargetRegistry();
            var field = new GameObject("Field");
            _made.Add(field);
            var context = new LevelContext(level, medium, wallet, null, targets, new StructureRegistry(), new ProjectilePool(targets, field.transform), null, null, null, 16, false);
            var controller = field.AddComponent<DroneController>();
            controller.Initialize(context, field.transform);

            context.DroneRequested.Raise(repair);
            Assert.AreEqual(0, context.ActiveDrones(repair), "no drone without energy, whatever the purse holds");
            Assert.AreEqual(500, wallet.Money);

            context.DroneEnergy.Add(repair.EnergyCost + 20);
            context.DroneRequested.Raise(repair);
            Assert.AreEqual(1, context.ActiveDrones(repair), "launched");
            Assert.AreEqual(20, context.DroneEnergy.Stored, "its price came out of the energy");
            Assert.AreEqual(500, wallet.Money, "and not a coin out of the purse");

            context.WaveFinished.Raise(1);
            Assert.AreEqual(20 + medium.DroneEnergyPerWave, context.DroneEnergy.Stored, "a wave that has come out pays its lump");
        }

        [Test]
        public void TheModel_ReadsEnergyFromTheData()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_03.asset");
            var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            DifficultyStats medium = BalanceLedger.Stats(profile, 1);
            Assert.AreEqual(profile.DroneEnergyStart, medium.DroneEnergyStart);
            Assert.AreEqual(profile.DroneEnergyPerSecond, medium.DroneEnergyPerSecond, 1e-5f);
            Assert.AreEqual(profile.DroneEnergyPerWave, medium.DroneEnergyPerWave);
            Assert.AreEqual(profile.DroneEnergyCap, medium.DroneEnergyCap);

            DroneStats repair = BalanceLedger.Drones(level).Find(d => d.Role == DroneRole.Repair);
            Assert.IsNotNull(repair, "Shard Ridge offers the repair drone");
            Assert.AreEqual(Drone("RepairDrone").EnergyCost, repair.EnergyCost, "the model prices a drone in energy");
        }

        // On paper as in play: a plan's drone waits for its energy, holds no money step back and takes no coin.
        [Test]
        public void OnPaper_ADroneStepWaitsForEnergy_AndCostsNoMoney()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            Assert.IsNotNull(loaded.Catalog, "Run Tools/Generate/Scenes and Starter Data first.");
            int index = -1;
            LevelDefinition level = null;
            int at = 0;
            foreach (MapNode node in loaded.Catalog.Nodes)
            {
                if (node.Level != null && node.Level.name == "Level_C1_03")
                {
                    index = at;
                    level = node.Level;
                }

                at += node.Level != null ? 1 : 0;
            }

            Assert.IsNotNull(level, "Shard Ridge is in the catalog");
            LevelInput input = loaded.Model.InputFor(index, Medium);
            List<WaveSpec> waves = BalanceStages.Waves(loaded.Model, level, loaded.Catalog.Difficulties[Medium]);
            BalanceRules judge = loaded.Model.Rules.HumanWithHero();
            float cap = loaded.Model.Rules.HeroCapFor(Medium);
            DifficultyStats medium = loaded.Model.Difficulties[Medium];
            TowerStats gun = input.Towers.Find(t => t.IsGun);
            Cell spot = input.Geometry.Rank(gun.Levels[0].Range, false, gun.Splash > 0f)[0];
            DroneStats repair = input.Drones.Find(d => d.Role == DroneRole.Repair);
            Assert.IsNotNull(repair);

            PlanStep Build() => new PlanStep { Kind = PlanStep.Build, Item = gun.Id, X = spot.X, Y = spot.Y, Wave = 1 };
            PlanOutcome alone = PlanEvaluator.Evaluate(input, waves, medium, judge, new PlanSpec { Steps = new[] { Build() } }, cap);
            PlanOutcome with = PlanEvaluator.Evaluate(input, waves, medium, judge, new PlanSpec { Steps = new[] { new PlanStep { Kind = PlanStep.Drone, Item = repair.Id, Wave = 1 }, Build() } }, cap);

            Assert.AreEqual(1, with.Lines[0].Towers, "the gun is built in wave 1: the drone ahead of it in the plan does not hold it up");
            Assert.AreEqual(alone.Lines[0].Spent, with.Lines[0].Spent, "and wave 1 spends the gun's price, nothing for the drone");
            Assert.AreEqual(2, with.StepsTaken, "the drone is launched later, when its energy is there");
            Assert.AreEqual(0, with.StepsBlocked);
            int spentAlone = 0;
            int spentWith = 0;
            for (int i = 0; i < waves.Count; i++)
            {
                spentAlone += alone.Lines[i].Spent;
                spentWith += with.Lines[i].Spent;
            }

            Assert.AreEqual(spentAlone, spentWith, "the whole level through, the drone took no coin");

            var dry = new DifficultyStats { Id = medium.Id, Index = medium.Index, Health = medium.Health, Count = medium.Count, Interval = medium.Interval, StructureDamage = medium.StructureDamage, Income = medium.Income, StartMoney = medium.StartMoney, BossHealth = medium.BossHealth, BossEscort = medium.BossEscort, EscortWorth = medium.EscortWorth, PlatedHealth = medium.PlatedHealth };
            PlanOutcome never = PlanEvaluator.Evaluate(input, waves, dry, judge, new PlanSpec { Steps = new[] { new PlanStep { Kind = PlanStep.Drone, Item = repair.Id, Wave = 1 }, Build() } }, cap);
            Assert.AreEqual(1, never.StepsTaken, "without energy the drone never flies");
            Assert.AreEqual(1, never.StepsBlocked);
            Assert.AreEqual(1, never.Lines[0].Towers, "and the gun is still built");
        }

        // The arc of a charge is rooted in its thrower for as long as it shows (Remco's screenshot: the Core Wisp's arcs
        // started from a point it had left behind).
        [Test]
        public void AnArc_FollowsItsThrower_WhileItMoves()
        {
            var field = new GameObject("Field");
            _made.Add(field);
            var thrower = new GameObject("Thrower");
            _made.Add(thrower);
            thrower.transform.position = new Vector3(2f, 1f, 3f);
            EnemyBoltView bolt = EnemyBoltView.Create(field.transform, Color.magenta, StrikeTheme.Arc);
            var target = new Vector3(8f, 0.5f, 3f);
            bolt.Lob(thrower.transform.position, target, 1f, 0.5f, 0.6f);
            bolt.Follow(thrower.transform);

            MethodInfo late = typeof(EnemyBoltView).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(late);
            late.Invoke(bolt, null);
            LineRenderer arc = bolt.transform.Find("Arc").GetComponent<LineRenderer>();
            Assert.Less(Vector3.Distance(arc.GetPosition(0), thrower.transform.position), 1e-3f, "the arc leaves the thrower");

            thrower.transform.position = new Vector3(3.5f, 1.4f, 2f);
            late.Invoke(bolt, null);
            Assert.Less(Vector3.Distance(arc.GetPosition(0), thrower.transform.position), 1e-3f, "and still does after the thrower has moved on");
            Assert.Less(Vector3.Distance(bolt.Start, thrower.transform.position), 1e-3f);
        }

        // A thrown thing has left the body: it is not dragged along when its thrower walks on.
        [Test]
        public void AThrownGlob_IsNotTiedToItsThrower()
        {
            var field = new GameObject("Field");
            _made.Add(field);
            var thrower = new GameObject("Thrower");
            _made.Add(thrower);
            EnemyBoltView bolt = EnemyBoltView.Create(field.transform, Color.green, StrikeTheme.Acid);
            bolt.Lob(Vector3.zero, new Vector3(4f, 0f, 0f), 1f, 0.5f, 0.6f);
            bolt.Follow(thrower.transform);
            thrower.transform.position = new Vector3(0f, 0f, 5f);
            Assert.AreEqual(Vector3.zero, bolt.Start);
        }

        private static DroneDefinition Drone(string id) => AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/{id}.asset");
    }
}
