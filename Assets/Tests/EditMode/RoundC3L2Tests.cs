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
    /// Batch C3-L2: Northern Crown's levels 6 to 10 as imported. Each level stands on its map site with a valid map and four
    /// wave sets of its written length, wears its own look, and hangs its story rows; Corrosive Blast and the Arc Blade are
    /// granted where the story says and sold from the level after; Blue Crevasse has three bridges; and only the relay's
    /// whiteout leaves fog out.
    /// </summary>
    public sealed class RoundC3L2Tests
    {
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const int North = 2;
        private const int FirstSite = 5;
        private const string BridgeLevel = "C3_07";
        private const string VeinLevel = "C3_09";
        private const string WhiteoutLevel = "C3_10";
        // rF9: Long Night (C3_17) reuses the relay's whiteout for its four dark waves (LevelSpecs.North.16_20).
        private const string LongNightLevel = "C3_17";
        private const int BlastPrice = 150;

        private static string[] Keys => ProjectGenerator.NorthBatchTwo;

        [Test]
        public void EveryLevel_StandsOnItsSite_WithAValidMap_AndItsWaves()
        {
            CampaignCatalog catalog = Catalog();
            for (int i = 0; i < Keys.Length; i++)
            {
                string key = Keys[i];
                LevelDefinition level = Level(key);
                Assert.AreSame(level, catalog.Nodes[catalog.FirstNode(North) + FirstSite + i].Level, $"{key}: site {FirstSite + i + 1} of Northern Crown");
                var errors = new List<string>();
                LevelValidator.Validate(level, errors);
                CollectionAssert.IsEmpty(errors, $"{key}: the level validator");
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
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
                Assert.AreEqual(key == VeinLevel, level.Landmarks[0].VeinStarts.Length > 0, $"{key}: veins");
                Assert.Greater(spec.Story.Length, 0, $"{key}: story rows");
                Assert.AreEqual(spec.Story.Length, level.StoryTriggers.Length, $"{key}: every row is a trigger");
            }
        }

        [Test]
        public void CorrosiveBlastAndTheArcBlade_AreGrantedWhereTheStorySays_AndNowhereElse()
        {
            foreach (string key in Keys)
            {
                LevelDefinition level = Level(key);
                LevelReward reward = level.Reward;
                Assert.AreEqual(key == BridgeLevel ? ProjectGenerator.CorrosiveBlastId : null, reward.NewRecipe != null ? reward.NewRecipe.Result.name : null, $"{key}: combination");
                Assert.IsNull(reward.NewTower, $"{key}: no gun for the build bar");
                Assert.AreEqual(key == WhiteoutLevel ? ProjectGenerator.ArcBladeId : null, reward.HeroPerk != null ? reward.HeroPerk.Id : null, $"{key}: hero perk");
                bool after = string.CompareOrdinal(key, BridgeLevel) > 0;
                Assert.AreEqual(after, level.Recipes.Any(recipe => recipe.Result.name == ProjectGenerator.CorrosiveBlastId), $"{key}: Corrosive Blast on offer");
            }

            Assert.AreEqual(BlastPrice, Level(BridgeLevel).Reward.NewRecipe.Cost);
        }

        [Test]
        public void BlueCrevasse_IsCrossedByThreeBridges_AndNoOtherLevelHasOne()
        {
            foreach (string key in Keys)
            {
                LevelDefinition level = Level(key);
                var field = new GameObject("Field");
                try
                {
                    int tiles = CausewayBuilder.Build(level, level.Theme.Environment, EnvironmentInstancer.Create(field.transform), false);
                    Assert.AreEqual(key == BridgeLevel, tiles > 0, $"{key}: {tiles} bridge tiles");
                }
                finally
                {
                    Object.DestroyImmediate(field);
                }
            }

            // Not one long bridge and two fords: the crevasse lies against both sides of the road in three places.
            Assert.AreEqual(LevelSpecs.ByKey(BridgeLevel).Layout.Forward.Liquids.Length, CrossingRuns(Level(BridgeLevel)), "stretches of road with the crevasse against both sides");
        }

        [Test]
        public void OnlyTheRelaysWhiteout_LeavesFogOut()
        {
            foreach (MapNode node in Catalog().Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                foreach (LevelEvent squall in node.Level.Events.Where(e => e.Kind == LevelEventKind.Whiteout))
                {
                    bool relay = node.Level.name == "Level_" + WhiteoutLevel || node.Level.name == "Level_" + LongNightLevel;
                    Assert.AreEqual(relay ? LevelSpecs.RelayFogThinned : 0f, squall.FogThinned, 0.0001f, node.Level.name);
                    Assert.AreEqual(relay, squall.Snowfall > 0f, $"{node.Level.name}: snow");
                }
            }
        }

        // Stretches of at least four road rungs in a row with liquid against both ends.
        private static int CrossingRuns(LevelDefinition level)
        {
            const int shortest = 4;
            RoadCorridor road = level.Road;
            var wet = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in road.Cells)
            {
                Vector2Int[] rung = road.Rung(cell);
                if (rung.Length < 2 || road.IsPlaza(cell))
                {
                    continue;
                }

                Vector2Int across = rung[rung.Length - 1] - rung[rung.Length - 2];
                if (level.ViewTerrain.IsLiquid(rung[0] - across) && level.ViewTerrain.IsLiquid(rung[rung.Length - 1] + across))
                {
                    wet.Add(rung[0]);
                }
            }

            int runs = 0;
            while (wet.Count > 0)
            {
                var open = new Stack<Vector2Int>();
                open.Push(wet.First());
                wet.Remove(open.Peek());
                int length = 0;
                while (open.Count > 0)
                {
                    Vector2Int at = open.Pop();
                    length++;
                    foreach (Vector2Int step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        if (wet.Remove(at + step))
                        {
                            open.Push(at + step);
                        }
                    }
                }

                runs += length >= shortest ? 1 : 0;
            }

            return runs;
        }

        private static CampaignCatalog Catalog() => AssetDatabase.LoadAssetAtPath<CampaignCatalog>(LevelFolder + "/CampaignCatalog.asset");

        private static LevelDefinition Level(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
            Assert.IsNotNull(level, $"Level_{key}: run ProjectGenerator.ApplyRoundC3L2");
            return level;
        }
    }
}
