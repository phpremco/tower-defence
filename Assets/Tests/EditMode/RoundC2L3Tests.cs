using System.Collections.Generic;
using System.IO;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Batch C2-L3: Ashen Reach's levels 11 to 15 as imported (TowerDefenseWorkers rC2P/PLAN_C2.md, section 2). Each level
    /// exists on its map site with a valid map, its nests and sinkholes, four wave sets of its length, and the tint, look and
    /// story rows written for it; Furnace Wells grants the Decoy Beacon and Twin Calderas the Dash; lava lies where the plan's
    /// table says; Dune Sea's diggers come up out of its three sinkholes in packs; the Obsidian Steps' south road opens at
    /// wave 15 and its line is spoken then; every line of the batch can play; the Story step writes the beacon's lines.
    /// </summary>
    public sealed class RoundC2L3Tests
    {
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string DialogueFolder = "Assets/_Project/Data/Story/Dialogues";
        private const string StoryGeneratorPath = "Assets/_Project/Scripts/Editor/ProjectGenerator.Story.cs";
        private const int Ashen = 1;
        private const int Difficulties = 4;
        private const int ShortestLevel = 24;
        private const int LongestLevel = 56;
        private const string LavaElement = "Fire";
        private const string Digger = "Siftjaw";
        private const string DuneSea = "C2_13";
        private const string SpanLevel = "C2_14";
        private const string GlassLevel = "C2_15";
        private const int DuneSeaSinkholes = 3;
        private const int SouthRoad = 1;

        private static readonly string[] LavaLevels = { "C2_12", "C2_14" };
        private static readonly int[] PlannedLengths = { 34, 38, 38, 40, 40 };

        [Test]
        public void EveryLevelOfTheBatch_StandsOnItsSite_WithAValidMap_ItsNestsAndSinkholes_AndItsWaves()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            Assert.IsNotNull(catalog, CampaignPath);
            int before = ProjectGenerator.AshenBatchOne.Length + ProjectGenerator.AshenBatchTwo.Length;
            for (int i = 0; i < ProjectGenerator.AshenBatchThree.Length; i++)
            {
                string key = ProjectGenerator.AshenBatchThree[i];
                LevelDefinition level = Level(key);
                int site = catalog.FirstNode(Ashen) + before + i;
                Assert.AreSame(level, catalog.Nodes[site].Level, $"{key}: site {before + i + 1} of Ashen Reach");
                Assert.IsNotNull(level.SpawnOrigins, $"{key}: without spawn origins the game ignores its nests");
                var errors = new List<string>();
                LevelValidator.Validate(level, errors);
                CollectionAssert.IsEmpty(errors, $"{key}: the level validator");
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(spec.Layout.Forward.Nests.Length + spec.Layout.Sinkholes.Length, level.Nests.Length, $"{key}: every written nest and sinkhole is on the map");
                Assert.AreEqual(Difficulties, level.Waves.Sets.Length, $"{key}: a wave set per difficulty");
                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    Assert.AreEqual(spec.Waves.Waves, level.Waves.For(difficulty).Length, $"{key} {difficulty.name}: waves");
                }
            }
        }

        [Test]
        public void EveryLevel_WearsItsTintLookAndStory_WithASetPieceNoEarlierLevelHas()
        {
            var earlier = new HashSet<string>();
            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                earlier.Add(LevelSpecs.AshenLook(key, default).Landmark.Mesh);
            }

            foreach (string key in ProjectGenerator.AshenBatchTwo)
            {
                earlier.Add(LevelSpecs.AshenLook(key, default).Landmark.Mesh);
            }

            var meshes = new HashSet<string>();
            foreach (string key in ProjectGenerator.AshenBatchThree)
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(LevelSpecs.AshenTint(key), spec.Tint, $"{key}: tint");
                Assert.IsNotNull(spec.Look, $"{key}: look");
                string mesh = LevelSpecs.AshenLook(key, default).Landmark.Mesh;
                Assert.IsTrue(meshes.Add(mesh), $"{key}: a set piece no other level of the batch has");
                Assert.IsFalse(earlier.Contains(mesh), $"{key}: a set piece no level 1 to 10 has");
                LevelDefinition level = Level(key);
                Assert.AreEqual(1, level.Landmarks.Length, $"{key}: one set piece");
                Assert.AreEqual(mesh, level.Landmarks[0].Mesh, $"{key}: the landmark on the map");
                Assert.IsFalse(new BuildGrid(level).CanBuild(level.Landmarks[0].Cell), $"{key}: no gun is built where the set piece stands");

                StorySpec[] rows = LevelSpecs.AshenStory(key);
                Assert.Greater(rows.Length, 0, $"{key}: story rows");
                Assert.AreEqual(rows.Length, spec.Story.Length, $"{key}: its story is its rows");
                Assert.AreEqual(rows.Length, level.StoryTriggers.Length, $"{key}: every row is a trigger of the level");
            }
        }

        // Every line of the batch plays: its trigger is whole, a wave line's wave is on every difficulty, a first-use line's
        // gadget is sold on the level, and a route line's road changes on every difficulty.
        [Test]
        public void EveryLineOfTheBatch_CanPlay_OnEveryDifficulty()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            foreach (string key in ProjectGenerator.AshenBatchThree)
            {
                LevelDefinition level = Level(key);
                foreach (StoryTrigger trigger in level.StoryTriggers)
                {
                    Assert.IsNull(trigger.Problem(), $"{key}: {trigger.Problem()}");
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<DialogueDefinition>($"{DialogueFolder}/{trigger.Dialogue.name}.asset"), $"{key}: {trigger.Dialogue.name} on disk");
                    switch (trigger.Kind)
                    {
                        case StoryTriggerKind.WaveStart:
                            foreach (DifficultyProfile difficulty in catalog.Difficulties)
                            {
                                Assert.That(trigger.Wave, Is.InRange(1, level.Waves.For(difficulty).Length), $"{key} {difficulty.name}: {trigger.Dialogue.name}");
                            }

                            break;
                        case StoryTriggerKind.FirstUse:
                            CollectionAssert.Contains(level.PathObjects, trigger.PathObject, $"{key}: {trigger.Dialogue.name} needs its gadget on sale");
                            break;
                        case StoryTriggerKind.RouteChanged:
                            Assert.IsTrue(System.Array.Exists(level.Routes, route => route.PathIndex == trigger.PathIndex), $"{key}: {trigger.Dialogue.name} needs its road's window");
                            break;
                    }
                }
            }
        }

        [Test]
        public void TheStoryStep_WritesTheBeaconsLines_AndTheBatchsLines()
        {
            string source = File.ReadAllText(StoryGeneratorPath);
            StringAssert.Contains("CreateAshenDecoyLines(", source, "a full Story run must write the beacon's lines too");
            StringAssert.Contains("CreateAshenDialogues11To15(", source);
        }

        [Test]
        public void FurnaceWellsGrantsTheBeacon_TwinCalderasTheDash_AndNoOtherLevelAnything()
        {
            foreach (string key in ProjectGenerator.AshenBatchThree)
            {
                LevelDefinition level = Level(key);
                Assert.IsNull(level.Reward.NewTower, $"{key}: no new gun");
                bool beacon = level.Reward.NewPathObjects != null && System.Array.Exists(level.Reward.NewPathObjects, p => p != null && p.name == LevelSpecs.AshenDecoyId);
                Assert.AreEqual(key == LevelSpecs.AshenDecoyRewardLevel, beacon, $"{key}: the Decoy Beacon");
                Assert.AreEqual(key == LevelSpecs.AshenDashRewardLevel, level.Reward.HeroPerk != null && level.Reward.HeroPerk.name == LevelSpecs.AshenDashPerkId, $"{key}: the Dash");
                if (key != LevelSpecs.AshenDashRewardLevel)
                {
                    Assert.IsNull(level.Reward.HeroPerk, $"{key}: no perk");
                }
            }
        }

        // The plan's table (PLAN_C2.md): Quota Ridge is a breather after Ashen Crossroads (36), then the batch only grows.
        [Test]
        public void TheLengths_AreThePlansTable_AndGrowAfterTheBreather()
        {
            for (int i = 0; i < ProjectGenerator.AshenBatchThree.Length; i++)
            {
                string key = ProjectGenerator.AshenBatchThree[i];
                int waves = LevelSpecs.ByKey(key).Waves.Waves;
                Assert.AreEqual(PlannedLengths[i], waves, $"{key}: the plan's length");
                Assert.That(waves, Is.InRange(ShortestLevel, LongestLevel), $"{key}: Ashen Reach runs 24 to 56 waves");
                if (i > 0)
                {
                    Assert.GreaterOrEqual(waves, PlannedLengths[i - 1], $"{key}: no shorter than the level before it");
                }
            }
        }

        [Test]
        public void LavaLies_WhereThePlansTableSays()
        {
            foreach (string key in ProjectGenerator.AshenBatchThree)
            {
                ForwardDefenceSpec forward = LevelSpecs.ByKey(key).Layout.Forward;
                bool lava = forward.Islands.Length > 0 && forward.IslandLiquid == LavaElement;
                foreach (LiquidRect liquid in forward.Liquids)
                {
                    lava |= liquid.Element == LavaElement;
                }

                Assert.AreEqual(System.Array.IndexOf(LavaLevels, key) >= 0, lava, $"{key}: lava");
            }
        }

        [Test]
        public void DuneSea_HasThreeSinkholes_AndItsDiggersComeUpOutOfThemInPacks()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(DuneSea);
            LevelDefinition level = Level(DuneSea);
            int sinkholes = 0;
            foreach (ElementNest nest in level.Nests)
            {
                sinkholes += nest.IsSinkhole ? 1 : 0;
            }

            Assert.AreEqual(DuneSeaSinkholes, sinkholes);
            int firstSinkhole = level.Nests.Length - DuneSeaSinkholes + 1;
            int packs = 0;
            foreach (SurpriseSpec surprise in spec.Waves.Surprises)
            {
                foreach (SurpriseEntrySpec entry in surprise.Entries)
                {
                    if (entry.Enemy != Digger || entry.Kind != SpawnPointKind.Nest || entry.Point < firstSinkhole)
                    {
                        continue;
                    }

                    packs++;
                    Assert.Greater(entry.Count, 1, $"wave {surprise.Wave}: a pack");
                    Assert.GreaterOrEqual(surprise.Wave, level.Nests[entry.Point - 1].OpensAtWave, $"wave {surprise.Wave}: out of sinkhole {entry.Point} after it opens");
                }
            }

            Assert.GreaterOrEqual(packs, DuneSeaSinkholes, "packs out of the sinkholes, where a beacon is the clear answer");
        }

        [Test]
        public void TwinCalderas_CrossesTheChannelOnASpan()
        {
            LevelDefinition level = Level(SpanLevel);
            Assert.AreEqual(1, level.Spans.Length, "one crossing");
            Assert.IsNotEmpty(level.Spans[0].Intact, "a span piece of the set");
        }

        [Test]
        public void TheObsidianStepsSouthRoad_OpensAtWave15_OnEveryDifficulty()
        {
            LevelDefinition level = Level(GlassLevel);
            CampaignLevelSpec spec = LevelSpecs.ByKey(GlassLevel);
            Assert.IsNotEmpty(level.Routes, "a route window");
            Assert.IsTrue(System.Array.Exists(spec.Routes, r => r.Road == SouthRoad && System.Array.TrueForAll(r.OpensAtWave, w => w == LevelSpecs.GlassRoadOpens)), "the south road opens at wave 15");
        }

        private static LevelDefinition Level(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
            Assert.IsNotNull(level, $"Level_{key}: run ProjectGenerator.ApplyRoundC2L3");
            return level;
        }
    }
}
