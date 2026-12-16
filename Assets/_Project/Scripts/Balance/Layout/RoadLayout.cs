using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// A generated map before it becomes a level asset: the main road (ending at the base), an optional second road that
    /// ends on a junction waypoint of the main road, gates, plaza cells, the two flight routes, terrain and nests.
    /// </summary>
    public sealed class RoadLayout
    {
        public string Key = string.Empty;
        public int Attempt;
        public int Width;
        public int Height;
        public int RoadWidth = 2;

        /// <summary>Corner cells of the main road, from the spawn on the edge opposite the base to the base.</summary>
        public Cell[] Road = new Cell[0];

        /// <summary>Corner cells of the second road up to the junction, or null; its last cell is a waypoint of <see cref="Road"/>.</summary>
        public Cell[] SecondRoad;

        /// <summary>S5 draft (level 14): corner cells of a third road up to its junction, or null; its last cell is a waypoint of <see cref="Road"/>.</summary>
        public Cell[] ThirdRoad;

        public Cell[] NorthAir = new Cell[0];
        public Cell[] SouthAir = new Cell[0];
        public readonly List<Cell> Gates = new List<Cell>();
        public readonly List<Cell> PlazaCells = new List<Cell>();
        public readonly List<LayoutPatch> Terrain = new List<LayoutPatch>();
        public readonly List<LayoutNest> Nests = new List<LayoutNest>();

        /// <summary>C2-F6: the spec's sinkholes where the map has them (mirrored with a flipped map); empty on most maps.</summary>
        public readonly List<LayoutSinkhole> Sinkholes = new List<LayoutSinkhole>();

        /// <summary>
        /// Round 88i: the ground of a closed approach, where no tower stands; empty on ordinary levels. The cells that are
        /// not liquid terrain are written as the level's cleared cells (open ground without a build pad).
        /// </summary>
        public readonly List<Cell> Sealed = new List<Cell>();

        /// <summary>Round 88i: the build cells left open inside a closed approach, beside the road just before the base.</summary>
        public readonly List<Cell> EmergencySpots = new List<Cell>();

        /// <summary>Round 88j: the build cells of the second line's pockets inside a closed approach.</summary>
        public readonly List<Cell> SecondLine = new List<Cell>();

        /// <summary>
        /// S5 round A: the build ground of an island map (<see cref="ForwardDefenceSpec.Islands"/>), every cell of every
        /// island that is no road. Empty on a map of open ground.
        /// </summary>
        public readonly List<Cell> Islands = new List<Cell>();

        /// <summary>
        /// S5 round C: the raised cells of a terrace map's authored strips (<see cref="ForwardDefenceSpec.Terraces"/>);
        /// they are in <see cref="Terrain"/> as raised ground too. Empty on every other map.
        /// </summary>
        public readonly List<Cell> Terraces = new List<Cell>();

        /// <summary>The edge the base stands on; a flipped map (<see cref="LayoutFlip"/>) has it in the west.</summary>
        public BaseEdge BaseEdge = BaseEdge.East;

        /// <summary>
        /// On a flipped map, per gate (in the order of <see cref="Gates"/>) the cell its place is measured from: the
        /// mirror of the gate's cell as the map was written. A gate spans the road and its own cell is the walked row,
        /// which is the other row once the map is mirrored; measured from there a kill zone would shift a row and the
        /// mirror of a fair map could fail the checks. Empty on a map that is not flipped.
        /// </summary>
        public readonly List<Cell> GateAnchors = new List<Cell>();

        /// <summary>The cell a gate's kill zone and screen are measured from: its own, or its anchor on a flipped map.</summary>
        public Cell AnchorOf(Cell gate)
        {
            int index = LayoutGeometry.IndexOf(Gates, gate);
            return index >= 0 && index < GateAnchors.Count ? GateAnchors[index] : gate;
        }

        /// <summary>Why the generator could not lay out this attempt at all (the spec asks for more than the grid holds), or null.</summary>
        public string Problem;

        public Cell Base => Road.Length > 0 ? Road[Road.Length - 1] : new Cell(0, 0);

        /// <summary>The second road walked on to the base along the main road, as the creatures walk it; null without one.</summary>
        public Cell[] SecondRoadToBase => ToBase(SecondRoad);

        /// <summary>The third road walked on to the base along the main road; null without one.</summary>
        public Cell[] ThirdRoadToBase => ToBase(ThirdRoad);

        /// <summary>The roads that join the main road, in order (the second, the third): empty on a one-road map.</summary>
        public List<Cell[]> SideRoads
        {
            get
            {
                var roads = new List<Cell[]>();
                foreach (Cell[] road in new[] { SecondRoad, ThirdRoad })
                {
                    if (road != null && road.Length > 0)
                    {
                        roads.Add(road);
                    }
                }

                return roads;
            }
        }

        /// <summary>C2-F1: true on a map with a split centre base (<see cref="BaseEdge.CentreSplit"/>).</summary>
        public bool IsSplitBase => BaseEdge == BaseEdge.CentreSplit;

        /// <summary>
        /// C2-F1, roads as a list: every road as the creatures walk it to the base, the main road first and then the side
        /// roads in order (each walked on along the main road where it joins it; a road that ends at the base on its own
        /// side is its own walk).
        /// </summary>
        public List<Cell[]> RoadsToBase
        {
            get
            {
                var roads = new List<Cell[]> { Road };
                foreach (Cell[] side in SideRoads)
                {
                    roads.Add(ToBase(side));
                }

                return roads;
            }
        }

        /// <summary>
        /// C2-F1: the roads that reach the base on a side of their own, as the creatures walk them: the main road, and on a
        /// split map every side road that ends facing it or beside it (<see cref="SplitBase.HasOwnDoor"/>). One entry on every other map:
        /// there the side roads join the main road and the base has one front.
        /// </summary>
        public List<Cell[]> Approaches
        {
            get
            {
                var roads = new List<Cell[]> { Road };
                if (!IsSplitBase)
                {
                    return roads;
                }

                foreach (Cell[] side in SideRoads)
                {
                    if (SplitBase.HasOwnDoor(Road, side, RoadWidth))
                    {
                        roads.Add(side);
                    }
                }

                return roads;
            }
        }

        /// <summary>A side road walked on to the base along the main road, as the creatures walk it; null for no road.</summary>
        public Cell[] ToBase(Cell[] side)
        {
            if (side == null || side.Length == 0)
            {
                return null;
            }

            Cell junction = side[side.Length - 1];
            var cells = new List<Cell>(side);
            int index = LayoutGeometry.IndexOf(Road, junction);
            for (int i = index + 1; index >= 0 && i < Road.Length; i++)
            {
                cells.Add(Road[i]);
            }

            return cells.ToArray();
        }

        /// <summary>Every cell the roads cover: the corridors of the main road and the side roads, and the plaza.</summary>
        public HashSet<long> RoadCells()
        {
            HashSet<long> cells = LayoutGeometry.Corridor(Road, RoadWidth);
            foreach (Cell[] side in SideRoads)
            {
                cells.UnionWith(LayoutGeometry.Corridor(side, RoadWidth));
            }

            foreach (Cell cell in PlazaCells)
            {
                cells.Add(LayoutGeometry.Key(cell));
            }

            return cells;
        }

        /// <summary>
        /// S5 specs v2: the cells of the level's authored bare ground (<see cref="ForwardDefenceSpec.BareGround"/>).
        /// They are in <see cref="Sealed"/> too, so every reader of closed ground already knows them; this list tells
        /// the game which closed cells lie outside the approach (no ore is put there, and a view may dress them).
        /// </summary>
        public readonly List<Cell> Bare = new List<Cell>();

        /// <summary>S5 draft: the raised cells of the level's authored blocks (<see cref="ForwardDefenceSpec.Plateaus"/>); in <see cref="Terrain"/> as raised ground too.</summary>
        public readonly List<Cell> Plateaus = new List<Cell>();

        /// <summary>
        /// S5: the cells of the level's own liquid (<see cref="ForwardDefenceSpec.Liquids"/>: an ice sheet, a lava
        /// channel, a ravine) as poured. They are in <see cref="Terrain"/> too; this list tells the game's terrain writer
        /// which patches are drawn by hand, so the erosion that roughens a seeded patch leaves their outline alone.
        /// </summary>
        public readonly List<Cell> Liquids = new List<Cell>();
    }
}
