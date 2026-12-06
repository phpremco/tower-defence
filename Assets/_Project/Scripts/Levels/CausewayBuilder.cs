using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Dresses the stretches of road that cross liquid as a causeway (S5, Prism Causeway: the roads between the
    /// islands were bare strips on the water): one bridge tile per two cells of road with liquid on both sides, and a
    /// bridgehead where the road leaves the shore. The pieces are the set's landmarks of these names; a set without
    /// them, or a level whose road never crosses liquid, gets nothing. View only: nothing here is read by the game.
    /// </summary>
    public static class CausewayBuilder
    {
        public const string SpanName = "Causeway_Span";
        public const string HeadName = "Causeway_Head";

        // The tile is two cells long and made for a road two cells wide (ArtSource/S5_model_inventory.md 13); its deck
        // lies under the road so the road's own surface draws over it (at 0.02 the slab showed through as a darker patch).
        private const int SpanCells = 2;
        private const float DesignWidthCells = 2f;
        private const float Sink = 0.07f;

        // Liquid within this many cells of the road's edge on both sides makes a rung a bridge. S5 M4: a crossing's
        // shoulders are drawn under water (LevelDefinition.FloodedCells), so the water lies against the road there.
        public const int ShoreCells = 2;

        // S5 M7a: the crossing is over the liquid only where it lies against the road on both sides somewhere along it.
        // Molten Stair's road has a row of dry ground between it and the channels on either side; it was laid with
        // bridge tiles and pylons, whose slabs lay across the road like something left behind.
        private const int WadeCells = 1;

        // A crossing shorter than this many cells is a shore the road brushes, not a bridge.
        private const int MinBridgeCells = 4;

        /// <summary>Lays the causeway; returns how many bridge tiles were placed.</summary>
        public static int Build(LevelDefinition level, EnvironmentSet set, EnvironmentInstancer instancer, bool low)
        {
            EnvironmentMesh span = set != null ? set.Landmark(SpanName) : null;
            if (span == null || instancer == null)
            {
                return 0;
            }

            EnvironmentMesh head = set.Landmark(HeadName);
            RoadCorridor road = level.Road;
            float cell = level.CellSize;
            var done = new HashSet<Vector2Int>();
            int placed = 0;
            foreach (Vector2Int roadCell in road.Cells)
            {
                Vector3 direction = road.DirectionAt(roadCell);
                Vector2Int step = new Vector2Int(Mathf.RoundToInt(direction.x), Mathf.RoundToInt(direction.z));
                Vector2Int[] rung = road.Rung(roadCell);
                // One rung once (every cell of it comes by), and no diagonal or plaza cells.
                if (step.sqrMagnitude != 1 || road.IsPlaza(roadCell) || !done.Add(rung[0]) || !OverLiquid(level, rung)
                    || Run(level, road, rung[0], step) < MinBridgeCells || !Wades(level, road, rung[0], step))
                {
                    continue;
                }

                Vector3 centre = (level.Grid.CellToWorld(rung[0]) + level.Grid.CellToWorld(rung[rung.Length - 1])) * 0.5f;
                bool before = Bridge(level, road, rung[0] - step) && Run(level, road, rung[0] - step, step) >= MinBridgeCells;
                bool after = Bridge(level, road, rung[0] + step) && Run(level, road, rung[0] + step, step) >= MinBridgeCells;
                int along = Mathf.Abs(rung[0].x * step.x + rung[0].y * step.y);
                if (along % SpanCells == 0 || !before)
                {
                    // The tile covers this rung and the next one down the road.
                    Vector3 at = centre + direction * (cell * 0.5f * (SpanCells - 1)) + Vector3.down * Sink;
                    instancer.Add(span, Frame(at, direction, road.Width / DesignWidthCells), low);
                    placed++;
                }

                if (head != null && !before)
                {
                    instancer.Add(head, Frame(centre - direction * (cell * 0.5f), direction, road.Width / DesignWidthCells), low);
                }

                if (head != null && !after)
                {
                    instancer.Add(head, Frame(centre + direction * (cell * 0.5f), -direction, road.Width / DesignWidthCells), low);
                }
            }

            return placed;
        }

        // How many rungs in a row cross liquid through this one, counted both ways along the road.
        private static int Run(LevelDefinition level, RoadCorridor road, Vector2Int cell, Vector2Int step)
        {
            int run = 1;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 1; i < MinBridgeCells && Bridge(level, road, cell + step * (side * i)); i++)
                {
                    run++;
                }
            }

            return run;
        }

        // True when somewhere along this crossing the liquid lies against the road on both sides.
        private static bool Wades(LevelDefinition level, RoadCorridor road, Vector2Int cell, Vector2Int step)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (Vector2Int at = cell; Bridge(level, road, at); at += step * side)
                {
                    if (OverLiquid(level, road.Rung(at), WadeCells))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool Bridge(LevelDefinition level, RoadCorridor road, Vector2Int cell) =>
            road.IsRoad(cell) && !road.IsPlaza(cell) && OverLiquid(level, road.Rung(cell));

        // Liquid close beside both ends of the rung.
        private static bool OverLiquid(LevelDefinition level, Vector2Int[] rung, int shoreCells = ShoreCells)
        {
            if (rung.Length < 2)
            {
                return false;
            }

            Vector2Int across = rung[rung.Length - 1] - rung[rung.Length - 2];
            bool left = false;
            bool right = false;
            for (int i = 1; i <= shoreCells; i++)
            {
                left |= level.ViewTerrain.IsLiquid(rung[0] - across * i);
                right |= level.ViewTerrain.IsLiquid(rung[rung.Length - 1] + across * i);
            }

            return left && right;
        }

        // The pieces are modelled with Blender's +x along the bridge, which the import turns into the model's -x.
        private static Matrix4x4 Frame(Vector3 position, Vector3 along, float widthScale)
        {
            Quaternion facing = Quaternion.LookRotation(Vector3.Cross(-along, Vector3.up), Vector3.up);
            return Matrix4x4.TRS(position, facing, new Vector3(1f, 1f, widthScale));
        }
    }
}
