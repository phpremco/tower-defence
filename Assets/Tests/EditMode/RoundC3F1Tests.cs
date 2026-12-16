using System.Collections.Generic;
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
    /// Round C3-F1: a weapon combination is a level's reward. It is known from the level results alone (no save field), it is
    /// offered from the level after the one that teaches it, only with both guns on the build bar, and the merged gun wears
    /// the mean of its two parents' permanent upgrades. Crystal Plains and Ashen Reach stay without combinations.
    /// </summary>
    public sealed class RoundC3F1Tests
    {
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string UpgradesPath = "Assets/_Project/Data/Upgrades/UpgradeCatalog.asset";
        private const string MediumPath = "Assets/_Project/Data/Difficulty/Medium.asset";
        private const string RecipeFolder = "Assets/_Project/Data/Recipes";
        private const string Easy = "Easy";
        private const int FirstLevels = 4;
        private const float Tolerance = 0.0001f;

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
        public void ALevelOffers_WhatTheLevelsBeforeItTaught_NeverItsOwnReward()
        {
            var campaign = new[]
            {
                new CampaignLevelSpec { Key = "A" },
                new CampaignLevelSpec { Key = "B", RewardRecipe = "First" },
                new CampaignLevelSpec { Key = "C" },
                new CampaignLevelSpec { Key = "D", RewardRecipe = "Second" },
                new CampaignLevelSpec { Key = "E" },
            };

            CollectionAssert.IsEmpty(LevelSpecs.RecipesOffered(campaign, campaign[0]));
            CollectionAssert.IsEmpty(LevelSpecs.RecipesOffered(campaign, campaign[1]), "a combination debuts in the level after the one that teaches it");
            CollectionAssert.AreEqual(new[] { "First" }, LevelSpecs.RecipesOffered(campaign, campaign[2]));
            CollectionAssert.AreEqual(new[] { "First" }, LevelSpecs.RecipesOffered(campaign, campaign[3]));
            CollectionAssert.AreEqual(new[] { "First", "Second" }, LevelSpecs.RecipesOffered(campaign, campaign[4]));
            var test = new CampaignLevelSpec { Key = "Outside", Recipes = new[] { "Second" } };
            CollectionAssert.AreEqual(new[] { "Second" }, LevelSpecs.RecipesOffered(campaign, test), "a test map offers its own list only");
        }

        [Test]
        public void TheNorthsCombinations_TakeGunsItSells_AndDebutOneLevelAfterTheirReward()
        {
            Assert.AreEqual(3, LevelSpecs.NorthRecipes.Length, "Shatter, Arc Laser and Corrosive Blast; the last one joins in its own round");
            foreach (RecipeSpec recipe in LevelSpecs.NorthRecipes)
            {
                CollectionAssert.Contains(LevelSpecs.NorthRoster, recipe.First, recipe.Id);
                CollectionAssert.Contains(LevelSpecs.NorthRoster, recipe.Second, recipe.Id);
                CollectionAssert.DoesNotContain(LevelSpecs.NorthRoster, recipe.Result, "a merged gun never stands on the build bar");
                Assert.AreEqual(int.Parse(recipe.RewardLevel.Substring(3)) + 1, int.Parse(recipe.DebutLevel.Substring(3)), recipe.Id);
                Assert.Greater(recipe.Cost, 0, recipe.Id);
                Assert.Greater(recipe.Credit.Length, 10, recipe.Id);
                Assert.Greater(recipe.RewardStory.Length, 40, recipe.Id);
                CampaignLevelSpec level = LevelSpecs.ByKey(recipe.RewardLevel);
                if (level != null)
                {
                    Assert.AreEqual(recipe.Id, level.RewardRecipe, recipe.RewardLevel);
                    Assert.AreEqual(recipe.Source, level.Source, recipe.RewardLevel);
                    Assert.AreEqual(recipe.Credit, level.Credit, recipe.RewardLevel);
                    Assert.AreEqual(recipe.RewardStory, level.RewardStory, recipe.RewardLevel);
                }
            }
        }

        [Test]
        public void CrystalPlainsAndAshenReach_NeitherOfferNorTeachACombination()
        {
            int levels = 0;
            foreach (MapNode node in Catalog().Nodes)
            {
                if (node.Level != null && node.Region < 2)
                {
                    levels++;
                    Assert.AreEqual(0, node.Level.Recipes.Length, node.Level.name);
                    Assert.IsNull(node.Level.Reward.NewRecipe, node.Level.name);
                }
            }

            Assert.AreEqual(40, levels);
        }

        [Test]
        public void ACombinationIsKnown_FromTheLevelResultsAlone()
        {
            CombineRecipe recipe = AnyRecipe();
            CampaignCatalog catalog = ShortCampaign(teaching: 1, recipe);
            var progress = new ProgressService(new MemorySave(), new string[0]);
            var known = new List<CombineRecipe>();
            progress.MarkCompleted(catalog.Nodes[0].Level.Id, Easy);
            RecipeRules.Owned(catalog, progress, known);
            CollectionAssert.IsEmpty(known);

            // What a save made before this round holds is the level result; nothing else is asked of it.
            progress.MarkCompleted(catalog.Nodes[1].Level.Id, Easy);
            RecipeRules.Owned(catalog, progress, known);
            CollectionAssert.AreEqual(new[] { recipe }, known);
            RecipeRules.Owned(catalog, progress, known);
            Assert.AreEqual(1, known.Count, "never listed twice");
        }

        [Test]
        public void ALevelOpenedAhead_KnowsTheCombinationsBeforeIt()
        {
            CombineRecipe recipe = AnyRecipe();
            CampaignCatalog catalog = ShortCampaign(teaching: 1, recipe);
            var own = new List<CombineRecipe>();
            RecipeRules.TaughtBefore(catalog, catalog.Nodes[1].Level, own);
            CollectionAssert.IsEmpty(own, "a level never plays with its own reward");
            var next = new List<CombineRecipe>();
            RecipeRules.TaughtBefore(catalog, catalog.Nodes[2].Level, next);
            CollectionAssert.AreEqual(new[] { recipe }, next);
        }

        [Test]
        public void ACombinationIsOffered_OnlyWhenKnown_AndOnlyWithBothGunsOnTheBar()
        {
            CombineRecipe recipe = AnyRecipe();
            LevelDefinition level = Level("Offer", recipe, null);
            var both = new List<TowerDefinition> { recipe.First, recipe.Second };
            var one = new List<TowerDefinition> { recipe.First };
            var known = new List<CombineRecipe> { recipe };

            CollectionAssert.AreEqual(new[] { recipe }, RecipeRules.Offered(level, known, both));
            CollectionAssert.AreEqual(new[] { recipe }, RecipeRules.Offered(level, null, both), "no list of known ones: all of the level's");
            CollectionAssert.IsEmpty(RecipeRules.Offered(level, new List<CombineRecipe>(), both), "not learned yet");
            CollectionAssert.IsEmpty(RecipeRules.Offered(level, known, one), "a parent is missing");
        }

        [Test]
        public void TheFirstWin_TeachesTheCombination_AndLaterWinsDoNot()
        {
            CombineRecipe recipe = AnyRecipe();
            LevelDefinition level = Level("Reward", null, recipe);
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(MediumPath);
            var progress = new ProgressService(new MemorySave(), new string[0]);
            LevelResult first = RewardCalculator.Compute(level, medium, progress, won: true, baseHealthFraction: 1f);
            Assert.AreSame(recipe, first.NewRecipe);
            Assert.IsNull(first.NewTower);
            Assert.AreEqual(UnlockSource.HomePlanetIntel, first.Source);
            Assert.IsFalse(string.IsNullOrEmpty(first.Story));
            Assert.IsFalse(string.IsNullOrEmpty(first.Credit));
            RewardCalculator.Apply(first, level, medium, progress);
            Assert.IsNull(RewardCalculator.Compute(level, medium, progress, won: true, baseHealthFraction: 1f).NewRecipe);
            Assert.IsNull(RewardCalculator.Compute(level, medium, progress, won: false, baseHealthFraction: 0f).NewRecipe);
        }

        [Test]
        public void AMergedGun_WearsTheMeanOfItsParentsUpgrades()
        {
            PlayerModifiers none = PlayerModifiers.OfMerged(PlayerModifiers.None, PlayerModifiers.None);
            Assert.AreEqual(1f, none.TowerDamageMultiplier, Tolerance);
            Assert.AreEqual(1f, none.TowerRangeMultiplier, Tolerance);

            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(UpgradesPath);
            var progress = new ProgressService(new MemorySave(), new string[0]);
            progress.AddRewards(1000000, 0);
            int bought = 0;
            foreach (UpgradeDefinition upgrade in upgrades.Upgrades)
            {
                if (upgrade.TowerId == "Railgun" && upgrade.Target == UpgradeTarget.TowerDamage)
                {
                    Assert.IsTrue(progress.TryBuyUpgrade(upgrade));
                    bought++;
                }
            }

            Assert.AreEqual(1, bought);
            float railgun = UpgradeEffects.ComputeForTower(progress, upgrades, "Railgun").TowerDamageMultiplier;
            PlayerModifiers merged = UpgradeEffects.ComputeForMerged(progress, upgrades, "Cryo", "Railgun");
            Assert.Greater(railgun, 1f);
            Assert.AreEqual((1f + railgun) / 2f, merged.TowerDamageMultiplier, Tolerance);
            Assert.AreEqual(1f, merged.TowerRangeMultiplier, Tolerance);
            Assert.AreEqual(0, merged.BaseHealthBonus);
        }

        private CampaignCatalog ShortCampaign(int teaching, CombineRecipe recipe)
        {
            var catalog = ScriptableObject.CreateInstance<CampaignCatalog>();
            _made.Add(catalog);
            var so = new SerializedObject(catalog);
            SerializedProperty nodes = so.FindProperty("_nodes");
            nodes.arraySize = FirstLevels;
            for (int i = 0; i < FirstLevels; i++)
            {
                nodes.GetArrayElementAtIndex(i).FindPropertyRelative("Level").objectReferenceValue = Level("Short" + i, null, i == teaching ? recipe : null);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private LevelDefinition Level(string name, CombineRecipe offered, CombineRecipe taught)
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.name = name;
            _made.Add(level);
            var so = new SerializedObject(level);
            SerializedProperty recipes = so.FindProperty("_recipes");
            recipes.arraySize = offered != null ? 1 : 0;
            if (offered != null)
            {
                recipes.GetArrayElementAtIndex(0).objectReferenceValue = offered;
            }

            SerializedProperty reward = so.FindProperty("_reward");
            reward.FindPropertyRelative("NewRecipe").objectReferenceValue = taught;
            reward.FindPropertyRelative("Source").intValue = (int)UnlockSource.HomePlanetIntel;
            reward.FindPropertyRelative("Story").stringValue = "How it was found.";
            reward.FindPropertyRelative("Credit").stringValue = "Who found it";
            so.ApplyModifiedPropertiesWithoutUndo();
            return level;
        }

        private static CombineRecipe AnyRecipe()
        {
            var recipe = AssetDatabase.LoadAssetAtPath<CombineRecipe>($"{RecipeFolder}/Artillery.asset");
            Assert.IsNotNull(recipe);
            return recipe;
        }

        private static CampaignCatalog Catalog() => AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
    }
}
