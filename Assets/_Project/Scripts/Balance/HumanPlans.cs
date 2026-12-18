using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The build order of an average human player (round rHUM, rCRIT section 2), fixed by rule and without search, so a balance
    /// verdict no longer moves with the noise of a fresh plan search. Wave by wave it walks the purse the paper expects and buys
    /// as Remco says he plays:
    /// <list type="bullet">
    /// <item>Every gun that shoots the ground goes where it takes the most off the coming waves per coin: what it can take
    /// from that spot (<see cref="Ledger.Capacity(LevelInput, WaveLoad, BalanceRules, int, int, SpotCover, float)"/>), more for
    /// a spot that reaches two roads or one road twice, less for road other guns already reach, a little less for a kind he
    /// already has.</item>
    /// <item>A star is bought instead of a new gun when its gain per coin is higher.</item>
    /// <item>Anti-air only along the flight routes, bought when the flyers show up: the first beside the base, later ones
    /// where a flyer spends the most time in reach, a gate under its route first (<see cref="SkySpotValue"/>).</item>
    /// <item>The harvest drone early, one raise of the defence gate halfway, gate repairs by the bots' rule.</item>
    /// </list>
    /// The plan keeps each step to its wave (<see cref="PlanSpec.SpendsAhead"/> off): money the paper did not count on stays
    /// in hand, as it does with a person.
    /// </summary>
    public static class HumanPlans
    {
        /// <summary>The family name of these plans.</summary>
        public const string Family = "human";

        /// <summary>A run of road cells is the same pass as one already counted when this share of its cells is shared.</summary>
        private const float SamePassShare = 0.5f;

        /// <summary>A guard on the sky check of one wave: never more purchases than this for one route in one wave.</summary>
        private const int MaxSkyStepsPerRoute = 12;

        /// <summary>Weight of the other flight routes when a later sky gun's spot is chosen for one route.</summary>
        private const float OtherRoutesWeight = 0.25f;

        private sealed class Gun
        {
            public int Tower;
            public int Level;
            public Cell Cell;
        }

        private sealed class Context
        {
            public PlanSearchInput Input;
            public HumanStyle Style;
            public LevelInput Level;
            public LevelGeometry Geometry;
            public List<WaveLoad> Loads;
            public List<int> GroundGuns;
            public List<int> SkyGuns;
            public readonly List<Gun> Standing = new List<Gun>();
            public readonly HashSet<long> Used = new HashSet<long>();
            public readonly Dictionary<long, int> Covered = new Dictionary<long, int>();

            /// <summary>Per ground route: its own cells (no other route walks them) and the guns that reach them.</summary>
            public List<HashSet<long>> OwnCells;
            public int[] RouteGuards;

            /// <summary>Per gate: the road cells of its queue (just before it on every road through it) and the guns that reach them.</summary>
            public List<List<Cell>> GateQueues;
            public int[] GateGuards;
            public readonly Dictionary<(int, int, long, int), float> Capacity = new Dictionary<(int, int, long, int), float>();
            public readonly List<PlanStep> Steps = new List<PlanStep>();
            public float Purse;

            /// <summary>Seconds of the game clock at the start of each wave (index 0 = wave 1), and one past the last.</summary>
            public float[] Clock;
            public float HarvestFrom = -1f;

            /// <summary>Per wave (index 0 = wave 1), per ground route: its share of the ground health of the waves over the horizon.</summary>
            public float[][] Traffic;

            /// <summary>Per ground route: the index in its cells of the first gate on it (int.MaxValue = no gate).</summary>
            public int[] FirstGate;
        }

        /// <summary>The plan of a player with these habits on this level and difficulty.</summary>
        /// <param name="trace">When given, one line per wave: the purse the paper expects and what was bought, for the fit.</param>
        public static PlanSpec For(PlanSearchInput input, HumanStyle style, List<string> trace = null)
        {
            var context = new Context { Input = input, Style = style, Level = input.Level, Geometry = input.Level.Geometry, Purse = input.Level.StartingMoney };
            var plan = new PlanSpec { Level = input.LevelKey, Difficulty = input.Difficulty, Name = $"{Family}_{style.Name}", Family = Family, SpendsAhead = false };
            if (context.Geometry == null)
            {
                return plan;
            }

            context.Loads = Loads(input);
            context.GroundGuns = Indices(context.Level, t => Layer.Has(t.Targets, Layer.Ground));
            context.SkyGuns = Indices(context.Level, t => Layer.Has(t.Targets, Layer.Air) && !Layer.Has(t.Targets, Layer.Ground));
            int waves = context.Loads.Count;
            context.Clock = Clock(input, context.Loads);
            context.Traffic = Traffic(context.Geometry, input.Waves, style.HorizonWaves);
            context.FirstGate = FirstGates(context.Geometry);
            context.OwnCells = OwnCells(context.Geometry, style.MouthShare);
            context.RouteGuards = new int[context.OwnCells.Count];
            context.GateQueues = GateQueues(context.Geometry);
            context.GateGuards = new int[context.GateQueues.Count];
            int gateWave = style.GateUpgradeShare > 0f && context.Level.HasGateUpgrades ? Math.Max(2, (int)Math.Round(waves * style.GateUpgradeShare)) : -1;
            DroneStats harvester = context.Level.Drones.Find(d => d.Role == DroneRole.Harvest);
            for (int wave = 1; wave <= waves; wave++)
            {
                context.Purse += wave > 1 ? Income(context, wave - 1) : 0f;
                float during = Income(context, wave) * style.MidWaveShare;
                if (wave > 1 && style.Repairs)
                {
                    context.Steps.Add(new PlanStep { Kind = PlanStep.Repair, Item = PlanStep.Gates, Wave = wave });
                }

                if (harvester != null && wave == style.HarvestWave)
                {
                    // Drones are paid in energy (round 88t); the harvester's ore is money from its launch on.
                    context.Steps.Add(new PlanStep { Kind = PlanStep.Drone, Item = harvester.Id, Wave = wave });
                    context.HarvestFrom = context.Clock[wave - 1];
                }

                if (wave == gateWave)
                {
                    context.Steps.Add(new PlanStep { Kind = PlanStep.GateUpgrade, Item = PlanStep.Gates, Wave = wave });
                    context.Purse -= context.Level.Gate.Levels[1].Cost;
                }

                int before = context.Steps.Count;
                float purse = context.Purse;
                bool sky = ArmSky(context, wave, during);
                if (sky)
                {
                    BuyGround(context, wave, during);
                }

                trace?.Add($"w{wave} purse {purse:0} +{during:0} -> {context.Purse:0}{(sky ? string.Empty : " saving for the sky")}: {string.Join("; ", context.Steps.GetRange(before, context.Steps.Count - before))}");
            }

            plan.Steps = context.Steps.ToArray();
            return plan;
        }

        private static List<WaveLoad> Loads(PlanSearchInput input)
        {
            var loads = new List<WaveLoad>();
            foreach (WaveSpec wave in input.Waves)
            {
                loads.Add(WaveLoad.Of(input.Level, wave, input.Stats, input.Judge).SentBy(loads.Count + 1, input.Waves.Count, input.Judge));
            }

            return loads;
        }

        // A wave's kill money and the ore the harvester hands in while it runs, the share of it the player counts on.
        private static float Income(Context context, int wave)
        {
            float ore = 0f;
            if (context.HarvestFrom >= 0f)
            {
                LevelInput level = context.Level;
                float start = context.Clock[wave - 1] - context.HarvestFrom;
                float end = context.Clock[wave] - context.HarvestFrom;
                ore = HarvestRule.Coins(end, level.HarvestTripSeconds, level.Income, context.Input.Judge) - HarvestRule.Coins(start, level.HarvestTripSeconds, level.Income, context.Input.Judge);
            }

            return (context.Loads[wave - 1].KillMoney + ore) * context.Style.IncomeShare;
        }

        // The game's clock as the waves come: each starts its delay after the previous one has finished spawning.
        private static float[] Clock(PlanSearchInput input, List<WaveLoad> loads)
        {
            var clock = new float[loads.Count + 1];
            for (int w = 0; w < loads.Count; w++)
            {
                clock[w + 1] = clock[w] + input.Waves[w].StartDelay + Math.Max(0f, loads[w].Span);
            }

            return clock;
        }

        // ---- the ground: the best gain per coin, a new gun or a star ----

        private static void BuyGround(Context context, int wave, float during)
        {
            while (true)
            {
                float spend = context.Purse + during - context.Style.KeepCoins;
                Choice best = default;
                Choice affordable = default;
                foreach (Choice choice in Choices(context, wave))
                {
                    best = choice.Worth > best.Worth ? choice : best;
                    affordable = choice.Cost <= spend && choice.Worth > affordable.Worth ? choice : affordable;
                }

                if (affordable.Worth <= 0f || (best.Cost > spend && best.Worth > context.Style.Patience * affordable.Worth))
                {
                    return;
                }

                Take(context, affordable, wave);
            }
        }

        private struct Choice
        {
            public float Worth;
            public int Cost;
            public int Tower;
            public Cell Cell;

            /// <summary>The standing gun a star goes on, or null for a new gun.</summary>
            public Gun Raise;
        }

        private static IEnumerable<Choice> Choices(Context context, int wave)
        {
            HumanStyle style = context.Style;
            int ground = GroundCount(context);
            int share = Math.Max((int)Math.Round(style.MaxKindShare * (ground + 1)), (ground + context.GroundGuns.Count) / Math.Max(1, context.GroundGuns.Count));
            foreach (int tower in context.GroundGuns)
            {
                if (Count(context, tower) + 1 > Math.Max(1, share))
                {
                    continue;
                }

                TowerStats stats = context.Level.Towers[tower];
                float variety = style.KindWeight(context.Level.Towers[tower].Id) / (1f + style.VarietyPenalty * Count(context, tower));
                int cost = stats.Levels[0].Cost;
                Choice best = default;
                foreach (Cell spot in context.Geometry.Spots)
                {
                    if (context.Used.Contains(Key(spot)))
                    {
                        continue;
                    }

                    float road = RoadWorth(context, spot, Range(context, tower, 0), null);
                    if (road <= 0f)
                    {
                        continue;
                    }

                    float worth = Horizon(context, tower, 0, spot, wave) * road * variety * Guard(context, spot, Range(context, tower, 0))
                        * Busy(context, spot, Range(context, tower, 0), wave) / Math.Max(1, cost);
                    if (worth > best.Worth)
                    {
                        best = new Choice { Worth = worth, Cost = cost, Tower = tower, Cell = spot };
                    }
                }

                if (best.Worth > 0f)
                {
                    yield return best;
                }
            }

            if (ground < style.GunsBeforeStars)
            {
                yield break;
            }

            foreach (Gun gun in context.Standing)
            {
                TowerStats stats = context.Level.Towers[gun.Tower];
                int next = gun.Level + 1;
                if (!context.GroundGuns.Contains(gun.Tower) || next >= Math.Min(stats.Levels.Length, style.MaxStars))
                {
                    continue;
                }

                int cost = stats.Levels[next].Cost;
                float gain = Horizon(context, gun.Tower, next, gun.Cell, wave) - Horizon(context, gun.Tower, gun.Level, gun.Cell, wave);
                float road = RoadWorth(context, gun.Cell, Range(context, gun.Tower, next), gun);
                float worth = gain * road * style.UpgradeBias * Busy(context, gun.Cell, Range(context, gun.Tower, next), wave) / Math.Max(1, cost);
                if (worth > 0f)
                {
                    yield return new Choice { Worth = worth, Cost = cost, Tower = gun.Tower, Cell = gun.Cell, Raise = gun };
                }
            }
        }

        private static void Take(Context context, Choice choice, int wave)
        {
            context.Purse -= choice.Cost;
            if (choice.Raise != null)
            {
                Cover(context, choice.Raise, -1);
                choice.Raise.Level++;
                Cover(context, choice.Raise, 1);
                context.Steps.Add(new PlanStep { Kind = PlanStep.Upgrade, X = choice.Cell.X, Y = choice.Cell.Y, Wave = wave });
                return;
            }

            var gun = new Gun { Tower = choice.Tower, Level = 0, Cell = choice.Cell };
            Guards(context, gun.Cell, Range(context, gun.Tower, 0), 1);
            context.Standing.Add(gun);
            context.Used.Add(Key(choice.Cell));
            Cover(context, gun, 1);
            context.Steps.Add(new PlanStep { Kind = PlanStep.Build, Item = context.Level.Towers[choice.Tower].Id, X = choice.Cell.X, Y = choice.Cell.Y, Wave = wave });
        }

        /// <summary>What a gun takes off the waves from <paramref name="wave"/> over the horizon, from this spot.</summary>
        private static float Horizon(Context context, int tower, int level, Cell spot, int wave)
        {
            float sum = 0f;
            int last = Math.Min(context.Loads.Count, wave + Math.Max(1, context.Style.HorizonWaves) - 1);
            for (int w = wave; w <= last; w++)
            {
                sum += Capacity(context, tower, level, spot, w - 1);
            }

            return sum;
        }

        private static float Capacity(Context context, int tower, int level, Cell spot, int load)
        {
            (int, int, long, int) key = (tower, level, Key(spot), load);
            if (!context.Capacity.TryGetValue(key, out float known))
            {
                SpotCover cover = PlanEvaluator.CoverOf(context.Level, spot, Range(context, tower, level));
                Ledger.Option option = Ledger.Capacity(context.Level, context.Loads[load], context.Input.Judge, tower, level, cover);
                known = option.Stream + option.Single;
                context.Capacity[key] = known;
            }

            return known;
        }

        /// <summary>
        /// The road a spot reaches as a person weighs it: one for fresh road, less per gun that already reaches a cell, more per
        /// extra pass (a second road, or the same road again after a bend). Zero for a spot that reaches no road.
        /// </summary>
        private static float RoadWorth(Context context, Cell spot, float range, Gun self)
        {
            float fresh = 0f;
            int cells = 0;
            var passes = new List<HashSet<long>>();
            List<LevelGeometry.Route> routes = context.Geometry.GroundRoutes;
            for (int r = 0; r < routes.Count; r++)
            {
                int[] reach = context.Geometry.InReach(spot, range, routes[r]);
                HashSet<long> pass = null;
                for (int i = 0; i < reach.Length; i++)
                {
                    Cell cell = routes[r].Cells[reach[i]];
                    long key = Key(cell);
                    context.Covered.TryGetValue(key, out int others);
                    others -= self != null && Reaches(context, self, cell) ? 1 : 0;
                    float front = reach[i] > context.FirstGate[r] ? context.Style.BehindGateWeight : 1f;
                    fresh += front / (1f + context.Style.OverlapPenalty * Math.Max(0, others));
                    cells++;
                    if (pass == null || (i > 0 && reach[i] != reach[i - 1] + 1))
                    {
                        AddPass(passes, pass);
                        pass = new HashSet<long>();
                    }

                    pass.Add(key);
                }

                AddPass(passes, pass);
            }

            return cells == 0 ? 0f : fresh / cells * (1f + context.Style.MultiPassBonus * Math.Max(0, passes.Count - 1));
        }

        /// <summary>
        /// The traffic weight of a spot (<see cref="HumanStyle.TrafficWeight"/>): the summed traffic share of the ground routes
        /// it reaches, at most one, to the style's power. Ledger capacity counts the whole wave on every road; this does not.
        /// </summary>
        private static float Busy(Context context, Cell spot, float range, int wave)
        {
            if (context.Style.TrafficWeight <= 0f)
            {
                return 1f;
            }

            float[] shares = context.Traffic[Math.Min(wave, context.Traffic.Length) - 1];
            float sum = 0f;
            List<LevelGeometry.Route> routes = context.Geometry.GroundRoutes;
            for (int r = 0; r < routes.Count; r++)
            {
                if (shares[r] > 0f && context.Geometry.InReach(spot, range, routes[r]).Length > 0)
                {
                    sum += shares[r];
                }
            }

            return (float)Math.Pow(Math.Min(1f, sum), context.Style.TrafficWeight);
        }

        /// <summary>Per wave, per ground route: the share of the ground health of that wave and the next ones (the horizon) on that route.</summary>
        private static float[][] Traffic(LevelGeometry geometry, IReadOnlyList<WaveSpec> waves, int horizon)
        {
            int routes = geometry.GroundRoutes.Count;
            var perWave = new float[waves.Count][];
            for (int w = 0; w < waves.Count; w++)
            {
                perWave[w] = new float[routes];
                foreach (GroupSpec group in waves[w].Groups)
                {
                    if (group.Enemy == null || Layer.Has(group.Enemy.Layer, Layer.Air))
                    {
                        continue;
                    }

                    LevelGeometry.Route route = geometry.GroundRouteFor(group.Path);
                    int index = route == null ? -1 : geometry.GroundRoutes.IndexOf(route);
                    if (index >= 0)
                    {
                        perWave[w][index] += group.Count * group.Enemy.EffectiveHealth * waves[w].HealthMultiplier;
                    }
                }
            }

            var traffic = new float[Math.Max(1, waves.Count)][];
            for (int w = 0; w < traffic.Length; w++)
            {
                traffic[w] = new float[routes];
                float total = 0f;
                for (int h = w; h < Math.Min(waves.Count, w + Math.Max(1, horizon)); h++)
                {
                    for (int r = 0; r < routes; r++)
                    {
                        traffic[w][r] += perWave[h][r];
                        total += perWave[h][r];
                    }
                }

                for (int r = 0; r < routes; r++)
                {
                    traffic[w][r] = total > 0f ? traffic[w][r] / total : 1f / Math.Max(1, routes);
                }
            }

            return traffic;
        }

        // Each ground route's own cells: those no other route walks (a road's stretch from its mouth to where it joins another).
        private static List<HashSet<long>> OwnCells(LevelGeometry geometry, float mouthShare)
        {
            var count = new Dictionary<long, int>();
            foreach (LevelGeometry.Route route in geometry.GroundRoutes)
            {
                foreach (long key in RouteKeys(route))
                {
                    count.TryGetValue(key, out int n);
                    count[key] = n + 1;
                }
            }

            var own = new List<HashSet<long>>();
            foreach (LevelGeometry.Route route in geometry.GroundRoutes)
            {
                var stretch = new List<long>();
                foreach (Cell cell in route.Cells)
                {
                    long key = Key(cell);
                    if (count[key] == 1 && !stretch.Contains(key))
                    {
                        stretch.Add(key);
                    }
                }

                // The stretch in walking order from the mouth; only its first share counts.
                var cells = new HashSet<long>(stretch.GetRange(0, (int)Math.Ceiling(stretch.Count * Math.Max(0f, Math.Min(1f, mouthShare)))));

                own.Add(geometry.GroundRoutes.Count > 1 ? cells : new HashSet<long>());
            }

            return own;
        }

        private static HashSet<long> RouteKeys(LevelGeometry.Route route)
        {
            var keys = new HashSet<long>();
            foreach (Cell cell in route.Cells)
            {
                keys.Add(Key(cell));
            }

            return keys;
        }

        // The bonus of a spot that reaches the own stretch of a road, or a gate's queue, few guns guard yet: the least guarded counts.
        private static float Guard(Context context, Cell spot, float range)
        {
            float road = 0f;
            for (int r = 0; r < context.OwnCells.Count; r++)
            {
                if (ReachesOwn(context, spot, range, r))
                {
                    road = Math.Max(road, 1f / (1f + context.RouteGuards[r]));
                }
            }

            float gate = 0f;
            for (int g = 0; g < context.GateQueues.Count; g++)
            {
                if (ReachesAny(context, spot, range, context.GateQueues[g]))
                {
                    gate = Math.Max(gate, 1f / (1f + context.GateGuards[g]));
                }
            }

            return 1f + context.Style.RoadBonus * road + context.Style.GateBonus * gate;
        }

        private static void Guards(Context context, Cell spot, float range, int sign)
        {
            for (int r = 0; r < context.OwnCells.Count; r++)
            {
                context.RouteGuards[r] += ReachesOwn(context, spot, range, r) ? sign : 0;
            }

            for (int g = 0; g < context.GateQueues.Count; g++)
            {
                context.GateGuards[g] += ReachesAny(context, spot, range, context.GateQueues[g]) ? sign : 0;
            }
        }

        // The cells walkers queue on before each gate: up to the queue length of road cells just before it, on every road through it.
        private static int[] FirstGates(LevelGeometry geometry)
        {
            var first = new int[geometry.GroundRoutes.Count];
            for (int r = 0; r < first.Length; r++)
            {
                first[r] = int.MaxValue;
                List<Cell> cells = geometry.GroundRoutes[r].Cells;
                foreach (Cell gate in geometry.Gates)
                {
                    int at = cells.FindIndex(c => c.X == gate.X && c.Y == gate.Y);
                    if (at >= 0 && at < first[r])
                    {
                        first[r] = at;
                    }
                }
            }

            return first;
        }

        private static List<List<Cell>> GateQueues(LevelGeometry geometry)
        {
            var queues = new List<List<Cell>>();
            foreach (Cell gate in geometry.Gates)
            {
                var queue = new List<Cell>();
                foreach (LevelGeometry.Route route in geometry.GroundRoutes)
                {
                    int at = route.Cells.FindIndex(c => c.X == gate.X && c.Y == gate.Y);
                    for (int i = Math.Max(0, at - (int)LevelGeometry.QueueCells); at >= 0 && i <= at; i++)
                    {
                        queue.Add(route.Cells[i]);
                    }
                }

                queues.Add(queue);
            }

            return queues;
        }

        private static bool ReachesAny(Context context, Cell spot, float range, List<Cell> cells)
        {
            float reach = context.Geometry.ReachAt(spot, range) / context.Geometry.CellSize;
            foreach (Cell cell in cells)
            {
                float dx = spot.X - cell.X;
                float dy = spot.Y - cell.Y;
                if (dx * dx + dy * dy <= reach * reach)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ReachesOwn(Context context, Cell spot, float range, int route)
        {
            if (context.OwnCells[route].Count == 0)
            {
                return false;
            }

            LevelGeometry.Route path = context.Geometry.GroundRoutes[route];
            foreach (int index in context.Geometry.InReach(spot, range, path))
            {
                if (context.OwnCells[route].Contains(Key(path.Cells[index])))
                {
                    return true;
                }
            }

            return false;
        }

        // A run of road counts as a pass of its own unless most of it is a run already counted (two routes share a trunk).
        private static void AddPass(List<HashSet<long>> passes, HashSet<long> pass)
        {
            if (pass == null || pass.Count == 0)
            {
                return;
            }

            foreach (HashSet<long> known in passes)
            {
                int shared = 0;
                foreach (long cell in pass)
                {
                    shared += known.Contains(cell) ? 1 : 0;
                }

                if (shared >= SamePassShare * Math.Min(pass.Count, known.Count))
                {
                    known.UnionWith(pass);
                    return;
                }
            }

            passes.Add(pass);
        }

        private static bool Reaches(Context context, Gun gun, Cell cell)
        {
            float reach = context.Geometry.ReachAt(gun.Cell, Range(context, gun.Tower, gun.Level)) / context.Geometry.CellSize;
            float dx = gun.Cell.X - cell.X;
            float dy = gun.Cell.Y - cell.Y;
            return dx * dx + dy * dy <= reach * reach;
        }

        // Adds (or with -1 removes) a ground gun's reach to the count of guns per road cell.
        private static void Cover(Context context, Gun gun, int sign)
        {
            if (!context.GroundGuns.Contains(gun.Tower))
            {
                return;
            }

            var seen = new HashSet<long>();
            foreach (LevelGeometry.Route route in context.Geometry.GroundRoutes)
            {
                foreach (int index in context.Geometry.InReach(gun.Cell, Range(context, gun.Tower, gun.Level), route))
                {
                    long key = Key(route.Cells[index]);
                    if (seen.Add(key))
                    {
                        context.Covered.TryGetValue(key, out int count);
                        context.Covered[key] = count + sign;
                    }
                }
            }
        }

        // ---- the sky: reactive, along the flight routes ----

        // True when the ground may spend: false while the purse is short of a sky gun the flyers ask for.
        private static bool ArmSky(Context context, int wave, float during)
        {
            if (context.SkyGuns.Count == 0)
            {
                return true;
            }

            if (!context.Standing.Exists(g => context.SkyGuns.Contains(g.Tower)) && FirstFlyers(context) > 0 && wave >= FirstFlyers(context) + context.Style.AirLag)
            {
                // The first sky gun is not weighed against the flyers' pressure: he buys it once he has seen flyers, beside the base.
                LevelGeometry.Route main = MainFlight(context);
                if (main != null && !ArmOnce(context, main, wave, during, out bool none) && !none)
                {
                    return false;
                }
            }

            int from = Math.Max(1, wave - 1);
            int to = Math.Min(context.Loads.Count, wave + context.Style.SkyLookahead);
            for (int seen = from; seen <= to; seen++)
            {
                foreach ((LevelGeometry.Route route, float share) in WaveFlights(context, context.Input.Waves[seen - 1]))
                {
                    for (int step = 0; step < MaxSkyStepsPerRoute && Pressure(context, seen, route) * share > context.Style.SkyCeiling; step++)
                    {
                        if (!ArmOnce(context, route, wave, during, out bool full))
                        {
                            if (full)
                            {
                                break;
                            }

                            return false;
                        }
                    }
                }
            }

            return true;
        }

        // The first wave with flyers (1-based), or 0 when the level has none.
        private static int FirstFlyers(Context context)
        {
            for (int w = 0; w < context.Input.Waves.Count; w++)
            {
                if (WaveFlights(context, context.Input.Waves[w]).Count > 0)
                {
                    return w + 1;
                }
            }

            return 0;
        }

        // The flight route with the largest share of the level's flying health.
        private static LevelGeometry.Route MainFlight(Context context)
        {
            LevelGeometry.Route main = null;
            float most = 0f;
            foreach (KeyValuePair<LevelGeometry.Route, (float Share, float Speed)> flight in SkySpotValue.Flights(context.Geometry, context.Input.Waves))
            {
                if (flight.Value.Share > most)
                {
                    most = flight.Value.Share;
                    main = flight.Key;
                }
            }

            return main;
        }

        private static float Pressure(Context context, int wave, LevelGeometry.Route route)
        {
            var holding = new List<(int Tower, int Level, Cell Cell)>();
            foreach (Gun gun in context.Standing)
            {
                if (context.SkyGuns.Contains(gun.Tower) && Holds(context, gun, route))
                {
                    holding.Add((gun.Tower, gun.Level, gun.Cell));
                }
            }

            return StrategyExecutor.Pressure(context.Level, context.Loads[wave - 1], context.Input.Judge, holding, context.SkyGuns).Air;
        }

        private static bool Holds(Context context, Gun gun, LevelGeometry.Route route) =>
            context.Geometry.InReach(gun.Cell, Range(context, gun.Tower, gun.Level), route).Length > 0;

        // Another sky gun until the style's count stands on the route, then the lowest of them a star higher; full when no spot is left.
        private static bool ArmOnce(Context context, LevelGeometry.Route route, int wave, float during, out bool full)
        {
            full = false;
            Gun raise = null;
            int standing = 0;
            foreach (Gun gun in context.Standing)
            {
                if (!context.SkyGuns.Contains(gun.Tower) || !Holds(context, gun, route))
                {
                    continue;
                }

                standing++;
                int top = Math.Min(context.Level.Towers[gun.Tower].Levels.Length, context.Style.MaxStars);
                if (gun.Level + 1 < top && (raise == null || gun.Level < raise.Level))
                {
                    raise = gun;
                }
            }

            float purse = context.Purse + during;
            if (raise != null && standing >= Math.Max(1, context.Style.SkyGunsBeforeStars))
            {
                int cost = context.Level.Towers[raise.Tower].Levels[raise.Level + 1].Cost;
                if (cost > purse)
                {
                    return false;
                }

                context.Purse -= cost;
                raise.Level++;
                context.Steps.Add(new PlanStep { Kind = PlanStep.Upgrade, X = raise.Cell.X, Y = raise.Cell.Y, Wave = wave });
                return true;
            }

            int sky = context.SkyGuns[0];
            foreach (int candidate in context.SkyGuns)
            {
                sky = context.Level.Towers[candidate].Levels[0].Cost < context.Level.Towers[sky].Levels[0].Cost ? candidate : sky;
            }

            int price = context.Level.Towers[sky].Levels[0].Cost;
            full = !SkySpot(context, sky, route, out Cell spot);
            if (full || price > purse)
            {
                return false;
            }

            context.Purse -= price;
            context.Standing.Add(new Gun { Tower = sky, Level = 0, Cell = spot });
            context.Used.Add(Key(spot));
            context.Steps.Add(new PlanStep { Kind = PlanStep.Build, Item = context.Level.Towers[sky].Id, X = spot.X, Y = spot.Y, Wave = wave });
            return true;
        }

        /// <summary>
        /// The first sky gun: the free spot that covers where the flown routes strike the base, with the most flyer-seconds
        /// over every route. Later ones: the free spot with the most seconds on this route (stops at gates and the base
        /// included), a quarter weight for the others.
        /// </summary>
        private static bool SkySpot(Context context, int sky, LevelGeometry.Route route, out Cell best)
        {
            bool first = !context.Standing.Exists(g => context.SkyGuns.Contains(g.Tower));
            Dictionary<LevelGeometry.Route, (float Share, float Speed)> flights = SkySpotValue.Flights(context.Geometry, context.Input.Waves);
            float range = Range(context, sky, 0);
            best = default;
            float most = 0f;
            for (int pass = 0; pass < 2 && most <= 0f; pass++)
            {
                foreach (Cell spot in context.Geometry.Spots)
                {
                    if (context.Used.Contains(Key(spot)) || (first && pass == 0 && !GuardsTheStrike(context, spot, range, flights.Keys)))
                    {
                        continue;
                    }

                    float own = 0f;
                    float all = 0f;
                    foreach (KeyValuePair<LevelGeometry.Route, (float Share, float Speed)> flight in flights)
                    {
                        float seconds = SkySpotValue.Seconds(context.Geometry, spot, range, flight.Key, flight.Value.Speed, context.Style);
                        own += flight.Key == route ? seconds : 0f;
                        all += flight.Value.Share * seconds;
                    }

                    float worth = first ? all : own > 0f ? own + OtherRoutesWeight * all : 0f;
                    if (worth > most)
                    {
                        most = worth;
                        best = spot;
                    }
                }
            }

            return most > 0f;
        }

        // Remco's first sky gun stands beside where the flyers strike the base and covers it (round rJDG): measured from the
        // flown routes' ends, not the nearest door, which on a split base may be a door no flyer goes to.
        private static bool GuardsTheStrike(Context context, Cell spot, float range, IEnumerable<LevelGeometry.Route> flown) =>
            SkySpotValue.BaseDistance(context.Geometry, spot, flown) <= context.Style.BaseSkyCells &&
            SkySpotValue.ReachesStrike(context.Geometry, spot, range, flown);

        // The flight routes a wave's flyers take and the share of its flying health on each.
        private static List<(LevelGeometry.Route Route, float Share)> WaveFlights(Context context, WaveSpec wave)
        {
            var health = new Dictionary<LevelGeometry.Route, float>();
            float total = 0f;
            foreach (GroupSpec group in wave.Groups)
            {
                LevelGeometry.Route route = group.Enemy != null && Layer.Has(group.Enemy.Layer, Layer.Air) ? context.Geometry.AirRouteFor(group.Path) : null;
                if (route != null)
                {
                    health.TryGetValue(route, out float known);
                    health[route] = known + group.Count * group.Enemy.EffectiveHealth;
                    total += group.Count * group.Enemy.EffectiveHealth;
                }
            }

            var flights = new List<(LevelGeometry.Route, float)>();
            foreach (LevelGeometry.Route route in context.Geometry.AirRoutes)
            {
                if (health.TryGetValue(route, out float part) && part > 0f)
                {
                    flights.Add((route, part / total));
                }
            }

            return flights;
        }

        // ---- helpers ----

        private static float Range(Context context, int tower, int level)
        {
            TowerStats stats = context.Level.Towers[tower];
            return stats.Levels[level].Range * context.Level.BoostOf(stats.Id).Range;
        }

        private static int Count(Context context, int tower)
        {
            int n = 0;
            foreach (Gun gun in context.Standing)
            {
                n += gun.Tower == tower ? 1 : 0;
            }

            return n;
        }

        private static int GroundCount(Context context)
        {
            int n = 0;
            foreach (Gun gun in context.Standing)
            {
                n += context.GroundGuns.Contains(gun.Tower) ? 1 : 0;
            }

            return n;
        }

        private static List<int> Indices(LevelInput level, Predicate<TowerStats> which)
        {
            var found = new List<int>();
            for (int t = 0; t < level.Towers.Count; t++)
            {
                if (level.Towers[t].IsGun && which(level.Towers[t]))
                {
                    found.Add(t);
                }
            }

            return found;
        }

        private static long Key(Cell cell) => ((long)cell.X << 32) ^ (uint)cell.Y;
    }
}
