using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// One level on one difficulty as the plan search reads it, complete and free of the engine: written to a file by the
    /// editor (Game.Editor.PlanCellGraph) and searched outside it on every core, or searched in place. The search
    /// answers a yes or no, "can this level be won by someone who knows what comes when" (ruling 256).
    /// </summary>
    public sealed class PlanCell
    {
        public string LevelKey = string.Empty;
        public int Node;
        public int Difficulty;
        public LevelInput Level;
        public List<WaveSpec> Waves = new List<WaveSpec>();
        public DifficultyStats Stats;
        public BalanceRules Rules;
        public List<string[]> RoleGuns = new List<string[]>();
        public BossRaidFacts Raid = new BossRaidFacts();
        public BossMarchFacts March = new BossMarchFacts();

        /// <summary>The level's waves as they are really fought: the raid on its wave, and the boss's last march in the finale.</summary>
        public static IReadOnlyList<WaveSpec> Fought(IReadOnlyList<WaveSpec> waves, BossRaidFacts raid, BossMarchFacts march)
        {
            EnemyStats boss = waves.Count > 0 ? waves[waves.Count - 1].Groups.Find(g => g.Enemy != null && g.Enemy.IsContinentBoss).Enemy : null;
            return boss == null ? waves : march.Fought(raid.Fought(waves), boss.EffectiveHealth);
        }

        /// <summary>
        /// The search's input with every creature's health at <paramref name="multiple"/> times the data, as a pressure run
        /// plays it, and the continent boss's raid and march in its waves.
        /// </summary>
        public PlanSearchInput Input(float multiple, int samples, int spotsPerType, int seed)
        {
            return new PlanSearchInput
            {
                LevelKey = LevelKey,
                Difficulty = Difficulty,
                Level = Level,
                Waves = Fought(Waves, Raid, March),
                Stats = Stats.WithHealth(Stats.Health * multiple),
                Judge = Rules.HumanWithHero(),
                Cap = Rules.HeroCapFor(Difficulty) * (1f + Rules.BeatableTolerance),
                MaxTowerTypes = Rules.PlanTowerTypeCap,
                RoleGuns = RoleGuns,
                AllowSell = false,
                Samples = samples,
                SpotsPerType = Math.Max(1, spotsPerType),
                Seed = seed,
                BossForesight = true,
            };
        }
    }
}
