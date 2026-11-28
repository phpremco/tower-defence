using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Balance;
using Game.Editor;

namespace LayoutLab
{
    /// <summary>
    /// The pure layout generator on the real level specs, outside Unity (S5 round A).
    ///   dotnet run --project Tools/LayoutLab -- map C1_08     the first attempt that passes the checks, drawn in text
    ///   dotnet run --project Tools/LayoutLab -- flip C1_03    the proof of LayoutFlip: the level laid out as written
    ///                                                         and mirrored, cell sets, counts, checks and shape compared
    ///   dotnet run --project Tools/LayoutLab -- all           the checks on every campaign spec
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            string command = args.Length > 0 ? args[0] : "all";
            if (command == "all")
            {
                return All();
            }

            if (command == "lint")
            {
                return ScriptLint.Run();
            }

            CampaignLevelSpec spec = args.Length > 1 ? Levels().Find(l => l.Key == args[1]) : null;
            if (spec == null)
            {
                Console.WriteLine("no level spec " + (args.Length > 1 ? args[1] : "(none given)"));
                return 1;
            }

            if (command == "why")
            {
                // Every attempt up to the first fair one, with what the checks said: why a level is not attempt 0.
                for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
                {
                    List<string> errors = LayoutChecks.Check(RoadGenerator.Build(spec.Layout, attempt), spec.Layout, BalanceRules.Default);
                    Console.WriteLine($"attempt {attempt}: {(errors.Count == 0 ? "fair" : string.Join("; ", errors))}");
                    if (errors.Count == 0)
                    {
                        break;
                    }
                }

                return 0;
            }

