using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;

/// <summary>
/// S5 round M6b: LayoutLab's map in the stage (no dotnet on this machine). Tools/PlayTest/rM6b_map_arg.txt holds
/// "C1_19" (the first fair attempt as the level is written) or "C1_18 east" (with Flip off: the map as written before
/// the mirror) or "C1_18 west" (its mirror from the same attempt, as RoundATests builds it). Marks: # road, s second line, e emergency spot, N nest, G gate, B base, ~ water, ^ raised, v rift,
/// : closed, digits other terrain. Run: bash Tools/PlayTest/stage.sh run rM6b_map.cs rM6bMap.Run
/// </summary>
public static class rM6bMap
{
    public static string Run()
    {
        string[] arg = System.IO.File.ReadAllText("Tools/PlayTest/rM6b_map_arg.txt").Trim().Split(' ');
        CampaignLevelSpec spec = LevelSpecs.ByKey(arg[0]);
        bool written = spec.Layout.Forward != null && spec.Layout.Forward.Flip;
        if (arg.Length > 1 && (arg[1] == "east" || arg[1] == "west"))
        {
            spec.Layout.Forward.Flip = false;
        }

        var text = new StringBuilder();
        RoadLayout layout = null;
        for (int attempt = 0; attempt < RoadGenerator.Attempts && layout == null; attempt++)
        {
            RoadLayout candidate = RoadGenerator.Build(spec.Layout, attempt);
            List<string> errors = LayoutChecks.Check(candidate, spec.Layout, BalanceRules.Default);
            if (errors.Count == 0)
            {
                layout = candidate;
            }
            else if (attempt == 0)
            {
                text.Append("attempt 0: ").Append(string.Join("; ", errors)).Append('\n');
            }
        }

        if (layout != null && arg.Length > 1 && arg[1] == "west")
        {
            // RoundATests: the mirror built from the attempt the map as written passes on (checked, not searched).
            spec.Layout.Forward.Flip = true;
            layout = RoadGenerator.Build(spec.Layout, layout.Attempt);
            text.Append("mirror: ").Append(string.Join("; ", LayoutChecks.Check(layout, spec.Layout, BalanceRules.Default))).Append('\n');
        }

        if (spec.Layout.Forward != null)
        {
            spec.Layout.Forward.Flip = written;
        }

        if (layout == null)
        {
            return text.Append("no fair attempt").ToString();
        }

        text.Append($"{spec.Key} attempt {layout.Attempt}, base {layout.Base}, gates {string.Join(" ", layout.Gates)}, nests ");
        foreach (LayoutNest nest in layout.Nests)
        {
            text.Append(nest.Cell).Append(nest.Element).Append(' ');
        }

        text.Append($"\nsecond line {string.Join(" ", layout.SecondLine)}\nemergency {string.Join(" ", layout.EmergencySpots)}\n");
        text.Append(Draw(layout));
        return text.ToString();
    }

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

        foreach (Cell cell in layout.SecondLine)
        {
            grid[cell.X, cell.Y] = 's';
        }

        foreach (Cell cell in layout.EmergencySpots)
        {
            grid[cell.X, cell.Y] = 'e';
        }

        foreach (long key in layout.RoadCells())
        {
            int x = (int)(key >> 32);
            int y = (int)(key & 0xffffffffL);
            if (x >= 0 && y >= 0 && x < layout.Width && y < layout.Height)
            {
                grid[x, y] = '#';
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
}
