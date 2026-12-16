using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Batch C3-L1: Northern Crown's levels 1 to 5 as imported. Each level stands on its map site with a valid map and four
    /// wave sets of its written length, wears its own look, and hangs its story rows; the two combinations and the hero perk
    /// are granted where the story says; Howling Flats opens its bay once; and the north's snow lies under the diggers there
    /// only.
    /// </summary>
    public sealed class RoundC3L1Tests
    {
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const int North = 2;
        private const string PerkLevel = "C3_05";
        private const string FreezeLevel = "C3_04";

        private static string[] Keys => ProjectGenerator.NorthBatchOne;

        [Test]
        public void EveryLevel_StandsOnItsSite_WithAValidMap_AndItsWaves()
        {
            CampaignCatalog catalog = Catalog();
            for (int i = 0; i < Keys.Length; i++)
            {
                string key = Keys[i];
                LevelDefinition level = Level(key);
                Assert.AreSame(level, catalog.Nodes[catalog.FirstNode(North) + i].Level, $"{key}: site {i + 1} of Northern Crown");
                var errors = new List<string>();
                LevelValidator.Validate(level, errors);
                CollectionAssert.IsEmpty(errors, $"{key}: the level validator");
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(spec.Layout.Forward.Nests.Length + spec.Layout.Sinkholes.Length, level.Nests.Length, $"{key}: nests and sinkholes");
                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    Assert.AreEqual(spec.Waves.Waves, level.Waves.For(difficulty).Length, $"{key} {difficulty.name}: waves");
                }
            }
        }

        [Test]
        public void EveryLevel_HasItsOwnLook_AndItsStory()
        {
            var meshes = new HashSet<string>();
            var grounds = new HashSet<string>();
            foreach (string key in Keys)
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                LevelDefinition level = Level(key);
                Assert.AreEqual(1, level.Landmarks.Length, $"{key}: one set piece");
                Assert.IsTrue(meshes.Add(level.Landmarks[0].Mesh), $"{key}: a set piece of its own");
                Assert.IsTrue(grounds.Add(spec.Look.GroundLayer + "/" + spec.Look.AltLayer + "/" + spec.Look.RoadLayer), $"{key}: a ground of its own");
                Assert.IsFalse(new BuildGrid(level).CanBuild(level.Landmarks[0].Cell), $"{key}: no gun under the set piece");
                Assert.Greater(spec.Story.Length, 0, $"{key}: story rows");
                Assert.AreEqual(spec.Story.Length, level.StoryTriggers.Length, $"{key}: every row is a trigger");
            }
        }

        [Test]
        public void TheCombinationsAndThePerk_AreGrantedWhereTheStorySays_AndNowhereElse()
        {
            foreach (string key in Keys)
            {
                LevelReward reward = Level(key).Reward;
                RecipeSpec recipe = LevelSpecs.NorthRecipes.FirstOrDefault(r => r.RewardLevel == key);
                Assert.AreEqual(recipe?.Id, reward.NewRecipe != null ? reward.NewRecipe.Result.name : null, $"{key}: combination");
                Assert.IsNull(reward.NewTower, $"{key}: no gun for the build bar");
                Assert.AreEqual(key == PerkLevel, reward.HeroPerk != null, $"{key}: hero perk");
            }
        }

        [Test]
        public void HowlingFlats_OpensItsBayOnce_AndNoOtherLevelMovesARoad()
        {
            foreach (string key in Keys)
            {
                Assert.AreEqual(key == FreezeLevel ? 1 : 0, Level(key).Routes.Length, $"{key}: roads that open");
            }
        }

        [Test]
        public void DiggersThrowSnowInTheNorth_AndSandEverywhereElse()
        {
            var north = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(BlenderEnvironmentBuilder.SetFolder + "/NorthernCrown.asset");
            var ashen = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(BlenderEnvironmentBuilder.SetFolder + "/AshenReach.asset");
            Assert.Greater(north.DiggerWake.Mound.b, north.DiggerWake.Mound.r, "snow is bluer than it is red");
            Assert.Greater(ashen.DiggerWake.Mound.r, ashen.DiggerWake.Mound.b, "sand is not");
        }

        private static CampaignCatalog Catalog() => AssetDatabase.LoadAssetAtPath<CampaignCatalog>(LevelFolder + "/CampaignCatalog.asset");

        private static LevelDefinition Level(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
            Assert.IsNotNull(level, $"Level_{key}: run ProjectGenerator.ApplyRoundC3L1");
            return level;
        }
    }
}
