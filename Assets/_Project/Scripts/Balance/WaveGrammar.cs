using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The wave grammar's picking rules (round 79, Docs/WAVE_GRAMMAR.md): which pattern a wave's front takes and which waves
    /// carry a surprise. Pure and deterministic, from the script (the level's roster and rhythm) and the difficulty alone, so
    /// a new level needs a roster and a rhythm and nothing else. <see cref="WaveComposer"/> lays the groups out by it.
    /// </summary>
    public static class WaveGrammar
    {
        /// <summary>
        /// The front pattern of a wave: an air raid where the script has one, else by the rhythm's letter (R a swarm, H a
        /// tank with its escort); a plain wave is a stream cut into clusters, and from <see cref="WaveGrammarRules.ComboFrom"/>
        /// of the level on every second plain wave is a combo swarm.
        /// </summary>
        public static WavePattern PatternOf(WaveScriptSpec script, int difficulty, int number, WaveGrammarRules grammar)
        {
            switch (WaveComposer.KindOf(script, difficulty, number))
            {
                case WaveComposer.Kind.Air:
                    return WavePattern.AirRaid;
                case WaveComposer.Kind.Rush:
                    return WavePattern.Swarm;
                case WaveComposer.Kind.Heavy:
                    return WavePattern.TankEscort;
                default:
                    int late = LatePlainWaves(script, difficulty, number, grammar);
                    return late > 0 && late % 2 == 0 ? WavePattern.ComboSwarm : WavePattern.SpreadClusters;
            }
        }

        // Plain waves from the combo phase of the level up to and including this one.
        private static int LatePlainWaves(WaveScriptSpec script, int difficulty, int number, WaveGrammarRules grammar)
        {
            int count = 0;
            for (int w = 1; w <= number; w++)
            {
                count += Phase(script, w) >= grammar.ComboFrom && WaveComposer.KindOf(script, difficulty, w) == WaveComposer.Kind.Plain ? 1 : 0;
            }

            return count;
        }

        /// <summary>How far into the level a wave is: 0 the first, 1 the last.</summary>
        public static float Phase(WaveScriptSpec script, int number) => script.Waves > 1 ? (number - 1) / (float)(script.Waves - 1) : 0f;

        /// <summary>
        /// The surprise a wave carries, if any. The level's own schedule comes first (<see cref="WaveScriptSpec.Surprises"/>);
        /// the rest is the default plan: a wave can carry one when the level has a source for it (rift troops that have
        /// joined, else a second road once the level is under way), and it is no air raid, no swarm, no boss wave and not the
        /// last wave: those are events of their own, and its share of the budget buys a real group
        /// (<see cref="WaveGrammarRules.MinSurpriseGroup"/>). The first such wave after the difficulty's surprise-free opening takes one, then the
        /// first again after the difficulty's spacing: never two surprises closer than that, never two in one wave.
        /// </summary>
        public static SurpriseKind SurpriseOn(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, int secondRoad, BalanceRules rules)
        {
            SurpriseKind[] plan = Plan(script, enemies, difficulty, secondRoad, rules);
            return number >= 1 && number <= plan.Length ? plan[number - 1] : SurpriseKind.None;
        }

        // The level's surprises on one difficulty, wave by wave. Remembered on the script per difficulty, flyer floors and the
        // rules that place them, because the solver composes a wave thousands of times.
        private static SurpriseKind[] Plan(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int secondRoad, BalanceRules rules)
        {
            WaveGrammarRules grammar = rules.Grammar;
            int spacing = System.Math.Max(1, grammar.SurpriseSpacingFor(difficulty));
            int free = grammar.SurpriseFreeWavesFor(difficulty);
            long key = ((long)grammar.MinSurpriseGroup << 59) | ((long)(int)(grammar.SurpriseShareFor(difficulty) * 1000f) << 49) | (grammar.Surprises ? 0L : 1L << 48) | ((long)script.FlyingTroopFloorFor(difficulty) << 40) | ((long)script.FirstAirWaveFloorFor(difficulty) << 32) | ((long)(int)(grammar.FlankFrom * 100f) << 24)
                | ((long)spacing << 16) | ((long)free << 8) | (LeansOnFronts(script, difficulty, grammar) ? 1L << 7 : 0L) | ((long)difficulty << 1) | (secondRoad >= 0 ? 1L : 0L);
            if (script.SurprisePlans.TryGetValue(key, out SurpriseKind[] plan))
            {
                return plan;
            }

            plan = new SurpriseKind[script.Waves];
            int next = free + 1;
            for (int w = 1; w <= script.Waves; w++)
            {
                // The level's own surprise for the wave comes first (SurpriseSpec): where it will, as small as it will. One
                // without entries keeps the wave free of the default too.
                SurpriseSpec authored = script.SurpriseFor(w, difficulty);
                SurpriseKind source;
                if (authored != null)
                {
                    source = grammar.Surprises && authored.Entries.Length > 0 ? SurpriseKind.Authored : SurpriseKind.None;
                }
                else
                {
                    source = grammar.Surprises && w >= next && CanCarry(script, difficulty, w) ? SourceOn(script, enemies, difficulty, w, secondRoad, grammar) : SurpriseKind.None;
                    // The default is a real group out of the level's spawn points: a wave whose share buys fewer creatures
                    // carries none, and the next wave that can takes it (round 81: never a stray creature as filler).
                    source = WaveComposer.SurpriseHeads(script, enemies, difficulty, w, secondRoad, rules, source) >= grammar.MinSurpriseGroup ? source : SurpriseKind.None;
                }

                plan[w - 1] = source;
                next = source != SurpriseKind.None ? w + spacing : next;
            }

            script.SurprisePlans[key] = plan;
            return plan;
        }

        /// <summary>
        /// The main roads the front of a wave walks in on (round 82, Remco: any subset of the main roads per wave, simple on
        /// Easy, more combinations on the harder difficulties). A level with one road has no choice. Else the level's own
        /// plan comes first (<see cref="WaveScriptSpec.RoadPlan"/>); then the events: a flank comes down the second road
        /// alone, so its front keeps to the first, and a boss wave and the last wave come down every road. Every other wave
        /// follows the rule: <see cref="WaveGrammarRules.MultiRoadShare"/> of the waves, spread evenly over the level, use
        /// every road; the rest take one road each, in turns (<see cref="WaveGrammarRules.SecondRoadEvery"/>).
        /// "Every road" is both on a level of two and all three on a map of three fronts (S5,
        /// <see cref="WaveScriptSpec.ExtraRoads"/>).
        /// </summary>
        public static MainRoads RoadsOn(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, int secondRoad, BalanceRules rules)
        {
            if (secondRoad < 0)
            {
                return MainRoads.First;
            }

            RoadSpec written = script.RoadsFor(number, difficulty);
            if (written != null && written.Roads != MainRoads.None)
            {
                return written.Roads;
            }

            MainRoads every = EveryRoad(script, secondRoad);
            if (script.SplitFronts)
            {
                return every;
            }

            if (SurpriseOn(script, enemies, difficulty, number, secondRoad, rules) == SurpriseKind.Flank)
            {
                return MainRoads.First;
            }

            if (number >= script.Waves || WaveComposer.BossOn(script, difficulty, number) != null)
            {
                return every;
            }

            return DefaultRoads(number, difficulty, rules.Grammar, RoadCount(script, secondRoad));
        }

        /// <summary>How many main roads the level has: one without a second road, else two and the script's extra roads.</summary>
        public static int RoadCount(WaveScriptSpec script, int secondRoad) =>
            secondRoad < 0 ? 1 : 2 + (script.ExtraRoads != null ? script.ExtraRoads.Length : 0);

        /// <summary>Every main road of the level, a bit each (<see cref="MainRoads.Both"/> on a level of two).</summary>
        public static MainRoads EveryRoad(WaveScriptSpec script, int secondRoad) => (MainRoads)((1 << RoadCount(script, secondRoad)) - 1);

        /// <summary>The road with this number among the level's main roads (0 the first).</summary>
        public static MainRoads RoadAt(int index) => (MainRoads)(1 << index);

        // Guards the whole-number steps of the share against a float that falls a hair short (0.6 x 5).
        private const float ShareEpsilon = 1e-4f;

        // The rule alone. The waves on every road are the whole-number steps of the share (0.3: waves 4, 7, 10, 14, ...), so
        // they are spread evenly and the first wave of a level is always one road; the single-road waves take turns. The
        // side roads take the turns the second road has on a level of two, one after the other (S5).
        private static MainRoads DefaultRoads(int number, int difficulty, WaveGrammarRules grammar, int roads)
        {
            float share = System.Math.Max(0f, System.Math.Min(1f, grammar.MultiRoadShareFor(difficulty)));
            int both = (int)(number * share + ShareEpsilon);
            if (both > (int)((number - 1) * share + ShareEpsilon))
            {
                return (MainRoads)((1 << roads) - 1);
            }

            int single = number - both;
            if (grammar.SecondRoadEvery <= 0 || single % grammar.SecondRoadEvery != 0)
            {
                return MainRoads.First;
            }

            int sideTurn = single / grammar.SecondRoadEvery;
            return RoadAt(1 + (sideTurn + roads - 2) % (roads - 1));
        }

        /// <summary>Every wave (from 1) of the difficulty that carries a surprise, in order.</summary>
        public static List<int> SurpriseWaves(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int secondRoad, BalanceRules rules)
        {
            var waves = new List<int>();
            for (int w = 1; w <= script.Waves; w++)
            {
                if (SurpriseOn(script, enemies, difficulty, w, secondRoad, rules) != SurpriseKind.None)
                {
                    waves.Add(w);
                }
            }

            return waves;
        }

        // A swarm is out as well: its creatures are many and feeble, so the solver gives the wave a high health multiplier, and a
        // rift's tanks would carry it too (Glass Meadows Easy wave 11: three Cragbacks at x5.4 behind the gate ended every run).
        private static bool CanCarry(WaveScriptSpec script, int difficulty, int number)
        {
            WaveComposer.Kind kind = WaveComposer.KindOf(script, difficulty, number);
            return number < script.Waves && WaveComposer.BossOn(script, difficulty, number) == null && kind != WaveComposer.Kind.Air && kind != WaveComposer.Kind.Rush;
        }

        // Where a surprise would come from on this wave. A level with rift troops surprises through its rifts only (they are its
        // own set piece; until they have joined there is none), a level without them down its second road.
        private static SurpriseKind SourceOn(WaveScriptSpec script, IReadOnlyDictionary<string, EnemyStats> enemies, int difficulty, int number, int secondRoad, WaveGrammarRules grammar)
        {
            if (HasRiftTroops(script, difficulty))
            {
                return WaveComposer.Unlocked(script, enemies, number, difficulty, true).Count > 0 ? SurpriseKind.Rift : SurpriseKind.None;
            }

            // Round 88m: on a map of fronts the lean is the flank (announced, in runs, on either front); a flank on top
            // of it would put two thirds of a wave on the short track again (round 88k's open item).
            return secondRoad >= 0 && Phase(script, number) >= grammar.FlankFrom && !LeansOnFronts(script, difficulty, grammar) ? SurpriseKind.Flank : SurpriseKind.None;
        }

        // True where the waves of this difficulty lean on one front at a time.
        private static bool LeansOnFronts(WaveScriptSpec script, int difficulty, WaveGrammarRules grammar) =>
            script.SplitFronts && grammar.FrontLeanFor(difficulty) > 0f;

        /// <summary>
        /// The front a wave leans on (round 88m). Only on a map of fronts and only where the difficulty leans at all
        /// (<see cref="WaveGrammarRules.FrontLean"/>): never in the surprise-free opening, never on an air raid or a
        /// boss wave (a boss's crowd stays even) and never on a wave whose roads the level wrote itself. The waves
        /// that may lean do so in runs: <see cref="WaveGrammarRules.LeanRun"/> of them on the first road's front, then
        /// as many on the second road's (then the third's on a map of three fronts, S5), and so on; the first wave of
        /// a run after the first is the swing. The heavy front gets its even share (<see cref="WaveLean.EvenOf"/>)
        /// plus the difficulty's lean, less on a front with less ground than the largest
        /// (<see cref="WaveScriptSpec.FrontGround"/>); the other fronts share the rest alike.
        /// </summary>
        public static WaveLean LeanOn(WaveScriptSpec script, int difficulty, int number, int secondRoad, BalanceRules rules)
        {
            WaveLean[] plan = LeanPlan(script, difficulty, secondRoad, rules.Grammar);
            return number >= 1 && number <= plan.Length ? plan[number - 1] : WaveLean.None;
        }

        // Steps of the lean in the plan's key: fine enough to tell any two leans a rule or a test may ask for apart.
        private const float LeanKeySteps = 100000f;

        // Steps of the swarm's share of the lean in the plan's key (tenths: none, half, all).
        private const float SwarmKeySteps = 10f;

        // The level's leans on one difficulty, wave by wave; remembered on the script like the surprise plan.
        private static WaveLean[] LeanPlan(WaveScriptSpec script, int difficulty, int secondRoad, WaveGrammarRules grammar)
        {
            float lean = grammar.FrontLeanFor(difficulty);
            int run = System.Math.Max(1, grammar.LeanRunFor(difficulty));
            int free = grammar.SurpriseFreeWavesFor(difficulty);
            int fronts = RoadCount(script, secondRoad);
            long rule = ((long)(int)(grammar.SwarmLean * SwarmKeySteps) << 60) | ((long)(int)(lean * LeanKeySteps) << 44) | ((long)(int)(LeanGround(script, 0, difficulty) * 100f) << 36) | ((long)(int)(LeanGround(script, 1, difficulty) * 100f) << 28)
                | ((long)script.FirstAirWaveFloorFor(difficulty) << 20) | ((long)run << 12) | ((long)free << 4) | ((long)difficulty << 1) | (secondRoad >= 0 ? 1L : 0L);
            (long Rule, long Wide) key = (rule, WideKey(script, fronts));
            if (script.LeanPlans.TryGetValue(key, out WaveLean[] plan))
            {
                return plan;
            }

            plan = new WaveLean[script.Waves];
            int leaning = 0;
            int last = -1;
            for (int w = 1; w <= script.Waves; w++)
            {
                plan[w - 1] = WaveLean.None;
                if (secondRoad < 0 || !LeansOnFronts(script, difficulty, grammar) || w <= free || !CanLean(script, difficulty, w))
                {
                    continue;
                }

                // A swarm takes its turn with its own share of the lean (WaveGrammarRules.SwarmLean); with none it is even.
                int lane = leaning / run % System.Math.Max(2, fronts);
                float own = lean * (WaveComposer.KindOf(script, difficulty, w) == WaveComposer.Kind.Rush ? System.Math.Max(0f, grammar.SwarmLean) : 1f);
                leaning++;
                if (own <= 0f)
                {
                    continue;
                }

                // One expression on two fronts, as before S5: a product rounded on its way into LeanShare moves the last digit.
                plan[w - 1] = new WaveLean(lane, fronts <= 2 ? WaveLean.Even + own * LeanGround(script, lane, difficulty) : LeanShare(fronts, own * LeanGround(script, lane, difficulty)), last >= 0 && lane != last);
                last = lane;
            }

            script.LeanPlans[key] = plan;
            return plan;
        }

        // The heavy front's share: the even share of so many fronts plus the lean. On a map of two it is the sum as it
        // always was (a test may ask for a lean past the whole wave and reads it back); a wider map holds it to the
        // whole wave, because the other fronts split what is left.
        private static float LeanShare(int fronts, float lean) =>
            fronts <= 2 ? WaveLean.Even + lean : System.Math.Min(1f, WaveLean.EvenOf(fronts) + lean);

        // The half of the lean plan's key a map of more than two fronts adds: the count of its fronts and the ground of
        // each front after the second (eight bits a front, as the first two have in the key's other half). Zero on a
        // map of one or two fronts.
        private static long WideKey(WaveScriptSpec script, int fronts)
        {
            if (fronts <= 2)
            {
                return 0L;
            }

            long key = fronts;
            for (int lane = 2; lane < fronts; lane++)
            {
                key = (key << 8) | (long)(int)(GroundShare(script, lane) * 100f);
            }

            return key;
        }

        // A raid's walkers are a thin stream under the flyers and a boss wave's crowd is cut for the boss: both stay
        // even. The level's own roads for a wave win over the rule, as they do over the split itself.
        private static bool CanLean(WaveScriptSpec script, int difficulty, int number) =>
            WaveComposer.KindOf(script, difficulty, number) != WaveComposer.Kind.Air && WaveComposer.BossOn(script, difficulty, number) == null && script.RoadsFor(number, difficulty) == null;

        /// <summary>
        /// The flight route a raid leans on (round 88n, Remco: "once you know where the air raids are you can't lose").
        /// Only on a map of fronts whose routes each cross a front (<see cref="WaveScriptSpec.AirRouteFronts"/>) and only
        /// where the difficulty leans its raids (<see cref="WaveGrammarRules.RaidLean"/>): the raids of the difficulty
        /// take turns, the first on the north route, the next on the south route, and so on; a boss wave's flyers stay
        /// even. A level has two flight routes however many fronts it has: on a map of three fronts the routes name
        /// the two fronts they cross and the third front is never under a leaning raid (S5). <see cref="WaveLean.Lane"/> is the route (0 north, 1 south), <see cref="WaveLean.Share"/> the share of
        /// the flyers on it, <see cref="WaveLean.Swing"/> true for every raid after the first.
        /// </summary>
        public static WaveLean RaidLeanOn(WaveScriptSpec script, int difficulty, int number, WaveGrammarRules grammar)
        {
            float lean = grammar.RaidLeanFor(difficulty);
            if (lean <= 0f || !script.SplitFronts || script.AirRouteFronts == null || script.AirRouteFronts.Length != AirRoutes || !IsPlainRaid(script, difficulty, number)
                || OffARouteFront(script, difficulty, number))
            {
                return WaveLean.None;
            }

            int turn = 0;
            for (int w = 1; w < number; w++)
            {
                turn += IsPlainRaid(script, difficulty, w) && !OffARouteFront(script, difficulty, w) ? 1 : 0;
            }

            return new WaveLean(turn % AirRoutes, System.Math.Min(1f, WaveLean.Even + lean), turn > 0);
        }

        /// <summary>
        /// The ground under a leaning raid (round 88n): its walkers lean on the front under the raid's route, by the
        /// difficulty's front lean and the front's ground like any leaning wave. Apart from <see cref="LeanOn"/>: a raid
        /// takes no turn in the runs of the ground waves, so those lean as they did.
        /// </summary>
        public static WaveLean RaidGroundLean(WaveScriptSpec script, int difficulty, int number, int secondRoad, BalanceRules rules)
        {
            WaveLean raid = RaidLeanOn(script, difficulty, number, rules.Grammar);
            if (!raid.Leans || secondRoad < 0)
            {
                return WaveLean.None;
            }

            int fronts = RoadCount(script, secondRoad);
            int lane = System.Math.Max(0, System.Math.Min(fronts - 1, script.AirRouteFronts[raid.Lane]));
            return new WaveLean(lane, fronts <= 2 ? WaveLean.Even + rules.Grammar.FrontLeanFor(difficulty) * LeanGround(script, lane, difficulty) : LeanShare(fronts, rules.Grammar.FrontLeanFor(difficulty) * LeanGround(script, lane, difficulty)), false);
        }

        // The two flight routes of a level (WaveComposer.NorthAirRoute, SouthAirRoute).
        private const int AirRoutes = 2;

        private static bool IsPlainRaid(WaveScriptSpec script, int difficulty, int number) =>
            WaveComposer.KindOf(script, difficulty, number) == WaveComposer.Kind.Air && WaveComposer.BossOn(script, difficulty, number) == null;

        /// <summary>
        /// True on a wave the level wrote off a front that a flight route crosses (<see cref="WaveScriptSpec.RoadPlan"/>;
        /// Ember Shelf's crust road until the crust breaks). Curator 2026-11-28 (S5 M5b): a raid never leans on a road
        /// that is still sealed. Such a raid stays even and takes no turn, so the first raid after the road opens leans
        /// north like the first raid of any level. No level before Ember Shelf writes a raid off a front.
        /// </summary>
        public static bool OffARouteFront(WaveScriptSpec script, int difficulty, int number)
        {
            RoadSpec written = script.RoadsFor(number, difficulty);
            if (written == null || script.AirRouteFronts == null)
            {
                return false;
            }

            foreach (int front in script.AirRouteFronts)
            {
                if ((written.Roads & RoadAt(front)) == 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>How much of the difficulty's lean a front takes: all of it on the front with the most ground, the ratio of the grounds on a smaller one.</summary>
        public static float GroundShare(WaveScriptSpec script, int lane)
        {
            float[] ground = script.FrontGround;
            if (ground == null || ground.Length < 2 || lane < 0 || lane >= ground.Length)
            {
                return 1f;
            }

            float most = 0f;
            foreach (float cells in ground)
            {
                most = System.Math.Max(most, cells);
            }

            return most > 0f ? System.Math.Min(1f, ground[lane] / most) : 1f;
        }

        /// <summary>The share of the difficulty's lean a front takes on this level: its ground's (<see cref="GroundShare"/>), held up by the level's floor (<see cref="WaveScriptSpec.LeanGroundFloor"/>).</summary>
        public static float LeanGround(WaveScriptSpec script, int lane, int difficulty) =>
            System.Math.Max(GroundShare(script, lane), System.Math.Min(1f, script.LeanGroundFloorFor(difficulty)));

        private static bool HasRiftTroops(WaveScriptSpec script, int difficulty)
        {
            foreach (TroopSpec troop in script.Troops)
            {
                if (troop.Source != 0 && troop.MinDifficulty <= difficulty && difficulty <= troop.MaxDifficulty)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
