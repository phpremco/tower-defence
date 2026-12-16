using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// C2-F1, the split centre base (<see cref="BaseEdge.CentreSplit"/>): the base stands in the middle of the map and every
    /// road reaches it from its own side; no two roads share a cell. The main road ends at the base cell walking one way;
    /// another road ends at the base walking the opposite way, its corridor lined up with the main road's and
    /// <see cref="Gap"/> rungs beyond its end, where the base stands. Shared by the generator, the checks, the balance
    /// model and the game, so they all agree on which road ends at the base. A map without such a road is no split map,
    /// and nothing of this class changes how it is read.
    /// </summary>
    public static class SplitBase
    {
        /// <summary>Rungs between the main road's last rung and the facing road's last rung: the ground the base stands on.</summary>
        public const int Gap = 2;

        /// <summary>
        /// The cell a road that reaches the base from the side facing the main road ends on: past the base cell by
        /// <see cref="Gap"/> along the main road's last step, and shifted across by the road's width so the two
        /// corridors (each widening to its own right) cover the same rows.
        /// </summary>
        public static Cell FacingEnd(Cell baseCell, Cell lastStep, int roadWidth)
        {
            Cell right = LayoutGeometry.RightOf(lastStep);
            int across = Math.Max(1, roadWidth) - 1;
            return new Cell(baseCell.X + lastStep.X * Gap + right.X * across, baseCell.Y + lastStep.Y * Gap + right.Y * across);
        }

        /// <summary>The main road's last step (towards the base), or no step for a road of fewer than two corners.</summary>
        public static Cell LastStep(IReadOnlyList<Cell> road) =>
            road != null && road.Count >= 2 ? LayoutGeometry.Step(road[road.Count - 2], road[road.Count - 1]) : new Cell(0, 0);

        /// <summary>
        /// True when a road reaches the base from the side facing the main road: it ends on <see cref="FacingEnd"/> and
        /// walks its last leg against the main road's last step.
        /// </summary>
        public static bool EndsFacing(IReadOnlyList<Cell> main, IReadOnlyList<Cell> road, int roadWidth)
        {
            if (main == null || road == null || main.Count < 2 || road.Count < 2)
            {
                return false;
            }

            Cell step = LastStep(main);
            Cell own = LastStep(road);
            Cell end = FacingEnd(main[main.Count - 1], step, roadWidth);
            return LayoutGeometry.Same(road[road.Count - 1], end) && own.X == -step.X && own.Y == -step.Y;
        }

        /// <summary>
        /// C3-F6: the cell a road that reaches the base from the side ends on. The base stands between the main road's end and
        /// <see cref="FacingEnd"/>; this road walks at it across, its corridor centred on that ground, and stops on the
        /// rung beside the base. <paramref name="lastStep"/> is the side road's own last step.
        /// </summary>
        public static Cell SideEnd(Cell baseCell, Cell mainStep, Cell lastStep, int roadWidth)
        {
            int width = Math.Max(1, roadWidth);
            Cell mainRight = LayoutGeometry.RightOf(mainStep);
            Cell ownRight = LayoutGeometry.RightOf(lastStep);
            // Along the main road: the corridor covers the base's rung and the main road's last rung, whichever way it widens.
            int along = ownRight.X * mainStep.X + ownRight.Y * mainStep.Y > 0 ? 0 : 1;
            // Across it: the first free rung on the side the road comes from.
            bool fromRight = lastStep.X == -mainRight.X && lastStep.Y == -mainRight.Y;
            int across = fromRight ? width : -1;
            return new Cell(baseCell.X + mainStep.X * along + mainRight.X * across, baseCell.Y + mainStep.Y * along + mainRight.Y * across);
        }

        /// <summary>C3-F6: true when a road reaches the base from the side, on <see cref="SideEnd"/>, walking across the main road's last step.</summary>
        public static bool EndsBeside(IReadOnlyList<Cell> main, IReadOnlyList<Cell> road, int roadWidth)
        {
            if (main == null || road == null || main.Count < 2 || road.Count < 2)
            {
                return false;
            }

            Cell step = LastStep(main);
            Cell own = LastStep(road);
            return own.X * step.X + own.Y * step.Y == 0 && LayoutGeometry.Same(road[road.Count - 1], SideEnd(main[main.Count - 1], step, own, roadWidth));
        }

        /// <summary>C3-F6: a road with a door of its own: opposite the main road (<see cref="EndsFacing"/>) or beside it (<see cref="EndsBeside"/>).</summary>
        public static bool HasOwnDoor(IReadOnlyList<Cell> main, IReadOnlyList<Cell> road, int roadWidth) =>
            EndsFacing(main, road, roadWidth) || EndsBeside(main, road, roadWidth);

        /// <summary>
        /// The balance model's reading without the road width: a road that shares no cell with the main road and ends
        /// within <see cref="EndReach"/> cells of the base walking against the main road's last step. Every other road
        /// (one that joins the main road, or one that ends elsewhere) is read as before.
        /// </summary>
        public static bool EndsAtBaseApart(IReadOnlyList<Cell> mainWalk, IReadOnlyList<Cell> mainCorners, IReadOnlyList<Cell> roadWalk, IReadOnlyList<Cell> roadCorners)
        {
            if (mainWalk == null || roadWalk == null || mainWalk.Count == 0 || roadWalk.Count == 0 || mainCorners == null || roadCorners == null)
            {
                return false;
            }

            Cell step = LastStep(mainCorners);
            Cell own = LastStep(roadCorners);
            if ((own.X == step.X && own.Y == step.Y) || (step.X == 0 && step.Y == 0))
            {
                return false;
            }

            if (LayoutGeometry.Chebyshev(roadWalk[roadWalk.Count - 1], mainWalk[mainWalk.Count - 1]) > EndReach)
            {
                return false;
            }

            var main = new HashSet<long>();
            foreach (Cell cell in mainWalk)
            {
                main.Add(LayoutGeometry.Key(cell));
            }

            foreach (Cell cell in roadWalk)
            {
                if (main.Contains(LayoutGeometry.Key(cell)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>How far (Chebyshev) from the main road's last cell the last cell of a road that ends at the base from its own side lies, at most.</summary>
        public const int EndReach = Gap + 2;
    }
}
