using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>What one build spot covers of a level, as the ledger counts a tower's time on target (round 22).</summary>
    public struct SpotCover
    {
        /// <summary>Cells of walking route in reach, weighted by the share of the creatures that walk each cell.</summary>
        public float GroundPass;

        /// <summary>
        /// The part of <see cref="GroundPass"/> that lies before the defence gate (round 26): the only road a walker walks while
        /// the gate stands, so the only cover a gun kills on the walk from. The rest of its reach is the queue and the road behind
        /// the gate (<see cref="BehindPass"/>), walked only once the gate is down. Without a defence gate the whole route is approach.
        /// </summary>
        public float ApproachPass;

        /// <summary>Weighted route cells in reach past the defence gate: a gun there shoots what gets through, on the way to the next gate.</summary>
        public float BehindPass;

        /// <summary>Share of the ground cover that is approach (one without a defence gate or with nothing in reach).</summary>
        public float ApproachShare => GroundPass > 0f ? ApproachPass / GroundPass : 1f;

        public float BehindShare => GroundPass > 0f ? BehindPass / GroundPass : 0f;

        /// <summary>Cells of flight route in reach, weighted the same way.</summary>
        public float AirPass;

        /// <summary>True when the defence gate's queue is in reach: the gun fires the whole time the gate holds the walkers.</summary>
        public bool Gate;

        /// <summary>Share of the ground route in reach where walkers bunch (the queue before a gate, the inside of a bend).</summary>
        public float Bunch;

        /// <summary>True when the base's doorstep (the last road cells) is in reach: the gun shoots what lays siege to the base.</summary>
        public bool Base;

        /// <summary>The spot this cover was computed from (round 27: the route model walks the gun from it); none for an ideal or typical cover.</summary>
        public Cell? Spot;

        /// <summary>The ledger's spotless assumption: a straight pass through the whole reach, the gate queue and the doorstep in reach.</summary>
        public static SpotCover Ideal(float reach) => new SpotCover { GroundPass = 2f * reach, ApproachPass = 2f * reach, AirPass = 2f * reach, Gate = true, Bunch = 0f, Base = true };
    }

    /// <summary>
    /// The map as the plan model needs it: the walking and flight routes sampled cell by cell with the share of creatures
    /// that pass each cell, the gates, the cells a tower may stand on beside the road, and the road cells a gadget may lie
    /// on. From it a spot's cover follows (<see cref="CoverAt"/>), so a tower in a bend or at the queue counts for more
    /// than one on a side lane, and the same numbers serve the EditMode plan search and the PlayMode replay. Pure C#, built
    /// from the level's cells by the game side (<c>BalanceLedger.Geometry</c>).
    /// </summary>
    public sealed class LevelGeometry
    {
        /// <summary>Cells around a gate where walkers queue, and how sharp a turn bunches them (cos 45 degrees).</summary>
        public const float QueueCells = 3f;
        public const float BendCos = 0.707f;
        public const float BendReachCells = 1.5f;

        /// <summary>Road cells before the base where leaked walkers stand and hammer it.</summary>
        public const int DoorstepCells = 3;

        /// <summary>
        /// Where a walker the defence gate holds stands, in world units before the gate along the road (the game's
        /// <c>Enemy.BlockadeStopDistance</c>); the queue bunches on the road cell behind that point. Round 31: a gun is a
        /// queue guard only when it reaches one of those two points. Until then the gate cell within reach plus
        /// <see cref="QueueCells"/> counted, and the search stood towers past the gate that never fired while it held
        /// (Glass Meadows Easy: "shots 0" for six waves, the hero alone).
        /// </summary>
        public const float StandDistance = 1.4f;

        /// <summary>
        /// A spot's road cells behind the defence gate in the ranking, against one approach cell (round 31): a gun there
        /// fires only once the gate has fallen, so it is insurance, not the defence.
        /// </summary>
        public const float BehindRankWeight = 0.25f;

        internal struct Sample
        {
            public float X;
            public float Y;
            public float Weight;
            public bool Bunched;

            /// <summary>Past the defence gate along its road: not walked while that gate stands.</summary>
            public bool Behind;
        }

        private readonly List<Sample> _ground = new List<Sample>();
        private readonly List<Sample> _air = new List<Sample>();
        private readonly List<RoadInput> _roads = new List<RoadInput>();

        /// <summary>
        /// One defence front of a map whose roads each carry gates of their own and share none (round 88j, forward defence):
        /// the first gate of the road's group, the roads that walk through it, and the share of the walkers it gets. A gun's
        /// cover, the queue it guards and the siege at the gate are all reckoned per front, so a defence is as strong as
        /// its weakest front and not as the sum of its guns.
        /// </summary>
        public sealed class Front
        {
            public int Index;
            public Cell Gate;

            /// <summary>Gates of the front's group, the first included.</summary>
            public int Gates = 1;

            /// <summary>Share of the level's walkers this front gets (equal shares unless the waves say otherwise).</summary>
            public float Share = 1f;

            public readonly List<int> Paths = new List<int>();

            /// <summary>C2-F6: the nests (numbered from 1) whose creatures this front holds: a sinkhole front's; empty on a road's.</summary>
            public readonly List<int> Nests = new List<int>();
            internal readonly List<Sample> Ground = new List<Sample>();
            internal readonly List<(float X, float Y)> Queue = new List<(float X, float Y)>();
        }

        /// <summary>
        /// The fronts of a split map, the main road's first; empty on every map with a gate the roads share (or one road),
        /// where <see cref="DefenceGate"/> is the whole story.
        /// </summary>
        public readonly List<Front> Fronts = new List<Front>();

        /// <summary>True when the defence has more than one front to hold.</summary>
        public bool SplitFronts => Fronts.Count > 1;

        // Batch C2-L2: the element and the opening wave of every nest, in the level's order; empty on a map without sinkholes.
        private readonly List<int> _nestElements = new List<int>();
        private readonly List<int> _nestOpens = new List<int>();

        /// <summary>
        /// True on a map whose nests the model knows one by one (<see cref="SetNests"/>): a map with sinkholes, where the
        /// nest a drawn creature comes up from decides the front that holds it.
        /// </summary>
        public bool KnowsNests => _nestElements.Count > 0;

        /// <summary>The level's nests in its own order: each one's element number and the wave it opens on (0 or 1 = from the start).</summary>
        public void SetNests(IReadOnlyList<int> elements, IReadOnlyList<int> opensAtWave)
        {
            _nestElements.Clear();
            _nestOpens.Clear();
            _nestElements.AddRange(elements);
            _nestOpens.AddRange(opensAtWave);
        }

        /// <summary>
        /// The nests (numbered from 1) the game draws a creature of this element from on this wave
        /// (Game.Levels.NestAssignment.Draw): those of its element that are open; a wave number of 0 counts every nest as
        /// open. Empty when the map's nests are not known or none may send it.
        /// </summary>
        public List<int> NestsDrawnFor(int element, int waveNumber)
        {
            var nests = new List<int>();
            for (int n = 0; n < _nestElements.Count; n++)
            {
                if (_nestElements[n] == element && (waveNumber <= 0 || waveNumber >= _nestOpens[n]))
                {
                    nests.Add(n + 1);
                }
            }

            return nests;
        }

        /// <summary>One road or flight path in walking order, for the route-sampled kill model (round 27).</summary>
        public sealed class Route
        {
            public int PathIndex;
            public readonly List<Cell> Cells = new List<Cell>();

            /// <summary>Index of the cell the defence gate stands on along this route, or -1 when the route does not pass it (all approach).</summary>
            public int GateIndex = -1;

            /// <summary>The last index walked while the defence gate stands (the gate's own cell, or the end of a route without one).</summary>
            public int ApproachEnd => GateIndex >= 0 ? GateIndex : Cells.Count - 1;
        }

        /// <summary>The walking routes (the main road first) and the flight routes, cell by cell in travel order.</summary>
        public readonly List<Route> GroundRoutes = new List<Route>();
        public readonly List<Route> AirRoutes = new List<Route>();
        private readonly Dictionary<(long, int, int), int[]> _inReach = new Dictionary<(long, int, int), int[]>();

        public readonly List<Cell> Gates = new List<Cell>();
        public readonly List<Cell> Spots = new List<Cell>();
        public readonly List<Cell> MainRoad = new List<Cell>();

        // Per-spot reach multipliers from the map (a raised platform, say): the data hook every lens and the plan search respect.
        private readonly Dictionary<long, float> _spotRange = new Dictionary<long, float>();
        private readonly Dictionary<(long, int), SpotCover> _covers = new Dictionary<(long, int), SpotCover>();

        // The doorstep once, for every cover computed (the roads are fixed once the geometry is built).
        private List<Cell> _doorCells;
        private List<(float X, float Y)> _queuePoints;

        /// <summary>The first gate every walker passes (the hero's post and the ledger's kill point), or null.</summary>
        public Cell? DefenceGate;

        /// <summary>World units per cell: ranges are in world units, routes in cells.</summary>
        public float CellSize = 1f;

        /// <summary>Walking route cells, weighted by the share of the walkers that pass them (one per cell).</summary>
        public int GroundSamples => _ground.Count;

        public static LevelGeometry Build(IReadOnlyList<RoadInput> roads, IReadOnlyList<RoadInput> flights, IReadOnlyList<Cell> gates, Cell? defenceGate, IReadOnlyList<Cell> spots, float cellSize)
        {
            var geometry = new LevelGeometry { CellSize = cellSize <= 0f ? 1f : cellSize };
            geometry.Gates.AddRange(gates);
            geometry.Spots.AddRange(spots);
            geometry.DefenceGate = defenceGate;
            if (roads.Count > 0)
            {
                geometry.MainRoad.AddRange(LevelShape.Expand(roads[0].Waypoints));
            }

            geometry._roads.AddRange(roads);
            SampleRoutes(roads, gates, _ => defenceGate, null, geometry._ground);
            SampleRoutes(flights, new List<Cell>(), _ => null, null, geometry._air);
            foreach (RoadInput road in roads)
            {
                var route = new Route { PathIndex = road.PathIndex };
                route.Cells.AddRange(LevelShape.Expand(road.Waypoints));
                route.GateIndex = GateIndex(route.Cells, defenceGate);
                geometry.GroundRoutes.Add(route);
            }

            foreach (RoadInput flight in flights)
            {
                var route = new Route { PathIndex = flight.PathIndex };
                route.Cells.AddRange(LevelShape.Expand(flight.Waypoints));
                geometry.AirRoutes.Add(route);
            }

            return geometry;
        }

        /// <summary>
        /// Makes the map a split one (round 88j): each entry is a front's first gate, the number of gates in its group and
        /// the path indices of its roads. Every road then stops at its own front's gate, the ground cover is sampled again
        /// with each road's own gate, and the queue of every front counts as a queue. Fewer than two fronts changes nothing.
        /// </summary>
        public void SetFronts(IReadOnlyList<(Cell Gate, int Gates, int[] Paths)> fronts)
        {
            Fronts.Clear();
            if (fronts == null || fronts.Count < 2)
            {
                return;
            }

            for (int f = 0; f < fronts.Count; f++)
            {
                var front = new Front { Index = f, Gate = fronts[f].Gate, Gates = Math.Max(1, fronts[f].Gates), Share = 1f / fronts.Count };
                front.Paths.AddRange(fronts[f].Paths);
                Fronts.Add(front);
            }

            var weights = new float[_roads.Count];
            for (int r = 0; r < _roads.Count; r++)
            {
                Front front = Fronts[FrontOfPath(_roads[r].PathIndex)];
                weights[r] = front.Share / Math.Max(1, front.Paths.Count);
            }

            foreach (Route route in GroundRoutes)
            {
                route.GateIndex = GateIndex(route.Cells, Fronts[FrontOfPath(route.PathIndex)].Gate);
            }

            _ground.Clear();
            SampleRoutes(_roads, Gates, r => Fronts[FrontOfPath(_roads[r].PathIndex)].Gate, weights, _ground);
            foreach (Front front in Fronts)
            {
                var own = new List<RoadInput>();
                foreach (RoadInput road in _roads)
                {
                    if (front.Paths.Contains(road.PathIndex))
                    {
                        own.Add(road);
                    }
                }

                SampleRoutes(own, Gates, _ => front.Gate, null, front.Ground);
                if (own.Count > 0)
                {
                    front.Queue.AddRange(QueuePointsOn(LevelShape.Expand(own[0].Waypoints), front.Gate, CellSize));
                }
            }

            _covers.Clear();
            _typical.Clear();
            _inReach.Clear();
            _queuePoints = null;
        }

        /// <summary>
        /// C2-F6: adds a front per sinkhole front with a gate ahead (<see cref="FrontLedger.SinkholeFronts"/>): its ground is
        /// the main road from where its creatures join it to the base, its queue the one before its gate. On a map of one
        /// defence front the roads become front 0 first, with the ground and the queue the pooled model already has, so a
        /// gun is weighed against every front it covers. Every front then gets an equal share.
        /// </summary>
        /// <param name="sinkholes">The map's sinkhole fronts.</param>
        /// <param name="nestNumbers">The level's number (from 1) of each sinkhole the fronts index.</param>
        public void AddSinkholeFronts(IReadOnlyList<SinkholeFront> sinkholes, IReadOnlyList<int> nestNumbers)
        {
            bool any = false;
            foreach (SinkholeFront sinkhole in sinkholes)
            {
                any |= sinkhole.Gate.HasValue;
            }

            if (!any || MainRoad.Count == 0 || (Fronts.Count == 0 && !DefenceGate.HasValue))
            {
                return;
            }

            if (Fronts.Count == 0)
            {
                var roads = new Front { Index = 0, Gate = DefenceGate.Value, Gates = Math.Max(1, Gates.Count) };
                foreach (RoadInput road in _roads)
                {
                    roads.Paths.Add(road.PathIndex);
                }

                roads.Ground.AddRange(_ground);
                roads.Queue.AddRange(QueuePoints());
                Fronts.Add(roads);
            }

            foreach (SinkholeFront sinkhole in sinkholes)
            {
                if (!sinkhole.Gate.HasValue)
                {
                    continue;
                }

                var front = new Front { Index = Fronts.Count, Gate = sinkhole.Gate.Value, Gates = Math.Max(1, sinkhole.GatesAhead) };
                foreach (int index in sinkhole.Sinkholes)
                {
                    front.Nests.Add(nestNumbers[index]);
                }

                List<Cell> stretch = MainRoad.GetRange(sinkhole.Join, MainRoad.Count - sinkhole.Join);
                var lane = new RoadInput { PathIndex = -1 - front.Index, Waypoints = stretch.ToArray() };
                SampleRoutes(new[] { lane }, Gates, _ => front.Gate, null, front.Ground);
                front.Queue.AddRange(QueuePointsOn(stretch, front.Gate, CellSize));
                Fronts.Add(front);
            }

            foreach (Front front in Fronts)
            {
                front.Share = 1f / Fronts.Count;
            }

            _covers.Clear();
            _typical.Clear();
            _inReach.Clear();
            _queuePoints = null;
        }

        /// <summary>The front that holds a nest's creatures (numbered from 1): a sinkhole's own, else the main road's.</summary>
        public int FrontOfNest(int nestNumber)
        {
            for (int f = 0; f < Fronts.Count; f++)
            {
                if (Fronts[f].Nests.Contains(nestNumber))
                {
                    return f;
                }
            }

            return 0;
        }

        /// <summary>The front a ground path belongs to: the one that lists it, else the main road's (a nest or an entrance joins that road).</summary>
        public int FrontOfPath(int pathIndex)
        {
            for (int f = 0; f < Fronts.Count; f++)
            {
                if (Fronts[f].Paths.Contains(pathIndex))
                {
                    return f;
                }
            }

            return 0;
        }

        /// <summary>
        /// What a spot is worth to one front for a gun of this reach, by the ranking's own measure: the front's road in
        /// reach before its gate, a quarter of the road behind it, and the queue. Zero when the gun touches none of it.
        /// </summary>
        public float FrontScore(Cell spot, float reach, int front, bool bunch)
        {
            float cells = ReachAt(spot, reach) / CellSize;
            float radius = cells * cells;
            float approach = 0f;
            float behind = 0f;
            float bunched = 0f;
            foreach (Sample sample in Fronts[front].Ground)
            {
                if (Distance(spot, sample) <= radius)
                {
                    approach += sample.Behind ? 0f : sample.Weight;
                    behind += sample.Behind ? sample.Weight : 0f;
                    bunched += sample.Bunched ? sample.Weight : 0f;
                }
            }

            float pass = approach + behind;
            float ground = approach + behind * BehindRankWeight;
            return ground * (bunch && pass > 0f ? 1f + bunched / pass : 1f) + (ReachesQueue(spot, radius, Fronts[front].Queue) ? QueueCells : 0f);
        }

        /// <summary>True when a gun at the spot guards the queue of this front.</summary>
        public bool GuardsQueue(Cell spot, float reach, int front)
        {
            float cells = ReachAt(spot, reach) / CellSize;
            return ReachesQueue(spot, cells * cells, Fronts[front].Queue);
        }

        /// <summary>
        /// How a gun's fire divides over the fronts from a spot: in proportion to what the spot is worth to each
        /// (<see cref="FrontScore"/>); all zero for a gun that touches no front. Sums to one otherwise.
        /// </summary>
        public float[] FrontWeights(Cell spot, float reach)
        {
            var weights = new float[Fronts.Count];
            float sum = 0f;
            for (int f = 0; f < Fronts.Count; f++)
            {
                weights[f] = FrontScore(spot, reach, f, false);
                sum += weights[f];
            }

            for (int f = 0; f < Fronts.Count && sum > 0f; f++)
            {
                weights[f] /= sum;
            }

            return weights;
        }

        /// <summary>The walking route creatures of a path take: the route with that path index, else the main road.</summary>
        public Route GroundRouteFor(int pathIndex) => RouteFor(GroundRoutes, pathIndex);

        public Route AirRouteFor(int pathIndex) => RouteFor(AirRoutes, pathIndex);

        private static Route RouteFor(List<Route> routes, int pathIndex)
        {
            foreach (Route route in routes)
            {
                if (route.PathIndex == pathIndex)
                {
                    return route;
                }
            }

            return routes.Count > 0 ? routes[0] : null;
        }

        /// <summary>The indices of a route's cells within a tower's reach from a spot, in travel order (cached per spot, reach and route).</summary>
        public int[] InReach(Cell spot, float reach, Route route)
        {
            int routeIndex = GroundRoutes.IndexOf(route);
            routeIndex = routeIndex >= 0 ? routeIndex : GroundRoutes.Count + AirRoutes.IndexOf(route);
            (long, int, int) key = (Key(spot), (int)Math.Round(reach * 1000f), routeIndex);
            if (_inReach.TryGetValue(key, out int[] known))
            {
                return known;
            }

            float cells = ReachAt(spot, reach) / CellSize;
            float radius = cells * cells;
            var hits = new List<int>();
            for (int i = 0; i < route.Cells.Count; i++)
            {
                if (Distance(spot, route.Cells[i]) <= radius)
                {
                    hits.Add(i);
                }
            }

            int[] result = hits.ToArray();
            _inReach[key] = result;
            return result;
        }

        /// <summary>A spot's own reach multiplier (1 for plain ground); set by the game side from the map's terrain.</summary>
        public void SetSpotRange(Cell spot, float multiplier) => _spotRange[Key(spot)] = multiplier;

        public float SpotRange(Cell spot) => _spotRange.TryGetValue(Key(spot), out float m) ? m : 1f;

        /// <summary>A tower's reach from a spot: its range times the spot's multiplier.</summary>
        public float ReachAt(Cell spot, float range) => range * SpotRange(spot);

        /// <summary>What a tower with this range (world units) covers from a spot.</summary>
        public SpotCover CoverAt(Cell spot, float reach)
        {
            (long, int) key = (Key(spot), (int)Math.Round(reach * 1000f));
            if (_covers.TryGetValue(key, out SpotCover known))
            {
                return known;
            }

            SpotCover cover = Compute(spot, reach);
            _covers[key] = cover;
            return cover;
        }

        private SpotCover Compute(Cell spot, float reach)
        {
            float cells = ReachAt(spot, reach) / CellSize;
            float radius = cells * cells;
            var cover = new SpotCover { Spot = spot };
            float bunched = 0f;
            foreach (Sample sample in _ground)
            {
                if (Distance(spot, sample) <= radius)
                {
                    cover.GroundPass += sample.Weight;
                    cover.ApproachPass += sample.Behind ? 0f : sample.Weight;
                    cover.BehindPass += sample.Behind ? sample.Weight : 0f;
                    bunched += sample.Bunched ? sample.Weight : 0f;
                }
            }

            foreach (Sample sample in _air)
            {
                if (Distance(spot, sample) <= radius)
                {
                    cover.AirPass += sample.Weight;
                }
            }

            cover.Bunch = cover.GroundPass > 0f ? bunched / cover.GroundPass : 0f;
            cover.Gate = ReachesQueue(spot, radius);
            _doorCells ??= Doorstep();
            foreach (Cell door in _doorCells)
            {
                cover.Base |= Distance(spot, door) <= radius;
            }

            return cover;
        }

        private readonly Dictionary<(int, bool, bool, int), SpotCover> _typical = new Dictionary<(int, bool, bool, int), SpotCover>();

        /// <summary>
        /// What a competent player's tower of this reach covers: the mean cover of the best <paramref name="count"/> spots for it
        /// (round 22). The spotless ledger (solver, bands) buys from these instead of an ideal spot, so it reckons with the same
        /// placement the calibration was fitted on; the gate counts when most of those spots reach the queue.
        /// </summary>
        public SpotCover TypicalCover(float reach, bool air, bool bunch, int count)
        {
            (int, bool, bool, int) key = ((int)Math.Round(reach * 1000f), air, bunch, count);
            if (_typical.TryGetValue(key, out SpotCover known))
            {
                return known;
            }

            List<Cell> ranked = Rank(reach, air, bunch);
            int n = Math.Min(count, ranked.Count);
            if (n == 0)
            {
                return SpotCover.Ideal(reach);
            }

            var mean = new SpotCover();
            int gates = 0;
            int bases = 0;
            for (int i = 0; i < n; i++)
            {
                SpotCover cover = CoverAt(ranked[i], reach);
                mean.GroundPass += cover.GroundPass / n;
                mean.ApproachPass += cover.ApproachPass / n;
                mean.BehindPass += cover.BehindPass / n;
                mean.AirPass += cover.AirPass / n;
                mean.Bunch += cover.Bunch / n;
                gates += cover.Gate ? 1 : 0;
                bases += cover.Base ? 1 : 0;
            }

            mean.Gate = gates * 2 >= n;
            mean.Base = bases * 2 >= n;
            _typical[key] = mean;
            return mean;
        }

        /// <summary>The spots ranked for a tower of this reach: most weighted route in reach first (air guns by flight route).</summary>
        public List<Cell> Rank(float reach, bool air, bool bunch)
        {
            if (!air && SplitFronts)
            {
                return RankWoven(reach, bunch);
            }

            var scored = new List<(Cell Cell, float Score)>();
            foreach (Cell spot in Spots)
            {
                SpotCover cover = CoverAt(spot, reach);
                // Round 31: the approach and the queue are the defence while the gate holds; the road behind it counts for little.
                float ground = cover.ApproachPass + cover.BehindPass * BehindRankWeight;
                float score = air ? cover.AirPass : ground * (bunch ? 1f + cover.Bunch : 1f) + (cover.Gate ? QueueCells : 0f);
                scored.Add((spot, score));
            }

            // A stable order: equal scores keep the spot list's order (nearest the gate first on the game side).
            for (int i = 1; i < scored.Count; i++)
            {
                (Cell Cell, float Score) item = scored[i];
                int j = i - 1;
                while (j >= 0 && scored[j].Score < item.Score)
                {
                    scored[j + 1] = scored[j];
                    j--;
                }

                scored[j + 1] = item;
            }

            var result = new List<Cell>(scored.Count);
            foreach ((Cell cell, float _) in scored)
            {
                result.Add(cell);
            }

            return result;
        }

        /// <summary>How far into a road its entrance reaches, in gun ranges: a battery there meets the crowd before it spreads.</summary>
        private const float EntranceReaches = 2f;

        /// <summary>
        /// The best spots at the mouth of every ground road, best first: the ones with the most of the road's first stretch
        /// in reach. Measured on The Cinder Matriarch: a player's two batteries there stopped creatures of twice the
        /// health within a twentieth of the road, while the plans ranked on the whole road all stood at the gates and fell.
        /// </summary>
        public List<List<Cell>> EntranceSpots(float reach, int perRoad)
        {
            int stretch = (int)Math.Ceiling(EntranceReaches * reach / CellSize);
            var mouths = new HashSet<long>();
            var lists = new List<List<Cell>>();
            foreach (Route route in GroundRoutes)
            {
                if (route.Cells.Count <= stretch || !mouths.Add(Key(route.Cells[0])))
                {
                    continue;
                }

                var scored = new List<(Cell Cell, float Score)>();
                foreach (Cell spot in Spots)
                {
                    int held = 0;
                    foreach (int index in InReach(spot, reach, route))
                    {
                        held += index < stretch ? 1 : 0;
                    }

                    if (held > 0)
                    {
                        scored.Add((spot, held));
                    }
                }

                SortByScore(scored);
                lists.Add(scored.GetRange(0, Math.Min(perRoad, scored.Count)).ConvertAll(s => s.Cell));
            }

            return lists;
        }

        /// <summary>
        /// Round 88k: on a split map a front's ranking starts at its gate, so a spot that guards the queue ranks before
        /// every spot that does not. Measured on Shard Ridge: ranked on road in reach alone, the search stood the main
        /// front's guns in a bend of the approach (three passes, no gate), the Brood Mother stood at the first gate
        /// with no gun on her, her brood gathered there unshot (54 creatures) and took the three gates and the base at
        /// once, on every difficulty. A gate holds what the guns round it can shoot.
        /// </summary>
        public const float QueueFirst = 1000f;

        // A split map's ranking (round 88j): each front ranks the spots by what they are worth to it, and the lists are
        // woven in proportion to the fronts' shares of the walkers, so the first guns of any build order stand on both
        // fronts. Spots that are worth nothing to any front come last, in the spot list's order.
        private List<Cell> RankWoven(float reach, bool bunch)
        {
            var lists = new List<List<Cell>>();
            for (int f = 0; f < Fronts.Count; f++)
            {
                var scored = new List<(Cell Cell, float Score)>();
                foreach (Cell spot in Spots)
                {
                    float score = FrontScore(spot, reach, f, bunch);
                    if (score > 0f)
                    {
                        scored.Add((spot, score + (GuardsQueue(spot, reach, f) ? QueueFirst : 0f)));
                    }
                }

                SortByScore(scored);
                var list = new List<Cell>(scored.Count);
                foreach ((Cell cell, float _) in scored)
                {
                    list.Add(cell);
                }

                lists.Add(list);
            }

            var result = new List<Cell>(Spots.Count);
            var used = new HashSet<long>();
            var next = new int[Fronts.Count];
            var taken = new int[Fronts.Count];
            while (true)
            {
                int pick = -1;
                float least = float.MaxValue;
                for (int f = 0; f < Fronts.Count; f++)
                {
                    while (next[f] < lists[f].Count && used.Contains(Key(lists[f][next[f]])))
                    {
                        next[f]++;
                    }

                    float turn = (taken[f] + 1) / Math.Max(0.01f, Fronts[f].Share);
                    if (next[f] < lists[f].Count && turn < least)
                    {
                        least = turn;
                        pick = f;
                    }
                }

                if (pick < 0)
                {
                    break;
                }

                Cell cell = lists[pick][next[pick]++];
                used.Add(Key(cell));
                taken[pick]++;
                result.Add(cell);
            }

            foreach (Cell spot in Spots)
            {
                if (used.Add(Key(spot)))
                {
                    result.Add(spot);
                }
            }

            return result;
        }

        // A stable order, best first: equal scores keep the order they came in.
        private static void SortByScore(List<(Cell Cell, float Score)> scored)
        {
            for (int i = 1; i < scored.Count; i++)
            {
                (Cell Cell, float Score) item = scored[i];
                int j = i - 1;
                while (j >= 0 && scored[j].Score < item.Score)
                {
                    scored[j + 1] = scored[j];
                    j--;
                }

                scored[j + 1] = item;
            }
        }

        /// <summary>
        /// The last cells of the main road: where walkers that got through stand and hit the base. C2-F1: on a split centre
        /// base the last cells of every road that reaches the base on its own side as well (the base has a door per road).
        /// </summary>
        public List<Cell> Doorstep()
        {
            var cells = new List<Cell>();
            foreach (Door door in Doors())
            {
                cells.AddRange(door.Cells);
            }

            return cells;
        }

        /// <summary>One door of the base: the road (path index) whose walkers stand there and its last cells.</summary>
        public sealed class Door
        {
            public int PathIndex;
            public readonly List<Cell> Cells = new List<Cell>();
        }

        private List<Door> _doors;

        /// <summary>
        /// The base's doors, the main road's first: one on every map, and on a split centre base (C2-F1) one more per road
        /// that reaches the base on its own side (<see cref="SplitBase.EndsAtBaseApart"/>, the reading <see cref="Doorstep"/>
        /// always had). Empty without a road.
        /// </summary>
        public IReadOnlyList<Door> Doors()
        {
            if (_doors != null)
            {
                return _doors;
            }

            _doors = new List<Door>();
            if (MainRoad.Count == 0)
            {
                return _doors;
            }

            var main = new Door { PathIndex = _roads[0].PathIndex };
            for (int k = 1; k <= DoorstepCells && MainRoad.Count - k >= 0; k++)
            {
                main.Cells.Add(MainRoad[MainRoad.Count - k]);
            }

            _doors.Add(main);
            for (int r = 1; r < _roads.Count; r++)
            {
                List<Cell> walk = LevelShape.Expand(_roads[r].Waypoints);
                if (SplitBase.EndsAtBaseApart(MainRoad, _roads[0].Waypoints, walk, _roads[r].Waypoints))
                {
                    var door = new Door { PathIndex = _roads[r].PathIndex };
                    for (int k = 1; k <= DoorstepCells && walk.Count - k >= 0; k++)
                    {
                        door.Cells.Add(walk[walk.Count - k]);
                    }

                    _doors.Add(door);
                }
            }

            return _doors;
        }

        /// <summary>True on a split centre base: the base has more than one door (every other map reads false).</summary>
        public bool IsSplitBase => Doors().Count > 1;

        /// <summary>True when a gun of this reach at the spot covers a cell of the door.</summary>
        public bool ReachesDoor(Cell spot, float reach, Door door)
        {
            foreach (Cell cell in door.Cells)
            {
                if (Reaches(spot, reach, cell))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Road cells of the main road within a few cells before the defence gate (the queue), nearest the gate first.</summary>
        public List<Cell> QueueCellsBeforeGate(int count)
        {
            var cells = new List<Cell>();
            if (!DefenceGate.HasValue || MainRoad.Count == 0)
            {
                return cells;
            }

            int at = 0;
            for (int i = 1; i < MainRoad.Count; i++)
            {
                at = Distance(MainRoad[i], DefenceGate.Value) < Distance(MainRoad[at], DefenceGate.Value) ? i : at;
            }

            for (int k = 2; k <= count + 1 && at - k >= 0; k++)
            {
                cells.Add(MainRoad[at - k]);
            }

            return cells;
        }

        /// <summary>
        /// The points before the defence gate where the walkers it holds stand (round 31): the stop point
        /// <see cref="StandDistance"/> world units back along the main road, and the road cell behind it where the queue
        /// bunches. Empty without a defence gate on the main road.
        /// </summary>
        public IReadOnlyList<(float X, float Y)> QueuePoints()
        {
            if (_queuePoints != null)
            {
                return _queuePoints;
            }

            _queuePoints = new List<(float X, float Y)>();
            if (SplitFronts)
            {
                // Every front holds a queue of its own.
                foreach (Front front in Fronts)
                {
                    _queuePoints.AddRange(front.Queue);
                }

                return _queuePoints;
            }

            if (DefenceGate.HasValue)
            {
                _queuePoints.AddRange(QueuePointsOn(MainRoad, DefenceGate.Value, CellSize));
            }

            return _queuePoints;
        }

        // The stop point before a gate on a road and the road cell behind it; empty when the road does not pass the gate.
        private static List<(float X, float Y)> QueuePointsOn(List<Cell> road, Cell gate, float cellSize)
        {
            var points = new List<(float X, float Y)>();
            if (road.Count < 2)
            {
                return points;
            }

            int at = 0;
            for (int i = 1; i < road.Count; i++)
            {
                at = Distance(road[i], gate) < Distance(road[at], gate) ? i : at;
            }

            if (Distance(road[at], gate) > QueueCells * QueueCells)
            {
                return points;
            }

            float back = StandDistance / cellSize;
            int whole = Math.Max(0, Math.Min(at, (int)Math.Floor(back)));
            Cell near = road[at - whole];
            Cell far = road[Math.Max(0, at - whole - 1)];
            float frac = at - whole - 1 >= 0 ? back - whole : 0f;
            points.Add((near.X + (far.X - near.X) * frac, near.Y + (far.Y - near.Y) * frac));
            if (at - whole - 1 >= 0)
            {
                points.Add((far.X, far.Y));
            }

            return points;
        }

        // True when a gun at the spot with this squared reach (in cells) covers a point where the held walkers stand.
        private bool ReachesQueue(Cell spot, float radius) => ReachesQueue(spot, radius, QueuePoints());

        private static bool ReachesQueue(Cell spot, float radius, IReadOnlyList<(float X, float Y)> points)
        {
            foreach ((float x, float y) in points)
            {
                float dx = spot.X - x;
                float dy = spot.Y - y;
                if (dx * dx + dy * dy <= radius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a tower at a spot with this reach covers a road cell (a slow field there multiplies its damage).</summary>
        public bool Reaches(Cell spot, float reach, Cell road)
        {
            float cells = ReachAt(spot, reach) / CellSize;
            return Distance(spot, road) <= cells * cells;
        }

        // gateOf gives each road (by its index in the list) the gate that holds its walkers; weights the share of the walkers
        // each road carries (null: equal shares).
        private static void SampleRoutes(IReadOnlyList<RoadInput> roads, IReadOnlyList<Cell> gates, Func<int, Cell?> gateOf, float[] weights, List<Sample> output)
        {
            if (roads.Count == 0)
            {
                return;
            }

            // How many lanes walk each cell: the trunk every lane shares weighs as the whole crowd, a lane of its own as its share.
            var lanes = new Dictionary<long, float>();
            var expanded = new List<List<Cell>>();
            for (int r = 0; r < roads.Count; r++)
            {
                List<Cell> cells = LevelShape.Expand(roads[r].Waypoints);
                expanded.Add(cells);
                float weight = weights != null ? weights[r] : 1f;
                var seen = new HashSet<long>();
                foreach (Cell cell in cells)
                {
                    long key = Key(cell);
                    if (seen.Add(key))
                    {
                        lanes[key] = (lanes.TryGetValue(key, out float n) ? n : 0f) + weight;
                    }
                }
            }

            var done = new HashSet<long>();
            for (int r = 0; r < roads.Count; r++)
            {
                List<Cell> cells = expanded[r];
                int gateAt = GateIndex(cells, gateOf(r));
                for (int i = 0; i < cells.Count; i++)
                {
                    Cell cell = cells[i];
                    if (!done.Add(Key(cell)))
                    {
                        continue;
                    }

                    output.Add(new Sample
                    {
                        X = cell.X,
                        Y = cell.Y,
                        Weight = weights != null ? lanes[Key(cell)] : lanes[Key(cell)] / roads.Count,
                        Bunched = NearGate(cell, gates) || NearBend(roads[r].Waypoints, cell),
                        Behind = gateAt >= 0 && i > gateAt,
                    });
                }
            }
        }

        // The index of the road cell the defence gate stands on (the nearest within a cell), or -1 when the road does not pass it:
        // a lane that joins the trunk behind the gate, or a level without one.
        private static int GateIndex(List<Cell> cells, Cell? defenceGate)
        {
            if (!defenceGate.HasValue)
            {
                return -1;
            }

            int at = -1;
            float best = float.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                float distance = Distance(cells[i], defenceGate.Value);
                if (distance < best)
                {
                    best = distance;
                    at = i;
                }
            }

            return best <= QueueCells * QueueCells ? at : -1;
        }

        private static bool NearGate(Cell cell, IReadOnlyList<Cell> gates)
        {
            foreach (Cell gate in gates)
            {
                if (Distance(cell, gate) <= QueueCells * QueueCells)
                {
                    return true;
                }
            }

            return false;
        }

        // Within reach of a corner sharper than BendCos: walkers bunch on the inside of a turn.
        private static bool NearBend(Cell[] waypoints, Cell cell)
        {
            for (int i = 1; i + 1 < waypoints.Length; i++)
            {
                float ix = waypoints[i].X - waypoints[i - 1].X;
                float iy = waypoints[i].Y - waypoints[i - 1].Y;
                float ox = waypoints[i + 1].X - waypoints[i].X;
                float oy = waypoints[i + 1].Y - waypoints[i].Y;
                float li = (float)Math.Sqrt(ix * ix + iy * iy);
                float lo = (float)Math.Sqrt(ox * ox + oy * oy);
                if (li <= 0f || lo <= 0f)
                {
                    continue;
                }

                float cos = (ix * ox + iy * oy) / (li * lo);
                if (cos < BendCos && Distance(cell, waypoints[i]) <= BendReachCells * BendReachCells)
                {
                    return true;
                }
            }

            return false;
        }

        private static float Distance(Cell a, Sample b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        private static float Distance(Cell a, Cell b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        private static long Key(Cell cell) => ((long)cell.X << 32) ^ (uint)cell.Y;
    }
}
