using System.Text;
using Game.Balance;
using Game.Levels;
using UnityEditor;
using static System.FormattableString;

namespace Game.Editor
{
    /// <summary>
    /// C3-F10: the question the combinations raise for the balance, answered on paper. One level outside the campaign is
    /// searched twice with the same seed, once for the player who may combine guns and once for the one who never does, so
    /// the two can be laid side by side on every difficulty and health multiple.
    /// </summary>
    public static partial class BalanceStages
    {
        private const int NorthContinent = 2;

        /// <summary>A level on no map node as the search reads it: the player of the last campaign level, the level's own waves.</summary>
        public static PlanCell OutsideCell(LevelDefinition level, int continent, int difficulty)
        {
            Loaded loaded = Load(true);
            BalanceLedger.AddLevel(loaded.Model, level, continent, loaded.Catalog.Difficulties);
            AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath)?.Apply(loaded.Model);
            DifficultyProfile profile = loaded.Catalog.Difficulties[difficulty];
            LevelInput input = loaded.Model.InputFor(loaded.Model.Levels.Count - 1, difficulty);
            return new PlanCell
            {
                LevelKey = level.name,
                Node = -1,
                Difficulty = difficulty,
                Level = input,
                Waves = Waves(loaded.Model, level, profile),
                Stats = loaded.Model.Difficulties[difficulty],
                Rules = loaded.Model.Rules,
                RoleGuns = PlanRoles.RoleGuns(level, profile, input.Towers, RoleMatrix.Rules()),
                Raid = BossRaidLedger.Of(level, profile),
                March = BossRaidLedger.MarchOf(level, profile),
            };
        }

        /// <summary>The merge proof map (<see cref="ProjectGenerator.MergeProofLevelPath"/>) as a cell.</summary>
        public static PlanCell MergeProofCell(int difficulty) =>
            OutsideCell(AssetDatabase.LoadAssetAtPath<LevelDefinition>(ProjectGenerator.MergeProofLevelPath), NorthContinent, difficulty);

        /// <summary>One cell searched with and without combinations, as one line each.</summary>
        public static string CompareMerges(PlanCell cell, float multiple, int samples, int seed)
        {
            var text = new StringBuilder();
            foreach (bool merges in new[] { false, true })
            {
                PlanSearchInput input = cell.Input(multiple, samples, SpotsPerTypeMerges, seed);
                input.AllowMerges = merges;
                StrategySearchResult result = StrategySearch.Run(input);
                PlanOutcome top = result.Top[0].Outcome;
                int merged = result.Top.FindAll(t => t.Outcome.Merges > 0).Count;
                text.Append(Invariant($"{cell.LevelKey} {DifficultyName(cell.Difficulty),-7} x{multiple:0.00} {(merges ? "merging " : "no merge")} best {Outcome(top),-18} score {top.Score,7:0} margin {top.Margin:0.00} cover {top.MeanCover:0.00} merges {top.Merges} bias {result.Top[0].Strategy.MergeBias:0.0} | holding {result.Holding}/{result.Sampled} sampled, {merged}/{result.Top.Count} of the best combine\n"));
                if (result.BestMerging.Outcome != null)
                {
                    PlanOutcome combining = result.BestMerging.Outcome;
                    text.Append(Invariant($"    best that combines: {Outcome(combining),-18} score {combining.Score,7:0} margin {combining.Margin:0.00} cover {combining.MeanCover:0.00} merges {combining.Merges} bias {result.BestMerging.Strategy.MergeBias:0.0}\n"));
                }
            }

            return text.ToString();
        }

        private const int SpotsPerTypeMerges = 6;
    }
}