            return command == "flip" ? Flip(spec) : Map(spec);
        }

        // Every level a spec exists for: the campaign's, and the drafted ones (levels 11 to 20) while they wait outside it.
        private static List<CampaignLevelSpec> Levels()
        {
            var levels = new List<CampaignLevelSpec>(LevelSpecs.All);
            foreach (CampaignLevelSpec drafted in LevelSpecs.CrystalDrafted)
            {
                if (!levels.Exists(l => l.Key == drafted.Key))
                {
                    levels.Add(drafted);
                }
            }

            return levels;
        }

        private static int All()
        {
            int failed = 0;
            foreach (CampaignLevelSpec spec in Levels())
            {
                RoadLayout layout = FirstFair(spec.Layout, out List<string> errors);
                Console.WriteLine(layout != null ? $"{spec.Key} {spec.Name}: attempt {layout.Attempt}, layout {Fingerprint(layout)}, {Describe(layout, spec.Layout)}" : $"{spec.Key} {spec.Name}: NO FAIR LAYOUT\n  {string.Join("\n  ", errors)}");
                failed += layout == null ? 1 : 0;
            }

            return failed;
        }

        // Everything a layout holds, in one number: two runs that print the same number laid out the same map.
        private static string Fingerprint(RoadLayout layout)
        {
            var text = new StringBuilder();
            text.Append(layout.Width).Append('x').Append(layout.Height).Append(layout.BaseEdge);
            text.Append("|r").Append(string.Join(string.Empty, layout.Road)).Append("|s").Append(layout.SecondRoad != null ? string.Join(string.Empty, layout.SecondRoad) : string.Empty);
            text.Append("|n").Append(string.Join(string.Empty, layout.NorthAir)).Append("|z").Append(string.Join(string.Empty, layout.SouthAir));
            text.Append("|g").Append(string.Join(string.Empty, layout.Gates)).Append("|p").Append(string.Join(string.Empty, layout.PlazaCells));
            text.Append("|t").Append(string.Join(string.Empty, layout.Terrain.Select(p => p.Cell.ToString() + p.Kind)));
            text.Append("|N").Append(string.Join(string.Empty, layout.Nests.Select(n => n.Cell + n.Element)));
            text.Append("|c").Append(string.Join(string.Empty, layout.Sealed)).Append("|e").Append(string.Join(string.Empty, layout.EmergencySpots));
            text.Append("|l").Append(string.Join(string.Empty, layout.SecondLine)).Append("|i").Append(string.Join(string.Empty, layout.Islands));
            return LayoutRandom.Fnv(text.ToString()).ToString("x16");
        }

        private static int Map(CampaignLevelSpec spec)
        {
            RoadLayout layout = FirstFair(spec.Layout, out List<string> errors);
            if (layout == null)
            {
                Console.WriteLine($"{spec.Key}: no attempt passes. Attempt 0:\n  {string.Join("\n  ", errors)}");
                layout = RoadGenerator.Build(spec.Layout, 0);
                if (layout.Problem != null)
                {
                    return 1;
                }
            }

            Console.WriteLine($"{spec.Key} {spec.Name}: attempt {layout.Attempt}, {Describe(layout, spec.Layout)}");
            Console.WriteLine(Draw(layout));
            return 0;
        }

        private static RoadLayout FirstFair(LayoutSpec spec, out List<string> firstErrors)
        {
            firstErrors = null;
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec, attempt);
                List<string> errors = LayoutChecks.Check(layout, spec, BalanceRules.Default);
                if (errors.Count == 0)
                {
                    return layout;
                }

                firstErrors = firstErrors ?? errors;
            }

            return null;
        }

        private static string Describe(RoadLayout layout, LayoutSpec spec)
        {
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            var text = new StringBuilder($"road {walk.Count - 1}");
            if (layout.SecondRoad != null)
            {
                text.Append($", second road {LayoutGeometry.Walk(layout.SecondRoadToBase).Count - 1} to the base");
            }

            if (layout.ThirdRoad != null)
            {
                text.Append($", third road {LayoutGeometry.Walk(layout.ThirdRoadToBase).Count - 1} to the base");
            }

            text.Append($", base {layout.Base} ({layout.BaseEdge})");
            var gates = new List<string>();
            foreach (Cell gate in layout.Gates)
            {
                int index = LayoutGeometry.IndexOf(walk, gate);
                List<Cell> own = walk;
                string of = string.Empty;
                if (index < 0 && layout.SecondRoad != null && LayoutGeometry.IndexOf(LayoutGeometry.Walk(layout.SecondRoadToBase), gate) >= 0)
                {
                    own = LayoutGeometry.Walk(layout.SecondRoadToBase);
                    of = " of the second";
                }
                else if (index < 0 && layout.ThirdRoad != null)
                {
                    own = LayoutGeometry.Walk(layout.ThirdRoadToBase);
                    of = " of the third";
                }

                index = index >= 0 ? index : LayoutGeometry.IndexOf(own, gate);
                gates.Add($"{gate} {index / (float)Math.Max(1, own.Count - 1):P0}{of}");
            }

            text.Append($"\n  gates: {string.Join(", ", gates)}");
            List<List<Cell>> groups = LayoutChecks.GateGroups(layout);
            text.Append($"\n  gate groups {groups.Count}: zones {string.Join(" / ", groups.Select(g => LayoutChecks.KillZoneGround(layout, g)))} cells, largest {LayoutChecks.SpreadKillZones(layout):P0} of the build ground outside the second line");
            text.Append($"\n  second line {layout.SecondLine.Count} + {layout.EmergencySpots.Count} spots, closed {layout.Sealed.Count}, island cells {layout.Islands.Count}, nests {string.Join(" ", layout.Nests.Select(n => n.Element + n.Cell))}");
            if (spec.Forward != null)
            {
                for (int i = 0; i + 1 < spec.Forward.Islands.Length; i += 2)
                {
                    Cell a = spec.Forward.Islands[i];
                    Cell b = spec.Forward.Islands[i + 1];
                    int cells = layout.Islands.Count(c =>
                    {
                        int x = spec.Forward.Flip ? layout.Width - 1 - c.X : c.X;
                        return x >= Math.Min(a.X, b.X) && x <= Math.Max(a.X, b.X) && c.Y >= Math.Min(a.Y, b.Y) && c.Y <= Math.Max(a.Y, b.Y);
                    });
                    text.Append($"\n  island {a}-{b}: {cells} build cells");
                }
            }

            return text.ToString();
        }

        // North at the top. # road, G gate, o island build cell, s second line, e emergency spot, . open build ground,
        // : closed ground, ~ water, ^ raised, v rift, other liquids by their kind number, N nest, B base, n/z flight routes.
        private static string Draw(RoadLayout layout)
        {
            var grid = new char[layout.Width, layout.Height];
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    grid[x, y] = '.';
                }
            }

            foreach (Cell cell in layout.Sealed)
            {
                grid[cell.X, cell.Y] = ':';
            }

            foreach (LayoutPatch patch in layout.Terrain)
            {
                grid[patch.Cell.X, patch.Cell.Y] = patch.Kind == LayoutTerrain.Water ? '~' : patch.Kind == LayoutTerrain.Raised ? '^' : patch.Kind == LayoutTerrain.Rift ? 'v' : (char)('0' + patch.Kind);
            }

            foreach (Cell cell in layout.Islands)
            {
                grid[cell.X, cell.Y] = 'o';
            }

            foreach (Cell cell in layout.SecondLine)
            {
                grid[cell.X, cell.Y] = 's';
            }

            foreach (Cell cell in layout.EmergencySpots)
            {
                grid[cell.X, cell.Y] = 'e';
            }

            foreach (long key in RoadCells(layout))
            {
                int x = (int)(key >> 32);
                int y = (int)(key & 0xffffffffL);
                if (x >= 0 && y >= 0 && x < layout.Width && y < layout.Height)
                {
                    grid[x, y] = '#';
                }
            }

            foreach (Cell[] route in new[] { layout.NorthAir, layout.SouthAir })
            {
                char mark = route == layout.NorthAir ? 'n' : 'z';
                for (int i = 1; i < route.Length; i++)
                {
                    int steps = Math.Max(1, Math.Max(Math.Abs(route[i].X - route[i - 1].X), Math.Abs(route[i].Y - route[i - 1].Y)));
                    for (int s = 0; s <= steps; s++)
                    {
                        int x = route[i - 1].X + (route[i].X - route[i - 1].X) * s / steps;
                        int y = route[i - 1].Y + (route[i].Y - route[i - 1].Y) * s / steps;
                        if (grid[x, y] == '~' || grid[x, y] == ':')
                        {
                            grid[x, y] = mark;
                        }
                    }
                }
            }

            foreach (LayoutNest nest in layout.Nests)
            {
                grid[nest.Cell.X, nest.Cell.Y] = 'N';
            }

            foreach (Cell gate in layout.Gates)
            {
                grid[gate.X, gate.Y] = 'G';
            }

            grid[layout.Base.X, layout.Base.Y] = 'B';
            var text = new StringBuilder();
            for (int y = layout.Height - 1; y >= 0; y--)
            {
                text.Append($"{y,2} ");
                for (int x = 0; x < layout.Width; x++)
                {
                    text.Append(grid[x, y]);
                }

                text.Append('\n');
            }

            text.Append("   ");
            for (int x = 0; x < layout.Width; x++)
            {
                text.Append(x % 10);
            }

            return text.ToString();
        }

        private static HashSet<long> RoadCells(RoadLayout layout)
        {
            return layout.RoadCells();
        }

        // ---- the proof of the flip ---------------------------------------------------------------------------------

        private static int Flip(CampaignLevelSpec spec)
        {
            if (spec.Layout.Forward == null)
            {
                Console.WriteLine($"{spec.Key} is no forward-defence map: nothing to flip");
                return 1;
            }

            bool written = spec.Layout.Forward.Flip;
            spec.Layout.Forward.Flip = false;
            RoadLayout east = FirstFair(spec.Layout, out List<string> eastErrors);
            if (east == null)
            {
                Console.WriteLine($"{spec.Key}: no fair layout as written\n  {string.Join("\n  ", eastErrors)}");
                return 1;
            }

            spec.Layout.Forward.Flip = true;
            RoadLayout west = RoadGenerator.Build(spec.Layout, east.Attempt);
            List<string> westErrors = LayoutChecks.Check(west, spec.Layout, BalanceRules.Default);
            spec.Layout.Forward.Flip = written;

            int failed = 0;
            Console.WriteLine($"{spec.Key} {spec.Name}, attempt {east.Attempt}: as written (base {east.Base}, {east.BaseEdge}) against flipped (base {west.Base}, {west.BaseEdge})");
            failed += Same("road cells (corridor, plaza)", Mirrored(east, RoadCells(east).Select(Cell)), RoadCells(west).Select(Cell));
            failed += Same("closed cells", Mirrored(east, east.Sealed), west.Sealed);
            failed += Same("second line", Mirrored(east, east.SecondLine), west.SecondLine);
            failed += Same("emergency spots", Mirrored(east, east.EmergencySpots), west.EmergencySpots);
            failed += Same("island cells", Mirrored(east, east.Islands), west.Islands);
            failed += Same("terrain cells", Mirrored(east, east.Terrain.Select(p => p.Cell)), west.Terrain.Select(p => p.Cell));
            failed += Same("nests", Mirrored(east, east.Nests.Select(n => n.Cell)), west.Nests.Select(n => n.Cell));
            failed += Same("gun ground", Mirrored(east, Ground(east)), Ground(west));

            HashSet<long> westRoad = RoadCells(west);
            int offRoad = west.Gates.Count(g => !westRoad.Contains(LayoutGeometry.Key(g)));
            Console.WriteLine($"  gates on the mirrored road: {west.Gates.Count - offRoad} of {west.Gates.Count}{(offRoad == 0 ? string.Empty : "  DIFFERENT")}");
            failed += offRoad;

            Console.WriteLine($"  checks on the flipped layout: {(westErrors.Count == 0 ? "pass" : "FAIL\n    " + string.Join("\n    ", westErrors))}");
            failed += westErrors.Count;

            Console.WriteLine("  as written:  " + Describe(east, spec.Layout).Replace("\n", "\n  "));
            Console.WriteLine("  flipped:     " + Describe(west, spec.Layout).Replace("\n", "\n  "));
            failed += Counts("kill zones per gate group", LayoutChecks.GateGroups(east).Select(g => LayoutChecks.KillZoneGround(east, g)), LayoutChecks.GateGroups(west).Select(g => LayoutChecks.KillZoneGround(west, g)));

            LevelShape a = Shape(east);
            LevelShape b = Shape(west);
            BalanceRules rules = BalanceRules.Default;
            Console.WriteLine($"  shape as written: {ShapeText(a, rules)}");
            Console.WriteLine($"  shape flipped:    {ShapeText(b, rules)}");
            bool sameVerdicts = a.GroundFronts(rules.TrunkReference) == b.GroundFronts(rules.TrunkReference) && a.Lanes.Count == b.Lanes.Count && a.Gates.Count == b.Gates.Count
                && a.Gates.Select(g => (g.PathIndex, g.OnTrunk)).SequenceEqual(b.Gates.Select(g => (g.PathIndex, g.OnTrunk)));
            Console.WriteLine($"  fronts, lanes, and each gate's lane and trunk flag: {(sameVerdicts ? "same" : "DIFFERENT")}");
            failed += sameVerdicts ? 0 : 1;
            float worst = 0f;
            for (int i = 0; i < a.Lanes.Count && i < b.Lanes.Count; i++)
            {
                worst = Math.Max(worst, Math.Abs(a.Lanes[i].Length - b.Lanes[i].Length) / a.Lanes[i].Length);
            }

            Console.WriteLine($"  walked length differs by at most {worst:P1} (the mirror walks the road's other row: a cell per turn)");
            Console.WriteLine(failed == 0 ? "  PROVEN: the flipped map is the mirror of the map as written" : $"  NOT PROVEN: {failed} difference(s)");
            Console.WriteLine(Draw(east));
            Console.WriteLine(Draw(west));
            return failed;
        }

        private static Cell Cell(long key) => new Cell((int)(key >> 32), (int)(key & 0xffffffffL));

        private static IEnumerable<Cell> Mirrored(RoadLayout layout, IEnumerable<Cell> cells) => cells.Select(c => LayoutFlip.Across(layout, c));

        private static int Same(string name, IEnumerable<Cell> expected, IEnumerable<Cell> actual)
        {
            var a = new HashSet<long>(expected.Select(LayoutGeometry.Key));
            var b = new HashSet<long>(actual.Select(LayoutGeometry.Key));
            bool same = a.SetEquals(b);
            Console.WriteLine($"  {name}: {a.Count} against {b.Count}, {(same ? "the mirror" : "DIFFERENT")}");
            return same ? 0 : 1;
        }

        private static int Counts(string name, IEnumerable<int> expected, IEnumerable<int> actual)
        {
            int[] a = expected.ToArray();
            int[] b = actual.ToArray();
            bool same = a.SequenceEqual(b);
            Console.WriteLine($"  {name}: {string.Join(" / ", a)} against {string.Join(" / ", b)}{(same ? string.Empty : "  DIFFERENT")}");
            return same ? 0 : 1;
        }

        // Every cell a gun may stand on: no road, no liquid, not closed, plus the second line and the spots.
        private static List<Cell> Ground(RoadLayout layout)
        {
            HashSet<long> closed = RoadCells(layout);
            closed.UnionWith(layout.Sealed.Select(LayoutGeometry.Key));
            closed.UnionWith(layout.Terrain.Where(p => LayoutTerrain.IsLiquid(p.Kind)).Select(p => LayoutGeometry.Key(p.Cell)));
            closed.ExceptWith(layout.SecondLine.Select(LayoutGeometry.Key));
            closed.ExceptWith(layout.EmergencySpots.Select(LayoutGeometry.Key));
            var ground = new List<Cell>();
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    if (!closed.Contains(LayoutGeometry.Key(x, y)))
                    {
                        ground.Add(new Cell(x, y));
                    }
                }
            }

            return ground;
        }

        private static LevelShape Shape(RoadLayout layout)
        {
            var roads = new List<RoadInput> { new RoadInput { PathIndex = 0, Waypoints = layout.Road } };
            if (layout.SecondRoad != null)
            {
                roads.Add(new RoadInput { PathIndex = 3, Waypoints = layout.SecondRoadToBase });
            }

            return LevelShape.Build(roads, layout.Gates, layout.Nests.Select(n => n.Cell).ToArray(), null);
        }

        private static string ShapeText(LevelShape shape, BalanceRules rules) =>
            $"fronts {shape.GroundFronts(rules.TrunkReference)}, lanes {string.Join(" ", shape.Lanes.Select(l => $"{l.Length:0}/trunk {l.TrunkShare:0.00}"))}, gates {string.Join(" ", shape.Gates.Select(g => $"{g.PathIndex}@{g.Progress:0.000}"))}, nests {string.Join(" ", shape.NestRemaining.Select(n => n.ToString("0.00")))}";
    }
}
