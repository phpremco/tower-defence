using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Economy;
using Game.Editor;
using Game.Levels;
using Game.Platform;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Continent 2, Ashen Reach, as round C2-F0 lays its ground (TowerDefenseWorkers rC2P/PLAN_C2.md): an entry in every
    /// continent list, a roster that takes no gun away at the border, no newcomer flyer rule, twenty painted sites, and the
    /// continent opening after the first win of Crystal Plains' last level on any difficulty, read from the level results
    /// alone. Its levels themselves come in later rounds; the checks on them hold for none or for all that exist.
    /// </summary>
    public sealed class Continent2ContentTests
    {
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string UnlocksPath = "Assets/_Project/Data/Unlocks/UnlockTable.asset";
        private const string UpgradesPath = "Assets/_Project/Data/Upgrades/UpgradeCatalog.asset";
        private const string TowerFolder = "Assets/_Project/Data/Towers";
        private const int Crystal = 0;
        private const int Ashen = 1;
        private const string AshenKey = "C2";
        private const string AshenLevelPrefix = "C2_";
        private const int CrystalTierCap = 4;
        private const int AshenTierCap = 6;
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard", "Psycho" };

        private sealed class MemorySave : ISaveService
        {
            public void Save<T>(string key, T data)
            {
            }

            public bool TryLoad<T>(string key, out T data)
            {
                data = default;
                return false;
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

        [Test]
        public void EveryContinentList_HasAshenReachAtIndexOne_AndItsLevelsAreItsOwnInOrder()
        {
            Assert.GreaterOrEqual(LevelSpecs.Continents.Length, 2);
            Assert.AreEqual(LevelSpecs.Continents.Length, LevelSpecs.Rosters.Length, "a roster per continent");
            Assert.AreEqual(LevelSpecs.Continents.Length, LevelSpecs.Planned.Length, "a research plan per continent");
            CollectionAssert.AreEqual(LevelSpecs.AshenRoster, LevelSpecs.Rosters[Ashen]);
            Assert.AreEqual(AshenKey, Catalog().Regions[Ashen].Key, "region 1 of the globe is Ashen Reach");
            Assert.AreEqual(AshenKey, BalanceSheet.Continents[Ashen].Key, "and of the budgets");

            CampaignLevelSpec[] levels = LevelSpecs.Continents[Ashen];
            Assert.LessOrEqual(levels.Length, BalanceRules.Default.LevelsPerContinent);
            for (int i = 0; i < levels.Length; i++)
            {
                Assert.AreEqual($"{AshenLevelPrefix}{i + 1:00}", levels[i].Key, "Ashen Reach's levels are C2_01 to C2_20 in play order");
            }
        }

        [Test]
        public void TheRoster_KeepsEveryGunCrystalPlainsSellsOrGrants()
        {
            var owned = new HashSet<string>(LevelSpecs.CrystalRoster);
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                if (!string.IsNullOrEmpty(spec.RewardTower))
                {
                    owned.Add(spec.RewardTower);
                }
            }

            foreach (string id in owned)
            {
                CollectionAssert.Contains(LevelSpecs.AshenRoster, id, $"{id} is the player's when Crystal Plains is done; Ashen Reach must sell it");
            }

            Assert.AreEqual(LevelSpecs.AshenRoster.Length, new HashSet<string>(LevelSpecs.AshenRoster).Count, "no gun twice on the bar");
            foreach (string id in LevelSpecs.AshenRoster)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{id}.asset"), $"{id} has a tower asset");
            }
        }

        [Test]
        public void TheBorder_MovesNoResearchUpgrades_FromCrystalPlains()
        {
            foreach (string id in LevelSpecs.CrystalRoster)
            {
                Assert.AreEqual(Crystal, LevelSpecs.ContinentOfTower(id), $"{id}'s upgrades stay Crystal Plains'");
            }

            foreach (PlannedUpgradeTower planned in LevelSpecs.CrystalPlanned)
            {
                Assert.AreEqual(Crystal, LevelSpecs.ContinentOfTower(planned.Id), $"{planned.Id} is planned and paid by Crystal Plains, though Ashen Reach sells it");
            }
        }

        // Crystal Plains keeps flyers out of its first two levels until it has granted the Flak (Continent1ContentTests).
        // Ashen Reach has no such rule: every gun on its roster that reaches the sky is in hand when the continent opens.
        [Test]
        public void FlyersMayComeFromItsFirstLevel_BecauseItsSkyGunsAreOwnedThere()
        {
            var owned = new HashSet<string>(AssetDatabase.LoadAssetAtPath<UnlockTable>(UnlocksPath).StartingTowerIds);
            CampaignCatalog catalog = Catalog();
            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Region == Crystal && node.Level != null && node.Level.Reward.NewTower != null)
                {
                    owned.Add(node.Level.Reward.NewTower.Id);
                }
            }

            int sky = 0;
            foreach (string id in LevelSpecs.AshenRoster)
            {
                var tower = AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{id}.asset");
                if ((tower.Targets & TargetLayers.Air) != 0)
                {
                    sky++;
                    CollectionAssert.Contains(owned, id, $"{id} reaches the sky; it must be owned before Ashen Reach's first level");
                }
            }

            Assert.Greater(sky, 0, "Ashen Reach sells a gun that reaches the sky");
        }

        [Test]
        public void ItsSites_AreTwentyOnItsLand_ApartFromEachOtherAndFromCrystalPlains()
        {
            MapRegion region = Catalog().Regions[Ashen];
            var middle = new GlobePoint(region.Longitude, region.Latitude);
            GlobePoint[] sites = PlanetLayout.Sites(AshenKey);
            GlobePoint[] crystal = PlanetLayout.Sites("C1");
            Assert.IsNotNull(sites, "Ashen Reach has a painted route");
            Assert.AreEqual(BalanceRules.Default.LevelsPerContinent, sites.Length);
            for (int i = 0; i < sites.Length; i++)
            {
                Assert.LessOrEqual(GlobePoint.AngleBetween(sites[i], middle), region.RadiusDegrees, $"site {i + 1} lies inside the region");
                for (int k = 0; k < i; k++)
                {
                    Assert.GreaterOrEqual(GlobePoint.AngleBetween(sites[i], sites[k]), PlanetCoordinates.MinimumSpacingDegrees, $"sites {k + 1} and {i + 1}");
                }

                foreach (GlobePoint other in crystal)
                {
                    Assert.GreaterOrEqual(GlobePoint.AngleBetween(sites[i], other), PlanetCoordinates.MinimumSpacingDegrees, $"site {i + 1} and a Crystal Plains site");
                }
            }
        }

        // The campaign map holds a continent's sites once its first level is imported (ApplyCampaignLevels lays them out).
        [Test]
        public void TheMap_HoldsItsTwentySites_OnceItsFirstLevelIsImported()
        {
            int expected = LevelSpecs.Continents[Ashen].Length > 0 ? BalanceRules.Default.LevelsPerContinent : 0;
            Assert.AreEqual(expected, Catalog().NodeCount(Ashen));
        }

        // The rule reads the real catalogue with Ashen Reach's sites added in memory and a stand-in for a first level not
        // imported yet: nothing is saved, and no save field is read beyond the level results.
        [Test]
        public void ItOpens_AfterTheFirstWinOfCrystalPlainsLastLevel_OnAnyDifficulty()
        {
            CampaignCatalog catalog = Object.Instantiate(Catalog());
            _made.Add(catalog);
            ProjectGenerator.AddContinentSites(catalog, Ashen);
            Assert.AreEqual(BalanceRules.Default.LevelsPerContinent, catalog.NodeCount(Ashen));
            Assert.AreEqual(0, ProjectGenerator.AddContinentSites(catalog, Ashen), "a continent's sites are laid out once");
            int first = catalog.FirstNode(Ashen);
            Assert.AreEqual(catalog.FirstNode(Crystal) + catalog.NodeCount(Crystal), first, "Ashen Reach follows Crystal Plains on the map");
            StandInForTheFirstLevel(catalog, first);

            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(UpgradesPath);
            var progress = new ProgressService(new MemorySave(), new string[0]);
            Assert.IsFalse(CampaignRules.IsRegionOpen(catalog, Ashen, progress), "closed before anything is beaten");
            for (int i = catalog.FirstNode(Crystal); i < first - 1; i++)
            {
                foreach (string difficulty in Difficulties)
                {
                    progress.MarkCompleted(catalog.Nodes[i].Level.Id, difficulty);
                }
            }

            Assert.IsFalse(CampaignRules.IsRegionOpen(catalog, Ashen, progress), "nineteen levels on every difficulty are not enough");
            Assert.AreEqual(CrystalTierCap, CampaignRules.UpgradeTierCap(catalog, upgrades, progress), "Crystal Plains' tiers only");

            progress.MarkCompleted(catalog.Nodes[first - 1].Level.Id, Difficulties[0]);
            Assert.IsTrue(CampaignRules.IsRegionOpen(catalog, Ashen, progress), "the last level of Crystal Plains, won once on Easy, opens Ashen Reach");
            Assert.AreEqual(Ashen, CampaignRules.ReachedRegion(catalog, progress));
            Assert.AreEqual(AshenTierCap, CampaignRules.UpgradeTierCap(catalog, upgrades, progress), "Ashen Reach opens tiers five and six");
        }

        private void StandInForTheFirstLevel(CampaignCatalog catalog, int first)
        {
            if (catalog.Nodes[first].Level != null)
            {
                return;
            }

            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.name = $"Level_{AshenLevelPrefix}01";
            _made.Add(level);
            var so = new SerializedObject(catalog);
            so.FindProperty("_nodes").GetArrayElementAtIndex(first).FindPropertyRelative("Level").objectReferenceValue = level;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // C2-F0, the nest fault: a level made by the import gets the shared spawn origins, so they must exist, and every
        // Ashen Reach level that exists wears them (Crystal Plains 7-20 do not: a known fault left for its own ruling).
        [Test]
        public void ItsLevels_WearTheSharedSpawnOrigins()
        {
            SpawnOriginDefinition shared = ProjectGenerator.SharedSpawnOrigins();
            Assert.IsNotNull(shared, $"{BlenderOriginBuilder.DefinitionPath}: the import refuses new levels without it");
            foreach (MapNode node in Catalog().Nodes)
            {
                if (node.Region == Ashen && node.Level != null)
                {
                    Assert.AreSame(shared, node.Level.SpawnOrigins, $"{node.Level.name} must use its written nests");
                }
            }
        }

        // C2-F3: the Cryo Turret comes back as Ashen Reach's reward, the Acid Sprayer's way: planned and paid by the
        // continent's research from its first level, granted by level 6, sold and spoken of from level 7 (unlock rule S3).
        [Test]
        public void TheCryo_IsGrantedByLevelSix_AndDebutsOnLevelSeven_WithItsLine()
        {
            TowerRewardSpec cryo = LevelSpecs.AshenCryo;
            Assert.AreEqual("Cryo", cryo.Tower);
            Assert.AreEqual(AshenLevelPrefix + "06", cryo.RewardLevel);
            Assert.AreEqual(AshenLevelPrefix + "07", cryo.DebutLevel, "a weapon debuts in the level after the one that grants it");
            Assert.AreEqual(Game.Levels.UnlockSource.StolenAlienTech, (Game.Levels.UnlockSource)System.Enum.Parse(typeof(Game.Levels.UnlockSource), cryo.Source));
            Assert.Greater(cryo.Credit.Length, 10);
            Assert.Greater(cryo.RewardStory.Length, 40);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{cryo.Tower}.asset"));

            CollectionAssert.DoesNotContain(LevelSpecs.AshenRoster, cryo.Tower, "not on the bar before it is granted");
            Assert.IsTrue(System.Array.Exists(LevelSpecs.AshenPlanned, p => p.Id == cryo.Tower), "planned: its research opens with the continent");
            Assert.AreEqual(Ashen, LevelSpecs.ContinentOfTower(cryo.Tower));
            Assert.IsTrue(System.Array.Exists(BalanceSheet.PlannedTowers, t => t.Id == cryo.Tower && t.Continent == Ashen && t.Level == 7),
                "the finale model owns it from level 7");
            var upgrades = AssetDatabase.LoadAssetAtPath<Game.Economy.UpgradeCatalog>(UpgradesPath);
            int tagged = 0;
            foreach (Game.Economy.UpgradeDefinition upgrade in upgrades.Upgrades)
            {
                if (upgrade.TowerId == cryo.Tower)
                {
                    Assert.AreEqual(Ashen, upgrade.Continent, upgrade.name + " (run ProjectGenerator.ApplyRoundC2F3)");
                    tagged++;
                }
            }

            Assert.AreEqual(3, tagged);

            CollectionAssert.Contains(LevelSpecs.AshenStoryKeys, cryo.DebutLevel);
            StorySpec[] debut = LevelSpecs.AshenStory(cryo.DebutLevel);
            Assert.IsTrue(System.Array.Exists(debut, r => r.Kind == "LevelStart" && r.Dialogue == LevelSpecs.AshenCryoDebutDialogue), "the level opens with the debut line");

            // Levels before the reward neither grant nor sell it; a written reward level carries the reward's fields.
            foreach (CampaignLevelSpec spec in LevelSpecs.Ashen)
            {
                if (spec.Key == cryo.RewardLevel)
                {
                    Assert.AreEqual(cryo.Tower, spec.RewardTower, spec.Key);
                    Assert.AreEqual(cryo.Source, spec.Source, spec.Key);
                    Assert.AreEqual(cryo.Credit, spec.Credit, spec.Key);
                    Assert.AreEqual(cryo.RewardStory, spec.RewardStory, spec.Key);
                }
                else if (string.CompareOrdinal(spec.Key, cryo.RewardLevel) < 0)
                {
                    Assert.AreNotEqual(cryo.Tower, spec.RewardTower, spec.Key);
                }
            }

            foreach (MapNode node in Catalog().Nodes)
            {
                if (node.Region == Ashen && node.Level != null && string.CompareOrdinal(node.Level.name, "Level_" + cryo.RewardLevel) < 0)
                {
                    Assert.IsFalse(System.Array.Exists(node.Level.AvailableTowers, t => t != null && t.Id == cryo.Tower), node.Level.name + " sells no Cryo yet");
                }
            }
        }

        private static CampaignCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            Assert.IsNotNull(catalog, "Run Tools/Generate/Scenes and Starter Data first.");
            return catalog;
        }
    }
}
