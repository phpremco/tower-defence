using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// Turns a wave script into the spawn groups of one wave on one difficulty, with the health multiplier the solver chose. The kind of wave
    /// decides how the budget is spent (a rush of the cheapest creatures, a heavy wave led by the toughest, an air raid);
    /// the wave grammar (round 79, <see cref="WaveGrammar"/>) lays the creatures out in time: clusters with breathers, a
    /// tank with its escort, a combo swarm, a surprise out of a rift or down the second road in the middle of the wave,
    /// and a boss that walks in with the last cluster of a thin crowd. Deterministic:
    /// the same script, health and seed give the same wave in the editor and in the BalanceLab tool.
    /// </summary>
    public static class WaveComposer
    {
        public const int Road = 0;
        public const int NorthAirRoute = 1;
        public const int SouthAirRoute = 2;

        private const float BossDelaySeconds = 14f;
        private const float EscortDelaySeconds = 5f;
        private const float TroopStagger = 2.5f;
        private const float RushBudget = 1.2f;
        private const float HeavyBias = 0.6f;
        private const float MinShare = 0.35f;
        private const int MaxGroupCount = 64;
        private const float RushTempo = 0.6f;
        private const float HeavyShare = 0.55f;
        private const float AirShare = 0.35f;
        private const float AirGroundShare = 0.4f;
        private const float SprinkleShare = 0.15f;
        // The default spacing of flyers in an air raid and in the sprinkle; a script may pack its raids tighter.
        private const float FlyerInterval = 1.6f;
        private const float ClusterInnerIntervalShare = 0.5f;
        private const float ClusterMinInterval = 0.2f;
        private const float PackInnerIntervalShare = 0.35f;
        private const float TeaserDelaySeconds = 6f;
        private const float TeaserInterval = 1.2f;

        // Flyers that sweep in behind the last boss, per difficulty.
        private static readonly int[] BossEscortFlyers = { 0, 1, 2, 4 };

        // Cluster sizes a stream is cut into; several patterns keep neighbouring streams from marching in step.
        private static readonly int[][] ClusterPatterns =
        {
            new[] { 1, 2, 1, 3 },
            new[] { 2, 1, 3 },
            new[] { 1, 1, 2, 4 },
            new[] { 3, 1, 2 },
        };

        public enum Kind
        {
            Plain = 0,
            Rush = 1,
            Heavy = 2,
            Air = 3,
        }

        /// <summary>A stable hash of the level key (FNV-1a), so seeds do not depend on the runtime's string hashing.</summary>
        public static int StableHash(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in text)
                {
                    hash = (hash ^ c) * 16777619;
                }

                return (int)hash;
            }
        }

        public static int Seed(string levelKey, int difficulty, int waveIndex)
        {
            unchecked
            {
                return StableHash(levelKey) * 31 + difficulty * 131 + waveIndex;
            }
        }

        /// <summary>The boss on this wave for this difficulty, or null.</summary>
        public static BossSpec BossOn(WaveScriptSpec script, int difficulty, int number)
        {
            foreach (BossSpec boss in script.Bosses)
            {
                if (boss.Wave == number && boss.MinDifficulty <= difficulty)
                {
                    return boss;
                }
            }

            return null;
        }

        public static Kind KindOf(WaveScriptSpec script, int difficulty, int number)
        {
            if (IsAirWave(script, difficulty, number))
            {
                return Kind.Air;
            }

            switch (script.Rhythm.Length == 0 ? 'P' : script.Rhythm[(number - 1) % script.Rhythm.Length])
            {
                case 'R':
                    return Kind.Rush;
                case 'H':
                    return Kind.Heavy;
                default:
                    return Kind.Plain;
            }
        }

        public static WaveSpec Compose(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, float health, int secondRoad, BalanceRules rules) =>
            Compose(script, enemies, difficulty, number, health, secondRoad, rules, GrowthOn(script, enemies, difficulty, number, secondRoad, rules));

        /// <summary>
        /// What a counter trait's troops gain on one wave (round 68, the growth layer of the combat rules): 1 up to the end of the
        /// grace window after the trait's first wave, then the difficulty's growth factor per wave (BalanceRules.ArmourGrowth), capped. A defence without the
        /// counter tower may hold the first waves of a trait and must lose a few waves later; the player's own curve does not
        /// move, because the solver sizes the wave against a player who buys the counter.
        /// </summary>
        public readonly struct TraitGrowth
        {
            public TraitGrowth(float armour, float air)
            {
                Armour = armour;
                Air = air;
            }

            public float Armour { get; }
            public float Air { get; }

            public static TraitGrowth None => new TraitGrowth(1f, 1f);
        }

        /// <summary>The most a trait's troops may gain over what the script writes: past it a wave would be nothing else.</summary>
        public const float MaxTraitGrowth = 6f;

        // The pack a plated troop walks in once it has grown past its grace window.
        private const int GrownPack = 3;

        public static TraitGrowth GrowthOn(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, int secondRoad, BalanceRules rules)
        {
            float armour = rules.ArmourGrowthFor(difficulty);
            float air = rules.AirGrowthFor(difficulty);
            if (armour == 1f && air == 1f)
            {
                return TraitGrowth.None;
            }

            // Plated troops grow where armour is the only counter trait the difficulty of the level sends (BalanceRules.ArmourGrowth):
            // where flyers come too, their raids are what ends a defence that lacks a counter.
            if (armour != 1f && FirstTraitWave(script, enemies, difficulty, secondRoad, rules, true) > 0)
            {
                armour = 1f;
            }

            int grace = script.GraceWavesFor(difficulty);
            return new TraitGrowth(
                Grown(armour, number, armour == 1f ? 0 : FirstTraitWave(script, enemies, difficulty, secondRoad, rules, false), grace, script.FallWithinWavesFor(difficulty)),
                Grown(air, number, air == 1f ? 0 : FirstTraitWave(script, enemies, difficulty, secondRoad, rules, true), grace, script.FallWithinWavesFor(difficulty)));
        }

        // The troops grow wave by wave through the window the defence without the counter must fall in, then stay as they are.
        private static float Grown(float growth, int number, int first, int grace, int fallWithin)
        {
            int past = first > 0 ? Math.Min(number - first - grace + 1, Math.Max(1, fallWithin)) : 0;
            return growth == 1f || past <= 0 ? 1f : Math.Min(MaxTraitGrowth, (float)Math.Pow(growth, past));
        }

        /// <summary>
        /// The first wave (from 1) a troop with the trait walks or flies in on this difficulty, as the script composes it without
        /// growth (bosses apart: the window is about the troops a counter tower is bought for); zero when none does. Remembered
        /// on the script per difficulty and raid floor, because the solver composes a wave thousands of times.
        /// </summary>
        public static int FirstTraitWave(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int secondRoad, BalanceRules rules, bool air)
        {
            long key = (rules.Grammar.Surprises ? 0L : 1L << 40) | ((long)script.FlyingTroopFloorFor(difficulty) << 24) | ((long)script.FirstAirWaveFloorFor(difficulty) << 8) | ((long)difficulty << 1) | (air ? 1L : 0L);
            if (script.FirstTraitWaves.TryGetValue(key, out int first))
            {
                return first;
            }

            first = 0;
            for (int number = 1; number <= script.Waves && first == 0; number++)
            {
                foreach (GroupSpec group in Compose(script, enemies, difficulty, number, 1f, secondRoad, rules, TraitGrowth.None).Groups)
                {
                    if (!group.Enemy.IsBoss && (air ? group.Enemy.Flies : group.Enemy.Armor > 0f))
                    {
                        first = number;
                        break;
                    }
                }
            }

            script.FirstTraitWaves[key] = first;
            return first;
        }

        private static WaveSpec Compose(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, float health, int secondRoad, BalanceRules rules, TraitGrowth growth)
        {
            var random = new Random(Seed(script.Key, difficulty, number - 1));
            float budget = script.BudgetOf(number, difficulty);
            var wave = new WaveSpec { HealthMultiplier = health, Number = number };
            List<GroupSpec> result = wave.Groups;
            BossSpec boss = BossOn(script, difficulty, number);
            if (boss != null)
            {
                budget *= rules.BossWaveShare;
            }

            List<TroopSpec> open = Unlocked(script, enemies, number, difficulty, false);
            EnemyStats flyer = Get(enemies, script.Flyer);
            WaveGrammarRules grammar = rules.Grammar;
            WavePattern pattern = WaveGrammar.PatternOf(script, difficulty, number, grammar);
            SurpriseKind surprise = WaveGrammar.SurpriseOn(script, enemies, difficulty, number, secondRoad, rules);
            // The main roads this wave's front comes down (round 82): the grammar's choice per wave and difficulty.
            MainRoads roads = WaveGrammar.RoadsOn(script, enemies, difficulty, number, secondRoad, rules);
            wave.Roads = roads;
            int[] lanes = LanesOf(roads, secondRoad, script.ExtraRoads);
            // Round 88m: a wave of a split map may lean on one front (WaveGrammar.LeanOn): the same bodies, dealt unevenly.
            // Round 88n: a raid that leans on a flight route rides a ground wave that leans on the front under it.
            // S5: only a wave that walks every road of the map leans (both of two, all three of three): a lean names a
            // front by its place among the level's roads, and a wave the level wrote onto fewer roads is its own plan.
            bool everyRoad = lanes.Length >= 2 && lanes.Length == WaveGrammar.RoadCount(script, secondRoad);
            WaveLean raidLean = pattern == WavePattern.AirRaid && everyRoad ? WaveGrammar.RaidLeanOn(script, difficulty, number, grammar) : WaveLean.None;
            WaveLean lean = !everyRoad ? WaveLean.None
                : raidLean.Leans ? WaveGrammar.RaidGroundLean(script, difficulty, number, secondRoad, rules)
                : WaveGrammar.LeanOn(script, difficulty, number, secondRoad, rules);
            if (lean.Leans)
            {
                wave.LeanPath = lanes[lean.Lane];
                wave.LeanShare = lean.Share;
            }

            var fill = new FillContext(script, enemies, rules, difficulty, number, secondRoad, random, growth, lanes, lean);
            // An authored surprise is what the level writes; the front gives up what it costs, so the wave is no bigger for it.
            var authored = new List<GroupSpec>();
            float hiddenBudget = surprise == SurpriseKind.Authored ? Math.Min(budget * script.AuthoredShare, FillAuthored(authored, script.SurpriseFor(number, difficulty), fill))
                : surprise != SurpriseKind.None ? budget * grammar.SurpriseShareFor(difficulty) : 0f;
            float frontBudget = budget - hiddenBudget;
            // The creatures at the gate, on a clock of their own until the grammar has cut them into clusters.
            var front = new List<GroupSpec>();
            // A troop capped at the largest group size cannot take its whole share; what it could not buy makes every
            // creature of the wave tougher instead of the crowd larger.
            float shortfall;
            switch (pattern)
            {
                case WavePattern.Swarm:
                    shortfall = Fill(front, frontBudget * RushBudget, Cheapest(open, 2, enemies, rules), RushTempo, fill);
                    break;
                case WavePattern.TankEscort:
                    shortfall = FillTankEscort(front, frontBudget, open, fill);
                    break;
                case WavePattern.AirRaid:
                    AddFlyers(result, flyer, budget * AirShare * script.AirRaidScaleFor(difficulty) * growth.Air, 0f, script.FlyerInterval, rules, raidLean);
                    shortfall = Fill(front, frontBudget * RaidGroundShare(raidLean, difficulty, rules), open, 1f, fill);
                    break;
                case WavePattern.ComboSwarm:
                    shortfall = Fill(front, frontBudget, open, grammar.ComboTempo, fill, 0f, 0f);
                    break;
                default:
                    shortfall = Fill(front, frontBudget, open, 1f, fill);
                    break;
            }

            // Clusters and breathers. A boss wave's thin crowd comes in a fixed number of clusters with long breathers, and the
            // boss walks in with the last: a defence that bends on the first cluster gets its hero and its gates back before the
            // boss, instead of losing the base to one block (the finale rule, Docs/WAVE_GRAMMAR.md).
            float span = WaveTimeline.Span(front);
            int beats = boss != null ? BossBeats(script, number, span, grammar) : WaveTimeline.Beats(span, grammar.BeatSecondsFor(pattern), grammar.MinBeatShare, grammar.MaxBeats);
            float[] starts = WaveTimeline.Spread(front, beats, boss != null ? grammar.BossBreatherFor(difficulty) : grammar.BreatherFor(difficulty));
            // The boss closes its wave: out behind the last creature of the last cluster (WaveGrammarRules.BossEntranceGap).
            float bossEntrance = Math.Max(BossDelaySeconds, grammar.BossEntrance(beats > 1 ? starts[beats - 1] : 0f, WaveTimeline.Span(front)));
            result.AddRange(front);
            wave.Pattern = pattern == WavePattern.SpreadClusters && beats == 1 ? WavePattern.Stream : pattern;
            wave.Beats = beats;
            wave.AirRaid = pattern == WavePattern.AirRaid;

            if (surprise != SurpriseKind.None)
            {
                // Out of the rifts, or down the second road alone, once the front is well under way: the player is committed there.
                // The grammar's plan gave the wave a surprise only where its share fills a real group (WaveGrammar.SurpriseOn).
                List<GroupSpec> hidden = authored;
                if (surprise != SurpriseKind.Authored)
                {
                    shortfall += FillSurprise(hidden, surprise, hiddenBudget, fill);
                }

                // A surprise that is the whole wave (the level wrote away the front) has nothing to wait for.
                WaveTimeline.Shift(hidden, front.Count == 0 ? 0f : Math.Max(grammar.SurpriseMinDelay, WaveTimeline.Span(front) * grammar.SurpriseAt));
                result.AddRange(hidden);
                wave.Surprise = hidden.Count > 0 ? surprise : SurpriseKind.None;
            }

            if (shortfall > 0f && budget > shortfall)
            {
                wave.HealthMultiplier *= budget / (budget - shortfall);
            }

            // On the harder difficulties the sky stays contested between the air raids.
            if (HasSprinkle(script, difficulty, number))
            {
                AddFlyers(result, flyer, budget * SprinkleShare * growth.Air, TroopStagger * 2f, FlyerInterval, rules);
            }

            if (boss != null)
            {
                AddBoss(result, script, boss, Get(enemies, boss.Enemy), flyer, difficulty, secondRoad, bossEntrance);
            }

            AddTeasers(result, script, number, enemies);
            wave.CounterCheck = growth.Armour > 1f && HasPlatedTroops(result);
            return wave;
        }

        /// <summary>Whether plated troops (bosses apart) come in these groups.</summary>
        public static bool HasPlatedTroops(List<GroupSpec> groups)
        {
            foreach (GroupSpec group in groups)
            {
                if (!group.Enemy.IsBoss && group.Enemy.Armor > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        // A teaser walks in a little after the wave opens, through the main gate or along the north flight route.
        private static void AddTeasers(List<GroupSpec> result, WaveScriptSpec script, int number, IReadOnlyDictionary<string, EnemyStats> enemies)
        {
            foreach (TeaserSpec teaser in script.Teasers)
            {
                EnemyStats enemy = Get(enemies, teaser.Enemy);
                if (teaser.Wave != number || enemy == null || teaser.Count <= 0)
                {
                    continue;
                }

                result.Add(new GroupSpec
                {
                    Enemy = enemy,
                    Count = teaser.Count,
                    Interval = TeaserInterval,
                    Delay = TeaserDelaySeconds,
                    Path = enemy.Flies ? NorthAirRoute : Road,
                    Source = teaser.Nest > 0 ? NestSource : 0,
                    Nest = teaser.Nest,
                });
            }
        }

        private static void AddBoss(List<GroupSpec> result, WaveScriptSpec script, BossSpec boss, EnemyStats enemy, EnemyStats flyer, int difficulty, int secondRoad, float delay)
        {
            if (enemy == null)
            {
                return;
            }

            BossRoute route = boss.RouteFor(difficulty);
            result.Add(new GroupSpec
            {
                Enemy = enemy,
                Count = 1,
                Interval = 1f,
                Delay = delay,
                Path = route == BossRoute.SecondRoad && secondRoad >= 0 ? secondRoad
                    : route == BossRoute.ThirdRoad && secondRoad >= 0 && script.ExtraRoads != null && script.ExtraRoads.Length > 0 ? script.ExtraRoads[0]
                    : Road,
                Source = route == BossRoute.Entrance ? WaveLoad.EntranceSource : 0,
            });

            bool last = boss.Wave == script.Waves;
            int escorts = BossEscortFlyers[Math.Min(difficulty, BossEscortFlyers.Length - 1)];
            if (last && escorts > 0 && flyer != null)
            {
                result.Add(new GroupSpec { Enemy = flyer, Count = escorts, Interval = 1.5f, Delay = delay + EscortDelaySeconds, Path = NorthAirRoute });
            }
        }

        private static EnemyStats Get(IReadOnlyDictionary<string, EnemyStats> enemies, string id) =>
            !string.IsNullOrEmpty(id) && enemies.TryGetValue(id, out EnemyStats enemy) ? enemy : null;

        /// <summary>True when a plain wave also carries a few flyers on this difficulty.</summary>
        public static bool HasSprinkle(WaveScriptSpec script, int difficulty, int number) =>
            KindOf(script, difficulty, number) == Kind.Plain && difficulty >= script.AirSprinkleFrom && number > FirstAirWave(script, difficulty);

        private static bool IsAirWave(WaveScriptSpec script, int difficulty, int number)
        {
            int allowed = AllowedAirWaves(script, difficulty);
            int shift = AirShift(script, difficulty);
            for (int i = 0; i < allowed; i++)
            {
                if (script.AirWaves[i] + shift == number)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The wave of the difficulty's first air raid (int.MaxValue when it has none), the script's floor applied.</summary>
        public static int FirstAirWave(WaveScriptSpec script, int difficulty)
        {
            int first = FirstWrittenAirWave(script, difficulty);
            return first == int.MaxValue ? first : first + AirShift(script, difficulty);
        }

        private static int AllowedAirWaves(WaveScriptSpec script, int difficulty) =>
            Math.Min(script.AirWavesPerDifficulty[Math.Min(difficulty, script.AirWavesPerDifficulty.Length - 1)], script.AirWaves.Length);

        // The earliest raid wave the script writes for the difficulty, before any floor.
        private static int FirstWrittenAirWave(WaveScriptSpec script, int difficulty)
        {
            int first = int.MaxValue;
            int allowed = AllowedAirWaves(script, difficulty);
            for (int i = 0; i < allowed; i++)
            {
                first = Math.Min(first, script.AirWaves[i]);
            }

            return first;
        }

        // The raids of a difficulty move together so the first comes no earlier than the script's floor (WaveScriptSpec.FirstAirWaveFloor);
        // a raid pushed past the last wave is simply gone.
        private static int AirShift(WaveScriptSpec script, int difficulty)
        {
            int floor = script.FirstAirWaveFloorFor(difficulty);
            int first = FirstWrittenAirWave(script, difficulty);
            return floor > 0 && first != int.MaxValue ? Math.Max(0, floor - first) : 0;
        }

        // The troops a wave may draw from. A flying troop, at the gate or out of a rift, also waits for the difficulty's floor of
        // its own (WaveScriptSpec.FlyingTroopFloor: the first-flyer rule of Easy and Medium). Nothing else holds a rift's flyers
        // back (Remco, round 80): they may come before the first air raid, being caught out is part of the game.
        internal static List<TroopSpec> Unlocked(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int number, int difficulty, bool pools)
        {
            var list = new List<TroopSpec>();
            int floor = script.FlyingTroopFloorFor(difficulty);
            foreach (TroopSpec troop in script.Troops)
            {
                if (troop.FirstWave <= number && (troop.LastWave <= 0 || number <= troop.LastWave) && troop.MinDifficulty <= difficulty && difficulty <= troop.MaxDifficulty && (troop.Source != 0) == pools
                    && (number >= floor || !(Get(enemies, troop.Enemy)?.Flies ?? false)))
                {
                    list.Add(troop);
                }
            }

            return list;
        }

        private static float ThreatOf(TroopSpec troop, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules)
        {
            EnemyStats enemy = Get(enemies, troop.Enemy);
            return enemy == null ? float.MaxValue : Threat.Of(enemy, rules);
        }

        private static List<TroopSpec> Cheapest(List<TroopSpec> troops, int count, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules)
        {
            var sorted = new List<TroopSpec>(troops);
            sorted.Sort((a, b) => ThreatOf(a, enemies, rules).CompareTo(ThreatOf(b, enemies, rules)));
            return sorted.GetRange(0, Math.Min(count, sorted.Count));
        }

        private static TroopSpec Toughest(List<TroopSpec> troops, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules)
        {
            TroopSpec best = troops.Count > 0 ? troops[0] : null;
            foreach (TroopSpec troop in troops)
            {
                if (ThreatOf(troop, enemies, rules) > ThreatOf(best, enemies, rules))
                {
                    best = troop;
                }
            }

            return best;
        }

        private static List<TroopSpec> Without(List<TroopSpec> troops, TroopSpec excluded)
        {
            var list = new List<TroopSpec>(troops);
            list.Remove(excluded);
            return list.Count > 0 ? list : troops;
        }

        // What every fill of one wave shares: the script and its difficulty, the wave, the roads and the wave's own dice.
        private readonly struct FillContext
        {
            public FillContext(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules, int difficulty, int number, int secondRoad, Random random, TraitGrowth growth, int[] lanes, WaveLean lean)
            {
                Lanes = lanes;
                Dealt = script.SplitFronts ? new LaneDeal(lanes, lean, rules) : null;
                Script = script;
                Enemies = enemies;
                Rules = rules;
                Difficulty = difficulty;
                Number = number;
                SecondRoad = secondRoad;
                Random = random;
                Growth = growth;
            }

            public WaveScriptSpec Script { get; }
            public IReadOnlyDictionary<string, EnemyStats> Enemies { get; }
            public BalanceRules Rules { get; }
            public int Difficulty { get; }
            public int Number { get; }
            public int SecondRoad { get; }
            public Random Random { get; }
            public TraitGrowth Growth { get; }

            /// <summary>The ground lanes the wave's front walks in on.</summary>
            public int[] Lanes { get; }

            /// <summary>
            /// Round 88k, a map of fronts (<see cref="WaveScriptSpec.SplitFronts"/>): the creatures of each kind already
            /// dealt to each lane by this fill and the ones before it, so every front gets its share of every kind. Null on
            /// every other map, where the clusters take turns on the lanes as they always did.
            /// </summary>
            public LaneDeal Dealt { get; }
        }

        // What a map of fronts has dealt to each lane so far, and the share of every kind each lane is owed: equal
        // shares (round 88k), or the heavy front's share and the rest on a wave that leans (round 88m). Any number
        // of lanes (S5: three on a map of three fronts).
        private sealed class LaneDeal
        {
            private readonly int[] _lanes;
            private readonly float[] _shares;
            private readonly float[] _threat;
            private readonly BalanceRules _rules;

            public LaneDeal(int[] lanes, WaveLean lean, BalanceRules rules)
            {
                _lanes = lanes;
                _rules = rules;
                _threat = new float[lanes.Length];
                if (lean.Leans && lanes.Length >= 2 && lean.Lane < lanes.Length)
                {
                    // The heavy front its share, the others the rest alike (the one other front of a map of two).
                    _shares = new float[lanes.Length];
                    for (int i = 0; i < _shares.Length; i++)
                    {
                        _shares[i] = i == lean.Lane ? lean.Share : (1f - lean.Share) / (lanes.Length - 1);
                    }
                }
            }

            public Dictionary<(EnemyStats Enemy, int Lane), int> Had { get; } = new Dictionary<(EnemyStats Enemy, int Lane), int>();

            /// <summary>The threat of so many of a kind: what a leaning wave deals by (round 88n).</summary>
            public float ThreatOf(EnemyStats enemy, int count) => count * Threat.Of(enemy, _rules);

            /// <summary>The threat dealt to a lane so far, all kinds together.</summary>
            public float ThreatOn(int lane) => _threat[Array.IndexOf(_lanes, lane)];

            public void AddThreat(int lane, float threat) => _threat[Array.IndexOf(_lanes, lane)] += threat;

            /// <summary>True on a wave that leans on one front.</summary>
            public bool Leans => _shares != null;

            /// <summary>The share of every kind this lane is owed.</summary>
            public float ShareOf(int lane)
            {
                int index = Array.IndexOf(_lanes, lane);
                return _shares != null && index >= 0 ? _shares[index] : 1f / Math.Max(1, _lanes.Length);
            }
        }

        private static readonly int[] FirstRoadOnly = { Road };

        // The ground lanes of a choice of main roads: path indices, the first road before the second, the script's
        // extra roads after them (S5). A road the level does not have is not a lane; a choice that names none of the
        // level's roads walks the first.
        private static int[] LanesOf(MainRoads roads, int secondRoad, int[] extraRoads)
        {
            bool second = secondRoad >= 0 && (roads & MainRoads.Second) != 0;
            int extras = 0;
            for (int i = 0; secondRoad >= 0 && extraRoads != null && i < extraRoads.Length; i++)
            {
                extras += (roads & WaveGrammar.RoadAt(2 + i)) != 0 ? 1 : 0;
            }

            if (extras == 0)
            {
                bool first = !second || (roads & MainRoads.First) != 0;
                return first && second ? new[] { Road, secondRoad } : second ? new[] { secondRoad } : FirstRoadOnly;
            }

            var lanes = new List<int>(2 + extras);
            if ((roads & MainRoads.First) != 0)
            {
                lanes.Add(Road);
            }

            if (second)
            {
                lanes.Add(secondRoad);
            }

            for (int i = 0; i < extraRoads.Length; i++)
            {
                if ((roads & WaveGrammar.RoadAt(2 + i)) != 0)
                {
                    lanes.Add(extraRoads[i]);
                }
            }

            return lanes.ToArray();
        }

        // The groups of a surprise: the rift's troops out of their nests (one troop, one nest; several troops may open several
        // nests at once), or the wave's own troops down the second road alone. Sized by its share alone: the growth past a
        // grace window is the front's (seven Cragbacks behind the gate of Glass Meadows on Psycho, where the share asked for
        // two, ended every run of the first measurement).
        private static float FillSurprise(List<GroupSpec> hidden, SurpriseKind surprise, float budget, FillContext fill)
        {
            bool rift = surprise == SurpriseKind.Rift;
            List<TroopSpec> troops = Unlocked(fill.Script, fill.Enemies, fill.Number, fill.Difficulty, rift);
            var plain = new FillContext(fill.Script, fill.Enemies, fill.Rules, fill.Difficulty, fill.Number, fill.SecondRoad, fill.Random, TraitGrowth.None, fill.Lanes, WaveLean.None);
            float shortfall = Fill(hidden, budget, troops, 1f, plain, 0f, TroopStagger, rift ? null : new[] { fill.SecondRoad });
            return shortfall + DropLoneWalkers(hidden, fill.Rules);
        }

        // No walker leaves a spawn point alone (round 83; Remco saw one Cragback walk the road behind a gate): where the
        // default plan's share buys a single walker for a rift or a road, it stays home, and what it would have cost makes
        // the wave's other creatures a little tougher, like any budget a wave could not spend. Two is the least, so the
        // rule holds as played on every difficulty (the count multiplier never takes two under two). A level that wants
        // one big creature out of a rift writes it (WaveScriptSpec.Surprises).
        private static float DropLoneWalkers(List<GroupSpec> hidden, BalanceRules rules)
        {
            var walkers = new Dictionary<(int Source, int Nest, int Path), int>();
            foreach (GroupSpec group in hidden)
            {
                if (group.Enemy != null && !group.Enemy.Flies)
                {
                    (int, int, int) point = (group.Source, group.Nest, group.Path);
                    walkers[point] = (walkers.TryGetValue(point, out int count) ? count : 0) + group.Count;
                }
            }

            float dropped = 0f;
            for (int i = hidden.Count - 1; i >= 0; i--)
            {
                GroupSpec group = hidden[i];
                if (group.Enemy != null && !group.Enemy.Flies && walkers[(group.Source, group.Nest, group.Path)] == 1)
                {
                    dropped += group.Count * Threat.Of(group.Enemy, rules);
                    hidden.RemoveAt(i);
                }
            }

            return dropped;
        }

        /// <summary>Spawn source of the element nests, as the game stores it (Game.Levels.SpawnSource.Nest).</summary>
        public const int NestSource = 4;

        // Seconds between two creatures of an authored surprise whose creature has no troop in the roster.
        private const float AuthoredInterval = 1f;

        // The groups of the level's own surprise, each out of the point it names and in its pattern; returns their threat,
        // which the wave's front gives up.
        private static float FillAuthored(List<GroupSpec> hidden, SurpriseSpec surprise, FillContext fill)
        {
            float cost = 0f;
            WaveGrammarRules grammar = fill.Rules.Grammar;
            foreach (SurpriseEntrySpec entry in surprise.Entries)
            {
                EnemyStats enemy = Get(fill.Enemies, entry.Enemy);
                if (enemy == null || entry.Count <= 0)
                {
                    continue;
                }

                float interval = (entry.Interval > 0f ? entry.Interval : RosterInterval(fill.Script, entry.Enemy))
                    * (entry.Pattern == WavePattern.Swarm ? RushTempo : 1f);
                bool nest = entry.Kind == SpawnPointKind.Nest;
                var groups = new List<GroupSpec>
                {
                    new GroupSpec { Enemy = enemy, Count = entry.Count, Interval = interval, Source = nest ? NestSource : 0, Path = nest ? Road : entry.Point, Nest = nest ? entry.Point : 0 },
                };
                if (entry.Pattern == WavePattern.SpreadClusters)
                {
                    WaveTimeline.Spread(groups, WaveTimeline.Beats(WaveTimeline.Span(groups), grammar.BeatSeconds, grammar.MinBeatShare, grammar.MaxBeats), grammar.BreatherFor(fill.Difficulty));
                }

                WaveTimeline.Shift(groups, entry.Delay);
                hidden.AddRange(groups);
                cost += entry.Count * Threat.Of(enemy, fill.Rules);
            }

            return cost;
        }

        private static float RosterInterval(WaveScriptSpec script, string enemy)
        {
            foreach (TroopSpec troop in script.Troops)
            {
                if (troop.Enemy == enemy)
                {
                    return troop.Interval;
                }
            }

            return AuthoredInterval;
        }

        /// <summary>
        /// How many creatures the surprise of this wave would be, all its groups together, if the wave carried one of this
        /// kind: what its share of the wave's budget buys. The grammar gives a wave a surprise only when this is a real group
        /// (<see cref="WaveGrammarRules.MinSurpriseGroup"/>): one stray creature behind the gate is no surprise (Remco, round 81).
        /// </summary>
        public static int SurpriseHeads(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, int secondRoad, BalanceRules rules, SurpriseKind surprise)
        {
            if (surprise == SurpriseKind.None)
            {
                return 0;
            }

            if (surprise == SurpriseKind.Authored)
            {
                int written = 0;
                foreach (SurpriseEntrySpec entry in script.SurpriseFor(number, difficulty)?.Entries ?? new SurpriseEntrySpec[0])
                {
                    written += Math.Max(0, entry.Count);
                }

                return written;
            }

            // The dice only pick lanes and cluster patterns, never a number of creatures.
            // The roads only place the creatures, so any lane will do for a head count (and the road choice asks for the
            // surprise plan, which is being made here).
            var fill = new FillContext(script, enemies, rules, difficulty, number, secondRoad, new Random(0), TraitGrowth.None, FirstRoadOnly, WaveLean.None);
            var hidden = new List<GroupSpec>();
            FillSurprise(hidden, surprise, script.BudgetOf(number) * rules.Grammar.SurpriseShareFor(difficulty), fill);
            int heads = 0;
            foreach (GroupSpec group in hidden)
            {
                heads += group.Count;
            }

            return heads;
        }

        // The clusters of a boss wave's crowd: the grammar's number (more for the last wave of the level), fewer for a crowd too thin to cut.
        private static int BossBeats(WaveScriptSpec script, int number, float span, WaveGrammarRules grammar)
        {
            int beats = Math.Max(1, number == script.Waves ? grammar.FinaleBeats : grammar.BossBeats);
            while (beats > 1 && span / beats < grammar.MinBossBeatSeconds)
            {
                beats--;
            }

            return beats;
        }

        // Tank escort: the toughest troop takes the heavy share and walks in first; the others come close together and start as
        // much later as it takes them to run into the tanks' back at the first guns. With front-first targeting the guns are
        // still busy on the tanks when the small ones arrive; nothing in the game forces that (no taunt).
        private static float FillTankEscort(List<GroupSpec> front, float budget, List<TroopSpec> open, FillContext fill)
        {
            TroopSpec heavy = Toughest(open, fill.Enemies, fill.Rules);
            if (heavy == null)
            {
                return 0f;
            }

            List<TroopSpec> others = Without(open, heavy);
            var escort = new List<GroupSpec>();
            float shortfall = 0f;
            // A map of fronts (round 88k) deals the escort first: a pack of the tanks' own kind walks in it, whole, and the
            // tanks then go to the front the pack did not take. Every other map fills the tanks first, as it always did,
            // and so does a wave that leans (round 88n): it deals by threat, the heaviest first, so the tanks go to the
            // heavy front and the escort's bodies make up the other front's share after them.
            bool escortFirst = fill.Dealt != null && !fill.Dealt.Leans;
            if (escortFirst)
            {
                shortfall += Fill(escort, budget * (1f - HeavyShare), others, fill.Rules.Grammar.EscortTempo, fill);
            }

            shortfall += Fill(front, budget * HeavyShare, new List<TroopSpec> { heavy }, 1f, fill);
            if (!escortFirst)
            {
                shortfall += Fill(escort, budget * (1f - HeavyShare), others, fill.Rules.Grammar.EscortTempo, fill);
            }

            WaveTimeline.Shift(escort, EscortLag(heavy, others, fill));
            front.AddRange(escort);
            return shortfall;
        }

        // Seconds the fastest escort starts behind the first tank so that it catches it after the grammar's cells of road.
        private static float EscortLag(TroopSpec heavy, List<TroopSpec> others, FillContext fill)
        {
            EnemyStats tank = Get(fill.Enemies, heavy.Enemy);
            float fastest = 0f;
            foreach (TroopSpec troop in others)
            {
                EnemyStats enemy = Get(fill.Enemies, troop.Enemy);
                fastest = enemy != null ? Math.Max(fastest, enemy.Speed) : fastest;
            }

            if (tank == null || tank.Speed <= 0f || fastest <= tank.Speed)
            {
                return 0f;
            }

            WaveGrammarRules grammar = fill.Rules.Grammar;
            return Math.Min(grammar.MaxEscortLag, grammar.EscortCatchCells * (1f / tank.Speed - 1f / fastest));
        }

        // Spends a budget over troops by weight, leaning towards tougher creatures as the level goes on; gate troops are
        // cut into clusters over the lanes (or the given lanes only), pool and nest troops surface as one group.
        private static float Fill(List<GroupSpec> output, float budget, List<TroopSpec> troops, float tempo, FillContext fill, float extraDelay = 0f, float troopStagger = TroopStagger, int[] lanes = null)
        {
            WaveScriptSpec script = fill.Script;
            IReadOnlyDictionary<string, EnemyStats> enemies = fill.Enemies;
            BalanceRules rules = fill.Rules;
            int difficulty = fill.Difficulty;
            int number = fill.Number;
            TraitGrowth growth = fill.Growth;
            if (troops.Count == 0 || budget <= 0f)
            {
                return 0f;
            }

            float shortfall = 0f;
            float bias = HeavyBias * (number - 1) / Math.Max(1, script.Waves - 1);
            float totalWeight = 0f;
            foreach (TroopSpec troop in troops)
            {
                totalWeight += Weight(troop, bias, enemies, rules) * PlatedLever(troop, difficulty, enemies, rules) * SwarmLever(troop, troops, difficulty, enemies, rules);
            }

            int order = 0;
            // Each troop's groups in a list of its own, added in the roster's order; the gate troops are cut into clusters
            // after the loop, so that a map of fronts can deal its packs before its loose bodies (ScatterAll).
            var parts = new List<List<GroupSpec>>();
            var streams = new List<Stream>();
            foreach (TroopSpec troop in troops)
            {
                EnemyStats enemy = Get(enemies, troop.Enemy);
                if (enemy == null)
                {
                    continue;
                }

                float threat = Threat.Of(enemy, rules);
                float share = budget * Weight(troop, bias, enemies, rules) * PlatedLever(troop, difficulty, enemies, rules) * SwarmLever(troop, troops, difficulty, enemies, rules) / totalWeight;
                // Growth past a grace window adds bodies on top of the troop's share: the other troops of the wave keep theirs.
                int wanted = (int)Math.Round(share * Grown(troop, growth, enemies) / threat);
                int count = Math.Min(MaxGroupCount, Math.Max(share >= threat * MinShare ? 1 : 0, wanted));
                if (wanted > MaxGroupCount)
                {
                    shortfall += (wanted - MaxGroupCount) * threat;
                }

                // A pack species waits until the budget buys at least half a pack, then always sends a whole one.
                if (count > 0 && troop.Pack > 0 && count < troop.Pack)
                {
                    count = count * 2 >= troop.Pack ? troop.Pack : 0;
                }

                if (count <= 0)
                {
                    continue;
                }

                var group = new GroupSpec
                {
                    Enemy = enemy,
                    Count = count,
                    Interval = troop.Interval * tempo,
                    Delay = troop.Delay + extraDelay + order * troopStagger,
                    Source = troop.Source,
                    Path = Road,
                    Nest = troop.Source != 0 ? troop.Nest : 0,
                };
                // Round 68: plated troops that have grown past their grace window close ranks (packs at the gate, a tight file from
                // a nest), so a blast catches several and light fire, one target at a time, falls behind.
                bool ranks = enemy.Armor > 0f && growth.Armour > 1f;
                var part = new List<GroupSpec>();
                parts.Add(part);
                if (troop.Source == 0)
                {
                    streams.Add(new Stream(group, fill.Random.Next(0, 1000), lanes != null && !enemy.Flies ? lanes : LanesFor(enemy, fill.Lanes), part, ranks ? Math.Max(troop.Pack, GrownPack) : troop.Pack, troop.Loose && !ranks));
                }
                else
                {
                    group.Interval *= ranks ? PackInnerIntervalShare : 1f;
                    part.Add(group);
                }

                order++;
            }

            ScatterAll(streams, fill.Dealt);
            foreach (List<GroupSpec> part in parts)
            {
                output.AddRange(part);
            }

            return shortfall;
        }

        // One gate troop of a fill, waiting to be cut into clusters over its lanes.
        private readonly struct Stream
        {
            public Stream(GroupSpec group, int seed, int[] lanes, List<GroupSpec> output, int pack, bool loose)
            {
                Group = group;
                Seed = seed;
                Lanes = lanes;
                Output = output;
                Pack = pack;
                Loose = loose;
            }

            public GroupSpec Group { get; }
            public int Seed { get; }
            public int[] Lanes { get; }
            public List<GroupSpec> Output { get; }
            public int Pack { get; }
            public bool Loose { get; }
        }

        // Cuts the gate troops of a fill into clusters. On a map of fronts (round 88k) the packs are dealt first, whole,
        // and the troops that walk loose after them, body by body: so what a pack puts on one front the loose bodies of
        // the same kind make up on the other.
        private static void ScatterAll(List<Stream> streams, LaneDeal dealt)
        {
            if (dealt != null && dealt.Leans)
            {
                ScatterHeaviestFirst(streams, dealt);
                return;
            }

            for (int pass = 0; pass < 2; pass++)
            {
                foreach (Stream stream in streams)
                {
                    bool packsFirst = dealt != null && stream.Pack > 0;
                    if (packsFirst == (pass == 0))
                    {
                        Scatter(stream.Group, stream.Seed, stream.Lanes, stream.Output, stream.Pack, stream.Loose, dealt);
                    }
                }
            }
        }

        // A wave that leans deals by threat (round 88n, DealLeaning), so the troops go in the order of what one of their
        // clusters weighs, the heaviest first: one plated walker can be half a wave, and dealt last it rides on top of a
        // front that already has its share (Shard Ridge Hard wave 7: 87 % on a front that is owed 70 %). The lighter
        // bodies after it make up the other front's share. The roster's order breaks a tie; the dice were cast before.
        private static void ScatterHeaviestFirst(List<Stream> streams, LaneDeal dealt)
        {
            var order = new List<int>();
            for (int i = 0; i < streams.Count; i++)
            {
                order.Add(i);
            }

            float Lump(int i) => dealt.ThreatOf(streams[i].Group.Enemy, Math.Max(1, streams[i].Pack));
            order.Sort((a, b) => Lump(a) != Lump(b) ? Lump(b).CompareTo(Lump(a)) : a.CompareTo(b));
            foreach (int i in order)
            {
                Stream stream = streams[i];
                Scatter(stream.Group, stream.Seed, stream.Lanes, stream.Output, stream.Pack, stream.Loose, dealt);
            }
        }

        private static float Weight(TroopSpec troop, float bias, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules) =>
            troop.Weight * (float)Math.Pow(ThreatOf(troop, enemies, rules), bias);

        // The plated weight of the difficulty (BalanceRules.PlatedBias): armoured troops weigh more in every fill, soft ones as written.
        private static float PlatedLever(TroopSpec troop, int difficulty, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules)
        {
            EnemyStats enemy = Get(enemies, troop.Enemy);
            return enemy != null && enemy.Armor > 0f ? rules.PlatedBiasFor(difficulty) : 1f;
        }

        // Round 68, growth: a plated troop and a flying troop come in greater numbers with every wave past their trait's grace window.
        private static float Grown(TroopSpec troop, TraitGrowth growth, IReadOnlyDictionary<string, EnemyStats> enemies)
        {
            EnemyStats enemy = Get(enemies, troop.Enemy);
            return enemy == null ? 1f : (enemy.Armor > 0f ? growth.Armour : 1f) * (enemy.Flies ? growth.Air : 1f);
        }

        // The swarm weight of the difficulty (BalanceRules.SwarmBias; round 27): troops without armour and no heavier than twice the
        // lightest troop of the fill weigh more (more small bodies than a blast can catch), the rest as written.
        private const float SwarmHealthShare = 2f;

        private static float SwarmLever(TroopSpec troop, List<TroopSpec> troops, int difficulty, IReadOnlyDictionary<string, EnemyStats> enemies, BalanceRules rules)
        {
            float bias = rules.SwarmBiasFor(difficulty);
            EnemyStats enemy = Get(enemies, troop.Enemy);
            if (bias == 1f || enemy == null || enemy.Armor > 0f)
            {
                return 1f;
            }

            float lightest = float.MaxValue;
            foreach (TroopSpec other in troops)
            {
                EnemyStats candidate = Get(enemies, other.Enemy);
                lightest = candidate != null ? Math.Min(lightest, candidate.EffectiveHealth) : lightest;
            }

            return enemy.EffectiveHealth <= lightest * SwarmHealthShare ? bias : 1f;
        }

        // The share of the front's budget a raid's ground stream takes. A raid's walkers are a thin stream under the
        // flyers; a raid that leans on a route (round 88n) rides a normal ground wave instead. Its creatures walk in with
        // the raid's multiplier, which has the raid's factor and not the split map's (WaveSolver), so the stream is cut by
        // the ratio of the two: the same health on the ground as a plain wave of its place would bring, times the share
        // of that wave the difficulty lets a raid ride (round 88o, WaveGrammarRules.RaidGround).
        public static float RaidGroundShare(WaveLean raidLean, int difficulty, BalanceRules rules) =>
            !raidLean.Leans ? AirGroundShare : Math.Max(AirGroundShare, Math.Min(1f, rules.SplitFrontWalkersFor(difficulty) / Math.Max(MinAirFactor, rules.AirFactor)) * rules.Grammar.RaidGroundFor(difficulty));

        // Guards the ratio against a raid factor of nothing.
        private const float MinAirFactor = 0.01f;

        // Flyers split over both flight routes, the second route a little behind the first; a raid that leans on a
        // route (round 88n) sends its larger share down that one, first.
        private static void AddFlyers(List<GroupSpec> output, EnemyStats flyer, float budget, float delay, float interval, BalanceRules rules) =>
            AddFlyers(output, flyer, budget, delay, interval, rules, WaveLean.None);

        private static void AddFlyers(List<GroupSpec> output, EnemyStats flyer, float budget, float delay, float interval, BalanceRules rules, WaveLean lean)
        {
            if (flyer == null)
            {
                return;
            }

            int count = Math.Max(1, (int)Math.Round(budget / Threat.Of(flyer, rules)));
            int first = lean.Leans ? Math.Min(count, Math.Max((count + 1) / 2, (int)Math.Round(count * lean.Share))) : (count + 1) / 2;
            int firstRoute = lean.Leans && lean.Lane == 1 ? SouthAirRoute : NorthAirRoute;
            output.Add(new GroupSpec { Enemy = flyer, Count = first, Interval = interval, Delay = delay, Path = firstRoute });
            if (count - first > 0)
            {
                output.Add(new GroupSpec { Enemy = flyer, Count = count - first, Interval = interval, Delay = delay + TroopStagger, Path = firstRoute == NorthAirRoute ? SouthAirRoute : NorthAirRoute });
            }
        }

        private static int[] LanesFor(EnemyStats enemy, int[] lanes) => enemy.Flies ? FirstRoadOnly : lanes;

        // Cuts one stream into clusters that take turns on the lanes; a cluster of n claims n stream intervals.
        private static void Scatter(GroupSpec group, int seed, int[] lanes, List<GroupSpec> output, int pack, bool loose = false, LaneDeal dealt = null)
        {
            if (loose && pack <= 0)
            {
                Single(group, seed, lanes, output, dealt);
                return;
            }

            int[] pattern = pack > 0 ? new[] { pack, pack + 1, pack, pack + 2 } : ClusterPatterns[seed % ClusterPatterns.Length];
            float inner = Math.Max(ClusterMinInterval, group.Interval * (pack > 0 ? PackInnerIntervalShare : ClusterInnerIntervalShare));
            if (dealt != null && lanes.Length > 1 && pack <= 0)
            {
                // A map of fronts: every front its share of the troop, cut into clusters on its own lane at the lane's
                // share of the rate (as a loose troop takes turns, Single), so the troop takes as long as it did.
                int[] shares = Shares(lanes, seed, group.Enemy, group.Count, dealt);
                for (int l = 0; l < lanes.Length; l++)
                {
                    Clusters(group, shares[l], pattern, inner, LaneInterval(group.Interval, lanes, l, dealt), l * group.Interval, seed, new[] { lanes[l] }, output, null);
                }

                return;
            }

            Clusters(group, group.Count, pattern, inner, group.Interval, 0f, seed, lanes, output, dealt);
        }

        // The spacing of a troop on one of its lanes: the lanes' share of the rate, so the troop takes as long as it would
        // on one road; on a wave that leans (round 88m) the heavy lane's stream is as much denser as its share is larger.
        private static float LaneInterval(float interval, int[] lanes, int index, LaneDeal dealt) =>
            dealt != null && dealt.Leans ? interval / Math.Max(MinLaneShare, dealt.ShareOf(lanes[index])) : interval * lanes.Length;

        // Guards the spacing of a lane that a lean leaves almost nothing.
        private const float MinLaneShare = 0.1f;

        // The clusters of one stream: sizes from the pattern, each a cluster's worth of stream intervals behind the last.
        private static void Clusters(GroupSpec group, int count, int[] pattern, float inner, float spacing, float offset, int seed, int[] lanes, List<GroupSpec> output, LaneDeal dealt)
        {
            int remaining = count;
            int step = 0;
            while (remaining > 0)
            {
                int size = Math.Min(pattern[step % pattern.Length], remaining);
                output.Add(new GroupSpec
                {
                    Enemy = group.Enemy,
                    Count = size,
                    Interval = inner,
                    Delay = group.Delay,
                    Source = group.Source,
                    Stagger = offset,
                    Path = Deal(lanes, seed + step, group.Enemy, size, dealt),
                });

                offset += size * spacing;
                remaining -= size;
                step++;
            }
        }

        // How many of a troop each lane gets on a map of fronts: body by body to the lane that has had the fewest of
        // the kind (Deal), so the lanes end level whatever the packs before them did.
        private static int[] Shares(int[] lanes, int seed, EnemyStats enemy, int count, LaneDeal dealt)
        {
            var shares = new int[lanes.Length];
            for (int i = 0; i < count; i++)
            {
                int lane = Deal(lanes, seed + i, enemy, 1, dealt);
                shares[Array.IndexOf(lanes, lane)]++;
            }

            return shares;
        }

        // A loose troop walks in one at a time, each a whole interval behind the last, taking turns on the lanes: one group per
        // lane at the lanes' share of the rate, offset so the walkers alternate.
        private static void Single(GroupSpec group, int seed, int[] lanes, List<GroupSpec> output, LaneDeal dealt = null)
        {
            int[] shares = dealt != null && lanes.Length > 1 ? Shares(lanes, seed, group.Enemy, group.Count, dealt) : null;
            for (int l = 0; l < lanes.Length; l++)
            {
                int lane = lanes[(seed + l) % lanes.Length];
                int count = shares != null ? shares[Array.IndexOf(lanes, lane)] : group.Count / lanes.Length + (l < group.Count % lanes.Length ? 1 : 0);
                if (count <= 0)
                {
                    continue;
                }

                output.Add(new GroupSpec
                {
                    Enemy = group.Enemy,
                    Count = count,
                    Interval = LaneInterval(group.Interval, lanes, Array.IndexOf(lanes, lane), dealt),
                    Delay = group.Delay,
                    Source = group.Source,
                    Stagger = l * group.Interval,
                    Path = lane,
                });
            }
        }

        // The lane a cluster walks in on: the lanes in turns, and on a map of fronts (round 88k) the lane that has had the
        // fewest of this kind so far, the turn breaking a tie. Clusters differ in size and a wave fills a kind more than
        // once (the tanks, then the escort), so turns alone put seven of nine Cragbacks of a last wave on one front of
        // Shard Ridge: a front holds its half of the guns and has to meet its half of every kind, the plated ones first.
        private static int Deal(int[] lanes, int turn, EnemyStats enemy, int size, LaneDeal dealt)
        {
            int lane = lanes[turn % lanes.Length];
            if (dealt == null || lanes.Length < 2)
            {
                return lane;
            }

            if (dealt.Leans)
            {
                return DealLeaning(lanes, turn, enemy, size, dealt);
            }

            int least = int.MaxValue;
            for (int i = 0; i < lanes.Length; i++)
            {
                int candidate = lanes[(turn + i) % lanes.Length];
                dealt.Had.TryGetValue((enemy, candidate), out int had);
                if (had < least)
                {
                    least = had;
                    lane = candidate;
                }
            }

            dealt.Had[(enemy, lane)] = least + size;
            return lane;
        }

        // A hair, so two lanes owed the same keep the turn's order whatever the float says.
        private const float OwedEpsilon = 1e-4f;

        // On a wave that leans: the lane that is owed the most threat once the cluster is dealt, its share of all the
        // threat dealt so far less what it has had, whatever the kind; the turn breaks a tie. Round 88m dealt every kind
        // by its bodies, and a pack walks in whole: a lone plated pack then rode with the heavy front or against it, and
        // the announced main push of Shard Ridge on Hard carried anything from 11 % to 87 % of the wave's health where
        // the rule says 64 to 70 %. By threat (round 88n) the packs are dealt first and the loose bodies after them make
        // up what a pack left, so the heavy front gets its share of the wave's health; its head count may differ more.
        private static int DealLeaning(int[] lanes, int turn, EnemyStats enemy, int size, LaneDeal dealt)
        {
            float cluster = dealt.ThreatOf(enemy, size);
            float total = cluster;
            for (int i = 0; i < lanes.Length; i++)
            {
                total += dealt.ThreatOn(lanes[i]);
            }

            int lane = lanes[turn % lanes.Length];
            float most = float.NegativeInfinity;
            for (int i = 0; i < lanes.Length; i++)
            {
                int candidate = lanes[(turn + i) % lanes.Length];
                float owed = dealt.ShareOf(candidate) * total - dealt.ThreatOn(candidate);
                if (owed > most + OwedEpsilon)
                {
                    most = owed;
                    lane = candidate;
                }
            }

            dealt.AddThreat(lane, cluster);
            dealt.Had.TryGetValue((enemy, lane), out int had);
            dealt.Had[(enemy, lane)] = had + size;
            return lane;
        }
    }
}
