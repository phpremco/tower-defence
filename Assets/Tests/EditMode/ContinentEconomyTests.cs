using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The research and power curve per continent (Docs/BALANCE.md): Easy everywhere in a continent pays a fifth of its
    /// research budget, Psycho everywhere all of it; Psycho pays the power budget; payouts depend on a level's index only.
    /// </summary>
    public sealed class ContinentEconomyTests
    {
        private static readonly BalanceRules Rules = BalanceRules.Default;
        private const int CrystalBudget = 844;
        private const int CrystalPower = 186;
        private const double PowerTolerance = 0.06;

        [Test]
        public void Weights_RiseGently_AndTheFinalePaysDouble()
        {
            Assert.AreEqual(1.0, ContinentEconomy.ResearchWeight(0, Rules), 1e-9);
            Assert.AreEqual(1.5, ContinentEconomy.ResearchWeight(18, Rules), 1e-9);
            Assert.AreEqual(2.0, ContinentEconomy.ResearchWeight(19, Rules), 1e-9);
            Assert.AreEqual(25.75, ContinentEconomy.ResearchWeightSum(Rules), 1e-9);
        }

        [Test]
        public void CrystalPlains_PaysTheSpecNumbers()
        {
            Assert.AreEqual(7, ContinentEconomy.Research(CrystalBudget, 0, Rules), "level 1 on Easy");
            Assert.AreEqual(7, ContinentEconomy.Research(CrystalBudget, 5, Rules), "level 6 on Easy");
            Assert.AreEqual(8, ContinentEconomy.Research(CrystalBudget, 6, Rules), "level 7 on Easy");
            Assert.AreEqual(10, ContinentEconomy.Research(CrystalBudget, 18, Rules), "level 19 on Easy");
            Assert.AreEqual(13, ContinentEconomy.Research(CrystalBudget, 19, Rules), "the finale on Easy");
            Assert.AreEqual(35, (int)(ContinentEconomy.Research(CrystalBudget, 0, Rules) * Rules.ResearchMultipliers[3]), "level 1 on Crazy is 7 x 5");
        }

        [Test]
        public void AContinent_PaysAFifthOnEasy_AndAllOnPsycho()
        {
            foreach (BalanceSheet.Continent continent in BalanceSheet.Continents)
            {
                if (continent.ResearchBudget == 0)
                {
                    continue;
                }

                int easy = 0;
                int power = 0;
                for (int i = 0; i < Rules.LevelsPerContinent; i++)
                {
                    easy += ContinentEconomy.Research(continent.ResearchBudget, i, Rules);
                    power += ContinentEconomy.Power(continent.PowerBudget, (int)Rules.ExpectedBossesPerLevel, Rules);
                }

                Assert.AreEqual(0.2, easy / (double)continent.ResearchBudget, 0.03, $"{continent.Key}: Easy everywhere");
                Assert.AreEqual(1.0, easy * Rules.ResearchMultipliers[3] / continent.ResearchBudget, 0.05, $"{continent.Key}: Psycho everywhere");
                // Power pays about four a level, so rounding to whole points costs up to a twentieth of the budget.
                Assert.AreEqual(1.0, power * Rules.PowerMultipliers[3] / continent.PowerBudget, PowerTolerance, $"{continent.Key}: power on Psycho");
                Assert.AreEqual(0f, Rules.PowerMultipliers[0], "Easy pays no power");
            }
        }

        // C2-F0: Ashen Reach is index 1 of the budgets, the tier caps and the level specs, and opens tiers five and six.
        [Test]
        public void AshenReach_IsIndexOne_AndOpensTiersFiveAndSix()
        {
            Assert.AreEqual("C2", BalanceSheet.Continents[1].Key);
            CollectionAssert.AreEqual(System.Array.ConvertAll(LevelSpecs.Ashen, spec => spec.Key), System.Array.ConvertAll(LevelSpecs.Continents[1], spec => spec.Key));
            Assert.AreEqual(4, Rules.UpgradeTierCap(0), "Crystal Plains opens tiers one to four");
            Assert.AreEqual(6, Rules.UpgradeTierCap(1), "Ashen Reach opens five and six");
        }

        // A continent's levels pay research and power from its budgets, and a budget of zero pays nothing at all. Ashen
        // Reach's budgets are set with its first levels (by the round-66 share of the tiers it opens, once its own upgrades
        // are known); until then it has no level, and this keeps its first one from paying nothing by accident.
        [Test]
        public void EveryContinentWithLevels_HasItsResearchAndPowerBudgets()
        {
            int checkedContinents = 0;
            for (int c = 0; c < LevelSpecs.Continents.Length; c++)
            {
                if (LevelSpecs.Continents[c].Length == 0)
                {
                    continue;
                }

                checkedContinents++;
                Assert.Greater(BalanceSheet.Continents[c].ResearchBudget, 0, $"{BalanceSheet.Continents[c].Key} has levels, so it needs a research budget");
                Assert.Greater(BalanceSheet.Continents[c].PowerBudget, 0, $"{BalanceSheet.Continents[c].Key} has levels, so it needs a power budget");
            }

            Assert.Greater(checkedContinents, 0);
        }

        [Test]
        public void ASmallBudget_NeverPaysBelowTheFloor()
        {
            for (int i = 0; i < Rules.LevelsPerContinent; i++)
            {
                Assert.GreaterOrEqual(ContinentEconomy.Research(40, i, Rules), Rules.MinResearchPerLevel);
            }

            Assert.AreEqual(0, ContinentEconomy.Research(0, 0, Rules), "a continent without a budget pays nothing");
        }

        [Test]
        public void Bosses_PayMorePower()
        {
            Assert.Greater(ContinentEconomy.Power(CrystalPower, 3, Rules), ContinentEconomy.Power(CrystalPower, 1, Rules));
            Assert.AreEqual(4, ContinentEconomy.Power(CrystalPower, 2, Rules), "about four a level");
        }

        [Test]
        public void Psycho_IsTheFirstAttemptPlayer_NotTheEndGame()
        {
            var campaign = new System.Collections.Generic.List<CampaignLevel>
            {
                new CampaignLevel { Key = "A1", Continent = 0, RewardTowerId = "Laser", Research = 10 },
                new CampaignLevel { Key = "A2", Continent = 0, Research = 10 },
                new CampaignLevel { Key = "B1", Continent = 1, RewardTowerId = "Cryo", Research = 10 },
            };
            var upgrades = new System.Collections.Generic.List<UpgradeStats>();

            // The curator (round 22e): the expected player of a cell is the one who first plausibly tries it. A Psycho player on A2
            // has cleared A1 on every difficulty (1 + 2 + 3 + 5) and A2 itself on Easy, Medium and Hard (1 + 2 + 3) and owns A1's reward.
            PlayerState crazy = Progression.StateAt(campaign, 1, Progression.EndGameDifficulty, new[] { "Rifle" }, upgrades, Rules);
            Assert.IsTrue(crazy.OwnedTowers.Contains("Laser"), "the level before's weapon");
            Assert.IsFalse(crazy.OwnedTowers.Contains("Cryo"), "not the next continent's");
            Assert.AreEqual(10 * 11 + 10 * 6, crazy.ResearchEarned, "A1 on all four difficulties plus A2 on the three below Psycho");
            PlayerState first = Progression.StateAt(campaign, 0, Progression.EndGameDifficulty, new[] { "Rifle" }, upgrades, Rules);
            Assert.AreEqual(10 * 6, first.ResearchEarned, "the first level on Psycho: its own research on Easy, Medium and Hard, nothing more");
            // Changed 2026-11-27 (S5 round C5, the curator): the roster is a first-time player's on every difficulty, so the
            // level's own reward weapon is never in hand (round 22f gave it to the Hard and Psycho player).
            for (int d = 0; d < 4; d++)
            {
                Assert.IsFalse(Progression.StateAt(campaign, 0, d, new[] { "Rifle" }, upgrades, Rules).OwnedTowers.Contains("Laser"), "the level's own reward is not owned on difficulty " + d);
            }

            Assert.IsTrue(Progression.OwnsRewardOf(0, 1), "the reward of the level before");
            Assert.IsFalse(Progression.OwnsRewardOf(1, 1), "never the level's own");
            Assert.IsFalse(Progression.OwnsRewardOf(2, 1), "nor a later level's");
            PlayerState hard = Progression.StateAt(campaign, 1, 2, new[] { "Rifle" }, upgrades, Rules);
            Assert.AreEqual(10 * 5 + 10 * 2, hard.ResearchEarned, "a Hard player: the level before on Medium and Hard, the level itself on Medium");
            for (int d = 0; d < 4; d++)
            {
                Assert.LessOrEqual(Progression.StateAt(campaign, 0, d, new[] { "Rifle" }, upgrades, Rules).ResearchEarned, Progression.StateAt(campaign, 1, d, new[] { "Rifle" }, upgrades, Rules).ResearchEarned, "research never falls from one level to the next on a difficulty");
            }
            Assert.AreEqual(3, Progression.EndOfContinent(campaign, 2));
        }
    }
}
