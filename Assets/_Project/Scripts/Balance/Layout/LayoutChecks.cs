using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// Decides whether a generated layout plays fairly, before any asset exists: map size, road length, the build rows
    /// between parallel legs, gates (count, straight cells, spacing, build plots and screen cover), fronts, the junction of
    /// a second road, nests and terrain shares. Pure and deterministic, so it chooses the generator's attempt in the
    /// editor and in a dotnet tool alike; the game's <c>LevelValidator</c> asserts the result afterwards.
    /// </summary>
    public static class LayoutChecks
    {
        public const int MinRoadLength = 74;
        public const int MaxRoadLength = 141;

        /// <summary>
        /// S5 3.9: the longest road a level may ask for itself (<see cref="LayoutSpec.MaxRoadLength"/>). Every level
        /// that asks nothing keeps <see cref="MaxRoadLength"/>, so the maps of levels 1 to 10 are held as they were.
        /// </summary>
        public const int LongestRoadLength = 165;
        public const int MinGates = 3;
        public const int MaxGates = 5;
        public const int MinPlotsPerGate = 8;
        public const float MaxNestShare = 0.6f;
        public const int NestBaseClearance = 6;
        public const int MinWidth = 28;
        public const int MaxWidth = 44;
        public const int MinHeight = 16;
        public const int MaxHeight = 26;
        public const float MinAspect = 1.4f;
        public const float MaxAspect = 2.2f;

        /// <summary>
        /// Half the ground a play-zoomed screen shows, in cells: about 21 by 16 cells is 85% of a 16:9 view (Docs/STATUS,
        /// defence-zone rule). The validator measures the real camera; this is the same rule without the engine.
        /// </summary>
        public const float ScreenHalfX = 10f;
        public const float ScreenHalfY = 7.5f;

        /// <summary>
        /// C2-F6: waves ahead of its opening a sinkhole warns; the game's <c>RouteWindow.DefaultWarnWaves</c>, which a
        /// test holds equal, since the sinkhole reuses the route window's warning.
        /// </summary>
        public const int SinkholeWarnWaves = 3;

        /// <summary>The earliest wave a sinkhole may open on: one quiet wave, then its whole warning (<c>ElementNest.FirstSinkholeWave</c>).</summary>
        public const int MinSinkholeWave = SinkholeWarnWaves + 2;

        /// <summary>Most cells a sinkhole lies from the road: its creatures come up in the field and make for the road at once.</summary>
        public const int SinkholeRoadReach = 6;

        /// <summary>Fewest cells (Chebyshev) between a sinkhole and any other nest or sinkhole: each is a place of its own.</summary>
        public const int SinkholeSpacing = 3;

        private const float TerrainShareLow = 0.5f;
        private const float TerrainShareHigh = 1.6f;
        private const int MinTerrainCells = 6;
        private const float MinJunctionProgress = 0.5f;
        private const int GateTurnClearance = 2;
        private const int GateSpacing = 6;

        public static List<string> Check(RoadLayout layout, LayoutSpec spec, BalanceRules rules)
        {
            var errors = new List<string>();
            if (layout.Problem != null)
            {
                errors.Add(layout.Problem);
                return errors;
            }

            CheckSize(layout, errors);
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            CheckRoad(layout, spec, walk, errors);
            CheckSpacing(layout, errors);
            CheckGates(layout, spec, walk, errors);
            CheckScreens(layout, spec, errors);
            CheckFronts(layout, spec, rules, errors);
            CheckJunction(layout, spec, walk, errors);
            CheckForward(layout, spec, walk, errors);
            CheckNests(layout, spec, walk, errors);
            CheckSinkholes(layout, walk, errors);
            CheckTerrain(layout, spec, errors);
            return errors;
        }

        private static void CheckSize(RoadLayout layout, List<string> errors)
        {
            float aspect = layout.Width / (float)Math.Max(1, layout.Height);
            if (layout.Width < MinWidth || layout.Width > MaxWidth || layout.Height < MinHeight || layout.Height > MaxHeight || aspect < MinAspect || aspect > MaxAspect)
            {
                errors.Add($"map {layout.Width}x{layout.Height} does not fit the screen ({MinWidth}-{MaxWidth} by {MinHeight}-{MaxHeight}, aspect {MinAspect}-{MaxAspect})");
            }
        }

        // The road runs from the edge opposite the base to the base on its edge, in straight legs, and never leaves the grid.
        private static void CheckRoad(RoadLayout layout, LayoutSpec spec, List<Cell> walk, List<string> errors)
        {
            int length = walk.Count - 1;
            if (spec.MaxRoadLength < MaxRoadLength || spec.MaxRoadLength > LongestRoadLength)
            {
                errors.Add($"the spec asks for a road of at most {spec.MaxRoadLength} cells, not {MaxRoadLength}-{LongestRoadLength}");
            }

            if (!layout.IsSplitBase && (length < MinRoadLength || length > spec.MaxRoadLength))
            {
                errors.Add($"road is {length} cells long, not {MinRoadLength}-{spec.MaxRoadLength}");
            }

            int entry = layout.BaseEdge == BaseEdge.West ? layout.Width - 1 : 0;
            int end = layout.BaseEdge == BaseEdge.West ? 0 : layout.Width - 1;
            if (layout.BaseEdge == BaseEdge.Centre)
            {
                CheckCentre(layout, errors);
            }
            else if (layout.IsSplitBase)
            {
                CheckSplit(layout, spec, errors);
            }
            else if (layout.Road[0].X != entry || layout.Base.X != end)
            {
                errors.Add(layout.BaseEdge == BaseEdge.West
                    ? "road must enter at the east edge and end at the base on the west edge"
                    : "road must enter at the west edge and end at the base on the east edge");
            }

            CheckLegs(layout.Road, "road", errors);
            if (layout.SecondRoad != null)
            {
                CheckLegs(layout.SecondRoad, "second road", errors);
            }

            if (layout.ThirdRoad != null)
            {
                CheckLegs(layout.ThirdRoad, "third road", errors);
                if (layout.ThirdRoad[0].X != entry && !(layout.Approaches.Count > 2 && layout.ThirdRoad[0].X == end))
                {
                    errors.Add("the third road must enter at the edge opposite the base");
                }
            }

            var corridor = AllRoadCells(layout);
            foreach (long key in corridor)
            {
                int x = (int)(key >> 32);
                int y = (int)(key & 0xffffffffL);
                if (x < 0 || y < 0 || x >= layout.Width || y >= layout.Height)
                {
                    errors.Add($"road cell ({x},{y}) lies off the grid");
                    return;
                }
            }
        }

        /// <summary>A base in the middle stands within this share of the map's width and height from the centre (S5 draft, level 16).</summary>
        public const float CentreBaseWindow = 0.2f;

        /// <summary>
        /// Walk cells the two roads of a centre map share before the base, at least and at most: enough that the base
        /// has one front (its doorstep, the hero's post and the emergency spots lie on one road), few enough that the
        /// roads still read as two spirals into the middle.
        /// </summary>
        public const int CentreSharedMin = 4;
        public const int CentreSharedMax = 8;

        // S5 draft (level 16): a base in the middle. The main road enters at the west edge, the second at the east edge,
        // and they share the last cells before the base, which stands near the centre of the map.
        private static void CheckCentre(RoadLayout layout, List<string> errors)
        {
            if (layout.Road[0].X != 0)
            {
                errors.Add("on a map with its base in the middle the main road enters at the west edge");
            }

            if (layout.SecondRoad == null || layout.SecondRoad[0].X != layout.Width - 1)
            {
                errors.Add("on a map with its base in the middle the second road enters at the east edge");
            }
            else
            {
                // The junction lies on the main road's last leg (the generator refuses any other), so the shared
                // walk is the straight distance from it to the base.
                Cell junction = layout.SecondRoad[layout.SecondRoad.Length - 1];
                int shared = Math.Abs(layout.Base.X - junction.X) + Math.Abs(layout.Base.Y - junction.Y);
                if (shared < CentreSharedMin || shared > CentreSharedMax)
                {
                    errors.Add($"the roads of a map with its base in the middle share {shared} cells before the base, not {CentreSharedMin}-{CentreSharedMax}");
                }
            }

            float dx = Math.Abs(layout.Base.X - (layout.Width - 1) / 2f) / layout.Width;
            float dy = Math.Abs(layout.Base.Y - (layout.Height - 1) / 2f) / layout.Height;
            if (dx > CentreBaseWindow || dy > CentreBaseWindow)
            {
                errors.Add($"the base at {layout.Base} does not stand in the middle of the map (within {CentreBaseWindow:P0} of the centre)");
            }
        }

        /// <summary>
        /// C2-F1, the length rule of a split map (PLAN_CONTINENTS 4.2 (a)): the longest road to the base is held to the
        /// usual length, and every other road that reaches the base on its own side walks at least this share of it, so
        /// neither front is a short cut.
        /// </summary>
        public const float SplitRoadShare = 0.8f;

        // C2-F1: a split centre base. The main road enters at the west edge, the second at the east edge, and each ends at
        // the base from its own side; the base stands near the middle of the map.
        private static void CheckSplit(RoadLayout layout, LayoutSpec spec, List<string> errors)
        {
            if (layout.Road[0].X != 0)
            {
                errors.Add("on a map with a split centre base the main road enters at the west edge");
            }

            if (layout.SecondRoad == null || layout.SecondRoad[0].X != layout.Width - 1)
            {
                errors.Add("on a map with a split centre base the second road enters at the east edge");
            }

            List<Cell[]> approaches = layout.Approaches;
            if (approaches.Count < 2)
            {
                errors.Add("on a map with a split centre base the second road ends at the base from its own side");
            }

            var lengths = new List<int>();
            foreach (Cell[] road in approaches)
            {
                lengths.Add(LayoutGeometry.Walk(road).Count - 1);
            }

            int longest = 0;
            foreach (int length in lengths)
            {
                longest = Math.Max(longest, length);
            }

            if (longest < MinRoadLength || longest > spec.MaxRoadLength)
            {
                errors.Add($"the longest road to the split base is {longest} cells long, not {MinRoadLength}-{spec.MaxRoadLength}");
            }

            for (int a = 0; a < lengths.Count; a++)
            {
                if (lengths[a] < SplitRoadShare * longest)
                {
                    errors.Add($"the {(a == 0 ? "road" : a == 1 ? "second road" : "third road")} to the split base is {lengths[a]} cells long, under {SplitRoadShare:P0} of the longest ({longest})");
                }
            }

            float dx = Math.Abs(layout.Base.X - (layout.Width - 1) / 2f) / layout.Width;
            float dy = Math.Abs(layout.Base.Y - (layout.Height - 1) / 2f) / layout.Height;
            if (dx > CentreBaseWindow || dy > CentreBaseWindow)
            {
                errors.Add($"the base at {layout.Base} does not stand in the middle of the map (within {CentreBaseWindow:P0} of the centre)");
            }
        }

        private static void CheckLegs(Cell[] road, string name, List<string> errors)
        {
            for (int i = 1; i < road.Length; i++)
            {
                bool straight = road[i].X == road[i - 1].X || road[i].Y == road[i - 1].Y;
                bool moves = road[i].X != road[i - 1].X || road[i].Y != road[i - 1].Y;
                if (!straight || !moves)
                {
                    errors.Add($"{name} leg {i - 1}-{i} is not a straight step");
                }

                if (i >= 2)
                {
                    Cell a = LayoutGeometry.Step(road[i - 2], road[i - 1]);
                    Cell b = LayoutGeometry.Step(road[i - 1], road[i]);
                    if (a.X == -b.X && a.Y == -b.Y)
                    {
                        errors.Add($"{name} turns back on itself at {road[i - 1]}");
                    }
                }
            }
        }

        // Two road corridors that are not joined keep at least two free build rows between them, and so does a plaza.
        private static void CheckSpacing(RoadLayout layout, List<string> errors)
        {
            var segments = new List<Segment>();
            AddSegments(segments, layout.Road, 0, layout.RoadWidth);
            if (layout.SecondRoad != null)
            {
                AddSegments(segments, layout.SecondRoad, 1, layout.RoadWidth);
            }

            if (layout.ThirdRoad != null)
            {
                AddSegments(segments, layout.ThirdRoad, 2, layout.RoadWidth);
            }

            // C2-F1: the last legs of the roads of a split map meet at the base, end to end across its rung.
            int mainLast = layout.Road.Length - 2;
            int secondLast = layout.IsSplitBase && layout.SecondRoad != null ? mainLast + layout.SecondRoad.Length - 1 : -1;
            int thirdLast = layout.Approaches.Count > 2 ? secondLast + layout.ThirdRoad.Length - 1 : -1;
            for (int a = 0; a < segments.Count; a++)
            {
                for (int b = a + 1; b < segments.Count; b++)
                {
                    if (segments[a].Touches(segments[b]) || (a == mainLast && b == secondLast) || (b == thirdLast && (a == mainLast || a == secondLast)))
                    {
                        continue;
                    }

                    int free = LayoutGeometry.Distance(segments[a].Cells, segments[b].Cells) - 1;
                    if (free < RoadGenerator.MinBuildRows)
                    {
                        errors.Add($"legs {segments[a]} and {segments[b]} leave {free} build rows between them, need {RoadGenerator.MinBuildRows}");
                    }
                }
            }

            if (layout.PlazaCells.Count == 0)
            {
                return;
            }

            foreach (Segment segment in segments)
            {
                int distance = LayoutGeometry.Distance(segment.Cells, layout.PlazaCells);
                if (distance > 1 && distance - 1 < RoadGenerator.MinBuildRows)
                {
                    errors.Add($"plaza leaves {distance - 1} build rows to leg {segment}, need {RoadGenerator.MinBuildRows}");
                }
            }
        }

        private static void AddSegments(List<Segment> segments, Cell[] road, int roadIndex, int width)
        {
            for (int i = 1; i < road.Length; i++)
            {
                segments.Add(new Segment(roadIndex, road[i - 1], road[i], LayoutGeometry.SegmentCorridor(road[i - 1], road[i], width)));
            }
        }

        private static void CheckGates(RoadLayout layout, LayoutSpec spec, List<Cell> walk, List<string> errors)
        {
            if (layout.Gates.Count < MinGates || layout.Gates.Count > MaxGates || layout.Gates.Count != spec.Gates)
            {
                errors.Add($"{layout.Gates.Count} gates placed, the spec asks {spec.Gates} ({MinGates}-{MaxGates})");
            }

            // Round 88i: a forward-defence map also has gates on the second road's own stretch, checked against that walk.
            List<Cell> sideWalk = spec.Forward != null && layout.SecondRoad != null ? LayoutGeometry.Walk(layout.SecondRoad) : null;
            List<Cell> thirdWalk = spec.Forward != null && layout.ThirdRoad != null ? LayoutGeometry.Walk(layout.ThirdRoad) : null;
            var indices = new List<int>();
            var sideIndices = new List<int>();
            var thirdIndices = new List<int>();
            foreach (Cell gate in layout.Gates)
            {
                int index = LayoutGeometry.IndexOf(walk, gate);
                int sideIndex = index < 0 && sideWalk != null ? LayoutGeometry.IndexOf(sideWalk, gate) : -1;
                int thirdIndex = index < 0 && sideIndex < 0 && thirdWalk != null ? LayoutGeometry.IndexOf(thirdWalk, gate) : -1;
                if (thirdIndex >= 0)
                {
                    // S5 draft: a gate of the third road, held to the same rules on its own walk.
                    if (!Straight(thirdWalk, thirdIndex))
                    {
                        errors.Add($"gate {gate} stands on or next to a turn");
                    }

                    int ground = PlotsAround(layout, layout.AnchorOf(gate));
                    if (ground < MinPlotsPerGate)
                    {
                        errors.Add($"gate {gate} has {ground} build cells within one screen, needs {MinPlotsPerGate}");
                    }

                    thirdIndices.Add(thirdIndex);
                    continue;
                }

                if (index < 0 && sideIndex < 0)
                {
                    errors.Add($"gate {gate} is not on the main road's first row");
                    continue;
                }

                if (index >= 0 ? !Straight(walk, index) : !Straight(sideWalk, sideIndex))
                {
                    errors.Add($"gate {gate} stands on or next to a turn");
                }

                foreach (Cell plaza in layout.PlazaCells)
                {
                    if (LayoutGeometry.Chebyshev(gate, plaza) <= 1)
                    {
                        errors.Add($"gate {gate} touches the plaza");
                        break;
                    }
                }

                int plots = PlotsAround(layout, layout.AnchorOf(gate));
                if (plots < MinPlotsPerGate)
                {
                    errors.Add($"gate {gate} has {plots} build cells within one screen, needs {MinPlotsPerGate}");
                }

                (index >= 0 ? indices : sideIndices).Add(index >= 0 ? index : sideIndex);
            }

            CheckGateSpacing(indices, errors);
            CheckGateSpacing(sideIndices, errors);
            CheckGateSpacing(thirdIndices, errors);
        }

        private static void CheckGateSpacing(List<int> indices, List<string> errors)
        {
            indices.Sort();
            for (int i = 1; i < indices.Count; i++)
            {
                if (indices[i] - indices[i - 1] < GateSpacing)
                {
                    errors.Add($"gates at walk cells {indices[i - 1]} and {indices[i]} stand closer than {GateSpacing}");
                }
            }
        }

        private static bool Straight(List<Cell> walk, int index)
        {
            for (int k = Math.Max(1, index - GateTurnClearance); k <= Math.Min(walk.Count - 2, index + GateTurnClearance); k++)
            {
                Cell before = LayoutGeometry.Step(walk[k - 1], walk[k]);
                Cell after = LayoutGeometry.Step(walk[k], walk[k + 1]);
                if (before.X != after.X || before.Y != after.Y)
                {
                    return false;
                }
            }

            return index > 0 && index < walk.Count - 1;
        }

        // Ground in view of a gate that is neither road nor liquid; rocks are not known yet, so the count is a little generous.
        private static int PlotsAround(RoadLayout layout, Cell gate)
        {
            HashSet<long> road = AllRoadCells(layout);
            var liquid = new HashSet<long>();
            foreach (LayoutPatch patch in layout.Terrain)
            {
                if (LayoutTerrain.IsLiquid(patch.Kind))
                {
                    liquid.Add(LayoutGeometry.Key(patch.Cell));
                }
            }

            int plots = 0;
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    long key = LayoutGeometry.Key(x, y);
                    if (InScreen(new Cell(x, y), gate) && !road.Contains(key) && !liquid.Contains(key))
                    {
                        plots++;
                    }
                }
            }

            return plots;
        }

        private static bool InScreen(Cell point, Cell centre) => Math.Abs(point.X - centre.X) <= ScreenHalfX && Math.Abs(point.Y - centre.Y) <= ScreenHalfY;

        // Every lane, flight routes included, passes some gate's screen, and any two roads share one, so one defence covers both.
        // Round 88i: on a forward-defence map each road has a gate of its own instead, so two roads need no shared screen
        // (CheckForward holds that).
        private static void CheckScreens(RoadLayout layout, LayoutSpec spec, List<string> errors)
        {
            var lanes = new List<(string Name, List<Cell> Cells, bool Ground)>
            {
                ("road", LayoutGeometry.Walk(layout.Road), true),
                ("north air route", Fly(layout.NorthAir), false),
                ("south air route", Fly(layout.SouthAir), false),
            };
            if (layout.SecondRoad != null)
            {
                lanes.Add(("second road", LayoutGeometry.Walk(layout.SecondRoadToBase), true));
            }

            if (layout.ThirdRoad != null)
            {
                lanes.Add(("third road", LayoutGeometry.Walk(layout.ThirdRoadToBase), true));
            }

            var covered = new List<HashSet<int>>();
            foreach (Cell gate in layout.Gates)
            {
                var set = new HashSet<int>();
                for (int l = 0; l < lanes.Count; l++)
                {
                    foreach (Cell cell in lanes[l].Cells)
                    {
                        if (InScreen(cell, layout.AnchorOf(gate)))
                        {
                            set.Add(l);
                            break;
                        }
                    }
                }

                covered.Add(set);
            }

            for (int l = 0; l < lanes.Count; l++)
            {
                if (!covered.Exists(s => s.Contains(l)))
                {
                    errors.Add($"the {lanes[l].Name} never passes within a screen of a gate");
                }

                for (int m = l + 1; m < lanes.Count; m++)
                {
                    if (spec.Forward == null && lanes[l].Ground && lanes[m].Ground && !covered.Exists(s => s.Contains(l) && s.Contains(m)))
                    {
                        errors.Add($"the {lanes[l].Name} and the {lanes[m].Name} share no gate's screen");
                    }
                }
            }
        }

        // Points along a flight route, one per cell of its longest axis, so a screen it only clips still counts.
        private static List<Cell> Fly(Cell[] route)
        {
            var cells = new List<Cell>();
            for (int i = 1; i < route.Length; i++)
            {
                int steps = Math.Max(1, Math.Max(Math.Abs(route[i].X - route[i - 1].X), Math.Abs(route[i].Y - route[i - 1].Y)));
                for (int s = 0; s <= steps; s++)
                {
                    cells.Add(new Cell(route[i - 1].X + (route[i].X - route[i - 1].X) * s / steps, route[i - 1].Y + (route[i].Y - route[i - 1].Y) * s / steps));
                }
            }

            return cells;
        }

        private static void CheckFronts(RoadLayout layout, LayoutSpec spec, BalanceRules rules, List<string> errors)
        {
            var roads = new List<RoadInput> { new RoadInput { PathIndex = 0, Waypoints = layout.Road } };
            if (layout.SecondRoad != null)
            {
                roads.Add(new RoadInput { PathIndex = 3, Waypoints = layout.SecondRoadToBase });
            }

            if (layout.ThirdRoad != null)
            {
                roads.Add(new RoadInput { PathIndex = ThirdRoadPath, Waypoints = layout.ThirdRoadToBase });
            }

            LevelShape shape = LevelShape.Build(roads, layout.Gates, new Cell[0], null);
            int fronts = shape.GroundFronts(rules.TrunkReference) + SinkholeFronts(layout).Count;
            if (fronts > spec.MaxFronts)
            {
                errors.Add($"{fronts} ground fronts, the tempo allows {spec.MaxFronts}");
            }
        }

        /// <summary>C2-F6: the fronts the map's sinkholes add (those that come up behind a gate of the main road).</summary>
        public static List<SinkholeFront> SinkholeFronts(RoadLayout layout)
        {
            var cells = new List<Cell>();
            foreach (LayoutSinkhole sinkhole in layout.Sinkholes)
            {
                cells.Add(sinkhole.Cell);
            }

            return FrontLedger.SinkholeFronts(LayoutGeometry.Walk(layout.Road), layout.Gates, cells);
        }

        /// <summary>The path index the third road's lane is given in the level shape (S5 draft; the second road has 3, as the level asset numbers it).</summary>
        public const int ThirdRoadPath = 4;

        /// <summary>The level path of a second road: the generator writes the main road, the two flight routes, then the side roads.</summary>
        public const int SecondRoadPath = 3;

        // A second road ends on a waypoint of the main road, past the middle of it, and does not join where gates stand.
        private static void CheckJunction(RoadLayout layout, LayoutSpec spec, List<Cell> walk, List<string> errors)
        {
            if (layout.ThirdRoad != null && LayoutGeometry.IndexOf(layout.Road, layout.ThirdRoad[layout.ThirdRoad.Length - 1]) < 0 && layout.Approaches.Count < 3)
            {
                errors.Add($"third road ends at {layout.ThirdRoad[layout.ThirdRoad.Length - 1]}, which is no waypoint of the main road");
            }

            // C2-F1: the second road of a split map ends at the base from its own side (CheckSplit), on no junction.
            if (layout.SecondRoad == null || layout.IsSplitBase)
            {
                return;
            }

            Cell junction = layout.SecondRoad[layout.SecondRoad.Length - 1];
            if (LayoutGeometry.IndexOf(layout.Road, junction) < 0)
            {
                errors.Add($"second road ends at {junction}, which is no waypoint of the main road");
                return;
            }

            float progress = LayoutGeometry.IndexOf(walk, junction) / (float)Math.Max(1, walk.Count - 1);
            if (progress < MinJunctionProgress)
            {
                errors.Add($"second road joins at {progress:P0} of the main road, before half of it");
            }

            bool downstream = false;
            int index = LayoutGeometry.IndexOf(walk, junction);
            foreach (Cell gate in layout.Gates)
            {
                int gateIndex = LayoutGeometry.IndexOf(walk, gate);
                downstream |= gateIndex > index && gateIndex - index <= RoadGenerator.JunctionGateReach;
            }

            // Round 88i: a forward-defence map has no gate past its junction; the base is the last line there.
            if (!downstream && spec.Forward == null)
            {
                errors.Add($"no gate within {RoadGenerator.JunctionGateReach} cells downstream of the junction");
            }
        }

        /// <summary>Forward gates stand in this part of their road's walk (round 88i).</summary>
        public const float ForwardGateEarliest = 0.35f;
        public const float ForwardGateLatest = 0.75f;

        /// <summary>The roads of a forward-defence map meet no earlier than this share of the main road.</summary>
        public const float ForwardJunctionEarliest = 0.8f;

        /// <summary>Cells round a gate that count as its kill zone: the reach of the roster's ground guns (round 88j).</summary>
        public const int KillZoneReach = 4;

        /// <summary>A gate group's kill zone holds at least this much open ground (round 88j).</summary>
        public const int KillZoneLeast = 20;

        /// <summary>
        /// The second line (pockets and the spots before the base together) against the smallest kill zone of the map: a real
        /// fallback, clearly smaller than a front (round 88j, Remco: a broken front must be a setback, not the loss).
        /// </summary>
        public const float SecondLineLeast = 0.25f;
        public const float SecondLineMost = 0.5f;

        /// <summary>
        /// Round 88l: a second line of this many cells is enough whatever the kill zone. The quarter was written for the
        /// two-road maps (zones of 34 to 57 cells); a one-road map's single group of four gates has a zone of 80 to 115
        /// cells, and a quarter of that would be a second front. Sixteen is two rows of eight: the block on the stretch,
        /// a pocket and the spots before the base.
        /// </summary>
        public const int SecondLineEnough = 16;

        /// <summary>No tower of the second line stands this near the base (Chebyshev cells): the cleared ring round it.</summary>
        public const int BaseRing = 4;

        /// <summary>
        /// The open ground of a gate group's kill zone as the layout knows it: cells within <see cref="KillZoneReach"/> of one
        /// of the gates that are no road, no liquid and not closed with the approach. Scattered rock is drawn later and
        /// takes a few of them.
        /// </summary>
        public static int KillZoneGround(RoadLayout layout, List<Cell> gates)
        {
            HashSet<long> road = AllRoadCells(layout);
            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            foreach (LayoutPatch patch in layout.Terrain)
            {
                if (LayoutTerrain.IsLiquid(patch.Kind))
                {
                    closed.Add(LayoutGeometry.Key(patch.Cell));
                }
            }

            int ground = 0;
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    var cell = new Cell(x, y);
                    long key = LayoutGeometry.Key(cell);
                    if (road.Contains(key) || closed.Contains(key))
                    {
                        continue;
                    }

                    foreach (Cell gate in gates)
                    {
                        Cell anchor = layout.AnchorOf(gate);
                        int dx = anchor.X - x;
                        int dy = anchor.Y - y;
                        if (dx * dx + dy * dy <= KillZoneReach * KillZoneReach)
                        {
                            ground++;
                            break;
                        }
                    }
                }
            }

            return ground;
        }

        // Forward defence (round 88i; defence in depth since round 88j): every road has a gate of its own in the middle of
        // its walk, none stands on the approach, the roads meet late, every gate group has ground for a kill zone, and the
        // approach keeps a second line that is clearly smaller than a front and leaves a ring round the base.
        private static void CheckForward(RoadLayout layout, LayoutSpec spec, List<Cell> walk, List<string> errors)
        {
            ForwardDefenceSpec forward = spec.Forward;
            if (forward == null)
            {
                return;
            }

            int approach = RoadGenerator.ApproachCells(layout, forward);
            var roads = new List<(string Name, List<Cell> Own, List<Cell> ToBase)> { ("road", walk, walk) };
            if (layout.SecondRoad != null)
            {
                roads.Add(("second road", LayoutGeometry.Walk(layout.SecondRoad), LayoutGeometry.Walk(layout.SecondRoadToBase)));
                float junction = LayoutGeometry.IndexOf(walk, layout.SecondRoad[layout.SecondRoad.Length - 1]) / (float)Math.Max(1, walk.Count - 1);
                if (junction < ForwardJunctionEarliest && !layout.IsSplitBase)
                {
                    errors.Add($"the roads meet at {junction:P0} of the main road, a forward-defence map needs {ForwardJunctionEarliest:P0} or later");
                }
            }

            if (layout.ThirdRoad != null)
            {
                roads.Add(("third road", LayoutGeometry.Walk(layout.ThirdRoad), LayoutGeometry.Walk(layout.ThirdRoadToBase)));
                float junction = LayoutGeometry.IndexOf(walk, layout.ThirdRoad[layout.ThirdRoad.Length - 1]) / (float)Math.Max(1, walk.Count - 1);
                if (junction < ForwardJunctionEarliest && layout.Approaches.Count < 3)
                {
                    errors.Add($"the third road meets the main road at {junction:P0} of it, a forward-defence map needs {ForwardJunctionEarliest:P0} or later");
                }
            }

            int smallestZone = int.MaxValue;
            var groups = new List<List<Cell>>();
            foreach ((string name, List<Cell> own, List<Cell> toBase) in roads)
            {
                int gates = 0;
                var group = new List<Cell>();
                groups.Add(group);
                foreach (Cell gate in layout.Gates)
                {
                    int index = LayoutGeometry.IndexOf(own, gate);
                    bool shared = name != "road" && LayoutGeometry.IndexOf(walk, gate) >= 0;
                    shared |= name == "third road" && layout.SecondRoad != null && LayoutGeometry.IndexOf(LayoutGeometry.Walk(layout.SecondRoad), gate) >= 0;
                    if (index < 0 || shared)
                    {
                        continue;
                    }

                    gates++;
                    group.Add(gate);
                    float share = index / (float)Math.Max(1, toBase.Count - 1);
                    if (share < ForwardGateEarliest || share > ForwardGateLatest)
                    {
                        errors.Add($"gate {gate} stands at {share:P0} of the {name}, a forward gate stands at {ForwardGateEarliest:P0}-{ForwardGateLatest:P0}");
                    }

                    if (toBase.Count - 1 - index <= approach)
                    {
                        errors.Add($"gate {gate} stands on the approach (the last {approach} cells before the base)");
                    }
                }

                if (gates == 0)
                {
                    errors.Add($"the {name} has no gate of its own");
                    continue;
                }

                int zone = KillZoneGround(layout, group);
                smallestZone = Math.Min(smallestZone, zone);
                if (zone < KillZoneLeast)
                {
                    errors.Add($"the gates of the {name} have {zone} open cells within {KillZoneReach}, a kill zone needs {KillZoneLeast}");
                }
            }

            int secondLine = layout.SecondLine.Count + layout.EmergencySpots.Count;
            float least = Math.Min(SecondLineLeast * smallestZone, SecondLineEnough);
            if (layout.IsSplitBase)
            {
                CheckSplitSecondLines(layout, groups, errors);
            }
            else if (smallestZone < int.MaxValue && (secondLine < least || secondLine > SecondLineMost * smallestZone))
            {
                errors.Add($"the second line holds {secondLine} cells against a smallest kill zone of {smallestZone}: it takes {SecondLineLeast:P0} (at most {SecondLineEnough} cells are asked) to {SecondLineMost:P0} of it");
            }

            foreach (Cell cell in layout.SecondLine)
            {
                if (LayoutGeometry.Chebyshev(cell, layout.Base) < BaseRing)
                {
                    errors.Add($"the second-line cell {cell} lies within {BaseRing} cells of the base");
                }

                foreach (Cell gate in layout.Gates)
                {
                    Cell anchor = layout.AnchorOf(gate);
                    int dx = anchor.X - cell.X;
                    int dy = anchor.Y - cell.Y;
                    if (dx * dx + dy * dy <= KillZoneReach * KillZoneReach)
                    {
                        errors.Add($"the second-line cell {cell} lies in the kill zone of gate {gate}: it is no second line");
                    }
                }
            }

            int spotsAsked = forward.EmergencySpots * layout.Approaches.Count;
            if (layout.EmergencySpots.Count != spotsAsked)
            {
                errors.Add($"{layout.EmergencySpots.Count} emergency spots placed, the spec asks {spotsAsked}");
            }

            if (forward.AuthorsAirRoutes)
            {
                CheckFlightRoutes(layout, groups, errors);
            }

            CheckSpread(layout, forward, errors);
            CheckIslands(layout, forward, errors);
            CheckTerraces(layout, forward, walk, errors);
        }

        // C2-F1: a split base has a second line per front. Each cell of the second line (pockets and spots) belongs to the
        // road nearest to it, and each road's share is held to the rule of any map against that road's own kill zone: a
        // broken front falls back on its own pocket, not on one across the base.
        private static void CheckSplitSecondLines(RoadLayout layout, List<List<Cell>> groups, List<string> errors)
        {
            List<Cell[]> approaches = layout.Approaches;
            var walks = new List<List<Cell>>();
            foreach (Cell[] road in approaches)
            {
                walks.Add(LayoutGeometry.Walk(road));
            }

            var counts = new int[approaches.Count];
            var cells = new List<Cell>(layout.SecondLine);
            cells.AddRange(layout.EmergencySpots);
            foreach (Cell cell in cells)
            {
                int best = 0;
                int bestDistance = int.MaxValue;
                for (int a = 0; a < walks.Count; a++)
                {
                    LayoutGeometry.Nearest(walks[a], cell, out int distance);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = a;
                    }
                }

                counts[best]++;
            }

            for (int a = 0; a < approaches.Count && a < groups.Count; a++)
            {
                int zone = KillZoneGround(layout, groups[a]);
                float least = Math.Min(SecondLineLeast * zone, SecondLineEnough);
                if (counts[a] < least || counts[a] > SecondLineMost * zone)
                {
                    string name = a == 0 ? "road" : a == 1 ? "second road" : "third road";
                    errors.Add($"the second line of the {name} holds {counts[a]} cells against its kill zone of {zone}: it takes {SecondLineLeast:P0} (at most {SecondLineEnough} cells are asked) to {SecondLineMost:P0} of it");
                }
            }
        }

        /// <summary>The reach of the roster's ground guns, in cells (4 to 4.3): what "one gun covers both" is measured with.</summary>
        public const float GroundGunReach = 4.3f;

        /// <summary>The largest kill zone holds at most this share of the build ground outside the second line (S5, D1).</summary>
        public const float LargestZoneMost = 0.6f;

        /// <summary>An island holds at least this many build cells: fewer is a rock in the water, not ground to plan on.</summary>
        public const int IslandLeast = 4;

        /// <summary>
        /// The gates in groups a ground gun cannot bridge: two gates belong to one group when a gun could stand in reach
        /// of both (they lie within twice <see cref="GroundGunReach"/>), directly or through a gate between them. A
        /// group is one kill zone: the place a player masses guns.
        /// </summary>
        public static List<List<Cell>> GateGroups(RoadLayout layout)
        {
            var groups = new List<List<Cell>>();
            var open = new List<Cell>(layout.Gates);
            while (open.Count > 0)
            {
                var group = new List<Cell> { open[0] };
                open.RemoveAt(0);
                for (int g = 0; g < group.Count; g++)
                {
                    for (int i = open.Count - 1; i >= 0; i--)
                    {
                        Cell a = layout.AnchorOf(open[i]);
                        Cell b = layout.AnchorOf(group[g]);
                        int dx = a.X - b.X;
                        int dy = a.Y - b.Y;
                        if (dx * dx + dy * dy <= 4f * GroundGunReach * GroundGunReach)
                        {
                            group.Add(open[i]);
                            open.RemoveAt(i);
                        }
                    }
                }

                groups.Add(group);
            }

            return groups;
        }

        /// <summary>
        /// S5 (D1), "no map lets one kill zone hold every ground gun": the open ground of the largest gate group's kill
        /// zone as a share of all the ground a gun can stand on outside the second line.
        /// </summary>
        public static float SpreadKillZones(RoadLayout layout)
        {
            int largest = 0;
            foreach (List<Cell> group in GateGroups(layout))
            {
                largest = Math.Max(largest, KillZoneGround(layout, group));
            }

            int ground = GunGround(layout).Count - layout.SecondLine.Count - layout.EmergencySpots.Count;
            return ground > 0 ? largest / (float)ground : 1f;
        }

        private static void CheckSpread(RoadLayout layout, ForwardDefenceSpec forward, List<string> errors)
        {
            int groups = GateGroups(layout).Count;
            if (groups < forward.MinGateGroups)
            {
                errors.Add($"the gates stand in {groups} group(s) a ground gun cannot bridge, the map asks {forward.MinGateGroups}");
            }

            float share = SpreadKillZones(layout);
            if (share > LargestZoneMost)
            {
                errors.Add($"the largest kill zone holds {share:P0} of the build ground outside the second line, at most {LargestZoneMost:P0}");
            }
        }

        // An island map (S5 round A): every island is ground worth planning on, and where the map has two roads no
        // build cell outside the second line reaches both of them before the approach, so a gun holds one causeway.
        private static void CheckIslands(RoadLayout layout, ForwardDefenceSpec forward, List<string> errors)
        {
            for (int i = 0; i + 1 < forward.Islands.Length; i += 2)
            {
                int cells = IslandCells(layout, forward, i);
                if (cells < IslandLeast)
                {
                    errors.Add($"the island at {forward.Islands[i]}-{forward.Islands[i + 1]} holds {cells} build cells, an island needs {IslandLeast}");
                }
            }

            if (layout.Islands.Count == 0 || layout.SecondRoad == null)
            {
                return;
            }

            int approach = RoadGenerator.ApproachCells(layout, forward);
            List<Cell> main = BeforeApproach(LayoutGeometry.Walk(layout.Road), approach);
            List<Cell> second = BeforeApproach(LayoutGeometry.Walk(layout.SecondRoadToBase), approach);
            foreach (Cell cell in layout.Islands)
            {
                if (Reaches(cell, main, GroundGunReach) && Reaches(cell, second, GroundGunReach))
                {
                    errors.Add($"a ground gun on the island cell {cell} reaches both roads before the approach");
                    return;
                }
            }
        }

        /// <summary>Raised cells an authored terrace holds at least (S5 round C): a strip worth planning on.</summary>
        public const int TerraceLeast = 6;

        /// <summary>The legs of the road a terrace overlooks at least: the one above it and the one below.</summary>
        public const int TerraceLegs = 2;

        // A terrace map (S5 round C): every terrace is a strip of high ground worth planning on, a gun on it reaches two
        // legs of the road before the approach (the leg above and the leg below: reach bought with height), and every
        // gate group has a terrace cell within a high gun's reach of one of its gates.
        private static void CheckTerraces(RoadLayout layout, ForwardDefenceSpec forward, List<Cell> walk, List<string> errors)
        {
            if (forward.Terraces.Length == 0)
            {
                return;
            }

            float reach = GroundGunReach * HighGroundReach;
            List<List<Cell>> legs = Legs(layout.Road, BeforeApproach(walk, RoadGenerator.ApproachCells(layout, forward)));
            for (int i = 0; i + 1 < forward.Terraces.Length; i += 2)
            {
                List<Cell> cells = TerraceCells(layout, forward, i);
                if (cells.Count < TerraceLeast)
                {
                    errors.Add($"the terrace at {forward.Terraces[i]}-{forward.Terraces[i + 1]} holds {cells.Count} raised cells, a terrace needs {TerraceLeast}");
                    continue;
                }

                int seen = 0;
                foreach (List<Cell> leg in legs)
                {
                    seen += cells.Exists(cell => Reaches(cell, leg, reach)) ? 1 : 0;
                }

                if (seen < TerraceLegs)
                {
                    errors.Add($"the terrace at {forward.Terraces[i]}-{forward.Terraces[i + 1]} overlooks {seen} leg(s) of the road, a terrace overlooks {TerraceLegs}");
                }
            }

            foreach (List<Cell> group in GateGroups(layout))
            {
                var anchors = group.ConvertAll(layout.AnchorOf);
                if (!layout.Terraces.Exists(cell => Reaches(cell, anchors, reach)))
                {
                    errors.Add($"the gate group at {group[0]} has no terrace within a high gun's reach");
                }
            }
        }

        // The walk cut into its legs (the stretches between two corners of the road), each without the cells past the given walk.
        private static List<List<Cell>> Legs(Cell[] road, List<Cell> walk)
        {
            var legs = new List<List<Cell>>();
            int corner = 1;
            var leg = new List<Cell>();
            foreach (Cell cell in walk)
            {
                leg.Add(cell);
                if (corner < road.Length - 1 && LayoutGeometry.Same(cell, road[corner]))
                {
                    legs.Add(leg);
                    leg = new List<Cell> { cell };
                    corner++;
                }
            }

            if (leg.Count > 1)
            {
                legs.Add(leg);
            }

            return legs;
        }

        // The raised cells of one authored terrace as the layout holds them. The layout may be mirrored, the spec is not.
        private static List<Cell> TerraceCells(RoadLayout layout, ForwardDefenceSpec forward, int index)
        {
            Cell a = forward.Terraces[index];
            Cell b = forward.Terraces[index + 1];
            return layout.Terraces.FindAll(cell =>
            {
                int x = forward.Flip ? layout.Width - 1 - cell.X : cell.X;
                return x >= Math.Min(a.X, b.X) && x <= Math.Max(a.X, b.X) && cell.Y >= Math.Min(a.Y, b.Y) && cell.Y <= Math.Max(a.Y, b.Y);
            });
        }

        // The build cells of one authored island as the layout holds them. The layout may be mirrored, the spec is not.
        private static int IslandCells(RoadLayout layout, ForwardDefenceSpec forward, int index)
        {
            Cell a = forward.Islands[index];
            Cell b = forward.Islands[index + 1];
            int cells = 0;
            foreach (Cell cell in layout.Islands)
            {
                int x = forward.Flip ? layout.Width - 1 - cell.X : cell.X;
                bool inside = x >= Math.Min(a.X, b.X) && x <= Math.Max(a.X, b.X) && cell.Y >= Math.Min(a.Y, b.Y) && cell.Y <= Math.Max(a.Y, b.Y);
                cells += inside ? 1 : 0;
            }

            return cells;
        }

        private static List<Cell> BeforeApproach(List<Cell> walk, int approach) => walk.GetRange(0, Math.Max(0, walk.Count - 1 - approach));

        private static bool Reaches(Cell cell, List<Cell> road, float reach)
        {
            foreach (Cell on in road)
            {
                int dx = on.X - cell.X;
                int dy = on.Y - cell.Y;
                if (dx * dx + dy * dy <= reach * reach)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The reach of the roster's sky gun, in cells: what "a gun covers a flight route" means here (Round88nTests holds it to the gun).</summary>
        public const float SkyGunReach = 5.5f;

        /// <summary>What high ground adds to a gun's reach (the terrain rules asset's factor; Round88nTests holds it to the asset).</summary>
        public const float HighGroundReach = 1.1f;

        // Steps a cell of flight is cut into where a route is measured against a gun's reach.
        private const int FlightSteps = 4;

        // Positional flight routes (round 88n, Remco: "once you know where the air raids are you can't lose"): every
        // route crosses a gate group's kill zone, two routes cross different groups where the map has two, and no ground
        // a gun can stand on covers both routes before the ring round the base, where every route must end.
        private static void CheckFlightRoutes(RoadLayout layout, List<List<Cell>> groups, List<string> errors)
        {
            var routes = new List<(string Name, Cell[] Route)> { ("north air route", layout.NorthAir), ("south air route", layout.SouthAir) };
            var crossed = new List<int>();
            // A flipped map measures a gate from its anchor (RoadLayout.GateAnchors).
            var anchored = new List<List<Cell>>();
            foreach (List<Cell> gates in groups)
            {
                anchored.Add(gates.ConvertAll(layout.AnchorOf));
            }

            foreach ((string name, Cell[] route) in routes)
            {
                int group = GroupUnder(route, anchored);
                crossed.Add(group);
                if (group < 0)
                {
                    errors.Add($"the {name} crosses no gate group's kill zone (within {KillZoneReach} cells of a gate)");
                }
            }

            if (groups.Count > 1 && crossed[0] >= 0 && crossed[0] == crossed[1])
            {
                errors.Add("both air routes cross the same gate group: each front needs a route of its own");
            }

            List<(float X, float Y)> north = FlightBeforeRing(layout.NorthAir, layout.Base);
            List<(float X, float Y)> south = FlightBeforeRing(layout.SouthAir, layout.Base);
            var raised = new HashSet<long>();
            foreach (LayoutPatch patch in layout.Terrain)
            {
                if (patch.Kind == LayoutTerrain.Raised)
                {
                    raised.Add(LayoutGeometry.Key(patch.Cell));
                }
            }

            foreach (Cell cell in GunGround(layout))
            {
                float reach = SkyGunReach * (raised.Contains(LayoutGeometry.Key(cell)) ? HighGroundReach : 1f);
                if (Covers(cell, north, reach) && Covers(cell, south, reach))
                {
                    errors.Add($"a sky gun at {cell} covers both air routes before the ring round the base");
                    return;
                }
            }
        }

        /// <summary>
        /// The gate group (an index into <paramref name="groups"/>) whose kill zone a flight route crosses: the group
        /// with the gate nearest the route, when that gate is within <see cref="KillZoneReach"/> of it; -1 for none.
        /// </summary>
        public static int GroupUnder(Cell[] route, List<List<Cell>> groups)
        {
            int best = -1;
            float nearest = KillZoneReach;
            List<(float X, float Y)> flight = Flight(route);
            for (int g = 0; g < groups.Count; g++)
            {
                foreach (Cell gate in groups[g])
                {
                    foreach ((float x, float y) in flight)
                    {
                        float distance = (float)Math.Sqrt((x - gate.X) * (x - gate.X) + (y - gate.Y) * (y - gate.Y));
                        if (distance <= nearest && (best != g || distance < nearest))
                        {
                            nearest = distance;
                            best = g;
                        }
                    }
                }
            }

            return best;
        }

        // A flight route as points, a quarter of a cell apart.
        private static List<(float X, float Y)> Flight(Cell[] route)
        {
            var points = new List<(float X, float Y)>();
            for (int i = 1; i < route.Length; i++)
            {
                int steps = FlightSteps * Math.Max(1, Math.Max(Math.Abs(route[i].X - route[i - 1].X), Math.Abs(route[i].Y - route[i - 1].Y)));
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    points.Add((route[i - 1].X + (route[i].X - route[i - 1].X) * t, route[i - 1].Y + (route[i].Y - route[i - 1].Y) * t));
                }
            }

            return points;
        }

        // The part of a route outside the ring round the base: inside it every route is the base's own to answer.
        private static List<(float X, float Y)> FlightBeforeRing(Cell[] route, Cell at)
        {
            List<(float X, float Y)> points = Flight(route);
            points.RemoveAll(p => Math.Max(Math.Abs(p.X - at.X), Math.Abs(p.Y - at.Y)) <= BaseRing);
            return points;
        }

        private static bool Covers(Cell cell, List<(float X, float Y)> flight, float reach)
        {
            foreach ((float x, float y) in flight)
            {
                if ((x - cell.X) * (x - cell.X) + (y - cell.Y) * (y - cell.Y) <= reach * reach)
                {
                    return true;
                }
            }

            return false;
        }

        // Every cell a gun may stand on as the layout knows it: open ground that is no road, no liquid and not closed
        // with the approach, and the second line's cells inside the closed ground.
        private static List<Cell> GunGround(RoadLayout layout)
        {
            HashSet<long> road = AllRoadCells(layout);
            var closed = new HashSet<long>();
            foreach (Cell cell in layout.Sealed)
            {
                closed.Add(LayoutGeometry.Key(cell));
            }

            foreach (LayoutPatch patch in layout.Terrain)
            {
                if (LayoutTerrain.IsLiquid(patch.Kind))
                {
                    closed.Add(LayoutGeometry.Key(patch.Cell));
                }
            }

            foreach (Cell cell in layout.SecondLine)
            {
                closed.Remove(LayoutGeometry.Key(cell));
            }

            foreach (Cell cell in layout.EmergencySpots)
            {
                closed.Remove(LayoutGeometry.Key(cell));
            }

            var ground = new List<Cell>();
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    var cell = new Cell(x, y);
                    long key = LayoutGeometry.Key(cell);
                    if (!road.Contains(key) && !closed.Contains(key))
                    {
                        ground.Add(cell);
                    }
                }
            }

            return ground;
        }

        // Nests: the asked number, off the road, in their own liquid, joining the road early, never beside the base.
        private static void CheckNests(RoadLayout layout, LayoutSpec spec, List<Cell> walk, List<string> errors)
        {
            int wanted = 0;
            foreach (NestCount count in spec.Nests)
            {
                wanted += count.Count;
            }

            if (layout.Nests.Count != wanted)
            {
                errors.Add($"{layout.Nests.Count} nests placed, the spec asks {wanted}");
            }

            HashSet<long> road = AllRoadCells(layout);
            var terrain = new Dictionary<long, int>();
            foreach (LayoutPatch patch in layout.Terrain)
            {
                terrain[LayoutGeometry.Key(patch.Cell)] = patch.Kind;
            }

            foreach (LayoutNest nest in layout.Nests)
            {
                long key = LayoutGeometry.Key(nest.Cell);
                if (road.Contains(key))
                {
                    errors.Add($"{nest.Element} nest at {nest.Cell} lies on the road");
                }

                int kind = LayoutTerrain.KindOf(nest.Element);
                terrain.TryGetValue(key, out int under);
                if (LayoutTerrain.IsLiquid(kind) ? under != kind : LayoutTerrain.IsLiquid(under))
                {
                    errors.Add($"{nest.Element} nest at {nest.Cell} sits in the wrong ground");
                }

                float share = LayoutGeometry.Nearest(walk, nest.Cell, out _) / (float)Math.Max(1, walk.Count - 1);
                if (share > MaxNestShare)
                {
                    errors.Add($"{nest.Element} nest at {nest.Cell} joins the road {share:P0} of the way, at most {MaxNestShare:P0}");
                }

                if (LayoutGeometry.Chebyshev(nest.Cell, layout.Base) < NestBaseClearance)
                {
                    errors.Add($"{nest.Element} nest at {nest.Cell} lies next to the base");
                }
            }
        }

        // C2-F6, sinkholes: on the grid, off the road, on plain ground, near the road, away from the base and from every
        // other nest; open after a quiet wave and their warning; and at least one gate still stands between where their
        // creatures join the main road and the base (behind gate 1 is allowed by design, behind the last is not).
        private static void CheckSinkholes(RoadLayout layout, List<Cell> walk, List<string> errors)
        {
            if (layout.Sinkholes.Count == 0)
            {
                return;
            }

            HashSet<long> road = AllRoadCells(layout);
            var terrain = new Dictionary<long, int>();
            foreach (LayoutPatch patch in layout.Terrain)
            {
                terrain[LayoutGeometry.Key(patch.Cell)] = patch.Kind;
            }

            int lastGate = -1;
            foreach (Cell gate in layout.Gates)
            {
                int index = LayoutGeometry.Nearest(walk, gate, out int distanceSquared);
                lastGate = distanceSquared <= FrontLedger.GateOnRoadCells * FrontLedger.GateOnRoadCells ? Math.Max(lastGate, index) : lastGate;
            }

            for (int i = 0; i < layout.Sinkholes.Count; i++)
            {
                LayoutSinkhole sinkhole = layout.Sinkholes[i];
                Cell cell = sinkhole.Cell;
                string name = $"{sinkhole.Element} sinkhole at {cell}";
                if (cell.X < 0 || cell.Y < 0 || cell.X >= layout.Width || cell.Y >= layout.Height)
                {
                    errors.Add($"{name} lies off the grid");
                    continue;
                }

                if (road.Contains(LayoutGeometry.Key(cell)))
                {
                    errors.Add($"{name} lies on the road");
                }

                if (terrain.TryGetValue(LayoutGeometry.Key(cell), out int kind) && kind != LayoutTerrain.Ground)
                {
                    errors.Add($"{name} sits in terrain kind {kind}, not on plain ground");
                }

                if (sinkhole.OpensAtWave < MinSinkholeWave)
                {
                    errors.Add($"{name} opens at wave {sinkhole.OpensAtWave}, before wave {MinSinkholeWave}: no quiet wave and {SinkholeWarnWaves} waves of warning");
                }

                if (LayoutGeometry.Chebyshev(cell, layout.Base) < NestBaseClearance)
                {
                    errors.Add($"{name} lies next to the base");
                }

                int join = LayoutGeometry.Nearest(walk, cell, out int fromRoad);
                if (fromRoad > SinkholeRoadReach * SinkholeRoadReach)
                {
                    errors.Add($"{name} lies more than {SinkholeRoadReach} cells from the road");
                }

                if (join >= lastGate)
                {
                    errors.Add($"{name} joins the road behind its last gate: no gate holds what comes out of it");
                }

                CheckSinkholeSpacing(layout, i, name, errors);
            }
        }

        private static void CheckSinkholeSpacing(RoadLayout layout, int index, string name, List<string> errors)
        {
            Cell cell = layout.Sinkholes[index].Cell;
            foreach (LayoutNest nest in layout.Nests)
            {
                if (LayoutGeometry.Chebyshev(cell, nest.Cell) < SinkholeSpacing)
                {
                    errors.Add($"{name} lies within {SinkholeSpacing} cells of the {nest.Element} nest at {nest.Cell}");
                }
            }

            for (int other = 0; other < index; other++)
            {
                if (LayoutGeometry.Chebyshev(cell, layout.Sinkholes[other].Cell) < SinkholeSpacing)
                {
                    errors.Add($"{name} lies within {SinkholeSpacing} cells of the sinkhole at {layout.Sinkholes[other].Cell}");
                }
            }
        }

        // Terrain stays off the road, liquid keeps clear of the gates, and every element covers about the share asked.
        private static void CheckTerrain(RoadLayout layout, LayoutSpec spec, List<string> errors)
        {
            HashSet<long> road = AllRoadCells(layout);
            var counts = new Dictionary<int, int>();
            foreach (LayoutPatch patch in layout.Terrain)
            {
                if (road.Contains(LayoutGeometry.Key(patch.Cell)))
                {
                    errors.Add($"terrain at {patch.Cell} lies on the road");
                }

                if (LayoutTerrain.IsLiquid(patch.Kind))
                {
                    foreach (Cell gate in layout.Gates)
                    {
                        if (LayoutGeometry.Chebyshev(gate, patch.Cell) <= 1)
                        {
                            errors.Add($"liquid at {patch.Cell} touches the gate at {gate}");
                        }
                    }
                }

                counts.TryGetValue(patch.Kind, out int count);
                counts[patch.Kind] = count + 1;
            }

            int cells = layout.Width * layout.Height;
            foreach (TerrainShare share in spec.Terrain)
            {
                int kind = LayoutTerrain.KindOf(share.Element);
                int target = (int)Math.Round(share.Share * cells);
                if (kind == LayoutTerrain.Ground || target < MinTerrainCells)
                {
                    continue;
                }

                counts.TryGetValue(kind, out int count);
                if (count < target * TerrainShareLow || count > target * TerrainShareHigh)
                {
                    errors.Add($"{share.Element} covers {count} cells, the spec asks about {target}");
                }
            }
        }

        private static HashSet<long> AllRoadCells(RoadLayout layout)
        {
            return layout.RoadCells();
        }

        /// <summary>One straight leg of a road and the cells its corridor covers.</summary>
        private sealed class Segment
        {
            private readonly int _road;
            private readonly Cell _from;
            private readonly Cell _to;

            public Segment(int road, Cell from, Cell to, List<Cell> cells)
            {
                _road = road;
                _from = from;
                _to = to;
                Cells = cells;
            }

            public List<Cell> Cells { get; }

            // Legs that share an end cell are joined (one after the other, or at a junction), so they may touch.
            public bool Touches(Segment other) =>
                LayoutGeometry.Same(_from, other._from) || LayoutGeometry.Same(_from, other._to) ||
                LayoutGeometry.Same(_to, other._from) || LayoutGeometry.Same(_to, other._to) ||
                (_road != other._road && (Contains(other._to) || other.Contains(_to)));

            private bool Contains(Cell cell)
            {
                int minX = Math.Min(_from.X, _to.X);
                int maxX = Math.Max(_from.X, _to.X);
                int minY = Math.Min(_from.Y, _to.Y);
                int maxY = Math.Max(_from.Y, _to.Y);
                return cell.X >= minX && cell.X <= maxX && cell.Y >= minY && cell.Y <= maxY;
            }

            public override string ToString() => $"{_from}-{_to}";
        }
    }
}
