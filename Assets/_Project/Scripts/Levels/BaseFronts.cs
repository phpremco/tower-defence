using System.Collections.Generic;
using Game.Balance;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// C2-F1: the fronts of a level's base, read from its roads. On a split centre base (<see cref="SplitBase"/>) the main
    /// road ends at the base walking one way and another road ends at it walking the other way, on the cell
    /// <see cref="SplitBase.FacingEnd"/> names; the base then stands between the two road ends and has a front per road
    /// (a turret side, a hero post, a doorstep). Nothing is stored for it: every level whose roads all end on the main
    /// road's last cell has the one front it always had, and every reader below returns what it returned before.
    /// </summary>
    public static class BaseFronts
    {
        /// <summary>
        /// The ground paths that reach the base on a side of their own: the main road's path first, then on a split base
        /// every road that ends facing it, in the level's order. One entry on every other level (none without a road).
        /// </summary>
        public static List<int> ApproachPaths(LevelDefinition level)
        {
            var paths = new List<int>();
            EnemyPath[] all = level.Paths;
            int main = -1;
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].Flying && all[i].Waypoints != null && all[i].Waypoints.Length >= 2)
                {
                    main = i;
                    break;
                }
            }

            if (main < 0)
            {
                return paths;
            }

            paths.Add(main);
            Cell[] mainCells = Cells(all[main].Waypoints);
            for (int i = main + 1; i < all.Length; i++)
            {
                if (!all[i].Flying && all[i].Waypoints != null && SplitBase.EndsFacing(mainCells, Cells(all[i].Waypoints), level.RoadWidth))
                {
                    paths.Add(i);
                }
            }

            return paths;
        }

        /// <summary>True on a split centre base: more than one road reaches the base on a side of its own.</summary>
        public static bool IsSplit(LevelDefinition level) => ApproachPaths(level).Count > 1;

        /// <summary>The cell a path ends on (the base's doorstep on its side).</summary>
        public static Vector2Int EndOf(LevelDefinition level, int path)
        {
            Vector2Int[] waypoints = level.Paths[path].Waypoints;
            return waypoints[waypoints.Length - 1];
        }

        /// <summary>The direction a path's walkers come at the base in, along its last leg (world, flat).</summary>
        public static Vector3 InboundAt(LevelDefinition level, int path) => level.Road.DirectionAt(EndOf(level, path));

        /// <summary>True when a road cell lies on the last stretch of a road that reaches the base on its own side, within the given world distance of its end.</summary>
        public static bool NearAnyDoorstep(LevelDefinition level, Vector2Int cell, float distance)
        {
            Vector3 at = level.Road.CentreOf(cell);
            foreach (int path in ApproachPaths(level))
            {
                if (Vector3.Distance(at, level.Road.CentreOf(EndOf(level, path))) <= distance)
                {
                    return true;
                }
            }

            return false;
        }

        private static Cell[] Cells(Vector2Int[] waypoints)
        {
            var cells = new Cell[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++)
            {
                cells[i] = new Cell(waypoints[i].x, waypoints[i].y);
            }

            return cells;
        }
    }
}
