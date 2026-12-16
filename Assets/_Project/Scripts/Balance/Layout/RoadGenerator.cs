using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// Lays out a map from a <see cref="LayoutSpec"/>: the template's leg skeleton with lengths, turn columns and the entry
    /// side jittered by the seed and the attempt, an optional second road joining the last leg at a junction waypoint, gates
    /// spread along the walk, the two flight routes, nests and terrain. Parallel legs keep exactly the build rows the wide
    /// road needs: a U-turn to the right (clockwise) has its second rows facing each other, so it needs two more rows than a
    /// turn to the left. Whether a layout is good enough is for <see cref="LayoutChecks"/> to say; the caller tries attempts
    /// in a fixed order and keeps the first that passes, so the result is deterministic.
    /// </summary>
    public static class RoadGenerator
    {
        /// <summary>Attempts the generator is given per level before the level fails.</summary>
        public const int Attempts = 24;

        /// <summary>Free build rows between two road corridors that run side by side.</summary>
        public const int MinBuildRows = 2;

        private const int EdgeMargin = 1;
        private const int SideRoadRow = 2;
        private const int MaxExtraGap = 3;
        private const int TurnInset = 4;
        private const int HookEntryMin = 3;
        private const int HookFinalRun = 8;
        private const int HookEndJitter = 2;
        private const int ForkJoinMin = 4;
        private const int ForkJoinMax = 8;
        private const int LateJoinMin = 9;
        private const int LateJoinMax = 12;
        private const int JoinClearance = 3;
        private const int JunctionBaseClearance = 6;
        private const int PlazaDepth = 2;
        private const int PlazaOverhang = 2;

        private const int GateCornerClearance = 3;
        private const int GateSpacing = 6;
        private const int LastGateMin = 5;
        private const int LastGateMax = 7;
        private const int JunctionGateMin = 4;
        private const int JunctionGateMax = 7;

        /// <summary>Walk cells downstream of a junction within which a gate still covers both roads from one screen.</summary>
        public const int JunctionGateReach = 10;
        private const int GateJitter = 2;

        private const int NestRoadMin = 3;
        private const int NestRoadMax = 5;
        private const double NestEarliest = 0.06;
        private const double NestLatest = 0.5;
        private const int NestBaseClearance = 8;
        private const int NestSpacing = 5;
        private const double NestPondMin = 1.6;
        private const double NestPondMax = 2.2;

        private const int TerrainTries = 80;
        private const double BlobMin = 1.5;
        private const double BlobMax = 3.0;
        private const int BlobLobes = 8;
        private const double LobeMin = 0.75;
        private const double LobeMax = 1.25;
        private const int LiquidRoadClearance = 2;
        private const int RaisedRoadClearance = 1;

        /// <summary>Cells beside the opening legs (<see cref="LayoutSpec.OpeningClearShare"/>) kept free of terrain: a tower's usual reach.</summary>
        public const int OpeningClearance = 4;
        private const int LiquidGateClearance = 3;
        private const int BaseClearance = 4;
        private const int AirJitter = 3;

        // Round 88i: the sand flats of a closed approach keep this far from the base. One flat is one surface, and no
        // decoration's bounds may reach into the base's footprint (DecorClearanceTests), so a flat ends well short of it.
        private const int ApproachSandBaseClearance = 9;

        public static RoadLayout Build(LayoutSpec spec, int attempt)
        {
            var random = new LayoutRandom(spec.Key, spec.Seed, attempt);
            var layout = new RoadLayout { Key = spec.Key, Attempt = attempt, Width = spec.Width, Height = spec.Height, RoadWidth = Math.Max(1, spec.RoadWidth) };
            if (spec.Forward != null)
            {
                return BuildForward(layout, spec, random);
            }

            string problem;
            List<Cell> road = spec.Template == RoadTemplate.Hook ? Hook(spec, random, out problem) : Serpentine(spec, random, spec.HasSecondRoad, out problem);
            if (road == null)
            {
                layout.Problem = problem;
                return layout;
            }

            layout.Road = road.ToArray();
            if (spec.HasSecondRoad)
            {
                AddSecondRoad(layout, spec, random);
            }

            AddAirRoutes(layout, random);
            PlaceGates(layout, spec, random);
            var field = new Field(layout);
            PlaceSinkholes(layout, spec, field);
            PlaceNests(layout, spec, random, field);
            PlaceTerrain(layout, spec, random, field);
            return layout;
        }

        /// <summary>Waypoint distance between two parallel legs joined by a U-turn, so the build rows between them stay free.</summary>
        public static int UTurnGap(bool clockwise, int roadWidth) => MinBuildRows + 1 + (clockwise ? 2 * (Math.Max(1, roadWidth) - 1) : 0);

        // ---- roads ---------------------------------------------------------------------------------------------------

        private static List<Cell> Serpentine(LayoutSpec spec, LayoutRandom random, bool sideRoad, out string problem)
        {
            int width = Math.Max(1, spec.RoadWidth);
            int legs = spec.Legs < 3 ? 3 : spec.Legs % 2 == 0 ? spec.Legs + 1 : spec.Legs;
            bool up = !sideRoad && random.Chance(0.5);
            var vertical = new Cell(0, up ? 1 : -1);
            var gaps = new int[legs - 1];
            int span = 0;
            for (int k = 0; k < gaps.Length; k++)
            {
                var along = new Cell(k % 2 == 0 ? 1 : -1, 0);
                gaps[k] = UTurnGap(LayoutGeometry.IsClockwise(along, vertical), width);
                span += gaps[k];
            }

            // The first and the last leg run east, with their extra rows to the south. A second road runs under the last.
            int lowest = sideRoad ? SideRoadRow + width + MinBuildRows : EdgeMargin + width - 1;
            int highest = spec.Height - 1 - EdgeMargin;
            int leftover = highest - lowest - span;
            if (leftover < 0)
            {
                problem = $"{legs} legs need {span + lowest + EdgeMargin + 1} rows, the grid has {spec.Height}";
                return null;
            }

            for (int k = 0; k < gaps.Length; k++)
            {
                int extra = Math.Min(leftover, random.Range(0, MaxExtraGap));
                gaps[k] += extra;
                leftover -= extra;
            }

            int margin = random.Range(0, leftover);
            int y = up ? lowest + margin : highest - margin;
            int right = spec.Width - 1 - EdgeMargin - (width - 1);
            int left = EdgeMargin + width - 1;
            var points = new List<Cell> { new Cell(0, y) };
            for (int k = 0; k < gaps.Length; k++)
            {
                int x = k % 2 == 0 ? right - random.Range(0, TurnInset) : left + random.Range(0, TurnInset);
                points.Add(new Cell(x, y));
                y += vertical.Y * gaps[k];
                points.Add(new Cell(x, y));
            }

            points.Add(new Cell(spec.Width - 1, y));
            problem = null;
            return points;
        }

        // Columns that wind down and up from west to east, entered by a short leg from the west edge; the last column turns
        // into a long run east to the base.
        private static List<Cell> Hook(LayoutSpec spec, LayoutRandom random, out string problem)
        {
            int width = Math.Max(1, spec.RoadWidth);
            int columns = Math.Max(3, spec.Legs);
            bool down = random.Chance(0.5);
            int first = down ? -1 : 1;
            var east = new Cell(1, 0);
            var gaps = new int[columns - 1];
            int span = 0;
            for (int k = 0; k < gaps.Length; k++)
            {
                var along = new Cell(0, k % 2 == 0 ? first : -first);
                gaps[k] = UTurnGap(LayoutGeometry.IsClockwise(along, east), width);
                span += gaps[k];
            }

            int x0 = HookEntryMin + random.Range(0, 2);
            int lastColumn = spec.Width - 1 - HookFinalRun;
            int leftover = lastColumn - x0 - span;
            if (leftover < 0)
            {
                problem = $"{columns} columns need {span + x0 + HookFinalRun + 1} cells across, the grid has {spec.Width}";
                return null;
            }

            // Spread the spare width evenly, so the columns cover the map instead of crowding its west side.
            int share = leftover / gaps.Length;
            for (int k = 0; k < gaps.Length; k++)
            {
                int extra = Math.Min(leftover, share + random.Range(-1, 1));
                extra = Math.Max(0, extra);
                gaps[k] += extra;
                leftover -= extra;
            }

            int high = spec.Height - 1 - EdgeMargin;
            int low = EdgeMargin + width - 1;
            if (high - low < HookEndJitter * 2 + MinBuildRows + 2)
            {
                problem = $"the grid is too low for columns ({spec.Height} rows)";
                return null;
            }

            int y = down ? high - random.Range(0, HookEndJitter) : low + random.Range(0, HookEndJitter);
            int x = x0;
            var points = new List<Cell> { new Cell(0, y), new Cell(x, y) };
            for (int k = 0; k < columns; k++)
            {
                bool goingDown = (k % 2 == 0) == down;
                y = goingDown ? low + random.Range(0, HookEndJitter) : high - random.Range(0, HookEndJitter);
                points.Add(new Cell(x, y));
                if (k < gaps.Length)
                {
                    x += gaps[k];
                    points.Add(new Cell(x, y));
                }
            }

            points.Add(new Cell(spec.Width - 1, y));
            problem = null;
            return points;
        }

        // A road from the south-west that runs east under the last leg and turns north onto it. The junction becomes a
        // waypoint of the main road, so the second road can carry on along it to the base.
        private static void AddSecondRoad(RoadLayout layout, LayoutSpec spec, LayoutRandom random)
        {
            Cell[] main = layout.Road;
            Cell end = main[main.Length - 1];
            Cell lastTurn = main[main.Length - 2];
            int joinX = spec.Template == RoadTemplate.Fork
                ? lastTurn.X + random.Range(ForkJoinMin, ForkJoinMax)
                : spec.Width - 1 - random.Range(LateJoinMin, LateJoinMax);
            joinX = Math.Max(lastTurn.X + JoinClearance, Math.Min(spec.Width - 1 - JunctionBaseClearance, joinX));
            var junction = new Cell(joinX, end.Y);

            var road = new List<Cell>(main);
            road.Insert(road.Count - 1, junction);
            layout.Road = road.ToArray();
            layout.SecondRoad = new[] { new Cell(0, SideRoadRow), new Cell(joinX, SideRoadRow), junction };

            if (spec.Plazas > 0)
            {
                AddPlaza(layout, junction);
            }
        }

        // The square sits in the elbow under the last leg, around the place the second road comes up.
        private static void AddPlaza(RoadLayout layout, Cell junction)
        {
            int joinX = junction.X;
            int width = layout.RoadWidth;
            int top = junction.Y - width;
            for (int px = joinX - PlazaOverhang; px <= joinX + width - 1 + PlazaOverhang; px++)
            {
                for (int py = top - PlazaDepth + 1; py <= top; py++)
                {
                    layout.PlazaCells.Add(new Cell(px, py));
                }
            }
        }

        // ---- forward defence (round 88i, experimental) -----------------------------------------------------------------

        // Authored roads, gates at their shares of each road's walk, and the approach closed before any nest or terrain
        // is drawn, so neither lands in it. The seed still jitters the flight routes, the nests and the terrain.
        private static RoadLayout BuildForward(RoadLayout layout, LayoutSpec spec, LayoutRandom random)
        {
            ForwardDefenceSpec forward = spec.Forward;
            if (forward.Road.Length < 2)
            {
                layout.Problem = "a forward-defence map needs an authored main road";
                return layout;
            }

            layout.Road = forward.Road;
            if (forward.SplitBase)
            {
                if (forward.Flip || forward.CentreBase || forward.SecondRoad.Length < 2)
                {
                    layout.Problem = "a map with a split centre base has a second road, is not flipped and is no centre-base map";
                    return layout;
                }

                layout.BaseEdge = BaseEdge.CentreSplit;
                if (!MeetAtBase(layout, forward))
                {
                    Cell end = SplitBase.FacingEnd(forward.Road[forward.Road.Length - 1], SplitBase.LastStep(forward.Road), layout.RoadWidth);
                    layout.Problem = $"the second road ends at {forward.SecondRoad[forward.SecondRoad.Length - 1]}, not at the base from its own side (it must end at {end}, walking against the main road)";
                    return layout;
                }
            }

            if (forward.CentreBase)
            {
                if (forward.Flip || forward.ThirdRoad.Length > 0 || forward.SecondRoad.Length < 2)
                {
                    layout.Problem = "a map with its base in the middle has a second road, is not flipped and has no third road";
                    return layout;
                }

                layout.BaseEdge = BaseEdge.Centre;
            }

            if (!forward.SplitBase && forward.SecondRoad.Length > 1 && !JoinAuthored(layout, spec))
            {
                layout.Problem = $"the second road ends at {forward.SecondRoad[forward.SecondRoad.Length - 1]}, which is not on the main road's last leg";
                return layout;
            }

            if (forward.SplitBase && SplitBase.EndsBeside(layout.Road, forward.ThirdRoad, layout.RoadWidth))
            {
                layout.ThirdRoad = forward.ThirdRoad;
            }
            else if (forward.ThirdRoad.Length > 1 && !JoinThird(layout, forward))
            {
                layout.Problem = $"the third road ends at {forward.ThirdRoad[forward.ThirdRoad.Length - 1]}, which is not on the main road's last leg (or the map is flipped or has its base in the middle)";
                return layout;
            }

            AddAirRoutes(layout, random);
            AuthorAirRoutes(layout, forward);
            AddShareGates(layout, layout.Road, forward.MainGateShares);
            if (layout.SecondRoad != null)
            {
                AddShareGates(layout, layout.SecondRoadToBase, forward.SecondGateShares);
            }

            if (layout.ThirdRoad != null)
            {
                AddShareGates(layout, layout.ThirdRoadToBase, forward.ThirdGateShares);
            }

            var field = new Field(layout);
            PlaceSinkholes(layout, spec, field);
            PlaceAuthoredNests(layout, spec, random, field);
            CloseApproach(layout, forward, field);
            FloodBetweenIslands(layout, forward, field);
            RaiseTerraces(layout, forward, field);
            RaisePlateaus(layout, forward, field);
            PourLiquids(layout, forward, field);
            CloseBareGround(layout, forward, field);
            PlaceNests(layout, spec, random, field);
            PlaceTerrain(layout, spec, random, field);
            if (forward.Flip)
            {
                LayoutFlip.Mirror(layout);
            }

            return layout;
        }

        // S5 round A, an island map: the islands' cells stay ground (no terrain, no rock), the base keeps an island of
        // cleared ground of its own, and every other cell off the road is the island liquid. The second line and the
        // spots before the base are islets in it. A gate keeps a step of ground round it, as everywhere.
        private static void FloodBetweenIslands(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            if (forward.Islands.Length < 2)
            {
                return;
            }

            var land = new HashSet<long>();
            for (int i = 0; i + 1 < forward.Islands.Length; i += 2)
            {
                Cell a = forward.Islands[i];
                Cell b = forward.Islands[i + 1];
                for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++)
                {
                    for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++)
                    {
                        var cell = new Cell(x, y);
                        if (field.Inside(cell) && field.RoadDistance(cell) > 0 && !LayoutTerrain.IsLiquid(field.Kind(cell)) && land.Add(LayoutGeometry.Key(cell)))
                        {
                            layout.Islands.Add(cell);
                            field.Reserve(cell);
                        }
                    }
                }
            }

            // An island that reaches into the closed approach is still build ground: the author drew it there.
            layout.Sealed.RemoveAll(cell => land.Contains(LayoutGeometry.Key(cell)));
            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            int liquid = LayoutTerrain.KindOf(forward.IslandLiquid);
            List<Cell> gateSpan = GateSpan(layout);
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    var cell = new Cell(x, y);
                    long key = LayoutGeometry.Key(cell);
                    bool kept = land.Contains(key) || !FarFrom(cell, layout.EmergencySpots, 1) || !FarFrom(cell, layout.SecondLine, 1);
                    if (field.RoadDistance(cell) == 0 || kept || LayoutTerrain.IsLiquid(field.Kind(cell)))
                    {
                        continue;
                    }

                    if (LayoutGeometry.Chebyshev(cell, layout.Base) <= forward.BaseIsland || !FarFrom(cell, gateSpan, LiquidGateClearance - 1))
                    {
                        if (closed.Add(key))
                        {
                            layout.Sealed.Add(cell);
                        }

                        field.Reserve(cell);
                        continue;
                    }

                    field.Set(cell, liquid);
                }
            }
        }

        // S5 round C, a terrace map: the authored strips become raised ground where the map can carry it: plain ground a
        // step off every road (the plateau's slope needs the cell between), outside the closed approach and clear of the
        // second line. The ground round a gate is reserved from the seed's patches, not from a terrace: a terrace is
        // where that gate's guns are meant to stand.
        private static void RaiseTerraces(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            for (int i = 0; i + 1 < forward.Terraces.Length; i += 2)
            {
                Cell a = forward.Terraces[i];
                Cell b = forward.Terraces[i + 1];
                for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++)
                {
                    for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++)
                    {
                        var cell = new Cell(x, y);
                        bool free = field.Inside(cell) && field.RoadDistance(cell) > RaisedRoadClearance && field.Kind(cell) == LayoutTerrain.Ground
                            && !closed.Contains(LayoutGeometry.Key(cell)) && FarFrom(cell, layout.EmergencySpots, 1) && FarFrom(cell, layout.SecondLine, 1);
                        if (free)
                        {
                            field.Set(cell, LayoutTerrain.Raised);
                            field.Reserve(cell);
                            layout.Terraces.Add(cell);
                        }
                    }
                }
            }
        }

        // S5 draft (level 14): the third road joins the main road's last leg as the second does; its junction becomes a
        // waypoint of the main road, in the order of the walk (the second road's junction may lie before or after it).
        private static bool JoinThird(RoadLayout layout, ForwardDefenceSpec forward)
        {
            if (forward.Flip || forward.CentreBase)
            {
                return false;
            }

            Cell[] side = forward.ThirdRoad;
            Cell junction = side[side.Length - 1];
            Cell[] authored = forward.Road;
            Cell lastTurn = authored[authored.Length - 2];
            Cell end = authored[authored.Length - 1];
            bool onLastLeg = junction.Y == end.Y && lastTurn.Y == end.Y && junction.X > lastTurn.X && junction.X < end.X;
            if (!onLastLeg || LayoutGeometry.IndexOf(layout.Road, junction) >= 0)
            {
                return false;
            }

            var road = new List<Cell>(layout.Road);
            int at = road.Count - 1;
            while (at > 0 && road[at - 1].Y == end.Y && road[at - 1].X > junction.X)
            {
                at--;
            }

            road.Insert(at, junction);
            layout.Road = road.ToArray();
            layout.ThirdRoad = side;
            return true;
        }

        // S5 draft (level 11): the authored blocks of raised ground, raised where a terrace would be (plain ground a step
        // off every road, outside the closed approach, clear of the second line) and asked nothing by the checks.
        private static void RaisePlateaus(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            for (int i = 0; i + 1 < forward.Plateaus.Length; i += 2)
            {
                Cell a = forward.Plateaus[i];
                Cell b = forward.Plateaus[i + 1];
                for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++)
                {
                    for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++)
                    {
                        var cell = new Cell(x, y);
                        bool free = field.Inside(cell) && field.RoadDistance(cell) > RaisedRoadClearance && field.Kind(cell) == LayoutTerrain.Ground
                            && !closed.Contains(LayoutGeometry.Key(cell)) && FarFrom(cell, layout.EmergencySpots, 1) && FarFrom(cell, layout.SecondLine, 1);
                        if (free)
                        {
                            field.Set(cell, LayoutTerrain.Raised);
                            field.Reserve(cell);
                            layout.Plateaus.Add(cell);
                        }
                    }
                }
            }
        }

        // S5 draft (levels 12 to 20): the level's own liquid (an ice sheet, a lava channel, a ravine). It keeps the
        // road's shoulder, a gate's step of ground, the second line and the closed approach dry, as the seed's patches do.
        private static void PourLiquids(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            if (forward.Liquids.Length == 0)
            {
                return;
            }

            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            List<Cell> gateSpan = GateSpan(layout);
            foreach (LiquidRect rect in forward.Liquids)
            {
                int kind = LayoutTerrain.KindOf(rect.Element);
                if (!LayoutTerrain.IsLiquid(kind))
                {
                    continue;
                }

                for (int x = Math.Min(rect.From.X, rect.To.X); x <= Math.Max(rect.From.X, rect.To.X); x++)
                {
                    for (int y = Math.Min(rect.From.Y, rect.To.Y); y <= Math.Max(rect.From.Y, rect.To.Y); y++)
                    {
                        var cell = new Cell(x, y);
                        bool free = field.Inside(cell) && field.RoadDistance(cell) >= LiquidRoadClearance && field.Kind(cell) == LayoutTerrain.Ground
                            && !closed.Contains(LayoutGeometry.Key(cell)) && FarFrom(cell, gateSpan, LiquidGateClearance - 1)
                            && FarFrom(cell, layout.EmergencySpots, 1) && FarFrom(cell, layout.SecondLine, 1) && !NearDryNest(layout, cell)
                            && LayoutGeometry.Chebyshev(cell, layout.Base) > BaseClearance;
                        if (free)
                        {
                            field.Set(cell, kind);
                            field.Reserve(cell);
                            layout.Liquids.Add(cell);
                        }
                    }
                }
            }
        }

        // S5 specs v2 (levels 11, 15, 18): the level's own bare ground. Every plain cell of each rectangle joins the
        // closed ground, up to the road's edge; the seed draws no nest and no patch on it. What already is something
        // (road, liquid, raised ground, a nest's cell, the second line, a spot before the base) stays what it is.
        private static void CloseBareGround(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            if (forward.BareGround.Length < 2)
            {
                return;
            }

            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            for (int i = 0; i + 1 < forward.BareGround.Length; i += 2)
            {
                Cell a = forward.BareGround[i];
                Cell b = forward.BareGround[i + 1];
                for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++)
                {
                    for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++)
                    {
                        var cell = new Cell(x, y);
                        bool plain = field.Inside(cell) && field.RoadDistance(cell) > 0 && field.Kind(cell) == LayoutTerrain.Ground
                            && FarFrom(cell, layout.EmergencySpots, 1) && FarFrom(cell, layout.SecondLine, 1) && !IsNestCell(layout, cell);
                        if (plain && closed.Add(LayoutGeometry.Key(cell)))
                        {
                            layout.Sealed.Add(cell);
                            layout.Bare.Add(cell);
                            field.Reserve(cell);
                        }
                    }
                }
            }
        }

        private static bool IsNestCell(RoadLayout layout, Cell cell)
        {
            foreach (LayoutNest nest in layout.Nests)
            {
                if (LayoutGeometry.Same(nest.Cell, cell))
                {
                    return true;
                }
            }

            return false;
        }

        // Before the approach is closed, so a nest's pond may lie in the ground that closes round it.
        // C2-F6: the sinkholes stand where the spec puts them, and their cells stay plain ground (no terrain, no nest):
        // a sinkhole breaks open in the field. Draws nothing from the seed, so a map without one is laid as before.
        private static void PlaceSinkholes(RoadLayout layout, LayoutSpec spec, Field field)
        {
            foreach (LayoutSinkhole sinkhole in spec.Sinkholes)
            {
                layout.Sinkholes.Add(sinkhole);
                field.Reserve(sinkhole.Cell);
            }
        }

        private static void PlaceAuthoredNests(RoadLayout layout, LayoutSpec spec, LayoutRandom random, Field field)
        {
            int index = 0;
            foreach (NestCount nests in spec.Nests)
            {
                int kind = LayoutTerrain.KindOf(nests.Element);
                for (int n = 0; n < nests.Count && index < spec.Forward.Nests.Length; n++, index++)
                {
                    Cell nest = spec.Forward.Nests[index];
                    layout.Nests.Add(new LayoutNest(nest, nests.Element));
                    if (LayoutTerrain.IsLiquid(kind))
                    {
                        Blob(layout, field, nest, random.Range(NestPondMin, NestPondMax), kind, random);
                        field.Set(nest, kind);
                    }
                }
            }
        }

        // The junction becomes a waypoint of the main road, as on a drawn second road.
        private static bool JoinAuthored(RoadLayout layout, LayoutSpec spec)
        {
            Cell[] side = spec.Forward.SecondRoad;
            Cell junction = side[side.Length - 1];
            Cell[] main = layout.Road;
            Cell lastTurn = main[main.Length - 2];
            Cell end = main[main.Length - 1];
            bool onLastLeg = junction.Y == end.Y && lastTurn.Y == end.Y && junction.X > lastTurn.X && junction.X < end.X;
            if (!onLastLeg)
            {
                return false;
            }

            var road = new List<Cell>(main);
            road.Insert(road.Count - 1, junction);
            layout.Road = road.ToArray();
            layout.SecondRoad = side;
            if (spec.Plazas > 0)
            {
                AddPlaza(layout, junction);
            }

            return true;
        }

        // C2-F1: the second road of a split map ends at the base from its own side and joins no road; no junction, no plaza.
        private static bool MeetAtBase(RoadLayout layout, ForwardDefenceSpec forward)
        {
            if (!SplitBase.EndsFacing(layout.Road, forward.SecondRoad, layout.RoadWidth))
            {
                return false;
            }

            layout.SecondRoad = forward.SecondRoad;
            return true;
        }

        private static void AddShareGates(RoadLayout layout, Cell[] road, double[] shares)
        {
            List<Cell> walk = LayoutGeometry.Walk(road);
            foreach (double share in shares)
            {
                layout.Gates.Add(walk[(int)Math.Round(share * (walk.Count - 1))]);
            }
        }

        /// <summary>Walk cells before the base that are the approach of a forward-defence map, the same count on every road.</summary>
        public static int ApproachCells(RoadLayout layout, ForwardDefenceSpec forward) =>
            (int)Math.Round(forward.ApproachShare * (LayoutGeometry.Walk(layout.Road).Count - 1));

        // No tower within a gun's reach of the approach: the cells there are sand flats south of the base's road where a
        // liquid may lie (off the road's shoulder, clear of the base), and open cleared ground everywhere else. No rock
        // marks them: a row of formations beside the road would stand between the camera and the creatures on it.
        private static void CloseApproach(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            int count = ApproachCells(layout, forward);
            var approach = new List<Cell>();
            AddTail(approach, LayoutGeometry.Walk(layout.Road), count);
            foreach (Cell[] side in layout.SideRoads)
            {
                AddTail(approach, LayoutGeometry.Walk(layout.ToBase(side)), count);
            }

            var roadCells = new List<Cell>();
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    var cell = new Cell(x, y);
                    if (field.RoadDistance(cell) == 0 && !FarFrom(cell, approach, layout.RoadWidth))
                    {
                        roadCells.Add(cell);
                    }
                }
            }

            PickEmergencySpots(layout, forward, field);
            PickSecondLine(layout, forward, field);
            double reach = forward.ApproachReach * forward.ApproachReach;
            int flats = LayoutTerrain.KindOf(forward.ApproachFlats);
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    var cell = new Cell(x, y);
                    if (field.RoadDistance(cell) == 0)
                    {
                        continue;
                    }

                    // The ground round a gate is where its guns go: the terrain pass leaves it alone.
                    if (!FarFrom(cell, layout.Gates, forward.GateGround + 1))
                    {
                        field.Reserve(cell);
                    }

                    if (!FarFrom(cell, layout.EmergencySpots, 1) || !FarFrom(cell, layout.SecondLine, 1))
                    {
                        field.Reserve(cell);
                        continue;
                    }

                    LayoutGeometry.Nearest(roadCells, cell, out int distanceSquared);
                    if (distanceSquared > reach)
                    {
                        continue;
                    }

                    layout.Sealed.Add(cell);
                    bool flat = flats != LayoutTerrain.Ground && field.Kind(cell) == LayoutTerrain.Ground && cell.Y < layout.Base.Y
                        && field.RoadDistance(cell) >= LiquidRoadClearance && LayoutGeometry.Chebyshev(cell, layout.Base) >= ApproachSandBaseClearance;
                    if (flat)
                    {
                        field.Set(cell, flats);
                    }
                    else
                    {
                        field.Reserve(cell);
                    }
                }
            }
        }

        // Every cell a gate covers: its own (the walked row) and the road's other rows beside it. The liquid of an
        // island map keeps a step of ground from all of them, so the rule also holds on the mirrored map, where the
        // gate's own cell is the other row.
        private static List<Cell> GateSpan(RoadLayout layout)
        {
            var span = new List<Cell>();
            foreach (Cell gate in layout.Gates)
            {
                span.Add(gate);
                foreach (Cell[] road in new[] { layout.Road, layout.SecondRoad, layout.ThirdRoad })
                {
                    List<Cell> walk = road != null ? LayoutGeometry.Walk(road) : null;
                    int index = walk != null ? LayoutGeometry.IndexOf(walk, gate) : -1;
                    if (index > 0)
                    {
                        Cell right = LayoutGeometry.RightOf(LayoutGeometry.Step(walk[index - 1], walk[index]));
                        for (int row = 1; row < layout.RoadWidth; row++)
                        {
                            span.Add(new Cell(gate.X + right.X * row, gate.Y + right.Y * row));
                        }

                        break;
                    }
                }
            }

            return span;
        }

        private static void AddTail(List<Cell> into, List<Cell> walk, int count)
        {
            for (int i = Math.Max(0, walk.Count - 1 - count); i < walk.Count; i++)
            {
                into.Add(walk[i]);
            }
        }

        // The second line's pockets as authored: every cell of each rectangle that is no road.
        private static void PickSecondLine(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            for (int i = 0; i + 1 < forward.SecondLine.Length; i += 2)
            {
                Cell a = forward.SecondLine[i];
                Cell b = forward.SecondLine[i + 1];
                for (int x = Math.Min(a.X, b.X); x <= Math.Max(a.X, b.X); x++)
                {
                    for (int y = Math.Min(a.Y, b.Y); y <= Math.Max(a.Y, b.Y); y++)
                    {
                        var cell = new Cell(x, y);
                        // A rectangle may run over an emergency spot or another rectangle: a cell counts once.
                        bool taken = !FarFrom(cell, layout.EmergencySpots, 1) || !FarFrom(cell, layout.SecondLine, 1);
                        if (field.Inside(cell) && field.RoadDistance(cell) > 0 && !taken)
                        {
                            layout.SecondLine.Add(cell);
                        }
                    }
                }
            }
        }

        // The cells right beside the road, in pairs across it, walking back from the base. C2-F1: on every road that
        // reaches the base on its own side (the main road alone on any map but a split one), the spec's count each.
        private static void PickEmergencySpots(RoadLayout layout, ForwardDefenceSpec forward, Field field)
        {
            foreach (Cell[] approach in layout.Approaches)
            {
                List<Cell> walk = LayoutGeometry.Walk(approach);
                Cell right = LayoutGeometry.RightOf(LayoutGeometry.Step(walk[walk.Count - 2], walk[walk.Count - 1]));
                int placed = 0;
                for (int back = forward.EmergencyBack; placed < forward.EmergencySpots && back < walk.Count; back++)
                {
                    Cell on = walk[walk.Count - 1 - back];
                    var left = new Cell(on.X - right.X, on.Y - right.Y);
                    var beyond = new Cell(on.X + right.X * layout.RoadWidth, on.Y + right.Y * layout.RoadWidth);
                    foreach (Cell spot in new[] { left, beyond })
                    {
                        if (field.Inside(spot) && field.RoadDistance(spot) == 1 && placed < forward.EmergencySpots)
                        {
                            layout.EmergencySpots.Add(spot);
                            placed++;
                        }
                    }
                }
            }
        }

        private static void AddAirRoutes(RoadLayout layout, LayoutRandom random)
        {
            int middle = layout.Width / 2;
            layout.NorthAir = new[] { new Cell(0, layout.Height - 1), new Cell(middle + random.Range(-AirJitter, AirJitter), layout.Height - 2), layout.Base };
            layout.SouthAir = new[] { new Cell(SouthAirStart(layout), 0), new Cell(middle + random.Range(-AirJitter, AirJitter), 1), layout.Base };
            if (layout.BaseEdge == BaseEdge.Centre || layout.BaseEdge == BaseEdge.CentreSplit)
            {
                // A base in the middle is raided from two opposite corners: the south route starts in the south-east.
                layout.SouthAir[0] = new Cell(layout.Width - 1, 0);
            }
        }

        // Round 88n: the level's own flight routes replace the drawn ones between each route's corner and the base. The
        // draw above still happens, so the seed's other dice (nests, terrain) fall as they did and the ground stays.
        private static void AuthorAirRoutes(RoadLayout layout, ForwardDefenceSpec forward)
        {
            if (!forward.AuthorsAirRoutes)
            {
                return;
            }

            layout.NorthAir = Through(layout.NorthAir[0], forward.NorthAirVia, layout.Base);
            layout.SouthAir = Through(layout.SouthAir[0], forward.SouthAirVia, layout.Base);
        }

        private static Cell[] Through(Cell start, Cell[] via, Cell end)
        {
            var route = new List<Cell> { start };
            route.AddRange(via);
            route.Add(end);
            return route.ToArray();
        }

        // Round 60 (Remco: "looks like a spawn inside a spawn"): the south air pod hovers over its corner, and the play camera,
        // looking north and down, shows it over the ground a cell and a half further north: right over the mound of a road
        // that starts there (the second road always does, at SideRoadRow). Such a corner's pod starts a few cells along the
        // bottom edge instead (LevelValidator.CheckSpawnProps holds the rule).
        private const int SouthMouthRows = 3;
        private const int SouthAirShift = 3;

        private static int SouthAirStart(RoadLayout layout)
        {
            bool mouthNearCorner = StartsNearSouthCorner(layout.Road) || StartsNearSouthCorner(layout.SecondRoad);
            return mouthNearCorner ? SouthAirShift : 0;
        }

        private static bool StartsNearSouthCorner(Cell[] road) => road != null && road.Length > 0 && road[0].X == 0 && road[0].Y <= SouthMouthRows;

        // ---- gates ---------------------------------------------------------------------------------------------------

        // One gate a few cells before the base (the last stand, and the screen the flight routes cross), one a little past
        // a junction (so one defence covers both roads), the rest spread over the walk; all on straight cells.
        private static void PlaceGates(RoadLayout layout, LayoutSpec spec, LayoutRandom random)
        {
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            int count = walk.Count;
            var valid = new bool[count];
            List<int> turns = TurnIndices(layout.Road, walk);
            HashSet<long> side = layout.SecondRoad != null ? LayoutGeometry.Corridor(layout.SecondRoad, layout.RoadWidth) : new HashSet<long>();
            for (int i = 0; i < count; i++)
            {
                valid[i] = i >= 2 && i <= count - 3 && FarFromTurns(i, turns) && FarFrom(walk[i], layout.PlazaCells, 2) && !Near(walk[i], side, 1);
            }

            var chosen = new List<int>();
            int last = Pick(count - 1 - random.Range(LastGateMin, LastGateMax), valid, chosen, count);
            int earliestFixed = last;
            if (layout.SecondRoad != null)
            {
                // A late junction already has the last gate within a screen downstream of it.
                int junction = LayoutGeometry.IndexOf(walk, layout.SecondRoad[layout.SecondRoad.Length - 1]);
                bool covered = last >= 0 && last - junction >= JunctionGateMin && last - junction <= JunctionGateReach;
                int afterJunction = covered ? -1 : Pick(junction + random.Range(JunctionGateMin, JunctionGateMax), valid, chosen, count);
                if (afterJunction >= 0)
                {
                    earliestFixed = Math.Min(earliestFixed, afterJunction);
                }
            }

            int rest = Math.Max(0, spec.Gates - chosen.Count);
            double from = count * spec.FirstGateShare;
            double to = Math.Max(from, earliestFixed - GateSpacing);
            for (int r = 0; r < rest; r++)
            {
                double target = rest == 1 ? (from + to) * 0.5 : from + (to - from) * r / (rest - 1);
                Pick((int)Math.Round(target) + random.Range(-GateJitter, GateJitter), valid, chosen, count);
            }

            chosen.Sort();
            foreach (int index in chosen)
            {
                layout.Gates.Add(walk[index]);
            }
        }

        private static List<int> TurnIndices(Cell[] road, List<Cell> walk)
        {
            var turns = new List<int>();
            for (int i = 1; i < road.Length - 1; i++)
            {
                Cell inStep = LayoutGeometry.Step(road[i - 1], road[i]);
                Cell outStep = LayoutGeometry.Step(road[i], road[i + 1]);
                if (inStep.X != outStep.X || inStep.Y != outStep.Y)
                {
                    turns.Add(LayoutGeometry.IndexOf(walk, road[i]));
                }
            }

            return turns;
        }

        private static bool FarFromTurns(int index, List<int> turns)
        {
            foreach (int turn in turns)
            {
                if (Math.Abs(turn - index) < GateCornerClearance)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool FarFrom(Cell cell, List<Cell> cells, int distance)
        {
            foreach (Cell other in cells)
            {
                if (LayoutGeometry.Chebyshev(cell, other) < distance)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Near(Cell cell, HashSet<long> cells, int distance)
        {
            for (int dx = -distance; dx <= distance; dx++)
            {
                for (int dy = -distance; dy <= distance; dy++)
                {
                    if (cells.Contains(LayoutGeometry.Key(cell.X + dx, cell.Y + dy)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The valid walk index nearest to a target that keeps its distance from the gates already chosen, or -1.
        private static int Pick(int target, bool[] valid, List<int> chosen, int count)
        {
            for (int offset = 0; offset < count; offset++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int index = target + offset * sign;
                    if (index >= 0 && index < count && valid[index] && Spaced(index, chosen))
                    {
                        chosen.Add(index);
                        return index;
                    }
                }
            }

            return -1;
        }

        private static bool Spaced(int index, List<int> chosen)
        {
            foreach (int other in chosen)
            {
                if (Math.Abs(other - index) < GateSpacing)
                {
                    return false;
                }
            }

            return true;
        }

        // ---- nests and terrain ---------------------------------------------------------------------------------------

        private static void PlaceNests(RoadLayout layout, LayoutSpec spec, LayoutRandom random, Field field)
        {
            // A forward-defence map may have authored its first nests (PlaceAuthoredNests): the seed draws the rest.
            int authored = layout.Nests.Count;
            int index = 0;
            foreach (NestCount nests in spec.Nests)
            {
                int kind = LayoutTerrain.KindOf(nests.Element);
                for (int n = 0; n < nests.Count; n++)
                {
                    if (index++ < authored)
                    {
                        continue;
                    }

                    var candidates = new List<Cell>();
                    for (int x = EdgeMargin; x < layout.Width - EdgeMargin; x++)
                    {
                        for (int y = EdgeMargin; y < layout.Height - EdgeMargin; y++)
                        {
                            var cell = new Cell(x, y);
                            if (IsNestCandidate(layout, field, cell))
                            {
                                candidates.Add(cell);
                            }
                        }
                    }

                    if (candidates.Count == 0)
                    {
                        return;
                    }

                    Cell nest = candidates[random.Range(0, candidates.Count - 1)];
                    layout.Nests.Add(new LayoutNest(nest, nests.Element));
                    if (LayoutTerrain.IsLiquid(kind))
                    {
                        Blob(layout, field, nest, random.Range(NestPondMin, NestPondMax), kind, random);
                        field.Set(nest, kind);
                    }
                }
            }
        }

        // A nest stands a few cells off the main road, early enough that its creatures still walk most of the way.
        private static bool IsNestCandidate(RoadLayout layout, Field field, Cell cell)
        {
            int road = field.RoadDistance(cell);
            if (road < NestRoadMin || road > NestRoadMax || field.Kind(cell) != LayoutTerrain.Ground || field.IsReserved(cell))
            {
                return false;
            }

            if (LayoutGeometry.Chebyshev(cell, layout.Base) < NestBaseClearance || !FarFrom(cell, layout.Gates, LiquidGateClearance))
            {
                return false;
            }

            foreach (LayoutNest other in layout.Nests)
            {
                if (LayoutGeometry.Chebyshev(cell, other.Cell) < NestSpacing)
                {
                    return false;
                }
            }

            double progress = field.MainProgress(cell, out bool nearestIsMain);
            return nearestIsMain && progress >= NestEarliest && progress <= NestLatest;
        }

        private static void PlaceTerrain(RoadLayout layout, LayoutSpec spec, LayoutRandom random, Field field)
        {
            int cells = layout.Width * layout.Height;
            foreach (TerrainShare share in spec.Terrain)
            {
                int kind = LayoutTerrain.KindOf(share.Element);
                if (kind == LayoutTerrain.Ground)
                {
                    continue;
                }

                int target = (int)Math.Round(share.Share * cells);
                bool liquid = LayoutTerrain.IsLiquid(kind);
                for (int tries = 0; tries < TerrainTries && field.Count(kind) < target; tries++)
                {
                    var centre = new Cell(random.Range(0, layout.Width - 1), random.Range(0, layout.Height - 1));
                    if (field.RoadDistance(centre) < (liquid ? LiquidRoadClearance + 1 : RaisedRoadClearance + 1) || field.Kind(centre) != LayoutTerrain.Ground || field.IsReserved(centre) || field.InOpening(centre, spec))
                    {
                        continue;
                    }

                    Blob(layout, field, centre, random.Range(BlobMin, BlobMax), kind, random, spec);
                }
            }

            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    int kind = field.Kind(new Cell(x, y));
                    if (kind != LayoutTerrain.Ground)
                    {
                        layout.Terrain.Add(new LayoutPatch(new Cell(x, y), kind));
                    }
                }
            }
        }

        // A rounded patch with a lumpy outline: the radius swells and shrinks around the centre.
        // A nest's own pond (spec null) may lie in the opening: the nest needs it.
        private static void Blob(RoadLayout layout, Field field, Cell centre, double radius, int kind, LayoutRandom random, LayoutSpec spec = null)
        {
            var lobes = new double[BlobLobes];
            for (int i = 0; i < lobes.Length; i++)
            {
                lobes[i] = random.Range(LobeMin, LobeMax);
            }

            bool liquid = LayoutTerrain.IsLiquid(kind);
            int reach = (int)Math.Ceiling(radius * LobeMax);
            for (int dx = -reach; dx <= reach; dx++)
            {
                for (int dy = -reach; dy <= reach; dy++)
                {
                    var cell = new Cell(centre.X + dx, centre.Y + dy);
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    if (distance > radius * Lobe(lobes, Math.Atan2(dy, dx)) || !field.Inside(cell) || field.Kind(cell) != LayoutTerrain.Ground || field.IsReserved(cell))
                    {
                        continue;
                    }

                    if (field.RoadDistance(cell) < (liquid ? LiquidRoadClearance : RaisedRoadClearance) || LayoutGeometry.Chebyshev(cell, layout.Base) < BaseClearance || field.InOpening(cell, spec))
                    {
                        continue;
                    }

                    if (liquid && (!FarFrom(cell, layout.Gates, LiquidGateClearance) || NearDryNest(layout, cell)))
                    {
                        continue;
                    }

                    field.Set(cell, kind);
                }
            }
        }

        private static double Lobe(double[] lobes, double angle)
        {
            double position = (angle + Math.PI) / (2.0 * Math.PI) * lobes.Length;
            int a = (int)Math.Floor(position) % lobes.Length;
            int b = (a + 1) % lobes.Length;
            double t = position - Math.Floor(position);
            return lobes[a] + (lobes[b] - lobes[a]) * t;
        }

        // Nests on dry ground (a hollow tree, a rock cleft) must stay dry, with a step of ground around them.
        private static bool NearDryNest(RoadLayout layout, Cell cell)
        {
            foreach (LayoutNest nest in layout.Nests)
            {
                if (!LayoutTerrain.IsLiquid(LayoutTerrain.KindOf(nest.Element)) && LayoutGeometry.Chebyshev(cell, nest.Cell) <= 1)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The grid as the terrain pass sees it: what each cell holds and how far it lies from the nearest road cell.</summary>
        private sealed class Field
        {
            private readonly int _width;
            private readonly int _height;
            private readonly int[] _kind;
            private readonly int[] _roadDistance;
            private readonly List<Cell> _mainWalk;
            private readonly List<Cell> _sideWalk;
            private readonly int[] _counts = new int[LayoutTerrain.Last + 1];
            private readonly HashSet<long> _reserved = new HashSet<long>();

            public Field(RoadLayout layout)
            {
                _width = layout.Width;
                _height = layout.Height;
                _kind = new int[_width * _height];
                _roadDistance = new int[_width * _height];
                _mainWalk = LayoutGeometry.Walk(layout.Road);
                _sideWalk = layout.SecondRoad != null ? LayoutGeometry.Walk(layout.SecondRoad) : new List<Cell>();

                MeasureRoadDistance(layout.RoadCells());
            }

            public bool Inside(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < _width && cell.Y < _height;

            public int Kind(Cell cell) => Inside(cell) ? _kind[cell.X * _height + cell.Y] : LayoutTerrain.Ground;

            public int Count(int kind) => _counts[kind];

            /// <summary>Round 88i: ground that stays ground and takes no terrain or nest (a closed approach's rock and its emergency spots).</summary>
            public void Reserve(Cell cell) => _reserved.Add(LayoutGeometry.Key(cell));

            public bool IsReserved(Cell cell) => _reserved.Contains(LayoutGeometry.Key(cell));

            public void Set(Cell cell, int kind)
            {
                if (!Inside(cell))
                {
                    return;
                }

                int index = cell.X * _height + cell.Y;
                _counts[_kind[index]]--;
                _kind[index] = kind;
                _counts[kind]++;
            }

            public int RoadDistance(Cell cell) => Inside(cell) ? _roadDistance[cell.X * _height + cell.Y] : 0;

            /// <summary>True when the cell lies within the opening clearance of the main road's first <see cref="LayoutSpec.OpeningClearShare"/> of the walk.</summary>
            public bool InOpening(Cell cell, LayoutSpec spec)
            {
                if (spec == null || spec.OpeningClearShare <= 0.0)
                {
                    return false;
                }

                int index = LayoutGeometry.Nearest(_mainWalk, cell, out int distanceSquared);
                return distanceSquared <= OpeningClearance * OpeningClearance && index <= spec.OpeningClearShare * (_mainWalk.Count - 1);
            }

            /// <summary>Share of the main road walked where a creature from this cell would join it, and whether the main road is the nearest.</summary>
            public double MainProgress(Cell cell, out bool nearestIsMain)
            {
                int index = LayoutGeometry.Nearest(_mainWalk, cell, out int mainDistance);
                nearestIsMain = true;
                if (_sideWalk.Count > 0)
                {
                    LayoutGeometry.Nearest(_sideWalk, cell, out int sideDistance);
                    nearestIsMain = mainDistance <= sideDistance;
                }

                return index / (double)Math.Max(1, _mainWalk.Count - 1);
            }

            // Eight-way breadth-first search from every road cell gives the Chebyshev distance to the nearest one.
            private void MeasureRoadDistance(HashSet<long> road)
            {
                _counts[LayoutTerrain.Ground] = _width * _height;
                var open = new Queue<int>();
                for (int i = 0; i < _roadDistance.Length; i++)
                {
                    int x = i / _height;
                    int y = i % _height;
                    if (road.Contains(LayoutGeometry.Key(x, y)))
                    {
                        _roadDistance[i] = 0;
                        open.Enqueue(i);
                    }
                    else
                    {
                        _roadDistance[i] = int.MaxValue;
                    }
                }

                while (open.Count > 0)
                {
                    int current = open.Dequeue();
                    int cx = current / _height;
                    int cy = current % _height;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int nx = cx + dx;
                            int ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= _width || ny >= _height)
                            {
                                continue;
                            }

                            int next = nx * _height + ny;
                            if (_roadDistance[next] > _roadDistance[current] + 1)
                            {
                                _roadDistance[next] = _roadDistance[current] + 1;
                                open.Enqueue(next);
                            }
                        }
                    }
                }
            }
        }
    }
}
