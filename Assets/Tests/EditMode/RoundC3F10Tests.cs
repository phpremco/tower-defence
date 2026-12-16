using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Round C3-F10, combining for the planner: a plan can take two neighbouring guns for the one they become at the game's
    /// own rules, the merged gun is never for sale, the paper counts its effect, the mode that forbids combinations never
    /// makes one, and nothing of it reaches a level that offers none.
    /// </summary>
    public sealed class RoundC3F10Tests
    {
        private const int Medium = 1;
        private const int Samples = 60;
        private const int Seed = 3;
        private const int Spots = 6;
        private const float Tolerance = 0.001f;

        private static PlanCell _cell;

        private static PlanCell Cell => _cell ??= BalanceStages.MergeProofCell(Medium);

        private static PlanSearchInput Input(bool merges)
        {
            PlanSearchInput input = Cell.Input(1f, Samples, Spots, Seed);
            input.AllowMerges = merges;
            return input;
        }

        private static MergeStats Merge(string result) => Cell.Level.Merges.Find(m => m.Result.Id == result);

        [OneTimeTearDown]
        public void Forget() => _cell = null;

        [Test]
        public void ProofMap_OffersBothCombinations_AsGunsNobodyCanBuy()
        {
            Assert.AreEqual(2, Cell.Level.Merges.Count);
            foreach (MergeStats merge in Cell.Level.Merges)
            {
                TowerStats result = Cell.Level.Towers.Find(t => t.Id == merge.Result.Id);
                Assert.IsNotNull(result, merge.Id);
                Assert.IsTrue(result.Merged && !result.IsGun, merge.Id);
                Assert.IsTrue(Cell.Level.Towers.Find(t => t.Id == merge.First).IsGun && Cell.Level.Towers.Find(t => t.Id == merge.Second).IsGun, merge.Id);
                TowerBoost a = Cell.Level.BoostOf(merge.First);
                TowerBoost b = Cell.Level.BoostOf(merge.Second);
                Assert.AreEqual((a.Damage + b.Damage) * 0.5f, Cell.Level.BoostOf(merge.Result.Id).Damage, Tolerance, "the mean of the parents' upgrades (ruling 267)");
            }
        }

        [Test]
        public void CampaignLevels_OfferNone_AndTheirSearchDrawsNothingForThem()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            for (int index = 0; index < loaded.Model.Levels.Count; index++)
            {
                if (loaded.Model.Facts[index].Merges.Count == 0)
                {
                    LevelInput input = loaded.Model.InputFor(index, Medium);
                    Assert.IsEmpty(input.Merges, loaded.Model.Levels[index].Key);
                    Assert.IsFalse(input.Towers.Exists(t => t.Merged), loaded.Model.Levels[index].Key);
                }
            }

            PlanCell plain = BalanceStages.CellOf(loaded, 0, Medium);
            PlanSearchInput with = plain.Input(1f, Samples, Spots, Seed);
            PlanSearchInput without = plain.Input(1f, Samples, Spots, Seed);
            without.AllowMerges = false;
            StrategySearchResult a = StrategySearch.Run(with);
            StrategySearchResult b = StrategySearch.Run(without);
            Assert.AreEqual(a.Top.Count, b.Top.Count);
            for (int i = 0; i < a.Top.Count; i++)
            {
                Assert.AreEqual(a.Top[i].Outcome.Score, b.Top[i].Outcome.Score, "place " + i);
                Assert.AreEqual(0f, a.Top[i].Strategy.MergeBias);
            }
        }

        [Test]
        public void Taught_ByAnEarlierLevelOnly()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ProjectGenerator.MergeProofLevelPath);
            BalanceLedger.AddLevel(loaded.Model, level, 1, loaded.Catalog.Difficulties);
            int last = loaded.Model.Levels.Count - 1;
            loaded.Model.Facts[last].OutsideCampaign = false;
            foreach (CampaignLevel row in loaded.Model.Levels)
            {
                row.RewardRecipeId = string.Empty; // ruling 281: the campaign teaches both since batch C3-L1
            }

            Assert.IsEmpty(loaded.Model.InputFor(last, Medium).Merges, "the level teaches one itself, which its first clear hands out");
            loaded.Model.Levels[0].RewardRecipeId = loaded.Model.Facts[last].Merges[0].Id;
            List<MergeStats> known = loaded.Model.InputFor(last, Medium).Merges;
            Assert.AreEqual(1, known.Count);
            Assert.AreEqual(loaded.Model.Facts[last].Merges[0].Id, known[0].Id);
        }

        [Test]
        public void MergeStep_TakesBothGuns_AtThePriceOfTheCombination()
        {
            MergeStats merge = Merge(ProjectGenerator.ArcLaserId);
            (Cell at, Cell beside) = Pair();
            var build = new[]
            {
                new PlanStep { Kind = PlanStep.Build, Item = merge.First, X = at.X, Y = at.Y },
                new PlanStep { Kind = PlanStep.Build, Item = merge.Second, X = beside.X, Y = beside.Y },
            };
            var step = new PlanStep { Kind = PlanStep.Merge, Item = merge.Id, X = at.X, Y = at.Y };
            PlanOutcome apart = Play(build);
            PlanOutcome combined = Play(new[] { build[0], build[1], step });
            Assert.AreEqual(0, apart.Merges);
            Assert.AreEqual(1, combined.Merges);
            Assert.AreEqual(2, Towers(apart));
            Assert.AreEqual(1, Towers(combined));
            Assert.AreEqual(merge.Cost, Spent(combined) - Spent(apart));

            PlanOutcome alone = Play(new[] { build[0], step });
            Assert.AreEqual(0, alone.Merges, "one gun has nothing to combine with");
            Assert.AreEqual(0, alone.StepsBlocked, "a step that cannot be taken is skipped, not waited for");
        }

        [Test]
        public void Forbidden_NoPlanCombines_Allowed_SomeDo()
        {
            StrategySearchResult never = StrategySearch.Run(Input(false));
            Assert.IsFalse(never.Top.Exists(t => t.Outcome.Merges > 0 || t.Strategy.MergeBias > 0f));
            StrategySearchResult may = StrategySearch.Run(Input(true));
            Assert.IsNull(never.BestMerging.Outcome);
            Assert.IsNotNull(may.BestMerging.Outcome, "no strategy on the proof map combined anything");
            Assert.Greater(may.BestMerging.Outcome.Merges, 0);
        }

        [Test]
        public void AStrategyWrittenBefore_NeverCombines()
        {
            StrategySpec creative = StrategySpec.Creative(Cell.LevelKey, Medium);
            Assert.AreEqual(0f, creative.MergeBias);
            Assert.AreEqual(0, StrategyExecutor.Evaluate(Input(true), creative).Merges);
            creative.MergeBias = 1.3f;
            StrategySpec plain = StrategySpec.Creative(Cell.LevelKey, Medium);
            Assert.AreEqual(StrategyExecutor.Evaluate(Input(true), plain).Score, StrategyExecutor.Evaluate(Input(false), creative).Score, Tolerance, "forbidden, the bias changes nothing");
        }

        [Test]
        public void Chain_GrowsWithTheCrowd_AndStopsAtTheLastBody()
        {
            TowerStats arc = Merge(ProjectGenerator.ArcLaserId).Result;
            Assert.AreEqual(1f, ShotEffectRule.Chain(arc, 0, 0f, 20f), Tolerance, "nobody near");
            Assert.AreEqual(1f, ShotEffectRule.Chain(arc, 0, float.PositiveInfinity, 1f), Tolerance, "one body");
            Assert.AreEqual(1f + arc.JumpShare, ShotEffectRule.Chain(arc, 0, float.PositiveInfinity, 2f), Tolerance);
            Assert.Greater(ShotEffectRule.Chain(arc, 2, float.PositiveInfinity, 20f), ShotEffectRule.Chain(arc, 0, float.PositiveInfinity, 20f));
            Assert.AreEqual(1f, ShotEffectRule.Chain(Cell.Level.Towers[0], 0, float.PositiveInfinity, 20f), "a plain gun's shot stops where it lands");
        }

        [Test]
        public void Break_NeedsASecondHit_AndAChillThatLasts()
        {
            TowerStats shatter = Merge(ProjectGenerator.ShatterId).Result;
            float interval = shatter.Levels[0].Interval;
            Assert.AreEqual(1f, ShotEffectRule.Break(shatter, interval, 50f, 50f), Tolerance);
            Assert.AreEqual(1f, ShotEffectRule.Break(shatter, shatter.ChillSeconds + 1f, 50f, 5000f), Tolerance, "the chill is over before the next slug");
            float big = ShotEffectRule.Break(shatter, interval, 50f, 5000f);
            Assert.Greater(big, ShotEffectRule.Break(shatter, interval, 50f, 150f));
            Assert.LessOrEqual(big, shatter.ChilledFactor);
        }

        private static (Cell At, Cell Beside) Pair()
        {
            foreach (Cell spot in Cell.Level.Geometry.Spots)
            {
                foreach (Cell beside in MergeStats.Neighbours(spot))
                {
                    if (Cell.Level.Geometry.Spots.Exists(s => s.X == beside.X && s.Y == beside.Y))
                    {
                        return (spot, beside);
                    }
                }
            }

            Assert.Fail("no two neighbouring spots");
            return default;
        }

        private static PlanOutcome Play(PlanStep[] steps)
        {
            PlanSearchInput input = Input(true);
            return PlanEvaluator.Evaluate(input.Level, input.Waves, input.Stats, input.Judge, new PlanSpec { Level = input.LevelKey, Difficulty = Medium, Steps = steps }, input.Cap);
        }

        private static int Towers(PlanOutcome outcome) => outcome.Lines[outcome.Lines.Count - 1].Towers;

        private static int Spent(PlanOutcome outcome)
        {
            int spent = 0;
            foreach (PlanWaveLine line in outcome.Lines)
            {
                spent += line.Spent;
            }

            return spent;
        }
    }
}
