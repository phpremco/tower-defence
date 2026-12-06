using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The way for a creature that starts off the road, in a pool or out of the ground: straight to the nearest
    /// road cell, then along that road to the base. Progress along the road is counted from the road's own start,
    /// so towers rank such a creature against the others fairly.
    /// </summary>
    public static class OffRoadRoute
    {
        /// <summary>
        /// Builds the route from a world position and tells how far along the road the join point lies. With the
        /// level's road schedule (S5) the route joins the nearest road that is open on this wave: a walker out of a
        /// nest or a pool beside a sealed road makes for the next road instead of walking the closed one.
        /// </summary>
        /// <param name="limits">For each path, the furthest road length the route may join it at (<see cref="CalledRoads"/>); null for anywhere.</param>
        public static Vector3[] Build(LevelDefinition level, Vector3 start, out float progressOffset, RouteSchedule open = null, float[] limits = null)
        {
            RoadCorridor road = level.Road;
            Vector2Int join = NearestRoadCell(level, start, open, limits);
            if (!road.TryLocate(join, out Vector3[] route, out int next))
            {
                progressOffset = 0f;
                return new[] { start, LevelVisualBuilder.BasePosition(level) };
            }

            Vector3 joinPoint = road.CentreOf(join);
            var result = new Vector3[route.Length - next + 2];
            result[0] = new Vector3(start.x, 0f, start.z);
            result[1] = joinPoint;
            for (int i = next; i < route.Length; i++)
            {
                result[i - next + 2] = route[i];
            }

            progressOffset = ProgressAt(route, next, joinPoint);
            return result;
        }

        /// <summary>Which path a road cell belongs to and how far along it the cell lies; false off the road and on a plaza.</summary>
        public static bool TryProgress(RoadCorridor road, Vector2Int cell, out int path, out float progress)
        {
            path = road.PathOf(cell);
            progress = 0f;
            if (path < 0 || !road.TryLocate(cell, out Vector3[] route, out int next))
            {
                return false;
            }

            progress = ProgressAt(route, next, road.CentreOf(cell));
            return true;
        }

        private static float ProgressAt(Vector3[] route, int next, Vector3 point)
        {
            float progress = 0f;
            for (int i = 1; i < next; i++)
            {
                progress += Vector3.Distance(route[i - 1], route[i]);
            }

            return next > 0 ? progress + Vector3.Distance(route[next - 1], point) : progress;
        }

        /// <summary>The middle of the road cell closest to a world position.</summary>
        public static Vector3 NearestRoadCellWorld(LevelDefinition level, Vector3 position) => level.Grid.CellToWorld(NearestRoadCell(level, position));

        // Road cells whose squared distances differ by less than this (world units) are equally near.
        private const float TieSqr = 1e-4f;

        /// <summary>
        /// The road cell closest to a world position, by straight-line distance. Of cells equally near (a point halfway between
        /// two legs) the one earliest along the road wins (<see cref="RoadCorridor.CompareAlongRoad"/>), as in the balance
        /// model (LevelShape.Nearest), so the answer never depends on the order the road's cell set lists them in.
        /// </summary>
        /// <param name="limits">As for <see cref="Build"/>. When no cell lies within them, the start of the main road answers.</param>
        public static Vector2Int NearestRoadCell(LevelDefinition level, Vector3 position, RouteSchedule open = null, float[] limits = null)
        {
            GridMap grid = level.Grid;
            RoadCorridor road = level.Road;
            Vector2Int best = limits != null ? level.MainRoad[0] : default;
            float bestSqr = float.MaxValue;
            bool windows = open != null && open.Any;
            foreach (Vector2Int cell in road.Cells)
            {
                // S5: the cells of a road that is closed on this wave are no road to join.
                if (windows && !open.IsOpen(road.PathOf(cell)))
                {
                    continue;
                }

                if (limits != null && (!TryProgress(road, cell, out int path, out float progress) || progress > limits[path]))
                {
                    continue;
                }

                Vector3 world = grid.CellToWorld(cell);
                float dx = world.x - position.x;
                float dz = world.z - position.z;
                float sqr = dx * dx + dz * dz;
                bool nearer = sqr < bestSqr - TieSqr;
                if (nearer || (sqr <= bestSqr + TieSqr && road.CompareAlongRoad(cell, best) < 0))
                {
                    bestSqr = nearer ? sqr : Mathf.Min(sqr, bestSqr);
                    best = cell;
                }
            }

            return best;
        }
    }
}
