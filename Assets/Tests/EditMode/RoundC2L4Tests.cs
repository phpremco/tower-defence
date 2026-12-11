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
    /// Batch C2-L4: Ashen Reach's levels 16 to 19 as imported (TowerDefenseWorkers rC2P/PLAN_C2.md, section 2). Each level
    /// exists on its map site with a valid map, its nests and sinkholes, four wave sets of its length, and the tint, look and
    /// story rows written for it; no level grants anything; lava lies on 17 and 18 only; Ash Ring and Black Glass Mesa stand
    /// on a split centre base with two approaches; Ember Delta loses its south road and gains its north one at the flood;
    /// Black Glass Mesa is the one map of four fronts with its own flight lanes; every line of the batch can play.
    /// </summary>
    public sealed class RoundC2L4Tests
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
        private const string DeltaLevel = "C2_17";
        private const string MesaLevel = "C2_19";
        private const int SouthArm = 1;
        private const int NorthArm = 2;
        private const int DeltaWindows = 2;
        private const int SplitApproaches = 2;
        private const int MesaSinkholeFronts = 2;

        private static readonly string[] LavaLevels = { "C2_17", "C2_18" };
        private static readonly string[] SplitLevels = { "C2_16", "C2_19" };
        private static readonly int[] PlannedLengths = { 44, 46, 48, 50 };

        [Test]
        public void EveryLevelOfTheBatch_StandsOnItsSite_WithAValidMap_ItsNestsAndSinkholes_AndItsWaves()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            Assert.IsNotNull(catalog, CampaignPath);
            int before = ProjectGenerator.AshenBatchOne.Length + ProjectGenerator.AshenBatchTwo.Length + ProjectGenerator.AshenBatchThree.Length;
            for (int i = 0; i < ProjectGenerator.AshenBatchFour.Length; i++)
            {
                string key = ProjectGenerator.AshenBatchFour[i];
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

            foreach (string key in ProjectGenerator.AshenBatchThree)
            {
                earlier.Add(LevelSpecs.AshenLook(key, default).Landmark.Mesh);
            }

            var meshes = new HashSet<string>();
            foreach (string key in ProjectGenerator.AshenBatchFour)
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(LevelSpecs.AshenTint(key), spec.Tint, $"{key}: tint");
                Assert.IsNotNull(spec.Look, $"{key}: look");
                string mesh = LevelSpecs.AshenLook(key, default).Landmark.Mesh;
                Assert.IsTrue(meshes.Add(mesh), $"{key}: a set piece no other level of the batch has");
                Assert.IsFalse(earlier.Contains(mesh), $"{key}: a set piece no level 1 to 15 has");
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
            foreach (string key in ProjectGenerator.AshenBatchFour)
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
        public void TheStoryStep_WritesTheBatchsLines()
        {
            string source = File.ReadAllText(StoryGeneratorPath);
            StringAssert.Contains("CreateAshenDialogues16To19(", source, "a full Story run must write levels 16 to 19's lines too");
        }

        [Test]
        public void NoLevelOfTheBatch_GrantsAnything()
        {
            foreach (string key in ProjectGenerator.AshenBatchFour)
            {
                LevelDefinition level = Level(key);
                Assert.IsNull(level.Reward.NewTower, $"{key}: no new gun");
                Assert.IsTrue(level.Reward.NewPathObjects == null || level.Reward.NewPathObjects.Length == 0, $"{key}: no new gadget");
                Assert.IsNull(level.Reward.HeroPerk, $"{key}: no perk");
            }
        }

        // The plan's table (PLAN_C2.md): the run-up to the finale grows by two waves a level.
        [Test]
        public void TheLengths_AreThePlansTable_AndGrow()
        {
            for (int i = 0; i < ProjectGenerator.AshenBatchFour.Length; i++)
            {
                string key = ProjectGenerator.AshenBatchFour[i];
                int waves = LevelSpecs.ByKey(key).Waves.Waves;
                Assert.AreEqual(PlannedLengths[i], waves, $"{key}: the plan's length");
                Assert.That(waves, Is.InRange(ShortestLevel, LongestLevel), $"{key}: Ashen Reach runs 24 to 56 waves");
                if (i > 0)
                {
                    Assert.Greater(waves, PlannedLengths[i - 1], $"{key}: longer than the level before it");
                }
            }
        }

        [Test]
        public void LavaLies_WhereThePlansTableSays()
        {
            foreach (string key in ProjectGenerator.AshenBatchFour)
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
        public void AshRingAndBlackGlassMesa_StandOnASplitCentreBase_WithAnApproachPerSide()
        {
            foreach (string key in ProjectGenerator.AshenBatchFour)
            {
                bool split = System.Array.IndexOf(SplitLevels, key) >= 0;
                Assert.AreEqual(split, LevelSpecs.ByKey(key).Layout.Forward.SplitBase, $"{key}: split base in the spec");
                Assert.AreEqual(split ? SplitApproaches : 1, BaseFronts.ApproachPaths(Level(key)).Count, $"{key}: approaches as built");
            }
        }

        [Test]
        public void BlackGlassMesa_HasFourFronts_AndItsOwnFlightLanes()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(MesaLevel);
            RoadLayout layout = null;
            for (int attempt = 0; attempt < RoadGenerator.Attempts && layout == null; attempt++)
            {
                RoadLayout candidate = RoadGenerator.Build(spec.Layout, attempt);
                if (LayoutChecks.Check(candidate, spec.Layout, BalanceRules.Default).Count == 0)
                {
                    layout = candidate;
                }
            }

            Assert.IsNotNull(layout, "a fair layout");
            Assert.AreEqual(SplitApproaches, layout.Approaches.Count, "two roads to the base");
            Assert.AreEqual(MesaSinkholeFronts, LayoutChecks.SinkholeFronts(layout).Count, "a sinkhole front behind each of the west road's first two gates");
            Assert.IsTrue(spec.Layout.Forward.AuthorsAirRoutes, "two flight lanes of its own");
        }

        [Test]
        public void EmberDelta_LosesItsSouthArm_AndGainsItsNorthArm_AtTheFlood_WithItsLine()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(DeltaLevel);
            LevelDefinition level = Level(DeltaLevel);
            Assert.AreEqual(DeltaWindows, level.Routes.Length, "two route windows");
            Assert.IsTrue(System.Array.Exists(spec.Routes, r => r.Road == SouthArm && System.Array.TrueForAll(r.ClosesAtWave, w => w == LevelSpecs.DeltaFlood)), "the south arm closes at the flood");
            Assert.IsTrue(System.Array.Exists(spec.Routes, r => r.Road == NorthArm && System.Array.TrueForAll(r.OpensAtWave, w => w == LevelSpecs.DeltaFlood)), "the north arm opens at the flood");
            Assert.IsTrue(System.Array.Exists(level.StoryTriggers, t => t.Kind == StoryTriggerKind.WaveStart && t.Wave == LevelSpecs.DeltaFlood), "the flood's line on its wave");
        }

        private static LevelDefinition Level(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
            Assert.IsNotNull(level, $"Level_{key}: run ProjectGenerator.ApplyRoundC2L4");
            return level;
        }
    }
}
