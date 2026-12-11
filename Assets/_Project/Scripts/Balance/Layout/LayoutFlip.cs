using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// Mirrors a finished layout west to east, so a map written with its base on the east edge plays with the base on
    /// the west edge (S5, D12). It mirrors the result, not the inputs: a wide road takes its extra rows on the right
    /// hand of travel, and a mirrored walk has the other hand, so the mirrored centre line is the mirror of the far row
    /// of the road as it was drawn. Every road cell, gate, nest, terrain patch and build cell then lies exactly where
    /// the mirror puts it; only the walked line is the road's other row, which is a cell shorter or longer per turn.
    /// </summary>
    public static class LayoutFlip
    {
        public static void Mirror(RoadLayout layout)
        {
            int width = layout.RoadWidth;
            Cell[] main = layout.Road;
            Cell[] side = layout.SecondRoad;
            Cell junctionShift = side != null && side.Length > 1 ? Far(LastRight(side), width) : new Cell(0, 0);
            Cell? junction = side != null && side.Length > 1 ? side[side.Length - 1] : (Cell?)null;

            layout.GateAnchors.Clear();
            for (int i = 0; i < layout.Gates.Count; i++)
            {
                layout.GateAnchors.Add(Across(layout, layout.Gates[i]));
                layout.Gates[i] = MirrorGate(layout, layout.Gates[i]);
            }

            layout.Road = MirrorRoad(layout, main, junction, junctionShift, joins: false);
            if (side != null)
            {
                Cell mainRight = Far(RightAt(main, LayoutGeometry.IndexOf(main, junction.Value)), width);
                layout.SecondRoad = MirrorRoad(layout, side, junction, mainRight, joins: true);
            }

            layout.NorthAir = MirrorRoute(layout, layout.NorthAir);
            layout.SouthAir = MirrorRoute(layout, layout.SouthAir);
            MirrorCells(layout, layout.PlazaCells);
            MirrorCells(layout, layout.Sealed);
            MirrorCells(layout, layout.EmergencySpots);
            MirrorCells(layout, layout.SecondLine);
            MirrorCells(layout, layout.Islands);
            MirrorCells(layout, layout.Terraces);
            MirrorCells(layout, layout.Plateaus);
            MirrorCells(layout, layout.Liquids);
            MirrorCells(layout, layout.Bare);
            for (int i = 0; i < layout.Terrain.Count; i++)
            {
                layout.Terrain[i] = new LayoutPatch(Across(layout, layout.Terrain[i].Cell), layout.Terrain[i].Kind);
            }

            for (int i = 0; i < layout.Nests.Count; i++)
            {
                layout.Nests[i] = new LayoutNest(Across(layout, layout.Nests[i].Cell), layout.Nests[i].Element);
            }

            for (int i = 0; i < layout.Sinkholes.Count; i++)
            {
                LayoutSinkhole sinkhole = layout.Sinkholes[i];
                layout.Sinkholes[i] = new LayoutSinkhole(Across(layout, sinkhole.Cell), sinkhole.Element, sinkhole.OpensAtWave);
            }

            layout.BaseEdge = layout.BaseEdge == BaseEdge.East ? BaseEdge.West : BaseEdge.East;
        }

        /// <summary>The cell the mirror puts a cell on.</summary>
        public static Cell Across(RoadLayout layout, Cell cell) => new Cell(layout.Width - 1 - cell.X, cell.Y);

        // A corner moves to the far row of both its legs; an end and a waypoint on a straight stretch to the far row of
        // their one direction. The junction is a corner for both roads: each takes the other's far row as well.
        private static Cell[] MirrorRoad(RoadLayout layout, Cell[] road, Cell? junction, Cell junctionShift, bool joins)
        {
            var mirrored = new Cell[road.Length];
            for (int i = 0; i < road.Length; i++)
            {
                Cell shift = Far(RightAt(road, i), layout.RoadWidth);
                bool atJunction = junction.HasValue && LayoutGeometry.Same(road[i], junction.Value) && (joins ? i == road.Length - 1 : true);
                if (atJunction)
                {
                    shift = new Cell(shift.X + junctionShift.X, shift.Y + junctionShift.Y);
                }

                mirrored[i] = Across(layout, new Cell(road[i].X + shift.X, road[i].Y + shift.Y));
            }

            return mirrored;
        }

        // The sum of the right hands of the legs that meet at a waypoint (one hand where both legs run the same way).
        private static Cell RightAt(Cell[] road, int index)
        {
            Cell incoming = index > 0 ? LayoutGeometry.RightOf(LayoutGeometry.Step(road[index - 1], road[index])) : new Cell(0, 0);
            Cell outgoing = index < road.Length - 1 ? LayoutGeometry.RightOf(LayoutGeometry.Step(road[index], road[index + 1])) : new Cell(0, 0);
            return LayoutGeometry.Same(incoming, outgoing) ? incoming : new Cell(incoming.X + outgoing.X, incoming.Y + outgoing.Y);
        }

        private static Cell LastRight(Cell[] road) => LayoutGeometry.RightOf(LayoutGeometry.Step(road[road.Length - 2], road[road.Length - 1]));

        private static Cell Far(Cell right, int width) => new Cell(right.X * (width - 1), right.Y * (width - 1));

        // A gate stands on the walked row of its leg; the mirror walks the leg's far row.
        private static Cell MirrorGate(RoadLayout layout, Cell gate)
        {
            foreach (Cell[] road in new[] { layout.Road, layout.SecondRoad })
            {
                List<Cell> walk = road != null ? LayoutGeometry.Walk(road) : null;
                int index = walk != null ? LayoutGeometry.IndexOf(walk, gate) : -1;
                if (index > 0)
                {
                    Cell shift = Far(LayoutGeometry.RightOf(LayoutGeometry.Step(walk[index - 1], walk[index])), layout.RoadWidth);
                    return Across(layout, new Cell(gate.X + shift.X, gate.Y + shift.Y));
                }
            }

            return Across(layout, gate);
        }

        // A flight route ends over the base, which moved with the main road.
        private static Cell[] MirrorRoute(RoadLayout layout, Cell[] route)
        {
            var mirrored = new Cell[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                mirrored[i] = i == route.Length - 1 ? layout.Base : Across(layout, route[i]);
            }

            return mirrored;
        }

        private static void MirrorCells(RoadLayout layout, List<Cell> cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                cells[i] = Across(layout, cells[i]);
            }
        }
    }
}
