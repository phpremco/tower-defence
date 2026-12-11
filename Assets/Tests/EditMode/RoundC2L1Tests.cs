using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Batch C2-L1: Ashen Reach's levels 1 to 5 as imported (TowerDefenseWorkers rC2P/PLAN_C2.md, section 4). Each level
    /// exists on its map site with a valid map, its nests in use and four wave sets of its length; it wears the tint,
    /// the look and the story rows written ahead of it (rounds C2-F8a and C2-F1); Cinderwall grants Crysium Rounds;
    /// lava lies only on Smoke Causeway; no creature of the batch is new to the player; the lengths stay in the plan's
    /// band; and the continent's budgets follow the round-66 rule on what it opens.
    /// </summary>
    public sealed class RoundC2L1Tests
    {
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const int Ashen = 1;
        private const int Difficulties = 4;
        private const int ShortestLevel = 24;
        private const int LongestLevel = 56;
        private const string LavaElement = "Fire";
        private const string LavaLevel = "C2_05";
        private const string PerkLevel = "C2_04";

        [Test]
        public void EveryLevelOfTheBatch_StandsOnItsSite_WithAValidMap_ItsNestsInUse_AndItsWaves()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            Assert.IsNotNull(catalog, CampaignPath);
            for (int i = 0; i < ProjectGenerator.AshenBatchOne.Length; i++)
            {
                string key = ProjectGenerator.AshenBatchOne[i];
                LevelDefinition level = Level(key);
                Assert.AreSame(level, catalog.Nodes[catalog.FirstNode(Ashen) + i].Level, $"{key}: site {i + 1} of Ashen Reach");
                Assert.IsNotNull(level.SpawnOrigins, $"{key}: without spawn origins the game ignores its nests");
                var errors = new List<string>();
                LevelValidator.Validate(level, errors);
                CollectionAssert.IsEmpty(errors, $"{key}: the level validator");
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(spec.Layout.Forward.Nests.Length, level.Nests.Length, $"{key}: every written nest is on the map");
                Assert.IsNotNull(level.Waves, $"{key}: waves");
                Assert.AreEqual(Difficulties, level.Waves.Sets.Length, $"{key}: a wave set per difficulty");
                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    Assert.AreEqual(spec.Waves.Waves, level.Waves.For(difficulty).Length, $"{key} {difficulty.name}: waves");
                }
            }
        }

        [Test]
        public void EveryLevel_WearsTheTintLookAndStory_WrittenAheadOfIt()
        {
            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(LevelSpecs.AshenTint(key), spec.Tint, $"{key}: tint");
                Assert.IsNotNull(spec.Look, $"{key}: look");
                string mesh = LevelSpecs.AshenLook(key, default).Landmark.Mesh;
                Assert.AreEqual(mesh, spec.Look.Landmark.Mesh, $"{key}: the look kit's landmark");
                LevelDefinition level = Level(key);
                Assert.AreEqual(1, level.Landmarks.Length, $"{key}: one set piece");
                Assert.AreEqual(mesh, level.Landmarks[0].Mesh, $"{key}: the landmark on the map");
                Assert.IsTrue(level.Landmarks[0].Cell.x > 0 && level.Landmarks[0].Cell.y > 0, $"{key}: the landmark has a cell of the map");
                // An island's build cells are not closed by a landmark (Smoke Causeway's first draft stood the spire on one).
                Assert.IsFalse(new BuildGrid(level).CanBuild(level.Landmarks[0].Cell), $"{key}: no gun is built where the set piece stands");

                StorySpec[] rows = LevelSpecs.AshenStory(key);
                Assert.Greater(rows.Length, 0, $"{key}: story rows");
                Assert.AreEqual(rows.Length, spec.Story.Length, $"{key}: its story is the rows written ahead");
                for (int i = 0; i < rows.Length; i++)
                {
                    Assert.AreEqual(rows[i].Kind, spec.Story[i].Kind, $"{key}: row {i}");
                    Assert.AreEqual(rows[i].Dialogue, spec.Story[i].Dialogue, $"{key}: row {i}");
                }
            }
        }

        [Test]
        public void Cinderwall_GrantsCrysiumRounds_AndNoOtherLevelOfTheBatchGrantsAPerk()
        {
            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                LevelDefinition level = Level(key);
                if (key == PerkLevel)
                {
                    Assert.IsNotNull(level.Reward.HeroPerk, $"{key}: the reward of level 4 is the pistol perk");
                    Assert.AreEqual(ProjectGenerator.CrysiumRoundsId, level.Reward.HeroPerk.name);
                }
                else
                {
                    Assert.IsNull(level.Reward.HeroPerk, $"{key}: no perk");
                }

                Assert.IsNull(level.Reward.NewTower, $"{key}: no new gun before the Cryo Turret (level 6's reward)");
            }
        }

        [Test]
        public void TheLengths_StayInThePlansBand_AndNeverRepeatOrShrink()
        {
            int before = 0;
            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                int waves = LevelSpecs.ByKey(key).Waves.Waves;
                Assert.That(waves, Is.InRange(ShortestLevel, LongestLevel), $"{key}: Ashen Reach runs 24 to 56 waves");
                Assert.Greater(waves, before, $"{key}: longer than the level before it");
                before = waves;
            }

            Assert.AreEqual(ShortestLevel, LevelSpecs.ByKey(ProjectGenerator.AshenBatchOne[0]).Waves.Waves, "the continent opens on its shortest level");
        }

        [Test]
        public void LavaLies_OnlyOnSmokeCauseway()
        {
            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                ForwardDefenceSpec forward = LevelSpecs.ByKey(key).Layout.Forward;
                bool lava = forward.Islands.Length > 0 && forward.IslandLiquid == LavaElement;
                foreach (LiquidRect liquid in forward.Liquids)
                {
                    lava |= liquid.Element == LavaElement;
                }

                Assert.AreEqual(key == LavaLevel, lava, $"{key}: a lava field (the hive of level 4 is a vent, not a field)");
            }
        }

        [Test]
        public void NoCreatureOfTheBatch_IsNewToThePlayer()
        {
            var known = new HashSet<string>();
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                known.UnionWith(Creatures(spec.Waves));
            }

            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                foreach (string creature in Creatures(LevelSpecs.ByKey(key).Waves))
                {
                    CollectionAssert.Contains(known, creature, $"{key}: {creature} was never met on Crystal Plains; the continent's first new creature is level 6's teaser");
                }

                Assert.AreEqual(0, LevelSpecs.ByKey(key).Waves.Teasers.Length, $"{key}: no teaser before level 6");
            }
        }

        [Test]
        public void TheContinentsBudgets_FollowTheRoundSixtySixRule_OnWhatItOpens()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<Game.Economy.UpgradeCatalog>(BalanceStages.UpgradesPath);
            Assert.IsNotNull(catalog, BalanceStages.UpgradesPath);
            var upgrades = new List<UpgradeStats>();
            foreach (Game.Economy.UpgradeDefinition upgrade in catalog.Upgrades)
            {
                upgrades.Add(BalanceLedger.Stats(upgrade));
            }

            BalanceRules rules = BalanceSheet.Rules;
            BalanceSheet.Continent continent = BalanceSheet.Continents[Ashen];
            int research = UpgradeEconomy.Opened(upgrades, Ashen, power: false, rules);
            Assert.AreEqual(UpgradeEconomy.ResearchBudget(research, rules), continent.ResearchBudget, $"the budget share of the {research} research Ashen Reach opens");
            Assert.AreEqual(UpgradeEconomy.Opened(upgrades, Ashen, power: true, rules), continent.PowerBudget, "the power its tiers of the drone upgrades cost");
        }

        private static LevelDefinition Level(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
            Assert.IsNotNull(level, $"Level_{key}: run ProjectGenerator.ApplyRoundC2L1");
            return level;
        }

        // Every creature a script can send: its troops, its raid flyer, its bosses and its written surprises.
        private static IEnumerable<string> Creatures(WaveScriptSpec script)
        {
            foreach (TroopSpec troop in script.Troops)
            {
                yield return troop.Enemy;
            }

            if (!string.IsNullOrEmpty(script.Flyer))
            {
                yield return script.Flyer;
            }

            foreach (BossSpec boss in script.Bosses)
            {
                yield return boss.Enemy;
            }

            foreach (SurpriseSpec surprise in script.Surprises)
            {
                foreach (SurpriseEntrySpec entry in surprise.Entries)
                {
                    yield return entry.Enemy;
                }
            }
        }
    }
}
