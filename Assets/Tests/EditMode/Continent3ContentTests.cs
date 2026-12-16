using System.Collections.Generic;
using Game.Balance;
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
    /// Continent 3, Northern Crown, as round C3-F0 lays its ground: an entry in every continent list, a roster that takes no
    /// gun away at the border, twenty sites on its own land, and the continent opening after the first win of Ashen Reach's
    /// last level. Nothing of it stands on the campaign map before its first level exists. The checks on its levels hold for
    /// none or for all that exist.
    /// </summary>
    public sealed class Continent3ContentTests
    {
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string UpgradesPath = "Assets/_Project/Data/Upgrades/UpgradeCatalog.asset";
        private const string TowerFolder = "Assets/_Project/Data/Towers";
        private const string EnvironmentSetPath = "Assets/_Project/Data/Art/Environment/NorthernCrown.asset";
        private const int Ashen = 1;
        private const int North = 2;
        private const string NorthKey = "C3";
        private const string NorthLevelPrefix = "C3_";
        private const int AshenTierCap = 6;
        private const int NorthTierCap = 8;
        private const string AnyDifficulty = "Easy";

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
        public void EveryContinentList_HasNorthernCrownAtIndexTwo_AndItsLevelsAreItsOwnInOrder()
        {
            Assert.GreaterOrEqual(LevelSpecs.Continents.Length, 3);
            Assert.AreEqual(LevelSpecs.Continents.Length, LevelSpecs.Rosters.Length, "a roster per continent");
            Assert.AreEqual(LevelSpecs.Continents.Length, LevelSpecs.Planned.Length, "a research plan per continent");
            CollectionAssert.AreEqual(LevelSpecs.NorthRoster, LevelSpecs.Rosters[North]);
            Assert.AreEqual(NorthKey, Catalog().Regions[North].Key, "region 2 of the globe is Northern Crown");
            Assert.AreEqual(NorthKey, BalanceSheet.Continents[North].Key, "and of the budgets");

            CampaignLevelSpec[] levels = LevelSpecs.Continents[North];
            Assert.LessOrEqual(levels.Length, BalanceRules.Default.LevelsPerContinent);
            for (int i = 0; i < levels.Length; i++)
            {
                Assert.AreEqual($"{NorthLevelPrefix}{i + 1:00}", levels[i].Key, "Northern Crown's levels are C3_01 to C3_20 in play order");
            }
        }

        [Test]
        public void TheRoster_KeepsEveryGunAshenReachSellsOrGrants()
        {
            var owned = new HashSet<string>(LevelSpecs.AshenRoster);
            foreach (CampaignLevelSpec spec in LevelSpecs.Ashen)
            {
                if (!string.IsNullOrEmpty(spec.RewardTower))
                {
                    owned.Add(spec.RewardTower);
                }
            }

            CollectionAssert.AreEquivalent(owned, LevelSpecs.NorthRoster, "what the player owns when Ashen Reach is done, no more and no less");
            foreach (string id in LevelSpecs.NorthRoster)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{id}.asset"), $"{id} has a tower asset");
            }
        }

        [Test]
        public void ItsSites_AreTwentyOnItsLand_ApartFromEachOtherAndFromTheContinentsBefore()
        {
            MapRegion region = Catalog().Regions[North];
            var middle = new GlobePoint(region.Longitude, region.Latitude);
            GlobePoint[] sites = PlanetLayout.Sites(NorthKey);
            Assert.IsNotNull(sites, "Northern Crown has a painted route");
            Assert.AreEqual(BalanceRules.Default.LevelsPerContinent, sites.Length);
            var others = new List<GlobePoint>(PlanetLayout.Sites("C1"));
            others.AddRange(PlanetLayout.Sites("C2"));
            for (int i = 0; i < sites.Length; i++)
            {
                Assert.LessOrEqual(GlobePoint.AngleBetween(sites[i], middle), region.RadiusDegrees, $"site {i + 1} lies inside the region");
                for (int k = 0; k < i; k++)
                {
                    Assert.GreaterOrEqual(GlobePoint.AngleBetween(sites[i], sites[k]), PlanetCoordinates.MinimumSpacingDegrees, $"sites {k + 1} and {i + 1}");
                }

                foreach (GlobePoint other in others)
                {
                    Assert.GreaterOrEqual(GlobePoint.AngleBetween(sites[i], other), PlanetCoordinates.MinimumSpacingDegrees, $"site {i + 1} and a site of another continent");
                }
            }
        }

        // The campaign map holds a continent's sites once its first level is imported: until then the player sees none.
        [Test]
        public void TheMap_HoldsItsSites_OnlyOnceItsFirstLevelIsImported()
        {
            int expected = LevelSpecs.Continents[North].Length > 0 ? BalanceRules.Default.LevelsPerContinent : 0;
            Assert.AreEqual(expected, Catalog().NodeCount(North));
        }

        [Test]
        public void ItOpens_AfterTheFirstWinOfAshenReachsLastLevel_FromTheLevelResultsAlone()
        {
            CampaignCatalog catalog = Object.Instantiate(Catalog());
            _made.Add(catalog);
            ProjectGenerator.AddContinentSites(catalog, North);
            Assert.AreEqual(BalanceRules.Default.LevelsPerContinent, catalog.NodeCount(North));
            Assert.AreEqual(0, ProjectGenerator.AddContinentSites(catalog, North), "a continent's sites are laid out once");
            int first = catalog.FirstNode(North);
            Assert.AreEqual(catalog.FirstNode(Ashen) + catalog.NodeCount(Ashen), first, "Northern Crown follows Ashen Reach on the map");
            StandInForTheFirstLevel(catalog, first);

            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(UpgradesPath);
            var progress = new ProgressService(new MemorySave(), new string[0]);
            for (int i = 0; i < first - 1; i++)
            {
                progress.MarkCompleted(catalog.Nodes[i].Level.Id, AnyDifficulty);
            }

            Assert.IsFalse(CampaignRules.IsRegionOpen(catalog, North, progress), "Ashen Reach's finale still stands");
            Assert.AreEqual(AshenTierCap, CampaignRules.UpgradeTierCap(catalog, upgrades, progress));

            progress.MarkCompleted(catalog.Nodes[first - 1].Level.Id, AnyDifficulty);
            Assert.IsTrue(CampaignRules.IsRegionOpen(catalog, North, progress));
            Assert.AreEqual(North, CampaignRules.ReachedRegion(catalog, progress));
            Assert.AreEqual(NorthTierCap, CampaignRules.UpgradeTierCap(catalog, upgrades, progress), "Northern Crown opens tiers seven and eight");
        }

        // A level of the north starts in its own snow, not in the ash of the level before it.
        [Test]
        public void ItsMist_AndItsEnvironmentSet_AreThere()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<MistDefinition>(ProjectGenerator.NorthMistPath), "run ProjectGenerator.ApplyRoundC3F0");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<EnvironmentSet>(EnvironmentSetPath), "the snow and ice the first theme starts in");
        }

        private void StandInForTheFirstLevel(CampaignCatalog catalog, int first)
        {
            if (catalog.Nodes[first].Level != null)
            {
                return;
            }

            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.name = $"Level_{NorthLevelPrefix}01";
            _made.Add(level);
            var so = new SerializedObject(catalog);
            so.FindProperty("_nodes").GetArrayElementAtIndex(first).FindPropertyRelative("Level").objectReferenceValue = level;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CampaignCatalog Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            Assert.IsNotNull(catalog, "Run Tools/Generate/Scenes and Starter Data first.");
            return catalog;
        }
    }
}
