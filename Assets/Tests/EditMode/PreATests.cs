using System.Collections.Generic;
using Game.Balance;
using Game.Drones;
using Game.Economy;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round S5 Pre-A, the housekeeping before Crystal Plains 7 to 20: the shared difficulty scale is frozen (D15), the
    /// research budget counts the Acid Sprayer's upgrades before the tower exists (D13) and the upgrade screen does not
    /// show them yet, a searched plan builds at most four kinds of gun with one for every role the level asks for, and a
    /// level may start with drone energy of its own.
    /// </summary>
    public sealed class PreATests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const int Medium = 1;
        private static readonly BalanceRules Rules = BalanceRules.Default;

        // ---- D15: the shared scale ------------------------------------------------------------------------------------

        [Test]
        public void DifficultyScale_IsFrozenForS5()
        {
            // Frozen 2026-11-27 (S5_decisions D15): a level is moved by its own scalar, start money and script. Changing one
            // of these four moves every measured level; that is a curator's decision, not a tuning step.
            CollectionAssert.AreEqual(new[] { 1.23f, 1.634f, 1.074f, 1.38f }, Rules.DifficultyScale);
        }

        [Test]
        public void HumanRamp_IsPerLevelOfAContinent_AndStopsAtItsCeiling()
        {
            for (int d = 0; d < Rules.HumanSurplus.Length; d++)
            {
                Assert.Less(Rules.HumanSurplusAt(d, 13), Rules.HumanSurplusAt(d, 12), "the fourteenth level still asks more than the thirteenth");
                Assert.AreEqual(Rules.HumanSurplusAt(d, 14), Rules.HumanSurplusAt(d, 19), 1e-5f, "from the fifteenth level on the ramp is at its ceiling");
            }
        }

        // ---- D13: research budget 844 ---------------------------------------------------------------------------------

        [Test]
        public void ResearchBudget_CountsSevenTowers_TheSprayerAheadOfItsTower()
        {
            Assert.AreEqual(844, FinalePlan.CrystalPlainsResearchBudget);
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceStages.UpgradesPath);
            foreach (PlannedUpgradeTower planned in LevelSpecs.CrystalPlanned)
            {
                Assert.AreEqual(0, LevelSpecs.ContinentOfTower(planned.Id), planned.Id + " is paid by Crystal Plains");
                int firstThree = 0;
                int found = 0;
                foreach (UpgradeDefinition upgrade in catalog.Upgrades)
                {
                    if (upgrade.TowerId != planned.Id)
                    {
                        continue;
                    }

                    found++;
                    Assert.AreEqual(0, upgrade.Continent, upgrade.Id);
                    firstThree += upgrade.CostForNextLevel(0) + upgrade.CostForNextLevel(1) + upgrade.CostForNextLevel(2);
                }

                Assert.AreEqual(3, found, planned.Id + " has damage, range and fire rate (run ApplyPreA.cs)");
                Assert.AreEqual(96, firstThree, planned.Id + ": tiers one to three cost what every tower's do");
            }
        }

        [Test]
        public void Levels_PayTheBudgetsResearch()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(false);
            int checkedLevels = 0;
            for (int i = 0; i < loaded.Catalog.Nodes.Count; i++)
            {
                MapNode node = loaded.Catalog.Nodes[i];
                if (node.Level == null || WaveScripts.ByKey(node.Level.name.Substring("Level_".Length)) == null)
                {
                    continue;
                }

                int index = i - loaded.Catalog.FirstNode(node.Region);
                Assert.AreEqual(BalanceSheet.Research(node.Region, index), node.Level.Reward.ResearchPoints, node.Level.name + " (run ApplyPreA.cs)");
                checkedLevels++;
            }

            Assert.Greater(checkedLevels, 0);
        }

        [Test]
        public void UpgradeScreen_ListsNoUpgradeOfATowerThatIsNotBuilt_AndSellsNoneOfATowerNotOwned()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceStages.UpgradesPath);
            var progress = new ProgressService(new MemorySave(), new[] { "PulseRifle" });
            int planned = 0;
            foreach (UpgradeDefinition upgrade in catalog.Upgrades)
            {
                if (!upgrade.IsInCampaign)
                {
                    continue;
                }

                bool built = string.IsNullOrEmpty(upgrade.TowerId) || AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>($"{DataRoot}/Towers/{upgrade.TowerId}.asset") != null;
                if (!built)
                {
                    planned++;
                    Assert.IsFalse(UpgradeOffer.IsListed(upgrade, built), upgrade.Id + " has no tower to show yet");
                    Assert.IsFalse(UpgradeOffer.IsForSale(upgrade, built, progress), upgrade.Id);
                }

                if (upgrade.TowerId == "Tesla")
                {
                    Assert.IsTrue(UpgradeOffer.IsListed(upgrade, built), "a built tower the player does not own yet is shown, locked");
                    Assert.IsFalse(UpgradeOffer.IsForSale(upgrade, built, progress), "and not sold");
                }

                if (upgrade.TowerId == "PulseRifle" || upgrade.Id == "BaseHealth")
                {
                    Assert.IsTrue(UpgradeOffer.IsForSale(upgrade, built, progress), upgrade.Id);
                }
            }

            // A planned tower that has been built since (the Acid Sprayer, S5 round M2) is no longer without one.
            int unbuilt = 0;
            foreach (PlannedUpgradeTower tower in LevelSpecs.CrystalPlanned)
            {
                if (AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>($"{DataRoot}/Towers/{tower.Id}.asset") == null)
                {
                    unbuilt++;
                }
            }

            Assert.AreEqual(3 * unbuilt, planned, "the planned towers' upgrades are the only ones without a tower");
        }

        private sealed class MemorySave : Game.Platform.ISaveService
        {
            private readonly Dictionary<string, string> _store = new Dictionary<string, string>();

            public void Save<T>(string key, T data) => _store[key] = JsonUtility.ToJson(data);

            public bool TryLoad<T>(string key, out T data)
            {
                data = default;
                if (!_store.TryGetValue(key, out string json))
                {
                    return false;
                }

                data = JsonUtility.FromJson<T>(json);
                return true;
            }
        }

        // ---- the plan search's tower type cap -------------------------------------------------------------------------

        private static readonly string[] FiveGuns = { "Gun", "Cannon", "Laser", "Flak", "Tesla" };
        private static readonly List<string[]> FourRoles = new List<string[]>
        {
            new[] { "Gun", "Laser" }, new[] { "Cannon", "Tesla" }, new[] { "Cannon" }, new[] { "Flak" },
        };

        [Test]
        public void TowerTypeCap_LeavesASmallRosterAlone_AndDrawsNothing()
        {
            var random = new System.Random(5);
            var twin = new System.Random(5);
            string[] types = TowerTypeCap.Pick(new[] { "Gun", "Cannon", "Laser", "Flak" }, FourRoles, Rules.PlanTowerTypeCap, random);
            Assert.IsEmpty(types, "four guns owned: every one may be built");
            Assert.AreEqual(twin.Next(), random.Next(), "an uncapped search samples exactly what it sampled before the cap");
        }

        [Test]
        public void TowerTypeCap_GivesOneGunPerRoleAsked_AndAtMostFourTypes()
        {
            Assert.AreEqual(4, Rules.PlanTowerTypeCap);
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 200; seed++)
            {
                string[] types = TowerTypeCap.Pick(FiveGuns, FourRoles, Rules.PlanTowerTypeCap, new System.Random(seed));
                Assert.IsNull(TowerTypeCap.Check(types, FourRoles, Rules.PlanTowerTypeCap), string.Join(",", types));
                Assert.AreEqual(types.Length, new HashSet<string>(types).Count, "no type twice");
                CollectionAssert.Contains(types, "Flak", "the only sky gun is always in");
                seen.UnionWith(types);
            }

            CollectionAssert.AreEquivalent(FiveGuns, seen, "over many plans every gun gets its turn");
            Assert.IsNotNull(TowerTypeCap.Check(FiveGuns, FourRoles, Rules.PlanTowerTypeCap), "five types break the cap");
            Assert.IsNotNull(TowerTypeCap.Check(new[] { "Gun", "Laser", "Tesla" }, FourRoles, Rules.PlanTowerTypeCap), "no sky gun and no armour gun");
        }

        [Test]
        public void EveryCell_AsksForRolesItsRosterCanServe_AndACappedStrategyBuildsOnlyItsTypes()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            Game.Core.CombatRules combat = RoleMatrix.Rules();
            int index = 0;
            LevelDefinition last = null;
            int lastIndex = 0;
            foreach (MapNode node in loaded.Catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
                {
                    LevelInput input = loaded.Model.InputFor(index, d);
                    List<string[]> roleGuns = PlanRoles.RoleGuns(node.Level, loaded.Catalog.Difficulties[d], input.Towers, combat);
                    Assert.IsNotEmpty(roleGuns, $"{node.Level.name} difficulty {d}: its creatures ask for some gun the player owns");
                    List<string> guns = input.Towers.FindAll(t => t.IsGun).ConvertAll(t => t.Id);
                    string[] types = TowerTypeCap.Pick(guns, roleGuns, Rules.PlanTowerTypeCap, new System.Random(index * 7 + d));
                    Assert.IsTrue(types.Length == 0 ? guns.Count <= Rules.PlanTowerTypeCap : TowerTypeCap.Check(types, roleGuns, Rules.PlanTowerTypeCap) == null, $"{node.Level.name} difficulty {d}: {string.Join(",", types)}");
                }

                last = node.Level;
                lastIndex = index;
                index++;
            }

            // The executor judges a strategy with a type list as a player who owns only those guns.
            Assert.IsNotNull(last);
            LevelInput level = loaded.Model.InputFor(lastIndex, Medium);
            string only = level.Towers.Find(t => t.IsGun && Layer.Has(t.Targets, Layer.Ground)).Id;
            var search = new PlanSearchInput
            {
                LevelKey = last.name,
                Difficulty = Medium,
                Level = level,
                Waves = BalanceStages.Waves(loaded.Model, last, loaded.Catalog.Difficulties[Medium]),
                Stats = loaded.Model.Difficulties[Medium],
                Judge = loaded.Model.Rules.HumanWithHero(),
                Cap = loaded.Model.Rules.HeroCapFor(Medium),
            };
            StrategySpec capped = StrategySpec.Creative(last.name, Medium);
            capped.Types = new[] { only };
            PlanOutcome outcome = StrategyExecutor.Evaluate(search, capped);
            int builds = 0;
            foreach (PlanStep step in outcome.Plan.Steps)
            {
                if (step.Kind == PlanStep.Build)
                {
                    builds++;
                    Assert.AreEqual(only, step.Item, "a strategy that lists one gun builds no other");
                }
            }

            Assert.Greater(builds, 0);
            Assert.Greater(level.Towers.FindAll(t => t.IsGun).Count, 1, "the level's own input keeps every tower");
        }

        // ---- per-level start energy -----------------------------------------------------------------------------------

        [Test]
        public void DroneEnergyTiming_CountsSecondsAndWaveLumps_FromTheFirstWave()
        {
            // 40 s a wave at 0.5 a second plus 10 a wave is 30 a wave: 100 is there in the fourth wave.
            var starts = new List<float> { 8f, 48f, 88f, 128f, 168f, 208f };
            Assert.AreEqual(4, DroneEnergyTiming.FirstAffordableWave(0, 0.5f, 10, 250, 100, starts, 248f));
            Assert.AreEqual(3, DroneEnergyTiming.FirstAffordableWave(15, 0.5f, 10, 250, 100, starts, 248f), "a start of 15 brings it a wave forward");
            Assert.AreEqual(1, DroneEnergyTiming.FirstAffordableWave(100, 0.5f, 10, 250, 100, starts, 248f), "a level that starts with the price has it at once");
            Assert.AreEqual(0, DroneEnergyTiming.FirstAffordableWave(0, 0.1f, 0, 250, 100, starts, 248f), "too slow for this level");
            Assert.AreEqual(0, DroneEnergyTiming.FirstAffordableWave(0, 0.5f, 10, 90, 100, starts, 248f), "a price above the cap is never met");
            Assert.AreEqual(0, DroneEnergyTiming.FirstAffordableWave(0, 0.5f, 10, 250, 100, new List<float>(), 0f));
        }

        [Test]
        public void Levels_StartOnTheDifficultysEnergy_UnlessTheySetTheirOwn()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(false);
            DifficultyProfile medium = loaded.Catalog.Difficulties[Medium];
            var report = new System.Text.StringBuilder("[PreA] first repair drone affordable on Medium, by wave: ");
            int index = 0;
            foreach (MapNode node in loaded.Catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
                {
                    DifficultyProfile difficulty = loaded.Catalog.Difficulties[d];
                    Assert.AreEqual(StartEnergyRule.For(node.Level, difficulty), loaded.Model.InputFor(index, d).StartEnergy, $"{node.Level.name} {difficulty.name}: the model starts with the level's store");
                    Assert.LessOrEqual(StartEnergyRule.For(node.Level, difficulty), difficulty.DroneEnergyCap, node.Level.name);
                }

                if (node.Level.RepairDrone != null)
                {
                    int wave = WaveTiming.FirstDroneWave(node.Level, medium, node.Level.RepairDrone);
                    report.Append(node.Level.name).Append(' ').Append(wave).Append("; ");
                    Assert.Greater(wave, 0, node.Level.name + ": the repair drone is affordable before the level ends");
                }

                index++;
            }

            Debug.Log(report.ToString());
            System.IO.File.WriteAllText("Tools/PlayTest/rPreA_first_drone_wave.txt", report.ToString() + "\n");
        }

        [Test]
        public void ALevelsOwnStartEnergy_WinsOverTheDifficultys_AndBringsTheDroneForward()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_03.asset");
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            var hard = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Hard.asset");
            var drone = AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/RepairDrone.asset");
            LevelDefinition copy = Object.Instantiate(level);
            try
            {
                Assert.AreEqual(medium.DroneEnergyStart, StartEnergyRule.For(copy, medium));
                int before = WaveTiming.FirstDroneWave(copy, medium, drone);
                var so = new SerializedObject(copy);
                SerializedProperty list = so.FindProperty("_startEnergy");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).FindPropertyRelative("Difficulty").objectReferenceValue = medium;
                list.GetArrayElementAtIndex(0).FindPropertyRelative("Energy").intValue = 60;
                so.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsTrue(copy.TryGetStartEnergy(medium, out int own));
                Assert.AreEqual(60, own);
                Assert.AreEqual(60, StartEnergyRule.For(copy, medium), "the level's own figure wins");
                Assert.AreEqual(hard.DroneEnergyStart, StartEnergyRule.For(copy, hard), "another difficulty keeps its own");
                Assert.Less(WaveTiming.FirstDroneWave(copy, medium, drone), before, "the first repair drone comes a wave or more sooner");
                Assert.AreEqual(0, StartEnergyRule.For(copy, null));
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }
    }
}
